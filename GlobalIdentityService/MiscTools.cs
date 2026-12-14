using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;

namespace GlobalIdentityService
{
    public static class MiscTools
    {
        public static UserResponse ToUserResponse(this User user)
        {
            return new UserResponse(
                user.Id,
                user.Username,
                user.DisplayName,
                user.Bio,
                user.AvatarId,
                user.CreatedAt);
        }

        public static UserDetailsResponse ToUserDetailsResponse(this User user)
        {
            return new UserDetailsResponse(
                user.Id,
                user.Username,
                user.Email,
                user.DisplayName,
                user.Bio,
                user.AvatarId,
                user.Status,
                user.EmailVerified,
                user.CreatedAt,
                user.UpdatedAt,
                user.LastLoginAt);
        }
        public static List<Uri> ToListRedirectUrls(this IReadOnlyList<string>? values)
        {
            if (values is null || values.Count is < 1 or > 20)
                throw new ValidationException("RedirectUris", "Provide 1-20 callback URLs.");

            var result = new List<Uri>(values.Count);
            foreach (var value in values)
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length > 2048 ||
                    value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '*' or '#' or '\\') ||
                    !Uri.TryCreate(value, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString() ||
                    uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 || uri.Host.Length == 0)
                    throw new ValidationException("RedirectUris", "Use absolute HTTPS URLs without credentials, wildcards or fragments.");
                if (result.Contains(uri))
                    throw new ValidationException("RedirectUris", "Duplicate callback URL.");
                result.Add(uri);
            }
            return result;
        }
    }
}
