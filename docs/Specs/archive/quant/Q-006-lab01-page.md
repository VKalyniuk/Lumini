# Q-006 - The LAB01 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web, LabEngine reference), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it crosses Quant.Bff, Quant.Web and the engine, publishes a public path
(`/labs/distributions`), adds the first WebAssembly island, a new interop pattern
(`[JSImport]`/`[JSExport]`) and new script surface (decided by tech-lead).

Second spec of the first vertical slice (DEC-26): Q-005 (model, computation, link) -> **Q-006
(this page)** -> Q-007 (home, catalogue, methodology, about) and Q-008 (O-02 design directions)
in parallel. Q-005 merges only after this spec passes `/spec-review`; this spec's code starts
after Q-005 merges, on top of its public types.

## Problem

Quant serves one server-rendered placeholder (`src/Quant/Kmg.Lumini.Quant.Bff/Components/Pages/Home.razor`).
`Kmg.Lumini.Quant.Web` is an empty WebAssembly client: `Program.cs` only builds the host,
`wwwroot/js/theme.js` wires the theme switcher, and nothing references
`Kmg.Lumini.Quant.LabEngine`. `docs/Architecture/05-BFF-Topology.md` says "Stage 1 has no
island". After Q-005 the engine can compute LAB01 for any parameters, seed and progress and
read and write its link - but no page shows it, so the product's first promise (PRD-01 live
parameters, PRD-04 reproducible, PRD-07 shareable) is not visible anywhere.

The top bar (`Components/Layout/MainLayout.razor`) has a logo and a theme switcher only - no
Labs menu, no motion choice (A11Y-03); the colour roles for data (`empirical`, `theory`, ...)
are not in `Styles/app.css`; there is no number formatting, no text home, no formula
rendering.

## Outcome

- `GET /labs/distributions` answers the LAB01 page, server-rendered: title, description,
  heading, explanation blocks with formulas, and the lab island **prerendered** in its ready
  state - axes, theory overlay and empty bins as inline SVG, "0 / 5 000 observations",
  readouts "—" with their reason - so a crawler and a no-script reader see a complete page
  (DEC-09, DEC-15, DEC-29 opening state). A query string opens that state (Q-005 `LabLink`),
  prerendered too, with its notices.
- Once WebAssembly starts, the island takes over the same state: a Canvas 2D stage drawn by
  Quant's own module, a parameter panel, presets, Try this, readouts, a playback bar and a seed
  chip, all live (UX-10..43, ENG-04, ENG-05, ENG-12..16).
- Dragging a parameter updates the view every frame; discrete changes morph (UX-12, UX-13);
  playback plays, pauses, steps, scrubs, restarts and runs to the end at nine speeds
  (UX-20..24, DEC-27); the URL follows the state without adding history entries (ENG-40);
  Share copies the canonical link (ENG-43); New seed draws a fresh seed (ENG-35).
- Desktop, tablet (drawer) and phone (bottom sheet) layouts (2.3, DEC-27); A11Y-01..06 in
  full, with a Motion choice next to the theme (DEC-27, A11Y-03).
- Everything is styled from design tokens with the provisional look (DEC-25); charts read the
  same tokens, so a theme or motion switch redraws without recomputing (DS-02, DS-04).
- No cookie, no session, no new CSP source, no third-party script; the page carries
  `noindex` (DEC-17).
- The frame budget and the browser determinism are measured and recorded here.

## Out of scope

- **Home, catalogue, methodology, about**: Q-007. Until then the Labs menu lists LAB01 only and
  there is no Methodology link (DEC-26).
- **The O-02 design directions**: Q-008 (DEC-26, DEC-28).
- **Presentation mode** and **link-preview images**: their own work before release 1.0
  (DEC-27).
- **ENG-14 progressive preview and a compute worker**: built only if the measurements below
  miss the budget, in a follow-up spec (decided by tech-lead, Q-005).
- **A swipe gesture for the bottom sheet**: the handle is a button cycling the sheet's three
  positions; dragging the handle is a later refinement (main-agent design, see *Open
  questions*).
- **Engine or link changes**: Q-005 owns them; a change found here goes back into Q-005 before
  it merges (DEC-26).

## Contracts

No `*.Sdk`, no API endpoint. The contracts are the page route, the island's component
parameters, the JS module's exports and imports, and the C# types below.

### Projects and references

- `Kmg.Lumini.Quant.Web` references `Kmg.Lumini.Quant.LabEngine`, sets
  `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` (required by `[JSImport]`/`[JSExport]`), and
  stays interpreted (no AOT; spike FINDINGS 1).
