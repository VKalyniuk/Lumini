using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Kmg.Lumini.LeadGenSearch.PilotHost;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>A check of the retention suite that did not hold; its message is fixed text, never a value.</summary>
internal sealed class RetentionCheckException(string message) : Exception(message);

/// <summary>
/// The retention suite (spec LG-036, R1 to R3): one user of the run creates a Search whose live answer
/// carries per-run sentinels, saves a Lead and writes its note through the LeadGen BFF's
/// authenticated routes, then the run's database and the reopened Search and Lead must hold the
/// references and the user's triage only. Every sentinel, the user's password and session token are
/// added to the values no report may hold before anything is sent.
/// </summary>
internal static class RetentionSuite
{
    public const string LiveCase = "Retention_LiveResponseSentinels_ArePresent";
    public const string WritesCase = "Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage";
    public const string ReopenCase = "Retention_ReopenedEntities_DoNotRestoreLiveContent";
    public const string ExitCase = "Retention_MissingFixtureOrCleanupFailure_ExitsNonzero";

    /// <summary>The fixture user whose role writes both Searches and Leads in organization a.</summary>
    private const string UserLabel = "combined-write";

    private const string Location = "Pilotville";

    private const string TriageStatus = "Qualified";

    /// <summary>The run's generated passwords, written by the pilot AppHost's fixture.</summary>
    private const string CredentialsFile = "credentials.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<IReadOnlyList<CaseResult>> RunAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var results = new List<CaseResult> { RefusalCase(settings) };

        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var sentinels = RetentionSentinels.For(nonce);
        foreach (var sentinel in sentinels.All)
        {
            sensitive.Add(sentinel);
        }

        var run = new RunState(
            Query: $"{RetentionSentinels.Script} {nonce}",
            Location: Location,
            Note: $"Call back on Monday, retention check {settings.RunId:N}",
            sentinels);

        var (organizationId, email, password) = ReadUser(settings);
        sensitive.Add(password);

        using var client = new HttpClient { BaseAddress = settings.LeadGenBff, Timeout = TimeSpan.FromMinutes(2) };
        var token = await SignInAsync(client, email, password, cancellationToken);
        sensitive.Add(token);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var live = await CaseAsync(LiveCase, null, evidence => LiveAsync(client, organizationId, run, evidence, cancellationToken), cancellationToken);
        results.Add(live);
        var writes = await CaseAsync(WritesCase, live, evidence => WritesAsync(client, settings, organizationId, run, evidence, cancellationToken), cancellationToken);
        results.Add(writes);
        results.Add(await CaseAsync(ReopenCase, writes, evidence => ReopenAsync(client, run, evidence, cancellationToken), cancellationToken));

