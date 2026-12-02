using System.Net;
using static Kmg.Lumini.LeadGen.Pilot.Checks.AuthorizationFixture;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>
/// The authorization suite (spec LG-037): the composed boundary of the LeadGen BFF - its session,
/// its auth routes, its proxy and its API fallback - in front of LeadGenSearch and Access, with
/// real sessions and grants made by <see cref="AuthorizationFixture"/>. Every case judges both the
/// HTTP status and the SDK Result envelope by the matrix of the spec's Contracts; a 200 whose
/// envelope failed is never a successful read. Loopback only: nothing here says anything about a
/// real ingress, TLS or internet exposure.
/// </summary>
internal static class AuthorizationChecks
{
    public const string ListCase = "Authorization_ListRoutes_ExcludeOtherOrganizationsAndDescendants";
    public const string DetailCase = "Authorization_ForeignDetail_DoesNotDiscloseEntity";
    public const string BearerCase = "Authorization_MissingMalformedAndWrongApplicationBearer_AreDenied";
    public const string MutationCase = "Authorization_ReadOnlyAndNoAccessMutations_HaveNoSideEffects";
    public const string RouteCase = "Authorization_WrongMethodAndSubpath_DoNotReturnSpaSuccess";
    public const string SignedOutCase = "Authorization_SignedOutBearer_CannotBeReused";

    /// <summary>A bearer no session store can hold: not the encoding of any session token.</summary>
    private const string MalformedAuthorization = "Bearer not a session token!";

    /// <summary>A list page large enough for every entity of one organization of the run.</summary>
    private const string ListQuery = "?skip=0&take=100";

    public static async Task<IReadOnlyList<CaseResult>> RunAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        AuthorizationFixture fixture;
        try
        {
            fixture = await CreateAsync(settings, sensitive, cancellationToken);
        }
        catch (AuthorizationCheckException exception)
        {
            throw new InvalidOperationException($"The authorization fixture could not be set up: {exception.Message}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // The exception's own message may quote a body or an address; only its type is reported.
            throw new InvalidOperationException($"The authorization fixture could not be set up ({exception.GetType().Name}).");
        }

        using var leadGen = Client(settings.LeadGenBff);
        var context = new SuiteContext(settings, fixture, leadGen, sensitive, cancellationToken);

        return
        [
            await CaseAsync(ListCase, evidence => ListsAsync(context, evidence), cancellationToken),
            await CaseAsync(DetailCase, evidence => DetailsAsync(context, evidence), cancellationToken),
            await CaseAsync(BearerCase, evidence => BearersAsync(context, evidence), cancellationToken),
            await CaseAsync(MutationCase, evidence => MutationsAsync(context, evidence), cancellationToken),
            await CaseAsync(RouteCase, evidence => RoutesAsync(context, evidence), cancellationToken),
            await CaseAsync(SignedOutCase, evidence => SignedOutAsync(context, evidence), cancellationToken),
        ];
    }

    /// <summary>
    /// R2: each list GET answers a successful Result holding <c>a</c>'s Search or Lead and nothing of
    /// <c>p</c>, <c>g</c> or <c>b</c>, while the same caller reads <c>g</c>'s by id - so the
    /// grandchild's exclusion is the list's own rule, not a missing grant.
    /// </summary>
    private static async Task<bool> ListsAsync(SuiteContext context, CaseEvidence evidence)
    {
        var token = await context.SignInAsync("list-reader");
        var seeds = context.Fixture.Seeds;
        var a = context.Fixture.A;

        var searches = await context.SendAsync(HttpMethod.Get, "/api/searches" + ListQuery, token, null, "GET /api/searches");
        var leads = await context.SendAsync(HttpMethod.Get, "/api/leads" + ListQuery, token, null, "GET /api/leads");
        var searchItems = searches.ListItems();
        var leadItems = leads.ListItems();

        var searchListed = searches.IsSuccessfulResult && searchItems.Any(item => item.Id == a.SearchId);
        var leadListed = leads.IsSuccessfulResult && leadItems.Any(item => item.Id == a.LeadId);
        var otherSearches = Others(seeds, "a").Count(seed => searchItems.Any(item => item.Id == seed.SearchId));
        var otherLeads = Others(seeds, "a").Count(seed => leadItems.Any(item => item.Id == seed.LeadId));
        var foreignOwners = searchItems.Count(item => item.OrganizationId != a.OrganizationId)
            + leadItems.Count(item => item.OrganizationId != a.OrganizationId);

        var g = seeds["g"];
        var grandchildSearch = await context.SendAsync(HttpMethod.Get, $"/api/searches/{g.SearchId:D}", token, null, "GET /api/searches/{id}");
        var grandchildLead = await context.SendAsync(HttpMethod.Get, $"/api/leads/{g.LeadId:D}", token, null, "GET /api/leads/{id}");
        var grandchildReadable = grandchildSearch.IsSuccessfulResult && grandchildLead.IsSuccessfulResult;

        evidence.Flag("searchListSucceeded", searches.IsSuccessfulResult)
            .Flag("leadListSucceeded", leads.IsSuccessfulResult)
            .Flag("activeSearchListed", searchListed)
            .Flag("activeLeadListed", leadListed)
            .Count("otherOrganizationSearchesListed", otherSearches)
            .Count("otherOrganizationLeadsListed", otherLeads)
            .Count("itemsOfAnotherOrganization", foreignOwners)
            .Flag("grandchildReadableById", grandchildReadable);

        return searchListed && leadListed && otherSearches == 0 && otherLeads == 0 && foreignOwners == 0 && grandchildReadable;
    }

