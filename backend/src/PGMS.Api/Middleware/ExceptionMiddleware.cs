using System.Net;
using System.Text.Json;
using PGMS.Shared.Exceptions;
using PGMS.Shared.Responses;

namespace PGMS.Api.Middleware;

/// <summary>
/// Global exception handling middleware.
/// Catches all unhandled exceptions and converts them to structured ApiResponse JSON.
/// Never returns stack traces — logs them internally via Serilog.
/// </summary>
public sealed class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;

        var (statusCode, message, errors) = exception switch
        {
            ValidationException ve => (
                HttpStatusCode.BadRequest,
                ve.Message,
                ve.Errors.SelectMany(kvp => kvp.Value).ToList() as IReadOnlyList<string>
            ),

            NotFoundException nfe => (
                HttpStatusCode.NotFound,
                nfe.Message,
                null as IReadOnlyList<string>
            ),

            ForbiddenException fe => (
                HttpStatusCode.Forbidden,
                fe.Message,
                null as IReadOnlyList<string>
            ),

            UnauthorizedException ue => (
                HttpStatusCode.Unauthorized,
                ue.Message,
                null as IReadOnlyList<string>
            ),

            ConflictException ce => (
                HttpStatusCode.Conflict,
                ce.Message,
                null as IReadOnlyList<string>
            ),

            PGMS.Domain.Exceptions.DomainException de => (
                HttpStatusCode.BadRequest,
                de.Message,
                null as IReadOnlyList<string>
            ),

            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred. Please try again later.",
                null as IReadOnlyList<string>
            )
        };

        // Log the full exception for internal diagnostics — never expose to client
        if (statusCode == HttpStatusCode.InternalServerError)
            logger.LogError(exception, "Unhandled exception (TraceId: {TraceId})", traceId);
        else
            logger.LogWarning(exception, "Handled exception {ExceptionType} (TraceId: {TraceId})",
                exception.GetType().Name, traceId);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = ApiResponse<object>.Fail(message!, errors, traceId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
