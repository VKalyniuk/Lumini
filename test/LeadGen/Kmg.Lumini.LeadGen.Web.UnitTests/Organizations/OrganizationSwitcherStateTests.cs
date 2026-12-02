using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.BuildingBlocks.Sdk.Models;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Organizations;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Organizations;

// The picker's lifetime: what one opening owns, which term and choice still count, and what follows
// a switch's answer. Answers are ordered with TaskCompletionSource, not with a clock.
public class OrganizationSwitcherStateTests
{
    private static readonly OrganizationNodeDto Acme = new(Guid.Parse("0a000000-0000-0000-0000-000000000001"), "Acme", 2, null, true);

    private static readonly OrganizationSearchHitDto AcmeBelgium = new(Guid.Parse("0a000000-0000-0000-0000-000000000002"), "Acme Belgium", 3, ["Acme"]);

    private static readonly OrganizationSearchHitDto AcmeNetherlands = new(Guid.Parse("0a000000-0000-0000-0000-000000000003"), "Acme Netherlands", 3, ["Acme"]);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task<Result<List<OrganizationNodeDto>>> Path() =>
        Task.FromResult(Result<List<OrganizationNodeDto>>.Success([Acme]));

    private static Result<PaginatedList<OrganizationSearchHitDto>> Page(params OrganizationSearchHitDto[] hits) =>
        Result<PaginatedList<OrganizationSearchHitDto>>.Success(PaginatedList<OrganizationSearchHitDto>.Create([.. hits], 0, 50, hits.Length));

