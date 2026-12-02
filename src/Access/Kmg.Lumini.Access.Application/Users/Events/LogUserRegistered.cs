using Kmg.Lumini.BuildingBlocks.Application.Events;
using Kmg.Lumini.Access.Domain.Users.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.Access.Application.Users.Events;

/// <summary>
/// Reacts to <see cref="UserRegisteredDomainEvent"/> by recording an audit log
/// entry. The write context's domain-event interceptor publishes the event as part
/// of the command's unit of work, so this runs after the user is committed.
/// </summary>
/// <remarks>
/// A deliberately simple first reaction; richer side effects (welcome email,
/// read-model projection, an integration event) subscribe to the same notification
/// the same way — implement another <c>INotificationHandler</c> and MediatR
/// discovers it. Handlers should be idempotent: the same event may be redelivered.
/// </remarks>
internal sealed class LogUserRegistered(ILogger<LogUserRegistered> logger)
    : INotificationHandler<DomainEventNotification<UserRegisteredDomainEvent>>
{
    public Task Handle(DomainEventNotification<UserRegisteredDomainEvent> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        logger.LogInformation(
            "User registered: {UserId} ({UserFirstName} {UserLastName}).",
            domainEvent.UserId.Value,
            domainEvent.FirstName,
            domainEvent.LastName);

        return Task.CompletedTask;
    }
}
