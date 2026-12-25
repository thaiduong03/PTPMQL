using DemoMVC.Data;
using DemoMVC.Filters;
using DemoMVC.Models;
using DemoMVC.Services;
using DemoMVC.Services.Email;
using DemoMVC.Services.Import;
using DemoMVC.Services.Permissions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Kết nối Entity Framework Core với SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity dùng chung ApplicationDbContext
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.SignIn.RequireConfirmedEmail = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Role thay đổi sẽ có hiệu lực với phiên đăng nhập hiện tại sau tối đa 1 phút.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// Gửi email qua SMTP; thông tin đăng nhập SMTP lưu bằng dotnet user-secrets.
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection(SmtpOptions.SectionName));
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

// Phân quyền động theo controller/action
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PermissionCatalog>();
builder.Services.AddScoped<IPermissionService, PermissionService>();

// Sinh mã sinh viên và import Excel
builder.Services.AddScoped<MaSinhVienGenerator>();
builder.Services.AddSingleton<ImportFileStore>();
builder.Services.AddScoped<ImportWorkflow>();
builder.Services.AddScoped<KhoaImporter>();
builder.Services.AddScoped<SinhVienImporter>();
builder.Services.AddScoped<ProductImporter>();

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add<PermissionAuthorizationFilter>());

var app = builder.Build();

await StudentDataSeeder.EnsureSeedBatchAsync(app.Services);
await IdentityDataSeeder.EnsureSeedAsync(app.Services);
await PermissionCatalog.SynchronizeAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
