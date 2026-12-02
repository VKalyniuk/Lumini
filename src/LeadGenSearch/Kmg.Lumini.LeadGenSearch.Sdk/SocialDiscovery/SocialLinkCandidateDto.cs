namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

/// <summary>One social profile link observed on the homepage.</summary>
/// <param name="Url">The canonical HTTPS link.</param>
/// <param name="Confidence">How far the link is trusted; only ever unverified.</param>
public record SocialLinkCandidateDto(string Url, SocialLinkConfidence Confidence);
