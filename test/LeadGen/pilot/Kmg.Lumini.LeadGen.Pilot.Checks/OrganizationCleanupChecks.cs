using System.Security.Cryptography;
using System.Text.Json;
using static Kmg.Lumini.LeadGen.Pilot.Checks.AuthorizationFixture;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>The Search and the Lead seeded in one organization of the cleanup suite.</summary>
internal sealed record CleanupSeed(string Organization, Guid OrganizationId, string OrganizationName, Guid SearchId, Guid LeadId);

/// <summary>How a wait for an organization's owned rows to go ended; counts only.</summary>
/// <param name="Removed">Every owned row was gone before the timeout.</param>
/// <param name="Remaining">The owned rows the last observation still found.</param>
internal sealed record RemovalObservation(bool Removed, OwnedRows Remaining);

/// <summary>
/// The organization cleanup suite (spec LG-039): Platform deletes organization <c>a</c> through its
/// ordinary administration route, Access publishes the deletion, the bus delivers it to the real
/// LeadGenSearch handler, and the suite observes, read-only, that <c>a</c>'s Leads, Searches and
/// their results are gone while sibling <c>b</c>, the business identity both share and <c>a</c>'s
/// content-free usage rows stay. No consumer is called and no message is inserted: the deletion
/// travels the real Access publication, RabbitMQ, the inbox and the repository commits.
/// </summary>
/// <remarks>
/// Topology, under the run's LeadGen Platform organization: parent <c>p</c> and its children
/// <c>a</c> and <c>b</c>. The one writer is a LeadGen member of <c>p</c> with a role there that
/// reaches both children, so <c>a</c> holds no membership or role and Access accepts its deletion.
/// The writer seeds one Search (<c>pilot-duplicates</c>) and one Lead from its first result, with a
/// note of its own, in each child, so both Leads reference the same source place identity.
/// </remarks>
internal static class OrganizationCleanupChecks
{
    public const string OrderCase = "Cleanup_OrganizationDeleted_RemovesOwnedLeadsBeforeSearches";
    public const string ResultsCase = "Cleanup_DeletedOrganization_RemovesSearchResults";
    public const string OtherCase = "Cleanup_OtherOrganizationAndSharedIdentity_RemainIntact";
    public const string UsageCase = "Cleanup_UsageCounters_RemainContentFreeAndPresent";
    public const string RestartCase = "Cleanup_ServiceRestart_PreservesObservedOutcome";
    public const string TimeoutCase = "Cleanup_DeliveryTimeout_FailsWithSafeCounts";

    private const string SeedQuery = "pilot-duplicates";

    /// <summary>The longest the deletion may take to be observed on a local fixture (spec LG-039, R2).</summary>
    public static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The longest a restart of the pilot host may take to be Ready and serving again (R4).</summary>
    public static readonly TimeSpan RestartTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The timeout of the negative control, which waits for rows that are never removed.</summary>
    private static readonly TimeSpan ControlTimeout = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

    private static readonly (string Label, string? Parent)[] Organizations =
    [
        ("p", null),
        ("a", "p"),
        ("b", "p"),
    ];

    public static async Task<IReadOnlyList<CaseResult>> RunAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        SuiteContext context;
        try
        {
            context = await SetUpAsync(settings, sensitive, cancellationToken);
        }
        catch (AuthorizationCheckException exception)
        {
            throw new InvalidOperationException($"The cleanup fixture could not be set up: {exception.Message}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            throw new InvalidOperationException($"The cleanup fixture could not be set up ({exception.GetType().Name}).");
        }

        using (context.Platform)
        using (context.LeadGen)
        {
            return
            [
                await CaseAsync(OrderCase, evidence => DeletionAsync(context, evidence), cancellationToken),
                await CaseAsync(ResultsCase, evidence => Task.FromResult(Results(context, evidence)), cancellationToken),
                await CaseAsync(OtherCase, evidence => OtherIntactAsync(context, evidence), cancellationToken),
                await CaseAsync(UsageCase, evidence => UsageAsync(context, evidence), cancellationToken),
                await CaseAsync(RestartCase, evidence => RestartAsync(context, evidence), cancellationToken),
                await CaseAsync(TimeoutCase, evidence => TimeoutAsync(context, evidence), cancellationToken),
            ];
        }
    }

