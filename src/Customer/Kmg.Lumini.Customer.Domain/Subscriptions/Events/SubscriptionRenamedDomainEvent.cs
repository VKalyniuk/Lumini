using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Customer.Domain.Subscriptions.Events;

/// <summary>Raised when a <see cref="Subscription"/> is renamed.</summary>
public sealed record SubscriptionRenamedDomainEvent(
    SubscriptionId SubscriptionId,
    string PreviousName,
    string Name) : IDomainEvent;
