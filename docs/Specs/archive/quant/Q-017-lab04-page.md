# Q-017 - The LAB04 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab04.WorkWarningLevel`'s value), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/estimation-and-confidence-intervals`, DEC-75), adds a
chart kind to the stage module's layout table (version 5), and sets LAB04's performance and memory
acceptance with its N\* (Q-015 R1). When the tier is unclear the higher one is taken (CLAUDE.md).

Second spec of LAB04 (DEC-74): Q-015 (model, computation and link) -> **Q-017 (this page)**. Q-015
merges only after this spec has passed `/spec-review`. This spec's code starts only after **both
Q-015 and Q-016 ("Discrete change first frame") have merged**, and this branch is rebased onto
`main` then: LAB04 is built on Q-016's result - `LabWorkWarning`, the panel's refresh rule, and the
warm-up after live if Q-016's lever 8 landed. LAB04 appears in the catalogue, the Labs menu and About
only when this spec merges (DEC-33, DEC-74). Decisions of this spec are DEC-86..DEC-99 (DEC-100: Q-018 starts at DEC-100).

## Problem

After Q-015 the engine computes LAB04 - `StudentT`, `Lab04Run`, `Lab04Snapshot`, `Lab04Interval`,
`Lab04Theory` and `Lab04.Definition` with its link - but nothing shows it, so the fourth lab of
release 1.0 is invisible. Q-015 left four requirements on this spec (*Requirements on Q-017*):

- **R1** measure N\* at x6 over {100 000, 200 000, 400 000} and retune `Lab04.WorkWarningLevel`
  (initially 400 000); below 100 000, product-owner lowers `try-large-n`'s `reps`;
- **R2** a replicate costs up to `n + 1` items, so `FillPolicy` plans with `n + 1` items per unit;
  a confidence, method, mu or sigma drag fills nothing;
- **R3** the running coverage and bias charts read `Lab04Run.RunningCoverage(k)`,
  `RunningUnbiasedVariance(k)` and `RunningBiasedVariance(k)`; the stack reads `RecentIntervals`;
- **R4** an interval's colour and its miss marker come from `Lab04Interval.Covered` only.

On the page side, Quant.Web has per-lab island types for LAB01-LAB03 only, and the stage module
draws four chart kinds (`StageLayout.KindContinuous`, `KindDiscrete`, `KindPaths`, `KindMeans`;
layout version 4): none is a stack of horizontal segments, and none has three plots.

## Outcome

- `/labs/estimation-and-confidence-intervals` is a server-rendered page whose island prerenders as
  inline SVG and goes live in WebAssembly on the Canvas 2D stage: the interval stack as the stage,
  Running coverage and Estimator bias under it, the panel, readouts, playback, Try this, presets,
  Share and Copy - the LAB03 page's behaviour applied to intervals.
