# Q-024 - The LAB07 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab07.WorkWarningLevel`'s value), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/monte-carlo`, DEC-155), adds a chart kind to the stage
module's layout table (version 8), and sets LAB07's performance and memory acceptance with its N\*
(Q-023 R1). When the tier is unclear the higher one is taken (CLAUDE.md).

The last of DEC-130's four specs: **Q-021** LAB06 model, **Q-022** LAB06 page, **Q-023** LAB07 model,
computation and link (merged in PR 143, after this spec passed `/spec-review`) and **Q-024** (this
page). Q-019 (PR 141), Q-020 (PR 142), Q-023 (PR 143) and Q-022 (PR 147) are merged.
This spec's code starts on a branch rebased onto `main` after Q-022 merged (page merges in order
Q-020, Q-022, Q-024 - DEC-130), behind a **start gate** that re-checked every type and member named
here on `main` and fixed drift in spec commits before code: Q-019's and Q-020's members (2026-10-19,
*Open questions* 16), Q-023's (2026-10-19, *Open questions* 17) and Q-022's (2026-10-20, *Open
questions* 18). LAB07 is listed in the catalogue, the Labs menu and About only when this spec merges
(DEC-33). By the user's instruction of 2026-10-19 the specs are designed now and **no code is
written** until the user says so: this spec stops at Accepted. Decisions of this spec are
DEC-165..179 (DEC-165..176 so far).

## Problem

Q-023 specifies LAB07's engine - `Lab07Run`, `Lab07Point`, `Lab07Snapshot`, `Lab07Theory`,
`Lab07Estimator` and `Lab07.Definition` with its product limit and link - and Q-019 specifies the
shared session, frame and control table a new lab builds on. Nothing shows LAB07, so the seventh and
last probability lab of release 1.0 would stay invisible. Q-023 left six requirements on this spec
(*Requirements on Q-024*):

- **R1** measure N\* at x6 by a `reps` flick at t = N on the ladder 100 000 .. 1 000 000 and retune
  `Lab07.WorkWarningLevel` (initially 100 000), then apply R1's table row for that level to the
  default and curated sizes; check once a seed change at N 1 000 000, R 5;
- **R2** a point costs up to R items (one pair per run); an estimator change fills nothing;
- **R3** k and hits come from the snapshot only (`Points`, `Hits`; LAB07-2); N comes from the result's
  parameters;
- **R4** the engine's spread histogram is over `T = (pi-hat - pi) / sqrt(v_hit / k)`; the page maps
  a bin edge to `pi-hat` by `pi + edge * SpreadScale`, for both estimators;
- **R5** the panel reads `Lab07.Definition.EffectiveMax(id, values)` for the `n` and `reps` maxima and
  stops a drag there;
- **R6** the square reads main-run points through `Lab07Run.Point(i)`; the raster past the first
  20 000 points is this page's.

On the page side Quant.Web has per-lab sets for LAB01-LAB06 on `main` (chart kinds 0-6, layout
version 7; LAB06's by Q-022): none draws points on a unit square
with a density raster, an estimate trace on a log axis with a shrinking band, and a spread histogram
whose axis follows the progress.

## Outcome

- `/labs/monte-carlo` is a server-rendered page whose island prerenders as inline SVG and goes live in
  WebAssembly on the Canvas 2D stage: the square as the stage, the convergence and the spread charts
  under it, the panel, readouts, playback, Try this, presets, Share and Copy - the LAB05 page's
  behaviour on Q-019's base types.
- Playing draws the main run's points onto the square (inside the quarter circle in one colour,
  outside in another), the estimate trace growing towards the line pi inside its shrinking band, and
  the spread of R replicates around π, its axis tightening as k grows (the Spread readout falls like
  1/√k).
- Switching the estimator moves every drawn point vertically onto the curve `sqrt(1 - x^2)` (mean
  value) or back to its own height (hit or miss), morphs the trace and narrows or widens the spread on
  the same axis, with no fill (DEC-165).
- The panel never offers `N * R` above `Lab07.WorkLimit` (R5); a typed value over it is refused with the
  product-limit message; the work warning shows above `Lab07.WorkWarningLevel`.
- LAB07 is listed after LAB06 in the catalogue, the Labs menu and About's *Available now*; the featured
  labs stay LAB01-LAB03 and the hero stays LAB01 (DEC-169).
- Measured at x6 by Q-012's method, LAB07 meets the gates in *Acceptance*; N\* is recorded and
  `Lab07.WorkWarningLevel` set to it; memory stays under 256 MB.

## Out of scope

- **The engine** (Q-023) and **the base types** (Q-019): anything this page finds missing is a finding
  for the main agent, an amendment there, not code here.
- **A generic island, panel, readouts or chart model**: the islands stay per lab (Q-019 DEC-111); LAB07
  copies LAB05's Razor set *(Q-020)*, and LAB06's stand-in rules (DEC-150, DEC-152).
