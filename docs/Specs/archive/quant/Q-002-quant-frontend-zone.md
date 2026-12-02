# Q-002 - The Quant frontend zone

- **Status:** Implemented
- **Tier:** 2
- **Services:** Platform.Bff, BuildingBlocks (new BuildingBlocks.Bff), Quant (new zone), Host, CI
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/06-Orchestration.md, docs/Architecture/07-CICD-Pipelines.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it adds a zone and a deployable, extracts shared code out of Platform.Bff into
BuildingBlocks, introduces a second frontend hosting model with security-posture effects
(CSP by nonce, antiforgery off), changes `CLAUDE.md`, and adds a CI pipeline through
Terraform.

## Problem

Lumini has one frontend. `CLAUDE.md` names `src/Platform/` as "the frontend" and
`Platform.Web` as the one Blazor WebAssembly client, hosted by `Platform.Bff`
(`src/Platform/Kmg.Lumini.Platform.Bff/Program.cs`), which serves the static client
(`MapStaticAssets`), a SPA fallback (`Hosting/SpaEntryPoint`), and a Content Security Policy
that admits the client's import map by hashing `index.html` at startup
(`Hosting/ContentSecurityPolicy`: `ForEntryPoint`, `InlineScriptHashes`, `Build`, `Apply`,
`UseContentSecurityPolicy`).

The owner wants Quant as its own application with "a web project and a BFF fully like the
Platform" (`docs/Quant/General.md`), and Q-001 seeded its application
(`a2000000-0000-0000-0000-000000000002`). There is no place in the repository for it: no zone,
no projects, no AppHost resource, no CI. The Platform model also cannot meet Quant's product
rules: Quant pages are public (DEC-04) and must be visible to search engines and link
previews (DEC-09), and a standalone WebAssembly client renders nothing for a crawler. The
lab-engine spike (`spikes/quant-lab-engine/FINDINGS.md`, branch `spike/quant-lab-engine`)
measured the options and recommended a Blazor Web App host; the owner adopted it (DEC-15).

The CSP directive set lives in Platform.Bff; a second BFF would have to copy a security
header and let the copies drift.

## Outcome

- `src/Quant/` is a frontend zone holding `Kmg.Lumini.Quant.Bff` (the Blazor Web App server)
  and `Kmg.Lumini.Quant.Web` (its WebAssembly client project), registered in `Lumini.slnx`
  under `/src/Quant/`.
- `dotnet run --project src/Host/Kmg.Lumini.AppHost` starts a `quantbff` resource with an
  external HTTP endpoint. It references and waits for nothing, and starts with Access
  stopped.
- `GET /` on quantbff returns server-rendered HTML for the placeholder home page (see
  *Placeholder*): the wordmark, the heading and the one-line text are in the response body, as
  is `<meta name="robots" content="noindex">` and `<html lang="en">`.
- An unknown path answers **404**, never the home page with 200.
- Every response carries an enforced `Content-Security-Policy` with Platform's directive set,
  admitting script by a **nonce generated per request**; the import map and the page's own
  inline boot script carry that nonce. Two requests get different nonces.
- **No cookie is set on any route** (DEC-16 permits strictly necessary cookies, but stage 1
  needs none). SSR pages carry no `Cache-Control: no-store`, so they stay cacheable.
- The theme switcher on the placeholder (System / Light / Dark, default System) applies the
  stored choice before first paint, stores it in `localStorage` (never a cookie), and switches
  instantly (DS-01, DS-02).
- Platform behaves exactly as before: same CSP (hash-admitted import map), same SPA fallback,
  same `/api` 404 guard; its tests are green.
- The CSP directive set is built in one place, `Kmg.Lumini.BuildingBlocks.Bff`, used by both
  BFFs.
- `CLAUDE.md` admits a second frontend zone, names the future Quant backend zone
  `QuantCompute/`, describes Quant's hosting model, and scopes the cookie rule (DEC-16).
- A "Quant CI" pipeline builds `Quant.Bff` and runs the Quant, BuildingBlocks and Host tests,
  gating changes under the Quant paths, once the merge's Terraform apply has created it.

## Out of scope

- **Deployment** - image, Helm values, ingress host, DNS, TLS, public exposure. A separate
  Quant deployment spec; it depends on the domain (O-03) and will likely need the CTO.
- **Sign-in, sessions, the proxy, caller and service tokens, `Bff:ApplicationId`,
  `ApplicationCheck`.** Quant has no accounts in stage 1 (DEC-04); they arrive with the first
  spec that signs anybody in (D09). Until then nothing ties the running quantbff to the Q-001
  application id; the tie is recorded here and in `05-BFF-Topology.md`.
