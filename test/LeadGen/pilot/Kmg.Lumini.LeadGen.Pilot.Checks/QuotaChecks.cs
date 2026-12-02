using System.Net;
using System.Text.Json;
using static Kmg.Lumini.LeadGen.Pilot.Checks.AuthorizationFixture;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>
/// The timeouts of a quota phase (spec LG-038, Contracts): how long one request may take to settle
/// and how long the whole phase may take once its sessions exist. A timeout fails the case; no
/// sleep stands in for a completion barrier.
/// </summary>
internal sealed record QuotaTimeouts(TimeSpan Request, TimeSpan Phase)
{
    public static readonly QuotaTimeouts Default = new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(120));
}

/// <summary>
/// A boundary phase and the period keys its one Search must be stored under (spec LG-038, Contracts,
/// *Phases and fixed clock*): literals from the spec's table, never computed with <c>SourceMonth.Of</c>.
/// </summary>
/// <param name="Phase">The phase's name; the pilot host fixes the service's clock at the phase's instant.</param>
/// <param name="Day">The expected UTC day of the organization's daily usage row.</param>
/// <param name="Month">The expected first day of the source's month (Los Angeles) of its monthly usage row.</param>
internal sealed record BoundaryKeys(string Phase, DateOnly Day, DateOnly Month);

/// <summary>
/// The quota suite (spec LG-038, R1 to R3 and R5): the real LeadGenSearch quota and handler behind the
/// real LeadGen BFF, one phase per run, each in a fresh fixture whose allowances the pilot host sets for
/// that phase. Only the external source port is scripted; the pilot host's call observer counts its
/// invocations per test call, and the run's database is read read-only. Each case reports booleans and
/// counts only, never a query, id or token.
/// </summary>
/// <remarks>
/// Phase <c>quota-daily</c> (daily allowance 3, source allowance far above demand): the fixture's
/// organization <c>a</c> takes the concurrent admissions (R1); organization <c>b</c> then takes the
/// failed source attempt and the allowance reads (R3), measured as deltas. Phase <c>quota-monthly</c>
/// (daily allowance above demand, source allowance 3): <c>a</c> and <c>b</c> share the source's
/// monthly ceiling (R2). Phases <c>quota-boundary-1..3</c> (both allowances above demand, the service's
/// clock fixed at one instant each): <c>a</c> runs one valid Search, and the keys it is stored under are
/// compared with <see cref="BoundaryPhases"/> (R4).
/// </remarks>
internal static class QuotaChecks
{
    public const string DailyPhase = "quota-daily";
    public const string MonthlyPhase = "quota-monthly";

    public const string DailyCase = "Quota_ConcurrentDailyAdmissions_NeverExceedThree";
    public const string FailedSourceCase = "Quota_FailedSourceAttempt_RemainsReserved";
    public const string AllowanceCase = "Quota_AllowanceReads_DoNotReserve";
    public const string MonthlyCase = "Quota_ConcurrentOrganizations_ShareMonthlyCeiling";
    public const string BoundaryCase = "Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys";

    /// <summary>
    /// The boundary phases in run order and their expected keys, from the spec's table: the instants
    /// 2026-01-31T23:59:59Z, 2026-02-01T00:00:00Z (Los Angeles 2026-01-31 16:00) and
    /// 2026-02-01T08:00:00Z (Los Angeles 2026-02-01 00:00), on each side of a UTC day and a source month.
    /// </summary>
    public static readonly IReadOnlyList<BoundaryKeys> BoundaryPhases =
    [
        new("quota-boundary-1", Day: new DateOnly(2026, 1, 31), Month: new DateOnly(2026, 1, 1)),
        new("quota-boundary-2", Day: new DateOnly(2026, 2, 1), Month: new DateOnly(2026, 1, 1)),
        new("quota-boundary-3", Day: new DateOnly(2026, 2, 1), Month: new DateOnly(2026, 2, 1)),
    ];

