using CardAccessManagement.Application.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace CardAccessManagement.Web.Infrastructure;

/// <summary>
/// Converts application and unhandled exceptions into a unified <see cref="ApiResponse{T}"/>
/// payload with consistent <c>success</c>, <c>statusCode</c>, <c>message</c>, <c>data</c>,
/// <c>errors</c>, and <c>traceId</c> fields.
/// </summary>
public class ProblemDetailsExceptionHandler(ILogger<ProblemDetailsExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        var (statusCode, response) = exception switch
        {
            ValidationException ve => (
                StatusCodes.Status400BadRequest,
                ApiResponse.Fail(
                    StatusCodes.Status400BadRequest,
                    ve.Message,
                    ve.Errors,
                    traceId)),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                ApiResponse.Fail(
                    StatusCodes.Status400BadRequest,
                    "The request body is invalid or malformed.",
                    traceId: traceId)),

            NotFoundException ne => (
                StatusCodes.Status404NotFound,
                ApiResponse.Fail(
                    StatusCodes.Status404NotFound,
                    string.IsNullOrWhiteSpace(ne.Message) ? "The specified resource was not found." : ne.Message,
                    traceId: traceId)),

            ConflictException ce => (
                StatusCodes.Status409Conflict,
                ApiResponse.Fail(
                    StatusCodes.Status409Conflict,
                    string.IsNullOrWhiteSpace(ce.Message) ? "A conflict occurred with the current state of the resource." : ce.Message,
                    traceId: traceId)),

            UnauthorizedAccessException uae => (
                StatusCodes.Status401Unauthorized,
                ApiResponse.Fail(
                    StatusCodes.Status401Unauthorized,
                    string.IsNullOrWhiteSpace(uae.Message) ? "Unauthorized." : uae.Message,
                    traceId: traceId)),

            ForbiddenAccessException fae => (
                StatusCodes.Status403Forbidden,
                ApiResponse.Fail(
                    StatusCodes.Status403Forbidden,
                    string.IsNullOrWhiteSpace(fae.Message) ? "Forbidden." : fae.Message,
                    traceId: traceId)),

            _ => (
                StatusCodes.Status500InternalServerError,
                ApiResponse.Fail(
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred.",
                    traceId: traceId))
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception (TraceId: {TraceId})", traceId);
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        return true;
    }
}
