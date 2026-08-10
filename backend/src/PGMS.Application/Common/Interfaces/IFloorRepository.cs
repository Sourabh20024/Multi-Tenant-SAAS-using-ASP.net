using PGMS.Domain.Entities.Properties;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Floor entity.
/// </summary>
public interface IFloorRepository
{
    /// <summary>Returns a floor by its primary key, or null if not found.</summary>
    Task<Floor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all floors belonging to a property.</summary>
    Task<IReadOnlyList<Floor>> GetByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a floor with the given number already exists on this property.</summary>
    Task<bool> ExistsWithNumberAsync(Guid propertyId, int floorNumber, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Floor to the change tracker.</summary>
    void Add(Floor floor);
}
