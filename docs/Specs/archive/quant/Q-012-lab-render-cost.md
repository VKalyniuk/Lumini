# Q-012 - Lab render cost

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web, its stage module `lab-stage.js`; `test/Quant/perf/measure.mjs`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2 (decided by tech-lead): it changes the stage module's drawing of LAB02's paths and when it
writes the URL, the readouts' render contract shared by both lab islands, and the performance
acceptance of both labs, with named residuals against a release criterion (01, 1.5 item 4). It
stays inside Quant.Web and its module, publishes no path and changes no link, engine value or
layout table (version 3 stays). This supersedes the "Tier 1" wording of Q-009 open question 27
and of `05-BFF-Topology.md` (*Current state*).

This is the follow-up "LAB01 render cost" that Q-009 (open question 27, items (a)-(e)) and Q-011
(*Results (task 20)*) named, renamed because it covers both lab pages. It runs in parallel with
Q-013 (LAB03 engine, LabEngine only, no shared file); Q-014's code (the LAB03 page) starts only
after this spec merges, so LAB03 is built on the lighter frame (DEC-58). Decisions of this spec
are DEC-65..DEC-69 (the range tech-lead set, DEC-58).

## Problem

Measured on `main` at 1a1318d (Release publish, system Chrome 152 headless, x6 CDP throttling, the
committed `test/Quant/perf/measure.mjs`; p95 unless noted), with a temporary instrumented build
for attribution (the profile is recorded under *Open questions*, question 1):

| Case | Today | Budget |
|---|---|---|
| `drag-mu-5k` / `drag-p-5k` | 83.5 / 90.5 ms | 33 ms frame (ENG-61) |
| `l2-drag-mu-10k` / `l2-drag-p-10k` | 83.1 / 94.9 ms | 33 ms |
| `playback-64x-100k` | 54.6 ms | 33 ms |
| `l2-playback-64x-lin-100k` | 70.4 ms | 33 ms |
| `seed-5k` / `dist-5k` / `preset-5k` / `reset-5k`, longest task | 145.5 / 230.2 / 184 / 241.6 ms | one x6 frame |
| `l2-seed-normal-10k` / `l2-dist-10k`, longest task | 125.9 / 158.3 ms | one x6 frame |
| `l2-step-1m` | 121.6 ms | 100 ms (ENG-62) |
| `l2-reopen-10k`, navigation to final draw / longest task | 1 638.6 / 1 450.3 ms | - |

The causes, in `src/Quant/Kmg.Lumini.Quant.Web/`:

- **The hidden SVG is rebuilt on every island render.** `Lab02StageSvg.OnParametersSet`
  (`Labs/Lab02/Lab02StageSvg.razor`) formats every point of every path into SVG strings - 346 ms
  per call at x6 - on every render of `Lab02Stage`, although the SVG is hidden once the canvas is
  live. `Lab01StageSvg.OnParametersSet` (`Labs/Lab01/Lab01StageSvg.razor`) has the same pattern.
  An island renders three times on open (first render, after the module import,
  `Lab02Lab.razor` around line 297, and after the stage starts, around line 322) and again on a
  speed change, Share, Copy or Dismiss: that is most of Reopen's 1.6 s, and a speed change costs
  330-450 ms.
- **The readouts render on every frame at x6, up to three times a frame.** `ReadoutCadence.Decide`
  refreshes at most every `Playback.ReadoutIntervalMs` (100 ms) of frame timestamps; at x6 one
  frame takes more than 100 ms, so every frame refreshes (141 of 141 drag inputs). One frame can
  then call `Lab01Readouts.Update`, `Tick` (a roll frame) and `Announce` (the live region), each a
  `StateHasChanged` of the whole readouts (`Lab01Lab.razor` around lines 346, 367 and 372; the
  same in `Lab02Lab.razor` with `UpdatePending`). A readouts render costs 14 ms mean, 42 ms p95,
  during a drag and 24-36 ms on a discrete change; `LabPlaybackBar.Refresh` adds 4-12 ms on every
  refresh, whether its text changed or not. With the readouts and the bar off, the profile
  measured LAB01 playback 52 -> 14 ms, `l2-drag-p` 103 -> 74 ms, `seed-5k` 149 -> 99 ms and
  `dist-5k` 288 -> 190 ms.
- **The URL is written inside the frame.** `LabStageInterop.ReplaceUrl` (`history.replaceState`)
  runs in the frame callback when `UrlSyncPolicy.ShouldWrite` says so: 16-45 ms, up to 120 ms, of
  a discrete change's complete frame.
