using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.BuildingBlocks.Application.Queries;
using Kmg.Lumini.Access.Application.Database;
using Kmg.Lumini.Access.Domain.Roles;
using Kmg.Lumini.Access.Domain.Roles.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Authorization.Invalidation;

/// <summary>
/// A role's grants changed: every user holding it holds something else now, in the application
/// they hold it in, so each of those contexts is stale.
/// </summary>
/// <remarks>
/// Reads the holders as committed. A user assigned the role in the same command is covered by
/// that assignment's own event.
/// </remarks>
internal sealed class InvalidateRoleHolders(IReadDb db, ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<RoleAccessGrantedDomainEvent>>,
        INotificationHandler<DomainEventNotification<RoleAccessRevokedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<RoleAccessGrantedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        QueueHoldersOf(notification.DomainEvent.RoleId, cancellationToken);

    public Task Handle(
        DomainEventNotification<RoleAccessRevokedDomainEvent> notification,
        CancellationToken cancellationToken) =>
        QueueHoldersOf(notification.DomainEvent.RoleId, cancellationToken);

    private async Task QueueHoldersOf(RoleId roleId, CancellationToken cancellationToken)
    {
        var holders = await db.UserRoles
            .Where(assignment => assignment.RoleId == roleId.Value)
            .Select(assignment => new { assignment.UserId, assignment.ApplicationId })
            .Distinct()
            .ToPaginatedListAsync(skip: 0, take: int.MaxValue, cancellationToken);

        foreach (var holder in holders.Items)
        {
            invalidation.Remove(AuthorizationCacheKeys.UserContext(holder.UserId, holder.ApplicationId));
        }
    }
}
