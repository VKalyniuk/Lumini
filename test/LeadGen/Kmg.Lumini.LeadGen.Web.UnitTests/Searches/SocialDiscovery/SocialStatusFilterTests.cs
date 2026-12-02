using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery.SocialDiscoveryFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery;

public class SocialStatusFilterTests
{
    private static int[] Ranks(SearchResultProjection projection) => [.. projection.Rows.Select(business => business.Rank)];

    [Fact]
    public async Task SocialStatusFilter_NotCheckedPendingFoundNotFoundOrFailed_PreservesDistinctPredicates()
    {
        // Each state passes Any and exactly one option; an unreadable answer is an error, never an absence.
        var expected = new Dictionary<SocialPlatformState, SocialStatusOption>
        {
            [SocialPlatformState.NotChecked] = SocialStatusOption.NotChecked,
            [SocialPlatformState.Pending] = SocialStatusOption.Checking,
            [SocialPlatformState.Found] = SocialStatusOption.LinkFound,
            [SocialPlatformState.NotFound] = SocialStatusOption.NoLinkFound,
            [SocialPlatformState.Failed] = SocialStatusOption.Failed,
            [SocialPlatformState.Unavailable] = SocialStatusOption.Failed
        };
        SocialStatusFilter.Options.Count.ShouldBe(6);
        foreach (var (state, only) in expected)
        {
            SocialStatusFilter.Options.Where(option => SocialStatusFilter.Passes(state, option))
                .ShouldBe([SocialStatusOption.Any, only], $"{state}");
        }

        // An option this page does not know keeps nothing.
        SocialStatusFilter.Passes(SocialPlatformState.Found, (SocialStatusOption)99).ShouldBeFalse();

        // The words: no absence claim for an untouched business, never "no account".
        SocialDiscoveryMessages.FilterOption(SocialStatusOption.NoLinkFound).ShouldBe(SocialDiscoveryMessages.StatusNotFound);
        SocialStatusFilter.Options.Select(SocialDiscoveryMessages.FilterOption).Distinct().Count().ShouldBe(6);
        SocialStatusFilter.Options.ShouldAllBe(option => !SocialDiscoveryMessages.FilterOption(option).Contains("account", StringComparison.OrdinalIgnoreCase));

        // A live Search: 1 completed (Instagram found, the rest not found), 2 failed, 3 not
        // inspected for a disallowed origin, 4 untouched, 5 in flight, 6 unreadable.
        var live = LiveWith(First, Acme, 1, Business(1), Business(2), Business(3), Business(4), Business(5), Business(6));
        var pending = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, _) = Api(
            () => Task.FromResult(Success(Completed(First, 1))),
            () => Task.FromResult(Success(Uniform(First, 2, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.FetchFailed, SocialCheckStatus.Failed))),
            () => Task.FromResult(Success(Uniform(First, 3, SocialDiscoveryOutcome.NotChecked, SocialDiscoveryReason.OriginNotAllowed, SocialCheckStatus.NotChecked))),
            () => Task.FromResult(Success(Completed(First, 99))),
            () => pending.Task);
        var discovery = new SocialDiscoveryState(api);
        (await discovery.StartAsync(Request(1, live))).ShouldBeTrue();
        (await discovery.StartAsync(Request(2, live))).ShouldBeTrue();
        (await discovery.StartAsync(Request(3, live))).ShouldBeTrue();
        (await discovery.StartAsync(Request(6, live))).ShouldBeTrue();
        _ = discovery.StartAsync(Request(5, live));

        var view = new SearchResultView();
        view.Project(live, canTransform: true, discovery).VisibleCount.ShouldBe(6);

        var instagram = new Dictionary<SocialStatusOption, int[]>
        {
            [SocialStatusOption.Any] = [1, 2, 3, 4, 5, 6],
            [SocialStatusOption.LinkFound] = [1],
            [SocialStatusOption.NoLinkFound] = [],
            [SocialStatusOption.NotChecked] = [3, 4],
            [SocialStatusOption.Checking] = [5],
            [SocialStatusOption.Failed] = [2, 6]
        };
        foreach (var (option, ranks) in instagram)
        {
            view.Social[SocialPlatform.Instagram] = option;
            Ranks(view.Project(live, canTransform: true, discovery)).ShouldBe(ranks, $"{option}");
        }

