using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Customer.Domain.Subscriptions.Events;

/// <summary>Raised when a <see cref="Subscription"/> is created.</summary>
public sealed record SubscriptionCreatedDomainEvent(
    SubscriptionId SubscriptionId,
    Guid OrganizationId,
    string Name) : IDomainEvent;
