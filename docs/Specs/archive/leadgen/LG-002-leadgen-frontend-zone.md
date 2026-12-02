# LG-002 - The LeadGen frontend zone

- **Status:** Implemented
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGen.Web, Host (AppHost)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/06-Orchestration.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: a new frontend zone and two new production projects, a new BFF in the topology, an
AppHost resource, and edits to `CLAUDE.md` (zones, naming, tech stack). Part of the LeadGen
init with LG-001 (Access), LG-003 (backend zone) and LG-004 (CI/CD, Terraform); one branch, one
PR, an exception to "one spec, one PR" recorded once in LG-001 (Owner, tech-lead D4).

## Problem

LeadGen (`docs/LeadGen/01_MVP_Scope.md`) has product documents and no code. Lumini has two
frontend zones, `src/Platform/` and `src/Quant/`, each a BFF hosting its Blazor client. LeadGen
has no zone, so there is nothing to run, nothing for a first feature spec to extend, and
`CLAUDE.md` names no LeadGen zone or project.

The two existing models differ: `Platform.Web` is a standalone WebAssembly client served by
`Platform.Bff` with its `index.html` admitted by hash; `Quant.Web` is the client of a Blazor Web
App with a per-request CSP nonce. The Owner chose the first for LeadGen (Open questions 1).

## Outcome

- `src/LeadGen/` holds `Kmg.Lumini.LeadGen.Bff` and `Kmg.Lumini.LeadGen.Web`, and nothing else
  (a frontend zone never holds a backend service).
- `dotnet run --project src/Host/Kmg.Lumini.AppHost` starts a `leadgenbff` resource that serves,
  at the root of its own origin, a public placeholder page (*Placeholder*). No other resource is
  needed for it to start and serve.
- `GET /` answers 200 with the placeholder. Any other path that no static file claims answers
  200 with the same `index.html`, as Platform's, and the client renders its "Page not found" page.
- Every response carries the Content Security Policy built by
  `BuildingBlocks.Bff.Hosting.ContentSecurityPolicy`, admitting `index.html`'s inline scripts by
  hash, as Platform's. No response sets a cookie, and no script is loaded from another origin.
- Every page carries `<meta name="robots" content="noindex">`, in every environment.
- The BFF has no sessions, sign-in, reverse proxy, caller token, database, `Bff:ApplicationId` or
  `ApplicationCheck`; the web client has no SDK reference and no authentication state.
- `dotnet build Lumini.slnx` and `dotnet test Lumini.slnx` are green, RepoLint `check` passes.
- `CLAUDE.md` names the zone, the projects and the hosting model (*`CLAUDE.md`*).

## Out of scope

Decided by product-owner (P1-P5) and the Owner; nothing here is a later promise.

- **Search, results, business card, enrichment, filters, saving and managing leads, history,
  tags** (MVP-01..10, `docs/LeadGen/01_MVP_Scope.md` 4).
- **Any external data source**, Google Maps/Places included: `docs/LeadGen/05_Search_Enrichment_Spec.md`
  sets a gate (terms, storage, attribution, quotas, cost, robots, personal-data law) before development.
- **Personal-data, privacy and retention posture, analytics and consent.** LeadGen sets no cookie
  and loads no third-party script (`CLAUDE.md`).
- **Sign-in, sessions, accounts, workspaces, any user concept** - waits on LG-DEC-01.
- **Export, CRM integration and outreach** (LG-DEC-05, MVP 5).
- **Languages, countries, niches** (LG-DEC-02): English only, `lang="en"`, no switcher, no
  `InvariantGlobalization` that would block adding languages later.
- **Per-search limits and budget** (LG-DEC-04); **domain, public exposure and removing `noindex`**.
- **CI/CD, Terraform, Helm, the dev host** - LG-004. **The backend service** - LG-003.
- **A theme switcher and a design system.** No design spec exists; the page follows
  `prefers-color-scheme` with neutral colours.
- **Extracting the Tailwind targets or `EntryPointContentSecurityPolicy`/`SpaEntryPoint` into a
  shared project.** Copied here, as Q-002 copied Platform's pattern; a shared version is a
  Tier 1 follow-up for three web projects.
- **A server-side 404 for unknown paths and an integration test project**
  (`LeadGen.Bff.IntegrationTests`) - Open questions 7.

