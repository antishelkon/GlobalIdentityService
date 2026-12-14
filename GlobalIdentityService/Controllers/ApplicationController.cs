using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto.Application;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GlobalIdentityService.Controllers;

[ApiController]
[Route("api/applications")]
[Tags("Applications")]
[Authorize(Policy = "IdentityApi")]
[RequirePrivilege(Privileges.ManageApplications, AllowSelf = false)]
public class ApplicationController(ApplicationService applicationService) : ControllerBase
{
    [SwaggerOperation(
        Summary = "Get application",
        Description = "Returns application information by ID")]
    [SwaggerResponse(200, "Application found", typeof(ApplicationResponse))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpGet("{id:long:min(1)}")]
    public async Task<ActionResult<ApplicationResponse>> GetApplication([FromRoute] long id, CancellationToken cancellationToken)
    {
        var application = await applicationService.GetApplicationInfoAsync(id, cancellationToken);

        return Ok(application);
    }

    [SwaggerOperation(
        Summary = "Create application",
        Description = "Registers a new application")]
    [SwaggerResponse(201, "Application created successfully", typeof(long))]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(409, "Application code already exists", typeof(ProblemDetails))]
    [HttpPost]
    public async Task<IActionResult> CreateApplication([FromBody] CreateApplicationRequest request, CancellationToken cancellationToken)
    {
        long id = await applicationService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetApplication), new { id }, id);
    }

    [SwaggerOperation(
        Summary = "Update application",
        Description = "Replaces all editable application fields")]
    [SwaggerResponse(204, "Application updated successfully")]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpPut("{id:long:min(1)}")]
    public async Task<IActionResult> UpdateApplication([FromRoute] long id, 
        [FromBody] UpdateApplicationRequest request, CancellationToken cancellationToken)
    {
        await applicationService.UpdateAsync(id, request, cancellationToken);

        return NoContent();
    }

    [SwaggerOperation(
        Summary = "Patch application",
        Description = "Updates specified application fields")]
    [SwaggerResponse(204, "Application patched successfully")]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpPatch("{id:long:min(1)}")]
    public async Task<IActionResult> PatchApplication([FromRoute] long id, 
        [FromBody] PatchApplicationRequest request, CancellationToken cancellationToken)
    {
        await applicationService.PatchAsync(id, request, cancellationToken);

        return NoContent();
    }

    [SwaggerOperation(
        Summary = "Set application enabled status",
        Description = "Enables or disables an application")]
    [SwaggerResponse(204, "Application status updated successfully")]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpPut("{id:long:min(1)}/enabled")]
    public async Task<IActionResult> SetApplicationEnabled([FromRoute] long id, 
        [FromBody] SetApplicationEnabledRequest request, CancellationToken cancellationToken)
    {
        await applicationService.SetEnabledAsync(id, request.Enabled, cancellationToken);

        return NoContent();
    }

    [SwaggerOperation(
    Summary = "Get applications",
    Description = "Returns all applications with an optional enabled filter")]
    [SwaggerResponse(200, "Applications retrieved successfully",
    typeof(List<ApplicationResponse>))]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ApplicationResponse>>> GetApplications(
        [FromQuery] bool? enabled, CancellationToken cancellationToken)
    {
        var applications = await applicationService.GetAllAsync(enabled, cancellationToken);

        return Ok(applications);
    }

    [SwaggerOperation(
    Summary = "Get application by code",
    Description = "Returns application information by its unique code")]
    [SwaggerResponse(200, "Application found", typeof(ApplicationResponse))]
    [SwaggerResponse(400, "Validation error", typeof(ProblemDetails))]
    [SwaggerResponse(401, "Unauthorized")]
    [SwaggerResponse(403, "Access denied")]
    [SwaggerResponse(404, "Application not found", typeof(ProblemDetails))]
    [HttpGet("by-code/{code}")]
    public async Task<ActionResult<ApplicationResponse>> GetApplicationByCode(
        [FromRoute] string code,CancellationToken cancellationToken)
    {
        var application = await applicationService.GetByCodeAsync(code, cancellationToken);

        return Ok(application);
    }
}