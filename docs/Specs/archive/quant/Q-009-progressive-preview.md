# Q-009 - Progressive preview and the LAB01 performance misses

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.LabEngine, Quant.Web), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/01-Solution-Structure.md

Tier 2: it crosses the engine library, Quant.Web and the stage module's contract, states the run
pattern that spec Q-010 (LAB02) follows, and sets the performance architecture of every later
lab (decided by tech-lead).

Follow-up named by Q-006 (*Results*, item 3, and *Next step for the performance misses*) and
recorded as not yet implemented in `docs/Architecture/05-BFF-Topology.md`, *Current state*.

## Problem

The LAB01 page (`/labs/distributions`, spec Q-006) computes everything on the main thread, and
its measurement missed ENG-61/ENG-62 (p95 ms at x1 / x4 / x6, Q-006 *Results*):

| Case | x1 | x4 | x6 | Budget |
|---|---|---|---|---|
| Drag mu / Binomial p / Poisson lambda, n = 5 000 | 8.9-9.1 | 40-44 | 66-69 | 16.7 x1, 33 x6 |
| Same, n = 100 000 | 22-32 | 103-141 | 183-230 | 16.7 x1, 33 x6 |
| Playback 64x near the end, n = 100 000 | 19.8 | 85.1 | 151.5 | 33 at x6 |
| Step, n = 100 000 | 36.3 | 172.7 | 265.8 | 100 |
| Seed change, n = 100 000 (longest task) | 87.6 | 294.6 | 420.1 | one x6 frame |
| Distribution change, n = 100 000 (longest task) | 31.6 | 153.2 | 294.8 | one x6 frame |

What the code does today:

- `Lab01Run.Snapshot(progress)` (`src/Quant/Kmg.Lumini.Quant.LabEngine/Labs/Lab01/Lab01Run.cs`)
  builds a fresh `ContinuousHistogram`/`DiscreteHistogram` and `RunningStatistics` over all `k`
  observations on every call - O(k) per drawn frame, also during playback, where a frame adds a
  few hundred items, and on every Step.
- `Lab01Run.Update` fills all `n` observations at once, even when the progress is below `n`; a
  seed or distribution change at n = 100 000 is one long task (100 000 stream seeds, and
  `Normal.InverseCdf` for the Normal).
- `Lab01Lab.Frame` (`src/Quant/Kmg.Lumini.Quant.Web/Labs/Lab01Lab.razor`) refreshes the readouts
  and the playback bar's text at once on every drawn frame unless playing - so every drag frame
  re-renders `Lab01Readouts` and `Lab01PlaybackBar`.
- `Lab01PlaybackBar`'s `OnPlayPause`, `OnStep`, `OnRestart` and `OnRunToEnd` are `EventCallback`s,
  so each re-renders the whole island; the scrubber already uses plain delegates (`OnScrub`,
  `OnScrubEnd`), which Q-006 named as the reason Step costs more than scrub. The keyboard path
  (`Lab01Lab.Shortcut`) renders the whole island too.
- `Lab01ChartModel.From` and `Pack` allocate fresh bar, overlay (401 pdf evaluations) and packed
  arrays on every draw, although the overlay does not change during playback.
- ENG-14 (progressive preview) and UX-43 (provisional readouts) are not implemented: nothing in
  the engine or the page can show a state for a prefix of the items.

The spike's canvas-only LAB01 drag (n = 5 000, interpreted build: 3.6 ms p95 at x6;
`spike/quant-lab-engine`, FINDINGS 2) counted compute, marshal and draw only, while Q-006 counted
input, Blazor, frame, paint and GC; the gap to Q-006's 68 ms is partly method, so the cost split
is measured here before it is fixed (task order below).

## Outcome

- The Q-006 performance table, re-measured by the same method with a committed script, meets
  ENG-61/ENG-62 at x6, or each remaining miss is named here with its measured cause and a
  follow-up - never by starting a worker inside this spec.
- Dragging a model parameter at n = 100 000 updates the stage every frame from a **stated
  prefix** of the observations (ENG-14): the stage carries the tag "Preview: first 5 000 of
  100 000 observations", the empirical readouts are marked provisional ("≈", muted, UX-43), and
  within 500 ms of release the full result replaces it (ENG-61).
- A seed, distribution, preset, Try this or typed change at n = 100 000 never blocks input:
  the last full view stays until the new full result is ready, then the normal transition plays
  (DEC-46); a discrete change renders only the control that shows the new input.
- Playback at 64x, Step, Restart, Run to end and the scrubber cost O(items added) or O(a
  checkpoint interval), not O(k), and render only the playback bar, not the island.
- Every final value is bit-identical to today's: `EngineVersion` stays 1, every link opens the
  same numbers (ENG-44).

## Out of scope

- **A compute worker** (a second .NET runtime in a Web Worker, spike FINDINGS 3): deferred to the
  first lab whose measured fill misses ENG-61/ENG-62 with slicing on the main thread (LAB08,
  LAB11-LAB12 are the candidates; Q-011 measures LAB02 at 5 M draws) (decided by tech-lead).
- **`WasmEnableThreads`** and **AOT**: not used (spike FINDINGS 1 and 3, Q-002).
- **The location-scale shortcut** (binned counts invariant under mu/sigma): rejected - floating
  point at bin edges and in Welford's state breaks update == fresh, and it is not a prefix of
  the items (decided by tech-lead).
- **An engine interface** for runs (an `IProgressiveRun`): not built. Q-009 states a member
  pattern that each lab's run implements by name; an interface is extracted only when code must
  hold runs polymorphically, and nothing in Q-009 or Q-010 does (decided by tech-lead). The
  checkpointing stays private to `Lab01Run`; LAB02 needs none (its snapshot is O(M) from stored
  running means, Q-010).
- **O-08** (reference devices): stays open; x6 CPU throttling remains the assumed proxy for the
  ENG-60 phone (tech-lead).
- **LAB02**: Q-010 (model) and Q-011 (page) adopt the contract below.

## Contracts

No `*.Sdk`, no endpoint, no route, no link format change. The stage module's layout table
changes (version 2, below).

### The run pattern (every progressive lab)

A lab's run exposes, by name and without a shared interface (decided by tech-lead):
`Retarget(parameters, seed)`, `int Fill(int target, int maxItems)`, `int Ready`, `int Max`,
`bool IsComplete`, `Snapshot(int progress)` (requires `progress <= Ready`) and
`Provisional(int progress)`. A progress unit is the lab's progress axis (LAB01: one observation;
LAB02: one observation index across all M sequences). The preview prefix is always "the first
`Ready` progress units across every other size dimension"; each lab's spec states its unit
(answers Q-010's R1).

### Engine (`Kmg.Lumini.Quant.LabEngine`), additive

- `Lab01Run`:
  - `void Retarget(Lab01Parameters parameters, Seed seed)` - today's `Update` bookkeeping
    (validation, cache invalidation of `_uniformCount`/`_standardCount`/`_observationCount`,
    `EnsureCapacity`, distribution and theory) without filling; it also resets the accumulators
    and checkpoints as rule 4 says (a bins change keeps the observations and the statistics).
    It builds the new distribution and the new bins accumulator (validating its edges) before it
    resets anything, as `Update` builds `CreateDistribution` first today; nothing changes when it
    throws.
  - `int Fill(int target, int maxItems)` - extends the ready prefix towards
    `min(target, Max)` by at most `maxItems` items, in index order, through the existing
    `FillUniforms`, `FillStandard`, `FillObservations` (they resume from their counts), folding
    each item into the accumulators (rule 3); returns the new `Ready`. A negative `target` or
    `maxItems` throws `ArgumentOutOfRangeException`.
  - `int Ready` - the items computed and folded into both accumulators, at most `SampleSize`
    (the buffer counts may exceed `n` after a shrink, deliberately); `int StatisticsReady` - the
    items folded into the statistics accumulator (at least `Ready`; above it only during a bins
    refold); `int Max` (= `SampleSize`); `bool IsComplete => Ready == Max`.
  - `Update(parameters, seed)` = `Retarget(parameters, seed); Fill(Max, int.MaxValue)` -
    unchanged behaviour; the constructor still fills completely (the server prerender never
    renders a provisional state).
  - `Snapshot(progress)` requires `progress <= Ready`, else `InvalidOperationException`
    (`progress` outside `0..SampleSize` keeps throwing `ArgumentOutOfRangeException`); it becomes
    incremental (rule 3) and still returns fresh, caller-owned objects (`Lab01Snapshot`'s
    contract).
  - `Lab01Snapshot Provisional(int progress)`, valid for `0..Max` (else
    `ArgumentOutOfRangeException`): the histogram object at `min(progress, Ready)` - internally
    consistent, its bins, below, above and total all at that prefix, so `Density` and
    `Frequency` draw a true prefix histogram -, the statistics and the readout range counts at
    `min(progress, StatisticsReady)`, `Progress = progress`, and `Recent` exact at `progress`
    (rule 19). When `progress <= Ready` it equals `Snapshot(progress)`.
  - One private per-item path `ObservationAt(int i)` used by the fill loops and by `Provisional`:
    the uniform from `new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)i)).NextUniform()`
    (or the cached one below `_uniformCount`), the cached or computed standard variate
    (`Normal.InverseCdf(u)`, `-Math.Log(1.0 - u)`), then the model expression - the same
    operations in the same order as today's loops.
- `Lab01Snapshot.Prefix` (the observations its bin counts cover) and
  `Lab01Snapshot.StatisticsPrefix` (the observations its statistics and below/above/total
  cover); both equal `Progress` for a final snapshot. `bool IsProvisional => Prefix < Progress`
  (the stage and its tag); the readouts are provisional when `StatisticsPrefix < Progress`.
- `Lab01Snapshot` gains the readout range counts at `StatisticsPrefix`, separate from the
  histogram's own: below, above and total with their shares as `Estimate`s (one record; the plan
  names it). `Lab01ReadoutRoll` and `Lab01Readouts` read those, never the histogram's counts.
  In a final snapshot they equal the histogram's.
