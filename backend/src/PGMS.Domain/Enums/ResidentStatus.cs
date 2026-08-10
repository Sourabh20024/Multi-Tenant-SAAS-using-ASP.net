namespace PGMS.Domain.Enums;

/// <summary>
/// Status of a resident in the system.
/// </summary>
public enum ResidentStatus
{
    /// <summary>Registered in system, but not yet staying/checked-in.</summary>
    Registered = 0,

    /// <summary>Currently checked-in and active in a property/bed.</summary>
    Active = 1,

    /// <summary>Temporarily away on recorded leave.</summary>
    OnLeave = 2,

    /// <summary>Has checked out of the property.</summary>
    CheckedOut = 3,

    /// <summary>Archived or soft-deleted/historical records.</summary>
    Archived = 4
}
