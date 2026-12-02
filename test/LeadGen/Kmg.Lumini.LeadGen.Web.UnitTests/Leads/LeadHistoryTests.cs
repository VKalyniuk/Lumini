using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadHistoryTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");

    private static LeadSummaryDto Summary(int n, LeadStatus status = LeadStatus.New) => new(
        Guid.Parse($"e1000000-0000-0000-0000-{n:D12}"),
        Acme,
        Guid.Parse($"b1000000-0000-0000-0000-{n:D12}"),
        "GooglePlaces",
        $"place-{n}",
        $"https://www.google.com/maps/place/?q=place_id:place-{n}",
        status,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n),
        new DateTimeOffset(2026, 11, 4, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n));

    private static Result<PaginatedList<LeadSummaryDto>> Page(int skip, int total, params LeadSummaryDto[] items) =>
        Result<PaginatedList<LeadSummaryDto>>.Success(PaginatedList<LeadSummaryDto>.Create([.. items], skip, 50, total));

    /// <summary>Records every list query and answers it with what the test scripted.</summary>
    private static (ILeadApi Api, List<GetLeadsQuery> Asked) Api(
        Func<GetLeadsQuery, Task<Result<PaginatedList<LeadSummaryDto>>>> answer)
    {
        var asked = new List<GetLeadsQuery>();
        var api = Substitute.For<ILeadApi>();
        api.GetListAsync(Arg.Any<GetLeadsQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var query = call.Arg<GetLeadsQuery>();
                asked.Add(new GetLeadsQuery { Skip = query.Skip, Take = query.Take, Status = query.Status });
                return answer(query);
            });
        return (api, asked);
    }

    /// <summary>Chooses <paramref name="status"/> and applies it, as the page's form does.</summary>
    private static Task FilterAsync(LeadHistory history, LeadStatus? status)
    {
        history.Filters.Status = status;
        return history.ApplyFiltersAsync();
    }

    [Fact]
    public async Task LeadHistory_ActiveStatusFilter_PreservesServerPagingOrderAndCount()
    {
        // The server answers in an order this class must not change; 70 Qualified leads in all.
        var first = Enumerable.Range(1, 50).Select(n => Summary(n, LeadStatus.Qualified)).Reverse().ToArray();
        var second = Enumerable.Range(51, 20).Select(n => Summary(n, LeadStatus.Qualified)).ToArray();
        var (api, asked) = Api(query => Task.FromResult(query.Skip == 0 ? Page(0, 70, first) : Page(50, 70, second)));
        using var history = new LeadHistory(api);

        await history.LoadAsync(Acme);
        await history.NextAsync();
        history.Skip.ShouldBe(50);

        // Choosing a status starts over at the first page, and pages within it.
        await FilterAsync(history, LeadStatus.Qualified);
        history.Filters.AppliedStatus.ShouldBe(LeadStatus.Qualified);
        history.Skip.ShouldBe(0);
        history.State.ShouldBe(LeadHistoryState.Loaded);
        history.TotalCount.ShouldBe(70);
        history.Rows.Select(row => row.Id).ShouldBe(first.Select(lead => lead.Id));
        history.HasNext.ShouldBeTrue();

        await history.NextAsync();
        history.Rows.Select(row => row.Id).ShouldBe(second.Select(lead => lead.Id));
        history.HasNext.ShouldBeFalse();

        // Past the server's total nothing is asked.
        await history.NextAsync();

        // The same organization changes nothing; another starts over without the status (spec LG-031, R5).
        await history.ContextChangedAsync(Acme);
        history.Skip.ShouldBe(50);
        await history.ContextChangedAsync(AcmeNetherlands);
        history.Skip.ShouldBe(0);
        history.Filters.AppliedStatus.ShouldBeNull();

        // The status chosen again, then every status again, each from the first page.
        await FilterAsync(history, LeadStatus.Qualified);
        await history.NextAsync();
        await FilterAsync(history, null);
        history.Skip.ShouldBe(0);

        // Every request is the server's list unchanged: Take=50, no organization, paged by Skip.
        asked.Select(query => (query.Skip, query.Take, query.Status)).ShouldBe([
            (0, 50, null),
            (50, 50, null),
            (0, 50, LeadStatus.Qualified),
            (50, 50, LeadStatus.Qualified),
            (0, 50, null),
            (0, 50, LeadStatus.Qualified),
            (50, 50, LeadStatus.Qualified),
            (0, 50, null)]);
        typeof(GetLeadsQuery).GetProperties().Select(property => property.Name).ShouldBe(["Skip", "Take", "Status", "SourcePlaceId", "SortOrder"], ignoreOrder: true);

        // A row is the reference, its source, the status in words and the times, and its detail page.
        var row = history.Rows.First();
        var lead = first[0];
        row.ShouldBe(new LeadHistoryRow(
            lead.Id, "GooglePlaces", "place-50", LeadStatus.Qualified, "Qualified", lead.CreatedAt, lead.UpdatedAt, $"leads/{lead.Id}"));
    }

    [Fact]
    public async Task LeadHistory_LoadErrorEmptyAndNoMatch_AreDistinct()
    {
        // Loading until the server answers.
        var answer = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var (slowApi, _) = Api(_ => answer.Task);
        using var slow = new LeadHistory(slowApi);
        var loading = slow.LoadAsync(Acme);
        slow.State.ShouldBe(LeadHistoryState.Loading);
        answer.SetResult(Page(0, 1, Summary(1)));
        await loading;
        slow.State.ShouldBe(LeadHistoryState.Loaded);

        // No lead at all, without a status chosen, is empty; with one chosen it is no match.
        var (emptyApi, _) = Api(_ => Task.FromResult(Page(0, 0)));
        using var empty = new LeadHistory(emptyApi);
        await empty.LoadAsync(Acme);
        empty.State.ShouldBe(LeadHistoryState.Empty);
        empty.Problem.ShouldBeNull();

        await FilterAsync(empty, LeadStatus.NotInterested);
        empty.State.ShouldBe(LeadHistoryState.NoMatch);

        await FilterAsync(empty, null);
        empty.State.ShouldBe(LeadHistoryState.Empty);

        // A fault and a transport failure are errors with a retry, apart from empty; the retry
        // asks for the same page again.
        var calls = 0;
        var (failingApi, failingAsked) = Api(_ => ++calls switch
        {
            1 => Task.FromResult(Result<PaginatedList<LeadSummaryDto>>.Failure("Boom.", HttpStatusCode.InternalServerError)),
            2 => Task.FromException<Result<PaginatedList<LeadSummaryDto>>>(new HttpRequestException("The network is down.")),
            _ => Task.FromResult(Page(0, 0))
        });
        using var failing = new LeadHistory(failingApi);

        await failing.LoadAsync(Acme);
        failing.State.ShouldBe(LeadHistoryState.Error);
        failing.Rows.ShouldBeEmpty();
        failing.Problem.ShouldBe(new LeadProblem(LeadMessages.ListLoadFailed, LeadRecovery.Retry));

        await failing.RetryAsync();
        failing.State.ShouldBe(LeadHistoryState.Error);
        failing.Problem.ShouldNotBeNull().Recovery.ShouldBe(LeadRecovery.Retry);

        await failing.RetryAsync();
        failing.State.ShouldBe(LeadHistoryState.Empty);
        failing.Problem.ShouldBeNull();
        failingAsked.Count.ShouldBe(3);

        // The three are told apart in words too.
        new[] { LeadMessages.ListEmpty, LeadMessages.ListNoMatch, LeadMessages.ListLoadFailed }.Distinct().Count().ShouldBe(3);
    }
}
