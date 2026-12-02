using Kmg.Lumini.Access.Application.Organizations.Events;
using Kmg.Lumini.Access.Domain.Organizations;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;

namespace Kmg.Lumini.Access.Application.UnitTests.Organizations;

public class PublishOrganizationDeletedTests
{
    [Fact]
    public async Task Handle_OrganizationDeleted_PublishesTheMessageWithItsId()
    {
        var publisher = Substitute.For<IMessagePublisher>();
        var organizationId = new OrganizationId(new Guid("0a000000-0000-0000-0000-0000000000d1"));

        await new PublishOrganizationDeleted(publisher).Handle(
            new DomainEventNotification<OrganizationDeletedDomainEvent>(new OrganizationDeletedDomainEvent(organizationId)),
            CancellationToken.None);

        await publisher.Received(1).Publish(
            new OrganizationDeletedMessage(organizationId.Value),
            Arg.Any<CancellationToken>());
    }
}
