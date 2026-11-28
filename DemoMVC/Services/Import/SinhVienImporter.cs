using System.Text.RegularExpressions;
using ClosedXML.Excel;
using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services.Import;

public sealed class SinhVienImportRow
{
    /// <summary>Mã sinh viên trong file; null nghĩa là sinh viên mới, mã sẽ được sinh tự động.</summary>
    public string? MaSinhVien { get; init; }
    public string HoTen { get; init; } = "";
    public int NamNhapHoc { get; init; }
    public string MaHeDaoTao { get; init; } = "";
    public string MaNganh { get; init; } = "";
    public string MaKhoa { get; init; } = "";
    public int KhoaId { get; set; }
}

public class SinhVienImporter : ExcelImporter<SinhVienImportRow>
{
    private const string MaSinhVienColumn = "MaSinhVien";
    private const string HoTenColumn = "HoTen";
    private const string NamNhapHocColumn = "NamNhapHoc";
    private const string MaHeDaoTaoColumn = "MaHeDaoTao";
    private const string MaNganhColumn = "MaNganh";
    private const string MaKhoaColumn = "MaKhoa";

    private static readonly Regex MaSinhVienPattern = new("^[0-9]{10}$", RegexOptions.Compiled);

    private static readonly IReadOnlyDictionary<string, string> PropertyColumns = new Dictionary<string, string>
    {
        [nameof(SinhVien.HoTen)] = HoTenColumn,
        [nameof(SinhVien.NamNhapHoc)] = NamNhapHocColumn,
        [nameof(SinhVien.MaHeDaoTao)] = MaHeDaoTaoColumn,
        [nameof(SinhVien.MaNganh)] = MaNganhColumn
    };

    private readonly MaSinhVienGenerator _generator;

    public SinhVienImporter(ApplicationDbContext context, MaSinhVienGenerator generator) : base(context) =>
        _generator = generator;

    public override string EntityName => "sinh viên";
    public override string ControllerName => "SinhVien";

    protected override IReadOnlyList<ImportColumn> Columns { get; } = new[]
    {
        new ImportColumn(MaSinhVienColumn, false,
            "Để trống với sinh viên mới: mã được sinh tự động theo năm nhập học + hệ đào tạo + ngành + số thứ tự. " +
            "Điền mã đã có để cập nhật (ghi đè) họ tên và khoa của sinh viên đó.", "", IsText: true),
        new ImportColumn(HoTenColumn, true, "Họ và tên, tối đa 150 ký tự.", "Nguyễn Văn Ví Dụ"),
        new ImportColumn(NamNhapHocColumn, true, "Năm nhập học (2000 đến năm hiện tại). Bắt buộc với sinh viên mới; bỏ qua khi cập nhật.", DateTime.Today.Year.ToString()),
        new ImportColumn(MaHeDaoTaoColumn, true, "Mã hệ đào tạo gồm 2 chữ số. Bắt buộc với sinh viên mới; bỏ qua khi cập nhật.", "01", IsText: true),
        new ImportColumn(MaNganhColumn, true, "Mã ngành gồm 2 chữ số. Bắt buộc với sinh viên mới; bỏ qua khi cập nhật.", "02", IsText: true),
        new ImportColumn(MaKhoaColumn, true, "Mã khoa đã có trong hệ thống (xem sheet DanhSachKhoa).", "DCT", IsText: true)
    };

    protected override async Task AddTemplateSheetsAsync(XLWorkbook workbook)
    {
        var khoas = await Context.Khoas.AsNoTracking().OrderBy(k => k.MaKhoa).ToListAsync();
        var sheet = workbook.Worksheets.Add("DanhSachKhoa");
        sheet.Cell(1, 1).Value = "MaKhoa";
        sheet.Cell(1, 2).Value = "TenKhoa";
        sheet.Row(1).Style.Font.Bold = true;
        for (var i = 0; i < khoas.Count; i++)
        {
            sheet.Cell(i + 2, 1).SetValue(khoas[i].MaKhoa);
            sheet.Cell(i + 2, 2).SetValue(khoas[i].TenKhoa);
        }

        sheet.Columns().AdjustToContents();
    }

    protected override SinhVienImportRow? ParseRow(ImportRowReader row)
    {
        var maSinhVien = row.OptionalText(MaSinhVienColumn);
        var isUpdate = maSinhVien != null;
        if (isUpdate && !MaSinhVienPattern.IsMatch(maSinhVien!))
        {
            row.AddError(MaSinhVienColumn, "Mã sinh viên phải gồm đúng 10 chữ số.");
        }

        var namNhapHoc = row.Integer(NamNhapHocColumn);
        var maHeDaoTao = PadCode(row.Text(MaHeDaoTaoColumn));
        var maNganh = PadCode(row.Text(MaNganhColumn));
        var maKhoa = row.Text(MaKhoaColumn);
        if (string.IsNullOrWhiteSpace(maKhoa))
        {
            row.AddError(MaKhoaColumn, "Vui lòng nhập mã khoa.");
        }

        if (!isUpdate)
        {
            if (namNhapHoc == null && string.IsNullOrWhiteSpace(row.Text(NamNhapHocColumn)))
                row.AddError(NamNhapHocColumn, "Vui lòng nhập năm nhập học.");
            else if (namNhapHoc > DateTime.Today.Year)
                row.AddError(NamNhapHocColumn, "Năm nhập học không được lớn hơn năm hiện tại.");
        }

        // Dùng lại DataAnnotations của SinhVien. Với dòng cập nhật, các phần cấu thành mã
        // được giữ nguyên từ database nên dùng giá trị giả hợp lệ khi validate.
        var entity = new SinhVien
        {
            MaSinhVien = "0000000000",
            HoTen = row.Text(HoTenColumn),
            NamNhapHoc = isUpdate ? 2000 : namNhapHoc ?? 2000,
            MaHeDaoTao = isUpdate ? "00" : maHeDaoTao,
            MaNganh = isUpdate ? "00" : maNganh,
            KhoaId = 1
        };
        row.Validate(entity, PropertyColumns);

        return new SinhVienImportRow
        {
            MaSinhVien = maSinhVien,
            HoTen = entity.HoTen,
            NamNhapHoc = namNhapHoc ?? 0,
            MaHeDaoTao = maHeDaoTao,
            MaNganh = maNganh,
            MaKhoa = maKhoa
        };
    }

