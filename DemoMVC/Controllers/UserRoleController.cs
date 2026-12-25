using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using DemoMVC.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Controllers;

public class UserRoleController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UserRoleController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IActionResult> Index(string? searchTerm, int page = 1)
    {
        searchTerm = searchTerm?.Trim();
        var query = _context.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            query = query.Where(u =>
                u.Email!.Contains(searchTerm) ||
                (u.HoTen != null && u.HoTen.Contains(searchTerm)));
        }

        var totalCount = await query.CountAsync();
        var pageSize = PagedResult<UserRoleListItem>.DefaultPageSize;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var users = await query
            .OrderBy(u => u.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.HoTen,
                u.EmailConfirmed,
                Roles = _context.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name!)
                    .OrderBy(name => name)
                    .ToList()
            })
            .ToListAsync();
        var result = new PagedResult<UserRoleListItem>
        {
            Items = users.Select(u => new UserRoleListItem
            {
                Id = u.Id,
                Email = u.Email ?? "",
                HoTen = u.HoTen,
                EmailConfirmed = u.EmailConfirmed,
                Roles = u.Roles
            }).ToList(),
            PageNumber = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            SearchTerm = searchTerm
        };

        return Request.IsAjaxRequest()
            ? PartialView("_UserRoleResults", result)
            : View(result);
    }

    [HttpGet]
    public async Task<IActionResult> AssignRoles(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var model = await BuildModelAsync(user, await _userManager.GetRolesAsync(user));
        return Request.IsAjaxRequest()
            ? PartialView("_AssignRolesModal", model)
            : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRoles(string id, List<string>? selectedRoles)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var allRoles = await _roleManager.Roles.Select(r => r.Name!).ToListAsync();
        var requested = (selectedRoles ?? new List<string>())
            .Where(name => allRoles.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var current = await _userManager.GetRolesAsync(user);

        // Không cho người dùng tự gỡ role Admin của chính mình để tránh mất quyền quản trị.
        var isSelf = user.Id == _userManager.GetUserId(User);
        if (isSelf &&
            current.Contains(IdentityDataSeeder.AdminRole, StringComparer.OrdinalIgnoreCase) &&
            !requested.Contains(IdentityDataSeeder.AdminRole, StringComparer.OrdinalIgnoreCase))
        {
            requested.Add(IdentityDataSeeder.AdminRole);
        }

        var toRemove = current.Where(r => !requested.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList();
        var toAdd = requested.Where(r => !current.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList();

        var errors = new List<string>();
        if (toRemove.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, toRemove);
            errors.AddRange(removeResult.Errors.Select(e => e.Description));
        }

        if (toAdd.Count > 0 && errors.Count == 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, toAdd);
            errors.AddRange(addResult.Errors.Select(e => e.Description));
        }

        if (errors.Count > 0)
        {
            foreach (var error in errors)
                ModelState.AddModelError(string.Empty, error);

            var model = await BuildModelAsync(user, requested);
            return Request.IsAjaxRequest()
                ? PartialView("_AssignRolesModal", model)
                : View(model);
        }

        TempData["SuccessMessage"] = $"Đã cập nhật role cho {user.Email}.";
        if (Request.IsAjaxRequest())
            return Json(new { success = true, message = TempData["SuccessMessage"] });

        return RedirectToAction(nameof(Index));
    }

    private async Task<AssignRolesViewModel> BuildModelAsync(ApplicationUser user, IEnumerable<string> selected)
    {
        var selectedSet = selected.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var isSelf = user.Id == _userManager.GetUserId(User);
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();

        return new AssignRolesViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? "",
            HoTen = user.HoTen,
            Roles = roles.Select(name => new RoleOption
            {
                Name = name,
                Selected = selectedSet.Contains(name),
                Locked = isSelf &&
                         selectedSet.Contains(name) &&
                         string.Equals(name, IdentityDataSeeder.AdminRole, StringComparison.OrdinalIgnoreCase)
            }).ToList()
        };
    }
}
