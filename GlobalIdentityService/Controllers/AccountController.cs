using System.Globalization;
using System.Security.Claims;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GlobalIdentityService.Controllers;

[Route("account")]
[ApiExplorerSettings(IgnoreApi = true)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountController : Controller
{
    private readonly CredentialsService _credentialsService;

    public AccountController(CredentialsService credentialsService)
    {
        _credentialsService = credentialsService;
    }

    [AllowAnonymous]
    [HttpGet("login")]
    public IActionResult Login([FromQuery] string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewData["SignedIn"] = User.Identity?.IsAuthenticated == true && ViewData["ReturnUrl"] is null;
        return View();
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromForm] LoginRequest loginRequest,
        [FromForm] string? returnUrl, CancellationToken cancellationToken)
    {
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        ViewData["Login"] = loginRequest?.Login;
        ViewData["RememberMe"] = loginRequest?.RememberMe ?? false;

        if (loginRequest is null || string.IsNullOrWhiteSpace(loginRequest.Login) || string.IsNullOrEmpty(loginRequest.Password))
        {
            ViewData["LoginError"] = "Введите логин и пароль.";
            return View();
        }

        if (!ModelState.IsValid)
        {
            ViewData["LoginError"] = "Проверьте введённые данные.";
            return View();
        }

        try
        {
            var user = await _credentialsService.ValidateCredentialsAsync(loginRequest, cancellationToken);
            var claims = new[] { new Claim("sub", user.Id.ToString(CultureInfo.InvariantCulture)) };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var properties = new AuthenticationProperties { IsPersistent = loginRequest.RememberMe };
            if (loginRequest.RememberMe)
                properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity), properties);
        }
        catch (InvalidLoginException)
        {
            ViewData["LoginError"] = "Неверный логин или пароль.";
            return View();
        }

        if (Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction(nameof(Login));
    }
}
