using DemoMVC.Data;
using DemoMVC.Services.Permissions;
using DemoMVC.ViewModels;
using DemoMVC.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class RoleController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IPermissionService _permissionService;

    public RoleController(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager,
        IPermissionService permissionService)
    {
        _context = context;
        _roleManager = roleManager;
        _permissionService = permissionService;
    }

    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        searchTerm = searchTerm?.Trim();
        var query = _context.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(r => r.Name!.Contains(searchTerm));
        }

        var totalCount = await query.CountAsync();
        var pageSize = PagedResult<RoleListItem>.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var roles = await query
            .OrderBy(r => r.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RoleListItem
            {
                Id = r.Id,
                Name = r.Name!,
                UserCount = _context.UserRoles.Count(ur => ur.RoleId == r.Id),
                PermissionCount = _context.RolePermissions.Count(rp => rp.RoleId == r.Id),
                IsAdmin = r.NormalizedName == IdentityDataSeeder.AdminRole.ToUpper()
            })
            .ToListAsync();
        var result = new PagedResult<RoleListItem>
        {
            Items = roles,
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            SearchTerm = searchTerm
        };

        return Request.IsAjaxRequest()
            ? PartialView("_RoleResults", result)
            : View(result);
    }

    [HttpGet]
    public IActionResult Create() =>
        Request.IsAjaxRequest() ? PartialView("_CreateModal", new RoleViewModel()) : View(new RoleViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleViewModel model)
    {
        model.Name = model.Name?.Trim() ?? "";
        if (ModelState.IsValid && await _roleManager.RoleExistsAsync(model.Name))
            ModelState.AddModelError(nameof(model.Name), "Role này đã tồn tại.");

        if (ModelState.IsValid)
        {
            var result = await _roleManager.CreateAsync(new IdentityRole(model.Name));
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = $"Đã thêm role {model.Name}.";
                if (Request.IsAjaxRequest())
                    return Json(new { success = true, message = TempData["SuccessMessage"] });

                return RedirectToAction(nameof(Index));
            }

            AddErrors(result);
        }

        return Request.IsAjaxRequest() ? PartialView("_CreateModal", model) : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null) return NotFound();

        var model = new RoleViewModel { Id = role.Id, Name = role.Name! };
        if (IsAdminRole(role))
            ModelState.AddModelError(string.Empty, "Không thể đổi tên role Admin.");

        return Request.IsAjaxRequest() ? PartialView("_EditModal", model) : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, RoleViewModel model)
    {
        if (id != model.Id) return NotFound();

        var role = await _roleManager.FindByIdAsync(id);
        if (role == null) return NotFound();

        model.Name = model.Name?.Trim() ?? "";
        if (IsAdminRole(role))
            ModelState.AddModelError(string.Empty, "Không thể đổi tên role Admin.");
        else if (ModelState.IsValid)
        {
            var existing = await _roleManager.FindByNameAsync(model.Name);
            if (existing != null && existing.Id != role.Id)
                ModelState.AddModelError(nameof(model.Name), "Role này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            role.Name = model.Name;
            var result = await _roleManager.UpdateAsync(role);
            if (result.Succeeded)
            {
                _permissionService.InvalidateCache();
                TempData["SuccessMessage"] = "Đã cập nhật role.";
                if (Request.IsAjaxRequest())
                    return Json(new { success = true, message = TempData["SuccessMessage"] });

                return RedirectToAction(nameof(Index));
            }

            AddErrors(result);
        }

        return Request.IsAjaxRequest() ? PartialView("_EditModal", model) : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string id)
    {
        var item = await _context.Roles
            .Where(r => r.Id == id)
            .Select(r => new RoleListItem
            {
                Id = r.Id,
                Name = r.Name!,
                UserCount = _context.UserRoles.Count(ur => ur.RoleId == r.Id),
                PermissionCount = _context.RolePermissions.Count(rp => rp.RoleId == r.Id),
                IsAdmin = r.NormalizedName == IdentityDataSeeder.AdminRole.ToUpper()
            })
            .FirstOrDefaultAsync();
        if (item == null) return NotFound();

        return Request.IsAjaxRequest() ? PartialView("_DeleteModal", item) : View(item);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null) return NotFound();

        if (IsAdminRole(role))
        {
            const string message = "Không thể xóa role Admin.";
            if (Request.IsAjaxRequest())
                return Conflict(new { message });

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            var message = string.Join(" ", result.Errors.Select(e => e.Description));
            if (Request.IsAjaxRequest())
                return Conflict(new { message });

            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }

        _permissionService.InvalidateCache();
        TempData["SuccessMessage"] = $"Đã xóa role {role.Name}.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

        return RedirectToAction(nameof(Index));
    }

    private static bool IsAdminRole(IdentityRole role) =>
        string.Equals(role.Name, IdentityDataSeeder.AdminRole, StringComparison.OrdinalIgnoreCase);

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
