using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GlobalIdentityService.Controllers
{
    [ApiController]
    [Route("api/users")]
    [Tags("Users")]
    public class UserController : ControllerBase
    {
        private readonly UserService _userService;

        public UserController(UserService userService)
        {
            _userService = userService;
        }

        [SwaggerOperation(
            Summary = "Create user",
            Description = "Creates a new user account")]
        [SwaggerResponse(201, "User created successfully", typeof(long))]
        [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
        [SwaggerResponse(409, "Username or email already exists", typeof(ProblemDetails))]
        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest createUserRequest, CancellationToken cancellationToken)
        {
            long id = await _userService.CreateUserAsync(createUserRequest, cancellationToken);
            return Created($"/api/users/{id}", id);
        }

        [SwaggerOperation(
            Summary = "Patch user",
            Description = "Change user's fields")]
        [SwaggerResponse(201, "User patched successfully", typeof(long))]
        [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
        [SwaggerResponse(409, "Username or email already exists", typeof(ProblemDetails))]
        [RequirePrivilege(Privileges.ManageUsers, AllowSelf = true)]
        [HttpPatch, Route("{id:long}")]
        public async Task<IActionResult> PatchUser([FromRoute] long id, [FromBody] PatchUserRequest patchUserRequest,
            CancellationToken cancellationToken)
        {
            await _userService.PatchUserAsync(id, patchUserRequest, cancellationToken);
            return NoContent();
        }
        
        
    }
}
