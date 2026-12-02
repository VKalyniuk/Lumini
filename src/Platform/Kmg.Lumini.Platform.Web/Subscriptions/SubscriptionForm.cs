using Kmg.Lumini.Customer.Sdk.Subscriptions;
using Kmg.Lumini.Customer.Sdk.Subscriptions.Commands;

namespace Kmg.Lumini.Platform.Web.Subscriptions;

/// <summary>
/// The subscription page's field as typed, and what is sent from it. Kept in plain C# so the
/// trimming and the required name are tested without rendering.
/// </summary>
public sealed class SubscriptionForm
{
    public string Name { get; set; } = string.Empty;

    /// <summary>The edit page's starting point: the subscription as it is now.</summary>
    public static SubscriptionForm FromSubscription(SubscriptionDto subscription) => new()
    {
        Name = subscription.Name
    };

    /// <summary>Whether Save can be pressed: a name that is not blank.</summary>
    public bool CanSave() => !string.IsNullOrWhiteSpace(Name);

    // It names no organization: the subscription is created where the caller stands.
    public CreateSubscriptionCommand ToCreateCommand() => new()
    {
        OrganizationId = null,
        Name = Name.Trim()
    };

    public UpdateSubscriptionCommand ToUpdateCommand(Guid id) => new()
    {
        Id = id,
        Name = Name.Trim()
    };
}
