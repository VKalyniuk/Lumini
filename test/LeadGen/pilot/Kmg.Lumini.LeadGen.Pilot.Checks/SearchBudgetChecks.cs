using System.Diagnostics;
using System.Text.Json;
using static Kmg.Lumini.LeadGen.Pilot.Checks.AuthorizationFixture;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>
/// The named timeouts of a budgets phase (spec LG-040, Contracts): how long one request may take to
/// settle, how long the runner observes a source call after it began or a request ended (the
/// observation bound), and how long the whole phase may take once its sessions exist. Nothing here
/// is a production latency or a performance threshold.
/// </summary>
/// <remarks>
/// No override is offered: start.ps1 passes none and the AppHost strips inherited <c>PilotChecks</c>
/// settings. <see cref="Validate"/> still refuses a nonpositive or unbounded value and a suite whose
/// phases could take longer than <see cref="SuiteCap"/> together.
/// </remarks>
internal sealed record BudgetTimeouts(TimeSpan Request, TimeSpan Observation, TimeSpan Phase)
{
    /// <summary>30 seconds a request, the five-second observation bound, three minutes a phase.</summary>
    public static readonly BudgetTimeouts Default = new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(3));

    /// <summary>The longest all phases of the suite may take together.</summary>
    public static readonly TimeSpan SuiteCap = TimeSpan.FromMinutes(10);

    /// <exception cref="InvalidOperationException">A timeout is nonpositive, out of order or over the suite's cap; the message names it.</exception>
    public void Validate(int phases)
    {
        if (Request <= TimeSpan.Zero || Observation <= TimeSpan.Zero || Phase <= TimeSpan.Zero)
        {
            throw new InvalidOperationException("Every budgets timeout must be greater than zero.");
        }

        if (Observation > Request || Request > Phase)
        {
            throw new InvalidOperationException("The budgets observation bound must not exceed the request timeout, nor that the phase timeout.");
        }

        if (Phase * phases > SuiteCap)
        {
            throw new InvalidOperationException($"The budgets phases together must not exceed {SuiteCap.TotalMinutes:0} minutes.");
        }
    }
}

/// <summary>
/// The budgets suite (spec LG-040, R1 to R5): the real RunSearch handler of LeadGenSearch behind the real
/// LeadGen BFF enforces the result cap, the source request cap and the deadline, and a disconnected
/// caller's search stops without being replayed. Only the external source port is scripted; the
/// pilot host's call observer (spec LG-038) counts each test call's source invocations by the call id
/// its synthetic query carries, and the run's database is read read-only. Each case reports booleans
/// and counts only, never a query, call id or token.
/// </summary>
/// <remarks>
/// Phase <c>budgets-caps</c> (the default bounds pinned: 60 results, 3 source requests, two minutes):
/// the three-page, duplicate-page and early-failure searches, then the disconnected caller.
/// Phase <c>budgets-deadline</c> (a one-second deadline): the delayed source. Phase
/// <c>budgets-workload</c>: ten sequential, then four concurrent three-page searches. Each phase's
/// allowances are exactly its demand, and each ends with the provider evidence case. A case passes
/// only when every phase declaring it passed.
/// </remarks>
internal static class SearchBudgetChecks
{
    public const string CapsPhase = "budgets-caps";
    public const string DeadlinePhase = "budgets-deadline";
    public const string WorkloadPhase = "budgets-workload";

    public const string PagesCase = "Budgets_ThreeSyntheticPages_RespectResultAndRequestCaps";
    public const string DuplicatesCase = "Budgets_DuplicatePagesAndFailure_KeepOwningSpecOutcomes";
    public const string DeadlineCase = "Budgets_DeadlineAndDisconnect_StopWithoutReplay";
    public const string WorkloadCase = "Budgets_BoundedSequentialAndConcurrentRuns_CompleteWithinHarnessLimits";
    public const string ProviderCase = "Budgets_RealProviderEvidence_IsNotClaimed";