    /// <summary>The daily allowance the pilot host sets for <see cref="DailyPhase"/>.</summary>
    private const int DailyLimit = 3;

    /// <summary>The source's monthly allowance the pilot host sets for <see cref="MonthlyPhase"/>.</summary>
    private const int MonthlyLimit = 3;

    private const int ConcurrentRequests = 8;

    private const int AllowanceReads = 5;

    // The pilot host's scripts: one page of two businesses, and a source failure on the first page.
    private const string PageScript = "pilot-quota";
    private const string FailureScript = "pilot-quota-fail";

    // The stored values of the Search status (SearchStatus.Completed and Failed).
    private const int CompletedStatus = 0;
    private const int FailedStatus = 2;

    /// <summary>The fixture's Search and Lead writers of organizations <c>a</c> and <c>b</c>.</summary>
    private const string DailyUser = "combined-write";
    private const string OtherUser = "b-combined-write";

    private const string CredentialsFile = "credentials.json";

    public static async Task<IReadOnlyList<CaseResult>> RunAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var phaseName = settings.Phase?.Name;
        var boundary = BoundaryPhases.FirstOrDefault(known => string.Equals(known.Phase, phaseName, StringComparison.Ordinal));
        if (phaseName is not (DailyPhase or MonthlyPhase) && boundary is null)
        {
            throw new InvalidOperationException(
                $"The quota suite runs one of its phases: {DailyPhase}, {MonthlyPhase}, {string.Join(", ", BoundaryPhases.Select(known => known.Phase))}.");
        }

        var timeouts = QuotaTimeouts.Default;
        using var leadGen = Client(settings.LeadGenBff);

        // R1 takes every concurrent request on a; R2 splits them between a and b; R4 needs one session of a.
        var sessionsOfA = boundary is not null ? 1 : phaseName == DailyPhase ? ConcurrentRequests : ConcurrentRequests / 2;
        var sessionsOfB = boundary is not null ? 0 : phaseName == DailyPhase ? 1 : ConcurrentRequests - sessionsOfA;

        IReadOnlyList<string> tokensOfA;
        IReadOnlyList<string> tokensOfB;
        AuthorizationUser daily;
        AuthorizationUser other;
        try
        {
            daily = ReadUser(settings, DailyUser, sensitive);
            other = ReadUser(settings, OtherUser, sensitive);

            // Every concurrent request gets a session of its own, signed in before the phase's clock starts.
            tokensOfA = await SignInAsync(leadGen, daily, sessionsOfA, sensitive, cancellationToken);
            tokensOfB = await SignInAsync(leadGen, other, sessionsOfB, sensitive, cancellationToken);
        }
        catch (AuthorizationCheckException exception)
        {
            throw new InvalidOperationException($"The quota phase could not be set up: {exception.Message}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            throw new InvalidOperationException($"The quota phase could not be set up ({exception.GetType().Name}).");
        }

        using var phase = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        phase.CancelAfter(timeouts.Phase);
        var context = new QuotaContext(settings, leadGen, timeouts, phase.Token);

        if (boundary is not null)
        {
            return
            [
                await CaseAsync(BoundaryCase, evidence => BoundaryKeysAsync(context, boundary, daily.OrganizationId, tokensOfA[0], evidence), context, cancellationToken),
            ];
        }

        if (phaseName == MonthlyPhase)
        {
            // a and b alternate, so neither organization's requests all start first.
            var requests = Enumerable.Range(0, ConcurrentRequests)
                .Select(index => index % 2 == 0
                    ? new QuotaRequest(daily.OrganizationId, tokensOfA[index / 2])
                    : new QuotaRequest(other.OrganizationId, tokensOfB[index / 2]))
                .ToList();

            return
            [
                await CaseAsync(MonthlyCase, evidence => SharedMonthlyAsync(context, daily.OrganizationId, other.OrganizationId, requests, evidence), context, cancellationToken),
            ];
        }

        var requestsOfA = tokensOfA.Select(token => new QuotaRequest(daily.OrganizationId, token)).ToList();
        return
        [
            await CaseAsync(DailyCase, evidence => ConcurrentDailyAsync(context, daily.OrganizationId, requestsOfA, evidence), context, cancellationToken),
            await CaseAsync(FailedSourceCase, evidence => FailedSourceAsync(context, other.OrganizationId, tokensOfB[0], evidence), context, cancellationToken),
            await CaseAsync(AllowanceCase, evidence => AllowanceReadsAsync(context, other.OrganizationId, tokensOfB[0], evidence), context, cancellationToken),
        ];
    }