- **Per-point tooltips**: no stage has chart tooltips (DEC-86's rule).
- Any change to LAB01-LAB06's pages beyond the shared catalogue, menu, About and the layout version
  bump.
- A compute worker or AOT (parked levers since DEC-180, which closed O-08; DEC-68's residual, accepted
  for release 1.0, applies to LAB07's drags too).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 8, and the plain C# types below. Members marked *(Q-019)*, *(Q-020)*,
*(Q-022)* or *(Q-023)* are on `main` (Q-023 merged in PR 143, re-checked at the start gate 2026-10-19;
Q-022 merged in PR 147, re-checked at the start gate 2026-10-20).

### Page and island

- Quant.Bff `Components/Pages/Labs/MonteCarlo.razor`, `@page "/labs/monte-carlo"` (`Lab07.Slug`
  *(Q-023)*), in the shape of `HypothesisTests.razor` (LAB05's): title and description from
  `Lab07Text`, the header, *What you see*, the island, Theory, caveats; noindex, the per-request nonce,
  no cookie, no new CSP source. **One-way door: the public path.**
- The island `Labs/Lab07Lab.razor` and its page-level components in `Labs/`: `Lab07Panel`,
  `Lab07Stage`, `Lab07StageLegend`, `Lab07Readouts`, `Lab07TheoryBlock`, `Lab07WhatYouSee`; per lab in
  `Labs/Lab07/`: `ILab07Computation`, `Lab07RunComputation`, `Lab07Session`, `Lab07StageFrame`,
  `Lab07ChartModel`, `Lab07Raster`, `Lab07Controls`, `Lab07LinkNotices`, `Lab07ReadoutRoll`,
  `Lab07StageSvg`, `Lab07Preview`. Text in `Text/Lab07Text` and `Formulas.Lab07Theory`. The Razor files
  are copies of LAB05's structure *(Q-020)*, and LAB06's stand-in rules (DEC-150, DEC-152); the session and frame derive from Q-019's base.
- Reused as they are: the shared components and policies Q-020 lists (`LabSlider`, `LabSegmented`,
  `LabParameterSheet`, `LabPlaybackBar`, `LabHeader`, `LabNotices`, `LabTryThis`, `LabControls`,
  `FillPolicy`, `LabStageBridge`, `LabStageInterop`, `Playback`, `ReadoutCadence`, `ReadoutAnnouncer`,
  `ReadoutTween`, `UrlSyncPolicy`, `ShortcutPolicy`, `PreviewPolicy`, `LabCatalogue`, `NumberFormat`,
  `ChartTicks`, `LabLiveRegion`, `PlaybackBarView`, `LabWorkWarning`), `StageLayout` (version 8 below),
  Q-019's `LabSession`, `LabStageFrame`, `ILabChartModel`, `LabControlTable`, `LabText` *(Q-019)*, and
  the module's `measureSmallPair` *(Q-020)*.

### The per-lab contract (Q-019 DEC-113)

- `ILab07Computation : ILabComputation<Lab07Parameters, Lab07Snapshot>` *(Q-019 base)* plus
  `Lab07Point Point(int i)` and `Estimate RunningEstimate(int k)` *(Q-023)*; `Lab07RunComputation`
  over one `Lab07Run`, created with `Unfilled` on the first `Retarget`.
- `public sealed record Lab07Result(Lab07Snapshot Snapshot, Lab07Parameters Parameters)`.
- `public sealed class Lab07Session : LabSession<Lab07Parameters, Lab07Snapshot, Lab07Result,
  ILab07Computation>`: consts `PointsPerSecond = 1_000`, `PreviewItemsPerFrame`, `HoldItemsPerFrame`,
  `RefillItemsPerFrame`, `RelativePath`; a private ctor calling `base(Lab07.Definition, computation,
  workWarningLevel, RelativePath, "LAB07")` then `Initialise`; static `Open(string?, ILab07Computation?
  = null, int workWarningLevel = Lab07.WorkWarningLevel)` and `FromLink`; public `IsProvisional`,
  `Prefix`, `Theory`, `WorkWarning`, `ItemsPerPoint`, `HeldAxes`, `EffectiveMax(id)`, `StopAt(id,
  current, proposed)`.
- Hooks:

  | Hook | LAB07 |
  |---|---|
  | `ParametersFrom` | `Lab07Parameters.From` |
  | `SizeOf` | N |
  | `UnitsPerSecond` | 1 000 |
  | `ItemsPerUnit` | R (R2) |
  | `WorkTotal` | `(long)N * R` |
  | `LinkNotices` | `Lab07LinkNotices.For` (with the dropped-`reps` and dropped-`n` notices) |
  | `ResultOf` | `new Lab07Result(snapshot, parameters)` |
  | `TransitionBetween` | `est` morphs; n and reps grow; a drag asks for none (a seed change cross-fades in the base's `ApplySeed`) |
  | `MessageFor` (instance) | `ConstraintViolated` on n or reps gives `Lab07Text.ProductLimitMessage(id, otherSize, (long)EffectiveMax(id))`; `NotAChoice` throws; else the range or whole-number message |
  | `IsContinuous` | none: `est` is a segmented choice, n and reps are held sizes |
  | `OnMoveStarting(id)` | nothing (no model slider) |
  | `IsBehind(model)` *(Q-019 amendment)* (stage frame) | `model.IsBehind` |
  | `OnHeldDragStarting(id)` *(Q-019 amendment)* | n: `HeldAxes = Lab07ChartModel.AxesFor(Parameters)` (the convergence x axis depends on N); reps does nothing |
  | `OnMoveEnded()` | clears `HeldAxes`; `RequestTransition(Transition.Morph)` when the held axes differ from `AxesFor(Parameters)` |
  | `OnOpened()` | clears `HeldAxes` |
  | `ReleasesIntoAfterMove` | default false |

  `public readonly record struct Lab07Axes(double ConvergenceMax)` (the log axis's right end, N, with
  `max(N, 10)`); the square and the convergence y axis are fixed, and the spread axis follows k
  (DEC-166), so only N is held.
- Product stop, per lab as LAB03's: `EffectiveMax(id)` = `Lab07.Definition.EffectiveMax(id, Values)`;
  `StopAt` = `Lab07Controls.ProductStop(id, current, proposed, Values)` over its private
  `LabControlTable.ProductStop` *(Q-019)*.
- `public sealed class Lab07StageFrame : LabStageFrame<Lab07Session, Lab07Parameters, Lab07Result,
  Lab07ChartModel>` with `new FillPolicy(caps)`; `BuildModel(shown)` uses `Session.HeldAxes ??
  Lab07ChartModel.AxesFor(shown.Parameters)`; `NotComputedModel` the current parameters' own axes; no
  `RepackHeld`; `IsBehind` overridden with `model.IsBehind`; a second constructor
  `Lab07StageFrame(session, Lab07ChartModel model, Lab07Raster raster)` takes the island's warm reusable model
  and raster (the one-argument constructor chains it with fresh ones); a `compact` constructor parameter (default false) is
  passed to the model's `Update`, and the card preview's frame is built with compact true *(CR-2)*; its
  constructor ends with `BuildHeldIfNotLive()`.
- `Lab07ChartModel : ILabChartModel`; `Lab07Controls` static over a private `LabControlTable`, its
  `Table` declared after `Specs` and the ladders.

### Stage module: layout v8 and the Monte Carlo kind

- `StageLayout.Version` = 8 and a new kind `StageLayout.KindMonteCarlo = 7`, changed in C# and
  `lab-stage.js` in one commit; the shared header and kinds 0-6 unchanged; the version literals in the
  LAB01-LAB06 chart-model tests move to 8. **Renumbering clause** (tech-lead, DEC-130's set; review
  2026-10-19): the start gate checks that version 8 and kind 7 are still the next free pair (Q-022 takes
  7 and 6); if the merge order changed, this spec takes the next free pair by amendment. Confirmed at
  the start gate 2026-10-20: `main` has `StageLayout.Version` 7 and `KindWalks` 6.
- Kind 7's layout entries (Int32; every real value is in the geometry; tech-lead's review):

  | Index | Entry |
  |---|---|
  | [2] | DotCount D (`min(Prefix, Lab07ChartModel.DotLimit)`, 0..20 000) |
  | [3] | RasterSize G (100 when Prefix > `DotLimit`, under either estimator; else 0) |
  | [4] | TraceCount P (the convergence grid's points, at most 1 600) |
  | [5] | R |
  | [7] | DotsOffset |
  | [8] | RasterOffset |
  | [9] | TraceOffset |
  | [12] | BarsOffset |
  | [13] | ConvergencePlotHeight (400) |
  | [14] | SpreadPlotHeight (400) |
  | [15] | HasCaption (DEC-54) |
  | [16] | Below |
  | [17] | Above |
  | [18] | TickCount (the spread's x ticks) |
  | [19] | TickOffset |
  | [20] | CurvePointCount C (401; also the band's point count) |
  | [21] | CurveOffset |
  | [22] | BandOffset |
  | [23] | Flags: bit 0 HasMainMarker, bit 1 HasSpread (R >= 2 and Prefix >= 1; it gates the bars and Below/Above only - the curve stays gated on k >= 1 alone, k as `SpreadAxisAt` takes it, never on this bit), bit 2 NoData, bit 3 MeanValue (the estimator) |

- Geometry header (Float64, `MonteCarloGeometryHeaderLength = 14`): [0] pi; [1] the main run's
  `pi-hat` (0 when Prefix = 0); [2] ConvergenceYMin (pi - 1); [3] ConvergenceYMax (pi + 1); [4]
  ConvergenceXMax (the held or current axis end); [5] SpreadXMin; [6] SpreadXMax; [7] SpreadYMax; [8]
  VariancePerPoint (selected); [9] SpreadScale; [10] RasterMaxCount (the largest cell total, 0 when
  none); [11] the band's z, 1.96; [12] RasterAlpha (1 under hit or miss, 0 under mean value); [13] N.
  Then: dots (x, y, hit 0/1) x D, oldest first, y = U2 under hit or miss and `sqrt(1 - U1^2)` (`Lab07Point.Height / 4`; Q-023's
  `Height` is `4 sqrt(1 - U1^2)`) under mean value; the raster's cells (hits, misses) x G^2, row-major from the top-left; the trace (k,
  `RunningEstimate(k)`) x P; bars (x0, x1, density) x 40; at CurveOffset the spread's normal curve (x,
  y) x C; at BandOffset the band (k, half-width `1.96 sqrt(v / k)`) x C on a log grid from 1 to
  ConvergenceXMax; ticks.
- `measure()` gains a kind-7 branch: in compact mode the early return keeps the box and sets the plot
  to the centred square (below); the square main plot keeps a 1:1 aspect; from a 768 px viewport
  (`wideQuery`) its side is at most `ViewBoxHeight * scale`, the height of the other kinds' 2:1 main plot
  at that width, left-aligned at the y gutter, the area right of it empty; below 768 px its side is the
  stage width minus the y gutter (and the right margin the other kinds keep), so the square is as wide as
  the plot area of the convergence chart stacked under it; one caption row is always reserved above it in
  both cases (placement and phone size: product-owner, review UI-3); the small pair
  through `measureSmallPair` *(Q-020)* with `captionLine` set, convergence left, spread right, side by
  side from a 768 px viewport (`wideQuery`, `md:` in the SVG).
- **Captions wrap** (UI-1): the square caption and the spread caption wrap to the chart's full width - in
  the SVG no `whitespace-nowrap` or absolute position on those spans; on the canvas a wrapping caption
  row for kind 7, its second line reserved below 768 px - so nothing scrolls sideways at 320 px
  (A11Y-07).
- **Compact (card) mode** keeps every kind's card box (width x width/2) and draws the unit square at
  equal scales: a square of side h = the box height, centred horizontally (plot x = (width - h)/2, y =
  0, w = h), the same in the canvas and the SVG stand-in; the side bands stay empty in the card's
  background (no fill, axes or labels) (placement: product-owner, start gate 2026-10-19). It draws only
  the square's frame, the quarter circle and the dots (the first 2 000 points of the Completed still of
  the hero query): no raster, curve labels, ticks, captions, counters, marker or legend (DEC-169's
  still; `Lab07Preview` the same).
- **Tweens** (in the same commit as the v8 layout): `sameShape` gains a `KindMonteCarlo` branch - true
  for the same kind when D, G and P are equal (the 40 bars and C are fixed; an estimator switch keeps
  all three, since the raster is packed under both estimators) - and a `betweenMonteCarlo` lerps the geometry header
  (RasterAlpha included, so a switch fades the raster in or out), the dots' y, the trace's y, the bars,
  the curve and the band; the cells, ticks, counters, flags and captions come from the target frame. A
  frame with a different D, G or P (playback, a size change) is drawn without a tween, as every growing
  kind.

### The square (DEC-165)

- The unit square [0, 1] x [0, 1] with the quarter circle `x^2 + y^2 = 1` drawn as the theory curve
  (dashed) and the area under it lightly filled; no ticks other than 0 and 1 on each axis. The y-axis
  title is "U₂" under hit or miss and "Height √(1 − U₁²)" under mean value.
- **Hit or miss**: the first `min(k, 20 000)` points as dots at (U1, U2), inside (`Hit`) in the positive
  role, outside in the negative role (Q-023's flag, never recomputed - R3's spirit). Past 20 000 a
  raster: `Lab07Raster` counts, for points `20 000 .. k - 1`, hits and misses per cell of a 100 x 100
  grid over the square; a cell is drawn with alpha 0.5 x total / `RasterMaxCount`, so the dots drawn
  over it stay readable, in the positive role when its hits are at least its misses, else the negative
  role. Caption "First 20 000 of {k} points shown as dots; the rest as density." when k > 20 000
  (DS-14); otherwise the caption row stays empty (reserved, DEC-92).
- **Mean value**: the same first `min(k, 20 000)` points as dots at (U1, `sqrt(1 - U1^2)`) - on the
  curve - in the empirical role, the curve `y = sqrt(1 - x^2)` as the theory line, and no raster (every
  later point would land on the same curve; the cells are packed with RasterAlpha 0); caption "First
  20 000 of {k} points shown." when k > 20 000. Switching estimator slides each dot vertically between
  U2 and its height. No average-height line and no stems (product-owner).
- **SVG stand-in** (DEC-172; tech-lead, start gate; DEC-150's budgets). The canvas draws up to 20 000
  dots. The SVG stand-in draws the first min(k, 2 000) as two `<path>` elements: `data-dots-hit` in the
  positive stroke role and `data-dots-miss` in the negative role (one `data-dots` path in the empirical
  role under mean value). Each dot is a zero-length subpath `M{x} {y}h0` with `stroke-linecap="round"`,
  `vector-effect="non-scaling-stroke"` and a stroke width equal to the canvas dot's diameter. x and y
  are whole thousandths of the square's side (`Lab07ChartModel.SvgDotScale = 1000`; x = round(1000 u1),
  y = round(1000 (1 - h)), h the dot's height in the square: U2, or `sqrt(1 - U1^2)` under mean value), written from a static table of the 1 001 invariant texts "0".."1000",
  inside a `<g transform="matrix(s 0 0 s px py)">` that maps them onto the plot square - no per-dot
  number formatting. The raster draws at most 625 cells (unchanged), each `<rect x y width="1"
  height="1" fill-opacity>` with whole cell coordinates 0..24 under the same kind of transform, inside
  one `<g>` per role with `shape-rendering="crispEdges"`; the opacity rounded to 0.01 from a static
  101-entry table. The convergence trace and the band are drawn at
  `Lab07ChartModel.SvgPointIndices(count, SvgMaxPoints)` with `SvgMaxPoints = 201` (DEC-150's stride:
  indices 0, s, 2s, ... with s = ceil((G - 1) / (max - 1)), always adding the last point; DEC-173). The
  spread's 40 bars and 101-point curve are unchanged. Everything is built once per model reference.
  Budgets: the card's `<svg>` at most 128 KB of HTML; the stage's square, convergence and spread
  `<svg>`s at the past-dot-limit state at most 512 KB together; both host-tested.
- **`Lab07Raster`** (plain C#, unit-tested; tech-lead's review): its cache key is the seed alone;
  `Advance(computation, k, budget)` folds points from its own count to k forward; an N change keeps the
  grids and clamps k; a backward k restarts from the checkpoint at or below k; a seed change restarts
  from empty at point 20 000. Checkpoints of both grids every 10 000 points from 20 000, at most 98,
  about 8 MB. `Point(i)` is read from the computation, never from the run directly. One per-frame
  budget, `PointReadsPerFrame = 6_000` (LAB01's per-item hold, `Lab01Session.cs:148`), is shared by the
  chart model's dot cache and the raster fold, dots first; while either is behind the shown k, the
  square draws what it has and the stage tag shows "Updating…" (DEC-46). The stage frame keeps drawing
  until the model catches up: `LabStageFrame` gains `protected virtual bool IsBehind(TModel model) =>
  false` *(Q-019 amendment; tech-lead, task 8 finding, 2026-10-20)*. While the model built in a frame
  that takes Shown is behind, the frame forces the next such frame to rebuild it (reading the next
  budget), and `Step` reports `KeepRunning` until it is no longer behind or the run has failed. A change
  that asked for a transition (a seed change's ENG-15 cross-fade, an estimator morph) holds per DEC-46
  while the model is behind: the frame draws nothing, the last view and its readouts stay, the transition
  is kept, and the first caught-up frame draws once with it and without the tag. The hold is limited by
  DEC-46's 1 s, counted from the first stale frame (the fill's hold clock continued, not restarted). Past
  it, and for any change without a transition (a scrub, playback), the frame draws what the model has
  with the Updating tag and Transition.None until it catches up, and the kept transition is dropped. The
  first caught-up frame packs without the tag. Hold and Updating frames read nothing. A provisional or
  not-computed frame drops a kept transition. LAB01-LAB06 keep the default *(CR-1, tech-lead,
  2026-10-20)*. Before the stage is live the island builds its model with the frame's own reusable
  model and raster without the cap (ShowSession, at the shown inputs, bounded by rule 3 as the server fold)
  and hands both to the frame (`Lab07StageFrame(session, model, raster)`); the frame's first build then reads
  nothing and is not behind (tech-lead, task 12 finding, 2026-10-20). The server prerender folds
  without the cap. That is bounded: the server fills only when N x R <= `WorkWarningLevel` (rule 3), so
  the fold reads at most N - 20 000 < `WorkWarningLevel` <= 1 000 000 points, fewer than the N x R items
  the same request already computes. Task 12 reports the server time of `GET
  /labs/monte-carlo?n=<level>&reps=1&t=<level>` (median of 3, x1) next to `n=<level>&reps=1&t=0`; the
  difference is the fold's cost, reported, not gated (tech-lead, start gate 2026-10-20). Task 12 confirms the budget and the checkpoint interval with `l7-scrub-back-long`
  and `l7-seed-long`; a miss on the fold is a Tier 1 follow-up (a U1/U2 cache), not a change here.
- The main run's points are the ones drawn; the other replicates appear only in the spread.

### The convergence chart (DEC-166)

- x: log axis from 1 to `max(N, 10)` (held during an n drag), decade ticks as LAB02's log axis
  (`Lab02ChartModel`'s grid rule). y: fixed [pi - 1, pi + 1], ticks at 2.2, 2.6, 3.0, 3.4, 3.8 and a
  labelled line at pi; a trace value outside is clipped at the edge (early hit-or-miss values are often
  4 or 0).
- The trace: `RunningEstimate(k)` *(Q-023)* on LAB02's grid (`GridMaxPoints` = 1 600, at most 2 points
  per column) over 1..Prefix, the last point at Prefix; nothing at Prefix 0.
- The band `pi +- 1.96 sqrt(v / k)` for the selected estimator over the whole axis (theory, fill as
  DEC-51's band role), packed on its own log grid of C points, so the estimator switch visibly narrows
  it.

### The spread chart (DEC-166)

- Bars: the engine's 40 bins over T mapped by `pi + edge * SpreadScale` (R4), heights
  `count / (Total * 0.2 * SpreadScale)` - the engine's `Spread.Density(bin)` over T divided by
  `SpreadScale` - so they share the pi-hat density scale of the curve N(pi, v/k); lower edges from
  `Spread.Edge(i)`, counts from `Spread.Counts` (a `ReadOnlySpan<long>`, copied per frame); `Total` = R
  (Below and Above included); the curve N(pi, v / k) for the selected estimator, 401 points. x axis
  `[pi - 4 SpreadScale, pi + 4 SpreadScale]`, from the snapshot's `Prefix` alone - the same k as the
  bars, the curve N(pi, v / Prefix), the marker and the caption's {k}. It follows k during playback
  (DEC-166) and is never held (`Lab07Axes` holds only N). With no snapshot (NotComputed, above the
  level) the axis is `pi +- 4 sqrt(Lab07Theory.HitVariance / Progress)`, from the session's progress.
  Both come from `Lab07ChartModel.SpreadAxisAt(k)` (tech-lead, start gate 2026-10-19). Round ticks; y
  axis 1.1 x max(tallest bar, the curve's peak) (DEC-73's rule, may rescale during playback). Below and
  Above as "◂ {n} below" / "above {n} ▸".
- At R = 1 no bars and no Below/Above counts are drawn (one value is not a spread; the main run's
  marker shows it); the curve, the marker and the caption stay, the y axis is 1.1 x the curve's peak,
  and the legend leaves out the bars entry (product-owner, start gate 2026-10-19, DEC-171).
- The main run's marker: a triangle at its `pi-hat` under the axis (clamped with a chevron when
  outside), flag bit 0, only at Prefix >= 1.
- Caption row: "{R} replicates at {k} points each" (k >= 1); "No points yet." at k = 0; "One replicate:
  the spread needs at least 2." at R = 1 and k >= 1.
- At k = 0 (Prefix 0, or Progress 0 when NotComputed) the axis is `[pi - 4, pi + 4]` (no scale yet),
  no bars, no curve, no marker.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape |
|---|---|
| `Lab07ChartModel` | as LAB05's *(Q-020)* (`From`, `Reusable`, `Copy`): `public const int DotLimit = 20_000` (the dots' cap and the raster's first point, read by `Lab07Raster`), `AxesFor(parameters)`, static `SpreadAxisAt(int k)` (the spread x axis; task 6), `SvgDotScale = 1000`, `SvgMaxPoints = 201` and static `SvgPointIndices(count, max)` (the SVG stand-in, DEC-172, DEC-173), `Update(snapshot, parameters, ILab07Computation, Lab07Axes, Lab07Raster)`, the dots (read once per new point within `PointReadsPerFrame` and cached per seed, at most 20 000), the raster cells, the trace grid, the band, the spread bars, curve and marker, captions, `NotComputed` (NoData), `Pack`/`Unpack` into layout v8 kind 7 with reused buffers |
| `Lab07Raster` | above |
| `Lab07Controls` | the control table (DEC-167): `n` on the 1-2-5 ladder 1 .. 1 000 000 and `reps` on the 1-2-5 ladder 1 .. 1 000, every curated value and every N\* probe a rung; `est` a two-way segmented control; static range labels; `ProductStop` |
| `Lab07Session` | per the contract above |
| `Lab07StageFrame` | per the contract above |
| `Lab07ReadoutRoll` | the readouts from the shown snapshot (DEC-158, DEC-167) with DEC-45 marks; `PhoneStrip` as Lab05ReadoutRoll's |
| `Lab07LinkNotices` | as `Lab05LinkNotices`, with the dropped-`reps` and dropped-`n` notices |

### Behaviour rules

1. **Fill** (R2). `policy.Plan(..., itemsPerUnit: R)`, `FillPolicy` unchanged. The estimator switch
   keeps Ready and fills nothing; n and reps drags, typed sizes, playback, Step and the scrubber hold
   (DEC-46). No continuous model drag exists, so DEC-44's preview never shows.
2. **Caps** in `Lab07Session`, confirmed by the profile task: `HoldItemsPerFrame = 20_000` (LAB04's
   measured value; floor: the 1x advance at the default R, 1 000/s x 50 ms x R), `RefillItemsPerFrame =
   HoldItemsPerFrame`, `PreviewItemsPerFrame = 10_000` (never used: no preview path; kept for the base's
   contract), `PointReadsPerFrame = 6_000` (the dot cache and raster fold, above). A main-run point costs
   more than a replicate pair (Q-023 item 2), and fill planning counts both as one item. Task 12 reads
   the hold frames of `l7-seed-long` (R 5) and of a seed change at `n=100000&reps=1&t=100000` (R 1),
   each with its items per hold frame and the hold frame's .NET share. A hold frame above 33 ms is this
   rule's named residual (DEC-68: LAB05's 20 000-item hold frame measured about 52 ms at x6 including
   the fixed per-input cost, 05-BFF-Topology), not a lower cap. `ItemsPerUnit` becomes `R + 2`, by
   amendment (tech-lead), only when the R 1 hold frame's .NET time exceeds the R 5 one's at the same
   items per frame by more than max(10 %, 2 ms) (DEC-114's band). `R + 2` corrects the per-point price,
   not the fixed cost. At high speeds the playback outruns the fill and shows the hold:
   a named residual, accepted for release 1.0 by DEC-180, with the measured `l7-playback-16x-default`
   in DEC-68's list (DEC-167); if 4x at the default sizes holds - at x6, or on the ENG-60 laptop at x1 - that is a finding for the
   main agent, not a residual.
3. **Before live** (DEC-54): fill completely only when `N * R <= WorkWarningLevel`; above it the DEC-54
   state - the square's frame and curve with no dots or raster, the convergence axes, the pi line and
   the band with no trace, the spread axis at k with the curve and no bars or marker (the NoData flag),
   and `LabText.AboveLevelCaption` *(Q-019)* in the stage; empirical readouts "—" with the reason,
   theory shown; the above-level summary sentence. The level seam through the base; above-level tests
   inject a lower level.
4. **Panel** (DEC-167) with the product stop on n and reps (R5), the typed refusal with the product-limit
   message, and `LabWorkWarning` under Replicates R ("N × R = <total> points", DEC-49's format).
5. **Readouts** (DEC-158, DEC-167): hits shown under hit or miss only (the row is absent under mean
   value, its space not reserved); counters from the snapshot only (R3).
6. **Axes** (DEC-166): from parameters and k only; an n drag holds the convergence axis's end; on release
   a moved axis morphs; an estimator switch morphs data and the band; under reduced motion every change
   jumps.
7. **Layout** (DEC-165): the square is the stage; convergence and spread sit under it, side by side from
   768 px, stacked below; one legend after the charts (DEC-92). Below 768 px the square is never narrower than
   the plot area of the charts under it (DEC-165).
8. **Catalogue and shell** (DEC-169): `LabCatalogue.Built` gains LAB07 after LAB06 with its card text
   and hero query `v=1&s=3f9a01c2&reps=1` (the card draws only the main run's dots; DEC-56's preview
   state - the same main run as the default); the card preview plays once at 4x on hover or focus
   (DEC-33, DEC-118) and needs the main run's points only; `Featured` stays `Built.Take(3)`; the hero
   stays LAB01; the menu, `/labs` and About read the catalogue; About's roadmap moves up one stage, since
   every probability lab is then built: `AboutText.Next` takes the current `AfterThat` text
   ("quantitative finance, built on five papers ... with the fast Fourier transform."), `AfterThat`
   becomes "a Portfolio Lab for exploring long-term portfolios.", and `Later` and `LaterLabel` are
   removed - the About host tests change with it; the card strings live in
   `CatalogueText.Lab07Title`, `Lab07Question` and `Lab07Prerequisites`; `LabPreview` gains `case
   Lab07.Id` -> `Lab07Preview`.
9. **Determinism.** Browser readouts at three states equal the desktop .NET values exactly (Q-023: every
   LAB07 value is bit-exact) (manual check 2).
10. **Methodology** (DEC-34, DEC-170): the paragraphs in *Methodology copy*.

### LAB07 copy (Default, product-owner - DEC-168)

Held verbatim in `Text/Lab07Text` (and `Formulas.Lab07Theory`); typography as Q-017/Q-020 (" - " as the
prose dash; −, ×, ·, √, ≈, π, π̂; "95 %" spacing). UI strings say "replicates", never "runs", except
where a sentence speaks of one run. Sizes named in the copy are those of Q-023 R1's row for the initial
level 100 000; task 12 changes them with the row if the level moves.

- **Title** "Monte Carlo". **Description** "Estimate π from random points, watch the estimate settle,
  and see how a better estimator and more points shrink its error."
- **Header question** "How does randomness compute a deterministic number, and how accurate is it after
  N draws?"
- **What you see** "Each point is a pair of uniform random numbers (U₁, U₂) in the unit square. The large
  chart shows the points of the main run: under hit or miss, those inside the quarter circle in one
  colour and those outside in another, and past the first 20 000 a shaded density; under mean value,
  each point moved onto the curve √(1 − x²) at its own x. The convergence chart follows the main run's
  estimate π̂ as the points add up, on a log scale, inside the band π ± 1.96·√(v/k), where v is the
  variance per point and k the points so far. The spread chart shows the estimates of R independent
  replicates - the main run among them - at the same number of points, against the normal curve they
  approach. Next to the charts, each readout sits beside its theory."
- **Theory lead** "The quarter circle covers π/4 of the unit square. So the share of uniform points that
  land inside it estimates π/4, and four times that share estimates π. A second estimator uses only U₁:
  the average of 4·√(1 − U₁²) is also π, because the area under √(1 − x²) from 0 to 1 is π/4. Both are
  averages of independent values, so both settle on π, and their error shrinks like 1/√k."
- **Formulas** (`Formulas.Lab07Theory`, MathML): π̂ = 4·(hits/k) (hit or miss); π̂ = (1/k)·Σ 4·√(1 − U₁²)
  (mean value); E[π̂] = π; Var per point v = 16·(π/4)(1 − π/4) ≈ 2.697 (hit or miss), v = 32/3 − π² ≈
  0.797 (mean value); SE(π̂) = √(v/k).
- **Theory, variance reduction** "Both estimators use the same points, so switching between them changes
  only what is averaged. Hit or miss averages values that are either 0 or 4; mean value averages the
  height of the curve, which varies far less. Its variance per point is about 0.797 against 2.697, so
  its error is about 1.84 times smaller at the same k - as good as hit or miss with about 3.4 times as
  many points."
- **Theory, LAB07-4** "One run cannot show its own accuracy. The standard error √(v/k) says how far π̂
  typically lands from π across many runs; a single run can be lucky or unlucky. The spread chart
  repeats the experiment R times with independent points and shows where the estimates land: the
  accuracy is demonstrated by these replicates, not guaranteed for any single run."
- **Theory, rate** "Quadrupling the points halves the error: the standard error falls like 1/√k. A
  hundred times the points gives about one more correct digit. That slow rate is the price of an
  estimator that works the same way in any dimension."
- **Caveats** (one paragraph each):
  1. "The band π ± 1.96·√(v/k) is where about 95 % of runs lie at k points - not a guarantee for this run.
     Early on, a hit-or-miss estimate can only take values in steps of 4/k, so it jumps."
  2. "The square draws the first 20 000 points as dots - under hit or miss the rest as a shaded density,
     under mean value not at all; every count and estimate uses all the points."
  3. "Changing N keeps the points already drawn and adds or removes points at the end; changing R adds or
     removes whole replicates. The main run is replicate 1, and it is among the R replicates in the
     spread."
- **Presets** (labels only, DEC-156): `hit-or-miss` "Hit or miss", `mean-value` "Mean value",
  `few-points` "1 000 points", `many-points` "100 000 points, 1 replicate" (the label names the R of
  R1's row: "100 000 points, 2 replicates" at R 2).
- **Try this** (title - text), in DEC-157's order:
  - `try-switch-estimator` "Same points, smaller error" - "50 replicates of 2 000 points under hit or
    miss. Switch the estimator to mean value: every point moves onto the curve, the band narrows, and
    the spread of the 50 estimates becomes about 1.84 times narrower - with the same random numbers."
  - `try-four-times-n` "Four times the points" - "50 replicates of 500 points. Note the Spread readout,
    then set Points N to 2 000 and press Play: with four times the points the spread is about half as
    large - watch the spread chart's axis ticks close in and the band on the convergence chart narrow."
  - `try-one-run-vs-many` "One run can be lucky" - "100 replicates of 1 000 points. The main run's π̂
    (the triangle) is one of the 100 estimates in the spread; some land close to π and some far. The
    standard error describes the crowd, not any one run."
  - `try-first-points` "The first hundred points" - "100 points in each of 200 replicates. Scrub back to
    the start and step through: under hit or miss π̂ moves in steps of 4/k and can start far from π; the
    trace enters the band as k grows."
  - `try-long-run` "One long run" - "One run of 100 000 points. The trace settles towards π inside a
    narrowing band, the error shrinks like 1/√k, and the square fills into a density. With one replicate
    the spread chart has nothing to compare."
- **Labels** "Points N", "Estimator" ("Hit or miss", "Mean value"), "Replicates R" (tooltip "Independent
  runs of the same experiment; the main run is replicate 1."; that hint line, `data-replicates-hint`, gets an id
  and is in the `aria-describedby` of both Replicates R inputs through a new optional `DescribedBy` parameter on
  the shared `LabSlider`, default none, LAB01-LAB06 unchanged - UX-2); rejected-key labels as LAB03's
  `RejectedKeyLabel`; the product-limit messages LAB03's, with `Lab07.WorkLimit` *(Q-023)*.
- **Readouts** (name - tooltip):
  - "Points", written "1 200 / 20 000 points" ("1 / 1 point") - "Points of the main run so far, out of N.
    Every count and estimate uses all of them."
  - "Hits" (hit or miss only), written "943 / 1 200 inside", one line - "Points of the main run inside
    the quarter circle."
  - "Estimate π̂" against "π" - "The main run's estimate of π from its points so far." / "π, the number
    being estimated."
  - "Error |π̂ − π|" against "Standard error √(v/k)" - "How far this run's estimate is from π." / "How far
    estimates typically land from π at k points, across many runs."
  - "Spread over R replicates" against "√(v/k)" - "The standard deviation of the R replicates' estimates
    at k points." / "The standard error the spread should be close to."
  - The Points readout's k and every theory value (the standard error √(v/k) and the spread's √(v/k),
    the selected estimator's `Theory.StandardErrorAt(Progress)` - never `snapshot.StandardError`, which
    is at `Prefix`) are taken at the snapshot's `Progress`. The empirical values are taken at its
    `Prefix`: π̂, the error, the spread over R replicates, and the hits line, written `{Hits} / {Points}
    inside` with both numbers at `Prefix` so it agrees with π̂ = 4 Hits / Points. In a provisional
    snapshot those carry DEC-45's mark and the theory and Points never do (LAB02's rule,
    `Lab02ReadoutRoll.TargetOf`; LAB06's, Q-022; tech-lead, start gate 2026-10-19). Above the level the
    theory is at the progress.
- **Undefined** "Needs at least 1 point."; "Needs at least 2 replicates." (spread at R = 1). Mapped by
  `Lab07Text.Undefined(UndefinedReason)` as `Lab05Text.Undefined` maps its own:
  `NeedsAtLeastObservations(1)` -> "Needs at least 1 point.", `NeedsAtLeastObservations(2)` -> "Needs
  at least 2 replicates."; never `LabText.ForUndefined`. At k = 0 and R = 1 the spread readout shows
  "Needs at least 1 point." (the engine returns needing-1 for every estimate at k = 0). Above the
  level DEC-54's shared strings through `LabText` *(Q-019)*, unchanged: the readouts' reason "Too many
  draws to compute in advance." (a point is a pair of draws; the summary names points) and the caption
  on the stage only (product-owner, start gate 2026-10-19).
- **Stage tag** "Updating…". **Work warning** "N × R = <total> points".
- **Phone strip** (under 768 px): "Points" k / N; then "π̂ | π"; then "Spread | √(v/k)".
- **Live announcement** (final values; template "{k} / {N} points. {hits} / {k} inside. Estimate π̂ …";
  the hits sentence only under hit or miss): "20 000 / 20 000 points. 15 742 / 20 000 inside. Estimate
  π̂ 3.148, π 3.142. Error 0.006807, standard error 0.01161. Spread over 5 replicates 0.009527, √(v/k)
  0.01161." (the default seed's values, filled by task 13 from the page and desktop .NET.) At R = 1 and
  k >= 1 the spread sentence is "Spread over 1 replicate: needs at least 2 replicates. √(v/k) {se}."; k = 0
  and above the level unchanged (product-owner, UX-1).
- **Summary** (`#lab07-summary`, A11Y-04):
  - k >= 1: "{k} / {N} points of the main run, estimating π by {hit or miss | mean value}: π̂ = {pihat},
    {error} from π, with standard error {se}. The convergence of π̂ on a log scale inside the band π ±
    1.96·√(v/k), and the estimates of {R} replicates at {k} points each, with standard deviation {sd}."
  - R = 1 and k >= 1: "{k} / {N} points of the main run, estimating π by {estimator}: π̂ = {pihat}, {error}
    from π, with standard error {se}. The convergence of π̂ on a log scale inside the band π ± 1.96·√(v/k),
    and the normal curve of the spread at {k} points; one replicate: the spread needs at least 2."
    (product-owner, UX-1, DEC-171)
  - k = 0: "No points yet: 0 / {N} points, estimating π by {estimator} over {R} replicates."
  - Above the level, before the first complete live frame: "Too many points to compute in advance: {k} /
    {N} points in each of {R} replicates are computed in your browser. Below: the quarter circle, the
    line π with its band, and the normal curve of the spread." (DEC-94)
- **One point** at k = 1 "point" is singular wherever "at {k} points each" / "at {k} points" appears (the
  summaries, the spread caption "{R} replicates at 1 point each"); the fractions "{k} / {N} points" stay
  plural (product-owner, UX-1).
- **Accessible names** stage "Points of the main run on the unit square, with the quarter circle"; the
  convergence "Estimate of π after each number of points, on a log scale, with the band π ± 1.96·√(v/k)";
  the spread "Estimates of π from R replicates at the current number of points"; canvas "Points, the
  convergence of the estimate and the spread of runs".
- **Legend** (one, three groups): "Square": "Point inside the quarter circle (filled)", "Point outside
  the quarter circle (filled)", "Density of points after the first 20 000 (shaded)", "Quarter circle x² +
  y² = 1 (dashed)", "Point moved onto the curve √(1 − x²) (mean value)"; "Convergence": "Estimate π̂ of
  the main run (line)", "π (dashed)", "Band π ± 1.96·√(v/k) (shaded)"; "Spread": "Estimates of R
  replicates (bars)", "Normal curve N(π, v/k) (dashed)", "The main run's estimate (triangle)".
- **Axes and headings** square x "U₁", y "U₂" (hit or miss) / "Height √(1 − U₁²)" (mean value);
  convergence x "Points k (log)", y "π̂"; spread x "π̂", y "Density"; headings "Convergence", "Spread of
  replicates".
- **Canvas words** (data attributes): "π", "{n} below" / "above {n}", the square captions, the spread
  captions.
- **Card** question "How does randomness compute a deterministic number, and how accurate is it after N
  draws?" (the full header question, DEC-91, DEC-122); "Prerequisites: high-school algebra; the Law of
  large numbers lab helps · About 10 min".

Doc 04's LAB07 section gains the pointer line to this copy (a task).

### Methodology copy (Default, product-owner - DEC-170)

Verbatim in `Text/MethodologyText`; constants use `Lab07.Id`, `Lab07.PointStreamName` and
`Lab07.ReplicateStreamName`:

- (a) `StreamsLab07`, after `StreamsLab06` *(Q-022)*: "In Monte Carlo the main run is replicate 1: its
  point i, numbered from 0, takes the first two uniforms of the stream (\"lab07\", \"points\", i) as U₁
  and U₂. Each further replicate r, from 2, has a generator of its own on the stream (\"lab07\",
  \"reps\", r − 1), and its point i is that generator's (2i + 1)th and (2i + 2)th uniforms. Growing N
  adds points at the end of every replicate; adding replicates adds new streams."
- (b) `MonteCarlo`, after `RandomWalks` *(Q-022)*: "Monte Carlo computes both estimators from the
  same points in one pass. A point is inside the quarter circle when U₁·U₁ + U₂·U₂ ≤ 1, computed as two
  products and a sum each rounded to 64 bits, never fused, so every device counts the same hits. The
  mean value is the average of 4·√(1 − U₁²). Square roots, sums and quotients are correctly rounded, so
  every estimate is identical on every device. The square's density counts the points after the first
  20 000 in a 100 × 100 grid; it is drawn only and never enters a statistic."

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab07.WorkWarningLevel`'s value (R1)
and its test, and, by Q-023 R1, the default `reps` and the curated sizes - the row of R1's table for the
level found (product-owner), applied as a spec commit before the task that changes them:

| Level | Default (n 20 000) reps | switch-estimator (n 2 000) reps | four-times-n (n 500 -> 2 000) reps | one-run-vs-many (n 1 000) reps | first-points (n 100) reps | many-points (n 100 000) reps | try-long-run n (reps 1) |
|---|---|---|---|---|---|---|---|
| 100 000 (initial) | 5 | 50 | 50 | 100 | 200 | 1 | 100 000 |
| 200 000 | 10 | 100 | 100 | 200 | 200 | 2 | 200 000 |
| 500 000 | 20 | 200 | 200 | 200 | 200 | 5 | 500 000 |
| 1 000 000 | 50 | 200 | 200 | 200 | 200 | 10 | 1 000 000 |

Every copy line that names a size takes the row's numbers. Host tests build any above-level query from
`Lab07.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsEight                                                   (renamed from Version_IsSeven)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 7)

Lab01ChartModelTests .. Lab06ChartModelTests
- (changed) the round-trip tests assert version 8; kinds 0-6 keep their indices

Lab07ControlsTests
- ControlSpec_EveryLab07Parameter_HasOne
- Ladder_PointsHoldsCuratedAndProbeValues                           (100, 200, 500, 1 000, 2 000, 5 000, 20 000, 100 000, 200 000, 500 000, 1 000 000)
- Ladder_ReplicatesHoldsCuratedValues                               (1, 2, 5, 10, 20, 50, 100, 200, 1 000)
- Estimator_IsTwoWaySegmented
- ProductStop_StopsAtEffectiveMax                                   (R5)
- RangeLabels_AreStatic

Lab07SessionTests
- FromLink_OpensParsedState
- FromLink_InvalidKey_OpensDefaultWithNotice
- FromLink_OverProductLimit_DropsRepsWithNotice
- FromLink_PointsAloneAtTheMaximum_IsKeptWithoutNotice                (n=1000000 alone: 1 000 000 x the default 5 = 5 000 000, at the limit; Q-023's lone-n note, *Open questions* 15 there: if R1's retune raises the default reps above 5, `FromLink_OverProductLimitWithoutReps_DropsNWithNotice` returns in its place)
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54; injected level, small sizes)
- Open_AboveLevel_DoesNotFillSynchronously                          (injected level)
- Reopen_AboveLevel_DoesNotFillSynchronously
- Reopen_KeepsInjectedLevel
- HasResult_FalseUntilFirstCompleteFrame
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState
- EstimatorSwitch_KeepsReadyFillsNothingAndMorphs                   (R2)
- PointsDrag_HoldsTheConvergenceAxis                                (OnHeldDragStarting)
- PointsDragEnd_AsksForMorphWhenAxisMoved
- Reopen_ClearsHeldAxes
- PointsDrag_Holds_UpdatesPerReadyRung                              (DEC-46)
- ReplicatesDrag_Holds
- ReplicatesChange_Grows
- SeedChange_CrossFadesAndKeepsProgress                             (ENG-15)
- PointsChange_ClampsProgress                                       (ENG-13)
- Playback_OneX_AddsAThousandPointsPerSecond
- Step_AddsOnePoint
- Preset_SetsOnlyItsValuesKeepsSeedAndProgress                      (DEC-156)
- TryThis_End_SetsProgressToNewPoints                               (DEC-157)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid
- ProductLimit_TypedValueRefusedWithProductLimitMessage             (R5)
- StopAt_PointsAndReplicates_StopAtEffectiveMax                     (R5)
- WorkWarning_AboveLevel_IsShown                                    (injected level)
- WorkWarning_AtOrBelowLevel_IsHidden
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteMonteCarloLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                   (ENG-04)
- ItemsPerPoint_IsReplicates                                        (R2)
- Caps_HoldAtLeastOneXAdvanceAtDefaultReplicates                    (floor 1 000/s x 50 ms x the default reps of `Lab07.Definition`, not a literal)

Lab07StageFrameTests
- Step_UsesLab07Caps
- Step_PassesReplicatesAsItemsPerUnit
- Step_PointsDrag_BuildsWithTheHeldAxes
- Step_EstimatorSwitch_DrawsWithMorph
- Step_Hold_KeepsPendingTransition
- Step_PointReadsBehind_ShowsUpdatingTag
- Step_PointReadsBehind_KeepsRunningUntilCaughtUp
- Step_SeedChangeAfterFill_HoldsThenCrossFadesOnce
- Step_SeedChange_CatchUpPastHoldLimit_DrawsWhatItHasWithUpdating
- Step_SeedChange_ReducedMotion_HoldsThenDrawsWithoutTransition
- Step_SeedChange_HoldClockContinuesFromFillHold
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph              (DEC-54)

Lab07RasterTests
- Advance_CountsHitsAndMissesPerCellFromDotLimit
- Advance_Forward_FoldsOnlyNewPoints
- Advance_Backward_RestartsFromCheckpointEqualToFresh
- Advance_SeedChange_RestartsFromEmptyEqualToFresh
- Advance_PointsChange_KeepsGrids
- Advance_SharedPointBudget_DotsFirstThenRasterReportsBehind
- Advance_BelowDotLimit_IsEmpty
- Cells_AreRowMajorFromTopLeft

Lab07ChartModelTests
- Dots_AreFirstMinKAndDotLimitMainRunPoints                         (R6)
- Dots_HitOrMiss_AtU1U2ColouredByHitFlag                            (R3)
- Dots_MeanValue_AtU1AndHeight
- Raster_PackedPastDotLimitUnderBothEstimators_AlphaOneOnlyUnderHitOrMiss
- Raster_MaxCountIsLargestCellTotal
- SquareCaption_PastDotLimit_NamesShownAndK                         (DS-14; empty at or below 20 000)
- Trace_IsRunningEstimateOnTheLogGrid
- Trace_AtPrefixZero_IsEmpty
- ConvergenceAxis_IsOneToMaxOfNAndTen
- ConvergenceY_IsPiPlusMinusOne
- Band_IsPiPlusMinusOnePointNineSixRootVOverK_PackedOnTheLogGrid
- SpreadBars_AreTEdgesMappedByPiAndSpreadScale                      (R4)
- SpreadAxis_FollowsPrefix_HitScaleForBothEstimators
- SpreadAxis_Provisional_MatchesBarsCurveAndCaptionAtPrefix
- SpreadAxis_NotComputed_FollowsProgress
- SpreadAxis_AtZero_IsPiPlusMinusFour
- SpreadCurve_IsNormalWithSelectedVariance
- SpreadCounters_AreBelowAndAbove
- MainMarker_IsMainRunEstimate_ClampedWithChevronOutside
- SpreadCaption_OneReplicate_NeedsTwo
- Spread_OneReplicate_NoBarsCurveAndMarkerOnly                      (DEC-171; zero bars, no Below/Above, curve and marker drawn, YMax = 1.1 x the curve's peak)
- Update_WithHeldAxes_PacksThem
- AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData                (DEC-54)
- NotComputed_AtProgressAboveZero_HasNoDotsTraceBarsOrMarker        (NoData)
- Update_CopiesValues_HeldViewNeverReadsTheRun
- Pack_RoundTripsThroughLayoutV8KindMonteCarlo
- Pack_GeometryHeaderIsFourteenLong
- Pack_EstimatorSwitch_KeepsDotRasterTraceAndBarCounts               (sameShape)
- Compact_DrawsSquareCircleAndDotsOnly                               (DEC-169; the square's side h is the card box height and its x = (width - h)/2)
- Pack_ReusedBuffers_AllocateNothingPerFrame
- SvgPointIndices_AtOrBelowMax_ReturnsEveryIndex                     (DEC-173)
- SvgPointIndices_AboveMax_ReturnsAtMostMaxKeepingFirstAndLast
- SvgPointIndices_AboveMax_StepIsCeilOfGridOverMax
- SvgDotUnits_AreWholeThousandthsOfTheSide                           (DEC-172)

Lab07ReadoutRollTests
- Readouts_HitsOnlyUnderHitOrMiss                                   (DEC-158)
- Readouts_CountersFromSnapshotOnly                                 (R3, LAB07-2)
- Readouts_AtZeroPoints_UndefinedNeedingOne                         (LAB07-1)
- Readouts_OneReplicate_SpreadNeedsTwo                              (at k >= 1)
- Readouts_AtZeroPointsOneReplicate_SpreadNeedsOnePoint
- Readouts_StandardErrorIsTheorySelectedEstimator                   (at `Progress`)
- Readouts_Provisional_TheoryAndPointsAtProgress
- Readouts_Provisional_HitsLineAtPrefix
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- PhoneStrip_IsPointsEstimateSpread

Lab07LinkNoticesTests
- RejectedEstimator_NamesEstimatorLabel
- DroppedReps_OverProductLimit_NamesReplicatesLabel
- DroppedN_OverProductLimit_NamesPointsLabel

Lab07TextTests
- Undefined_NeedsOnePointAndTwoReplicates_AreVerbatim
- ProductLimitMessage_NamesTheOtherSizeAndTheMaximum
- WorkWarning_UsesTimesSignAndReadsPoints
- TryThisAndPresets_PromiseNoExactOutcome
- Explanation_SpreadIsDemonstratedByReplicatesNotGuaranteed         (LAB07-4)
- Summary_HitOrMissMeanValueAndZeroVariants
- Summary_AboveLevel_NamesProgressAndComputedInBrowser
- Announcement_NamesEveryPairWithItsTheory

MethodologyTextTests
- Lab07_BothParagraphs_AreVerbatim                                  (DEC-170)

LabCatalogueTests
- Built_HasLab01ToLab07InOrder                                      (DEC-169; renamed from Built_HasLab01ToLab06InOrder)
- Lab07_HasPrerequisitesMinutesAndQuestion
- Lab07_HeroQueryWork_IsAtMostTheWorkWarningLevel                   (DEC-56)
- Featured_IsStillLab01ToLab03                                      (existing)
- Hero_IsStillLab01                                                 (existing)

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab07_WorkWarningLevel_IsNStarValue                               (R1; new)
- (changed) `Defaults_Lab07_AreTheTableDefaults` and the Lab07 rows of `LabLinkParseTests` and `PresetTests` take the measured level and R1's row

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab07)
- Get_MonteCarlo_RendersTitleExplanationAndFormulasOnTheServer
- Get_MonteCarlo_PrerendersTheIslandAsWebAssemblyComponent
- Get_MonteCarlo_PrerendersControlsDisabled
- Get_MonteCarlo_WithQuery_PrerendersThatState
- Get_MonteCarlo_InvalidQuery_PrerendersTheNotice
- Get_MonteCarlo_OverTheProductLimit_PrerendersRepsNotice
- Get_MonteCarlo_HasNoscriptNotice
- Get_MonteCarlo_PrerendersSquareConvergenceAndSpread               (trace <= 201 points)
- Get_MonteCarlo_PrerendersDotsColouredByHit                        (n=500&reps=2&t=500: M subpaths of data-dots-hit + data-dots-miss = 500, hit subpaths = the Hits readout, each path its role's stroke class)
- Get_MonteCarlo_PastDotLimit_PrerendersRasterAsCells                (n=40000&reps=1&t=40000: exactly 2 000 dot subpaths, 0 < rects <= 625, and 40 000 <= `Lab07.WorkWarningLevel`)
- Get_MonteCarlo_PastDotLimit_StandInSvgIsAtMost512KB               (DEC-172; n=40000&reps=1&t=40000: the square, convergence and spread `<svg>`s <= 512 * 1024 UTF-8 bytes, trace points <= SvgMaxPoints)
- Get_MonteCarlo_MeanValue_PrerendersDotsOnTheCurve                 (one data-dots path; every (x, y) has y = round(1000 (1 - sqrt(1 - (x/1000)^2))) +- 1)
- Get_MonteCarlo_DefaultQuery_HasNoWorkWarning
- Get_MonteCarlo_AboveWarningLevel_PrerendersWorkWarning
- Get_MonteCarlo_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts
- Get_MonteCarlo_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                (existing, now covers the route)
- Get_Labs_ListsLab07CardAfterLab06WithMetaLine                     (DEC-169)
- Get_Labs_Lab07CardPreview_PrerendersCompletedSquareSvg            (DEC-169; the square's frame is as wide as tall and centred in the card's SVG)
- Get_Labs_Lab07CardPreview_SvgIsAtMost128KB                        (DEC-172; <= 128 * 1024 bytes and exactly 2 000 `M` subpaths across the dot paths)
- Get_AnyPage_LabsMenuListsLab07                                    (renamed from Get_AnyPage_LabsMenuListsLab06)
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                    (changed: seven links ending /labs/monte-carlo, 'Random walks, Monte Carlo.'; Next starts with 'quantitative finance, built on five papers')
- Get_About_RendersRoadmapAnchorAndCredits                          (changed: labels Available now, Next, After that; no Later)
- Get_Home_FeaturesThreeLabsWithoutLab07AndHeroStaysLab01           (renamed from Get_Home_FeaturesThreeLabsWithoutLab06AndHeroStaysLab01; also asserts no /labs/monte-carlo link)
- Get_Methodology_HasLab07StreamsAndHitTest                         (rule 10)
```

**The SVG prerender** (tech-lead's review; DEC-172, DEC-173): bounded by construction - at most
2 000 dots (the first 2 000 of the shown k) as zero-length subpaths in two `<path>`s and 625 `rect`s
(one per non-empty cell of a 25 x 25 grid summed from the 100 x 100 one), the trace and the band at
most 201 points, 40 bars and a 101-point curve; asserted by count and by bytes (128 KB card, 512 KB
stage); the live island replaces it with the canvas.

**Test sizes** (the user's rule, 2026-10-19; tech-lead's review): unit tests use `n <= 2 000`, `reps <=
20`, except the dot-limit and raster tests at `reps` 1 and `n <= 50 000` (at most 50 000 pairs plus
50 000 point reads); the host tests use small states and the one state `n=40000&reps=1&t=40000`.

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium, enforced CSP: no console error or violation; the square with dots and,
   past 20 000, the raster under the dots; the estimator switch sliding the dots onto the curve and
   back, the raster fading; the trace on the log axis inside the band; the spread's axis tightening as
   k grows; the bars narrowing on the estimator switch; the small pair side by side and stacked at 320,
   375, 767, 768, 1200 and 1440 px; the product stop on both sliders and the typed refusal; presets, Try
   this, playback, Share; both themes, reduced motion; the card preview (plays once at 4x on hover or
   focus), About's roadmap, the menu, the home unchanged; LAB05 and LAB06 unchanged after the layout
   bump (briefly); an above-level link with t > 0 drawing no dots, trace, bars or marker (NoData); in
   Chromium, the stand-in's dots match the canvas dots in size and colour at the hand-off (DEC-172).
2. **Determinism** - browser readouts at three states (`t=20000` at the defaults; `try-switch-estimator`
   switched to mean value; `n=1000000&reps=1&t=1000000`) equal to desktop .NET values exactly; the
   default state's spread value fills the announcement example's {sd}, and its hits, π̂ and error fill
   the example's.
3. **Performance** (R1) - `measure.mjs` gains `PAGE07` and `l7-` cases; uninstrumented Release,
   Production, x6, median of 3, no reruns of a noisy run. A query without `t` opens at progress 0, so
   every case sets `t` (tech-lead):

   | Case | Setup | Gate |
   |---|---|---|
   | `l7-switch-estimator-default` | `t=20000`; the morph frames | p95 <= 70.3 ms; a miss is DEC-68's residual |
   | `l7-drag-n-max` | n 1 000 -> 5 000 at R 1 000, held | p95 <= 82.1; a miss is DEC-68's residual |
   | `l7-playback-1x-default` | | p95 <= 33 ms |
   | `l7-playback-16x-default` | | reported, with the items per hold frame and the hold frame's .NET share; a hold frame above 33 ms is rule 2's named residual, not a lower cap |
   | `l7-scrub-back-long` | `n=1000000&reps=1`, t 1 000 000 -> 100 000 | reported against 100 ms (ENG-62); the raster rebuild |
   | `l7-seed-default` | `t=20000`, `kind: 'hold'` | `later`, against the same session's `l5-seed-default` |
   | `l7-seed-long` | `n=1000000&reps=5&t=1000000` | R1's check: within 500 ms of the input (ENG-61), else a finding |
   | `l7-reopen-default` | default to default with `s=7`, at t = N | <= 1 100 ms to final draw, <= 950 ms longest task; the fallback below |

   The reopen gate (tech-lead, start gate 2026-10-20): no client cut up front. If `l7-reopen-default`
   misses, the pre-agreed fallback (DEC-152's form, product-owner) is applied in task 12 and re-measured
   once: `Lab07ChartModel.StandInMaxDots(bool interactive, bool compact)` - 2 000 for the server
   prerender and the card, 500 in the browser's render, and in the browser's render no raster cells
   (unit test `StandInMaxDots_Server2000_Client500_Card2000`); a further miss is a finding for the main
   agent. Task 12 records the reopen verdict with `l5-reopen-default` in the same session as the
   control (as Q-022 *Results* 3).

   N\* (R1, tech-lead): a `reps` flick from 1 to 1 000 at t = N (an `n` flick fills nothing in LAB07),
   from the query `n=<P/1000>&reps=1&t=<P/1000>`, read from the last input to the final draw (Q-017's
   decision), pass at <= 500 ms; probes 200 000 (n 200); on a pass 500 000 (n 500), then 1 000 000 (n
   1 000); on a fail 100 000 (n 100); at most three probes, 3 repeats; `Lab07.WorkWarningLevel` = the
   largest passing probe; a failure at 100 000 is a finding for the main agent. Then Q-023 R1's row for
   the level found is applied (a spec commit). The hold is also read at the `try-long-run` state (a seed
   change at `n=<level>&reps=1&t=<level>`); on a miss `try-long-run`'s n and `many-points` at R 1 go down
   one 1-2-5 rung, recorded as an amendment (product-owner).
4. **Memory** (x1, one repeat each) - `l7-memory-default` (`t=20000`) and `l7-memory-growth` (n 5 000 at
   R 1 000, then R 5 and n 1 000 000, each state filled to t = N - the two-step growth Q-020 adds to
   `measure.mjs`): JS heap plus .NET linear memory at most 256 MB (ENG-65).

   Budget: 24 gate runs + up to 9 N\* runs + 2 memory runs + the two hold readings, about 37 runs,
   about 30 min plus one publish, under 1 h (the user's short-perf rule).

**Results** (2026-10-20).

1. **Browsers** (task 13): pass in Chrome 155.0.8059.84 and Edge 155.0.4283.62, a Release publish in
   Production with the CSP enforced - 39 steps each, no console error, violation or HTTP status >= 400;
   the square's dots and, past 20 000, the raster; the estimator switch's slide and fade; the trace inside
   its band; the spread axis tightening with k; no sideways scroll at the six widths; the product stops,
   the typed refusal, the work warning, presets, Try this, Play, Step, Share; dark theme and reduced motion;
   the card 7th after Random walks, menu and About (no Later), home unchanged; LAB05 and LAB06 after the
   layout bump; the above-level link without script NoData with the DEC-54 caption. Start-gate additions:
   the stand-in's dots match the canvas dots in size and colour at the hand-off; R = 1 no bars (DEC-171);
   the label backings; the card square centred. Firefox not installed, not checked.
2. **Determinism** (task 13): pass - at the defaults (t = 20 000), `try-switch-estimator` switched to mean
   value and `n=1000000&reps=1&t=1000000` the readouts are identical across loads and both browsers and
   equal desktop .NET's `Lab07Run` snapshot at the shown precision; canvas pixels (SHA-256) identical.
3. **Performance** (task 12, x6, 3 repeats, Release): N\* = 100 000 (reps flick: 200 000 632.2 ms miss,
   100 000 458.4 ms pass); the level unchanged. Gates: `l7-switch-estimator-default` p95 217.0 ms and
   `l7-drag-n-max` 130.1 ms (DEC-68's residual); `l7-playback-1x-default` p95 48.1 ms (p50 18; DEC-176);
   `l7-playback-16x-default` p95 80.0 ms, about 2 857 items per hold frame, .NET 29.3 % (rule 2's residual);
   `l7-seed-default` later 175.6 ms vs the same session's `l5-seed-default` 66.3 (reported);
   `l7-seed-long` 23 808 ms, 415 frames at 12 019 items per hold frame (DEC-174); the try-long-run state's
   seed change 2 268.7 ms (DEC-175); `l7-scrub-back-long` 424.6 ms from the last input (about 335 ms of it
   the input's own dispatch), release to final 87.8-90.3 ms in one frame (the raster's checkpoint rebuild
   meets ENG-62's 100 ms; the case needed `fromEnd`); R = 1 hold frame p50 about 88 ms, .NET 51.2 %, bound by
   point reads (rule 2's residual); the `R + 2` test not decidable, `ItemsPerUnit` stays R. Reopen: 1 253.3
   / 823.7 ms first; the StandInMaxDots fallback gained nothing (1 255.2 / 830.8) and was reverted; after the
   warm-model hand-over 1 038.8 / 849.5 ms (gate 1 100 / 950) - pass, the same session's
   `l5-reopen-default` control 942.4 / 820.0 (slower than its reference, so the pass stands).
   Server prerender fold: `t=100000` 6.3-6.8 ms vs `t=0` 3.1-4.7 ms (reported).
4. **Memory** (task 12, x1): `l7-memory-default` 52.7 MB, `l7-memory-growth` 122.4 MB - pass. SVG stand-in:
   the card `<svg>` 20 727 B (128 KB), the stage at the past-dot-limit state about 82 KB (512 KB) - pass.

## Architecture docs at merge

- `05-BFF-Topology.md`: *The LAB07 page* (path, island on Q-019's base, the three charts, the raster
  and its checkpoints, the shared point-read budget, the estimator morph, the product stop, the SVG
  stand-in of DEC-172 and DEC-173: two dot paths in thousandths under a transform, unit cell rects,
  the 201-point trace and band, the 128 KB and 512 KB budgets), layout table version 8 and kind 7;
  *Current state* with LAB07's results and residuals.
- `01-Solution-Structure.md`: Quant.Web's `Labs/Lab07/`.
- `08-Testing-Strategy.md`: the `l7-` cases and the `reps`-flick N\* probes.
- Product spec: doc 04's LAB07 pointer line to this spec's copy; `07-decisions.md` DEC-165..176.
- `05-BFF-Topology.md`'s typography (**Fonts**): Greek, subscripts and √ render in the fallback face (the
  self-hosted Manrope subsets cover Latin and Cyrillic only; review UI-2).

## Plan

Inside out, as Q-020, on Q-019's base: the start gate first (spec commits: the *(Q-019)*, *(Q-020)* and
*(Q-023)* members re-checked against `main` on 2026-10-19, the *(Q-022)* members and the v8/kind-7 free
pair on 2026-10-20; the advisors' reviews taken and drift fixed), then the layout table with the module's tween, and the text, controls and computation
seam; then the raster, the session and the readout roll; the chart model; the frame; the components,
island, page and the module's kind-7 drawing; the catalogue and shell, and the measurement script; the
profile; the manual checks. No `*.Sdk`, endpoint, migration or deployment order.

- **Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts only
  when the user says so (Q-019, Q-020, Q-022 and Q-023 are merged).** The branch is rebased onto
  `main` (2026-10-20).
- **One-way door**: the public path `/labs/monte-carlo` (task 9).
- **Shared files.** `StageLayout.cs` and the LAB01-LAB06 chart-model test literals: task 2.
  `lab-stage.js`: tasks 2 (constants, `sameShape`/`betweenMonteCarlo`) and 9 (kind-7 drawing), in that
  order. `Text/Lab07Text.cs`, `Formulas`, `MethodologyText`, `CatalogueText`: task 3. `LabCatalogue.cs`,
  `LabPreview.razor`, `AboutText.cs`, `About.razor` (it renders `AboutText.LaterLabel`/`Later`),
  `Methodology.razor` and the shell host tests: task 10.
  `measure.mjs` and the perf README: task 11. `Lab07.cs` (the level, and by R1 the default and curated
  sizes) and `LabDefinitionTests.cs`: task 12.
- **Test sizes**: the user's rule as *Acceptance* states it - `n <= 2 000`, `reps <= 20`, except the
  dot-limit and raster tests (`reps` 1, `n <= 50 000`) and the one prerender state; a task runs its own
  test project while working, and the solution build and tests once before its commit.
- **Waves**: {1} -> {2, 3} -> {4, 5, 7} -> {6} -> {8} -> {9} -> {10, 11} -> {12} -> {13}.

## Tasks

- [x] 1. Start gate (a spec commit, no code): the *(Q-019)* and *(Q-020)* members (`LabSession`'s
  hooks, `LabStageFrame.BuildHeldIfNotLive`, `ILabChartModel`, `LabControlTable.ProductStop`,
  `LabText.AboveLevel*`, `measureSmallPair`) were re-checked on `main` on 2026-10-19 (*Open questions*
  16), and the *(Q-023)* members - `Lab07Run`
  (`Unfilled`, `Snapshot`, `Provisional`, `Point`, `RunningEstimate`), `Lab07Snapshot` (`Points`, `Hits`,
  `Estimate`, `AbsoluteError`, `StandardError`, `ReplicateMean`, `ReplicateStandardDeviation`,
  `SpreadScale`, `Spread`, `Prefix`), `Lab07Theory` (`HitVariance`, `VariancePerPoint`,
  `StandardErrorAt`), `Lab07Point`, `Lab07.Slug`, `Lab07.WorkLimit`, the other `Lab07.*` members and
  the stream-name constants - re-checked on `main` on 2026-10-19 after Q-023 merged in PR 143 (*Open
  questions* 17); after Q-022 merged in PR 147 the branch was rebased onto `main` and the *(Q-022)*
  members - `StreamsLab06` and `RandomWalks` - re-checked on 2026-10-20, and layout version 8 and kind
  7 confirmed the next free pair (`StageLayout.Version` 7, `KindWalks` 6); drift recorded as spec
  amendments (*Open questions* 18). All checks done (the advisor reviews applied, *Open questions*
  14, 15, 16, 17 and 18). No tests
  (documentation). - Depends on: none
- [x] 2. Layout table version 8 and `KindMonteCarlo`: `StageLayout` (Version 8, `KindMonteCarlo` = 7,
  the kind-7 indices, `MonteCarloGeometryHeaderLength` = 14), `lab-stage.js`'s tables and version,
  `sameShape`'s `KindMonteCarlo` branch and `betweenMonteCarlo`, the version literals in the LAB01-LAB06
  chart-model tests. `lab-stage.js`: `KindMonteCarlo` added to the frame kind check (`drawFrame`'s
  whitelist), `between`, `measure` (including the compact early return) and the draw switch. Tests: `Version_IsEight`, the changed round-trip literals. - Depends on: 1
- [x] 3. `Text/Lab07Text` (the *LAB07 copy* and canvas words, verbatim), `Formulas.Lab07Theory`,
  `CatalogueText.Lab07*`, `MethodologyText` (a) and (b), `Lab07Controls` (the ladders over a private
  `LabControlTable`), `Lab07LinkNotices`, `ILab07Computation`, `Lab07RunComputation`, `Lab07Result`,
  `Lab07Axes`, and `Lab07ChartModel.cs` with `DotLimit` and the static `AxesFor` only (task 6 completes
  the file). Tests: `ControlSpec_EveryLab07Parameter_HasOne`, `ConvergenceAxis_IsOneToMaxOfNAndTen`, `Ladder_PointsHoldsCuratedAndProbeValues`, `Ladder_ReplicatesHoldsCuratedValues`, `Estimator_IsTwoWaySegmented`, `ProductStop_StopsAtEffectiveMax`, `RangeLabels_AreStatic`, `RejectedEstimator_NamesEstimatorLabel`, `DroppedReps_OverProductLimit_NamesReplicatesLabel`, `DroppedN_OverProductLimit_NamesPointsLabel`, `Undefined_NeedsOnePointAndTwoReplicates_AreVerbatim`, `ProductLimitMessage_NamesTheOtherSizeAndTheMaximum`, `WorkWarning_UsesTimesSignAndReadsPoints`, `TryThisAndPresets_PromiseNoExactOutcome`, `Explanation_SpreadIsDemonstratedByReplicatesNotGuaranteed`, `Summary_HitOrMissMeanValueAndZeroVariants`, `Summary_AboveLevel_NamesProgressAndComputedInBrowser`, `Announcement_NamesEveryPairWithItsTheory`, `Lab07_BothParagraphs_AreVerbatim`. - Depends on: 1
- [x] 4. `Lab07Raster` (the 100 x 100 hit and miss grids from point 20 000, the seed-only key,
  checkpoints every 10 000, the shared `PointReadsPerFrame` budget). Tests: `Advance_CountsHitsAndMissesPerCellFromDotLimit`, `Advance_Forward_FoldsOnlyNewPoints`, `Advance_Backward_RestartsFromCheckpointEqualToFresh`, `Advance_SeedChange_RestartsFromEmptyEqualToFresh`, `Advance_PointsChange_KeepsGrids`, `Advance_SharedPointBudget_DotsFirstThenRasterReportsBehind`, `Advance_BelowDotLimit_IsEmpty`, `Cells_AreRowMajorFromTopLeft`. - Depends on: 3
- [x] 5. `Lab07Session` on `LabSession` (hooks, the held convergence axis, product stop and refusal,
  caps, the level seam, DEC-54). Tests: `FromLink_OpensParsedState`, `FromLink_InvalidKey_OpensDefaultWithNotice`, `FromLink_OverProductLimit_DropsRepsWithNotice`, `FromLink_PointsAloneAtTheMaximum_IsKeptWithoutNotice`, `Open_AtOrBelowLevel_FillsSynchronously`, `Open_AboveLevel_DoesNotFillSynchronously`, `Reopen_AboveLevel_DoesNotFillSynchronously`, `Reopen_KeepsInjectedLevel`, `HasResult_FalseUntilFirstCompleteFrame`, `AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState`, `EstimatorSwitch_KeepsReadyFillsNothingAndMorphs`, `PointsDrag_HoldsTheConvergenceAxis`, `PointsDragEnd_AsksForMorphWhenAxisMoved`, `Reopen_ClearsHeldAxes`, `PointsDrag_Holds_UpdatesPerReadyRung`, `ReplicatesDrag_Holds`, `ReplicatesChange_Grows`, `SeedChange_CrossFadesAndKeepsProgress`, `PointsChange_ClampsProgress`, `Playback_OneX_AddsAThousandPointsPerSecond`, `Step_AddsOnePoint`, `Preset_SetsOnlyItsValuesKeepsSeedAndProgress`, `TryThis_End_SetsProgressToNewPoints`, `TypedValue_OutOfRange_IsRefusedKeepingLastValid`, `ProductLimit_TypedValueRefusedWithProductLimitMessage`, `StopAt_PointsAndReplicates_StopAtEffectiveMax`, `WorkWarning_AboveLevel_IsShown`, `WorkWarning_AtOrBelowLevel_IsHidden`, `CanonicalQuery_IsLabLinkFormatOfCurrentState`, `ShareUrl_IsAbsoluteMonteCarloLink`, `ComputationError_SetsFailedAndKeepsLastSnapshot`, `ItemsPerPoint_IsReplicates`, `Caps_HoldAtLeastOneXAdvanceAtDefaultReplicates`. - Depends on: 3
- [x] 6. `Lab07ChartModel` (completing task 3's file: `From`, `Reusable`, `Copy`, `Update` with the held axes, dots,
  raster cells and alpha, trace, band, the static `SpreadAxisAt(int k)`, spread bars, curve, marker and captions, `NotComputed` with NoData,
  `Pack`/`Unpack` into v8 kind 7). Tests: `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, `Dots_AreFirstMinKAndDotLimitMainRunPoints`, `Dots_HitOrMiss_AtU1U2ColouredByHitFlag`, `Dots_MeanValue_AtU1AndHeight`, `Raster_PackedPastDotLimitUnderBothEstimators_AlphaOneOnlyUnderHitOrMiss`, `Raster_MaxCountIsLargestCellTotal`, `SquareCaption_PastDotLimit_NamesShownAndK`, `Trace_IsRunningEstimateOnTheLogGrid`, `Trace_AtPrefixZero_IsEmpty`, `ConvergenceY_IsPiPlusMinusOne`, `Band_IsPiPlusMinusOnePointNineSixRootVOverK_PackedOnTheLogGrid`, `SpreadBars_AreTEdgesMappedByPiAndSpreadScale`, `SpreadAxis_FollowsPrefix_HitScaleForBothEstimators`, `SpreadAxis_Provisional_MatchesBarsCurveAndCaptionAtPrefix`, `SpreadAxis_NotComputed_FollowsProgress`, `SpreadAxis_AtZero_IsPiPlusMinusFour`, `SpreadCurve_IsNormalWithSelectedVariance`, `SpreadCounters_AreBelowAndAbove`, `MainMarker_IsMainRunEstimate_ClampedWithChevronOutside`, `SpreadCaption_OneReplicate_NeedsTwo`, `Spread_OneReplicate_NoBarsCurveAndMarkerOnly`, `Update_WithHeldAxes_PacksThem`, `AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData`, `NotComputed_AtProgressAboveZero_HasNoDotsTraceBarsOrMarker`, `Update_CopiesValues_HeldViewNeverReadsTheRun`, `Pack_RoundTripsThroughLayoutV8KindMonteCarlo`, `Pack_GeometryHeaderIsFourteenLong`, `Pack_EstimatorSwitch_KeepsDotRasterTraceAndBarCounts`, `Compact_DrawsSquareCircleAndDotsOnly`, `Pack_ReusedBuffers_AllocateNothingPerFrame`, `SvgPointIndices_AtOrBelowMax_ReturnsEveryIndex`, `SvgPointIndices_AboveMax_ReturnsAtMostMaxKeepingFirstAndLast`, `SvgPointIndices_AboveMax_StepIsCeilOfGridOverMax`, `SvgDotUnits_AreWholeThousandthsOfTheSide`. - Depends on: 2, 3, 4
- [x] 7. `Lab07ReadoutRoll` (readouts, hits under hit or miss only, phone strip, DEC-45 marks). Tests:
  `Readouts_HitsOnlyUnderHitOrMiss`, `Readouts_CountersFromSnapshotOnly`, `Readouts_AtZeroPoints_UndefinedNeedingOne`, `Readouts_OneReplicate_SpreadNeedsTwo` (at k >= 1), `Readouts_AtZeroPointsOneReplicate_SpreadNeedsOnePoint`, `Readouts_StandardErrorIsTheorySelectedEstimator` (at `Progress`), `Readouts_Provisional_TheoryAndPointsAtProgress`, `Readouts_Provisional_HitsLineAtPrefix`, `Readouts_AboveLevelPrerender_DashWithReasonTheoryShown`, `PhoneStrip_IsPointsEstimateSpread`. - Depends on: 3
- [x] 8. `Lab07StageFrame` on `LabStageFrame` (caps, R items per unit, the held axis, the point-read
  budget and its tag, the `LabStageFrame.IsBehind` hook (Q-019 amendment), `BuildHeldIfNotLive`). Tests: `Step_UsesLab07Caps`, `Step_PassesReplicatesAsItemsPerUnit`, `Step_PointsDrag_BuildsWithTheHeldAxes`, `Step_EstimatorSwitch_DrawsWithMorph`, `Step_Hold_KeepsPendingTransition`, `Step_PointReadsBehind_ShowsUpdatingTag`, `Step_PointReadsBehind_KeepsRunningUntilCaughtUp`, `Step_SeedChangeAfterFill_HoldsThenCrossFadesOnce`, `Step_SeedChange_CatchUpPastHoldLimit_DrawsWhatItHasWithUpdating`, `Step_SeedChange_ReducedMotion_HoldsThenDrawsWithoutTransition`, `Step_SeedChange_HoldClockContinuesFromFillHold`, `Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph`. - Depends on: 5, 6
- [x] 9. The components (`Lab07Stage` with the canvas words, `Lab07StageLegend`, `Lab07StageSvg` with
  the two-path dot, 625-cell and 201-point stand-in (DEC-172), `Lab07Panel` with `LabWorkWarning`, `Lab07Readouts`,
  `Lab07TheoryBlock`, `Lab07WhatYouSee`), the island `Lab07Lab.razor`, the page `MonteCarlo.razor`,
  `Lab07Preview`, and the module's kind-7 drawing in `lab-stage.js` (the square with dots and the
  ImageData raster, the convergence and spread through `measureSmallPair`, captions, counters, marker,
  compact). **One-way door: the public path.** Tests: `Get_MonteCarlo_RendersTitleExplanationAndFormulasOnTheServer`, `Get_MonteCarlo_PrerendersTheIslandAsWebAssemblyComponent`, `Get_MonteCarlo_PrerendersControlsDisabled`, `Get_MonteCarlo_WithQuery_PrerendersThatState`, `Get_MonteCarlo_InvalidQuery_PrerendersTheNotice`, `Get_MonteCarlo_OverTheProductLimit_PrerendersRepsNotice`, `Get_MonteCarlo_HasNoscriptNotice`, `Get_MonteCarlo_PrerendersSquareConvergenceAndSpread`, `Get_MonteCarlo_PrerendersDotsColouredByHit`, `Get_MonteCarlo_PastDotLimit_PrerendersRasterAsCells`, `Get_MonteCarlo_PastDotLimit_StandInSvgIsAtMost512KB`, `Get_MonteCarlo_MeanValue_PrerendersDotsOnTheCurve`, `Get_MonteCarlo_DefaultQuery_HasNoWorkWarning`, `Get_MonteCarlo_AboveWarningLevel_PrerendersWorkWarning`, `Get_MonteCarlo_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts`, `Get_MonteCarlo_CarriesNonceNoindexAndNoSetCookie`, `Get_EveryComponentRoute_SetsOnlyAllowListedCookies`. - Depends on: 7, 8
- [x] 10. Catalogue and shell: `LabCatalogue` (LAB07 after LAB06, hero query), `LabPreview`'s case, the
  Labs menu, About's roadmap moved up one stage, `Methodology.razor` (the two paragraphs). Tests:
  `Built_HasLab01ToLab07InOrder`, `Lab07_HasPrerequisitesMinutesAndQuestion`, `Lab07_HeroQueryWork_IsAtMostTheWorkWarningLevel`, `Featured_IsStillLab01ToLab03`, `Hero_IsStillLab01`, `Get_Labs_ListsLab07CardAfterLab06WithMetaLine`, `Get_Labs_Lab07CardPreview_PrerendersCompletedSquareSvg`, `Get_Labs_Lab07CardPreview_SvgIsAtMost128KB`, `Get_AnyPage_LabsMenuListsLab07`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_About_RendersRoadmapAnchorAndCredits`, `Get_Home_FeaturesThreeLabsWithoutLab07AndHeroStaysLab01`, `Get_Methodology_HasLab07StreamsAndHitTest`. - Depends on: 9
- [x] 11. `measure.mjs`: `PAGE07`, the `l7-` gate cases, the N\* `reps` flicks at t = N with the fallback
  probe, the hold readings, the memory cases, and the README rows;
  ``l7done = (n, r) => `n=${n}&reps=${r}&t=${n}` ``, `L7_DEFAULT = l7done(20000, <the default reps of
  R1's row>)` and `l7-reopen-default` with ``to: `${L7_DEFAULT}&s=7` `` (its README row: "a same-page navigation from a
  live default page to the default with `s=7`"). No unit tests (manual tool). - Depends on: 9
- [x] 12. Profile and N\* (under 1 h, x6, 3 repeats, the user's short-perf rule): the caps and
  `PointReadsPerFrame` confirmed (with the raster checkpoint interval, from `l7-scrub-back-long` and
  `l7-seed-long`), the small-R hold readings (rule 2: items per hold frame and .NET share at R 5 and R 1; above 33 ms a named residual; `R + 2` only on rule 2's per-point test),
  N\* by the `reps` flick on the ladder 100 000 .. 1 000 000, `Lab07.WorkWarningLevel` set to it and
  Q-023 R1's row for that level applied first as a spec commit (the default and curated sizes and the
  copy's numbers), the `try-long-run` hold reading, the gates and memory measured (manual checks 3 and
  4), the reopen verdict with the same session's `l5-reopen-default` as control and, on a miss, the
  pre-agreed `StandInMaxDots` fallback re-measured once (*Acceptance*, manual check 3), the server
  prerender's fold cost (`t=<level>` against `t=0`, *The square*), results recorded. Tests:
  `Lab07_WorkWarningLevel_IsNStarValue`; on the fallback only, `StandInMaxDots_Server2000_Client500_Card2000`; (changed)
  `Defaults_Lab07_AreTheTableDefaults` and the Lab07 rows of `LabLinkParseTests` and `PresetTests` take
  the measured level and R1's row. -
  Depends on: 10, 11
- [x] 13. Manual checks 1 and 2 (browsers, determinism) recorded, the announcement example's {sd},
  hits, π̂ and error filled from the default seed (none is pinned by a Q-023 test), and doc 04's LAB07
  pointer line to this spec's copy. No tests (manual; documentation). - Depends on: 12

## Review

Round 1, 2026-10-20 (range da4c7864..283d35c7; app: a Release publish of Quant.Bff in Production):

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| CR-1 | code | major | `LabStageFrame.cs:120,173-192` / `lab-stage.js:876` | the catch-up cuts the seed cross-fade | fixed (b43f2f06; hold then cross-fade once, 1 s cap - tech-lead) |
| CR-2 | code | minor | `Lab07StageFrame.cs:78-83` / `Lab07Preview.razor:75` | the card reads 20 000 dots for 2 000 drawn | fixed (b43f2f06; compact flag) |
| UX-1 | ux | minor | `Lab07Text.cs:369-370,417-421` | R = 1 summary/announcement speak of an undefined sd | fixed (c9c9c40d; product-owner's wording) |
| UX-2 | ux | minor | `Lab07Panel.razor:62` | hint not linked to the inputs | fixed (e86f08d4; `LabSlider` `DescribedBy`) |
| UI-1 | ui | major | `Lab07StageSvg.razor:394-397,571-574` / `lab-stage.js` | long captions overflow at 320 px | fixed (3670cc18; captions wrap) |
| UI-2 | ui | minor | `Lab07Text.cs` / `app.css:35` | π̂ hat beside π in the fallback face | accepted residual - follow-up Tier 1 spec "Math symbols in the UI font" (fontTools check of upstream Manrope Greek; else limit the fallback face's unicode-range; else MathML / a drawn hat); no code change in Q-024 (tech-lead) |
| UI-3 | ui | minor | `lab-stage.js` `measureMonteCarlo` / `Lab07StageSvg.razor:408` | the phone square half the chart width | fixed (3670cc18; full width below 768 px - product-owner) |

Security: no finding.

Round 2, 2026-10-20 (range 283d35c7..3670cc18; code, ui, ux): CR-1, CR-2, UX-1, UX-2, UI-1 and UI-3
confirmed closed; UI-2 not re-raised. New in round 2:

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| UI-4 | ui | major | `lab-stage.js` measureMonteCarlo / drawWrappedCaption, `Lab07StageSvg.razor:403` | the square's "1" y label overlaps the wrapped caption | fixed (round-2 fix commit; a 0.25rem gap plus half a tick row in both renderers), diff reviewed by the main agent |
| UI-5 | ui | minor | `Lab07Stage.razor:74-77` | below 768 px the legend starts ~14 px left of the square | fixed (same commit; narrow/wide legend inset), diff reviewed by the main agent |

## Open questions

Answered:

1. **Page structure** - on Q-019's base, the islands copied from LAB05's set (Q-019 DEC-111; Q-020).
   Decided by tech-lead (DEC-130's answer: per-lab stage kinds, no shared abstraction).
2. **Stage kind** - layout v8, `KindMonteCarlo = 7`, with the renumbering clause; the kind-7 table with
   CurveOffset, BandOffset, the estimator as flag bit 3 and N in the geometry header. Decided by
   tech-lead (DEC-130; review 2026-10-19).
3. **Raster** - a cell-count grid built by Quant.Web from `Point(i)`, drawn with Canvas ImageData; no
   new dependency; the 100 x 100 grid with two counts per cell, checkpoints every 10 000 from 20 000,
   the seed-only cache key and the shared `PointReadsPerFrame` budget. Decided by tech-lead (DEC-130's
   answer; review 2026-10-19); alpha 0.5 x total / max by product-owner (DEC-165).
4. **SVG prerender stand-in** - at most 2 000 dots in two paths, 625 cell rects and a 201-point trace,
   bounded by construction, asserted by count and by bytes (128 KB card, 512 KB stage). Decided by
   tech-lead's review and at the start gate 2026-10-20 (DEC-172, DEC-173).
5. **Carry-over rules** (layout, axes from parameters, held drags, readouts' '—' and marks, presets and
   Try this behaviour, copy typography, catalogue, residuals) - product-owner's answer (DEC-86..123
   carried over, DEC-165..169 cite them).
6. **The catalogue and card** - LAB07 after LAB06, featured LAB01-LAB03, hero LAB01, the card still of
   the square with its dots from the hero query `v=1&s=3f9a01c2&reps=1`, the full header question.
   Product-owner (DEC-169), the hero query by tech-lead.
7. **Readouts** - DEC-158 and their names, tooltips and second lines (DEC-167). Product-owner.
8. **Square under mean value** - dots moved onto the curve at their own x, no raster, no average line or
   stems. Decided by product-owner (DEC-165).
9. **Axes** - convergence y fixed [pi - 1, pi + 1] and spread x `pi +- 4 sqrt(v_hit / k)` following k (k = Prefix with a snapshot, Progress without):
   product-owner (DEC-166); the convergence x axis held on an n drag: spec writer from DEC-116.
10. **About's roadmap after the last probability lab** - every stage moves up one, `Later` removed.
    Decided by product-owner (DEC-169).
11. **Copy and Methodology** - product-owner (DEC-168, DEC-170), with the sizes of Q-023 R1's row.
12. **Spec review, 2026-10-19 (main agent, as spec writer), applied.** The raster is packed under both
    estimators with a RasterAlpha header entry, else an estimator switch past 20 000 points changed G and
    lost its morph (`sameShape`); the prerender host tests use queries past the dot limit with `t` set (a
    default link opens at progress 0 and draws no dot); every `main` member named verified
    (`FillPolicy.Plan(..., itemsPerUnit)`, `Transition.Morph`/`CrossFade`/`Grow`, `wideQuery`,
    `measureIntervals`, `sameShape`, `AboutText.Next`/`AfterThat`/`Later`, `LabSegmented`).
13. **No code now** - the user asked on 2026-10-19 to design this spec without code; it stops at
    Accepted.
14. **Tech-lead's independent review, 2026-10-19, applied** (no escalation). N\* by a `reps` flick at t =
    N on the ladder 100 000 .. 1 000 000 (an `n` flick fills nothing); every perf case sets `t`; the
    sizes of `l7-drag-n-max`, `l7-seed-long` and `l7-memory-growth` for L = 5 000 000 (Q-023); the raster
    rules (seed-only key, N change keeps grids, checkpoints every 10 000, at most 98, the shared
    `PointReadsPerFrame = 6_000`, dots first, uncapped on the server) with the raster tests renamed and
    `Advance_PointsChange_KeepsGrids` added; the cap check at small R and the `R + 2` fallback (its test reworded at the start gate, 16); the hero
    query `reps=1` with `Lab07_HeroQueryWork_IsAtMostTheWorkWarningLevel`; the SVG prerender bounded by
    element count, one prerender state; the kind-7 table (CurveOffset, BandOffset, flag bit 3, N at
    header [13], header length 14, the band on its log grid and lerped) with
    `Pack_GeometryHeaderIsFourteenLong` and `Band_..._PackedOnTheLogGrid`; the test-size rule;
    Methodology (a)'s numbering; the renumbering clause's citation. The start gate no longer carries an
    advisor review.
15. **Product-owner's reviews, 2026-10-19, applied** (review and size follow-up; the follow-up supersedes
    the review's sizes; no escalation). The square (raster alpha 0.5 x total / max, captions with {k},
    an empty caption row at or below 20 000, the y-axis titles); the copy ("replicates" in UI strings, the
    Replicates R label and tooltip, the hits readout on one line, the spread readout and its undefined
    message, What you see, the theory lead, LAB07-4, the rate, caveats 2 and 3, the Try this texts and
    titles at the initial level's sizes, the spread captions, heading, accessible name and legend, the
    announcement and summaries, the card question); Methodology (a) and (b); the roadmap moving up one
    stage with `Later` removed; the card preview playing once at 4x; the hold residual with its finding
    condition; R1's table copied into *Domain* and task 12; the "By" attributions of DEC-165..170.
16. **Start gate, 2026-10-19 (main agent; tech-lead; product-owner), applied.** Rebased onto `main` after
    Q-019 (PR 141) and Q-020 (PR 142) merged; their members re-checked on `main`. Drift fixed: the page
    in `HypothesisTests.razor`'s shape; the About host tests (`Get_About_RendersRoadmapAnchorAndCredits`
    added) and `About.razor` in the shared files; `sameShape` on D, G and P; the mean-value dot at
    `Lab07Point.Height / 4`; the seed cross-fade in the base's `ApplySeed`; the square's side at most
    `ViewBoxHeight * scale`; Methodology (b) after `RandomWalks`. Q-023's initial level 100 000 and R1's
    100 000 row carried into the page: copy, presets, Try this, announcement, *Domain*'s table; the
    lone-`n` link test replaced by `FromLink_PointsAloneAtTheMaximum_IsKeptWithoutNotice`, since at the
    default `reps` 5 no link can drop `n` (product-owner). Tech-lead: rule 2's hold frame above 33 ms a
    named residual with `R + 2` only on the per-point test; the compact card square at equal scales,
    centred horizontally with the side bands empty (placement confirmed by product-owner);
    `Lab07ChartModel.DotLimit`; `Lab07Axes` and `AxesFor` moved to task 3 (Q-020 *Open questions* 14's
    gap). Product-owner: the above-level readouts keep the shared reason.
17. **Start gate against Q-023's code, 2026-10-19 (main agent; tech-lead; product-owner), applied.**
    Q-023 merged in PR 143; its members re-checked on `main`; what remains is the *(Q-022)* members
    and the v8/kind-7 free pair. Drift fixed (main agent): R3 takes k and hits from the snapshot
    (`Points`, `Hits`) and N from the result's parameters; the spread bars' heights `count / (Total *
    0.2 * SpreadScale)` from `Spread.Edge(i)` and `Spread.Counts`; the undefined readouts mapped by
    `Lab07Text.Undefined(UndefinedReason)`, never `LabText.ForUndefined`, with "Needs at least 1
    point." at k = 0 and R = 1 (`Readouts_AtZeroPointsOneReplicate_SpreadNeedsOnePoint`); task 12's
    changed `Defaults_Lab07_AreTheTableDefaults`, `LabLinkParseTests` and `PresetTests` rows; DEC-167
    measured at the default R. Tech-lead: the Points readout and the theory at `Progress`, the
    empirical values and the hits line at `Prefix` (two `Readouts_Provisional_*` tests); the spread x
    axis from `Prefix` with a snapshot and from `Progress` without, through
    `Lab07ChartModel.SpreadAxisAt(k)`, never held (`SpreadAxis_FollowsPrefix_...` renamed, two tests
    added); task 13 fills the announcement's hits, π̂ and error with {sd}. Product-owner: at R = 1 the
    spread chart draws no bars or Below/Above counts, only the curve, the marker and the caption, the
    y axis 1.1 x the curve's peak and no bars legend entry; flag bit 1 HasSpread is R >= 2 and Prefix
    >= 1 (DEC-171, `Spread_OneReplicate_NoBarsCurveAndMarkerOnly`).
18. **Start gate against Q-022's code, 2026-10-20 (main agent; tech-lead; product-owner), applied.**
    Q-022 merged in PR 147; the branch rebased onto `main`; the *(Q-022)* members re-checked on `main`
    and version 8 / kind 7 confirmed free (`StageLayout.Version` 7, `KindWalks` 6). Drift fixed (main
    agent): O-08 closed by DEC-180 (*Out of scope*, rule 2); the shell tests renamed from their LAB06
    names (`Get_AnyPage_LabsMenuListsLab07`, `Get_Home_FeaturesThreeLabsWithoutLab07AndHeroStaysLab01`
    with no /labs/monte-carlo link) and the About test's note against `AboutText` on `main`; task 2's
    `lab-stage.js` kind checks; the Razor set also copies LAB06's stand-in rules (DEC-150, DEC-152).
    Tech-lead: the SVG stand-in (DEC-172) - two round-cap zero-length-subpath dot paths in thousandths
    under one transform, unit cell rects, no per-element number formatting, 128 KB card and 512 KB stage
    budgets host-tested, `SvgPointIndices` unit-tested; the reopen gate with no client cut up front and
    the 500-dot client fallback pre-agreed by product-owner, recorded as a DEC only if used (task 12);
    `l7-reopen-default` from the default to the default with `s=7` at t = N; the server prerender's
    uncapped fold bounded by rule 3 and its cost reported. Product-owner: the trace and band thinned to
    201 points by DEC-150's stride (DEC-173).

19. **Task 8 finding, 2026-10-20 (tech-lead).** The point-read catch-up could not finish: `LabStageFrame`
    stopped drawing once the fill was complete and playback stopped, so after a seed change or a backward
    scrub at large k the dots and raster stayed behind. Decided: the `LabStageFrame.IsBehind` hook (Q-019
    amendment, rule 2); options B (hiding `Step` with `new`) and C (frame logic in the island) rejected.
    At merge 05-BFF-Topology lists `IsBehind` next to `RepackHeld`.

20. **Task 12 findings, 2026-10-20 (tech-lead; product-owner).** N\* = 100 000 (the level unchanged).
    The pre-agreed StandInMaxDots fallback was applied for the reopen miss, gained nothing (1 255.2 / 830.8
    ms) and was reverted. Diagnosis: the reopen re-created the island; its excess over LAB05 was the dots read
    twice and three catch-up frames - fixed by handing the island's warm model and raster to the frame (rule
    2's hand-over; tech-lead). `l7-seed-long` 23.8 s: DEC-53's residual above N\*, accepted by DEC-174
    (product-owner). The try-long-run / many-points seed change 2 268.7 ms: R1's rung-down not applied, a
    named residual (DEC-175, product-owner). `l7-playback-1x-default` p95 48.1 ms: the shared readout cadence,
    a named residual (tech-lead; DEC-176). The `R + 2` test was not decidable; `ItemsPerUnit` stays R.
    `l7-scrub-back-long` needed `fromEnd` (the shared playback bar's width follows its label - a follow-up).
    `measure.mjs --samples` overflows on long traces - a Tier 0 follow-up.

Open: none.
