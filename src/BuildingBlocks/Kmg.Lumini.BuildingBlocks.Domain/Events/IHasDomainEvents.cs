namespace Kmg.Lumini.BuildingBlocks.Domain.Events;

/// <summary>
/// Non-generic abstraction over an aggregate that records domain events. Lets
/// infrastructure (e.g. an EF Core interceptor) discover and drain pending
/// events from the change tracker without knowing the aggregate's identity type.
/// </summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
