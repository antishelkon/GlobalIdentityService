using Microsoft.AspNetCore.Authorization;

namespace GlobalIdentityService.Authorization
{
    public sealed record PrivilegeRequirement(
        string Privilege,
        bool AllowSelf = false)
        : IAuthorizationRequirement;
}
