using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Organizations.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.Organizations.Events;

/// <summary>
/// Reacts to <see cref="OrganizationCreatedDomainEvent"/> by recording an audit log
/// entry. The write context's domain-event interceptor publishes the event as part
/// of the command's unit of work, so this runs after the organization is committed.
/// Handlers should be idempotent: the same event may be redelivered.
/// </summary>
internal sealed class LogOrganizationCreated(ILogger<LogOrganizationCreated> logger)
    : INotificationHandler<DomainEventNotification<OrganizationCreatedDomainEvent>>
{
    public Task Handle(DomainEventNotification<OrganizationCreatedDomainEvent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        logger.LogInformation(
            "Organization created: {OrganizationId} ({OrganizationName}) at level {Level}.",
            domainEvent.OrganizationId.Value,
            domainEvent.Name,
            domainEvent.Level);

        return Task.CompletedTask;
    }
}
