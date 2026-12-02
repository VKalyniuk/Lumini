namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// Which source-backed features the deployment allows now, as effective switches only - no
/// configuration evidence (spec LG-011, rule 2). A field an older producer leaves out reads
/// <c>false</c>, so a client treats anything it does not know as unavailable.
/// </summary>
public record SearchCapabilitiesDto
{
    /// <summary>Whether a search may be run against the live source.</summary>
    public bool CanRunSearch { get; init; }

    /// <summary>Whether a client may filter, sort or otherwise transform live results locally.</summary>
    public bool CanTransformLiveResults { get; init; }

    /// <summary>
    /// Whether social profile links may be looked for on a business's homepage (spec LG-014).
    /// Advisory: every discovery rechecks the policy and the website's origin itself.
    /// </summary>
    public bool CanDiscoverSocialProfiles { get; init; }
}
