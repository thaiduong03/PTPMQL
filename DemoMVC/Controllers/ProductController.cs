using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services.Import;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class ProductController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ProductImporter _importer;
    private readonly ImportWorkflow _importWorkflow;

    public ProductController(ApplicationDbContext context, ProductImporter importer, ImportWorkflow importWorkflow)
    {
        _context = context;
        _importer = importer;
        _importWorkflow = importWorkflow;
    }

    [HttpGet]
    public Task<IActionResult> ImportTemplate() => _importWorkflow.TemplateAsync(this, _importer);

    [HttpGet]
    public IActionResult Import() => _importWorkflow.Form(this, _importer);

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(ImportFileStore.MaxFileSize + 64 * 1024)]
    public Task<IActionResult> ImportPreview(IFormFile? file, ImportMode mode) =>
        _importWorkflow.PreviewAsync(this, _importer, file, mode);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> ImportConfirm(string token, ImportMode mode) =>
        _importWorkflow.ConfirmAsync(this, _importer, token, mode);

    // GET: /Product
    public IActionResult Index() => RedirectToAction(nameof(List));

    // Attribute routing: /san-pham (URL chính) và /Product/List (giữ URL cũ).
    // Order nhỏ hơn được ưu tiên khi sinh link bằng asp-action / RedirectToAction.
    [HttpGet]
    [Route("san-pham", Order = 0)]
    [Route("Product/List", Order = 1)]
    public async Task<IActionResult> List(string? searchTerm, int page = 1)
    {
        searchTerm = searchTerm?.Trim();
        var query = _context.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(product =>
                product.Name.Contains(searchTerm) ||
                product.Description.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync();
        var pageSize = PagedResult<Product>.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var products = await query
            .OrderBy(product => product.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        var result = new PagedResult<Product>
        {
            Items = products,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            SearchTerm = searchTerm
        };

        if (Request.IsAjaxRequest())
        {
            return PartialView("_ProductResults", result);
        }

        return View(result);
    }

    // GET: /Product/Create
    [HttpGet]
    public IActionResult Create()
    {
        if (Request.IsAjaxRequest())
        {
            return PartialView("_CreateModal");
        }

        return View();
    }

    // POST: /Product/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(Product product)
    {
        if (!ModelState.IsValid)
        {
            if (Request.IsAjaxRequest())
            {
                return PartialView("_CreateModal", product);
            }

            return View(product);
        }

        // Lưu sản phẩm vào database
        _context.Products.Add(product);
        _context.SaveChanges();

        // SQL Server tự sinh ID
        TempData["SuccessMessage"] =
            "Sản phẩm đã được tạo thành công.";

        if (Request.IsAjaxRequest())
        {
            return Json(new { success = true, message = TempData["SuccessMessage"] });
        }

        return RedirectToAction(
            nameof(Details),
            new { id = product.Id });
    }

    // Attribute routing có ràng buộc kiểu: /san-pham/1 hoặc /Product/Details/1.
    // {id:int} chỉ nhận số nguyên, ví dụ /san-pham/abc sẽ trả về 404.
    [HttpGet]
    [Route("san-pham/{id:int}", Order = 0)]
    [Route("Product/Details/{id:int}", Order = 1)]
    public IActionResult Details(int id)
    {
        var product = _context.Products
            .FirstOrDefault(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        ViewBag.Message = TempData["SuccessMessage"];

        return View(product);
    }

    // GET: /Product/Edit/1
    [HttpGet]
    public IActionResult Edit(int id)
    {
        var product = _context.Products
            .FirstOrDefault(p => p.Id == id);

        if (product == null)
        {
            return NotFound();
        }

        if (Request.IsAjaxRequest())
        {
            return PartialView("_EditModal", product);
        }

        return View(product);
    }

    // POST: /Product/Edit/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, Product product)
    {
        if (id != product.Id)
        {
            return NotFound();
        }

        var existingProduct = _context.Products
            .FirstOrDefault(p => p.Id == id);

        if (existingProduct == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            if (Request.IsAjaxRequest())
            {
                return PartialView("_EditModal", product);
            }

            return View(product);
        }

        existingProduct.Name = product.Name;
        existingProduct.Price = product.Price;
        existingProduct.Description = product.Description;
        _context.SaveChanges();

        TempData["SuccessMessage"] =
            "Sản phẩm đã được cập nhật thành công.";

        if (Request.IsAjaxRequest())
        {
            return Json(new { success = true, message = TempData["SuccessMessage"] });
        }

        return RedirectToAction(
            nameof(Details),
            new { id = product.Id });
    }
    // GET: /Product/Delete/1
[HttpGet]
public IActionResult Delete(int id)
{
    var product = _context.Products
        .FirstOrDefault(p => p.Id == id);

    if (product == null)
    {
        return NotFound();
    }

    if (Request.IsAjaxRequest())
    {
        return PartialView("_DeleteModal", product);
    }

    return View(product);
}

// POST: /Product/Delete/1
[HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public IActionResult DeleteConfirmed(int id)
{
    var product = _context.Products
        .FirstOrDefault(p => p.Id == id);

    if (product == null)
    {
        return NotFound();
    }

    _context.Products.Remove(product);
    _context.SaveChanges();

    TempData["SuccessMessage"] =
        "Sản phẩm đã được xóa thành công.";

    if (Request.IsAjaxRequest())
    {
        return Json(new { success = true, message = TempData["SuccessMessage"] });
    }

    return RedirectToAction(nameof(List));
}
}
