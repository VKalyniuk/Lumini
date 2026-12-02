using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Kmg.Lumini.LeadGen.Pilot.AppHost;

/// <summary>The run's generated administrator password and the BFF endpoints the fixture is made through.</summary>
internal sealed record PilotAccess(string AdministratorPassword, EndpointReference PlatformBff, EndpointReference LeadGenBff);

/// <summary>Whether the run's setup failed, so the AppHost exits nonzero.</summary>
internal sealed class PilotOutcome
{
    public bool Failed { get; set; }
}

/// <summary>
/// Creates the run's disposable organizations, roles and users once both BFFs are healthy, through
/// the ordinary authenticated Platform routes an administrator uses - never through SQL or a
/// replaced caller (spec LG-020, R2 and Contracts). Writes what it created to <c>fixture.json</c>,
/// without credentials, and the generated credentials to <c>credentials.json</c> alone.
/// </summary>
/// <remarks>
/// Every entity lives under the seeded LeadGen Platform organization and carries the run's prefix.
/// A user is invited into the Platform application at their organization, as the Platform's own
/// pages do, given a LeadGen membership there unless their row says otherwise, and given their
/// role. Each gets a first password through <c>/auth/users/{userId}/password</c>; every user but
/// <c>must-change</c> then replaces it through <c>/auth/change-password</c>, so only that one still
/// meets the password-change gate.
/// </remarks>
internal sealed class PilotFixture(
    PilotRun run,
    PilotAccess access,
    PilotOutcome outcome,
    ResourceNotificationService notifications,
    IHostApplicationLifetime lifetime,
    ILogger<PilotFixture> logger) : BackgroundService
{
    public const string FixtureFile = "fixture.json";

    public const string CredentialsFile = "credentials.json";

    /// <summary>The longest the fixture waits for both BFFs to become healthy before the run fails.</summary>
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromMinutes(10);

    // The seeded rows the fixture builds under (Access's Organization, Application and User).
    private static readonly Guid LeadGenPlatformOrganizationId = new("00000000-0000-0000-0000-000000000003");
    private static readonly Guid PlatformApplicationId = new("a2000000-0000-0000-0000-000000000001");
    private static readonly Guid LeadGenApplicationId = new("a2000000-0000-0000-0000-000000000003");
    private const string AdministratorEmail = "admin@lumini.local";

    // Access's entity-type catalog: Search and Lead.
    private const int SearchEntityType = 7;
    private const int LeadEntityType = 8;

    private const string Platform = "platform";
    private const string LeadGen = "leadgen";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static readonly (string Label, string? Parent)[] Organizations =
    [
        ("a", null),
        ("a-child", "a"),
        ("b", null),
    ];

    private static readonly (string Label, string Organization, (int EntityType, string Access)[] Accesses)[] Roles =
    [
        ("search-only", "a", [(SearchEntityType, "Write")]),
        ("lead-only", "a", [(LeadEntityType, "Write")]),
        ("combined-read", "a", [(SearchEntityType, "Read"), (LeadEntityType, "Read")]),
        ("combined-write", "a", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
        ("b-combined-write", "b", [(SearchEntityType, "Write"), (LeadEntityType, "Write")]),
    ];

    /// <summary>
    /// The users: their organization, the application their role is assigned in (none for no
    /// role), and whether they get a LeadGen membership. <c>wrong-application</c> holds LeadGen's
    /// permissions on their Platform membership only.
    /// </summary>
    private static readonly (string Label, string Organization, string? Role, string RoleApplication, bool LeadGenMember)[] Users =
    [
        ("search-only", "a", "search-only", LeadGen, true),
        ("lead-only", "a", "lead-only", LeadGen, true),
        ("combined-read", "a", "combined-read", LeadGen, true),
        ("combined-write", "a", "combined-write", LeadGen, true),
        ("must-change", "a", "combined-write", LeadGen, true),
        ("no-access", "a", null, LeadGen, true),
        ("wrong-application", "a", "combined-write", Platform, false),
        ("b-combined-write", "b", "b-combined-write", LeadGen, true),
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            using (var ready = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken))
            {
                ready.CancelAfter(ReadyTimeout);
                await notifications.WaitForResourceHealthyAsync(access.PlatformBff.Resource.Name, ready.Token);
                await notifications.WaitForResourceHealthyAsync(access.LeadGenBff.Resource.Name, ready.Token);
            }

            await SetUpAsync(stoppingToken);
            logger.LogInformation(
                "Pilot run {RunId} is ready: Platform BFF {PlatformBff}, LeadGen BFF {LeadGenBff}. Fixture in {Fixture}, credentials in {Credentials}.",
                run.RunId,
                access.PlatformBff.Url,
                access.LeadGenBff.Url,
                run.FilePath(FixtureFile),
                run.FilePath(CredentialsFile));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The run was stopped before its fixture was complete.
        }
        catch (Exception exception)
        {
            logger.LogCritical("Pilot run {RunId}: the fixture could not be set up: {Reason}", run.RunId, exception.Message);
            outcome.Failed = true;
            lifetime.StopApplication();
        }
    }

    private async Task SetUpAsync(CancellationToken cancellationToken)
    {
        using var platform = new HttpClient { BaseAddress = new Uri(access.PlatformBff.Url) };
        var administrator = await SignInAsync(platform, AdministratorEmail, access.AdministratorPassword, cancellationToken);

        var organizations = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var (label, parent) in Organizations)
        {
            organizations[label] = await CreateAsync(platform, administrator, "/api/organizations", new
            {
                parentId = parent is null ? LeadGenPlatformOrganizationId : organizations[parent],
                name = $"{run.Prefix} {label}",
            }, cancellationToken);
        }

        var roles = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var (label, organization, accesses) in Roles)
        {
            roles[label] = await CreateAsync(platform, administrator, "/api/roles", new
            {
                organizationId = organizations[organization],
                name = $"{run.Prefix} {label}",
                accesses = accesses.Select(grant => new { entityTypeAccessId = grant.EntityType, access = grant.Access }),
            }, cancellationToken);
        }

        var users = new List<object>();
        var credentials = new List<object>();
        foreach (var (label, organization, role, roleApplication, leadGenMember) in Users)
        {
            var email = $"{label}.{run.Prefix}@pilot.invalid";
            var organizationId = organizations[organization];
            var userId = await CreateAsync(platform, administrator, "/api/users/invitations", new
            {
                organizationId,
                firstName = "Pilot",
                lastName = label,
                email,
            }, cancellationToken);

            if (leadGenMember)
            {
                await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships", new
                {
                    applicationId = LeadGenApplicationId,
                    organizationId,
                }, cancellationToken);
            }

            var roleApplicationId = roleApplication == LeadGen ? LeadGenApplicationId : PlatformApplicationId;
            if (role is not null)
            {
                await CommandAsync(platform, administrator, $"/api/users/{userId}/memberships/{roleApplicationId}/roles", new
                {
                    roleId = roles[role],
                }, cancellationToken);
            }

            var password = NewPassword();
            await SendAsync(platform, administrator, HttpMethod.Post, $"/auth/users/{userId}/password", new { password }, cancellationToken);

            var mustChange = label == "must-change";
            if (!mustChange)
            {
                var own = await SignInAsync(platform, email, password, cancellationToken);
                var replaced = NewPassword();
                await SendAsync(platform, own, HttpMethod.Post, "/auth/change-password", new
                {
                    currentPassword = password,
                    newPassword = replaced,
                }, cancellationToken);
                await SendAsync(platform, own, HttpMethod.Post, "/auth/sign-out", null, cancellationToken);
                password = replaced;
            }

            users.Add(new
            {
                label,
                id = userId,
                email,
                organizationId,
                activeOrganizationId = organizationId,
                memberships = leadGenMember ? new[] { Platform, LeadGen } : [Platform],
                role,
                roleId = role is null ? (Guid?)null : roles[role],
                roleApplication = role is null ? null : roleApplication,
                mustChangePassword = mustChange,
            });
            credentials.Add(new { label, email, password });
        }

        await SendAsync(platform, administrator, HttpMethod.Post, "/auth/sign-out", null, cancellationToken);

        RunFiles.Write(run, FixtureFile, new
        {
            runId = run.RunId,
            scenario = run.Scenario,
            prefix = run.Prefix,
            platformBff = access.PlatformBff.Url,
            leadGenBff = access.LeadGenBff.Url,
            parentOrganizationId = LeadGenPlatformOrganizationId,
            organizations = Organizations.Select(organization => new
            {
                label = organization.Label,
                id = organizations[organization.Label],
                name = $"{run.Prefix} {organization.Label}",
                parentId = organization.Parent is null ? LeadGenPlatformOrganizationId : organizations[organization.Parent],
            }),
            roles = Roles.Select(role => new
            {
                label = role.Label,
                id = roles[role.Label],
                organizationId = organizations[role.Organization],
                accesses = role.Accesses.Select(grant => new { entityTypeAccessId = grant.EntityType, access = grant.Access }),
            }),
            users,
        });

        RunFiles.Write(run, CredentialsFile, new
        {
            runId = run.RunId,
            administrator = new { email = AdministratorEmail, password = access.AdministratorPassword },
            users = credentials,
        });
    }

    /// <summary>A password the run generates; nothing outside the run directory ever holds it.</summary>
    public static string NewPassword() =>
        RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789", 24);

    private static async Task<string> SignInAsync(HttpClient client, string email, string password, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync("/auth/sign-in", new { email, password }, Json, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Sign-in of {email} answered {(int)response.StatusCode}.");
        }

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
        return body.GetProperty("token").GetString()
            ?? throw new InvalidOperationException($"Sign-in of {email} returned no session token.");
    }

    /// <summary>A proxied Access create, whose envelope carries the new entity's id.</summary>
    private static async Task<Guid> CreateAsync(HttpClient client, string token, string path, object body, CancellationToken cancellationToken)
    {
        var data = await CommandAsync(client, token, path, body, cancellationToken);
        return data.GetGuid();
    }

    /// <summary>
    /// A proxied Access command. Access answers 200 with a result envelope whatever happened, so
    /// the envelope, not the status, says whether it succeeded.
    /// </summary>
    private static async Task<JsonElement> CommandAsync(HttpClient client, string token, string path, object body, CancellationToken cancellationToken)
    {
        using var response = await SendRawAsync(client, token, HttpMethod.Post, path, body, cancellationToken);
        var envelope = await response.Content.ReadFromJsonAsync<JsonElement>(Json, cancellationToken);
        if (!envelope.TryGetProperty("isSuccess", out var success) || !success.GetBoolean())
        {
            var status = envelope.TryGetProperty("statusCode", out var code) ? code.ToString() : "unknown";
            throw new InvalidOperationException($"POST {path} failed with status {status}.");
        }

        return envelope.TryGetProperty("data", out var data) ? data : default;
    }

    private static async Task SendAsync(HttpClient client, string token, HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendRawAsync(client, token, method, path, body, cancellationToken);
    }

    private static async Task<HttpResponseMessage> SendRawAsync(
        HttpClient client,
        string token,
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = body is null ? null : JsonContent.Create(body, options: Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            throw new InvalidOperationException($"{method} {path} answered {(int)response.StatusCode}.");
        }

        return response;
    }
}
