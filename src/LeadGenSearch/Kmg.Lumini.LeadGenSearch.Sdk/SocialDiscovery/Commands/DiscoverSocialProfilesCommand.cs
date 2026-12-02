using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;

namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;

/// <summary>
/// Looks for public social profile links on the homepage of the business at <see cref="Rank"/>
/// of the stored search <see cref="Id"/>, once, for this request only (spec LG-014).
/// </summary>
/// <remarks>
/// It acts in the caller's active organization only, and the caller must also be allowed to read
/// that search. The business's source and place id are derived from the stored search, never
/// from the body. <see cref="WebsiteUrl"/> is untrusted input: only its origin's
/// <c>robots.txt</c> and root page are inspected, and a link found there is not verified to
/// belong to the business.
/// </remarks>
[RequiresPermission(EntityType.Search, AccessType.Write)]
public class DiscoverSocialProfilesCommand : ICommand<SocialDiscoveryDto>, IOrganizationScopedRequest
{
    /// <summary>The stored search the business was found in; taken from the route.</summary>
    public Guid Id { get; set; }

    /// <summary>The business's rank in that search's results; taken from the route.</summary>
    public int Rank { get; set; }

    /// <summary>
    /// The business's website, at most 2,048 characters after trimming; blank means none, and
    /// nothing is checked.
    /// </summary>
    public string? WebsiteUrl { get; set; }

    /// <summary>Always the caller's active organization.</summary>
    Guid? IOrganizationScopedRequest.TargetOrganizationId => null;
}
