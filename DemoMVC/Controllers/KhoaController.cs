using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services.Import;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class KhoaController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly KhoaImporter _importer;
    private readonly ImportWorkflow _importWorkflow;

    public KhoaController(ApplicationDbContext context, KhoaImporter importer, ImportWorkflow importWorkflow)
    {
        _context = context;
        _importer = importer;
        _importWorkflow = importWorkflow;
    }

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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Khoa khoa)
    {
        if (await _context.Khoas.AnyAsync(k => k.MaKhoa == khoa.MaKhoa))
            ModelState.AddModelError(nameof(khoa.MaKhoa), "Mã khoa đã tồn tại.");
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

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var khoa = await _context.Khoas.FindAsync(id);
        if (khoa == null) return NotFound();

        return Request.IsAjaxRequest()
            ? PartialView("_EditModal", khoa)
            : View(khoa);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Khoa khoa)
    {
        if (id != khoa.Id) return NotFound();

        var existingKhoa = await _context.Khoas.FindAsync(id);
        if (existingKhoa == null) return NotFound();

        if (await _context.Khoas.AnyAsync(k => k.Id != id && k.MaKhoa == khoa.MaKhoa))
            ModelState.AddModelError(nameof(khoa.MaKhoa), "Mã khoa đã tồn tại.");
        if (!ModelState.IsValid)
        {
            return Request.IsAjaxRequest()
                ? PartialView("_EditModal", khoa)
                : View(khoa);
        }

        existingKhoa.MaKhoa = khoa.MaKhoa;
        existingKhoa.TenKhoa = khoa.TenKhoa;
        existingKhoa.MoTa = khoa.MoTa;
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật khoa.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var khoa = await _context.Khoas.Include(k => k.SinhViens).FirstOrDefaultAsync(k => k.Id == id);
        if (khoa == null) return NotFound();

        return Request.IsAjaxRequest()
            ? PartialView("_DeleteModal", khoa)
            : View(khoa);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var khoa = await _context.Khoas.Include(k => k.SinhViens).FirstOrDefaultAsync(k => k.Id == id);
        if (khoa == null) return NotFound();
        if (khoa.SinhViens.Count > 0)
        {
            if (Request.IsAjaxRequest())
            {
                return Conflict(new { message = "Không thể xóa khoa đang có sinh viên." });
            }

            TempData["ErrorMessage"] = "Không thể xóa khoa đang có sinh viên.";
            return RedirectToAction(nameof(Index));
        }
        _context.Khoas.Remove(khoa);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã xóa khoa.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

        return RedirectToAction(nameof(Index));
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
}
