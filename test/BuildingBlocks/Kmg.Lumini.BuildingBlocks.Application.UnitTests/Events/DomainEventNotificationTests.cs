using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Domain.Events;
using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.UnitTests.Events;

public class DomainEventNotificationTests
{
    private sealed record SampleEvent(string Name) : IDomainEvent;

    [Fact]
    public void Notification_CarriesTheWrappedDomainEvent()
    {
        var domainEvent = new SampleEvent("created");

        var notification = new DomainEventNotification<SampleEvent>(domainEvent);

        notification.DomainEvent.ShouldBeSameAs(domainEvent);
    }

    [Fact]
    public void Notification_IsAMediatRNotification()
    {
        var notification = new DomainEventNotification<SampleEvent>(new SampleEvent("created"));

        notification.ShouldBeAssignableTo<INotification>();
    }

    [Fact]
    public void Notifications_WrappingEqualEvents_AreEqual()
    {
        // The envelope is a record, so value equality flows from the wrapped event.
        var left = new DomainEventNotification<SampleEvent>(new SampleEvent("created"));
        var right = new DomainEventNotification<SampleEvent>(new SampleEvent("created"));

        left.ShouldBe(right);
    }
}
