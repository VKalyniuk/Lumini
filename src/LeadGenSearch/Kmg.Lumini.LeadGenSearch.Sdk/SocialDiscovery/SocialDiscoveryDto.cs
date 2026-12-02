namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

/// <summary>
/// What one social discovery observed on a business's homepage (spec LG-014). It is a link
/// observation, not a verified profile: <see cref="WebsiteAssociationVerified"/> is always
/// <c>false</c>.
/// </summary>
/// <param name="SearchId">The stored search the business was found in.</param>
/// <param name="Rank">The business's rank in that search.</param>
/// <param name="Source">The business's source, derived from the stored search.</param>
/// <param name="SourcePlaceId">The business's id at its source, derived from the stored search.</param>
/// <param name="InspectedHomepage">The canonical root page actually inspected, or <c>null</c> when none was.</param>
/// <param name="CheckedAt">When the homepage inspection completed; <c>null</c> unless <see cref="Outcome"/> is completed.</param>
/// <param name="WebsiteAssociationVerified">Always <c>false</c>: the website is not known to belong to the business.</param>
/// <param name="Outcome">How the discovery ended.</param>
/// <param name="Reason">Why it was not checked or failed; <see cref="SocialDiscoveryReason.None"/> when completed.</param>
/// <param name="Platforms">One check per supported platform, in <see cref="SocialPlatform"/> order.</param>
public record SocialDiscoveryDto(
    Guid SearchId,
    int Rank,
    string Source,
    string SourcePlaceId,
    string? InspectedHomepage,
    DateTimeOffset? CheckedAt,
    bool WebsiteAssociationVerified,
    SocialDiscoveryOutcome Outcome,
    SocialDiscoveryReason Reason,
    IReadOnlyList<SocialPlatformCheckDto> Platforms);
