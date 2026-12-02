# 016 - Content Security Policy on the BFF's responses

- **Status:** Implemented
- **Tier:** 2
- **Services:** Platform.Bff (Platform.Web only as the page the policy governs)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2 because it is a defence of the session token - authentication - and it changes what
every response of the one public process carries.

## Problem

The browser keeps the opaque session token in `localStorage` under `lumini.session`
(`Platform.Web/Auth/LocalStorageSessionTokenStore`), where any script running on the page can
read it. What keeps foreign script off the page today is only `CLAUDE.md`'s rule that a
frontend loads no third-party script - a rule about what we write, which does nothing if an
injection somewhere lets a page run script we did not write. `05-BFF-Topology.md` lists the
missing defence under *Current state*: "a Content Security Policy on the BFF's responses".

No response of `Platform.Bff` carries a `Content-Security-Policy` header. `Program.cs` adds
none, `Hosting/SpaEntryPoint` sets only `Cache-Control: no-cache` on `index.html`, and the
Traefik ingress in front of dev adds no headers either. The browser therefore runs any
inline script, any `eval`, and script from any origin a page manages to name.

A policy has to fit what the client actually needs, and four things in it are not plain
`'self'`:

- **The import map is an inline script.** `Platform.Web/wwwroot/index.html` holds
  `<script type="importmap"></script>`, which the build fills
  (`OverrideHtmlAssetPlaceholders` in `Kmg.Lumini.Platform.Web.csproj`) with the fingerprinted
  `_framework` names and their integrity hashes. `script-src` governs it like any inline
  script, and its content changes with every build.
- **The .NET WebAssembly runtime compiles WebAssembly**, which a policy without
  `'wasm-unsafe-eval'` refuses.
- **Components render `style` attributes.** `Components/TreeView.razor` and
  `Components/TreeGrid.razor` indent rows with `style="padding-left: ..."`. Blazor sets them
  through `setAttribute`, which `style-src` without `'unsafe-inline'` refuses.

- **The stylesheet carries a `data:` image.** `Platform.Web/Styles/app.css` keeps the
  template's `.blazor-error-boundary` rule, whose background is
  `url(data:image/svg+xml;base64,...)`, and the build copies it into `wwwroot/css/app.css`.
  No component renders an `ErrorBoundary` today, so nothing loads it yet; the first one would,
  and `img-src 'self'` would refuse it with nothing on the page saying why.

Everything else the client loads is our own and same-origin: `_framework/*`, `css/app.css`
(Tailwind, built), `favicon.png`, and the three ES modules in `wwwroot/js/` imported through
`IJSRuntime` (see *Our own script* in `05-BFF-Topology.md`). Every request it makes goes to
the BFF's own origin.

## Outcome

- The BFF sets one `Content-Security-Policy` header on every response. The policy:

  ```
  default-src 'self';
  script-src 'self' 'wasm-unsafe-eval' 'sha256-<import map>';
  style-src 'self';
  style-src-attr 'unsafe-inline';
  img-src 'self' data:;
  font-src 'self';
  connect-src 'self';
  object-src 'none';
  base-uri 'self';
  form-action 'self';
  frame-ancestors 'none'
  ```

  `'sha256-<import map>'` stands for one hash source per inline `<script>` in the served
  `index.html`, which today is the import map alone.
- The hash is computed by the BFF at startup, from the `index.html` it serves, so a new build
  of `Platform.Web` needs no edit to the policy. A script element with a `src` is not hashed.
- **A BFF that cannot read its `index.html` does not start.** It throws
  `InvalidOperationException` while the pipeline is composed, the way
  `BffOptions.EnsureConfigured` refuses a missing `Bff:ApplicationId`. A policy built without
  the hash would leave a BFF that answers every page with a client that never starts.
- The policy is enforced (`Content-Security-Policy`), not report-only. See Open question 5.
- `script-src` holds neither `'unsafe-inline'` nor `'unsafe-eval'`. Inline style is allowed
  in attributes only (`style-src-attr`); a `<style>` element is refused.
- **Images may also be `data:` URLs**, for the `.blazor-error-boundary` background. A `data:`
  image cannot run script or reach another origin, which is why Microsoft's example policy
  for Blazor allows it too; no other directive admits `data:`.
- **No Lumini page can be embedded in a frame, anywhere** (`frame-ancestors 'none'`). This is
  a decision, not a side effect: embedding a page in another application - a customer
  portal, say - is a later spec that names the origins it allows. The page also loads no
  plugin (`object-src 'none'`) and cannot have its `<base>` repointed elsewhere
  (`base-uri 'self'`).
