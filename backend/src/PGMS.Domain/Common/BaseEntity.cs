using MediatR;

namespace PGMS.Domain.Common;

/// <summary>
/// Abstract base entity providing the UUID primary key and domain event support.
/// All domain entities inherit from this class.
/// </summary>
public abstract class BaseEntity : IEntity
{
    /// <summary>UUID primary key — never use int or sequential keys.</summary>
    public Guid Id { get; protected set; }

    private readonly List<INotification> _domainEvents = [];

    /// <summary>Domain events raised by this aggregate. Dispatched by DbContext after SaveChanges.</summary>
    public IReadOnlyCollection<INotification> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(INotification domainEvent)
        => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents()
        => _domainEvents.Clear();
}
