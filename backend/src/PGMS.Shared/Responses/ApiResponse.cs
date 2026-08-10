namespace PGMS.Shared.Responses;

/// <summary>
/// Standard API response envelope used by every endpoint in the platform.
/// Enforces consistent JSON response structure per API_Standards.md.
/// </summary>
/// <typeparam name="T">The type of the data payload.</typeparam>
public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public IReadOnlyList<string>? Errors { get; init; }
    public string? TraceId { get; init; }

    private ApiResponse() { }

    public static ApiResponse<T> Ok(T data, string message = "Operation successful", string? traceId = null)
        => new() { Success = true, Message = message, Data = data, TraceId = traceId };

    public static ApiResponse<T> Fail(string message, IReadOnlyList<string>? errors = null, string? traceId = null)
        => new() { Success = false, Message = message, Errors = errors, TraceId = traceId };

    public static ApiResponse<T> Fail(IReadOnlyList<string> errors, string message = "Validation failed", string? traceId = null)
        => new() { Success = false, Message = message, Errors = errors, TraceId = traceId };
}

/// <summary>Non-generic version of ApiResponse for operations that don't return data (e.g. 204 No Content equivalent).</summary>
public sealed class ApiResponse
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<string>? Errors { get; init; }
    public string? TraceId { get; init; }

    private ApiResponse() { }

    public static ApiResponse Ok(string message = "Operation successful", string? traceId = null)
        => new() { Success = true, Message = message, TraceId = traceId };

    public static ApiResponse Fail(string message, IReadOnlyList<string>? errors = null, string? traceId = null)
        => new() { Success = false, Message = message, Errors = errors, TraceId = traceId };
}
