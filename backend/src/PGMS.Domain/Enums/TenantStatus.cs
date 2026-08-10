namespace PGMS.Domain.Enums;

/// <summary>
/// Lifecycle status of a tenant (PG owner account) in the system.
/// </summary>
public enum TenantStatus
{
    /// <summary>Account created but onboarding not yet completed.</summary>
    PendingSetup = 0,

    /// <summary>Fully operational tenant.</summary>
    Active = 1,

    /// <summary>Temporarily suspended (e.g. payment failure). Read-only access only.</summary>
    Suspended = 2,

    /// <summary>Permanently deactivated. No access allowed.</summary>
    Inactive = 3
}
