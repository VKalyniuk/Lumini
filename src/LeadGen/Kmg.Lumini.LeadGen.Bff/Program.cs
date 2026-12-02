using Kmg.Lumini.BuildingBlocks.Bff.Infrastructure;
using Kmg.Lumini.LeadGen.Bff.Auth;
using Kmg.Lumini.LeadGen.Bff.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Sessions and Data Protection keys, in the shared `bff` schema the Platform BFF also uses.
// The BFF does not start without that connection: a BFF with nowhere to remember a
// signed-in person can serve pages and nothing else.
builder.AddBffInfrastructure();

// The session the browser's bearer token resolves to, and the caller token minted per
// proxied request.
builder.AddBffAuth();

// The route table in appsettings.json names each method and path it forwards, with no
// wildcard descendants (spec LG-006, rule 7). What it leaves out is as deliberate as what
// it holds. Never add a route for these Access resources:
//   credentials          - passwords; the BFF calls them itself and ends sessions with them
//   active-organization  - the BFF moves its session only once the switch is accepted
//   authorization        - answers any organization's ancestry; for services, not browsers
//   applications/*/exists - the startup check's, asked as the service, not a person
builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver()
    .AddTransforms(transforms => transforms.AddCallerToken());

var app = builder.Build();

// Same shape as the Platform BFF's, and the same caveat: it runs in every replica, so it
// belongs in a dedicated migration service before this is scaled out.
await app.MigrateBffDatabaseAsync();

// Before serving: a BFF for an application Access does not have would sign people in to
// nothing. Retries while Access gives no answer; stops on a definite no.
await app.Services.GetRequiredService<ApplicationCheck>().EnsureApplicationExistsAsync();

// First, so every response carries it. The session token is readable by script on the page;
// this keeps out script we did not build. Refuses to start without index.html to hash.
app.UseContentSecurityPolicy();

// Enable the Blazor WASM debugging proxy so client-side breakpoints are hit.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

app.MapDefaultEndpoints();

app.UseRateLimiter();

// Before the proxy: the token a proxied request carries is minted from the session this
// resolves.
app.UseBffSession();

// Sign-in, the session, password changes and recovery, and the organization switch: the
// subset of the Platform BFF's /auth routes spec LG-006 enables, handled here, never proxied.
app.MapAuthEndpoints();

// Serve the Blazor WASM client (incl. _framework) hosted by this BFF (same origin).
app.MapStaticAssets();

// Proxy API calls to internal services (destinations resolved via service discovery).
app.MapReverseProxy();

// Anything under /api that no proxy route matched, by path or by method, is a missing
// route, not a page.
app.MapApiFallback();

// Everything else falls back to the SPA entry point for client-side routing, revalidated
// before every use so a new build is never started from a stale import map.
app.MapSpaEntryPoint();

app.Run();
