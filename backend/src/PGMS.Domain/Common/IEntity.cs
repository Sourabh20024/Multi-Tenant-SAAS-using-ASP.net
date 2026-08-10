namespace PGMS.Domain.Common;

/// <summary>
/// Marker interface for all domain entities.
/// Enforces the use of Guid as the primary key across the platform.
/// </summary>
public interface IEntity
{
    Guid Id { get; }
}
