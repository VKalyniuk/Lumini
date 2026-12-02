using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchHistoryFiltersTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");

    private static SearchSummaryDto Summary(int n, SearchStatus status = SearchStatus.Completed) => new(
        Guid.Parse($"d1000000-0000-0000-0000-{n:D12}"),
        Acme,
        $"query {n}",
        $"location {n}",
        status,
        n,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n));

    private static Result<PaginatedList<SearchSummaryDto>> Page(int skip, int total, params SearchSummaryDto[] items) =>
        Result<PaginatedList<SearchSummaryDto>>.Success(PaginatedList<SearchSummaryDto>.Create([.. items], skip, 50, total));

    private sealed record Asked(int Skip, int Take, SearchStatus? Status, string? Text);

    /// <summary>Records every list query, filters included, and answers it with what the test scripted.</summary>
    private static (ISearchApi Api, List<Asked> Asked) Api(
        Func<GetSearchesQuery, Task<Result<PaginatedList<SearchSummaryDto>>>> answer)
    {
        var asked = new List<Asked>();
        var api = Substitute.For<ISearchApi>();
        api.GetListAsync(Arg.Any<GetSearchesQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<GetSearchesQuery>();
                asked.Add(new Asked(query.Skip, query.Take, query.Status, query.Text));
                return answer(query);
            });
        return (api, asked);
    }

    [Fact]
    public async Task HistoryFilters_EditThenApply_ResetsPagingOnlyWhenApplied()
    {
        var (api, asked) = Api(query => Task.FromResult(Page(query.Skip, 120, Summary(query.Skip + 1))));
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);
        await history.NextAsync();

        // Editing alone asks nothing and moves no page; the next page still carries no filter.
        history.Filters.Status = SearchStatus.Partial;
        history.Filters.Text = "  bakery  ";
        history.Skip.ShouldBe(50);
        history.Filters.IsApplied.ShouldBeFalse();
        asked.Count.ShouldBe(2);

        await history.NextAsync();
        history.Skip.ShouldBe(100);
        asked[^1].ShouldBe(new Asked(100, 50, null, null));

        // Apply starts over at the first page with the edited values, the text trimmed.
        await history.ApplyFiltersAsync();

        history.Skip.ShouldBe(0);
        history.Filters.AppliedStatus.ShouldBe(SearchStatus.Partial);
        history.Filters.AppliedText.ShouldBe("bakery");
        asked[^1].ShouldBe(new Asked(0, 50, SearchStatus.Partial, "bakery"));
        asked.Count.ShouldBe(4);

        // Blank text applies no text filter at all.
        history.Filters.Text = "   ";
        await history.ApplyFiltersAsync();
        asked[^1].ShouldBe(new Asked(0, 50, SearchStatus.Partial, null));
    }

    [Fact]
    public async Task HistoryFilters_ClearOrPage_KeepsCorrectAppliedIntent()
    {
        var (api, asked) = Api(query => Task.FromResult(Page(query.Skip, 120, Summary(query.Skip + 1))));
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);

        history.Filters.Status = SearchStatus.Failed;
        history.Filters.Text = "Utrecht";
        await history.ApplyFiltersAsync();

        // An edit not yet applied never leaks into paging, refresh or retry.
        history.Filters.Text = "Rotterdam";
        await history.NextAsync();
        await history.PreviousAsync();
        await history.RefreshAsync();
        await history.RetryAsync();

        asked.Skip(1).ShouldBe(
        [
            new Asked(0, 50, SearchStatus.Failed, "Utrecht"),
            new Asked(50, 50, SearchStatus.Failed, "Utrecht"),
            new Asked(0, 50, SearchStatus.Failed, "Utrecht"),
            new Asked(0, 50, SearchStatus.Failed, "Utrecht"),
            new Asked(0, 50, SearchStatus.Failed, "Utrecht"),
        ]);
        history.Filters.Text.ShouldBe("Rotterdam");

        // Clear drops the edited and the applied values and asks for the first page of every search.
        await history.NextAsync();
        await history.ClearFiltersAsync();

        history.Skip.ShouldBe(0);
        history.Filters.Status.ShouldBeNull();
        history.Filters.Text.ShouldBeEmpty();
        history.Filters.IsApplied.ShouldBeFalse();
        asked[^1].ShouldBe(new Asked(0, 50, null, null));

        await history.NextAsync();
        asked[^1].ShouldBe(new Asked(50, 50, null, null));
    }

    [Fact]
    public async Task HistoryFilters_NoMatches_DistinguishesEmptyHistory()
    {
        var (api, asked) = Api(_ => Task.FromResult(Page(0, 0)));
        using var history = new SearchHistory(api);

        // No filter applied: the organization simply has no search.
        await history.LoadAsync(Acme);
        history.State.ShouldBe(SearchHistoryState.Empty);

        // Any applied filter: nothing matches them, which is not an empty history.
        history.Filters.Status = SearchStatus.Completed;
        await history.ApplyFiltersAsync();
        history.State.ShouldBe(SearchHistoryState.NoMatches);

        history.Filters.Status = null;
        history.Filters.Text = "bakery";
        await history.ApplyFiltersAsync();
        history.State.ShouldBe(SearchHistoryState.NoMatches);

        await history.ClearFiltersAsync();
        history.State.ShouldBe(SearchHistoryState.Empty);

        // Every answer came from one filtered request each; no second, unfiltered count was asked.
        asked.ShouldBe(
        [
            new Asked(0, 50, null, null),
            new Asked(0, 50, SearchStatus.Completed, null),
            new Asked(0, 50, null, "bakery"),
            new Asked(0, 50, null, null),
        ]);

        SearchMessages.HistoryNoMatches.ShouldBe("No searches match these filters.");
        SearchMessages.HistoryNoMatches.ShouldNotBe(SearchMessages.HistoryEmpty);
    }

    [Fact]
    public async Task HistoryFilters_ContextChangeOrLateResponse_DiscardsStaleRows()
    {
        // A filtered load for Acme is still on its way when the caller switches organization.
        var slow = new TaskCompletionSource<Result<PaginatedList<SearchSummaryDto>>>();
        var fresh = Summary(2);
        var (api, asked) = Api(query => query.Text == "bakery"
            ? slow.Task
            : Task.FromResult(Page(0, 1, fresh)));
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);

        history.Filters.Status = SearchStatus.Partial;
        history.Filters.Text = "bakery";
        var stale = history.ApplyFiltersAsync();

        await history.ContextChangedAsync(AcmeNetherlands);

        // The switch cleared the filters, edited and applied, and asked for the new organization's list.
        history.Filters.Status.ShouldBeNull();
        history.Filters.Text.ShouldBeEmpty();
        history.Filters.IsApplied.ShouldBeFalse();
        asked[^1].ShouldBe(new Asked(0, 50, null, null));

        // The old organization's late answer never replaces the new one.
        slow.SetResult(Page(0, 1, Summary(99, SearchStatus.Partial)));
        await stale;
        history.State.ShouldBe(SearchHistoryState.Loaded);
        history.Rows.ShouldHaveSingleItem().Id.ShouldBe(fresh.Id);

        // Nor does a late failure: an overtaken load's error is dropped as well.
        var failing = new TaskCompletionSource<Result<PaginatedList<SearchSummaryDto>>>();
        var (failingApi, _) = Api(query => query.Text == "bakery"
            ? failing.Task
            : Task.FromResult(Page(0, 1, fresh)));
        using var racing = new SearchHistory(failingApi);
        await racing.LoadAsync(Acme);
        racing.Filters.Text = "bakery";
        var overtaken = racing.ApplyFiltersAsync();
        await racing.ClearFiltersAsync();

        failing.SetException(new HttpRequestException("The network is down."));
        await overtaken;
        racing.State.ShouldBe(SearchHistoryState.Loaded);
        racing.FailureStatus.ShouldBeNull();
        racing.Rows.ShouldHaveSingleItem().Id.ShouldBe(fresh.Id);
    }

    [Fact]
    public async Task HistoryFilters_FailedApply_PreservesInputWithoutClaimingSuccess()
    {
        var calls = 0;
        var (api, asked) = Api(_ => ++calls switch
        {
            1 => Task.FromResult(Page(0, 1, Summary(1))),
            2 => Task.FromResult(Result<PaginatedList<SearchSummaryDto>>.Failure("Unavailable.", HttpStatusCode.ServiceUnavailable)),
            _ => Task.FromResult(Page(0, 1, Summary(3, SearchStatus.Partial)))
        });
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);
        history.Rows.ShouldHaveSingleItem();

        history.Filters.Status = SearchStatus.Partial;
        history.Filters.Text = "bakery";
        await history.ApplyFiltersAsync();

        // A failed apply is an error with no rows: the old, unfiltered rows are not shown as its result.
        history.State.ShouldBe(SearchHistoryState.Error);
        history.Rows.ShouldBeEmpty();
        history.FailureStatus.ShouldBe(HttpStatusCode.ServiceUnavailable);

        // The input and the intent survive, and retry asks the same filtered page again.
        history.Filters.Status.ShouldBe(SearchStatus.Partial);
        history.Filters.Text.ShouldBe("bakery");
        history.Filters.AppliedStatus.ShouldBe(SearchStatus.Partial);
        history.Filters.AppliedText.ShouldBe("bakery");

        await history.RetryAsync();

        history.State.ShouldBe(SearchHistoryState.Loaded);
        history.Rows.ShouldHaveSingleItem().Status.ShouldBe(SearchStatus.Partial);
        asked.Skip(1).ShouldBe(
        [
            new Asked(0, 50, SearchStatus.Partial, "bakery"),
            new Asked(0, 50, SearchStatus.Partial, "bakery"),
        ]);
    }

    [Fact]
    public async Task HistoryFilters_DetailAndRerunNavigation_DoesNotSubmitSearch()
    {
        var partial = Summary(7, SearchStatus.Partial);
        var (api, _) = Api(_ => Task.FromResult(Page(0, 1, partial)));
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);

        history.Filters.Status = SearchStatus.Partial;
        history.Filters.Text = "query";
        await history.ApplyFiltersAsync();
        await history.ClearFiltersAsync();
        await history.ApplyFiltersAsync();

        // A filtered row opens the entity's detail page, nothing more: no filter, no rerun, no run.
        var row = history.Rows.ShouldHaveSingleItem();
        row.DetailPath.ShouldBe(SearchNavigation.Detail(partial.Id));
        row.DetailPath.ShouldNotContain("?");
        row.DetailPath.ShouldNotContain(SearchNavigation.RerunParameter);

        // The rerun link the detail page offers is a prefill lookup on the New page, not a run.
        SearchNavigation.Rerun(partial.Id).ShouldBe($"searches/new?fromSearch={partial.Id}");

        // Filtering, clearing and paging only ever read the list; nothing submits a search.
        await api.DidNotReceiveWithAnyArgs().RunAsync(default!, default);
        await api.DidNotReceiveWithAnyArgs().GetByIdAsync(default, default);
        await api.DidNotReceiveWithAnyArgs().DiscoverSocialProfilesAsync(default, default, default!, default);
    }
}
