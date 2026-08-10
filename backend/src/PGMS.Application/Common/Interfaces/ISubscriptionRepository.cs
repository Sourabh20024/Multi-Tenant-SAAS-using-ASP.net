using PGMS.Domain.Entities.Tenants;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Subscription entity.
/// Separated from ITenantRepository since Subscription has its own lifecycle operations.
/// </summary>
public interface ISubscriptionRepository
{
    /// <summary>Adds a new Subscription to the change tracker (persisted on SaveChanges).</summary>
    void Add(Subscription subscription);

    /// <summary>Returns the subscription linked to the given tenant ID.</summary>
    Task<Subscription?> GetByTenantIdAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
