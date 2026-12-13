using GlobalIdentityService.Data;

namespace GlobalIdentityService.Services
{
    public class RoleSecurityAuditService
    {
        private readonly IdentityDbContext _identityDbContext;

        public RoleSecurityAuditService(IdentityDbContext identityDbContext)
        {
            _identityDbContext = identityDbContext;
        }
    }
}
