using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using ClosedXML.Excel;
using DemoMVC.Data;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services.Import;

public interface IExcelImporter
{
    /// <summary>Tên bảng hiển thị cho người dùng, ví dụ "khoa".</summary>
    string EntityName { get; }

    string ControllerName { get; }

    /// <summary>Action danh sách của controller (Index hoặc List).</summary>
    string ListAction { get; }

    string TemplateFileName { get; }

    Task<byte[]> CreateTemplateAsync();

    Task<ImportPreviewViewModel> PreviewAsync(Stream stream, ImportMode mode);

    Task<ImportResult> ImportAsync(Stream stream, ImportMode mode);
}

/// <summary>Lỗi khi ghi dữ liệu import vào database; toàn bộ lần ghi đã được rollback.</summary>
public sealed class ImportWriteException : Exception
{
    public ImportWriteException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

/// <summary>Đọc giá trị của một dòng Excel theo tên cột.</summary>
public sealed class ImportRowReader
{
    private readonly IReadOnlyDictionary<string, string> _values;
    private readonly List<ImportRowError> _errors;

    public ImportRowReader(int rowNumber, IReadOnlyDictionary<string, string> values, List<ImportRowError> errors)
    {
        RowNumber = rowNumber;
        _values = values;
        _errors = errors;
    }

    public int RowNumber { get; }

    public bool HasErrors => _errors.Any(e => e.RowNumber == RowNumber);

    public string Text(string header) =>
        _values.TryGetValue(header, out var value) ? value : "";

    public string? OptionalText(string header)
    {
        var value = Text(header);
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public int? Integer(string header)
    {
        var value = Text(header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
        {
            return number;
        }

        AddError(header, $"'{value}' không phải số nguyên.");
        return null;
    }

    public decimal? Decimal(string header)
    {
        var value = Text(header);
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ||
            decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out number))
        {
            return number;
        }

        AddError(header, $"'{value}' không phải số hợp lệ.");
        return null;
    }

    public void AddError(string? column, string message) =>
        _errors.Add(new ImportRowError(RowNumber, column, message));

    /// <summary>Validate entity bằng DataAnnotations, ánh xạ lỗi thuộc tính về tên cột Excel.</summary>
    public void Validate(object entity, IReadOnlyDictionary<string, string> propertyToHeader)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true))
        {
            return;
        }

        foreach (var result in results)
        {
            var member = result.MemberNames.FirstOrDefault();
            if (member != null && !propertyToHeader.ContainsKey(member))
            {
                continue; // Thuộc tính không đến từ file Excel (ví dụ khóa sinh tự động).
            }

            var column = member != null ? propertyToHeader[member] : null;
            AddError(column, result.ErrorMessage ?? "Giá trị không hợp lệ.");
        }
    }
}

public abstract class ExcelImporter<TRow> : IExcelImporter
{
    public const int MaxDataRows = 5000;
    private const string DataSheetName = "DuLieu";

    protected ExcelImporter(ApplicationDbContext context) => Context = context;

    protected ApplicationDbContext Context { get; }

    public abstract string EntityName { get; }
    public abstract string ControllerName { get; }
    public virtual string ListAction => "Index";
    public string TemplateFileName => $"Mau_Import_{ControllerName}.xlsx";

    protected abstract IReadOnlyList<ImportColumn> Columns { get; }

    /// <summary>Đọc và validate dữ liệu của một dòng; trả về null nếu dòng lỗi.</summary>
    protected abstract TRow? ParseRow(ImportRowReader row);

    /// <summary>Kiểm tra với database (khóa ngoại, trùng dữ liệu đã có) và đánh dấu dòng trùng.</summary>
    protected abstract Task<List<AnalyzedRow<TRow>>> AnalyzeAsync(
        IReadOnlyList<(int RowNumber, TRow Data)> rows,
        List<ImportRowError> errors);

