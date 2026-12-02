namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// Inspects one website's <c>robots.txt</c> and root page for social profile links (spec LG-014,
/// rules 4 to 9). Implemented in Infrastructure; the network and parsing stay behind this port.
/// </summary>
/// <remarks>
/// It is called only for an authorized, admitted request, keeps nothing after it returns, and
/// reports a website it may not or could not inspect as not checked or failed - never as absence
/// of profiles.
/// </remarks>
public interface IWebsiteSocialDiscovery
{
    /// <summary>Inspects <paramref name="input"/>'s website once, within its deadline.</summary>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    Task<SocialDiscoveryResult> DiscoverAsync(SocialDiscoveryInput input, CancellationToken cancellationToken);
}
