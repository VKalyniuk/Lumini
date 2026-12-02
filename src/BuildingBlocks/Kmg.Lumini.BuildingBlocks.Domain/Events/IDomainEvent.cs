namespace Kmg.Lumini.BuildingBlocks.Domain.Events;

/// <summary>
/// Marker interface for domain events: something meaningful that has happened in
/// the domain, expressed in the ubiquitous language and raised by an
/// <see cref="Entities.AggregateRoot{TId}"/>.
/// </summary>
/// <remarks>
/// Kept free of any infrastructure concern (e.g. MediatR) so the Domain layer
/// stays pure. The Application/Infrastructure layer adapts these events to the
/// dispatch mechanism when an aggregate is persisted.
/// </remarks>
public interface IDomainEvent
{
}
