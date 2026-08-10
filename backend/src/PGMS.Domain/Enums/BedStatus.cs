namespace PGMS.Domain.Enums;

/// <summary>
/// Availability status of an individual Bed.
/// </summary>
public enum BedStatus
{
    /// <summary>Bed is vacant and can be allocated to a resident.</summary>
    Available = 0,

    /// <summary>Bed is currently occupied by an active resident.</summary>
    Occupied = 1,

    /// <summary>Bed is temporarily taken out of service for maintenance or repair.</summary>
    Maintenance = 2,

    /// <summary>Bed is reserved for an upcoming booking and not yet allocated.</summary>
    Reserved = 3
}
