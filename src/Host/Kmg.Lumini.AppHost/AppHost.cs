using System.Security.Cryptography;
using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);

// Points both connections at an existing database instead of a local container. It governs
// every connection, so it is named after none of them.
var useDevDb = bool.TryParse(builder.Configuration["Lumini:UseDevDb"], out var configuredUseDevDb)
    && configuredUseDevDb;

// PostgreSQL backing store. A data volume keeps state across restarts.
// One physical 'lumini' database holds a schema per service (matches the deployed
// convention). The connection name 'access' is what the Access service reads
// (GetConnectionString("Access") - configuration keys are case-insensitive);
// its read and write DbContexts bind to this same name for now and can be split
// onto a replica connection later.
// The BFF layer owns a second schema in that same database, reached under its own
// connection name so the edge holds credentials named after itself rather than after
// another service. One schema, shared by every application's BFF: sessions carry an
// application id, and ending somebody's sessions everywhere is then one query instead of a
// call to every other BFF.
// The Customer service has its own connection name and schema, "customer", in the same
// database, and so have the Notifications service, "notifications", and the LeadGenSearch
// service, "leadgensearch".
IResourceBuilder<IResourceWithConnectionString> accessDb;
IResourceBuilder<IResourceWithConnectionString> bffDb;
IResourceBuilder<IResourceWithConnectionString> customerDb;
IResourceBuilder<IResourceWithConnectionString> notificationsDb;
IResourceBuilder<IResourceWithConnectionString> leadGenSearchDb;

if (useDevDb)
{
    accessDb = builder.AddConnectionString("access");
    bffDb = builder.AddConnectionString("bff");
    customerDb = builder.AddConnectionString("customer");
    notificationsDb = builder.AddConnectionString("notifications");
    leadGenSearchDb = builder.AddConnectionString("leadgensearch");
}
else
{
    var postgres = builder.AddPostgres("postgres")
        .WithDataVolume();

    accessDb = postgres.AddDatabase("access", databaseName: "lumini");
    bffDb = postgres.AddDatabase("bff", databaseName: "lumini");
    customerDb = postgres.AddDatabase("customer", databaseName: "lumini");
    notificationsDb = postgres.AddDatabase("notifications", databaseName: "lumini");
    leadGenSearchDb = postgres.AddDatabase("leadgensearch", databaseName: "lumini");
}

// The message broker (spec 022). Access publishes through its outbox and Customer consumes, so
// both reference it; nobody waits for it, because a service starts and serves without a broker
// and connects once it is there. The management UI shows the exchange, the queues and what
// passed through them. It runs with every local run, whichever database is in use.
var messaging = builder.AddRabbitMQ("messaging")
    .WithManagementPlugin();

// The shared cache (spec 030): Valkey at a pinned 9.0.x tag, no data volume - nothing it holds
// must survive a restart. It runs with every local run, whichever database is in use. Every
// service uses the default user the resource generates; the per-service ACL is exercised on dev.
var cache = builder.AddValkey("cache")
    .WithImageTag("9.0.7");

// A mail catcher (spec 023): it accepts every email over SMTP and keeps it for its web UI, linked
// from the dashboard, so no email leaves a local run. A plain container at a pinned tag - no
// package needed for two ports.
var mailpit = builder.AddContainer("mailpit", "axllent/mailpit", "v1.31.3")
    .WithHttpEndpoint(targetPort: 8025, name: "http")
    .WithEndpoint(targetPort: 1025, name: "smtp", scheme: "tcp");
var mailpitSmtp = mailpit.GetEndpoint("smtp");

// The BFF mints the caller token and every service validates it, so all of them read the same
// issuer and key. The audience is per service: the BFF mints the one of the cluster a request
// goes to, lumini:<cluster id>, and each service validates its own. The key comes from
// configuration where one is supplied and is otherwise generated per run: a literal in the
// repository would be a shared secret published to everybody, and tokens live two minutes, so
// regenerating it on restart costs nothing.
var callerTokenIssuer = "lumini:bff";
var accessAudience = "lumini:access";
var customerAudience = "lumini:customer";
var notificationsAudience = "lumini:notifications";
var leadGenSearchAudience = "lumini:leadgensearch";
var callerTokenKey = builder.Configuration["Lumini:CallerTokenSigningKey"]
    ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