    public static readonly IReadOnlyList<string> Phases = [CapsPhase, DeadlinePhase, WorkloadPhase];

    // The bounds the pilot host pins for every budgets phase, and the source's page size.
    private const int MaxResults = 60;
    private const int MaxSourceRequests = 3;
    private const int PageSize = 20;

    /// <summary>The deadline the pilot host sets for <see cref="DeadlinePhase"/>.</summary>
    private static readonly TimeSpan ShortDeadline = TimeSpan.FromSeconds(1);

    private const int SequentialRuns = 10;
    private const int ConcurrentRuns = 4;

    // The pilot host's budget scripts (ScriptedBusinessSource).
    private const string PagesScript = "pilot-budget-pages";
    private const string DuplicatesScript = "pilot-budget-duplicates";
    private const string FailureScript = "pilot-budget-fail";
    private const string DelayScript = "pilot-budget-delay";

    // The stored values of the Search status and incomplete reason.
    private const int CompletedStatus = 0;
    private const int PartialStatus = 1;
    private const int FailedStatus = 2;
    private const int NoReason = 0;
    private const int TimeoutReason = 1;
    private const int SourceUnavailableReason = 2;

    /// <summary>The fixture's Search and Lead writer of organization <c>a</c>.</summary>
    private const string Writer = "combined-write";

    private const string SyntheticScenario = "synthetic-enabled";

    /// <summary>How often the runner rereads the observer summary while it waits.</summary>
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    public static async Task<IReadOnlyList<CaseResult>> RunAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var phaseName = settings.Phase?.Name;
        if (phaseName is not (CapsPhase or DeadlinePhase or WorkloadPhase))
        {
            throw new InvalidOperationException($"The budgets suite runs one of its phases: {string.Join(", ", Phases)}.");
        }

        var timeouts = BudgetTimeouts.Default;
        timeouts.Validate(Phases.Count);

        using var leadGen = Client(settings.LeadGenBff);

        AuthorizationUser writer;
        IReadOnlyList<string> tokens;
        try
        {
            writer = QuotaChecks.ReadUser(settings, Writer, sensitive);

            // Every concurrent request gets a session of its own, signed in before the phase's clock starts.
            tokens = await QuotaChecks.SignInAsync(leadGen, writer, phaseName == WorkloadPhase ? ConcurrentRuns : 1, sensitive, cancellationToken);
        }
        catch (AuthorizationCheckException exception)
        {
            throw new InvalidOperationException($"The budgets phase could not be set up: {exception.Message}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            throw new InvalidOperationException($"The budgets phase could not be set up ({exception.GetType().Name}).");
        }

        using var phase = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        phase.CancelAfter(timeouts.Phase);
        var context = new BudgetContext(settings, leadGen, timeouts, writer.OrganizationId, phase.Token);

        var results = new List<CaseResult>();
        switch (phaseName)
        {
            case CapsPhase:
                results.Add(await CaseAsync(PagesCase, evidence => ThreePagesAsync(context, tokens[0], evidence), context, cancellationToken));
                results.Add(await CaseAsync(DuplicatesCase, evidence => DuplicatesAndFailureAsync(context, tokens[0], evidence), context, cancellationToken));
                results.Add(await CaseAsync(DeadlineCase, evidence => DisconnectAsync(context, tokens[0], evidence), context, cancellationToken));
                break;

            case DeadlinePhase:
                results.Add(await CaseAsync(DeadlineCase, evidence => DeadlineAsync(context, tokens[0], evidence), context, cancellationToken));
                break;

            default:
                results.Add(await CaseAsync(WorkloadCase, evidence => WorkloadAsync(context, tokens, evidence), context, cancellationToken));
                break;
        }

        results.Add(await CaseAsync(ProviderCase, evidence => ProviderEvidenceAsync(context, evidence), context, cancellationToken));
        return results;
    }

