namespace GlobalIdentityService.Dto
{
    public class UserResponces
    {
    }
    public record UserResponce(
        long Id,
        string DisplayName,
        DateTime CreatedAt,
        string? Username = null,
        string? Email = null,
        long? AvatarId = null,
        string? Status = null,
        bool? EmailVerified = null,
        DateTime? UpdatedAt = null,
        DateTime? LastLoginAt = null,
        string? Bio = null);
}
