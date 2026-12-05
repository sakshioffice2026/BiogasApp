using System.Security.Claims;
using BiogasApp.Model;
using BiogasApp.Database.Enums;
using BiogasApp.Model.ViewModel;
using BiogasApp.Repositories.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

public class AccountController : Controller
{
    public const string TenantIdClaim = "TenantId";
    public const string TenantNameClaim = "TenantName";
    public const string ModulesClaim = "Modules";

    private readonly IAccount _accounts;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IAccount accounts, ILogger<AccountController> logger)
    {
        _accounts = accounts;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLanding(
                User.FindFirstValue(ClaimTypes.Role),
                (AppModule)(int.TryParse(User.FindFirstValue(ModulesClaim), out var m) ? m : 0));
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _accounts.ValidateCredentialsAsync(model.Email, model.Password, cancellationToken);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        await SignInAsync(user, model.RememberMe);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToLanding(user.RoleName, user.Modules);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLanding(
                User.FindFirstValue(ClaimTypes.Role),
                (AppModule)(int.TryParse(User.FindFirstValue(ModulesClaim), out var m) ? m : 0));
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _accounts.EmailExistsAsync(model.Email, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Email), "This email is already registered.");
            return View(model);
        }

        var user = await _accounts.RegisterAsync(model, cancellationToken);
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Registration failed. The email or company name is already in use.");
            return View(model);
        }

        await SignInAsync(user, false);
        TempData["Success"] = "Account created.";
        return RedirectToLanding(user.RoleName, user.Modules);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var user = await _accounts.GetByIdAsync(userId.Value, cancellationToken);
        if (user == null)
        {
            return NotFound();
        }

        return View(user);
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = GetUserId();
        if (userId == null)
        {
            return Challenge();
        }

        var changed = await _accounts.ChangePasswordAsync(
            userId.Value,
            model.CurrentPassword,
            model.NewPassword,
            cancellationToken);

        if (!changed)
        {
            _logger.LogWarning("Password change rejected for user {UserId}", userId);
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private Guid? GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private async Task SignInAsync(AppUserModel user, bool persistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.RoleName),
            new(TenantIdClaim, user.TenantId.ToString()),
            new(TenantNameClaim, user.TenantName),
            new(ModulesClaim, ((int)(user.RoleName == "SuperAdmin" ? AppModule.All : user.Modules)).ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = persistent,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(persistent ? 24 * 14 : 8)
            });
    }

    private IActionResult RedirectToLanding(string? role, AppModule modules)
    {
        var hasBiogas = modules.HasFlag(AppModule.Biogas);
        var hasEpc = modules.HasFlag(AppModule.Epc);

        if (role == "SalesPerson")
        {
            return hasBiogas
                ? RedirectToAction("Index", "Enquiry")
                : RedirectToAction("Index", "Enquiry", new { area = "Epc" });
        }

        if (!hasBiogas && hasEpc)
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Epc" });
        }


        return RedirectToAction("Index", "Project");
    }
}