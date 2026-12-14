using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GlobalIdentityService.Controllers;

[ApiController]
[Route("api/applications/{applicationId:long:min(1)}/privileges")]
[Tags("Privileges")]
[Authorize(Policy = "IdentityApi")]
[RequirePrivilege(Privileges.ManagePrivileges, AllowSelf = false)]
public class PrivilegeController(PrivilegeService privilegeService) : ControllerBase
{
    [SwaggerOperation(
        Summary = "Get privileges",
        Description = "Returns all privileges of the specified application")]
    [SwaggerResponse(200, "Privileges retrieved successfully",
        typeof(List<PrivilegeResponse>))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PrivilegeResponse>>> GetPrivileges(
        [FromRoute] long applicationId, CancellationToken cancellationToken)
    {
        var privileges = await privilegeService.GetAllAsync(applicationId, cancellationToken);

        return Ok(privileges);
    }

    [SwaggerOperation(
        Summary = "Get privilege",
        Description = "Returns privilege information by ID")]
    [SwaggerResponse(200, "Privilege found", typeof(PrivilegeResponse))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Privilege not found", typeof(ProblemDetails))]
    [HttpGet("{id:long:min(1)}")]
    public async Task<ActionResult<PrivilegeResponse>> GetPrivilege([FromRoute] long applicationId,
        [FromRoute] long id, CancellationToken cancellationToken)
    {
        var privilege = await privilegeService.GetPrivilegeInfoAsync(id, applicationId, cancellationToken);

        return Ok(privilege);
    }

    [SwaggerOperation(
        Summary = "Create privilege",
        Description = "Creates a new privilege in the specified application")]
    [SwaggerResponse(201, "Privilege created successfully", typeof(long))]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [SwaggerResponse(409, "Privilege already exists", typeof(ProblemDetails))]
    [HttpPost]
    public async Task<IActionResult> CreatePrivilege([FromRoute] long applicationId,
        [FromBody] CreatePrivilegeRequest request, CancellationToken cancellationToken)
    {
        long id = await privilegeService.CreatePrivilegeAsync(applicationId, request, cancellationToken);

        return CreatedAtAction(nameof(GetPrivilege), new { applicationId, id }, id);
    }

    [SwaggerOperation(
        Summary = "Patch privilege",
        Description = "Updates specified privilege fields")]
    [SwaggerResponse(204, "Privilege updated successfully")]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Privilege not found", typeof(ProblemDetails))]
    [SwaggerResponse(409, "Privilege already exists", typeof(ProblemDetails))]
    [HttpPatch("{id:long:min(1)}")]
    public async Task<IActionResult> PatchPrivilege([FromRoute] long applicationId, [FromRoute] long id,
        [FromBody] PatchPrivilegeRequest request, CancellationToken cancellationToken)
    {
        await privilegeService.PatchPrivilegeAsync(id, applicationId, request, cancellationToken);

        return NoContent();
    }
}