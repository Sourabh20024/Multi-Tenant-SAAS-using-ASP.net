using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using ValidationException = PGMS.Shared.Exceptions.ValidationException;
using ValidationError = PGMS.Shared.Exceptions.ValidationError;

namespace PGMS.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs all registered FluentValidation validators
/// for any command/query before the handler executes.
/// Throws <see cref="Shared.Exceptions.ValidationException"/> on failure — the global
/// exception middleware converts this to HTTP 400 with structured field errors.
/// </summary>
/// <typeparam name="TRequest">Command or query type.</typeparam>
/// <typeparam name="TResponse">Handler response type.</typeparam>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators,
    ILogger<ValidationBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .Where(r => r.Errors.Count > 0)
            .SelectMany(r => r.Errors)
            .Select(f => new ValidationError(f.PropertyName, f.ErrorMessage))
            .ToList();

        if (failures.Count > 0)
        {
            logger.LogWarning("Validation failed for {RequestType} with {ErrorCount} error(s).",
                typeof(TRequest).Name, failures.Count);

            throw new ValidationException(failures);
        }

        return await next(cancellationToken);
    }
}
