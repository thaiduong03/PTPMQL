using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.Services.Import;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class SinhVienController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly MaSinhVienGenerator _maSinhVienGenerator;
    private readonly SinhVienImporter _importer;
    private readonly ImportWorkflow _importWorkflow;

    public SinhVienController(
        ApplicationDbContext context,
        MaSinhVienGenerator maSinhVienGenerator,
        SinhVienImporter importer,
        ImportWorkflow importWorkflow)
    {
        _context = context;
        _maSinhVienGenerator = maSinhVienGenerator;
        _importer = importer;
        _importWorkflow = importWorkflow;
    }

    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        searchTerm = searchTerm?.Trim();
        var query = _context.SinhViens
            .Include(s => s.Khoa)
            .AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(s =>
                s.MaSinhVien.Contains(searchTerm) ||
                s.HoTen.Contains(searchTerm) ||
                (s.Khoa != null && s.Khoa.TenKhoa.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();
        var pageSize = PagedResult<SinhVien>.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var sinhViens = await query
            .OrderBy(s => s.MaSinhVien)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
        var result = new PagedResult<SinhVien>
        {
            Items = sinhViens,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            SearchTerm = searchTerm
        };

        return Request.IsAjaxRequest()
            ? PartialView("_SinhVienResults", result)
            : View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadKhoas();
        var sinhVien = new SinhVien { NamNhapHoc = DateTime.Today.Year };
        return Request.IsAjaxRequest()
            ? PartialView("_CreateModal", sinhVien)
            : View(sinhVien);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SinhVien sinhVien)
    {
        // The key is generated below and is intentionally absent from the create form.
        ModelState.Remove(nameof(sinhVien.MaSinhVien));

        if (sinhVien.NamNhapHoc > DateTime.Today.Year)
            ModelState.AddModelError(nameof(sinhVien.NamNhapHoc), "Năm nhập học không được lớn hơn năm hiện tại.");

        if (!await _context.Khoas.AnyAsync(k => k.Id == sinhVien.KhoaId))
            ModelState.AddModelError(nameof(sinhVien.KhoaId), "Khoa được chọn không tồn tại.");
        if (ModelState.IsValid)
        {
            var maSinhVien = await _maSinhVienGenerator.NextAsync(sinhVien.NamNhapHoc, sinhVien.MaHeDaoTao, sinhVien.MaNganh);
            if (maSinhVien == null)
                ModelState.AddModelError(string.Empty, "Đã hết số thứ tự sinh viên cho tổ hợp năm, hệ đào tạo và ngành này.");
            else
            {
                sinhVien.MaSinhVien = maSinhVien;
                _context.SinhViens.Add(sinhVien);
                try
                {
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Đã thêm sinh viên với mã {sinhVien.MaSinhVien}.";
                    if (Request.IsAjaxRequest())
                        return Json(new { success = true, message = TempData["SuccessMessage"] });

                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException exception)
                {
                    var isDuplicateCode = exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
                    var errorMessage = isDuplicateCode
                        ? "Mã sinh viên vừa được cấp đã tồn tại. Vui lòng gửi lại biểu mẫu để cấp mã khác."
                        : "Không thể lưu sinh viên. Vui lòng thử lại.";
                    ModelState.AddModelError(string.Empty, errorMessage);
                }
            }
        }
        await LoadKhoas(sinhVien.KhoaId);
        return Request.IsAjaxRequest()
            ? PartialView("_CreateModal", sinhVien)
            : View(sinhVien);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var sinhVien = await _context.SinhViens.FindAsync(id);
        if (sinhVien == null) return NotFound();
        await LoadKhoas(sinhVien.KhoaId);
        return Request.IsAjaxRequest()
            ? PartialView("_EditModal", sinhVien)
            : View(sinhVien);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, SinhVien sinhVien)
    {
        if (id != sinhVien.MaSinhVien) return NotFound();

        var existingSinhVien = await _context.SinhViens.FindAsync(id);
        if (existingSinhVien == null) return NotFound();

        // Immutable student identifiers are always taken from the database.
        sinhVien.MaSinhVien = existingSinhVien.MaSinhVien;
        sinhVien.NamNhapHoc = existingSinhVien.NamNhapHoc;
        sinhVien.MaHeDaoTao = existingSinhVien.MaHeDaoTao;
        sinhVien.MaNganh = existingSinhVien.MaNganh;

        if (!await _context.Khoas.AnyAsync(k => k.Id == sinhVien.KhoaId))
            ModelState.AddModelError(nameof(sinhVien.KhoaId), "Khoa được chọn không tồn tại.");
        if (!ModelState.IsValid)
        {
            await LoadKhoas(sinhVien.KhoaId);
            return Request.IsAjaxRequest()
                ? PartialView("_EditModal", sinhVien)
                : View(sinhVien);
        }

        existingSinhVien.HoTen = sinhVien.HoTen;
        existingSinhVien.KhoaId = sinhVien.KhoaId;
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã cập nhật thông tin sinh viên.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        var sinhVien = await _context.SinhViens.Include(s => s.Khoa).FirstOrDefaultAsync(s => s.MaSinhVien == id);
        if (sinhVien == null) return NotFound();

        return Request.IsAjaxRequest()
            ? PartialView("_DeleteModal", sinhVien)
            : View(sinhVien);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var sinhVien = await _context.SinhViens.FindAsync(id);
        if (sinhVien == null) return NotFound();
        _context.SinhViens.Remove(sinhVien);
        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Đã xóa sinh viên.";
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

    private async Task LoadKhoas(int? selectedId = null) =>
        ViewBag.KhoaId = new SelectList(await _context.Khoas.OrderBy(k => k.TenKhoa).ToListAsync(), "Id", "TenKhoa", selectedId);
}
