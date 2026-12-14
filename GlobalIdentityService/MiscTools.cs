using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;

namespace GlobalIdentityService
{
    public static class MiscTools
    {
        public static UserResponce ToUserResponce(this User user, bool isAllInfo = false)
        {
            UserResponce userResponce = new UserResponce(user.Id, user.DisplayName ?? user.Username, user.CreatedAt)
            {
                AvatarId = user.AvatarId,
                LastLoginAt = user.LastLoginAt,
                Bio = user.Bio,
                Username = isAllInfo ? user.Username : null,
                Email = isAllInfo ? user.Email : null,
                Status = isAllInfo ? user.Status : null,
                EmailVerified = isAllInfo ? user.EmailVerified : null,
                UpdatedAt = isAllInfo ? user.UpdatedAt : null,
            };
            return userResponce;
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