    /// <summary>Thêm/cập nhật entity vào DbContext. Base class lưu và commit transaction.</summary>
    protected abstract Task<(int Added, int Updated)> WriteAsync(
        IReadOnlyList<AnalyzedRow<TRow>> rows,
        ImportMode mode,
        List<ImportRowError> errors);

    protected virtual Task AddTemplateSheetsAsync(XLWorkbook workbook) => Task.CompletedTask;

    public async Task<byte[]> CreateTemplateAsync()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(DataSheetName);
        for (var i = 0; i < Columns.Count; i++)
        {
            var column = Columns[i];
            var header = sheet.Cell(1, i + 1);
            header.Value = column.Header;
            header.Style.Font.Bold = true;
            header.Style.Fill.BackgroundColor = column.Required ? XLColor.LightSkyBlue : XLColor.LightGray;

            if (column.IsText)
            {
                sheet.Column(i + 1).Style.NumberFormat.Format = "@";
            }

            var example = sheet.Cell(2, i + 1);
            if (column.IsText)
            {
                example.SetValue(column.Example);
            }
            else if (decimal.TryParse(column.Example, NumberStyles.Number, CultureInfo.InvariantCulture, out var number))
            {
                example.SetValue(number);
            }
            else
            {
                example.SetValue(column.Example);
            }
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents(8.0, 60.0);

        var guide = workbook.Worksheets.Add("HuongDan");
        guide.Cell(1, 1).Value = "Cột";
        guide.Cell(1, 2).Value = "Bắt buộc";
        guide.Cell(1, 3).Value = "Mô tả";
        guide.Row(1).Style.Font.Bold = true;
        for (var i = 0; i < Columns.Count; i++)
        {
            guide.Cell(i + 2, 1).Value = Columns[i].Header;
            guide.Cell(i + 2, 2).Value = Columns[i].Required ? "Có" : "Không";
            guide.Cell(i + 2, 3).Value = Columns[i].Description;
        }

        var notesRow = Columns.Count + 3;
        guide.Cell(notesRow, 1).Value =
            $"Nhập dữ liệu vào sheet \"{DataSheetName}\", giữ nguyên dòng tiêu đề. Dòng 2 là dữ liệu ví dụ, hãy xóa hoặc sửa trước khi import.";
        guide.Cell(notesRow + 1, 1).Value = $"Tối đa {MaxDataRows} dòng dữ liệu mỗi lần import.";
        guide.Columns().AdjustToContents(8.0, 100.0);

        await AddTemplateSheetsAsync(workbook);
        workbook.Worksheet(DataSheetName).SetTabActive();

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        return output.ToArray();
    }

    public async Task<ImportPreviewViewModel> PreviewAsync(Stream stream, ImportMode mode)
    {
        var analysis = await AnalyzeFileAsync(stream);
        return new ImportPreviewViewModel
        {
            ControllerName = ControllerName,
            EntityName = EntityName,
            Mode = mode,
            TotalRows = analysis.TotalRows,
            NewCount = analysis.NewCount,
            DuplicateCount = analysis.DuplicateCount,
            ErrorRowCount = analysis.ErrorRowCount,
            Errors = analysis.Errors
        };
    }

