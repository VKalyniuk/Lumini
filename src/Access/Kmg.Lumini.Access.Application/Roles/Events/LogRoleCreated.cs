using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Roles.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.Roles.Events;

/// <summary>
/// Reacts to <see cref="RoleCreatedDomainEvent"/> by recording an audit log entry.
/// Published as part of the command's unit of work; keep it idempotent.
/// </summary>
internal sealed class LogRoleCreated(ILogger<LogRoleCreated> logger)
    : INotificationHandler<DomainEventNotification<RoleCreatedDomainEvent>>
{
    public Task Handle(DomainEventNotification<RoleCreatedDomainEvent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        logger.LogInformation(
            "Role created: {RoleId} ({RoleName}) in organization {OrganizationId}.",
            domainEvent.RoleId.Value,
            domainEvent.Name,
            domainEvent.OrganizationId.Value);

        return Task.CompletedTask;
    }
}
