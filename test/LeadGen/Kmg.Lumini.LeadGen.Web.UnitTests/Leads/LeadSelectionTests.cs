using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadSelectionTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid SearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset At = new(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);
    private static readonly ProductGrants SaveGrants = new(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: true);

    internal static SearchDto Search(Guid organizationId, params int[] ranks) => new(
        SearchId,
        organizationId,
        "bakery",
        "Utrecht",
        default,
        ranks.Length,
        At,
        default,
        1,
        At,
        [.. ranks.Select(rank => new SearchResultRefDto(rank, $"place-{rank}", $"https://maps.google.com/?cid={rank}"))]);

    [Fact]
    public void LeadSelection_EmptyDuplicateOrForeignContext_DoesNotStartBatch()
    {
        var selection = new LeadSelection(Search(Acme, 1, 2, 3, 4));

        // Nothing selected: nothing is sent.
        selection.Check(SaveGrants, Acme, busy: false).ShouldBe(LeadSelectionRefusal.Empty);
        selection.Confirm(SaveGrants, Acme, busy: false).ShouldBeNull();

        // A rank selected twice is one reference; a rank the loaded search does not hold is none;
        // the order is the ranks', not the clicks'.
        selection.Toggle(3).ShouldBeTrue();
        selection.Toggle(1).ShouldBeTrue();
        selection.Toggle(9).ShouldBeFalse();
        selection.Toggle(4).ShouldBeTrue();
        selection.Toggle(4).ShouldBeFalse();
        selection.Selected.ShouldBe([1, 3]);
        selection.Count.ShouldBe(2);
        selection.IsSelected(9).ShouldBeFalse();

        // A repeated activation while a batch runs starts no second one.
        selection.Check(SaveGrants, Acme, busy: true).ShouldBe(LeadSelectionRefusal.Busy);
        selection.Confirm(SaveGrants, Acme, busy: true).ShouldBeNull();

        // Another organization than the search's, or none: no batch.
        selection.Check(SaveGrants, AcmeNetherlands, busy: false).ShouldBe(LeadSelectionRefusal.OtherOrganization);
        selection.Confirm(SaveGrants, null, busy: false).ShouldBeNull();

        // Without Search Read or Lead Write: no batch.
        selection.Check(SaveGrants with { LeadWrite = false }, Acme, busy: false).ShouldBe(LeadSelectionRefusal.NoPermission);
        selection.Check(SaveGrants with { SearchRead = false }, Acme, busy: false).ShouldBe(LeadSelectionRefusal.NoPermission);
        selection.Confirm(ProductGrants.None, Acme, busy: false).ShouldBeNull();

        // In its own context, with the grants, the batch is the selected ranks in rank order.
        selection.Check(SaveGrants, Acme, busy: false).ShouldBe(LeadSelectionRefusal.None);
        var request = selection.Confirm(SaveGrants, Acme, busy: false).ShouldNotBeNull();
        request.SourceSearchId.ShouldBe(SearchId);
        request.OrganizationId.ShouldBe(Acme);
        request.Ranks.ShouldBe([1, 3]);

        // Cleared, it is empty again.
        selection.Clear();
        selection.Confirm(SaveGrants, Acme, busy: false).ShouldBeNull();
    }

    private static FoundBusinessDto Credited(int rank, string name, double? rating = null) =>
        new(rank, $"place-{rank}", name, "bakery", $"Street {rank}", null, null, $"https://maps.example/{rank}", rating, null, "OPERATIONAL")
        {
            Attributions = [new PlaceAttributionDto($"Guide {rank}", $"https://guide{rank}.example/")]
        };

    // No checked credit: listed by reference only, outside every filter.
    private static FoundBusinessDto Fallback(int rank) =>
        new(rank, $"place-{rank}", $"Suppressed {rank}", "bakery", null, null, null, $"https://maps.example/{rank}", 5.0, 9, "OPERATIONAL");

    private static LiveSearchRun Live(params FoundBusinessDto[] rows) =>
        new(new SearchRunDto(SearchId, SearchStatus.Completed, default, rows), Acme, "bakery", "Utrecht", 1);

    [Fact]
    public void LeadSelection_FilterSortAndVisibleToggle_PreservesHiddenStableReferences()
    {
        var live = Live(Credited(1, "Alpha", 4.5), Credited(2, "Beta"), Credited(3, "Gamma", 4.0), Fallback(4), Credited(5, "Delta", 3.0));
        var selection = new LeadSelection(Search(Acme, 1, 2, 3, 4, 5));
        var view = new SearchResultView();

        // Nothing selected: the checkbox is unchecked over the five visible references.
        var all = view.Project(live, canTransform: true);
        all.ShownRanks.ShouldBe([1, 2, 3, 5, 4]);
        selection.VisibleState(all.ShownRanks).ShouldBe(LeadVisibleSelection.Unchecked);

        selection.Toggle(2).ShouldBeTrue();
        selection.Toggle(5).ShouldBeTrue();
        selection.VisibleState(all.ShownRanks).ShouldBe(LeadVisibleSelection.Mixed);

        // A filter and an ordering hide 2 and 5; they stay selected, keyed by rank, not position.
        view.Filters.SetMinimumRating("4");
        view.Sort = SearchResultSortMode.RatingDescending;
        var filtered = view.Project(live, canTransform: true);
        filtered.ShownRanks.ShouldBe([1, 3, 4]);
        selection.VisibleState(filtered.ShownRanks).ShouldBe(LeadVisibleSelection.Unchecked);
        selection.HiddenCount(filtered.ShownRanks).ShouldBe(2);
        selection.Selected.ShouldBe([2, 5]);

        // Select all selects the visible rows, the displayed fallback reference included.
        selection.ToggleVisible(filtered.ShownRanks).ShouldBeTrue();
        selection.VisibleState(filtered.ShownRanks).ShouldBe(LeadVisibleSelection.Checked);
        selection.Selected.ShouldBe([1, 2, 3, 4, 5]);
        selection.HiddenCount(filtered.ShownRanks).ShouldBe(2);

        // Clear visible selection, through the checkbox or the button, keeps the hidden ones.
        selection.ToggleVisible(filtered.ShownRanks).ShouldBeFalse();
        selection.Selected.ShouldBe([2, 5]);
        selection.SelectVisible(filtered.ShownRanks);
        selection.ClearVisible(filtered.ShownRanks);
        selection.Selected.ShouldBe([2, 5]);

        // A rank the search does not hold is never visible; with none visible the checkbox is disabled.
        selection.VisibleState([9]).ShouldBe(LeadVisibleSelection.NoneVisible);
        selection.ToggleVisible([9]).ShouldBeFalse();
        selection.Selected.ShouldBe([2, 5]);

        // Reset shows them again, still selected, the original rows and ranks untouched.
        view.Reset();
        var reset = view.Project(live, canTransform: true);
        reset.ShownRanks.ShouldBe([1, 2, 3, 5, 4]);
        selection.HiddenCount(reset.ShownRanks).ShouldBe(0);
        selection.VisibleState(reset.ShownRanks).ShouldBe(LeadVisibleSelection.Mixed);
        Ranks(live.Run.Results).ShouldBe([1, 2, 3, 4, 5]);
    }

    [Fact]
    public void LeadSelection_FilteredBatchConfirmation_IncludesHiddenCountAndOriginalOrder()
    {
        var live = Live(Credited(1, "Delta"), Credited(2, "Alpha"), Fallback(3), Credited(4, "Charlie"), Credited(5, "Bravo"));
        var selection = new LeadSelection(Search(Acme, 1, 2, 3, 4, 5));
        var view = new SearchResultView();

        // Selected under one view, then hidden by a name filter.
        view.Project(live, canTransform: true);
        selection.Toggle(4).ShouldBeTrue();
        view.Filters.Name = "a";
        view.Sort = SearchResultSortMode.NameDescending;
        var shown = view.Project(live, canTransform: true);
        Ranks(shown.Rows).ShouldBe([1, 4, 5, 2]);

        view.Filters.Name = "  ALPHA ";
        shown = view.Project(live, canTransform: true);
        shown.ShownRanks.ShouldBe([2, 3]);

        // Select all visible: the filtered row and the fallback reference, the hidden one kept.
        selection.ToggleVisible(shown.ShownRanks).ShouldBeTrue();
        var hidden = selection.HiddenCount(shown.ShownRanks);
        hidden.ShouldBe(1);

        // The status and the confirmation count every selected reference, saying how many are hidden.
        LeadPresentation.SelectionStatus(selection.Count, hidden).Text
            .ShouldBe("3 results selected. 1 of them is hidden by the current filters.");
        var confirm = LeadMessages.ConfirmBatch(selection.Count, "Acme", hidden);
        confirm.ShouldStartWith("3 results are saved as leads in Acme");
        confirm.ShouldContain("This includes 1 selected result hidden by the current filters.");
        LeadMessages.ConfirmBatch(selection.Count, "Acme").ShouldNotContain("hidden");

        // The batch dispatches in original rank order, hidden references included, whatever the view's order.
        var request = selection.Confirm(SaveGrants, Acme, busy: false).ShouldNotBeNull();
        request.Ranks.ShouldBe([2, 3, 4]);
        request.SourceSearchId.ShouldBe(SearchId);
    }

    private static int[] Ranks(IEnumerable<FoundBusinessDto> rows) => [.. rows.Select(row => row.Rank)];
}