    /// <summary>
    /// R2: the sibling <c>b</c>'s Search and Lead asked by id answer HTTP 200 with a failed Result of
    /// status 403 and no data, and nothing of them in the body; <c>a</c>'s own answer successfully.
    /// </summary>
    private static async Task<bool> DetailsAsync(SuiteContext context, CaseEvidence evidence)
    {
        var token = await context.SignInAsync("detail-reader");
        var a = context.Fixture.A;
        var b = context.Fixture.Seeds["b"];

        var ownSearch = await context.SendAsync(HttpMethod.Get, $"/api/searches/{a.SearchId:D}", token, null, "GET /api/searches/{id}");
        var ownLead = await context.SendAsync(HttpMethod.Get, $"/api/leads/{a.LeadId:D}", token, null, "GET /api/leads/{id}");
        var foreignSearch = await context.SendAsync(HttpMethod.Get, $"/api/searches/{b.SearchId:D}", token, null, "GET /api/searches/{id}");
        var foreignLead = await context.SendAsync(HttpMethod.Get, $"/api/leads/{b.LeadId:D}", token, null, "GET /api/leads/{id}");

        var searchRefused = foreignSearch.IsFailedResult(HttpStatusCode.Forbidden);
        var leadRefused = foreignLead.IsFailedResult(HttpStatusCode.Forbidden);
        var disclosed = Mentions(foreignSearch, b) || Mentions(foreignLead, b);

        evidence.Flag("ownSearchReadable", ownSearch.IsSuccessfulResult)
            .Flag("ownLeadReadable", ownLead.IsSuccessfulResult)
            .Flag("foreignSearchRefused403WithoutData", searchRefused)
            .Flag("foreignLeadRefused403WithoutData", leadRefused)
            .Flag("foreignEntityMentioned", disclosed);

        return ownSearch.IsSuccessfulResult && ownLead.IsSuccessfulResult && searchRefused && leadRefused && !disclosed;
    }

    /// <summary>
    /// R3: no bearer, a malformed bearer and a genuine Platform session give no LeadGen session, and
    /// the first two get a failed Result of status 401 from the Search list. The same user's own
    /// LeadGen session is the positive control.
    /// </summary>
    private static async Task<bool> BearersAsync(SuiteContext context, CaseEvidence evidence)
    {
        var missingSession = await context.SendRawAsync(HttpMethod.Get, "/auth/session", null, "GET /auth/session");
        var missingList = await context.SendRawAsync(HttpMethod.Get, "/api/searches" + ListQuery, null, "GET /api/searches");
        var malformedSession = await context.SendRawAsync(HttpMethod.Get, "/auth/session", MalformedAuthorization, "GET /auth/session");
        var malformedList = await context.SendRawAsync(HttpMethod.Get, "/api/searches" + ListQuery, MalformedAuthorization, "GET /api/searches");
        var platformSession = await context.SendRawAsync(HttpMethod.Get, "/auth/session", Bearer(context.Fixture.PlatformSession), "GET /auth/session");

        var token = await context.SignInAsync(PlatformSessionUser);
        var ownSession = await context.SendAsync(HttpMethod.Get, "/auth/session", token, null, "GET /auth/session");
        var ownList = await context.SendAsync(HttpMethod.Get, "/api/searches" + ListQuery, token, null, "GET /api/searches");

        evidence.Flag("missingBearerSignedOut", missingSession.IsSignedOutSession)
            .Flag("missingBearerList401WithoutData", missingList.IsFailedResult(HttpStatusCode.Unauthorized))
            .Flag("malformedBearerSignedOut", malformedSession.IsSignedOutSession)
            .Flag("malformedBearerList401WithoutData", malformedList.IsFailedResult(HttpStatusCode.Unauthorized))
            .Flag("platformSessionSignedOutInLeadGen", platformSession.IsSignedOutSession)
            .Flag("ownLeadGenSessionSignedIn", ownSession.IsSignedInSession)
            .Flag("ownLeadGenListSucceeded", ownList.IsSuccessfulResult);

        return missingSession.IsSignedOutSession
            && missingList.IsFailedResult(HttpStatusCode.Unauthorized)
            && malformedSession.IsSignedOutSession
            && malformedList.IsFailedResult(HttpStatusCode.Unauthorized)
            && platformSession.IsSignedOutSession
            && ownSession.IsSignedInSession
            && ownList.IsSuccessfulResult;
    }

