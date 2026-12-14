using GlobalIdentityService.Data;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class PermissionService
    {
        private readonly IdentityDbContext _identityDbContext;

        public PermissionService(IdentityDbContext identityDbContext)
        {
            _identityDbContext = identityDbContext;
        }

        public async Task<IReadOnlyList<string>> GetPrivilegesAsync(long userId, string applicationCode, CancellationToken cancellationToken)
        {
            return await _identityDbContext.UserRoles
                .Where(ur => ur.UserId == userId
                    && ur.Role.Application.Code == applicationCode
                    && ur.Role.Application.Enabled
                    && ur.User.Status == "active")
                .SelectMany(ur => ur.Role.RolePrivileges)
                .Where(rp => rp.Privilege.ApplicationId == rp.Role.ApplicationId)
                .Select(rp => rp.Privilege.Name)
                .Distinct()
                .ToListAsync(cancellationToken);
        }
        public async Task<bool> HasPrivilegeAsync(long userId, string applicationCode, string privilegeName, CancellationToken cancellationToken)
        {
            var priv = await GetPrivilegesAsync(userId, applicationCode, cancellationToken);
            return priv.Any(p => p == privilegeName);
        }
    }
}
