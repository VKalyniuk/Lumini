using Kmg.Lumini.BuildingBlocks.Application.Applications;
using Kmg.Lumini.BuildingBlocks.Application.Caching;
using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Applications.Events;
using MediatR;

namespace Kmg.Lumini.Access.Application.Applications.Contexts;

/// <summary>
/// An application's settings changed: its cached context is replaced after the commit (spec Q-058).
/// </summary>
/// <remarks>
/// Replaced, not removed: the frontend that reads the context never refills a miss, so removing
/// it would take the application's settings away from it until the next refresh.
/// </remarks>
internal sealed class WriteApplicationContext(ICacheInvalidation invalidation)
    : INotificationHandler<DomainEventNotification<ApplicationSettingsChangedDomainEvent>>
{
    public Task Handle(
        DomainEventNotification<ApplicationSettingsChangedDomainEvent> notification,
        CancellationToken cancellationToken)
    {
        var applicationId = notification.DomainEvent.ApplicationId.Value;

        invalidation.Replace(
            ApplicationCacheKeys.Context(applicationId),
            new ApplicationContext(applicationId, notification.DomainEvent.Settings),
            lifetime: null);

        return Task.CompletedTask;
    }
}
