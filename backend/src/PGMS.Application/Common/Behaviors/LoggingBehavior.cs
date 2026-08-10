using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace PGMS.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that logs the start, end, and duration of every command/query.
/// Warnings are emitted for requests exceeding the performance threshold (500ms).
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        logger.LogInformation("Handling {RequestName}", requestName);

        TResponse response;
        var sw = Stopwatch.StartNew();

        try
        {
            response = await next(cancellationToken);
        }
        finally
        {
            sw.Stop();
            if (sw.ElapsedMilliseconds > 500)
            {
                logger.LogWarning(
                    "Slow request detected: {RequestName} took {ElapsedMs}ms — consider optimization.",
                    requestName, sw.ElapsedMilliseconds);
            }

            logger.LogInformation("Handled {RequestName} in {ElapsedMs}ms", requestName, sw.ElapsedMilliseconds);
        }

        return response;
    }
}
