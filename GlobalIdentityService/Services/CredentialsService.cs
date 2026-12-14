using GlobalIdentityService.Data;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using GlobalIdentityService.Models;
using Microsoft.AspNetCore.Identity;

namespace GlobalIdentityService.Services
{
    public class CredentialsService
    {
        private readonly IdentityDbContext _identityDbContext;
        private readonly UserService _userService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ILogger<CredentialsService> _logger;

        public CredentialsService(IdentityDbContext identityDbContext, IPasswordHasher<User> passwordHasher,
            ILogger<CredentialsService> logger, UserService userService)
        {
            _identityDbContext = identityDbContext;
            _passwordHasher = passwordHasher;
            _logger = logger;
            _userService = userService;
        }

        public async Task<User> ValidateCredentialsAsync(LoginRequest loginRequest, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(loginRequest);

            _logger.LogDebug("Starting user {login} credentials validation", loginRequest.Login);

            loginRequest.Login.ValidateNotNullOrEmpty();
            loginRequest.Password.ValidateNotNullOrEmpty();
            
            User? user = await _userService.GetUserByLoginAsync(loginRequest.Login.Trim(), cancellationToken);

            if(user == null)
                throw new InvalidLoginException();

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, loginRequest.Password);

            if (result == PasswordVerificationResult.Failed)
                throw new InvalidLoginException();

            if(result == PasswordVerificationResult.SuccessRehashNeeded)
                user.PasswordHash = _passwordHasher.HashPassword(user, loginRequest.Password);
            user.LastLoginAt = DateTime.UtcNow;

            await _identityDbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User {login} credentials validation succeded", loginRequest.Login);
            return user;
        }
    }
}
