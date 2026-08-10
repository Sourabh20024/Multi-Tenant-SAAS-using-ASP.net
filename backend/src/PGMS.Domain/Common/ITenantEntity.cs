namespace PGMS.Domain.Common;

/// <summary>
/// Marks an entity as tenant-scoped.
/// Every business entity must implement this interface.
/// TenantId is NEVER trusted from request bodies — always resolved from JWT context.
/// </summary>
public interface ITenantEntity
{
    Guid? TenantId { get; set; }
}