    /// <summary>
    /// R1: eight independently signed-in requests of organization <c>a</c> wait at one barrier, then
    /// run valid one-page Searches at once. Exactly three succeed, each with exactly one source call,
    /// and are stored completed; the other five answer HTTP 200 with a failed Result of status 409 and
    /// no data, and reach no source. The organization's daily usage is 3, the source's grew by 3.
    /// </summary>
    private static async Task<bool> ConcurrentDailyAsync(
        QuotaContext context,
        Guid organizationId,
        IReadOnlyList<QuotaRequest> requests,
        CaseEvidence evidence)
    {
        var before = await context.CountersAsync(organizationId);
        var observedBefore = await context.ObserveAsync([]);

        var (admitted, refused) = await ConcurrentSearchesAsync(context, requests, "Quota daily");

        var after = await context.CountersAsync(organizationId);
        var observed = await context.ObserveAsync([.. admitted.Select(call => call.CallId)]);
        var stored = await context.StoredAsync(organizationId, [.. admitted.Select(call => call.SearchId)], CompletedStatus);

        var admittedCalledOnce = observed.Accepted && admitted.All(call => observed.Calls![call.CallId].SourceCalls == 1);
        var refusedObserved = observed.Accepted ? refused.Count(observed.Calls!.ContainsKey) : refused.Count;
        var dispatches = observed.TotalSourceCalls - observedBefore.TotalSourceCalls;

        evidence.Count("requests", requests.Count)
            .Count("successfulResponses", admitted.Count)
            .Count("refused409WithoutData", refused.Count)
            .Count("otherAnswers", requests.Count - admitted.Count - refused.Count)
            .Flag("observerAccepted", observedBefore.Accepted && observed.Accepted)
            .Count("sourceDispatches", dispatches)
            .Flag("admittedCallsDispatchedOnce", admittedCalledOnce)
            .Count("refusedCallsDispatched", refusedObserved)
            .Count("persistedSuccessfulSearches", stored)
            .Count("searchRowsAdded", after.Searches - before.Searches)
            .Count("dailyReservedBefore", before.DailyReserved)
            .Count("dailyReservedAfter", after.DailyReserved)
            .Count("dailyUsagePeriods", after.DailyPeriods)
            .Count("sourceRequestsReserved", after.SourceRequests - before.SourceRequests);

        return admitted.Count == DailyLimit
            && refused.Count == ConcurrentRequests - DailyLimit
            && observedBefore.Accepted
            && observed.Accepted
            && admittedCalledOnce
            && refusedObserved == 0
            && dispatches == DailyLimit
            && stored == DailyLimit
            && after.Searches - before.Searches == DailyLimit
            && before.DailyReserved == 0
            && after.DailyReserved == DailyLimit
            && after.DailyPeriods == 1
            && after.SourceRequests - before.SourceRequests == DailyLimit;
    }

