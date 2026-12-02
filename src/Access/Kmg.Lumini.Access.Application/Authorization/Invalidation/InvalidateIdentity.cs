using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Users.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Authorization.Invalidation;

/// <summary>
/// An identity was added to or removed from a user: whatever the cache says it maps to is
/// stale. Removal is the one that matters - a removed identity must stop signing in as its
/// user - and an added one clears any entry an earlier owner of that identity left behind.
/// </summary>
internal sealed class InvalidateIdentity(ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<UserIdentityAddedDomainEvent>>,
        INotificationHandler<DomainEventNotification<UserIdentityRemovedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<UserIdentityAddedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.Issuer, notification.DomainEvent.Subject);

    public Task Handle(
        DomainEventNotification<UserIdentityRemovedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.Issuer, notification.DomainEvent.Subject);

    private Task Queue(string issuer, string subject)
    {
        invalidation.Remove(AuthorizationCacheKeys.Identity(issuer, subject));

        return Task.CompletedTask;
    }
}
