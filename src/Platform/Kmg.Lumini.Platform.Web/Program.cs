using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Kmg.Lumini.Customer.Sdk;
using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Notifications.Sdk;
using Kmg.Lumini.Platform.Web;
using Kmg.Lumini.Platform.Web.Auth;
using Microsoft.Extensions.Logging;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// The session token, and the handler that puts it on every request to the BFF. The store is
// a singleton that reads localStorage each time, so the handler - which IHttpClientFactory
// resolves in a scope of its own - sees what AuthState wrote.
builder.Services.AddSingleton<ISessionTokenStore, LocalStorageSessionTokenStore>();
builder.Services.AddTransient<SessionTokenHandler>();

// Service SDK clients target this app's own origin; the hosting BFF proxies /api/* to services.
builder.Services.AddAccessSdk<SessionTokenHandler>(builder.HostEnvironment.BaseAddress);
builder.Services.AddCustomerSdk<SessionTokenHandler>(builder.HostEnvironment.BaseAddress);
builder.Services.AddNotificationsSdk<SessionTokenHandler>(builder.HostEnvironment.BaseAddress);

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
// console. That is useful while developing against a local BFF and pure noise everywhere
// else, where the console is what a person opens to find an actual error.
if (!builder.HostEnvironment.IsDevelopment())
{
    builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);
}

await builder.Build().RunAsync();