    /// <summary>
    /// R2: eight independently signed-in requests, four of organization <c>a</c> and four of
    /// <c>b</c>, wait at one barrier, then run valid one-page Searches at once against the source's
    /// monthly allowance of 3. Exactly three succeed, each with exactly one source call, and are stored
    /// completed; the other five answer HTTP 200 with a failed Result of status 409 and no data, and
    /// reach no source. The source has one usage row, of 3 requests; all eight daily reservations stay,
    /// with only three Searches stored.
    /// </summary>
    private static async Task<bool> SharedMonthlyAsync(
        QuotaContext context,
        Guid organizationA,
        Guid organizationB,
        IReadOnlyList<QuotaRequest> requests,
        CaseEvidence evidence)
    {
        var beforeA = await context.CountersAsync(organizationA);
        var beforeB = await context.CountersAsync(organizationB);
        var observedBefore = await context.ObserveAsync([]);

        var (admitted, refused) = await ConcurrentSearchesAsync(context, requests, "Quota monthly");

        var afterA = await context.CountersAsync(organizationA);
        var afterB = await context.CountersAsync(organizationB);
        var observed = await context.ObserveAsync([.. admitted.Select(call => call.CallId)]);
        var stored = 0L;
        foreach (var organizationId in new[] { organizationA, organizationB })
        {
            stored += await context.StoredAsync(
                organizationId,
                [.. admitted.Where(call => call.OrganizationId == organizationId).Select(call => call.SearchId)],
                CompletedStatus);
        }

        var admittedCalledOnce = observed.Accepted && admitted.All(call => observed.Calls![call.CallId].SourceCalls == 1);
        var refusedObserved = observed.Accepted ? refused.Count(observed.Calls!.ContainsKey) : refused.Count;
        var dispatches = observed.TotalSourceCalls - observedBefore.TotalSourceCalls;
        var dailyAddedA = afterA.DailyReserved - beforeA.DailyReserved;
        var dailyAddedB = afterB.DailyReserved - beforeB.DailyReserved;
        var searchRowsAdded = afterA.Searches - beforeA.Searches + afterB.Searches - beforeB.Searches;
        var requestsOfA = requests.Count(request => request.OrganizationId == organizationA);

        evidence.Count("requests", requests.Count)
            .Count("organizations", requests.Select(request => request.OrganizationId).Distinct().Count())
            .Count("successfulResponses", admitted.Count)
            .Count("refused409WithoutData", refused.Count)
            .Count("otherAnswers", requests.Count - admitted.Count - refused.Count)
            .Flag("observerAccepted", observedBefore.Accepted && observed.Accepted)
            .Count("sourceDispatches", dispatches)
            .Flag("admittedCallsDispatchedOnce", admittedCalledOnce)
            .Count("refusedCallsDispatched", refusedObserved)
            .Count("persistedSuccessfulSearches", stored)
            .Count("searchRowsAdded", searchRowsAdded)
            .Count("sourceRequestsBefore", beforeA.SourceRequests)
            .Count("sourceRequestsAfter", afterA.SourceRequests)
            .Count("sourceUsagePeriods", afterA.SourcePeriods)
            .Count("dailyReservedAddedA", dailyAddedA)
            .Count("dailyReservedAddedB", dailyAddedB);

        return admitted.Count == MonthlyLimit
            && refused.Count == ConcurrentRequests - MonthlyLimit
            && observedBefore.Accepted
            && observed.Accepted
            && admittedCalledOnce
            && refusedObserved == 0
            && dispatches == MonthlyLimit
            && stored == MonthlyLimit
            && searchRowsAdded == MonthlyLimit
            && beforeA.SourceRequests == 0
            && beforeA.SourcePeriods == 0
            && afterA.SourceRequests == MonthlyLimit
            && afterA.SourcePeriods == 1
            && dailyAddedA == requestsOfA
            && dailyAddedB == requests.Count - requestsOfA;
    }

