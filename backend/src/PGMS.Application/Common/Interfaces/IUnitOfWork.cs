namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Represents a database transaction handle.
/// Abstracts EF Core database transactions from the Application layer.
/// </summary>
public interface IDbTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Unit of Work abstraction for coordinating transactions.
/// The Application layer uses this — never EF DbContext directly.
/// </summary>
public interface IUnitOfWork
{
    Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
