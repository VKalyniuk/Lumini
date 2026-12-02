namespace Kmg.Lumini.Access.Domain.Organizations;

/// <summary>
/// Strongly-typed identifier for an <see cref="Organization"/>. Wrapping the
/// <see cref="Guid"/> keeps organization ids from being interchangeable with other
/// ids at compile time.
/// </summary>
public readonly record struct OrganizationId(Guid Value)
{
    /// <summary>Creates a new, unique organization id.</summary>
    public static OrganizationId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