- Dragging Confidence 1 − α stretches and shrinks every interval around its own x̄ and changes its
  colour exactly when an end passes μ, every frame, with no fill (doc 04's signature interaction).
- A μ or σ drag moves the draws and intervals across a held axis and changes no cover flag; on
  release the axis morphs to the new range (DEC-87).
- LAB04 is listed after LAB03 in the catalogue, the Labs menu and About's *Available now*; the
  featured labs stay LAB01-LAB03 and the hero stays LAB01 (DEC-91).
- Measured at x6 by Q-012's method, LAB04 meets the gates in *Acceptance*; N\* is recorded and
  `Lab04.WorkWarningLevel` set to it; memory stays under 256 MB.

## Out of scope

- **A lab-generic session, panel, chart model or readout roll** (decided by tech-lead; DEC-74's
  question closed): LAB04 copies LAB03's per-lab set again. LAB04's shape is a strict subset of
  LAB03's session (no constraint, no product limit, no non-affine model); extracting now would
  refactor three shipped islands Q-016 just changed, inside a feature spec (CLAUDE.md, *Working
  practices*). "Lab session extraction" is named as a candidate Tier 2 spec after this one, with
  the common parts: the frame step (`Lab0xStageFrame`), the session's key, failure, hold and DEC-54
  machinery, and the per-lab controls wrapper.
- The engine (Q-015); any change to LAB01-LAB03's pages beyond the shared catalogue, menu, About
  and the layout version bump; Q-016's levers (inherited, not changed).
- Per-interval chart tooltips: no stage has chart tooltips (DEC-86).
- A compute worker or AOT (O-08 open; DEC-68's residual applies to LAB04's size drags too).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the
stage module's layout version 5, and the plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/EstimationAndConfidenceIntervals.razor`, `@page
  "/labs/estimation-and-confidence-intervals"` (`Lab04.Slug`), in the shape of
  `CentralLimitTheorem.razor`: title and description from `Lab04Text`, the header, *What you see*,
  the island, Theory, caveats; noindex, the per-request nonce, no cookie, no new CSP source.
- The island `Labs/Lab04Lab.razor` and its page-level components in `Labs/`: `Lab04Panel`,
  `Lab04Stage`, `Lab04StageLegend`, `Lab04Readouts`, `Lab04TheoryBlock` (not `Lab04Theory`, which
  would hide the engine record), `Lab04WhatYouSee`. Per lab, in `Labs/Lab04/`: `Lab04Session` with
  its seam `ILab04Computation` and `Lab04RunComputation`, `Lab04StageFrame`, `Lab04ChartModel`,
  `Lab04Controls`, `Lab04LinkNotices`, `Lab04ReadoutRoll`, `Lab04StageSvg`, `Lab04Preview`, and
  `Lab04WarmUp` if Q-016's lever 8 landed. Text in `Text/Lab04Text` and `Formulas.Lab04Theory`.
  Each is a copy of its LAB03 counterpart's structure as Q-016 left it (decided by tech-lead).
- `Lab04Session` starts from `Lab03Session` and drops what LAB04 does not have: `StopAt`,
  `ProductStop` and `EffectiveMax`; the Uniform gap and product-limit messages; the `AfterMove`
  machinery (`_moveBeganComplete`, `_moveObservations`, `_moveReplicates`, `_afterMoveProgress`);
  and `Bins`. `EndMove` always gives `FillChange.Discrete`: every Model-class change keeps `Ready`.
- `Lab04Panel` uses Q-016's `LabWorkWarning` under Replicates. Q-016's hidden sliders (lever 9 (b),
  if it landed) have nothing to hide: every LAB04 parameter always applies.
- Reused as they are: `LabSlider`, `LabSegmented`, `LabParameterSheet`, `LabPlaybackBar`,
  `LabHeader`, `LabNotices`, `LabTryThis`, `LabControls`, `FillPolicy`, `LabStageBridge`,
  `LabStageInterop`, `StageLayout` (version 5 below), `Playback`, `ReadoutCadence`,
  `ReadoutAnnouncer`, `ReadoutTween`, `UrlSyncPolicy`, `ShortcutPolicy`, `PreviewPolicy`,
  `LabCatalogue`, `NumberFormat`, `LabLiveRegion`, `PlaybackBarView`, `LabWorkWarning`.

### Stage module: layout v5 and the intervals kind (default proposed by tech-lead)

- `StageLayout.Version` = 5 and a new kind `StageLayout.KindIntervals = 4`, changed in C# and
  `lab-stage.js` in one commit. The shared header (`[0]` Version, `[1]` Kind, `[6]` Progress,
  `[10]` TagKind, `[11]` Prefix) and kinds 0-3 are unchanged.
- Kind 4's layout entries: `[2]` IntervalCount I (0..100), `[3]` SeriesCount P (= Prefix), `[4]`
  BandCount B (= R), `[5]` Replicates R, `[7]` IntervalsOffset, `[8]` CoverageOffset, `[9]`
  BandOffset, `[12]` UnbiasedOffset, `[13]` BiasedOffset, `[14]` CoveragePlotHeight, `[15]`
  BiasPlotHeight (both 400 viewBox units relative to each small plot's own width, its scale being its
  width / 800; default proposed by tech-lead, checked at 375 and 768 px), `[16]` HasCaption, `[17]`
  n, `[18]` TickCount, `[19]` TickOffset, `[20]` Method (0 t, 1 z), `[21]`..`[23]` 0. The layout is an
  `Int32Array`, so no real value lives in it.
- Kind 4's geometry header is 17 long (`StageLayout.IntervalsGeometryHeaderLength = 17`): `[0..3]`
  the stack's XMin, XMax, YMin = 0, YMax = 100 (rows), `[4]` mu; `[5..8]` coverage XMin = 1, XMax =
  R, YMin = 0, YMax = 1, `[9]` the theoretical coverage c; `[10..13]` bias XMin = 1, XMax = R, YMin =
  0, YMax = 2 sigma^2, `[14]` sigma^2, `[15]` (n − 1) sigma^2 / n, `[16]` the nominal 1 − α (read
  only under z; decided by tech-lead's review - a real value belongs in the Float64 geometry, as
  LAB02's mean and sigma do). The stack's `[0..1]` are the range the chart model was given (the
  held drag-start range during a mu or sigma drag). After it: `IntervalsOffset + 4i` holds Lower, Upper, Covered (0/1),
  Replicate, in `RecentIntervals` order (oldest first), and the module draws row `Prefix − 1 −
  Replicate`, so the newest is at the top; `CoverageOffset + i`, `UnbiasedOffset + i`, `BiasedOffset
  + i` hold `RunningCoverage(i + 1)`, `RunningUnbiasedVariance(i + 1)`, `RunningBiasedVariance(i +
  1)` for `i = 0..P−1`; `BandOffset + i` holds `1.96 sqrt(c (1 − c) / (i + 1))` for `i = 0..R−1`;
  `TickOffset + t` the stack's x ticks (packed, as Q-014 rule 6). The coverage and bias ticks are
  computed by `ticks()` in the module and `ChartTicks` in C#, as LAB02 does. Kind 4 has its own
  `Unpack`.
- **No decimation**: R is at most 2 000, at most 2.5 points per viewBox column; three series of at
  most 2 000 points cost less than LAB02's 50 x 1 600. `Lab04ChartModel.Update` copies every point
  into reused buffers, as `Lab02ChartModel.Update` does, so a held view never reads the run.
- **Three plots, one canvas** (decided by tech-lead's review). `measure()` gains its own
  `KindIntervals` branch: `plot` (the stack), `secondPlot` (coverage) and `thirdPlot` (bias).
  - The side-by-side switch is the **viewport** (`width >= 768px`), through the module's existing
    `wideQuery`, which already repaints on change, and Tailwind `md:` in `Lab04StageSvg` (`flex
    flex-col gap-6 md:grid md:grid-cols-2` for the two small charts) - never the stage width (the
    panel joins the grid at a 1200 px viewport, so a stage-width rule would flip twice across
    1200-1230 px).
  - Wide: two columns under the stack, coverage left, each `(chart − ChartGapRem·rem) / 2`; each
    small plot has its own gutter `titleLine + widest(own labels) + 2·ColumnGap·rem`; both get the
    same height, `min(wCov, wBias) · H / 800`, so their bottoms align. Narrow: they stack at full
    width under the stack and share one gutter, the widest of both label sets, so their identical x
    axes line up (the LAB02/LAB03 rule).
  - The stack's gutter is `titleLine + 2·ColumnGap·rem` (its y title, no labels). Each small plot
    has a heading row of one `titleLine` above it ("Running coverage", "Estimator bias"); the stack
    has a caption row above it (DEC-92). Each plot has its own x-label row.
  - `yTickLabels(frame)` returns [] for kind 4; a new `intervalsYLabels(frame)` returns `{ coverage,
    bias }`. `drawPlotAxes(..., yTitleX)` takes an optional y-title x (default `titleLine / 2`, so
    LAB01-03 are unchanged), so the bias plot's y title is drawn at its own left edge.
  - `drawFrame` gains `case KindIntervals` calling `drawIntervalsFrame`. `drawBand`'s fill-and-edges
    painting is factored into a helper taking centre and half-width arrays, LAB02's `drawBand`
    calling it with no behaviour change. `readTokens` gains `positive` and `negative`
    (`--quant-positive`, `--quant-negative` exist in `Styles/app.css`).
  - Compact (card) mode draws the stack only (DEC-92). Not two canvases: no precedent, and two
    registrations, draws, tags and SVGs per frame.
  - The SVG mirrors this; each `Chart` wrapper is already `@container`, so `ChartTickBands` thins per
    half-width chart with no change.
- **The stack's drawing** (DEC-87, DEC-92; details decided or default proposed by tech-lead's
  review):
  - 100 fixed row slots at every width. The stack plot area is `max(w / 2, 100 · MinRowPx)` tall
    with `MinRowPx = 2.5` (so at least 250 px), the caption row and x axis on top of that; each
    segment and its miss mark is `clamp(pitch − 0.5, 1, 2)` px thick, `pitch = plot height / 100`;
    the card uses 1 px. The SVG's stack plot uses `preserveAspectRatio="none"` with
    `min-h-[250px]` and non-scaling strokes.
  - Each interval a solid segment in `positive` when Covered, `negative` when not, from
    `max(Lower, XMin)` to `min(Upper, XMax)`; an end clamped at an edge gets an open chevron at that
    edge in the interval's colour; an interval wholly beyond one edge is drawn as the chevron alone
    at that edge, on its row, in its colour. `clampView`/`MaxOverflow` only keep coordinates finite;
    they do not draw chevrons. In the SVG a chevron is `<polyline data-chevron>`.
  - mu a dashed 2px theory line, clipped to the plot (outside a held range it is not drawn).
  - The **miss column** lies outside the stack's viewBox, which keeps 800 units mapped to [XMin,
    XMax]. Canvas: the stack plot's width is `chart − stackGutter − missWidth`, with `missWidth =
    max(measureText("miss" at caption size), 8 px) + 2·ColumnGap·rem`; a short `negative` mark
    (about 8 px wide, the row's thickness) at each missed row's centre, adjacent marks joining. SVG:
    a fourth grid column (`auto`) in the stack's `Chart`, holding `<svg viewBox="0 0 8 400"
    preserveAspectRatio="none" class="h-full w-2">` of `<line data-miss>` with
    `vector-effect="non-scaling-stroke"`. No miss column in compact mode.
  - The **caption row** above the stack plot, its height always reserved so the plot never jumps
    when the 101st interval lands: left, "Last 100 of {completed} intervals" (only above 100
    completed; `text-muted`, axis-label size; DS-14); "μ" above the mu line, at its x; "miss" above
    the miss column. If "μ" and the note would overlap, the note keeps its place and "μ" sits to the
    right of the line. The plot itself draws no text; in the SVG these words are HTML (DEC-40).
  - Colour and marker read the packed Covered flag only (R4).
- **The coverage plot** (DEC-86): the empirical running coverage a 2px solid `empirical` line from
  r = 1; c the dashed theory line; the band `c ± half-width` a theory fill with 1px edges (DEC-51),
  clipped to [0, 1]; under naive z only, the nominal 1 − α a 1px solid `text-muted` line labelled
  "1 − α" at its right end.
- **The bias plot** (DEC-86): mean s²ₙ₋₁ 2px and mean s²ₙ 1px solid `empirical`; σ² dashed and
  (n − 1)σ²/n dotted theory; each labelled at its right end ("s²ₙ₋₁", "s²ₙ", "σ²", "(n − 1)σ²/n");
  a value above 2σ² leaves the plot.
- **End labels apart** (default proposed by tech-lead's review): new `ChartTicks.Spread(
  IReadOnlyList<double> positions, double length, double minGap)` returns the positions in the same
  order, at least `minGap` apart, inside [0, length], moving the fewest labels (one pass down, one
  pass up); the module mirrors it as `spread()` next to `thin()`. Labels are drawn inside the plot,
  right-aligned at its right edge minus one ColumnGap, at each line's y at r = R. The coverage
  plot's "1 − α" label uses the same call alone. In the SVG the labels are HTML, spread in C# for the
  narrow layout's plot height (the worst case).
- **Transitions** (`Lab04Session.TransitionBetween`, Lab03's code with LAB04's classes): a seed
  change cross-fades; mu, sigma, conf, method and n morph (LAB04 has no Structure parameter); reps
  grows; any drag asks for none; the release of a mu or sigma drag whose held stack range differs
  from the new one asks for a morph (rule 6). In the module `sameShape` for kind 4: a morph needs the same I, P
  and B; a grow only the same kind; otherwise a cross-fade. `between()` for kind 4 on a morph lerps
  the header and, by index, Lower and Upper, the three series and the band; Covered and Replicate
  take the target's values, so the colour switches at the start; on a grow it lerps the header,
  draws the target's stack and reveals the target's series from the old Prefix to the new one.
  Playback and Step draw with no transition, so a new interval appears in the top row.
- **SVG.** `Lab04StageSvg` draws from the same `Lab04ChartModel` (an `Unpack` round-trip), built
  once per model (Q-012): each segment a `<line>` with `data-covered` and `data-replicate`, each
  series a `<polyline>`, the band a `<polygon>`, the miss marks, the chevrons, the theory lines, the
  stack ticks from the packed ticks.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape (as its LAB03 counterpart unless stated) |
|---|---|
| `Lab04ChartModel` | from the shown `Lab04Snapshot` and the computation's running accessors: the stack (`RecentIntervals`), the three series and the band, the theory lines; `static (double Min, double Max) StackRange(Lab04Parameters)` = `[mu − 4 sigma, mu + 4 sigma]`; `Update(Lab04Snapshot, Lab04Parameters, ILab04Computation, (double Min, double Max) stackRange)` packs the given stack range at geometry `[0..1]` (DEC-87); coverage y `[0, 1]`, bias y `[0, 2 sigma^2]`; `XTicks()` LAB01's round ticks over the given range; `Pack` into layout v5 kind 4 with reused buffers; `Unpack`; `NotComputed` for DEC-54 |
| `ChartTicks.Spread` | new, lab-generic: end labels kept `minGap` apart in order inside [0, length] (*End labels apart*) |
| `Lab04Controls` | the control table (DEC-88): mu (step 0.1, page 1, 1 decimal), sigma (0.05, 0.5, 2), the `n` ladder (every integer 2..30, then 35, 40, 45, 50, 60, 70, 80, 90, 100, 120, 150, 200; page 5 rungs), the `conf` ladder (0.50..0.90 by 0.01, 0.905..0.99 by 0.005, 0.991..0.999 by 0.001; page 5 rungs; 3 decimals), the `reps` ladder (1, 2, 5, 10, 20, 50, 100, 200, 500, 1 000, 2 000; page 3 rungs), `method` as a segmented control; static range labels. Each conf rung is the double nearest its literal - built as `Math.Round(0.50 + i * 0.01, 2)`, `Math.Round(0.905 + i * 0.005, 3)`, `Math.Round(0.991 + i * 0.001, 3)` or literal arrays - because `LabControls.DragValue` returns `ladder[index]` unrounded and an accumulated 0.9500000000000001 would reach the field and the link (decided by tech-lead's review) |
| `Lab04Session` | as `Lab03Session` without its product limit and AfterMove parts: link, state, playback (1x = 10 replicates/s), the fill plan with `itemsPerUnit = n + 1` (R2), caps, holds, transitions, work warning, DEC-54's bounded fill before live; `Open` and `FromLink` take an optional `workWarningLevel` (default `Lab04.WorkWarningLevel`) so tests reach the above-level state, `Reopen` keeps the injected level, and every reader - `ShowsWorkWarning`, `IsWithinWorkLevel`, `DrawState` - reads the injected field, never the constant; `public (double Min, double Max)? HeldStackRange` (rule 6); owns its `ILab04Computation` |
| `Lab04StageFrame` | as `Lab03StageFrame`: one frame's step with Lab04's caps and items per unit; it builds the chart model with `Session.HeldStackRange ?? Lab04ChartModel.StackRange(shown.Parameters)`, so the range comes from what is shown (rule 16) |
| `Lab04ReadoutRoll` | the readouts from the shown snapshot (*Readouts* below) with DEC-45 marks |
| `Lab04LinkNotices` | as `Lab03LinkNotices`: rejected keys to panel labels |

### Behaviour rules

1. **Fill** (decided by tech-lead; R2). `policy.Plan(..., itemsPerUnit: n + 1)`; `FillPolicy` is
   unchanged. mu, sigma and conf drags are Continuous changes that keep `Ready`, and every input
   frame redraws the exact result (the engine's recount is O(Ready) <= 2 000 per conf step): when
   `Ready = Max` the plan gives no items and a final view; when `Ready` is at or past progress but
   below `Max` (paused before the end) a Continuous plan still fills on towards `Max` with the hold
   cap and the view stays final. The release is always Discrete, never AfterMove. DEC-44's
   provisional marks appear only when a model drag starts while a Discrete fill is still behind
   progress - after an `n` or `reps` release, or a Try this, before the fill has caught up
   (`FillPolicy.Plan`/`View` then give Provisional with the preview cap); otherwise there is no
   preview and no "≈". A method change is a discrete Model change: a recount, no fill, a morph.
   Drags of `n` and `reps`, typed sizes, playback, Step and the scrubber hold (DEC-46); `reps`
   grows, `n` updates per ready rung.
2. **Caps** - constants in `Lab04Session`, starting at LAB03's measured values and confirmed by the
   profile task by Q-011's rule-7 method: preview 10 000 (floor: the default work `R (n + 1)` =
   2 200); hold 20 000 (floor: the 64x advance at the largest n, 64 x 10/s x 50 ms = 32 replicates x
   201 = 6 432); refill = hold (never used; `FillPolicy` requires it positive). A cap that cannot
   reach its floor in the frame budget is a finding for the main agent.
3. **Before live** (DEC-54's rule): fill completely only when `n * R <= Lab04.WorkWarningLevel`;
   above it the DEC-54 state - axes, theory lines, band, no intervals or series, the caption in the
   stack, empirical readouts "—" with the reason, Replicates r / R and every theory value shown. At
   the initial level 400 000 the work warning and the DEC-54 state are unreachable until the
   profile lowers the level; the state is built and unit-tested through the level seam anyway.
4. **Panel** (DEC-88). Every control is a `LabSlider` with field except Method (`LabSegmented`);
   no product stop; typed out-of-range values use the shared range message; the Confidence field
   accepts any value in range and shows the link's fraction without trailing zeros
   (`NumberFormat.Plain`: "0.95", "0.999"). Under Method one muted helper line follows the choice.
   The work warning (DEC-49) sits under Replicates through `LabWorkWarning` when
   `Session.ShowsWorkWarning` (over the session's level, the injected one in tests); the panel, the
   stage frame and `Lab04ChartModel.NotComputed`'s callers read `ShowsWorkWarning` and `DrawState`,
   never the constant.
5. **Readouts** (DEC-78, DEC-89). Replicates r / R; Coverage (a fraction, with the second line
   "{covered} / {completed} cover μ") against Theoretical coverage; Mean width against E[width];
   Mean s²ₙ₋₁ against σ²; Mean s²ₙ against (n − 1)σ²/n. Below 1 replicate every empirical value and
   the counts line are "—" with "Needs at least 1 replicate." (the counts line is not shown at r =
   0). DEC-45 marks, DEC-55 and DEC-57 formatting; Q-012's one render per frame.
6. **Axes** (DEC-86, DEC-87). All from parameters only. The stack: `[mu − 4 sigma, mu + 4 sigma]`,
   independent of n, conf, method, data and progress, LAB01's round ticks, no y ticks. During a
   continuous mu or sigma drag (pointer drag or auto-repeating key) the stack's axis holds at its
   drag-start range and the data, intervals and mu line move across it; on release the axis morphs
   to the new range; a discrete mu or sigma change (a single key press, a typed value, a preset, Try
   this) morphs data and axis together. Mechanism (decided by tech-lead's review): `ApplyParameter`
   sets `HeldStackRange = Lab04ChartModel.StackRange(Parameters)`, taken before `ApplyValues`, when a
   drag starts (`drag && !IsContinuousMove`) and the id is `mu` or `sigma` - where `Lab03Session`
   records its move start - and a conf drag sets nothing; `EndMove` clears it and sets
   `_pendingTransition = Transition.Morph` when the held range differs from `StackRange(Parameters)`
   (the change stays Discrete); `Open` clears it. The release frame then draws with that morph (same
   I, P and B, so `sameShape` holds). Under reduced motion the release jumps, as every transition
   does. Coverage: x
   `[1, R]` linear, y `[0, 1]` with ticks 0, 0.2 .. 1. Bias: x as coverage, y `[0, 2 sigma^2]`
   with round ticks, following sigma every frame.
7. **Layout** (DEC-86, DEC-92). The stack is the stage; Running coverage and Estimator bias under
   it, side by side (coverage left) at a viewport of 768 px and up, stacked below; all three always
   shown. One legend (`Lab04StageLegend`) after all three charts - under the coverage/bias row from
   768 px, under the bias chart below - in three labelled groups. The card preview and compact mode
   draw the segments (1 px), the unlabelled dashed mu line and the chevrons only: no miss column,
   caption, ticks, labels or legend.
8. **Catalogue and shell** (DEC-91). `LabCatalogue.Built` gains LAB04 after LAB03 (Probability and
   statistics) with its card text and hero query `v=1&s=3f9a01c2`; `Featured` stays
   `Built.Take(3)` = LAB01-LAB03 (DEC-32); the hero stays LAB01; the Labs menu, `/labs` and About's
   *Available now* read the catalogue, so they list it with no code change (only their host tests
   change); `LabPreview` gains `case Lab04.Id` -> `Lab04Preview`, the default Completed still (R
   200, the last 100 intervals), playing once at 4x on hover or focus (DEC-33).
9. **Determinism.** Browser readouts at three states equal the desktop .NET values within 1e-9
   relative (manual check 2).
10. **Methodology** (DEC-34, DEC-93). `MethodologyText` gains *Methodology copy* (a)-(f) verbatim:
    the stream paragraph after `StreamsLab03`, the three method paragraphs after
    `SkewnessAndKurtosis`, the Accuracy item after the closed-form item, and the two references
    after Wichura; the constants use `Lab04.Id` and `Lab04.StreamName` as LAB03's do.
11. **Fonts.** The subscripts in s²ₙ₋₁ (U+2099, U+208B) lie outside the Latin subset's
    `unicode-range`, as LAB03's γ₁ and LAB02's x̄ₖ do, so they render in the fallback font; no new
    subset (main agent, checked in `Styles/app.css`). Formulas use MathML (`Formulas`).

### LAB04 copy (Default, product-owner - DEC-89, DEC-90)

Held verbatim in `Text/Lab04Text` (and `Formulas.Lab04Theory`), typography as Q-014's copy (" - "
as the prose dash; −, ×, ·, √, ≈, x̄ in formulas; "95 %" spacing):

- **Title** "Estimation and confidence intervals". **Description** "Draw sample after sample from a
  normal population, build a confidence interval from each, and count how often the intervals catch
  the true mean - and see why the sample variance divides by n − 1."
- **Header question** "What does \"95 % confidence\" actually promise?"
- **What you see** "Each replicate draws n observations from a normal population N(μ, σ²) and, from
  those draws alone, builds the interval x̄ ± q·s/√n for the mean. The large chart stacks the last
  100 intervals, newest on top, around a dashed vertical line at the true μ. An interval that
  contains μ covers it and is green; one that does not misses, is drawn in rose and is marked in the
  miss column. The first smaller chart is the running coverage: the share of all completed
  intervals that cover μ, against the theoretical coverage and its band. The second is the running
  average of two estimates of the variance, s²ₙ₋₁ and s²ₙ, against σ² and (n − 1)σ²/n. Next to the
  charts, each readout sits beside its theory."
- **Theory lead** "Draw n independent observations from a normal distribution with mean μ and
  standard deviation σ. The sample mean x̄ estimates μ, and the sample standard deviation s,
  dividing by n − 1, estimates σ. The interval x̄ ± q·s/√n is built from the data alone: it never
  uses μ or σ. With q the Student t quantile t₁₋α/₂, n−1, the procedure covers μ with probability
  exactly 1 − α, whatever n, μ and σ are."
- **Formulas** (both methods shown): x̄ = (1/n)·Σxᵢ; s²ₙ₋₁ = Σ(xᵢ − x̄)²/(n − 1); s²ₙ = Σ(xᵢ −
  x̄)²/n; interval x̄ ± q·s/√n; Student t: q = t₁₋α/₂, n−1, coverage 1 − α; Naive z: q = z₁₋α/₂,
  coverage 2·F_t,n−1(z₁₋α/₂) − 1; E[width] = 2·q·σ·c₄(n)/√n with c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n
  − 1)/2); E[s²ₙ₋₁] = σ²; E[s²ₙ] = (n − 1)σ²/n.
- **Theory, LAB04-3** "The confidence level is a promise about the procedure, not about one
  interval. Before the draws, an interval built this way will contain μ with probability 1 − α. Once
  it is built, a completed interval either contains μ or it does not - each one in the stack covers
  or misses, and none is 95 % right. 1 − α describes the procedure across repeated samples: in the
  long run, about that share of the intervals cover μ, which is what the running coverage shows."
- **Theory, t against z** "Why t and not z. s is estimated from the same n draws and is often
  smaller than σ, so x̄ ± z·s/√n is too narrow too often. The t quantile is larger than z by just
  enough to make up for it. The naive interval falls short most at small n - at n = 3 and 0.95 its
  coverage is about 0.81 - and the gap fades as n grows and s gets close to σ."
- **Theory, LAB04-4** "Estimating the variance. The bias chart averages two estimates of σ² over
  the replicates. Dividing by n − 1 gives s²ₙ₋₁, whose average approaches σ²: it is unbiased.
  Dividing by n gives s²ₙ, whose average approaches (n − 1)σ²/n, a little too small, because the
  deviations are measured from x̄, which sits closer to the data than μ does. These are averages of
  point estimates, not an interval: the lab builds no confidence interval for σ², which would need
  a different procedure."
- **Caveats** (one paragraph each):
  1. "Coverage is a long-run share. With r intervals it wobbles around the theory by about √(c(1 −
     c)/r): at r = 200 and 0.95 that is about 0.015, so a run that ends at 0.93 or 0.97 is ordinary.
     The band shows how far the wobble usually goes, and it is wide for the first few replicates."
  2. "The t interval is exact here because the draws are normal. For other populations its coverage
     is only approximate, best at large n; this lab draws from a normal population only."
  3. "The stack shows the last 100 intervals. The coverage and every readout count all completed
     intervals."
  4. "An interval wider than the chart runs to its edge and ends in an arrow. At n = 2 the t
     quantile is large - 12.71 at 0.95, 636.6 at 0.999 - so most intervals run off the chart: that
     is how little two draws can tell."
  5. "μ and σ are known here only so the lab can judge each interval. In practice they are unknown,
     and one interval from one sample is all you get."
- **Presets** `conf-90` "90 % confidence", `conf-95` "95 % confidence", `conf-99` "99 % confidence".
- **Try this** (title - text), in DEC-77's order:
  - `try-drag-confidence` "Drag the confidence" - "Drag Confidence 1 − α slowly down towards 0.5
    and up towards 0.999. Every interval stretches or shrinks around its own x̄, and it changes
    colour exactly when one of its ends passes μ. The draws never change - only q does."
  - `try-move-mu-sigma` "μ and σ do not matter" - "Drag μ or σ. The draws and the intervals move
    and stretch together, and on release the chart settles back to the same picture. The coverage
    does not change at all: measured from μ in units of σ, every replicate stays the same. The
    procedure is pivotal."
  - `try-naive-z` "Naive z falls short" - "Each replicate has only 3 draws, and the interval uses
    z₁₋α/₂ = 1.96 as if s were σ. s is often too small, so the intervals are too narrow and miss far
    more often: the theoretical coverage is about 0.81, not 0.95. Switch Method to Student t: the
    same draws give wider intervals, and the coverage returns towards 0.95."
  - `try-large-n` "Large samples hide the mistake" - "With 100 draws per replicate s is close to
    σ, and the naive z interval's theoretical coverage is about 0.947 - almost 0.95. The mistake
    that hurt at n = 3 nearly vanishes, which is why z intervals are common for large samples."
  - `try-bias-small-n` "Why divide by n − 1" - "With n = 2 the bias is largest. Watch the bias
    chart: the average of s²ₙ₋₁ settles around σ², while the average of s²ₙ settles around half of
    it, (n − 1)σ²/n = σ²/2. Dividing by n − 1 makes up for measuring the spread from x̄ instead of
    μ."
- **Labels** "Mean μ", "Std. deviation σ", "Observations per replicate n", "Confidence 1 − α",
  "Method" ("Student t" / "Naive z"), "Replicates R". Method helper line: t "q = t₁₋α/₂, n−1 -
  allows for σ being estimated by s."; z "q = z₁₋α/₂ - treats s as if it were σ."
- **Readouts** (name - tooltip):
  - "Replicates", written "120 / 200 replicates" ("1 / 1 replicate") - "Replicates computed so far,
    out of R. Each draws n observations and builds one interval."
  - "Coverage" (second line "189 / 200 cover μ") - "Share of the completed intervals that contain μ,
    edges included."; against "Theoretical coverage" - t: "With the t quantile the procedure covers
    μ with probability exactly 1 − α, for every n, μ and σ."; z: "With the z quantile and an
    estimated σ the procedure covers μ with probability 2·F_t,n−1(z₁₋α/₂) − 1, less than 1 − α; the
    gap closes as n grows."
  - "Mean width" - "Average length of the completed intervals, upper bound minus lower."; against
    "E[width]" - "Expected length of one interval, 2·q·σ·c₄(n)/√n. c₄(n) allows for s being, on
    average, a little smaller than σ."
  - "Mean s²ₙ₋₁" - "Average over the replicates of the sample variance, dividing by n − 1."; against
    "σ²" - "The true variance. Dividing by n − 1 makes the sample variance unbiased: its average
    approaches σ²."
  - "Mean s²ₙ" - "Average over the replicates of the sample variance, dividing by n."; against "(n −
    1)σ²/n" - "What dividing by n gives on average: too small by the factor (n − 1)/n."
- **Undefined** "Needs at least 1 replicate."; above the level DEC-54's strings verbatim
  (`Lab02Text.AboveLevelCaption`, `AboveLevelReason`, `Computing`, as `Lab03Text` reuses them), the
  caption in the stack only.
- **Stage tag** "Updating…" only (n and reps holds, DEC-46); DEC-44's preview strings only in the
  rule-1 case ("Preview: first {0} of {1} replicates", "Preview: {0} of {1}", as LAB03).
- **Work warning** "n × R = <total> draws" (`NumberFormat.WorkTotal`).
- **Phone strip** (under 768 px): Replicates r / R, then "Coverage | theory", then "Width |
  E[width]"; the variance pairs stay in the full card.
- **Live announcement** (A11Y-06, final values only, "—" when undefined): "120 / 200 replicates.
  Coverage 0.9417, 113 / 120 cover μ, Theoretical coverage 0.9500. Mean width 1.392, E[width]
  1.391. Mean s²ₙ₋₁ 0.9876, σ² 1.000. Mean s²ₙ 0.8888, (n − 1)σ²/n 0.9000." (values illustrative).
- **Summary** (`#lab04-summary`, A11Y-04): r >= 1 "The last {shown} of {r} / {R} confidence
  intervals, each from {n} draws at confidence {conf} with the {method} quantile, as horizontal
  lines around a dashed vertical line at μ; {covered} of {r} cover μ and each miss is marked in the
  miss column. Below, the running coverage against the theoretical coverage {c} with its band, and
  the running means of s²ₙ₋₁ and s²ₙ against σ² and (n − 1)σ²/n."; r = 0 "No intervals yet: 0 /
  {R} replicates, each from {n} draws at confidence {conf} with the {method} quantile. Below, the
  theoretical coverage {c} with its band, and the variance lines σ² and (n − 1)σ²/n." - {method}
  "Student t" / "naive z"; {shown} min(r, 100); {r} / {R} by `NumberFormat.Progress`; {conf} and {c}
  four significant digits.
- **Accessible names** stack "Confidence intervals of the latest replicates around the true mean
  μ"; coverage "Running coverage of the intervals against the theoretical coverage"; bias "Running
  means of the two variance estimates against σ² and (n − 1)σ²/n"; the canvas "Confidence
  intervals, their running coverage and the variance estimates".
- **Legend** (one, after all three charts, DEC-92; each swatch draws its real stroke or marker,
  never colour alone), three groups in chart order:
  - "Interval stack": "Interval that covers μ", "Interval that misses μ (marked in the miss
    column)", "True mean μ (dashed)", "Interval past the edge of the chart (arrow)";
  - "Running coverage": "Running coverage (solid)", "Theoretical coverage (dashed)", "≈ 95 % band
    (normal approximation)", and under naive z only "Nominal 1 − α (thin line)";
  - "Estimator bias": "Mean s²ₙ₋₁ (thick)", "Mean s²ₙ (thin)", "σ² (dashed)", "(n − 1)σ²/n
    (dotted)".
