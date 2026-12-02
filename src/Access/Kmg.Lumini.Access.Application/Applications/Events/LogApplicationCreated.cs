using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Applications.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.Applications.Events;

/// <summary>
/// Reacts to <see cref="ApplicationCreatedDomainEvent"/> by recording an audit log
/// entry. Published as part of the command's unit of work; keep it idempotent.
/// </summary>
internal sealed class LogApplicationCreated(ILogger<LogApplicationCreated> logger)
    : INotificationHandler<DomainEventNotification<ApplicationCreatedDomainEvent>>
{
    public Task Handle(DomainEventNotification<ApplicationCreatedDomainEvent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        logger.LogInformation(
            "Application created: {ApplicationId} ({ApplicationName}) in organization {OrganizationId}.",
            domainEvent.ApplicationId.Value,
            domainEvent.Name,
            domainEvent.OrganizationId.Value);

        return Task.CompletedTask;
    }
}
