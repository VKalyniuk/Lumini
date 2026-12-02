using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadReferenceFilterStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");

    private static LeadSummaryDto Summary(int n, string? reference = null) => new(
        Guid.Parse($"e1000000-0000-0000-0000-{n:D12}"),
        Acme,
        Guid.Parse($"b1000000-0000-0000-0000-{n:D12}"),
        "GooglePlaces",
        reference ?? $"place-{n}",
        $"https://www.google.com/maps/place/?q=place_id:{reference ?? $"place-{n}"}",
        LeadStatus.New,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n),
        new DateTimeOffset(2026, 11, 4, 9, 0, 0, TimeSpan.Zero).AddMinutes(-n));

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
                    SourcePlaceId = query.SourcePlaceId
                });
                return answer(query);
            });
        return (api, asked);
    }

    private static IEnumerable<(int Skip, LeadStatus? Status, string? Reference)> Shape(IEnumerable<GetLeadsQuery> asked) =>
        asked.Select(query => (query.Skip, query.Status, query.SourcePlaceId));

    [Fact]
    public async Task LeadReference_EditApplyClear_ResetsPagingOnlyOnApplication()
    {
        var (api, asked) = Api(query => Task.FromResult(Page(query.Skip, 120, Many(query.Skip + 1, 50))));
        using var history = new LeadHistory(api);
        await history.LoadAsync(Acme);
        await history.NextAsync();

        // Editing asks nothing and keeps the page where it is.
        history.Filters.Status = LeadStatus.NotInterested;
        history.Filters.Reference = "  ChIJ-Ab_c%\\  ";
        asked.Count.ShouldBe(2);
        history.Skip.ShouldBe(50);
        history.Filters.IsApplied.ShouldBeFalse();

        // Apply sends the trimmed reference as typed, letter case kept, from the first page.
        await history.ApplyFiltersAsync();
        history.Skip.ShouldBe(0);
        history.Filters.AppliedReference.ShouldBe("ChIJ-Ab_c%\\");
        history.Filters.AppliedStatus.ShouldBe(LeadStatus.NotInterested);
        history.Filters.Reference.ShouldBe("  ChIJ-Ab_c%\\  ");

        // A reference over the server's bound is refused: nothing is asked, the page stays, the
        // applied intent stays, and the page says why.
        await history.NextAsync();
        history.Filters.Reference = " " + new string('x', LeadReferenceFilterState.ReferenceMaxLength + 1) + " ";
        await history.ApplyFiltersAsync();
        history.Skip.ShouldBe(50);
        history.Filters.ReferenceError.ShouldBe(LeadMessages.ReferenceFilterTooLong);
        history.Filters.AppliedReference.ShouldBe("ChIJ-Ab_c%\\");

        // Exactly the bound is accepted once surrounding whitespace is trimmed.
        history.Filters.Reference = "  " + new string('x', LeadReferenceFilterState.ReferenceMaxLength) + "  ";
        await history.ApplyFiltersAsync();
        history.Filters.ReferenceError.ShouldBeNull();
        history.Skip.ShouldBe(0);

        // Blank is no reference.
        history.Filters.Reference = "   ";
        await history.ApplyFiltersAsync();
        history.Filters.AppliedReference.ShouldBeNull();

        // Clear drops both the edited and the applied filters and starts over.
        history.Filters.Reference = "place-7";
        await history.ApplyFiltersAsync();
        await history.NextAsync();
        await history.ClearFiltersAsync();
        history.Skip.ShouldBe(0);
        history.Filters.Status.ShouldBeNull();
        history.Filters.Reference.ShouldBe(string.Empty);
        history.Filters.IsApplied.ShouldBeFalse();

        Shape(asked).ShouldBe([
            (0, null, null),
            (50, null, null),
            (0, LeadStatus.NotInterested, "ChIJ-Ab_c%\\"),
            (50, LeadStatus.NotInterested, "ChIJ-Ab_c%\\"),
            (0, LeadStatus.NotInterested, new string('x', LeadReferenceFilterState.ReferenceMaxLength)),
            (0, LeadStatus.NotInterested, null),
            (0, LeadStatus.NotInterested, "place-7"),
            (50, LeadStatus.NotInterested, "place-7"),
            (0, null, null)]);
        asked.ShouldAllBe(query => query.Take == LeadHistory.PageSize);
    }

    [Fact]
    public async Task LeadReference_PageOrEmptyResult_PreservesFiltersAndOffersClear()
    {
        // The organization starts with no lead; the rest of the test answers as if it now has 70.
        var calls = 0;
        var (api, asked) = Api(query => Task.FromResult(
            ++calls == 1 || query.SourcePlaceId == "none" ? Page(0, 0)
            : Page(query.Skip, 70, Many(query.Skip + 1, query.Skip == 0 ? 50 : 20))));
        using var history = new LeadHistory(api);

        // No lead at all, with nothing applied, keeps LG-009's empty state.
        await history.LoadAsync(Acme);
        history.State.ShouldBe(LeadHistoryState.Empty);

        // Paging keeps the applied filters, even when the edited ones moved on.
        history.Filters.Status = LeadStatus.Qualified;
        history.Filters.Reference = "place-1";
        await history.ApplyFiltersAsync();
        history.Filters.Reference = "something else";
        await history.NextAsync();
        await history.PreviousAsync();
        history.State.ShouldBe(LeadHistoryState.Loaded);

        // A refresh keeps them too, from the first page.
        await history.NextAsync();
        await history.RefreshAsync();
        history.Skip.ShouldBe(0);

        // No match under applied filters is told apart from an empty organization, and the
        // filters stay so the page can offer Clear filters.
        history.Filters.Reference = "none";
        await history.ApplyFiltersAsync();
        history.State.ShouldBe(LeadHistoryState.NoMatch);
        history.Filters.AppliedReference.ShouldBe("none");
        history.Filters.AppliedStatus.ShouldBe(LeadStatus.Qualified);
        history.Filters.IsApplied.ShouldBeTrue();
        LeadMessages.ListNoMatch.ShouldNotBe(LeadMessages.ListEmpty);

        await history.ClearFiltersAsync();
        history.State.ShouldBe(LeadHistoryState.Loaded);

        Shape(asked).ShouldBe([
            (0, null, null),
            (0, LeadStatus.Qualified, "place-1"),
            (50, LeadStatus.Qualified, "place-1"),
            (0, LeadStatus.Qualified, "place-1"),
            (50, LeadStatus.Qualified, "place-1"),
            (0, LeadStatus.Qualified, "place-1"),
            (0, LeadStatus.Qualified, "none"),
            (0, null, null)]);
    }

    [Fact]
    public async Task LeadReference_ContextChangeOrLateReply_DiscardsOldIntent()
    {
        var late = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        var (api, asked) = Api(query => query.SourcePlaceId == "place-old"
            ? late.Task
            : Task.FromResult(Page(0, 1, Summary(9, query.SourcePlaceId ?? "place-9"))));
        using var history = new LeadHistory(api);
        await history.LoadAsync(Acme);

        // An applied intent overtaken by a newer one: its late reply never replaces the newer rows.
        history.Filters.Reference = "place-old";
        var overtaken = history.ApplyFiltersAsync();
        history.Filters.Reference = "place-new";
        await history.ApplyFiltersAsync();
        late.SetResult(Page(0, 1, Summary(1, "place-old")));
        await overtaken;
        history.Rows.Select(row => row.Reference).ShouldBe(["place-new"]);
        history.Filters.AppliedReference.ShouldBe("place-new");

        // A change of organization drops the edited and applied filters and asks unfiltered.
        history.Filters.Status = LeadStatus.Qualified;
        history.Filters.Reference = "place-draft";
        await history.ContextChangedAsync(AcmeNetherlands);
        history.Filters.IsApplied.ShouldBeFalse();
        history.Filters.Status.ShouldBeNull();
        history.Filters.Reference.ShouldBe(string.Empty);
        history.Skip.ShouldBe(0);

        // A reply for the old organization's intent, still pending when it changed, is dropped too.
        var lateAgain = new TaskCompletionSource<Result<PaginatedList<LeadSummaryDto>>>();
        late = lateAgain;
        history.Filters.Reference = "place-old";
        var stale = history.ApplyFiltersAsync();
        await history.ContextChangedAsync(Acme);
        lateAgain.SetResult(Page(0, 1, Summary(2, "place-old")));
        await stale;
        history.Rows.Select(row => row.Reference).ShouldBe(["place-9"]);
        history.Filters.IsApplied.ShouldBeFalse();

        Shape(asked).ShouldBe([
            (0, null, null),
            (0, null, "place-old"),
            (0, null, "place-new"),
            (0, null, null),
            (0, null, "place-old"),
            (0, null, null)]);
    }

    [Fact]
    public async Task LeadReference_FailedRead_PreservesInputForExplicitRetry()
    {
        var calls = 0;
        var (api, asked) = Api(query => ++calls switch
        {
            1 => Task.FromResult(Page(0, 1, Summary(1))),
            2 => Task.FromResult(Result<PaginatedList<LeadSummaryDto>>.Failure("Boom.", HttpStatusCode.InternalServerError)),
            3 => Task.FromException<Result<PaginatedList<LeadSummaryDto>>>(new HttpRequestException("The network is down.")),
            _ => Task.FromResult(Page(0, 1, Summary(5, query.SourcePlaceId)))
        });
        using var history = new LeadHistory(api);
        await history.LoadAsync(Acme);
        history.Rows.ShouldNotBeEmpty();

        // A failed read for the new intent hides the old rows and keeps every input.
        history.Filters.Status = LeadStatus.New;
        history.Filters.Reference = " place-5 ";
        await history.ApplyFiltersAsync();
        history.State.ShouldBe(LeadHistoryState.Error);
        history.Rows.ShouldBeEmpty();
        history.Problem.ShouldNotBeNull().Recovery.ShouldBe(LeadRecovery.Retry);
        history.Filters.Reference.ShouldBe(" place-5 ");
        history.Filters.Status.ShouldBe(LeadStatus.New);
        history.Filters.AppliedReference.ShouldBe("place-5");

        // Nothing is asked again on its own; each retry is one explicit request for the same intent.
        asked.Count.ShouldBe(2);
        await history.RetryAsync();
        history.State.ShouldBe(LeadHistoryState.Error);
        history.Filters.AppliedReference.ShouldBe("place-5");
        await history.RetryAsync();
        history.State.ShouldBe(LeadHistoryState.Loaded);
        history.Rows.Select(row => row.Reference).ShouldBe(["place-5"]);

        Shape(asked).ShouldBe([
            (0, null, null),
            (0, LeadStatus.New, "place-5"),
            (0, LeadStatus.New, "place-5"),
            (0, LeadStatus.New, "place-5")]);

        // Only the saved list is ever read: no lead detail, no provider content.
        api.ReceivedCalls().Select(call => call.GetMethodInfo().Name).ShouldAllBe(name => name == nameof(ILeadApi.GetListAsync));
    }
}