    /// <summary>
    /// Runs <paramref name="requests"/> as valid one-page Searches at once: each waits at one barrier
    /// until all have arrived. Returns the admitted calls, completed with their Search, and the calls
    /// refused with a failed 409 Result and no data; any other answer is in neither.
    /// </summary>
    private static async Task<(IReadOnlyList<AdmittedCall> Admitted, IReadOnlyList<Guid> Refused)> ConcurrentSearchesAsync(
        QuotaContext context,
        IReadOnlyList<QuotaRequest> requests,
        string location)
    {
        var callIds = requests.Select(_ => Guid.NewGuid()).ToList();
        var arrived = 0;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<BffAnswer> IssueAsync(int index)
        {
            if (Interlocked.Increment(ref arrived) == requests.Count)
            {
                release.SetResult();
            }

            await release.Task.WaitAsync(context.CancellationToken);
            return await context.RunSearchAsync(requests[index].Token, requests[index].OrganizationId, PageScript, callIds[index], location);
        }

        var answers = await Task.WhenAll(requests.Select((_, index) => Task.Run(() => IssueAsync(index))));

        var admitted = new List<AdmittedCall>();
        var refused = new List<Guid>();
        for (var i = 0; i < answers.Length; i++)
        {
            if (Completed(answers[i]) is { } searchId)
            {
                admitted.Add(new AdmittedCall(callIds[i], requests[i].OrganizationId, searchId));
            }
            else if (answers[i].IsFailedResult(HttpStatusCode.Conflict))
            {
                refused.Add(callIds[i]);
            }
        }

        return (admitted, refused);
    }

    /// <summary><paramref name="count"/> sessions of <paramref name="user"/>, each signed in on its own.</summary>
    internal static async Task<IReadOnlyList<string>> SignInAsync(
        HttpClient leadGen,
        AuthorizationUser user,
        int count,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var tokens = new List<string>();
        for (var i = 0; i < count; i++)
        {
            tokens.Add(await SignInLeadGenAsync(leadGen, user, sensitive, cancellationToken));
        }

        return tokens;
    }

    /// <summary>
    /// R3: a Search of organization <c>b</c> whose source fails after its reservations answers a
    /// successful Result of a failed, source-unavailable Search; a valid Search after it completes.
    /// Both reservations stay: the daily usage and the source's grew by 2, each call reached the source
    /// once, and both Searches are stored with their status.
    /// </summary>
    private static async Task<bool> FailedSourceAsync(QuotaContext context, Guid organizationId, string token, CaseEvidence evidence)
    {
        var before = await context.CountersAsync(organizationId);
        var observedBefore = await context.ObserveAsync([]);

        var failedCall = Guid.NewGuid();
        var validCall = Guid.NewGuid();
        var failedAnswer = await context.RunSearchAsync(token, organizationId, FailureScript, failedCall, "Quota failure");
        var validAnswer = await context.RunSearchAsync(token, organizationId, PageScript, validCall, "Quota after failure");

        var failedId = SourceUnavailable(failedAnswer);
        var validId = Completed(validAnswer);

        var after = await context.CountersAsync(organizationId);
        var observed = await context.ObserveAsync([failedCall, validCall]);
        var storedFailed = failedId is { } failed ? await context.StoredAsync(organizationId, [failed], FailedStatus) : 0;
        var storedValid = validId is { } valid ? await context.StoredAsync(organizationId, [valid], CompletedStatus) : 0;

        var calledOnce = observed.Accepted
            && observed.Calls![failedCall].SourceCalls == 1
            && observed.Calls[validCall].SourceCalls == 1;
        var dispatches = observed.TotalSourceCalls - observedBefore.TotalSourceCalls;

        evidence.Flag("failedSourceSearchAnswered", failedId is not null)
            .Flag("validSearchCompleted", validId is not null)
            .Flag("observerAccepted", observedBefore.Accepted && observed.Accepted)
            .Flag("eachCallDispatchedOnce", calledOnce)
            .Count("sourceDispatches", dispatches)
            .Count("dailyReservedAdded", after.DailyReserved - before.DailyReserved)
            .Count("sourceRequestsReserved", after.SourceRequests - before.SourceRequests)
            .Count("persistedFailedSearches", storedFailed)
            .Count("persistedCompletedSearches", storedValid)
            .Count("searchRowsAdded", after.Searches - before.Searches);

        return failedId is not null
            && validId is not null
            && observedBefore.Accepted
            && calledOnce
            && dispatches == 2
            && after.DailyReserved - before.DailyReserved == 2
            && after.SourceRequests - before.SourceRequests == 2
            && storedFailed == 1
            && storedValid == 1
            && after.Searches - before.Searches == 2;
    }

