using GlobalIdentityService.Dto;
using GlobalIdentityService.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using System.Runtime.CompilerServices;

namespace GlobalIdentityService
{
    public static class UserTools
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
    }
}
