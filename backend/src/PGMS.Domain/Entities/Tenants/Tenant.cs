using PGMS.Domain.Common;
using PGMS.Domain.Enums;

namespace PGMS.Domain.Entities.Tenants;

/// <summary>
/// Root aggregate for a tenant (PG owner). Every business entity in the platform belongs to a Tenant.
/// TenantId is injected by SaveChangesAsync — never trusted from request body (see RULES.md Rule 5).
/// </summary>
public class Tenant : BaseAuditableEntity
{
    /// <summary>Display name of the PG / organization.</summary>
    public string Name { get; private set; } = default!;

    /// <summary>
    /// URL-safe unique identifier (e.g. "sunrise-pg-pune").
    /// Used for subdomain routing and human-readable references.
    /// Immutable after creation.
    /// </summary>
    public string Slug { get; private set; } = default!;

    /// <summary>Primary contact email for this tenant account.</summary>
    public string ContactEmail { get; private set; } = default!;

    /// <summary>Optional contact phone number.</summary>
    public string? ContactPhone { get; private set; }

    /// <summary>URL to the tenant's logo image (S3-compatible).</summary>
    public string? LogoUrl { get; private set; }

    /// <summary>IANA timezone identifier (e.g. "Asia/Kolkata").</summary>
    public string TimeZone { get; private set; } = "Asia/Kolkata";

    /// <summary>ISO 4217 currency code (e.g. "INR").</summary>
    public string CurrencyCode { get; private set; } = "INR";

    /// <summary>Current lifecycle state of this tenant.</summary>
    public TenantStatus Status { get; private set; } = TenantStatus.PendingSetup;

    /// <summary>Convenience flag — Active tenants are allowed to operate the platform.</summary>
    public bool IsActive => Status == TenantStatus.Active;

    // Navigation
    public Subscription? Subscription { get; private set; }

    // EF Core parameterless constructor
    private Tenant() { }

    /// <summary>
    /// Creates a new tenant with mandatory fields.
    /// Subscription must be created separately and linked.
    /// </summary>
    public static Tenant Create(
        string name,
        string slug,
        string contactEmail,
        string? contactPhone = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        ArgumentException.ThrowIfNullOrWhiteSpace(contactEmail);

        return new Tenant
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Slug = slug.ToLowerInvariant().Trim(),
            ContactEmail = contactEmail.ToLowerInvariant().Trim(),
            ContactPhone = contactPhone?.Trim(),
            Status = TenantStatus.PendingSetup
        };
    }

    /// <summary>Marks the tenant as fully operational.</summary>
    public void Activate() => Status = TenantStatus.Active;

    /// <summary>Temporarily suspends the tenant. Read-only access only.</summary>
    public void Suspend() => Status = TenantStatus.Suspended;

    /// <summary>Permanently deactivates the tenant. No login allowed.</summary>
    public void Deactivate() => Status = TenantStatus.Inactive;

    /// <summary>Updates tenant profile settings. Slug is NOT changeable.</summary>
    public void UpdateSettings(
        string name,
        string? contactPhone,
        string? logoUrl,
        string timeZone,
        string currencyCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone);
        ArgumentException.ThrowIfNullOrWhiteSpace(currencyCode);

        Name = name.Trim();
        ContactPhone = contactPhone?.Trim();
        LogoUrl = logoUrl?.Trim();
        TimeZone = timeZone.Trim();
        CurrencyCode = currencyCode.ToUpperInvariant().Trim();
    }
}
