using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class ProductController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /Product
    public IActionResult Index() => RedirectToAction(nameof(List));

    // GET: /Product/List
    public async Task<IActionResult> List(string? searchTerm, int page = 1)
    {
<<<<<<< HEAD
        searchTerm = searchTerm?.Trim();
        var query = _context.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(product =>
                product.Name.Contains(searchTerm) ||
                product.Description.Contains(searchTerm));
        }
=======
        var products = _context.Products
            .OrderBy(product => product.Id)
            .ToList();
>>>>>>> 2c81352df37a4a47802a933605168779f3912104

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

    // GET: /Product/Details/1
    [HttpGet]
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

<<<<<<< HEAD
=======
        var existingProduct = _context.Products
            .FirstOrDefault(p => p.Id == id);

        if (existingProduct == null)
        {
            return NotFound();
        }

>>>>>>> 2c81352df37a4a47802a933605168779f3912104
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
