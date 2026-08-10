namespace PGMS.Application.Common.Interfaces;

/// <summary>
/// Provides the current tenant context resolved from the JWT bearer token.
/// TenantId must NEVER be extracted from request body or query params.
/// Every query handler must use this service to apply tenant isolation.
/// </summary>
public interface ICurrentTenantService
{
    /// <summary>The tenant ID of the authenticated user. Null for Super Admin cross-tenant operations.</summary>
    Guid? TenantId { get; }

    /// <summary>The tenant's slug/subdomain identifier.</summary>
    string? TenantSlug { get; }

    /// <summary>Returns the TenantId or throws ForbiddenException if not resolved.</summary>
    Guid GetRequiredTenantId();
}