        // Platforms are independent: Facebook's no link found is only the completed check's.
        view.Social[SocialPlatform.Instagram] = SocialStatusOption.Any;
        view.Social.IsEmpty.ShouldBeTrue();
        view.Social[SocialPlatform.Facebook] = SocialStatusOption.NoLinkFound;
        Ranks(view.Project(live, canTransform: true, discovery)).ShouldBe([1]);

        // Without the coordinator nothing was checked, so nothing has no link found.
        Ranks(view.Project(live, canTransform: true)).ShouldBeEmpty();
        view.Social[SocialPlatform.Facebook] = SocialStatusOption.NotChecked;
        Ranks(view.Project(live, canTransform: true)).ShouldBe([1, 2, 3, 4, 5, 6]);

        // Another Search's observations are never this one's.
        var other = LiveWith(Second, Acme, 1, Business(1));
        discovery.StateOf(other, 1, SocialPlatform.Instagram).ShouldBe(SocialPlatformState.NotChecked);

        // Transforms withdrawn reset the social filters with the rest, leaving the rows and ranks alone.
        var plain = view.Project(live, canTransform: false, discovery);
        plain.OffersTransforms.ShouldBeFalse();
        view.Social.IsEmpty.ShouldBeTrue();
        Ranks(plain).ShouldBe([1, 2, 3, 4, 5, 6]);
    }

    [Fact]
    public async Task SocialStatusFilter_CombinedFilterHidesExpandedRow_PreservesSelectionAndCancelsPending()
    {
        // Drawn out of rank order: 3, 1, 2.
        var live = Live();
        var pending = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, sent) = Api(() => Task.FromResult(Success(Completed(First, 1))), () => pending.Task);
        var discovery = new SocialDiscoveryState(api);
        var details = new BusinessResultDetailsState();
        details.Closed += discovery.RowClosed;
        var view = new SearchResultView();
        var selection = new LeadSelection(Stored(First, Acme));
        selection.Toggle(2);

        (await discovery.StartAsync(Request(1, live))).ShouldBeTrue();
        view.Project(live, canTransform: true, discovery);
        details.Open(live, 2).ShouldBeTrue();
        var inFlight = discovery.StartAsync(Request(2, live));
        discovery.StateOf(live, 2, SocialPlatform.Instagram).ShouldBe(SocialPlatformState.Pending);

        // The name filter and Instagram's Link found combine with AND.
        view.Filters.Name = "Bakery 3";
        view.Social[SocialPlatform.Instagram] = SocialStatusOption.LinkFound;
        view.Project(live, canTransform: true, discovery).State.ShouldBe(SearchResultViewState.NoMatches);

        view.Filters.Name = "Bakery";
        var projection = view.Project(live, canTransform: true, discovery);
        Ranks(projection).ShouldBe([1]);

        // LG-013 closes the hidden open row; its unfinished check is cancelled and back to Not checked.
        details.Sync(live, Ranks(projection));
        details.ExpandedRank.ShouldBeNull();
        details.TakeFocus(2).ShouldBeFalse();
        sent.Count.ShouldBe(2);
        sent[1].Rank.ShouldBe(2);
        sent[1].Token.IsCancellationRequested.ShouldBeTrue();
        discovery.IsBusy.ShouldBeFalse();
        discovery.StateOf(live, 2, SocialPlatform.Instagram).ShouldBe(SocialPlatformState.NotChecked);

        // A late answer is ignored, and the completed row is untouched.
        pending.SetResult(Success(Completed(First, 2)));
        (await inFlight).ShouldBeFalse();
        discovery.StateOf(live, 2, SocialPlatform.Instagram).ShouldBe(SocialPlatformState.NotChecked);
        discovery.StateOf(live, 1, SocialPlatform.Instagram).ShouldBe(SocialPlatformState.Found);

        // Selection, filters, ordering and every original rank stay as they were.
        selection.IsSelected(2).ShouldBeTrue();
        selection.Count.ShouldBe(1);
        view.Filters.Name.ShouldBe("Bakery");
        view.Social[SocialPlatform.Instagram].ShouldBe(SocialStatusOption.LinkFound);
        view.Sort.ShouldBe(SearchResultSortMode.OriginalRank);
        live.Run.Results.Select(business => business.Rank).ShouldBe([3, 1, 2]);

        // Recomputed from what is held now, the cancelled row is Not checked, in original rank order.
        view.Social[SocialPlatform.Instagram] = SocialStatusOption.NotChecked;
        var notChecked = view.Project(live, canTransform: true, discovery);
        Ranks(notChecked).ShouldBe([2, 3]);
        notChecked.ShownRanks.ShouldBe([2, 3]);
    }
}
