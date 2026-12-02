using Kmg.Lumini.Quant.Bff.Components;
using Kmg.Lumini.Quant.Bff.Hosting;
using Kmg.Lumini.Quant.Bff.Languages;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Components.Forms;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Static server rendering plus WebAssembly islands; no interactive server mode.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

// Antiforgery is off (no form post, no ambient credential): no page asks for a token, so no
// antiforgery cookie is set (DEC-16).
builder.Services.AddScoped<AntiforgeryStateProvider, NoAntiforgeryStateProvider>();

// The languages a page may be offered in (spec Q-059, R2): the Quant application's settings, read
// from its context in the shared cache (spec Q-058). The page map is built once, from the routable
// pages' attributes (Q-059, R8).
builder.AddOfferedLanguages();
builder.Services.AddSingleton(QuantPages.ForQuant());

var app = builder.Build();

// First in the pipeline: every response, a page or a static asset, carries the policy with
// this request's nonce.
app.UseContentSecurityPolicyNonce();

// The language is the URL's first segment (spec Q-059, R4): /es/... and /uk/... move it into
// the path base for everything after, /en/... answers 301 to the unprefixed URL. Before the
// re-execution, so a not-found page under a prefix keeps the prefix's language (R10).
app.UseLanguagePathPrefix();

// An address no endpoint matches never reaches the Router in static rendering: re-execute it
// to the not-found page, with status 404. Re-execution keeps the headers and HttpContext.Items,
// so the page carries the same nonce as its header.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}

// Routing explicitly here, so the language check below sees the endpoint: an es/uk page not
// offered in its language answers 302 to its English URL; a static asset, /health and a
// re-executed request never redirect (R6). No UseAntiforgery: antiforgery is off (R5, R20).
app.UseRouting();
app.UseLanguageAvailability();

app.MapDefaultEndpoints();
app.MapStaticAssets();

// Declared component routes only: there is no SPA fallback, so an unknown path is a 404.
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Kmg.Lumini.Quant.Web._Imports).Assembly)
    .DisableAntiforgery();

app.Run();
