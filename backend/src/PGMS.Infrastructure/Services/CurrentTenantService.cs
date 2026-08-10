using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PGMS.Application.Common.Interfaces;
using PGMS.Shared.Exceptions;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// Resolves the current tenant from the authenticated JWT bearer token.
/// TenantId is embedded as a custom claim ("tid") during login.
/// This is the enforcement point for multi-tenant isolation.
/// </summary>
public sealed class CurrentTenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    private const string TenantIdClaimType = "tid";
    private const string TenantSlugClaimType = "tslug";

    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? TenantId
    {
        get
        {
            var value = User?.FindFirstValue(TenantIdClaimType)
                ?? User?.FindFirstValue("http://schemas.microsoft.com/identity/claims/tenantid");
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public string? TenantSlug => User?.FindFirstValue(TenantSlugClaimType);

    /// <inheritdoc/>
    public Guid GetRequiredTenantId()
    {
        return TenantId ?? throw new ForbiddenException(
            "Tenant context could not be resolved. Ensure a valid JWT with tenant claims is provided.");
    }
}
