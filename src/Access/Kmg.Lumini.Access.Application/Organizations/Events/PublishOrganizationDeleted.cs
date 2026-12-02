using Kmg.Lumini.Access.Domain.Organizations.Events;
using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using MediatR;

namespace Kmg.Lumini.Access.Application.Organizations.Events;

/// <summary>
/// Tells the other services an organization was deleted. Runs inside the deletion's commit, so the
/// message is staged in the outbox in the same transaction: it leaves only if the deletion is stored.
/// </summary>
internal sealed class PublishOrganizationDeleted(IMessagePublisher publisher)
    : INotificationHandler<DomainEventNotification<OrganizationDeletedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<OrganizationDeletedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        publisher.Publish(
            new OrganizationDeletedMessage(notification.DomainEvent.OrganizationId.Value),
            cancellationToken);
}
