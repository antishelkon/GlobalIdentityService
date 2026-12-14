using GlobalIdentityService.Configuration;
using GlobalIdentityService.Data;
using GlobalIdentityService.Exceptions;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using System.Globalization;
using System.Security.Claims;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace GlobalIdentityService.Services;

public sealed class OAuthAuthorizationService
{
    private readonly IdentityDbContext _identityDbContext;
    private readonly OAuthClientService _oauthClientService;
    private readonly IOpenIddictApplicationManager _applicationManager;
    private readonly IReadOnlyDictionary<string, OAuthApi> _apis;

    public OAuthAuthorizationService(
        IdentityDbContext identityDbContext,
        OAuthClientService oauthClientService,
        IOpenIddictApplicationManager applicationManager,
        IReadOnlyDictionary<string, OAuthApi> apis)
    {
        _identityDbContext = identityDbContext;
        _oauthClientService = oauthClientService;
        _applicationManager = applicationManager;
        _apis = apis;
    }

    public async Task<OAuthApi> ValidateRequestAsync(OpenIddictRequest request, CancellationToken cancellationToken)
    {
        request.ValidateLoginMode();

        var api = await FindTrustedApiAsync(request.ClientId, cancellationToken);

        if (api is null)
            throw new OAuthException(Errors.AccessDenied, "Client access denied.");

        ValidateScopes(request, api);

        return api;
    }

    public async Task<ClaimsPrincipal?> CreatePrincipalAsync(ClaimsPrincipal user,OpenIddictRequest request,
        OAuthApi api, CancellationToken cancellationToken)
    {
        var subject = user.GetClaim(Claims.Subject);
        if (subject is null || !await IsUserActiveAsync(subject, cancellationToken))
            return null;

        var identity = new ClaimsIdentity("OAuth");
        identity.AddClaim(new Claim(Claims.Subject, subject));

        var principal = new ClaimsPrincipal(identity);

        principal.SetScopes(request.GetScopes());
        principal.SetResources(api.Audience);

        return principal;
    }

    public async Task ValidateGrantAsync(OpenIddictRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var api = await FindTrustedApiAsync(request.ClientId, cancellationToken);
        if (api is null || !principal.HasScope(api.Scope) || !principal.HasResource(api.Audience))
            throw new OAuthException(Errors.InvalidGrant, "Client access revoked.");

        var subject = principal.GetClaim(Claims.Subject);
        if (!await IsUserActiveAsync(subject, cancellationToken))
            throw new OAuthException(Errors.InvalidGrant, "Account unavailable.");

        if (request.IsRefreshTokenGrantType())
            ValidateRefreshScopes(request, principal, api);
    }

    private async Task<OAuthApi?> FindTrustedApiAsync(string? clientId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(clientId))
            return null;

        try
        {
            var application = await _oauthClientService.GetApplicationByClientIdAsync(clientId, cancellationToken);

            if (!application.Enabled)
                return null;

            if (!_apis.TryGetValue(application.Code, out var api))
                return null;

            var client = await _applicationManager.FindByClientIdAsync(clientId, cancellationToken);
            if (client is null)
                return null;

            var isTrusted = await _applicationManager.HasConsentTypeAsync(client,ConsentTypes.Implicit,cancellationToken);
            if (!isTrusted)
                return null;

            var permission = Permissions.Prefixes.Scope + api.Scope;
            var hasPermission = await _applicationManager.HasPermissionAsync(client,permission,cancellationToken);

            return hasPermission ? api : null;
        }
        catch (NotFoundException)
        {
            return null;
        }
        catch (ValidationException)
        {
            return null;
        }
    }

    private async Task<bool> IsUserActiveAsync(string? subject,CancellationToken cancellationToken)
    {
        if (!long.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) || userId <= 0)
            return false;

        var status = await _identityDbContext.Users
            .Where(u => u.Id == userId)
            .Select(u => u.Status)
            .SingleOrDefaultAsync(cancellationToken);

        return string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateScopes(OpenIddictRequest request,OAuthApi api)
    {
        string[] allowedScopes =
        [
            Scopes.OpenId,
            Scopes.OfflineAccess,
            api.Scope
        ];

        var requestedScopes = request.GetScopes();

        if (!request.HasScope(api.Scope) || requestedScopes.Except(allowedScopes).Any())
            throw new OAuthException(Errors.InvalidScope, "Invalid API scope.");
    }

    private static void ValidateRefreshScopes(OpenIddictRequest request, ClaimsPrincipal principal, OAuthApi api)
    {
        if (request.Scope is null)
            return;

        var requestedScopes = request.GetScopes();
        var grantedScopes = principal.GetScopes();

        if (!request.HasScope(api.Scope) || requestedScopes.Except(grantedScopes).Any())
            throw new OAuthException(Errors.InvalidScope, "Invalid refresh scope.");
    }
}