- **The policy is the same in every environment, with one addition in Development:**
  `connect-src 'self' ws://localhost:* wss://localhost:*`, for the WebSocket that hot reload
  opens to the IDE on another localhost port. Nothing else is relaxed, so a violation shows
  on a developer's machine before it shows on dev.
- An observer can check it by loading the client under the AppHost: the header is on the
  response, the client starts, every page works, hot reload and the WebAssembly debugger
  still attach, and the browser console reports no CSP violation.

## Out of scope

- **A reporting endpoint** (`report-to`/`report-uri`). Nothing collects reports, and an
  unauthenticated endpoint that accepts writes is a change of its own. A later spec, if
  violations need watching.
- **Other security headers** - `X-Content-Type-Options`, `Referrer-Policy`,
  `Permissions-Policy`, and HSTS. HSTS belongs with the trusted certificate (see *Current
  state* in `05-BFF-Topology.md`); the rest are a separate, smaller change.
- **Setting the policy at the Traefik ingress.** The BFF owns `index.html` and therefore the
  hash; local runs under the AppHost have no ingress; and a header set in two places drifts.
- **Removing the `style` attributes** from `TreeView` and `TreeGrid` so that `style-src-attr`
  can drop `'unsafe-inline'`. Style injection cannot read the token; that hardening, if
  wanted, is its own change (Open question 3).
- **A policy a downstream service sends.** YARP copies the response headers of a proxied
  call, so a service that sent its own `Content-Security-Policy` would add a second one, and
  a browser enforces both. No service sends one, and on a JSON response neither applies;
  stripping it would be a proxy transform for a case that does not exist.
- **Nonces.** They would require rewriting `index.html` per request, which breaks the
  `ETag`/304 revalidation `SpaEntryPoint` relies on. A hash fits a file that changes only
  with a build.

## Contracts

No `*.Sdk` surface changes, and no route is added or changed.

The contract this change adds is an HTTP header: `Content-Security-Policy` on every
response of `Platform.Bff`, with the value under *Outcome*.

The code, in `Platform.Bff/Hosting/`, next to `SpaEntryPoint`:

- `ContentSecurityPolicy` (static):
  - `HeaderName` - `"Content-Security-Policy"`;
  - `InlineScriptHashes(string html)` - the `'sha256-<base64>'` source of every `<script>`
    element without a `src` attribute, hashed over the UTF-8 of the text between its tags
    as a browser parses it: CRLF and a lone CR become LF, as the HTML parser does before any
    text exists, and nothing is trimmed. A checkout with `core.autocrlf` gives `index.html`
    CRLF line endings; hashing the raw bytes would then never match;
  - `Build(IEnumerable<string> scriptHashes, bool isDevelopment)` - the policy value above,
    with the Development addition when `isDevelopment`;
  - `ForEntryPoint(IFileProvider webRoot, bool isDevelopment)` - reads `SpaEntryPoint.File`
    from `webRoot` and returns `Build` over its inline script hashes; throws
    `InvalidOperationException` naming the file when it does not exist;
  - `Apply(HttpResponse response, string policy)` - sets `HeaderName` to `policy` on the
    response, replacing any value already there;
  - `UseContentSecurityPolicy(this WebApplication app)` - calls `ForEntryPoint` once with
    `app.Environment.WebRootFileProvider` and `app.Environment.IsDevelopment()`, and registers
    middleware that calls `Apply` on every response before the next middleware runs. The
    middleware holds no other logic, so `Apply` is what the tests reach.
- `WebRootFileProvider` yields the filled `index.html`, not the template: in a local run the
  BFF's `Kmg.Lumini.Platform.Bff.staticwebassets.runtime.json` maps `index.html` to
  `Platform.Web/obj/<configuration>/net10.0/staticwebassets/htmlassetplaceholders/build/`,
  and a publish writes the filled file to `wwwroot`. The `.gz` variant does not matter: a
  browser hashes the decoded document.
- `Program.cs` calls `app.UseContentSecurityPolicy()` before every other middleware and
  endpoint, so the header is on static assets, `/auth/*`, proxied `/api/*` and the SPA
  fallback alike. On a JSON response a browser ignores it; on every document it applies.

## Domain

None. No aggregate, no domain event, no migration.

## Acceptance

