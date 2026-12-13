namespace GlobalIdentityService.Dto
{
    public class RoleRequests
    {
    }
    public record CreateRoleRequest(
        string Name,
        string? Description = null);
    public record PatchRoleRequest(
        string? Name,
        string? Description);
}