- **The lab engine, the Web Worker, WebGL, AOT.** The main client ships interpreted (no
  `wasm-tools` workload in CI); AOT for a worker bundle is decided by the lab-engine spec.
- **The shell and the first vertical slice** (home, catalogue, lab page, Labs menu,
  methodology, about - `docs/Quant/spec/01-product-and-scope.md` 1.4), and the design
  direction (O-02). The placeholder uses only the initial colour tokens.
- **Link-preview images and real page metadata** - release 1.0 work (DEC-09, DEC-17).
- **Localisation** beyond `lang="en"`: the string-resource mechanism and number-formatting
  culture belong to the shell spec. Q-002 must not enable `InvariantGlobalization` in
  `Quant.Web` (2.7 needs culture-aware formatting).
- **Sharing Platform.Web code.** Quant has its own design system; nothing from Platform.Web
  (components, JS modules, Tailwind setup) is shared. Quant.Web copies the Tailwind build
  pattern. A shared `.targets` or Razor class library waits for a real second use.
- **The ENG-32 uniform-formula defect** the spike found: a product-spec edit of
  `docs/Quant/spec/03-lab-engine.md`, not this change.

## Contracts

No `*.Sdk` contract, endpoint route or DTO is added or changed. Quant.Bff serves pages and
static assets only.

Reserved paths (DEC-18): Quant is served at the root of its origin; `/`, `/labs`,
`/labs/<slug>`, `/methodology` and `/about` are product paths, and no technical endpoint
takes them or anything under `/labs/`. Health endpoints come from `MapDefaultEndpoints`.

## Domain

No aggregate, domain event or migration. The change is structural, in hosting code:

### `Kmg.Lumini.BuildingBlocks.Bff` (new)

`src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Bff`, `Microsoft.NET.Sdk` with
`<FrameworkReference Include="Microsoft.AspNetCore.App" />` (the ServiceDefaults pattern), no
package references. Namespace `Kmg.Lumini.BuildingBlocks.Bff.Hosting`:

- `ContentSecurityPolicy` (static): `HeaderName`, `Apply(HttpResponse, string)`, and
  `Build(IEnumerable<string> scriptSources, bool isDevelopment)` - the directive set moved
  unchanged from Platform.Bff. The parameter is renamed from `scriptHashes` because it now
  takes `'sha256-...'` or `'nonce-...'` sources. The `style-src-attr` comment names Platform's
  tree components as the reason.

### Platform.Bff

- `Kmg.Lumini.Platform.Bff.csproj` gains a `ProjectReference` to `BuildingBlocks.Bff`.
- `Hosting/ContentSecurityPolicy.cs` becomes `Hosting/EntryPointContentSecurityPolicy.cs`, in
  the same namespace: `InlineScriptHashes`, `ForEntryPoint` and `UseContentSecurityPolicy` stay
  in Platform and call the shared `Build` and `Apply`. Behaviour unchanged.
- `Hosting/SpaEntryPoint`, the `/api` 404 guard, `Auth/*` and `Platform.Bff.Infrastructure`
  stay as they are. `Program.cs` does not change: `UseContentSecurityPolicy` keeps its
  namespace.

### `Kmg.Lumini.Quant.Bff` (new, Blazor Web App server)

`src/Quant/Kmg.Lumini.Quant.Bff`, `Microsoft.NET.Sdk.Web`, references
`Microsoft.AspNetCore.Components.WebAssembly.Server` `10.0.9` (as Platform.Bff), `Quant.Web`,
`ServiceDefaults` and `BuildingBlocks.Bff`; no YARP, no JWT, no Access SDK.
`<BlazorDisableThrowNavigationException>true</BlazorDisableThrowNavigationException>` (the .NET
10 template default, as in the spike). New `UserSecretsId`; `Properties/launchSettings.json`
with http and https profiles carrying the WASM `inspectUri`, on ports of its own.

`Program.cs` is a composition root, in order:

1. `builder.AddServiceDefaults()`
2. `AddRazorComponents().AddInteractiveWebAssemblyComponents()`
3. `AddScoped<AntiforgeryStateProvider, NoAntiforgeryStateProvider>()`
4. `app.UseContentSecurityPolicyNonce()` - the nonce middleware, first in the pipeline
5. `app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)` -
   an address no endpoint matches never reaches the Router in static SSR, so the status-code
   middleware re-executes it to the not-found page with status 404. Re-execution keeps the
   response headers and `HttpContext.Items`, so the 404 page carries the same nonce as its
   header.
6. `UseWebAssemblyDebugging()` in Development only
7. `MapDefaultEndpoints()`, `MapStaticAssets()`
8. `MapRazorComponents<App>().AddInteractiveWebAssemblyRenderMode().AddAdditionalAssemblies(typeof(Kmg.Lumini.Quant.Web._Imports).Assembly).DisableAntiforgery()`

