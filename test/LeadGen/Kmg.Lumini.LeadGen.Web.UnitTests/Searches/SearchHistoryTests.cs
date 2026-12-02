using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchHistoryTests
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

    /// <summary>Records every list query and answers it with what the test scripted.</summary>
    private static (ISearchApi Api, List<GetSearchesQuery> Asked) Api(
        Func<GetSearchesQuery, Task<Result<PaginatedList<SearchSummaryDto>>>> answer)
    {
        var asked = new List<GetSearchesQuery>();
        var api = Substitute.For<ISearchApi>();
        api.GetListAsync(Arg.Any<GetSearchesQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<GetSearchesQuery>();
                asked.Add(new GetSearchesQuery { Skip = query.Skip, Take = query.Take });
                return answer(query);
            });
        return (api, asked);
    }

    [Fact]
    public async Task SearchHistory_LoadAndPaging_PreserveServerScopeOrderAndTotalCount()
    {
        // The server answers newest first in an order this class must not change; 120 in all.
        var first = Enumerable.Range(1, 50).Select(n => Summary(n)).Reverse().ToArray();
        var second = Enumerable.Range(51, 50).Select(n => Summary(n)).ToArray();
        var third = Enumerable.Range(101, 20).Select(n => Summary(n)).ToArray();
        var (api, asked) = Api(query => Task.FromResult(query.Skip switch
        {
            0 => Page(0, 120, first),
            50 => Page(50, 120, second),
            _ => Page(100, 120, third)
        }));
        using var history = new SearchHistory(api);

        await history.LoadAsync(Acme);

        history.State.ShouldBe(SearchHistoryState.Loaded);
        history.TotalCount.ShouldBe(120);
        history.Rows.Select(row => row.Id).ShouldBe(first.Select(search => search.Id));
        history.HasPrevious.ShouldBeFalse();
        history.HasNext.ShouldBeTrue();

        await history.NextAsync();
        history.Rows.Select(row => row.Id).ShouldBe(second.Select(search => search.Id));

        await history.NextAsync();
        history.Rows.Select(row => row.Id).ShouldBe(third.Select(search => search.Id));
        history.HasNext.ShouldBeFalse();

        // Past the server's total nothing is asked.
        await history.NextAsync();

        await history.PreviousAsync();
        history.Skip.ShouldBe(50);

        // Every request is the server's list unchanged: Take=50, no organization, paged by Skip.
        asked.Select(query => (query.Skip, query.Take)).ShouldBe([(0, 50), (50, 50), (100, 50), (50, 50)]);
        typeof(GetSearchesQuery).GetProperties().Select(property => property.Name).ShouldBe(["Skip", "Take", "Status", "Text"], ignoreOrder: true);
    }

    [Fact]
    public async Task SearchHistory_RefreshOrContextChange_ResetsSkip()
    {
        var (api, asked) = Api(query => Task.FromResult(Page(query.Skip, 120, Summary(query.Skip + 1))));
        using var history = new SearchHistory(api);
        await history.LoadAsync(Acme);
        await history.NextAsync();
        history.Skip.ShouldBe(50);

        await history.RefreshAsync();
        history.Skip.ShouldBe(0);

        await history.NextAsync();

        // The same organization again is no change: the page stays.
        await history.ContextChangedAsync(Acme);
        history.Skip.ShouldBe(50);

        await history.ContextChangedAsync(AcmeNetherlands);
        history.Skip.ShouldBe(0);

        asked.Select(query => query.Skip).ShouldBe([0, 50, 0, 50, 0]);
    }

    [Fact]
    public async Task SearchHistory_States_ShowOnlySummaryFieldsAndCorrectNavigation()
    {
        // Loading until the server answers.
        var answer = new TaskCompletionSource<Result<PaginatedList<SearchSummaryDto>>>();
        var (api, _) = Api(_ => answer.Task);
        using var history = new SearchHistory(api);
        var loading = history.LoadAsync(Acme);
        history.State.ShouldBe(SearchHistoryState.Loading);

        var partial = Summary(7, SearchStatus.Partial);
        answer.SetResult(Page(0, 1, partial));
        await loading;

        // A row is the summary's query, entered location, time, status and count, and its detail page.
        history.State.ShouldBe(SearchHistoryState.Loaded);
        var row = history.Rows.ShouldHaveSingleItem();
        row.ShouldBe(new SearchHistoryRow(
            partial.Id,
            "query 7",
            "location 7",
            partial.CreatedAt,
            SearchStatus.Partial,
            "Partial",
            7,
            $"searches/{partial.Id}"));
        typeof(SearchHistoryRow).GetProperties().Select(property => property.Name).ShouldBe(
            ["Id", "Query", "EnteredLocation", "CreatedAt", "Status", "StatusText", "ResultCount", "DetailPath"],
            ignoreOrder: true);

        // Empty is its own state, not an error.
        var (emptyApi, _) = Api(_ => Task.FromResult(Page(0, 0)));
        using var empty = new SearchHistory(emptyApi);
        await empty.LoadAsync(Acme);
        empty.State.ShouldBe(SearchHistoryState.Empty);

        // A refusal and a transport failure are errors, kept apart from empty, and retry asks again.
        var calls = 0;
        var (failingApi, failingAsked) = Api(_ => ++calls switch
        {
            1 => Task.FromResult(Result<PaginatedList<SearchSummaryDto>>.Failure("Forbidden.", HttpStatusCode.Forbidden)),
            2 => Task.FromException<Result<PaginatedList<SearchSummaryDto>>>(new HttpRequestException("The network is down.")),
            _ => Task.FromResult(Page(0, 1, partial))
        });
        using var failing = new SearchHistory(failingApi);

        await failing.LoadAsync(Acme);
        failing.State.ShouldBe(SearchHistoryState.Error);
        failing.FailureStatus.ShouldBe(HttpStatusCode.Forbidden);
        failing.Rows.ShouldBeEmpty();

        await failing.RetryAsync();
        failing.State.ShouldBe(SearchHistoryState.Error);
        failing.FailureStatus.ShouldBeNull();

        await failing.RetryAsync();
        failing.State.ShouldBe(SearchHistoryState.Loaded);
        failingAsked.Count.ShouldBe(3);

        // An answer a newer load overtook never replaces it.
        var slow = new TaskCompletionSource<Result<PaginatedList<SearchSummaryDto>>>();
        var order = 0;
        var (racingApi, _) = Api(_ => ++order == 1 ? slow.Task : Task.FromResult(Page(0, 1, partial)));
        using var racing = new SearchHistory(racingApi);
        var stale = racing.LoadAsync(Acme);
        await racing.RefreshAsync();
        slow.SetResult(Page(0, 1, Summary(99)));
        await stale;
        racing.Rows.ShouldHaveSingleItem().Id.ShouldBe(partial.Id);
    }
}
