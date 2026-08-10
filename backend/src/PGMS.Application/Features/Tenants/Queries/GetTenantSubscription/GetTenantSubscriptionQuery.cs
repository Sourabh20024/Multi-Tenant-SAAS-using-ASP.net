using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Tenants.Queries.GetTenantSubscription;

// ─────────────────────────────────────────────────────────────────────────────
// GET TENANT SUBSCRIPTION
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Returns subscription details for the currently authenticated tenant.
/// </summary>
public sealed record GetTenantSubscriptionQuery : IRequest<Result<SubscriptionDto>>;

public sealed class GetTenantSubscriptionQueryHandler(
    ITenantRepository tenantRepository,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<GetTenantSubscriptionQuery, Result<SubscriptionDto>>
{
    public async Task<Result<SubscriptionDto>> Handle(GetTenantSubscriptionQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantService.GetRequiredTenantId();

        var tenant = await tenantRepository.GetWithSubscriptionAsync(tenantId, cancellationToken);
        if (tenant is null)
            return Result<SubscriptionDto>.Failure("Tenant not found.");

        var sub = tenant.Subscription;
        if (sub is null)
            return Result<SubscriptionDto>.Failure("No subscription found for this tenant.");

        return Result<SubscriptionDto>.Success(new SubscriptionDto(
            sub.Id,
            sub.SubscriptionTenantId,
            sub.PlanType,
            sub.PlanType.ToString(),
            sub.StartsAt,
            sub.ExpiresAt,
            sub.IsActive,
            sub.IsExpired(),
            sub.MaxUsers,
            sub.MaxProperties));
    }
}
