namespace Kmg.Lumini.Access.Domain.Roles;

/// <summary>
/// Strongly-typed identifier for a <see cref="Role"/>. Wrapping the <see cref="Guid"/>
/// keeps role ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct RoleId(Guid Value)
{
    /// <summary>Creates a new, unique role id.</summary>
    public static RoleId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