var accessApi = builder.AddProject<Projects.Kmg_Lumini_Access_Api>("accessapi")
    .WithReference(accessDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", accessAudience)
    // The Customer, Notifications and LeadGenSearch services forward the token they received
    // when they ask Access for facts on a cache miss. Access accepts those audiences on its
    // authorization resource and nowhere else.
    .WithEnvironment("CallerToken__AdditionalAudiences__0", customerAudience)
    .WithEnvironment("CallerToken__AdditionalAudiences__1", notificationsAudience)
    .WithEnvironment("CallerToken__AdditionalAudiences__2", leadGenSearchAudience)
    // The services Access admits calling on their own behalf, by the issuer their tokens carry:
    // the Platform BFF, as the service "platform", for its startup check (spec 021), and the
    // LeadGen BFF, as the service "leadgen", for its own (spec LG-006).
    .WithEnvironment("CallerToken__ServiceIssuers__0", "lumini:platform")
    .WithEnvironment("CallerToken__ServiceIssuers__1", "lumini:leadgen")
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    // Same floor a local run and the dev box apply: any non-empty password. The platform
    // default of 12 characters holds wherever this is absent, which is how Stage and Prod
    // stay strict without configuring anything.
    .WithEnvironment("PasswordPolicy__MinimumLength", "1");

// The seeded administrator is created with no password, and takes its first one from
// configuration at startup, only while it has none. A local run has no other way to set it, so
// the AppHost hands on what its own user secrets hold, and nothing when they hold nothing:
//   dotnet user-secrets set PlatformAdministrator:Password <password> --project src/Host/Kmg.Lumini.AppHost
foreach (var setting in new[] { "Password", "Email" })
{
    if (builder.Configuration[$"PlatformAdministrator:{setting}"] is { Length: > 0 } value)
    {
        accessApi.WithEnvironment($"PlatformAdministrator__{setting}", value);
    }
}

if (!useDevDb)
{
    accessApi.WaitFor(accessDb);
}

// The Customer domain service. After Access: Access answers Customer's cache misses. Its
// endpoint is declared here rather than taken from a launch profile, so a local run does not
// depend on a per-machine file.
var customerApi = builder.AddProject<Projects.Kmg_Lumini_Customer_Api>("customerapi", launchProfileName: null)
    .WithHttpEndpoint()
    .WithReference(customerDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", customerAudience)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey);

if (!useDevDb)
{
    customerApi.WaitFor(customerDb);
}

// The Notifications service (spec 023): it consumes its queue and sends email through Mailpit.
// After Access: its gate reads the shared cache and asks Access on a miss (spec 026). It starts
// without a broker or a mail server.
var notificationsApi = builder.AddProject<Projects.Kmg_Lumini_Notifications_Api>("notificationsapi", launchProfileName: null)
    .WithHttpEndpoint()
    .WithReference(notificationsDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", notificationsAudience)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    .WithEnvironment(context =>
    {
        context.EnvironmentVariables["Smtp__Host"] = mailpitSmtp.Property(EndpointProperty.Host);
        context.EnvironmentVariables["Smtp__Port"] = mailpitSmtp.Property(EndpointProperty.Port);
    })
    .WithEnvironment("Smtp__Security", "None")
    .WithEnvironment("Email__From", "Lumini <no-reply@lumini.local>");

if (!useDevDb)
{
    notificationsApi.WaitFor(notificationsDb);
}

// LeadGenSearch.Api is LeadGen's search service (specs LG-003, LG-005): it runs a search against
// Google Places and keeps its history. After Access: its gate reads the shared cache and asks
// Access on a miss. It consumes its queue, and starts without a broker.
var leadGenSearchApi = builder.AddProject<Projects.Kmg_Lumini_LeadGenSearch_Api>("leadgensearchapi", launchProfileName: null)
    .WithHttpEndpoint()
    .WithReference(leadGenSearchDb)
    .WithReference(messaging)
    .WithReference(cache)
    .WaitFor(cache)
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__Audience", leadGenSearchAudience)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey);

// The Places API key is a secret, so a local run takes it from the AppHost's user secrets, and
// nothing when they hold none - the service then starts and every search fails as the source
// being unavailable:
//   dotnet user-secrets set Places:ApiKey <key> --project src/Host/Kmg.Lumini.AppHost
if (builder.Configuration["Places:ApiKey"] is { Length: > 0 } placesApiKey)
{
    leadGenSearchApi.WithEnvironment("Places__ApiKey", placesApiKey);
}

if (!useDevDb)
{
    leadGenSearchApi.WaitFor(leadGenSearchDb);
}

// Platform.Bff hosts the Blazor WASM client, proxies to internal services and now holds
// sessions of its own. It is the externally reachable entry point.
var platformBff = builder.AddProject<Projects.Kmg_Lumini_Platform_Bff>("platformbff")
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithReference(customerApi)
    // Notifications serves the email templates (spec 026). No WaitFor either way: Notifications
    // already references the BFF's endpoint for the links in emails, and each starts on its own.
    .WithReference(notificationsApi)
    .WithReference(bffDb)
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    // The service name the BFF calls under on its own behalf - its startup check (spec 021).
    .WithEnvironment("CallerToken__ServiceName", "platform")
    .WithExternalHttpEndpoints();

if (!useDevDb)
{
    platformBff.WaitFor(bffDb);
}

// Links in emails point at the BFF, which serves /invitation and /reset-password: its https
// endpoint when the launch profile has one, its http one otherwise. Set here, once the BFF exists.
var bffHasHttps = platformBff.Resource.Annotations
    .OfType<EndpointAnnotation>()
    .Any(endpoint => endpoint.Name == "https");
notificationsApi.WithEnvironment("Frontend__BaseUrl", platformBff.GetEndpoint(bffHasHttps ? "https" : "http"));

// Quant.Bff serves Quant's public frontend (spec Q-002), the frontend of the application
// a2000000-0000-0000-0000-000000000002 (spec Q-001). It reads that application's context - the
// languages it offers - from the shared cache (spec Q-058), and nothing else: a reference to the
// cache and no WaitFor, so it still starts, and serves in English, with every other resource
// stopped. It keeps its launch profile, so the WASM debugger's inspectUri applies.
builder.AddProject<Projects.Kmg_Lumini_Quant_Bff>("quantbff")
    .WithReference(cache)
    .WithExternalHttpEndpoints();

// LeadGen.Bff serves LeadGen's frontend, the application a2000000-0000-0000-0000-000000000003,
// and holds sessions of its own in the shared bff schema (spec LG-006). It waits as the Platform
// BFF does: for Access, which its startup check asks, and for the session database. LeadGenSearch
// is referenced for the proxy and not waited for: the BFF serves sign-in without it. It mints
// caller tokens with the same issuer and key as the Platform BFF, and calls Access on its own
// behalf as the service "leadgen". It keeps its launch profile, so the WASM debugger's
// inspectUri applies.
var leadGenBff = builder.AddProject<Projects.Kmg_Lumini_LeadGen_Bff>("leadgenbff")
    .WithReference(accessApi)
    .WaitFor(accessApi)
    .WithReference(leadGenSearchApi)
    .WithReference(bffDb)
    .WithEnvironment("Bff__ApplicationId", "a2000000-0000-0000-0000-000000000003")
    .WithEnvironment("CallerToken__Issuer", callerTokenIssuer)
    .WithEnvironment("CallerToken__SigningKey", callerTokenKey)
    .WithEnvironment("CallerToken__ServiceName", "leadgen")
    .WithExternalHttpEndpoints();

if (!useDevDb)
{
    leadGenBff.WaitFor(bffDb);
}

builder.Build().Run();
