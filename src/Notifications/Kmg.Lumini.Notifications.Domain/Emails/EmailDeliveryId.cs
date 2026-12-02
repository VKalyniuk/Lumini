namespace Kmg.Lumini.Notifications.Domain.Emails;

/// <summary>
/// Strongly-typed identifier for an <see cref="EmailDelivery"/>. Wrapping the <see cref="Guid"/>
/// keeps delivery ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct EmailDeliveryId(Guid Value)
{
    /// <summary>Creates a new, unique delivery id.</summary>
    public static EmailDeliveryId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
