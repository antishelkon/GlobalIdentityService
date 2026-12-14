using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Swashbuckle.AspNetCore.Annotations;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace GlobalIdentityService.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Tags("Users")]
    [Authorize(Policy = "IdentityApi")]
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;

        public UserController(UserService userService)
        {
            _userService = userService;
        }

        // CREATE USER

        [SwaggerOperation(
            Summary = "Create user",
            Description = "Creates a new user account")]
        [SwaggerResponse(201, "User created successfully", typeof(long))]
        [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
        [SwaggerResponse(409, "Username or email already exists", typeof(ProblemDetails))]
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
        {
            long id = await _userService.CreateUserAsync(request, cancellationToken);

            return CreatedAtAction(nameof(GetUser), new { id }, id);
        }

        // GET CURRENT USER

        [SwaggerOperation(
            Summary = "Get current user",
            Description = "Returns the authenticated user's profile")]
        [SwaggerResponse(200, "User found", typeof(UserResponse))]
        [SwaggerResponse(400, "User is deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [HttpGet("me")]
        public async Task<ActionResult<UserResponse>> GetCurrentUser(CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            var user = await _userService.GetUserInfoAsync(userId, cancellationToken);

            return Ok(user);
        }

        // GET USER

        [SwaggerOperation(
            Summary = "Get user",
            Description = "Returns basic user profile information")]
        [SwaggerResponse(200, "User found", typeof(UserResponse))]
        [SwaggerResponse(400, "User is deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = true)]
        [HttpGet("{id:long:min(1)}")]
        public async Task<ActionResult<UserResponse>> GetUser([FromRoute] long id,CancellationToken cancellationToken)
        {
            var user = await _userService.GetUserInfoAsync(id, cancellationToken);

            return Ok(user);
        }

        // GET USER DETAILS

        [SwaggerOperation(
            Summary = "Get user details",
            Description = "Returns full user information, including deleted accounts")]
        [SwaggerResponse(200, "User found", typeof(UserDetailsResponse))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = false)]
        [HttpGet("{id:long:min(1)}/details")]
        public async Task<ActionResult<UserDetailsResponse>> GetUserDetails([FromRoute] long id, CancellationToken cancellationToken)
        {
            var user = await _userService.GetUserDetailsAsync(id, cancellationToken);

            return Ok(user);
        }

        // PATCH USER

        [SwaggerOperation(
            Summary = "Patch user",
            Description = "Updates the specified user profile fields")]
        [SwaggerResponse(204, "User updated successfully")]
        [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [SwaggerResponse(409, "Username already exists", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = true)]
        [HttpPatch("{id:long:min(1)}")]
        public async Task<IActionResult> PatchUser([FromRoute] long id, [FromBody] PatchUserRequest request,
            CancellationToken cancellationToken)
        {
            await _userService.PatchUserAsync(id, request, cancellationToken);

            return NoContent();
        }

        // DELETE USER

        [SwaggerOperation(
            Summary = "Delete user",
            Description = "Marks the user account as deleted")]
        [SwaggerResponse(204, "User deleted successfully")]
        [SwaggerResponse(400, "User is already deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = true)]
        [HttpDelete("{id:long:min(1)}")]
        public async Task<IActionResult> DeleteUser([FromRoute] long id, CancellationToken cancellationToken)
        {
            await _userService.DeleteUserAsync(id, cancellationToken);

            return NoContent();
        }

        // CHANGE PASSWORD

        [SwaggerOperation(
            Summary = "Change password",
            Description = "Changes the authenticated user's password")]
        [SwaggerResponse(204, "Password changed successfully")]
        [SwaggerResponse(400, "Validation error or incorrect password", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User not found", typeof(ProblemDetails))]
        [HttpPost("me/change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            await _userService.ChangePasswordAsync(userId, request, cancellationToken);

            return NoContent();
        }

        // GET USER ROLE

        [SwaggerOperation(
            Summary = "Get user role",
            Description = "Returns information about an assigned role")]
        [SwaggerResponse(200, "User role found", typeof(UserRoleResponse))]
        [SwaggerResponse(400, "User is deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User, role or assignment not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUserRoles, AllowSelf = false)]
        [HttpGet("{id:long:min(1)}/applications/{applicationId:long:min(1)}/roles/{roleId:long:min(1)}")]
        public async Task<ActionResult<UserRoleResponse>> GetUserRole([FromRoute] long id, 
            [FromRoute] long applicationId,[FromRoute] long roleId, CancellationToken cancellationToken)
        {
            var userRole = await _userService.GetUserRoleAsync(id, applicationId, roleId, cancellationToken);

            return Ok(userRole);
        }

        // ASSIGN ROLE

        [SwaggerOperation(
            Summary = "Assign role to user",
            Description = "Assigns an application role to the specified user")]
        [SwaggerResponse(201, "Role assigned successfully")]
        [SwaggerResponse(204, "Role is already assigned")]
        [SwaggerResponse(400, "User is deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User or role not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUserRoles, AllowSelf = false)]
        [HttpPut("{id:long:min(1)}/applications/{applicationId:long:min(1)}/roles/{roleId:long:min(1)}")]
        public async Task<IActionResult> AssignRoleToUser([FromRoute] long id, [FromRoute] long applicationId,
            [FromRoute] long roleId, CancellationToken cancellationToken)
        {
            bool assigned = await _userService.AssignRoleToUserAsync(id, applicationId, roleId, cancellationToken);

            if (!assigned)
                return NoContent();

            return CreatedAtAction(nameof(GetUserRole), new { id, applicationId, roleId }, null);
        }

        // REVOKE ROLE

        [SwaggerOperation(
            Summary = "Revoke role from user",
            Description = "Removes an assigned role from the specified user")]
        [SwaggerResponse(204, "Role revoked successfully")]
        [SwaggerResponse(400, "User is deleted", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [SwaggerResponse(404, "User, role or assignment not found", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUserRoles, AllowSelf = false)]
        [HttpDelete("{id:long:min(1)}/applications/{applicationId:long:min(1)}/roles/{roleId:long:min(1)}")]
        public async Task<IActionResult> RevokeRoleFromUser([FromRoute] long id,
            [FromRoute] long applicationId, [FromRoute] long roleId,
            CancellationToken cancellationToken)
        {
            await _userService.RevokeRoleFromUserAsync(id, applicationId, roleId, cancellationToken);
            return NoContent();
        }

        // GET USERS

        [SwaggerOperation(
            Summary = "Get users",
            Description = "Returns a paginated list of users with optional search and filters")]
        [SwaggerResponse(200, "Users retrieved successfully",typeof(PaginatedResponse<UserDetailsResponse>))]
        [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
        [SwaggerResponse(401, "Unauthorized")]
        [SwaggerResponse(403, "Access denied")]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = false)]
        [HttpGet]
        public async Task<ActionResult<PaginatedResponse<UserDetailsResponse>>> GetUsers(
            [FromQuery] GetUsersRequest request,CancellationToken cancellationToken)
        {
            var users = await _userService.GetUsersAsync(request, cancellationToken);

            return Ok(users);
        }

        private bool TryGetCurrentUserId(out long userId)
        {
            return long.TryParse(User.GetClaim(Claims.Subject), out userId) && userId > 0;
        }
    }
}