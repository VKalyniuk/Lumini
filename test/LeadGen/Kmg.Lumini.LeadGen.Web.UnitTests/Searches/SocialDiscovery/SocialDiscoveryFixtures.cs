using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery;

/// <summary>One discovery the scripted Search client was asked for.</summary>
internal sealed record SentDiscovery(Guid SearchId, int Rank, DiscoverSocialProfilesCommand Command, CancellationToken Token);

/// <summary>Scripted live Searches and discovery answers; no website, no HTTP.</summary>
internal static class SocialDiscoveryFixtures
{
    public static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    public static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    public static readonly Guid First = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    public static readonly Guid Second = Guid.Parse("d1000000-0000-0000-0000-000000000002");

    public static readonly ProductGrants AllGrants = new(SearchRead: true, SearchWrite: true, LeadRead: true, LeadWrite: true);

    public static readonly DateTimeOffset CheckedAt = new(2026, 11, 3, 9, 0, 7, TimeSpan.Zero);

    /// <summary>A live business whose details may be shown, with its own HTTPS website.</summary>
    public static FoundBusinessDto Business(int rank, string? website = "default") => new(
        rank, $"place-{rank}", $"Bakery {rank}", "bakery", $"Street {rank}", null,
        website == "default" ? $"https://bakery{rank}.example" : website,
        $"https://maps.google.com/?cid={rank}", 4.5, 10, "OPERATIONAL") { Attributions = [] };

    public static LiveSearchRun LiveWith(Guid searchId, Guid organizationId, int generation, params FoundBusinessDto[] rows) =>
        new(new SearchRunDto(searchId, SearchStatus.Completed, IncompleteReason.None, rows), organizationId, "bakery", "Lviv, Ukraine", generation);

    /// <summary>The default live run: three businesses, drawn out of rank order.</summary>
    public static LiveSearchRun Live(Guid searchId = default, Guid? organizationId = null, int generation = 1) =>
        LiveWith(searchId == default ? First : searchId, organizationId ?? Acme, generation, Business(3), Business(1), Business(2));

    public static SearchDto Stored(Guid searchId, Guid organizationId) => new(
        searchId, organizationId, "bakery", "Lviv, Ukraine", SearchStatus.Completed, 3,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), IncompleteReason.None, 1,
        new DateTimeOffset(2026, 11, 3, 9, 0, 5, TimeSpan.Zero),
        [.. Enumerable.Range(1, 3).Select(rank => new SearchResultRefDto(rank, $"place-{rank}", $"https://maps.google.com/?cid={rank}"))]);

    /// <summary>A request for <paramref name="rank"/> in a live Search the caller may check.</summary>
    public static SocialDiscoveryRequest Request(int rank, LiveSearchRun? live = null) =>
        Request(rank, live ?? Live(), Acme);

    public static SocialDiscoveryRequest Request(int rank, LiveSearchRun live, Guid organizationId) =>
        new(live, Stored(live.SearchId, live.OrganizationId ?? organizationId), organizationId, AllGrants, CanDiscover: true, rank);

    public static SocialPlatformCheckDto Found(SocialPlatform platform, params string[] urls) =>
        new(platform, SocialCheckStatus.Found, [.. urls.Select(url => new SocialLinkCandidateDto(url, SocialLinkConfidence.Unverified))], Truncated: false);

    public static SocialPlatformCheckDto NotFound(SocialPlatform platform) => new(platform, SocialCheckStatus.NotFound, [], Truncated: false);

    /// <summary>A completed discovery of <paramref name="rank"/>: Instagram found, the rest not found, unless given.</summary>
    public static SocialDiscoveryDto Completed(Guid searchId, int rank, params SocialPlatformCheckDto[] checks) => new(
        searchId, rank, "google_places", $"place-{rank}", $"https://bakery{rank}.example/", CheckedAt, false,
        SocialDiscoveryOutcome.Completed, SocialDiscoveryReason.None,
        checks.Length > 0
            ? checks
            :
            [
                Found(SocialPlatform.Instagram, "https://instagram.com/bakery"),
                NotFound(SocialPlatform.Facebook),
                NotFound(SocialPlatform.LinkedIn),
                NotFound(SocialPlatform.YouTube)
            ]);

    /// <summary>A not-checked or failed discovery, every platform alike.</summary>
    public static SocialDiscoveryDto Uniform(Guid searchId, int rank, SocialDiscoveryOutcome outcome, SocialDiscoveryReason reason, SocialCheckStatus status) => new(
        searchId, rank, "google_places", $"place-{rank}", null, null, false, outcome, reason,
        [.. SocialDiscoveryState.Platforms.Select(platform => new SocialPlatformCheckDto(platform, status, [], false))]);

    public static Result<SocialDiscoveryDto> Success(SocialDiscoveryDto discovery) => Result<SocialDiscoveryDto>.Success(discovery);

    /// <summary>Answers each discovery with the next scripted task, and records every one sent.</summary>
    public static (ISearchApi Api, List<SentDiscovery> Sent) Api(params Func<Task<Result<SocialDiscoveryDto>>>[] answers)
    {
        var sent = new List<SentDiscovery>();
        var api = Substitute.For<ISearchApi>();
        api.DiscoverSocialProfilesAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<DiscoverSocialProfilesCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent.Add(new SentDiscovery(call.ArgAt<Guid>(0), call.ArgAt<int>(1), call.ArgAt<DiscoverSocialProfilesCommand>(2), call.ArgAt<CancellationToken>(3)));
                return answers[Math.Min(sent.Count, answers.Length) - 1]();
            });
        return (api, sent);
    }

    /// <summary>Answers every discovery with <paramref name="answer"/>.</summary>
    public static (ISearchApi Api, List<SentDiscovery> Sent) Api(Result<SocialDiscoveryDto> answer) => Api(() => Task.FromResult(answer));
}
