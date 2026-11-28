using DemoMVC.Data;
using DemoMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services.Import;

public class ProductImporter : ExcelImporter<Product>
{
    private const string NameColumn = "TenSanPham";
    private const string PriceColumn = "Gia";
    private const string DescriptionColumn = "MoTa";

    private static readonly IReadOnlyDictionary<string, string> PropertyColumns = new Dictionary<string, string>
    {
        [nameof(Product.Name)] = NameColumn,
        [nameof(Product.Price)] = PriceColumn,
        [nameof(Product.Description)] = DescriptionColumn
    };

    public ProductImporter(ApplicationDbContext context) : base(context)
    {
    }

    public override string EntityName => "sản phẩm";
    public override string ControllerName => "Product";
    public override string ListAction => "List";

    protected override IReadOnlyList<ImportColumn> Columns { get; } = new[]
    {
        new ImportColumn(NameColumn, true, "Tên sản phẩm, tối đa 100 ký tự. Dùng để nhận biết dữ liệu trùng.", "Sản phẩm ví dụ"),
        new ImportColumn(PriceColumn, true, "Giá sản phẩm, số lớn hơn 0.", "150000"),
        new ImportColumn(DescriptionColumn, false, "Mô tả, tối đa 500 ký tự.", "Mô tả sản phẩm ví dụ.")
    };

    protected override Product? ParseRow(ImportRowReader row)
    {
        var price = row.Decimal(PriceColumn);
        if (price == null && string.IsNullOrWhiteSpace(row.Text(PriceColumn)))
        {
            row.AddError(PriceColumn, "Vui lòng nhập giá sản phẩm");
        }

        var product = new Product
        {
            Name = row.Text(NameColumn),
            // Khi thiếu hoặc sai giá, lỗi đã được ghi ở trên; dùng giá trị hợp lệ để không báo lỗi lặp.
            Price = price ?? 1,
            Description = row.Text(DescriptionColumn)
        };
        row.Validate(product, PropertyColumns);
        return product;
    }

    protected override async Task<List<AnalyzedRow<Product>>> AnalyzeAsync(
        IReadOnlyList<(int RowNumber, Product Data)> rows,
        List<ImportRowError> errors)
    {
        var names = rows.Select(r => r.Data.Name).Distinct().ToList();
        var existing = (await Context.Products
                .AsNoTracking()
                .Where(p => names.Contains(p.Name))
                .Select(p => p.Name)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var firstRowByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var result = new List<AnalyzedRow<Product>>();
        foreach (var (rowNumber, product) in rows)
        {
            if (firstRowByName.TryGetValue(product.Name, out var firstRow))
            {
                errors.Add(new ImportRowError(rowNumber, NameColumn, $"Sản phẩm '{product.Name}' bị lặp với dòng {firstRow} trong file."));
                continue;
            }

            firstRowByName[product.Name] = rowNumber;
            result.Add(new AnalyzedRow<Product>(rowNumber, product, existing.Contains(product.Name)));
        }

        return result;
    }

    protected override async Task<(int Added, int Updated)> WriteAsync(
        IReadOnlyList<AnalyzedRow<Product>> rows,
        ImportMode mode,
        List<ImportRowError> errors)
    {
        var names = rows.Select(r => r.Data.Name).ToList();
        // Nếu database đã có nhiều sản phẩm cùng tên, ghi đè sản phẩm có Id nhỏ nhất.
        var existing = (await Context.Products
                .Where(p => names.Contains(p.Name))
                .OrderBy(p => p.Id)
                .ToListAsync())
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        int added = 0, updated = 0;
        foreach (var row in rows)
        {
            if (existing.TryGetValue(row.Data.Name, out var current))
            {
                if (mode != ImportMode.GhiDe) continue;

                current.Price = row.Data.Price;
                current.Description = row.Data.Description;
                updated++;
            }
            else
            {
                Context.Products.Add(row.Data);
                added++;
            }
        }

        return (added, updated);
    }
}