    /// <summary>
    /// R1 and R2: <c>pilot-budget-pages</c> offers four full pages of unique businesses, each naming a
    /// next page. The search reads three, keeps sixty unique results and completes; the observer
    /// counts three source calls of its call id, and the stored Search holds three source requests and
    /// sixty result rows of sixty place ids.
    /// </summary>
    private static async Task<bool> ThreePagesAsync(BudgetContext context, string token, CaseEvidence evidence)
    {
        var call = context.NewCall();
        var run = RunOf(await context.RunSearchAsync(token, PagesScript, call));
        var observed = await context.SettledAsync([call]);
        var stored = await context.StoredAsync(call);

        evidence.Count("maxResults", MaxResults)
            .Count("maxSourceRequests", MaxSourceRequests);
        var holds = Record(evidence, "pages", run, observed, call, stored);

        return holds
            && Is(run, "completed", "none", MaxResults)
            && run!.DistinctPlaces == MaxResults
            && Dispatched(observed, call, MaxSourceRequests)
            && Stored(stored, CompletedStatus, NoReason, MaxSourceRequests, MaxResults);
    }

    /// <summary>
    /// R1, keeping LG-005's and LG-023's outcomes: <c>pilot-budget-duplicates</c> repeats one page's
    /// twenty businesses on every page under a fresh token, so the search reaches its request cap with
    /// twenty unique results and completes; <c>pilot-budget-fail</c> answers one page, then fails, so
    /// the search stops partial, source unavailable, after two requests with that page's twenty.
    /// </summary>
    private static async Task<bool> DuplicatesAndFailureAsync(BudgetContext context, string token, CaseEvidence evidence)
    {
        var duplicateCall = context.NewCall();
        var duplicates = RunOf(await context.RunSearchAsync(token, DuplicatesScript, duplicateCall));
        var failureCall = context.NewCall();
        var failure = RunOf(await context.RunSearchAsync(token, FailureScript, failureCall));

        var observed = await context.SettledAsync([duplicateCall, failureCall]);
        var storedDuplicates = await context.StoredAsync(duplicateCall);
        var storedFailure = await context.StoredAsync(failureCall);

        var duplicatesHold = Record(evidence, "duplicates", duplicates, observed, duplicateCall, storedDuplicates);
        var failureHolds = Record(evidence, "failure", failure, observed, failureCall, storedFailure);

        return duplicatesHold
            && failureHolds
            && Is(duplicates, "completed", "none", PageSize)
            && duplicates!.DistinctPlaces == PageSize
            && Dispatched(observed, duplicateCall, MaxSourceRequests)
            && Stored(storedDuplicates, CompletedStatus, NoReason, MaxSourceRequests, PageSize)
            && Is(failure, "partial", "sourceUnavailable", PageSize)
            && Dispatched(observed, failureCall, 2)
            && Stored(storedFailure, PartialStatus, SourceUnavailableReason, 2, PageSize);
    }