- Internal `Copy()` on `RunningStatistics`, `ContinuousHistogram` and `DiscreteHistogram`
  (assembly-internal; exact state copies, rule 5). The run keeps below/above/total in its
  statistics accumulator and the per-bin counts in its bins accumulator, and assembles the
  histogram objects of a snapshot from both (the plan decides the internal shape). The bins
  accumulator also keeps its own below/above/total (range-only and cheap), so the histogram
  object of any snapshot is consistent at its own prefix.

### Quant.Web

- `Labs/FillPolicy.cs` - plain C# over plain numbers (`ready`, `max`, `progress`, the change kind
  - continuous, held or discrete -, `timestampMs`, the two caps of rule 7), so LAB02's page reuses it
  with no engine type. Per frame it returns the fill target and item cap and the view: **Final**,
  **Provisional**, **Hold** or **Updating**. No clock: timestamps are arguments (modelled on
  `UrlSyncPolicy`).
- `Lab01Session`: owns the `Lab01Run`; `Refresh` retargets it when the inputs changed, fills
  and takes the snapshot inside its one try/catch (rule 14). It keeps the last complete snapshot
  with the parameters it was computed for, and the shown one (rule 16), exposes
  `IsContinuousMove` (rule 8), and its refresh key gains `Ready`. The `Lab01Compute` delegate
  seam (the ENG-04 failure seam) becomes a seam over that whole step - retarget, fill, snapshot -
  whose exact shape is the plan's; `Refresh` never asks for a snapshot beyond `Ready`. The
  canonical query, the Share URL and the announcer read only `Playback.Progress`, `Values` and
  complete snapshots.
- `Lab01StageFrame.Step` fills through `FillPolicy` before drawing and keeps the stage running
  (`KeepRunning`) while the run is not complete. While a hold passes 1 s it re-packs the held
  `Model` with the Updating tag and draws it with `Transition.None` (no recompute).
- Names: "Fill"/"Ready" in the engine, "Provisional" in Web; never "Preview" in a type name -
  `PreviewPolicy`/`PreviewMode` already mean the hero and card previews (tech-lead).
- `Lab01PlaybackBar`: `OnPlayPause`, `OnStep`, `OnRestart`, `OnRunToEnd` become plain `Action`
  delegates, like `OnScrub`.
- Held keys (decided by tech-lead): `lab-stage.js` prefixes the key it passes to the existing
  `SliderKey` export with `Repeat+` when `event.repeat` is set, as it already does for
  `Shortcut` - the `[JSExport]` signature does not change. A new `keyup` and `focusout`
  listener on `[data-lab-param]` elements, plus window `blur`, call a new
  `[JSExport] bool SliderKeyEnd(int stageId, string parameterId)` on `Lab01StageBridge`, through
  `LabStageRegistry.SliderKeyEnd` and `ILabStage.SliderKeyEnd(string parameterId)`
  (`Lab01Preview` returns `false`). `Lab01Controls.SplitRepeat(string key)` returns
  `(string Key, bool Repeat)`. In `Lab01Lab`, a first non-repeat press is a discrete change; a
  `Repeat+` press takes the drag path (`ApplyParameter(..., drag: true)`,
  `UrlChange.Dragging`); `SliderKeyEnd` after repeats ends it like `DragEnd`, and is ignored
  otherwise.
- The stage tag (DEC-44, DEC-46) is drawn by `lab-stage.js` on the canvas, from values passed
  with `draw`, so it appears and goes in the same paint as the frame it describes (decided by
  tech-lead):
  - the `Lab01ChartModel` layout table grows to 12 entries: `[10] TagKind` (0 none, 1 preview,
    2 updating) and `[11] Prefix` (N); k is the existing `[6] Progress`; `LayoutVersion` goes
    from 1 to 2, in C# and in the module in the same commit;
  - the words come from canvas data attributes rendered from `Lab01Text`
    (`data-tag-preview-wide`, `data-tag-preview-narrow`, `data-tag-updating`, with `{0}`/`{1}`
    placeholders), filled by the module's `plain()` (which mirrors `NumberFormat`); wide or
    narrow by `matchMedia("(width >= 768px)")`; colour from the `warning` token read in
    `readTokens`; compact (card) stages never draw it;
  - canvas text is outside the accessibility tree (the canvas is `role=img` with its own label),
    and neither the SVG prerender nor the no-script view draws it.

### Measurement script

