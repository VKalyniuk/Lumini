using Kmg.Lumini.BuildingBlocks.Domain.Events;

namespace Kmg.Lumini.Customer.Domain.Subscriptions.Events;

/// <summary>Raised when a <see cref="Subscription"/> is deleted.</summary>
public sealed record SubscriptionDeletedDomainEvent(SubscriptionId SubscriptionId, Guid OrganizationId) : IDomainEvent;
