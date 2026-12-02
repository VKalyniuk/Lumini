using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.BuildingBlocks.Domain.UnitTests.Entities;

public class AggregateRootTests
{
    [Fact]
    public void DomainEvents_OnNewAggregate_IsEmpty()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());

        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void RaiseDomainEvent_AppendsEventsInOrder()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());
        var first = new SampleEvent("first");
        var second = new SampleEvent("second");

        aggregate.Raise(first);
        aggregate.Raise(second);

        aggregate.DomainEvents.ShouldBe([first, second]);
    }

    [Fact]
    public void DomainEvents_CannotBeMutatedByCallers()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());

        // The collection is exposed read-only; callers must go through
        // RaiseDomainEvent/ClearDomainEvents, not the returned collection.
        Should.Throw<NotSupportedException>(
            () => ((ICollection<IDomainEvent>)aggregate.DomainEvents).Add(new SampleEvent("x")));
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllPendingEvents()
    {
        var aggregate = new TestAggregate(Guid.NewGuid());
        aggregate.Raise(new SampleEvent("first"));

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void AggregateRoot_InheritsIdentityEquality()
    {
        var id = Guid.NewGuid();

        new TestAggregate(id).Equals(new TestAggregate(id)).ShouldBeTrue();
    }
}