No `UseAntiforgery()`, no interactive server render mode, no sessions, no bff database, no
Data Protection store (nothing is protected), no rate limiter, no `/api` guard (there is no
SPA fallback: `MapRazorComponents` maps declared routes only).

`Hosting/` (one consumer, not shared):

- `CspNonce` - `Create(Action<Span<byte>> fill)` fills 16 bytes and returns them as base64;
  production passes `RandomNumberGenerator.Fill`. `CspNonce.ItemsKey` is the
  `HttpContext.Items` key.
- `QuantContentSecurityPolicy.ForNonce(string nonce, bool isDevelopment)` - the shared
  `Build(["'nonce-<n>'"], isDevelopment)`.
- `UseContentSecurityPolicyNonce(this WebApplication)` - the middleware: creates the nonce,
  stores it under `ItemsKey`, sets the header with `Apply`.
- `NoAntiforgeryStateProvider` - returns no token, so a WebAssembly island persists none and
  no antiforgery cookie is set.

`Components/` - **every server-rendered component lives in Quant.Bff**: a component goes in
Quant.Web only if it runs in the browser. Server-rendered pages in the client assembly would
ship in the WebAssembly bundle (lab text downloaded twice, against the interpreted budget the
spike measured) and could not use server-only APIs.

- `App.razor` - the document shell: `<html lang="en">`, `<base href="/">`, `<title>Quant</title>`
  (via `PageTitle` default), the robots `noindex` meta, `<ResourcePreloader />`, the stylesheet
  `@Assets["css/app.css"]`, `<ImportMap>` with the nonce, the **theme boot script** - a classic,
  synchronous inline `<script nonce>` in `<head>` (a module would be deferred and flash) that
  applies the stored or system theme before first paint - then `HeadOutlet`, `Routes`,
  `<script src="@Assets["_framework/blazor.web.js"]">` and
  `<script type="module" src="@Assets["js/theme.js"]">`. The nonce reaches it from
  `HttpContext.Items[CspNonce.ItemsKey]`.
- `Routes.razor` - `AppAssembly="typeof(Program).Assembly"`,
  `AdditionalAssemblies="[typeof(Kmg.Lumini.Quant.Web._Imports).Assembly]"`,
  `NotFoundPage="typeof(Pages.NotFound)"`.
- `Layout/MainLayout.razor`, `Pages/Home.razor` (`@page "/"`), `Pages/NotFound.razor`
  (`@page "/not-found"`, "Page not found" and a link to `/`). A direct `GET /not-found`
  answers 200, as in the template; `/not-found` is not a reserved product path (DEC-18).

Antiforgery comes back, as the framework default, in the first spec that gives Quant a form
post or an ambient credential; its cookie name then joins the allow-list as strictly
necessary (DEC-16).

### `Kmg.Lumini.Quant.Web` (new, WebAssembly client)

