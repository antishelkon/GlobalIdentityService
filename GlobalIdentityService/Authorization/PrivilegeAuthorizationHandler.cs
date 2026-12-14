using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;

namespace GlobalIdentityService.Authorization
{
    public class PrivilegeAuthorizationHandler : AuthorizationHandler<PrivilegeRequirement, HttpContext>
    {
        private readonly ILogger<PrivilegeAuthorizationHandler> _logger;
        private readonly PermissionService _permissionService;

        public PrivilegeAuthorizationHandler(ILogger<PrivilegeAuthorizationHandler> logger, PermissionService permissionService)
        {
            _logger = logger;
            _permissionService = permissionService;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PrivilegeRequirement requirement, HttpContext httpContext)
        {
            if (context.User.Identity?.IsAuthenticated != true)
                return;

            if (!long.TryParse(context.User.FindFirst("sub")?.Value, out var userId))
                return;

            if (requirement.AllowSelf)
            {
                if (!long.TryParse(httpContext.Request.RouteValues["id"]?.ToString(), out var reqId))
                    return;

                if (userId == reqId)
                {
                    context.Succeed(requirement);
                    return;
                }
            }
            
            if(await _permissionService.HasPrivilegeAsync(userId, "IDENTITY",
                requirement.Privilege, httpContext.RequestAborted))
            {
                context.Succeed(requirement);
            }
        }
    }
}