    /// <summary>
    /// R3: the Search-only and Lead-only readers and the no-access user each try every Search and Lead
    /// write with an otherwise valid payload over <c>a</c>'s own entities, and the no-access user both
    /// lists. Each answers HTTP 200 with a failed Result of status 403 and no data, and the Search,
    /// result, identity and Lead rows, the reserved searches, the source requests and <c>a</c>'s Lead
    /// row are what they were before the first attempt.
    /// </summary>
    private static async Task<bool> MutationsAsync(SuiteContext context, CaseEvidence evidence)
    {
        var a = context.Fixture.A;
        var tokens = new[]
        {
            await context.SignInAsync("search-read"),
            await context.SignInAsync("lead-read"),
            await context.SignInAsync("no-access"),
        };

        var before = await FixtureDatabase.CountersAsync(context.Settings.LeadGenSearchConnection, a.LeadId, context.CancellationToken);
        evidence.Count("searchRowsBefore", before.Searches)
            .Count("leadRowsBefore", before.Leads)
            .Count("sourceRequestsBefore", before.SourceRequests)
            .Flag("watchedLeadPresentBefore", before.LeadFingerprint.Length > 0);

        var attempts = 0;
        var refused = 0;
        async Task Refused(HttpMethod method, string path, string token, object? body, string route)
        {
            attempts++;
            var answer = await context.SendAsync(method, path, token, body, route);
            refused += answer.IsFailedResult(HttpStatusCode.Forbidden) ? 1 : 0;
        }

        foreach (var token in tokens)
        {
            await Refused(HttpMethod.Post, "/api/searches", token, new
            {
                organizationId = a.OrganizationId,
                query = $"{SeedQuery} authz-refused-{context.Fixture.Nonce}",
                location = "Authz refused",
            }, "POST /api/searches");
            await Refused(HttpMethod.Post, "/api/leads", token, new
            {
                sourceSearchId = a.SearchId,
                rank = a.UnsavedRank,
                organizationId = a.OrganizationId,
            }, "POST /api/leads");
            await Refused(HttpMethod.Put, $"/api/leads/{a.LeadId:D}", token, new
            {
                id = a.LeadId,
                status = "Qualified",
                note = $"Refused authorization check {context.Fixture.Nonce}",
            }, "PUT /api/leads/{id}");
            await Refused(HttpMethod.Delete, $"/api/leads/{a.LeadId:D}", token, null, "DELETE /api/leads/{id}");
        }

        var noAccess = tokens[^1];
        await Refused(HttpMethod.Get, "/api/searches" + ListQuery, noAccess, null, "GET /api/searches");
        await Refused(HttpMethod.Get, "/api/leads" + ListQuery, noAccess, null, "GET /api/leads");

        var after = await FixtureDatabase.CountersAsync(context.Settings.LeadGenSearchConnection, a.LeadId, context.CancellationToken);
        var unchanged = after == before;

        evidence.Count("attempts", attempts)
            .Count("refused403WithoutData", refused)
            .Flag("searchRowsUnchanged", after.Searches == before.Searches)
            .Flag("searchResultRowsUnchanged", after.SearchResults == before.SearchResults)
            .Flag("businessIdentityRowsUnchanged", after.BusinessIdentities == before.BusinessIdentities)
            .Flag("leadRowsUnchanged", after.Leads == before.Leads)
            .Flag("reservedSearchesUnchanged", after.ReservedSearches == before.ReservedSearches)
            .Flag("sourceRequestsUnchanged", after.SourceRequests == before.SourceRequests)
            .Flag("watchedLeadUnchanged", before.LeadFingerprint.Length > 0 && after.LeadFingerprint == before.LeadFingerprint);

        return attempts > 0 && refused == attempts && unchanged && before.LeadFingerprint.Length > 0;
    }

