using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Tenants;

/// <summary>
/// Subscription record for a Tenant — defines the billing plan and feature limits.
/// One-to-one with Tenant. Created automatically when a Tenant is created.
/// </summary>
public class Subscription : BaseAuditableEntity
{
    /// <summary>Foreign key to the owning Tenant.</summary>
    public Guid SubscriptionTenantId { get; private set; }

    /// <summary>Active billing plan.</summary>
    public PlanType PlanType { get; private set; }

    /// <summary>UTC timestamp when the subscription period started.</summary>
    public DateTimeOffset StartsAt { get; private set; }

    /// <summary>UTC timestamp when the subscription period ends. Null = no expiry (e.g. Enterprise).</summary>
    public DateTimeOffset? ExpiresAt { get; private set; }

    /// <summary>Maximum number of active users allowed under this plan.</summary>
    public int MaxUsers { get; private set; }

    /// <summary>Maximum number of properties (PGs) allowed under this plan.</summary>
    public int MaxProperties { get; private set; }

    /// <summary>Whether the subscription is currently valid (not expired and not suspended).</summary>
    public bool IsActive { get; private set; }

    // Navigation
    public Tenant Tenant { get; private set; } = default!;

    // EF Core
    private Subscription() { }

    /// <summary>Creates a new subscription tied to a tenant and plan.</summary>
    public static Subscription Create(Guid tenantId, PlanType planType, DateTimeOffset startsAt, DateTimeOffset? expiresAt = null)
    {
        var (maxUsers, maxProperties) = GetPlanLimits(planType);

        return new Subscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,      // BaseAuditableEntity.TenantId (for global filter)
            SubscriptionTenantId = tenantId, // explicit FK
            PlanType = planType,
            StartsAt = startsAt,
            ExpiresAt = expiresAt,
            MaxUsers = maxUsers,
            MaxProperties = maxProperties,
            IsActive = true
        };
    }

    /// <summary>Returns true when the subscription has a defined expiry that is in the past.</summary>
    public bool IsExpired() => ExpiresAt.HasValue && DateTimeOffset.UtcNow > ExpiresAt.Value;

    /// <summary>Extends subscription by the given number of months.</summary>
    public void Renew(int months)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(months);
        var baseDate = ExpiresAt.HasValue && ExpiresAt > DateTimeOffset.UtcNow
            ? ExpiresAt.Value
            : DateTimeOffset.UtcNow;

        ExpiresAt = baseDate.AddMonths(months);
        IsActive = true;
    }

    /// <summary>Upgrades or downgrades the plan and adjusts limits accordingly.</summary>
    public void ChangePlan(PlanType newPlan)
    {
        var (maxUsers, maxProperties) = GetPlanLimits(newPlan);
        PlanType = newPlan;
        MaxUsers = maxUsers;
        MaxProperties = maxProperties;
    }

    /// <summary>Deactivates this subscription (e.g. on payment failure or cancellation).</summary>
    public void Deactivate() => IsActive = false;

    private static (int MaxUsers, int MaxProperties) GetPlanLimits(PlanType plan) => plan switch
    {
        PlanType.Trial        => (5,   1),
        PlanType.Starter      => (20,  3),
        PlanType.Professional => (100, 10),
        PlanType.Enterprise   => (int.MaxValue, int.MaxValue),
        _                     => (5,   1)
    };
}
