namespace PGMS.Domain.Common;

/// <summary>
/// Base class for all auditable business entities.
/// Combines BaseEntity + audit trail + tenant isolation + soft delete.
/// Every business table in this platform inherits from this class.
/// </summary>
public abstract class BaseAuditableEntity : BaseEntity, IAuditableEntity, ITenantEntity, ISoftDelete
{
    /// <summary>UTC timestamp when the record was created.</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>User who created this record (resolved from JWT).</summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>UTC timestamp of the last modification.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>User who last modified this record (resolved from JWT).</summary>
    public Guid? UpdatedBy { get; set; }

    /// <summary>Tenant this record belongs to. Null for SuperAdmin (cross-tenant). Never trusted from request body — always set from JWT context.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>Soft delete flag. EF global query filter excludes IsDeleted = true records automatically.</summary>
    public bool IsDeleted { get; set; }

    /// <summary>UTC timestamp when the record was soft-deleted.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>User who soft-deleted this record.</summary>
    public Guid? DeletedBy { get; set; }
}
