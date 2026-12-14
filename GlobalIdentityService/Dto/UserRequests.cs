namespace GlobalIdentityService.Dto
{
    public class UserRequests
    {
    }
    public record CreateUserRequest(
        string Username,
        string Email,
        string Password,
        string? DisplayName = null);

    public record PatchUserRequest(
        string? Username = null,
        string? Bio = null,
        string? DisplayName = null);
    public record ChangePasswordRequest(
        string OldPassword,
        string NewPassword
        );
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
