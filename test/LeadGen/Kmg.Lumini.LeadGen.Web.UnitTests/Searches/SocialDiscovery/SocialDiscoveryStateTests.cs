using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery.SocialDiscoveryFixtures;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Searches.SocialDiscovery;

public class SocialDiscoveryStateTests
{
    private static readonly SocialPlatform[] Order =
        [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube];

    /// <summary>Every piece of text a view would put on the page.</summary>
    private static IEnumerable<string> Texts(SocialDiscoveryView view) =>
    [
        view.Status,
        view.Explanation ?? string.Empty,
        view.EntryExplanation ?? string.Empty,
        .. view.Platforms.SelectMany(platform => new[] { platform.Name, platform.StatusText, platform.TruncationNote ?? string.Empty }),
        .. view.Platforms.SelectMany(platform => platform.Candidates).SelectMany(link => new[] { link.Text, link.AccessibleName })
    ];

    private static void ShouldClaimNoAbsence(SocialDiscoveryView view)
    {
        foreach (var text in Texts(view))
        {
            text.ShouldNotContain("no account", Case.Insensitive);
            text.ShouldNotContain("no profile", Case.Insensitive);
            text.ShouldNotContain("verified profile", Case.Insensitive);
            text.ShouldNotContain("%");
        }
    }

    private static async Task<SocialDiscoveryView> Answered(Result<SocialDiscoveryDto> answer, int rank = 1)
    {
        var (api, _) = Api(answer);
        var state = new SocialDiscoveryState(api);
        (await state.StartAsync(Request(rank))).ShouldBeTrue();
        return state.View(Request(rank));
    }