- **Canvas words** (decided by tech-lead's review; the module holds no copy of its own, Q-014 open
  question 14): `Lab04Stage.razor` passes, from `Lab04Text`, data attributes for the three x and
  three y axis titles, the two headings, "miss", "μ", "1 − α", the four bias end labels,
  `data-subset-note` = "Last 100 of {0} intervals" (the module fills {0} with its `plain()`, as the
  tag), the caption, and the three tag templates.
- **Axes** stack: x "Value x", y "Replicates, newest on top"; coverage: x "Replicates r", y
  "Coverage"; bias: x "Replicates r", y "Variance" (DEC-95). Chart headings "Running
  coverage", "Estimator bias".
- **Card** question "What does \"95 % confidence\" actually promise?"; "Prerequisites: high-school
  algebra; the Central limit theorem lab helps · About 10 min".

Doc 04's LAB04 section gains the pointer line to this copy (a task).

### Methodology copy (Default, product-owner - DEC-93)

Verbatim in `Text/MethodologyText`:

- **(a) `StreamsLab04`**, after `StreamsLab03`: "In Estimation and confidence intervals each
  replicate is one stream, with a generator of its own: replicate r, numbered from 0, draws its
  observations from the stream (\"lab04\", \"obs\", r), and its observation j, also numbered from 0,
  is the (j + 1)th uniform of that stream. Growing the sample size n continues every replicate's
  stream, and adding replicates adds new streams at the end."
- **(b) `ConfidenceIntervals`**, after `SkewnessAndKurtosis`: "Estimation and confidence intervals
  computes every replicate in standard form. Its observations are μ + σ·e with e = Φ⁻¹(U). With m
  the mean and s₀ the sample standard deviation of a replicate's n standardised values e, the
  half-width is h₀ = q·s₀/√n and the interval runs from μ + σ·(m − h₀) to μ + σ·(m + h₀) - exactly
  x̄ ± q·s/√n. The interval covers μ when |m| ≤ h₀, edges included. That test reads neither μ nor σ,
  so changing them moves and stretches every interval without changing which ones cover μ: the
  procedure is pivotal. Only the quantile q depends on the confidence and the method."
- **(c) `StudentTQuantile`**, next: "Quant computes Student's t distribution itself. Its cumulative
  distribution function comes from the regularised incomplete beta function, evaluated by its
  continued fraction (Abramowitz and Stegun 26.5.8) with the modified Lentz method. The smaller of
  the two tails is computed directly, never as 1 minus the other, so far tails keep their
  precision. The quantile q = t₁₋α/₂, n−1 is found by Newton's method in ln t, kept inside a bracket
  that always contains the answer and falling back to bisection whenever a step would leave it. For
  1 and 2 degrees of freedom Quant uses the exact formulas instead."
- **(d) `C4`**, next: "The expected width uses c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n − 1)/2), the
  expected sample standard deviation divided by σ. Quant computes the ratio of gamma functions by
  its recurrence, starting from Γ(1)/Γ(½) = 1/√π and building each step from the one before, so no
  gamma function is evaluated and nothing overflows."
- **(e) Accuracy** list, a new item after the closed-form item: "The Student t quantile has no
  closed form; it agrees with high-precision reference values to a relative error of 10⁻¹⁰ or
  better."
- **(f) References**, two entries after Wichura: "M. Abramowitz, I. A. Stegun (eds.), \"Handbook of
  Mathematical Functions\", National Bureau of Standards, 1964, formula 26.5.8." and "W. H. Press,
  S. A. Teukolsky, W. T. Vetterling, B. P. Flannery, \"Numerical Recipes\", 3rd edition, Cambridge
  University Press, 2007, sections 5.2 and 9.4." (the implementing task confirms the section numbers
  against `StudentT.cs`'s source comment and drops "5.2" if it cannot be confirmed).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab04.WorkWarningLevel`'s value
(R1) and its test. If N\* comes out below 100 000, lowering `try-large-n`'s `reps` (engine data from
Q-015) is a spec amendment decided by product-owner (DEC-75). Host tests build any above-level query
from `Lab04.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsFive                                                    (renamed from Version_IsFour)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 4)

Lab01ChartModelTests / Lab02ChartModelTests / Lab03ChartModelTests
- (changed) the round-trip tests assert version 5 (the literal-4 asserts in Lab01ChartModelTests,
  Lab02ChartModelTests and Lab03ChartModelTests); kinds 0-3 keep their indices

ChartTicksTests
- Spread_CloseLabels_SeparatesByMinGapKeepingOrder
- Spread_KeepsLabelsInsideTheLength
- Spread_FarLabels_Unchanged

Lab04ControlsTests
- ControlSpec_EveryLab04Parameter_HasOne
- Ladder_ObservationsEndsAtTwoAndTwoHundred
- Ladder_ObservationsHoldsCuratedAndProbeValues                     (2, 3, 10, 50, 100, 200)
- Ladder_ReplicatesEndsAtOneAndTwoThousand
- Ladder_ConfidenceHitsEndsAndPresetValues                          (0.5, 0.9, 0.95, 0.99, 0.999; DEC-88)
- Ladder_ConfidenceRungsHaveAtMostThreeDecimals                     (each rung's "R" form)
- RangeLabels_AreStatic
- MethodControl_IsSegmentedStudentTAndNaiveZ

Lab04SessionTests
- FromLink_OpensParsedState
- FromLink_InvalidKey_OpensDefaultWithNotice
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously                          (injected level)
- Reopen_AboveLevel_DoesNotFillSynchronously
- HasResult_FalseUntilFirstCompleteFrame
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState
- ConfidenceDrag_DrawsExactEveryFrameWithoutFill                    (R2)
- MethodChange_RecountsWithoutFillAndMorphs
- MuOrSigmaDrag_DrawsExactWithoutFillAndKeepsEveryCoveredFlag
- MuOrSigmaDrag_HoldsTheStackAxisUntilRelease                       (DEC-87; HeldStackRange)
- MuOrSigmaDragEnd_AsksForMorph
- ConfidenceDrag_HoldsNoStackRange
- MuKeyPress_IsDiscreteMorphWithoutHold
- ConfidenceDrag_CanonicalQueryHasShortConf                         (drag to 0.93 gives "conf=0.93"; to the default 0.95, exactly 0.95 and no conf key)
- TypedConfidence_OffLadder_IsAppliedUnsnapped
- Reopen_KeepsInjectedLevel
- ModelDrag_ReleaseNeverReachesAfterMove
- ModelDrag_WhileFilling_IsProvisionalUntilFilled                   (DEC-44; an n change, one frame, then a conf drag)
- ObservationsDrag_Holds_UpdatesPerReadyRung                        (DEC-46, R2)
- ReplicatesDrag_Holds
- ObservationsChange_Morphs
- ReplicatesChange_Grows
- Drag_AsksForNoTransition
- SeedChange_CrossFadesAndKeepsProgress                             (ENG-15)
- ReplicatesChange_ClampsProgress                                   (ENG-13)
- Playback_OneX_AddsTenReplicatesPerSecond
- Step_AddsOneReplicate
- Preset_SetsOnlyConfidenceKeepsSeedAndProgress                     (DEC-76)
- TryThis_End_SetsProgressToNewReplicates                           (DEC-77)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid
- WorkWarning_AboveLevel_IsShown                                    (injected level)
- WorkWarning_AtOrBelowLevel_IsHidden
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteEstimationAndConfidenceIntervalsLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                   (ENG-04)
- ItemsPerReplicate_IsObservationsPlusOne                           (R2)
- Caps_PreviewAtLeastDefaultWork                                    (>= 2 200)
- Caps_HoldAtLeastPlaybackAdvanceAtMaxObservations                  (>= 6 432)

Lab04StageFrameTests
- Step_UsesLab04Caps
- Step_PassesObservationsPlusOneAsItemsPerUnit
- Step_ConfidenceDrag_DrawsEachInputWithoutTransition
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag
- Step_Hold_KeepsPendingTransition
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph              (DEC-54)
- Step_MuDragRelease_DrawsWithMorph                                 (DEC-87)
- Step_MuDrag_BuildsWithTheHeldStackRange                           (DEC-87)

Lab04ChartModelTests
- Intervals_AreRecentIntervalsNewestAtTop
- Intervals_BelowHundred_FillFromTheTop
- Intervals_Colour_IsLab04IntervalCoveredOnly                       (R4)
- XRange_IsMuPlusMinusFourSigma                                     (DEC-87)
- XRange_IndependentOfConfidenceMethodObservationsAndProgress
- Update_WithStackRange_PacksItAtGeometryZeroAndOne                 (DEC-87)
- StackRange_IsMuPlusMinusFourSigma
- XTicks_PackedAtTickOffset
- Intervals_BeyondTheAxis_AreClampedNotDropped                      (n 2, conf 0.999)
- Intervals_WhollyBeyondAnEdge_KeepTheirRowAndCoverFlag
- SubsetNote_AboveHundredCompleted_SaysLastHundredOfN               (DS-14; the caption row, DEC-92)
- Coverage_IsRunningCoverageAtEveryKUpToPrefix                      (R3)
- Band_IsCPlusMinusOneNinetySixRootCOneMinusCOverK                  (DEC-78)
- Band_SpansEveryKToR
- Nominal_OnlyUnderNaiveZ                                           (DEC-86)
- Bias_SeriesAreRunningUnbiasedAndBiasedVariance                    (R3)
- Bias_TheoryLinesAreSigmaSquaredAndBiasedExpectation
- CoverageAndBiasYRanges_AreZeroToOneAndZeroToTwoSigmaSquared       (DEC-86)
- ProgressZero_HasAxesTheoryAndBandAndNoIntervalsOrSeries
- AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData                (DEC-54)
- Update_CopiesSeries_HeldViewNeverReadsTheRun
- Pack_RoundTripsThroughLayoutV5KindIntervals
- Pack_GeometryHeaderIsSeventeenLong
- Pack_NominalConfidenceInGeometryUnderNaiveZ
- Pack_IntervalsCarryLowerUpperCoveredAndReplicate
- Compact_HasStackOnly
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab04ReadoutRollTests
- Readouts_CoverageWithBothCountsAgainstTheoreticalCoverage
- Readouts_MeanWidthAgainstExpectedWidth
- Readouts_VarianceMeansAgainstSigmaSquaredAndBiasedExpectation
- Readouts_AtZeroReplicates_UndefinedNeedingOne
- Readouts_Provisional_MarksEmpiricalValuesOnly                     (DEC-45)
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- Readouts_Replicates
- PhoneStrip_IsReplicatesCoverageWidth                              (DEC-89)

Lab04LinkNoticesTests
- RejectedConf_NamesConfidenceLabel
- RejectedMethod_NamesMethodLabel

Lab04TextTests
- Undefined_NeedsOneReplicate_IsVerbatim
- WorkWarning_UsesTimesSignAndReadsDraws
- TryThisAndPresets_PromiseNoExactOutcome
- Explanation_StatesACompletedIntervalEitherCoversOrNot             (LAB04-3)
- Theory_ShowsNoIntervalForTheVariance                              (LAB04-4)
- Announcement_NamesEveryPairWithItsTheory
- Summary_AtZeroAndAtOneOrMore                                      (DEC-89)
- MethodHelper_FollowsTheChoice                                     (DEC-88)

MethodologyTextTests
- Lab04_StreamsAndMethods_AreVerbatim                               (DEC-93)

LabCatalogueTests
- Built_HasLab01ToLab04InOrder                                      (DEC-91)
- Lab04_HasPrerequisitesMinutesAndQuestion                          (DEC-75)
- Featured_IsStillLab01ToLab03                                      (DEC-91)
- Hero_IsStillLab01                                                 (DEC-91)

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab04_WorkWarningLevel_IsNStarValue                               (R1; replaces Q-015's initial value check)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab04)
- Get_EstimationAndConfidenceIntervals_RendersTitleExplanationAndFormulasOnTheServer
- Get_EstimationAndConfidenceIntervals_PrerendersTheIslandAsWebAssemblyComponent
- Get_EstimationAndConfidenceIntervals_PrerendersControlsDisabled
- Get_EstimationAndConfidenceIntervals_WithQuery_PrerendersThatState
- Get_EstimationAndConfidenceIntervals_InvalidQuery_PrerendersTheNotice
- Get_EstimationAndConfidenceIntervals_HasNoscriptNotice
- Get_EstimationAndConfidenceIntervals_PrerendersStackCoverageBiasAndReadouts  (and the canvas data attributes)
- Get_EstimationAndConfidenceIntervals_PrerendersCoverFlagsFromTheEngine        (R4; data-miss count = rows with data-covered="0")
- Get_EstimationAndConfidenceIntervals_WideIntervals_PrerendersChevrons         (n=2&conf=0.999&reps=20&t=20)
- Get_EstimationAndConfidenceIntervals_PrerendersMethodControl                  (with the helper line; the conf field "0.95")
- Get_EstimationAndConfidenceIntervals_DefaultQuery_HasNoWorkWarning
- Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersWorkWarning  (only if N* < 400 000)
- Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts (only if N* < 400 000)
- Get_EstimationAndConfidenceIntervals_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                (existing, now covers the route)
- Get_Labs_ListsLab04CardAfterLab03WithMetaLine                     (DEC-91)
- Get_Labs_Lab04CardPreview_PrerendersCompletedIntervalStackSvg     (DEC-33)
- Get_AnyPage_LabsMenuListsLab04                                    (DEC-91)
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                    (changed: four)
- Get_Home_FeaturesThreeLabsWithoutLab04AndHeroStaysLab01           (DEC-91)
- Get_Methodology_HasLab04StreamsAndStudentT                        (rule 10)
```

