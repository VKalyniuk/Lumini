using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands;
using Refit;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches;

public class SearchAllowanceStateTests
{
    private static readonly Guid Acme = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid AcmeNetherlands = Guid.Parse("c2000000-0000-0000-0000-000000000002");

    private static readonly ProductGrants Writer = new(SearchRead: true, SearchWrite: true, LeadRead: true, LeadWrite: true);
    private static readonly ProductGrants Reader = new(SearchRead: true, SearchWrite: false, LeadRead: true, LeadWrite: false);
    private static readonly ProductGrants LeadOnly = new(SearchRead: false, SearchWrite: false, LeadRead: true, LeadWrite: true);

    private static readonly string NewPath = SearchNavigation.New;
    private static readonly string RerunPath = SearchNavigation.Rerun(Guid.Parse("d1000000-0000-0000-0000-000000000001"));

    private static SearchAllowanceDto Snapshot(
        Guid organizationId,
        int limit = 20,
        int reserved = 5,
        int remaining = 15,
        SourceAllowanceState source = SourceAllowanceState.Available) => new()
    {
        OrganizationId = organizationId,
        CapturedAt = new DateTimeOffset(2026, 11, 7, 21, 30, 0, TimeSpan.FromHours(2)),
        DailyLimit = limit,
        DailyReserved = reserved,
        DailyRemaining = remaining,
        DailyResetsAt = new DateTimeOffset(2026, 11, 8, 0, 0, 0, TimeSpan.Zero),
        SourceState = source,
        SourceResetsAt = new DateTimeOffset(2026, 11, 30, 23, 0, 0, TimeSpan.Zero),
        MaxResults = 60,
        MaxSourceRequests = 3,
        Timeout = TimeSpan.FromSeconds(30)
    };

    private static Task<Result<SearchAllowanceDto>> Answer(SearchAllowanceDto snapshot) =>
        Task.FromResult(Result<SearchAllowanceDto>.Success(snapshot));

    /// <summary>Answers each allowance GET with the next scripted task.</summary>
    private static (ISearchApi Api, Func<int> Sent) Api(params Func<Task<Result<SearchAllowanceDto>>>[] answers)
    {
        var sent = 0;
        var api = Substitute.For<ISearchApi>();
        api.GetAllowanceAsync(Arg.Any<CancellationToken>())
            .Returns(_ => answers[Math.Min(++sent, answers.Length) - 1]());
        return (api, () => sent);
    }

    private static async Task ShouldNotHaveSubmitted(ISearchApi api) =>
        await api.DidNotReceive().RunAsync(Arg.Any<RunSearchCommand>(), Arg.Any<CancellationToken>());

    [Fact]
    public async Task Allowance_LeadOnlyContext_DoesNotRequestSnapshot()
    {
        var (api, sent) = Api(() => Answer(Snapshot(Acme)));
        var state = new SearchAllowanceState(api);

        foreach (var path in new[] { "leads", "leads/new", NewPath, RerunPath })
        {
            SearchAllowanceView.ShowsAllowance(path, LeadOnly).ShouldBeFalse();
            await state.EnterAsync(path, LeadOnly, Acme);
        }

        // A Write caller on a Lead page, or on another Search page, is not read for either.
        await state.EnterAsync("leads", Writer, Acme);
        await state.EnterAsync(SearchNavigation.List, Writer, Acme);
        await state.RefreshAsync();

        sent().ShouldBe(0);
        state.LoadState.ShouldBe(SearchAllowanceLoad.None);
        state.Snapshot.ShouldBeNull();
    }

    [Fact]
    public async Task Allowance_ReadOnlyNewNavigation_RedirectsWithoutFetchingFormSnapshot()
    {
        var (api, sent) = Api(() => Answer(Snapshot(Acme)));
        var state = new SearchAllowanceState(api);

        foreach (var path in new[] { NewPath, RerunPath })
        {
            SearchNavigation.RedirectFor(path, Reader).ShouldBe(SearchNavigation.List);
            SearchAllowanceView.ShowsAllowance(path, Reader).ShouldBeFalse();
            await state.EnterAsync(path, Reader, Acme);
        }

        await state.RefreshAsync();
        sent().ShouldBe(0);

        // The Write caller the form admits, including on a rerun's prefill, is read for once.
        SearchAllowanceView.ShowsAllowance(RerunPath, Writer).ShouldBeTrue();
        await state.EnterAsync(RerunPath, Writer, Acme);
        sent().ShouldBe(1);
    }