    /// <summary>
    /// R2, the disconnected caller (phase <c>budgets-caps</c>, two-minute deadline): once the observer
    /// shows the delayed source call began, the runner drops the request. Within the observation bound
    /// the call is settled with its cancellation acknowledged, so the disconnect - not the deadline -
    /// stopped it; one source call only, and none more after a further observation window. A stored
    /// Search is never required; one, if any, holds no result and one source request.
    /// </summary>
    private static async Task<bool> DisconnectAsync(BudgetContext context, string token, CaseEvidence evidence)
    {
        var call = context.NewCall();
        using var disconnect = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        var request = context.SendUnboundedAsync(token, DelayScript, call, disconnect.Token);

        var begun = await context.BegunAsync(call, request);
        disconnect.Cancel();
        var answered = false;
        try
        {
            await request;
            answered = true;
        }
        catch (OperationCanceledException) when (disconnect.IsCancellationRequested)
        {
            // The caller went away; that is the case.
        }

        var started = Stopwatch.GetTimestamp();
        var observed = await context.SettledAsync([call]);
        var settleElapsed = Stopwatch.GetElapsedTime(started);
        var replay = await context.AfterWindowAsync(call, observed);
        var stored = await context.StoredAsync(call);

        var acknowledged = observed.Accepted && observed.Calls![call].CancellationAcknowledged;
        evidence.Flag("disconnectSourceCallBegun", begun)
            .Flag("disconnectAnsweredBeforeDrop", answered)
            .Flag("disconnectObserverSettled", observed.Accepted)
            .Count("disconnectSourceCalls", observed.Accepted ? observed.Calls![call].SourceCalls : 0)
            .Flag("disconnectCancellationAcknowledged", acknowledged)
            .Count("disconnectSettleElapsedMs", (long)settleElapsed.TotalMilliseconds)
            .Count("observationBoundMs", (long)context.Timeouts.Observation.TotalMilliseconds)
            .Count("configuredSearchTimeoutMs", (long)SearchTimeoutOf(context).TotalMilliseconds)
            .Flag("disconnectNoSourceCallAfterSettlement", replay)
            .Count("disconnectStoredSearches", stored.Count)
            .Count("disconnectStoredResults", stored.Sum(run => run.Results));

        return begun
            && !answered
            && Dispatched(observed, call, 1)
            && acknowledged
            && replay
            && stored.Count <= 1
            && stored.All(run => run.Results == 0 && run.SourceRequests == 1);
    }

    /// <summary>
    /// R3, the delayed source (phase <c>budgets-deadline</c>, one-second deadline): the search answers a
    /// successful Result of a failed Search stopped by its timeout, with no result, within the request
    /// timeout. The source call is settled with its cancellation acknowledged within the observation
    /// bound, was called once, and no source call follows after a further observation window; the
    /// stored Search holds the same outcome and one source request. The elapsed time is reported, not
    /// gated: it is not a production latency.
    /// </summary>
    private static async Task<bool> DeadlineAsync(BudgetContext context, string token, CaseEvidence evidence)
    {
        var call = context.NewCall();
        var started = Stopwatch.GetTimestamp();
        var run = RunOf(await context.RunSearchAsync(token, DelayScript, call));
        var elapsed = Stopwatch.GetElapsedTime(started);

        var observed = await context.SettledAsync([call]);
        var replay = await context.AfterWindowAsync(call, observed);
        var stored = await context.StoredAsync(call);

        var acknowledged = observed.Accepted && observed.Calls![call].CancellationAcknowledged;
        var holds = Record(evidence, "deadline", run, observed, call, stored);
        evidence.Flag("deadlineCancellationAcknowledged", acknowledged)
            .Flag("deadlineNoSourceCallAfterSettlement", replay)
            .Count("deadlineElapsedMs", (long)elapsed.TotalMilliseconds)
            .Count("configuredSearchTimeoutMs", (long)SearchTimeoutOf(context).TotalMilliseconds)
            .Count("observationBoundMs", (long)context.Timeouts.Observation.TotalMilliseconds);

        return holds
            && Is(run, "failed", "timeout", 0)
            && Dispatched(observed, call, 1)
            && acknowledged
            && replay
            && Stored(stored, FailedStatus, TimeoutReason, 1, 0);
    }

