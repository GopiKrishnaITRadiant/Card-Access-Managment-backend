namespace CardAccessManagement.Web.Infrastructure;

public sealed record ApiResponse<T>(
    bool Success,
    int StatusCode,
    string Message,
    T? Data,
    IDictionary<string, string[]>? Errors,
    string TraceId);

public static class ApiResponse
{
    public static ApiResponse<T> Ok<T>(
        T data,
        string message = "Request completed successfully.",
        int statusCode = StatusCodes.Status200OK,
        string? traceId = null)
    {
        return new ApiResponse<T>(
            Success: true,
            StatusCode: statusCode,
            Message: message,
            Data: data,
            Errors: null,
            TraceId: traceId ?? string.Empty);
    }

    public static ApiResponse<object?> OkMessage(
        string message = "Request completed successfully.",
        int statusCode = StatusCodes.Status200OK,
        string? traceId = null)
    {
        return new ApiResponse<object?>(
            Success: true,
            StatusCode: statusCode,
            Message: message,
            Data: null,
            Errors: null,
            TraceId: traceId ?? string.Empty);
    }

    public static ApiResponse<object?> Fail(
        int statusCode,
        string message,
        IDictionary<string, string[]>? errors = null,
        string? traceId = null)
    {
        return new ApiResponse<object?>(
            Success: false,
            StatusCode: statusCode,
            Message: message,
            Data: null,
            Errors: errors,
            TraceId: traceId ?? string.Empty);
    }
}
