using Agenda.Application.Common.Exceptions;
using Agenda.Application.Users.Commands.Login;
using Agenda.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ApplicationException = Agenda.Application.Common.Exceptions.ApplicationException;

namespace Agenda.Api.Middleware;

/// <summary>
/// Single translation point from domain and application failures to HTTP.
/// Every response is an RFC 7807 problem document carrying the business rule
/// code, so the SPA can react to a rule without parsing prose.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = Translate(exception);

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        if (problem.Status >= 500)
        {
            logger.LogError(exception, "Unhandled failure on {Path}", httpContext.Request.Path);
        }

        problem.Instance = httpContext.Request.Path;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });
    }

    private static ProblemDetails Translate(Exception exception) => exception switch
    {
        InputValidationException validation => new ValidationProblemDetails(validation.Errors)
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "Validation failed",
            Detail = validation.Message,
            Extensions = { ["code"] = validation.Code },
        },

        NotFoundException notFound => Problem(
            StatusCodes.Status404NotFound, "Resource not found", notFound.Message, notFound.Code),

        ForbiddenException forbidden => Problem(
            StatusCodes.Status403Forbidden, "Forbidden", forbidden.Message, forbidden.Code),

        ConflictException conflict => Problem(
            StatusCodes.Status409Conflict, "Business rule violated", conflict.Message, conflict.Code),

        InvalidCredentialsException credentials => Problem(
            StatusCodes.Status401Unauthorized, "Authentication failed", credentials.Message, credentials.Code),

        ApplicationException application => Problem(
            StatusCodes.Status400BadRequest, "Request rejected", application.Message, application.Code),

        // A value object or an aggregate refused the input: this is a 400,
        // the rule code tells the client which rule fired.
        DomainException domain => Problem(
            StatusCodes.Status400BadRequest, "Business rule violated", domain.Message, domain.Code),

        OperationCanceledException => Problem(
            ClientClosedRequest,
            "Request cancelled",
            "The client closed the request.",
            "request.cancelled"),

        _ => Problem(
            StatusCodes.Status500InternalServerError,
            "Unexpected error",
            "An unexpected error occurred. Please try again.",
            "server.error"),
    };

    /// <summary>Non standard status used by nginx and friends for a cancelled request.</summary>
    private const int ClientClosedRequest = 499;

    private static ProblemDetails Problem(int status, string title, string detail, string code) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Extensions = { ["code"] = code },
    };
}