    protected override async Task<List<AnalyzedRow<SinhVienImportRow>>> AnalyzeAsync(
        IReadOnlyList<(int RowNumber, SinhVienImportRow Data)> rows,
        List<ImportRowError> errors)
    {
        var khoaIds = (await Context.Khoas.AsNoTracking().Select(k => new { k.Id, k.MaKhoa }).ToListAsync())
            .ToDictionary(k => k.MaKhoa, k => k.Id, StringComparer.OrdinalIgnoreCase);
        var codes = rows.Where(r => r.Data.MaSinhVien != null).Select(r => r.Data.MaSinhVien!).Distinct().ToList();
        var existingCodes = (await Context.SinhViens
                .AsNoTracking()
                .Where(s => codes.Contains(s.MaSinhVien))
                .Select(s => s.MaSinhVien)
                .ToListAsync())
            .ToHashSet(StringComparer.Ordinal);

        var firstRowByCode = new Dictionary<string, int>(StringComparer.Ordinal);
        var result = new List<AnalyzedRow<SinhVienImportRow>>();
        foreach (var (rowNumber, data) in rows)
        {
            var valid = true;
            if (khoaIds.TryGetValue(data.MaKhoa, out var khoaId))
            {
                data.KhoaId = khoaId;
            }
            else
            {
                errors.Add(new ImportRowError(rowNumber, MaKhoaColumn, $"Mã khoa '{data.MaKhoa}' không tồn tại."));
                valid = false;
            }

            var isDuplicate = false;
            if (data.MaSinhVien != null)
            {
                if (firstRowByCode.TryGetValue(data.MaSinhVien, out var firstRow))
                {
                    errors.Add(new ImportRowError(rowNumber, MaSinhVienColumn, $"Mã sinh viên '{data.MaSinhVien}' bị lặp với dòng {firstRow} trong file."));
                    valid = false;
                }
                else
                {
                    firstRowByCode[data.MaSinhVien] = rowNumber;
                }

                if (existingCodes.Contains(data.MaSinhVien))
                {
                    isDuplicate = true;
                }
                else
                {
                    errors.Add(new ImportRowError(rowNumber, MaSinhVienColumn,
                        $"Mã sinh viên '{data.MaSinhVien}' chưa có trong hệ thống. Để trống cột này để hệ thống tự sinh mã cho sinh viên mới."));
                    valid = false;
                }
            }

            if (valid)
            {
                result.Add(new AnalyzedRow<SinhVienImportRow>(rowNumber, data, isDuplicate));
            }
        }

        return result;
    }

    protected override async Task<(int Added, int Updated)> WriteAsync(
        IReadOnlyList<AnalyzedRow<SinhVienImportRow>> rows,
        ImportMode mode,
        List<ImportRowError> errors)
    {
        _generator.Reset();
        var codes = rows.Where(r => r.Data.MaSinhVien != null).Select(r => r.Data.MaSinhVien!).ToList();
        var existing = (await Context.SinhViens.Where(s => codes.Contains(s.MaSinhVien)).ToListAsync())
            .ToDictionary(s => s.MaSinhVien, StringComparer.Ordinal);

        int added = 0, updated = 0;
        foreach (var row in rows)
        {
            var data = row.Data;
            if (data.MaSinhVien != null)
            {
                if (mode != ImportMode.GhiDe || !existing.TryGetValue(data.MaSinhVien, out var current)) continue;

                // Giống chức năng sửa: chỉ cập nhật họ tên và khoa, giữ nguyên mã và các phần cấu thành mã.
                current.HoTen = data.HoTen;
                current.KhoaId = data.KhoaId;
                updated++;
                continue;
            }

            var maSinhVien = await _generator.NextAsync(data.NamNhapHoc, data.MaHeDaoTao, data.MaNganh);
            if (maSinhVien == null)
            {
                errors.Add(new ImportRowError(row.RowNumber, null,
                    "Đã hết số thứ tự sinh viên cho tổ hợp năm, hệ đào tạo và ngành này."));
                continue;
            }

            Context.SinhViens.Add(new SinhVien
            {
                MaSinhVien = maSinhVien,
                HoTen = data.HoTen,
                NamNhapHoc = data.NamNhapHoc,
                MaHeDaoTao = data.MaHeDaoTao,
                MaNganh = data.MaNganh,
                KhoaId = data.KhoaId
            });
            added++;
        }

        return (added, updated);
    }

    /// <summary>Excel bỏ số 0 đầu khi ô là kiểu số (01 thành 1), nên bù lại cho mã 1 chữ số.</summary>
    private static string PadCode(string value) =>
        value.Length == 1 && char.IsAsciiDigit(value[0]) ? "0" + value : value;
}
