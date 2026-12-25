using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

/// <summary>Một action MVC được quét tự động và có thể cấp cho role.</summary>
public class Permission
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string ControllerName { get; set; } = "";

    [Required]
    [StringLength(100)]
    public string ActionName { get; set; } = "";

    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
