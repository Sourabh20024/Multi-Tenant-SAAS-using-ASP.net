using PGMS.Domain.Entities.Properties;

namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Repository contract for the Room entity.
/// </summary>
public interface IRoomRepository
{
    /// <summary>Returns a room by its primary key, or null if not found.</summary>
    Task<Room?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Returns all rooms on a specific floor (with beds loaded).</summary>
    Task<IReadOnlyList<Room>> GetByFloorAsync(Guid floorId, CancellationToken cancellationToken = default);

    /// <summary>Returns all rooms for a property, optionally filtered to only available rooms.</summary>
    Task<IReadOnlyList<Room>> GetByPropertyAsync(Guid propertyId, bool availableOnly = false, CancellationToken cancellationToken = default);

    /// <summary>Returns true if a room with the given number already exists on this floor.</summary>
    Task<bool> ExistsWithNumberAsync(Guid floorId, string roomNumber, CancellationToken cancellationToken = default);

    /// <summary>Adds a new Room to the change tracker.</summary>
    void Add(Room room);
}