    // A reach of one root, Acme, where the user stands; every search finds Acme Belgium.
    private static IUserApi Users()
    {
        var users = Substitute.For<IUserApi>();
        users.GetReachableOrganizationPathAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_ => Path());
        users.GetReachableOrganizationChildrenAsync(Arg.Any<GetReachableOrganizationChildrenQuery>(), Arg.Any<CancellationToken>())
            .Returns(Result<PaginatedList<OrganizationNodeDto>>.Success(PaginatedList<OrganizationNodeDto>.Create([Acme], 0, 50, 1)));
        users.SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>())
            .Returns(Page(AcmeBelgium));
        return users;
    }

    private static async Task<OrganizationSwitcherState> Opened(IUserApi users)
    {
        var state = new OrganizationSwitcherState(users);
        await state.OpenAsync(Acme.Id, Token);
        return state;
    }

    private static async Task<(OrganizationSwitcherState State, OrganizationSwitchAttempt Attempt)> Chosen()
    {
        var state = await Opened(Users());
        var revision = state.UpdateTerm("acme");
        await state.SearchAsync(revision, Token);
        var attempt = state.TryChoose(state.OpeningRevision, revision, AcmeBelgium.Id, eligible: true);
        attempt.ShouldNotBeNull();
        return (state, attempt);
    }

    [Fact]
    public async Task OpenAsync_CloseAndReopen_DetachesAndIgnoresPreviousOpening()
    {
        var firstPath = new TaskCompletionSource<Result<List<OrganizationNodeDto>>>();
        var users = Users();
        users.GetReachableOrganizationPathAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(firstPath.Task, Path());
        var state = new OrganizationSwitcherState(users);

        var first = state.OpenAsync(Acme.Id, Token);
        var firstTree = state.Tree!;
        var firstSearch = state.Search!;
        var firstOpening = state.OpeningRevision;
        state.Close();
        await state.OpenAsync(Acme.Id, Token);
        var changes = 0;
        state.Changed += () => changes++;

        firstPath.SetResult(Result<List<OrganizationNodeDto>>.Success([Acme]));
        await first;
        firstSearch.Clear();
        firstTree.Invalidate();

        changes.ShouldBe(0);
        state.IsOpen.ShouldBeTrue();
        state.OpeningRevision.ShouldNotBe(firstOpening);
        state.Tree.ShouldNotBeSameAs(firstTree);
        state.Search.ShouldNotBeSameAs(firstSearch);
        state.Tree!.Selected!.Item.ShouldBe(Acme);
        firstTree.Roots.ShouldBeEmpty();
        await users.Received(2).GetReachableOrganizationPathAsync(Acme.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Close_PendingTreeOrSearch_ClearsAllPickerState()
    {
        var treeToken = CancellationToken.None;
        var searchToken = CancellationToken.None;
        var users = Users();
        users.GetReachableOrganizationPathAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                treeToken = call.Arg<CancellationToken>();
                return new TaskCompletionSource<Result<List<OrganizationNodeDto>>>().Task;
            });
        users.SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                searchToken = call.Arg<CancellationToken>();
                return new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>().Task;
            });
        var state = new OrganizationSwitcherState(users);
        var opening = state.OpenAsync(Acme.Id, Token);
        var revision = state.UpdateTerm("acme");
        var searching = state.SearchAsync(revision, Token);
        var tree = state.Tree!;
        var search = state.Search!;
        tree.IsLoading.ShouldBeTrue();
        search.IsLoading.ShouldBeTrue();

        state.Close();
        await opening;
        await searching;

        treeToken.IsCancellationRequested.ShouldBeTrue();
        searchToken.IsCancellationRequested.ShouldBeTrue();
        state.IsOpen.ShouldBeFalse();
        state.Tree.ShouldBeNull();
        state.Search.ShouldBeNull();
        state.IsCurrent(revision).ShouldBeFalse();
        tree.IsLoading.ShouldBeFalse();
        tree.Roots.ShouldBeEmpty();
        tree.Selected.ShouldBeNull();
        search.IsSearching.ShouldBeFalse();
        search.IsLoading.ShouldBeFalse();
        search.Hits.ShouldBeEmpty();
        search.Error.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateTerm_BeforeDebounce_ClearsOldHitsAndChoice()
    {
        var users = Users();
        var state = await Opened(users);
        var opening = state.OpeningRevision;
        var first = state.UpdateTerm("acme");
        await state.SearchAsync(first, Token);
        state.Search!.HandleKey("ArrowDown");
        state.Search.FocusedHit.ShouldBe(AcmeBelgium);

        var second = state.UpdateTerm("acme b");

        state.Search.Term.ShouldBe("acme b");
        state.Search.Hits.ShouldBeEmpty();
        state.Search.FocusedHit.ShouldBeNull();
        state.Search.Error.ShouldBeNull();
        state.Search.IsLoading.ShouldBeTrue();
        state.TryChoose(opening, first, AcmeBelgium.Id, eligible: true).ShouldBeNull();
        state.TryChoose(opening, second, AcmeBelgium.Id, eligible: true).ShouldBeNull();

        state.UpdateTerm(" a ");
        state.Search.IsSearching.ShouldBeTrue();
        state.Search.Term.Length.ShouldBeLessThan(OrganizationSearch.MinimumLength);
        state.Search.IsLoading.ShouldBeFalse();

        state.UpdateTerm(string.Empty);
        state.Search.IsSearching.ShouldBeFalse();
        state.Tree!.Roots.ShouldNotBeEmpty();
        await users.Received(1).SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchAsync_ObsoleteRevisionOrClosed_SendsNothing()
    {
        var users = Users();
        var state = await Opened(users);
        var older = state.UpdateTerm("ac");
        var newer = state.UpdateTerm("acm");

        await state.SearchAsync(older, Token);
        state.Close();
        await state.SearchAsync(newer, Token);
        await state.OpenAsync(Acme.Id, Token);
        await state.SearchAsync(newer, Token);

        state.IsCurrent(newer).ShouldBeFalse();
        await users.DidNotReceive().SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchAsync_CurrentCancellation_EndsLoadingWithoutError()
    {
        var users = Users();
        users.SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>().Task);
        var state = await Opened(users);
        var revision = state.UpdateTerm("acme");
        using var cancellation = new CancellationTokenSource();
        var searching = state.SearchAsync(revision, cancellation.Token);
        state.Search!.IsLoading.ShouldBeTrue();

        await cancellation.CancelAsync();
        await searching;

        state.IsCurrent(revision).ShouldBeTrue();
        state.Search.Term.ShouldBe("acme");
        state.Search.IsLoading.ShouldBeFalse();
        state.Search.Error.ShouldBeNull();
        state.Search.Hits.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchAsync_ObsoleteCancellation_DoesNotNotifyCurrentView()
    {
        var newerAnswer = new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>();
        var users = Users();
        users.SearchReachableOrganizationsAsync(Arg.Is<SearchReachableOrganizationsQuery>(query => query.Search == "ac"), Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<Result<PaginatedList<OrganizationSearchHitDto>>>().Task);
        users.SearchReachableOrganizationsAsync(Arg.Is<SearchReachableOrganizationsQuery>(query => query.Search == "acm"), Arg.Any<CancellationToken>())
            .Returns(newerAnswer.Task);
        var state = await Opened(users);
        using var olderCancellation = new CancellationTokenSource();
        var older = state.SearchAsync(state.UpdateTerm("ac"), olderCancellation.Token);
        var newer = state.SearchAsync(state.UpdateTerm("acm"), Token);
        var changes = 0;
        state.Changed += () => changes++;

        await olderCancellation.CancelAsync();
        await older;

        changes.ShouldBe(0);
        state.Search!.Term.ShouldBe("acm");
        state.Search.IsLoading.ShouldBeTrue();
        state.Search.Error.ShouldBeNull();

        newerAnswer.SetResult(Page(AcmeNetherlands));
        await newer;

        state.Search.Hits.ShouldBe([AcmeNetherlands]);
        changes.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Choose_ObsoleteHitOrLostEligibility_SendsNoSwitch()
    {
        var state = await Opened(Users());
        var opening = state.OpeningRevision;
        var revision = state.UpdateTerm("acme");
        await state.SearchAsync(revision, Token);

        state.TryChoose(opening, revision, AcmeBelgium.Id, eligible: true)
            .ShouldBe(new OrganizationSwitchAttempt(opening, revision, AcmeBelgium.Id));
        state.TryChoose(opening, revision, Acme.Id, eligible: true).ShouldNotBeNull();
        state.TryChoose(opening, revision, AcmeBelgium.Id, eligible: false).ShouldBeNull();
        state.TryChoose(opening, revision, AcmeNetherlands.Id, eligible: true).ShouldBeNull();
        state.TryChoose(opening, revision - 1, AcmeBelgium.Id, eligible: true).ShouldBeNull();

        await state.OpenAsync(Acme.Id, Token);

        state.TryChoose(opening, revision, Acme.Id, eligible: true).ShouldBeNull();
        state.TryChoose(opening, state.Revision, Acme.Id, eligible: true).ShouldBeNull();

        state.Close();

        state.TryChoose(state.OpeningRevision, state.Revision, Acme.Id, eligible: true).ShouldBeNull();
    }

    [Fact]
    public async Task SwitchCompleted_AcceptedAfterClose_StillRequiresReload()
    {
        var (state, attempt) = await Chosen();

        state.Close();

        state.CompleteSwitch(attempt, SwitchResult.Accepted).ShouldBe(SwitchFollowUp.Reload);
    }

    [Fact]
    public async Task SwitchCompleted_RefusedAfterReopen_DoesNotShowOldMessage()
    {
        var (state, attempt) = await Chosen();
        state.CompleteSwitch(attempt, SwitchResult.Refused("Not allowed.")).ShouldBe(SwitchFollowUp.ShowMessage);

        state.Close();
        await state.OpenAsync(Acme.Id, Token);

        state.CompleteSwitch(attempt, SwitchResult.Refused("Not allowed.")).ShouldBeNull();
        state.CompleteSwitch(attempt, SwitchResult.Refused(null)).ShouldBeNull();
        state.IsOpen.ShouldBeTrue();
    }

    [Fact]
    public async Task Dispose_RepeatedAndOldCallbacks_LeavesNoSubscriptionsOrReferences()
    {
        var users = Users();
        var state = await Opened(users);
        var revision = state.UpdateTerm("acme");
        await state.SearchAsync(revision, Token);
        var tree = state.Tree!;
        var search = state.Search!;
        var changes = 0;
        state.Changed += () => changes++;

        state.Dispose();
        var afterDispose = changes;
        state.Dispose();
        search.Clear();
        search.HandleKey("ArrowDown");
        tree.Invalidate();
        await state.OpenAsync(Acme.Id, Token);
        await state.SearchAsync(state.UpdateTerm("acme b"), Token);

        changes.ShouldBe(afterDispose);
        state.IsOpen.ShouldBeFalse();
        state.Tree.ShouldBeNull();
        state.Search.ShouldBeNull();
        state.IsCurrent(state.Revision).ShouldBeFalse();
        await users.Received(1).GetReachableOrganizationPathAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await users.Received(1).SearchReachableOrganizationsAsync(Arg.Any<SearchReachableOrganizationsQuery>(), Arg.Any<CancellationToken>());
    }
}
