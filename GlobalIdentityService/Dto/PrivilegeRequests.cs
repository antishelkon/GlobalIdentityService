namespace GlobalIdentityService.Dto
{
    public class PrivilegeRequests
    {
    }
    public record CreatePrivilegeRequest(
        long ApplicationId,
        string Name,
        string? Description
        );
    public record PatchPrivilegeRequest(
        string? Name,
        string? Description
        );
}