```
Kmg.Lumini.Platform.Bff.UnitTests  (Hosting/ContentSecurityPolicyTests)
- InlineScriptHashes_ImportMap_ReturnsTheSha256OfItsExactContent
- InlineScriptHashes_ScriptWithSrc_IsNotHashed
- InlineScriptHashes_NoInlineScript_ReturnsNone
- InlineScriptHashes_SeveralInlineScripts_ReturnsOneHashEach
- InlineScriptHashes_WhitespaceAroundContent_IsHashedNotTrimmed
- InlineScriptHashes_CrLfLineEndings_AreHashedAsLf
- Build_WithScriptHashes_AllowsSelfWasmAndExactlyThoseHashes
- Build_Always_AllowsNeitherUnsafeInlineNorUnsafeEvalScript
- Build_Always_AllowsInlineStyleInAttributesOnly
- Build_NotDevelopment_ConnectsAndLoadsFromTheOwnOriginOnly
- Build_Development_AlsoConnectsToLocalhostWebSockets
- Build_Development_RelaxesNothingButConnectSrc
- Build_Always_ForbidsFramingPluginsAndAForeignBase
- Build_Always_RestrictsFormsToTheOwnOrigin
- Build_Always_AdmitsDataUrlsForImagesOnly
- ForEntryPoint_IndexHtmlPresent_HashesItsInlineScripts
- ForEntryPoint_IndexHtmlMissing_ThrowsNamingTheFile
- ForEntryPoint_Development_BuildsTheDevelopmentPolicy
- Apply_AnyResponse_SetsTheEnforcingHeader
- Apply_HeaderAlreadyPresent_ReplacesIt
```

`Build_NotDevelopment_ConnectsAndLoadsFromTheOwnOriginOnly` covers `default-src`,
`font-src`, `connect-src` and `style-src` being `'self'`, and `img-src` being `'self'` and
`data:`. `ForEntryPoint` reads a substituted `IFileProvider`, so no file system is touched.
`Apply_AnyResponse_SetsTheEnforcingHeader` checks the header name is
`Content-Security-Policy`, not the report-only one, over a `DefaultHttpContext`. That
`Program.cs` registers the middleware first is wiring and, like the rest of the BFF's
middleware order, waits for the integration tier (`08-Testing-Strategy.md`).

Not a unit test, because it needs a browser: **a manual run under the AppHost**, in
Development, that checks everything the last bullet of *Outcome* lists. A violation found
there is a spec correction before the code that fixes it, never a relaxation added in
passing.

When this closes, the architecture docs change as follows:

- `05-BFF-Topology.md`: *Our own script* stops calling the policy "future" and states what
  it allows; the ⏳ line in *Current state* becomes a ✅ line with the result of the manual
  run; the policy and how its hash is computed get a short section of their own.
- `08-Testing-Strategy.md`: the list for `Kmg.Lumini.Platform.Bff.UnitTests` adds the policy:
  its value, the hashing of `index.html`, and the refusal to start without it.

## Plan

Everything lands in one project, `Kmg.Lumini.Platform.Bff`, with its tests in
`Kmg.Lumini.Platform.Bff.UnitTests` (`Hosting/ContentSecurityPolicyTests`). There is no
Domain, Application, Sdk or Infrastructure slice, so the order is inside out within the one
class: the pure functions first, the file read next, the wiring last. Tasks 1-3 add code
nothing calls yet, so the BFF behaves exactly as before until task 4.

1. **Hashing.** `ContentSecurityPolicy.InlineScriptHashes(string html)`: the `'sha256-...'`
   sources of the inline scripts in a document.
2. **The policy value.** `ContentSecurityPolicy.Build(scriptHashes, isDevelopment)`: the
   directives under *Outcome*, with the Development addition.
3. **The entry point.** `ContentSecurityPolicy.ForEntryPoint(webRoot, isDevelopment)`: reads
   `SpaEntryPoint.File`, hashes it, builds the value, and refuses a missing file.
4. **Wiring.** `HeaderName`, `Apply`, `UseContentSecurityPolicy`, and the call in
   `Program.cs` before every other middleware. This is the task that changes behaviour, and
   it is not done until the manual run under the AppHost passes.

**Flags.**

- No migration.
- No published SDK contract changes.
- No deployment order. Task 4 does change what a deployment does: a BFF image whose
  `wwwroot` lacks `index.html` now stops at startup instead of serving pages. The published
  image has it, so dev is unaffected. Every response of dev also carries the policy from the
  first deploy after merge, so the manual run must have passed before the PR merges.

## Tasks

- [x] 1. Add `ContentSecurityPolicy.InlineScriptHashes` to `Platform.Bff/Hosting/`.
  Tests:
  `InlineScriptHashes_ImportMap_ReturnsTheSha256OfItsExactContent`,
  `InlineScriptHashes_ScriptWithSrc_IsNotHashed`,
  `InlineScriptHashes_NoInlineScript_ReturnsNone`,
  `InlineScriptHashes_SeveralInlineScripts_ReturnsOneHashEach`,
  `InlineScriptHashes_WhitespaceAroundContent_IsHashedNotTrimmed`,
  `InlineScriptHashes_CrLfLineEndings_AreHashedAsLf`.
