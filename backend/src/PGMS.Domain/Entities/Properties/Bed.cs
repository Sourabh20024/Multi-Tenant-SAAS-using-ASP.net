using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Properties;

/// <summary>
/// Represents a single Bed within a Room.
/// Beds are the finest-grained bookable unit in the PG Management platform.
/// A resident is allocated to a specific Bed, not just a Room.
/// </summary>
public class Bed : BaseAuditableEntity
{
    /// <summary>
    /// Human-readable label identifying this bed within its room
    /// (e.g. "A", "B", "C", or "Bed 1", "Bed 2").
    /// </summary>
    public string BedLabel { get; private set; } = default!;

    /// <summary>Current availability status of this bed.</summary>
    public BedStatus Status { get; private set; } = BedStatus.Available;

    /// <summary>Foreign key to the owning Room.</summary>
    public Guid RoomId { get; private set; }

    /// <summary>Denormalized foreign key to the Property for efficient querying.</summary>
    public Guid PropertyId { get; private set; }

    // Navigation
    public Room? Room { get; private set; }

    // EF Core parameterless constructor
    private Bed() { }

    /// <summary>
    /// Creates a new Bed within the specified Room.
    /// Status defaults to Available.
    /// </summary>
    public static Bed Create(Guid roomId, Guid propertyId, string bedLabel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bedLabel);

        return new Bed
        {
            Id = Guid.NewGuid(),
            RoomId = roomId,
            PropertyId = propertyId,
            BedLabel = bedLabel.Trim(),
            Status = BedStatus.Available
        };
    }

    /// <summary>Marks the bed as occupied by an active resident.</summary>
    public void Occupy() => Status = BedStatus.Occupied;

    /// <summary>Releases the bed back to available after a check-out.</summary>
    public void Release() => Status = BedStatus.Available;

    /// <summary>Reserves the bed for an upcoming booking.</summary>
    public void Reserve() => Status = BedStatus.Reserved;

    /// <summary>Takes the bed out of service for maintenance or repair.</summary>
    public void SetMaintenance() => Status = BedStatus.Maintenance;

    /// <summary>Returns true when this bed can be allocated to a resident.</summary>
    public bool IsAvailable => Status == BedStatus.Available;
}
