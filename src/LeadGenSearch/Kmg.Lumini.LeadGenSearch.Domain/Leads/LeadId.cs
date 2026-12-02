namespace Kmg.Lumini.LeadGenSearch.Domain.Leads;

/// <summary>
/// Strongly-typed identifier for a <see cref="Lead"/>. Wrapping the <see cref="Guid"/>
/// keeps lead ids from being interchangeable with other ids at compile time.
/// </summary>
public readonly record struct LeadId(Guid Value)
{
    /// <summary>Creates a new, unique lead id.</summary>
    public static LeadId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
