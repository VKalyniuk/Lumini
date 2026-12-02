namespace Kmg.Lumini.Access.Domain.Users;

/// <summary>
/// Strongly-typed identifier for a <see cref="User"/>. Wrapping the <see cref="Guid"/>
/// keeps user ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct UserId(Guid Value)
{
    /// <summary>Creates a new, unique user id.</summary>
    public static UserId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
