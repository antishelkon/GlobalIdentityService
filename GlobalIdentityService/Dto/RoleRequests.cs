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
    public record RoleResponse(
    long Id,
    long ApplicationId,
    string Name,
    string? Description);
    public record PrivilegeResponse(
        long Id,
        long ApplicationId,
        string Name,
        string? Description);
}
