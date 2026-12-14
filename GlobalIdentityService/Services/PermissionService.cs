using GlobalIdentityService.Data;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class PermissionService(IdentityDbContext identityDbContext)
    {
        private IQueryable<string> GetPrivilegesQuery(long userId, string applicationCode)
        {
            return identityDbContext.UserRoles
                .Where(ur =>
                    ur.UserId == userId &&
                    ur.Role.Application.Code == applicationCode &&
                    ur.Role.Application.Enabled &&
                    ur.User.Status == "Active")
                .SelectMany(ur => ur.Role.RolePrivileges)
                .Where(rp =>
                    rp.Privilege.ApplicationId == rp.Role.ApplicationId)
                .Select(rp => rp.Privilege.Name);
        }

        public async Task<IReadOnlyList<string>> GetPrivilegesAsync(long userId, string applicationCode,
            CancellationToken cancellationToken)
        {
            return await GetPrivilegesQuery(userId, applicationCode).Distinct().ToListAsync(cancellationToken);
        }

        public async Task<bool> HasPrivilegeAsync(long userId, string applicationCode,
            string privilegeName, CancellationToken cancellationToken)
        {
            var normalizedName = privilegeName.ToLowerInvariant();

            return await GetPrivilegesQuery(userId, applicationCode)
                .AnyAsync(p => p.ToLower() == normalizedName, cancellationToken);
        }
    }
}
