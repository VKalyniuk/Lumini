namespace Kmg.Lumini.LeadGenSearch.Domain.Searches;

/// <summary>
/// Strongly-typed identifier for a <see cref="Search"/>. Wrapping the <see cref="Guid"/>
/// keeps search ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct SearchId(Guid Value)
{
    /// <summary>Creates a new, unique search id.</summary>
    public static SearchId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