- **A forced layout per paint.** `measure` in `wwwroot/js/lab-stage.js` reads
  `canvas.getBoundingClientRect().width` on every draw (2.4-2.7 ms plus a style recalc), although
  the stage's `ResizeObserver` already observes the canvas (it stores no width; while live it
  only compares the reported width with `stage.cssWidth` and marks the stage dirty).
- **LAB02's paths are painted one stroke each.** `strokePath` in `lab-stage.js` strokes every
  sequence separately; at M = 50 the paint is 38 ms of a 64x playback frame.

What is not a cause: `Pack` and the interop copy (0.3-1.4 ms; the buffers are reused and passed as
memory views), and the slider's own render (only the dragged slider renders, as Q-009 rule 22
requires). The remaining drag cost after the levers below is about 50 ms p50 at x6 - Blazor's
event dispatch, interpreted .NET and style/layout - a fixed per-input cost no change inside Quant.Web
removes short of handling the slider outside Blazor or AOT.

## Outcome

- An island render after the stage is live costs nothing for the SVG: `Lab01StageSvg` and
  `Lab02StageSvg` rebuild their strings only when their `Model` reference changes. Reopen at x6 is
  at most 1 100 ms to the final draw (longest task at most 950 ms), and a speed change's longest
  task at most 100 ms.
- The readouts render at most once per frame: an update, a roll tick and an announcement in the
  same frame are one render; an announcement renders only the live region; the playback bar
  renders only when what it shows changed. The cadence rules (DEC-44, DEC-45, DEC-46, A11Y-06,
  UX-12) are unchanged; DEC-65 states the refresh floor.
- The URL is written on a task after the frame (DEC-66), never on another page.
- The stage module paints with the width the `ResizeObserver` reported, with no forced layout per
  paint, and draws LAB02's non-highlighted paths as one stroke per alpha, on both charts and in
  the SVG, so overlaps no longer darken (DEC-69).
- Measured at x6 (3 repeats, median of p95): Reopen and a speed change within their gates; every
  discrete change's longest task at most 0.7 of today's; the drags at most 0.85 of today's; LAB02
  64x playback at most 0.8 of today's; LAB01 64x playback aimed at 33 ms. What still misses
  ENG-61/62 is a named residual until O-08 (DEC-68).
- Q-009 open question 27's items (a), (b), (c) and (d) and Q-011's follow-up are closed: done here,
  or named as residuals with their measured causes.

## Out of scope

Decided by tech-lead, from the profile's ranked levers:

- **Slider input outside Blazor** (a `[JSExport]` drag path; profile lever 6, up to 9-10 ms per
  input): it rewrites Q-009 rules 22 and 23 for less than the remaining gap; it goes with the
  parked AOT question to one later Tier 2 spec after O-08.
- **AOT and a compute worker**: stay out (Q-009 open question 27; `05-BFF-Topology.md`, deferred
  worker); O-08 stays open, x6 the proxy.
- **A cap on a discrete change's complete refill at small n** (lever 7): `FillPolicy` and
  `HoldItemsPerFrame` = 6 000 are unchanged; if the discrete gate misses with the fill as the
  largest part left, it is the follow-up.
- **Warm-up of cold code paths** (lever 8): unmeasured; a follow-up only if the cold first click is
  still what the p95 reports after this spec.
- **`LabSlider.ShouldRender` or plain slider parameters** (lever 9): 10-15 ms at most, within the
  noise; the panel re-rendering its sliders stays the named residual Q-009 rule 22 allows.
- **Decimation of LAB02's paths**: already done (`Lab02ChartModel`, at most two points per viewBox
  column, `GridMaxPoints` = 1 600); nothing is added.
- LAB03 (Q-013, Q-014), and the ENG-61 residual above LAB02's N\* (DEC-53), which this spec only
  re-measures where its cases do.

## Contracts

No `*.Sdk`, endpoint, engine type, link key or layout-table change. The contract is Quant.Web's
component behaviour, the stage module's two changed functions and the measurement script.

### Stage SVG built once per model (`Lab01StageSvg`, `Lab02StageSvg`)

