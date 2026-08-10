using PGMS.Domain.Common;

namespace PGMS.Domain.Entities.Properties;

/// <summary>
/// Represents a single floor inside a Property.
/// Floors provide a logical grouping of Rooms within a building.
/// Foreign key PropertyId is scoped implicitly through the property's TenantId.
/// </summary>
public class Floor : BaseAuditableEntity
{
    /// <summary>Numeric position of the floor (0 = Ground, 1 = First, etc.).</summary>
    public int FloorNumber { get; private set; }

    /// <summary>Human-readable label (e.g. "Ground Floor", "First Floor", "Terrace").</summary>
    public string FloorName { get; private set; } = default!;

    /// <summary>Foreign key to the owning Property.</summary>
    public Guid PropertyId { get; private set; }

    // Navigation
    public Property? Property { get; private set; }

    private readonly List<Room> _rooms = [];
    /// <summary>All rooms on this floor.</summary>
    public IReadOnlyCollection<Room> Rooms => _rooms.AsReadOnly();

    // EF Core parameterless constructor
    private Floor() { }

    /// <summary>
    /// Creates a new Floor and links it to the given property.
    /// </summary>
    public static Floor Create(Guid propertyId, int floorNumber, string floorName)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(floorNumber, nameof(floorNumber));
        ArgumentException.ThrowIfNullOrWhiteSpace(floorName);

        return new Floor
        {
            Id = Guid.NewGuid(),
            PropertyId = propertyId,
            FloorNumber = floorNumber,
            FloorName = floorName.Trim()
        };
    }

    /// <summary>Renames the floor label.</summary>
    public void Rename(string floorName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(floorName);
        FloorName = floorName.Trim();
    }
}