    public async Task<ImportResult> ImportAsync(Stream stream, ImportMode mode)
    {
        var analysis = await AnalyzeFileAsync(stream);
        var writeErrors = new List<ImportRowError>();

        var strategy = Context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await Context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                var (added, updated) = await WriteAsync(analysis.ValidRows, mode, writeErrors);
                if (writeErrors.Count > 0)
                {
                    await transaction.RollbackAsync();
                    Context.ChangeTracker.Clear();
                    throw new ImportWriteException(string.Join(" ", writeErrors.Select(FormatError)));
                }

                await Context.SaveChangesAsync();
                await transaction.CommitAsync();

                var skippedDuplicates = mode == ImportMode.BoSung ? analysis.DuplicateCount : 0;
                return new ImportResult(added, updated, skippedDuplicates, analysis.ErrorRowCount);
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync();
                Context.ChangeTracker.Clear();
                throw new ImportWriteException(
                    "Không thể ghi dữ liệu vì dữ liệu vừa bị thay đổi bởi người khác hoặc vi phạm ràng buộc. Vui lòng xem trước lại và thử lại.",
                    exception);
            }
        });
    }

    private static string FormatError(ImportRowError error) =>
        error.RowNumber > 0 ? $"Dòng {error.RowNumber}: {error.Message}" : error.Message;

    private async Task<ImportAnalysis<TRow>> AnalyzeFileAsync(Stream stream)
    {
        var errors = new List<ImportRowError>();
        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(stream);
        }
        catch (Exception)
        {
            errors.Add(new ImportRowError(0, null, "File không đúng định dạng Excel (.xlsx) hoặc đã bị hỏng."));
            return new ImportAnalysis<TRow> { Errors = errors };
        }

        using (workbook)
        {
            var sheet = workbook.Worksheets.TryGetWorksheet(DataSheetName, out var dataSheet)
                ? dataSheet
                : workbook.Worksheets.First();

            var headerMap = ReadHeaders(sheet, errors);
            if (headerMap == null)
            {
                return new ImportAnalysis<TRow> { Errors = errors };
            }

            var parsedRows = new List<(int RowNumber, TRow Data)>();
            var totalRows = 0;
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
            {
                var values = headerMap.ToDictionary(
                    pair => pair.Key,
                    pair => ReadCell(sheet.Cell(rowNumber, pair.Value)),
                    StringComparer.OrdinalIgnoreCase);
                if (values.Values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                totalRows++;
                if (totalRows > MaxDataRows)
                {
                    errors.Add(new ImportRowError(rowNumber, null,
                        $"File vượt quá {MaxDataRows} dòng dữ liệu; các dòng từ đây trở đi không được xử lý."));
                    break;
                }

                var reader = new ImportRowReader(rowNumber, values, errors);
                var data = ParseRow(reader);
                if (data != null && !reader.HasErrors)
                {
                    parsedRows.Add((rowNumber, data));
                }
            }

            var analyzed = await AnalyzeAsync(parsedRows, errors);
            var errorRows = errors.Select(e => e.RowNumber).ToHashSet();
            return new ImportAnalysis<TRow>
            {
                TotalRows = Math.Min(totalRows, MaxDataRows),
                ValidRows = analyzed.Where(r => !errorRows.Contains(r.RowNumber)).ToList(),
                Errors = errors.OrderBy(e => e.RowNumber).ToList()
            };
        }
    }

    private Dictionary<string, int>? ReadHeaders(IXLWorksheet sheet, List<ImportRowError> errors)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var lastColumn = sheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
        for (var col = 1; col <= lastColumn; col++)
        {
            var header = sheet.Cell(1, col).GetString().Trim();
            var known = Columns.FirstOrDefault(c => string.Equals(c.Header, header, StringComparison.OrdinalIgnoreCase));
            if (known != null && !map.ContainsKey(known.Header))
            {
                map[known.Header] = col;
            }
        }

        var missing = Columns.Where(c => c.Required && !map.ContainsKey(c.Header)).Select(c => c.Header).ToList();
        if (missing.Count > 0)
        {
            errors.Add(new ImportRowError(1, null,
                $"Thiếu cột bắt buộc: {string.Join(", ", missing)}. Hãy dùng file mẫu."));
            return null;
        }

        return map;
    }

    private static string ReadCell(IXLCell cell)
    {
        var value = cell.Value;
        if (value.IsBlank)
        {
            return "";
        }

        if (value.IsNumber)
        {
            return value.GetNumber().ToString(CultureInfo.InvariantCulture);
        }

        return cell.GetFormattedString().Trim();
    }
}