    /// <summary>
    /// R4: after a successful allowance read (the warm-up, excluded from every measurement), ten
    /// sequential three-page searches on one session, then four concurrent ones on four sessions
    /// behind one barrier. Each completes within its bounds - sixty unique results, three source calls
    /// observed for its call id, one stored completed Search of three requests and sixty rows. Elapsed
    /// times and the pilot host's peak working set are reported as diagnostics only; nothing is gated
    /// on them and they are not a load capacity.
    /// </summary>
    private static async Task<bool> WorkloadAsync(BudgetContext context, IReadOnlyList<string> tokens, CaseEvidence evidence)
    {
        var gate = await context.SendAsync(HttpMethod.Get, "/api/searches/allowance", tokens[0], null, "GET /api/searches/allowance");
        if (!gate.IsSuccessfulResult)
        {
            throw new AuthorizationCheckException("Setup failure: the phase's authenticated allowance read did not succeed.");
        }

        var before = await context.ObserveAsync([]);

        var sequential = new List<(Guid Call, RunAnswer? Run, TimeSpan Elapsed)>();
        var sequentialStarted = Stopwatch.GetTimestamp();
        for (var i = 0; i < SequentialRuns; i++)
        {
            var call = context.NewCall();
            var started = Stopwatch.GetTimestamp();
            var run = RunOf(await context.RunSearchAsync(tokens[0], PagesScript, call));
            sequential.Add((call, run, Stopwatch.GetElapsedTime(started)));
        }

        var sequentialElapsed = Stopwatch.GetElapsedTime(sequentialStarted);

        var concurrentCalls = tokens.Select(_ => context.NewCall()).ToList();
        var arrived = 0;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<(RunAnswer? Run, TimeSpan Elapsed)> IssueAsync(int index)
        {
            if (Interlocked.Increment(ref arrived) == tokens.Count)
            {
                release.SetResult();
            }

            await release.Task.WaitAsync(context.CancellationToken);
            var started = Stopwatch.GetTimestamp();
            var run = RunOf(await context.RunSearchAsync(tokens[index], PagesScript, concurrentCalls[index]));
            return (run, Stopwatch.GetElapsedTime(started));
        }

        var concurrentStarted = Stopwatch.GetTimestamp();
        var concurrent = await Task.WhenAll(tokens.Select((_, index) => Task.Run(() => IssueAsync(index))));
        var concurrentElapsed = Stopwatch.GetElapsedTime(concurrentStarted);

        var allCalls = sequential.Select(entry => entry.Call).Concat(concurrentCalls).ToList();
        var observed = await context.SettledAsync(allCalls);

        var withinBounds = 0;
        for (var i = 0; i < allCalls.Count; i++)
        {
            var run = i < SequentialRuns ? sequential[i].Run : concurrent[i - SequentialRuns].Run;
            var stored = await context.StoredAsync(allCalls[i]);
            withinBounds += Is(run, "completed", "none", MaxResults)
                && run!.DistinctPlaces == MaxResults
                && Dispatched(observed, allCalls[i], MaxSourceRequests)
                && !observed.Calls![allCalls[i]].CancellationAcknowledged
                && Stored(stored, CompletedStatus, NoReason, MaxSourceRequests, MaxResults)
                    ? 1
                    : 0;
        }

        var dispatches = observed.TotalSourceCalls - before.TotalSourceCalls;
        var expectedDispatches = (long)allCalls.Count * MaxSourceRequests;

        evidence.Count("sequentialRuns", SequentialRuns)
            .Count("concurrentRuns", ConcurrentRuns)
            .Count("runsWithinBounds", withinBounds)
            .Flag("observerAccepted", before.Accepted && observed.Accepted)
            .Count("sourceDispatches", dispatches)
            .Count("maxResults", MaxResults)
            .Count("maxSourceRequests", MaxSourceRequests)
            .Count("sequentialElapsedMsTotal", (long)sequentialElapsed.TotalMilliseconds)
            .Count("sequentialElapsedMsMax", (long)sequential.Max(entry => entry.Elapsed).TotalMilliseconds)
            .Count("concurrentElapsedMsWall", (long)concurrentElapsed.TotalMilliseconds)
            .Count("concurrentElapsedMsMax", (long)concurrent.Max(entry => entry.Elapsed).TotalMilliseconds)
            .Count("phaseTimeoutMs", (long)context.Timeouts.Phase.TotalMilliseconds)
            .Count("serviceWorkingSetPeakBeforeBytes", before.PeakWorkingSetBytes ?? -1)
            .Count("serviceWorkingSetPeakAfterBytes", observed.PeakWorkingSetBytes ?? -1);

        return before.Accepted
            && observed.Accepted
            && withinBounds == allCalls.Count
            && dispatches == expectedDispatches;
    }

