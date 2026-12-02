using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Domain.Exceptions;
using Kmg.Lumini.LeadGenSearch.Application.Businesses;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Leads;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;
using Microsoft.Extensions.Time.Testing;
using SearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.SocialDiscovery;

public class DiscoverSocialProfilesTests
{
    private const string GooglePlaces = "google-places";
    private const string Allowed = "https://example.com";

    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeSearch = new("5e000000-0000-0000-0000-000000000001");
    private static readonly Guid GlobexSearch = new("5e000000-0000-0000-0000-000000000002");
    private static readonly Guid DeletedSearch = new("5e000000-0000-0000-0000-000000000003");
    private static readonly DateTimeOffset Now = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);

    private static readonly SocialPlatform[] AllPlatforms =
        [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube];

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly IRequestAuthorizer _authorizer = Substitute.For<IRequestAuthorizer>();
    private readonly IReadDb _db = Substitute.For<IReadDb>();
    private readonly ICallerContext _callerContext = Substitute.For<ICallerContext>();
    private readonly ISourceUsagePolicy _sourceUsage = Substitute.For<ISourceUsagePolicy>();
    private readonly ISocialDiscoveryAdmission _admission = Substitute.For<ISocialDiscoveryAdmission>();
    private readonly IWebsiteSocialDiscovery _discovery = Substitute.For<IWebsiteSocialDiscovery>();
    private readonly IDisposable _lease = Substitute.For<IDisposable>();
    private readonly SocialDiscoveryOptions _options = new() { Enabled = true, AllowedOrigins = [Allowed] };

    public DiscoverSocialProfilesTests()
    {
        _callerContext.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(Acme);
        _sourceUsage.CanDiscoverSocialProfiles.Returns(true);
        _admission.TryAdmit(Arg.Any<Guid>()).Returns(_lease);
        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns(Completed());
        _db.Searches.Returns(new[] { Search(AcmeSearch, Acme), Search(GlobexSearch, Globex) }.AsQueryable());
        _db.SearchResults.Returns(new[]
        {
            Result(AcmeSearch, 1, "ChIJplace-One"),
            Result(AcmeSearch, 2, "ChIJplace-Two"),
            Result(GlobexSearch, 1, "ChIJplace-Globex"),
        }.AsQueryable());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SearchReadModel Search(Guid id, Guid organization) =>
        new()
        {
            Id = id,
            OrganizationId = organization,
            Query = "dentists",
            Location = "Utrecht",
            Status = SearchStatus.Completed,
            ResultCount = 2,
            ProviderRequestCount = 1,
            StartedAt = Now.AddDays(-1),
            FinishedAt = Now.AddDays(-1).AddSeconds(3),
        };

    private static SearchResultReadModel Result(Guid searchId, int rank, string placeId) =>
        new() { SearchId = searchId, Rank = rank, Source = GooglePlaces, SourcePlaceId = placeId };

    private static DiscoverSocialProfilesCommand Command(Guid? id = null, int rank = 2, string? websiteUrl = " https://Example.com./about?x=1#top ") =>
        new() { Id = id ?? AcmeSearch, Rank = rank, WebsiteUrl = websiteUrl };

    private static SocialDiscoveryResult Completed() =>
        SocialDiscoveryResult.Completed(
            "https://example.com/",
            Now.AddSeconds(2),
            [
                new SocialPlatformCheck(SocialPlatform.Instagram, SocialCheckStatus.Found, ["https://instagram.com/acme"], Truncated: false),
                new SocialPlatformCheck(SocialPlatform.Facebook, SocialCheckStatus.NotFound, [], Truncated: false),
                new SocialPlatformCheck(SocialPlatform.LinkedIn, SocialCheckStatus.Found, ["https://linkedin.com/company/acme"], Truncated: true),
                new SocialPlatformCheck(SocialPlatform.YouTube, SocialCheckStatus.NotFound, [], Truncated: false),
            ]);

    private DiscoverSocialProfiles Handler() =>
        new(_authorizer, _db, _callerContext, _sourceUsage, _options, _admission, _discovery, _clock);

    private Task<SocialDiscoveryDto> Discover(DiscoverSocialProfilesCommand? command = null) =>
        Handler().Handle(command ?? Command(), Token);

    private void NoAdmissionOrFetch()
    {
        _admission.DidNotReceiveWithAnyArgs().TryAdmit(default);
        _discovery.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_ValidActiveSearchRank_DerivesIdentityAndReturnsUnverifiedObservation()
    {
        var dto = await Discover();

        // Identity comes from the stored result at the rank, never from the body.
        dto.SearchId.ShouldBe(AcmeSearch);
        dto.Rank.ShouldBe(2);
        dto.Source.ShouldBe(GooglePlaces);
        dto.SourcePlaceId.ShouldBe("ChIJplace-Two");
        dto.WebsiteAssociationVerified.ShouldBeFalse();
        dto.Outcome.ShouldBe(SocialDiscoveryOutcome.Completed);
        dto.Reason.ShouldBe(SocialDiscoveryReason.None);
        dto.InspectedHomepage.ShouldBe("https://example.com/");
        dto.Platforms.SelectMany(platform => platform.Candidates)
            .ShouldAllBe(candidate => candidate.Confidence == SocialLinkConfidence.Unverified);
        dto.Platforms[0].Candidates.Single().Url.ShouldBe("https://instagram.com/acme");
        dto.Platforms[2].Truncated.ShouldBeTrue();

        // The search is read only after the secondary Read check, in the active organization.
        await _authorizer.Received(1).AuthorizeAsync(
            Arg.Is<object>(request => request is GetSearchByIdQuery && ((GetSearchByIdQuery)request).Id == AcmeSearch),
            Arg.Any<CancellationToken>());
        _admission.Received(1).TryAdmit(Acme);

        // The trimmed, untrusted URL goes to the inspection with the deadline started before admission.
        await _discovery.Received(1).DiscoverAsync(
            Arg.Is<SocialDiscoveryInput>(input =>
                input.WebsiteUrl == "https://Example.com./about?x=1#top"
                && input.Deadline == Now + _options.Timeout),
            Arg.Any<CancellationToken>());
        _lease.Received(1).Dispose();
    }

    public static TheoryData<Guid, int, string> MalformedProofOrUrl => new()
    {
        { Guid.Empty, 1, "https://example.com" },
        { AcmeSearch, 0, "https://example.com" },
        { AcmeSearch, -1, "https://example.com" },
        { AcmeSearch, 1, "http://example.com" },
        { AcmeSearch, 1, "example.com" },
        { AcmeSearch, 1, "https://user:secret@example.com" },
        { AcmeSearch, 1, "https://@example.com" },
        { AcmeSearch, 1, "https://example.com:8443/" },
        { AcmeSearch, 1, "https://93.184.216.34/" },
        { AcmeSearch, 1, "https://[::1]/" },
        { AcmeSearch, 1, "https://exa%6dple.com/" },
        { AcmeSearch, 1, "https://exa mple.com/" },
        { AcmeSearch, 1, "https://-example.com/" },
        { AcmeSearch, 1, "https://example.123/" },
        { AcmeSearch, 1, "https://example.com/" + new string('a', SocialDiscoveryInput.MaxWebsiteUrlLength) },
    };

    [Theory]
    [MemberData(nameof(MalformedProofOrUrl))]
    public async Task DiscoverSocialProfiles_MalformedProofOrUrl_RejectsBeforeExternalWork(Guid id, int rank, string websiteUrl)
    {
        var refused = await Should.ThrowAsync<ArgumentException>(() =>
            Discover(Command(id, rank, websiteUrl)));

        // A refused URL is never echoed back.
        refused.Message.ShouldNotContain("secret");
        refused.Message.ShouldNotContain(websiteUrl);
        _callerContext.ReceivedCalls().ShouldBeEmpty();
        _authorizer.ReceivedCalls().ShouldBeEmpty();
        _db.ReceivedCalls().ShouldBeEmpty();
        NoAdmissionOrFetch();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_UnauthorizedMissingForeignOrDeletedProof_DoesNotAdmitOrFetch()
    {
        // No membership in the application.
        _callerContext.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns((Guid?)null);
        await Should.ThrowAsync<ForbiddenException>(() => Discover());
        _authorizer.ReceivedCalls().ShouldBeEmpty();
        NoAdmissionOrFetch();
        _callerContext.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(Acme);

        // A search of another organization, even one the caller may read.
        await Should.ThrowAsync<ForbiddenException>(() => Discover(Command(GlobexSearch, rank: 1)));
        NoAdmissionOrFetch();

        // A search deleted after the gate looked.
        await Should.ThrowAsync<NotFoundException>(() => Discover(Command(DeletedSearch, rank: 1)));
        NoAdmissionOrFetch();

        // No business at the rank.
        await Should.ThrowAsync<NotFoundException>(() => Discover(Command(rank: 3)));
        NoAdmissionOrFetch();

        // An unknown or out-of-reach search is refused by the secondary Read check itself.
        _authorizer.AuthorizeAsync(Arg.Any<GetSearchByIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new NotFoundException("The requested resource was not found.")));
        await Should.ThrowAsync<NotFoundException>(() => Discover());
        NoAdmissionOrFetch();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_SourceReadRefused_DoesNotRevealRankOrWebsite()
    {
        _authorizer.AuthorizeAsync(Arg.Any<GetSearchByIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new ForbiddenException("Read access over Search is required.")));

        var refused = await Should.ThrowAsync<ForbiddenException>(() => Discover(Command(rank: 7)));

        // Neither the stored search nor its results are read, so nothing of the rank leaks.
        refused.Message.ShouldNotContain("7");
        refused.Message.ShouldNotContain("example");
        _db.ReceivedCalls().ShouldBeEmpty();
        NoAdmissionOrFetch();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_DisabledUnlistedOrMissingWebsite_ReturnsDistinctNotCheckedStates()
    {
        // Missing or blank website.
        foreach (var blank in new[] { null, "", "   " })
        {
            var missing = await Discover(Command(websiteUrl: blank));
            missing.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
            missing.Reason.ShouldBe(SocialDiscoveryReason.MissingWebsite);
            missing.SourcePlaceId.ShouldBe("ChIJplace-Two");
        }

        // An origin not exactly on the allowlist: a subdomain or a lookalike is not implied.
        foreach (var unlisted in new[] { "https://www.example.com", "https://example.com.evil.net", "https://other.org" })
        {
            var refused = await Discover(Command(websiteUrl: unlisted));
            refused.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
            refused.Reason.ShouldBe(SocialDiscoveryReason.OriginNotAllowed);
            refused.InspectedHomepage.ShouldBeNull();
        }

        // The feature off, whatever the browser last saw.
        _sourceUsage.CanDiscoverSocialProfiles.Returns(false);
        var disabled = await Discover();
        disabled.Outcome.ShouldBe(SocialDiscoveryOutcome.NotChecked);
        disabled.Reason.ShouldBe(SocialDiscoveryReason.FeatureDisabled);

        NoAdmissionOrFetch();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_AdmissionRefused_ReturnsRetryLaterWithoutFetch()
    {
        _admission.TryAdmit(Acme).Returns((IDisposable?)null);

        var refused = await Should.ThrowAsync<BusinessRuleException>(() => Discover());

        refused.Message.ShouldBe(DiscoverSocialProfiles.RetryLaterMessage);
        _admission.Received(1).TryAdmit(Acme);
        _discovery.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task DiscoverSocialProfiles_CancelledOrFailed_DoesNotMutateSearchOrLead()
    {
        // Nothing the handler is given can write: no repository, only the read side.
        typeof(DiscoverSocialProfiles).GetConstructors().Single().GetParameters()
            .Select(parameter => parameter.ParameterType)
            .ShouldNotContain(type =>
                type == typeof(ISearchRepository)
                || type == typeof(ILeadRepository)
                || type == typeof(IBusinessIdentityRepository));

        // Cancelled: the cancellation propagates, with no fabricated result, and the slots are freed.
        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns<SocialDiscoveryResult>(_ => throw new OperationCanceledException());
        await Should.ThrowAsync<OperationCanceledException>(() => Discover());
        _lease.Received(1).Dispose();

        // An unexpected fault propagates too, and still frees the slots.
        _lease.ClearReceivedCalls();
        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns<SocialDiscoveryResult>(_ => throw new InvalidOperationException("boom"));
        await Should.ThrowAsync<InvalidOperationException>(() => Discover());
        _lease.Received(1).Dispose();

        // A failed inspection is an answer, not a change.
        _lease.ClearReceivedCalls();
        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns(SocialDiscoveryResult.Failed(SocialDiscoveryReason.Timeout));
        var failed = await Discover();
        failed.Outcome.ShouldBe(SocialDiscoveryOutcome.Failed);
        _lease.Received(1).Dispose();

        // The read side is only queried.
        _db.ReceivedCalls().Select(call => call.GetMethodInfo().Name)
            .ShouldAllBe(name => name == "get_Searches" || name == "get_SearchResults");
    }

    [Fact]
    public async Task DiscoverSocialProfiles_CompletedFailedOrNotChecked_ReturnsAllPlatformsWithConsistentTime()
    {
        var completed = await Discover();
        completed.Platforms.Select(platform => platform.Platform).ShouldBe(AllPlatforms);
        completed.CheckedAt.ShouldBe(Now.AddSeconds(2));
        completed.Platforms.Where(platform => platform.Status != SocialCheckStatus.Found)
            .ShouldAllBe(platform => platform.Candidates.Count == 0);

        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns(SocialDiscoveryResult.Failed(SocialDiscoveryReason.ParseFailed, "https://example.com/"));
        var failed = await Discover();
        failed.Platforms.Select(platform => platform.Platform).ShouldBe(AllPlatforms);
        failed.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.Failed && platform.Candidates.Count == 0);
        failed.CheckedAt.ShouldBeNull();
        failed.Reason.ShouldBe(SocialDiscoveryReason.ParseFailed);

        _discovery.DiscoverAsync(Arg.Any<SocialDiscoveryInput>(), Arg.Any<CancellationToken>())
            .Returns(SocialDiscoveryResult.NotChecked(SocialDiscoveryReason.RobotsDenied));
        var robotsDenied = await Discover();
        robotsDenied.Platforms.Select(platform => platform.Platform).ShouldBe(AllPlatforms);
        robotsDenied.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.NotChecked && platform.Candidates.Count == 0);
        robotsDenied.CheckedAt.ShouldBeNull();

        var missing = await Discover(Command(websiteUrl: null));
        missing.Platforms.Select(platform => platform.Platform).ShouldBe(AllPlatforms);
        missing.Platforms.ShouldAllBe(platform => platform.Status == SocialCheckStatus.NotChecked);
        missing.CheckedAt.ShouldBeNull();

        // The synchronous backend never answers pending.
        new[] { completed, failed, robotsDenied, missing }.SelectMany(dto => dto.Platforms)
            .ShouldAllBe(platform => platform.Status != SocialCheckStatus.Pending);
    }
}