    /// <summary>
    /// R4: a method no route admits and a path below a registered route answer 404 and no HTML
    /// document, though the caller is signed in; a client route outside <c>/api</c> still gets the SPA,
    /// so the fallback the check rules out is live.
    /// </summary>
    private static async Task<bool> RoutesAsync(SuiteContext context, CaseEvidence evidence)
    {
        var token = await context.SignInAsync("route-probe");
        var a = context.Fixture.A;
        var patch = new HttpMethod("PATCH");

        var probes = new[]
        {
            await context.SendAsync(patch, "/api/searches", token, null, "PATCH /api/searches"),
            await context.SendAsync(HttpMethod.Get, $"/api/searches/{a.SearchId:D}/extra", token, null, "GET /api/searches/{id}/extra"),
            await context.SendAsync(patch, "/api/leads", token, null, "PATCH /api/leads"),
            await context.SendAsync(HttpMethod.Get, $"/api/leads/{a.LeadId:D}/extra", token, null, "GET /api/leads/{id}/extra"),
        };
        var spa = await context.SendRawAsync(HttpMethod.Get, "/searches", null, "GET /searches");

        var notFound = probes.Count(probe => probe.Status == (int)HttpStatusCode.NotFound);
        var documents = probes.Count(probe => probe.IsSpaDocument);
        var spaServed = spa.Status == (int)HttpStatusCode.OK && spa.IsSpaDocument;

        evidence.Count("probes", probes.Length)
            .Count("answered404", notFound)
            .Count("answeredSpaDocument", documents)
            .Flag("clientRouteServesSpa", spaServed);

        return notFound == probes.Length && documents == 0 && spaServed;
    }

    /// <summary>
    /// R4: a LeadGen session that reads, then signs out, after which the same bearer gives no
    /// session and the Search list answers a failed Result of status 401 with no data.
    /// </summary>
    private static async Task<bool> SignedOutAsync(SuiteContext context, CaseEvidence evidence)
    {
        var token = await context.SignInAsync("signed-out");

        var sessionBefore = await context.SendAsync(HttpMethod.Get, "/auth/session", token, null, "GET /auth/session");
        var listBefore = await context.SendAsync(HttpMethod.Get, "/api/searches" + ListQuery, token, null, "GET /api/searches");
        var signOut = await context.SendAsync(HttpMethod.Post, "/auth/sign-out", token, null, "POST /auth/sign-out");
        var sessionAfter = await context.SendAsync(HttpMethod.Get, "/auth/session", token, null, "GET /auth/session");
        var listAfter = await context.SendAsync(HttpMethod.Get, "/api/searches" + ListQuery, token, null, "GET /api/searches");

        var signedOut = signOut.Status is >= 200 and < 300;
        evidence.Flag("sessionSignedInBefore", sessionBefore.IsSignedInSession)
            .Flag("listSucceededBefore", listBefore.IsSuccessfulResult)
            .Flag("signOutAccepted", signedOut)
            .Flag("sessionSignedOutAfter", sessionAfter.IsSignedOutSession)
            .Flag("list401WithoutDataAfter", listAfter.IsFailedResult(HttpStatusCode.Unauthorized));

        return sessionBefore.IsSignedInSession
            && listBefore.IsSuccessfulResult
            && signedOut
            && sessionAfter.IsSignedOutSession
            && listAfter.IsFailedResult(HttpStatusCode.Unauthorized);
    }

    private static IEnumerable<AuthorizationSeed> Others(IReadOnlyDictionary<string, AuthorizationSeed> seeds, string organization) =>
        seeds.Values.Where(seed => seed.Organization != organization);

    /// <summary>Whether a refusal names the refused entity's ids anywhere in its body.</summary>
    private static bool Mentions(BffAnswer answer, AuthorizationSeed seed) =>
        answer.Body.Contains(seed.SearchId.ToString("D"), StringComparison.OrdinalIgnoreCase)
        || answer.Body.Contains(seed.LeadId.ToString("D"), StringComparison.OrdinalIgnoreCase)
        || answer.Body.Contains(seed.OrganizationId.ToString("D"), StringComparison.OrdinalIgnoreCase);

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

    /// <summary>What every case of one invocation shares: the run, its fixture and the LeadGen BFF client.</summary>
    private sealed record SuiteContext(
        ChecksSettings Settings,
        AuthorizationFixture Fixture,
        HttpClient LeadGen,
        ICollection<string> Sensitive,
        CancellationToken CancellationToken)
    {
        public Task<string> SignInAsync(string label) =>
            SignInLeadGenAsync(LeadGen, Fixture.User(label), Sensitive, CancellationToken);

        public Task<BffAnswer> SendAsync(HttpMethod method, string path, string token, object? body, string route) =>
            AuthorizationFixture.SendAsync(LeadGen, method, path, Bearer(token), body, route, CancellationToken);

        public Task<BffAnswer> SendRawAsync(HttpMethod method, string path, string? authorization, string route) =>
            AuthorizationFixture.SendAsync(LeadGen, method, path, authorization, null, route, CancellationToken);
    }
}
