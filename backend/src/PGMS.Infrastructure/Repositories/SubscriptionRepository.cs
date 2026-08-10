using Microsoft.EntityFrameworkCore;
using PGMS.Application.Common.Interfaces;
using PGMS.Domain.Entities.Tenants;
using PGMS.Infrastructure.Persistence;

namespace PGMS.Infrastructure.Repositories;

/// <summary>
/// EF Core implementation of ISubscriptionRepository.
/// Scoped per request.
/// </summary>
public sealed class SubscriptionRepository(PGMSDbContext dbContext) : ISubscriptionRepository
{
    public void Add(Subscription subscription)
        => dbContext.Subscriptions.Add(subscription);

    public async Task<Subscription?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
        => await dbContext.Subscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubscriptionTenantId == tenantId, cancellationToken);
}
