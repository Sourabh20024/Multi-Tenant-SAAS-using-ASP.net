namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Application layer abstraction over EF Core DbContext.
/// Only exposes SaveChangesAsync — the Application layer must not reference EF directly.
/// This maintains Clean Architecture: Application → Infrastructure dependency direction.
/// The concrete PGMSDbContext implements this interface in the Infrastructure layer.
/// </summary>
public interface IApplicationDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
