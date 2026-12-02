namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

/// <summary>What one platform's check found; only a found check has candidates.</summary>
/// <param name="Platform">The platform checked.</param>
/// <param name="Status">How its check ended.</param>
/// <param name="Candidates">The distinct canonical links observed, in ordinal order, at most eight.</param>
/// <param name="Truncated">Whether more distinct links were observed than <see cref="Candidates"/> holds.</param>
public record SocialPlatformCheckDto(
    SocialPlatform Platform,
    SocialCheckStatus Status,
    IReadOnlyList<SocialLinkCandidateDto> Candidates,
    bool Truncated);
