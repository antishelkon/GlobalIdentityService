using GlobalIdentityService.Exceptions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Server.AspNetCore;
using Props = OpenIddict.Server.AspNetCore.OpenIddictServerAspNetCoreConstants.Properties;

namespace GlobalIdentityService
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            switch (exception)
            {
                case AlreadyExistsException:
                    await HandleAlreadyExistsExceptionAsync(httpContext, (AlreadyExistsException)exception, cancellationToken);
                    return true;

                case ValidationException:
                    await HandleValidationExceptionAsync(httpContext, (ValidationException)exception, cancellationToken);
                    return true;

                case InvalidLoginException:
                    await HandleInvalidLoginExceptionAsync(httpContext, (InvalidLoginException)exception, cancellationToken);
                    return true;

                case OAuthException:
                    await HandleOAuthExceptionAsync(httpContext, (OAuthException)exception);
                    return true;

                case NotFoundException:
                    await HandleNotFoundExceptionAsync(httpContext, (NotFoundException)exception, cancellationToken);
                    return true;

                default:
                    return false;
            }
            
        }

        private async Task HandleAlreadyExistsExceptionAsync(HttpContext httpContext, AlreadyExistsException exception, CancellationToken cancellationToken)
        {
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

            var problem = new ProblemDetails
            {
                Title = $"{exception.Resource} already exists",
                Status = StatusCodes.Status409Conflict,
                Detail = "Enter another value"
            };
            problem.Extensions["fields"] = exception.Fields
                    .Select(field => new
                    {
                        name = field.Name,
                        value = field.Value
                    }).ToArray();
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        }

        private async Task HandleValidationExceptionAsync(HttpContext httpContext, ValidationException exception, CancellationToken cancellationToken)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

            var problem = new ProblemDetails
            {
                Title = $"Validation for {exception.FieldName} failed",
                Status = StatusCodes.Status400BadRequest,
                Detail = exception.Message
            };

            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        }

        private async Task HandleInvalidLoginExceptionAsync(HttpContext httpContext, InvalidLoginException exception, CancellationToken cancellationToken)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

            var problem = new ProblemDetails
            {
                Title = $"Authentication error",
                Status = StatusCodes.Status400BadRequest,
                Detail = exception.Message
            };

            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        }

        private async Task HandleOAuthExceptionAsync(HttpContext httpContext, OAuthException exception)
        {
            var properties = new AuthenticationProperties();

            properties.Items[OpenIddictServerAspNetCoreConstants.Properties.Error] = exception.FieldName;
            properties.Items[OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = exception.Message;

            await httpContext.ForbidAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, properties);
        }

        private async Task HandleNotFoundExceptionAsync(HttpContext httpContext, NotFoundException exception, CancellationToken cancellationToken)
        {
            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

            var problem = new ProblemDetails
            {
                Title = $"{exception.Resource} not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"No {exception.Resource} found with the specified {exception.FieldName}."
            };

            problem.Extensions["resource"] = exception.Resource;
            problem.Extensions["field"] = exception.FieldName;
            problem.Extensions["traceId"] = httpContext.TraceIdentifier;

            await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        }
    }
}