- [x] 2. Add `ContentSecurityPolicy.Build`, the policy value for production and Development.
  Tests:
  `Build_WithScriptHashes_AllowsSelfWasmAndExactlyThoseHashes`,
  `Build_Always_AllowsNeitherUnsafeInlineNorUnsafeEvalScript`,
  `Build_Always_AllowsInlineStyleInAttributesOnly`,
  `Build_NotDevelopment_ConnectsAndLoadsFromTheOwnOriginOnly`,
  `Build_Development_AlsoConnectsToLocalhostWebSockets`,
  `Build_Development_RelaxesNothingButConnectSrc`,
  `Build_Always_ForbidsFramingPluginsAndAForeignBase`,
  `Build_Always_RestrictsFormsToTheOwnOrigin`,
  `Build_Always_AdmitsDataUrlsForImagesOnly`.
- [x] 3. Add `ContentSecurityPolicy.ForEntryPoint`, which reads `index.html` from the web root
  and refuses a missing one.
  Tests:
  `ForEntryPoint_IndexHtmlPresent_HashesItsInlineScripts`,
  `ForEntryPoint_IndexHtmlMissing_ThrowsNamingTheFile`,
  `ForEntryPoint_Development_BuildsTheDevelopmentPolicy`.
- [x] 4. Set the policy on every BFF response: `HeaderName`, `Apply`,
  `UseContentSecurityPolicy`, and the call first in `Program.cs`. Done only once the manual
  run under the AppHost passes (*Acceptance*).
  Tests:
  `Apply_AnyResponse_SetsTheEnforcingHeader`,
  `Apply_HeaderAlreadyPresent_ReplacesIt`.

## Open questions

All answered.

1. **Is `index.html` readable from `WebRootFileProvider` with the import map already
   filled?** *Answered: yes.* The BFF's `staticwebassets.runtime.json` maps `index.html` to
   the filled copy under `htmlassetplaceholders/build/`, and a publish writes the filled file
   to `wwwroot`. See *Contracts*.
2. **What happens when `index.html` cannot be read at startup?** *Answered: the BFF does not
   start.* A misconfiguration fails at composition, as `BffOptions.EnsureConfigured` does.
   The worry that this breaks the unit-test host was unfounded: no unit test composes the
   pipeline, and `ForEntryPoint` is tested over a substituted `IFileProvider`.
3. **Keep `style-src-attr 'unsafe-inline'`, or remove the `style` attributes?** *Answered:
   keep it.* Common CSP guidance (Google's strict CSP, OWASP, MDN) puts the strictness on
   `script-src` and treats inline style attributes as an accepted risk: they cannot read the
   token. The indentation is computed from the depth, which Tailwind classes cannot express
   without a fixed depth limit.
4. **Development.** *Answered: the same policy, plus localhost WebSockets in `connect-src`.*
   Hot reload talks to the IDE over a WebSocket on another localhost port. Switching the
   policy off in Development instead would hide every violation until dev. The
   WebAssembly debugger and hot reload are part of the manual run in *Acceptance*.
5. **Enforce at once, or `Content-Security-Policy-Report-Only` first?** *Answered: enforce.*
   Report-only first is the usual advice, but its purpose is to collect violations from
   traffic one does not control. Here nothing collects reports (see *Out of scope*), the
   client is entirely our own, and dev is the only environment; a look at the console during
   the manual run gives the same information.
6. **Does the .NET 10 WebAssembly runtime need anything beyond `'wasm-unsafe-eval'`?**
   *Answered: no.* Microsoft's "Enforce a Content Security Policy for ASP.NET Core Blazor"
   gives `script-src 'self' 'wasm-unsafe-eval'` for .NET 8 and later, without
   `'unsafe-eval'`. The manual run checks it for this build; a violation found there is
   handled as *Acceptance* says.
7. **Does the WebAssembly debugger's own page survive the policy?** *Answered: the manual run
   decides, and the risk is named here.* `UseWebAssemblyDebugging` serves `_framework/debug`
   in Development, and the middleware runs first, so that page gets the header too. If it
   is refused, the fix is a Development-only exemption for that path, written here before
   the code.
8. **`img-src 'self' data:`, or remove the `.blazor-error-boundary` rule from
   `Styles/app.css`?** *Answered: allow `data:` images.* The rule is the template's style for
   an `ErrorBoundary`, which the client will want; removing it would leave the first one
   unstyled, and a `data:` image is not a channel for script.
