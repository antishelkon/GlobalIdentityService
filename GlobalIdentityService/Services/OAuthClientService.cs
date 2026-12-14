using GlobalIdentityService.Configuration;
using GlobalIdentityService.Data;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenIddict.Abstractions;
using System.Security.Cryptography;
using static OpenIddict.Abstractions.OpenIddictConstants;
using ClientEntity = OpenIddict.EntityFrameworkCore.Models.OpenIddictEntityFrameworkCoreApplication;

namespace GlobalIdentityService.Services;

public sealed class OAuthClientService(IOpenIddictApplicationManager manager, ApplicationService applications,
    OpenIddictDbContext db, ILogger<OAuthClientService> logger, IReadOnlyDictionary<string, OAuthApi> apis)
{
    private const string Resource = "OAuthClient";

    public async Task<CreateOAuthClientResponse> CreateClientAsync(long applicationId, CreateOAuthClientRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        request.DisplayName.ValidateNotNullOrEmpty();
        request.DisplayName.Trim().ValidateLength(0, 128);
        request.ClientId.ValidateNotNullEnglishSymbols();

        var clientId = request.ClientId;
        var name = request.DisplayName.Trim();
        var redirects = request.RedirectUris.ToListRedirectUrls();

        var application = await applications.GetByIdAsync(applicationId, cancellationToken);

        if (!application.Enabled)
            throw new ValidationException("Application", "Application is disabled.");

        if (!apis.TryGetValue(application.Code, out var api))
            throw new ValidationException("applicationId", "OAuth API configuration not found.");

        if (await manager.FindByClientIdAsync(clientId, cancellationToken) is not null)
            throw DuplicateException(clientId);

        var secret = request.IsConfidential ? GenerateSecret() : null;
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = name,
            ClientType = request.IsConfidential ? ClientTypes.Confidential : ClientTypes.Public,
            ClientSecret = secret,
            ConsentType = request.IsTrusted ? ConsentTypes.Implicit : ConsentTypes.Explicit,
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.ResponseTypes.Code
            }
        };
        descriptor.Permissions.Add(Permissions.Prefixes.Scope + api.Scope);

        descriptor.RedirectUris.UnionWith(redirects);
        if (request.AllowRefreshToken)
            descriptor.Permissions.Add(Permissions.GrantTypes.RefreshToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        object client;
        try
        {
            client = await manager.CreateAsync(descriptor, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_OpenIddictApplications_ClientId" })
        {
            throw DuplicateException(clientId, ex);
        }
        catch (OpenIddictExceptions.ValidationException ex)
        {
            if (await db.Set<ClientEntity>().AsNoTracking().AnyAsync(c => c.ClientId == clientId, cancellationToken))
                throw DuplicateException(clientId, ex);
            throw;
        }

        var id = await manager.GetIdAsync(client, cancellationToken)
            ?? throw new InvalidOperationException("OpenIddict did not assign an ID.");

        db.Set<OAuthClientLink>().Add(new OAuthClientLink
        {
            ApplicationId = applicationId,
            OpenIddictApplicationId = id
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Created OAuth client {ClientId} for application {ApplicationId}", clientId, applicationId);
        return new CreateOAuthClientResponse(id, clientId, secret);
    }

    public async Task<OAuthClientResponse> GetClientByIdAsync(long applicationId, string id, CancellationToken cancellationToken)
    {
        var client = await FindLinkedAsync(applicationId, id, cancellationToken);
        return await ToResponseAsync(applicationId, client, cancellationToken);
    }

    public async Task<IReadOnlyList<OAuthClientResponse>> GetClientsByApplicationIdAsync(long applicationId, 
        CancellationToken cancellationToken)
    {
        await applications.GetByIdAsync(applicationId, cancellationToken);
        var clients = await LinkedClients(applicationId).AsNoTracking()
            .OrderBy(c => c.ClientId).ToListAsync(cancellationToken);

        var result = new List<OAuthClientResponse>(clients.Count);

        foreach (var client in clients)
            result.Add(await ToResponseAsync(applicationId, client, cancellationToken));

        return result;
    }

    public async Task<OAuthApplicationResponse> GetApplicationByClientIdAsync(string clientId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);

        var applicationId = await (
            from link in db.Set<OAuthClientLink>()
            join client in db.Set<ClientEntity>() on link.OpenIddictApplicationId equals client.Id
            where client.ClientId == clientId
            select (long?)link.ApplicationId).SingleOrDefaultAsync(cancellationToken);

        if (applicationId is null)
            throw new NotFoundException(Resource, "clientId", clientId);

        var app = await applications.GetByIdAsync(applicationId.Value, cancellationToken);
        if (!app.Enabled)
            throw new ValidationException("clientId", "Application is disabled.");

        return new OAuthApplicationResponse(app.Id, app.Code, app.Name, app.Enabled);
    }

    public async Task PatchClientAsync(long applicationId, string id, 
        PatchOAuthClientRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request is { DisplayName: null, RedirectUris: null, AllowRefreshToken: null })
            throw new ValidationException("request", "At least one field must be provided.");

        var client = await FindLinkedAsync(applicationId, id, cancellationToken);
        var descriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(descriptor, client, cancellationToken);

        request.DisplayName.ValidateNotEmpty();
        request.DisplayName?.Trim().ValidateLength(0, 128);
        descriptor.DisplayName = request.DisplayName?.Trim() ?? descriptor.DisplayName;

        if (request.RedirectUris is not null)
        {
            var redirects = request.RedirectUris.ToListRedirectUrls();
            descriptor.RedirectUris.Clear();
            descriptor.RedirectUris.UnionWith(redirects);
        }

        if (request.AllowRefreshToken is true)
            descriptor.Permissions.Add(Permissions.GrantTypes.RefreshToken);
        else if (request.AllowRefreshToken is false)
            descriptor.Permissions.Remove(Permissions.GrantTypes.RefreshToken);

        await manager.UpdateAsync(client, descriptor, cancellationToken);
        logger.LogInformation("Updated OAuth client {Id} in application {ApplicationId}", id, applicationId);
    }

    public async Task DeleteClientAsync(long applicationId, string id, CancellationToken cancellationToken)
    {
        var client = await FindLinkedAsync(applicationId, id, cancellationToken);
        await manager.DeleteAsync(client, cancellationToken);
        logger.LogInformation("Deleted OAuth client {Id} from application {ApplicationId}", id, applicationId);
    }

    public async Task<CreateOAuthClientResponse> RegenerateClientSecretAsync(
        long applicationId, string id, CancellationToken cancellationToken)
    {
        var client = await FindLinkedAsync(applicationId, id, cancellationToken);

        if (client.ClientType != ClientTypes.Confidential || string.IsNullOrEmpty(client.ClientSecret))
            throw new ValidationException("ClientId", "Only confidential clients using a shared secret can rotate it.");

        var secret = GenerateSecret();
        await manager.UpdateAsync(client, secret, cancellationToken);
        logger.LogInformation("Rotated secret for OAuth client {Id} in application {ApplicationId}", id, applicationId);
        return new CreateOAuthClientResponse(id, client.ClientId!, secret);
    }

    private IQueryable<ClientEntity> LinkedClients(long applicationId) =>
        from link in db.Set<OAuthClientLink>()
        join client in db.Set<ClientEntity>() on link.OpenIddictApplicationId equals client.Id
        where link.ApplicationId == applicationId
        select client;

    private async Task<ClientEntity> FindLinkedAsync(long applicationId, string id, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return await LinkedClients(applicationId).SingleOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException(Resource, "id", id);
    }

    private async Task<OAuthClientResponse> ToResponseAsync(long applicationId, ClientEntity client, CancellationToken ct)
        => new(client.Id!, applicationId, client.ClientId!, client.DisplayName, client.ClientType!,
            await manager.GetRedirectUrisAsync(client, ct),
            await manager.HasPermissionAsync(client, Permissions.GrantTypes.RefreshToken, ct));

    private static string GenerateSecret() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    private static AlreadyExistsException DuplicateException(string clientId, Exception? inner = null)
        => new(Resource, [("clientId", clientId)], inner);
}
