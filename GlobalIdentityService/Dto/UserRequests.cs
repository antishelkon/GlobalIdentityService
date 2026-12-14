using System.ComponentModel.DataAnnotations;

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
        string NewPassword);

    public record UserResponse(
        long Id,
        string Username,
        string? DisplayName,
        string? Bio,
        long? AvatarId,
        DateTime CreatedAt);

    public record UserDetailsResponse(
        long Id,
        string Username,
        string Email,
        string? DisplayName,
        string? Bio,
        long? AvatarId,
        string Status,
        bool EmailVerified,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime? LastLoginAt);

    public record UserRoleResponse(
        long UserId,
        long RoleId,
        DateTime AssignedAt);

    public record GetUsersRequest
    {
        [Range(0, long.MaxValue)]
        public long AfterId { get; init; } = 0;

        [Range(1, 100)]
        public int Limit { get; init; } = 20;

        [MaxLength(254)]
        public string? Search { get; init; }

        [MaxLength(32)]
        public string? Status { get; init; }

        public bool? EmailVerified { get; init; }

        public DateTimeOffset? CreatedFrom { get; init; }

        public DateTimeOffset? CreatedTo { get; init; }

        public bool IncludeDeleted { get; init; } = false;
    }
    public record PaginatedResponse<T>(
    IReadOnlyList<T> Items,
    long? NextCursor,
    bool HasMore);
}