    [Fact]
    public async Task SocialDiscoveryState_PermissionsCapabilityWebsiteOrContextMissing_ExplainsUnavailableEntry()
    {
        var allowed = Request(1);
        SocialDiscoveryState.EntryFor(allowed).ShouldBe(SocialDiscoveryEntry.Available);

        var other = Stored(First, AcmeNetherlands);
        var cases = new (SocialDiscoveryRequest Request, SocialDiscoveryEntry Expected)[]
        {
            (allowed with { Grants = AllGrants with { SearchWrite = false } }, SocialDiscoveryEntry.NotPermitted),
            (allowed with { Grants = new ProductGrants(false, false, true, true) }, SocialDiscoveryEntry.NotPermitted),
            (allowed with { CanDiscover = false }, SocialDiscoveryEntry.FeatureDisabled),
            (Request(1, LiveWith(First, Acme, 1, Business(1, website: null))), SocialDiscoveryEntry.MissingWebsite),
            (Request(1, LiveWith(First, Acme, 1, Business(1, website: "   "))), SocialDiscoveryEntry.MissingWebsite),
            (Request(1, LiveWith(First, Acme, 1, Business(1, website: "http://bakery1.example"))), SocialDiscoveryEntry.UnsafeWebsite),
            (Request(1, LiveWith(First, Acme, 1, Business(1, website: "javascript:alert(1)"))), SocialDiscoveryEntry.UnsafeWebsite),
            (Request(1, LiveWith(First, Acme, 1, Business(1, website: " https://bakery1.example"))), SocialDiscoveryEntry.UnsafeWebsite),

            // History and reference-only pages hold no live result to check.
            (allowed with { Live = null }, SocialDiscoveryEntry.ContextUnavailable),
            (allowed with { Metadata = null }, SocialDiscoveryEntry.ContextUnavailable),
            (allowed with { Metadata = other }, SocialDiscoveryEntry.ContextUnavailable),
            (allowed with { ActiveOrganizationId = AcmeNetherlands }, SocialDiscoveryEntry.ContextUnavailable),
            (allowed with { ActiveOrganizationId = null }, SocialDiscoveryEntry.ContextUnavailable),
            (allowed with { Rank = 9 }, SocialDiscoveryEntry.ContextUnavailable),
            (Request(1, LiveWith(First, Acme, 1, Business(1) with { Attributions = null })), SocialDiscoveryEntry.ContextUnavailable)
        };

        foreach (var (request, expected) in cases)
        {
            var (api, sent) = Api(Success(Completed(First, 1)));
            var state = new SocialDiscoveryState(api);

            SocialDiscoveryState.EntryFor(request).ShouldBe(expected);

            var view = state.View(request);
            view.Entry.ShouldBe(expected);
            view.EntryExplanation.ShouldBe(SocialDiscoveryMessages.Entry(expected));
            view.EntryExplanation.ShouldNotBeNullOrWhiteSpace();
            view.CanStart.ShouldBeFalse();

            // Unavailable is never presented as absent.
            view.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.NotChecked);
            ShouldClaimNoAbsence(view);

            (await state.StartAsync(request)).ShouldBeFalse();
            sent.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task SocialDiscoveryState_ExplicitStart_UsesOriginalSearchRankAndLiveWebsiteOnly()
    {
        var (api, sent) = Api(Success(Completed(First, 2)));
        var state = new SocialDiscoveryState(api);

        // Drawing the panel sends nothing: discovery runs only when asked.
        state.View(Request(2)).CanStart.ShouldBeTrue();
        state.View(Request(2)).ActionLabel.ShouldBe(SocialDiscoveryMessages.DiscoverLabel);
        sent.ShouldBeEmpty();

        // Rank 2 is drawn third in the live response; its original rank and own website are sent.
        (await state.StartAsync(Request(2))).ShouldBeTrue();

        var only = sent.ShouldHaveSingleItem();
        only.SearchId.ShouldBe(First);
        only.Rank.ShouldBe(2);
        only.Command.Id.ShouldBe(First);
        only.Command.Rank.ShouldBe(2);
        only.Command.WebsiteUrl.ShouldBe("https://bakery2.example");

        state.View(Request(2)).Phase.ShouldBe(SocialDiscoveryPhase.Completed);
        state.View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
    }

    [Fact]
    public async Task SocialDiscoveryState_DuplicateOrSecondBusinessStart_AllowsOnlyOneInFlight()
    {
        var answer = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, sent) = Api(() => answer.Task, () => Task.FromResult(Success(Completed(First, 2))));
        var state = new SocialDiscoveryState(api);

        var first = state.StartAsync(Request(1));
        state.IsBusy.ShouldBeTrue();

        // The same business again, or another business of the Search, sends nothing while it runs.
        (await state.StartAsync(Request(1))).ShouldBeFalse();
        (await state.StartAsync(Request(2))).ShouldBeFalse();
        sent.Count.ShouldBe(1);

        state.View(Request(1)).IsBusy.ShouldBeTrue();
        state.View(Request(1)).CanStart.ShouldBeFalse();
        state.View(Request(2)).IsBusy.ShouldBeFalse();
        state.View(Request(2)).CanStart.ShouldBeFalse();

        answer.SetResult(Success(Completed(First, 1)));
        (await first).ShouldBeTrue();
        state.IsBusy.ShouldBeFalse();

        // Settled: an explicit start for another business is a new request.
        (await state.StartAsync(Request(2))).ShouldBeTrue();
        sent.Count.ShouldBe(2);
        sent[1].Rank.ShouldBe(2);
    }

    [Fact]
    public async Task SocialDiscoveryState_CompletedFailedOrNotChecked_MapsAllPlatformsWithoutAbsenceClaims()
    {
        // Given out of order: shown in LG-014's order, all four.
        var completed = await Answered(Success(Completed(
            First, 1,
            NotFound(SocialPlatform.YouTube),
            Found(SocialPlatform.LinkedIn, "https://linkedin.com/company/bakery"),
            NotFound(SocialPlatform.Facebook),
            Found(SocialPlatform.Instagram, "https://instagram.com/bakery"))));

        completed.Phase.ShouldBe(SocialDiscoveryPhase.Completed);
        completed.Platforms.Select(platform => platform.Platform).ShouldBe(Order);
        completed.Platforms.Select(platform => platform.State).ShouldBe(
            [SocialPlatformState.Found, SocialPlatformState.NotFound, SocialPlatformState.Found, SocialPlatformState.NotFound]);
        completed.Platforms[1].StatusText.ShouldBe("No link found on the checked homepage");
        completed.Platforms[0].StatusText.ShouldBe("Link found - not verified");
        completed.Platforms[0].Candidates.ShouldHaveSingleItem().Href.ShouldBe("https://instagram.com/bakery");
        completed.InspectedHomepage.ShouldBe("https://bakery1.example/");
        completed.CheckedAt.ShouldNotBeNull();
        completed.Explanation.ShouldBe(SocialDiscoveryMessages.AssociationNote);
        ShouldClaimNoAbsence(completed);

        var failed = await Answered(Success(Uniform(First, 1, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.Timeout, SocialCheckStatus.Failed)));
        failed.Phase.ShouldBe(SocialDiscoveryPhase.Failed);
        failed.Platforms.Select(platform => platform.Platform).ShouldBe(Order);
        failed.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.Failed && platform.Candidates.Count == 0);
        failed.Explanation.ShouldBe(SocialDiscoveryMessages.Reason(SocialDiscoveryReason.Timeout));
        failed.InspectedHomepage.ShouldBeNull();
        failed.CheckedAt.ShouldBeNull();
        ShouldClaimNoAbsence(failed);

