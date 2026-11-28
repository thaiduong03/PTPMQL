using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services.Import;

public class KhoaImporter : ExcelImporter<Khoa>
{
    private const string MaKhoaColumn = "MaKhoa";
    private const string TenKhoaColumn = "TenKhoa";
    private const string MoTaColumn = "MoTa";

    private static readonly IReadOnlyDictionary<string, string> PropertyColumns = new Dictionary<string, string>
    {
        [nameof(Khoa.MaKhoa)] = MaKhoaColumn,
        [nameof(Khoa.TenKhoa)] = TenKhoaColumn,
        [nameof(Khoa.MoTa)] = MoTaColumn
    };

    public KhoaImporter(ApplicationDbContext context) : base(context)
    {
    }

    public override string EntityName => "khoa";
    public override string ControllerName => "Khoa";

    protected override IReadOnlyList<ImportColumn> Columns { get; } = new[]
    {
        new ImportColumn(MaKhoaColumn, true, "Mã khoa, tối đa 20 ký tự, không trùng. Dùng để nhận biết dữ liệu trùng.", "DVD", IsText: true),
        new ImportColumn(TenKhoaColumn, true, "Tên khoa, tối đa 150 ký tự.", "Khoa Ví dụ"),
        new ImportColumn(MoTaColumn, false, "Mô tả, tối đa 500 ký tự.", "Mô tả khoa ví dụ.")
    };

    protected override Khoa? ParseRow(ImportRowReader row)
    {
        var khoa = new Khoa
        {
            MaKhoa = row.Text(MaKhoaColumn),
            TenKhoa = row.Text(TenKhoaColumn),
            MoTa = row.OptionalText(MoTaColumn)
        };
        row.Validate(khoa, PropertyColumns);
        return khoa;
    }

    protected override async Task<List<AnalyzedRow<Khoa>>> AnalyzeAsync(
        IReadOnlyList<(int RowNumber, Khoa Data)> rows,
        List<ImportRowError> errors)
    {
        var codes = rows.Select(r => r.Data.MaKhoa).Distinct().ToList();
        var existing = (await Context.Khoas
                .AsNoTracking()
                .Where(k => codes.Contains(k.MaKhoa))
                .Select(k => k.MaKhoa)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var firstRowByCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var result = new List<AnalyzedRow<Khoa>>();
        foreach (var (rowNumber, khoa) in rows)
        {
            if (firstRowByCode.TryGetValue(khoa.MaKhoa, out var firstRow))
            {
                errors.Add(new ImportRowError(rowNumber, MaKhoaColumn, $"Mã khoa '{khoa.MaKhoa}' bị lặp với dòng {firstRow} trong file."));
                continue;
            }

            firstRowByCode[khoa.MaKhoa] = rowNumber;
            result.Add(new AnalyzedRow<Khoa>(rowNumber, khoa, existing.Contains(khoa.MaKhoa)));
        }

        return result;
    }

    protected override async Task<(int Added, int Updated)> WriteAsync(
        IReadOnlyList<AnalyzedRow<Khoa>> rows,
        ImportMode mode,
        List<ImportRowError> errors)
    {
        var codes = rows.Select(r => r.Data.MaKhoa).ToList();
        var existing = (await Context.Khoas.Where(k => codes.Contains(k.MaKhoa)).ToListAsync())
            .ToDictionary(k => k.MaKhoa, StringComparer.OrdinalIgnoreCase);

        int added = 0, updated = 0;
        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.Data.MaKhoa, out var current))
            {
                if (mode != ImportMode.GhiDe) continue;

                current.TenKhoa = row.Data.TenKhoa;
                current.MoTa = row.Data.MoTa;
                updated++;
            }
            else
            {
                Context.Khoas.Add(row.Data);
                added++;
            }
        }

        return (added, updated);
    }
}
