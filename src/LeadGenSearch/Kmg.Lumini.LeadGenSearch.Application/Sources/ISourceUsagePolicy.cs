namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>
/// The effective source capabilities, rechecked by every request that starts external work and
/// published by the capabilities query (spec LG-011, rules 1 and 2). It reads configuration
/// only: no provider I/O, no caller and no database.
/// </summary>
public interface ISourceUsagePolicy
{
    /// <summary>Whether a search may run against the live source.</summary>
    bool CanRunSearch { get; }

    /// <summary>Whether live results may be transformed locally; never without <see cref="CanRunSearch"/>.</summary>
    bool CanTransformLiveResults { get; }

    /// <summary>
    /// Whether a business's homepage may be inspected for social profile links (spec LG-014,
    /// rule 3): only with the source on, discovery enabled and a nonempty origin allowlist.
    /// </summary>
    bool CanDiscoverSocialProfiles { get; }
}