`test/Quant/perf/`: `measure.mjs` (the Q-006 port of the spike's method), `package.json` with
`playwright-core` 1.56.1 as its only devDependency, `package-lock.json`, `README.md` (how to run
it against the AppHost, the cases, the throttles x1/x4/x6, the build, and that results go into the
spec). It drives the real page and reads a renderer trace; the page ships no measurement hooks.
Not in CI (no `.csproj`, so `dotnet test` ignores it; `node_modules/` is already ignored).
Registered in `Lumini.slnx` under `/test/Quant/perf/` (decided by tech-lead).

## Domain

No aggregate, no persistence, no migration. Engine v1 is unchanged: every final value -
observations, counts, below/above, Welford mean and variance, the recent observations - is
bit-identical to today's, because items are added in index order from exact state copies and
counts are integers (ENG-44; decided by tech-lead).

### Behaviour rules

**Fill and incremental snapshot** (engine, decided by tech-lead):

1. `Fill` in chunks of any size gives the same run as `Update` (ENG-02).
2. `Retarget` during a partial fill supersedes the old inputs: no snapshot ever reflects them
   (ENG-05).
3. `Fill` folds each item it computes into the run's accumulators and writes a checkpoint every
   `CheckpointInterval` = 1 000 items (a private constant) as it goes. There are two
   accumulators: the **statistics** (Welford state, and below/above/total for the current range)
   and the **bins** (the histogram's per-bin counts). `Ready` counts the items computed and folded
   into both. Each accumulator has its own checkpoints - the bins' up to `Ready`, the
   statistics' up to `StatisticsReady` - and resumes from itself when k equals its own ready
   count, otherwise from its own checkpoint `floor(k / C) * C`; it adds the at most `C - 1`
   remaining items in index order, and the snapshot returns copies. `Provisional(k)` for
   `k > Ready` takes the statistics path at `min(k, StatisticsReady)`. Cost: O(C + bins) for any k - Run to end
   after Restart, a forward scrub jump, Step and playback alike; the folding cost is paid inside
   `Fill`, under the per-frame cap.
4. A seed, model or distribution change resets the observations, both accumulators and the
   checkpoints (`Ready` = 0). A bins change keeps the observations and the statistics
   checkpoints (the range does not depend on the bins: ENG-52, DEC-29) and refolds only the bin
   counts, from 0, under the same per-frame cap; `Ready` drops to 0 and climbs as the refold
   proceeds, while `StatisticsReady` (the items folded into the statistics) stays. If the
   statistics are themselves incomplete (a bins change during a hold, or just after a model drag
   is released), `Fill` first refolds bin counts up to `StatisticsReady` (no observation
   compute), then computes new items into both accumulators; both kinds of item count against
   the frame cap. A size change keeps everything below the new size.
5. Memory: about 100 checkpoints of at most about 200 bars (a discrete display range, Binomial m
   up to 200) plus Welford state at n = 100 000 - far inside ENG-65. `Copy()` carries the full
   state: counts and totals, and the range and edges of a `ContinuousHistogram` (the edges array
   may be shared, it is read-only) and the range of a `DiscreteHistogram`.
6. Everything is synchronous within a frame, so disposal or a same-page `Reopen` mid-fill has
   nothing to cancel: the next `Retarget` (or none) simply continues.

**Scheduling** (`FillPolicy`, decided by tech-lead on product-owner's rules):

7. Three fixed, clock-free caps per frame, all item counts:
   - `PreviewItemsPerFrame` (the stated prefix, DEC-44) for provisional frames - per lab,
     passed to `FillPolicy`: at least the lab's default work, so a change at default size is
     never provisional, and fitting one x6 frame with the frame's other work. LAB01: 5 000, its
     default n (5-8.5 ms of fill at x6, task 2; decided by tech-lead). LAB02's is set by Q-011.
   - `RefillItemsPerFrame` for the fill left after a continuous move ends
     (`FillChange.AfterMove`): sized like the hold cap, from the costliest refill item instead
     of the seed's - a model refill from cached uniforms and standard variates, or a bins refold.
     LAB01: 15 000 (sized at 28 ms / lambda's 1.69 us; measured at x6 as about 22 ms fixed plus
     2.07 us per refill item, so about 31 ms of fill and frames up to about 53 ms, within the
     seed-change held frame; decided by tech-lead, task 15b).
     It applies only when the move began on a complete result; otherwise the items past the old
     ready count have no cached uniforms and the fill after release uses the hold cap. Any later
     discrete change, n change or playback change reverts to its own kind and cap. At
     n = 100 000 release-to-final measured 211-283 ms at x6 (7 frames) against ENG-61's 500 ms.
   - `HoldItemsPerFrame` for held frames and for filling on towards `Max`: set by the profile
     task as the largest count whose seed-change slice (the costliest per item: one stream per
     item plus `Normal.InverseCdf`) fits one x6 frame together with the frame's other work. It
     is never below playback's largest per-frame advance (64 x 250 /s x `Playback.MaxFrameMs`
     50 ms = 800 items), so `Ready` always catches up with playback.
   A frame fills up to the current progress first, then on towards `Max` - except during a
   continuous move, where a frame fills nothing once the provisional prefix for the current
   inputs (one preview cap) is drawn, until the next input or the release (task 15a, decided by
   tech-lead: that work was discarded by the next input). If a measured cap
   would fall below these floors (a refill cap below the hold cap included), that is a finding for the main agent, not a silent change.
8. **Continuous move** (DEC-44): `Lab01Session.IsContinuousMove` is set only by
   `ApplyParameter(..., drag: true)` for a Model-class parameter or for bins - a pointer drag, or
   a `Repeat+` slider key - and cleared by `DragEnd` or `SliderKeyEnd`; never by the scrubber
   (which also reports `UrlChange.Dragging` to the URL policy - unrelated) and never by n.
   Dragging **n** holds (rule 10): the thumb and the value field follow the pointer, the view
   updates when the result for the current rung is ready, superseded rungs are skipped
   (DEC-46). A single key press or a typed value on any parameter is a discrete change.
9. **Provisional** only during a continuous move: the frame draws `Provisional(progress)` with
   `Transition.None`; it is provisional when `Prefix < Progress`. N is the actual `Prefix` (one
   preview cap's worth when the pointer moves every frame, since a model change zeroes the
   prefix). During a bins drag the prefix covers the histogram only: the statistics and the
   readout range counts are at `StatisticsPrefix`, which is normally k, so the readouts are
   exact and unmarked and only the stage and bin tooltips are provisional (DEC-44); a readout is
   marked exactly when `StatisticsPrefix < Progress` (a bins drag started while the statistics
   were still filling).
10. **Hold** for every discrete change (DEC-46), for an n drag, and for playback, Step, Restart,
    Run to end and the scrubber: the stage keeps the last complete view until `Ready >=
    progress`, then draws once with the change's UX-13 transition (or none under reduced
    motion). While holding, `Lab01StageFrame.Step` neither takes the pending transition nor
    clears its draw request; the first complete frame takes the newest pending transition. The
    latest inputs win (`Retarget` discards the partial prefix on one thread, ENG-05); an
    intermediate result is never drawn. "Updating…" appears once the hold has lasted 1 s by
    frame timestamps, measured from the first stale frame (`Playback.IsDue(holdStartMs,
    timestampMs, 1000)`, called only while a hold start is set - `IsDue(null, ...)` is true); a
    newer change during the hold does not restart it; it goes when the transition to the
    current inputs' result starts; the next hold starts afresh; a continuous move starting
    during a hold ends it and the preview tag takes over, so the two tags never show together
    (product-owner, DEC-46).
11. **Fill in every motion mode**: under reduced motion while playing, `Step` fills every frame;
    only the draw is throttled to `Playback.ReducedMotionIntervalMs` (DEC-30).
12. On release the frames continue to fill; the first complete frame draws the final view as an
    instant swap in every motion mode (DEC-44).
13. **What the session reads when no frame runs**: `Lab01Session.Snapshot` is the last complete
    snapshot. When the stage is not live - the server prerender, a `Reopen` before the stage
    starts or after a start failure, and the hero and card previews (which open at default size
    in the constructor and never retarget, so they are always final) - a read fills completely
    and synchronously, as today, so the SVG and no-script views are never stale or provisional.
    The cost of that full fill at hydrate and `Reopen` with n = 100 000 is a known residual the
    profile task measures.
14. **Failures** (ENG-04): `Refresh` does `Retarget` (if the inputs changed), then `Fill`, then
    `Snapshot` or `Provisional`, all inside its one try/catch; the session's seam covers that
    whole step (today's `Lab01Compute` covers a throw from the snapshot). After a failure the
    step reports `KeepRunning = false` (no idle loop while `IsPartial`).

**Page** (rules R-a..R-c by tech-lead, presentation by product-owner):

15. During a continuous move the readouts (the full card and the phone strip) and the playback
    bar's text refresh at most every `Playback.ReadoutIntervalMs` (100 ms), in every motion mode;
    the stage, the sample strip and the slider thumb update every frame; the slider's value field
    and `aria-valuetext` follow every frame (they may follow the 100 ms cadence only if the
    profile shows their render is a large cost). On release, the readouts, the bar text and the
    announcement wait for the first complete frame and then render at once, not delayed by the
    cadence, clearing every mark in that render (DEC-44, DEC-45); until then the provisional
    readouts stay. The cadence decision lives in a plain-C# `Labs/ReadoutCadence` policy that
    `Lab01Lab.Frame` calls.
16. Readouts always take a `(snapshot, parameters)` pair from the session - the shown snapshot
    and the parameters it was computed for. During a hold that is the held complete snapshot with
    its own parameters, so the held view and its readouts stay together, unmarked (DEC-46).
17. Provisional readouts per DEC-45: x̄, s², s, x̄ − E[X], s² − Var[X], below and above shares and
    counts are `text-muted` with "≈"; a range count is the prefix share × k, rounded;
    Observations k / n and E[X], Var[X], √Var[X], P(X below range), P(X above range) are never
    marked; "—" never takes "≈"; the "≈" width is always reserved (UX-41). A mark changes in the
    same render as its value. A readout is marked only when its own source is provisional (none
    during a bins drag, rule 9). Which readout is marked and the scaled count are decided in
    plain C#, in `Lab01ReadoutRoll` (it already builds the readout values).
18. The stage tag (DEC-44): "Preview: first N of k observations" at 768 px and up, "Preview: N of
    k" below, N = `Prefix`, k = `Progress`, formatted like `NumberFormat`; at the top-right of
    the plot area on a `surface` pill with `warning` text at the fixed chart caption size
    (0.8rem, DEC-40/DEC-42), recoloured by a theme switch; never when k <= N; outside the
    accessibility tree; never in the prerender, the SVG or the no-script view. "Updating…" uses
    the same slot (rule 10). `warning` text on `surface` meets 4.5:1 in both themes (A11Y-01).
    Under full motion the module fades a tag in over the UI motion token (180 ms) when
    `TagKind` turns on; it removes a tag instantly, at whatever opacity it reached, in the frame
    that draws a complete result; it paints no tag on either frame of a cross-fade or morph;
    under reduced motion a tag appears and goes instantly (DEC-44).
19. The sample strip and the newest-observation highlight are always exact, at the real progress
    k (DEC-44): `Provisional(k)` takes the items below the computed prefix from the buffer and
    computes the rest of `[k - 60, k)` through `ObservationAt` into a reused scratch buffer,
    never writing the main buffers, then copies them into a fresh array for `Recent`
    (`Lab01Snapshot` owns fresh objects).
20. The live region, the text alternative and the canvas label carry final values only and
    change only when a new complete result is drawn; neither "Preview" nor "Updating…" is
    announced and no `aria-busy` is set (A11Y-04, A11Y-06, DEC-44, DEC-45).
21. The URL, Share and Copy seed carry inputs only (parameters, seed, progress); Share during a
    provisional frame or a hold copies the link of the current inputs (ENG-14, ENG-43).
22. No control renders the island (R-b, extended after the profile; decided by tech-lead). Each
    reaches the island through a plain delegate (`Action`/`Func`, not `EventCallback`) and
    renders only what shows its inputs:
    - Step, Restart, Run to end, Play/Pause, New seed and the typed seed render only the playback
      bar;
    - a distribution or y-axis option, a preset and Reset, by click or by key (`SliderKey` on a
      segmented control), render only the panel;
    - a single range-slider key press renders only that slider, or the panel; Try this renders
      neither itself nor the island (`IHandleEvent`, as `LabCard` and `Lab01ParameterSheet`
      do);
    - after a change that did not come from the bar or the panel (Try this), the island calls
      `Refresh()` on the panel and on the bar;
    - the stage, the readouts, the text alternative and the Theory block follow on the first
      complete frame, from the session's `(snapshot, parameters)` pair (rules 15, 16);
    - the keyboard shortcuts refresh only the bar;
    - Share, Copy, Dismiss, the sheet toggle and the speed keep their current rendering (not
      ENG-62 cases).
    A named residual is allowed: a distribution, preset, Reset or Try this click still renders
    the panel and all its sliders; if task 15 shows that render alone exceeds one x6 frame it is
    named with its cost (follow-up: `Lab01Slider.ShouldRender`).
23. Held keys: `SliderKey` calls `Lab01Controls.SplitRepeat` first for every kind. On a
    segmented control (a Choice) the repeat flag is ignored - every press is discrete. On a range
    slider a `Repeat+` press takes the drag path (a continuous move for a Model parameter or
    bins, a hold for n), and on that path only the slider renders (as `Drag` does), not the
    island.
24. `Lab01ChartModel` caches the theory overlay per (parameters, y-axis, bins) and writes bars and
    the packed arrays into buffers reused across frames - no per-frame array allocation in steady
    state (R-c). The cache and buffers are owned per `Lab01StageFrame` instance, never static
    (the previews share the runtime). `Pack` hands exact-length views and `Lab01StageDraw` takes
    `ReadOnlySpan<double>`/`ReadOnlySpan<int>`; reuse is safe because the module copies the
    views before `draw` returns. A model handed to a Razor component (`Lab01Stage`,
    `Lab01StageSvg`) is an immutable copy.
25. The n = 5 000 drag miss is not an engine cost - every frame is a model change, a full
    5 000 fill and fold - so it is addressed only by rules 15, 22 and 24; the profile task
    attributes it explicitly (task 2: about 22 ms of fixed .NET plus about 10 ms of layout at
    x6). The click cost of a discrete change (85-160 ms at x6) is rule 22's.

## Acceptance

```
Kmg.Lumini.Quant.LabEngine.UnitTests

Lab01RunTests (existing tests stay green unchanged, Snapshot_EachCall_ReturnsFreshObjects included;
equality bitwise via BitConverter.DoubleToInt64Bits, counts, below/above/total and Recent equal;
each across Normal, Uniform, Exponential, Binomial and Poisson)
- Fill_InChunksOfAnySize_EqualsUpdate                                  (rule 1, ENG-02)
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_NegativeArguments_Throw
- Fill_FoldsAsItFills_SnapshotAtReadyNeedsNoRefold                     (rule 3)
- Ready_AfterShrink_IsAtMostSampleSize
- Retarget_DoesNotFill_ReadyIsKeptPrefix
- Retarget_ModelChange_ResetsReadyToZero                               (rules 4, 9)
- Retarget_BinsChange_KeepsStatisticsReadyAndRefoldsBins               (rule 4)
- Retarget_DuringPartialFill_SupersedesOldInputs                       (rule 2, ENG-05)
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_InvalidBinEdges_ThrowsAndLeavesRunUnchanged
- Fill_BinsChangeDuringPartialFill_RefoldsThenExtendsBoth              (rule 4)
- Snapshot_BeyondReady_ThrowsInvalidOperation
- Snapshot_BeyondSampleSize_StillThrowsArgumentOutOfRange
- Snapshot_AnySequenceOfProgressMoves_EqualsFreshRun                   (rule 3)
- Snapshot_RestartThenRunToEnd_StartsFromCheckpoint                    (rule 3)
- Snapshot_ForwardJump_StartsFromCheckpoint                            (rule 3)
- Snapshot_AcrossCheckpointBoundary_EqualsFreshRun                     (k = C - 1, C, C + 1, n)
- Snapshot_AfterBinsChange_EqualsFreshRun                              (rule 4)
- Snapshot_AfterSizeChange_KeepsCheckpointsAndEqualsFreshRun           (rule 4)
- Snapshot_Final_PrefixesEqualProgressAndIsNotProvisional
- Update_AnySequenceOfChangesWithFillsAndSnapshots_EqualsNewRunWithFinalInputs
- Provisional_AtOrBelowReady_EqualsSnapshot
- Provisional_PrefixIsReadyProgressIsK
- Provisional_OutsideZeroToMax_Throws
- Provisional_HistogramAndStatisticsEqualSnapshotAtReady
- Provisional_DuringBinsRefold_StatisticsExactAtProgress               (rule 9)
- Provisional_BinsRefold_HistogramTotalEqualsPrefix                    (Contracts)
- Provisional_BinsRefold_RangeCountsExactAtK                           (Contracts, rule 9)
- Provisional_BinsRefold_StatisticsFromOwnCheckpointEqualsFreshRun     (rule 3)
- Provisional_RecentEqualsCompleteSnapshotRecent                       (rule 19)
- Provisional_RecentIsAFreshArray                                      (rule 19)
- Provisional_DoesNotChangeReadyOrLaterSnapshots                       (rule 19)

RunningStatisticsTests
- Copy_ContinuesBitIdenticalToOriginal

ContinuousHistogramTests
- Copy_HasSameRangeEdgesAndCountsAndIsIndependent                      (rule 5)

DiscreteHistogramTests
- Copy_HasSameRangeAndCountsAndIsIndependent                           (rule 5)

Kmg.Lumini.Quant.Web.UnitTests

FillPolicyTests
- Frame_Provisional_FillsAtMostPreviewItemsPerFrame                    (rule 7)
- Frame_Hold_FillsAtMostHoldItemsPerFrame                              (rule 7)
- Frame_FillsUpToProgressBeforeMax                                     (rule 7)
- Frame_DefaultSize_IsNeverProvisional                                 (rule 7)
- Frame_ContinuousMoveIncomplete_IsProvisional                         (rule 9)
- Frame_DiscreteChangeIncomplete_HoldsLastComplete                     (rule 10)
- Frame_PlaybackStepScrub_NeverProvisional                             (rule 10)
- Frame_Complete_IsFinal
- Frame_HoldPastOneSecond_IsUpdating                                   (rule 10; 999 ms is not)
- Frame_HoldUnderOneSecond_ShowsNoTag                                  (rule 10)
- Frame_NewerChangeDuringHold_KeepsHoldStart                           (rule 10)
- Frame_DragDuringHold_EndsHoldAndIsProvisional                        (rule 10)
- Frame_AfterHoldEnds_NextHoldStartsAfresh                             (rule 10)
- Frame_TransitionStarts_ClearsUpdating                                (rule 10)
- Plan_ContinuousPrefixDrawn_FillsNothing                              (rule 7, task 15a)
- Plan_ContinuousBelowPreviewCap_FillsPreviewCap                       (rule 7, task 15a)
- Plan_HeldAfterRelease_FillsHoldCap                                   (rule 7, task 15a)
- Plan_AfterMove_FillsAtMostRefillItemsPerFrame                        (rule 7)
- Plan_AfterMoveBehindProgress_FillsRefillCapNotPreviewCap             (rule 7)
- Plan_Discrete_FillsHoldCapNotRefillCap                               (rule 7)
- View_AfterMoveIncomplete_HoldsLastComplete                           (rule 7)
- Ctor_RefillCapNotPositive_Throws                                     (rule 7)

Lab01SessionTests
- ContinuousMove_ModelOrBinsDrag_IsSet                                 (rule 8)
- ContinuousMove_SizeDrag_IsNotSet                                     (rule 8)
- ContinuousMove_DragEndOrSliderKeyEnd_Clears                          (rule 8)
- Scrub_NeverSetsContinuousMove                                        (rule 8)
- IsProvisional_ReadyBelowProgress_IsTrue
- IsProvisional_FilledToProgress_IsFalse
- Snapshot_StageNotLive_FillsCompletelyAndIsFinal                      (rule 13)
- Refresh_NextInputOrRelease_Recomputes                                (rule 7, task 15a)
- Refresh_NeverAsksBeyondReady                                         (rule 14)
- Refresh_RetargetThrows_SetsFailedAndKeepsLastSnapshot                (rule 14, ENG-04)
- Refresh_SeamThrows_SetsFailedAndKeepsLastSnapshot                    (rule 14, ENG-04)
- NewerInputsDuringFill_NeverShowsStaleResult                          (rule 10, ENG-05)
- Readouts_DuringHold_ShowHeldSnapshotWithItsParameters                (rule 16)
- CanonicalQuery_WhileProvisional_IsTheCurrentInputs                   (rule 21)
- ShareUrl_WhileHolding_CarriesTheCurrentInputs                        (rule 21)
- Refresh_ContinuousPrefixDrawn_KeepsShown                             (rule 7, task 15a)
- DragEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove                  (rules 7, 8)
- SliderKeyEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove             (rules 7, 8)
- DragEnd_MoveBeganOnIncompleteResult_ChangeIsDiscrete                 (rules 7, 8)
- DiscreteChange_AfterMove_ChangeIsDiscrete                            (rules 7, 8)
- SizeDrag_AfterMove_ChangeIsHeld                                      (rules 7, 8)

Lab01StageFrameTests
- Step_WhileNotComplete_KeepsRunning
- Step_AfterFailure_StopsRunning                                       (rule 14)
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag                   (rules 9, 18)
- Step_Hold_KeepsPendingTransitionAndDrawRequest                       (rule 10)
- Step_DiscreteChangeAtLargeN_DrawsOnceWithTransitionWhenComplete      (rule 10)
- Step_AfterRelease_FirstCompleteFrameDrawsFinalWithoutTransition      (rule 12)
- Step_HoldPastOneSecond_RedrawsHeldModelWithUpdatingTag               (rule 10)
- Step_ReducedMotionPlaying_FillsEveryFrame                            (rule 11)
- Step_ProvisionalFrame_RecentIsTheLastSixtyBeforeProgress             (rule 19)
- Step_PreviewSession_IsAlwaysFinal                                    (rule 13)
- Step_ModelBuffers_AreOwnedPerFrameInstance                           (rule 24)

ReadoutCadenceTests
- ContinuousMove_RefreshesAtMostEvery100Ms                             (rule 15)
- Release_BeforeComplete_KeepsProvisionalAndAnnouncesNothing           (rule 15)
- Release_FirstCompleteFrame_RefreshesAtOnceNotDelayedByCadence        (rule 15)

Lab01ReadoutRollTests
- Readouts_Provisional_MarksEmpiricalValuesOnly                        (rule 17)
- Readouts_Provisional_RangeCountIsPrefixShareTimesProgress            (rule 17)
- Readouts_BinsPreview_MarksNothing                                    (rules 9, 17)
- Readouts_StatisticsPrefixBelowProgress_MarksEmpiricalValues          (rule 9)
- Readouts_RangeCounts_ReadFromSnapshotNotHistogram                    (Contracts)
- Readouts_Undefined_NeverMarked                                       (rule 17)
- Readouts_FirstCompleteFrame_ClearsMarksInSameRender                  (rules 15, 17)

ReadoutAnnouncerTests
- Announcer_WhileProvisional_AnnouncesNothing                          (rule 20)

Lab01ControlsTests
- SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue                           (rule 23)
- SplitRepeat_PlainKey_ReturnsKeyAndFalse                              (rule 23)
- SliderKey_RepeatOnChoice_IsDiscrete                                  (rule 23)

LabStageRegistryTests
- SliderKeyEnd_KnownId_DelegatesToStage                                (rule 23)
- SliderKeyEnd_UnknownId_ReturnsFalse

Lab01ChartModelTests
- Overlay_SameParametersYAxisAndBins_IsReused                          (rule 24)
- Pack_RepeatedFrames_ReusesBuffers                                    (rule 24)
- Pack_HandsExactLengthViews                                           (rule 24)
- Pack_ReusedBuffers_RoundTripThroughTheLayoutTable                    (layout version 2)
- Model_HandedToComponents_IsUnaffectedByLaterFrames                   (rule 24)
- Pack_ProvisionalFrame_WritesTagKindAndPrefix                         (rule 18)
- Pack_FinalFrame_WritesNoTag                                          (rule 18)
- Pack_Updating_WritesUpdatingTagKind                                  (rule 10)

TokenContrastTests
- WarningTextOnSurface_BothThemes_AtLeast4_5To1                        (rule 18)

Text (Lab01Text tests)
- ProvisionalTag_Wide_ReadsFirstNOfKObservations                       (rule 18)
- ProvisionalTag_Narrow_ReadsNOfK                                      (rule 18)
- UpdatingTag_Text                                                     (rule 10)
```

Rules 5 (memory) and 6 (nothing to cancel) are design facts, not behaviour. Rule 22 (plain
delegates), rule 25 (attribution), the held-key listeners, the tag's drawing, fade and its
absence during a cross-fade, and the reserved "≈" width are JavaScript, interop, Blazor wiring or
layout with no unit-testable decision: manual checks 1 and 2. 08-Testing-Strategy: no bUnit, no
JS runner.

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium and Firefox: a model drag at n = 100 000 shows the tag (fading in
   under full motion, instant under reduced motion) and "≈" readouts and refines within 500 ms
   of release, with no tag or mark left on a final view and no tag during a cross-fade; a bins
   drag shows the tag and no "≈"; an n drag holds; a held arrow key behaves like a drag and a
   held key on a segmented control does not; seed, distribution, preset, Try this at n = 100 000
   keep the old view and its readouts and transition once; "Updating…" after 1 s (forced with
   x20 throttling); reduced-motion playback keeps filling; the live region announces no
   provisional value; the phone strip and the 320 px reflow (DEC-43) with the "≈" reserved
   width - in the Readouts card the hanging "≈" wholly inside the left padding at desktop,
   tablet, phone and 320 px, aligned to the number's baseline, never over a focus ring; the
   hero and card previews unchanged; no console error, no CSP violation.
2. **Performance** - first the profile (the plan's first task): a renderer trace at x1 and x6
   split into input dispatch, Blazor render per component, engine (`Retarget`/`Fill`/
   `Snapshot`), chart model and `Pack`, interop and draw, and GC, recorded here before any fix
   task; it also measures the full synchronous fill at hydrate and `Reopen` (rule 13) and sets
   `HoldItemsPerFrame` (rule 7). Then, after the fixes, `test/Quant/perf/measure.mjs` with the
   Q-006 cases and budgets at x1 / x4 / x6 plus a bins drag at n = 100 000, recorded with the
   commit it ran from. The ENG-62 seed/distribution cases are judged by the longest main-thread
   task (one x6 frame); for seed, distribution, preset, Try this and Reset at n = 5 000 and
   100 000 the click's own task is recorded too, and release-to-final for mu, p and lambda at
   n = 100 000 (rule 7). A residual miss is named here with its measured cause and a follow-up.

**Profile (task 2, 2026-10-16)**, from 0891014 (tasks 7-9 present but not wired: the page as
Q-006 shipped it). `dotnet publish -c Release` of Quant.Bff, interpreted WebAssembly, Production;
Chrome 152.0.7977.83 headless, ANGLE Intel UHD 630, 1280x900; `test/Quant/perf/measure.mjs`,
p95 ms with the sampler off, the breakdown from a second run with `--samples` (within about 10 %).

| Case | x1 | x4 | x6 |
|---|---|---|---|
| Drag mu / Binomial p / Poisson lambda, n = 5 000 | 9.8-13.8 | 43-64.6 | 62.9-87.5 |
| Same, n = 100 000 | 23.1-41.5 | 109.8-160.4 | 165-221 |
| Release to settled, n = 100 000 | 6.2-17.8 | 23.5-31.8 | 33-40.7 |
| Drag bins (Normal), n = 100 000 | 22.1 | 100 | 155.2 |
| Playback 64x near the end, n = 100 000 | 15.9 | 80.7 | 129.9 |
| Scrub, n = 100 000 (input to draw) | 14.9 | 63.7 | 97.6 |
| Step, n = 100 000 (click to draw) | 24 | 122.4 | 211.5 |
| Seed change, n = 100 000 (longest task) | 61.6 | 258.2 | 407.7 |
| Distribution change, n = 100 000 (longest task) | 37 | 159.6 | 268.7 |
| Load to live, n = 100 000 (longest task) | 208 | 1 047.7 | 1 651.1 |

Close to Q-006's numbers. What the breakdown shows (x6, mean per update):

- **n = 5 000 drag, 52-58 ms**: .NET 27-30 ms, of which the engine is only 5-8.5 ms (marginal
  1.0 / 1.56 / 1.69 us per item for mu / p / lambda at x6) and about 22 ms is fixed -
  Blazor render of the readouts, bar and slider, the 401-point overlay and `Pack`; style, layout
  and paint about 10 ms (readout and bar text re-rendered each frame); task overhead about 6 ms.
  Rule 25 is confirmed: rules 15 and 24 must remove about 20-25 ms at x6.
- **n = 100 000 drags, playback, scrub, Step**: .NET dominates (61-191 ms) - the O(k) snapshot
  and the full refill (rules 3, 7); Step also re-renders the whole island (rule 22).
- **Seed change**: 4.1 us per item at x6 (408.5 ms / 100 000; about 90 % .NET; the stream seeding
  dominates, Binomial and Poisson cost the same). Rule 7: 33 ms less about 5 ms of other work
  leaves 28 ms, 6 846 items, so **`HoldItemsPerFrame` = 6 000** (above the 800 floor).
- **Hydrate** (rule 13): the full synchronous fill at n = 100 000 adds about 53 ms at x1 and
  375 ms at x6 to a load task of about 1.3 s at x6 that does not depend on n (boot and first
  render) - a known residual, out of scope.
- .NET GC cannot be separated from .NET in the interpreted runtime; V8 GC is at most 0.7 ms.
- Two findings outside rules 15, 22 and 24 went to tech-lead (open questions 22, 23): a discrete
  change re-renders the whole island at any n (a seed click at n = 5 000 is an 85-160 ms task at
  x6), and a 10 000-item preview fill costs 10-17 ms per x6 frame.
- `test/Quant/perf/README.md`: in a fresh worktree the first Release publish may leave
  `css/app.css` out of the static web assets endpoints (a 404, an unstyled page); publish twice
  or build first and check `/css/app.css` returns 200 (fixed in task 1a).

**Results (task 15, 2026-10-16)**, from 43b15d8. Release publish, interpreted WebAssembly,
Production; Chrome 152.0.7977.83 headless (ANGLE Intel UHD 630, 1280x900) and Firefox 131.0
(Playwright build 1465 through playwright-core 1.48.2 in a scratch folder; 1.56.1 expects build
1495, not installed).

1. **Browsers** - pass in Chromium and Firefox, no Q-009 defect. Checked through canvas
   `clearRect`/`fillText` instrumentation from an init script (no page hook) and a
   MutationObserver: the model-drag tag at n = 100 000 reads "Preview: first N of 100 000
   observations" with N the actual prefix (5 000 to 15 000 in Chrome, where frames run between
   inputs; 5 000 in Firefox), fades in over about 180 ms under full motion and is at full alpha
   under reduced motion; 9 "≈" marks during the drag; release to the final paint 233-267 ms at
   x1, marks cleared 3-20 ms later, no tag, mark or tween paint after it; the live region changes
   once, after the final paint; the readouts after every drag equal a fresh load of the URL the
   page then carries (6 of 6 per browser). Bins drag: the tag, no marks. n drag: holds, the value
   field follows the pointer, the stage updates per ready rung. Held ArrowRight on mu behaves as
   a drag (final 238-264 ms after keyup); a held key on the distribution control steps with no
   preview and draws only the last result. Seed, distribution, preset and Try this at n =
   100 000: readouts, summary, Theory and legend change at or after the first stage paint, the
   panel's choice at once, one tween, no tag. "Updating…" (Chrome, x20) at +1 785-1 796 ms, the
   transition about 140 ms later, no tag on a tween paint (not run in Firefox: CPU throttling is
   Chrome's CDP only). Reduced-motion playback at 64x keeps filling and paints about every
   500 ms. The hanging "≈" sits wholly inside the left padding at 1280, 800, 390 and 320 px,
   baseline-aligned (0.0 px Chrome, at most 0.5 px Firefox), the number's size and colour, over
   no focusable element; the phone strip's marks are inline; the narrow tag reads "Preview: N of
   100 000". Hero and card previews paint and never draw a tag (screenshots). No console error
   (Chrome's favicon 404 aside; Firefox 131 warns about the framework's import-map `integrity`
   key), no CSP violation.

   Outside Q-009: a 9-character sample mean (for example −0.002112) makes the Readouts table
   overflow its content box - by 24.4 px at desktop (the theory column touches the card's inner
   border) and 14.8 px at 320 px - identically on main (54a7f63): a Q-006/Q-008 defect, out of
   scope, fixed by a separate Tier 0 PR off main (decided by tech-lead).

2. **Performance** - p95 ms, sampler off (task 2's baseline at x6 in brackets):

   | Case | x1 | x4 | x6 | Budget | Result |
   |---|---|---|---|---|---|
   | Drag mu / p / lambda, n = 5 000 | 8.5-10.3 | 43.8-53.2 | 77.5-80.5 [62.9-87.5] | 16.7 x1, 33 x6 | x1 pass, x6 miss |
   | Same, n = 100 000 | 11.7-13.9 | 87.1-109.7 | 120.5-124.6 [165-221] | 16.7 x1, 33 x6 | x1 pass, x6 miss |
   | Release to final, n = 100 000 | 260-263 | 236-271 | 289-304 [33-41] | 500 | pass |
   | Drag bins, n = 100 000 | 11.5 | 79.6 | 156.9 [155.2] | 16.7 x1, 33 x6 | x1 pass, x6 miss |
   | Playback 64x near the end (per frame) | 4.9 | 23.1 | 40.2 [129.9] | 33 at x6 | miss |
   | Scrub, n = 100 000 | 5.1 | 22.8 | 37.5 [97.6] | 100 | pass |
   | Step, n = 100 000 | 17.5 | 34.8 | 68 [211.5] | 100 | pass |
   | Seed, n = 100 000 (longest / click task) | 10.7 / 12 | 58.6 / 61.1 | 95.4 / 98.3 [407.7] | one x6 frame | miss |
   | Distribution, n = 100 000 | 22.4 / 15.2 | 107.4 / 79.9 | 177.1 / 125.7 [268.7] | one x6 frame | miss |
   | Seed / distribution, n = 5 000 | 15.9-27.8 / 12.1-15.2 | 79.5-132.2 / 61.9-75.2 | 134.3-204 / 101.1-124.7 | one x6 frame | miss |
   | Preset, Try this, Reset, n = 5 000 and 100 000 | 20.3-29 / 15.1-19.8 | 105-141 / 77-92 | 166-228 / 128-158 | one x6 frame | miss |
   | Load to live, n = 100 000 (longest task) | 220.6 | 1 076.5 | 1 782.2 [1 651.1] | - | known residual |

   Release to final is bound by the frame count (about 16 frames at the 6 000-item hold cap),
   not by the CPU. Mean click task at x6: seed 42 ms (it renders only the bar), distribution 64,
   preset 69, Try this 99, Reset 83 ms.

   **Named misses, with their measured cause** (from a run with `--samples` and a split per
   task); each goes to the follow-up spec "LAB01 render cost" (open question 27):
   - **Drags at x6, at any n**: the task holding each input event also runs the animation
     frame - p50 32-35 ms, p95 50-60 ms at x6 at n = 5 000 and 100 000 alike: about 20-25 ms of
     .NET (input, `Drag`, `ApplyParameter`, the frame's retarget, 5 000-item fill, snapshot,
     chart model, `Pack`, the slider render) plus about 8 ms of style, layout and paint - one x6
     frame on its own. Not O(k): drags at 20 000, 50 000 and 100 000 measure the same. Rule 25
     expected rules 15, 22 and 24 to remove 20-25 ms at x6; measured, the n = 5 000 drag's .NET
     per update did not fall (about 31 ms at x6). At n >= 20 000 the 2-3 frames between inputs
     kept filling the provisional prefix and the next input discarded it - task 15a.
   - **Bins drag at x6**: the same pattern; the input task p50 31.5 ms.
   - **Playback 64x at x6**: p50 7.7 ms but about one frame in six heavy - inferred to be the
     100 ms readout and bar refresh (rule 15); to be attributed before it is fixed.
   - **Seed, distribution, preset, Try this, Reset at x6**: the longest task is the frame that
     draws the complete result (readouts, Theory, legend, bar, the transition start) - .NET
     39-93 ms, style and layout up to 104 ms; the click's own task exceeds a frame too (rule 22's
     named residual confirmed: the panel re-renders all its sliders); at n = 100 000 the hold's
     fill frames (6 000 items at about 4.1 us) plus frame work exceed 33 ms, 2-6 tasks per
     change.
   - **Load to live**: about 1.8 s at x6, boot and first render (rule 13) - unchanged residual.

## Architecture docs at merge

- `05-BFF-Topology.md`, Quant frontend: replace "Everything runs on the main thread; there is no
  worker yet" with the fill slicing, the incremental snapshot, `FillPolicy` and provisional
  frames; the playback bar's plain delegates; the `Repeat+` slider keys and `SliderKeyEnd`; the
  layout table version 2 and the canvas-drawn stage tag. *Current state*: the ENG-14 entry
  becomes implemented, and the worker remains a named deferral.
- `08-Testing-Strategy.md`, *Performance*: the committed `test/Quant/perf/` replaces "a port of
  the method of the spike's perf/measure.mjs"; the new tests.
- `01-Solution-Structure.md`: the run member pattern (`Retarget`, `Fill`, `Ready`, `Max`,
  `IsComplete`, `Snapshot`, `Provisional`) that progressive labs follow by name;
  `test/Quant/perf/` if the test tree is listed.
- Product spec: `03-lab-engine.md` ENG-14 states that the prefix is the first `Ready` progress
  units; `02-experience-and-design.md` UX-11 and UX-43 refer to DEC-44..46.

## Plan

Inside out: the measuring tool and the profile first (tech-lead: profile before any fix), then
the engine (`Kmg.Lumini.Quant.LabEngine`), then plain-C# policies in Quant.Web, then the session
and the per-frame step, then the page wiring and the stage module, then the manual checks. No
`*.Sdk`, no endpoint, no migration, no deployment order; nothing here changes a published
contract (the layout table is internal to Quant.Web and its module, versioned in one commit).

- **Profile before fix.** Task 2 records the breakdown in this spec (a spec commit by the main
  agent) and the measured seed-change cost per item, from which task 11 sets
  `HoldItemsPerFrame`. The page cannot be measured piece by piece before it is wired, so the
  re-measurement of every Q-006 case is task 15; a fix task that finds a cost the profile did
  not attribute reports it rather than widening its scope.
- **Shared files.** `Lab01Run.cs` (tasks 4, 5), `lab-stage.js` (7, 6, 14), `Lab01Lab.razor`
  (7, 6, 13), `Lab01Preview.razor` (7, 6), `Lab01StageFrame.cs` (6, 12), `Lab01Session.cs` (11)
  each change in dependent tasks only; `Lab01Panel.razor`, `Lab01TryThis.razor`,
  `Lab01Theory.razor` and `Lab01PlaybackBar.razor` change in task 13 only. `Lumini.slnx` changes in task 1 only.
- **Waves**: {1, 3, 7, 8, 9} -> {2, 4} -> {5} -> {6, 10} -> {11, 14} -> {12} -> {13} -> {15}.

## Tasks

- [x] 1. `test/Quant/perf/`: the Q-006 port of the spike's `measure.mjs` (the Q-006 cases plus a
  bins drag at n = 100 000, x1/x4/x6, the trace breakdown by input, Blazor render per component,
  engine, chart model and pack, interop and draw, GC), `package.json` with `playwright-core`
  1.56.1, its lockfile, `README.md`; registered in `Lumini.slnx` under `/test/Quant/perf/`. No
  unit tests (tooling, not in CI). - Depends on: none
- [x] 2. Profile of the current page (manual check 2, first half): the breakdown for every Q-006
  case at x1 and x6, the seed-change cost per item, and the full synchronous fill at hydrate
  with n = 100 000; reported to the main agent, who records it here in a spec commit. No code.
  - Depends on: 1
- [x] 1a. `test/Quant/perf/README.md`: publish twice (or build first) and check that
  `/css/app.css` returns 200 before measuring (found in task 2). No tests (documentation). -
  Depends on: 1
- [x] 3. Engine: internal `Copy()` on `RunningStatistics`, `ContinuousHistogram` (range, edges,
  counts, below/above/total) and `DiscreteHistogram`. Tests: `Copy_ContinuesBitIdenticalToOriginal`,
  `Copy_HasSameRangeEdgesAndCountsAndIsIndependent`, `Copy_HasSameRangeAndCountsAndIsIndependent`.
  - Depends on: none
- [x] 4. Engine: `Lab01Run.Retarget`, `Fill(target, maxItems)` folding as it fills with
  checkpoints every 1 000, `Ready`/`Max`/`IsComplete`, checkpoint-based `Snapshot`, `Update` as
  `Retarget` + `Fill`; `Lab01Snapshot.Prefix`, `StatisticsPrefix`, `IsProvisional` (final
  snapshots only so far). Tests: `Fill_InChunksOfAnySize_EqualsUpdate`,
  `Fill_StopsAtTargetAndMaxItems_ReturnsReady`, `Fill_NegativeArguments_Throw`,
  `Fill_FoldsAsItFills_SnapshotAtReadyNeedsNoRefold`, `Ready_AfterShrink_IsAtMostSampleSize`,
  `Retarget_DoesNotFill_ReadyIsKeptPrefix`, `Retarget_ModelChange_ResetsReadyToZero`,
  `Retarget_DuringPartialFill_SupersedesOldInputs`,
  `Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged`,
  `Snapshot_BeyondReady_ThrowsInvalidOperation`,
  `Snapshot_BeyondSampleSize_StillThrowsArgumentOutOfRange`,
  `Snapshot_AnySequenceOfProgressMoves_EqualsFreshRun`,
  `Snapshot_RestartThenRunToEnd_StartsFromCheckpoint`, `Snapshot_ForwardJump_StartsFromCheckpoint`,
  `Snapshot_AcrossCheckpointBoundary_EqualsFreshRun`,
  `Snapshot_AfterSizeChange_KeepsCheckpointsAndEqualsFreshRun`,
  `Snapshot_Final_PrefixesEqualProgressAndIsNotProvisional`,
  `Update_AnySequenceOfChangesWithFillsAndSnapshots_EqualsNewRunWithFinalInputs`; every existing
  `Lab01RunTests` test stays green unchanged. - Depends on: 3
- [x] 5. Engine: the two accumulators (statistics with the range counts, bins with their own
  below/above/total), a bins change that refolds only the bins (refold-then-extend when the
  statistics are incomplete), `Retarget` validating the bin edges first, `StatisticsReady`,
  `ObservationAt`, `Provisional(k)` with the exact strip, the snapshot's readout range counts.
  Tests: `Retarget_BinsChange_KeepsStatisticsReadyAndRefoldsBins`,
  `Retarget_InvalidBinEdges_ThrowsAndLeavesRunUnchanged`,
  `Fill_BinsChangeDuringPartialFill_RefoldsThenExtendsBoth`,
  `Snapshot_AfterBinsChange_EqualsFreshRun`, `Provisional_AtOrBelowReady_EqualsSnapshot`,
  `Provisional_PrefixIsReadyProgressIsK`, `Provisional_OutsideZeroToMax_Throws`,
  `Provisional_HistogramAndStatisticsEqualSnapshotAtReady`,
  `Provisional_DuringBinsRefold_StatisticsExactAtProgress`,
  `Provisional_BinsRefold_HistogramTotalEqualsPrefix`,
  `Provisional_BinsRefold_RangeCountsExactAtK`,
  `Provisional_BinsRefold_StatisticsFromOwnCheckpointEqualsFreshRun`,
  `Provisional_RecentEqualsCompleteSnapshotRecent`, `Provisional_RecentIsAFreshArray`,
  `Provisional_DoesNotChangeReadyOrLaterSnapshots`. - Depends on: 4
- [x] 6. Chart model and draw path: the overlay cache, reused per-`Lab01StageFrame` buffers,
  exact-length spans, `Lab01StageDraw` over `ReadOnlySpan`s, immutable models for components,
  layout table version 2 (`TagKind`, `Prefix`) in `Lab01ChartModel` and `lab-stage.js` together
  (the module reads and ignores the tag until task 14); `Lab01Lab`, `Lab01Preview` and
  `Lab01StageFrame` adapted to the new draw signature. Tests:
  `Overlay_SameParametersYAxisAndBins_IsReused`, `Pack_RepeatedFrames_ReusesBuffers`,
  `Pack_HandsExactLengthViews`, `Pack_ReusedBuffers_RoundTripThroughTheLayoutTable`,
  `Model_HandedToComponents_IsUnaffectedByLaterFrames`,
  `Pack_ProvisionalFrame_WritesTagKindAndPrefix`, `Pack_FinalFrame_WritesNoTag`,
  `Pack_Updating_WritesUpdatingTagKind`, `Step_ModelBuffers_AreOwnedPerFrameInstance`.
  - Depends on: 5, 7
- [x] 7. Held keys, plumbing: `Lab01Controls.SplitRepeat` and the choice rule; `SliderKeyEnd` on
  `ILabStage`, `LabStageRegistry`, `Lab01StageBridge` (`[JSExport]`), `Lab01Preview` (`false`)
  and `Lab01Lab` (ends nothing yet); `lab-stage.js` passes `Repeat+` to `SliderKey` and calls
  `SliderKeyEnd` from `keyup`/`focusout`/window `blur`; `Lab01Lab.SliderKey` splits the prefix
  (a choice ignores it; a range slider still applies the key as today until task 13). Tests:
  `SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue`, `SplitRepeat_PlainKey_ReturnsKeyAndFalse`,
  `SliderKey_RepeatOnChoice_IsDiscrete`, `SliderKeyEnd_KnownId_DelegatesToStage`,
  `SliderKeyEnd_UnknownId_ReturnsFalse`. - Depends on: none
- [x] 8. `Labs/FillPolicy` (plain numbers, two caps, Final/Provisional/Hold/Updating, the hold
  clock). Tests: every `FillPolicyTests` name in *Acceptance* (14). - Depends on: none
- [x] 9. `Labs/ReadoutCadence`. Tests: `ContinuousMove_RefreshesAtMostEvery100Ms`,
  `Release_BeforeComplete_KeepsProvisionalAndAnnouncesNothing`,
  `Release_FirstCompleteFrame_RefreshesAtOnceNotDelayedByCadence`. - Depends on: none
- [x] 10. Readout marks: `Lab01ReadoutRoll` reads the snapshot's range counts, marks by
  `StatisticsPrefix`, scales range counts, never marks "—"; `ReadoutAnnouncer` reports nothing
  provisional. Tests: `Readouts_Provisional_MarksEmpiricalValuesOnly`,
  `Readouts_Provisional_RangeCountIsPrefixShareTimesProgress`, `Readouts_BinsPreview_MarksNothing`,
  `Readouts_StatisticsPrefixBelowProgress_MarksEmpiricalValues`,
  `Readouts_RangeCounts_ReadFromSnapshotNotHistogram`, `Readouts_Undefined_NeverMarked`,
  `Readouts_FirstCompleteFrame_ClearsMarksInSameRender`,
  `Announcer_WhileProvisional_AnnouncesNothing`. - Depends on: 5
- [x] 11. `Lab01Session` on the run pattern: `Refresh` retargets, fills and snapshots in its one
  try over a new seam; the last complete snapshot with its parameters; `IsContinuousMove`
  (Model and bins drags, never n or the scrubber); a synchronous full fill when the stage is not
  live; the caps (`PreviewItemsPerFrame` 5 000, `HoldItemsPerFrame` 6 000). Tests: every
  `Lab01SessionTests` name in *Acceptance* (15). - Depends on: 2, 5, 8
- [x] 12. `Lab01StageFrame.Step` through `FillPolicy`: provisional, hold keeping the transition
  and draw request, the Updating re-pack, fill in every motion mode, no loop after a failure,
  previews always final. Tests: every `Lab01StageFrameTests` name in *Acceptance* except
  `Step_ModelBuffers_AreOwnedPerFrameInstance` (10). - Depends on: 6, 11
- [x] 13. Page wiring: `Lab01Lab.Frame` through `ReadoutCadence` and the session's
  `(snapshot, parameters)` pair; release waits for the first complete frame; continuous moves
  from drags and `Repeat+` keys, ended by `DragEnd`/`SliderKeyEnd`, rendering only the slider;
  rule 22 - plain delegates on `Lab01PlaybackBar` (incl. New seed), `Lab01Panel` (choice, preset,
  Reset, with a `Refresh()`) and `Lab01TryThis` (no self-render), `SliderKey` and shortcuts
  refreshing only the panel or bar, `Lab01Theory` following the shown result; `Lab01Readouts`
  with the marks and the reserved "≈" width; an n drag stays silent in the live region until it
  ends, as every drag did in Q-006 (main agent, from task 9's report). No new unit tests (rules in tasks 7-12; manual check 1).
  - Depends on: 7, 9, 10, 12
- [x] 14. The stage tag: `lab-stage.js` draws it from the layout table (fade in, instant out,
  none during a cross-fade or morph, instant under reduced motion), `Lab01Stage` renders the tag
  templates from `Lab01Text`; `--quant-warning` on `--quant-surface` at 4.5:1 in both themes
  (darkened if the test shows it is not). Tests: `ProvisionalTag_Wide_ReadsFirstNOfKObservations`,
  `ProvisionalTag_Narrow_ReadsNOfK`, `UpdatingTag_Text`,
  `WarningTextOnSurface_BothThemes_AtLeast4_5To1`. - Depends on: 6
- [x] 13a. The stage legend (discrete markers or the dashed curve) follows the shown result's
  distribution: `Lab01Stage` reads it from the shown snapshot, not from the island's
  initial `_model` (a defect from Q-006, found in task 13). No unit test (Razor wiring, no
  bUnit); manual check 1. - Depends on: 13
- [x] 15. Manual verification 1 and the re-measurement of manual check 2 (all Q-006 cases and
  the bins drag, x1/x4/x6), any defect sent back to its task; the main agent records the results
  here in a spec commit. - Depends on: 13a, 14
- [x] 15a. A continuous move fills one preview per input: `FillPolicy.Plan` returns no fill
  when the change is continuous and the drawn prefix already reaches one preview cap; the
  session builds no new snapshot when a fill adds nothing. Tests:
  `Plan_ContinuousPrefixDrawn_FillsNothing`, `Plan_ContinuousBelowPreviewCap_FillsPreviewCap`,
  `Plan_HeldAfterRelease_FillsHoldCap` (and a `Lab01SessionTests` case if `Refresh` changes).
  Re-measure the drags (mu/p/lambda at n = 5 000 and 100 000, bins at 100 000) and
  release-to-final at x1/x4/x6; the gate is applied after task 15b, to 15a and 15b together.
  - Depends on: 15
- [x] 15b. Refill cap after a continuous move (rule 7, open question 27 (e)): `FillChange.AfterMove`,
  the third `FillPolicy` cap, `Lab01Session.RefillItemsPerFrame` = 15 000, the move's
  began-complete flag. Tests: `Plan_AfterMove_FillsAtMostRefillItemsPerFrame`,
  `Plan_AfterMoveBehindProgress_FillsRefillCapNotPreviewCap`, `Plan_Discrete_FillsHoldCapNotRefillCap`,
  `View_AfterMoveIncomplete_HoldsLastComplete`, `Ctor_RefillCapNotPositive_Throws`,
  `DragEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove`,
  `SliderKeyEnd_MoveBeganOnCompleteResult_ChangeIsAfterMove`,
  `DragEnd_MoveBeganOnIncompleteResult_ChangeIsDiscrete`, `DiscreteChange_AfterMove_ChangeIsDiscrete`,
  `SizeDrag_AfterMove_ChangeIsHeld`. Re-measure the drags (mu, p, lambda at n = 5 000 and
  100 000; bins at 100 000) and release-to-final (mu, p, lambda, bins at n = 100 000) at
  x1/x4/x6, plus the p95 of the frames after release at x6. Gate: if release-to-final passes
  500 ms at any rate, the drags regress against 15a, or a frame after release at x6 exceeds the
  longest seed-change held frame at x6 measured in the same run (restated by tech-lead), 15a and
  15b are reverted and the drag miss named. Result: passed - release-to-final x6 211-283 ms (x1/x4
  173-469); drags x6 68-82 ms; frames after release at x6 mu 39-42, p 48-50, lambda 50-54, bins
  25-35 ms (p95 = max of 7) against seed-change held frames of 69-100 ms. - Depends on: 15a

## Open questions

Answered:

1. **Mechanism** - one main-thread mechanism: a resumable prefix fill (`Retarget`/`Fill`/
   `Ready`) plus an incremental snapshot with checkpoints inside `Lab01Run`; no worker. Decided
   by tech-lead: the cost is the O(k) snapshot and the all-at-once fill, both fixable without a
   second runtime; Q-005/Q-006 build a worker only when slicing is shown not to suffice.
2. **Reuse by later labs** - a run member pattern each lab implements by name, and a
   `FillPolicy` over plain numbers; no engine interface until code must hold runs
   polymorphically. Decided by tech-lead, arbitrating two earlier passes that differed (an
   `IProgressiveRun` now vs later); answers Q-010's R1, R3, R4; R2 lapses without a worker.
   Q-010 follows it.
3. **Profile first, then fix** - rules R-a..R-c stated now, budgets as acceptance; a residual
   miss is named and opens a follow-up, as Q-006 did. Decided by tech-lead.
4. **Prefix size** - a fixed item count per frame, 10 000, not a time budget (a statable,
   clock-free prefix; at least LAB02's default work of 10 000). Default proposed by tech-lead,
   confirmed in arbitration over 5 000; the profile task sets it. `CheckpointInterval` 1 000
   (default proposed by tech-lead). `Fill(target, maxItems)` returning `Ready` (default proposed
   by tech-lead).
5. **Location-scale shortcut** - rejected (floating point at edges and in Welford). Decided by
   tech-lead.
6. **Bit-identical, version-neutral** - EngineVersion unchanged; a provisional snapshot carries
   the exact state at `Prefix = Ready` with `Progress = k`, flagged by the additive
   `Lab01Snapshot.Prefix`/`IsProvisional`. Decided by tech-lead.
7. **Measurement script** - committed under `test/Quant/perf/`, not in CI; O-08 stays open.
   Decided by tech-lead (location default proposed).
8. **What the stage shows** - the prefix histogram drawn as normal, the theory exact, a `warning`
   tag stating the prefix. Default proposed by product-owner - DEC-44.
9. **Provisional readouts** - as rule 17. Decided by product-owner - DEC-45.
10. **Discrete changes at large n** - no preview; hold, then one transition; "Updating…" after
    1 s. Decided by product-owner - DEC-46.
11. **Reduced motion, live region** - previews show under reduced motion; refinement is an
    instant swap everywhere; final values only to assistive technology. Decided by
    product-owner - DEC-44.
12. **What counts as a drag; playback** - a pointer drag or an auto-repeating held key; playback,
    Step, Run to end and the scrubber never preview; the strip is exact; Share carries inputs.
    Default proposed by product-owner - DEC-44.
13. **Readout cadence during a drag** - 100 ms, release at once, the thumb and value field every
    frame. Rule by tech-lead, confirmed with additions by product-owner - DEC-44.
14. **Tier** - Tier 2. Decided by tech-lead.
15. **Exact strip during a provisional frame** - `Provisional(k)` computes the items of
    `[k - 60, k)` above `Ready` from their per-item streams through one shared `ObservationAt`
    path into a side buffer; tail-first fill rejected (breaks the contiguous prefix). Decided by
    tech-lead.
16. **Held key as a drag** - the existing `Repeat+` prefix on `SliderKey`, and a new
    `SliderKeyEnd` export from `keyup`/`focusout`/window `blur`; not "the next frame without a
    repeat" (OS repeat rates are below the frame rate). Decided by tech-lead.
17. **The stage tag** - drawn on the canvas from the layout table (version 2), so it shares the
    frame's paint; an island element would follow the 100 ms readout cadence and could sit over
    a final view. Decided by tech-lead; outside the accessibility tree, with the canvas label
    and text alternative describing only the last complete result, `warning` on `surface` at
    4.5:1 - decided by product-owner (DEC-44).
18. **The 1 s threshold** - from frame timestamps, measured from the first stale frame, not
    restarted by a newer change, ended when the transition to the current inputs' result starts.
    Mechanism decided by tech-lead; the reading of "the wait" decided by product-owner (DEC-46).

19. **Spec review, 2026-10-15** (main agent and tech-lead), all applied: a snapshot starts from
    the nearest checkpoint, so Run to end and forward jumps are O(C + bins) (rule 3); `Fill`
    folds as it fills, so the fold is under the per-frame cap and a held result never refolds
    all of k at once (rule 3); a bins change refolds only the bin counts and keeps the
    statistics (rule 4); two caps, `PreviewItemsPerFrame` and `HoldItemsPerFrame`, the second set
    from the seed-change slice cost and never below playback's 800 items per frame (rule 7); the
    session's `IsContinuousMove` with a defined source, never the scrubber (rule 8); a hold keeps
    the pending transition and draw request (rule 10); filling continues under reduced-motion
    playback (rule 11); `Snapshot` when no frame runs fills synchronously, previews always final
    (rule 13); retarget, fill and snapshot inside `Refresh`'s one try, no idle loop after a
    failure (rule 14); release waits for the first complete frame before readouts and the
    announcement (rule 15, it contradicted DEC-45 before); held readouts with their own
    parameters (rule 16); named plain-C# homes for the cadence and the marks (rules 15, 17); the
    tag's fade (rule 18); `Recent` a fresh copy (rule 19); a repeat on a segmented control is
    discrete and a held slider key renders only the slider (rule 23); per-frame-owned buffers,
    exact-length spans, immutable models for components (rule 24); the n = 5 000 drag attributed
    to rules 15, 22 and 24 (rule 25); `Copy()` carries ranges and edges, discrete widths up to
    about 200 (rule 5); nothing to cancel on disposal (rule 6); the missing tests. Decided by
    tech-lead; the fade and which drags preview by product-owner (20, 21). A focused re-check of
    the bins split by tech-lead, also applied: the histogram object consistent at its own prefix
    and separate readout range counts at `StatisticsPrefix`; marks by `StatisticsPrefix`; each
    accumulator with its own checkpoints; refold-then-extend when the statistics are incomplete;
    `Retarget` validates the bin edges before resetting.
20. **Tag fade** - fades in over the UI motion token under full motion, removed instantly in the
    frame that draws a complete result (at whatever opacity it reached), never painted during a
    cross-fade or morph, instant under reduced motion. Decided by product-owner - DEC-44 amended.
21. **Which drags preview** - Model sliders and bins preview (a bins preview marks only the stage
    and bin tooltips; no readout depends on the bins); an n drag holds, updating per ready rung
    with superseded rungs skipped (UX-11 refined: a size change cannot be previewed from a
    prefix). Default proposed by product-owner - DEC-44 and DEC-46 amended.

22. **A discrete change re-renders the whole island** (found by the profile) - rule 22 extended
    to every discrete control: plain delegates, only the component that shows the input
    renders; the panel's re-render of its sliders is an allowed named residual. Decided by
    tech-lead: the 85-160 ms click task would otherwise stay the longest task of the ENG-62
    cases the Outcome promises to fix.
23. **The preview cap** - per lab; LAB01 5 000 (its default n), supersedes question 4's 10 000:
    10 000 would leave lambda no margin in a 33 ms x6 frame. Decided by tech-lead (measured,
    task 2). The fill after release runs at the hold cap; task 15 measures release-to-final.
24. **The Theory block during a hold** - holds with the view and switches in the frame that draws
    the new result; only the panel changes at the click. Default by tech-lead, decided by
    product-owner - DEC-46 amended.
25. **The hanging "≈"** (found in task 13: an inline reserved mark overflowed the 358 px desktop
    Readouts card and clipped a value) - the large values and range counts hang the mark into
    the card's left padding, wholly inside it at every width, same size and dimming, DOM order
    before the number; smaller values reserve it inline. Decided by product-owner - DEC-45
    amended.
27. **Residual misses and follow-up** (after task 15) - Q-009 merges after task 15a with every
    other miss named here with its measured cause; one follow-up spec, Tier 1, Quant.Web only,
    "LAB01 render cost": (a) the fixed per-input cost of a drag (per-component profile first,
    `Lab01Slider.ShouldRender`, readouts and bar only on the cadence, chart model and `Pack` per
    input); (b) a lighter discrete-change complete frame; (c) the panel re-rendering every slider
    on a discrete click; (d) the heavy playback frame, attributed first; (e) a hold cap per
    change kind against the 500 ms release-to-final. AOT stays out (Q-002, spike FINDINGS 1 and
    3), reopened only if (a)-(e) leave a material miss, as its own Tier 2 question. Real-device
    measurement (O-08) does not block the merge or that scope, but precedes any AOT, worker or
    cap-relaxation decision; O-08 stays open, x6 the proxy. The Readouts overflow is a separate
    Tier 0 fix off main. Task 15's script additions land as task 15's commit, with a `--longest`
    flag instead of an environment variable. Decided by tech-lead.
    O-08: the owner answered that it stays open with x6 as the proxy for now (escalated by
    product-owner: only the owner knows whether a reference phone is available).
28. **Task 15a's gate** - release-to-final measured 495-553 ms (frame-count bound: 5 000 ready at
    release, 95 000 at the 6 000 hold cap, ~31 ms headless frames). Item (e) of question 27 is
    brought forward as task 15b - a refill cap after a continuous move - and the gate covers 15a
    and 15b together. Decided by tech-lead: reverting would give up 15a's measured drag gains
    (100k drags ~122 -> ~80-88 ms, bins 157 -> 72 ms at x6). Headless Chrome's idle rAF is about
    31 ms even at x1, so release-to-final there is pessimistic against a 60 Hz display.
    Gate result: passed with criterion 3 restated against the seed-change held frame - the
    literal bound (15a's 33-36 ms refill frames) could only be met by the hold cap itself, which
    already fails ENG-61. Decided by tech-lead. Item (e) of question 27 is done by task 15b and
    leaves the follow-up; its item (a) also notes that the ~22 ms fixed cost per x6 frame sets
    the length of the frames after release.
26. **The stage legend** did not follow a switch to a discrete distribution (Q-006 defect, found
    in task 13) - fixed in task 13a. Main-agent decision: a defect in the page this spec rewires.

Open: none.