The open product items LG-DEC-01..06 stay open; this spec resolves none.

## Contracts

No `*.Sdk` surface, no endpoint a service consumes. HTTP surface of `LeadGen.Bff`, all anonymous:

| Route | Answer |
|---|---|
| `/health`, `/alive` | `MapDefaultEndpoints` from ServiceDefaults. With `ManagementPort` set (deployed) they answer only on that port and 404 with an empty body on the app port (`ManagementPort.cs`); under the AppHost they answer on the app port. Routed endpoints, so the SPA fallback never serves them |
| static files (`_framework/*`, `css/*`, `favicon.png`, `index.html`) | `MapStaticAssets` |
| `/` and any other path | `index.html`, 200, `Cache-Control: no-cache`; the client routes |

Configuration: none. There is no `Bff` section.

## Domain

No aggregate, no persistence, no migration. All new code is host composition and client markup.

### `Kmg.Lumini.LeadGen.Bff` (new)

`Microsoft.NET.Sdk.Web`, `net10.0`, `Nullable` and `ImplicitUsings` enabled, a `UserSecretsId`
is not needed. Packages: `Microsoft.AspNetCore.Components.WebAssembly.Server` (version of
`Platform.Bff`). References: `Kmg.Lumini.LeadGen.Web`, `ServiceDefaults`, `BuildingBlocks.Bff`.
`InternalsVisibleTo Kmg.Lumini.LeadGen.Bff.UnitTests`. No YARP, no `System.IdentityModel.Tokens.Jwt`,
no reference to `Platform.*` or `Quant.*`.

`Program.cs` is a composition root, in this order, each line commented as Platform's is:
`AddServiceDefaults`; `Build`; `UseContentSecurityPolicy` first, so every response carries it; in
Development `UseWebAssemblyDebugging`; `MapDefaultEndpoints`; `MapStaticAssets`;
`MapSpaEntryPoint`. No `UseRateLimiter`, no session middleware, no reverse proxy, no
`AddAntiforgery`, no cookie, auth or session service of any kind.

Files, copied from `Platform.Bff/Hosting/` with namespace `Kmg.Lumini.LeadGen.Bff.Hosting`:

- `EntryPointContentSecurityPolicy` - unchanged behaviour: `UseContentSecurityPolicy`,
  `ForEntryPoint(IFileProvider, bool)`, `InlineScriptHashes(string)`. The directive set comes from
  `BuildingBlocks.Bff.Hosting.ContentSecurityPolicy.Build`; nothing is added or loosened. The
  BFF refuses to start without `index.html` in the web root.
- `SpaEntryPoint` - unchanged: `File`, `CacheControl = "no-cache"`, `Options()` and
  `MapSpaEntryPoint` (`MapFallbackToFile(File, Options())`). Every path nobody else claims gets
  `index.html` with 200, and the client's `Router` renders "Page not found". No status rule, so a
  page a later spec adds needs no change in the BFF.

`Properties/launchSettings.json`: profiles `http` and `https` as Platform's, with
`inspectUri` for the WASM debugger, `launchBrowser: true`, `applicationUrl`
`http://localhost:5321` and `https://localhost:7321;http://localhost:5321` (unused by any
other launch profile today; `Development` environment). `appsettings.json`: `Logging`
and `AllowedHosts` only.

### `Kmg.Lumini.LeadGen.Web` (new)

`Microsoft.NET.Sdk.BlazorWebAssembly`, as `Platform.Web.csproj`, `OverrideHtmlAssetPlaceholders`
true, packages `Microsoft.AspNetCore.Components.WebAssembly` and its `DevServer` (`PrivateAssets=all`)
at `Platform.Web`'s version. **No project reference.** Tailwind CSS v4 as in Platform.Web: the
`Content Remove`/`None Include` item groups for `package.json`, `package-lock.json`, `Styles/**`,
`node_modules/**`; the `NpmInstall` and `TailwindCss` targets copied verbatim; `package.json`
(`name` `kmg.lumini.leadgen.web`, scripts `build:css` and `watch:css`, the same
`@tailwindcss/cli` and `tailwindcss` ranges) and its `package-lock.json`. No external UI framework,
no CDN, no web font, no icon library.

Files:

- `Program.cs` - `WebAssemblyHostBuilder.CreateDefault`, root components `App` at `#app` and
  `HeadOutlet` at `head::after`, nothing registered: no `HttpClient`, no SDK, no token store, no
  `TimeProvider`.
- `App.razor` - a `Router` over the assembly with `NotFoundPage="typeof(Pages.NotFound)"`;
  `Found` renders `RouteView` with `MainLayout` and `FocusOnNavigate` on `h1`. No `AuthGate`.
- `Layout/MainLayout.razor` - the top bar (text wordmark "LeadGen") and `@Body`.
- `Pages/Home.razor` (`@page "/"`) and `Pages/NotFound.razor` (`@page "/not-found"`, `@layout`
  `MainLayout`), as Platform.Web's registrations.
- `_Imports.razor`, `Styles/app.css`, `wwwroot/index.html`, `wwwroot/favicon.png` (Platform's file,
  no new artwork).
- `wwwroot/index.html` - `<html lang="en">`, `<title>LeadGen</title>`, `<base href="/" />`, the
  `<meta name="robots" content="noindex">`, `<link rel="icon" type="image/png" href="favicon.png" />`
  (as Platform.Web's, so the browser never asks for `/favicon.ico`), the `webassembly` preload link, `css/app.css`,
  `<script type="importmap"></script>` (the only inline script) and
  `_framework/blazor.webassembly.js`. The loading spinner and `#blazor-error-ui` are Platform's,
  styled in `app.css`. No inline `style` element, no external URL.
- `HeadOutlet` renders no `<title>` that differs from "LeadGen", and no page sets another.

### Placeholder

Product-owner P1 (default proposed), mirroring Quant's DEC-17 without its theme switcher: a top bar with
the text wordmark "LeadGen"; an `h1` "LeadGen"; one line: "Find businesses by topic and location,
and keep the ones worth contacting as leads. Coming soon." The "Page not found" page: the same
top bar, an `h1` "Page not found", and a link "Back to LeadGen" to `/`. No menu, footer, version
number, design-direction styling or forms. Colours are CSS custom properties in `Styles/app.css`
with a light set and a dark set under `@media (prefers-color-scheme: dark)`; text against its
background meets WCAG AA contrast (4.5:1) in both.

### Host and solution

- `Kmg.Lumini.AppHost.csproj` references `Kmg.Lumini.LeadGen.Bff`; `AppHost.cs` adds, after
  `quantbff`, `builder.AddProject<Projects.Kmg_Lumini_LeadGen_Bff>("leadgenbff").WithExternalHttpEndpoints()`
  with its launch profile (for `inspectUri`), no `WithReference`, no `WaitFor`, no environment,
  and a comment in the style of `quantbff`'s saying it needs nothing else to start.
- `Lumini.slnx`: `/src/LeadGen/` with the two projects, `/test/LeadGen/` with the test project
  below, mirroring the physical folders as the other zones do.
- `Kmg.Lumini.LeadGen.Bff` and the Tailwind build need Node/npm, like the other web projects.

### Tests

One test project, `test/LeadGen/Kmg.Lumini.LeadGen.Bff.UnitTests` (xUnit v3, NSubstitute, Shouldly
from `test/Directory.Build.props`), an exception recorded in `08-Testing-Strategy.md` as for
Platform.Bff: the BFF is a host, and what is tested is its decisions - the hashing of
`index.html`'s inline scripts, the refusal to start without it and the caching header. The
directive set itself is tested in `BuildingBlocks.Bff.UnitTests`. `Program.cs` keeps its
registrations inline (`AddServiceDefaults` only), no extension type. No `LeadGen.Web.UnitTests`:
the client has no logic - markup and CSS only. That the client starts under the policy and renders
both pages, and what `index.html` carries, is checked by running the AppHost in a browser (*Acceptance*).

### `CLAUDE.md`

Approved by the Owner: the hosting model (Open questions 1) and the names `LeadGen` and
`LeadGenSearch` (Open questions 6). This spec owns every `CLAUDE.md` edit of the LeadGen init, in
one task commit (tech-lead D6); LG-003 makes none and depends on it.

- **Tech stack** - the Blazor bullet reads "`Platform.Web` and `LeadGen.Web` as standalone
  WebAssembly clients; `Quant.Web` as the WebAssembly client of a Blazor Web App (...)" - the rest
  of the bullet unchanged.
- **Naming** - the frontend clause adds `Kmg.Lumini.LeadGen.Bff` and `Kmg.Lumini.LeadGen.Web` to
  its examples.
- **Zones** - "**one zone per frontend**" lists `LeadGen/` (LeadGen's BFF and Web client) after
  `Quant/`, and "**one zone per backend service**" lists `LeadGenSearch/` among `Access/`,
  `Customer/` and `Notifications/` (alphabetical order of the existing list kept).
- **Cookie, third-party script and bearer principles** stay as written: "every other zone,
  Platform included, sets and reads none" already covers LeadGen, and the third-party-script rule
  already applies to every frontend. The "Blazor WASM + BFF topology" principle needs no edit.
- The LeadGen paragraph of *Spec-driven development* is unchanged.

## Acceptance

Every rule above appears here once.

```
Kmg.Lumini.LeadGen.Bff.UnitTests
Hosting/EntryPointContentSecurityPolicyTests
- InlineScriptHashes_ImportMap_ReturnsTheSha256OfItsExactContent
- InlineScriptHashes_ScriptWithSrc_IsNotHashed
- InlineScriptHashes_NoInlineScript_ReturnsNone
- InlineScriptHashes_SeveralInlineScripts_ReturnsOneHashEach
- InlineScriptHashes_WhitespaceAroundContent_IsHashedNotTrimmed
- InlineScriptHashes_CrLfLineEndings_AreHashedAsLf
- ForEntryPoint_IndexHtmlPresent_HashesItsInlineScripts
- ForEntryPoint_IndexHtmlMissing_ThrowsNamingTheFile
- ForEntryPoint_Development_BuildsTheDevelopmentPolicy
- ForEntryPoint_Policy_AdmitsNoOriginButItsOwn
Hosting/SpaEntryPointTests
- Options_OnPrepareResponse_TellsTheBrowserToRevalidate
```

`EntryPointContentSecurityPolicyTests` and `SpaEntryPointTests` are Platform.Bff.UnitTests' of the
same names, copied with their classes; the one addition is
`ForEntryPoint_Policy_AdmitsNoOriginButItsOwn`, which asserts the built policy contains no `http:`
or `https:` source. `BuildingBlocks.Bff.UnitTests` is unchanged.

Not unit-testable, checked by running the AppHost in a browser before the PR (tech-lead D2):
- the page renders in light and dark (`prefers-color-scheme`) and at phone and desktop widths, text
  contrast is at least 4.5:1 in both schemes (browser tools), and the document `<title>` is
  "LeadGen" on `/` and on `/nope`;
- `/nope` renders "Page not found" (status 200, as Platform's);
- every page has `<meta name="robots" content="noindex">`, no response loads a script, style or
  font from another origin, and the only inline script is the import map;
- no cookie is in the response headers or `document.cookie`, the console shows no CSP violation,
  `/health` answers under the AppHost, and the `quantbff` and `platformbff` resources still start.

## Architecture docs at merge

- `01-Solution-Structure.md` - the `LeadGen/` zone, its projects and the naming examples.
- `05-BFF-Topology.md` - a "LeadGen frontend (standalone WASM)" section: the same model as
  Platform without sessions, proxy or `ApplicationId`; unknown paths as Platform's (200, client
  "Page not found"); no cookie; the CSP hash model; leadgenbff as the frontend the LeadGen application (LG-001) will run as;
  *Per-frontend BFFs* names the third BFF.
- `06-Orchestration.md` - the `leadgenbff` resource.
- `08-Testing-Strategy.md` - the `LeadGen.Bff.UnitTests` entry and the exceptions list; the
  tree under `test/`.
- `docs/Architecture/README.md` - the map names the LeadGen zone.

## Plan

Two code slices and one rule-file edit, three tasks in two waves. The client comes first
because the BFF project references it, and `index.html` is what the BFF's CSP hashes. The
`CLAUDE.md` edit shares no file with the code and runs beside the client. The architecture
docs are not a task: `/implement`'s close-out folds them in (*Architecture docs at merge*).
LG-001's stream tooling has landed before this spec's tasks; LG-003 and LG-004 are not needed.
No migration, no SDK contract, no deployment order inside this spec.

## Tasks

- [x] 1. `Kmg.Lumini.LeadGen.Web`: project file with the Tailwind v4 targets, `package.json` and
  lock file, `Program.cs`, `App.razor`, `Layout/MainLayout.razor`, `Pages/Home.razor`,
  `Pages/NotFound.razor`, `_Imports.razor`, `Styles/app.css`, `wwwroot/index.html`,
  `wwwroot/favicon.png`; `/src/LeadGen/` in `Lumini.slnx`. `dotnet build` of the project
  passes (needs Node). Ships no unit test (*Tests*). Depends on: none
- [x] 2. `Kmg.Lumini.LeadGen.Bff` (`Program.cs`, `Hosting/EntryPointContentSecurityPolicy`,
  `Hosting/SpaEntryPoint`, `launchSettings.json`, `appsettings.json`) and
  `test/LeadGen/Kmg.Lumini.LeadGen.Bff.UnitTests` with the eleven tests of *Acceptance*; the
  `leadgenbff` resource and project reference in the AppHost; `Kmg.Lumini.LeadGen.Bff` and
  `/test/LeadGen/` in `Lumini.slnx`. The implementer re-checks that ports 5321/7321 are free
  (Open questions 10), and builds and tests the new test project and `Kmg.Lumini.AppHost`.
  Depends on: 1
- [x] 3. `CLAUDE.md`: the Tech stack bullet, the naming clause and both zone lists
  (*`CLAUDE.md`*), in one commit, nothing else in the file changed; the docs index regenerated
  if RepoLint says so. Mechanical: yes. Depends on: none

Wave 1: 1, 3 - Wave 2: 2

## Review

Round 1 (range 588aef7f..ce705aca): security-reviewer only (review=none; selected by Bff change and CSP) - PASS, no findings; app headers checked live (noindex, CSP, no Set-Cookie, no-cache) and both pages screenshot-checked; code/ui/ux reviewers did not run: review=none (owner default). Wave gates: build + 8122 tests + RepoLint green.

## Open questions

All answered; the last one is the drafter's default.

1. **Hosting model.** Standalone WebAssembly client hosted by its BFF, like Platform.Web, not a
   Blazor Web App. *Escalated by tech-lead; decided by the Owner*: LeadGen is a work tool behind a
   future sign-in, and Platform's model already answers sessions without cookies.
2. **Placeholder, noindex, public.** As in *Placeholder*. *Default proposed by product-owner*
   (P1), mirroring Quant DEC-17; `noindex` in every environment until a launch decision.
3. **Languages.** English only. *Default proposed by product-owner* (P2): LG-DEC-02 is open.
4. **No sign-in or user concept.** *Decided by product-owner* (P3): LG-DEC-01 is open.
5. **What is shared.** Only `BuildingBlocks.Bff` `ContentSecurityPolicy` and ServiceDefaults; the
   CSP entry-point hashing, the SPA entry point and the Tailwind targets are copied from
   Platform. *Default proposed by tech-lead* (Q3): no rule forbids it; extracting touches Platform.Web
   and Quant.Web, an unrelated refactor.
6. **Zone, names and `CLAUDE.md`.** `src/LeadGen/`, `Kmg.Lumini.LeadGen.{Bff,Web}`, `leadgenbff`.
   *Approved by the Owner* with Open questions 1; the Owner also approved `LeadGenSearch` (LG-003),
   and this spec makes every `CLAUDE.md` edit for both (*decided by tech-lead*, D6).
7. **Unknown paths, tests, integration project.** Unknown paths answer 200 with `index.html` and
   the client renders "Page not found", as Platform; no `StatusFor` rule, no `.IntegrationTests`
   project, minimal unit tests (*Tests*). *Decided by tech-lead* (D1, D2): an allow-list of
   routes would 404 every later page on reload, Quant's 404 comes from the model the Owner
   rejected, and a composition or `index.html` test needs a new mechanism for no gain. Product-owner
   P1's "404" becomes "the client renders Page not found".
8. **One PR for four specs.** The exception to "one spec, one PR" is the Owner's, recorded in
   LG-001; close-out runs per spec in order LG-001..LG-004 (*decided by tech-lead*, D4).
9. **CI pool.** LG-004's concern (D5), not this spec's.
10. **Ports.** `5321`/`7321` are free in every launch profile today. *Drafter's default*; the
    implementer re-checks before committing.
