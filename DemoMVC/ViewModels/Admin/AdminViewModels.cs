using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels.Admin;

public class RoleViewModel
{
    public string? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên role")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Tên role phải có từ {2} đến {1} ký tự")]
    // Dải À-ỹ gồm chữ có dấu tiếng Việt; dùng cú pháp mà cả .NET và JavaScript đều hiểu.
    [RegularExpression(@"^[A-Za-z0-9À-ỹ _\-]+$",ErrorMessage = "Tên role chỉ gồm chữ, số, khoảng trắng, gạch ngang và gạch dưới")]
    [Display(Name = "Tên role")]
    public string Name { get; set; } = "";
}

public class RoleListItem
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int UserCount { get; init; }
    public int PermissionCount { get; init; }
    public bool IsAdmin { get; init; }
}

public class UserRoleListItem
{
    public string Id { get; init; } = "";
    public string Email { get; init; } = "";
    public string? HoTen { get; init; }
    public bool EmailConfirmed { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}

public class AssignRolesViewModel
{
    public string UserId { get; set; } = "";
    public string Email { get; set; } = "";
    public string? HoTen { get; set; }
    public List<RoleOption> Roles { get; set; } = new();
}

public class RoleOption
{
    public string Name { get; set; } = "";
    public bool Selected { get; set; }
    public bool Locked { get; set; }
}

public class RolePermissionsViewModel
{
    public string RoleId { get; set; } = "";
    public string RoleName { get; set; } = "";
    public bool IsAdmin { get; set; }
    public IReadOnlyList<PermissionGroup> Groups { get; set; } = Array.Empty<PermissionGroup>();
}

public class PermissionGroup
{
    public string ControllerName { get; init; } = "";
    public IReadOnlyList<PermissionOption> Actions { get; init; } = Array.Empty<PermissionOption>();
}

public class PermissionOption
{
    public int PermissionId { get; init; }
    public string ActionName { get; init; } = "";
    public bool Selected { get; init; }
}
