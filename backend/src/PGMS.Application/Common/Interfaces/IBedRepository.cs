using PGMS.Domain.Entities.Properties;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Bed entity.
/// </summary>
public interface IBedRepository
{
    /// <summary>Returns a bed by its primary key, or null if not found.</summary>
    Task<Bed?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all beds within a room.</summary>
    Task<IReadOnlyList<Bed>> GetByRoomAsync(Guid roomId, CancellationToken cancellationToken = default);

    /// <summary>Returns all available (vacant) beds for a given property.</summary>
    Task<IReadOnlyList<Bed>> GetAvailableByPropertyAsync(Guid propertyId, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a bed with the given label already exists in this room.</summary>
    Task<bool> ExistsWithLabelAsync(Guid roomId, string bedLabel, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Bed to the change tracker.</summary>
    void Add(Bed bed);
}
