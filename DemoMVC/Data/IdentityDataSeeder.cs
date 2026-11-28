using DemoMVC.Models;
using Microsoft.AspNetCore.Identity;

namespace DemoMVC.Data;

public static class IdentityDataSeeder
{
    public const string AdminRole = "Admin";

    /// <summary>
    /// Tạo role Admin và tài khoản admin mặc định. Email và mật khẩu admin đọc từ
    /// cấu hình AdminAccount:Email / AdminAccount:Password (dotnet user-secrets).
    /// </summary>
    public static async Task EnsureSeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentityDataSeeder));

        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(AdminRole));
            ThrowIfFailed(roleResult, "tạo role Admin");
            logger.LogInformation("Created the {Role} role.", AdminRole);
        }

        var email = configuration["AdminAccount:Email"];
        var password = configuration["AdminAccount:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("AdminAccount:Email or AdminAccount:Password is not configured; skipping the default admin account.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                HoTen = configuration["AdminAccount:HoTen"] ?? "Quản trị viên"
            };
            ThrowIfFailed(await userManager.CreateAsync(admin, password), "tạo tài khoản admin");
            logger.LogInformation("Created the default admin account.");
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
        {
            ThrowIfFailed(await userManager.AddToRoleAsync(admin, AdminRole), "gán role Admin");
        }
    }

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Không thể {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }
}
