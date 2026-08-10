using PGMS.Domain.Entities.Tenants;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Tenant aggregate.
/// Implemented in PGMS.Infrastructure — never referenced directly from Domain.
/// </summary>
public interface ITenantRepository
{
    /// <summary>Returns a tenant by its primary key, or null if not found.</summary>
    Task<Tenant?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a tenant by its unique slug, or null if not found.</summary>
    Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Returns a tenant with its Subscription navigation property loaded.</summary>
    Task<Tenant?> GetWithSubscriptionAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns true when a tenant with the given slug already exists.</summary>
    Task<bool> ExistsWithSlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Tenant to the change tracker (persisted on SaveChanges).</summary>
    void Add(Tenant tenant);
}
