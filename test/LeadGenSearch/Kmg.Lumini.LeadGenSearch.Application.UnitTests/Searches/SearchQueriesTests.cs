using Kmg.Lumini.BuildingBlocks.Application.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGenSearch.Application.Database;
using Kmg.Lumini.LeadGenSearch.Application.Searches;
using Kmg.Lumini.LeadGenSearch.Application.Searches.ReadModels;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Application.Sources;
using Kmg.Lumini.LeadGenSearch.Domain.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;
using ContractSearchStatus = Kmg.Lumini.LeadGenSearch.Sdk.Searches.SearchStatus;
using SearchStatus = Kmg.Lumini.LeadGenSearch.Domain.Searches.SearchStatus;

namespace Kmg.Lumini.LeadGenSearch.Application.UnitTests.Searches;

public class SearchQueriesTests
{
    private static readonly Guid Acme = new("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = new("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid Globex = new("0b000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset Monday = new(2026, 10, 26, 9, 0, 0, TimeSpan.Zero);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ICallerContext StandingIn(Guid? active)
    {
        var context = Substitute.For<ICallerContext>();
        context.ActiveOrganizationAsync(Arg.Any<CancellationToken>()).Returns(active);
        return context;
    }

    private static IReadDb Db(SearchReadModel[] searches, params SearchResultReadModel[] results)
    {
        var db = Substitute.For<IReadDb>();
        db.Searches.Returns(searches.AsQueryable());
        db.SearchResults.Returns(results.AsQueryable());
        return db;
    }

    private static SearchReadModel Row(string id, Guid organization, DateTimeOffset startedAt, string query = "dentists") =>
        new()
        {
            Id = new Guid(id),
            OrganizationId = organization,
            Query = query,
            Location = "Utrecht",
            Status = SearchStatus.Completed,
            ResultCount = 0,
            ProviderRequestCount = 1,
            StartedAt = startedAt,
            FinishedAt = startedAt.AddSeconds(3),
        };

    private static SearchResultReadModel Result(string searchId, int rank, string placeId) =>
        new() { SearchId = new Guid(searchId), Rank = rank, Source = "google-places", SourcePlaceId = placeId };

    [Fact]
    public async Task GetAll_Caller_ReturnsActiveOrganizationOnlyNewestFirst()
    {
        var db = Db(
        [
            Row("00000000-0000-0000-0000-000000000001", Acme, Monday),
            Row("00000000-0000-0000-0000-000000000002", Acme, Monday.AddDays(1)),
            // Same start as the first: the id breaks the tie.
            Row("00000000-0000-0000-0000-000000000000", Acme, Monday),
            Row("00000000-0000-0000-0000-000000000003", AcmeNetherlands, Monday.AddDays(2)),
            Row("00000000-0000-0000-0000-000000000004", Globex, Monday.AddDays(3)),
        ]);

        var page = await new GetAll(db, StandingIn(Acme)).Handle(new GetSearchesQuery(), Token);

        page.Items.Select(search => search.Id).ShouldBe(
        [
            new Guid("00000000-0000-0000-0000-000000000002"),
            new Guid("00000000-0000-0000-0000-000000000000"),
            new Guid("00000000-0000-0000-0000-000000000001"),
        ]);
        page.Items[0].ShouldBe(new SearchSummaryDto(
            new Guid("00000000-0000-0000-0000-000000000002"),
            Acme,
            "dentists",
            "Utrecht",
            ContractSearchStatus.Completed,
            0,
            Monday.AddDays(1)));
    }

    [Fact]
    public async Task GetAll_NoActiveOrganization_ReturnsEmptyPage()
    {
        var db = Db([Row("00000000-0000-0000-0000-000000000001", Acme, Monday)]);

        var page = await new GetAll(db, StandingIn(null)).Handle(new GetSearchesQuery(), Token);

        page.Items.ShouldBeEmpty();
    }

    private static SearchReadModel Run(
        int number,
        Guid organization,
        SearchStatus status = SearchStatus.Completed,
        string query = "dentists",
        string location = "Utrecht",
        int startedMinute = -1) =>
        new()
        {
            Id = new Guid($"00000000-0000-0000-0000-{number:D12}"),
            OrganizationId = organization,
            Query = query,
            Location = location,
            Status = status,
            ResultCount = status == SearchStatus.Failed ? 0 : 3,
            ProviderRequestCount = 1,
            // By default a higher number started later, so it lists first.
            StartedAt = Monday.AddMinutes(startedMinute < 0 ? number : startedMinute),
            FinishedAt = Monday.AddMinutes(startedMinute < 0 ? number : startedMinute).AddSeconds(3),
        };

    private static int[] Numbers(PaginatedList<SearchSummaryDto> page) =>
        page.Items.Select(search => int.Parse(search.Id.ToString()[^12..])).ToArray();

    [Fact]
    public async Task GetSearches_Filters_AlwaysNarrowsToActiveOrganization()
    {
        var db = Db(
        [
            Run(1, Acme, SearchStatus.Partial, query: "bakers"),
            Run(2, AcmeNetherlands, SearchStatus.Partial, query: "bakers"),
            Run(3, Globex, SearchStatus.Partial, query: "bakers"),
        ]);
        var filtered = new GetSearchesQuery { Status = ContractSearchStatus.Partial, Text = "bakers" };

        var page = await new GetAll(db, StandingIn(Acme)).Handle(filtered, Token);

        // Every row matches the filters; only the active organization's own one is listed.
        Numbers(page).ShouldBe([1]);
        page.TotalCount.ShouldBe(1);
        page.Items.ShouldAllBe(search => search.OrganizationId == Acme);
        (await new GetAll(db, StandingIn(null)).Handle(filtered, Token)).TotalCount.ShouldBe(0);
    }

    [Fact]
    public async Task GetSearches_StatusFilter_ReturnsMatchingTerminalRuns()
    {
        var db = Db(
        [
            Run(1, Acme, SearchStatus.Completed),
            Run(2, Acme, SearchStatus.Partial),
            Run(3, Acme, SearchStatus.Failed),
            Run(4, Acme, SearchStatus.Partial),
        ]);
        var handler = new GetAll(db, StandingIn(Acme));

        var partial = await handler.Handle(new GetSearchesQuery { Status = ContractSearchStatus.Partial }, Token);
        Numbers(partial).ShouldBe([4, 2]);
        partial.TotalCount.ShouldBe(2);
        partial.Items.ShouldAllBe(search => search.Status == ContractSearchStatus.Partial);

        Numbers(await handler.Handle(new GetSearchesQuery { Status = ContractSearchStatus.Completed }, Token)).ShouldBe([1]);
        Numbers(await handler.Handle(new GetSearchesQuery { Status = ContractSearchStatus.Failed }, Token)).ShouldBe([3]);
        Numbers(await handler.Handle(new GetSearchesQuery { Status = null }, Token)).ShouldBe([4, 3, 2, 1]);
    }

    [Fact]
    public async Task GetSearches_UndefinedStatusOrLongText_ReturnsValidationFailure()
    {
        var longest = new string('a', GetSearchesQuery.MaxTextLength);
        var db = Db([Run(1, Acme, query: longest)]);
        var handler = new GetAll(db, StandingIn(Acme));

        GetSearchesQuery[] invalid =
        [
            new() { Status = (ContractSearchStatus)3 },
            new() { Status = (ContractSearchStatus)(-1) },
            new() { Text = longest + "a" },
            new() { Text = "  " + longest + "a  " },
        ];

        foreach (var query in invalid)
        {
            var refused = await Should.ThrowAsync<ArgumentException>(() => handler.Handle(query, Token));

            // No parameter name, so the message reaches the caller as a 400 as written.
            refused.ParamName.ShouldBeNull();
        }

        _ = db.DidNotReceive().Searches;

        // The length is checked once trimmed, so padding around the longest text is allowed.
        (await handler.Handle(new GetSearchesQuery { Text = "  " + longest + "  " }, Token)).TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetSearches_InvalidPaging_RefusesBeforeQueryExecution()
    {
        var db = Db([Run(1, Acme)]);
        var context = StandingIn(Acme);
        var handler = new GetAll(db, context);

        GetSearchesQuery[] invalid =
        [
            new() { Skip = -1 },
            new() { Take = 0 },
            new() { Take = -5 },
            new() { Skip = -1, Take = 0, Text = "dentists" },
        ];

        foreach (var query in invalid)
        {
            var refused = await Should.ThrowAsync<ArgumentException>(() => handler.Handle(query, Token));
            refused.ParamName.ShouldBeNull();
        }

        // Refused before the caller is resolved or any row is read.
        _ = db.DidNotReceive().Searches;
        await context.DidNotReceive().ActiveOrganizationAsync(Arg.Any<CancellationToken>());

        // The bounds themselves are allowed.
        (await handler.Handle(new GetSearchesQuery { Skip = 0, Take = 1 }, Token)).TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetSearches_WhitespaceText_PreservesUnfilteredBehavior()
    {
        var db = Db([Run(1, Acme, query: "bakers"), Run(2, Acme, location: "Den Haag"), Run(3, Globex)]);
        var handler = new GetAll(db, StandingIn(Acme));

        var unfiltered = await handler.Handle(new GetSearchesQuery(), Token);

        foreach (var blank in new[] { "", " ", "  \t  " })
        {
            var page = await handler.Handle(new GetSearchesQuery { Text = blank }, Token);

            page.Items.ShouldBe(unfiltered.Items);
            page.TotalCount.ShouldBe(unfiltered.TotalCount);
        }

        Numbers(unfiltered).ShouldBe([2, 1]);
    }

    [Fact]
    public async Task GetSearches_TextFilter_MatchesQueryOrLocationAsLiteralSubstring()
    {
        var db = Db(
        [
            Run(1, Acme, query: "Dentists", location: "Utrecht"),
            Run(2, Acme, query: "bakers", location: "Den Haag"),
            Run(3, Acme, query: "100% vegan", location: "Rotterdam"),
            Run(4, Acme, query: "plumbers_24h", location: "Delft"),
            Run(5, Acme, query: "florists", location: "Zuid\\Oost"),
            Run(6, Acme, query: "1000 vegan", location: "Breda"),
            Run(7, Acme, query: "plumbers-24h", location: "Gouda"),
            Run(8, Globex, query: "dentists 100%_\\", location: "Den Haag"),
        ]);
        var handler = new GetAll(db, StandingIn(Acme));

        async Task<int[]> Matching(string text) =>
            Numbers(await handler.Handle(new GetSearchesQuery { Text = text }, Token));

        // Case-insensitive, in the query or the location, trimmed.
        (await Matching("DENT")).ShouldBe([1]);
        (await Matching("  den  ")).ShouldBe([2, 1]);
        (await Matching("HAAG")).ShouldBe([2]);

        // Wildcard and escape characters match only themselves.
        (await Matching("0%")).ShouldBe([3]);
        (await Matching("s_2")).ShouldBe([4]);
        (await Matching("_")).ShouldBe([4]);
        (await Matching("\\")).ShouldBe([5]);
        (await Matching("d%s")).ShouldBeEmpty();
        (await Matching("1_0")).ShouldBeEmpty();

        // A substring, not a pattern or a word search.
        (await Matching("vegan rot")).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetSearches_CombinedFilters_CountsBeforePagingInStableOrder()
    {
        var db = Db(
        [
            Run(1, Acme, SearchStatus.Partial, query: "dentists"),
            // Started together with run 3: the id breaks the tie.
            Run(2, Acme, SearchStatus.Partial, query: "bakers", location: "Dentergem", startedMinute: 3),
            Run(3, Acme, SearchStatus.Partial, query: "dentists"),
            Run(4, Acme, SearchStatus.Completed, query: "dentists"),
            Run(5, Acme, SearchStatus.Partial, query: "bakers", location: "Utrecht"),
            Run(6, Globex, SearchStatus.Partial, query: "dentists"),
            Run(7, Acme, SearchStatus.Partial, query: "dentists"),
        ]);
        var handler = new GetAll(db, StandingIn(Acme));

        GetSearchesQuery Page(int skip) =>
            new() { Status = ContractSearchStatus.Partial, Text = "DENT", Skip = skip, Take = 2 };

        var first = await handler.Handle(Page(0), Token);
        var second = await handler.Handle(Page(2), Token);
        var past = await handler.Handle(Page(4), Token);

        // Partial AND (query OR location contains "dent"): runs 7, 2, 3, 1, counted before paging.
        Numbers(first).ShouldBe([7, 2]);
        Numbers(second).ShouldBe([3, 1]);
        past.Items.ShouldBeEmpty();
        new[] { first, second, past }.ShouldAllBe(page => page.TotalCount == 4);
        second.Skip.ShouldBe(2);
        second.Take.ShouldBe(2);
    }

    [Fact]
    public async Task GetSearches_OmittedFilters_PreservesExistingContractBehavior()
    {
        var query = new GetSearchesQuery();
        query.Status.ShouldBeNull();
        query.Text.ShouldBeNull();
        query.Skip.ShouldBe(0);
        query.Take.ShouldBe(50);

        var db = Db(
        [
            Run(1, Acme, SearchStatus.Completed),
            Run(2, Acme, SearchStatus.Partial, query: "bakers"),
            Run(3, Acme, SearchStatus.Failed, location: "Delft"),
            Run(4, AcmeNetherlands),
        ]);

        var page = await new GetAll(db, StandingIn(Acme)).Handle(query, Token);

        Numbers(page).ShouldBe([3, 2, 1]);
        page.TotalCount.ShouldBe(3);
        page.Skip.ShouldBe(0);
        page.Take.ShouldBe(50);
        page.Items[1].ShouldBe(new SearchSummaryDto(
            new Guid("00000000-0000-0000-0000-000000000002"),
            Acme,
            "bakers",
            "Utrecht",
            ContractSearchStatus.Partial,
            3,
            Monday.AddMinutes(2)));
    }

    [Fact]
    public async Task GetById_Existing_ReturnsRunMetadataAndPlaceIds()
    {
        const string id = "00000000-0000-0000-0000-000000000001";
        var row = new SearchReadModel
        {
            Id = new Guid(id),
            OrganizationId = Acme,
            Query = "dentists",
            Location = "Utrecht",
            Status = SearchStatus.Partial,
            IncompleteReason = SearchIncompleteReason.Timeout,
            ResultCount = 2,
            ProviderRequestCount = 2,
            StartedAt = Monday,
            FinishedAt = Monday.AddMinutes(2),
        };
        var db = Db(
            [row, Row("00000000-0000-0000-0000-000000000002", Acme, Monday)],
            Result(id, 2, "place-b"),
            Result(id, 1, "place-a"),
            Result("00000000-0000-0000-0000-000000000002", 1, "place-other"));

        var search = (await new GetById(db).Handle(new GetSearchByIdQuery { Id = new Guid(id) }, Token)).ShouldNotBeNull();

        search.Id.ShouldBe(new Guid(id));
        search.OrganizationId.ShouldBe(Acme);
        search.Query.ShouldBe("dentists");
        search.Location.ShouldBe("Utrecht");
        search.Status.ShouldBe(ContractSearchStatus.Partial);
        search.IncompleteReason.ShouldBe(IncompleteReason.Timeout);
        search.ResultCount.ShouldBe(2);
        search.ProviderRequestCount.ShouldBe(2);
        search.CreatedAt.ShouldBe(Monday);
        search.FinishedAt.ShouldBe(Monday.AddMinutes(2));
        search.Results.Select(result => (result.Rank, result.SourcePlaceId)).ShouldBe([(1, "place-a"), (2, "place-b")]);
    }

    [Fact]
    public async Task GetById_Existing_ReturnsMapsUrlBuiltFromQueryLocationAndPlaceId()
    {
        const string id = "00000000-0000-0000-0000-000000000001";
        var db = Db([Row(id, Acme, Monday, query: "dentists & co")], Result(id, 1, "ChIJ123"));

        var search = await new GetById(db).Handle(new GetSearchByIdQuery { Id = new Guid(id) }, Token);

        search.ShouldNotBeNull().Results.ShouldHaveSingleItem().MapsUrl.ShouldBe(
            "https://www.google.com/maps/search/?api=1&query=dentists%20%26%20co%20in%20Utrecht&query_place_id=ChIJ123");
    }

    [Fact]
    public async Task GetById_RowGoneAfterTheGate_ReturnsNull()
    {
        var search = await new GetById(Db([]))
            .Handle(new GetSearchByIdQuery { Id = new Guid("00000000-0000-0000-0000-000000000001") }, Token);

        search.ShouldBeNull();
    }

    [Fact]
    public async Task GetSearchCapabilities_EnabledPolicy_ReturnsEffectivePublicFlagsOnly()
    {
        var policy = Substitute.For<ISourceUsagePolicy>();
        policy.CanRunSearch.Returns(true);
        policy.CanTransformLiveResults.Returns(false);

        var capabilities = await new GetCapabilities(policy).Handle(new GetSearchCapabilitiesQuery(), Token);

        capabilities.CanRunSearch.ShouldBeTrue();
        capabilities.CanTransformLiveResults.ShouldBeFalse();
        // Effective switches only: no configuration evidence or other field travels with them.
        typeof(SearchCapabilitiesDto).GetProperties().Select(property => property.Name)
            .ShouldBe(
                [
                    nameof(SearchCapabilitiesDto.CanRunSearch),
                    nameof(SearchCapabilitiesDto.CanTransformLiveResults),
                    nameof(SearchCapabilitiesDto.CanDiscoverSocialProfiles),
                ],
                ignoreOrder: true);
    }

    [Fact]
    public async Task GetSearchCapabilities_DiscoveryPolicy_ReturnsEffectiveFlagWithoutAllowlist()
    {
        async Task<SearchCapabilitiesDto> Capabilities(bool placesEnabled, bool discoveryEnabled, params string[] allowedOrigins)
        {
            var policy = new SourceUsagePolicy(
                new SourceUsageOptions { GooglePlacesEnabled = placesEnabled },
                new SocialDiscoveryOptions { Enabled = discoveryEnabled, AllowedOrigins = allowedOrigins });
            return await new GetCapabilities(policy).Handle(new GetSearchCapabilitiesQuery(), Token);
        }

        // Off by default, and off unless the source, the switch and a nonempty allowlist all are.
        (await Capabilities(placesEnabled: false, discoveryEnabled: false)).CanDiscoverSocialProfiles.ShouldBeFalse();
        (await Capabilities(placesEnabled: false, discoveryEnabled: true, "https://example.com")).CanDiscoverSocialProfiles.ShouldBeFalse();
        (await Capabilities(placesEnabled: true, discoveryEnabled: false, "https://example.com")).CanDiscoverSocialProfiles.ShouldBeFalse();
        (await Capabilities(placesEnabled: true, discoveryEnabled: true)).CanDiscoverSocialProfiles.ShouldBeFalse();

        var enabled = await Capabilities(placesEnabled: true, discoveryEnabled: true, "https://example.com");
        enabled.CanDiscoverSocialProfiles.ShouldBeTrue();
        enabled.CanRunSearch.ShouldBeTrue();

        // Only the effective flag travels: the allowlist appears nowhere in the answer.
        System.Text.Json.JsonSerializer.Serialize(enabled).ShouldNotContain("example.com");
    }
}
