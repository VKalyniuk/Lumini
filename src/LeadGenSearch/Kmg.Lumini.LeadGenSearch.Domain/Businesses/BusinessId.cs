namespace Kmg.Lumini.LeadGenSearch.Domain.Businesses;

/// <summary>
/// Strongly-typed internal identifier for a <see cref="BusinessIdentity"/>. It is an opaque
/// id of this service, never a provider's place id (spec LG-008, rule 1).
/// </summary>
public readonly record struct BusinessId(Guid Value)
{
    /// <summary>Creates a new, unique business id.</summary>
    public static BusinessId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