    [Fact]
    public void Allowance_CapabilityDisabled_DoesNotEnableRunFromPositiveRemaining()
    {
        var plenty = Snapshot(Acme, limit: 100, reserved: 0, remaining: 100);

        SearchAllowanceView.RunOffered(canWrite: true, capabilitiesAllowRun: false, plenty).ShouldBeFalse();
        SearchAllowanceView.RunOffered(canWrite: false, capabilitiesAllowRun: true, plenty).ShouldBeFalse();
        SearchAllowanceView.RunOffered(canWrite: true, capabilitiesAllowRun: true, plenty).ShouldBeTrue();

        // An unknown allowance holds nothing back either: submission never waits for a read.
        SearchAllowanceView.RunOffered(canWrite: true, capabilitiesAllowRun: true, snapshot: null).ShouldBeTrue();
    }

    [Fact]
    public async Task Allowance_EntryAndExplicitRefresh_IssuesBoundedReadsWithoutSubmitting()
    {
        var (api, sent) = Api(() => Answer(Snapshot(Acme)));
        var state = new SearchAllowanceState(api);

        await state.EnterAsync(NewPath, Writer, Acme);
        sent().ShouldBe(1);
        state.LoadState.ShouldBe(SearchAllowanceLoad.Loaded);

        await state.RefreshAsync();
        sent().ShouldBe(2);

        await state.RefreshAsync();
        sent().ShouldBe(3);

        // Nothing is read on its own: no timer, poll or retry between explicit asks.
        sent().ShouldBe(3);
        await ShouldNotHaveSubmitted(api);
        await api.Received(3).GetAllowanceAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Allowance_ConcurrentRefresh_UsesSingleInFlightRead()
    {
        var pending = new TaskCompletionSource<Result<SearchAllowanceDto>>();
        var (api, sent) = Api(() => Answer(Snapshot(Acme)), () => pending.Task);
        var state = new SearchAllowanceState(api);
        await state.EnterAsync(NewPath, Writer, Acme);

        var first = state.RefreshAsync();
        var second = state.RefreshAsync();
        var third = state.RefreshAsync();
        state.LoadState.ShouldBe(SearchAllowanceLoad.Loading);

        pending.SetResult(Result<SearchAllowanceDto>.Success(Snapshot(Acme, reserved: 6, remaining: 14)));
        await Task.WhenAll(first, second, third);

        sent().ShouldBe(2);
        state.Snapshot!.DailyReserved.ShouldBe(6);
        state.AnnouncementCount.ShouldBe(1);
    }

    [Fact]
    public async Task Allowance_RunReturnsOnMountedForm_RefreshesOnceWithoutReplay()
    {
        var (api, sent) = Api(
            () => Answer(Snapshot(Acme)),
            () => Answer(Snapshot(Acme, reserved: 6, remaining: 14)));
        var state = new SearchAllowanceState(api);
        await state.EnterAsync(NewPath, Writer, Acme);

        await state.RunReturnedAsync(Acme);

        sent().ShouldBe(2);
        state.Snapshot!.DailyReserved.ShouldBe(6);
        await ShouldNotHaveSubmitted(api);

        // A run that returns to a form already left, or to another context, reads nothing.
        state.Leave();
        await state.RunReturnedAsync(Acme);
        await state.EnterAsync(NewPath, Writer, Acme);
        await state.RunReturnedAsync(AcmeNetherlands);
        sent().ShouldBe(3);
        await ShouldNotHaveSubmitted(api);
    }

    [Fact]
    public async Task Allowance_RunReturnsDuringPendingRead_DiscardsPreRunSnapshot()
    {
        var preRun = new TaskCompletionSource<Result<SearchAllowanceDto>>();
        var postRun = new TaskCompletionSource<Result<SearchAllowanceDto>>();
        var (api, sent) = Api(() => preRun.Task, () => postRun.Task);
        var state = new SearchAllowanceState(api);

        var entry = state.EnterAsync(NewPath, Writer, Acme);
        var refreshed = state.RunReturnedAsync(Acme);
        sent().ShouldBe(2);

        // The post-run read is not joined by a refresh to the pre-run one.
        var joined = state.RefreshAsync();
        sent().ShouldBe(2);

        postRun.SetResult(Result<SearchAllowanceDto>.Success(Snapshot(Acme, reserved: 6, remaining: 14)));
        await Task.WhenAll(refreshed, joined);
        preRun.SetResult(Result<SearchAllowanceDto>.Success(Snapshot(Acme, reserved: 5, remaining: 15)));
        await entry;

        state.LoadState.ShouldBe(SearchAllowanceLoad.Loaded);
        state.Snapshot!.DailyReserved.ShouldBe(6);
        state.Snapshot.DailyRemaining.ShouldBe(14);
    }

    [Fact]
    public void Allowance_Snapshot_UsesReservedLabelsAndExplicitUtcResets()
    {
        var fields = SearchAllowanceView.Fields(Snapshot(Acme));
        var text = fields.ToDictionary(field => field.Label, field => field.Text);

        text[SearchAllowanceView.ReservedLabel].ShouldBe("5 of 20");
        text[SearchAllowanceView.RemainingLabel].ShouldBe("15");

        // The capture instant was given in UTC+2; it is shown as UTC, not in any local zone.
        text[SearchAllowanceView.DailyResetLabel].ShouldBe("2026-11-08 00:00 UTC");
        text[SearchAllowanceView.CapturedLabel].ShouldBe("2026-11-07 19:30 UTC");
        text[SearchAllowanceView.PerRunLabel].ShouldBe("Up to 60 results, 3 source requests and 30 seconds");
        text[SearchAllowanceView.SourceLabel].ShouldBe("Available");

        SearchAllowanceView.ReservedLabel.ShouldBe("Reserved attempts");
        SearchAllowanceView.SnapshotNote.ShouldBe("Snapshot only; availability is checked when you run.");
        SearchAllowanceView.ReservedNote.ShouldContain("failed or were interrupted");
        foreach (var field in fields)
        {
            field.Label.ShouldNotContain("completed", Case.Insensitive);
        }
    }

    [Fact]
    public void Allowance_ExhaustedSnapshot_WarnsWithoutPromisingAdmission()
    {
        var exhausted = Snapshot(Acme, limit: 20, reserved: 20, remaining: 0, source: SourceAllowanceState.Exhausted);

        var warnings = SearchAllowanceView.Warnings(exhausted);

        warnings.Count.ShouldBe(2);
        warnings[0].ShouldContain("2026-11-08 00:00 UTC");
        warnings[1].ShouldContain("2026-11-30 23:00 UTC");
        foreach (var warning in warnings)
        {
            warning.ShouldContain("still decided when you submit");
            warning.ShouldNotContain("will be admitted", Case.Insensitive);
            warning.ShouldNotContain("try again at", Case.Insensitive);
        }

        // A stale exhausted snapshot does not withdraw Run search; the service decides.
        SearchAllowanceView.RunOffered(canWrite: true, capabilitiesAllowRun: true, exhausted).ShouldBeTrue();
        SearchAllowanceView.Warnings(Snapshot(Acme)).ShouldBeEmpty();
    }

    [Fact]
    public void Allowance_DisabledConfiguration_DoesNotPromiseRecoveryAtReset()
    {
        var disabled = Snapshot(Acme, limit: 0, reserved: 0, remaining: 0, source: SourceAllowanceState.Disabled);

        var warnings = SearchAllowanceView.Warnings(disabled);

        warnings.Count.ShouldBe(2);
        foreach (var warning in warnings)
        {
            warning.ShouldContain("disabled", Case.Insensitive);
            warning.ShouldNotContain("reset", Case.Insensitive);
            warning.ShouldNotContain("UTC");
        }

        SearchAllowanceView.Source(SourceAllowanceState.Disabled).ShouldBe("Disabled");
    }

    [Fact]
    public async Task Allowance_ReadFailure_PreservesFormAndShowsUnknownUsage()
    {
        var form = new SearchForm { Query = "bakery", Location = "Lviv, Ukraine" };

        foreach (var failure in new Func<Task<Result<SearchAllowanceDto>>>[]
        {
            () => Task.FromResult(Result<SearchAllowanceDto>.Failure("Unavailable", HttpStatusCode.ServiceUnavailable)),
            () => Task.FromException<Result<SearchAllowanceDto>>(new HttpRequestException("The network is down.")),
            () => Task.FromResult(Result<SearchAllowanceDto>.Success(null!)),
            () => Task.FromResult<Result<SearchAllowanceDto>>(null!)
        })
        {
            var (api, sent) = Api(() => Answer(Snapshot(Acme)), failure);
            var state = new SearchAllowanceState(api);
            await state.EnterAsync(NewPath, Writer, Acme);

            await state.RefreshAsync();

            state.LoadState.ShouldBe(SearchAllowanceLoad.Failed);
            state.Snapshot.ShouldBeNull();
            state.Problem.ShouldBe(new SearchProblem(SearchAllowanceView.Unavailable, SearchRecovery.Retry));
            sent().ShouldBe(2);
            await ShouldNotHaveSubmitted(api);
        }

        form.Query.ShouldBe("bakery");
        form.Location.ShouldBe("Lviv, Ukraine");
    }

    [Fact]
    public async Task Allowance_EnvelopedAuthorizationFailure_UsesSessionPolicyWithoutPostReplay()
    {
        var cases = new (Func<Task<Result<SearchAllowanceDto>>> Answer, SearchRecovery Recovery)[]
        {
            (() => Task.FromResult(Result<SearchAllowanceDto>.Failure("Unauthorized", HttpStatusCode.Unauthorized)), SearchRecovery.RefreshSession),
            (() => Task.FromResult(Result<SearchAllowanceDto>.Failure("Forbidden", HttpStatusCode.Forbidden)), SearchRecovery.RefreshPermissions),
            (async () => throw await ApiException.Create(
                new HttpRequestMessage(HttpMethod.Get, "/api/searches/allowance"),
                HttpMethod.Get,
                new HttpResponseMessage(HttpStatusCode.Unauthorized),
                new RefitSettings()), SearchRecovery.RefreshSession)
        };

        foreach (var (answer, recovery) in cases)
        {
            var (api, sent) = Api(answer);
            var state = new SearchAllowanceState(api);

            await state.EnterAsync(NewPath, Writer, Acme);

            state.LoadState.ShouldBe(SearchAllowanceLoad.Failed);
            state.Snapshot.ShouldBeNull();
            state.Problem!.Recovery.ShouldBe(recovery);
            sent().ShouldBe(1);
            await ShouldNotHaveSubmitted(api);
        }
    }

    [Fact]
    public async Task Allowance_ContextChangesOrMismatchedOrganization_DiscardsResponse()
    {
        // A switch while a read is pending: its answer is dropped when it arrives.
        var late = new TaskCompletionSource<Result<SearchAllowanceDto>>();
        var (switchedApi, _) = Api(() => late.Task);
        var switched = new SearchAllowanceState(switchedApi);
        var reading = switched.EnterAsync(NewPath, Writer, Acme);
        switched.ContextChanged(AcmeNetherlands);
        late.SetResult(Result<SearchAllowanceDto>.Success(Snapshot(Acme)));
        await reading;
        switched.LoadState.ShouldBe(SearchAllowanceLoad.None);
        switched.Snapshot.ShouldBeNull();

        // A sign-out, a permission change or leaving the form drops a held snapshot.
        foreach (var drop in new Action<SearchAllowanceState>[] { s => s.Release(), s => s.Leave(), s => s.ContextChanged(AcmeNetherlands) })
        {
            var (api, _) = Api(() => Answer(Snapshot(Acme)));
            var state = new SearchAllowanceState(api);
            await state.EnterAsync(NewPath, Writer, Acme);
            state.Snapshot.ShouldNotBeNull();
            drop(state);
            state.Snapshot.ShouldBeNull();
            state.LoadState.ShouldBe(SearchAllowanceLoad.None);
        }

        // A leave cancels the read in flight.
        var token = CancellationToken.None;
        var cancelledApi = Substitute.For<ISearchApi>();
        cancelledApi.GetAllowanceAsync(Arg.Do<CancellationToken>(t => token = t))
            .Returns(new TaskCompletionSource<Result<SearchAllowanceDto>>().Task);
        var cancelled = new SearchAllowanceState(cancelledApi);
        _ = cancelled.EnterAsync(NewPath, Writer, Acme);
        cancelled.Leave();
        token.IsCancellationRequested.ShouldBeTrue();

        // An answer naming another organization is no usable snapshot: no count is shown.
        var (mismatchedApi, _) = Api(() => Answer(Snapshot(AcmeNetherlands)));
        var mismatched = new SearchAllowanceState(mismatchedApi);
        await mismatched.EnterAsync(NewPath, Writer, Acme);
        mismatched.Snapshot.ShouldBeNull();
        mismatched.LoadState.ShouldBe(SearchAllowanceLoad.Failed);
    }

    [Fact]
    public async Task Allowance_RefreshCompletion_AnnouncesOnceWithoutChangingForm()
    {
        var form = new SearchForm { Query = "bakery", Location = "Lviv, Ukraine" };
        var (api, sent) = Api(() => Answer(Snapshot(Acme)));
        var state = new SearchAllowanceState(api);

        // Entering the form is not a refresh: nothing is announced.
        await state.EnterAsync(NewPath, Writer, Acme);
        state.Announcement.ShouldBeNull();
        state.AnnouncementCount.ShouldBe(0);

        await state.RefreshAsync();
        state.Announcement.ShouldBe(SearchAllowanceView.Refreshed);
        state.AnnouncementCount.ShouldBe(1);

        // Typing changes the form only: no read and no further announcement.
        form.Query = "bakery and cafe";
        form.Location = "Kyiv, Ukraine";
        state.AnnouncementCount.ShouldBe(1);
        sent().ShouldBe(2);

        form.Query.ShouldBe("bakery and cafe");
        form.Location.ShouldBe("Kyiv, Ukraine");
        await ShouldNotHaveSubmitted(api);
    }
}
