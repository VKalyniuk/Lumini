using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Applications.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Applications.Contexts;

/// <summary>An application was deleted: its cached context goes after the commit (spec Q-058).</summary>
internal sealed class RemoveApplicationContext(ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<ApplicationDeletedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<ApplicationDeletedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        invalidation.Remove(ApplicationCacheKeys.Context(notification.DomainEvent.ApplicationId.Value));

        return Task.CompletedTask;
    }
}
