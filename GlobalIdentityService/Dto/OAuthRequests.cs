using System.Text.Json.Serialization;

namespace GlobalIdentityService.Dto
{
    public class OAuthRequests
    {
    }
    public record CreateOAuthClientRequest(
        string ClientId,
        string DisplayName,
        bool IsConfidential,
        IReadOnlyList<string> RedirectUris,
        bool AllowRefreshToken = true,
        bool IsTrusted = false);

    public record PatchOAuthClientRequest(
        string? DisplayName = null,
        IReadOnlyList<string>? RedirectUris = null,
        bool? AllowRefreshToken = null);

    public record OAuthClientResponse(
        string Id,
        long ApplicationId,
        string ClientId,
        string? DisplayName,
        string ClientType,
        IReadOnlyList<string> RedirectUris,
        bool AllowRefreshToken);

    public record OAuthApplicationResponse(long Id, string Code, string Name, bool Enabled);

    public record CreateOAuthClientResponse(
        string Id,
        string ClientId,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ClientSecret)
    {
        public override string ToString() => $"OAuth client {ClientId} ({Id})";
    }


}
