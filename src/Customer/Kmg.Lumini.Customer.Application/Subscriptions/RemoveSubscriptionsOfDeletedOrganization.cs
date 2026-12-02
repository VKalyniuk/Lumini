using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;

namespace Kmg.Lumini.Customer.Application.Subscriptions;

/// <summary>
/// Access deleted an organization: its subscriptions go with it. Each is marked deleted before it is
/// removed, so its <c>SubscriptionDeletedDomainEvent</c> is raised as on any other deletion.
/// </summary>
/// <remarks>
/// A message handler, not a command: no gate runs, because the deletion was authorized in Access,
/// where it happened. It does exactly what the message says - removes that organization's
/// subscriptions, and nothing else. The bus commits the change once, with the inbox record.
/// </remarks>
internal sealed class RemoveSubscriptionsOfDeletedOrganization(ISubscriptionRepository subscriptions)
    : IMessageHandler<OrganizationDeletedMessage>
{
    public async Task Handle(OrganizationDeletedMessage message, CancellationToken cancellationToken)
    {
        foreach (var subscription in await subscriptions.ListByOrganizationAsync(message.OrganizationId, cancellationToken))
        {
            subscription.MarkDeleted();
            subscriptions.Remove(subscription);
        }
    }
}
