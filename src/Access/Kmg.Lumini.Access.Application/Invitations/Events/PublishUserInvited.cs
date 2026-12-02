using Kmg.Lumini.Access.Domain.Users.Events;
using Kmg.Lumini.Access.Sdk.Messages;
using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Messaging;
using MediatR;

namespace Kmg.Lumini.Access.Application.Invitations.Events;

/// <summary>
/// Hands an invitation to whoever emails it. Runs inside the commit, so the message is staged in
/// the outbox in the same transaction: it leaves only if the invitation is stored.
/// </summary>
/// <remarks>
/// It also publishes the path from the organization on the event up to the root, which picks the
/// email's template (spec 027). Access's ancestry reads through the read context and the cache's
/// own context, so asking it inside the commit does not touch the write context. An organization
/// that is gone by now has no path, and the message carries none.
/// </remarks>
internal sealed class PublishUserInvited(IMessagePublisher publisher, IOrganizationAncestry ancestry)
    : INotificationHandler<DomainEventNotification<UserInvitedDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<UserInvitedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var invited = notification.DomainEvent;
        var path = await ancestry.AncestryOfAsync(invited.OrganizationId.Value, cancellationToken);

        await publisher.Publish(
            new UserInvitedMessage(
                invited.UserId.Value,
                invited.Email,
                invited.FirstName,
                invited.Token,
                invited.ExpiresAt,
                path.Count == 0 ? null : path),
            cancellationToken);
    }
}
