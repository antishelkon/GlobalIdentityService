using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace GlobalIdentityService;

public static class OpenIddictSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        await SeedSwaggerAsync(manager, cancellationToken);
    }

    private static async Task SeedSwaggerAsync(IOpenIddictApplicationManager manager, CancellationToken cancellationToken)
    {
        const string clientId = "identity-swagger";

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            DisplayName = "Antishelkon Identity Swagger",
            ClientType = ClientTypes.Public,
            ConsentType = ConsentTypes.Implicit,

            RedirectUris =
            {
                new Uri("https://localhost:7068/swagger/oauth2-redirect.html")
            },

            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,

                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,

                Permissions.ResponseTypes.Code,

                Permissions.Prefixes.Scope + "identity_api"
            }
        };

        var client = await manager.FindByClientIdAsync(clientId, cancellationToken);

        if (client is null)
        {
            await manager.CreateAsync(descriptor, cancellationToken);
            return;
        }

        await manager.UpdateAsync(client, descriptor, cancellationToken);
    }
}