    /// <summary>
    /// Waits until <paramref name="observe"/> finds no owned row, polling every 100 ms with a
    /// cancellation-aware delay, for at most <paramref name="timeout"/>. A timeout is no exception:
    /// it ends the wait with the rows the last observation found, so the case fails with safe counts.
    /// </summary>
    public static async Task<RemovalObservation> WaitUntilRemovedAsync(
        Func<CancellationToken, Task<OwnedRows>> observe,
        OwnedRows before,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        var remaining = before;
        try
        {
            while (true)
            {
                remaining = await observe(deadline.Token);
                if (remaining.Remaining == 0)
                {
                    return new RemovalObservation(true, remaining);
                }

                await Task.Delay(PollInterval, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new RemovalObservation(false, remaining);
        }
    }

    /// <summary>
    /// R2: the ownership of <c>a</c> is checked - this invocation created it, under its own parent,
    /// with the name it gave it, and it is neither <c>b</c> nor <c>p</c> - then Platform deletes it,
    /// and every one of its seeded Leads and Searches is gone within the timeout. The Lead's foreign key
    /// restricts its Search's deletion, so a Search that is gone with its Lead was removed after it.
    /// </summary>
    private static async Task<bool> DeletionAsync(SuiteContext context, CaseEvidence evidence)
    {
        var a = context.A;
        var before = context.ABefore;
        evidence.Count("searchesBefore", before.Searches)
            .Count("leadsBefore", before.Leads);

        var owned = context.Created.Contains(a.OrganizationId)
            && a.OrganizationId != context.B.OrganizationId
            && a.OrganizationId != context.ParentId;
        if (owned)
        {
            var stored = await ExpectSuccessAsync(context.Platform, HttpMethod.Get, $"/api/organizations/{a.OrganizationId:D}",
                context.Administrator, null, "GET /api/organizations/{id}", context.CancellationToken);
            owned = stored.ValueKind == JsonValueKind.Object
                && stored.TryGetProperty("name", out var name)
                && string.Equals(name.GetString(), a.OrganizationName, StringComparison.Ordinal);
        }

        evidence.Flag("deletedOrganizationOwnedByRun", owned);
        if (!owned)
        {
            return false;
        }

        await ExpectSuccessAsync(context.Platform, HttpMethod.Delete, $"/api/organizations/{a.OrganizationId:D}",
            context.Administrator, null, "DELETE /api/organizations/{id}", context.CancellationToken);
        evidence.Flag("organizationDeleteAccepted", true);

        var observation = await WaitUntilRemovedAsync(
            token => FixtureDatabase.OwnedRowsAsync(context.Connection, a.OrganizationId, [a.SearchId], [a.LeadId], token),
            before,
            DeliveryTimeout,
            context.CancellationToken);
        context.Deletion = observation;

        evidence.Flag("removedWithinTimeout", observation.Removed)
            .Count("timeoutSeconds", (long)DeliveryTimeout.TotalSeconds)
            .Count("searchesRemaining", observation.Remaining.Searches)
            .Count("leadsRemaining", observation.Remaining.Leads);

        return before.Searches == 1 && before.Leads == 1 && observation.Removed;
    }

    /// <summary>R2: <c>a</c>'s Search had result rows before, and none is left once its Search is gone.</summary>
    private static bool Results(SuiteContext context, CaseEvidence evidence)
    {
        var deletion = context.Deletion;
        evidence.Count("resultsBefore", context.ABefore.SearchResults)
            .Flag("deletionObserved", deletion is not null);
        if (deletion is null)
        {
            return false;
        }

        evidence.Count("resultsRemaining", deletion.Remaining.SearchResults);
        return context.ABefore.SearchResults > 0 && deletion.Removed && deletion.Remaining.SearchResults == 0;
    }

    /// <summary>
    /// R3: once <c>a</c>'s rows are gone, <c>b</c>'s Search, results and Lead are stored exactly as
    /// captured before the deletion, the business identity both Leads referenced is still stored, and
    /// <c>b</c>'s Search and Lead still read successfully through the LeadGen BFF.
    /// </summary>
    private static async Task<bool> OtherIntactAsync(SuiteContext context, CaseEvidence evidence)
    {
        evidence.Flag("deletionObserved", context.Deletion is { Removed: true });
        if (context.Deletion is not { Removed: true })
        {
            return false;
        }

        return await OtherStillIntactAsync(context, evidence);
    }

    /// <summary>
    /// R3: <c>a</c>'s daily usage rows - content-free counters - are what they were before the
    /// deletion: present, the same days and the same reserved searches, in a table without a text
    /// column. They are not personal content, and keeping them is the cleanup's rule.
    /// </summary>
    private static async Task<bool> UsageAsync(SuiteContext context, CaseEvidence evidence)
    {
        evidence.Flag("deletionObserved", context.Deletion is { Removed: true });
        if (context.Deletion is not { Removed: true })
        {
            return false;
        }

        var before = context.UsageBefore;
        var after = await FixtureDatabase.DailyUsageAsync(context.Connection, context.A.OrganizationId, context.CancellationToken);
        evidence.Count("usageDaysBefore", before.Days)
            .Count("usageDaysAfter", after.Days)
            .Flag("reservedSearchesUnchanged", after.Searches == before.Searches)
            .Count("contentColumns", after.ContentColumns);

        return before.Days > 0 && before.Searches > 0 && after == before && after.ContentColumns == 0;
    }

    /// <summary>
    /// R4: the run's AppHost restarts the pilot host through the private channel and answers Ready;
    /// the LeadGen BFF reaches it again through service discovery; and the observed outcome holds -
    /// <c>a</c>'s rows are still gone, <c>b</c> and the shared identity intact, <c>a</c>'s usage the
    /// same. This is restart durability, not a claim about redelivery or exactly-once transport.
    /// </summary>
    private static async Task<bool> RestartAsync(SuiteContext context, CaseEvidence evidence)
    {
        evidence.Flag("deletionObserved", context.Deletion is { Removed: true });
        if (context.Deletion is not { Removed: true })
        {
            return false;
        }

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
        deadline.CancelAfter(RestartTimeout);
        var outcome = await PilotHostRestart.RequestAsync(context.Settings, RestartTimeout, context.CancellationToken);
        evidence.Flag("restartReady", outcome == RestartOutcome.Ready)
            .Flag("restartReplyMissing", outcome == RestartOutcome.Missing)
            .Flag("restartReplyForeign", outcome == RestartOutcome.Foreign);
        if (outcome != RestartOutcome.Ready)
        {
            return false;
        }

        var serving = false;
        try
        {
            while (!serving)
            {
                serving = await ReadableAsync(context, context.B, deadline.Token);
                if (!serving)
                {
                    await Task.Delay(PollInterval, deadline.Token);
                }
            }
        }
        catch (OperationCanceledException) when (!context.CancellationToken.IsCancellationRequested)
        {
            // Not serving within the restart timeout; reported below.
        }

        evidence.Flag("servingAfterRestart", serving);
        if (!serving)
        {
            return false;
        }

        var a = context.A;
        var aAfter = await FixtureDatabase.OwnedRowsAsync(context.Connection, a.OrganizationId, [a.SearchId], [a.LeadId], context.CancellationToken);
        var usage = await FixtureDatabase.DailyUsageAsync(context.Connection, a.OrganizationId, context.CancellationToken);
        evidence.Count("deletedOrganizationRowsAfterRestart", aAfter.Remaining)
            .Flag("usageUnchangedAfterRestart", usage == context.UsageBefore);

        var otherIntact = await OtherStillIntactAsync(context, evidence);
        return aAfter.Remaining == 0 && usage == context.UsageBefore && otherIntact;
    }

    /// <summary>
    /// R2, the timeout path as a negative control: the same wait, given <c>b</c>'s rows - which no
    /// deletion removes - and a one-second timeout, must end not removed, with exactly <c>b</c>'s
    /// counts, and leave them stored. So a deletion that is not delivered in time fails its case with
    /// safe remaining-row counts instead of passing or hanging. No consumer is stopped or bypassed.
    /// </summary>
    private static async Task<bool> TimeoutAsync(SuiteContext context, CaseEvidence evidence)
    {
        var b = context.B;
        var observation = await WaitUntilRemovedAsync(
            token => FixtureDatabase.OwnedRowsAsync(context.Connection, b.OrganizationId, [b.SearchId], [b.LeadId], token),
            context.BBefore,
            ControlTimeout,
            context.CancellationToken);
        var after = await FixtureDatabase.OwnedRowsAsync(context.Connection, b.OrganizationId, [b.SearchId], [b.LeadId], context.CancellationToken);

        evidence.Flag("timedOut", !observation.Removed)
            .Count("searchesRemaining", observation.Remaining.Searches)
            .Count("resultsRemaining", observation.Remaining.SearchResults)
            .Count("leadsRemaining", observation.Remaining.Leads)
            .Flag("remainingCountsExact", SameCounts(observation.Remaining, context.BBefore))
            .Flag("controlRowsUnchanged", after == context.BBefore);

        return !observation.Removed && SameCounts(observation.Remaining, context.BBefore) && after == context.BBefore;
    }

    private static async Task<bool> OtherStillIntactAsync(SuiteContext context, CaseEvidence evidence)
    {
        var b = context.B;
        var after = await FixtureDatabase.OwnedRowsAsync(context.Connection, b.OrganizationId, [b.SearchId], [b.LeadId], context.CancellationToken);
        var identities = await FixtureDatabase.StoredIdentitiesAsync(context.Connection, [context.SharedIdentity], context.CancellationToken);
        var readable = await ReadableAsync(context, b, context.CancellationToken);

        evidence.Count("otherSearches", after.Searches)
            .Count("otherResults", after.SearchResults)
            .Count("otherLeads", after.Leads)
            .Flag("otherRowsUnchanged", after == context.BBefore)
            .Flag("sharedIdentityStored", identities == 1)
            .Flag("otherReadableThroughBff", readable);

        return after == context.BBefore && after.Searches == 1 && after.Leads == 1 && identities == 1 && readable;
    }

    /// <summary>Whether <paramref name="seed"/>'s Search and Lead both read as successful Results through the LeadGen BFF.</summary>
    private static async Task<bool> ReadableAsync(SuiteContext context, CleanupSeed seed, CancellationToken cancellationToken)
    {
        try
        {
            var search = await SendAsync(context.LeadGen, HttpMethod.Get, $"/api/searches/{seed.SearchId:D}", Bearer(context.WriterSession), null,
                "GET /api/searches/{id}", cancellationToken);
            var lead = await SendAsync(context.LeadGen, HttpMethod.Get, $"/api/leads/{seed.LeadId:D}", Bearer(context.WriterSession), null,
                "GET /api/leads/{id}", cancellationToken);
            return search.IsSuccessfulResult && lead.IsSuccessfulResult;
        }
        catch (AuthorizationCheckException)
        {
            // The BFF gave no answer: not readable now.
            return false;
        }
    }

    private static bool SameCounts(OwnedRows left, OwnedRows right) =>
        left.Searches == right.Searches && left.SearchResults == right.SearchResults && left.Leads == right.Leads;

    /// <summary>
    /// Builds the topology through the Platform BFF, seeds <c>a</c> and <c>b</c> through the LeadGen
    /// BFF, and records the baselines before anything is deleted. Every password and session token is
    /// added to <paramref name="sensitive"/> before it is sent.
    /// </summary>
    private static async Task<SuiteContext> SetUpAsync(ChecksSettings settings, ICollection<string> sensitive, CancellationToken cancellationToken)
    {
        var (prefix, parentId) = ReadFixture(settings);
        var (administratorEmail, administratorPassword) = ReadAdministrator(settings);
        sensitive.Add(administratorPassword);

        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));
        var platform = Client(settings.PlatformBff);
        var leadGen = Client(settings.LeadGenBff);
        try
        {
            var administrator = await SignInAsync(platform, administratorEmail, administratorPassword, "Platform", cancellationToken);
            sensitive.Add(administrator);

            var organizations = new Dictionary<string, (Guid Id, string Name)>(StringComparer.Ordinal);
            foreach (var (label, parent) in Organizations)
            {
                var name = $"{prefix} cleanup-{nonce} {label}";
                organizations[label] = (await CreateAsync(platform, administrator, "/api/organizations", new
                {
                    parentId = parent is null ? parentId : organizations[parent].Id,
                    name,
                }, cancellationToken), name);
            }

            var p = organizations["p"].Id;
            var role = await CreateAsync(platform, administrator, "/api/roles", new
            {
                organizationId = p,
                name = $"{prefix} cleanup-{nonce} p-write",
                accesses = new[]
                {
                    new { entityTypeAccessId = SearchEntityType, access = "Write" },
                    new { entityTypeAccessId = LeadEntityType, access = "Write" },
                },
            }, cancellationToken);

            var (email, password) = await CreateWriterAsync(platform, administrator, p, role, prefix, nonce, sensitive, cancellationToken);
            var writer = await SignInAsync(leadGen, email, password, "LeadGen", cancellationToken);
            sensitive.Add(writer);

            var a = await SeedAsync(leadGen, writer, "a", organizations["a"], nonce, cancellationToken);
            var b = await SeedAsync(leadGen, writer, "b", organizations["b"], nonce, cancellationToken);

            var connection = settings.LeadGenSearchConnection;
            var aBefore = await FixtureDatabase.OwnedRowsAsync(connection, a.OrganizationId, [a.SearchId], [a.LeadId], cancellationToken);
            var bBefore = await FixtureDatabase.OwnedRowsAsync(connection, b.OrganizationId, [b.SearchId], [b.LeadId], cancellationToken);
            if (aBefore.Searches != 1 || aBefore.Leads != 1 || bBefore.Searches != 1 || bBefore.Leads != 1)
            {
                throw new AuthorizationCheckException("A seeded Search or Lead is not stored in its organization.");
            }

            var identities = await FixtureDatabase.LeadIdentitiesAsync(connection, [a.LeadId, b.LeadId], cancellationToken);
            if (identities.Count != 1)
            {
                throw new AuthorizationCheckException("The seeded Leads do not share one business identity.");
            }

            var usage = await FixtureDatabase.DailyUsageAsync(connection, a.OrganizationId, cancellationToken);

            return new SuiteContext(settings, platform, leadGen, administrator, writer, parentId,
                [.. organizations.Values.Select(organization => organization.Id)], a, b, aBefore, bBefore, identities[0], usage, cancellationToken);
        }
        catch
        {
            platform.Dispose();
            leadGen.Dispose();
            throw;
        }
    }

