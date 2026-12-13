namespace GlobalIdentityService.Dto
{
    public class PrivilegeRequests
    {
    }
    public record CreatePrivilegeRequest(
        string Name,
        string? Description
        );
    public record PatchPrivilegeRequest(
        string? Name,
        string? Description
        );
}
