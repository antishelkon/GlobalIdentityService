using GlobalIdentityService.Data;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GlobalIdentityService.Services
{
    public class UserService
    {
        private const string ResourceName = "User";
        private readonly IdentityDbContext _identityDbContext;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ILogger<UserService> _logger;
        private readonly UserSecurityAuditService _userSecurityAuditService;
        private readonly RoleService _roleService;

        public UserService(IdentityDbContext identityDbContext, IPasswordHasher<User> passwordHasher,
            ILogger<UserService> logger, UserSecurityAuditService userSecurityAuditService, RoleService roleService)
        {
            _identityDbContext = identityDbContext;
            _passwordHasher = passwordHasher;
            _logger = logger;
            _userSecurityAuditService = userSecurityAuditService;
            _roleService = roleService;
        }

        public async Task<User> GetUserByIdAsync(long id, CancellationToken cancellationToken, bool includeDeleted = false)
        {
            User? user = await _identityDbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
            if (user is null)
                throw new NotFoundException(ResourceName, "id", id.ToString());
            if(user.Status == "Deleted" && !includeDeleted)
                throw new ValidationException(ResourceName, "User is deleted");
            return user;
        }
        public async Task<User?> GetUserByLoginAsync(string login, CancellationToken cancellationToken)
        {
            User? user = await _identityDbContext.Users.FirstOrDefaultAsync(u => u.Username == login || u.Email == login, cancellationToken);
            if (user is null || user.Status == "Deleted")
                return null;
            return user;
        }
        public async Task<UserRole> GetUserRoleByIdsAsync(long userId, long roleId, CancellationToken cancellationToken)
        {
            UserRole? userRole = await _identityDbContext.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == userId &&
                ur.RoleId == roleId, cancellationToken);
            if (userRole is null)
                throw new NotFoundException("UserRole", "userId and roleId", userId.ToString() + " and " + roleId.ToString());
            return userRole;
        }

        public async Task<long> CreateUserAsync(CreateUserRequest createUserRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(createUserRequest);
            _logger.LogDebug("Starting user creation for {username}", createUserRequest.Username);

            createUserRequest.Username.ValidateNotNullOrEmpty();
            createUserRequest.Email.ValidateNotNullOrEmpty();
            createUserRequest.Password.ValidateNotNullOrEmpty();

            createUserRequest = createUserRequest with
            {
                Email = createUserRequest.Email.Trim(),
                Username = createUserRequest.Username.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(createUserRequest.DisplayName) ? null : createUserRequest.DisplayName.Trim()
            };

            createUserRequest.Username.ValidateLength(4, 64);
            createUserRequest.Email.ValidateLength(4, 254);
            createUserRequest.Password.ValidateLength(8, 64);
            if (!string.IsNullOrEmpty(createUserRequest.DisplayName))
                createUserRequest.DisplayName.ValidateLength(1, 64);

            createUserRequest.Username.ValidateNoWhiteSpaces();
            FieldValidation.ValidateEmail(createUserRequest.Email, "Email");

            User user = new User
            {
                Username = createUserRequest.Username,
                Email = createUserRequest.Email
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, createUserRequest.Password);
            user.DisplayName = createUserRequest.DisplayName;
            user.Bio = "";
            var now = DateTime.UtcNow;
            user.CreatedAt = now;
            user.UpdatedAt = now;
            user.EmailVerified = false;
            user.Status = "Active";

            _identityDbContext.Users.Add(user);

            //_userSecurityAuditService.AddRecord();

            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_users_username_lower"))
            {
                throw new AlreadyExistsException(ResourceName, [("Username", createUserRequest.Username)], ex);
                //_userSecurityAuditService.AddRecord()
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "ux_users_email_lower"))
            {
                throw new AlreadyExistsException(ResourceName, [("Email", createUserRequest.Email)], ex);
                //_userSecurityAuditService.AddRecord()
            }

            //_userSecurityAuditService.AddRecord()
            _logger.LogInformation("User {userId} created", user.Id);
            //assign basic IS role
            return user.Id;
        }

        public async Task PatchUserAsync(long id, PatchUserRequest patchUserRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(patchUserRequest);
            _logger.LogDebug("Starting user patching for user {id}", id);

            if(patchUserRequest.Username is null && patchUserRequest.Bio is null && patchUserRequest.DisplayName is null)
                throw new ValidationException("Request", "At least one field must be provided");

            patchUserRequest.Username.ValidateNotEmpty();

            patchUserRequest = patchUserRequest with
            {
                Username = patchUserRequest.Username?.Trim(),
                Bio = patchUserRequest.Bio?.Trim(),
                DisplayName = patchUserRequest.DisplayName?.Trim()
            };

            patchUserRequest.Username.ValidateLengthIfNotNull(4, 64);

            if (!string.IsNullOrEmpty(patchUserRequest.Bio))
                patchUserRequest.Bio.ValidateLength(0, 255);
            if (!string.IsNullOrEmpty(patchUserRequest.DisplayName))
                patchUserRequest.DisplayName.ValidateLength(0, 64);

            if (patchUserRequest.Username is not null)
                FieldValidation.ValidateNoWhiteSpaces(patchUserRequest.Username, "username");

            User user = await GetUserByIdAsync(id, cancellationToken);

            user.Username = patchUserRequest.Username ?? user.Username;
            if(patchUserRequest.DisplayName is not null)
                user.DisplayName = string.IsNullOrEmpty(patchUserRequest.DisplayName) ? null : patchUserRequest.DisplayName;
            if (patchUserRequest.Bio is not null)
                user.Bio = string.IsNullOrEmpty(patchUserRequest.Bio) ? null : patchUserRequest.Bio;

            user.UpdatedAt = DateTime.UtcNow;

            //_userSecurityAuditService.AddRecord()
            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "uq_users_username") ||
                DatabaseErrors.IsUniqueViolation(ex, "ux_users_username_lower"))
            {
                throw new AlreadyExistsException(ResourceName, [("Username", user.Username)], ex);
                //_userSecurityAuditService.AddRecord()
            }
            //_userSecurityAuditService.AddRecord()
        }
        public async Task DeleteUserAsync(long id, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Starting user deleting for user {id}", id);

            User user = await GetUserByIdAsync(id, cancellationToken);

            user.Status = "Deleted";
            user.UpdatedAt = DateTime.UtcNow;

            await _identityDbContext.SaveChangesAsync(cancellationToken);
            //_userSecurityAuditService.AddRecord()
            //await _sessionService.RevokeAllAsync(user.Id, cancellationToken);

            _logger.LogInformation("User {userId} deleted", user.Id);
        }
        public async Task ChangePasswordAsync(long id, ChangePasswordRequest changePasswordRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(changePasswordRequest);
            _logger.LogDebug("Starting password changing for user {id}", id);

            changePasswordRequest.OldPassword.ValidateNotNullOrEmpty();
            changePasswordRequest.NewPassword.ValidateNotNullOrEmpty();
            changePasswordRequest.NewPassword.ValidateLength(8, 64);

            User user = await GetUserByIdAsync(id, cancellationToken);

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, changePasswordRequest.OldPassword);

            if (result == PasswordVerificationResult.Failed)
                throw new ValidationException("OldPassword", "Current password is incorrect");

            user.PasswordHash = _passwordHasher.HashPassword(user, changePasswordRequest.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;

            await _identityDbContext.SaveChangesAsync(cancellationToken);
            //_userSecurityAuditService.AddRecord()
            //await _sessionService.RevokeAllAsync(user.Id, cancellationToken);

            _logger.LogInformation("Password for user {userId} changed", user.Id);
        }

        public async Task<UserResponce> GetUserInfo(long id, CancellationToken cancellationToken, bool getAllInfo = false)
        {
            User user = await GetUserByIdAsync(id, cancellationToken, getAllInfo);
            _logger.LogDebug("Got user info for user {id}", id);
            return user.ToUserResponce(getAllInfo);
        }

        public async Task<bool> AssignRoleToUserAsync(long userId, long applicationId, long roleId, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Starting role {roleId} assigning to user {userId} in application {ApplicationId}",
                roleId, userId, applicationId);

            await _roleService.GetRoleByIdAsync(roleId, applicationId, cancellationToken);
            await GetUserByIdAsync(userId, cancellationToken);

            UserRole userRole = new UserRole()
            {
                RoleId = roleId,
                UserId = userId,
                AssignedAt = DateTime.UtcNow
            };

            _identityDbContext.UserRoles.Add(userRole);

            //_userSecurityAuditService.AddRecord();
            try
            {
                await _identityDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex, "uq_user_role_user_id_role_id"))
            {
                _identityDbContext.Entry(userRole).State = EntityState.Detached;
                //_userSecurityAuditService.AddRecord();
                return false;
            }
            //_userSecurityAuditService.AddRecord();
            _logger.LogInformation("Role {roleId} assigned to user {userId} in application {ApplicationId}",
                roleId, userId, applicationId);
            return true;
        }

        public async Task RevokeRoleFromUserAsync(long userId, long applicationId, long roleId, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Revoking role {roleId} from user {userId} in application {ApplicationId}",
                roleId, userId, applicationId);

            await _roleService.GetRoleByIdAsync(roleId, applicationId, cancellationToken);
            await GetUserByIdAsync(userId, cancellationToken);

            UserRole userRole = await GetUserRoleByIdsAsync(userId, roleId, cancellationToken);

            _identityDbContext.UserRoles.Remove(userRole);

            //_userSecurityAuditService.AddRecord();

            await _identityDbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Role {roleId} revoked from user {userId} in application {ApplicationId}",
                roleId, userId, applicationId);
        }
    }
}
