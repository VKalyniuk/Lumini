using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Applications;
using Kmg.Lumini.Access.Domain.Users;
using Kmg.Lumini.Access.Domain.Users.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Authorization.Invalidation;

/// <summary>
/// A user's roles or membership changed in one application: their context there is stale.
/// Their context in any other application is not, because neither roles nor memberships
/// cross applications.
/// </summary>
internal sealed class InvalidateUserContext(ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<RoleAssignedToUserDomainEvent>>,
        INotificationHandler<DomainEventNotification<RoleRemovedFromUserDomainEvent>>,
        INotificationHandler<DomainEventNotification<UserJoinedOrganizationDomainEvent>>,
        INotificationHandler<DomainEventNotification<UserLeftOrganizationDomainEvent>>,
        INotificationHandler<DomainEventNotification<UserMembershipMovedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<RoleAssignedToUserDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.UserId, notification.DomainEvent.ApplicationId);

    public Task Handle(
        DomainEventNotification<RoleRemovedFromUserDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.UserId, notification.DomainEvent.ApplicationId);

    public Task Handle(
        DomainEventNotification<UserJoinedOrganizationDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.UserId, notification.DomainEvent.ApplicationId);

    public Task Handle(
        DomainEventNotification<UserLeftOrganizationDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.UserId, notification.DomainEvent.ApplicationId);

    public Task Handle(
        DomainEventNotification<UserMembershipMovedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        Queue(notification.DomainEvent.UserId, notification.DomainEvent.ApplicationId);

    private Task Queue(UserId userId, ApplicationId applicationId)
    {
        invalidation.Remove(AuthorizationCacheKeys.UserContext(userId.Value, applicationId.Value));

        return Task.CompletedTask;
    }
}
