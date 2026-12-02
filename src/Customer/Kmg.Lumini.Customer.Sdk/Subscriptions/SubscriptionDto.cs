namespace Kmg.Lumini.Customer.Sdk.Subscriptions;

/// <summary>A subscription, belonging to one Access organization.</summary>
public record SubscriptionDto(Guid Id, Guid OrganizationId, string Name);
