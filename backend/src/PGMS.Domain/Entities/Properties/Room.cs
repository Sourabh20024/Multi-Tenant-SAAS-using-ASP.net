using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Properties;

/// <summary>
/// Represents a Room within a Floor of a Property.
/// A Room has a defined capacity (number of beds), type, monthly rent,
/// and an occupancy status updated as beds are allocated/released.
/// </summary>
public class Room : BaseAuditableEntity
{
    /// <summary>Room identifier within its floor (e.g. "101", "202", "A1").</summary>
    public string RoomNumber { get; private set; } = default!;

    /// <summary>Accommodation type (Single, Double, Triple, Dormitory, Studio).</summary>
    public RoomType RoomType { get; private set; }

    /// <summary>Maximum number of residents this room can accommodate.</summary>
    public int Capacity { get; private set; }

    /// <summary>Monthly rent charged for one bed in this room (INR by default per tenant settings).</summary>
    public decimal MonthlyRent { get; private set; }

    /// <summary>Current occupancy status of the room.</summary>
    public RoomStatus Status { get; private set; } = RoomStatus.Available;

    /// <summary>Optional amenities description (e.g. "AC, Attached Bathroom").</summary>
    public string? Amenities { get; private set; }

    /// <summary>Foreign key to the owning Floor.</summary>
    public Guid FloorId { get; private set; }

    /// <summary>Denormalized foreign key to the Property for efficient querying.</summary>
    public Guid PropertyId { get; private set; }

    // Navigation
    public Floor? Floor { get; private set; }
    public Property? Property { get; private set; }

    private readonly List<Bed> _beds = [];
    /// <summary>All beds in this room.</summary>
    public IReadOnlyCollection<Bed> Beds => _beds.AsReadOnly();

    // EF Core parameterless constructor
    private Room() { }

    /// <summary>
    /// Creates a new Room linked to a floor within a property.
    /// </summary>
    public static Room Create(
        Guid floorId,
        Guid propertyId,
        string roomNumber,
        RoomType roomType,
        int capacity,
        decimal monthlyRent,
        string? amenities = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity, nameof(capacity));
        ArgumentOutOfRangeException.ThrowIfNegative(monthlyRent, nameof(monthlyRent));

        return new Room
        {
            Id = Guid.NewGuid(),
            FloorId = floorId,
            PropertyId = propertyId,
            RoomNumber = roomNumber.Trim(),
            RoomType = roomType,
            Capacity = capacity,
            MonthlyRent = monthlyRent,
            Amenities = amenities?.Trim(),
            Status = RoomStatus.Available
        };
    }

    /// <summary>Updates room configuration details (rent, amenities, type).</summary>
    public void UpdateDetails(
        string roomNumber,
        RoomType roomType,
        int capacity,
        decimal monthlyRent,
        string? amenities)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roomNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity, nameof(capacity));
        ArgumentOutOfRangeException.ThrowIfNegative(monthlyRent, nameof(monthlyRent));

        RoomNumber = roomNumber.Trim();
        RoomType = roomType;
        Capacity = capacity;
        MonthlyRent = monthlyRent;
        Amenities = amenities?.Trim();
    }

    /// <summary>Updates the monthly rent for this room.</summary>
    public void UpdateRent(decimal monthlyRent)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(monthlyRent, nameof(monthlyRent));
        MonthlyRent = monthlyRent;
    }

    /// <summary>Directly sets the room status (e.g. for maintenance override).</summary>
    public void UpdateStatus(RoomStatus status) => Status = status;
}