**Test sizes** (the user's rule, 2026-10-19): unit and host tests use the defaults or small sizes
(`n <= 20`, `R <= 300`) except where a rule names a size; a test that names the maximum (n 200, R
2 000) runs it once.

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium (Firefox only if a local build is available without a download),
   enforced CSP: no console error or violation; the three plots side by side and stacked at
   viewports 767, 768, 1199, 1200 and 1440 px; the stack at 320 and 375 px (at least 250 px tall,
   rows readable); the stack newest on top with the miss column, chevrons, the caption row and the
   "Last 100 of N" note; the module's kind-4 `sameShape`/`between` (morphs, grows, cross-fades),
   the side-by-side gutters and LAB02's band unchanged after the `drawBand` helper refactor; the conf drag
   stretching every interval with colour changes exactly at μ (try-drag-confidence); the μ/σ drag
   over the held axis and the release morph; the method morph and the nominal line under z; the
   bias chart's labels apart; presets, Try this, playback and shortcuts, Share and Copy, the three
   layouts and 320 px reflow, reduced motion, both themes, the card preview, About, the Labs menu,
   the home unchanged; LAB01-LAB03 unchanged (briefly).
2. **Determinism** - browser readouts at three states (defaults; `try-naive-z`; n 200, R 2 000,
   conf 0.999) against the desktop .NET values within 1e-9 relative.
3. **Performance** (R1; default proposed by tech-lead) - `measure.mjs` gains `PAGE04` and `l4-`
   cases. x6 only, 3 repeats, median (Q-012's method), no reruns of a noisy run (it is reported):

   | Case | Setup | Gate |
   |---|---|---|
   | `l4-drag-conf-default` | n 10, R 200 | <= 70.3 ms (Q-014's affine-drag gate) |
   | `l4-drag-conf-max` | n 200, R 2 000 | <= 70.3 ms |
   | `l4-drag-n-max` | n 2 -> 200 at R 2 000, holds | <= 82.1 ms; a miss is DEC-68's residual |
   | `l4-playback-64x-default` | n 10, R 2 000 | reported (p95 against 33 ms) |
   | `l4-seed-default` | 3 clicks | longest task no worse than Q-016's recorded `l3-seed-default` |
   | `l4-method-default` | 6 clicks t/z | longest task no worse than Q-014's `l3-show-default` |
   | `l4-step-max` | n 200, R 2 000, t 1 000 | reported against 100 ms (ENG-62) |
   | `l4-reopen-default` | default to default with `s=7` | <= 1 100 ms to final draw, <= 950 ms longest task |

   N\* (R1; decided by tech-lead's review): probes 100 000 (n 50 x R 2 000), 200 000 (n 100),
   400 000 (n 200); one release per probe - an `n` flick from rung 0 (n = 2) to the probe's rung,
   from the query `n=2&reps=2000&t=2000`, so the n change sets Ready to 0 while progress is 2 000 and
   the release must fill to the final draw; pass when it reaches the final draw within 500 ms at x6
   (ENG-61); bisect from 200 000 (pass: probe 400 000; fail: probe 100 000), at most 2 sizes, 3
   repeats. A `reps` flick measures no fill (progress stays at the old value and the fill behind it
   draws nothing; Q-014's 60-65 ms reps-flick figures were such a non-measurement), so it is not
   used. `Lab04.WorkWarningLevel` is the largest passing size; below 100 000 is a finding (R1). Left
   out: mu/sigma drags (less work than conf), presets (the conf path), the speed change
   (lab-generic), a separate reps drag (the n drag's path). Run count: 24 gate + 6 N\* + 2 memory =
   32 runs, about 27 min plus one publish, under 1 h; no reruns of a noisy run.
4. **Memory** - `l4-memory-default` and `l4-memory-growth` (n 2 -> 200 at R 2 000 over rungs 2, 5,
   10, 20, 50, 100, 200), x1: JS heap plus .NET linear memory at most 256 MB (ENG-65).

## Results (task 11, 2026-10-19)

Uninstrumented Release publish of the standalone Quant.Bff, Production, system Chrome 155 headless,
GPU on; idle rAF 32.4-32.6 ms in every run; x6, median of 3 repeats (08-Testing-Strategy's method),
no reruns. LAB02 and LAB03 reference cases measured in the same session (1 repeat).

| Case | Gate | Result | Verdict |
|---|---|---|---|
| `l4-drag-conf-default` | <= 70.3 (same session `l2-drag-mu-10k` 63.8) | 77.8 (79.4 / 72.5 / 77.8) | miss - DEC-68 |
| `l4-drag-conf-max` | <= 70.3 | 85.3 (88.5 / 85.3 / 79.5) | miss - DEC-68 |
| `l4-drag-n-max` | <= 82.1 (same session `l2-drag-p-10k` 78.4) | 118.0 (118.0 / 124.6 / 112.7) | miss - DEC-68 |
| `l4-playback-64x-default` | reported against 33 | 50.6 (p50 14-15) | reported - named |
| `l4-seed-default`, longest task | no worse than `l3-seed-default` (same session 115.9) | 117.6 (later clicks 59.8-63.8) | within noise - cold first click (Q-016) |
| `l4-method-default`, longest task | no worse than `l3-show-default` (same session 125.7; Q-014's 78.3 was taken at an 18 ms rAF before Q-016's reading, not comparable) | 128.7 (later clicks 55.6-61.8) | within noise - cold first click (Q-016) |
| `l4-step-max` | reported against 100 | 72.7 | within ENG-62 |
| `l4-reopen-default`, to final draw / longest | <= 1 100 / 950 | 774.3 / 664.0 | pass |

- **N\* = 100 000** (x6, n flick from n = 2 at R 2 000, last input / release to final draw, ms,
  median of 3): 100 000 (n 50) 392.7 / 187.7 - pass; 200 000 (n 100) 547.3 / 336.8 - miss. The
  release is dispatched 200-256 ms after the last input because the main thread is still on the n
  change, so ENG-61 is read from the last input (decided by tech-lead). 400 000 is not probed (the
  bisection's fail branch). `Lab04.WorkWarningLevel` = 100 000; `try-large-n` (n 100, R 1 000) sits at
  the level, so no curated item changes. The above-level host tests stay in *Acceptance*.
- **Caps** unchanged: hold 20 000 (hold frames p50 21-29 ms at x6), preview 10 000, refill = hold;
  each above its floor.
- **Memory** (x1, JS heap plus .NET linear memory): default 53.1 MB; growth path n 2 -> 200 at R
  2 000 87.7 MB - under 256 MB (ENG-65).
- **Named residuals**, with causes:
  - The conf drag carries DEC-68's fixed per-input cost. Its .NET frame at the default equals
    LAB02's affine drag (17.9 vs 18.8 ms mean per update); the excess is rendering, style/layout/paint
    13.4 vs 9.1 ms (three plots and readouts that change on every input), plus about 1.6 ms of task
    overhead. At n 200, R 2 000 the frame grows by 8.1 ms (the O(R) recount and the 100-interval
    stack); removing that would not bring the drag under 33 ms, so no lever was added (tech-lead).
  - The n drag carries DEC-68's cost plus the hold fill per rung (animation frame 36.1 ms mean).
  - On the New seed and Method clicks, the cold first click is Q-016's residual (1).
  - In 64x playback a few heavy frames set the p95, as in Q-012 and Q-014.
- **Not verified**: whether LAB03's recorded N\* of 200 000 (read from the release, Q-014) also holds
  read from the last input; noted in 05's *Current state*, not measured here.

- **Manual check 1** (task 12, headless system Chrome, CSP enforced as served): passed. No CSP
  violation or page error (one 404 per context, the favicon as before); no horizontal overflow on
  LAB02-LAB04 at 320, 767, 768, 850, 1000, 1199, 1200 and 1440 px; the small plots stack at 767 and sit
  side by side from 768; the legend after all three charts; phones show a 250 px stack with the miss
  column, caption row and axis; newest on top, miss marks and colours from Covered, chevrons at both
  edges (n 2, conf 0.999); the conf drag stretches every interval with colour switches exactly at μ and
  the link reads `conf=0.62`; the μ drag holds the axis and morphs on release with coverage unchanged;
  the method switch shows the nominal line and legend entry; the bias end labels apart (tight at 1280);
  LAB02's band unchanged after the `drawBand` refactor; playback, Step, shortcuts, presets, Try this and
  Share; dark theme; reduced motion; the card preview, About (four labs under *Available now*), the Labs
  menu and the home. Found and fixed in task 12: the lab header's Share row ran off the page at 768-950
  px under LAB04's long title (`.quant-lab-share` now `flex: 1 0 auto`, wrapping under the title); the
  bias y title ran into its heading at narrow widths, so it is "Variance" (DEC-95, product-owner).
- **Manual check 2** (determinism): bit-equal - every interval's bounds and flags, every point of the
  three series and the theory geometry match a desktop .NET run of the engine on the browser's own query
  at the defaults (and t = 200), `try-naive-z`, and n 200, R 2 000, conf 0.999; readouts agree at the
  four digits shown.

## Architecture docs at merge

- `05-BFF-Topology.md`: *The LAB04 page* (path, island, three plots, the held stack axis, the miss
  column, the exact model drags), layout table version 5 and kind 4, the lab-session extraction
  decision and its candidate spec, *Current state* with LAB04's results and residuals.
- `01-Solution-Structure.md`: Quant.Web's `Labs/Lab04/`.
- `08-Testing-Strategy.md`: the `l4-` cases and the N\* method for a lab without a product limit
  (the n flick only), with the note that a reps flick measures no fill and is never a gate.
- Product spec: doc 04's LAB04 pointer line to this spec's copy; `07-decisions.md` DEC-86..93
  (spec commits).

## Plan

Inside out: the layout table first, the text and controls in parallel; then the chart model and
the module's drawing (independent); the session and frame; the readouts; the components, island and
page; the catalogue and shell with the measurement script; then the profile that sets the caps and
N\*, and the manual checks. No `*.Sdk`, endpoint, migration or deployment order.

- **Start gate.** Code starts only after Q-015 and Q-016 have merged; this branch is rebased onto
  `main` then, and every task's base is the rebased head. Q-015 merges only after this spec has
  passed review (DEC-74). Task 9 exists only if Q-016's lever 8 landed; otherwise it is struck
  through with that reason and ticked, its tests leaving *Acceptance* in the same commit.
- **One-way door**: the public path (task 7).
- **Shared files.** `StageLayout.cs` and the module's layout tables: task 1; `lab-stage.js`
  drawing: task 4 only. `Text/Lab04Text.cs`, `Formulas`, `CatalogueText`, `MethodologyText`: task 2.
  `ChartTicks.cs`: task 3. `LabCatalogue.cs`, `LabPreview.razor`, `Methodology.razor` and the shell
  host tests: task 8. `measure.mjs` and the perf README: task 10. `Lab04.cs` (the level) and
  `LabDefinitionTests.cs`: task 11.
- **Test sizes**: the defaults or `n <= 20`, `R <= 300` except where a rule names a size; a task
  runs only the affected test projects while working and the solution build and tests once before
  its commit.
- **Perf** (task 11): x6 only, 3 repeats, no reruns, 32 runs, under 1 h with an up-front run count;
  partial results reported at checkpoints.
- **Waves**: {1, 2} -> {3, 4} -> {5} -> {6, 9} -> {7} -> {8, 10} -> {11} -> {12}.

## Tasks

- [x] 1. Layout table version 5: `StageLayout` (`Version` 5, `KindIntervals` = 4, kind-4 index
  constants, `IntervalsGeometryHeaderLength` = 17) and the module's layout tables and version, no
  drawing yet; the version literals in the LAB01-LAB03 chart model tests. Tests: `Version_IsFive`
  (renamed), the changed `Lab01ChartModelTests` / `Lab02ChartModelTests` / `Lab03ChartModelTests`
  round-trip tests. - Depends on: none
- [x] 2. `Text/Lab04Text` (the *LAB04 copy* and canvas words, verbatim), `Formulas.Lab04Theory`,
  `CatalogueText`'s LAB04 entries, `MethodologyText`'s *Methodology copy* (a)-(f), and
  `Lab04Controls`. Tests: every `Lab04ControlsTests`, `Lab04TextTests` and `MethodologyTextTests`
  name. - Depends on: none
- [x] 3. `Lab04ChartModel` (`StackRange`, `Update` with the stack range, the stack, series, band,
  nominal, `XTicks`, `NotComputed`, `Pack` into v5 kind 4, `Unpack`) and `ChartTicks.Spread`.
  Tests: every `Lab04ChartModelTests` and `ChartTicksTests` name, and
  `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices` (changed: covers kind 4). - Depends on: 1, 2
- [x] 4. The module's kind 4 in `lab-stage.js`: `measure()`'s branch (viewport switch, gutters,
  heading and caption rows, the miss column), `intervalsYLabels`, `drawIntervalsFrame` (segments,
  chevrons, miss marks, mu, caption, band, nominal, bias lines and spread end labels), `sameShape`
  and `between` for kind 4, the `drawBand` helper, `spread()`, `drawPlotAxes`' y-title x,
  `positive`/`negative` tokens. No unit tests (module; manual check 1). - Depends on: 1
- [x] 5. `ILab04Computation`, `Lab04RunComputation`, `Lab04Session` (fill plan with `n + 1` items
  per unit, caps at their floors, holds, `HeldStackRange`, transitions, the level seam, work warning,
  DEC-54 before live), `Lab04LinkNotices`, `Lab04StageFrame`. Tests: every `Lab04SessionTests`,
  `Lab04StageFrameTests` and `Lab04LinkNoticesTests` name. - Depends on: 2, 3
- [x] 6. `Lab04ReadoutRoll` (readouts, phone strip, DEC-45 marks). Tests: every
  `Lab04ReadoutRollTests` name. - Depends on: 2, 5
- [x] 7. The components (`Lab04Stage` with the canvas words, `Lab04StageLegend`, `Lab04StageSvg`,
  `Lab04Panel` with `LabWorkWarning`, `Lab04Readouts` with `Flush` and `LabLiveRegion`,
  `Lab04TheoryBlock`, `Lab04WhatYouSee`), the island `Lab04Lab.razor` (the warm-up hook if Q-016's
  lever 8 landed) and the page `EstimationAndConfidenceIntervals.razor`; doc 04's LAB04 pointer
  line. Tests: the `QuantBffHostTests (Lab04)` names except the catalogue, menu, About, home,
  Methodology and above-level ones, and `Get_EveryComponentRoute_SetsOnlyAllowListedCookies`.
  **One-way door: the public path.** - Depends on: 3, 4, 5, 6
- [x] 8. Catalogue and shell: `LabCatalogue` (LAB04 entry and hero query), `Lab04Preview` and
  `LabPreview`'s case, `Methodology.razor` rendering (a)-(f). Tests: every `LabCatalogueTests` name,
  `Get_Labs_ListsLab04CardAfterLab03WithMetaLine`, `Get_Labs_Lab04CardPreview_PrerendersCompletedIntervalStackSvg`,
  `Get_AnyPage_LabsMenuListsLab04`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`,
  `Get_Home_FeaturesThreeLabsWithoutLab04AndHeroStaysLab01`, `Get_Methodology_HasLab04StreamsAndStudentT`.
  - Depends on: 7
- [x] 9. ~~(only if Q-016's lever 8 landed) `Lab04WarmUp`.~~ Not built: Q-016's lever 8 did not land
  (R8 failed; Q-016 open question 9), so there is no warm-up to copy. - Depends on: 5
- [x] 10. `measure.mjs`: `PAGE04`, the `l4-` gate cases, the N\* n flicks and the memory cases, and
  the README rows. No unit tests (manual tool). - Depends on: 7
- [x] 11. Profile and N\*: the caps measured and set, N\* bisected by the n flick,
  `Lab04.WorkWarningLevel` set to it, the gates and memory measured (manual checks 3 and 4), results
  recorded; if the level comes out below 400 000, the two above-level host tests
  (`Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersWorkWarning`,
  `Get_EstimationAndConfidenceIntervals_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts`),
  otherwise they leave *Acceptance* in this commit. Tests: `Lab04_WorkWarningLevel_IsNStarValue`.
  Time budget under 1 h. - Depends on: 8, 9, 10
- [x] 12. Manual checks 1 and 2 (browsers, determinism), recorded. - Depends on: 11

## Open questions

Answered:

1. **Page structure** - LAB03's per-lab set copied for LAB04; no lab-generic session; "lab session
   extraction" a candidate Tier 2 spec after this one. Decided by tech-lead (closes DEC-74's
   question).
2. **Stage** - layout v5 with kind 4 (the stack, two small plots in one canvas, packed series, no
   decimation). Default proposed by tech-lead.
3. **Layout** - the stack as the stage, coverage and bias under it side by side from 768 px,
   stacked below, always shown; card stack only. Default proposed by product-owner - DEC-86.
4. **The stack** - fixed 100 rows newest on top, colours from Covered, the miss column, chevrons,
   ±4σ axis held during a μ/σ drag, the subset note. Default proposed by product-owner - DEC-87.
   Tech-lead's ±3σ default yielded to product-owner's ±4σ (a product question).
5. **Panel** - the conf ladder (more travel near 0.99; tech-lead's linear grid yielded), the n
   ladder, Method segmented with a helper line. Default proposed by product-owner - DEC-88.
6. **Readouts, announcement, summary, legend, axes** - as *LAB04 copy*. Default proposed by
   product-owner - DEC-89.
7. **Copy** - verbatim as *LAB04 copy*. Default proposed by product-owner - DEC-90.
8. **Catalogue and shell** - after LAB03; featured stays three (DEC-32); hero LAB01. Decided by
   product-owner - DEC-91.
9. **Fill, caps, holds, before live, the level seam** - as rules 1-3. Decided by tech-lead (rules),
   default proposed by tech-lead (caps, seam).
10. **Performance and memory** - the `l4-` cases, the N\* bisection, Q-012's gates. Default proposed
    by tech-lead, under 1 h by the user's rule.
11. **Fonts** - the subscripts fall back, as LAB02's and LAB03's do. Main agent.
12. **Stack sizing, caption row, legend and card** - 100 rows at every width with a 250 px floor and
    a thickness clamp; the "Last 100 of N" note, "μ" and "miss" in a reserved caption row above the
    plot (replacing DEC-87's "top-left", which would cover the newest rows); one legend after all
    three charts in three groups; the card draws segments, the mu line and chevrons only. Default
    proposed by product-owner (stack, legend), decided by product-owner (caption row, card) -
    DEC-92 (refines DEC-86, DEC-87). Fewer rows on phones would have reversed DEC-87.
13. **Methodology copy** - (a)-(f) verbatim. Decided by product-owner - DEC-93.
14. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: 1 − α moved
    from the Int32 layout (it would truncate to 0) into geometry `[16]`, the header 17 long; the
    held stack axis given a mechanism (`HeldStackRange`, set at a mu/sigma drag start, a morph asked
    on release, `StackRange` and `Update(..., stackRange)`), since `EndMove` set no transition and
    the axis would jump; conf rungs rounded to the double nearest each literal, since
    `DragValue` returns the rung unrounded and "conf=0.9500000000000001" would reach the link; N\*
    by the n flick alone (a reps flick measures no fill), 32 runs; the 768 px switch on the viewport
    (`wideQuery`, `md:`), not the stage width; `measure()`'s kind-4 branch (gutters, heading and
    caption rows, small plot heights, `drawPlotAxes`' y-title x); the miss column outside the
    viewBox; the phone stack floor; the canvas words as data attributes; `ChartTicks.Spread` for the
    end labels; rule 1 reworded (when DEC-44's preview can appear; a Continuous plan still fills
    towards Max); the level seam read everywhere through the session; chevrons and clamping made
    explicit; tests added for each, the version literals named, and the module-only behaviour named
    in manual check 1; 64x playback reported, not gated. Main agent: none beyond these.

Decided after task 11: ENG-61 for the LAB04 n flick is read from the last input to the final draw -
the flick releases at once, and the delay before the release is dispatched is the page's own work,
which the user waits through; Q-011's release reading applies only where that gap is idle frame
pacing (tech-lead). The conf-drag misses are DEC-68's named residual, with no lever (tech-lead). The
above-level summary gets its own sentence (DEC-94, product-owner), added in task 11.

Shell detail settled in task 8 (main agent): About's *Next* text drops "Estimation and confidence
intervals" when LAB04 moves under *Available now* (DEC-34; Q-014 task 10 made the same edit for LAB03),
so rule 8's "no code change" holds for the lists but not for that sentence; the top-bar host test's
expected menu gains LAB04 too.

Page details settled in task 7 (main agent): every interval, also one wholly beyond an edge, is one
`<line data-segment data-covered data-replicate>` (zero length then, its chevron alone), so the
`data-miss` count equals the rows with `data-covered="0"`; the SVG's miss column is its own absolutely
positioned `<svg viewBox="0 0 8 400">` in a fourth grid column; the caption row's element is
`data-stack-labels` (a name containing "data-caption" clashes with the existing no-caption checks);
the SVG spreads the end labels for a worst-case 15 rem container; the canvas words are checked by a
host test rendering `Lab04Stage` (the prerender has no module); LAB04's island has no stop cue, no Show
control and no size-driven panel refresh (only `LabWorkWarning` refreshes); the Theory block shows both
methods and never re-renders. Above the level the summary would use the r = 0 sentence ("0 / R"
replicates) - unreachable at level 400 000; task 11 revisits it if it lowers the level.

Session details settled in task 5 (main agent): before any result exists, the DEC-54 model is built
from the current parameters' own stack range, not a held one (there is no data to move across it);
LAB04 has no constraint, so a constraint or choice refusal cannot occur and throws rather than mapping
to a LAB03 message; session tests that need several frames use a small `FillPolicy` and a computation
that limits one fill, and only `Step_UsesLab04Caps` runs R = 2 000 once. The acceptance note of
`ConfidenceDrag_CanonicalQueryHasShortConf` used the default 0.95, which a link omits; it now names
0.93.

Chart model details settled in task 3 (main agent): `ILab04Computation` is created in task 3 with
the three running accessors the chart model reads (`RunningCoverage`, `RunningUnbiasedVariance`,
`RunningBiasedVariance`), because `Lab04ChartModel.Update` names it; task 5 extends it with the run
members. The geometry after the 17-long header is intervals (4 each), coverage (P), unbiased (P),
biased (P), band (B), stack ticks, each read through its layout offset. A compact model packs P = 0,
B = 0 and both small-plot heights 0 (the stack only), as do the DEC-54 model's series (P = 0 with
Prefix = progress); geometry [16] always holds 1 - alpha, drawn under naive z only. `Segments()` gives
each interval's clamped ends, chevron flags and "wholly beyond" for the SVG.

Module details settled in task 4 (main agent, within tech-lead's design): the canvas data
attributes are `data-axis-x`, `data-axis-y` (stack), `data-coverage-axis-x`, `data-coverage-axis-y`,
`data-bias-axis-x`, `data-bias-axis-y`, `data-coverage-heading`, `data-bias-heading`,
`data-label-miss`, `data-label-mu`, `data-label-nominal`, `data-label-unbiased`, `data-label-biased`,
`data-label-sigma-squared`, `data-label-biased-target`, `data-subset-note` ({0} filled by `plain()`),
`data-caption` and the shared `data-tag-*`; `spread()` (and `ChartTicks.Spread`) sorts by position
(ties in input order), clamps into [0, length], a pass down to at least the previous + minGap, caps
the last at length, a pass up to at most the next - minGap, a final clamp, results in input order;
small-plot ticks are coverage 0, 0.2 .. 1, bias `ticks(0, 2 sigma^2, 5)`, x LAB02's linear
`ticks(1, R, 8, 1)`, and R = 1 maps x over [1, 2] with the single tick 1 (the SVG the same); the two
bias series' end labels sit at their last point r = P, sigma^2 and (n - 1)sigma^2/n at r = R, all at
the caption size, right-aligned at the plot edge minus one column gap, just above their line; the
caption row's three words use the caption size in text-muted, and "μ" moves right of the note when
they would overlap; chevron arms clamp(pitch, 2, 4) px; adjacent miss marks join; compact draws only
segments (1 px), the dashed μ line and chevrons; the theory dash [8, 5], the dotted (n - 1)sigma^2/n
[0, 5] with round caps.

Start gate (2026-10-19, after Q-015 merged as PR 136 and Q-016 as PR 137; branch rebased onto
`main`): every engine member this spec names exists as named (`Lab04Run.Interval`,
`RunningCoverage`, `RunningUnbiasedVariance`, `RunningBiasedVariance`, `Unfilled`, `Snapshot`,
`Provisional`; `Lab04Snapshot.RecentIntervals`; `Lab04Interval.Covered`), and Q-016 left
`LabWorkWarning` and the panel refresh rule (the panel renders on a size release) but no warm-up
and no hidden sliders, so task 9 is struck and the island has no warm-up hook. Main agent.

Open: none.
