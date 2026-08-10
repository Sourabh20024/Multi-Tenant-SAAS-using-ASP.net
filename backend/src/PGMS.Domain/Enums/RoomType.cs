namespace PGMS.Domain.Enums;

/// <summary>
/// Accommodation type for a Room, defining the sharing configuration.
/// </summary>
public enum RoomType
{
    /// <summary>Private single-occupancy room.</summary>
    Single = 0,

    /// <summary>Shared room for two residents.</summary>
    Double = 1,

    /// <summary>Shared room for three residents.</summary>
    Triple = 2,

    /// <summary>Open dormitory with more than three beds.</summary>
    Dormitory = 3,

    /// <summary>Self-contained studio unit with attached kitchenette.</summary>
    Studio = 4
}
