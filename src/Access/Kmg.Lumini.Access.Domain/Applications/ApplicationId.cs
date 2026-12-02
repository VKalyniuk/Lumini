namespace Kmg.Lumini.Access.Domain.Applications;

/// <summary>
/// Strongly-typed identifier for an <see cref="Application"/>. Wrapping the
/// <see cref="Guid"/> keeps application ids from being interchangeable with other
/// ids at compile time.
/// </summary>
public readonly record struct ApplicationId(Guid Value)
{
    /// <summary>Creates a new, unique application id.</summary>
    public static ApplicationId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
