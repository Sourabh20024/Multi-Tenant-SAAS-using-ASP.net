namespace PGMS.Domain.Enums;

/// <summary>
/// Lifecycle status of a Property.
/// </summary>
public enum PropertyStatus
{
    /// <summary>Property is operational and visible to the platform.</summary>
    Active = 0,

    /// <summary>Property is temporarily inactive (e.g. seasonal closure).</summary>
    Inactive = 1,

    /// <summary>Property is undergoing renovation or maintenance. No new check-ins allowed.</summary>
    UnderMaintenance = 2
}
