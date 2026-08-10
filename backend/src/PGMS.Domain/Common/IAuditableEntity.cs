namespace PGMS.Domain.Common;

/// <summary>
/// Audit trail interface.
/// Every business entity must track creation and modification metadata.
/// Fields are populated automatically by the DbContext SaveChanges interceptor.
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; set; }
    Guid? CreatedBy { get; set; }
    DateTimeOffset UpdatedAt { get; set; }
    Guid? UpdatedBy { get; set; }
}