        return results;
    }

    /// <summary>
    /// Case 1 (R1, R3): the live Search answer carries the name, phone and website sentinels, and the
    /// synthetic discovery answer for that website the social one - the positive control without
    /// which an empty database or answer would pass the other cases.
    /// </summary>
    private static async Task<bool> LiveAsync(HttpClient client, Guid organizationId, RunState run, CaseEvidence evidence, CancellationToken cancellationToken)
    {
        var userInputDistinct = run.Sentinels.All.All(sentinel =>
            !run.Query.Contains(sentinel, StringComparison.OrdinalIgnoreCase)
            && !run.Location.Contains(sentinel, StringComparison.OrdinalIgnoreCase)
            && !run.Note.Contains(sentinel, StringComparison.OrdinalIgnoreCase));
        evidence.Flag("userInputDistinctFromSentinels", userInputDistinct);

        var (search, _) = await SendAsync(client, HttpMethod.Post, "/api/searches", "POST /api/searches", new
        {
            organizationId,
            query = run.Query,
            location = run.Location,
        }, cancellationToken);
        evidence.Flag("liveSearchAnswered", true);

        run.SearchId = search.GetProperty("id").GetGuid();
        var found = search.GetProperty("results").EnumerateArray().ToList();
        run.LiveResults = [.. found.Select(result => (result.GetProperty("rank").GetInt32(), result.GetProperty("sourcePlaceId").GetString() ?? string.Empty))];
        evidence.Count("liveResultCount", found.Count);

        var lead = found.FirstOrDefault(result => result.GetProperty("sourcePlaceId").GetString() == RetentionSentinels.LeadPlaceId);
        var hasLead = lead.ValueKind == JsonValueKind.Object;
        evidence.Flag("sentinelBusinessInLiveAnswer", hasLead);

        var name = hasLead && Contains(lead, "name", run.Sentinels.Name);
        var phone = hasLead && Contains(lead, "phone", run.Sentinels.Phone);
        var website = hasLead && Contains(lead, "websiteUrl", run.Sentinels.Website);
        evidence.Flag("nameSentinelInLiveAnswer", name)
            .Flag("phoneSentinelInLiveAnswer", phone)
            .Flag("websiteSentinelInLiveAnswer", website);

        var social = false;
        if (hasLead && website)
        {
            run.LeadRank = lead.GetProperty("rank").GetInt32();
            var (discovery, _) = await SendAsync(
                client,
                HttpMethod.Post,
                $"/api/searches/{run.SearchId:D}/results/{run.LeadRank}/social-discovery",
                "POST /api/searches/{id}/results/{rank}/social-discovery",
                new { websiteUrl = lead.GetProperty("websiteUrl").GetString() },
                cancellationToken);

            social = discovery.GetProperty("platforms").EnumerateArray()
                .SelectMany(platform => platform.GetProperty("candidates").EnumerateArray())
                .Any(candidate => Contains(candidate, "url", run.Sentinels.Social));
        }

        evidence.Flag("socialSentinelInDiscoveryAnswer", social);

        return userInputDistinct && found.Count == 2 && hasLead && name && phone && website && social;
    }

    /// <summary>
    /// Case 2 (R1, R2): save the sentinel business as a Lead, set its status and note, then search
    /// every textual column of the run's LeadGenSearch schema for every sentinel and find the
    /// Search, result, business identity and Lead rows the writes must have left.
    /// </summary>
    private static async Task<bool> WritesAsync(
        HttpClient client,
        ChecksSettings settings,
        Guid organizationId,
        RunState run,
        CaseEvidence evidence,
        CancellationToken cancellationToken)
    {
        var (saved, _) = await SendAsync(client, HttpMethod.Post, "/api/leads", "POST /api/leads", new
        {
            sourceSearchId = run.SearchId,
            rank = run.LeadRank,
            organizationId,
        }, cancellationToken);
        run.LeadId = saved.GetProperty("id").GetGuid();
        evidence.Flag("leadSaved", true);

        await SendAsync(client, HttpMethod.Put, $"/api/leads/{run.LeadId:D}", "PUT /api/leads/{id}", new
        {
            id = run.LeadId,
            status = TriageStatus,
            note = run.Note,
        }, cancellationToken);
        evidence.Flag("triageUpdated", true);

        var inspection = await FixtureDatabase.InspectAsync(
            settings.LeadGenSearchConnection,
            run.Sentinels.All,
            new ExpectedWrites(run.SearchId, run.Query, run.Location, run.LiveResults, run.LeadId, RetentionSentinels.LeadPlaceId, run.Note),
            cancellationToken);

        evidence.Count("tablesInSchema", inspection.Tables)
            .Count("columnsScanned", inspection.ColumnsScanned)
            .Count("sentinelOccurrences", inspection.SentinelOccurrences)
            .Count("searchRows", inspection.SearchRows)
            .Flag("queryAndLocationStored", inspection.QueryAndLocationStored)
            .Count("resultRows", inspection.ResultRows)
            .Flag("resultReferencesMatchLiveAnswer", inspection.ResultReferencesMatch)
            .Count("businessIdentityRows", inspection.BusinessIdentityRows)
            .Count("leadRows", inspection.LeadRows)
            .Flag("leadReferencesMatch", inspection.LeadReferencesMatch)
            .Flag("noteStored", inspection.NoteStored);

        return inspection.ColumnsScanned > 0
            && inspection.SentinelOccurrences == 0
            && inspection.SearchRows == 1
            && inspection.QueryAndLocationStored
            && inspection.ResultRows == run.LiveResults.Count
            && inspection.ResultReferencesMatch
            && inspection.BusinessIdentityRows == 1
            && inspection.LeadRows == 1
            && inspection.LeadReferencesMatch
            && inspection.NoteStored;
    }

    /// <summary>
    /// Case 3 (R3): the Search and the Lead reopened through the BFF hold their ids, the live answer's
    /// ranks and place ids and the user's triage, and no sentinel anywhere in either answer.
    /// </summary>
    private static async Task<bool> ReopenAsync(HttpClient client, RunState run, CaseEvidence evidence, CancellationToken cancellationToken)
    {
        var (search, searchBody) = await SendAsync(client, HttpMethod.Get, $"/api/searches/{run.SearchId:D}", "GET /api/searches/{id}", null, cancellationToken);
        var searchId = search.GetProperty("id").GetGuid() == run.SearchId;
        var references = search.GetProperty("results").EnumerateArray()
            .Select(result => (result.GetProperty("rank").GetInt32(), result.GetProperty("sourcePlaceId").GetString() ?? string.Empty))
            .SequenceEqual(run.LiveResults);
        var userInput = search.GetProperty("query").GetString() == run.Query && search.GetProperty("location").GetString() == run.Location;

        var (lead, leadBody) = await SendAsync(client, HttpMethod.Get, $"/api/leads/{run.LeadId:D}", "GET /api/leads/{id}", null, cancellationToken);
        var leadReferences = lead.GetProperty("id").GetGuid() == run.LeadId
            && lead.GetProperty("sourceSearchId").GetGuid() == run.SearchId
            && lead.GetProperty("sourcePlaceId").GetString() == RetentionSentinels.LeadPlaceId;
        var triage = lead.GetProperty("status").ValueKind == JsonValueKind.String
            && lead.GetProperty("status").GetString() == TriageStatus
            && lead.GetProperty("note").GetString() == run.Note;

        var occurrences = run.Sentinels.All.Count(sentinel =>
            searchBody.Contains(sentinel, StringComparison.OrdinalIgnoreCase)
            || leadBody.Contains(sentinel, StringComparison.OrdinalIgnoreCase));

        evidence.Flag("searchIdMatches", searchId)
            .Flag("searchReferencesMatchLiveAnswer", references)
            .Flag("searchUserInputMatches", userInput)
            .Flag("leadReferencesMatch", leadReferences)
            .Flag("leadTriageMatches", triage)
            .Count("sentinelsInReopenedAnswers", occurrences);

        return searchId && references && userInput && leadReferences && triage && occurrences == 0;
    }

    /// <summary>
    /// Case 4 (R4, R5), the runner's half of the exit contract: a handover naming a run whose
    /// directory is missing is refused before any check, and a report with a case that did not run or
    /// did not pass exits nonzero. A cleanup failure is folded in after this runner ends: start.ps1
    /// fails the report and exits 1 whenever cleanup leaves anything outstanding.
    /// </summary>
    private static CaseResult RefusalCase(ChecksSettings settings)
    {
        var evidence = new CaseEvidence();

        var missingRun = Guid.NewGuid().ToString("D");
        var missingDirectory = Path.Combine(Path.GetDirectoryName(settings.RunDirectory)!, missingRun);
        bool missingFixtureRefused;
        try
        {
            ChecksSettings.Read(settings.Suite, name => name switch
            {
                $"{ChecksSettings.Section}__RunId" => missingRun,
                $"{ChecksSettings.Section}__RunDirectory" => missingDirectory,
                _ => Environment.GetEnvironmentVariable(name),
            });
            missingFixtureRefused = false;
        }
        catch (InvalidOperationException)
        {
            missingFixtureRefused = true;
        }

        var notRun = CheckReport.For(settings.Suite, settings.RunId, settings.Commit, settings.WorkingTreeDirty, settings.Environment,
            TimeProvider.System.GetUtcNow(), [], "probe");
        var failed = CheckReport.For(settings.Suite, settings.RunId, settings.Commit, settings.WorkingTreeDirty, settings.Environment,
            TimeProvider.System.GetUtcNow(),
            settings.Suite.Cases.Select((id, index) => new CaseResult(id, index == 0 ? CaseOutcome.Fail : CaseOutcome.Pass, new CaseEvidence(), index == 0 ? "probe" : string.Empty)),
            "probe");

        evidence.Flag("missingFixtureRefused", missingFixtureRefused)
            .Flag("notRunCaseExitsNonzero", notRun.ExitCode != 0)
            .Flag("failedCaseExitsNonzero", failed.ExitCode != 0);

        var passed = missingFixtureRefused && notRun.ExitCode != 0 && failed.ExitCode != 0;
        return new CaseResult(ExitCase, passed ? CaseOutcome.Pass : CaseOutcome.Fail, evidence,
            passed ? string.Empty : "A missing fixture or a failed case did not refuse or exit nonzero.");
    }

    /// <summary>Runs one case: Not run when the case it builds on did not pass, Fail on any exception.</summary>
    private static async Task<CaseResult> CaseAsync(string id, CaseResult? dependsOn, Func<CaseEvidence, Task<bool>> check, CancellationToken cancellationToken)
    {
        var evidence = new CaseEvidence();
        if (dependsOn is not null && dependsOn.Outcome != CaseOutcome.Pass)
        {
            return new CaseResult(id, CaseOutcome.NotRun, evidence, $"{dependsOn.Id} did not pass.");
        }

        try
        {
            return await check(evidence)
                ? new CaseResult(id, CaseOutcome.Pass, evidence, string.Empty)
                : new CaseResult(id, CaseOutcome.Fail, evidence, "An assertion did not hold; see the evidence.");
        }
        catch (RetentionCheckException exception)
        {
            return new CaseResult(id, CaseOutcome.Fail, evidence, exception.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            return new CaseResult(id, CaseOutcome.Fail, evidence, $"The case failed with {exception.GetType().Name}.");
        }
    }

    /// <summary>The fixture user's organization and credentials, from the run's own files.</summary>
    private static (Guid OrganizationId, string Email, string Password) ReadUser(ChecksSettings settings)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(settings.FilePath(ChecksSettings.FixtureFile)));
        var user = fixture.RootElement.GetProperty("users").EnumerateArray()
            .FirstOrDefault(candidate => candidate.GetProperty("label").GetString() == UserLabel);
        if (user.ValueKind != JsonValueKind.Object)
        {
            throw new RetentionCheckException($"{ChecksSettings.FixtureFile} has no {UserLabel} user.");
        }

        var organizationId = user.GetProperty("organizationId").GetGuid();

        var path = settings.FilePath(CredentialsFile);
        if (!File.Exists(path))
        {
            throw new RetentionCheckException($"The run has no {CredentialsFile}.");
        }

        using var credentials = JsonDocument.Parse(File.ReadAllText(path));
        var entry = credentials.RootElement.GetProperty("users").EnumerateArray()
            .FirstOrDefault(candidate => candidate.GetProperty("label").GetString() == UserLabel);
        if (entry.ValueKind != JsonValueKind.Object
            || entry.GetProperty("email").GetString() is not { Length: > 0 } email
            || entry.GetProperty("password").GetString() is not { Length: > 0 } password)
        {
            throw new RetentionCheckException($"{CredentialsFile} has no credentials of the {UserLabel} user.");
        }

        return (organizationId, email, password);
    }

    private static async Task<string> SignInAsync(HttpClient client, string email, string password, CancellationToken cancellationToken)
    {
        using var response = await PostAsync(client, "/auth/sign-in", new { email, password }, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new RetentionCheckException($"POST /auth/sign-in answered {(int)response.StatusCode}.");
        }

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
        return body.TryGetProperty("token", out var token) && token.GetString() is { Length: > 0 } value
            ? value
            : throw new RetentionCheckException("POST /auth/sign-in returned no session token.");
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body, CancellationToken cancellationToken)
    {
        try
        {
            return await client.PostAsJsonAsync(path, body, Json, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new RetentionCheckException($"POST {path} got no answer.");
        }
    }

    /// <summary>
    /// Sends a request through the BFF and returns the result envelope's data and the raw body. A
    /// service answers with an envelope whatever happened, so the envelope, not the status, decides;
    /// a failure is reported by <paramref name="route"/>, never by its address or body.
    /// </summary>
    private static async Task<(JsonElement Data, string Body)> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string route,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json),
        };

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new RetentionCheckException($"{route} got no answer.");
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            JsonElement envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<JsonElement>(text, Json);
            }
            catch (JsonException)
            {
                throw new RetentionCheckException($"{route} answered {(int)response.StatusCode} without a result envelope.");
            }

            if (!response.IsSuccessStatusCode
                || envelope.ValueKind != JsonValueKind.Object
                || !envelope.TryGetProperty("isSuccess", out var success)
                || success.ValueKind != JsonValueKind.True)
            {
                var status = envelope.ValueKind == JsonValueKind.Object && envelope.TryGetProperty("statusCode", out var code)
                    ? code.ToString()
                    : ((int)response.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture);
                throw new RetentionCheckException($"{route} failed with status {status}.");
            }

            return (envelope.TryGetProperty("data", out var data) ? data.Clone() : default, text);
        }
    }

    private static bool Contains(JsonElement element, string property, string sentinel) =>
        element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String
        && value.GetString()!.Contains(sentinel, StringComparison.OrdinalIgnoreCase);

    /// <summary>What the cases of one invocation share: the user's input, the sentinels and the ids the writes produced.</summary>
    private sealed record RunState(string Query, string Location, string Note, RetentionSentinels Sentinels)
    {
        public Guid SearchId { get; set; }

        public int LeadRank { get; set; }

        public Guid LeadId { get; set; }

        public IReadOnlyList<(int Rank, string PlaceId)> LiveResults { get; set; } = [];
    }
}