    /// <summary>
    /// R5: what this phase proves is synthetic. The fixture runs in <c>synthetic-enabled</c>, where the
    /// pilot host refuses to start unless the source port is its scripted source; every source call the
    /// observer recorded belongs to a call this phase issued, and the source requests the quota reserved
    /// equal the source calls observed, so no request reached anything else. The provider's HTTP
    /// parser budgets (LG-021/022), real Google latency and load capacity are declared not proved.
    /// </summary>
    private static async Task<bool> ProviderEvidenceAsync(BudgetContext context, CaseEvidence evidence)
    {
        var issued = context.IssuedCalls;
        var observed = await context.SettledAsync(issued);
        var counters = await FixtureDatabase.QuotaCountersAsync(context.Settings.LeadGenSearchConnection, context.OrganizationId, context.CancellationToken);

        var synthetic = string.Equals(context.Settings.Environment.Scenario, SyntheticScenario, StringComparison.Ordinal);
        var unattributed = observed.Accepted ? observed.Calls!.Keys.Count(call => !issued.Contains(call)) : -1;

        evidence.Flag("syntheticScenario", synthetic)
            .Flag("observerAccepted", observed.Accepted)
            .Count("issuedCalls", issued.Count)
            .Count("unattributedSourceCalls", unattributed)
            .Count("sourceDispatches", observed.TotalSourceCalls)
            .Count("sourceRequestsReserved", counters.SourceRequests)
            .Flag("realProviderTrafficClaimed", false)
            .Flag("providerParserBudgetsClaimed", false)
            .Flag("productionLatencyClaimed", false)
            .Flag("loadCapacityClaimed", false);

        return synthetic
            && observed.Accepted
            && unattributed == 0
            && observed.TotalSourceCalls == counters.SourceRequests;
    }

    /// <summary>Records one run's answer, observation and stored rows under <paramref name="prefix"/>; true when each is present.</summary>
    private static bool Record(CaseEvidence evidence, string prefix, RunAnswer? run, ObserverAcceptance observed, Guid call, IReadOnlyList<StoredRun> stored)
    {
        evidence.Flag($"{prefix}Answered", run is not null)
            .Count($"{prefix}Results", run?.Results ?? -1)
            .Count($"{prefix}DistinctPlaces", run?.DistinctPlaces ?? -1)
            .Flag($"{prefix}ObserverAccepted", observed.Accepted)
            .Count($"{prefix}SourceCalls", observed.Accepted ? observed.Calls![call].SourceCalls : -1)
            .Count($"{prefix}StoredSearches", stored.Count)
            .Count($"{prefix}StoredSourceRequests", stored.Count == 1 ? stored[0].SourceRequests : -1)
            .Count($"{prefix}StoredResults", stored.Count == 1 ? stored[0].Results : -1);

        return run is not null && observed.Accepted && stored.Count == 1;
    }

    private static bool Is(RunAnswer? run, string status, string reason, int results) =>
        run is not null
        && string.Equals(run.Status, status, StringComparison.OrdinalIgnoreCase)
        && string.Equals(run.Reason, reason, StringComparison.OrdinalIgnoreCase)
        && run.Results == results;

    private static bool Dispatched(ObserverAcceptance observed, Guid call, int sourceCalls) =>
        observed.Accepted && observed.Calls!.TryGetValue(call, out var entry) && entry.SourceCalls == sourceCalls;

    private static bool Stored(IReadOnlyList<StoredRun> stored, int status, int reason, int sourceRequests, long results) =>
        stored.Count == 1
        && stored[0].Status == status
        && stored[0].Reason == reason
        && stored[0].SourceRequests == sourceRequests
        && stored[0].Results == results
        && stored[0].DistinctPlaces == results;

