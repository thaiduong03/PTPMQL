using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.Services.Permissions;
using DemoMVC.ViewModels;
using DemoMVC.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class PermissionController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IPermissionService _permissionService;

    public PermissionController(ApplicationDbContext context, IPermissionService permissionService)
    {
        _context = context;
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

        ViewBag.TotalPermissions = await _context.Permissions.CountAsync();
        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var model = await BuildModelAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, List<int>? permissionIds)
    {
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Id == id);
        if (role == null) return NotFound();

        if (string.Equals(role.Name, IdentityDataSeeder.AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            const string adminMessage = "Role Admin luôn có toàn quyền, không cần phân quyền.";
            if (Request.IsAjaxRequest())
                return Conflict(new { message = adminMessage });

            TempData["ErrorMessage"] = adminMessage;
            return RedirectToAction(nameof(Edit), new { id });
        }

        var requested = (permissionIds ?? new List<int>()).ToHashSet();
        var validIds = await _context.Permissions
            .Where(p => requested.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();
        var current = await _context.RolePermissions
            .Where(rp => rp.RoleId == id)
            .ToListAsync();

        _context.RolePermissions.RemoveRange(current.Where(rp => !validIds.Contains(rp.PermissionId)));
        var currentIds = current.Select(rp => rp.PermissionId).ToHashSet();
        _context.RolePermissions.AddRange(validIds
            .Where(pid => !currentIds.Contains(pid))
            .Select(pid => new RolePermission { RoleId = id, PermissionId = pid }));
        await _context.SaveChangesAsync();
        _permissionService.InvalidateCache();

        var message = $"Đã lưu {validIds.Count} quyền cho role {role.Name}.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message });

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Edit), new { id });
    }

    private async Task<RolePermissionsViewModel?> BuildModelAsync(string roleId)
    {
        var role = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roleId);
        if (role == null) return null;

        var granted = (await _context.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Select(rp => rp.PermissionId)
                .ToListAsync())
            .ToHashSet();
        var permissions = await _context.Permissions
            .AsNoTracking()
            .OrderBy(p => p.ControllerName)
            .ThenBy(p => p.ActionName)
            .ToListAsync();

        return new RolePermissionsViewModel
        {
            RoleId = role.Id,
            RoleName = role.Name!,
            IsAdmin = string.Equals(role.Name, IdentityDataSeeder.AdminRole, StringComparison.OrdinalIgnoreCase),
            Groups = permissions
                .GroupBy(p => p.ControllerName)
                .Select(g => new PermissionGroup
                {
                    ControllerName = g.Key,
                    Actions = g.Select(p => new PermissionOption
                    {
                        PermissionId = p.Id,
                        ActionName = p.ActionName,
                        Selected = granted.Contains(p.Id)
                    }).ToList()
                })
                .ToList()
        };
    }
}
