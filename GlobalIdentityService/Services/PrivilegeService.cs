using GlobalIdentityService.Data;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class PrivilegeService
    {
        private const string ResourceName = "Privilege";
        private readonly ILogger<PrivilegeService> _logger;
        private readonly IdentityDbContext _identityDbContext;
        private readonly ApplicationService _applicationService;

        public PrivilegeService(ILogger<PrivilegeService> logger, IdentityDbContext identityDbContext, ApplicationService applicationService)
        {
            _logger = logger;
            _identityDbContext = identityDbContext;
            _applicationService = applicationService;
        }

        public async Task<Privilege> GetPrivilegeByIdAsync(long id, long applicationId, CancellationToken cancellationToken)
        {
            Privilege? privilege = await _identityDbContext.Privileges.FirstOrDefaultAsync(p => p.Id == id && p.ApplicationId == applicationId, cancellationToken);
            if (privilege is null)
                throw new NotFoundException(ResourceName, "id", id.ToString());
            return privilege;
        }

        public async Task<long> CreatePrivilegeAsync(long applicationId, CreatePrivilegeRequest createPrivilegeRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(createPrivilegeRequest);
            _logger.LogDebug("Starting privilege creation in application {applicationId} with name {name}", 
                applicationId, createPrivilegeRequest.Name);

            createPrivilegeRequest.Name.ValidateNotNullOrEmpty();
            createPrivilegeRequest.Name.ValidateLength(3, 64);
            createPrivilegeRequest.Description?.ValidateLength(0, 256);
            await _applicationService.GetByIdAsync(applicationId, cancellationToken);

            Privilege privilege = new Privilege() { 
                Name = createPrivilegeRequest.Name.ToUpper(),
                ApplicationId = applicationId,
                Description = createPrivilegeRequest.Description?.Trim(),
            };

            _identityDbContext.Privileges.Add(privilege);

            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_privilege_name_application_id_lower"))
            {
                throw new AlreadyExistsException(ResourceName, [("Name", createPrivilegeRequest.Name),
                    ("ApplicationId", applicationId.ToString())], ex);
            }
            _logger.LogInformation("Privilege {privilegeId} created", privilege.Id);
            return privilege.Id;
        }

        public async Task PatchPrivilegeAsync(long id, long applicationId, PatchPrivilegeRequest patchPrivilegeRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(patchPrivilegeRequest);
            _logger.LogDebug("Starting privilege patching in application {applicationId} with id {id}",
                applicationId, id);

            patchPrivilegeRequest.Name.ValidateNotEmpty();
            patchPrivilegeRequest.Name?.ValidateLength(3, 64);
            patchPrivilegeRequest.Description?.ValidateLength(0, 256);

            if (patchPrivilegeRequest.Name is null && patchPrivilegeRequest.Description is null)
                throw new ValidationException("request", "At least one field must be provided");

            Privilege privilege = await GetPrivilegeByIdAsync(id, applicationId, cancellationToken);

            privilege.Name = patchPrivilegeRequest.Name ?? privilege.Name;
            privilege.Description = patchPrivilegeRequest.Description ?? privilege.Description;

            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_privilege_name_application_id_lower"))
            {
                throw new AlreadyExistsException(ResourceName, [("Name", privilege.Name),
                    ("ApplicationId", privilege.ApplicationId.ToString())], ex);
            }
            _logger.LogInformation("Privilege {privilegeId} patched", privilege.Id);
        }

        public async Task<IReadOnlyList<PrivilegeResponse>> GetAllAsync(long applicationId, CancellationToken cancellationToken)
        {
            await _applicationService.GetByIdAsync(applicationId, cancellationToken);

            return await _identityDbContext.Privileges
                .AsNoTracking()
                .Where(p => p.ApplicationId == applicationId)
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new PrivilegeResponse(
                    p.Id,
                    p.ApplicationId,
                    p.Name,
                    p.Description))
                .ToListAsync(cancellationToken);
        }

        public async Task<PrivilegeResponse> GetPrivilegeInfoAsync(
            long id, long applicationId, CancellationToken cancellationToken)
        {
            var privilege = await GetPrivilegeByIdAsync(id, applicationId, cancellationToken);

            return new PrivilegeResponse(
                privilege.Id,
                privilege.ApplicationId,
                privilege.Name,
                privilege.Description);
        }
    }
}