    /// <summary>
    /// The suite's one writer: invited into <paramref name="organizationId"/>, a LeadGen member there
    /// with <paramref name="roleId"/>, a first password replaced by its own so no session meets the
    /// password-change gate. Returns the email and the password it signs in with.
    /// </summary>
    private static async Task<(string Email, string Password)> CreateWriterAsync(
        HttpClient platform,
        string administrator,
        Guid organizationId,
        Guid roleId,
        string prefix,
        string nonce,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var email = $"cleanup-writer.{nonce}.{prefix}@pilot.invalid";
        var userId = await CreateAsync(platform, administrator, "/api/users/invitations", new
        {
            organizationId,
            firstName = "Pilot",
            lastName = "cleanup writer",
            email,
        }, cancellationToken);
        await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships", new
        {
            applicationId = LeadGenApplicationId,
            organizationId,
        }, cancellationToken);
        await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships/{LeadGenApplicationId}/roles", new
        {
            roleId,
        }, cancellationToken);

        var first = NewPassword();
        sensitive.Add(first);
        await ExpectAsync(platform, administrator, HttpMethod.Post, $"/auth/users/{userId}/password", new { password = first },
            "POST /auth/users/{id}/password", cancellationToken);

        var own = await SignInAsync(platform, email, first, "Platform", cancellationToken);
        sensitive.Add(own);
        var password = NewPassword();
        sensitive.Add(password);
        await ExpectAsync(platform, own, HttpMethod.Post, "/auth/change-password", new
        {
            currentPassword = first,
            newPassword = password,
        }, "POST /auth/change-password", cancellationToken);
        await ExpectAsync(platform, own, HttpMethod.Post, "/auth/sign-out", null, "POST /auth/sign-out", cancellationToken);

        return (email, password);
    }

    /// <summary>One organization's Search and a Lead from its first result, with a note of its own.</summary>
    private static async Task<CleanupSeed> SeedAsync(
        HttpClient leadGen,
        string writer,
        string label,
        (Guid Id, string Name) organization,
        string nonce,
        CancellationToken cancellationToken)
    {
        var search = await ExpectSuccessAsync(leadGen, HttpMethod.Post, "/api/searches", writer, new
        {
            organizationId = organization.Id,
            query = $"{SeedQuery} cleanup-{label}-{nonce}",
            location = $"Cleanup {label}",
        }, "POST /api/searches", cancellationToken);

        var ranks = search.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array
            ? results.EnumerateArray().Select(result => result.GetProperty("rank").GetInt32()).ToList()
            : [];
        if (ranks.Count == 0)
        {
            throw new AuthorizationCheckException("A seed Search answered no business.");
        }

        var searchId = search.GetProperty("id").GetGuid();
        var lead = await ExpectSuccessAsync(leadGen, HttpMethod.Post, "/api/leads", writer, new
        {
            sourceSearchId = searchId,
            rank = ranks[0],
            organizationId = organization.Id,
        }, "POST /api/leads", cancellationToken);
        var leadId = lead.GetProperty("id").GetGuid();

        await ExpectSuccessAsync(leadGen, HttpMethod.Put, $"/api/leads/{leadId:D}", writer, new
        {
            id = leadId,
            status = "Qualified",
            note = $"Cleanup check note of {label} {nonce}",
        }, "PUT /api/leads/{id}", cancellationToken);

        return new CleanupSeed(label, organization.Id, organization.Name, searchId, leadId);
    }

    /// <summary>Runs one case: Fail on any exception, with fixed text or the exception's type only.</summary>
    private static async Task<CaseResult> CaseAsync(string id, Func<CaseEvidence, Task<bool>> check, CancellationToken cancellationToken)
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
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            return new CaseResult(id, CaseOutcome.Fail, evidence, $"The case failed with {exception.GetType().Name}.");
        }
    }

    /// <summary>
    /// What every case of one invocation shares: the run, the BFF clients and sessions, the seeds and
    /// the baselines captured before the deletion. The ids and fingerprints never reach a report.
    /// </summary>
    private sealed class SuiteContext(
        ChecksSettings settings,
        HttpClient platform,
        HttpClient leadGen,
        string administrator,
        string writerSession,
        Guid parentId,
        IReadOnlyList<Guid> created,
        CleanupSeed a,
        CleanupSeed b,
        OwnedRows aBefore,
        OwnedRows bBefore,
        Guid sharedIdentity,
        DailyUsageRows usageBefore,
        CancellationToken cancellationToken)
    {
        public ChecksSettings Settings { get; } = settings;

        public string Connection => Settings.LeadGenSearchConnection;

        public HttpClient Platform { get; } = platform;

        public HttpClient LeadGen { get; } = leadGen;

        public string Administrator { get; } = administrator;

        public string WriterSession { get; } = writerSession;

        /// <summary>The run's LeadGen Platform organization, which the suite never deletes.</summary>
        public Guid ParentId { get; } = parentId;

        /// <summary>The organizations this invocation created; only one of them is ever deleted.</summary>
        public IReadOnlyList<Guid> Created { get; } = created;

        public CleanupSeed A { get; } = a;

        public CleanupSeed B { get; } = b;

        public OwnedRows ABefore { get; } = aBefore;

        public OwnedRows BBefore { get; } = bBefore;

        public Guid SharedIdentity { get; } = sharedIdentity;

        public DailyUsageRows UsageBefore { get; } = usageBefore;

        public CancellationToken CancellationToken { get; } = cancellationToken;

        /// <summary>How the wait for <c>a</c>'s rows ended, once the deletion case got that far.</summary>
        public RemovalObservation? Deletion { get; set; }
    }
}
