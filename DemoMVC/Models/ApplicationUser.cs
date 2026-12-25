using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(150)]
    [Display(Name = "Họ và tên")]
    public string? HoTen { get; set; }
}