`OnParametersSet` recomputes the strings only when `!ReferenceEquals(Model, _builtFor)`, then sets
`_builtFor = Model` (decided by tech-lead). `Lab01StageSvg` returns early for `Compact`; keying on
`Model` alone is correct because `Compact` never changes for an instance, an invariant the code
states in a comment. No flag: after the stage is live the islands never
reassign the model they pass to the stage, so every later island render reuses the strings; a
stage start failure keeps the same model, so the SVG stays and shows; the card previews
(`Lab01Preview`, `Lab02Preview`) pass a model they never reassign and only gain. The first
interactive render still builds the SVG (leaving it out would show an empty stage box until the
canvas's first draw).

### Readouts: one render per frame (`Lab01Readouts`, `Lab02Readouts`, both islands)

- `Update`, `UpdatePending` (LAB02), `Tick` and `Announce` only set state and a dirty flag; none
  calls `StateHasChanged`. Their signatures and return values are unchanged.
- A new `public void Flush()` requests one render (`_ = InvokeAsync(StateHasChanged)`) if dirty.
  The dirty flag is cleared by any render of the readouts (in `OnAfterRender`), so a render from
  another cause - a parameter render, the "All readouts" toggle - also settles it. Each island
  calls `_readouts?.Flush()` once, at the end of its frame callback (`Frame`), after the cadence,
  roll and announcement steps; when the frame throws, in the `catch` after `Fail` and
  `_playbackBar?.Refresh()` and before the rethrow, so a render error can never replace the frame's
  exception. No call site of these methods exists outside `Frame`; the island's own render path
  hands state over as parameters (`OnParametersSet`), which renders by itself.
- The live region becomes its own lab-generic component `Labs/LabLiveRegion.razor`: the same
  `<p class="sr-only" aria-live="polite" aria-atomic="true">` in the same place in the readouts'
  markup, with `public void Announce(string text)` rendering only itself. `LabNNReadouts.Announce`
  forwards to it, so an announcement never rebuilds the readouts (decided by tech-lead).
- **Per-number components** (default proposed by tech-lead; planned, since the drag and playback
  frames already render the readouts once and still miss - tech-lead's review): each shown number
  of a readout pair - empirical value, theory value, difference, range count and share - is a small
  lab-generic child `Labs/LabReadoutValue.razor` taking the plain shown text, the spoken text (or
  null) and the provisional flag, and rendering only when one of them changed (it records the last
  rendered triple in its markup and compares in `ShouldRender`). The readouts' own render then
  re-renders the labels and layout once and only the numbers whose text moved. The roll still
  renders every rolling number per roll frame (DEC-67).
- At x1 nothing changes: at most 10 refreshes a second during a drag and playback, at most one
  announcement a second (A11Y-06; `ReadoutAnnouncer` unchanged), the roll 120-250 ms (UX-12), now
  one render per roll frame instead of up to three. `ReadoutCadence`, `Playback.ReadoutIntervalMs`
  and `ReadoutAnnouncer` are unchanged, and their tests stay green unchanged.

### Playback bar renders on change (`LabPlaybackBar`)

`public readonly record struct PlaybackBarView(PlaybackState State, int Progress, int Max, double
Speed, Seed Seed)` in `Labs/`, with `static PlaybackBarView Of(Playback playback, Seed seed)` (or
the bar's equivalent inputs). `Refresh()` computes the view and calls `StateHasChanged` only when it
differs from the view of the bar's last render. Every render records it, by a line at the top of
the bar's markup (`@{ _shownView = PlaybackBarView.Of(Playback, CurrentSeed()); }`), so the first
render and every event or parameter render count. The five fields are everything the bar shows
from `Refresh` (play/pause state, progress and max for the scrubber and its text, the selected
speed, the seed); `Loading`, `Live`, the seed feedback, fallback, draft and message arrive through
parameter or event renders, which are unchanged, so no `ShouldRender` override blocks them
(decided by tech-lead). During playback the progress changes on every refresh, so the bar still
renders there; the gain is in drags and holds.

**Speed change without an island render.** `LabPlaybackBar.OnSpeed` becomes a plain
`Action<double>?` like the bar's other actions (Q-009 rule 22's shape), so a speed change renders
the bar alone and not the whole island (readouts, panel sliders, Theory, Try this). Both islands
pass a method that sets the speed and refreshes the bar (decided by tech-lead's review: an island
render costs 40-60 ms even with the SVG reused).

### Stage module (`wwwroot/js/lab-stage.js`)

- **Width.** The `ResizeObserver` always stores `contentRect.width` in `stage.observedWidth`, not
  only while live; `measure` uses it when it is above 0 and falls back to
  `getBoundingClientRect().width` only before the first observation (the canvas is
  `display: none` until live, so the first live paint, which runs synchronously in `draw`, takes
  the fallback). The dirty-and-schedule rule while live is unchanged; a resize may paint one frame
  at the old width before the observer marks the stage dirty, which is accepted. `contentRect.width`
  equals the bounding width only because the canvas has no padding or border, which stays so. The
  card previews share `measure` and behave the same (decided by tech-lead).
- **URL.** `replaceUrl(query)` stores the newest query with the address it was scheduled on
  (`location.pathname + location.search`) and schedules one `setTimeout(..., 0)` if none is
  pending; a later call replaces the stored query and keeps the first stored address. The timeout
  calls `history.replaceState(history.state, "", pathname + ...)` only if
  `location.pathname + location.search` still equals the stored address, so a navigation to the
  same page with another query (a re-open, back/forward) in between is never overwritten. A new
  `cancelUrl()` drops a pending write; the island's re-open path (`OnParametersSet` with a new
  query) calls it through `LabStageInterop`, and `stop(stageId)` calls it when it removes the last
  stage. `UrlSyncPolicy` and its .NET call site are unchanged; Share and Copy build
  their link from the session, never from `location`, so they always give the current state
  (DEC-66; default proposed by tech-lead, no Lumini precedent; `requestIdleCallback` is not used,
  since a drag or playback at x6 can starve it).
- **LAB02 paths** (DEC-69, product-owner). On both charts (running means and error), the
  non-highlighted paths are drawn as **one stroke per alpha**: every path at the same effective
  alpha (`alpha * OthersAlpha`; during a grow, the fading-in and fading-out sets each at their own
  alpha) is traced into one `beginPath` and stroked once with the empirical role at 1px. Sequence 1
  (the highlight, 2px, glow in dark), the band, E[X], the reference line and the legend are
  unchanged and drawn in the same order. This holds in every state - playing, paused, completed,
  scrubbed - so pausing never changes the look. Overlaps of non-highlighted paths no longer darken.
- **LAB02 SVG** (`Lab02StageSvg`), to match: the non-highlighted polylines of each chart are
  wrapped in one `<g data-others class="opacity-45">` (the opacity of today's
  `stroke-empirical/45`; Tailwind v4 builds `opacity-45` from the bare value) and drawn with
  `stroke-empirical` at full alpha inside it, so the group composites as one layer and overlaps do
  not darken, in both themes. The group is rendered only when the chart has a non-highlighted path
  (`_paths.Length > 1` on running means; another sequence's segments on the error chart). Its
  attribute does not start with `data-path`, because the host tests and `measure.mjs` match
  `data-path` / `data-error-path` without an anchor; each path stays a `<polyline data-path>`
  (`data-error-path`), so those counts are unchanged. The same plot renders the LAB02 card
  preview, which gets the group too. The legend swatch (`border-empirical/45`) is unchanged.

### Measurement script (`test/Quant/perf/measure.mjs`)

A new case `l2-speed-10k`: the longest main-thread task of a playback speed change on LAB02 at
the default size (three changes, each to another speed, from a completed run), the reading of a
discrete click. The README's case table gains it.

## Domain

No aggregate, persistence, migration or engine change. The behaviour rules:

1. The stage SVG's strings are a pure function of its `Model`; built once per model reference.
2. A frame renders the readouts at most once; an announcement renders only the live region.
3. The playback bar renders from `Refresh()` only when its `PlaybackBarView` changed; a speed
   change renders the bar, not the island.
7. A readout number renders only when its shown text, spoken text or provisional flag changed.
4. The URL is written on a later task, only while the address is the one it was scheduled on, the
   newest query winning; a re-open or the last stage's stop cancels a pending write.
5. A paint reads no layout once the stage has been observed.
6. LAB02's non-highlighted paths of one alpha are one stroke on the canvas and one composited
   group in the SVG.

## Acceptance

**Unit tests** (`Kmg.Lumini.Quant.Web.UnitTests`):

```
PlaybackBarViewTests                                    (Labs/)
- Of_SameShownValues_AreEqual
- Of_StateProgressMaxSpeedOrSeedChanged_Differs
```

`ReadoutCadenceTests`, `ReadoutAnnouncerTests`, `UrlSyncPolicyTests`, `Lab02StageFrameTests` and
the rest stay green unchanged: the cadence, announcement and URL-debounce rules did not change.

**Host tests** (`Kmg.Lumini.Quant.Bff.IntegrationTests`):

```
QuantBffHostTests (Lab02)
- Get_Lab02_OtherPathsShareOneCompositedGroupPerChart

QuantBffHostTests (HomeLabs)
- Get_Labs_Lab02CardOtherPathsShareOneCompositedGroup
```

They assert that the prerendered running-means and error charts (and the card's plot) each hold
their non-highlighted `data-path` / `data-error-path` polylines inside one `data-others` group and
the highlight outside it, and that no group is rendered where there is no other path (M = 1, and
the DEC-54 state, whose `ShouldNotContain("data-path")` assertion keeps passing). The existing
path-count tests keep passing unchanged.

The rest is Razor and module behaviour with no unit seam (rules 1, 2, 4-6, as in Q-009 and Q-011);
it is verified by the gates below and by hand.

**Gate** (manual, recorded in this spec under *Results* by the gate task; tech-lead's method):
`node measure.mjs` at x6 only, 3 repeats per case, the median of the p95 (or of the longest task),
uninstrumented Release build as `test/Quant/perf/README.md` describes; baselines are the *Problem*
table.

| Case | Gate |
|---|---|
| `playback-64x-100k` | aimed at 33 ms; must improve on the baseline (54.6 ms) by at least 0.7 x, the rest to 33 ms named (the bar's progress render, the readouts' every-second-frame render) |
| `drag-mu-5k`, `drag-p-5k`, `l2-drag-mu-10k`, `l2-drag-p-10k` | at most 0.85 x the baseline; the remainder to 33 ms is the named residual (DEC-68) |
| `seed-5k`, `dist-5k`, `preset-5k`, `reset-5k`, `l2-seed-normal-10k`, `l2-dist-10k`, longest task | at most 0.7 x the baseline; what stays above one x6 frame is named (the click's own task, the cold first click) |
| `l2-reopen-10k` | navigation to final draw at most 1 100 ms; longest task at most 950 ms |
| `l2-speed-10k` (new) | longest task at most 100 ms (ENG-62) |
| `l2-playback-64x-lin-100k` | at most 0.8 x the baseline (56 ms); if it misses, the merged stroke is chunked (8-16 paths per stroke) and re-measured before the rest is named (paint) |
| `l2-step-1m` | no worse than 121.6 ms; reported against ENG-62's 100 ms |

Also checked by hand in Chromium and Firefox at x1, each a named check for a rule with no unit seam:
- a speed change while live: the hidden SVG unchanged and no task over 100 ms (rule 1, with
  `l2-speed-10k`);
- a screen reader hears each change announced once (rule 2);
- a re-open through an in-page link right after a change leaves the new query in the address bar;
  Share and Copy give the current state; the address after a navigation away (rule 4);
- DevTools Performance: no Layout inside a paint task while live, a resize repaints (rule 5);
- LAB02's paths in both themes: overlaps no longer darken; sequence 1, band, E[X] unchanged
  (rule 6);
- readout numbers and the roll look as before (rule 7, DEC-67).

If a gate misses, the gate task stops and reports; the main agent decides with tech-lead whether a
further lever is added by a spec commit or the miss is named.

## Results (task 8, 2026-10-18)

Commit d572921 (tasks 1-7), uninstrumented Release, standalone Quant.Bff, system Chrome 152
headless, GPU on, x6, 3 repeats, median. **Idle rAF was 18 ms in every run; the *Problem* baselines
were taken at 32 ms**, so the old main 1a1318d was measured in the same session as a reference
(1 repeat; the three cases of open question 15 interleaved, 3 repeats). The verdict is the written
gate against the *Problem* table; the same-session column is the evidence for the decisions below.

| Case | Baseline | Gate | Result | 1a1318d same session | Verdict |
|---|---|---|---|---|---|
| `playback-64x-100k` | 54.6 | <= 38.2 | 51.7 (46.0 after task 4's revert, A/B) | 46.3 (49.9 A/B) | miss |
| `drag-mu-5k` | 83.5 | <= 71.0 | 75.6 | 78.6 | miss (DEC-68) |
| `drag-p-5k` | 90.5 | <= 76.9 | 81.6 | 84.5 | miss (DEC-68) |
| `l2-drag-mu-10k` | 83.1 | <= 70.6 | 70.3 | 69.6 | pass |
| `l2-drag-p-10k` | 94.9 | <= 80.7 | 82.1 | 82.2 | miss (DEC-68) |
| `seed-5k`, longest task | 145.5 | <= 101.9 | 122.3 | 155.2 | miss |
| `dist-5k` | 230.2 | <= 161.1 | 202.9 | 220.0 | miss |
| `preset-5k` | 184 | <= 128.8 | 172.9 | 175.1 | miss |
| `reset-5k` | 241.6 | <= 169.1 | 210.5 | 222.7 | miss |
| `l2-seed-normal-10k`, longest task | 125.9 | <= 88.1 | 105.7 | 132.8 | miss |
| `l2-dist-10k`, longest task | 158.3 | <= 110.8 | 158.3 | 163.9 | miss |
| `l2-reopen-10k`, to final draw / longest | 1 638.6 / 1 450.3 | <= 1 100 / 950 | 956.4 / 800.4 | 1 462.7 / 1 314.2 | pass |
| `l2-speed-10k`, longest task | 330-450 (profile) | <= 100 | 31.6 (the change's own task 77.2) | 369.2 | pass |
| `l2-playback-64x-lin-100k` | 70.4 | <= 56.3 | 102.9 (85.1 after task 4's revert, A/B) | 87.2 (85.9 A/B) | miss |
| `l2-step-1m` | 121.6 | no worse | 104.1 | 124.7 | pass; 4 ms over ENG-62 |

- **DEC-65's floor** - the gap between readout refreshes during `l2-drag-p-10k` at x6: p95 275-281
  ms, max 299-378 ms; floor met.
- **Manual checks** (headless Chrome): speed change leaves the SVG unchanged and hidden, no task over
  50 ms at x1 - pass; a re-open by an in-page link right after a change keeps the new query - pass;
  Share and Copy give the current state - pass; the address after navigating away - pass for every
  user-reachable sequence (a synthetic same-task click of New seed and a link writes the lab's query
  onto `/labs`, as 1a1318d does - pre-existing, not this spec's); no Layout inside a paint task over
  147 frames and a resize repaints - pass; readouts and the roll as before (13 steps over about
  200 ms in both builds) - pass. Not done: a screen reader (none headless) and Firefox (the local
  Playwright Firefox build does not match playwright-core; a download would be needed).
- **Named residuals** (open question 17), with their causes:
  - **Drags** (`drag-mu-5k`, `drag-p-5k`, `l2-drag-p-10k`, 75.6-82.1 ms; `l2-drag-mu-10k` passed at
    70.3): unchanged against the same-session base - the fixed per-input cost of Blazor dispatch,
    the slider render, interpreted .NET and style/layout, about 50-64 ms p50 (DEC-68).
  - **Discrete changes** (seed, distribution, preset, Reset on both labs, 105.7-210.5 ms; 1-21 %
    better than the same-session base): the longest task is the first frame after the click -
    .NET 40-80 ms (the whole 5 000-item fill in one frame, the readouts, the panel), the cold first
    click the worst of six, and on a distribution change 75-100 ms of style/layout as the panel
    swaps its sliders. They miss release criterion 4 as the drags do (O-08's note).
  - **64x playback** (LAB01 46.0, LAB02 85.1 ms after task 4's revert): no change against the base
    within noise; LAB02's heavy frames are .NET 14-58 ms, stage JS 19-50 ms and GC, not the stroke;
    at n = 2 000 the case has few drawing frames, so its p95 is the completion frame.
  - **Step at 1 M** 104.1 ms against ENG-62's 100.

## Architecture docs at merge

- `05-BFF-Topology.md`: *Progressive fill and provisional frames* - the readouts render once per
  frame (`Flush`), the live region is its own component, the playback bar renders on a changed
  view; the bridge - `replaceUrl` writes on a later task with the pathname check; the stage module
  - the width from the `ResizeObserver`, LAB02's other paths one stroke per alpha (DEC-69);
  *Current state* - the two "not yet implemented" performance items rewritten to what this spec
  measured: closed items removed, the residuals named with their numbers (DEC-68), the "Tier 1"
  wording gone.
- `08-Testing-Strategy.md`: the Quant performance gate method (x6, 3 repeats, median of p95) and
  `l2-speed-10k`.
- `docs/Quant/spec/07-decisions.md`: DEC-65..DEC-69 (spec commit), and O-08's row notes the
  default-size drag residual (DEC-68).

## Plan

Quant.Web and its module only, inside out by file: the module's width and URL, the SVG memo and the
script case first (independent); then the readouts' render contract and LAB02's paths; then the
per-number readouts and the playback bar; then the gate. No `*.Sdk`, endpoint, engine, migration,
layout-table version or deployment order.

- **Shared files.** `lab-stage.js`: tasks 1 and 6. `Lab01Lab.razor` / `Lab02Lab.razor`: tasks 1
  (re-open cancels the URL write), 3 (`Flush`) and 5 (`OnSpeed`). `Lab01Readouts.razor` /
  `Lab02Readouts.razor`: tasks 3 and 4. `Lab02StageSvg.razor`: tasks 2 and 6.
- **Waves**: {1, 2, 7} -> {3, 6} -> {4, 5} -> {8}.
- **Gate**: task 8 measures with an uninstrumented Release build, x6 only, 3 repeats, and records
  the results and the named residuals in this spec (a spec commit after task 8's code, if any).

## Tasks

- [x] 1. Stage module width and URL: the `ResizeObserver` stores `observedWidth`, `measure` uses it;
  `replaceUrl` defers to a task with the full-address check; `cancelUrl()` in the module and
  `LabStageInterop`, called by both islands' re-open path and by `stop` for the last stage. No unit
  tests (module; manual checks of rules 4 and 5). - Depends on: none
- [x] 2. `Lab01StageSvg` and `Lab02StageSvg` build their strings once per `Model` reference
  (`Compact` invariant stated). No unit tests (Razor; gates `l2-reopen-10k`, `l2-speed-10k`).
  - Depends on: none
- [x] 3. Readouts render once per frame: `Update`/`UpdatePending`/`Tick`/`Announce` set state only,
  `Flush()` renders once, any render clears the dirty flag; `Labs/LabLiveRegion.razor`; both islands
  call `Flush()` at the end of `Frame` and in its `catch` after `Fail` and the bar's refresh. No
  unit tests (Razor; `ReadoutCadenceTests` and `ReadoutAnnouncerTests` stay green unchanged).
  - Depends on: 1
- [x] 4. ~~`Labs/LabReadoutValue.razor`: every shown readout number (empirical, theory, difference,
  range count, share) of both labs' readouts as a child that renders only when its text, spoken
  text or provisional flag changed.~~ Landed, then reverted in task 8: no measured gain (open
  question 15). No unit tests (Razor). - Depends on: 3
- [x] 5. `PlaybackBarView` and the bar's `Refresh` on a changed view (recorded at the top of its
  markup); `OnSpeed` as a plain `Action<double>?`, both islands passing a method that sets the speed
  and refreshes the bar. Tests: `Of_SameShownValues_AreEqual`,
  `Of_StateProgressMaxSpeedOrSeedChanged_Differs`. - Depends on: 3
- [x] 6. ~~LAB02 paths one stroke per alpha on both charts (`lab-stage.js`), the SVG's `data-others`
  composited group (running means and error charts, the card included), rendered only with another
  path. Tests: `Get_Lab02_OtherPathsShareOneCompositedGroupPerChart`,
  `Get_Labs_Lab02CardOtherPathsShareOneCompositedGroup`.~~ Landed, then reverted in task 8 with
  its two tests: DEC-69 withdrawn (open question 16). - Depends on: 1, 2
- [x] 7. `measure.mjs`: the `l2-speed-10k` case and its README row. No unit tests (manual tool).
  - Depends on: none
- [x] 8. Gate: the *Acceptance* gate table measured (x6, 3 repeats, median), the merged stroke
  chunked if the LAB02 playback gate misses, the manual checks, and the results with the named
  residuals (DEC-68) recorded for the spec's *Results*. - Depends on: 1, 2, 3, 4, 5, 6, 7

## Open questions

Answered:

1. **What costs what** - the profile (2026-10-17, main 1a1318d, x6; temporary instrumentation,
   reverted): the hidden SVG rebuilt per island render (346 ms per call, most of Reopen); the
   readouts refreshed every frame at x6 and up to three times a frame; the bar on every refresh;
   `replaceState` in the frame; a forced layout per paint; 50 separate strokes on LAB02. Pack,
   interop and the slider's own render are not causes. Measured by a research subagent for this
   spec; its numbers are the *Problem* table.
2. **Scope** - levers 1-5 in (5's batching on product-owner's yes); 6-9 out, with where each goes;
   AOT and a worker out, O-08 open. Decided by tech-lead. Lever 6 changes Q-009's rules for less
   than the remaining gap.
3. **Readouts rule** - the cadence is unchanged; each refresh is cheaper: one render per frame, the
   live region its own component, per-number components only if the playback gate misses. Decided
   by tech-lead: p95 counts any frame that carries a refresh, so only cheaper renders move it, and
   refreshing outside drawing frames would starve them during a drag. Product-owner accepted it
   (DEC-65).
4. **Refresh floor** - during a drag or playback the readouts and bar text refresh at most every
   100 ms and at most once per frame; while values change the gap between refreshes stays at or
   below 300 ms p95 at x6; release, Pause, completion, Step and the scrubber render final values
   at once; the "≈" marks change with their values (DEC-45); a discrete change switches readouts
   and Theory in the frame that draws its result (DEC-46). Decided by product-owner - DEC-65
   (refines DEC-44).
5. **URL after the frame** - `replaceState` only, no history entry, within 1 s of the last change;
   Share and Copy always give the current state. Decided by product-owner - DEC-66; mechanism
   (`setTimeout` with the pathname check, cancelled with the last stage) default proposed by
   tech-lead.
6. **Rolling numbers** - kept on every device, no device detection; a roll frame that runs late may
   skip intermediate values but lands on the final value at the end of its 120-250 ms; no roll under
   reduced motion (DEC-30). Decided by product-owner - DEC-67 (refines UX-12).
7. **Default-size drag residual** - recorded as a named residual with each drag case's measured p95
   until O-08; it does not meet release criterion 4 (1.5), so before release 1.0 either a real
   ENG-60 phone closes it or the owner accepts it; the JavaScript input lever is not required now.
   Default proposed by product-owner - DEC-68; O-08's row notes it.
8. **LAB02 paths as one stroke per alpha** - in every state, the SVG matching, DEC-51's role, width
   and alpha kept (alpha may be tuned up within "reduced" if a single path is hard to see against
   the band); sequence 1, band, E[X] and legend unchanged. Default proposed by product-owner -
   DEC-69 (refines DEC-51). The SVG's composited group (`opacity` on a `<g>`, not per polyline) is
   the main agent's form of "one layer per alpha" that keeps the polylines the tests count.
9. **One more frame for a discrete change** (lever 7) - not asked of the product: lever 7 is out
   (question 2), so no decision is recorded.
10. **SVG built once** - by a reference check on `Model`, no flag; the first interactive render
    still builds it. Decided by tech-lead. Leaving it out would show an empty stage box until the
    first canvas draw, a product question not worth the remaining saving.
11. **Playback bar** - a value key compared in `Refresh()`, not a `ShouldRender` override. Decided by
    tech-lead: an override would block the bar's own renders.
12. **Width and layout version** - the observer's width, a fallback only before the first
    observation; layout table version 3 stays. Decided by tech-lead.
13. **Gates** - as in *Acceptance*, x6, 3 repeats, median of p95. Decided by tech-lead, with the
    team's practice of keeping a perf task under about an hour (x6 only, no full 5M matrix).

14. **Spec review, 2026-10-17 (main agent and tech-lead), all applied.** Tech-lead: the SVG group's
    attribute must not start with `data-path` (an unanchored match in a host test and
    `measure.mjs`) and renders only with another path; the deferred URL write checks the full
    address and is cancelled on a re-open (`cancelUrl`), since the pathname alone lets a stale query
    overwrite a same-page navigation; the drag gate becomes 0.85 x the baseline and the per-number
    readouts are planned, not conditional, because a drag frame already renders the readouts once;
    the LAB01 playback gate states its expected residual; `Flush` has no call site outside `Frame`,
    renders through `InvokeAsync`, follows `Fail` in the `catch`, and any render clears the dirty
    flag; the bar records its view at the top of its markup; `OnSpeed` becomes a plain delegate so
    a speed change renders the bar alone; the observer's description of today's code corrected;
    the merged stroke is chunked if the paint gate misses; `Compact`'s invariant stated; named
    manual checks for every rule without a unit seam.

15. **Per-number readout components reverted** (task 8, tech-lead's decision D1): the gate's 1-repeat
    base could not carry a regression verdict, so an interleaved A/B/C (old main, the branch, the
    branch without task 4; x6, 3 repeats) on LAB01 and LAB02 64x playback and `drag-p-5k` found no
    change against the base within noise (+2.0 to +4.3 ms) and the branch without task 4 better on
    all three (46.0 vs 54.2, 85.1 vs 87.9, 81.3 vs 85.4). Code with no measured gain does not stay;
    Domain rule 7 and the per-number bullet no longer apply. Decided by tech-lead.
16. **DEC-69 withdrawn** (task 8): merging the strokes bought no measured paint gain (one stroke, 12,
    4 or 1 path per stroke measured the same), and at device pixel ratio 1 Chrome draws 1px strokes
    as hairlines that still darken per segment, so the SVG prerender would hand off to a canvas that
    looks different (against DEC-42); fixing it costs 15-19 ms a frame. Product-owner withdrew
    DEC-69 and the change was reverted whole, canvas, SVG and its two host tests; Domain rule 6 and
    the LAB02 paths and SVG bullets no longer apply. Decided by product-owner, technical analysis
    by tech-lead.
17. **The misses are named, not re-gated** (tech-lead, D3 and D4): the gates stay as written; the
    drags, discrete changes, playback and Step are the residuals in *Results* with their causes; no
    lever is added here. The discrete-change first frame - lever 7 (a cap on the complete refill at
    small n, which carries the product question of open question 9), lever 8 (warm-up) and the
    panel's slider swap - goes to one follow-up Quant spec, "discrete change first frame". A gate
    against an earlier baseline also measures the baseline commit in the same session, interleaved,
    with the same repeats and the idle rAF recorded (`08-Testing-Strategy.md` at merge).

Open: none.
