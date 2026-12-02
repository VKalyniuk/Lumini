using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadListNavigationStateTests
{
    private static readonly Guid Acme = Guid.Parse("c3000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c3000000-0000-0000-0000-000000000002");

    private static readonly LeadListContext AtAcme = new(Acme, "ana@acme.example", true);

    private static LeadSummaryDto Summary(int n, string? reference = null) => new(
        Guid.Parse($"e2000000-0000-0000-0000-{n:D12}"),
        Acme,
        Guid.Parse($"b2000000-0000-0000-0000-{n:D12}"),
        "GooglePlaces",
        reference ?? $"place-{n}",
        $"https://www.google.com/maps/place/?q=place_id:{reference ?? $"place-{n}"}",
        LeadStatus.New,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n),
        new DateTimeOffset(2026, 11, 4, 9, 0, 0, TimeSpan.Zero).AddMinutes(n));

    private static Result<PaginatedList<LeadSummaryDto>> Page(int skip, int total, params LeadSummaryDto[] items) =>
        Result<PaginatedList<LeadSummaryDto>>.Success(PaginatedList<LeadSummaryDto>.Create([.. items], skip, 50, total));

    private static Task<Result<PaginatedList<LeadSummaryDto>>> Answer(int skip, int total, params LeadSummaryDto[] items) =>
        Task.FromResult(Page(skip, total, items));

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
                asked.Add(new GetLeadsQuery
                {
                    Skip = query.Skip,
                    Take = query.Take,
                    Status = query.Status,
                    SourcePlaceId = query.SourcePlaceId,
                    SortOrder = query.SortOrder
                });
                return answer(query);
            });
        return (api, asked);
    }

    /// <summary>A list, the navigation state over it, and every address it moved the browser to.</summary>
    private static (LeadListNavigationState List, List<(string Address, bool Replace)> Moves) Navigation(ILeadApi api)
    {
        var moves = new List<(string, bool)>();
        var list = new LeadListNavigationState(new LeadHistory(api), (address, replace) => moves.Add((address, replace)));
        return (list, moves);
    }

    private static IEnumerable<(int Skip, LeadStatus? Status, string? Reference, LeadSortOrder Order)> Shape(IEnumerable<GetLeadsQuery> asked) =>
        asked.Select(query => (query.Skip, query.Status, query.SourcePlaceId, query.SortOrder));

    [Fact]
    public async Task LeadListNavigation_ApplyClearOrPage_UsesCorrectHistoryAndIntent()
    {
        var (api, asked) = Api(query => Answer(query.Skip, 120, Summary(query.Skip + 1)));
        var (list, moves) = Navigation(api);
        await list.ContextAsync(AtAcme, "leads");

        // Editing the draft controls moves neither the address nor the list.
        list.History.Filters.Status = LeadStatus.Reviewing;
        list.History.Filters.Reference = " place-7 ";
        list.History.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        moves.ShouldBeEmpty();
        asked.Count.ShouldBe(1);

        // Apply pushes the canonical address of the applied intent, from the first page.
        await list.ApplyAsync();
        await list.NextAsync();
        await list.NextAsync();
        await list.PreviousAsync();
        await list.RefreshAsync();

        // A refused reference applies nothing and moves nothing.
        list.History.Filters.Reference = new string('x', LeadReferenceFilterState.ReferenceMaxLength + 1);
        await list.ApplyAsync();
        list.History.Filters.ReferenceError.ShouldNotBeNull();

        // The browser echoes the move it was asked for: that asks nothing again.
        await list.LocationChangedAsync(moves[^1].Address);

        await list.NextAsync();
        await list.ClearAsync();
        list.History.Filters.AppliedStatus.ShouldBeNull();
        list.Current.ShouldBe(LeadListLocation.Default);

        // Clearing on the bare list again asks again without another history entry.
        await list.ClearAsync();

        const string applied = "leads?status=reviewing&reference=place-7&sort=updatedNewest";
        moves.ShouldBe([
            (applied, false),
            (applied + "&skip=50", false),
            (applied + "&skip=100", false),
            (applied + "&skip=50", false),
            (applied, false),
            (applied + "&skip=50", false),
            ("leads", false)]);
        Shape(asked).ShouldBe([
            (0, null, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (50, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (100, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (50, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (0, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (50, LeadStatus.Reviewing, "place-7", LeadSortOrder.UpdatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest)]);
        asked.ShouldAllBe(query => query.Take == LeadHistory.PageSize);
    }

    [Fact]
    public async Task LeadListNavigation_BackReloadOrLateReply_LoadsOnlyCurrentIntent()
    {
        var late = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var (api, asked) = Api(query => query.Status == LeadStatus.New
            ? late.Task
            : Answer(query.Skip, 120, Summary(query.Skip + 1, $"place-{query.Status}")));
        var (list, moves) = Navigation(api);

        // A reload opens the page on an applied address: one request for exactly that intent.
        await list.ContextAsync(AtAcme, "leads?status=qualified&skip=50");
        list.History.Skip.ShouldBe(50);
        list.History.Filters.Status.ShouldBe(LeadStatus.Qualified);

        // Back to an earlier list address loads that intent; its reply is overtaken by Forward.
        var overtaken = list.LocationChangedAsync("leads?status=new");
        list.History.Filters.Status.ShouldBe(LeadStatus.New);
        await list.LocationChangedAsync("leads?status=reviewing&sort=createdOldest");
        late.SetResult(Page(0, 1, Summary(99, "place-late")));
        await overtaken;

        list.History.Rows.Select(row => row.Reference).ShouldBe([$"place-{LeadStatus.Reviewing}"]);
        list.Current.ShouldBe(new LeadListLocation(LeadStatus.Reviewing, null, LeadSortOrder.CreatedOldest, 0));

        // Leaving for a lead's detail page asks nothing; Back from it is the list address again.
        await list.LocationChangedAsync("leads/e2000000-0000-0000-0000-000000000001");
        await list.LocationChangedAsync("leads?status=reviewing&sort=createdOldest");
        asked.Count.ShouldBe(3);

        // A reload of the page is a fresh state over the same address: one request again.
        var (reloaded, reloadMoves) = Navigation(api);
        await reloaded.ContextAsync(AtAcme, "leads?status=reviewing&sort=createdOldest");

        moves.ShouldBeEmpty();
        reloadMoves.ShouldBeEmpty();
        Shape(asked).ShouldBe([
            (50, LeadStatus.Qualified, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.New, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.Reviewing, null, LeadSortOrder.CreatedOldest),
            (0, LeadStatus.Reviewing, null, LeadSortOrder.CreatedOldest)]);
    }

    [Fact]
    public async Task LeadListNavigation_ContextChange_ClearsMemoryAndReplacesCurrentUrl()
    {
        TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>? pending = null;
        var (api, asked) = Api(query => pending?.Task ?? Answer(query.Skip, 120, Summary(query.Skip + 1)));
        var (list, moves) = Navigation(api);
        await list.ContextAsync(AtAcme, "leads?status=new&reference=place-1&skip=50");

        // The same context again - a refreshed session where nothing moved - asks nothing.
        await list.ContextAsync(AtAcme, "leads?status=new&reference=place-1&skip=50");
        asked.Count.ShouldBe(1);

        // Another organization: the intent is dropped and the address replaced before asking.
        list.History.Filters.Status = LeadStatus.Qualified;
        await list.ContextAsync(AtAcme with { OrganizationId = AcmeNetherlands }, "leads?status=new&reference=place-1&skip=50");
        list.History.Filters.Status.ShouldBeNull();
        list.History.Filters.AppliedStatus.ShouldBeNull();
        list.History.Filters.AppliedReference.ShouldBeNull();
        list.History.Skip.ShouldBe(0);
        list.Current.ShouldBe(LeadListLocation.Default);

        // A reply still pending for the old context is dropped when the session changes.
        await list.LocationChangedAsync("leads?status=qualified");
        var late = pending = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var stale = list.NextAsync();
        pending = null;
        await list.ContextAsync(AtAcme with { OrganizationId = AcmeNetherlands, Session = "bo@acme.example" }, "leads?status=qualified&skip=50");
        late.SetResult(Page(50, 120, Summary(99, "place-late")));
        await stale;
        list.History.Rows.Select(row => row.Reference).ShouldBe(["place-1"]);
        list.Current.ShouldBe(LeadListLocation.Default);

        // Losing Read is a change of context too.
        await list.LocationChangedAsync("leads?status=qualified");
        await list.ContextAsync(AtAcme with { OrganizationId = AcmeNetherlands, Session = "bo@acme.example", LeadRead = false }, "leads?status=qualified");

        moves.ShouldBe([
            ("leads", true),
            ("leads?status=qualified&skip=50", false),
            ("leads", true),
            ("leads", true)]);
        Shape(asked).ShouldBe([
            (50, LeadStatus.New, "place-1", LeadSortOrder.CreatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.Qualified, null, LeadSortOrder.CreatedNewest),
            (50, LeadStatus.Qualified, null, LeadSortOrder.CreatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.Qualified, null, LeadSortOrder.CreatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest)]);
    }

    [Fact]
    public async Task LeadListNavigation_InitialAuthHydration_PreservesValidIncomingUrl()
    {
        var (api, asked) = Api(query => Answer(query.Skip, 120, Summary(query.Skip + 1)));
        var (list, moves) = Navigation(api);

        // While the session is still unknown, a location change asks nothing.
        await list.LocationChangedAsync("leads?status=new");
        asked.ShouldBeEmpty();

        // Unknown to ready establishes the context and adopts the address as it is: no reset.
        await list.ContextAsync(AtAcme, "leads?reference=place-1&sort=updatedNewest&skip=50");
        moves.ShouldBeEmpty();
        list.History.Filters.Reference.ShouldBe("place-1");
        list.History.Filters.Sort.Order.ShouldBe(LeadSortOrder.UpdatedNewest);
        list.Current.ShouldBe(new LeadListLocation(null, "place-1", LeadSortOrder.UpdatedNewest, 50));

        // A malformed address at hydration is replaced as a whole, never partly applied.
        var (malformed, malformedMoves) = Navigation(api);
        await malformed.ContextAsync(AtAcme, "leads?status=new&skip=25&returnUrl=%2Fsearches");
        malformedMoves.ShouldBe([("leads", true)]);
        malformed.History.Filters.AppliedStatus.ShouldBeNull();

        // A valid address with an unknown key keeps its intent under the canonical address.
        var (unknown, unknownMoves) = Navigation(api);
        await unknown.ContextAsync(AtAcme, "leads?organization=c3000000-0000-0000-0000-000000000002&status=new");
        unknownMoves.ShouldBe([("leads?status=new", true)]);

        // Its echo asks nothing more.
        await unknown.LocationChangedAsync("leads?status=new");

        Shape(asked).ShouldBe([
            (50, null, "place-1", LeadSortOrder.UpdatedNewest),
            (0, null, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.New, null, LeadSortOrder.CreatedNewest)]);
    }

    [Fact]
    public async Task LeadListNavigation_EmptyNonzeroPage_RecoversOnceWithoutLoop()
    {
        // A page past the end comes back empty: only Skip is replaced by zero, and the filters stay.
        var (api, asked) = Api(query => query.Skip > 0 ? Answer(query.Skip, 3) : Answer(0, 3, Summary(1), Summary(2), Summary(3)));
        var (list, moves) = Navigation(api);
        await list.ContextAsync(AtAcme, "leads?status=new&sort=createdOldest&skip=100");

        moves.ShouldBe([("leads?status=new&sort=createdOldest", true)]);
        list.History.Skip.ShouldBe(0);
        list.History.Rows.Count.ShouldBe(3);
        Shape(asked).ShouldBe([
            (100, LeadStatus.New, null, LeadSortOrder.CreatedOldest),
            (0, LeadStatus.New, null, LeadSortOrder.CreatedOldest)]);

        // The recovered first page empty too: the ordinary no-match state, no further request.
        var (emptyApi, emptyAsked) = Api(query => Answer(query.Skip, 0));
        var (empty, emptyMoves) = Navigation(emptyApi);
        await empty.ContextAsync(AtAcme, "leads?status=new&skip=50");
        empty.History.State.ShouldBe(LeadHistoryState.NoMatch);
        emptyMoves.ShouldBe([("leads?status=new", true)]);
        emptyAsked.Count.ShouldBe(2);

        // A zero-row first page is never recovered.
        var (firstApi, firstAsked) = Api(query => Answer(query.Skip, 0));
        var (first, firstMoves) = Navigation(firstApi);
        await first.ContextAsync(AtAcme, "leads");
        first.History.State.ShouldBe(LeadHistoryState.Empty);
        firstMoves.ShouldBeEmpty();
        firstAsked.Count.ShouldBe(1);

        // A failed read past the first page is an error, not a recovery.
        var (failingApi, failingAsked) = Api(_ => Task.FromResult(
            Result<PaginatedList<LeadSummaryDto>>.Failure("Down.", HttpStatusCode.ServiceUnavailable)));
        var (failing, failingMoves) = Navigation(failingApi);
        await failing.ContextAsync(AtAcme, "leads?skip=50");
        failing.History.State.ShouldBe(LeadHistoryState.Error);
        failingMoves.ShouldBeEmpty();
        failingAsked.Count.ShouldBe(1);
    }
}
