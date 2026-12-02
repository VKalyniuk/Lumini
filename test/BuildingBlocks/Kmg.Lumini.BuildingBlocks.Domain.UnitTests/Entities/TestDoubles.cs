using Kmg.Lumini.BuildingBlocks.Domain.Entities;
using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.Entities;

// Concrete stand-ins for the abstract base types, used only by the tests in this
// namespace to exercise the shared identity/equality and domain-event behaviour.

internal sealed class TestEntity(Guid id) : Entity<Guid>(id);

// A second entity type with the same identity type, to prove equality is
// type-sensitive (two entities of different types are never equal).
internal sealed class OtherEntity(Guid id) : Entity<Guid>(id);

internal sealed record SampleEvent(string Name) : IDomainEvent;

internal sealed class TestAggregate(Guid id) : AggregateRoot<Guid>(id)
{
    // Exposes the protected RaiseDomainEvent so tests can drive it.
    public void Raise(IDomainEvent domainEvent) => RaiseDomainEvent(domainEvent);
}