- New `test/Quant/Kmg.Lumini.Quant.Web.UnitTests`, referencing Quant.Web the way
  `test/Platform/Kmg.Lumini.Platform.Web.UnitTests` references Platform.Web; in `Lumini.slnx`
  under `/test/Quant/`. No bUnit, no JavaScript test runner (08-Testing-Strategy: component
  rules live in plain C#).


### Page and island

- `src/Quant/Kmg.Lumini.Quant.Bff/Components/Pages/Labs/Distributions.razor`, route
  `@page "/labs/distributions"` (a literal route, so the cookie host test needs no slug).
  Static SSR: `<PageTitle>Distributions - Quant</PageTitle>`, a meta description, the static
  **h1 "Distributions"**, the blocks *What you see* and *Caveats*, a `<noscript>` notice, and
  the island. The page lays the content out as a CSS grid; the island's top-level elements take
  named grid areas, so its Share button sits in the title row right of the static h1 (an
  island's root elements render as siblings in the page). The h1 stays static so it is present
  without script and `FocusOnNavigate` (`Routes.razor`) points at a node the island never
  replaces (product-owner; tech-lead).
- `src/Quant/Kmg.Lumini.Quant.Web/Labs/Lab01Lab.razor`, `@rendermode InteractiveWebAssembly`
  with prerender, parameter `string? Query` (the request's raw query string). It is split into
  child components in `Labs/` - `Lab01Header` (Share), `Lab01Notices`, `Lab01Stage` (the chart
  only), `Lab01Panel`, `Lab01TryThis`, `Lab01Readouts`, `Lab01PlaybackBar` (with the seed
  chip), `Lab01Theory` - so per-frame updates re-render only what changed (`ShouldRender`) and
  tasks do not collide in one file.
- **Prerender** (`!RendererInfo.IsInteractive`): parse `Query` with `LabLink.Parse`, clamp
  progress, compute with `Lab01Run`, render the histogram as inline SVG (fixed `viewBox`
  800 x 400, at most 100 `rect`s, the pdf as one `polyline` sampled every 2 viewBox units or the
  pmf as outlined markers, axes and labels, `vector-effect="non-scaling-stroke"`, no `<style>`
  element - CSP `style-src 'self'`), readouts as text, notices. Every control renders
  `disabled`, Share included. A "Loading the lab…" status in the playback bar appears through a
  CSS animation delayed 1 s - no script - and is gone once the island is interactive.
- **Interactive**: Blazor WebAssembly replaces the prerendered DOM inside the island (no
  hydration). The interactive render keeps rendering the same SVG until `JSHost.ImportAsync`
  and `start` succeed; then a `stageLive` flag renders the `<canvas>` in the same box and the
  next `OnAfterRenderAsync` starts the module. On failure the flag stays false, the SVG stays,
  and a notice reads "The interactive lab could not start. Reload the page to try again." The
  same query is parsed again in the browser (deterministic, so no `PersistentComponentState`);
  a count or a last digit may differ from the server's within the FINDINGS 4 tolerance -
  accepted. The replacement drops focus inside the island - accepted, the controls were
  disabled until then.
- **Same-page navigation**: an enhanced navigation to `/labs/distributions?...` while on the
  page hands the retained island a new `Query`; `OnParametersSet` re-opens from it (session
  reset, notices shown again) only when it differs from the last applied query and from the
  current canonical query. Leaving the page disposes the island: `DisposeAsync` calls `stop`.

### JS module `wwwroot/js/lab-stage.js` and its bridge

Loaded once with `JSHost.ImportAsync("lab-stage", "../js/lab-stage.js")` (resolves to
`/js/lab-stage.js`, under `'self'`). At top level it obtains the .NET exports with
`globalThis.getDotnetRuntime(0)` and `getAssemblyExports("Kmg.Lumini.Quant.Web.dll")`.

Exports (`[JSImport]` in `Kmg.Lumini.Quant.Web.Labs.Lab01StageInterop`):

| Export | Purpose |
|---|---|
| `start(stageId, canvasId, flags)` | binds the canvas and adds the stage to the module's one shared frame loop; `flags` is an int bitmask - `Keyboard = 1` (the stage receives the document `keydown` routing for shortcuts and slider keys), `Compact = 2` (no axis labels, no strip), `WhenVisible = 4` (the stage is active only while an `IntersectionObserver` sees it); the LAB01 page passes `Keyboard` only |
| `stop(stageId)` | removes the stage from the loop, the observers and the key routing |
| `invalidate(stageId)` | asks for a frame when the loop is idle |
| `draw(stageId, geometry: Float64 MemoryView, layout: Int32 MemoryView, transition)` | draws one frame; copies both views with `.slice()` before returning, never keeps a view; `transition` 0 none, 1 morph, 2 cross-fade, 3 grow |
| `replaceUrl(query)` | `history.replaceState(history.state, "", location.pathname + (query ? "?" + query : ""))` - keeps Blazor's `_index`/`userState`; never `pushState` |
| `copyText(text): Promise<boolean>` | `navigator.clipboard.writeText`; `false` on refusal |

Imports from .NET (`[JSExport]` on `Kmg.Lumini.Quant.Web.Labs.Lab01StageBridge`):

| Export | Called |
|---|---|
| `bool Frame(int stageId, double timestampMs, int env)` | once per animation frame for each active stage; `env` is `StageEnvironment` (`ReducedMotion = 1` from `data-motion="reduce"`, `CanHover = 2` from `matchMedia("(hover: hover)")`, cached with a `change` listener, `HalfVisible = 4` for `WhenVisible` stages at an intersection ratio >= 0.5); advances playback and tweens, recomputes if inputs changed, calls `draw`; `false` makes **that stage** idle until `invalidate` (also for an unknown id) - the shared loop stops only when no stage is active |
| `bool Shortcut(int stageId, string key, string focusKind)` | for Space, ArrowRight, Home, End without Ctrl/Alt/Meta; `focusKind` carries the focused element's tag, type and role; `true` means handled, and JS then calls `preventDefault` |
| `bool SliderKey(int stageId, string parameterId, string key)` | for Arrow keys, PageUp, PageDown, Home, End on an element with `data-lab-param`; JS calls `preventDefault`; the new value comes from `Lab01Controls` |

Stage registry (decided by tech-lead, so spec Q-007's previews reuse the bridge unchanged):
the bridge's static dictionary holds `Labs.ILabStage` - `bool Frame(double timestampMs,
StageEnvironment env)` (`[Flags] enum StageEnvironment { None = 0, ReducedMotion = 1,
CanHover = 2, HalfVisible = 4 }`),
`bool Shortcut(string key, string focusKind)`, `bool SliderKey(string parameterId, string key)`
- registered through `Labs.LabStageRegistry` (`int Register(ILabStage)`, `void Unregister(int)`,
ids handed out by the registry); the `[JSExport]`s look the id up and delegate, an unknown id
returns `false`. The module keeps **one** `requestAnimationFrame` loop over all active stages,
**one** `MutationObserver` on `<html>` and **one** document `keydown` listener serving only
stages started with `Keyboard`. The prerender SVG is its own component,
`Labs/Lab01/Lab01StageSvg.razor` (a `Lab01ChartModel` and a `bool Compact`), used by
`Lab01Stage` and by Q-007's previews. A `WhenVisible` stage gets frames only while it
intersects the viewport (thresholds 0 and 0.5) and is invalidated when it re-enters; the
`MutationObserver` on `data-motion` invalidates every started stage, and C# decides from `env`.
The prerendered SVG stays on show until the module's **first `draw`** for that stage, which
sets `data-stage-live` on the stage box (CSS then hides the SVG). The per-frame step - advance,
refresh, chart model, pack, draw with a transition - is one plain reusable type,
`Labs.Lab01StageFrame`, which the page's `ILabStage` and Q-007's preview call.

Mechanics (decided by tech-lead): both classes are `[SupportedOSPlatform("browser")] static
partial class` and are called only when `RendererInfo.IsInteractive` and
`OperatingSystem.IsBrowser()`; `Lab01Session`, `Playback` and `Lab01ChartModel` never
reference them, because the server prerender and the unit tests load the same assembly. The
bridge holds a static `Dictionary<int, ...>` of stages. An exception in `Frame` surfaces as a JS
`Error`: the module catches it, stops the loop, and the session goes to `Failed`. `draw` stays
synchronous; spans are valid only during the call. The packing of `geometry` and `layout` is a
constant table shared by `Lab01ChartModel` and the module, commented in both.

The module owns the `requestAnimationFrame` loop; Blazor events only change the session and
call `invalidate`. At most one compute per frame; the newest inputs win (ENG-05 by construction
while compute is synchronous). It reads colour and motion tokens with
`getComputedStyle(document.documentElement)` once at start and again when a `MutationObserver`
on `<html>` sees `data-theme` or `data-motion` change, then redraws the last geometry without
recomputing (DS-02). Transitions: 1 tweens the geometry over 200 ms ease-out cubic; 2
cross-fades over 250 ms; 3 tweens bar heights over 200 ms while the strip appends or removes;
0 draws the target - drags, playback, and every change under reduced motion.

### C# types in Quant.Web (plain, unit-tested)

Folder `Labs/Lab01/` uses namespace `Kmg.Lumini.Quant.Web.Labs`, so the engine's static class
`Lab01` never collides with a namespace (as in Q-005); the test project does the same.

| Type | Responsibility |
|---|---|
| `Formatting.NumberFormat` (static) | the fixed "en" profile: `Real(double, int significantDigits = 4)`, `Integer(long)`, `Estimate(Estimate, int significantDigits = 4)` ("—" when undefined), `Progress(long k, long n)`, `bool TryParse(string, out double)`; invariant digits plus its own grouping (U+202F for integer parts of 4+ digits) and minus (U+2212); never reads `CurrentCulture` |
| `Text.Formulas` (static) | every formula as a `MarkupString` holding one complete `<math display="block">` or `<math display="inline">` element in MathML Core; never written as Razor element markup inside the island (the .NET 10 interactive renderer creates MathML in the wrong namespace, aspnetcore PR 64632; re-check on .NET 11) |
| `Text.LabText`, `Text.Lab01Text` (static) | every UI string, undefined-reason texts included; one home for a later translation (O-01) |
| `Labs.Lab01Controls` | per parameter id a `ControlSpec(double Step, double PageStep, int Decimals, IReadOnlyList<double>? Ladder)`; the n and speed ladders; `NextValue(id, value, key)`, `DragValue(id, position)`, the Uniform stop |
| `Labs.Playback` | states `Ready`, `Playing`, `Paused`, `Completed`, `Failed`; `Speed` (one of nine); `Progress`; `Advance(double timestampMs, double unitsPerSecond, int max)`, carrying fractional units across frames and capping a long gap (a background tab) at one frame's worth; `Play`, `Pause`, `Step`, `Restart`, `RunToEnd`, `Seek(int)`, `ClampTo(int)`, `Fail(string reasonCode)` |
| `Labs.Lab01Session` | composes `ParameterValues`, `Seed`, `Playback` and one `Lab01Run` (`Update`); applies a change (parameter, preset, try-this, reset, new seed, typed seed, typed value) and reports its `Transition` (UX-13 by parameter class: Model morph, Size grow, Structure and seed cross-fade, View morph); owns the canonical query and the Share URL |
| `Labs.Lab01ChartModel` | from a `Lab01Snapshot` and the y-axis choice to bar geometry, overlay points, axis range and the packed arrays for `draw` and for the SVG prerender |
| `Labs.ReadoutTween` | rolls numeric readouts over 200 ms ease-out cubic on discrete changes, driven by the frame timestamp |
| `Labs.ReadoutAnnouncer` | the A11Y-06 live-region text: final values only, at most once per second, by timestamp |
| `Labs.ShortcutPolicy` | `Applies(string key, string focusKind)` - the per-key exclusion table |
| `Labs.UrlSyncPolicy` | when the address bar is written, by timestamp |

Every policy, playback, tween and announcer takes timestamps as arguments (the rAF timestamp
from `Frame`); no real clock in unit tests (CLAUDE.md, Testing).

### Behaviour rules

**Parameters and controls** (UX-10..16, A11Y-02; product-owner on tech-lead's proposal):

| Parameter | Control | Step / Page step |
|---|---|---|
| Distribution | segmented control | - |
| mu, a, b | slider + field | 0.1 / 1 |
| sigma | slider + field | 0.05 / 0.5 |
| Exponential lambda | slider + field | 0.05 / 0.5 |
| m | slider + field | 1 / 10 |
| p | slider + field | 0.01 / 0.1 |
| Poisson lambda | slider + field | 0.1 / 1 |
| bins | slider + field | 1 / 10 |
| n | ladder slider + field | 1-2-5 ladder 1 .. 100 000 (16 rungs): arrows one rung, Page Up/Down three |
| y-axis | segmented control (Density / Frequency); "Probability mass", not selectable, for a discrete distribution | - |
| speed | native `<select>` in the playback bar | nine stops 0.25x .. 64x; keys are the browser's |

- Sliders are native `<input type="range">` (pointer and touch drag, focus and the slider role
  for free) with `step` = the control's step; `n` is the rung index 0..15 with `aria-valuetext`
  carrying the real value; an off-grid value shows its true value in `aria-valuetext`. Arrow
  keys, PageUp/Down, Home and End are routed through `SliderKey` (decided by tech-lead):
  Blazor's `@onkeydown:preventDefault` cannot be conditional per key, and the native range
  would sanitise an off-grid value instead of moving to the next grid value. Tab and every
  other key pass through.
- Home/End go to the range ends. From an off-grid value an arrow or Page key moves to the next
  grid value in that direction (grid = multiples of the step: `mu` 0.37 goes up to 0.4, down to
  0.3; `n` 3 000 up to 5 000, down to 2 000). Dragging snaps to the step (to the rungs for `n`,
  whose track is evenly spaced per rung). A slider value is `Math.Round(value, Decimals)`.
- Each slider shows small muted min and max labels under its ends (formatted by
  `NumberFormat`; for `n` "1" and "100 000"), its current value in the editable field, and
  `aria-valuemin`/`aria-valuemax`/`aria-valuetext`; the field is `aria-describedby` a visually
  hidden "Allowed range <min> to <max>.". LAB01 parameters are dimensionless: no unit is shown
  (product-owner).
- A typed field accepts any valid value, unsnapped, parsed by `NumberFormat.TryParse`; an
  invalid one is not applied and the last valid value stays, with an inline message (UX-14):
  real parameters "<symbol> must be between <min> and <max>."; integer parameters (m, n, bins)
  "<symbol> must be a whole number between <min> and <max>." for both out-of-range and
  non-integer (product-owner). Uniform: a key or drag stops at the closest grid value keeping
  `b - a >= 0.01`, with a short boundary cue; a typed violation reads "b must be at least 0.01
  greater than a." (UX-15, DEC-29).
- Changing the distribution keeps the other distributions' values for the session (DEC-29).
- Presets and Try this apply as Q-005 defines (`ApplyTo`, `ProgressAfter`); a Try-this never
  starts playback. "Reset to defaults" restores every parameter, keeps seed and progress
  (clamped).

**Playback** (ENG-04, UX-20..24, DEC-27): 1x = 250 observations per second (doc 4). Play from
`Ready` or `Paused`; at `n` the state is `Completed`; Run to end jumps to `n`; Restart sets 0
and `Ready`, keeps the seed; Step adds one observation; the scrubber seeks any progress and
shows exactly that state (ENG-03). Parameters stay live in every state; a size change clamps
progress (ENG-13). A computation error sets `Failed`, keeps the last valid view marked partial
with the reason (ENG-04). Pause takes effect within 100 ms (UX-24). During playback the
readouts and the playback bar text update at most 10 times per second; the stage every frame.
Under reduced motion progress keeps the selected speed, but the stage, strip, scrubber and
readouts redraw at most every 500 ms; Play, Pause, Completed, Run to end, Step, the scrubber
and parameter changes redraw at once with no morph; the newest observation is highlighted
without animation (product-owner, DEC-30).

**Shortcuts** (DEC-27 as refined by DEC-31): Space play/pause, → step, Home restart, End run to
end; never with Ctrl, Alt or Meta held, never on a repeated Space; a handled key calls
`preventDefault`. Exclusions by focus (`ShortcutPolicy`): Space on a button, checkbox, radio
(a segmented control's options included), link, text field, select, or role
menu/menuitem/listbox; → on a slider (the scrubber included), radio
group/segmented control, select/listbox/menu/menuitem, text field; Home/End on a text field,
slider, select/listbox/menu. So after clicking Play, → steps. Hint, from a "Keyboard
shortcuts" button in the playback bar: "Space: play or pause · →: step · Home: restart · End:
run to end. Not while typing in a field or using a slider."

**Seed** (UX-30, UX-31, DEC-20): the chip shows 8 lowercase hex characters; Copy copies them
("Seed copied"); New seed (dice) calls `Seed.New(RandomNumberGenerator.Fill)` - never during
prerender - and cross-fades at the same progress; a typed seed is parsed by `Seed.TryParse`,
refused with "Seed must be 1 to 8 hex characters (0-9, a-f)." and the last valid seed kept.

**Link** (ENG-40..43, DEC-29): the address bar is written only by `replaceUrl`, as
`UrlSyncPolicy` decides: once a change has settled - during a drag 300 ms after the last change
(a true debounce) and at once on drag end; while playing only on pause, completion or a settled
parameter change. The island never reads state from `NavigationManager.Uri` (stale after
`replaceState`) and never calls `NavigationManager.NavigateTo` (with no interactive router that
is a server page load). A link's `t` above its sample size is clamped to `n` silently and shows
`Completed`; the first write carries the clamped `t` (product-owner). **Share** - a button with
a link icon right of the h1 (icon-only "Share link" on phones), hidden under `<noscript>` -
copies `NavigationManager.BaseUri + "labs/distributions?" + LabLink.Format(current state)`,
current progress included; feedback "Link copied" for about 2 s and a polite announcement; if
the clipboard refuses, a popover "Copy this link:" with the URL selected in a read-only field
(seed: "Copy this seed:").

**Notices** (ENG-42): from `LinkParseResult`, once on load (and again on a same-page
navigation that re-opens), as inline banners above the stage that push the stage down and never
overlay it, `role="status"`, icon and text, a "Dismiss notice" button, no timeout; the version
banner first:

- version: "This link was made with a different version of Quant's simulation engine
  (v{LinkEngineVersion}; this page uses v{EngineVersion.Current}). Your settings are kept, but
  the random sample may differ from the one the sender saw."
- rejected: "Some settings in this link were not valid, so their default values are used:
  {labels}." - panel labels in `RejectedKeys` order joined with ", " (a key maps to the
  parameter that applies under the parsed values, so `lambda` names the right rate); `s`
  "Seed", `t` "Progress", `v` "Engine version".
- no script (`<noscript>` in the static page, no Dismiss): "The interactive lab needs
  JavaScript. Without it you see this view as a still picture."
- start failure: "The interactive lab could not start. Reload the page to try again."

**Readouts** (UX-40..43, ENG-54): Observations `k / n`; x̄ | E[X] and x̄ − E[X]; s² | Var[X] and
s² − Var[X]; s | √Var[X]; Below range (count and share) | P(X below range); Above range |
P(X above range). Four significant digits, tabular figures; undefined shows "—" with its reason
on hover and focus ("Needs at least 1 observation." / "Needs at least 2 observations."). On a
discrete change (typed value, preset, Try this, reset, toggle, distribution change, new seed,
Step, Restart, Run to end, scrubber release) each number rolls from the old to the new value
over 200 ms ease-out cubic, every intermediate formatted the same way; no roll during a drag,
during playback, under reduced motion, or between "—" and a number; the text alternative and
the live region carry final values only (UX-12; product-owner).

**Top bar** (2.1, DEC-26, DEC-27): logo, a "Labs" menu listing built labs (LAB01 only), the
theme switcher, and the Motion switcher - visible label "Motion", buttons "System / Reduced /
Full", default System. The menus use the native Popover API (`<button popovertarget>` and
`popover`): no script, Escape and light dismiss built in, no CSP source (decided by tech-lead).
Below 768 px theme and motion move into one "Display" popover. `MainLayout`'s `<main>` loses its
`max-w-5xl` (the lab needs the width); `Home` and `NotFound` wrap their own content in
`max-w-5xl`; the header keeps its container.

**Motion** (A11Y-03; tech-lead and product-owner): `localStorage` key `quant-motion` = `reduce`
or `full`, absent = System. The existing nonce boot script in `App.razor` resolves the stored
choice, or `matchMedia("(prefers-reduced-motion: reduce)")` for System, to
`data-motion="reduce"` or `"full"` on `<html>` before first paint - always set after boot, like
the theme. A new module `wwwroot/js/motion.js`, loaded by tag next to `theme.js` with
`@Assets`, wires `[data-motion-choice]` buttons (`aria-pressed`), follows the media query's
`change` for System and the `storage` event, and re-applies on `enhancedload` (enhanced
navigation strips attributes on `<html>`, as `theme.js` already handles). The boot script's
comment names both keys and both modules. `app.css` gets `@custom-variant reduce-motion
(&:where([data-motion=reduce], [data-motion=reduce] *));` and a no-script fallback
`@media (prefers-reduced-motion: reduce)` on `:root:not([data-motion=full])`.

**Layout** (2.3, DEC-27): desktop >= 1200 px as drawn, panel 320-360 px scrolling on its own;
tablet 768-1199 px panel in a right-side drawer, readouts under the stage; phone < 768 px stage
full width on top, a compact readout strip, the playback bar pinned to the bottom, parameters in
a bottom sheet whose handle (a button) cycles closed / half / full - at half the stage stays
visible.

**Accessibility** (A11Y-01..06): AA contrast in both themes, data colours >= 3:1 against the
stage; every control keyboard-operable with a visible focus ring; reduced motion as above; the
stage has a text alternative - a summary sentence and a table of the current readouts; meaning
never by colour alone (empirical filled, theory dashed outline; below/above with arrows and
words); readout changes announced politely at most once per second during playback.

**Look** (DEC-25, decided by tech-lead): `Styles/app.css` gains the colour roles
`--quant-empirical`, `--quant-theory`, `--quant-highlight`, `--quant-positive`,
`--quant-negative`, `--quant-warning` in all three theme blocks with `--color-*` aliases,
spacing, radius, type-scale and motion tokens, the `reduce-motion` variant and
`math { font-family: math; }`; its comment that Quant's markup lives only in Quant.Bff is
corrected (Quant.Web now has components too). System font stacks only: a sans for UI, a
monospace with tabular figures for numbers and the seed. Glass only on floating panels; nothing
from the 2.4 *Avoid* list.

### LAB01 copy (Default, product-owner)

Verbatim in `Text.Lab01Text` / `Text.Formulas`:

- **What you see**: "The lab draws observations one at a time from the distribution you
  choose, and each one drops into its bar of the histogram. The dashed line is the theory: the
  density curve for a continuous distribution, or outlined markers for the probability of each
  value of a discrete one. With Density on the y-axis, bar areas are comparable with the area
  under the curve; with Frequency, each bar is the share of observations in it. Values beyond
  the drawn range are counted in "below" and "above", not dropped. The strip under the chart
  shows the last 60 observations on a number line, newest highlighted. On the right, each
  sample statistic sits next to the value the theory predicts."
- **Theory** - lead: "Each observation is drawn independently from the same distribution. The
  sample statistics on the right estimate the distribution's mean and variance, and get closer
  to them as the sample grows." Then, for the selected distribution:
  - Normal: "The bell curve: values cluster symmetrically around the mean μ, with spread σ. It
    appears whenever many small independent effects add up." f(x) = 1/(σ√(2π)) e^(−(x−μ)²/(2σ²));
    E[X] = μ; Var[X] = σ².
  - Uniform: "Every value between a and b is equally likely; nothing outside can occur."
    f(x) = 1/(b−a) for a ≤ x ≤ b, 0 otherwise; E[X] = (a+b)/2; Var[X] = (b−a)²/12.
  - Exponential: "The waiting time until the next event when events happen at a constant
    average rate λ. Short waits are most common, but long ones do happen, which makes the shape
    skewed to the right." f(x) = λe^(−λx) for x ≥ 0; E[X] = 1/λ; Var[X] = 1/λ².
  - Binomial: "The number of successes in m independent trials, each succeeding with
    probability p - for example heads in m coin flips." P(X = x) = C(m, x) pˣ(1−p)^(m−x) for
    x = 0, 1, …, m; E[X] = mp; Var[X] = mp(1−p).
  - Poisson: "The number of rare, independent events in a fixed interval when they occur at an
    average rate λ - for example calls per minute." P(X = x) = e^(−λ)λˣ/x! for x = 0, 1, 2, …;
    E[X] = Var[X] = λ.
- **Try this** (ids Q-005): "Small samples are noisy" - "Press New seed a few times: the shape
  jumps around from sample to sample, although the distribution never changes."; "More data,
  closer fit" - "Play at 64x and watch the bars settle onto the curve while the gap between x̄
  and E[X] shrinks."; "Bins change the picture" - "Drag Bins from 10 to 100: the same data look
  smooth, then jagged - only the drawing changed, not the sample."; "Same draws, new
  parameters" - "Drag μ and the whole histogram slides without changing shape; drag σ and it
  stretches around μ - every observation is the same draw, rescaled."; "A count that looks
  Normal" - "Now drag p towards 0.02 and watch the symmetric bell become skewed and pile up near
  0."
- **Caveats**: "A finite sample never matches the curve exactly. The gaps are large for small
  samples and shrink roughly like 1/√n, so they never vanish completely." / "The picture
  depends on the bins: too few hide the shape, too many make noise look like structure. The
  data are the same either way." / "The bars do not always span the whole distribution. Where
  the distribution has a hard edge, the bars stop at that edge: 0 for the Exponential, a and b
  for the Uniform. Elsewhere they stop at the 0.1% and 99.9% points. So the bars hold the
  central 99.8% of a Normal, all of a Uniform and 99.9% of an Exponential. For a discrete
  distribution there is one bar per value from its 0.05% to its 99.95% point, which holds at
  least 99.9% of the probability. Observations outside the bars are not dropped: they are
  counted in "◂ below" and "above ▸" and still count in the totals." / "The numbers come from a
  pseudo-random generator: they behave like random draws, but the same seed always gives the
  same sample, which is what makes a link reproducible." / "Real data rarely follow any of these
  five distributions exactly; they are models, not descriptions of the world."
- **Labels**: Distribution (Normal / Uniform / Exponential / Binomial / Poisson); Mean μ; Std.
  deviation σ; Lower bound a; Upper bound b; Rate λ; Trials m; Success probability p; Sample
  size n; Bins; Y-axis (Density / Frequency / Probability mass).
- **Readout names and tooltips**: Observations - "Observations drawn so far, out of the sample
  size n."; Sample mean x̄ - "Average of the observations drawn so far."; Mean E[X] - "The mean
  the distribution predicts - the long-run average."; Sample variance s² - "Average squared
  distance from x̄, dividing by k − 1."; Variance Var[X] - "The spread the distribution
  predicts."; Sample std. deviation s / Std. deviation √Var[X] - "Square root of the variance,
  in the same units as the data."; Below range - "Observations smaller than the first bar. They
  are counted in every share but not drawn."; P(X below range) - "Probability that a value falls
  below the first bar."; Above range / P(X above range) - the same with "larger" and "last bar".
- **Axes**: x "Value x"; y "Density" / "Frequency (share of observations)" / "Probability mass".

## Domain

No aggregate, no persistence, no migration. No engine value changes (Q-005 owns them; the one
surface gap this page found, `LinkParseResult.LinkEngineVersion`, went into Q-005).

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

NumberFormatTests
- Real_FourSignificantDigits_IsTabularText
- Real_NegativeValue_UsesUnicodeMinus
- Integer_FourDigits_GroupsWithNarrowNoBreakSpace
- Integer_ThreeDigits_IsNotGrouped
- Estimate_Undefined_ReturnsEmDash
- Progress_FormatsBothSidesGrouped
- TryParse_AsciiHyphenAndSpaces_Parses
- TryParse_UnicodeMinusAndNarrowSpace_Parses
- TryParse_CommaDecimal_IsRefused
- Format_IndependentOfCurrentCulture

FormulasTests
- Formulas_Each_IsWellFormedXml
- Formulas_Each_UsesOnlyMathMLCoreElements
- Formulas_Each_HasMathRootWithDisplay

LabTextTests
- UndefinedReason_NeedsOne_Text
- UndefinedReason_NeedsTwo_Text
- RangeMessage_RealParameter_IsBetweenMinAndMax
- RangeMessage_IntegerParameter_IsWholeNumberBetweenMinAndMax

Lab01ControlsTests
- ControlSpec_EveryLab01Parameter_HasOne
- SliderValue_AnyIndex_FormatsWithoutRoundingNoise
- Ladder_EndsAtParameterMinAndMax
- NextValue_OffGridValue_MovesToNextGridValueInDirection
- NextValue_OnGrid_MovesByStep
- NextValue_HomeEnd_GoToRangeEnds
- NextValue_LadderPageKey_MovesThreeRungs
- DragValue_SnapsToStep
- DragValue_LadderSnapsToRung
- UniformStop_KeyAtLimit_StopsAtClosestGridValueKeepingMinGap
- UniformStop_DragAtLimit_StopsKeepingMinGap
- SpeedLadder_IsTheNineStops

PlaybackTests
- New_IsReadyAtZero
- Play_FromReady_IsPlaying
- Advance_AtOneX_Adds250PerSecond
- Advance_FractionalUnits_CarryAcrossFrames
- Advance_AtHighSpeed_BatchesUnitsWithoutLoss
- Advance_LongGap_IsCapped
- Advance_ReachingMax_IsCompleted
- Pause_ThenAdvance_DoesNotMove
- Step_AddsOneUnit
- Restart_IsReadyAtZero
- RunToEnd_IsCompletedAtMax
- Seek_AnyProgress_SetsIt
- ClampTo_SmallerMax_ClampsAndCompletesIfAtEnd
- Fail_KeepsProgressAndIsFailed

Lab01SessionTests
- FromLink_OpensParsedState
- FromLink_ProgressAboveSize_ClampsSilentlyToCompleted
- ModelChange_KeepsSeedAndProgressWithMorphTransition         (ENG-12, UX-13)
- SizeChange_ClampsProgressWithGrowTransition                 (ENG-13, UX-13)
- StructureChange_KeepsProgressWithCrossFade                  (ENG-15, UX-13)
- ViewChange_MorphsWithoutNewDraws
- NewSeed_UsesTheGivenSeedKeepsProgressWithCrossFade          (UX-31)
- TypedSeed_Invalid_IsRefusedWithMessageAndKeepsSeed
- TypedValue_OutOfRange_IsNotAppliedAndReportsRangeMessage    (UX-14)
- TypedValue_NonInteger_IsNotAppliedAndReportsWholeNumberMessage
- TypedValue_UniformGapViolation_ReportsGapMessage            (UX-15)
- Preset_AppliesValuesAndKeepsProgress
- TryThis_EndSetsProgressToNewSizeAndDoesNotPlay
- Reset_RestoresDefaultsKeepsSeedAndClampsProgress
- DistributionSwitchBack_RestoresPreviousValues
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteCanonicalWithCurrentProgress
- SameQueryAgain_DoesNotReopen
- DifferentQuery_ReopensAndShowsNotices
- ComputationError_SetsFailedAndKeepsLastSnapshot             (ENG-04)

Lab01ChartModelTests
- Continuous_DensityHeights_AreCountOverTotalTimesWidth
- Continuous_FrequencyHeights_AreCountOverTotal
- Discrete_Heights_AreMassPerValue
- ProgressZero_HasEmptyBarsAndTheOverlay
- Overlay_Continuous_SamplesThePdfEveryTwoUnits
- Overlay_Discrete_HasOneMarkerPerValue
- Pack_RoundTripsThroughTheLayoutTable

ReadoutTweenTests
- DiscreteChange_RollsOver200MsEaseOut
- Drag_PlaybackOrReducedMotion_ShowsTargetAtOnce
- UndefinedToNumber_DoesNotRoll

ReadoutAnnouncerTests
- Playing_AnnouncesAtMostOncePerSecond
- Announces_FinalValuesOnly

ShortcutPolicyTests
- Space_OnButtonOrTextFieldOrLink_IsExcluded
- Space_OnRadioOrSegmented_IsExcluded
- ArrowRight_OnButton_Applies
- ArrowRight_OnSliderOrSegmentedOrTextField_IsExcluded
- HomeEnd_OnTextFieldSliderOrListbox_IsExcluded
- AnyKey_WithModifier_IsExcluded
- Space_Repeated_IsExcluded

UrlSyncPolicyTests
- SettledChange_WritesOnce
- Drag_WritesOnlyAfter300MsWithoutChange
- DragEnd_WritesImmediately
- Playing_WritesOnlyOnPauseCompletionOrParameterChange

NoticeTests
- Rejected_ListsPanelLabelsInRejectedOrder
- Rejected_SharedKeyLambda_NamesTheApplyingRate
- Rejected_SeedProgressVersion_UseTheirNames
- Version_NamesLinkAndCurrentVersion
- VersionDiffers_ComesFirst

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests
- Get_Distributions_RendersTitleExplanationAndFormulasOnTheServer
- Get_Distributions_PrerendersTheIslandAsWebAssemblyComponent
- Get_Distributions_PrerendersReadyStateSvgWith40BarsAndEmptyReadouts
- Get_Distributions_PrerendersControlsDisabled
- Get_Distributions_WithQuery_PrerendersThatState
- Get_Distributions_InvalidQuery_PrerendersTheNotice
- Get_Distributions_HasNoscriptNotice
- Get_Distributions_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies           (existing, now covers the route)
- Get_Page_BootScriptSetsMotionAttribute
- Get_Page_TopBarHasLabsMenuAndMotionSwitcher
```

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium and Firefox (and Safari if available), under the enforced CSP: no
   console error or violation; `lab-stage.js` served through the import map's fingerprinted
   URL; formulas render as MathML; New seed works in WebAssembly; Share and Copy write the
   clipboard, and the fallback popover appears when the clipboard is refused; theme and motion
   switch redraw without recompute; the three breakpoints, the drawer and the bottom sheet;
   keyboard-only operation of every control, the slider keys and the shortcuts; focus after
   boot; enhanced navigation into, out of and within the page (a different query); no
   `SecurityError` from `history.replaceState` during long drags; A11Y-01 contrast (AA text,
   3:1 data colours) in both themes; reduced-motion behaviour; a screen-reader pass for the
   announcements.
2. **Determinism** (deferred from Q-003): browser readouts and counts at three states (the
   default, a Binomial, an Exponential at n = 100 000) against the desktop values - values
   within 1e-9 relative, counts equal or within a small tolerance (FINDINGS 4).
3. **Performance** (ENG-61, ENG-62) - the spike's `perf/measure.mjs` (branch
   `spike/quant-lab-engine`; the task records the commit it ran from), headless Chromium,
   interpreted build, x6 CPU throttle as the assumed proxy for the ENG-60 reference phone
   (tech-lead), x4 and x1 recorded for information:
   - drags: mu, Binomial p and Poisson lambda at n = 5 000 and n = 100 000 - main-thread work
     per update p95 <= 33 ms at x6 and <= 16.7 ms at x1;
   - drag release to settled result at n = 100 000 - <= 500 ms (ENG-61);
   - playback at 64x near the end at n = 100 000 - <= 33 ms per frame at x6;
   - scrub and step at n = 100 000 - respond within 100 ms (ENG-62);
   - a seed change and a distribution change at n = 100 000 - a change that blocks the main
     thread for more than one x6 frame is a miss (ENG-62 "heavy computation never blocks input
     handling or rendering"); Q-005 expects about 70 ms there, so this is likely the first
     miss.
   Numbers are recorded here. A miss opens the follow-up spec for ENG-14 and the worker (or an
   incremental snapshot in the engine, additive and version-neutral); the slice still merges,
   with the miss named.

**Results (task 10, 2026-10-15)**, from 327889f. Debug on Development and a Release publish
(interpreted, no AOT) on Production; playwright-core 1.56.1 driving the system Chrome and
Playwright Firefox build 1495. Safari/WebKit was not available and was not run; no real screen
reader was run (the live region, `aria-valuetext` and the text-alternative table were checked
instead).

1. **Browsers** - pass in Chromium and Firefox, except three defects sent to task 11:
   - **D1** (task 3): picking a lab from the Labs popover leaves focus on the "Labs" button
     after enhanced navigation; the h1 never gets it. A plain link focuses the h1.
   - **D2** (task 7, token from task 3): the Uniform boundary cue, 12 px `text-warning`
     #B7791F on white, is 3.64:1 in the light theme, below AA (dark: 10.93:1).
   - **D3** (task 6): the canvas clips the right-most x tick label when the range ends on a
     tick ("0.01" at Uniform a = 0, b = 0.01); the SVG prerender does not.

   Everything else passed: CSP with a nonce and zero violations, no `Set-Cookie`; the module
   only through `lab-stage.<fingerprint>.js`; MathML in both browsers; New seed; Share and Copy
   and both fallback popovers; theme and motion switch with one paint and no draw; the three
   layouts at 1280, 1440, 1000, 768, 1199 and 390; slider keys, tab order (every stop with a
   visible ring) and the DEC-31 shortcuts key by key; focus after boot on direct load; enhanced
   navigation into, within (re-opens to the new query) and out (no further draws), Back and
   Forward; no `replaceState` during 261 mouse moves or 400 input events and no error; 138 text
   nodes per theme at AA, data colours 3.78-10.09:1; reduced motion redraws every 500-530 ms with
   one paint per preset change; the live region announces final values about once a second.
   Outside this slice: Chromium's automatic `/favicon.ico` 404, and Firefox's Release warning on
   the runtime's deprecated wasm `try`.
2. **Determinism** - pass, exactly. Seed 3f9a01c2, Chromium and Firefox alike: Normal default
   (n = t = 5 000), Binomial m = 10 p = 0.5 (5 000), Exponential lambda = 1 (100 000) and Poisson
   lambda = 4 (100 000) - every bin count equal, the 60 most recent observations bit-equal, every
   readout equal to the desktop .NET values.
3. **Performance** - misses, as Q-005 predicted. Method: the spike's `measure.mjs`
   (`spike/quant-lab-engine` @ 4279b3c) needs the spike page's hooks, so a port of its method
   ran instead - headless system Chrome, GPU on, 1280x900, CDP CPU throttling, 120 mouse moves
   16 ms apart after a 20-move warm-up; work per update from a renderer trace (input, Blazor,
   frame, paint and GC; conservative). p95 in ms at x1 / x4 / x6:

   | Case | x1 | x4 | x6 | Budget | Result |
   |---|---|---|---|---|---|
   | Drag mu / Binomial p / Poisson lambda, n = 5 000 | 8.9-9.1 | 40-44 | 66-69 | 16.7 x1, 33 x6 | x1 pass, x6 miss |
   | Same, n = 100 000 | 22-32 | 103-141 | 183-230 | 16.7 x1, 33 x6 | miss |
   | Release to settled, n = 100 000 | 11-24 | 23-27 | 37-50 | 500 | pass |
   | Playback 64x near the end, n = 100 000 | 19.8 | 85.1 | 151.5 | 33 at x6 | miss |
   | Scrub, n = 100 000 (input to draw) | 13.1 | 64.2 | 87.1 (max 118.5) | 100 | pass on p95 |
   | Step, n = 100 000 (click to draw) | 36.3 | 172.7 | 265.8 | 100 | x1 pass, x4/x6 miss |
   | Seed change, n = 100 000 (longest task) | 87.6 | 294.6 | 420.1 | one x6 frame | miss |
   | Distribution change, n = 100 000 (longest task) | 31.6 | 153.2 | 294.8 | one x6 frame | miss |

   The misses open the ENG-14 follow-up spec (a compute worker or an incremental snapshot); this
   slice merges with them named. Step costs more than scrub because the click re-renders the
   whole island while scrub goes through plain delegates - a lead for that spec.

**Accepted deviations** (accepted by the main agent at review): the code differs from the
text above in these points, each accepted as it is.

- The desktop playback bar spans the stage column, and the readouts sit under the panel.
- The DOM order puts the readouts before the panel.
- The phone shows a compact readout strip with an "All readouts" toggle for the summary and the
  table.
- The tablet drawer is non-modal.
- The phone bottom sheet has no open or close animation.
- A refused typed value stays in its field, with its message, rather than being replaced by the
  last valid value.
- `h1[tabindex=-1]:focus` (the h1 `FocusOnNavigate` focuses) shows no outline.
- *What you see* is rendered inside the island (`Lab01WhatYouSee`, before Theory, for reading
  order) rather than by the static page; it is still in the prerendered HTML.

**Next step for the performance misses**: the ENG-14 follow-up spec - progressive preview and
a compute worker, or an incremental snapshot in the engine (additive and version-neutral) -
measured again by the same method. It is recorded as not yet implemented in
`docs/Architecture/05-BFF-Topology.md`, *Current state*.

## Architecture docs at merge

- `05-BFF-Topology.md`, *Quant frontend*: replace "Stage 1 has no island" - the LAB01 page,
  the island and its SVG prerender, `lab-stage.js` and `motion.js`, the
  `[JSImport]`/`[JSExport]` bridge and the key routing, `replaceState` with `history.state`,
  the boot script's motion job, the popover menus, formulas as MathML strings, `Text/` and
  `Formatting/` as the one text home, the tokens Canvas reads; *Tests* names the new tests.
- `01-Solution-Structure.md`: Quant.Web references the engine (Quant.Bff only through it).
- `08-Testing-Strategy.md`: `Kmg.Lumini.Quant.Web.UnitTests` (the exception entry and the
  tree); the manual browser checks and the performance method.
- Product spec (task): `02-experience-and-design.md` - 2.1 top bar adds Motion and lists built
  labs only; 2.3 anatomy adds Share right of the lab title; UX-20 the nine speeds and the
  per-key shortcut rule; A11Y-03 the reduced-motion redraw cadence; 2.7 the "en" format
  profile. `07-decisions.md` - DEC-30 and DEC-31 (below).

## Plan

Plain C# first, then the page from the outside in. No migration, no SDK contract. **Order
constraint:** implementation starts after Q-005 merges; this branch is rebased onto `main` then
(DEC-26). Files several areas touch - `App.razor`, `MainLayout.razor`, `app.css`, the Quant.Web
csproj, `Lumini.slnx` - each belong to one task.

Waves: {1, 3, 9} -> {2} -> {4} -> {5} -> {6} -> {7} -> {8} -> {10} -> {11}.

## Tasks

- [x] 1. Quant.Web references the engine and allows unsafe blocks; new
  `test/Quant/Kmg.Lumini.Quant.Web.UnitTests` in `Lumini.slnx`; `Formatting.NumberFormat`,
  `Text.Formulas`, `Text.LabText`, `Text.Lab01Text` (all copy). Tests: `NumberFormatTests`,
  `FormulasTests`, `LabTextTests`. - Depends on: none
- [x] 2. `Labs.Lab01Controls`, `Labs.Playback`, `Labs.ShortcutPolicy`, `Labs.UrlSyncPolicy`,
  `Labs.ReadoutTween`, `Labs.ReadoutAnnouncer`. Tests: `Lab01ControlsTests`, `PlaybackTests`,
  `ShortcutPolicyTests`, `UrlSyncPolicyTests`, `ReadoutTweenTests`, `ReadoutAnnouncerTests`.
  - Depends on: 1
- [x] 3. Look and top bar: `app.css` tokens, `reduce-motion` variant and fallbacks; `MainLayout`
  without the `max-w-5xl` main, the Labs and Display popovers and the Motion switcher; `Home`
  and `NotFound` keep their width; the motion job in the `App.razor` boot script and
  `wwwroot/js/motion.js`. Tests: `Get_Page_BootScriptSetsMotionAttribute`,
  `Get_Page_TopBarHasLabsMenuAndMotionSwitcher`. - Depends on: none
- [x] 4. `Labs.Lab01Session`, `Labs.Lab01ChartModel` and the notice texts. Tests:
  `Lab01SessionTests`, `Lab01ChartModelTests`, `NoticeTests`. - Depends on: 2
- [x] 5. The page and the prerendered island: `Pages/Labs/Distributions.razor` (static h1,
  What you see, Caveats, `<noscript>`, grid) and `Labs/Lab01Lab.razor` with its child
  components rendering the SVG stage, readouts, notices, Theory, Try this, panel and playback
  bar in their prerendered, disabled form. Tests: the `Get_Distributions_*` host tests.
  - Depends on: 3, 4
- [x] 6. Interactive stage: `wwwroot/js/lab-stage.js`, `Lab01StageInterop`, `Lab01StageBridge`
  (`Frame`, `Shortcut`, `SliderKey`), the canvas taking over from the SVG, transitions, token
  reading, `replaceUrl` through `UrlSyncPolicy`, Share and Copy through `copyText`, same-page
  navigation and disposal. No new unit tests beyond tasks 2 and 4 (JS and interop: manual
  check 1). - Depends on: 5
- [x] 7. Live panel and playback bar: sliders and fields with key routing, segmented controls,
  presets, reset, Try this, the seed chip, the speed select, the scrubber, readout roll and
  announcements, the text alternative table. No new unit tests (rules in tasks 2 and 4; manual
  check 1). - Depends on: 6
- [x] 8. Layouts: desktop panel, tablet drawer, phone bottom sheet and readout strip. Manual
  check 1. - Depends on: 7
- [x] 9. Product spec: `02-experience-and-design.md` 2.1, 2.3, UX-20, A11Y-03, 2.7 as listed
  under *Architecture docs at merge*. No tests (documentation). - Depends on: none
- [x] 10. Manual verification 1-3 run and reported (browsers, determinism, performance), with
  any defect found sent back to its task; the main agent records the results in this spec in a
  spec commit. - Depends on: 8
- [x] 11. Fix D1-D3 from manual verification 1: a pick from the Labs popover ends with focus on
  the new page's h1 (Escape still returns focus to the Labs button); the light `--quant-warning`
  darkened, same hue, to at least 4.5:1 on both `--quant-surface` and `--quant-bg`; the canvas
  keeps the right-most x tick label inside the plot as the SVG prerender shows it. Each re-checked
  in Chromium and Firefox. No new unit tests (JS, CSS and focus: manual check 1). - Depends on: 10

## Open questions

Answered:

1. **Split of Q-006**: the O-02 directions go to Q-008 after this spec; Q-008 runs in parallel
   with Q-007. Proposed by tech-lead, accepted by product-owner - DEC-26 as refined.
2. **Page architecture**: Bff page with a literal route and a static h1, one prerendered
   WebAssembly island split into child components, a Canvas 2D stage from Quant's own module
   with a JS-owned frame loop and synchronous `[JSExport]`s, an inline-SVG prerender kept until
   the module starts, main thread only, plain-C# session, playback, policies and chart model
   tested without a browser, no bUnit, no JS runner. Decided by tech-lead (spike; 08).
3. **Formulas**: MathML Core strings in `Text.Formulas`, no runtime typesetting script
   (product-owner: MathML in server HTML; tech-lead: strings, not Razor markup, for the .NET 10
   namespace bug).
4. **Formatting and text**: one fixed "en" profile, never the current culture; text in `Text/`
   static classes, no .resx. Product-owner (profile), tech-lead (placement).
5. **Tokens and motion**: CSS custom properties read by the module on attribute change;
   `quant-motion` in `localStorage`, applied by the boot script, wired by `motion.js`. Decided
   by tech-lead; placement and labels by product-owner.
6. **Steps, ladders, range labels, messages**: as tabled. Default proposed by product-owner on
   tech-lead's proposal.
7. **Notices, Share, Copy, no-script and start-failure texts**: wording, placement and feedback
   as above. Default proposed by product-owner.
8. **Copy**: LAB01 copy as below, with the corrected bin-range caveat. Default proposed by
   product-owner.
9. **Readouts roll** in this slice (UX-12), 200 ms, not during drag, playback or reduced motion.
   Decided by product-owner.
10. **Reduced-motion playback**: progress keeps the speed; redraw at most every 500 ms. Default
    proposed by product-owner - DEC-30.
11. **Shortcut exclusions per key**: as tabled; after Play, → steps. Decided by product-owner on
    tech-lead's table - DEC-31.
12. **`t` above the size**: clamped silently to `Completed`. Decided by product-owner.
13. **Spec review, 2026-10-15** (main agent and tech-lead), all applied: the link's version
    for the version notice (fixed in Q-005); slider keys routed through the module and
    `SliderKey`, native range inputs, a native `<select>` for speed; the SVG kept until the
    module starts, controls disabled until interactive, a static h1; namespace `.Labs`; a grow
    transition for size changes; `replaceState` keeping `history.state`, never
    `NavigationManager`; a true debounce for URL writes; same-page navigation and disposal;
    the performance plan covering playback, scrub, drag release and seed changes with honest
    budgets; `MainLayout` width; popover menus; motion resolution and `enhancedload`; the
    per-key shortcut policy in C#; the bridge mechanics; the missing tests; timestamps instead
    of clocks; child components. Decided by tech-lead.
14. **Space on a radio** (found in task 2): excluded too - a radio uses Space to select, so
    DEC-27's rule ("a control that uses the key") covers it. Main-agent application of DEC-27.
15. **Reuse by Q-007's previews** (found while specifying Q-007): the `ILabStage` registry,
    `start` flags, one shared loop/observer/listener, and `Lab01StageSvg` as its own component.
    Decided by tech-lead.
16. **Found while reviewing Q-007** (tech-lead): `Frame` carries a `StageEnvironment` (reduced
    motion, hover capability, half visible) - the page needs reduced motion in C# too; `false`
    idles one stage, not the shared loop; the SVG stays until the first draw; the per-frame step
    is `Lab01StageFrame`. Decided by tech-lead.
17. **Main-agent design, for `/spec-review` to challenge**: Share placed by CSS grid from the
    island beside the static h1; the Theory block and Try this inside the island, What you see
    and Caveats static; the loading status shown by a delayed CSS animation; the bottom-sheet
    handle a button cycling three positions, no swipe in this slice; transition timings 200 ms
    (morph, grow) and 250 ms (cross-fade) within UX-12/13's ranges; readouts and the playback
    bar text at most 10 updates per second during playback.

Open: none.

