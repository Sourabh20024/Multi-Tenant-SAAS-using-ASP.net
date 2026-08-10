namespace PGMS.Domain.Enums;

/// <summary>
/// Occupancy status of a Room. Derived from bed occupancy for display purposes,
/// but also set directly for maintenance states.
/// </summary>
public enum RoomStatus
{
    /// <summary>All beds in this room are vacant and available for allocation.</summary>
    Available = 0,

    /// <summary>Some beds are occupied, but at least one is still available.</summary>
    PartiallyOccupied = 1,

    /// <summary>All beds in this room are occupied. No capacity remaining.</summary>
    FullyOccupied = 2,

    /// <summary>Room is undergoing maintenance. No allocation allowed.</summary>
    UnderMaintenance = 3
}
