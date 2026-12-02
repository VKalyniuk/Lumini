using Kmg.Lumini.BuildingBlocks.Domain.Events;
using MediatR;

namespace Kmg.Lumini.BuildingBlocks.Application.Events;

/// <summary>
/// MediatR envelope around an <see cref="IDomainEvent"/>. The Domain layer keeps
/// its events free of any MediatR coupling; the Application layer adapts them to
/// <see cref="INotification"/> so they can be published to handlers.
/// </summary>
/// <remarks>
/// Handlers subscribe by implementing
/// <c>INotificationHandler&lt;DomainEventNotification&lt;TDomainEvent&gt;&gt;</c>.
/// </remarks>
public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;
