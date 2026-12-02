using System.Security.Cryptography;
using Aspire.Hosting.ApplicationModel;
using Kmg.Lumini.LeadGen.Pilot.AppHost;
using Microsoft.Extensions.DependencyInjection;

// The LeadGen pilot verification fixture (spec LG-020, Contracts): the production resource names,
// issuer, audiences and service references of src/Host/Kmg.Lumini.AppHost, for the resources the
// LeadGen pilot needs, with every dependency fresh for one run. Started by start.ps1 only.
//
// With a check suite (spec LG-036, R4) it also runs the published check runner once the BFFs are
// healthy, and stops the whole run when the runner ends.
//
// Exit codes: 0 after a clean stop, 1 when the fixture could not be set up or the check runner did not
// exit 0, 2 when the run handed over by start.ps1 is missing or inconsistent.
var builder = DistributedApplication.CreateBuilder(args);

PilotRun run;
try
{
    run = PilotRun.Read(builder.Configuration, Environment.GetEnvironmentVariables());
}
catch (InvalidOperationException exception)
{
    await Console.Error.WriteLineAsync($"Pilot AppHost: {exception.Message}");
    return 2;
}

var environment = PilotRun.EnvironmentName;

// PostgreSQL, RabbitMQ and Valkey as containers of this run alone: no data volume, no dev database,
// a generated password each, a name and labels that tie them to the run for cleanup.ps1.
var postgres = Owned(builder.AddPostgres("postgres"));
var accessDb = postgres.AddDatabase("access", databaseName: "lumini");
var bffDb = postgres.AddDatabase("bff", databaseName: "lumini");
var leadGenSearchDb = postgres.AddDatabase("leadgensearch", databaseName: "lumini");
var messaging = Owned(builder.AddRabbitMQ("messaging"));
var cache = Owned(builder.AddValkey("cache").WithImageTag("9.0.7"));

// Generated per run, never read from configuration: the caller token signing key and the seeded
// administrator's first password.
var callerTokenIssuer = "lumini:bff";
var accessAudience = "lumini:access";
var leadGenSearchAudience = "lumini:leadgensearch";
var callerTokenKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
var administratorPassword = PilotFixture.NewPassword();

