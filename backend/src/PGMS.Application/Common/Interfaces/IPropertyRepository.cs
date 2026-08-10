using PGMS.Domain.Entities.Properties;
using PGMS.Domain.Enums;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Property aggregate.
/// Implemented in PGMS.Infrastructure. All queries are automatically
/// scoped to the current TenantId via the Global Query Filter.
/// </summary>
public interface IPropertyRepository
{
    /// <summary>Returns a property by its primary key, or null if not found.</summary>
    Task<Property?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a property with full hierarchy: Floors → Rooms → Beds.</summary>
    Task<Property?> GetWithHierarchyAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns a paged list of properties, optionally filtered.</summary>
    Task<(IReadOnlyList<Property> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? city = null,
        PropertyStatus? status = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns true if a property with the given name already exists for this tenant.</summary>
    Task<bool> ExistsWithNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Property to the change tracker (persisted on SaveChanges).</summary>
    void Add(Property property);

    /// <summary>Returns a property ignoring global tenant filters. Used for ownership validation.</summary>
    Task<Property?> GetByIdIgnoreFiltersAsync(Guid id, CancellationToken cancellationToken = default);
}
