using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchRunStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid First = Guid.Parse("d1000000-0000-0000-0000-000000000001");
    private static readonly Guid Second = Guid.Parse("d1000000-0000-0000-0000-000000000002");

    private static SearchForm Form() => new() { Query = "bakery", Location = "Lviv, Ukraine" };

    private static FoundBusinessDto Business(int rank) => new(
        rank, $"place-{rank}", $"Bakery {rank}", "bakery", $"Street {rank}", null,
        $"https://bakery{rank}.example", $"https://maps.google.com/?cid={rank}", 4.5, 10, "OPERATIONAL");

    private static Result<SearchRunDto> Run(Guid id, SearchStatus status, IncompleteReason reason, int count) =>
        Result<SearchRunDto>.Success(new SearchRunDto(id, status, reason, [.. Enumerable.Range(1, count).Select(Business)]));

    private static SearchDto Stored(Guid id) => new(
        id, Acme, "bakery", "Lviv, Ukraine", SearchStatus.Completed, 1,
        new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero), IncompleteReason.None, 1,
        new DateTimeOffset(2026, 11, 3, 9, 0, 5, TimeSpan.Zero), [new SearchResultRefDto(1, "place-1", "https://maps.google.com/?cid=1")]);

    /// <summary>Answers each run with the next scripted task, and records every command sent.</summary>
    private static (ISearchApi Api, List<RunSearchCommand> Sent) Api(params Func<Task<Result<SearchRunDto>>>[] answers)
    {
        var sent = new List<RunSearchCommand>();
        var api = Substitute.For<ISearchApi>();
        api.RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                sent.Add(call.Arg<RunSearchCommand>());
                return answers[Math.Min(sent.Count, answers.Length) - 1]();
            });
        return (api, sent);
    }

    [Fact]
    public async Task SearchRun_DuplicateClick_InvokesApiOnceUntilSettled()
    {
        var answer = new TaskCompletionSource<Result<SearchRunDto>>();
        var (api, sent) = Api(() => answer.Task);
        var run = new SearchRunState(api);

        var firstClick = run.RunAsync(Form(), Acme);
        run.IsBusy.ShouldBeTrue();
        run.Phase.ShouldBe(SearchRunPhase.Running);

        // The second and third click while the first is in flight send nothing.
        (await run.RunAsync(Form(), Acme)).ShouldBeNull();
        (await run.RunAsync(Form(), Acme)).ShouldBeNull();
        sent.Count.ShouldBe(1);

        answer.SetResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 2));
        (await firstClick).ShouldBe($"searches/{First}");
        run.IsBusy.ShouldBeFalse();

        // Settled: an explicit new submission is a new request.
        await run.RunAsync(Form(), Acme);
        sent.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SearchRun_AuthRefreshOrTransportFailure_DoesNotReplayPost()
    {
        // A lost answer: never sent again, not even on another click, until the person starts over.
        var (lostApi, lostSent) = Api(() => Task.FromException<Result<SearchRunDto>>(new HttpRequestException("The network is down.")));
        var lost = new SearchRunState(lostApi);

        (await lost.RunAsync(Form(), Acme)).ShouldBeNull();
        lost.Phase.ShouldBe(SearchRunPhase.OutcomeUnknown);
        (await lost.RunAsync(Form(), Acme)).ShouldBeNull();
        lostSent.Count.ShouldBe(1);

        // A timeout of the client is a lost answer too.
        var (timedOutApi, timedOutSent) = Api(() => Task.FromException<Result<SearchRunDto>>(new TaskCanceledException("The request timed out.")));
        var timedOut = new SearchRunState(timedOutApi);
        await timedOut.RunAsync(Form(), Acme);
        timedOut.Phase.ShouldBe(SearchRunPhase.OutcomeUnknown);
        timedOutSent.Count.ShouldBe(1);

        // A 401 asks for the session again; the refresh that follows resubmits nothing.
        var (expiredApi, expiredSent) = Api(() => Task.FromResult(Result<SearchRunDto>.Failure("Unauthorized.", HttpStatusCode.Unauthorized)));
        var expired = new SearchRunState(expiredApi);
        await expired.RunAsync(Form(), Acme);
        expired.Phase.ShouldBe(SearchRunPhase.Refused);
        expired.Problem.ShouldNotBeNull().Recovery.ShouldBe(SearchRecovery.RefreshSession);

        expired.ContextChanged(Acme);
        expired.ContextChanged(AcmeNetherlands);
        expiredSent.Count.ShouldBe(1);
        await expiredApi.Received(1).RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SearchRun_TerminalStatuses_KeepActualCountAndLivePartialRows()
    {
        var (api, _) = Api(
            () => Task.FromResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 0)),
            () => Task.FromResult(Run(Second, SearchStatus.Partial, IncompleteReason.Timeout, 3)),
            () => Task.FromResult(Run(First, SearchStatus.Failed, IncompleteReason.SourceUnavailable, 0)));
        var run = new SearchRunState(api);

        // Completed with nothing found is a success, not a failure.
        (await run.RunAsync(Form(), Acme)).ShouldBe($"searches/{First}");
        var empty = run.Live.ShouldNotBeNull();
        run.Phase.ShouldBe(SearchRunPhase.Succeeded);
        empty.Run.Status.ShouldBe(SearchStatus.Completed);
        empty.ReceivedCount.ShouldBe(0);
        SearchMessages.RunOutcome(empty.Run.Status, empty.ReceivedCount).ShouldBe("The search completed and found no businesses.");

        // Partial keeps every row it received, in rank order, with its reason.
        await run.RunAsync(Form(), Acme);
        var partial = run.Live.ShouldNotBeNull();
        partial.Run.Status.ShouldBe(SearchStatus.Partial);
        partial.Run.IncompleteReason.ShouldBe(IncompleteReason.Timeout);
        partial.ReceivedCount.ShouldBe(3);
        partial.Run.Results.Select(business => business.Rank).ShouldBe([1, 2, 3]);
        SearchMessages.RunOutcome(partial.Run.Status, partial.ReceivedCount).ShouldContain("3 results");

        // Failed is a stored search with no result, still opened at its detail page.
        (await run.RunAsync(Form(), Acme)).ShouldBe($"searches/{First}");
        var failed = run.Live.ShouldNotBeNull();
        failed.Run.Status.ShouldBe(SearchStatus.Failed);
        failed.ReceivedCount.ShouldBe(0);
        SearchMessages.RunOutcome(failed.Run.Status, failed.ReceivedCount).ShouldNotBe(
            SearchMessages.RunOutcome(SearchStatus.Completed, 0));
    }

    [Fact]
    public async Task SearchRun_MetadataGetFails_PreservesLiveResponse()
    {
        var (api, _) = Api(() => Task.FromResult(Run(First, SearchStatus.Partial, IncompleteReason.MonthlyQuotaReached, 2)));
        var calls = 0;
        api.GetByIdAsync(First, Arg.Any<CancellationToken>())
            .Returns(_ => ++calls == 1
                ? Task.FromException<Result<SearchDto?>>(new HttpRequestException("The network is down."))
                : Task.FromResult(Result<SearchDto?>.Success(Stored(First))));
        var run = new SearchRunState(api);

        await run.RunAsync(Form(), Acme);
        var live = run.Claim(First, Acme).ShouldNotBeNull();

        await run.LoadMetadataAsync(First);

        run.MetadataState.ShouldBe(SearchMetadataState.Failed);
        run.MetadataProblem.ShouldNotBeNull().Recovery.ShouldBe(SearchRecovery.Retry);
        run.Live.ShouldBeSameAs(live);
        run.Live.ReceivedCount.ShouldBe(2);
        run.Live.Run.Status.ShouldBe(SearchStatus.Partial);

        // The retry loads it, and the live response is still the same.
        await run.LoadMetadataAsync(First);
        run.MetadataState.ShouldBe(SearchMetadataState.Loaded);
        run.Metadata.ShouldNotBeNull().Id.ShouldBe(First);
        run.Live.ShouldBeSameAs(live);
    }

    [Fact]
    public async Task SearchRunState_MatchingTransition_RetainsOnlyOneRunInMemory()
    {
        var (api, _) = Api(
            () => Task.FromResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 1)),
            () => Task.FromResult(Run(Second, SearchStatus.Completed, IncompleteReason.None, 2)));
        var run = new SearchRunState(api);

        // New hands its run to the matching detail view: leaving New keeps it for that.
        await run.RunAsync(Form(), Acme);
        run.LeaveView();
        var held = run.Claim(First, Acme).ShouldNotBeNull();
        held.SearchId.ShouldBe(First);
        held.OrganizationId.ShouldBe(Acme);
        held.Query.ShouldBe("bakery");
        held.Location.ShouldBe("Lviv, Ukraine");

        // A newer run replaces it: only one is ever held.
        await run.RunAsync(Form(), Acme);
        run.Live.ShouldNotBeNull().SearchId.ShouldBe(Second);
        run.Claim(First, Acme).ShouldBeNull();
        run.Live.ShouldBeNull();

        // Another search's detail, or the same one in another organization, does not get it.
        var (otherApi, _) = Api(() => Task.FromResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 1)));
        var other = new SearchRunState(otherApi);
        await other.RunAsync(Form(), Acme);
        other.Claim(First, AcmeNetherlands).ShouldBeNull();
        other.Live.ShouldBeNull();

        // Leaving the detail view drops it: a reload or a return finds nothing.
        await other.RunAsync(Form(), Acme);
        other.Claim(First, Acme).ShouldNotBeNull();
        other.LeaveView();
        other.Live.ShouldBeNull();
        other.Claim(First, Acme).ShouldBeNull();
    }

    [Fact]
    public async Task SearchRunState_PersistenceAdapters_NeverReceiveProviderContent()
    {
        var (api, _) = Api(() => Task.FromResult(Run(First, SearchStatus.Partial, IncompleteReason.Timeout, 2)));
        api.GetByIdAsync(First, Arg.Any<CancellationToken>()).Returns(Result<SearchDto?>.Success(Stored(First)));
        var tokens = Substitute.For<ISessionTokenStore>();
        var broadcast = Substitute.For<IActiveOrganizationBroadcast>();
        var js = Substitute.For<IJSRuntime>();

        var services = new ServiceCollection();
        services.AddSingleton(tokens);
        services.AddSingleton(broadcast);
        services.AddSingleton(js);
        services.AddSearchPages("https://leadgen.test/");
        services.AddSingleton(api);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var run = scope.ServiceProvider.GetRequiredService<SearchRunState>();

        var destination = await run.RunAsync(Form(), Acme);
        run.Claim(First, Acme).ShouldNotBeNull();
        await run.LoadMetadataAsync(First);
        run.LeaveView();

        // The browser's storage, the cross-tab broadcast and JavaScript saw nothing of it.
        tokens.ReceivedCalls().ShouldBeEmpty();
        broadcast.ReceivedCalls().ShouldBeEmpty();
        js.ReceivedCalls().ShouldBeEmpty();

        // The address carries the id only, and the state depends on the Search client alone.
        destination.ShouldBe($"searches/{First}");
        typeof(SearchRunState).GetConstructors().ShouldHaveSingleItem()
            .GetParameters().Select(parameter => parameter.ParameterType).ShouldBe([typeof(ISearchApi)]);
    }

    [Fact]
    public async Task SearchRunState_ContextChangesOrViewLeaves_ClearsDataAndRejectsStaleResponse()
    {
        var (api, _) = Api(() => Task.FromResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 2)));
        var run = new SearchRunState(api);

        // A switch while the live response is shown drops it.
        await run.RunAsync(Form(), Acme);
        run.Claim(First, Acme).ShouldNotBeNull();
        run.ContextChanged(Acme);
        run.Live.ShouldNotBeNull();
        run.ContextChanged(AcmeNetherlands);
        run.Live.ShouldBeNull();
        run.Phase.ShouldBe(SearchRunPhase.Idle);

        // A sign-out or auth change drops it as well.
        await run.RunAsync(Form(), Acme);
        run.Claim(First, Acme);
        run.Release();
        run.Live.ShouldBeNull();

        // An outstanding metadata load is cancelled when the view leaves, and its answer dropped.
        var slow = new TaskCompletionSource<Result<SearchDto?>>();
        CancellationToken seen = default;
        api.GetByIdAsync(First, Arg.Any<CancellationToken>()).Returns(call =>
        {
            seen = call.Arg<CancellationToken>();
            return slow.Task;
        });
        run.Claim(First, Acme);
        var load = run.LoadMetadataAsync(First);
        run.MetadataState.ShouldBe(SearchMetadataState.Loading);

        run.LeaveView();
        seen.IsCancellationRequested.ShouldBeTrue();
        slow.SetResult(Result<SearchDto?>.Success(Stored(First)));
        await load;

        run.Metadata.ShouldBeNull();
        run.MetadataState.ShouldBe(SearchMetadataState.None);
    }

    [Fact]
    public async Task SearchRunState_SwitchWhileAwaiting_DoesNotNavigateOrReplay()
    {
        var answer = new TaskCompletionSource<Result<SearchRunDto>>();
        var (api, sent) = Api(() => answer.Task);
        var run = new SearchRunState(api);

        var pending = run.RunAsync(Form(), Acme);
        run.ContextChanged(AcmeNetherlands);

        // Still busy: the request already sent settles before anything else is sent.
        run.IsBusy.ShouldBeTrue();
        (await run.RunAsync(Form(), AcmeNetherlands)).ShouldBeNull();

        answer.SetResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 2));

        // The answer belongs to the old context: no navigation, nothing held, nothing resent.
        (await pending).ShouldBeNull();
        run.Live.ShouldBeNull();
        run.Phase.ShouldBe(SearchRunPhase.Idle);
        run.IsBusy.ShouldBeFalse();
        run.Claim(First, Acme).ShouldBeNull();
        run.Claim(First, AcmeNetherlands).ShouldBeNull();
        sent.Count.ShouldBe(1);

        // A failure that arrives after a switch is dropped the same way.
        var failing = new TaskCompletionSource<Result<SearchRunDto>>();
        var (failingApi, _) = Api(() => failing.Task);
        var other = new SearchRunState(failingApi);
        var lost = other.RunAsync(Form(), Acme);
        other.ContextChanged(AcmeNetherlands);
        failing.SetException(new HttpRequestException("The network is down."));
        (await lost).ShouldBeNull();
        other.Phase.ShouldBe(SearchRunPhase.Idle);
        other.Problem.ShouldBeNull();
    }

    [Fact]
    public async Task SearchRecovery_DepartureOrLostPostResponse_ExplainsUncertaintyAndOffersHistory()
    {
        var (api, sent) = Api(
            () => Task.FromResult(Result<SearchRunDto>.Failure("Bad gateway.", HttpStatusCode.BadGateway)),
            () => Task.FromResult(Run(First, SearchStatus.Completed, IncompleteReason.None, 1)));
        var run = new SearchRunState(api);

        await run.RunAsync(Form(), Acme);

        // The answer was lost: it may have run, been stored and counted; history is offered.
        run.Phase.ShouldBe(SearchRunPhase.OutcomeUnknown);
        var problem = run.Problem.ShouldNotBeNull();
        problem.Recovery.ShouldBe(SearchRecovery.CheckHistory);
        problem.Message.ShouldBe(SearchMessages.RunOutcomeUnknown);
        problem.Message.ShouldContain("may still have run");
        problem.Message.ShouldContain("allowance");
        problem.Message.ShouldContain("does not show that it did not");
        SearchMessages.ViewHistoryLabel.ShouldBe("View history");
        SearchMessages.NewSearchLabel.ShouldBe("New search");

        // Only an explicit new search sends again; the lost one is never replayed.
        (await run.RunAsync(Form(), Acme)).ShouldBeNull();
        sent.Count.ShouldBe(1);
        run.StartOver();
        (await run.RunAsync(Form(), Acme)).ShouldBe($"searches/{First}");
        sent.Count.ShouldBe(2);

        // Leaving or switching is explained before it happens.
        SearchMessages.DepartureWarning.ShouldContain("Leaving");
        SearchMessages.DepartureWarning.ShouldContain("switching organization discards them");
        SearchMessages.DepartureWarning.ShouldContain("may still complete, be stored and count against the allowance");
    }
}
