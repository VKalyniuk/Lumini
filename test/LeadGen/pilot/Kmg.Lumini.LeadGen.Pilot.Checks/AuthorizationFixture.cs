using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Pilot.Checks;

/// <summary>A check of the authorization suite that did not hold; its message is fixed text, never a value.</summary>
internal sealed class AuthorizationCheckException(string message) : Exception(message);

/// <summary>A user the authorization suite created, with the password it set; never written to a report.</summary>
internal sealed record AuthorizationUser(string Label, string Email, string Password, Guid OrganizationId);

/// <summary>The Search and the Lead seeded in one organization, and a rank of that Search no Lead was saved from.</summary>
internal sealed record AuthorizationSeed(string Organization, Guid OrganizationId, Guid SearchId, Guid LeadId, int UnsavedRank);

/// <summary>
/// The organizations, users and seeded entities of the authorization suite (spec LG-037, R1). Made
/// through the ordinary authenticated routes an administrator and a user use - the Platform BFF's
/// administration and the LeadGen BFF's Search and Lead writes - as the pilot fixture is, never
/// through SQL, a replaced caller or a manufactured token.
/// </summary>
/// <remarks>
/// Under the run's LeadGen Platform organization: parent <c>p</c>; its children <c>a</c> and
/// <c>b</c>; <c>a</c>'s child <c>a-child</c> and grandchild <c>g</c>. A role held in <c>a</c> reaches
/// <c>a-child</c> and <c>g</c>, so a list that excludes <c>g</c> excludes a record its caller may
/// read. Each of <c>p</c>, <c>a</c>, <c>g</c> and <c>b</c> gets one Search and one Lead from its own
/// writer; every tested user is a LeadGen member of <c>a</c>, each case its own users, and
/// <c>session-user</c> keeps its Platform session for the wrong-application case.
/// </remarks>
internal sealed class AuthorizationFixture
{
    public const string SeedQuery = "pilot-duplicates";

    /// <summary>The run's generated passwords, written by the pilot AppHost's fixture.</summary>
    private const string CredentialsFile = "credentials.json";

    // Seeded rows of Access the suite builds with (Application ids, entity-type catalog).
    internal static readonly Guid LeadGenApplicationId = new("a2000000-0000-0000-0000-000000000003");
    internal const int SearchEntityType = 7;
    internal const int LeadEntityType = 8;

    /// <summary>The longest a sign-in waits out the per-address rate limit of a BFF, per attempt.</summary>
    private static readonly TimeSpan RateLimitWindow = TimeSpan.FromSeconds(61);

    private const int SignInAttempts = 3;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly (string Label, string? Parent)[] Organizations =
    [
        ("p", null),
        ("a", "p"),
        ("a-child", "a"),
        ("g", "a-child"),
        ("b", "p"),
    ];

