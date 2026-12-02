namespace Kmg.Lumini.Customer.Application.Subscriptions.ReadModels;

/// <summary>Read-side projection of a subscription row.</summary>
public sealed class SubscriptionReadModel
{
    public Guid Id { get; init; }

    public Guid OrganizationId { get; init; }

    public string Name { get; init; } = string.Empty;
}