`src/Quant/Kmg.Lumini.Quant.Web`, the client project of the Web App (the template's
`.Client` project: `Microsoft.NET.Sdk.BlazorWebAssembly`, `NoDefaultLaunchSettingsFile`,
`StaticWebAssetProjectMode=Default`, `BlazorDisableThrowNavigationException`, as in the
spike's `SeoProof.Client`). Package `Microsoft.AspNetCore.Components.WebAssembly` `10.0.9`,
without the DevServer package. No SDK references, no `InvariantGlobalization`. In stage 1 it
holds no component; later it holds the interactive islands only.

- `Program.cs` (`WebAssemblyHostBuilder.CreateDefault(args)` and run) and `_Imports.razor`,
  the anchor `AddAdditionalAssemblies` names.
- Tailwind as Platform.Web builds it: its own `package.json` (`engines.node >=20`), `.npmrc`
  (`engine-strict=true`), `Styles/app.css`, the `NpmInstall` and `TailwindCss` targets copied
  from `Kmg.Lumini.Platform.Web.csproj`. Tailwind's source detection does not leave the
  project directory, so `Styles/app.css` adds `@source "../../Kmg.Lumini.Quant.Bff";` - the
  markup lives there. `.gitignore` gains `src/Quant/Kmg.Lumini.Quant.Web/wwwroot/css/app.css`.
- `wwwroot/js/theme.js` - our own ES module for the switcher: reads and writes `localStorage`,
  sets the theme attribute on `<html>`, follows `prefers-color-scheme` for System, and
  re-applies the theme on Blazor's `enhancedload` event, since enhanced navigation patches the
  document against server HTML that carries no theme attribute. CSSOM style changes are not
  governed by CSP; the module loads from `'self'`.

### Placeholder

The home page (DEC-17, the product-owner's P1 decision): a minimal top bar with the text
wordmark "Quant" and the theme switcher; an `h1` "Quant"; one line: "Interactive labs for
probability, statistics and quantitative finance. Coming soon." Colours from the *initial*
`bg`, `surface`, `border`, `text`, `text-muted` values of
`docs/Quant/spec/02-experience-and-design.md` 2.4, as CSS custom properties per theme. No
Labs menu, methodology link, footer, version number, glow or grid. The document title is
"Quant", the working name (O-03). Any other path shows the plain "Page not found" page with a
link home, with status 404.

### Host and CI

- `Kmg.Lumini.AppHost.csproj` references `Quant.Bff`; `AppHost.cs` adds
  `builder.AddProject<Projects.Kmg_Lumini_Quant_Bff>("quantbff").WithExternalHttpEndpoints()`
  after `platformbff`, with its launch profile (for `inspectUri`), no references, no
  `WaitFor`, no environment.
- `pipelines/quant-ci.yml` - a copy of `platform-ci.yml` for
  `src/Quant/Kmg.Lumini.Quant.Bff/Kmg.Lumini.Quant.Bff.csproj`, `useNode: true`, test paths
  `test/Quant`, `test/BuildingBlocks`, `test/Host`.
- `terraform/azure-devops/project/main.tf` - a `quant` entry in `local.services`:
  `pipeline_name = "Quant"`, `folder_path = "\\"` (every module reads it),
  `ci_yaml = "pipelines/quant-ci.yml"`, `cd_yaml = null` (the first service with CI and no CD),
  path filters `/src/Quant/*`, `/src/BuildingBlocks/*`,
  `/src/Host/Kmg.Lumini.ServiceDefaults/*`, `/test/Quant/*`, `/test/BuildingBlocks/*`,
  `/test/Host/*`. The ADO filter `/src/Quant/*` does not match the future `/src/QuantCompute/`.
- `pipelines/steps/dotnet-test.yml` - discovery finds `*.UnitTests.csproj` **and**
  `*.IntegrationTests.csproj`; its comment saying Access lives under `test/Platform` is
  corrected. The step is shared by every CI and CD pipeline, so all of them pick up integration
  test projects under their test paths. The matching comment in
  `pipelines/steps/dotnet-ci.yml` is updated too.

The Quant CI pipeline and its policy exist only after the merge applies the Terraform, so on
this PR nothing builds Quant.Bff or runs `test/Quant`. The PR is gated by Platform CI (which
builds BuildingBlocks.Bff through Platform.Bff), by Access, Customer and Notifications CI
(the change under `/src/BuildingBlocks/` triggers them; they run `test/BuildingBlocks`, which
now holds BuildingBlocks.Bff.UnitTests - no Node needed) and by Terraform CI. The PR carries a
green local full build and test, and after the apply "Quant CI" is queued once by hand against
`main` and recorded green.

`Lumini.slnx`: `/src/Quant/` (both projects), `BuildingBlocks.Bff` under `/src/BuildingBlocks/`,
`BuildingBlocks.Bff.UnitTests` under `/test/BuildingBlocks/`, and a new `/test/Quant/` with
both Quant test projects.

### `CLAUDE.md`

Approved by the CTO with DEC-15 and DEC-16; the edit is a task commit.

- **Cookie principle** - replace the "No cookies, anywhere" bullet with:
  "**No cookies, except where Quant's frontend needs one.** No Lumini process sets or reads a
  cookie, for any purpose, with one exception: the Quant frontend (`src/Quant/`) may set a
  cookie that is strictly necessary for what the visitor asked for, and any other cookie only
  after the visitor's consent (DEC-16 in `docs/Quant/spec/07-decisions.md`); every other zone,
  Platform included, sets and reads none. Wherever there is a session, the browser holds an
  opaque session token and sends it to its BFF as a bearer; the BFF consumes it and never
  forwards it, and no cookie ever carries it"
- **Tech stack** - replace the Blazor WebAssembly bullet with: "**Blazor** frontends, each
  hosted by its own BFF: `Platform.Web` as a standalone WebAssembly client; `Quant.Web` as the
  WebAssembly client of a Blazor Web App (static server rendering plus WebAssembly islands, no
  interactive server mode); own UI components, no external UI framework, **Tailwind CSS** v4
  (built via an MSBuild target per web project → needs Node/npm)"
- **Naming** - the frontend clause becomes: "a frontend zone's projects are
  `Kmg.Lumini.<Zone>.<Part>[.<Layer>]` (`Kmg.Lumini.Platform.Bff`,
  `Kmg.Lumini.Platform.Bff.Infrastructure`, `Kmg.Lumini.Platform.Web`, `Kmg.Lumini.Quant.Bff`,
  `Kmg.Lumini.Quant.Web`)"
- **Zones** - "`src/` zones: `BuildingBlocks/` (shared), `Host/` (Aspire AppHost +
  ServiceDefaults), **one zone per frontend** - `Platform/` (the Platform's BFF, its
  infrastructure and Web client), `Quant/` (Quant's BFF and Web client) - and **one zone per
  backend service** - `Access/`, `Customer/`, `Notifications/`. A frontend zone holds one BFF
  and the client it hosts, never a backend service. A new backend service gets a zone of its
  own, never a folder inside another zone: Quant's compute service is `QuantCompute/`" (this
  also adds the missing `Notifications/`).
- The "browser never holds a service token" and "No third-party script in a browser client"
  principles stay unchanged and apply to Quant: any future analytics or consent tooling is
  script we build and serve ourselves.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Bff.UnitTests  (new; moved tests keep their names)
- Hosting/ContentSecurityPolicyTests.Build_WithScriptHashes_AllowsSelfWasmAndExactlyThoseHashes
- Hosting/ContentSecurityPolicyTests.Build_Always_AllowsNeitherUnsafeInlineNorUnsafeEvalScript
- Hosting/ContentSecurityPolicyTests.Build_Always_AllowsInlineStyleInAttributesOnly
- Hosting/ContentSecurityPolicyTests.Build_NotDevelopment_ConnectsAndLoadsFromTheOwnOriginOnly
- Hosting/ContentSecurityPolicyTests.Build_Development_AlsoConnectsToLocalhostWebSockets
- Hosting/ContentSecurityPolicyTests.Build_Development_RelaxesNothingButConnectSrc
- Hosting/ContentSecurityPolicyTests.Build_Always_ForbidsFramingPluginsAndAForeignBase
- Hosting/ContentSecurityPolicyTests.Build_Always_RestrictsFormsToTheOwnOrigin
- Hosting/ContentSecurityPolicyTests.Build_Always_AdmitsDataUrlsForImagesOnly
- Hosting/ContentSecurityPolicyTests.Apply_AnyResponse_SetsTheEnforcingHeader
- Hosting/ContentSecurityPolicyTests.Apply_HeaderAlreadyPresent_ReplacesIt
- Hosting/ContentSecurityPolicyTests.Build_WithNonceSource_AllowsSelfWasmAndExactlyThatNonce   (new)

Kmg.Lumini.Platform.Bff.UnitTests  (stay; class renamed)
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_ImportMap_ReturnsTheSha256OfItsExactContent
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_ScriptWithSrc_IsNotHashed
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_NoInlineScript_ReturnsNone
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_SeveralInlineScripts_ReturnsOneHashEach
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_WhitespaceAroundContent_IsHashedNotTrimmed
- Hosting/EntryPointContentSecurityPolicyTests.InlineScriptHashes_CrLfLineEndings_AreHashedAsLf
- Hosting/EntryPointContentSecurityPolicyTests.ForEntryPoint_IndexHtmlPresent_HashesItsInlineScripts
- Hosting/EntryPointContentSecurityPolicyTests.ForEntryPoint_IndexHtmlMissing_ThrowsNamingTheFile
- Hosting/EntryPointContentSecurityPolicyTests.ForEntryPoint_Development_BuildsTheDevelopmentPolicy
- Hosting/SpaEntryPointTests.Options_OnPrepareResponse_TellsTheBrowserToRevalidate   (unchanged)

Kmg.Lumini.Quant.Bff.UnitTests  (new, test/Quant/)
- Hosting/CspNonceTests.Create_FromByteSource_ReturnsBase64OfSixteenBytes
- Hosting/CspNonceTests.Create_ReadsExactlySixteenBytes
- Hosting/QuantContentSecurityPolicyTests.ForNonce_Always_AdmitsScriptByThatNonceAndNoHash
- Hosting/QuantContentSecurityPolicyTests.ForNonce_Development_AlsoConnectsToLocalhostWebSockets
- Hosting/NoAntiforgeryStateProviderTests.GetAntiforgeryToken_Always_ReturnsNull

Kmg.Lumini.Quant.Bff.IntegrationTests  (new, test/Quant/; the first in-process integration tier)
- QuantBffHostTests.Get_EveryComponentRoute_SetsOnlyAllowListedCookies
- QuantBffHostTests.Get_Page_HeaderNonceMatchesBootScriptNonce
- QuantBffHostTests.Get_TwoRequests_UseDifferentNonces
- QuantBffHostTests.Get_UnknownPath_RendersNotFoundPageWith404
- QuantBffHostTests.Get_StaticAsset_CarriesTheContentSecurityPolicy
- QuantBffHostTests.Get_Page_HasNoCacheControlNoStore
- QuantBffHostTests.Get_Home_RendersPlaceholderTextAndNoindexOnTheServer
- QuantBffHostTests.Endpoints_NoNonComponentEndpoint_TakesAReservedPath
```

What the tests must show:

- **The moved `Build_*` and `Apply_*` tests** (with their `Production()`/`Development()`
  helpers) pass against the shared `Build` with its renamed parameter, unchanged otherwise;
  Platform's `EntryPointContentSecurityPolicyTests` prove Platform's policy unchanged.
- **The integration tests** use `WebApplicationFactory<Program>` (fall back to any type of the
  Quant.Bff assembly, e.g. `App`, if `Program` is ambiguous with the client's) from
  `Microsoft.AspNetCore.Mvc.Testing` `10.0.9` (MIT, test-only; versions are set per csproj,
  there is no central package management), with an in-process `TestServer`: no database, no
  network. The factory runs in Development unless set otherwise; the tests set the
  environment explicitly and assert the matching policy variant.
  - `Get_EveryComponentRoute_SetsOnlyAllowListedCookies` enumerates the endpoints carrying
    `ComponentTypeMetadata` from `EndpointDataSource`, so a new page is covered without editing
    the test, and **fails** on a route template with parameters it cannot fill, so a later
    `/labs/{slug}` is never silently skipped. Every `Set-Cookie` name is checked against an
    allow-list that is **empty** in stage 1; adding a cookie later means adding its name with
    its DEC-16 class. Stage 1 has no WebAssembly island, so this test is green whether or not
    `NoAntiforgeryStateProvider` works; the end-to-end guard starts with the first island page,
    which the enumeration picks up by itself.
  - The nonce tests anchor on the inline **boot script**, which is always rendered; the import
    map's nonce is checked too when the static-assets manifest resolves under the factory.
  - `Get_UnknownPath_RendersNotFoundPageWith404` asserts status 404, the "Page not found" text,
    a CSP header whose nonce equals the boot script's, and no `Set-Cookie`.
  - `Get_Home_RendersPlaceholderTextAndNoindexOnTheServer` asserts the heading text, the robots
    meta, the title and `lang="en"` in the response body, before any WebAssembly runs.
  - `Endpoints_NoNonComponentEndpoint_TakesAReservedPath` checks from `EndpointDataSource` that
    no endpoint without `ComponentTypeMetadata` matches `/`, `/labs`, `/labs/...`,
    `/methodology` or `/about` (DEC-18).
  - If `MapStaticAssets` does not resolve under `WebApplicationFactory`, the component-route
    tests still hold and `Get_StaticAsset_CarriesTheContentSecurityPolicy` uses the factory's
    content root; record what was done in the task.
- **No new tests** for `Program.cs` composition beyond the integration tests, the AppHost
  line, the Tailwind targets, the theme module or the CI files - wiring, checked by hand.

Manual acceptance, under the AppHost:

- quantbff appears with an external endpoint and starts with Access stopped.
- `curl -i` on `/` shows the placeholder text, `noindex`, `lang="en"`, a CSP header with a
  nonce, no `Set-Cookie`; an unknown path answers 404.
- In a browser: no CSP violation in the console, no stored cookie; the theme switcher changes
  the theme instantly, the choice survives a reload with no flash of the wrong theme, System
  follows the OS; from the 404 page, the "home" link (enhanced navigation) keeps the theme
  without a reload.
- platformbff still signs in, opens a list page and serves its hash-based CSP with no
  violation.
- Local `dotnet build Lumini.slnx --no-restore -m:1` and `dotnet test Lumini.slnx --no-restore -m:1`
  green; after the Terraform apply, "Quant CI" queued once on `main` and green.

## Architecture docs at merge

- `01-Solution-Structure.md` - source zones (`Quant/`, frontend zones, `QuantCompute/` as the
  future backend zone) and project naming; `BuildingBlocks.Bff`.
- `05-BFF-Topology.md` - a "Quant frontend (Blazor Web App)" section: render modes, the
  placement rule (server-rendered components in Quant.Bff, browser components in Quant.Web),
  the nonce CSP, unknown paths re-executed to `/not-found` with 404, antiforgery off and the
  cookie allow-list test, Quant's script tags (the nonce'd inline boot script and the
  `theme.js` module - *Our own script* describes Platform's `IJSRuntime` modules only), no
  sessions and no `Bff:ApplicationId`, quantbff as the frontend of application
  `a2000000-0000-0000-0000-000000000002`; a note for the deployment spec that a shared HTTP
  cache must not replay one nonce to many visitors; *Per-frontend BFFs* names the second BFF; the CSP
  section says the directive set is built in BuildingBlocks.Bff, Platform admitting the import
  map by hash and Quant by nonce; lines stating "no cookie is set or read anywhere" say
  Platform and point to DEC-16 for Quant.
- `06-Orchestration.md` - the quantbff resource; fix the outdated composition snippet (it
  omits notificationsapi and bffDb).
- `07-CICD-Pipelines.md` - Quant CI among the pipelines, the first entry with
  `cd_yaml = null`, `src/Quant/**` and `test/Quant` in *Scoped by zone*, integration-test
  discovery.
- `08-Testing-Strategy.md` - an "Integration tier, first step" section (in-process host
  tests, `.IntegrationTests` suffix, same gate, exempt from the unit tier's "no HTTP" rule
  because the `TestServer` is in process; Testcontainers still deferred); the new test
  projects in the tree and the exceptions list; the CSP lines moved from the Platform.Bff entry
  to BuildingBlocks.Bff. `CLAUDE.md`'s Testing section is not changed: a second,
  `.IntegrationTests` project for one production project is what 08 already plans.
- `07-CICD-Pipelines.md` also corrects "*.UnitTests.csproj under each path" for the new
  discovery.
- `CLAUDE.md`'s "Blazor WASM + BFF topology" principle is left as it is: Quant's browser still
  talks only to its same-origin BFF, which hosts its WebAssembly client.

## Plan

Four waves, inside out:

1. **Wave 1** (in parallel): the BuildingBlocks.Bff extraction (task 1); the CI files (task 6);
   the `CLAUDE.md` edit (task 7). They touch disjoint files.
2. **Wave 2**: the Quant.Bff project with its hosting primitives and their unit tests
   (task 2), on the shared CSP builder.
3. **Wave 3** (in parallel): the Quant.Web client and the server-rendered placeholder
   (task 3); the AppHost resource (task 5).
4. **Wave 4**: the integration tests against the finished host (task 4).

No migration and no published SDK contract change. Deployment order: none - Quant CI and its
branch policy appear when the merge's Terraform apply runs; then "Quant CI" is queued once by
hand on `main`. The architecture docs under *Architecture docs at merge* are updated at
close-out.

## Tasks

- [x] 1. Extract the CSP directive set into the new `Kmg.Lumini.BuildingBlocks.Bff` (`ContentSecurityPolicy.HeaderName`, `Apply`, `Build(scriptSources, isDevelopment)`), Platform.Bff keeps index.html hashing as `EntryPointContentSecurityPolicy`; new `Kmg.Lumini.BuildingBlocks.Bff.UnitTests` with the moved `Build_*`/`Apply_*` tests and helpers plus `Build_WithNonceSource_AllowsSelfWasmAndExactlyThatNonce`; Platform's remaining tests renamed to `EntryPointContentSecurityPolicyTests` (`InlineScriptHashes_*`, `ForEntryPoint_*`), `SpaEntryPointTests` unchanged; both projects in `Lumini.slnx` - Depends on: none
- [x] 2. `Kmg.Lumini.Quant.Bff` project (csproj, launchSettings, a composition-root `Program.cs` with ServiceDefaults, the nonce middleware, `MapDefaultEndpoints`) with `Hosting/CspNonce`, `QuantContentSecurityPolicy`, `UseContentSecurityPolicyNonce`, `NoAntiforgeryStateProvider`; new `Kmg.Lumini.Quant.Bff.UnitTests` with `CspNonceTests.Create_FromByteSource_ReturnsBase64OfSixteenBytes`, `Create_ReadsExactlySixteenBytes`, `QuantContentSecurityPolicyTests.ForNonce_Always_AdmitsScriptByThatNonceAndNoHash`, `ForNonce_Development_AlsoConnectsToLocalhostWebSockets`, `NoAntiforgeryStateProviderTests.GetAntiforgeryToken_Always_ReturnsNull`; `/src/Quant/` and `/test/Quant/` in `Lumini.slnx` - Depends on: 1
- [x] 3. `Kmg.Lumini.Quant.Web` client (Program, `_Imports`, Tailwind build with `@source` on Quant.Bff, `theme.js`, `.gitignore` line) and Quant.Bff's server-rendered placeholder (`App.razor` with nonce'd import map and boot script, `Routes`, `MainLayout`, `Home`, `NotFound`, Razor components and WebAssembly render mode, antiforgery off, status-code re-execution); manual checks of the page, theme and 404 in a browser - Depends on: 2
- [x] 4. `Kmg.Lumini.Quant.Bff.IntegrationTests` (`Microsoft.AspNetCore.Mvc.Testing` 10.0.9) with `QuantBffHostTests.Get_EveryComponentRoute_SetsOnlyAllowListedCookies`, `Get_Page_HeaderNonceMatchesBootScriptNonce`, `Get_TwoRequests_UseDifferentNonces`, `Get_UnknownPath_RendersNotFoundPageWith404`, `Get_StaticAsset_CarriesTheContentSecurityPolicy`, `Get_Page_HasNoCacheControlNoStore`, `Get_Home_RendersPlaceholderTextAndNoindexOnTheServer`, `Endpoints_NoNonComponentEndpoint_TakesAReservedPath`; in `Lumini.slnx` under `/test/Quant/` - Depends on: 3
- [x] 5. The `quantbff` resource in the AppHost (`ProjectReference` in `Kmg.Lumini.AppHost.csproj`, `AddProject(...).WithExternalHttpEndpoints()` after `platformbff`, no references or `WaitFor`) - Depends on: 2
- [x] 6. Quant CI: `pipelines/quant-ci.yml`, the `quant` entry in `terraform/azure-devops/project/main.tf` (`folder_path`, `cd_yaml = null`, path filters), integration-test discovery in `pipelines/steps/dotnet-test.yml` with its comments and `dotnet-ci.yml`'s. **Takes effect only after the merge's Terraform apply**, then queue "Quant CI" on `main` by hand - Depends on: none
- [x] 7. `CLAUDE.md`: the cookie principle scoped by DEC-16, the Blazor tech-stack bullet, the frontend naming clause and the zones bullet, worded as in *Domain* - Depends on: none

## Open questions

All answered.

1. **Hosting model.** Blazor Web App: static SSR pages, prerendered WebAssembly islands, no
   interactive server mode, CSP by per-request nonce, interpreted client. *Escalated by
   tech-lead; decided by the owner* (DEC-15) on the spike's evidence: the standalone model
   fails DEC-09, build-time prerender needs a browser in the build and cannot hydrate.
2. **Cookies.** Quant may set cookies as far as GDPR/ePrivacy allow - strictly necessary ones
   without consent, others after consent; the rest of Lumini keeps none. *Decided by the
   owner* (DEC-16), answering the hosting escalation.
3. **Antiforgery.** Off in stage 1, back on with the first form post or ambient credential;
   the no-cookie test becomes an allow-list test that starts empty. *Decided by tech-lead*:
   with no form and no credential there is nothing to forge, and antiforgery would make every
   public page `no-store`.
4. **What the Quant BFF holds in stage 1.** A minimal host; no sessions, sign-in, proxy,
   tokens, `Bff:ApplicationId` or `ApplicationCheck`. *Decided by tech-lead*: each serves a
   sign-in Quant does not have, and `ApplicationCheck` would need a service identity at
   Access.
5. **What is shared, and where.** The CSP directive set, in a new
   `Kmg.Lumini.BuildingBlocks.Bff`; index.html hashing and the SPA fallback stay in Platform;
   nothing from Platform.Web. *Extraction decided, project name and cut default-proposed by
   tech-lead*: BuildingBlocks.Api is the service-API layer, ServiceDefaults serves backends too.
6. **Zones, naming and the `CLAUDE.md` wording.** As in *Domain*. *Escalated by tech-lead
   together with the hosting model; approved by the owner.*
7. **CI and deployment.** CI in this spec, deployment in its own. *Decided by tech-lead*: CI
   without CD is supported; deployment needs a public host and a domain (O-03).
8. **What the placeholder shows, and indexing.** As in *Placeholder*; `noindex` until launch.
   *Default proposed by product-owner* (DEC-17).
9. **Domain and paths.** No domain in this spec; root of its own origin, deep links intact,
   reserved product paths. *Decided by product-owner, `/labs` `/methodology` `/about`
   default-proposed* (DEC-18).
10. **Localisation.** `lang="en"` only; no `InvariantGlobalization`. *Decided by
    product-owner* (O-01, 2.7).
11. **Where server-rendered components live.** In Quant.Bff, beside `App.razor`; Quant.Web
    holds only what runs in the browser. *Default proposed by tech-lead* in review: the spike
    and the template do so; pages in the client assembly would ship in the WebAssembly bundle
    and could not use server-only APIs.
12. **Unknown paths.** `UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true)`
    and a `NotFound` page; a direct `/not-found` answers 200. *Decided by tech-lead* in review:
    in .NET 10 static SSR an address with no endpoint never reaches the Router; this is the
    documented pattern.
13. **The document title.** "Quant", the working name. Decided by the spec author from the
    product-owner's placeholder decision (wordmark and heading "Quant", O-03).
14. **Integration tests.** A first in-process integration tier
    (`*.IntegrationTests`, `WebApplicationFactory`). *Default proposed by tech-lead*: the
    no-cookie guard is composition and can only be checked through the host; 08 already plans
    this tier.