    /// <summary>
    /// R3: repeated allowance reads of organization <c>b</c> each answer a successful Result whose
    /// daily limit is the phase's and whose reserved count is the stored one, and change no counter
    /// and reach no source.
    /// </summary>
    private static async Task<bool> AllowanceReadsAsync(QuotaContext context, Guid organizationId, string token, CaseEvidence evidence)
    {
        var before = await context.CountersAsync(organizationId);
        var observedBefore = await context.ObserveAsync([]);

        var successful = 0;
        var matching = 0;
        for (var i = 0; i < AllowanceReads; i++)
        {
            var answer = await context.SendAsync(HttpMethod.Get, "/api/searches/allowance", token, null, "GET /api/searches/allowance");
            if (!answer.IsSuccessfulResult)
            {
                continue;
            }

            successful++;
            var data = answer.Data;
            matching += data.ValueKind == JsonValueKind.Object
                && Int(data, "dailyLimit") == DailyLimit
                && Int(data, "dailyReserved") == before.DailyReserved
                ? 1
                : 0;
        }

        var after = await context.CountersAsync(organizationId);
        var observed = await context.ObserveAsync([]);

        evidence.Count("reads", AllowanceReads)
            .Count("successfulReads", successful)
            .Count("readsMatchingStoredUsage", matching)
            .Flag("observerAccepted", observedBefore.Accepted && observed.Accepted)
            .Flag("dailyReservedUnchanged", after.DailyReserved == before.DailyReserved)
            .Flag("sourceRequestsUnchanged", after.SourceRequests == before.SourceRequests)
            .Flag("searchRowsUnchanged", after.Searches == before.Searches)
            .Flag("sourceDispatchesUnchanged", observed.TotalSourceCalls == observedBefore.TotalSourceCalls);

        return successful == AllowanceReads
            && matching == AllowanceReads
            && observedBefore.Accepted
            && observed.Accepted
            && after == before
            && observed.TotalSourceCalls == observedBefore.TotalSourceCalls;
    }

