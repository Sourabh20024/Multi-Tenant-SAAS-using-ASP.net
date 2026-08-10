namespace PGMS.Domain.Common;

/// <summary>
/// Enables soft delete behavior.
/// Records are never hard-deleted from business tables.
/// EF Core global query filters exclude IsDeleted = true automatically.
/// </summary>
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
    DateTimeOffset? DeletedAt { get; set; }
    Guid? DeletedBy { get; set; }
}
