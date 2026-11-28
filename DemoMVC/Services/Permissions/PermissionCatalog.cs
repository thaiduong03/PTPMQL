using DemoMVC.Data;
using DemoMVC.Filters;
using DemoMVC.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services.Permissions;

public sealed record PermissionKey(string ControllerName, string ActionName)
{
    public override string ToString() => $"{ControllerName}.{ActionName}";
}

/// <summary>
/// Quét toàn bộ controller/action MVC của ứng dụng để lập danh mục quyền.
/// GET và POST cùng tên action được gộp thành một quyền.
/// </summary>
public class PermissionCatalog
{
    private readonly IActionDescriptorCollectionProvider _actionProvider;

    public PermissionCatalog(IActionDescriptorCollectionProvider actionProvider) =>
        _actionProvider = actionProvider;

    public IReadOnlyList<PermissionKey> GetSecuredActions() =>
        _actionProvider.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Where(RequiresPermission)
            .Select(a => new PermissionKey(a.ControllerName, a.ActionName))
            .Distinct()
            .OrderBy(k => k.ControllerName)
            .ThenBy(k => k.ActionName)
            .ToList();

    public static bool RequiresPermission(ControllerActionDescriptor action) =>
        !action.EndpointMetadata.Any(m => m is IAllowAnonymous or AuthenticatedOnlyAttribute);

    /// <summary>Đồng bộ bảng Permissions với danh sách action quét được.</summary>
    public static async Task SynchronizeAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<PermissionCatalog>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(PermissionCatalog));

        var scanned = catalog.GetSecuredActions().ToHashSet();
        var stored = await context.Permissions.ToListAsync();

        var removed = stored
            .Where(p => !scanned.Contains(new PermissionKey(p.ControllerName, p.ActionName)))
            .ToList();
        context.Permissions.RemoveRange(removed);

        var storedKeys = stored.Select(p => new PermissionKey(p.ControllerName, p.ActionName)).ToHashSet();
        var added = scanned.Where(k => !storedKeys.Contains(k)).ToList();
        context.Permissions.AddRange(added.Select(k => new Permission
        {
            ControllerName = k.ControllerName,
            ActionName = k.ActionName
        }));

        if (removed.Count > 0 || added.Count > 0)
        {
            await context.SaveChangesAsync();
            logger.LogInformation("Permission catalog synchronized: {Added} added, {Removed} removed.", added.Count, removed.Count);
        }
    }
}