    /// <summary>
    /// R4, in one boundary phase: an authenticated allowance read of organization <c>a</c> must succeed
    /// first, or the phase's setup and the case fail. Then one valid Search completes, reaches the source
    /// once and is stored completed, and the quota holds exactly one daily row, under the expected UTC
    /// day, and one source row, under the expected source month, each with one reservation.
    /// </summary>
    private static async Task<bool> BoundaryKeysAsync(
        QuotaContext context,
        BoundaryKeys expected,
        Guid organizationId,
        string token,
        CaseEvidence evidence)
    {
        // The service's clock is fixed, Access's and the BFF's are not: this read proves a service token
        // minted now is still accepted before anything is measured.
        var gate = await context.SendAsync(HttpMethod.Get, "/api/searches/allowance", token, null, "GET /api/searches/allowance");
        evidence.Flag("allowanceReadSucceeded", gate.IsSuccessfulResult);
        if (!gate.IsSuccessfulResult)
        {
            throw new AuthorizationCheckException("Setup failure: the phase's authenticated allowance read did not succeed.");
        }

        var before = await context.CountersAsync(organizationId);
        var observedBefore = await context.ObserveAsync([]);

        var call = Guid.NewGuid();
        var searchId = Completed(await context.RunSearchAsync(token, organizationId, PageScript, call, "Quota boundary"));

        var after = await context.CountersAsync(organizationId);
        var observed = await context.ObserveAsync([call]);
        var keys = await context.PeriodKeysAsync(organizationId);
        var stored = searchId is { } id ? await context.StoredAsync(organizationId, [id], CompletedStatus) : 0;

        var calledOnce = observed.Accepted && observed.Calls![call].SourceCalls == 1;
        var dayMatches = keys.Days.Count == 1 && keys.Days[0] == expected.Day;
        var monthMatches = keys.Months.Count == 1 && keys.Months[0] == expected.Month;

        evidence.Flag("searchCompleted", searchId is not null)
            .Flag("observerAccepted", observedBefore.Accepted && observed.Accepted)
            .Flag("callDispatchedOnce", calledOnce)
            .Count("persistedCompletedSearches", stored)
            .Count("dailyReservedBefore", before.DailyReserved)
            .Count("dailyReservedAfter", after.DailyReserved)
            .Count("sourceRequestsBefore", before.SourceRequests)
            .Count("sourceRequestsAfter", after.SourceRequests)
            .Count("dailyUsagePeriods", keys.Days.Count)
            .Count("sourceUsagePeriods", keys.Months.Count)
            .Flag("dayKeyMatchesExpected", dayMatches)
            .Flag("monthKeyMatchesExpected", monthMatches);

        return searchId is not null
            && observedBefore.Accepted
            && calledOnce
            && stored == 1
            && before.DailyReserved == 0
            && before.SourceRequests == 0
            && after.DailyReserved == 1
            && after.SourceRequests == 1
            && dayMatches
            && monthMatches;
    }

    /// <summary>The Search id of a successful run that completed, or null.</summary>
    private static Guid? Completed(BffAnswer answer) => RunOf(answer, "completed", "none");

    /// <summary>The Search id of a successful run that failed because its source did, or null.</summary>
    private static Guid? SourceUnavailable(BffAnswer answer) => RunOf(answer, "failed", "sourceUnavailable");

    /// <summary>The Search id of a successful run with <paramref name="status"/> and <paramref name="reason"/>, or null.</summary>
    private static Guid? RunOf(BffAnswer answer, string status, string reason)
    {
        if (!answer.IsSuccessfulResult || answer.Data.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var data = answer.Data;
        return Named(data, "status", status)
            && Named(data, "incompleteReason", reason)
            && data.TryGetProperty("id", out var id)
            && id.TryGetGuid(out var searchId)
            ? searchId
            : null;
    }

    /// <summary>Whether an enum property is <paramref name="name"/>, as the API writes it: camelCase.</summary>
    private static bool Named(JsonElement data, string property, string name) =>
        data.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
        && string.Equals(value.GetString(), name, StringComparison.OrdinalIgnoreCase);

    private static long? Int(JsonElement data, string property) =>
        data.TryGetProperty(property, out var value) && value.TryGetInt64(out var number) ? number : null;

    /// <summary>A user of the run's fixture with its organization and password; the password is added to <paramref name="sensitive"/>.</summary>
    internal static AuthorizationUser ReadUser(ChecksSettings settings, string label, ICollection<string> sensitive)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(settings.FilePath(ChecksSettings.FixtureFile)));
        var organizationId = Users(fixture.RootElement)
            .Where(user => Text(user, "label") == label)
            .Select(user => user.TryGetProperty("organizationId", out var id) && id.TryGetGuid(out var value) ? value : Guid.Empty)
            .FirstOrDefault();

        var path = settings.FilePath(CredentialsFile);
        if (!File.Exists(path))
        {
            throw new AuthorizationCheckException($"The run has no {CredentialsFile}.");
        }

        using var credentials = JsonDocument.Parse(File.ReadAllText(path));
        var credential = Users(credentials.RootElement).FirstOrDefault(user => Text(user, "label") == label);
        var email = credential.ValueKind == JsonValueKind.Object ? Text(credential, "email") : null;
        var password = credential.ValueKind == JsonValueKind.Object ? Text(credential, "password") : null;