        foreach (var reason in new[]
        {
            SocialDiscoveryReason.MissingWebsite, SocialDiscoveryReason.FeatureDisabled, SocialDiscoveryReason.OriginNotAllowed,
            SocialDiscoveryReason.RobotsDenied, SocialDiscoveryReason.UnsupportedRobots
        })
        {
            var skipped = await Answered(Success(Uniform(First, 1, SocialDiscoveryOutcome.NotChecked, reason, SocialCheckStatus.NotChecked)));
            skipped.Phase.ShouldBe(SocialDiscoveryPhase.Skipped);
            skipped.Platforms.Select(platform => platform.Platform).ShouldBe(Order);
            skipped.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.NotChecked);
            skipped.Explanation.ShouldBe(SocialDiscoveryMessages.Reason(reason));
            ShouldClaimNoAbsence(skipped);
        }

        // Each typed reason has its own words.
        Enum.GetValues<SocialDiscoveryReason>().Where(reason => reason != SocialDiscoveryReason.None)
            .Select(SocialDiscoveryMessages.Reason).Distinct().Count().ShouldBe(Enum.GetValues<SocialDiscoveryReason>().Length - 1);
    }

    [Fact]
    public async Task SocialDiscoveryState_UnknownOutcomeOrPlatform_UsesUnavailableState()
    {
        var unreadable = new[]
        {
            Completed(First, 1) with { Outcome = (SocialDiscoveryOutcome)99 },
            Completed(First, 1) with { Reason = (SocialDiscoveryReason)99 },
            Completed(First, 1) with { Platforms = [.. Completed(First, 1).Platforms, NotFound((SocialPlatform)9)] },
            Completed(First, 1) with { Platforms = [new SocialPlatformCheckDto(SocialPlatform.Instagram, (SocialCheckStatus)42, [], false)] },
            Completed(First, 1) with { Platforms = [NotFound(SocialPlatform.Facebook), NotFound(SocialPlatform.Facebook)] },
            Completed(First, 1) with { Platforms = null! },
            Completed(First, 1) with { Reason = SocialDiscoveryReason.Timeout },
            Completed(First, 1) with { WebsiteAssociationVerified = true },
            Completed(First, 1) with { Rank = 2 },
            Completed(Second, 1),
            Uniform(First, 1, SocialDiscoveryOutcome.NotChecked, SocialDiscoveryReason.None, SocialCheckStatus.NotChecked),
            Uniform(First, 1, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.RobotsDenied, SocialCheckStatus.Failed)
        };

        foreach (var discovery in unreadable)
        {
            var view = await Answered(Success(discovery));
            view.Phase.ShouldBe(SocialDiscoveryPhase.Unavailable);
            view.Platforms.Select(platform => platform.Platform).ShouldBe(Order);
            view.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.Unavailable && platform.Candidates.Count == 0);
            view.Explanation.ShouldBe(SocialDiscoveryMessages.ResponseUnavailable);
            ShouldClaimNoAbsence(view);
        }

        // A success without a body is no absence either.
        (await Answered(Result<SocialDiscoveryDto>.Success())).Phase.ShouldBe(SocialDiscoveryPhase.Unavailable);

        // A platform left out, a service Pending, a found check without links or a not-found one
        // with links: that platform is unavailable, the readable ones stay.
        var partial = await Answered(Success(Completed(
            First, 1,
            Found(SocialPlatform.Instagram),
            new SocialPlatformCheckDto(SocialPlatform.Facebook, SocialCheckStatus.Pending, [], false),
            NotFound(SocialPlatform.LinkedIn) with { Candidates = [new SocialLinkCandidateDto("https://linkedin.com/company/x", SocialLinkConfidence.Unverified)] })));

        partial.Phase.ShouldBe(SocialDiscoveryPhase.Completed);
        partial.Platforms.Select(platform => platform.State).ShouldAllBe(state => state == SocialPlatformState.Unavailable);
        partial.Platforms.ShouldAllBe(platform => platform.StatusText == SocialDiscoveryMessages.StatusUnavailable);
    }

    [Fact]
    public async Task SocialDiscoveryState_RowClosedOrChanged_CancelsAndIgnoresLateGeneration()
    {
        var late = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var honoured = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, sent) = Api(() => late.Task, () => honoured.Task);
        var state = new SocialDiscoveryState(api);

        var attempt = state.StartAsync(Request(1));

        // Another row closing leaves this one running.
        state.RowClosed(2);
        state.View(Request(1)).IsBusy.ShouldBeTrue();
        sent[0].Token.IsCancellationRequested.ShouldBeFalse();

        // Its own row closing cancels it and returns it to Not checked, without claiming nothing was fetched.
        state.RowClosed(1);
        sent[0].Token.IsCancellationRequested.ShouldBeTrue();
        state.IsBusy.ShouldBeFalse();

        var closed = state.View(Request(1));
        closed.Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
        closed.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.NotChecked);
        closed.Explanation.ShouldBe(SocialDiscoveryMessages.Cancelled);
        closed.CanStart.ShouldBeTrue();

        // The answer that arrives late is dropped.
        late.SetResult(Success(Completed(First, 1)));
        (await attempt).ShouldBeFalse();
        state.View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);

        // Cancel from the panel does the same, also when the client honours the cancellation.
        var second = state.StartAsync(Request(1));
        state.Cancel(1);
        honoured.SetCanceled(TestContext.Current.CancellationToken);
        (await second).ShouldBeFalse();
        state.View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
        sent.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SocialDiscoveryState_CompletedRowReopenedWithinSearch_KeepsOnlyTransientObservation()
    {
        var pending = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, sent) = Api(
            () => Task.FromResult(Success(Completed(First, 1))),
            () => pending.Task);
        var state = new SocialDiscoveryState(api);

        await state.StartAsync(Request(1));

        // Closing and reopening the row keeps the completed observation and sends nothing.
        state.RowClosed(1);
        var reopened = state.View(Request(1));
        reopened.Phase.ShouldBe(SocialDiscoveryPhase.Completed);
        reopened.ActionLabel.ShouldBe(SocialDiscoveryMessages.RetryLabel);
        sent.Count.ShouldBe(1);

        // A new explicit attempt replaces it: pending shows nothing of the old one.
        var again = state.StartAsync(Request(1));
        var checking = state.View(Request(1));
        checking.Phase.ShouldBe(SocialDiscoveryPhase.Pending);
        checking.Platforms.ShouldAllBe(platform => platform.State == SocialPlatformState.Pending && platform.Candidates.Count == 0);

        pending.SetResult(Success(Uniform(First, 1, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.FetchFailed, SocialCheckStatus.Failed)));
        await again;
        var replaced = state.View(Request(1));
        replaced.Phase.ShouldBe(SocialDiscoveryPhase.Failed);
        replaced.Platforms.SelectMany(platform => platform.Candidates).ShouldBeEmpty();

        // Held in this instance's memory only: a reloaded page starts with nothing.
        new SocialDiscoveryState(api).View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
    }

    [Fact]
    public async Task SocialDiscoveryState_DepartureSwitchReloadOrPermissionLoss_ClearsEveryObservation()
    {
        async Task<SocialDiscoveryState> Observed()
        {
            var (api, _) = Api(() => Task.FromResult(Success(Completed(First, 1))), () => Task.FromResult(Success(Completed(First, 2))));
            var state = new SocialDiscoveryState(api);
            await state.StartAsync(Request(1));
            await state.StartAsync(Request(2));
            state.View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.Completed);
            return state;
        }

        void ShouldHoldNothing(SocialDiscoveryState state)
        {
            foreach (var rank in new[] { 1, 2 })
            {
                var view = state.View(Request(rank));
                view.Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
                view.Platforms.SelectMany(platform => platform.Candidates).ShouldBeEmpty();
            }
        }

        // Leaving Search detail, a sign-out.
        var left = await Observed();
        left.Clear();
        ShouldHoldNothing(left);

        // An organization switch.
        var switched = await Observed();
        switched.View(Request(1, Live(organizationId: AcmeNetherlands), AcmeNetherlands)).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
        ShouldHoldNothing(switched);

        // A new run of the same search, or another search.
        var rerun = await Observed();
        rerun.View(Request(1, Live(generation: 2))).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
        ShouldHoldNothing(rerun);
        var another = await Observed();
        another.View(Request(1, Live(Second))).Phase.ShouldBe(SocialDiscoveryPhase.NotChecked);
        ShouldHoldNothing(another);

        // A lost grant: restoring it brings nothing back.
        var revoked = await Observed();
        revoked.View(Request(1) with { Grants = AllGrants with { SearchWrite = false } });
        ShouldHoldNothing(revoked);

        // The view's live response is gone.
        var gone = await Observed();
        gone.View(Request(1) with { Live = null });
        ShouldHoldNothing(gone);

        // A reload: a new instance.
        var (reloadApi, _) = Api(Success(Completed(First, 1)));
        ShouldHoldNothing(new SocialDiscoveryState(reloadApi));

        // Cleared while a request runs: it is cancelled and its answer dropped.
        var late = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (pendingApi, sent) = Api(() => late.Task);
        var pending = new SocialDiscoveryState(pendingApi);
        var attempt = pending.StartAsync(Request(1));
        pending.Clear();
        sent[0].Token.IsCancellationRequested.ShouldBeTrue();
        late.SetResult(Success(Completed(First, 1)));
        (await attempt).ShouldBeFalse();
        ShouldHoldNothing(pending);
    }

    [Fact]
    public async Task SocialDiscoveryState_AuthFailureUnknownTransportOrAdmissionLimit_DoesNotReplayPost()
    {
        var cases = new (Func<Task<Result<SocialDiscoveryDto>>> Answer, SocialDiscoveryPhase Phase, SearchRecovery Recovery, string Explanation)[]
        {
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("Unauthorized.", HttpStatusCode.Unauthorized)),
                SocialDiscoveryPhase.Refused, SearchRecovery.RefreshSession, SocialDiscoveryMessages.SessionEnded),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("Search 123 belongs elsewhere.", HttpStatusCode.Forbidden)),
                SocialDiscoveryPhase.Refused, SearchRecovery.RefreshPermissions, SocialDiscoveryMessages.Refused),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("Rank 7 is not in search 123.", HttpStatusCode.NotFound)),
                SocialDiscoveryPhase.Refused, SearchRecovery.None, SocialDiscoveryMessages.Refused),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("WebsiteUrl is too long.", HttpStatusCode.BadRequest)),
                SocialDiscoveryPhase.Refused, SearchRecovery.None, "WebsiteUrl is too long."),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("Too many discoveries; try again later.", HttpStatusCode.Conflict)),
                SocialDiscoveryPhase.Refused, SearchRecovery.Retry, "Too many discoveries; try again later."),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure(" ", HttpStatusCode.Conflict)),
                SocialDiscoveryPhase.Refused, SearchRecovery.Retry, SocialDiscoveryMessages.AdmissionLimit),
            (() => Task.FromResult(Result<SocialDiscoveryDto>.Failure("Boom.")),
                SocialDiscoveryPhase.OutcomeUnknown, SearchRecovery.Retry, SocialDiscoveryMessages.OutcomeUnknown),
            (() => Task.FromException<Result<SocialDiscoveryDto>>(new HttpRequestException("The network is down.")),
                SocialDiscoveryPhase.OutcomeUnknown, SearchRecovery.Retry, SocialDiscoveryMessages.OutcomeUnknown),
            (() => Task.FromException<Result<SocialDiscoveryDto>>(new TaskCanceledException("The request timed out.")),
                SocialDiscoveryPhase.OutcomeUnknown, SearchRecovery.Retry, SocialDiscoveryMessages.OutcomeUnknown),
            (() => Task.FromResult<Result<SocialDiscoveryDto>>(null!),
                SocialDiscoveryPhase.OutcomeUnknown, SearchRecovery.Retry, SocialDiscoveryMessages.OutcomeUnknown)
        };

        foreach (var (answer, phase, recovery, explanation) in cases)
        {
            var (api, sent) = Api(answer);
            var state = new SocialDiscoveryState(api);

            (await state.StartAsync(Request(1))).ShouldBeTrue();

            var view = state.View(Request(1));
            view.Phase.ShouldBe(phase);
            view.Recovery.ShouldBe(recovery);
            view.Explanation.ShouldBe(explanation);
            view.Platforms.ShouldNotContain(platform => platform.State == SocialPlatformState.NotFound);

            // Redrawing, an auth refresh or a context reload in the same Search never resends it.
            state.View(Request(1));
            state.View(Request(1));
            sent.Count.ShouldBe(1);
            api.ReceivedCalls().Count().ShouldBe(1);
        }
    }

    [Fact]
    public async Task SocialDiscoveryState_ExplicitRetry_RequiresCurrentEntryConditionsAndFreshGeneration()
    {
        var stale = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, sent) = Api(
            () => Task.FromException<Result<SocialDiscoveryDto>>(new HttpRequestException("The network is down.")),
            () => stale.Task,
            () => Task.FromResult(Success(Completed(First, 1))));
        var state = new SocialDiscoveryState(api);

        await state.StartAsync(Request(1));
        var unknown = state.View(Request(1));
        unknown.Phase.ShouldBe(SocialDiscoveryPhase.OutcomeUnknown);
        unknown.ActionLabel.ShouldBe(SocialDiscoveryMessages.RetryLabel);
        unknown.CanStart.ShouldBeTrue();

        // Retry is offered only while every entry condition still holds.
        var disabled = Request(1) with { CanDiscover = false };
        state.View(disabled).CanStart.ShouldBeFalse();
        (await state.StartAsync(disabled)).ShouldBeFalse();
        var unsafeWebsite = Request(1, LiveWith(First, Acme, 1, Business(1, website: "http://bakery1.example")));
        (await state.StartAsync(unsafeWebsite)).ShouldBeFalse();
        sent.Count.ShouldBe(1);

        // An explicit retry is a new request with its own cancellation; an older attempt's answer cannot land.
        var retried = state.StartAsync(Request(1));
        sent.Count.ShouldBe(2);
        sent[1].Token.ShouldNotBe(sent[0].Token);
        state.Cancel(1);

        var fresh = state.StartAsync(Request(1));
        stale.SetResult(Success(Uniform(First, 1, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.Timeout, SocialCheckStatus.Failed)));
        (await retried).ShouldBeFalse();
        (await fresh).ShouldBeTrue();

        sent.Count.ShouldBe(3);
        state.View(Request(1)).Phase.ShouldBe(SocialDiscoveryPhase.Completed);
    }

    [Fact]
    public async Task SocialDiscoveryState_AllOutcomeStates_LeavesReferenceSaveIndependent()
    {
        var stored = Stored(First, Acme);
        var entry = new LeadSaveEntry(ShowsSingleSave: true, ShowsSelection: true);
        var expected = LeadPresentation.SaveOnePath(First, 1);

        var pending = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (pendingApi, _) = Api(() => pending.Task);
        var pendingState = new SocialDiscoveryState(pendingApi);
        var views = new List<SocialDiscoveryView> { pendingState.View(Request(1)) };
        var running = pendingState.StartAsync(Request(1));
        views.Add(pendingState.View(Request(1)));

        views.Add(await Answered(Success(Completed(First, 1))));
        views.Add(await Answered(Success(Uniform(First, 1, SocialDiscoveryOutcome.Failed, SocialDiscoveryReason.ParseFailed, SocialCheckStatus.Failed))));
        views.Add(await Answered(Success(Uniform(First, 1, SocialDiscoveryOutcome.NotChecked, SocialDiscoveryReason.OriginNotAllowed, SocialCheckStatus.NotChecked))));
        views.Add(await Answered(Success(Completed(First, 1) with { Outcome = (SocialDiscoveryOutcome)99 })));
        views.Add(await Answered(Result<SocialDiscoveryDto>.Failure("Unauthorized.", HttpStatusCode.Unauthorized)));
        views.Add(await Answered(Result<SocialDiscoveryDto>.Failure("Boom.")));

        // Discovery not offered at all: still saveable.
        views.Add(new SocialDiscoveryState(pendingApi).View(Request(1) with { CanDiscover = false }));

        views.Select(view => view.Phase).Distinct().Count().ShouldBeGreaterThanOrEqualTo(7);
        foreach (var view in views)
        {
            var details = BusinessResultDetailsPresentation.For(Business(1), First, stored, entry, view.Status).ShouldNotBeNull();

            // The save is the same Search ID and rank, carrying nothing of the discovery.
            details.SavePath.ShouldBe(expected);
        }

        typeof(SocialDiscoveryView).GetProperties().ShouldNotContain(property => property.Name.Contains("Save", StringComparison.Ordinal));

        pending.SetResult(Success(Completed(First, 1)));
        await running;
    }

    [Fact]
    public async Task SocialDiscoveryState_PresentationUpdates_ExposesTextStatusWithoutNavigationOrStorage()
    {
        // The Search client is all it depends on: no storage, navigation, logger or JS.
        typeof(SocialDiscoveryState).GetConstructors().ShouldHaveSingleItem()
            .GetParameters().Select(parameter => parameter.ParameterType).ShouldBe([typeof(ISearchApi)]);
        typeof(SocialDiscoveryState).GetMethod(nameof(SocialDiscoveryState.StartAsync))!.ReturnType.ShouldBe(typeof(Task<bool>));

        var answer = new TaskCompletionSource<Result<SocialDiscoveryDto>>();
        var (api, _) = Api(() => answer.Task);
        var state = new SocialDiscoveryState(api);

        var views = new List<SocialDiscoveryView> { state.View(Request(1)) };
        var attempt = state.StartAsync(Request(1));

        var checking = state.View(Request(1));
        checking.Status.ShouldBe(SocialDiscoveryMessages.CheckingHomepage);
        checking.Explanation.ShouldBe(SocialDiscoveryMessages.ScopeNote);
        checking.CanCancel.ShouldBeTrue();
        views.Add(checking);

        answer.SetResult(Success(Completed(First, 1)));
        await attempt;
        var done = state.View(Request(1));
        done.Status.ShouldBe(SocialDiscoveryMessages.CompletedAnnouncement);
        done.CanCancel.ShouldBeFalse();
        views.Add(done);

        // Every status is words, every platform is named: nothing is an icon alone.
        foreach (var view in views)
        {
            view.Status.ShouldNotBeNullOrWhiteSpace();
            view.ActionLabel.ShouldNotBeNullOrWhiteSpace();
            view.Platforms.Count.ShouldBe(4);
            view.Platforms.ShouldAllBe(platform => !string.IsNullOrWhiteSpace(platform.Name) && !string.IsNullOrWhiteSpace(platform.StatusText));
        }

        // The panel's ids do not change with the state, so focus stays where it was.
        SocialDiscoveryState.PanelId(1).ShouldBe("social-discovery-1");
        SocialDiscoveryState.StatusId(1).ShouldBe("social-discovery-status-1");
        SocialDiscoveryState.PanelId(2).ShouldNotBe(SocialDiscoveryState.PanelId(1));

        // A found link opens only in a new tab, without this page's address.
        var link = done.Platforms[0].Candidates.ShouldHaveSingleItem();
        link.IsExternal.ShouldBeTrue();
        link.AccessibleName.ShouldContain("not verified");
        link.AccessibleName.ShouldContain(SearchMessages.OpensInNewTab);

        // Only the one discovery reached the client: no other request, nothing stored elsewhere.
        api.ReceivedCalls().Select(call => call.GetMethodInfo().Name).ShouldBe([nameof(ISearchApi.DiscoverSocialProfilesAsync)]);
    }
}
