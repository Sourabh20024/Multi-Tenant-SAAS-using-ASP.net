namespace PGMS.Domain.Enums;

/// <summary>
/// Subscription plan types available for tenants.
/// Determines feature limits (MaxUsers, MaxProperties, etc.).
/// </summary>
public enum PlanType
{
    /// <summary>Free trial — limited features and time-boxed.</summary>
    Trial = 0,

    /// <summary>Starter plan — suitable for small single-property PGs.</summary>
    Starter = 1,

    /// <summary>Professional plan — multi-property, advanced reports.</summary>
    Professional = 2,

    /// <summary>Enterprise plan — unlimited properties, custom SLAs.</summary>
    Enterprise = 3
}
