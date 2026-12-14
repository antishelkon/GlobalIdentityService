using GlobalIdentityService.Authorization;
using GlobalIdentityService.Dto;
using GlobalIdentityService.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GlobalIdentityService.Controllers;

[ApiController]
[Route("api/applications/{applicationId:long:min(1)}/clients")]
[Tags("OAuth Clients")]
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
[RequirePrivilege("ManageOAuthClients", AllowSelf = false)]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class OAuthClientsController(OAuthClientService clients) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Список OAuth-клиентов приложения")]
    [ProducesResponseType(typeof(IReadOnlyList<OAuthClientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<OAuthClientResponse>>> GetAll(
        [FromRoute] long applicationId, CancellationToken cancellationToken)
    {
        var result = await clients.GetClientsByApplicationIdAsync(applicationId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [EndpointSummary("Получить OAuth-клиента без секрета")]
    [ProducesResponseType(typeof(OAuthClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OAuthClientResponse>> GetById(
        [FromRoute] long applicationId, [FromRoute] string id, CancellationToken cancellationToken)
    {
        var client = await clients.GetClientByIdAsync(applicationId, id, cancellationToken);
        return Ok(client);
    }

    [HttpPost]
    [Consumes("application/json")]
    [EndpointSummary("Создать OAuth-клиента. Секрет confidential-клиента возвращается только при выдаче")]
    [ProducesResponseType(typeof(CreateOAuthClientResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateOAuthClientResponse>> Create(
        [FromRoute] long applicationId, [FromBody] CreateOAuthClientRequest request,
        CancellationToken cancellationToken)
    {
        var result = await clients.CreateClientAsync(applicationId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { applicationId, id = result.Id }, result);
    }

    [HttpPatch("{id}")]
    [Consumes("application/json")]
    [EndpointSummary("Изменить настройки клиента. Переданный список RedirectUris заменяет прежний")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Patch(
        [FromRoute] long applicationId, [FromRoute] string id,
        [FromBody] PatchOAuthClientRequest request, CancellationToken cancellationToken)
    {
        await clients.PatchClientAsync(applicationId, id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [EndpointSummary("Удалить OAuth-клиента и его связь с приложением")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [FromRoute] long applicationId, [FromRoute] string id, CancellationToken cancellationToken)
    {
        await clients.DeleteClientAsync(applicationId, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id}/rotate-secret")]
    [EndpointSummary("Заменить секрет confidential-клиента. Предыдущий секрет перестанет работать")]
    [ProducesResponseType(typeof(CreateOAuthClientResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateOAuthClientResponse>> RotateSecret(
        [FromRoute] long applicationId, [FromRoute] string id, CancellationToken cancellationToken)
    {
        var result = await clients.RegenerateClientSecretAsync(applicationId, id, cancellationToken);
        return Ok(result);
    }

    [HttpGet("~/api/oauth-clients/antiforgery")]
    [EndpointSummary("Получить CSRF-токен текущего администратора для POST, PATCH и DELETE")]
    [ProducesResponseType(typeof(AntiforgeryResponse), StatusCodes.Status200OK)]
    public ActionResult<AntiforgeryResponse> GetAntiforgeryToken([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        if (tokens.HeaderName is null || tokens.RequestToken is null)
            throw new InvalidOperationException("Configure an antiforgery header for the admin API.");

        return Ok(new AntiforgeryResponse(tokens.HeaderName, tokens.RequestToken));
    }
}

public sealed record AntiforgeryResponse(string HeaderName, string RequestToken);
