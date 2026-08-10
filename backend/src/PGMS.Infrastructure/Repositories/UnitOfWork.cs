using Microsoft.EntityFrameworkCore.Storage;
using PGMS.Application.Common.Interfaces;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>
/// Wraps EF Core's IDbContextTransaction to implement the Application layer's IDbTransaction interface.
/// Keeps EF details isolated in Infrastructure.
/// </summary>
internal sealed class DbTransactionWrapper(IDbContextTransaction transaction) : IDbTransaction
{
    public async Task CommitAsync(CancellationToken cancellationToken = default)
        => await transaction.CommitAsync(cancellationToken);

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
        => await transaction.RollbackAsync(cancellationToken);

    public async ValueTask DisposeAsync()
        => await transaction.DisposeAsync();
}

/// <summary>
/// Unit of Work implementation backed by PGMSDbContext + EF Core transactions.
/// Registered as Scoped — one instance per HTTP request.
/// </summary>
public sealed class UnitOfWork(PGMSDbContext dbContext) : IUnitOfWork
{
    public async Task<IDbTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        return new DbTransactionWrapper(transaction);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => await dbContext.SaveChangesAsync(cancellationToken);
}
