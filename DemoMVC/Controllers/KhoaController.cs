using DemoMVC.Data;
using DemoMVC.Models;
<<<<<<< HEAD
using DemoMVC.ViewModels;
=======
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class KhoaController : Controller
{
    private readonly ApplicationDbContext _context;

    public KhoaController(ApplicationDbContext context) => _context = context;

<<<<<<< HEAD
    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        searchTerm = searchTerm?.Trim();
        var query = _context.Khoas
            .AsNoTracking()
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(k =>
                k.MaKhoa.Contains(searchTerm) ||
                k.TenKhoa.Contains(searchTerm) ||
                (k.MoTa != null && k.MoTa.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();
        var pageSize = PagedResult<Khoa>.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var khoas = await query
            .Include(k => k.SinhViens)
            .OrderBy(k => k.MaKhoa)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        var result = new PagedResult<Khoa>
        {
            Items = khoas,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            SearchTerm = searchTerm
        };

        return Request.IsAjaxRequest()
            ? PartialView("_KhoaResults", result)
            : View(result);
    }

    [HttpGet]
    public IActionResult Create() =>
        Request.IsAjaxRequest() ? PartialView("_CreateModal") : View();
=======
    public async Task<IActionResult> Index() => View(await _context.Khoas.Include(k => k.SinhViens).OrderBy(k => k.MaKhoa).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View();
>>>>>>> 2c81352df37a4a47802a933605168779f3912104

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Khoa khoa)
    {
        if (await _context.Khoas.AnyAsync(k => k.MaKhoa == khoa.MaKhoa))
            ModelState.AddModelError(nameof(khoa.MaKhoa), "Mã khoa đã tồn tại.");
<<<<<<< HEAD
        if (!ModelState.IsValid)
        {
            return Request.IsAjaxRequest()
                ? PartialView("_CreateModal", khoa)
                : View(khoa);
        }

        _context.Khoas.Add(khoa);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã thêm khoa.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

=======
        if (!ModelState.IsValid) return View(khoa);
        _context.Khoas.Add(khoa);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã thêm khoa.";
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var khoa = await _context.Khoas.FindAsync(id);
<<<<<<< HEAD
        if (khoa == null) return NotFound();

        return Request.IsAjaxRequest()
            ? PartialView("_EditModal", khoa)
            : View(khoa);
=======
        return khoa == null ? NotFound() : View(khoa);
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Khoa khoa)
    {
        if (id != khoa.Id) return NotFound();

        var existingKhoa = await _context.Khoas.FindAsync(id);
        if (existingKhoa == null) return NotFound();

        if (await _context.Khoas.AnyAsync(k => k.Id != id && k.MaKhoa == khoa.MaKhoa))
            ModelState.AddModelError(nameof(khoa.MaKhoa), "Mã khoa đã tồn tại.");
<<<<<<< HEAD
        if (!ModelState.IsValid)
        {
            return Request.IsAjaxRequest()
                ? PartialView("_EditModal", khoa)
                : View(khoa);
        }
=======
        if (!ModelState.IsValid) return View(khoa);
>>>>>>> 2c81352df37a4a47802a933605168779f3912104

        existingKhoa.MaKhoa = khoa.MaKhoa;
        existingKhoa.TenKhoa = khoa.TenKhoa;
        existingKhoa.MoTa = khoa.MoTa;
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật khoa.";
<<<<<<< HEAD
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

=======
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var khoa = await _context.Khoas.Include(k => k.SinhViens).FirstOrDefaultAsync(k => k.Id == id);
<<<<<<< HEAD
        if (khoa == null) return NotFound();

        return Request.IsAjaxRequest()
            ? PartialView("_DeleteModal", khoa)
            : View(khoa);
=======
        return khoa == null ? NotFound() : View(khoa);
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var khoa = await _context.Khoas.Include(k => k.SinhViens).FirstOrDefaultAsync(k => k.Id == id);
        if (khoa == null) return NotFound();
        if (khoa.SinhViens.Count > 0)
        {
<<<<<<< HEAD
            if (Request.IsAjaxRequest())
            {
                return Conflict(new { message = "Không thể xóa khoa đang có sinh viên." });
            }

=======
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
            TempData["ErrorMessage"] = "Không thể xóa khoa đang có sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        _context.Khoas.Remove(khoa);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã xóa khoa.";
<<<<<<< HEAD
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

=======
>>>>>>> 2c81352df37a4a47802a933605168779f3912104
        return RedirectToAction(nameof(Index));
    }
}
