using GlobalIdentityService.Data;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class RoleService
    {
        private const string ResourceName = "Role";
        private readonly IdentityDbContext _identityDbContext;
        private readonly RoleSecurityAuditService _roleSecurityAuditService;
        private readonly PrivilegeService _privilegeService;
        private readonly ApplicationService _applicationService;
        private readonly ILogger<RoleService> _logger;

        public RoleService(IdentityDbContext identityDbContext, RoleSecurityAuditService roleSecurityAuditService, 
            PrivilegeService privilegeService, ILogger<RoleService> logger, ApplicationService applicationService)
        {
            _identityDbContext = identityDbContext;
            _roleSecurityAuditService = roleSecurityAuditService;
            _privilegeService = privilegeService;
            _logger = logger;
            _applicationService = applicationService;
        }


        public async Task<Role> GetRoleByIdAsync(long id, long applicationId, CancellationToken cancellationToken)
        {
            Role? role = await _identityDbContext.Roles.FirstOrDefaultAsync(r => r.Id == id &&
                r.ApplicationId == applicationId, cancellationToken);
            if (role is null)
                throw new NotFoundException(ResourceName, "id", id.ToString());
            return role;
        }

        private async Task<RolePrivilege> GetRolePrivilegeByIdsAsync(long roleId, long privilegeId, CancellationToken cancellationToken)
        {
            RolePrivilege? rolePrivilege = await _identityDbContext.RolePrivileges.FirstOrDefaultAsync(rp => rp.RoleId == roleId &&
                rp.PrivilegeId == privilegeId, cancellationToken);
            if (rolePrivilege is null)
                throw new NotFoundException("RolePrivilege", "roleId and privilegeId", roleId.ToString() + " and " + privilegeId.ToString());
            return rolePrivilege;
        }

        public async Task<long> CreateRoleAsync(long applicationId, CreateRoleRequest createRoleRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(createRoleRequest);
            _logger.LogDebug("Starting role creation in application {applicationId} with name {name}",
                applicationId, createRoleRequest.Name);

            createRoleRequest.Name.ValidateNotNullOrEmpty();
            createRoleRequest = createRoleRequest with
            {
                Name = createRoleRequest.Name.Trim(),
                Description = createRoleRequest.Description?.Trim()
            };
            createRoleRequest.Name.ValidateLength(3, 64);
            createRoleRequest.Description.ValidateLengthIfNotNull(0, 256);

            await _applicationService.GetByIdAsync(applicationId, cancellationToken);

            Role role = new Role()
            {
                ApplicationId = applicationId,
                Name = createRoleRequest.Name,
                Description = createRoleRequest.Description,
            };

            _identityDbContext.Roles.Add(role);
            //_roleSecurityAuditService.AddRecord();
            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_role_application_id_name_lower"))
            {
                //_roleSecurityAuditService.AddRecord();
                throw new AlreadyExistsException(ResourceName, [("Name", createRoleRequest.Name),
                    ("ApplicationId", applicationId.ToString())], ex);
            }
            //_roleSecurityAuditService.AddRecord();
            _logger.LogInformation("Role {roleId} created", role.Id);
            return role.Id;
        }

        public async Task PatchRoleAsync(long id, long applicationId, PatchRoleRequest patchRoleRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(patchRoleRequest);
            _logger.LogDebug("Starting role patching in application {applicationId} with id {id}",
                applicationId, id);

            patchRoleRequest.Name.ValidateNotEmpty();
            patchRoleRequest = patchRoleRequest with
            {
                Name = patchRoleRequest.Name?.Trim(),
                Description = patchRoleRequest.Description?.Trim()
            };
            patchRoleRequest.Name?.ValidateLength(3, 64);
            patchRoleRequest.Description.ValidateLengthIfNotNull(0, 256);

            if (patchRoleRequest.Name is null && patchRoleRequest.Description is null)
                throw new ValidationException("request", "At least one field must be provided");

            Role role = await GetRoleByIdAsync(id, applicationId, cancellationToken);

            role.Name = patchRoleRequest.Name ?? role.Name;
            role.Description = patchRoleRequest.Description ?? role.Description;
            //_roleSecurityAuditService.AddRecord();

            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_role_application_id_name_lower"))
            {
                //_roleSecurityAuditService.AddRecord();
                throw new AlreadyExistsException(ResourceName, [("Name", role.Name),
                    ("ApplicationId", role.ApplicationId.ToString())], ex);
            }
            //_roleSecurityAuditService.AddRecord();

            _logger.LogInformation("Role {roleId} patched", role.Id);
        }

        public async Task DeleteRoleAsync(long id, long applicationId, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Starting role deleting in application {applicationId} with id {id}", applicationId, id);

            _identityDbContext.Roles.Remove(await GetRoleByIdAsync(id, applicationId, cancellationToken));
            await _identityDbContext.SaveChangesAsync(cancellationToken);
            //_roleSecurityAuditService.AddRecord();
            _logger.LogInformation("Role {roleId} deleted", id);
        }

        public async Task<bool> AssignPrivilegeToRoleAsync(long applicationId, long roleId, long privilegeId, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Starting privilege {privilegeId} assigning to role {roleId} in application {applicationId}",
                privilegeId, roleId, applicationId);

            await GetRoleByIdAsync(roleId, applicationId, cancellationToken);
            await _privilegeService.GetPrivilegeByIdAsync(privilegeId, applicationId, cancellationToken);

            RolePrivilege rolePrivilege = new RolePrivilege()
            {
                PrivilegeId = privilegeId,
                RoleId = roleId
            };

            _identityDbContext.RolePrivileges.Add(rolePrivilege);

            //_roleSecurityAuditService.AddRecord();
            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "uq_role_privilege"))
            {
                _identityDbContext.Entry(rolePrivilege).State = EntityState.Detached;
                //_roleSecurityAuditService.AddRecord();
                return false;
            }
            //_roleSecurityAuditService.AddRecord();
            _logger.LogInformation("Privilege {privilegeId} assigned to role {roleId} in application {applicationId}",
                privilegeId, roleId, applicationId);
            return true;
        }

        public async Task RevokePrivilegeFromRoleAsync(long applicationId, long roleId, long privilegeId, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Revoking privilege {privilegeId} from role {roleId} in application {applicationId}",
                privilegeId, roleId, applicationId);

            await GetRoleByIdAsync(roleId, applicationId, cancellationToken);
            await _privilegeService.GetPrivilegeByIdAsync(privilegeId, applicationId, cancellationToken);

            RolePrivilege rolePrivilege = await GetRolePrivilegeByIdsAsync(roleId, privilegeId, cancellationToken);

            _identityDbContext.RolePrivileges.Remove(rolePrivilege);

            //_roleSecurityAuditService.AddRecord();

            await _identityDbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Privilege {privilegeId} revoked from role {roleId} in application {applicationId}",
                privilegeId, roleId, applicationId);
        }

        public async Task<IReadOnlyList<RoleResponse>> GetAllAsync(long applicationId, CancellationToken cancellationToken)
        {
            await _applicationService.GetByIdAsync(applicationId, cancellationToken);

            return await _identityDbContext.Roles
                .AsNoTracking()
                .Where(r => r.ApplicationId == applicationId)
                .OrderBy(r => r.Name)
                .ThenBy(r => r.Id)
                .Select(r => new RoleResponse(
                    r.Id,
                    r.ApplicationId,
                    r.Name,
                    r.Description))
                .ToListAsync(cancellationToken);
        }

        public async Task<RoleResponse> GetRoleInfoAsync(long id, long applicationId, CancellationToken cancellationToken)
        {
            var role = await GetRoleByIdAsync(id, applicationId, cancellationToken);

            return new RoleResponse(
                role.Id,
                role.ApplicationId,
                role.Name,
                role.Description);
        }

        public async Task<IReadOnlyList<PrivilegeResponse>> GetRolePrivilegesAsync(long roleId, 
            long applicationId, CancellationToken cancellationToken)
        {
            await GetRoleByIdAsync(roleId, applicationId, cancellationToken);

            return await _identityDbContext.RolePrivileges
                .AsNoTracking()
                .Where(rp => rp.RoleId == roleId &&
                             rp.Privilege.ApplicationId == applicationId)
                .OrderBy(rp => rp.Privilege.Name)
                .ThenBy(rp => rp.PrivilegeId)
                .Select(rp => new PrivilegeResponse(
                    rp.Privilege.Id,
                    rp.Privilege.ApplicationId,
                    rp.Privilege.Name,
                    rp.Privilege.Description))
                .ToListAsync(cancellationToken);
        }
    }
}
