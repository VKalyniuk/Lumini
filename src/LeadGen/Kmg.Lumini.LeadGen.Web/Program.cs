using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.LeadGen.Web;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Leads;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Microsoft.Extensions.Logging;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The session token, and the handler that puts it on every request to the BFF. The store is
// a singleton that reads localStorage each time, so the handler - which IHttpClientFactory
// resolves in a scope of its own - sees what AuthState wrote. Its key is LeadGen's own.
builder.Services.AddSingleton<ISessionTokenStore, LocalStorageSessionTokenStore>();
builder.Services.AddTransient<SessionTokenHandler>();

// The Access SDK targets this app's own origin; the hosting BFF proxies the declared /api/*
// routes to the service. The LeadGenSearch clients - Search and Lead - go the same way, once,
// with the run's timeout on the Search client only.
builder.Services.AddAccessSdk<SessionTokenHandler>(builder.HostEnvironment.BaseAddress);
builder.Services.AddSearchPages(builder.HostEnvironment.BaseAddress);

// The public notices the shell links to, read once from wwwroot/appsettings.json; outside
// development only HTTPS addresses count. With what the source allows, they decide whether a
// run and live provider content are offered (spec LG-011, R2, R7). The capabilities are scoped,
// which in a WASM client means one per application, shared by the shell and the Search views.
var notices = ProviderNotices.Read(builder.Configuration, requireHttps: !builder.HostEnvironment.IsDevelopment());
builder.Services.AddSingleton(notices);
builder.Services.AddScoped(sp => new SearchCapabilitiesState(sp.GetRequiredService<ISearchApi>(), notices));

// The Lead views' shared lifetime. Scoped, which in a WASM client means one per application.
builder.Services.AddScoped<LeadState>();

// The BFF's own routes, /auth/*. Named, so the handler can be attached; there is deliberately
// no plain HttpClient registered, because one without the handler would reach the BFF as
// somebody who is not signed in.
builder.Services
    .AddHttpClient(AuthState.HttpClientName, client => client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress))
    .AddHttpMessageHandler<SessionTokenHandler>();

// A switch of organization is announced to the browser's other tabs, which share the session.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IActiveOrganizationBroadcast, LocalStorageActiveOrganizationBroadcast>();

// Who is signed in, and whether they can do anything here. Scoped, which in a WASM client
// means one per application - the state every page reads and the sign-in form writes.
builder.Services.AddScoped(sp => new AuthState(
    sp.GetRequiredService<IHttpClientFactory>().CreateClient(AuthState.HttpClientName),
    sp.GetRequiredService<IUserApi>(),
    sp.GetRequiredService<ISessionTokenStore>(),
    sp.GetRequiredService<IActiveOrganizationBroadcast>()));

// HttpClient's own logging writes four Information lines per request into the browser
// console: useful against a local BFF, noise everywhere else.
if (!builder.HostEnvironment.IsDevelopment())
{
    builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
}

await builder.Build().RunAsync();
