using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SharedKernel.Exceptions;

namespace Hivify.Api.Exceptions;

public sealed class ApiExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ApiExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        var mapping = MapException(exception);

        if (mapping.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception while processing {Method} {Path}. TraceId: {TraceId}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = mapping.StatusCode;

        var problemDetails = new ProblemDetails
        {
            Status = mapping.StatusCode,
            Title = mapping.Title,
            Detail = mapping.Detail,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });

        return true;
    }

    private static ExceptionMapping MapException(Exception exception)
    {
        return exception switch
        {
            ArgumentException => new(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "The request contains invalid input."),
            DomainException domainException when IsConflict(domainException.Message) => new(
                StatusCodes.Status409Conflict,
                "Conflict",
                "The request conflicts with the current state of the resource."),
            DomainException => new(
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "The request contains invalid input."),
            UnauthorizedAccessException unauthorizedException when IsForbidden(unauthorizedException.Message) => new(
                StatusCodes.Status403Forbidden,
                "Forbidden",
                "You are not allowed to perform this operation."),
            UnauthorizedAccessException => new(
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "Authentication is required to perform this operation."),
            KeyNotFoundException => new(
                StatusCodes.Status404NotFound,
                "Not Found",
                "The requested resource was not found."),
            InvalidOperationException invalidOperationException when IsNotFound(invalidOperationException.Message) => new(
                StatusCodes.Status404NotFound,
                "Not Found",
                "The requested resource was not found."),
            InvalidOperationException invalidOperationException when IsConfigurationError(invalidOperationException.Message) => new(
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred while processing the request."),
            InvalidOperationException => new(
                StatusCodes.Status409Conflict,
                "Conflict",
                "The request conflicts with the current state of the resource."),
            _ => new(
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred while processing the request.")
        };
    }

    private static bool IsForbidden(string message) =>
        message.Contains("only", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("does not match", StringComparison.OrdinalIgnoreCase);

    private static bool IsNotFound(string message) =>
        message.Contains("not found", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("does not exist", StringComparison.OrdinalIgnoreCase);

    private static bool IsConfigurationError(string message) =>
        message.Contains("not configured", StringComparison.OrdinalIgnoreCase);

    private static bool IsConflict(string message) =>
        message.Contains("already", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("redan", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("deleted", StringComparison.OrdinalIgnoreCase);

    private sealed record ExceptionMapping(
        int StatusCode,
        string Title,
        string Detail);
}
