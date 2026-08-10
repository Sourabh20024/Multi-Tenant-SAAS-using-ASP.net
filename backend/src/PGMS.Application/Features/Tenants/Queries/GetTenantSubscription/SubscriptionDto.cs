using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Tenants.Queries.GetTenantSubscription;

/// <summary>
/// Read-only projection of a Subscription record.
/// </summary>
public sealed record SubscriptionDto(
    Guid Id,
    Guid TenantId,
    PlanType PlanType,
    string PlanName,
    DateTimeOffset StartsAt,
    DateTimeOffset? ExpiresAt,
    bool IsActive,
    bool IsExpired,
    int MaxUsers,
    int MaxProperties
);
