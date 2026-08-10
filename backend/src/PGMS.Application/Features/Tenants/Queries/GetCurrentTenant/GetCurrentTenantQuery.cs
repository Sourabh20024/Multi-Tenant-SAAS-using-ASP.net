using MediatR;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Result;

namespace PGMS.Application.Features.Tenants.Queries.GetCurrentTenant;

// ─────────────────────────────────────────────────────────────────────────────
// GET CURRENT TENANT
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Returns the tenant profile of the currently authenticated user.
/// Resolves TenantId exclusively from the JWT — never from request parameters.
/// </summary>
public sealed record GetCurrentTenantQuery : IRequest<Result<TenantDto>>;

public sealed class GetCurrentTenantQueryHandler(
    ITenantRepository tenantRepository,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<GetCurrentTenantQuery, Result<TenantDto>>
{
    public async Task<Result<TenantDto>> Handle(GetCurrentTenantQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentTenantService.GetRequiredTenantId();

        var tenant = await tenantRepository.GetByIdAsync(tenantId, cancellationToken);
        if (tenant is null)
            return Result<TenantDto>.Failure("Tenant not found.");

        return Result<TenantDto>.Success(new TenantDto(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.ContactEmail,
            tenant.ContactPhone,
            tenant.LogoUrl,
            tenant.TimeZone,
            tenant.CurrencyCode,
            tenant.Status,
            tenant.IsActive,
            tenant.CreatedAt));
    }
}
