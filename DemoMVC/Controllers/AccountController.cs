using System.Text;
using System.Text.Encodings.Web;
using DemoMVC.Models;
using DemoMVC.Services.Email;
using DemoMVC.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace DemoMVC.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailSender emailSender,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailSender = emailSender;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            HoTen = model.HoTen.Trim()
        };
        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        _logger.LogInformation("A new account was registered.");
        var sent = await SendConfirmationEmailAsync(user);
        TempData[sent ? "SuccessMessage" : "ErrorMessage"] = sent
            ? "Đăng ký thành công. Vui lòng kiểm tra email để xác thực tài khoản trước khi đăng nhập."
            : "Đăng ký thành công nhưng chưa gửi được email xác thực. Vui lòng dùng chức năng gửi lại email xác thực.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : Url.Action("Index", "Home")!);
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau.");
        }
        else if (result.IsNotAllowed && !await _userManager.IsEmailConfirmedAsync(user))
        {
            ViewBag.ShowResendConfirmation = true;
            ModelState.AddModelError(string.Empty, "Tài khoản chưa được xác thực email. Vui lòng kiểm tra hộp thư.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["SuccessMessage"] = "Bạn đã đăng xuất.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
        {
            return RedirectToAction("Index", "Home");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        IdentityResult result;
        try
        {
            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            result = await _userManager.ConfirmEmailAsync(user, token);
        }
        catch (FormatException)
        {
            result = IdentityResult.Failed();
        }

        ViewBag.Succeeded = result.Succeeded;
        return View();
    }

    [HttpGet]
    public IActionResult ResendConfirmation() => View(new EmailViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendConfirmation(EmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user != null && !await _userManager.IsEmailConfirmedAsync(user))
        {
            if (!await SendConfirmationEmailAsync(user))
            {
                ModelState.AddModelError(string.Empty, "Không gửi được email. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        // Không tiết lộ email có tồn tại hay không.
        TempData["SuccessMessage"] = "Nếu email đã đăng ký và chưa xác thực, chúng tôi đã gửi lại email xác thực.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View(new EmailViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(EmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user != null && await _userManager.IsEmailConfirmedAsync(user))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Action(nameof(ResetPassword), "Account", new { code, email = user.Email }, Request.Scheme)!;
            var sent = await TrySendEmailAsync(
                user.Email!,
                "Đặt lại mật khẩu DemoMVC",
                $"<p>Xin chào {HtmlEncoder.Default.Encode(user.HoTen ?? user.Email!)},</p>" +
                $"<p>Bấm vào liên kết sau để đặt lại mật khẩu: <a href=\"{HtmlEncoder.Default.Encode(link)}\">Đặt lại mật khẩu</a>.</p>" +
                "<p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p>");
            if (!sent)
            {
                ModelState.AddModelError(string.Empty, "Không gửi được email. Vui lòng thử lại sau.");
                return View(model);
            }
        }

        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    public IActionResult ResetPassword(string? code, string? email)
    {
        if (string.IsNullOrEmpty(code))
        {
            return BadRequest("Thiếu mã đặt lại mật khẩu.");
        }

        return View(new ResetPasswordViewModel { Code = code, Email = email ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user != null)
        {
            IdentityResult result;
            try
            {
                var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Code));
                result = await _userManager.ResetPasswordAsync(user, token, model.Password);
            }
            catch (FormatException)
            {
                result = IdentityResult.Failed(new IdentityError { Description = "Liên kết đặt lại mật khẩu không hợp lệ." });
            }

            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }
        }

        TempData["SuccessMessage"] = "Mật khẩu đã được đặt lại. Vui lòng đăng nhập.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task<bool> SendConfirmationEmailAsync(ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code }, Request.Scheme)!;
        return await TrySendEmailAsync(
            user.Email!,
            "Xác thực tài khoản DemoMVC",
            $"<p>Xin chào {HtmlEncoder.Default.Encode(user.HoTen ?? user.Email!)},</p>" +
            $"<p>Bấm vào liên kết sau để xác thực tài khoản: <a href=\"{HtmlEncoder.Default.Encode(link)}\">Xác thực tài khoản</a>.</p>");
    }

    private async Task<bool> TrySendEmailAsync(string email, string subject, string html)
    {
        try
        {
            await _emailSender.SendEmailAsync(email, subject, html);
            return true;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to send email \"{Subject}\".", subject);
            return false;
        }
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
