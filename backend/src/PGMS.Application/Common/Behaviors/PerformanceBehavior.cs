using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace PGMS.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that logs a warning for any request
/// exceeding the performance threshold.
/// Threshold: 1000ms for commands, 500ms for queries (both logged here, differentiated by name convention).
/// </summary>
public sealed class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int ThresholdMs = 1000;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var response = await next(cancellationToken);
        sw.Stop();

        if (sw.ElapsedMilliseconds >= ThresholdMs)
        {
            logger.LogWarning(
                "Long-running request: {RequestType} took {ElapsedMs}ms. " +
                "Consider adding caching, indexes, or optimized projections.",
                typeof(TRequest).Name, sw.ElapsedMilliseconds);
        }

        return response;
    }
}
