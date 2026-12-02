namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// Strongly-typed identifier for an <see cref="EmailTemplate"/>. Wrapping the <see cref="Guid"/>
/// keeps template ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct EmailTemplateId(Guid Value)
{
    /// <summary>Creates a new, unique template id.</summary>
    public static EmailTemplateId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
