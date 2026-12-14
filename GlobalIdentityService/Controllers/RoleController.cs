using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GlobalIdentityService.Controllers;

[ApiController]
[Route("api/applications/{applicationId:long:min(1)}/roles")]
[Tags("Roles")]
[Authorize(Policy = "IdentityApi")]
[RequirePrivilege(Privileges.ManageRoles, AllowSelf = false)]
public class RoleController(RoleService roleService) : ControllerBase
{
    [SwaggerOperation(
        Summary = "Get roles",
        Description = "Returns all roles of the specified application")]
    [SwaggerResponse(200, "Roles retrieved successfully",
        typeof(List<RoleResponse>))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RoleResponse>>> GetRoles(
        [FromRoute] long applicationId, CancellationToken cancellationToken)
    {
        var roles = await roleService.GetAllAsync(applicationId, cancellationToken);

        return Ok(roles);
    }

    [SwaggerOperation(
        Summary = "Get role",
        Description = "Returns role information by ID")]
    [SwaggerResponse(200, "Role found", typeof(RoleResponse))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role not found", typeof(ProblemDetails))]
    [HttpGet("{id:long:min(1)}")]
    public async Task<ActionResult<RoleResponse>> GetRole([FromRoute] long applicationId,[FromRoute] long id,
        CancellationToken cancellationToken)
    {
        var role = await roleService.GetRoleInfoAsync(id, applicationId, cancellationToken);

        return Ok(role);
    }

    [SwaggerOperation(
        Summary = "Create role",
        Description = "Creates a new role in the specified application")]
    [SwaggerResponse(201, "Role created successfully", typeof(long))]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [SwaggerResponse(409, "Role already exists", typeof(ProblemDetails))]
    [HttpPost]
    public async Task<IActionResult> CreateRole([FromRoute] long applicationId,
        [FromBody] CreateRoleRequest request, CancellationToken cancellationToken)
    {
        long id = await roleService.CreateRoleAsync(applicationId, request, cancellationToken);

        return CreatedAtAction(nameof(GetRole), new { applicationId, id }, id);
    }

    [SwaggerOperation(
        Summary = "Patch role",
        Description = "Updates specified role fields")]
    [SwaggerResponse(204, "Role updated successfully")]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role not found", typeof(ProblemDetails))]
    [SwaggerResponse(409, "Role already exists", typeof(ProblemDetails))]
    [HttpPatch("{id:long:min(1)}")]
    public async Task<IActionResult> PatchRole([FromRoute] long applicationId,
        [FromRoute] long id, [FromBody] PatchRoleRequest request, CancellationToken cancellationToken)
    {
        await roleService.PatchRoleAsync(id, applicationId, request, cancellationToken);

        return NoContent();
    }

    [SwaggerOperation(
        Summary = "Delete role",
        Description = "Deletes the specified role")]
    [SwaggerResponse(204, "Role deleted successfully")]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role not found", typeof(ProblemDetails))]
    [HttpDelete("{id:long:min(1)}")]
    public async Task<IActionResult> DeleteRole([FromRoute] long applicationId,
        [FromRoute] long id, CancellationToken cancellationToken)
    {
        await roleService.DeleteRoleAsync(id, applicationId, cancellationToken);

        return NoContent();
    }

    [SwaggerOperation(
        Summary = "Get role privileges",
        Description = "Returns all privileges assigned to the specified role")]
    [SwaggerResponse(200, "Privileges retrieved successfully",
        typeof(List<PrivilegeResponse>))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role not found", typeof(ProblemDetails))]
    [HttpGet("{id:long:min(1)}/privileges")]
    public async Task<ActionResult<IReadOnlyList<PrivilegeResponse>>> GetRolePrivileges(
        [FromRoute] long applicationId, [FromRoute] long id, CancellationToken cancellationToken)
    {
        var privileges = await roleService.GetRolePrivilegesAsync(id, applicationId, cancellationToken);

        return Ok(privileges);
    }

    [SwaggerOperation(
        Summary = "Assign privilege to role",
        Description = "Assigns a privilege to the specified role")]
    [SwaggerResponse(201, "Privilege assigned successfully")]
    [SwaggerResponse(204, "Privilege is already assigned")]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role or privilege not found", typeof(ProblemDetails))]
    [HttpPut("{id:long:min(1)}/privileges/{privilegeId:long:min(1)}")]
    public async Task<IActionResult> AssignPrivilegeToRole([FromRoute] long applicationId,
        [FromRoute] long id, [FromRoute] long privilegeId, CancellationToken cancellationToken)
    {
        bool assigned = await roleService.AssignPrivilegeToRoleAsync(
            applicationId, id, privilegeId, cancellationToken);

        if (!assigned)
            return NoContent();

        return StatusCode(StatusCodes.Status201Created);
    }

    [SwaggerOperation(
        Summary = "Revoke privilege from role",
        Description = "Removes a privilege from the specified role")]
    [SwaggerResponse(204, "Privilege revoked successfully")]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Role, privilege or assignment not found",
        typeof(ProblemDetails))]
    [HttpDelete("{id:long:min(1)}/privileges/{privilegeId:long:min(1)}")]
    public async Task<IActionResult> RevokePrivilegeFromRole([FromRoute] long applicationId,
        [FromRoute] long id, [FromRoute] long privilegeId, CancellationToken cancellationToken)
    {
        await roleService.RevokePrivilegeFromRoleAsync(
            applicationId, id, privilegeId, cancellationToken);

        return NoContent();
    }
}