    private static readonly (string Label, string Organization, (int EntityType, string Access)[] Accesses)[] Roles =
    [
        ("p-write", "p", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
        ("a-write", "a", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
        ("g-write", "g", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
        ("b-write", "b", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
        ("a-combined-read", "a", [(SearchEntityType, "Read"), (LeadEntityType, "Read")]),
        ("a-search-read", "a", [(SearchEntityType, "Read")]),
        ("a-lead-read", "a", [(LeadEntityType, "Read")]),
    ];

    /// <summary>The writers seed; every other user belongs to one case only.</summary>
    private static readonly (string Label, string Organization, string? Role)[] Users =
    [
        ("p-writer", "p", "p-write"),
        ("a-writer", "a", "a-write"),
        ("g-writer", "g", "g-write"),
        ("b-writer", "b", "b-write"),
        ("list-reader", "a", "a-combined-read"),
        ("detail-reader", "a", "a-combined-read"),
        ("session-user", "a", "a-combined-read"),
        ("search-read", "a", "a-search-read"),
        ("lead-read", "a", "a-lead-read"),
        ("no-access", "a", null),
        ("route-probe", "a", "a-combined-read"),
        ("signed-out", "a", "a-combined-read"),
    ];

    /// <summary>The user whose Platform session is kept and presented to LeadGen.</summary>
    public const string PlatformSessionUser = "session-user";

    private static readonly string[] SeededOrganizations = ["p", "a", "g", "b"];

    private AuthorizationFixture(
        string nonce,
        IReadOnlyDictionary<string, AuthorizationUser> users,
        IReadOnlyDictionary<string, AuthorizationSeed> seeds,
        string platformSession)
    {
        Nonce = nonce;
        UsersByLabel = users;
        Seeds = seeds;
        PlatformSession = platformSession;
    }

    /// <summary>The suite's per-invocation nonce; it marks every query the suite sends.</summary>
    public string Nonce { get; }

    public IReadOnlyDictionary<string, AuthorizationUser> UsersByLabel { get; }

    /// <summary>The seeds of <c>p</c>, <c>a</c>, <c>g</c> and <c>b</c>, by organization label.</summary>
    public IReadOnlyDictionary<string, AuthorizationSeed> Seeds { get; }

    /// <summary>A genuine, signed-in Platform session of <see cref="PlatformSessionUser"/>.</summary>
    public string PlatformSession { get; }

    public AuthorizationSeed A => Seeds["a"];

    public AuthorizationUser User(string label) => UsersByLabel[label];

    /// <summary>
    /// Builds the topology, seeds it and checks the seeds are stored before any case runs. Every
    /// password and session token is added to <paramref name="sensitive"/> before it is sent.
    /// </summary>
    /// <exception cref="AuthorizationCheckException">A step was refused or a seed is not stored.</exception>
    public static async Task<AuthorizationFixture> CreateAsync(
        ChecksSettings settings,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var (prefix, parentId) = ReadFixture(settings);
        var (administratorEmail, administratorPassword) = ReadAdministrator(settings);
        sensitive.Add(administratorPassword);

        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8));

        using var platform = Client(settings.PlatformBff);
        var administrator = await SignInAsync(platform, administratorEmail, administratorPassword, "Platform", cancellationToken);
        sensitive.Add(administrator);

        var organizations = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var (label, parent) in Organizations)
        {
            organizations[label] = await CreateAsync(platform, administrator, "/api/organizations", new
            {
                parentId = parent is null ? parentId : organizations[parent],
                name = $"{prefix} authz-{nonce} {label}",
            }, cancellationToken);
        }

        var roles = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var (label, organization, accesses) in Roles)
        {
            roles[label] = await CreateAsync(platform, administrator, "/api/roles", new
            {
                organizationId = organizations[organization],
                name = $"{prefix} authz-{nonce} {label}",
                accesses = accesses.Select(grant => new { entityTypeAccessId = grant.EntityType, access = grant.Access }),
            }, cancellationToken);
        }

        var users = new Dictionary<string, AuthorizationUser>(StringComparer.Ordinal);
        var platformSession = string.Empty;
        foreach (var (label, organization, role) in Users)
        {
            var email = $"authz-{label}.{nonce}.{prefix}@pilot.invalid";
            var organizationId = organizations[organization];
            var userId = await CreateAsync(platform, administrator, "/api/users/invitations", new
            {
                organizationId,
                firstName = "Pilot",
                lastName = $"authz {label}",
                email,
            }, cancellationToken);

            await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships", new
            {
                applicationId = LeadGenApplicationId,
                organizationId,
            }, cancellationToken);

            if (role is not null)
            {
                await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships/{LeadGenApplicationId}/roles", new
                {
                    roleId = roles[role],
                }, cancellationToken);
            }

            // A first password, replaced by the user, so no session of the suite meets the
            // password-change gate.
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

            if (label == PlatformSessionUser)
            {
                platformSession = own;
            }
            else
            {
                await ExpectAsync(platform, own, HttpMethod.Post, "/auth/sign-out", null, "POST /auth/sign-out", cancellationToken);
            }

