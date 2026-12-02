using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Authorization.Invalidation;

/// <summary>
/// An organization was deleted: its cached ancestry, kept with no expiry, must go. Only its
/// own - an organization with children cannot be deleted, so no other ancestry contains it.
/// </summary>
/// <remarks>
/// Deletion is the only change an ancestry can see: organizations never move, and a new one has
/// nothing cached yet.
/// </remarks>
internal sealed class InvalidateOrganizationAncestry(ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<OrganizationDeletedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<OrganizationDeletedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        invalidation.Remove(AuthorizationCacheKeys.OrganizationAncestry(notification.DomainEvent.OrganizationId.Value));

        return Task.CompletedTask;
    }
}
