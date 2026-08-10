using PGMS.Domain.Enums;

namespace PGMS.Application.Features.Tenants.Queries.GetCurrentTenant;

/// <summary>
/// Read-only projection of a Tenant — safe to return over the API wire.
/// Never expose the domain entity directly from a query handler.
/// </summary>
public sealed record TenantDto(
    Guid Id,
    string Name,
    string Slug,
    string ContactEmail,
    string? ContactPhone,
    string? LogoUrl,
    string TimeZone,
    string CurrencyCode,
    TenantStatus Status,
    bool IsActive,
    DateTimeOffset CreatedAt
);
