using Microsoft.AspNetCore.Authorization;

namespace GlobalIdentityService.Authorization
{
    public sealed class RequirePrivilegeAttribute : AuthorizeAttribute, IAuthorizationRequirementData
    {
        public string Privilege { get; }
        public bool AllowSelf { get; set; }

        public RequirePrivilegeAttribute(string privilege)
        {
            Privilege = privilege;
        }

        public IEnumerable<IAuthorizationRequirement> GetRequirements()
        {
            yield return new PrivilegeRequirement(Privilege, AllowSelf);
        }
    }
}
