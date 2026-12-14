using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace GlobalIdentityService.Controllers;

[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthorizationController : Controller
{
    private const string CookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    private const string ServerScheme = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;
    private readonly OAuthAuthorizationService _authorizationService;

    public AuthorizationController(OAuthAuthorizationService authorizationService)
    {
        _authorizationService = authorizationService;
    }

    [HttpGet("~/connect/authorize")]
    public async Task<IActionResult> Authorize(CancellationToken cancellationToken)
    {
        var request = GetRequest();
        var api = await _authorizationService.ValidateRequestAsync(request, cancellationToken);
        var cookie = await HttpContext.AuthenticateAsync(CookieScheme);

        if (!cookie.Succeeded || cookie.Principal is null)
            return RedirectToLogin(request);

        var principal = await _authorizationService.CreatePrincipalAsync(cookie.Principal, request, api, cancellationToken);

        if (principal is null)
        {
            await HttpContext.SignOutAsync(CookieScheme);
            throw new OAuthException(Errors.AccessDenied, "Account unavailable.");
        }

        return SignIn(principal, ServerScheme);
    }

    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Exchange( CancellationToken cancellationToken)
    {
        var request = GetRequest();

        if (!request.IsAuthorizationCodeGrantType() && !request.IsRefreshTokenGrantType())
            throw new OAuthException(Errors.UnsupportedGrantType, "Unsupported grant type.");

        var result = await HttpContext.AuthenticateAsync(ServerScheme);

        if (!result.Succeeded || result.Principal is null)
            throw new OAuthException(Errors.InvalidGrant, "Invalid code or refresh token.");

        await _authorizationService.ValidateGrantAsync(request, result.Principal, cancellationToken);

        return SignIn(result.Principal, ServerScheme);
    }

    private IActionResult RedirectToLogin(OpenIddictRequest request)
    {
        if (request.HasPromptValue(PromptValues.None))
            throw new OAuthException(Errors.LoginRequired, "Sign-in required.");

        var properties = new AuthenticationProperties
        {
            RedirectUri = Request.GetEncodedPathAndQuery()
        };

        return Challenge(properties, CookieScheme);
    }

    private OpenIddictRequest GetRequest() => HttpContext.GetOpenIddictServerRequest()
        ?? throw new InvalidOperationException("OpenIddict request is missing.");
}