            users[label] = new AuthorizationUser(label, email, password, organizationId);
        }

        await ExpectAsync(platform, administrator, HttpMethod.Post, "/auth/sign-out", null, "POST /auth/sign-out", cancellationToken);

        using var leadGen = Client(settings.LeadGenBff);
        var seeds = new Dictionary<string, AuthorizationSeed>(StringComparer.Ordinal);
        foreach (var organization in SeededOrganizations)
        {
            seeds[organization] = await SeedAsync(leadGen, users[$"{organization}-writer"], organization, nonce, sensitive, cancellationToken);
        }

        var stored = await FixtureDatabase.StoredSeedsAsync(
            settings.LeadGenSearchConnection,
            [.. seeds.Values.Select(seed => (seed.SearchId, seed.LeadId, seed.OrganizationId))],
            cancellationToken);
        if (stored != SeededOrganizations.Length)
        {
            throw new AuthorizationCheckException("A seeded Search or Lead is not stored in its organization.");
        }

        return new AuthorizationFixture(nonce, users, seeds, platformSession);
    }

    /// <summary>A LeadGen session of <paramref name="user"/>, its token added to <paramref name="sensitive"/>.</summary>
    public static async Task<string> SignInLeadGenAsync(HttpClient leadGen, AuthorizationUser user, ICollection<string> sensitive, CancellationToken cancellationToken)
    {
        var token = await SignInAsync(leadGen, user.Email, user.Password, "LeadGen", cancellationToken);
        sensitive.Add(token);
        return token;
    }

    /// <summary>A client of one BFF of the run; it holds no bearer, each request names its own.</summary>
    public static HttpClient Client(Uri bff) => new() { BaseAddress = bff, Timeout = TimeSpan.FromMinutes(3) };

    /// <summary>
    /// Sends one request through a BFF and returns its answer whatever it is. <paramref name="authorization"/>
    /// is the whole Authorization header value, sent without validation so a malformed bearer
    /// reaches the BFF as written; a failure is reported by <paramref name="route"/>, never by its
    /// address or body.
    /// </summary>
    public static async Task<BffAnswer> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string? authorization,
        object? body,
        string route,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json),
        };
        if (authorization is not null)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }

        try
        {
            using var response = await client.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            return new BffAnswer((int)response.StatusCode, response.Content.Headers.ContentType?.MediaType, text);
        }
        catch (HttpRequestException)
        {
            throw new AuthorizationCheckException($"{route} got no answer.");
        }
    }

    public static string Bearer(string token) => $"Bearer {token}";

    /// <summary>A setup request that must succeed with a successful Result envelope; returns the envelope's data.</summary>
    public static async Task<JsonElement> ExpectSuccessAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        string token,
        object? body,
        string route,
        CancellationToken cancellationToken)
    {
        var answer = await SendAsync(client, method, path, Bearer(token), body, route, cancellationToken);
        return answer.IsSuccessEnvelope
            ? answer.Data
            : throw new AuthorizationCheckException($"{route} did not answer a successful Result (HTTP {answer.Status}).");
    }

    /// <summary>One organization's Search and Lead, written by its own writer through the LeadGen BFF.</summary>
    private static async Task<AuthorizationSeed> SeedAsync(
        HttpClient leadGen,
        AuthorizationUser writer,
        string organization,
        string nonce,
        ICollection<string> sensitive,
        CancellationToken cancellationToken)
    {
        var token = await SignInLeadGenAsync(leadGen, writer, sensitive, cancellationToken);

        var search = await ExpectSuccessAsync(leadGen, HttpMethod.Post, "/api/searches", token, new
        {
            organizationId = writer.OrganizationId,
            query = $"{SeedQuery} authz-{organization}-{nonce}",
            location = $"Authz {organization}",
        }, "POST /api/searches", cancellationToken);

        var ranks = search.TryGetProperty("results", out var results) && results.ValueKind == JsonValueKind.Array
            ? results.EnumerateArray().Select(result => result.GetProperty("rank").GetInt32()).ToList()
            : [];
        if (ranks.Count < 2)
        {
            throw new AuthorizationCheckException("A seed Search did not answer at least two businesses.");
        }

        var searchId = search.GetProperty("id").GetGuid();
        var lead = await ExpectSuccessAsync(leadGen, HttpMethod.Post, "/api/leads", token, new
        {
            sourceSearchId = searchId,
            rank = ranks[0],
            organizationId = writer.OrganizationId,
        }, "POST /api/leads", cancellationToken);

        var signOut = await SendAsync(leadGen, HttpMethod.Post, "/auth/sign-out", Bearer(token), null, "POST /auth/sign-out", cancellationToken);
        if (signOut.Status is < 200 or >= 300)
        {
            throw new AuthorizationCheckException($"POST /auth/sign-out answered {signOut.Status}.");
        }

        return new AuthorizationSeed(organization, writer.OrganizationId, searchId, lead.GetProperty("id").GetGuid(), ranks[1]);
    }

    /// <summary>
    /// Signs in through a BFF's <c>/auth/sign-in</c>. Every BFF of the run is reached from loopback,
    /// so one address's sign-in limit covers the whole suite: a 429 is waited out, up to
    /// <see cref="SignInAttempts"/> times, and never counted as a refusal of the user.
    /// </summary>
    internal static async Task<string> SignInAsync(HttpClient client, string email, string password, string bff, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync("/auth/sign-in", new { email, password }, Json, cancellationToken);
            }
            catch (HttpRequestException)
            {
                throw new AuthorizationCheckException($"POST /auth/sign-in of the {bff} BFF got no answer.");
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < SignInAttempts)
                {
                    await Task.Delay(RateLimitWindow, cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new AuthorizationCheckException($"POST /auth/sign-in of the {bff} BFF answered {(int)response.StatusCode}.");
                }

                var body = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
                return body.TryGetProperty("token", out var token) && token.GetString() is { Length: > 0 } value
                    ? value
                    : throw new AuthorizationCheckException($"POST /auth/sign-in of the {bff} BFF returned no session token.");
            }
        }
    }

    /// <summary>A proxied Access create, whose envelope carries the new entity's id.</summary>
    internal static async Task<Guid> CreateAsync(HttpClient client, string token, string path, object body, CancellationToken cancellationToken)
    {
        var data = await CommandAsync(client, token, path, body, cancellationToken);
        return data.ValueKind == JsonValueKind.String && data.TryGetGuid(out var id)
            ? id
            : throw new AuthorizationCheckException($"POST {path} returned no id.");
    }

    /// <summary>A proxied Access command; its envelope, not its status, says whether it succeeded.</summary>
    internal static Task<JsonElement> CommandAsync(HttpClient client, string token, string path, object body, CancellationToken cancellationToken) =>
        ExpectSuccessAsync(client, HttpMethod.Post, path, token, body, $"POST {Route(path)}", cancellationToken);

    /// <summary>A BFF auth request that must answer 2xx.</summary>
    internal static async Task ExpectAsync(
        HttpClient client,
        string token,
        HttpMethod method,
        string path,
        object? body,
        string route,
        CancellationToken cancellationToken)
    {
        var answer = await SendAsync(client, method, path, Bearer(token), body, route, cancellationToken);
        if (answer.Status is < 200 or >= 300)
        {
            throw new AuthorizationCheckException($"{route} answered {answer.Status}.");
        }
    }

    /// <summary>A path with its ids replaced, so a failure names the route and no value.</summary>
    private static string Route(string path) =>
        string.Join('/', path.Split('/').Select(segment => Guid.TryParse(segment, out _) ? "{id}" : segment));

    internal static (string Prefix, Guid ParentId) ReadFixture(ChecksSettings settings)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(settings.FilePath(ChecksSettings.FixtureFile)));
        var root = fixture.RootElement;
        if (!root.TryGetProperty("prefix", out var prefix) || prefix.GetString() is not { Length: > 0 } text
            || !root.TryGetProperty("parentOrganizationId", out var parent) || !parent.TryGetGuid(out var parentId))
        {
            throw new AuthorizationCheckException($"{ChecksSettings.FixtureFile} has no prefix or parent organization.");
        }

        return (text, parentId);
    }

    internal static (string Email, string Password) ReadAdministrator(ChecksSettings settings)
    {
        var path = settings.FilePath(CredentialsFile);
        if (!File.Exists(path))
        {
            throw new AuthorizationCheckException($"The run has no {CredentialsFile}.");
        }

        using var credentials = JsonDocument.Parse(File.ReadAllText(path));
        if (!credentials.RootElement.TryGetProperty("administrator", out var administrator)
            || administrator.ValueKind != JsonValueKind.Object
            || !administrator.TryGetProperty("email", out var email) || email.GetString() is not { Length: > 0 } address
            || !administrator.TryGetProperty("password", out var password) || password.GetString() is not { Length: > 0 } secret)
        {
            throw new AuthorizationCheckException($"{CredentialsFile} has no administrator credentials.");
        }

        return (address, secret);
    }

    /// <summary>A password the suite generates, as the pilot fixture generates its own.</summary>
    internal static string NewPassword() =>
        RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789", 24);
}