        if (organizationId == Guid.Empty || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            throw new AuthorizationCheckException($"The run's fixture has no user {label} with an organization and credentials.");
        }

        sensitive.Add(password);
        return new AuthorizationUser(label, email, password, organizationId);
    }

    private static IEnumerable<JsonElement> Users(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("users", out var users) && users.ValueKind == JsonValueKind.Array
            ? users.EnumerateArray().Where(user => user.ValueKind == JsonValueKind.Object).ToList()
            : [];

    private static string? Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Runs one case: Fail on any exception or timeout, with fixed text or the exception's type only.</summary>
    private static async Task<CaseResult> CaseAsync(
        string id,
        Func<CaseEvidence, Task<bool>> check,
        QuotaContext context,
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

    /// <summary>What every case of the phase shares: the run, the LeadGen BFF client, the timeouts and the phase's token.</summary>
    private sealed record QuotaContext(
        ChecksSettings Settings,
        HttpClient LeadGen,
        QuotaTimeouts Timeouts,
        CancellationToken CancellationToken)
    {
        /// <summary>
        /// One Search run through the BFF, its query <c>&lt;script&gt; &lt;callId&gt;</c>, so the pilot
        /// host's observer counts its source calls by <paramref name="callId"/>.
        /// </summary>
        public Task<BffAnswer> RunSearchAsync(string token, Guid organizationId, string script, Guid callId, string location) =>
            SendAsync(HttpMethod.Post, "/api/searches", token, new
            {
                organizationId,
                query = $"{script} {callId:N}",
                location,
            }, "POST /api/searches");

        /// <summary>One request that must settle within <see cref="QuotaTimeouts.Request"/>, or the case fails.</summary>
        public async Task<BffAnswer> SendAsync(HttpMethod method, string path, string token, object? body, string route)
        {
            using var settle = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
            settle.CancelAfter(Timeouts.Request);
            try
            {
                return await AuthorizationFixture.SendAsync(LeadGen, method, path, Bearer(token), body, route, settle.Token);
            }
            catch (OperationCanceledException) when (settle.IsCancellationRequested && !CancellationToken.IsCancellationRequested)
            {
                throw new AuthorizationCheckException($"{route} did not settle within {Timeouts.Request.TotalSeconds:0} seconds.");
            }
        }

        public Task<QuotaCounters> CountersAsync(Guid organizationId) =>
            FixtureDatabase.QuotaCountersAsync(Settings.LeadGenSearchConnection, organizationId, CancellationToken);

        public Task<long> StoredAsync(Guid organizationId, IReadOnlyList<Guid> searchIds, int status) =>
            FixtureDatabase.StoredSearchesAsync(Settings.LeadGenSearchConnection, organizationId, searchIds, status, CancellationToken);

        public Task<QuotaPeriodKeys> PeriodKeysAsync(Guid organizationId) =>
            FixtureDatabase.QuotaPeriodKeysAsync(Settings.LeadGenSearchConnection, organizationId, CancellationToken);

        /// <summary>The pilot host's observer summary of this run and phase, accepted only with every call in <paramref name="required"/>.</summary>
        public async Task<ObserverAcceptance> ObserveAsync(IReadOnlyCollection<Guid> required)
        {
            var path = Settings.FilePath(ObserverSummary.FileName);
            var json = File.Exists(path) ? await File.ReadAllTextAsync(path, CancellationToken) : null;
            return ObserverSummary.Accept(json, Settings.RunId, Settings.Phase!.Name, required);
        }
    }

    /// <summary>One concurrent Search request: the organization it searches for and its own session.</summary>
    private sealed record QuotaRequest(Guid OrganizationId, string Token);

    /// <summary>A concurrent Search that was admitted: its test call id, organization and stored Search.</summary>
    private sealed record AdmittedCall(Guid CallId, Guid OrganizationId, Guid SearchId);
}
