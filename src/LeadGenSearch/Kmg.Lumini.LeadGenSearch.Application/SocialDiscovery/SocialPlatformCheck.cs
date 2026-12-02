using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>What one platform's check observed on the homepage.</summary>
/// <param name="Platform">The platform checked.</param>
/// <param name="Status">How its check ended; never pending.</param>
/// <param name="Candidates">
/// The distinct canonical HTTPS profile links observed, in ordinal order, at most
/// <see cref="SocialDiscoveryResult.MaxCandidatesPerPlatform"/>; empty unless found. Every one is
/// unverified.
/// </param>
/// <param name="Truncated">Whether more distinct links were observed than <paramref name="Candidates"/> holds.</param>
public sealed record SocialPlatformCheck(
    SocialPlatform Platform,
    SocialCheckStatus Status,
    IReadOnlyList<string> Candidates,
    bool Truncated);
