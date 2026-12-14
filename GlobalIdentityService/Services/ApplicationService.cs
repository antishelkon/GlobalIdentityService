using GlobalIdentityService.Data;
using GlobalIdentityService.Dto.Application;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class ApplicationService(IdentityDbContext _identityDbContext)
    {
        private const string ResourceName = "Application";

        public async Task<Application> GetByIdAsync(long id, CancellationToken cancellationToken)
        {
            Application? application = await _identityDbContext.Applications.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
            if (application == null)
                throw new NotFoundException(ResourceName, "id", id.ToString());
            return application;
        }

        public async Task<long> CreateAsync(CreateApplicationRequest applicationRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(applicationRequest);

            applicationRequest.Name.ValidateNotNullOrEmpty();
            applicationRequest.Code.ValidateNotNullOrEmpty();
            if (applicationRequest.Code.ToUpperInvariant() != applicationRequest.Code)
                throw new ValidationException("code", "Code must be in upper case");
            applicationRequest.Code.ValidateNoWhiteSpaces();
            /*if (await _identityDbContext.Applications.AnyAsync(a => a.Code == applicationRequest.Code, cancellationToken))
                throw new AlreadyExistsException(ResourceName, [("code", applicationRequest.Code)]);*/

            Application application = new Application
            {
                Name = applicationRequest.Name.Trim(),
                Code = applicationRequest.Code,
                Description = applicationRequest.Description,
                Enabled = true
            };

            _identityDbContext.Applications.Add(application);

            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "uq_application_code"))
            {
                throw new AlreadyExistsException(ResourceName, [("code", applicationRequest.Code)], ex);
            }

            return application.Id;
        }

        public async Task PatchAsync(long id, PatchApplicationRequest applicationRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(applicationRequest);

            if (applicationRequest.Name is null && applicationRequest.Description is null)
                throw new ValidationException("request", "At least one field must be provided");

            applicationRequest.Name.ValidateNotEmpty();

            var application = await GetByIdAsync(id, cancellationToken);

            application.Name = applicationRequest.Name?.Trim() ?? application.Name;
            application.Description = applicationRequest.Description ?? application.Description;

            await _identityDbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(long id, UpdateApplicationRequest applicationRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(applicationRequest);

            applicationRequest.Name.ValidateNotEmpty();

            var application = await GetByIdAsync(id, cancellationToken);

            application.Name = applicationRequest.Name.Trim();
            application.Description = applicationRequest.Description;

            await _identityDbContext.SaveChangesAsync(cancellationToken);
        }
        
        public async Task SetEnabledAsync(long id, bool isEnabled, CancellationToken cancellationToken)
        {
            var application = await GetByIdAsync(id, cancellationToken);

            if (application.Code == "IDENTITY" && !isEnabled)
                throw new ValidationException("Enabled", "Identity application cannot be disabled");
            if (application.Enabled == isEnabled)
                return;

            application.Enabled = isEnabled;

            await _identityDbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<ApplicationResponse> GetApplicationInfoAsync(long id, CancellationToken cancellationToken)
        {
            var application = await GetByIdAsync(id, cancellationToken);

            return new ApplicationResponse(
                application.Id,
                application.Name,
                application.Code,
                application.Description,
                application.Enabled);
        }
        public async Task<IReadOnlyList<ApplicationResponse>> GetAllAsync(bool? enabled,CancellationToken cancellationToken)
        {
            var query = _identityDbContext.Applications.AsNoTracking();

            if (enabled.HasValue)
                query = query.Where(a => a.Enabled == enabled.Value);

            return await query
                .OrderBy(a => a.Name)
                .ThenBy(a => a.Id)
                .Select(a => new ApplicationResponse(
                    a.Id,
                    a.Name,
                    a.Code,
                    a.Description,
                    a.Enabled))
                .ToListAsync(cancellationToken);
        }

        public async Task<ApplicationResponse> GetByCodeAsync(string code, CancellationToken cancellationToken)
        {
            code.ValidateNotNullOrEmpty();

            code = code.Trim().ToUpperInvariant();

            var application = await _identityDbContext.Applications
                .AsNoTracking()
                .Where(a => a.Code == code)
                .Select(a => new ApplicationResponse(
                    a.Id,
                    a.Name,
                    a.Code,
                    a.Description,
                    a.Enabled))
                .SingleOrDefaultAsync(cancellationToken);

            if (application is null)
                throw new NotFoundException(ResourceName, "code", code);

            return application;
        }
    }
}
