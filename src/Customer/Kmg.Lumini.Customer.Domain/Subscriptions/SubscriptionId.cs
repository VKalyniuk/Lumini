namespace Kmg.Lumini.Customer.Domain.Subscriptions;

/// <summary>
/// Strongly-typed identifier for a <see cref="Subscription"/>. Wrapping the <see cref="Guid"/>
/// keeps subscription ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct SubscriptionId(Guid Value)
{
    /// <summary>Creates a new, unique subscription id.</summary>
    public static SubscriptionId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
