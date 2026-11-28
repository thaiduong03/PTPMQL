using DemoMVC.Controllers;
using DemoMVC.Services.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DemoMVC.Filters;

/// <summary>
/// Filter toàn cục kiểm tra quyền động: mỗi action (trừ AllowAnonymous và
/// AuthenticatedOnly) chỉ được chạy khi một role của người dùng được cấp quyền đó.
/// Role Admin có toàn quyền.
/// </summary>
public class PermissionAuthorizationFilter : IAsyncAuthorizationFilter
{
    private readonly IPermissionService _permissionService;

    public PermissionAuthorizationFilter(IPermissionService permissionService) =>
        _permissionService = permissionService;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor action)
        {
            return;
        }

        if (action.EndpointMetadata.Any(m => m is IAllowAnonymous))
        {
            return;
        }

        var request = context.HttpContext.Request;
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = request.IsAjaxRequest()
                ? new JsonResult(new { message = "Phiên đăng nhập đã hết. Vui lòng đăng nhập lại." })
                {
                    StatusCode = StatusCodes.Status401Unauthorized
                }
                : new ChallengeResult();
            return;
        }

        if (action.EndpointMetadata.Any(m => m is AuthenticatedOnlyAttribute))
        {
            return;
        }

        if (await _permissionService.HasPermissionAsync(user, action.ControllerName, action.ActionName))
        {
            return;
        }

        context.Result = request.IsAjaxRequest()
            ? new JsonResult(new { message = "Bạn không có quyền thực hiện chức năng này." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            }
            : new ForbidResult();
    }
}
