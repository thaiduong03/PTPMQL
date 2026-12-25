using System.Security.Claims;
using DemoMVC.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace DemoMVC.Services.Permissions;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(ClaimsPrincipal user, string controllerName, string actionName);
    void InvalidateCache();
}

public class PermissionService : IPermissionService
{
    // Tăng version để vô hiệu hóa toàn bộ cache quyền khi phân quyền thay đổi.
    private static int _cacheVersion;

    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public PermissionService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string controllerName, string actionName)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (user.IsInRole(IdentityDataSeeder.AdminRole))
        {
            return true;
        }

        var key = new PermissionKey(controllerName, actionName).ToString();
        foreach (var roleName in user.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct())
        {
            var permissions = await GetRolePermissionsAsync(roleName);
            if (permissions.Contains(key))
            {
                return true;
            }
        }

        return false;
    }

    public void InvalidateCache() => Interlocked.Increment(ref _cacheVersion);

    private async Task<HashSet<string>> GetRolePermissionsAsync(string roleName)
    {
        var normalizedName = roleName.ToUpperInvariant();
        var cacheKey = $"permissions:{Volatile.Read(ref _cacheVersion)}:{normalizedName}";
        if (_cache.TryGetValue(cacheKey, out HashSet<string>? cached) && cached != null)
        {
            return cached;
        }

        var permissions = (await _context.RolePermissions
                .AsNoTracking()
                .Where(rp => rp.Role!.NormalizedName == normalizedName)
                .Select(rp => rp.Permission!.ControllerName + "." + rp.Permission.ActionName)
                .ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _cache.Set(cacheKey, permissions, TimeSpan.FromMinutes(10));
        return permissions;
    }
}