    private static TimeSpan SearchTimeoutOf(BudgetContext context) =>
        context.Settings.Phase?.Name == DeadlinePhase ? ShortDeadline : TimeSpan.FromMinutes(2);

    /// <summary>A successful run's answer: its status, reason and results, counted; or null.</summary>
    private static RunAnswer? RunOf(BffAnswer answer)
    {
        if (!answer.IsSuccessfulResult || answer.Data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var data = answer.Data;
        if (!data.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.String
            || !data.TryGetProperty("incompleteReason", out var reason) || reason.ValueKind != JsonValueKind.String
            || !data.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var places = results.EnumerateArray()
            .Select(result => result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("sourcePlaceId", out var place)
                && place.ValueKind == JsonValueKind.String
                    ? place.GetString()
                    : null)
            .ToList();

        return new RunAnswer(
            status.GetString()!,
            reason.GetString()!,
            places.Count,
            places.Where(place => place is not null).Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>Runs one case: Fail on any exception or timeout, with fixed text or the exception's type only.</summary>
    private static async Task<CaseResult> CaseAsync(
        string id,
        Func<CaseEvidence, Task<bool>> check,
        BudgetContext context,
        CancellationToken cancellationToken)
    {
        var evidence = new CaseEvidence();
        try
        {
            return await check(evidence)
                ? new CaseResult(id, CaseOutcome.Pass, evidence, string.Empty)
                : new CaseResult(id, CaseOutcome.Fail, evidence, "An assertion did not hold; see the evidence.");
        }
        catch (AuthorizationCheckException exception)
        {
            return new CaseResult(id, CaseOutcome.Fail, evidence, exception.Message);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && context.CancellationToken.IsCancellationRequested)
        {
            return new CaseResult(id, CaseOutcome.Fail, evidence,
                $"The phase did not complete within {context.Timeouts.Phase.TotalSeconds:0} seconds.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            return new CaseResult(id, CaseOutcome.Fail, evidence, $"The case failed with {exception.GetType().Name}.");
        }
    }

    /// <summary>A successful run's answer, counted: no query, id or business.</summary>
    private sealed record RunAnswer(string Status, string Reason, int Results, int DistinctPlaces);

    /// <summary>
    /// What every case of the phase shares: the run, the LeadGen BFF client, the timeouts, the writer's
    /// organization, the phase's token and the test calls the phase issued.
    /// </summary>
    private sealed class BudgetContext(
        ChecksSettings settings,
        HttpClient leadGen,
        BudgetTimeouts timeouts,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        private readonly Lock gate = new();
        private readonly List<Guid> issued = [];

        public ChecksSettings Settings => settings;

        public BudgetTimeouts Timeouts => timeouts;

        public Guid OrganizationId => organizationId;

        public CancellationToken CancellationToken => cancellationToken;

        /// <summary>Every test call this phase issued so far.</summary>
        public IReadOnlyList<Guid> IssuedCalls
        {
            get
            {
                lock (gate)
                {
                    return [.. issued];
                }
            }
        }

        /// <summary>A new test call id, recorded as issued.</summary>
        public Guid NewCall()
        {
            var call = Guid.NewGuid();
            lock (gate)
            {
                issued.Add(call);
            }

            return call;
        }

        /// <summary>
        /// One Search through the BFF, its query <c>&lt;script&gt; &lt;callId&gt;</c>, so the pilot
        /// host's observer counts its source calls by <paramref name="callId"/>; it must settle within
        /// the request timeout.
        /// </summary>
        public Task<BffAnswer> RunSearchAsync(string token, string script, Guid callId) =>
            SendAsync(HttpMethod.Post, "/api/searches", token, Search(script, callId), "POST /api/searches");

        /// <summary>The same Search, bounded only by <paramref name="disconnect"/>: the caller drops it.</summary>
        public Task<BffAnswer> SendUnboundedAsync(string token, string script, Guid callId, CancellationToken disconnect) =>
            AuthorizationFixture.SendAsync(leadGen, HttpMethod.Post, "/api/searches", Bearer(token), Search(script, callId), "POST /api/searches", disconnect);

        /// <summary>One request that must settle within <see cref="BudgetTimeouts.Request"/>, or the case fails.</summary>
        public async Task<BffAnswer> SendAsync(HttpMethod method, string path, string token, object? body, string route)
        {
            using var settle = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            settle.CancelAfter(timeouts.Request);
            try
            {
                return await AuthorizationFixture.SendAsync(leadGen, method, path, Bearer(token), body, route, settle.Token);
            }
            catch (OperationCanceledException) when (settle.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new AuthorizationCheckException($"{route} did not settle within {timeouts.Request.TotalSeconds:0} seconds.");
            }
        }

        /// <summary>
        /// Waits until a source invocation of <paramref name="callId"/> has begun, within the request
        /// timeout; false when it did not, or <paramref name="request"/> ended first.
        /// </summary>
        public async Task<bool> BegunAsync(Guid callId, Task request)
        {
            var deadline = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(deadline) < timeouts.Request)
            {
                if (ObserverSummary.Begun(await ReadSummaryAsync(), settings.RunId, settings.Phase!.Name, callId))
                {
                    return true;
                }

                if (request.IsCompleted)
                {
                    return false;
                }

                await Task.Delay(PollInterval, cancellationToken);
            }

            return false;
        }

        /// <summary>
        /// The observer summary once it is accepted with every call of <paramref name="required"/> present
        /// and settled, rereading it until the observation bound passes; the last refusal otherwise.
        /// </summary>
        public async Task<ObserverAcceptance> SettledAsync(IReadOnlyCollection<Guid> required)
        {
            var started = Stopwatch.GetTimestamp();
            while (true)
            {
                var observed = await ObserveAsync(required);
                if (observed.Accepted || Stopwatch.GetElapsedTime(started) >= timeouts.Observation)
                {
                    return observed;
                }

                await Task.Delay(PollInterval, cancellationToken);
            }
        }

        /// <summary>
        /// After one more observation window, whether <paramref name="callId"/> still has exactly the
        /// source calls it had when <paramref name="settled"/> was accepted and no other call began: no
        /// replay after settlement.
        /// </summary>
        public async Task<bool> AfterWindowAsync(Guid callId, ObserverAcceptance settled)
        {
            if (!settled.Accepted)
            {
                return false;
            }

            await Task.Delay(timeouts.Observation, cancellationToken);
            var later = await ObserveAsync([callId]);
            return later.Accepted
                && later.Calls![callId].SourceCalls == settled.Calls![callId].SourceCalls
                && later.TotalSourceCalls == settled.TotalSourceCalls;
        }

        /// <summary>The pilot host's observer summary of this run and phase, accepted only with every call in <paramref name="required"/>.</summary>
        public async Task<ObserverAcceptance> ObserveAsync(IReadOnlyCollection<Guid> required) =>
            ObserverSummary.Accept(await ReadSummaryAsync(), settings.RunId, settings.Phase!.Name, required);

        public Task<IReadOnlyList<StoredRun>> StoredAsync(Guid callId) =>
            FixtureDatabase.StoredRunsAsync(settings.LeadGenSearchConnection, organizationId, callId, cancellationToken);

        private async Task<string?> ReadSummaryAsync()
        {
            var path = settings.FilePath(ObserverSummary.FileName);
            try
            {
                return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : null;
            }
            catch (IOException)
            {
                // Replaced while it was read; the next read sees the whole new one.
                return null;
            }
        }

        private object Search(string script, Guid callId) => new
        {
            organizationId,
            query = $"{script} {callId:N}",
            location = "Budget checks",
        };
    }
}
