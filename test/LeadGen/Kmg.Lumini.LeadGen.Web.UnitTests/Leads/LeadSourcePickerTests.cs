using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Leads;

public class LeadSourcePickerTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid SearchId = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherSearchId = Guid.Parse("d1000000-0000-0000-0000-000000000002");
    private static readonly Guid LeadId = Guid.Parse("e1000000-0000-0000-0000-000000000001");

    private static readonly ProductGrants Everything = new(SearchRead: true, SearchWrite: true, LeadRead: true, LeadWrite: true);
    private static readonly ProductGrants SearchReadLeadWrite = new(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: true);
    private static readonly ProductGrants LeadOnly = new(SearchRead: false, SearchWrite: false, LeadRead: true, LeadWrite: true);

    private static SearchDto Stored(Guid id, Guid organizationId, params int[] ranks) => new(
        id, organizationId, "bakery", "Lviv, Ukraine", SearchStatus.Completed, ranks.Length,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), IncompleteReason.None, 1,
        new DateTimeOffset(2026, 11, 3, 9, 0, 5, TimeSpan.Zero),
        [.. ranks.Select(rank => new SearchResultRefDto(rank, $"stored-place-{rank}", $"https://www.google.com/maps/place/?q=place_id:stored-place-{rank}"))]);

    private static SearchSummaryDto Summary(Guid id) =>
        new(id, Acme, "bakery", "Lviv, Ukraine", SearchStatus.Completed, 2, new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero));

    private static Result<PaginatedList<SearchSummaryDto>> SearchPage(params SearchSummaryDto[] items) =>
        Result<PaginatedList<SearchSummaryDto>>.Success(PaginatedList<SearchSummaryDto>.Create([.. items], 0, 50, items.Length));

    private static ISearchApi Searches(params SearchDto[] stored)
    {
        var api = Substitute.For<ISearchApi>();
        api.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(stored.FirstOrDefault(search => search.Id == call.Arg<Guid>()) is { } found
                ? Result<SearchDto?>.Success(found)
                : Result<SearchDto?>.Failure("Not available.", HttpStatusCode.Forbidden)));
        api.GetListAsync(Arg.Any<GetSearchesQuery>(), Arg.Any<CancellationToken>())
            .Returns(SearchPage([.. stored.Select(search => Summary(search.Id))]));
        return api;
    }

    private static (ILeadApi Api, List<SaveLeadCommand> Sent) Leads(Func<Task<Result<SaveLeadResultDto>>> answer)
    {
        var sent = new List<SaveLeadCommand>();
        var api = Substitute.For<ILeadApi>();
        api.SaveAsync(Arg.Any<SaveLeadCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent.Add(call.Arg<SaveLeadCommand>());
                return answer();
            });
        return (api, sent);
    }

    private static LeadState ReadyIn(Guid organizationId)
    {
        var state = new LeadState();
        state.Observe(AuthStatus.Ready, organizationId);
        return state;
    }

    private static Result<SaveLeadResultDto> Saved(SaveLeadOutcome outcome) =>
        Result<SaveLeadResultDto>.Success(new SaveLeadResultDto(LeadId, outcome));

    [Fact]
    public async Task LeadSourcePicker_PrefillOrManualSelection_UsesAuthorizedActiveStoredResults()
    {
        var searches = Searches(Stored(SearchId, Acme, 2, 1), Stored(OtherSearchId, Acme, 1));
        var (leads, _) = Leads(() => Task.FromResult(Saved(SaveLeadOutcome.Added)));
        var context = ReadyIn(Acme);
        using var picker = new LeadSourcePicker(searches, leads, context);

        // A preselection is proved by a fresh read of the stored search; its rank is taken only
        // because the search holds it, and the history is not listed.
        await picker.StartAsync(Everything, SearchId, 2);
        await searches.Received(1).GetByIdAsync(SearchId, Arg.Any<CancellationToken>());
        await searches.DidNotReceive().GetListAsync(Arg.Any<GetSearchesQuery>(), Arg.Any<CancellationToken>());
        picker.State.ShouldBe(LeadSourceState.Loaded);
        picker.SelectedRank.ShouldBe(2);
        picker.Selected.ShouldBe(new SearchResultRefDto(2, "stored-place-2", "https://www.google.com/maps/place/?q=place_id:stored-place-2"));
        picker.References.Select(reference => reference.Rank).ShouldBe([1, 2]);
        picker.CanSave.ShouldBeTrue();

        // A rank the stored search does not hold is not taken, whether from the address or chosen.
        await picker.StartAsync(Everything, SearchId, 7);
        picker.SelectedRank.ShouldBeNull();
        picker.Notice.ShouldBe(LeadMessages.RankNotInSource);
        picker.CanSave.ShouldBeFalse();
        picker.ChooseRank(1);
        picker.SelectedRank.ShouldBe(1);
        picker.Notice.ShouldBeNull();
        picker.ChooseRank(9);
        picker.SelectedRank.ShouldBeNull();

        // A search the caller cannot read proves nothing: no results, no Save.
        await picker.StartAsync(Everything, Guid.Parse("d1000000-0000-0000-0000-0000000000ff"), 1);
        picker.State.ShouldBe(LeadSourceState.Failed);
        picker.SourceProblem.ShouldNotBeNull().Message.ShouldBe(SearchMessages.SearchUnavailable);
        picker.References.ShouldBeEmpty();
        picker.CanSave.ShouldBeFalse();

        // Without a preselection the caller pages the active organization's searches - the query
        // names no organization - then chooses a search, read afresh, and one of its results.
        await picker.StartAsync(Everything, null, null);
        picker.State.ShouldBe(LeadSourceState.Browsing);
        picker.History.ShouldNotBeNull().Rows.Select(row => row.Id).ShouldBe([SearchId, OtherSearchId]);
        await searches.Received(1).GetListAsync(Arg.Is<GetSearchesQuery>(query => query.Skip == 0 && query.Take == 50), Arg.Any<CancellationToken>());
        typeof(GetSearchesQuery).GetProperties().Select(property => property.Name).ShouldBe(["Skip", "Take", "Status", "Text"], ignoreOrder: true);

        await picker.ChooseSearchAsync(OtherSearchId);
        await searches.Received(1).GetByIdAsync(OtherSearchId, Arg.Any<CancellationToken>());
        picker.State.ShouldBe(LeadSourceState.Loaded);
        picker.SelectedRank.ShouldBeNull();
        picker.CanSave.ShouldBeFalse();
        picker.ChooseRank(1);
        picker.CanSave.ShouldBeTrue();

        // Choosing another search drops the source and the choice.
        await picker.BrowseAsync();
        picker.Source.ShouldBeNull();
        picker.SelectedRank.ShouldBeNull();

        // A switch drops everything held; nothing of the old context is reused.
        await picker.StartAsync(Everything, SearchId, 1);
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        picker.State.ShouldBe(LeadSourceState.None);
        picker.Source.ShouldBeNull();
        picker.SelectedRank.ShouldBeNull();
        picker.History.ShouldBeNull();
    }

    [Fact]
    public async Task LeadCreate_ValidReference_SendsNullOrganizationAndOpensReturnedDetail()
    {
        var searches = Searches(Stored(SearchId, Acme, 1, 2, 3));
        var (leads, sent) = Leads(() => Task.FromResult(Saved(SaveLeadOutcome.Added)));
        var context = ReadyIn(Acme);
        using var picker = new LeadSourcePicker(searches, leads, context);

        await picker.StartAsync(SearchReadLeadWrite, SearchId, 3);
        var created = await picker.SaveAsync();

        // The source's id and the chosen rank, and no organization: the lead goes where the caller
        // stands. The command has no room for a status, a note or anything of the business.
        var command = sent.ShouldHaveSingleItem();
        command.SourceSearchId.ShouldBe(SearchId);
        command.Rank.ShouldBe(3);
        command.OrganizationId.ShouldBeNull();
        typeof(SaveLeadCommand).GetProperties().Select(property => property.Name)
            .ShouldBe(["SourceSearchId", "Rank", "OrganizationId"], ignoreOrder: true);

        // The returned lead's detail is opened, and the outcome is announced there once.
        created.ShouldBe(new LeadCreated(LeadId, SaveLeadOutcome.Added, $"leads/{LeadId}", LeadMessages.Added));
        context.TakeAnnouncement(LeadId).ShouldBe(LeadMessages.Added);
        picker.SaveProblem.ShouldBeNull();
        picker.IsSaving.ShouldBeFalse();

        // A save that fails keeps the choice and is not sent again by itself.
        var (failing, failingSent) = Leads(() => Task.FromException<Result<SaveLeadResultDto>>(new HttpRequestException("The network is down.")));
        using var retried = new LeadSourcePicker(searches, failing, context);
        await retried.StartAsync(SearchReadLeadWrite, SearchId, 1);
        (await retried.SaveAsync()).ShouldBeNull();
        failingSent.Count.ShouldBe(1);
        retried.SelectedRank.ShouldBe(1);
        retried.SaveProblem.ShouldBe(new LeadProblem(LeadMessages.ChangeOutcomeUnknown, LeadRecovery.Reload));

        // An answer that arrives after a switch opens nothing and announces nothing.
        var late = new TaskCompletionSource<Result<SaveLeadResultDto>>();
        var (slow, _) = Leads(() => late.Task);
        using var overtaken = new LeadSourcePicker(searches, slow, context);
        await overtaken.StartAsync(SearchReadLeadWrite, SearchId, 2);
        var pending = overtaken.SaveAsync();
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        late.SetResult(Saved(SaveLeadOutcome.Added));
        (await pending).ShouldBeNull();
        context.TakeAnnouncement(LeadId).ShouldBeNull();
    }

    [Fact]
    public async Task LeadCreate_AlreadySaved_PreservesExistingTriageAndAnnouncesOutcome()
    {
        var searches = Searches(Stored(SearchId, Acme, 1));
        var (leads, sent) = Leads(() => Task.FromResult(Saved(SaveLeadOutcome.AlreadySaved)));
        var context = ReadyIn(Acme);
        using var picker = new LeadSourcePicker(searches, leads, context);

        await picker.StartAsync(Everything, SearchId, 1);
        var created = await picker.SaveAsync();

        // The lead already there is opened with its outcome said; it is not an error.
        created.ShouldBe(new LeadCreated(LeadId, SaveLeadOutcome.AlreadySaved, $"leads/{LeadId}", LeadMessages.AlreadySaved));
        context.TakeAnnouncement(LeadId).ShouldBe(LeadMessages.AlreadySaved);
        picker.SaveProblem.ShouldBeNull();
        LeadMessages.AlreadySaved.ShouldNotBe(LeadMessages.Added);

        // Its status and note are left as they are: one save, and no update or anything else.
        sent.Count.ShouldBe(1);
        await leads.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateLeadCommand>(), Arg.Any<CancellationToken>());
        await leads.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LeadCreate_NoSearchReadOrWrongSourceOrganization_DisablesSaveAndOffersRecovery()
    {
        // Without Search Read no source can be proved: nothing is asked of either service.
        var searches = Searches(Stored(SearchId, AcmeNetherlands, 1, 2));
        var (leads, sent) = Leads(() => Task.FromResult(Saved(SaveLeadOutcome.Added)));
        var context = ReadyIn(Acme);
        using var picker = new LeadSourcePicker(searches, leads, context);

        await picker.StartAsync(LeadOnly, SearchId, 1);
        picker.State.ShouldBe(LeadSourceState.NotPermitted);
        picker.CanSave.ShouldBeFalse();
        (await picker.SaveAsync()).ShouldBeNull();
        await picker.ChooseSearchAsync(SearchId);
        await picker.BrowseAsync();
        searches.ReceivedCalls().ShouldBeEmpty();
        sent.ShouldBeEmpty();

        // The route guard sends such a caller from New to the Leads, which stay usable.
        LeadNavigation.RedirectFor("leads/new?searchId=" + SearchId, LeadOnly).ShouldBe("leads");
        LeadNavigation.ControlsFor(LeadOnly).ShowsLeads.ShouldBeTrue();

        // A source in another organization: no Save, a switch to it instead; the rank is kept so
        // that the page, reloaded there, can prove it again.
        await picker.StartAsync(Everything, SearchId, 2);
        picker.State.ShouldBe(LeadSourceState.Loaded);
        picker.ForeignOrganizationId.ShouldBe(AcmeNetherlands);
        picker.SelectedRank.ShouldBe(2);
        picker.CanSave.ShouldBeFalse();
        (await picker.SaveAsync()).ShouldBeNull();
        sent.ShouldBeEmpty();

        // Switching itself submits nothing: it drops the source, which is proved afresh there.
        context.Observe(AuthStatus.Ready, AcmeNetherlands);
        picker.State.ShouldBe(LeadSourceState.None);
        sent.ShouldBeEmpty();
        await picker.StartAsync(Everything, SearchId, 2);
        picker.ForeignOrganizationId.ShouldBeNull();
        picker.CanSave.ShouldBeTrue();
        sent.ShouldBeEmpty();

        // Search Read without Lead Write proves the source but offers no Save.
        await picker.StartAsync(new ProductGrants(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: false), SearchId, 2);
        picker.CanSave.ShouldBeFalse();
    }

    [Fact]
    public async Task LeadSourcePicker_EmptyHistory_OffersNewSearchOnlyWithWrite()
    {
        var empty = Searches();
        var (leads, _) = Leads(() => Task.FromResult(Saved(SaveLeadOutcome.Added)));
        var context = ReadyIn(Acme);

        using var writer = new LeadSourcePicker(empty, leads, context);
        await writer.StartAsync(Everything, null, null);
        writer.History.ShouldNotBeNull().State.ShouldBe(SearchHistoryState.Empty);
        writer.OffersNewSearch.ShouldBeTrue();
        writer.CanSave.ShouldBeFalse();

        using var reader = new LeadSourcePicker(empty, leads, context);
        await reader.StartAsync(SearchReadLeadWrite, null, null);
        reader.History.ShouldNotBeNull().State.ShouldBe(SearchHistoryState.Empty);
        reader.OffersNewSearch.ShouldBeFalse();

        // A history with searches offers choosing one, not a new search.
        using var listed = new LeadSourcePicker(Searches(Stored(SearchId, Acme, 1)), leads, context);
        await listed.StartAsync(Everything, null, null);
        listed.History.ShouldNotBeNull().State.ShouldBe(SearchHistoryState.Loaded);
        listed.OffersNewSearch.ShouldBeFalse();
    }
}
