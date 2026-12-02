using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.BuildingBlocks.Domain.Entities;

/// <summary>
/// Base class for aggregate roots: the single entry point and consistency
/// boundary of an aggregate. Only aggregate roots raise domain events, recording
/// changes that the Application layer dispatches after the aggregate is persisted.
/// </summary>
/// <typeparam name="TId">The type of the aggregate's identity.</typeparam>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    /// <summary>
    /// Events raised by this aggregate that have not yet been dispatched.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    // Required by ORMs/serializers that materialize the aggregate before setting Id.
    protected AggregateRoot()
    {
    }

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Clears the pending domain events. Called by infrastructure once the events
    /// have been dispatched.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