var accessApi = InEnvironment(builder.AddProject<Projects.Kmg_Lumini_Access_Api>("accessapi", launchProfileName: null))
    .WithHttpEndpoint()
    .WithHttpHealthCheck("/health")
    .WithReference(accessDb)
    .WaitFor(accessDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", accessAudience)
    .WithEnvironment("CallerToken__AdditionalAudiences__0", leadGenSearchAudience)
    .WithEnvironment("CallerToken__ServiceIssuers__0", "lumini:platform")
    .WithEnvironment("CallerToken__ServiceIssuers__1", "lumini:leadgen")
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    .WithEnvironment("PlatformAdministrator__Password", administratorPassword);

// The production LeadGenSearch service under the pilot host, as the resource name the LeadGen BFF
// proxies to. The host listens on the port this endpoint assigns, on loopback only.
var leadGenSearchApi = InEnvironment(builder.AddProject<Projects.Kmg_Lumini_LeadGenSearch_PilotHost>("leadgensearchapi", launchProfileName: null))
    .WithHttpEndpoint(env: "PilotHost__Port")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("PilotHost__Scenario", run.Scenario)
    .WithReference(leadGenSearchDb)
    .WaitFor(leadGenSearchDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", leadGenSearchAudience)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey);

// The phase of a child run (spec LG-038): the pilot host maps it to its allowances, and its call
// observer writes into the run directory, where the check runner reads it.
if (run.Phase is not null)
{
    leadGenSearchApi
        .WithEnvironment("PilotHost__Phase", run.Phase)
        .WithEnvironment("PilotHost__RunId", run.RunId.ToString("D"))
        .WithEnvironment("PilotHost__ObserverFile", run.FilePath(PilotRun.ObserverFile));
}

// The BFFs start.ps1 published, from their publish directories, so they serve the real WASM assets
// through their production middleware. The Platform BFF is there for authenticated administration.
var platformBff = PublishedBff(PilotRun.PlatformBff, PilotRun.PlatformBffAssembly)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithReference(bffDb)
    .WaitFor(bffDb)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    .WithEnvironment("CallerToken__ServiceName", "platform");

var leadGenBff = PublishedBff(PilotRun.LeadGenBff, PilotRun.LeadGenBffAssembly)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithReference(leadGenSearchApi)
    .WithReference(bffDb)
    .WaitFor(bffDb)
    .WithEnvironment("Bff__ApplicationId", "a2000000-0000-0000-0000-000000000003")
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    .WithEnvironment("CallerToken__ServiceName", "leadgen");

builder.Services.AddSingleton(run);
builder.Services.AddSingleton(new PilotAccess(
    administratorPassword,
    platformBff.GetEndpoint("http"),
    leadGenBff.GetEndpoint("http")));
builder.Services.AddSingleton<PilotOutcome>();
builder.Services.AddHostedService<ContainerRecorder>();
builder.Services.AddHostedService<PilotFixture>();

// The check runner start.ps1 published, for a check run only. Its service URLs and the private
// connection to the run's LeadGenSearch database reach it through its process environment alone,
// never its command line; it waits for the fixture itself.
if (run.CheckSuite is not null)
{
    var checks = InEnvironment(builder.AddExecutable(PilotRun.Checks, "dotnet", run.PublishDirectory(PilotRun.Checks), PilotRun.ChecksAssembly))
        .WithReference(leadGenSearchDb)
        .WaitFor(leadGenSearchApi)
        .WaitFor(platformBff)
        .WaitFor(leadGenBff)
        .WithEnvironment("PilotChecks__Suite", run.CheckSuite)
        .WithEnvironment("PilotChecks__RunId", run.RunId.ToString("D"))
        .WithEnvironment("PilotChecks__RunDirectory", run.RunDirectory)
        .WithEnvironment("PilotChecks__PlatformBff", platformBff.GetEndpoint("http"))
        .WithEnvironment("PilotChecks__LeadGenBff", leadGenBff.GetEndpoint("http"));

    // The phase of a child run (spec LG-038): the runner runs that phase's cases only.
    if (run.Phase is not null)
    {
        checks.WithEnvironment("PilotChecks__Phase", run.Phase);
    }

    builder.Services.AddHostedService<PilotChecksMonitor>();

    // The cleanup suite (spec LG-039, R4) restarts the pilot host once, through the private channel in
    // the run directory; the channel restarts only the resource recorded here.
    if (run.CheckSuite == PilotRun.RestartingSuite)
    {
        builder.Services.AddSingleton(new PilotHostResource(leadGenSearchApi.Resource));
        builder.Services.AddHostedService<PilotHostRestartChannel>();
    }
}

var app = builder.Build();
await app.RunAsync();

return app.Services.GetRequiredService<PilotOutcome>().Failed ? 1 : 0;

// A container of this run: named and labelled after it, removed with the session.
IResourceBuilder<T> Owned<T>(IResourceBuilder<T> container)
    where T : ContainerResource =>
    container
        .WithContainerName(run.ContainerName(container.Resource.Name))
        .WithLifetime(ContainerLifetime.Session)
        .WithContainerRuntimeArgs(
            "--label", $"{PilotRun.RunLabel}={run.RunId:D}",
            "--label", $"{PilotRun.ResourceLabel}={container.Resource.Name}");

// Every process of a run in the fixture environment, whatever its launcher would default to.
IResourceBuilder<T> InEnvironment<T>(IResourceBuilder<T> resource)
    where T : IResourceWithEnvironment =>
    resource
        .WithEnvironment("DOTNET_ENVIRONMENT", environment)
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", environment);

// A published BFF, started with its publish directory as working directory and content root,
// listening on a loopback port this endpoint assigns.
IResourceBuilder<ExecutableResource> PublishedBff(string name, string entryAssembly)
{
    var bff = InEnvironment(builder.AddExecutable(name, "dotnet", run.PublishDirectory(name), entryAssembly))
        .WithHttpEndpoint(name: "http");
    var endpoint = bff.GetEndpoint("http");

    return bff
        .WithEnvironment(context => context.EnvironmentVariables["ASPNETCORE_URLS"] =
            ReferenceExpression.Create($"http://127.0.0.1:{endpoint.Property(EndpointProperty.TargetPort)}"))
        .WithHttpHealthCheck("/health");
}
