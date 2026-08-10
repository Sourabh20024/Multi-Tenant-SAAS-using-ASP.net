using MediatR;
using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;

namespace PGMS.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that wraps command handlers in a database transaction.
/// Only applies to requests implementing <see cref="ICommand{TResponse}"/>.
/// Queries (read-only operations) bypass this behavior — no transaction overhead.
/// The actual transaction is delegated to IUnitOfWork to avoid EF Core dependency here.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResponse>(
    IUnitOfWork unitOfWork,
    ILogger<TransactionBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICommand<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            logger.LogDebug("Beginning transaction for {RequestName}", requestName);
            var response = await next(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogDebug("Transaction committed for {RequestName}", requestName);
            return response;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogError(ex, "Transaction rolled back for {RequestName}", requestName);
            throw;
        }
    }
}

/// <summary>Marker interface for write commands that require transaction wrapping.</summary>
public interface ICommand<TResponse> { }

/// <summary>Marker interface for commands with no return value.</summary>
public interface ICommand : ICommand<Unit> { }
