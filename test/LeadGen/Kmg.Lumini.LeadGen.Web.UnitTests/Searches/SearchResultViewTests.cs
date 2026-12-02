using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchResultViewTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid First = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = Guid.Parse("d1000000-0000-0000-0000-000000000002");

    private static readonly ProviderNotices Notices = new("https://leadgen.example/terms", "https://leadgen.example/privacy");

    /// <summary>A business whose credit is checked: its provider fields may be shown and transformed.</summary>
    private static FoundBusinessDto Credited(
        int rank, string? name = null, string? address = null, string? phone = null, string? website = null,
        double? rating = null, int? reviews = null) =>
        new(rank, $"place-{rank}", name ?? $"Bakery {rank}", "bakery", address, phone, website, $"https://maps.example/{rank}", rating, reviews, "OPERATIONAL")
        {
            Attributions = [new PlaceAttributionDto($"Guide {rank}", $"https://guide{rank}.example/")]
        };

    /// <summary>A business whose credit cannot be checked: listed by reference only, its fields suppressed.</summary>
    private static FoundBusinessDto Fallback(int rank) =>
        new(rank, $"hidden-place-{rank}", $"Suppressed Name {rank}", "suppressed-category", $"Suppressed Street {rank}",
            $"+380-suppressed-{rank}", $"https://suppressed{rank}.example", $"https://maps.example/{rank}", 5.0, 999, "OPERATIONAL");

    private static LiveSearchRun Live(Guid searchId, Guid? organizationId, int generation, params FoundBusinessDto[] rows) =>
        new(new SearchRunDto(searchId, SearchStatus.Partial, IncompleteReason.Timeout, rows), organizationId, "bakery", "Lviv, Ukraine", generation);

    private static LiveSearchRun Live(params FoundBusinessDto[] rows) => Live(First, Acme, 1, rows);

    private static Result<SearchCapabilitiesDto> Allowed(bool transform) =>
        Result<SearchCapabilitiesDto>.Success(new SearchCapabilitiesDto { CanRunSearch = true, CanTransformLiveResults = transform });

    /// <summary>Answers each capabilities GET with the next scripted answer; a run or a read answers nothing useful.</summary>
    private static ISearchApi Api(params Result<SearchCapabilitiesDto>[] answers)
    {
        var sent = 0;
        var api = Substitute.For<ISearchApi>();
        api.GetCapabilitiesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(answers[Math.Min(++sent, answers.Length) - 1]));
        return api;
    }

    private static void ShouldSendNothingButCapabilities(ISearchApi api, int capabilityLoads)
    {
        api.ReceivedCalls().Count().ShouldBe(capabilityLoads);
        api.DidNotReceiveWithAnyArgs().RunAsync(default!, default);
        api.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
    }

    private static int[] Ranks(IEnumerable<FoundBusinessDto> rows) => [.. rows.Select(row => row.Rank)];

    [Fact]
    public async Task SearchResultView_HistoryOrUnavailableCapability_OffersNoTransforms()
    {
        var view = new SearchResultView();

        // History: no live response, so no business-field controls at all.
        var history = view.Project(null, canTransform: true);
        history.ShouldBe(SearchResultProjection.None);
        history.OffersTransforms.ShouldBeFalse();
        history.SortOptions.ShouldBeEmpty();

        var live = Live(Credited(3, rating: 4.0), Credited(1), Fallback(2));

        // Missing, failed or disabled capability: source-rank display stays, with a reason instead of controls.
        var unknown = new SearchCapabilitiesState(Api(Allowed(true)), Notices);
        var failed = new SearchCapabilitiesState(Api(Result<SearchCapabilitiesDto>.Failure("Unavailable", HttpStatusCode.ServiceUnavailable)), Notices);
        await failed.LoadAsync(Acme);
        var disabled = new SearchCapabilitiesState(Api(Allowed(false)), Notices);
        await disabled.LoadAsync(Acme);
        disabled.CanShowLiveContent.ShouldBeTrue();

        foreach (var capabilities in new[] { unknown, failed, disabled })
        {
            capabilities.CanTransformLiveResults.ShouldBeFalse();
            view.Filters.Name = "Bakery 3";
            view.Sort = SearchResultSortMode.NameDescending;

            var projection = view.Project(live, capabilities.CanTransformLiveResults);

            projection.OffersTransforms.ShouldBeFalse();
            projection.TransformsUnavailable.ShouldBe(SearchMessages.TransformsUnavailable);
            projection.SortOptions.ShouldBeEmpty();
            projection.OffersRatingFilter.ShouldBeFalse();
            projection.Status.ShouldBeNull();
            projection.OrderNote.ShouldBeNull();
            projection.Sort.ShouldBe(SearchResultSortMode.OriginalRank);
            Ranks(projection.Rows).ShouldBe([1, 2, 3]);
            projection.Fallback.ShouldBeEmpty();
            view.IsDefault.ShouldBeTrue();
        }
    }

    [Fact]
    public void SearchResultView_MixedCreditedAndFallbackRows_DoesNotProjectSuppressedFields()
    {
        var view = new SearchResultView();
        var live = Live(Fallback(4), Credited(3, name: "Beta"), Fallback(2), Credited(1, name: "Alpha"));

        var projection = view.Project(live, canTransform: true);

        projection.OffersTransforms.ShouldBeTrue();
        projection.ReceivedCount.ShouldBe(4);
        projection.DisplayableCount.ShouldBe(2);
        projection.FallbackCount.ShouldBe(2);
        projection.VisibleCount.ShouldBe(2);
        Ranks(projection.Rows).ShouldBe([1, 3]);
        Ranks(projection.Fallback).ShouldBe([2, 4]);

        // Only the fallback rows have a rating and reviews: no control is offered on them.
        projection.SortOptions.ShouldNotContain(SearchResultSortMode.RatingDescending);
        projection.SortOptions.ShouldNotContain(SearchResultSortMode.ReviewCountDescending);
        projection.OffersRatingFilter.ShouldBeFalse();

        // A filter on a suppressed field never matches it; the fallback section stays in original rank.
        view.Filters.Name = "Suppressed";
        view.Sort = SearchResultSortMode.NameDescending;
        var filtered = view.Project(live, canTransform: true);
        filtered.State.ShouldBe(SearchResultViewState.NoMatches);
        filtered.VisibleCount.ShouldBe(0);
        Ranks(filtered.Fallback).ShouldBe([2, 4]);
        filtered.FallbackCount.ShouldBe(2);

        view.Filters.Name = string.Empty;
        Ranks(view.Project(live, canTransform: true).Rows).ShouldBe([3, 1]);

        // No suppressed value reaches a label or status.
        string[] texts =
        [
            filtered.Status!.Text, filtered.OrderNote ?? string.Empty, projection.Status!.Text,
            .. projection.SortOptions.Select(SearchResultSort.Label)
        ];
        foreach (var text in texts)
        {
            text.ShouldNotContain("Suppressed");
            text.ShouldNotContain("suppressed");
            text.ShouldNotContain("999");
        }
    }

    [Fact]
    public async Task SearchResultView_CombinedFilters_UsesAndWithoutNetworkCalls()
    {
        var api = Api(Allowed(true));
        var capabilities = new SearchCapabilitiesState(api, Notices);
        await capabilities.LoadAsync(Acme);

        var live = Live(
            Credited(1, name: "Lviv Bakery", address: "Rynok 1", website: "https://one.example", rating: 4.6),
            Credited(2, name: "Lviv Bakery", address: "Rynok 2", website: "https://two.example", phone: "+380 1", rating: 4.8),
            Credited(3, name: "Lviv Bakery", address: "Rynok 3", rating: 4.9),
            Credited(4, name: "Lviv Bakery", address: "Rynok 4", website: "https://four.example", rating: 3.9),
            Credited(5, name: "Kyiv Bakery", address: "Rynok 5", website: "https://five.example", rating: 4.7),
            Credited(6, name: "Lviv Bakery", address: "Square 6", website: "https://six.example", rating: 4.7));
        var view = new SearchResultView();

        view.Filters.Name = "lviv";
        view.Filters.Address = "rynok";
        view.Filters.Website = ContactFilter.Available;
        view.Filters.Phone = ContactFilter.NotSupplied;
        view.Filters.SetMinimumRating("4.5").ShouldBeTrue();

        var projection = view.Project(live, capabilities.CanTransformLiveResults);

        Ranks(projection.Rows).ShouldBe([1]);
        projection.VisibleCount.ShouldBe(1);
        projection.ReceivedCount.ShouldBe(6);
        projection.Status!.Text.ShouldBe(SearchMessages.VisibleCount(1, 6, 6, 0));
        projection.Status.IsAlert.ShouldBeFalse();

        view.Reset();
        view.Project(live, capabilities.CanTransformLiveResults).VisibleCount.ShouldBe(6);

        // The only request ever sent is the capabilities load itself.
        ShouldSendNothingButCapabilities(api, capabilityLoads: 1);
    }

    [Fact]
    public void SearchResultView_AllSortModes_OrdersMissingLastAndTiesByOriginalRank()
    {
        var live = Live(
            Credited(5, name: "Gamma", rating: 3.0),
            Credited(3, name: "alpha", rating: 4.0, reviews: 0),
            Credited(1, name: "beta", rating: 4.0, reviews: 10),
            Credited(4, name: "   ", rating: 5.0, reviews: 10),
            Credited(2, name: "Alpha"));
        var view = new SearchResultView();

        var expected = new Dictionary<SearchResultSortMode, int[]>
        {
            [SearchResultSortMode.OriginalRank] = [1, 2, 3, 4, 5],
            [SearchResultSortMode.NameAscending] = [2, 3, 1, 5, 4],
            [SearchResultSortMode.NameDescending] = [5, 1, 2, 3, 4],
            [SearchResultSortMode.RatingDescending] = [4, 1, 3, 5, 2],
            [SearchResultSortMode.ReviewCountDescending] = [1, 4, 3, 2, 5]
        };

        view.Project(live, canTransform: true).SortOptions.ShouldBe(expected.Keys, ignoreOrder: true);

        foreach (var (mode, ranks) in expected)
        {
            view.Sort = mode;
            var projection = view.Project(live, canTransform: true);

            projection.Sort.ShouldBe(mode);
            Ranks(projection.Rows).ShouldBe(ranks, mode.ToString());
            Ranks(SearchResultSort.Order(live.Run.Results, mode)).ShouldBe(ranks);

            // An alternate order is the person's view, never the provider's ranking.
            if (mode == SearchResultSortMode.OriginalRank)
            {
                projection.OrderNote.ShouldBeNull();
            }
            else
            {
                projection.OrderNote.ShouldBe(SearchMessages.AlternateOrderNote);
            }

            SearchResultSort.Label(mode).ShouldNotContain("Google");
        }

        SearchMessages.AlternateOrderNote.ShouldNotContain("Google");
    }

    [Fact]
    public void SearchResultView_ZeroReviewsOrAbsentFields_ChoosesAvailableSortOptions()
    {
        var view = new SearchResultView();
        SearchResultSortMode[] basic = [SearchResultSortMode.OriginalRank, SearchResultSortMode.NameAscending, SearchResultSortMode.NameDescending];

        // Zero reviews is a value: Review count is offered; no rating anywhere, so neither Rating nor the minimum.
        var zeroReviews = view.Project(Live(Credited(1, reviews: 0), Credited(2)), canTransform: true);
        zeroReviews.SortOptions.ShouldBe([.. basic, SearchResultSortMode.ReviewCountDescending]);
        zeroReviews.OffersRatingFilter.ShouldBeFalse();

        // Neither field anywhere.
        view.Clear();
        var absent = view.Project(Live(Credited(1), Credited(2)), canTransform: true);
        absent.SortOptions.ShouldBe(basic);
        absent.OffersRatingFilter.ShouldBeFalse();

        // An ordering not offered for this response is not applied.
        view.Sort = SearchResultSortMode.RatingDescending;
        view.Project(Live(Credited(2), Credited(1)), canTransform: true).Sort.ShouldBe(SearchResultSortMode.OriginalRank);
        view.Sort.ShouldBe(SearchResultSortMode.OriginalRank);

        // One rating is enough for both the rating order and the minimum rating.
        view.Clear();
        var rated = view.Project(Live(Credited(1, rating: 4.1), Credited(2)), canTransform: true);
        rated.SortOptions.ShouldBe([.. basic, SearchResultSortMode.RatingDescending]);
        rated.OffersRatingFilter.ShouldBeTrue();
    }

    [Fact]
    public void SearchResultView_FilteredOrReset_PreservesRowsCountsRanksAndAttributions()
    {
        FoundBusinessDto[] rows = [Credited(2, name: "Beta", rating: 4.0), Credited(1, name: "Alpha"), Fallback(3), Credited(4, name: "Delta", rating: 4.5)];
        var originals = rows.Select(row => row with { }).ToArray();
        var live = Live(rows);
        var view = new SearchResultView();

        view.Filters.SetMinimumRating("4");
        view.Sort = SearchResultSortMode.NameDescending;
        var filtered = view.Project(live, canTransform: true);

        Ranks(filtered.Rows).ShouldBe([4, 2]);
        filtered.ReceivedCount.ShouldBe(4);
        filtered.FallbackCount.ShouldBe(1);

        // The projection lists the same rows, never altered copies, with their own credit.
        foreach (var row in filtered.Rows.Concat(filtered.Fallback))
        {
            rows.ShouldContain(shown => ReferenceEquals(shown, row));
            var original = originals.Single(candidate => candidate.Rank == row.Rank);
            ProviderAttribution.For(row).Kind.ShouldBe(ProviderAttribution.For(original).Kind);
            ProviderAttribution.For(row).Credits.ShouldBe(ProviderAttribution.For(original).Credits);
        }

        ProviderAttribution.For(filtered.Rows[0]).Credits.Single().Text.ShouldBe("Guide 4");

        // Reset restores the original rank with every filter cleared, sending nothing.
        view.Reset();
        view.IsDefault.ShouldBeTrue();
        view.Filters.MinimumRatingText.ShouldBeEmpty();
        var reset = view.Project(live, canTransform: true);
        Ranks(reset.Rows).ShouldBe([1, 2, 4]);
        reset.VisibleCount.ShouldBe(3);
        reset.OrderNote.ShouldBeNull();

        // The response, its order, its ranks, its status and its count are untouched.
        live.Run.Results.ShouldBe(rows);
        live.Run.Results.Select(row => row.Rank).ShouldBe([2, 1, 3, 4]);
        live.Run.Results.ShouldBe(originals);
        live.ReceivedCount.ShouldBe(4);
        live.Run.Status.ShouldBe(SearchStatus.Partial);
        live.Run.IncompleteReason.ShouldBe(IncompleteReason.Timeout);
    }

    [Fact]
    public void SearchResultView_ZeroMatchesOrEmptyResponse_ExposesDifferentStates()
    {
        var view = new SearchResultView();

        var empty = view.Project(Live(), canTransform: true);
        empty.State.ShouldBe(SearchResultViewState.EmptyResponse);
        empty.OffersTransforms.ShouldBeFalse();
        empty.TransformsUnavailable.ShouldBeNull();
        empty.ReceivedCount.ShouldBe(0);

        view.Filters.Name = "nothing like this";
        var noMatches = view.Project(Live(Credited(1), Credited(2)), canTransform: true);
        noMatches.State.ShouldBe(SearchResultViewState.NoMatches);
        noMatches.OffersTransforms.ShouldBeTrue();
        noMatches.Rows.ShouldBeEmpty();
        noMatches.ReceivedCount.ShouldBe(2);
        noMatches.Status!.Text.ShouldBe("Showing 0 of 2 businesses received.");
        view.IsDefault.ShouldBeFalse();

        view.Reset();
        view.Project(Live(Credited(1), Credited(2)), canTransform: true).State.ShouldBe(SearchResultViewState.Shown);
    }

    [Fact]
    public void SearchResultView_SearchOrContextChanges_ClearsTransientProjection()
    {
        var rows = new[] { Credited(1, name: "Alpha"), Credited(2, name: "Beta") };
        var shown = Live(First, Acme, 1, rows);
        var view = new SearchResultView();

        void SetEverything()
        {
            view.Project(shown, canTransform: true);
            view.Filters.Name = "Alpha";
            view.Sort = SearchResultSortMode.NameDescending;
            view.ToggleDetails(1);
        }

        void ShouldBeCleared()
        {
            view.IsDefault.ShouldBeTrue();
            view.ExpandedRanks.ShouldBeEmpty();
        }

        // The same response keeps everything.
        SetEverything();
        view.Project(shown, canTransform: true).VisibleCount.ShouldBe(1);
        view.Filters.Name.ShouldBe("Alpha");
        view.ExpandedRanks.ShouldBe([1]);

        // Another search, another organization, another run of the same search, or none at all.
        foreach (var other in new LiveSearchRun?[] { Live(Second, Acme, 1, rows), Live(First, AcmeNetherlands, 1, rows), Live(First, Acme, 2, rows), null })
        {
            SetEverything();
            view.Project(other, canTransform: true);
            ShouldBeCleared();
        }

        // Leaving the view or a sign-out clears it explicitly.
        SetEverything();
        view.Clear();
        ShouldBeCleared();
        view.Project(shown, canTransform: true).VisibleCount.ShouldBe(2);
    }

    [Fact]
    public async Task SearchResultView_CapabilityRevoked_RestoresOriginalRankWithoutAnotherRun()
    {
        var api = Api(Allowed(true), Allowed(false), Allowed(true));
        var capabilities = new SearchCapabilitiesState(api, Notices);
        await capabilities.LoadAsync(Acme);

        var live = Live(Credited(2, name: "Beta"), Credited(1, name: "Alpha"), Credited(3, name: "Gamma"));
        var view = new SearchResultView();
        view.Filters.Name = "a";
        view.Sort = SearchResultSortMode.NameDescending;

        Ranks(view.Project(capabilities.LiveContent(live), capabilities.CanTransformLiveResults).Rows).ShouldBe([3, 2, 1]);

        // A recheck that disables transforms: the same live response, back in original rank, filters cleared.
        await capabilities.LoadAsync(Acme);
        capabilities.CanShowLiveContent.ShouldBeTrue();
        var revoked = view.Project(capabilities.LiveContent(live), capabilities.CanTransformLiveResults);

        revoked.OffersTransforms.ShouldBeFalse();
        Ranks(revoked.Rows).ShouldBe([1, 2, 3]);
        revoked.ReceivedCount.ShouldBe(3);
        view.IsDefault.ShouldBeTrue();
        live.Run.Results.Count.ShouldBe(3);

        // Allowed again: the controls return at their defaults; nothing old is restored.
        await capabilities.LoadAsync(Acme);
        var restored = view.Project(capabilities.LiveContent(live), capabilities.CanTransformLiveResults);
        restored.OffersTransforms.ShouldBeTrue();
        restored.Sort.ShouldBe(SearchResultSortMode.OriginalRank);
        Ranks(restored.Rows).ShouldBe([1, 2, 3]);

        // Only the three capability GETs: no run, no stored-search read.
        ShouldSendNothingButCapabilities(api, capabilityLoads: 3);
    }

    [Fact]
    public void SearchResultView_InlineDetailsToggle_PreservesControlsAndSelection()
    {
        var live = Live(Credited(1, name: "Alpha", rating: 4.0), Credited(2, name: "Beta"), Credited(3, name: "Gamma", rating: 4.5));
        var stored = new SearchDto(
            First, Acme, "bakery", "Lviv, Ukraine", SearchStatus.Partial, 3,
            new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), IncompleteReason.Timeout, 1,
            new DateTimeOffset(2026, 11, 3, 9, 0, 5, TimeSpan.Zero),
            [.. Enumerable.Range(1, 3).Select(rank => new SearchResultRefDto(rank, $"place-{rank}", $"https://maps.example/{rank}"))]);
        var selection = new LeadSelection(stored);
        var view = new SearchResultView();

        view.Project(live, canTransform: true);
        view.Filters.SetMinimumRating("4");
        view.Sort = SearchResultSortMode.RatingDescending;
        selection.Toggle(2).ShouldBeTrue();
        selection.Toggle(3).ShouldBeTrue();
        var before = view.Project(live, canTransform: true);
        Ranks(before.Rows).ShouldBe([3, 1]);

        // Opening and closing a row's details is not a departure.
        view.ToggleDetails(3).ShouldBeTrue();
        view.ExpandedRanks.ShouldBe([3]);
        var open = view.Project(live, canTransform: true);
        view.ToggleDetails(3).ShouldBeFalse();
        view.ExpandedRanks.ShouldBeEmpty();
        var closed = view.Project(live, canTransform: true);

        foreach (var after in new[] { open, closed })
        {
            Ranks(after.Rows).ShouldBe(Ranks(before.Rows));
            after.Sort.ShouldBe(SearchResultSortMode.RatingDescending);
            after.Status.ShouldBe(before.Status);
        }

        view.Filters.MinimumRating.ShouldBe(4m);
        selection.Selected.ShouldBe([2, 3]);
    }
}
