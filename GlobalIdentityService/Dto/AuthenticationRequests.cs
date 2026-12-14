namespace GlobalIdentityService.Dto
{
    public class AuthenticationRequests
    {
    }
    public record LoginRequest(
        string Login,
        string Password,
        bool RememberMe = false);
}
