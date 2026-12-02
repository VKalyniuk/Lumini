using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadSortStateTests
{
    private static readonly Guid Acme = Guid.Parse("c3000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c3000000-0000-0000-0000-000000000002");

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

    private static LeadSummaryDto[] Many(int from, int count) =>
        Enumerable.Range(from, count).Select(n => Summary(n)).ToArray();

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

    private static IEnumerable<(int Skip, LeadStatus? Status, LeadSortOrder Order)> Shape(IEnumerable<GetLeadsQuery> asked) =>
        asked.Select(query => (query.Skip, query.Status, query.SortOrder));

    [Fact]
    public async Task LeadSort_EditApplyClear_ResetsPagingAndRestoresDefault()
    {
        var (api, asked) = Api(query => Task.FromResult(Page(query.Skip, 120, Many(query.Skip + 1, 50))));
        using var history = new LeadHistory(api);

        // The first load names the default order, which is the server's existing one.
        await history.LoadAsync(Acme);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);
        await history.NextAsync();

        // Choosing an order asks nothing and keeps the page where it is.
        history.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        asked.Count.ShouldBe(2);
        history.Skip.ShouldBe(50);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);

        // Apply filters sends it with the status, from the first page; an order alone narrows
        // nothing, so an empty answer would still be the organization's empty state.
        history.Filters.Status = LeadStatus.Reviewing;
        await history.ApplyFiltersAsync();
        history.Skip.ShouldBe(0);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.UpdatedNewest);
        history.Filters.Status = null;
        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        await history.ApplyFiltersAsync();
        history.Filters.IsApplied.ShouldBeFalse();

        // A refused reference applies no order either: the applied intent moves as one.
        await history.NextAsync();
        history.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        history.Filters.Reference = new string('x', LeadReferenceFilterState.ReferenceMaxLength + 1);
        await history.ApplyFiltersAsync();
        history.Skip.ShouldBe(50);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedOldest);
        history.Filters.Reference = string.Empty;

        // An order the server does not know is never sent; the default goes instead.
        history.Filters.Sort.Order = (LeadSortOrder)99;
        await history.ApplyFiltersAsync();
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);
        history.Filters.Sort.Order.ShouldBe(LeadSortOrder.CreatedNewest);

        // Clear puts both the chosen and the applied order back to the default, from the first page.
        history.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        await history.ApplyFiltersAsync();
        await history.NextAsync();
        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        await history.ClearFiltersAsync();
        history.Skip.ShouldBe(0);
        history.Filters.Sort.Order.ShouldBe(LeadSortOrder.CreatedNewest);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);

        Shape(asked).ShouldBe([
            (0, null, LeadSortOrder.CreatedNewest),
            (50, null, LeadSortOrder.CreatedNewest),
            (0, LeadStatus.Reviewing, LeadSortOrder.UpdatedNewest),
            (0, null, LeadSortOrder.CreatedOldest),
            (50, null, LeadSortOrder.CreatedOldest),
            (0, null, LeadSortOrder.CreatedNewest),
            (0, null, LeadSortOrder.UpdatedNewest),
            (50, null, LeadSortOrder.UpdatedNewest),
            (0, null, LeadSortOrder.CreatedNewest)]);

        // The select offers the three orders, each in words, newest saved first.
        LeadSortState.Options.ShouldBe([LeadSortOrder.CreatedNewest, LeadSortOrder.CreatedOldest, LeadSortOrder.UpdatedNewest]);
        LeadSortState.Options.Select(LeadMessages.SortOrder).ShouldBe(["Newest saved", "Oldest saved", "Recently updated"]);
    }

    [Fact]
    public async Task LeadSort_PagingOrRetry_RetainsAppliedSort()
    {
        var calls = 0;
        var (api, asked) = Api(query => ++calls switch
        {
            5 => Task.FromResult(Result<PaginatedList<LeadSummaryDto>>.Failure("Boom.", HttpStatusCode.InternalServerError)),
            _ => Task.FromResult(Page(query.Skip, 120, Many(query.Skip + 1, query.Skip >= 100 ? 20 : 50)))
        });
        using var history = new LeadHistory(api);
        await history.LoadAsync(Acme);

        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        await history.ApplyFiltersAsync();

        // Paging keeps the applied order, even when the chosen one moved on.
        history.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        await history.NextAsync();
        await history.PreviousAsync();

        // A failed page keeps the inputs; the explicit retry asks the same page in the applied order.
        await history.NextAsync();
        history.State.ShouldBe(LeadHistoryState.Error);
        history.Problem.ShouldNotBeNull().Recovery.ShouldBe(LeadRecovery.Retry);
        history.Filters.Sort.Order.ShouldBe(LeadSortOrder.UpdatedNewest);
        await history.RetryAsync();
        history.State.ShouldBe(LeadHistoryState.Loaded);

        // A refresh keeps it too, from the first page.
        await history.RefreshAsync();
        history.Skip.ShouldBe(0);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedOldest);

        Shape(asked).ShouldBe([
            (0, null, LeadSortOrder.CreatedNewest),
            (0, null, LeadSortOrder.CreatedOldest),
            (50, null, LeadSortOrder.CreatedOldest),
            (0, null, LeadSortOrder.CreatedOldest),
            (50, null, LeadSortOrder.CreatedOldest),
            (50, null, LeadSortOrder.CreatedOldest),
            (0, null, LeadSortOrder.CreatedOldest)]);

        // The rows stay in the server's order: the page never reorders them.
        history.Rows.Select(row => row.Id).ShouldBe(Many(1, 50).Select(lead => lead.Id));
    }

    [Fact]
    public async Task LeadSort_ContextChangeOrLateReply_RejectsOldOrder()
    {
        var late = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var (api, asked) = Api(query => query.SortOrder == LeadSortOrder.CreatedOldest
            ? late.Task
            : Task.FromResult(Page(0, 1, Summary(9, $"place-{query.SortOrder}"))));
        using var history = new LeadHistory(api);
        await history.LoadAsync(Acme);

        // An order overtaken by a newer one: its late reply never replaces the newer rows.
        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        var overtaken = history.ApplyFiltersAsync();
        history.Filters.Sort.Order = LeadSortOrder.UpdatedNewest;
        await history.ApplyFiltersAsync();
        late.SetResult(Page(0, 1, Summary(1, "place-old")));
        await overtaken;
        history.Rows.Select(row => row.Reference).ShouldBe([$"place-{LeadSortOrder.UpdatedNewest}"]);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.UpdatedNewest);

        // A change of organization drops the chosen and applied order and asks in the default one.
        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        await history.ContextChangedAsync(AcmeNetherlands);
        history.Filters.Sort.Order.ShouldBe(LeadSortOrder.CreatedNewest);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);
        history.Skip.ShouldBe(0);

        // A reply in the old organization's order, still pending when it changed, is dropped too.
        var lateAgain = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        late = lateAgain;
        history.Filters.Sort.Order = LeadSortOrder.CreatedOldest;
        var stale = history.ApplyFiltersAsync();
        await history.ContextChangedAsync(Acme);
        lateAgain.SetResult(Page(0, 1, Summary(2, "place-old")));
        await stale;
        history.Rows.Select(row => row.Reference).ShouldBe([$"place-{LeadSortOrder.CreatedNewest}"]);
        history.Filters.Sort.AppliedOrder.ShouldBe(LeadSortOrder.CreatedNewest);

        Shape(asked).ShouldBe([
            (0, null, LeadSortOrder.CreatedNewest),
            (0, null, LeadSortOrder.CreatedOldest),
            (0, null, LeadSortOrder.UpdatedNewest),
            (0, null, LeadSortOrder.CreatedNewest),
            (0, null, LeadSortOrder.CreatedOldest),
            (0, null, LeadSortOrder.CreatedNewest)]);
    }
}
