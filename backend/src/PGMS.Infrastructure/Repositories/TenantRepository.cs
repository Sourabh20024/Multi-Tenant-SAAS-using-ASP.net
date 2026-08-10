using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Tenants;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of ITenantRepository.
/// Scoped per request. Uses AsNoTracking() for reads (performance).
/// </summary>
public sealed class TenantRepository(PGMSDbContext dbContext) : ITenantRepository
{
    public async Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
        => await dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == slug.ToLowerInvariant(), cancellationToken);

    public async Task<Tenant?> GetWithSubscriptionAsync(Guid id, CancellationToken cancellationToken = default)
        => await dbContext.Tenants
            .AsNoTracking()
            .Include(t => t.Subscription)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<bool> ExistsWithSlugAsync(string slug, CancellationToken cancellationToken = default)
        => await dbContext.Tenants
            .AnyAsync(t => t.Slug == slug.ToLowerInvariant(), cancellationToken);

    public void Add(Tenant tenant)
        => dbContext.Tenants.Add(tenant);
}
