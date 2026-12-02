# Q-022 - The LAB06 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab06.WorkWarningLevel`'s value, and Lab06's default M and curated sizes per DEC-151), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/random-walks`, DEC-131), adds a chart kind to the stage
module's layout table (version 7), and sets LAB06's performance and memory acceptance with its N\*
(Q-021 R1). When the tier is unclear the higher one is taken (CLAUDE.md).

The second spec of DEC-130's set: **Q-021** (LAB06 model, computation and link; branch
`spec/Q-021-lab06-model`, Accepted) and **Q-022** (this page); Q-023 and Q-024 are LAB07's pair. This
page stands on **Q-019** (lab session extraction, the base types) and **Q-020** (the LAB05 page:
layout version 6, `measureSmallPair`, LAB05's catalogue entry), both merged, and on **Q-021**, not
merged yet.
Q-021 merges only after this spec has passed `/spec-review`. This spec's code starts only after
**Q-019, Q-020 and Q-021 have merged**, on a branch rebased onto `main` then, behind a **start gate**
that re-checks every type and member named here that exists only in those specs today and fixes any
drift in a spec commit before code. The start gate re-checked Q-019's and Q-020's members against
`main` on 2026-10-19 (*Open questions* 12); Q-021's are re-checked when it merges. LAB06 is listed in the catalogue, the Labs menu and About only when
this spec merges (DEC-33). By the user's instruction of 2026-10-19 these specs are designed now and
**no code is written** until the user says so: this spec stops at Accepted. Decisions of this spec are
DEC-140..154 (DEC-140..152 used).

## Problem

Q-021 specifies LAB06's engine - `Lab06Run`, `Lab06Snapshot`, `Lab06Theory` and `Lab06.Definition`
with its product limit and link - and Q-019 the shared session, frame and control table a new lab
builds on (Q-019 DEC-113). Nothing shows LAB06. Q-021 left five requirements on this spec
(*Requirements on Q-022*):

- **R1** measure N\* at x6 from 500 000 (up to 1 000 000, 2 000 000; down to 250 000, 100 000) by a `paths` flick at K fixed
  with t = K and a `p` release at the same size, the worse of the two deciding each probe (Q-021's R1 as
  amended for this page) and retune
  `Lab06.WorkWarningLevel` (initially 500 000); check once that a `p` drag at the defaults holds
  ENG-61 at x6 with the progressive preview;
- **R2** a step costs `M` items; a `p` change sets `Ready` to 0 and refills (ENG-14's preview prefix);
- **R3** every readout and both small charts come from the snapshot over all `M` paths; only the paths
  chart draws the first 200, reading `Position(j, i)`;
- **R4** the panel reads `Lab06.Definition.EffectiveMax(id, values)` for `steps` and `paths` and stops
  a drag there;
- **R5** the position chart maps an up-count `j` to `2j - k`, bars from `Positions`, theory from
  `PositionMasses`.

On the page side Quant.Web has per-lab sets for LAB01-LAB05 and six chart kinds (layout version 6): none draws hundreds of walks with a band, a lattice distribution of positions and a histogram
of fractions with the arcsine law.

## Outcome

- `/labs/random-walks` is a server-rendered page whose island prerenders as inline SVG and goes live in
  WebAssembly on the Canvas 2D stage: the paths chart as the stage, the position distribution and the
  time above zero under it, the panel, readouts, playback, Try this, presets, Share and Copy - the
  LAB05 page's behaviour on Q-019's base types.
- Playback advances all walks together at 25 steps/s (1x); the paths grow to the right, the position
  distribution and the time-above-zero histogram follow the current step.
- Dragging Up-probability p replays every walk from the same draws (R2): the view shows the progressive
  preview of the first steps during the drag, over held axes, and refills on release; the axes morph on
  release (DEC-141).
- The panel never offers `K x M` above 5 000 000 (R4); a typed value over it is refused with the
  product-limit message; the work warning shows above `Lab06.WorkWarningLevel`.
- LAB06 is listed after LAB05 in the catalogue, the Labs menu and About's *Available now*; the featured
  labs stay LAB01-LAB03 and the hero stays LAB01 (DEC-147).
- Measured at x6 by Q-012's method, LAB06 meets the gates in *Acceptance*; N\* is recorded and
  `Lab06.WorkWarningLevel` set to it; memory stays under 256 MB.

## Out of scope

- **The engine** (Q-021) and **the base types** (Q-019, Q-020): anything this page finds missing is a
  finding for the main agent, an amendment there, not code here.
- **A generic island, panel, readouts or chart model**: the islands stay per lab (Q-019 DEC-111); LAB06
  copies LAB05's Razor set.
- **Per-path, per-bar tooltips**, a choice of highlighted path, a log axis: none (DEC-86's rule,
  DEC-131).
- **A cheaper `p` drag** (stored uniforms, an incremental flip of the steps between the old and new p):
  Q-021 *Out of scope*; at the defaults a `p` drag previews (rule 1) and a miss is DEC-68's residual.
- Any change to LAB01-LAB05's pages beyond the shared catalogue, menu, About and the layout version
  bump.
- A compute worker or AOT (O-08 open).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 7, and the plain C# types below. Members marked *(Q-021)* exist only in that
spec today; those marked *(Q-019)* or *(Q-020)* are on `main` (checked at the start gate).

### Page and island

- Quant.Bff `Components/Pages/Labs/RandomWalks.razor`, `@page "/labs/random-walks"` (`Lab06.Slug`
  *(Q-021)*), in the shape of `HypothesisTests.razor` *(Q-020)*: title and description from
  `Lab06Text`, the header, *What you see*, the island, Theory, caveats; noindex, the per-request nonce,
  no cookie, no new CSP source. **One-way door: the public path.**
- The island `Labs/Lab06Lab.razor` and its page-level components in `Labs/`: `Lab06Panel`,
  `Lab06Stage`, `Lab06StageLegend`, `Lab06Readouts`, `Lab06TheoryBlock`, `Lab06WhatYouSee`; per lab in
  `Labs/Lab06/`: `ILab06Computation`, `Lab06RunComputation`, `Lab06Session`, `Lab06StageFrame`,
  `Lab06ChartModel`, `Lab06Controls`, `Lab06LinkNotices`, `Lab06ReadoutRoll`, `Lab06StageSvg`,
  `Lab06Preview`. Text in `Text/Lab06Text` and `Formulas.Lab06Theory`. The Razor files are copies of
  LAB05's structure *(Q-020)*; the session and frame derive from Q-019's base.
- Reused as they are: the leaf components and policies Q-020 lists, `StageLayout` (version 7 below),
  Q-019's `LabSession`, `LabStageFrame`, `ILabChartModel`, `LabControlTable`, `LabText` *(Q-019)*, and
  the module's `measureSmallPair` *(Q-020)*.

### The per-lab contract (Q-019 DEC-113)

- `ILab06Computation : ILabComputation<Lab06Parameters, Lab06Snapshot>` *(Q-019 base)* plus
  `int Position(int path, int step)` *(Q-021)*; `Lab06RunComputation` over one `Lab06Run`, created
  with `Unfilled` on the first `Retarget`.
- `public sealed record Lab06Result(Lab06Snapshot Snapshot, Lab06Parameters Parameters)`.
- `public sealed class Lab06Session : LabSession<Lab06Parameters, Lab06Snapshot, Lab06Result,
  ILab06Computation>`: consts `StepsPerSecond = 25`, `PreviewItemsPerFrame`, `HoldItemsPerFrame`,
  `RefillItemsPerFrame`, `RelativePath`; a private ctor calling `base(Lab06.Definition, computation,
  workWarningLevel, RelativePath, "LAB06")` then `Initialise`; static `Open(string?,
  ILab06Computation? = null, int workWarningLevel = Lab06.WorkWarningLevel)` and `FromLink`; public
  `IsProvisional`, `Prefix`, `Theory`, `WorkWarning`, `HeldAxes`, `EffectiveMax(id)`, `StopAt(id,
  current, proposed)`.
- Hooks:

  | Hook | LAB06 |
  |---|---|
  | `ParametersFrom` | `Lab06Parameters.From` |
  | `SizeOf` | K |
  | `UnitsPerSecond` | 25 |
  | `ItemsPerUnit` | M (R2) |
  | `WorkTotal` | `(long)K * M` |
  | `LinkNotices` | `Lab06LinkNotices.For` (with the dropped-`paths` or dropped-`steps` notice) |
  | `ResultOf` | `new Lab06Result(snapshot, parameters)` |
  | `TransitionBetween` | seed and `steps` cross-fade (a K change changes the x axis and the grid, as LAB02's n); `p` morphs; `paths` grows; a drag asks for none |
  | `MessageFor` (instance) | `ConstraintViolated` on `steps` or `paths` gives `Lab06Text.ProductLimitMessage(id, otherSize, (long)EffectiveMax(id))`; `NotAChoice` throws; else the range or whole-number message |
  | `IsContinuous` | default (Model class): `p` continuous; `steps` and `paths` held |
  | `OnMoveStarting(id)` | `p`: `HeldAxes = Lab06ChartModel.AxesFor(Parameters)` before `ApplyValues` (Q-019 rule 3a); records `_moveBeganComplete = IsRunCompleteForCurrentInputs()` and the start K and M (LAB02's rule) |
  | `OnHeldDragStarting(id)` | none: no axis depends on M, and a K change cross-fades per ready rung |
  | `ReleasesIntoAfterMove()` | `_moveBeganComplete` and neither K nor M grew during the move (LAB02's non-affine rule: a `p` change refills, so its release takes the refill cap) |
  | `OnMoveEnded()` | clears `HeldAxes` and `_moveBeganComplete`; `RequestTransition(Transition.Morph)` when the held axes differ from `AxesFor(Parameters)` |
  | `OnDiscreteChange()` | clears `_moveBeganComplete` |
  | `OnOpened()` | clears `HeldAxes` and `_moveBeganComplete` (as LAB02/LAB03: no move state outlives a re-open) |

  `public readonly record struct Lab06Axes(double PathsYMin, double PathsYMax)`: the paths chart's y
  range, which is also the position chart's x range (DEC-141, DEC-142); the x range of the paths chart
  is `[0, K]` and the time chart's is `[0, 1]`, neither held.
- Product stop, as LAB05's: `EffectiveMax(id)` = `Lab06Controls.EffectiveMax(id, Values)` (= `Lab06.Definition.EffectiveMax`); `StopAt`
  = `Lab06Controls.ProductStop(id, current, proposed, Values)` over its private
  `LabControlTable.ProductStop` *(Q-019)*.
- `public sealed class Lab06StageFrame : LabStageFrame<Lab06Session, Lab06Parameters, Lab06Result,
  Lab06ChartModel>` with `new FillPolicy(caps)`; `BuildModel(shown)` uses `Session.HeldAxes ??
  Lab06ChartModel.AxesFor(shown.Parameters)`; `NotComputedModel` the current parameters' own axes; no
  `RepackHeld`; its constructor ends with `BuildHeldIfNotLive()`.
- `Lab06ChartModel : ILabChartModel`; `Lab06Controls` static over a private `LabControlTable`, its
  `Table` declared after `Specs` and the ladders.

### Stage module: layout v7 and the walks kind

- `StageLayout.Version` = 7 and a new kind `StageLayout.KindWalks = 6`, changed in C# and
  `lab-stage.js` in one commit; the shared header and kinds 0-5 unchanged; the version literals in the
  LAB01-LAB05 chart-model tests move to 7. **Renumbering clause** (tech-lead, DEC-130's set; review 2026-10-19): if, when the start gate
  runs, version 7 or kind 6 is already taken on `main` (a different merge order), this spec takes the
  next free version and kind in a spec amendment, and Q-024 renumbers after it.
- Kind 6's layout entries (Int32; every real value is in the geometry):

  | Index | Entry |
  |---|---|
  | [2] | DrawnPathCount D = min(M, 200) (0 under NoData) |
  | [3] | PointsPerPath P (0 at Prefix 0 or under NoData) |
  | [4] | HighlightIndex, always 0 (path 1) |
  | [5] | M (the caption "Showing 200 of {M} paths" when M > 200) |
  | [7] | K |
  | [8] | GridCount G |
  | [9] | GridOffset (= `WalksGeometryHeaderLength`) |
  | [12] | YOffset (positions, path-major, D x P) |
  | [13] | BandOffset (band half widths at the grid points, G) |
  | [14] | BarCount B (the position bars inside the axis) |
  | [15] | BarsOffset (B x (S, empirical mass)) |
  | [16] | MassOffset (B pmf values) |
  | [17] | TimeOffset (20 bin densities) |
  | [18] | SmallPlotHeight (400, both small plots) |
  | [19] | HasCaption (DEC-54) |
  | [20] | Below (positions below the axis or the engine's range) |
  | [21] | Above |
  | [22] | Flags: bit 0 Fair (p = 0.5, the arcsine curve), bit 1 NoData, bit 2 TimeEmpty (Prefix 0) |
  | [23] | unused, 0 |

- Geometry header (Float64, `WalksGeometryHeaderLength = 12`): [0..3] paths XMin (0), XMax (K), YMin,
  YMax; [4..7] positions XMin (= YMin), XMax (= YMax), 0, PositionsYMax; [8..9] time 0, TimeYMax;
  [10] the mean slope `2p - 1` (the mean line is `slope * k`); [11] the theoretical mean at the prefix
  `Prefix * (2p - 1)`. Then: grid k values x G; positions x D x P (point i at `grid[i]` for i < P - 1 and
  at Prefix for i = P - 1, LAB02's rule); band half widths `2 sqrt(4kp(1 - p))` x G; bars (S, mass) x B;
  pmf x B; time densities x 20. No ticks are packed: the module computes round ticks as the paths kind
  does.
- `measure()` gains a kind-6 branch: a lines main plot the `KindPaths` way under one always-reserved
  caption row, and the small pair from `measureSmallPair` *(Q-020)* with `captionLine` = one caption
  row (both small plots have captions); side by side from a 768 px viewport (`wideQuery`, `md:` in the
  SVG), the position chart left.
- **Compact (card) mode** draws the paths, the band and the mean line only: no labels, ticks, captions,
  counters, small plots or legend (DEC-147; `Lab06Preview` the same).
- **Tweens** (in the same commit as the v7 layout): `sameShape` gains a `KindWalks` branch - the same
  K, G and D for a morph; a grow needs the same K and G (D may differ) - and a `betweenWalks` lerps the
  geometry header, the positions of the paths both frames hold and the band; bars, masses, time bars,
  counters and flags are taken from the target frame (the bar count follows the binomial range and may
  differ between frames).

### The paths chart (DEC-141)

- x "Step k" over `[0, K]` linear, round ticks; y "Position S" from p and K only:
  `centre = K (2p - 1)`, `half = 4 sqrt(4Kp(1 - p))`, `[min(0, centre) - half - 1, max(0, centre) + half +
  1]` clamped to `[-K - 1, K + 1]`; at p 0 or 1 that is `[-K - 1, 1]` or `[-1, K + 1]` (one lattice
  half-step of padding, so a line on 0 or on K is never drawn on the frame; product-owner, review
  2026-10-19). Held during a `p` drag, morphing on
  release; a K change cross-fades.
- **Grid**: one k grid shared by every drawn path, from K only: `G = min(K + 1, GridMaxPoints)` points
  `k_i = (2 i K + G - 1) / (2 (G - 1))` in integer division (i K / (G - 1) rounded half up, exactly;
  every step when K < `GridMaxPoints`, distinct points otherwise), `GridMaxPoints = 800` (one per viewBox column; the profile may raise it
  to 1 600 if the draw fits, R3's cost is D x G `Position` reads). A path's points are its positions at
  the grid points up to the prefix, then the prefix appended when it is no grid point. A reusable model
  reads only the newly covered grid points (LAB02's rule); a `p`, seed or M change rebuilds.
- **Drawn paths**: the first `D = min(M, 200)` (DS-14); path 1 the highlight role, 2px, glow in dark
  only, legend "Path 1"; the others empirical at reduced alpha, 1px, one stroke per alpha (DEC-51's
  colours). A path beyond the y axis is clipped at the plot edge.
- **SVG stand-in size** (DEC-150; tech-lead, budget; product-owner, look). The canvas draws the full
  grid. The SVG prerender - shown until the first canvas draw and to pages without script - draws each
  path, the band edges and the band polygon at a thinned subset of the grid: indices 0, s, 2s, ... with
  `s = ceil((G - 1) / (max - 1))`, always adding the last point (the prefix), and every point when
  `G <= max`; `max` is `Lab06ChartModel.SvgMaxPoints = 201` on the stage and `CompactSvgMaxPoints = 51`
  in the card, from the pure static `Lab06ChartModel.SvgPointIndices(int count, int maxPoints)`. The same
  200 paths, colours, axes and text as the canvas. Path points are written in data coordinates (k, S),
  integers, inside a `<g transform="matrix(sx 0 0 sy tx ty)">` mapping them to the viewBox (the axes are
  affine; else `F` with 1 decimal); the clip-path stays on the outer untransformed `<g>`; strokes keep
  `vector-effect="non-scaling-stroke"`; other coordinates keep `F` and the +-1e5 clamp. Budgets at the
  defaults: the card's `<svg>` at most 128 KB of HTML, the stage's paths-chart `<svg>` at most 512 KB,
  host-tested.
- **Theory**: the mean line `k (2p - 1)` dashed theory; the band `mean +- 2 sqrt(4kp(1 - p))` a theory
  fill with 1px edges (LAB02's band), over `[0, K]` at the grid points.
- **Caption row**: "Showing 200 of {M} paths" when M > 200; the DEC-54 caption above the level.

### The position chart (DEC-142)

- x "Position S_k" over the paths chart's y range (`Lab06Axes`), so the distribution reads as a
  cross-section of the paths at the current step; y "Probability" from 0 to `1.1 x max(tallest bar,
  largest pmf value)` (DEC-73; it may rescale during playback).
- Bars: one per index `i` of `Positions.Counts` (R5): up-count `j = lower + i`, where `(lower, _) =
  new Binomial(snapshot.Prefix, shown.Parameters.UpProbability).DisplayRange` - the engine's own range,
  read as `Lab01ChartModel` reads it; the snapshot exposes no lower bound - at `S = 2j - Prefix`, 2 wide
  (the lattice spacing), height `Counts[i] / M`; `PositionMasses[i]` is the same `j`'s mass; the shown
  result's `p`, not the session's, during a `p` drag; a bar wholly outside the x axis is not drawn and its count joins
  the counters; the pmf (`PositionMasses`) as LAB01's outlined markers (DEC-72: filled means sample).
- Counters "◂ {Below} below" / "above {Above} ▸" (LAB05's): `Positions.Below` / `Above` plus the
  bars wholly outside the axis.
- At k = 0 one bar at 0 of height 1 with its marker. Caption row: "Step {k} of {K}", where k is the
  step the bars are from (the snapshot's `Prefix`), so during a preview it names the previewed step
  (product-owner, review 2026-10-19).

### The time-above-zero chart (DEC-143)

- x "Share of steps above 0" over [0, 1], ticks 0, 0.25, 0.5, 0.75, 1; y "Density" from 0 to `1.1 x
  max(tallest bar, 2.0)` (2.0 keeps the curve's middle visible; the curve is clipped at the top).
- 20 bars of width 0.05 from `TimeAboveCounts` (density `count / (M x 0.05)`), always drawn.
- At p = 0.5 (flag bit 0, from `Theory.IsFair` *(Q-021)*, so the page never compares doubles) the
  arcsine density `1 / (pi sqrt(x (1 - x)))` dashed theory over [0.0025, 0.9975], 401 points, clipped at
  the top, labelled "arcsine (large k)"; otherwise no curve and the caption "The arcsine curve applies
  only at p = 0.5."
- At k = 0 (bit 2) no bars and the caption "No steps yet.".

### The panel (DEC-144)

In definition order: "Up-probability p" slider 0..1, step 0.01, page 0.1, the field any value in
[0, 1]; "Steps K" ladder 1..20 by 1, then 25, 30, 40, 50, 60, 70, 80, 90, 100, 120, 150, 200, 250, 300,
400, 500, 600, 700, 800, 900, 1 000, 1 200, 1 500, 2 000, 2 500, 3 000, 4 000, 5 000, 6 000, 7 000,
8 000, 9 000, 10 000 (page 5 rungs); "Paths M" ladder 1..10 by 1, then 20, 30, 40, 50, 60, 70, 80, 90,
100, 120, 150, 200, 250, 300, 400, 500, 600, 700, 800, 1 000, 1 200, 1 500, 2 000, 2 500, 3 000, 4 000,
5 000 (page 5 rungs); the fields take any whole value in range; static range labels; the product stop
lands on the largest rung at or below `EffectiveMax` (`LabControls.ProductStop`; at M 600 the K stop is
8 000, below the limit's 8 333);
`LabWorkWarning` under Paths M.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape |
|---|---|
| `Lab06ChartModel` | as LAB05's (`From`, `Reusable`, `Copy`): `AxesFor(parameters)`, `Update(snapshot, parameters, ILab06Computation, Lab06Axes, Seed seed, bool compact = false)` (the seed as LAB02's model takes it, so a seed change rebuilds the drawn paths; task 5 finding), the grid and the drawn paths' points (reused buffers, only new grid points read), band and mean, the position bars, masses and counters, the time bars and the arcsine flag, `NotComputed` (NoData), `Pack`/`Unpack` into layout v7 kind 6 |
| `Lab06Controls` | the control table (DEC-144) over `LabControlTable`: p on a 0.01 grid, the K ladder, the M ladder, static range labels; `ProductStop` |
| `Lab06Session` | per the contract above |
| `Lab06StageFrame` | per the contract above |
| `Lab06ReadoutRoll` | the readouts from the shown snapshot (DEC-145) with DEC-45 marks; `PhoneStrip` |
| `Lab06LinkNotices` | as `Lab05LinkNotices`, with the dropped-`paths` and dropped-`steps` notices |

### Behaviour rules

1. **Fill** (R2; Q-021's progress contract). `policy.Plan(..., itemsPerUnit: M)`, `FillPolicy`
   unchanged. A `p` drag is Continuous: each input retargets (Ready 0) and the frame fills at most
   `PreviewItemsPerFrame`, drawing the first `Ready` steps of every path with DEC-44's provisional marks
   and the tag "Preview: first {0} of {1} steps" (at the defaults `PreviewItemsPerFrame / M` = 10 000 /
   200: "Preview: first 50 of 500 steps"); the release is AfterMove (the refill cap) when the
   move began complete and neither size grew, else Discrete (LAB02's non-affine rule). At the defaults
   (100 000 items, DEC-151) an exact `p` frame does not fit one frame, so a `p` drag at the defaults previews; on
   release the full result arrives within ENG-61's 500 ms (gate `l6-release-p-default`). `steps` and
   `paths` drags, typed sizes, playback, Step and the scrubber hold (DEC-46).
2. **Caps** in `Lab06Session`, set by the profile task: `PreviewItemsPerFrame = 10_000` (floor: one step
   of the largest M, 5 000; LAB02-LAB04's measured cap: a drag frame's fixed cost already fills the x6
   frame, `Lab02Session.cs:64-71`; tech-lead, review 2026-10-19), `HoldItemsPerFrame
   = 40_000` (floor: the 64x advance at M 500, 64 x 25/s x 50 ms (`Playback.MaxFrameMs`) x 500 =
   40 000; 16 000 at the default M 200, DEC-151), `RefillItemsPerFrame = HoldItemsPerFrame`. If the hold floor does not fit a 33 ms frame at
   x6, the 64x hold at the defaults is a named residual (Q-020's precedent above n = 124), not a lower
   cap. A cap that cannot reach its floor is a finding. Product target (product-owner): a p drag at the
   default sizes draws whole walks. The profile task raises `PreviewItemsPerFrame` to the largest value
   that holds the x6 frame budget (LAB06's item is one uniform and a compare, cheaper than LAB02's
   draw), up to 100 000 (whole walks at the defaults, DEC-151); the 10 000 start is not a ceiling, and it is raised only with a measurement
   (tech-lead). A cap below the target is DEC-68's residual, not a product finding.
3. **Before live** (DEC-54): fill completely only when `K x M <= WorkWarningLevel` (500 000, then N\*);
   above it the DEC-54 state - both axes, the mean line and the band, no paths; the position chart's
   axes and the pmf markers at the shown step (built by `NotComputed` from `new Binomial(k, p)` and its
  `DisplayRange`, the engine's own rule, since no snapshot exists), no bars; the time chart's axes with the arcsine curve at
   p = 0.5, no bars; no counters (NoData); and `LabText.AboveLevelCaption`
   *(Q-019)* in the stage; empirical readouts "—" with the reason, theory shown; the above-level summary
   sentence. The level seam through the base; above-level tests inject a lower level.
4. **Panel** (DEC-144) with the product stop on `steps` and `paths` (R4), the typed refusal with the
   product-limit message, and `LabWorkWarning` under Paths.
5. **Readouts** (DEC-134, DEC-145).
6. **Axes** (DEC-141, DEC-142, DEC-143): all from parameters only. A `p` drag holds `AxesFor`'s y range
   (and so the position chart's x range); on release a moved axis morphs; a K change cross-fades; an M
   change grows; under reduced motion every change jumps.
7. **Layout** (DEC-140).
8. **Catalogue and shell** (DEC-147): `LabCatalogue.Built` gains LAB06 after LAB05 with its card text and
   hero query `v=1&s=3f9a01c2`; `Featured` stays `Built.Take(3)`; the hero stays LAB01; About's *Next*
   sentence drops "Random walks" (after Q-020 it reads "the rest of probability and statistics: Random
   walks, Monte Carlo."; the start gate confirms the merged text); the card strings in
   `CatalogueText.Lab06Title`, `Lab06Question`, `Lab06Prerequisites`; `LabPreview` gains `case Lab06.Id`
   -> `Lab06Preview` (DEC-147's still).
9. **Determinism.** Browser readouts at three states equal the desktop .NET values bit for bit for the
   empirical values (integers and one IEEE operation, Q-021 item 5) and within 1e-9 relative for the
   theory (manual check 2).
10. **Methodology** (DEC-34, DEC-148): the paragraphs in *Methodology copy*.
11. **Fonts.** The subscripts (S_k as Sₖ) fall back as LAB04's do; formulas use MathML.

### LAB06 copy (DEC-145, DEC-146)

Held verbatim in `Text/Lab06Text` (and `Formulas.Lab06Theory`); typography as Q-017/Q-020 (" - " as
the prose dash; −, ×, ·, √, ≈, ±, π, ₖ):

- **Title** "Random walks". **Description** "Follow hundreds of coin-flip walks step by step, compare
  one walk with the crowd, and see how far a walk wanders: its spread grows like the square root of
  the number of steps."
- **Header question** "How far does a random walk wander, and how predictable is the crowd of walks
  compared to one walk?"
- **What you see** "Each path is a random walk: it starts at 0 and at every step moves up by 1 with
  probability p or down by 1 otherwise. The large chart draws up to 200 walks step by step - the first
  200 when there are more - with path 1 highlighted, the dashed line of the expected position k(2p − 1)
  and the shaded band of two standard deviations around it. Below, the position chart shows where all M walks are at the current
  step against the exact binomial probabilities, and the time-above-zero chart shows, for every walk,
  the share of its steps spent above 0. Next to the charts, each readout sits beside its theory."
- **Theory lead** "A random walk adds up independent steps of +1 and −1. With up-probability p a step
  has mean 2p − 1 and variance 4p(1 − p), so after k steps the position Sₖ has mean k(2p − 1) and
  variance 4kp(1 − p). The number of up-steps among the first k is binomial, Bin(k, p), and Sₖ is twice
  that number minus k, so Sₖ always has the parity of k."
- **Formulas** (`Formulas.Lab06Theory`, MathML): S₀ = 0, Sₖ = ε₁ + … + εₖ with εᵢ = +1 with probability
  p and −1 otherwise; E[Sₖ] = k(2p − 1); Var(Sₖ) = 4kp(1 − p); P(Sₖ = 2j − k) = C(k, j)·pʲ·(1 − p)ᵏ⁻ʲ;
  band E[Sₖ] ± 2·√(4kp(1 − p)); arcsine density 1/(π√(x(1 − x))).
- **Theory, spread** "The spread grows like √k, not like k. At p = 0.5 a walk has no drift, and after
  10 000 steps the standard deviation of its position is 100. With p ≠ 0.5 the drift k(2p − 1) grows
  like k and eventually outgrows the spread: at p = 0.55 the expected position after 5 000 steps is 500,
  while the band reaches only about ±140 around it, so the whole band lies well above 0."
- **Theory, LAB06-2** "One walk against the crowd. A single walk is unpredictable: after many steps it
  can be far above or below 0, and it may stay on one side for a long time. The crowd is predictable:
  the mean of M walks is typically close to k(2p − 1), their variance close to 4kp(1 − p), and the
  distribution of their positions close to the binomial probabilities. Every readout and both small charts use all M walks, not only
  those drawn."
- **Theory, arcsine** "At p = 0.5 a walk is above 0 as often as below on average, yet a single walk
  rarely splits its time evenly. For large k the share of time above 0 follows the arcsine law, with
  density 1/(π√(x(1 − x))): shares near 0 and near 1 are the most likely, and an even split the least.
  The curve is a large-k approximation. A step that ends exactly at 0 counts as neither above nor
  below."
- **Caveats** (one paragraph each):
  1. "Readouts average over the M walks at one step. With M = 200 at p = 0.5 the mean position wobbles
     around 0 by about √(k/M) - about 1.6 at k = 500."
  2. "At most 200 walks are drawn, to keep the chart readable; the readouts and both small charts count
     every walk."
  3. "More steps extend every walk without changing its earlier steps, and more walks add new ones at
     the end. Changing p replays every walk from the same random draws: a step goes up exactly when its
     draw is below p."
  4. "The position chart covers a stated range. Walks beyond it are counted in ◂ below and above ▸, not
     dropped."
  5. "The binomial probabilities are exact; the arcsine curve is an approximation for many steps and is
     shown only at p = 0.5."
- **Presets** (labels, DEC-132): `fair` "Fair coin (p = 0.5)", `slight-drift` "Slight drift (p =
  0.55)", `drift-down` "Drift down (p = 0.45)", `strong-drift` "Strong drift (p = 0.75)".
- **Try this** (title - text), in DEC-133's order:
  - `try-one-vs-crowd` "One walk, then a crowd" - "A single fair walk of 500 steps. It wanders with no
    pattern you could predict, and it can stay above or below 0 for hundreds of steps. Now drag Paths M
    up to 200: each walk is just as wild, but the mean position stays close to its theory E[Sₖ] = 0, and
    at any step about 95 % of the walks lie inside the band."
  - `try-sqrt-spread` "Spread grows like √k" - "50 fair walks of 2 000 steps. The band widens fast at
    first and then more and more slowly: four times the steps give only twice the spread. Watch the
    variance readout roughly follow 4kp(1 − p), which is k here."
  - `try-drift-wins` "Drift beats spread" - "At p = 0.55 each step drifts up by 0.1 on average. Early on
    the spread hides the drift and a walk is below 0 almost as often as above; by step 5 000 the
    expected position is 500, the band reaches about ±140 around it, and P(Sₖ > 0) is practically 1."
  - `try-arcsine` "Most walks pick a side" - "100 fair walks of 1 000 steps. The arcsine curve is high
    at both ends and low in the middle, and the time-above-zero bars follow it roughly: most walks spend
    most of their time on one side of 0. An even split is the least likely outcome."
  - `try-certain` "No randomness at p = 1" - "At p = 1 every step goes up: every walk is the straight
    line Sₖ = k, the variance readout is 0 and the band shrinks to the line. Now lower p to 0.9: the
    walks fan out and the band opens around the line k(2p − 1)."
- **Labels** "Up-probability p", "Steps K", "Paths M"; rejected-key labels as LAB05's; the product-limit
  messages LAB05's, with `Lab06.WorkLimit` *(Q-021)* and the word "steps".
- **Readouts** (name - tooltip):
  - "Steps", written "120 / 500 steps" ("1 / 1 step") - "Steps taken so far by every walk, out of K."
  - "Mean position" - "The average of Sₖ over all M paths at the current step." against "E[Sₖ]" - "The
    expected position k(2p − 1)."
  - "Variance of positions" - "The sample variance of Sₖ over all M paths, dividing by M − 1." against
    "Var(Sₖ)" - "The variance of one walk's position, 4kp(1 − p)."
  - "Share above 0" with the second line "96 / 200 paths above 0" - "Share of the M paths whose
    position is above 0 at the current step." against "P(Sₖ > 0)" - "The probability that one walk is
    above 0 after k steps, from the binomial distribution."
  - Every theory value (E[Sₖ], Var(Sₖ), P(Sₖ > 0)) and the Steps readout's k are taken at the
    snapshot's `Progress`; only the empirical values (mean position, variance of positions, share above
    0 and its paths line) at its `Prefix`. In a provisional snapshot those carry DEC-45's mark and the
    theory never does (LAB02's rule, `Lab02ReadoutRoll.TargetOf`; tech-lead, start gate 2026-10-19).
- **Undefined** "Needs at least 1 step."; "Needs at least 2 paths." (the variance at M = 1; k = 0
  takes precedence): `Lab06Text.ForUndefined` maps the engine's `NeedsAtLeastObservations(1)` to the
  first and `NeedsAtLeastObservations(2)` to the second, as `Lab05Text` maps its own; the engine returns
  needing-1 for every estimate at k = 0, so k = 0 wins without a page rule (tech-lead); second lines not shown at k = 0. Above the level DEC-54's shared strings through
  `LabText` *(Q-019)*, unchanged: the readouts' reason "Too many draws to compute in advance." (a step
  is a draw; the summary names steps) and the caption on the stage only (product-owner, start gate
  2026-10-19).
- **Stage tag** "Updating…"; "Preview: first {0} of {1} steps" (rule 1). **Work warning** "K × M =
  <total> steps".
- **Phone strip** (under 768 px): "Steps" k / K; then "Mean | theory"; then "Above 0 | theory".
- **Live announcement** (final values, "—" when undefined; values illustrative): "500 / 500 steps. Mean
  position 0.3300, E[Sₖ] 0. Variance of positions 512.3, Var(Sₖ) 500.0. Share above 0 0.4800, 96 / 200
  paths, P(Sₖ > 0) 0.4822."
- **Summary** (`#lab06-summary`, A11Y-04):
  - k >= 1: "{M} random walks of {k} / {K} steps with up-probability p = {p}; {drawn}with the expected
    position k(2p − 1) and a band of two standard deviations. At step {k} their mean
    position is {mean} against {theoryMean}, and {count} of {M} are above 0. Below, the distribution of
    their positions against the binomial probabilities, and the share of steps each walk spent above
    0{arcsine}." with {drawn} = "the first {D} drawn, " only when M > 200, else "" (product-owner,
    review 2026-10-19), and {arcsine} = " against the arcsine law" at p = 0.5, else "".
  - k = 0: "No steps yet: {M} random walks of 0 / {K} steps with up-probability p = {p}, all at 0. The
    expected position k(2p − 1) and its band are drawn over the steps to come."
  - Above the level, before the first complete live frame: "Too many steps to compute in advance: {M}
    walks of {K} steps with up-probability p = {p} are computed in your browser. Shown meanwhile: the
    expected position and its band, and the binomial probabilities at step {k}."
  - {k} / {K} by `NumberFormat.Progress`; real values to 4 significant digits.
- **Accessible names** stage "Random walks over the steps, with the expected position and a band of two
  standard deviations"; positions "Distribution of the walks' positions at the current step against the
  binomial probabilities"; time "Share of steps each walk spent above 0"; canvas "Random walks, their
  positions and their time above 0".
- **Legend** (one, three groups): "Paths": "Path 1 (highlighted)", "Other paths", "Expected position
  k(2p − 1) (dashed)", "Band ± 2 standard deviations (shaded)"; "Positions": "Walks at each position
  (filled bars)", "Binomial probability (outlined markers)"; "Time above 0": "Walks by their share of
  steps above 0 (filled bars)", "Arcsine law, p = 0.5 only (dashed)".
- **Axes and headings** stage x "Step k", y "Position S"; positions x "Position Sₖ", y "Probability";
  time x "Share of steps above 0", y "Density"; headings "Positions at step k", "Time above 0".
- **Canvas words** (data attributes): "Showing 200 of {M} paths", "◂ {k} below", "above {k} ▸", "Step
  {k} of {K}", "arcsine (large k)", "The arcsine curve applies only at p = 0.5.", "No steps yet.".
- **Card** question "How far does a random walk wander, and how predictable is the crowd of walks
  compared to one walk?"; "Prerequisites: high-school algebra; the Central limit theorem lab helps ·
  About 10 min".

Doc 04's LAB06 section gains the pointer line to this copy (a task).

- **One path** (product-owner, review 2026-10-20, UX-1): at M = 1 the noun and any verb or pronoun tied to
  M are singular - "{count} / 1 path above 0"; the announcement's "{count} / 1 path"; the summary "1 random
  walk of {k} / {K} steps ... At step {k} its mean position is {mean} against {theoryMean}, and {count} of 1
  is above 0. Below, the distribution of its position against the binomial probabilities, and the share of
  steps it spent above 0{arcsine}."; the k = 0 summary "No steps yet: 1 random walk of 0 / {K} steps with
  up-probability p = {p}, at 0. ..."; the above-level summary "... 1 walk of {K} steps with up-probability
  p = {p} is computed in your browser. ...". "Needs at least 2 paths.", "Showing 200 of {M} paths" and the
  work warning are unchanged.

### Methodology copy (DEC-148)

Verbatim in `Text/MethodologyText`; constants use `Lab06.Id` and `Lab06.StreamName` *(Q-021)*:

- (a) `StreamsLab06`, after `StreamsLab05` *(Q-020)*: "In Random walks each walk is one stream, with a
  generator of its own: walk j, numbered from 0, draws its steps from the stream (\"lab06\", \"steps\",
  j), so walk 0 is path 1 on the chart, and its step i, numbered from 1, uses the ith uniform of that stream. More steps continue every
  walk's stream, and more walks add new streams at the end."
- (b) `RandomWalks`, after `Families` *(Q-020)*: "A step goes up exactly when its uniform U is below p,
  strictly, and down otherwise, so p = 0 gives only down-steps and p = 1 only up-steps, and raising p
  only ever turns down-steps into up-steps. Changing p replays every walk from the same uniforms. The
  readouts are computed from whole numbers - the positions, their sums and the count above 0 - with one
  division at the end, so they are exact. The position distribution is shown over the binomial
  distribution's central range, from its 0.05 % to its 99.95 % quantile, with the walks outside counted
  below and above. The share of time above 0 counts the steps that end strictly above 0, in 20 equal
  bins; a share on a bin edge goes to the upper bin. The theory P(Sₖ > 0) adds the binomial
  probabilities of the positions above 0, the smaller ones first, so a very small probability keeps its
  accuracy. The arcsine curve is the closed form 1/(π√(x(1 − x))), and a share of exactly 1 goes to the
  last bin."
- (c) References: none new (the arcsine law is a closed form; its source in the Theory text is general).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab06.WorkWarningLevel`'s value (R1),
Lab06's default M and curated sizes (DEC-151), and their tests. If N\* comes out below a curated item's
size or the defaults' size, lowering that item's `paths` (engine data from Q-021) is a spec amendment
decided by product-owner (DEC-56's rule); it did (N\* 100 000 below the defaults' 250 000): DEC-151.
Host tests build any above-level query from `Lab06.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsSeven                                                   (renamed from Version_IsSix)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 6)

Lab01ChartModelTests .. Lab05ChartModelTests
- (changed) the round-trip tests assert version 7; kinds 0-5 keep their indices

Lab06ControlsTests
- ControlSpec_EveryLab06Parameter_HasOne
- Slider_PStepOneHundredthPageOneTenth
- Ladder_StepsHoldsCuratedProbeAndStopValues                       (500, 1 000, 2 000, 4 000, 5 000, 10 000)
- Ladder_PathsHoldsCuratedAndStopValues                            (1, 20, 50, 100, 200, 500, 1 000, 2 500, 5 000; DEC-151)
- ProductStop_StopsAtEffectiveMax                                   (R4)
- RangeLabels_AreStatic

Lab06SessionTests
- FromLink_OpensParsedState
- FromLink_InvalidKey_OpensDefaultWithNotice
- FromLink_OverProductLimit_DropsPathsWithNotice
- FromLink_StepsAloneAtTheMaximum_IsKeptWithoutNotice               (steps=10000 alone: 10 000 x the default 200 = 2 000 000, under the limit since DEC-151; Q-021 *Open questions* 15)
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously                          (injected level)
- Reopen_AboveLevel_DoesNotFillSynchronously
- Reopen_KeepsInjectedLevel
- HasResult_FalseUntilFirstCompleteFrame
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState
- PDrag_IsContinuousPreviewsAndHoldsTheDragStartAxes               (rule 1, DEC-141)
- PDrag_WhileFilling_IsProvisionalUntilFilled                       (DEC-44)
- PDragEnd_FromCompleteWithoutGrowth_IsAfterMove                    (rule 1)
- PDragEnd_AfterStepsGrew_IsDiscrete
- PDragEnd_AsksForMorphWhenAxisMoved
- Reopen_ClearsHeldAxes                                             (OnOpened)
- StepsDrag_Holds_UpdatesPerReadyRung                               (DEC-46, R2)
- PathsDrag_Holds
- StepsChange_CrossFades
- PathsChange_Grows
- Drag_AsksForNoTransition
- SeedChange_CrossFadesAndKeepsProgress                             (ENG-15)
- StepsChange_ClampsProgress                                        (ENG-13)
- Playback_OneX_AddsTwentyFiveStepsPerSecond
- Step_AddsOneStep
- Preset_SetsPOnlyKeepsSizesSeedAndProgress                         (DEC-132)
- TryThis_End_SetsProgressToNewSteps                                (DEC-133)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid
- ProductLimit_TypedValueRefusedWithProductLimitMessage             (R4)
- StopAt_StepsAndPaths_StopAtEffectiveMax                           (R4)
- WorkWarning_AboveLevel_IsShown                                    (injected level)
- WorkWarning_AtOrBelowLevel_IsHidden
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteRandomWalksLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                   (ENG-04)
- ItemsPerUnit_IsPaths                                              (R2)
- Caps_PreviewAtLeastOneStepOfMaxPaths                              (>= 5 000)
- Caps_HoldAtLeastPlaybackAdvanceAtDefaultPaths                     (>= 16 000 at the default M 200; the cap is 40 000)

Lab06StageFrameTests
- Step_UsesLab06Caps                                                (the one named run at K 2 000, M 500)
- Step_PassesPathsAsItemsPerUnit
- Step_PDrag_BuildsWithTheHeldAxes
- Step_PDragRelease_DrawsWithMorph
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag
- Step_Hold_KeepsPendingTransition
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph              (DEC-54)

Lab06ChartModelTests
- PathsAxis_FromPAndStepsOnly                                       (DEC-141)
- PathsAxis_PZeroAndOne_PadOneLatticeHalfStepBeyondZeroAndK
- PathsAxis_ClampedToPlusMinusKPlusOne
- Grid_IsAtMost800PointsFromZeroToK
- Grid_EveryStepWhenKBelowGridMax
- Paths_DrawFirst200OfM                                             (DS-14, R3)
- Paths_PointsArePositionsAtGridThenPrefix
- Paths_ReusableModel_ReadsOnlyNewGridPoints
- Paths_PChange_Rebuilds
- Band_IsTwoRootVarianceAtGridPoints
- Caption_MoreThan200Paths_SaysShowing200OfM
- Positions_BarsAtTwoJMinusKWithMassCountOverM                      (R5)
- Positions_PmfMarkersFromPositionMasses
- Positions_AxisIsPathsYRange                                       (DEC-142)
- Positions_CountersAddEngineBelowAboveAndBarsOutsideAxis
- Positions_AtStepZero_OneBarAtZero
- Positions_Preview_CaptionNamesPrefixStep
- Positions_YMaxIsHeadroomOverTallestBarOrPmf                       (DEC-73)
- Time_BarsAreDensitiesFromTimeAboveCounts                          (R3)
- Time_FairFlagFromTheoryIsFair
- Time_NotFair_HasNoCurveAndCaption
- Time_AtStepZero_IsEmptyWithCaption
- Update_WithHeldAxes_PacksThem
- AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData                (DEC-54)
- NotComputed_AtProgressAboveZero_HasNoPathsBarsOrCounters          (NoData)
- Update_CopiesValues_HeldViewNeverReadsTheRun
- Pack_RoundTripsThroughLayoutV7KindWalks
- Pack_GeometryHeaderIsTwelveLong
- Pack_FlagsCarryFairNoDataAndTimeEmpty
- Compact_DrawsPathsBandAndMeanOnly                                 (DEC-147)
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab06ReadoutRollTests
- Readouts_AreMeanVarianceAndShareAgainstTheory                     (DEC-134)
- Readouts_AtZeroSteps_UndefinedNeedingOneStep
- Readouts_OnePath_VarianceNeedsTwoPaths
- Readouts_ShareSecondLineCountsPathsAboveZero
- Readouts_Provisional_MarksEmpiricalValuesOnly                     (DEC-45)
- Readouts_Provisional_TheoryAndStepsAtProgress
- Readouts_AtZeroStepsOnePath_VarianceNeedsOneStep
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- PhoneStrip_IsStepsMeanShare

Lab06LinkNoticesTests
- RejectedP_NamesUpProbabilityLabel
- DroppedPaths_OverProductLimit_NamesPathsLabel
- DroppedSteps_OverProductLimit_NamesStepsLabel

Lab06TextTests
- Undefined_NeedsOneStepAndTwoPaths_AreVerbatim
- ProductLimitMessage_NamesTheOtherSizeAndTheMaximum
- WorkWarning_UsesTimesSignAndReadsSteps
- TryThisAndPresets_PromiseNoExactOutcome
- Explanation_AllPathsCount                                         (LAB06-2)
- Summary_ZeroStepsAndFairVariants
- Summary_FewPaths_OmitsFirstDrawnClause
- Summary_AboveLevel_NamesSizesAndComputedInBrowser
- Announcement_NamesEveryPairWithItsTheory

MethodologyTextTests
- Lab06_StreamsAndRandomWalks_AreVerbatim                           (DEC-148)

LabCatalogueTests
- Built_HasLab01ToLab06InOrder                                      (DEC-147; renamed from Built_HasLab01ToLab05InOrder)
- Lab06_HasPrerequisitesMinutesAndQuestion
- Featured_IsStillLab01ToLab03                                      (existing)
- Hero_IsStillLab01                                                 (existing)

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab06_WorkWarningLevel_IsNStarValue                               (R1)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab06)
- Get_RandomWalks_RendersTitleExplanationAndFormulasOnTheServer
- Get_RandomWalks_PrerendersTheIslandAsWebAssemblyComponent
- Get_RandomWalks_PrerendersControlsDisabled
- Get_RandomWalks_WithQuery_PrerendersThatState
- Get_RandomWalks_InvalidQuery_PrerendersTheNotice
- Get_RandomWalks_OverTheProductLimit_PrerendersPathsNotice
- Get_RandomWalks_HasNoscriptNotice
- Get_RandomWalks_PrerendersPathsPositionsAndTimeAbove
- Get_RandomWalks_PrerendersAtMost200PathsWithCaption               (a query with M > 200: no caption at the default M 200)
- Get_RandomWalks_PrerendersArcsineOnlyAtHalf
- Get_RandomWalks_DefaultQuery_HasNoWorkWarning
- Get_RandomWalks_AboveWarningLevel_PrerendersWorkWarning
- Get_RandomWalks_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts
- Get_RandomWalks_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                (existing, now covers the route)
- Get_Labs_ListsLab06CardAfterLab05WithMetaLine                     (DEC-147)
- Get_Labs_Lab06CardPreview_PrerendersCompletedPathsSvg             (DEC-147)
- Get_AnyPage_LabsMenuListsLab06                                    (renamed from ...Lab05)
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                    (changed: six, and its Next assertion no longer names "Random walks")
- Get_Home_FeaturesThreeLabsWithoutLab06AndHeroStaysLab01           (renamed from ...WithoutLab05...)
- Get_Methodology_HasLab06StreamsAndRandomWalks                     (rule 10)
```

**Test sizes** (the user's rule, 2026-10-19): unit and host tests use the defaults or small sizes
(`K <= 300`, `M <= 50`) except the one named run at K 2 000, M 500 (`Step_UsesLab06Caps`) and the
DS-14 tests at M 250 (more than 200 drawn) with K <= 20.

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium, enforced CSP: no console error or violation; the paths with path 1, the band
   and the mean line; "Showing 200 of {M} paths" at M > 200; the small pair side by side and stacked at 320, 375,
   767, 768, 1200 and 1440 px; the position bars and markers following playback, the counters; the
   time-above bars with the arcsine curve at p = 0.5 and the caption off it; the `p` drag preview over
   held axes and the release morph; the K cross-fade; the product stop on both sliders and the typed
   refusal; presets, Try this, playback, Share; both themes, reduced motion; the card preview, About, the
   menu, the home unchanged; an above-level link with t > 0 drawing no paths, bars or counters (NoData);
   **DEC-21**: path 1 at seed `3f9a01c2` gives no misleading first look (if it does, a spec amendment
   picks a seed with product-owner, as DEC-21 asks).
2. **Determinism** - browser readouts at three states (defaults; `try-drift-wins`; K 10 000, M 500)
   against desktop .NET values: empirical values identical, theory within 1e-9 relative.
3. **Performance** (R1) - `measure.mjs` gains `PAGE06` and `l6-` cases; uninstrumented Release,
   Production, x6, median of 3, no reruns of a noisy run (it is reported):

   | Case | Setup | Gate |
   |---|---|---|
   | `l6-drag-p-default` | `l6done(500, 200)`, t = K, preview (rule 1) | p95 <= 82.1 ms (LAB02's recorded Binomial p drag); a miss is DEC-68's residual |
   | `l6-release-p-default` | `l6done(500, 200)`, t = K, the refill after the release | final draw <= 500 ms (ENG-61) |
   | `l6-drag-p-max` | `l6done(10 000, 500)`, t = K | p95 <= 82.1 ms; a miss is DEC-68's residual |
   | `l6-drag-steps-max` | K 1 -> 10 000 at M 500, held | p95 <= 82.1; a miss is DEC-68's residual |
   | `l6-playback-64x-default` | | reported, with the items per hold frame and the hold frame's .NET share recorded; a hold frame above 33 ms is rule 2's named residual (64x hold at the defaults), not a lower cap |
   | `l6-seed-default` | `kind: 'hold'` | `later`, against the same session's `l5-seed-default` |
   | `l6-step-max` | K 10 000, M 500, t 5 000 | reported against 100 ms (ENG-62), with the .NET share of the snapshot and theory recorded (a dominating snapshot cost is a follow-up finding, not code here) |
   | `l6-reopen-default` | | <= 1 100 ms to final draw, <= 950 ms longest task |

   Every `p`-drag, release and N\* case opens at t = K through a helper `l6done(K, M)` =
   `steps=K&paths=M&t=K` (as `l2done`, `l3done`, `l4done`; tech-lead, review 2026-10-19).

   N\* (R1): two cases per probe, both at t = K, pass at <= 500 ms to the final draw: the `paths` flick
   read from the last input (as LAB04's and LAB05's size flicks), the `p` case read from the release (as
   LAB02's model releases and this spec's `l6-release-p-default`; ENG-61's 'after the drag stops' - the
   input's own preview frame is drag cost, gated by `l6-drag-p-*`) (tech-lead, task 11, 2026-10-20): a
   `paths` flick from 1 to 500 (`steps={K}&paths=1&t={K}`; every new walk must be filled to
   the progress) and a short `p` drag 0.5 -> 0.55 with its release (`l6done(K, 500)`); N\* is the largest
   size at which both pass; probes
   500 000 (K 1 000), 1 000 000 (K 2 000), 2 000 000 (K 4 000), 250 000 (K 500, the defaults before DEC-151) and
   100 000 (K 200); start at 500 000; if it passes probe 1 000 000, then 2 000 000; if it fails probe
   250 000, then 100 000 if 250 000 fails (the fallback probes); at most three probes, so 5 000 000 is
   never probed; `Lab06.WorkWarningLevel` = the largest passing size; if 100 000 fails, the level is
   100 000 (DEC-53's floor) and the miss is a finding for the main agent; a level below 250 000 puts the
   defaults and any curated item above it to product-owner (DEC-56) (tech-lead, start gate 2026-10-19). The `GridMaxPoints`
   choice (800, or 1 600 if `l6-playback-64x-default`'s draw share allows) is recorded.

   **Measured N\* = 100 000 steps** (task 11, 2026-10-20): at 100 000 (K 200, M 500) the paths flick
   385.8 ms (last input), the p release 363.2 ms (release; r 433.8/354.2/363.2) - pass; at 250 000 the
   paths flick 547.3 ms - fail (p release 472.5 ms); at 500 000 the paths flick 878.6 ms, the p release
   about 693-747 ms (release) - fail. No code fix in task 11: the time after the release is one refill
   task plus the decided 200 ms morph or grow; the flick's about 240 ms is the size slider's input
   dispatch; Q-016's size-drag render lever not tried (a follow-up). The defaults and curated sizes
   retuned to it: DEC-151.
4. **Memory** (x1, one repeat each) - `l6-memory-default` and `l6-memory-growth`: (K 1 -> 10 000 through
   its rungs at M 500), then (K 5 000, M 1 000), then (K 2 500, M 2 000), then (K 1 000, M 5 000) - about
   13 M steps retained, about 104 MB; one run, a four-step extension of Q-020's `memory` kind; JS heap plus
   .NET linear memory at most 256 MB (ENG-65; Q-021 bounds the retained buffers at about 132 MB;
   tech-lead, review 2026-10-19).

   Budget: 24 gate runs + up to 18 N\* runs + 2 memory runs, about 44 runs, about 40 min plus one publish,
   x6 only, 3 repeats, under 1 h (the user's short-perf rule).

**Results** (2026-10-20).

1. **Browsers** (task 12): pass in Chrome 155.0.8059.84 and Edge 155.0.4283.62, Release publish in
   Production with the CSP enforced: no console error, violation or HTTP status >= 400; every step of
   check 1 as listed, "Showing 200 of 500 paths" at M 500 and no caption at the default M 200; no sideways
   scroll at the six widths; the p drag tag "Preview: first 50 of 500 steps" over held axes, the release
   morph, the K cross-fade, the M grow; the product-stop cue and the typed refusal; both themes and
   reduced motion; the card 6th after Hypothesis tests, menu and About listing it, home unchanged; the
   above-level link `steps=1000&paths=500&t=500` without script drawing the band, mean and DEC-54 caption
   only. **DEC-21**: path 1 at `3f9a01c2` stays near 0 for about 150 steps, then below 0, ending at S500 =
   -18 (0.8 sd) inside the band, the crowd centred (mean 2.030, 110 / 200 above 0) - not misleading (a
   fair walk on one side is the lab's arcsine lesson); no seed change. Firefox not installed, not checked.
2. **Determinism** (task 12): pass - the readouts at the defaults, `try-drift-wins` and K 10 000, M 500
   are identical across two loads and across both browsers, and equal desktop .NET's `Lab06Run`
   snapshot at the shown precision (counts exact; the page shows 4 significant digits, so the full 1e-9
   comparison is not visible); the canvas pixels (SHA-256) identical across loads and browsers.
3. **Performance** (task 11, x6, 3 repeats, Release): N\* = 100 000 (*Measured N\** above). Gates:
   `l6-release-p-default` 397.8 ms (pass); `l6-drag-p-default` 98.0, `l6-drag-p-max` 101.5,
   `l6-drag-steps-max` 187.8 ms p95 per update (gate 82.1: DEC-68's residual); `l6-playback-64x-default`
   (K 2 000, M 500) hold frame p95 115.5 ms, 34 483 items per hold frame, .NET 41.7 % (rule 2's residual);
   `l6-seed-default` longest task 232.4 / 185.1 ms vs the same session's `l5-seed-default` 127.7 / 93.3
   (about 2x); `l6-step-max` 144.2 ms (reported against ENG-62's 100); `l6-reopen-default` - see *Open
   questions* 18: 1 828.9 / 1 578.8 ms before the levers; after L1, L2 and DEC-152 (head 1e001b5c,
   Release publish, x6, three invocations, the same-session `l5-reopen-default` as control, reference
   881.2 / 725.9) the medians are 1 143 / 926.7 ms (runs 1 112 / 890.1, 1 143 / 926.7, 1 570 / 1 261.7),
   the control 926.6 / 801.1 (+5.2 % / +10.4 %). Longest task: pass. Final draw: within noise - 43 ms
   (3.9 %) over on the raw median, less than the control's +5.2 % drift; scaled by the control about
   1 087 / 840 ms, both under the gate (tech-lead, CR-2). No further measurement (short-perf rule).
4. **Memory** (task 11, x1): `l6-memory-default` 62.7 MB, `l6-memory-growth` 206.3 MB (JS heap plus .NET;
   gate 256 MB) - pass. SVG stand-in: the card `<svg>` 103 263 B (128 KB), the stage paths `<svg>` at the
   defaults with t = 500 268 890 B (512 KB), 357 531 B at the former 500 000 level - pass.

## Architecture docs at merge

- `05-BFF-Topology.md`: *The LAB06 page* (path, island on Q-019's base, the three charts, the held y
  range, the 200 drawn paths on an 800-point grid, the previewed `p` drag, the product stop), layout
  table version 7 and kind 6; *Current state* with LAB06's results and residuals, among them: "LAB06
  above N\* (100 000): the paths flick 547 ms at 250 000 (last input), 879 ms at 500 000; the p release
  473 ms at 250 000, 693-747 ms at 500 000 (release); one refill task plus the 200 ms release morph or
  grow, plus the size slider's input dispatch (about 240 ms at x6) on the flick; Q-016's size-drag render
  lever not tried."
  *Current state* also gains: "LAB06 reopen at the defaults: 1 143 / 926.7 ms to final draw / longest task
  (x6, gate 1 100 / 950), the final draw within noise of the gate (same-session LAB05 control +5.2 %); the
  stage stand-in is drawn at 51 points on the client, 201 in the prerender (DEC-152)."
- `01-Solution-Structure.md`: Quant.Web's `Labs/Lab06/`.
- `08-Testing-Strategy.md`: the `l6-` cases, the N\* fallback probes (250 000, 100 000), and N\* by the `paths` flick and the
  `p` release, the worse of the two deciding. N\* size flicks are read from the last input, model-drag
  releases from the release.
- Product spec: doc 04's LAB06 pointer line to this spec's copy; `07-decisions.md` DEC-140..151.

## Plan

Inside out, as Q-020, on Q-019's base: the start gate first (a spec commit that re-checks every member
named *(Q-019)*, *(Q-020)* or *(Q-021)* against the merged code, confirms that layout version 7 and
kind 6 are free, and records the pending advisor confirmations), then the layout table with the
module's tween, and the text, controls and computation seam; then the session, the chart model and the
readout roll; the frame; the components, island, page and the module's kind-6 drawing; the catalogue
and shell, and the measurement script; the profile; the manual checks. No `*.Sdk`, endpoint, migration
or deployment order.

- **Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts only
  when the user says so, after Q-021 merges (Q-019 and Q-020 are merged).** The branch is then rebased onto `main`.
- **One-way door**: the public path `/labs/random-walks` (task 8).
- **Shared files.** `StageLayout.cs` and the LAB01-LAB05 chart-model test literals: task 2.
  `lab-stage.js`: tasks 2 (constants, `sameShape`/`betweenWalks`) and 8 (kind-6 drawing and `measure`
  branch), in that order. `Text/Lab06Text.cs`, `Formulas`, `MethodologyText`, `CatalogueText`: task 3.
  `LabCatalogue.cs`, `LabPreview.razor`, `AboutText.cs`, `Methodology.razor` and the shell host tests:
  task 9. `measure.mjs` and the perf README: task 10. `Lab06.cs` (the level) and `LabDefinitionTests.cs`:
  task 11. **Expected conflicts with Q-024** (the LAB07 page) in the same files; whichever merges second
  rebases and renumbers per the clause in *Stage module*.
- **Test sizes**: the user's rule - defaults or `K <= 300`, `M <= 50`, one named run at K 2 000, M 500,
  the DS-14 tests at M 250 with K <= 20; a task runs its own test project while working, and the
  solution build and tests once before its commit.
- **Waves**: {1} -> {2, 3} -> {4, 5, 6} -> {7} -> {8} -> {9, 10} -> {11} -> {12}.

## Tasks

- [x] 1. Start gate (a spec commit, no code): after Q-021 merges, rebase onto `main`
  and re-check every member marked *(Q-019)*, *(Q-020)* or *(Q-021)* - `Lab06Run` (`Unfilled`,
  `Position`, `Snapshot`, `Provisional`), `Lab06Snapshot` (`Mean`, `Variance`, `PositiveCount`,
  `PositiveShare`, `Positions`, `PositionMasses`, `TimeAboveCounts`, `Prefix`), `Lab06Theory`
  (`MeanAt`, `VarianceAt`, `BandHalfWidthAt`, `PositiveShareAt`, `IsFair`), `Lab06.Slug`,
  `Lab06.WorkLimit`, `LabSession`'s hooks (`OnMoveStarting`, `OnHeldDragStarting`,
  `ReleasesIntoAfterMove`, `OnMoveEnded`, `OnDiscreteChange`, `OnOpened`, `RequestTransition`,
  `Initialise`), `LabStageFrame` (`BuildHeldIfNotLive`), `ILabChartModel`, `LabControlTable.ProductStop`,
  `LabText.AboveLevel*`, `measureSmallPair`, `HypothesisTests.razor`, `StreamsLab05`, `Families`, About's
  *Next* text (the Q-019 and Q-020 members re-checked on `main` 2026-10-19, *Open questions* 12;
  this pass re-checks the *(Q-021)* ones); confirm DEC-130..135 are on `main`; confirm `StageLayout.Version` 7 and kind 6 are free
  (else renumber). No tests (documentation). -
  Depends on: none
- [x] 2. Layout table version 7 and `KindWalks`: `StageLayout` (Version 7, `KindWalks` = 6, the kind-6
  indices, `WalksGeometryHeaderLength` = 12), `lab-stage.js`'s tables and version, `sameShape`'s
  `KindWalks` branch and `betweenWalks`, the version literals in the LAB01-LAB05 chart-model tests.
  Tests: `Version_IsSeven`, the changed round-trip literals. - Depends on: 1
- [x] 3. `Text/Lab06Text` (the *LAB06 copy* and canvas words, verbatim), `Formulas.Lab06Theory`,
  `CatalogueText.Lab06*`, `MethodologyText` (a)-(b), `Lab06Controls` (the p grid and both ladders, over a
  private `LabControlTable`), `Lab06LinkNotices`, `ILab06Computation`, `Lab06RunComputation`,
  `Lab06Result`. Tests: `ControlSpec_EveryLab06Parameter_HasOne`, `Slider_PStepOneHundredthPageOneTenth`, `Ladder_StepsHoldsCuratedProbeAndStopValues`, `Ladder_PathsHoldsCuratedAndStopValues`, `ProductStop_StopsAtEffectiveMax`, `RangeLabels_AreStatic`, `RejectedP_NamesUpProbabilityLabel`, `DroppedPaths_OverProductLimit_NamesPathsLabel`, `DroppedSteps_OverProductLimit_NamesStepsLabel`, `Undefined_NeedsOneStepAndTwoPaths_AreVerbatim`, `ProductLimitMessage_NamesTheOtherSizeAndTheMaximum`, `WorkWarning_UsesTimesSignAndReadsSteps`, `TryThisAndPresets_PromiseNoExactOutcome`, `Explanation_AllPathsCount`, `Summary_ZeroStepsAndFairVariants`, `Summary_FewPaths_OmitsFirstDrawnClause`, `Summary_AboveLevel_NamesSizesAndComputedInBrowser`, `Announcement_NamesEveryPairWithItsTheory`, `Lab06_StreamsAndRandomWalks_AreVerbatim`. - Depends on: 1
- [x] 4. `Lab06Session` on `LabSession` (hooks, the held y range, the AfterMove release, product stop and
  refusal, caps at rule 2's starting values, the level seam, DEC-54). Tests: `FromLink_OpensParsedState`, `FromLink_InvalidKey_OpensDefaultWithNotice`, `FromLink_OverProductLimit_DropsPathsWithNotice`, `FromLink_StepsAloneAtTheMaximum_IsKeptWithoutNotice`, `Open_AtOrBelowLevel_FillsSynchronously`, `Open_AboveLevel_DoesNotFillSynchronously`, `Reopen_AboveLevel_DoesNotFillSynchronously`, `Reopen_KeepsInjectedLevel`, `HasResult_FalseUntilFirstCompleteFrame`, `AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState`, `PDrag_IsContinuousPreviewsAndHoldsTheDragStartAxes`, `PDrag_WhileFilling_IsProvisionalUntilFilled`, `PDragEnd_FromCompleteWithoutGrowth_IsAfterMove`, `PDragEnd_AfterStepsGrew_IsDiscrete`, `PDragEnd_AsksForMorphWhenAxisMoved`, `Reopen_ClearsHeldAxes`, `StepsDrag_Holds_UpdatesPerReadyRung`, `PathsDrag_Holds`, `StepsChange_CrossFades`, `PathsChange_Grows`, `Drag_AsksForNoTransition`, `SeedChange_CrossFadesAndKeepsProgress`, `StepsChange_ClampsProgress`, `Playback_OneX_AddsTwentyFiveStepsPerSecond`, `Step_AddsOneStep`, `Preset_SetsPOnlyKeepsSizesSeedAndProgress`, `TryThis_End_SetsProgressToNewSteps`, `TypedValue_OutOfRange_IsRefusedKeepingLastValid`, `ProductLimit_TypedValueRefusedWithProductLimitMessage`, `StopAt_StepsAndPaths_StopAtEffectiveMax`, `WorkWarning_AboveLevel_IsShown`, `WorkWarning_AtOrBelowLevel_IsHidden`, `CanonicalQuery_IsLabLinkFormatOfCurrentState`, `ShareUrl_IsAbsoluteRandomWalksLink`, `ComputationError_SetsFailedAndKeepsLastSnapshot`, `ItemsPerUnit_IsPaths`, `Caps_PreviewAtLeastOneStepOfMaxPaths`, `Caps_HoldAtLeastPlaybackAdvanceAtDefaultPaths`. - Depends on: 3
- [x] 5. `Lab06ChartModel` (`AxesFor`, `From`, `Reusable`, `Copy`, `Update` with the held axes, the
  integer grid and the drawn paths, band and mean, position bars, masses and counters, the time bars and
  arcsine flag, `NotComputed` with NoData, `Pack`/`Unpack` into v7 kind 6). Tests:
  `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, `PathsAxis_FromPAndStepsOnly`, `PathsAxis_PZeroAndOne_PadOneLatticeHalfStepBeyondZeroAndK`, `PathsAxis_ClampedToPlusMinusKPlusOne`, `Grid_IsAtMost800PointsFromZeroToK`, `Grid_EveryStepWhenKBelowGridMax`, `Paths_DrawFirst200OfM`, `Paths_PointsArePositionsAtGridThenPrefix`, `Paths_ReusableModel_ReadsOnlyNewGridPoints`, `Paths_PChange_Rebuilds`, `Band_IsTwoRootVarianceAtGridPoints`, `Caption_MoreThan200Paths_SaysShowing200OfM`, `Positions_BarsAtTwoJMinusKWithMassCountOverM`, `Positions_PmfMarkersFromPositionMasses`, `Positions_AxisIsPathsYRange`, `Positions_CountersAddEngineBelowAboveAndBarsOutsideAxis`, `Positions_AtStepZero_OneBarAtZero`, `Positions_Preview_CaptionNamesPrefixStep`, `Positions_YMaxIsHeadroomOverTallestBarOrPmf`, `Time_BarsAreDensitiesFromTimeAboveCounts`, `Time_FairFlagFromTheoryIsFair`, `Time_NotFair_HasNoCurveAndCaption`, `Time_AtStepZero_IsEmptyWithCaption`, `Update_WithHeldAxes_PacksThem`, `AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData`, `NotComputed_AtProgressAboveZero_HasNoPathsBarsOrCounters`, `Update_CopiesValues_HeldViewNeverReadsTheRun`, `Pack_RoundTripsThroughLayoutV7KindWalks`, `Pack_GeometryHeaderIsTwelveLong`, `Pack_FlagsCarryFairNoDataAndTimeEmpty`, `Compact_DrawsPathsBandAndMeanOnly`, `Pack_ReusedBuffers_AllocateNothingPerFrame`. - Depends on: 2, 3
- [x] 6. `Lab06ReadoutRoll` (readouts, second line, the two undefined reasons, phone strip, DEC-45
  marks). Tests: `Readouts_AreMeanVarianceAndShareAgainstTheory`, `Readouts_AtZeroSteps_UndefinedNeedingOneStep`, `Readouts_OnePath_VarianceNeedsTwoPaths`, `Readouts_AtZeroStepsOnePath_VarianceNeedsOneStep`, `Readouts_Provisional_TheoryAndStepsAtProgress`, `Readouts_ShareSecondLineCountsPathsAboveZero`, `Readouts_Provisional_MarksEmpiricalValuesOnly`, `Readouts_AboveLevelPrerender_DashWithReasonTheoryShown`, `PhoneStrip_IsStepsMeanShare`. - Depends on: 3
- [x] 7. `Lab06StageFrame` on `LabStageFrame` (caps, M items per unit, held axes,
  `BuildHeldIfNotLive`). Tests: `Step_UsesLab06Caps`, `Step_PassesPathsAsItemsPerUnit`, `Step_PDrag_BuildsWithTheHeldAxes`, `Step_PDragRelease_DrawsWithMorph`, `Step_ProvisionalFrame_DrawsWithoutTransitionAndTag`, `Step_Hold_KeepsPendingTransition`, `Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph`. - Depends on: 4, 5
- [x] 8. The components (`Lab06Stage` with the canvas words, `Lab06StageLegend`, `Lab06StageSvg`,
  `Lab06Panel` with `LabWorkWarning`, `Lab06Readouts`, `Lab06TheoryBlock`, `Lab06WhatYouSee`), the island
  `Lab06Lab.razor`, the page `RandomWalks.razor`, `Lab06Preview`, and the module's kind-6 drawing in
  `lab-stage.js` (`drawWalksFrame`: the paths with the highlight, band and mean, the caption, the
  position bars, markers and counters, the time bars and the arcsine curve, compact) with `measure`'s
  kind-6 branch over `measureSmallPair`. **One-way door: the public path.** Tests: `Get_RandomWalks_RendersTitleExplanationAndFormulasOnTheServer`, `Get_RandomWalks_PrerendersTheIslandAsWebAssemblyComponent`, `Get_RandomWalks_PrerendersControlsDisabled`, `Get_RandomWalks_WithQuery_PrerendersThatState`, `Get_RandomWalks_InvalidQuery_PrerendersTheNotice`, `Get_RandomWalks_OverTheProductLimit_PrerendersPathsNotice`, `Get_RandomWalks_HasNoscriptNotice`, `Get_RandomWalks_PrerendersPathsPositionsAndTimeAbove`, `Get_RandomWalks_PrerendersAtMost200PathsWithCaption`, `Get_RandomWalks_PrerendersArcsineOnlyAtHalf`, `Get_RandomWalks_DefaultQuery_HasNoWorkWarning`, `Get_RandomWalks_AboveWarningLevel_PrerendersWorkWarning`, `Get_RandomWalks_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts`, `Get_RandomWalks_CarriesNonceNoindexAndNoSetCookie`, `Get_EveryComponentRoute_SetsOnlyAllowListedCookies`. - Depends on: 6, 7
- [x] 9. Catalogue and shell: `LabCatalogue` (LAB06 after LAB05, hero query), `LabPreview`'s case, the
  Labs menu, About (*Next* drops "Random walks"), `Methodology.razor` (the two paragraphs). Tests:
  `Built_HasLab01ToLab06InOrder`, `Lab06_HasPrerequisitesMinutesAndQuestion`, `Featured_IsStillLab01ToLab03`, `Hero_IsStillLab01`, `Get_Labs_ListsLab06CardAfterLab05WithMetaLine`, `Get_Labs_Lab06CardPreview_PrerendersCompletedPathsSvg`, `Get_AnyPage_LabsMenuListsLab06`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_Home_FeaturesThreeLabsWithoutLab06AndHeroStaysLab01`, `Get_Methodology_HasLab06StreamsAndRandomWalks`. - The SVG stand-in size rule (DEC-150) in `Lab06StageSvg` and `Lab06ChartModel`, with
  `SvgPointIndices_AtOrBelowMax_ReturnsEveryIndex`, `SvgPointIndices_AboveMax_ReturnsAtMostMaxKeepingFirstAndLast`,
  `SvgPointIndices_AboveMax_StepIsCeilOfGridOverMax`, `Get_Labs_Lab06CardPreview_SvgIsAtMost128KB`,
  `Get_RandomWalks_Defaults_PathsSvgIsAtMost512KB` (each path polyline at most 201 points). - Depends on: 8
- [x] 10. `measure.mjs`: `PAGE06`, `l6done`, the `l6-` gate cases, the N\* `paths` flicks and the
  p-release N\* cases with the fallback probes (250 000, 100 000), the memory cases with the four-step growth, and the README
  rows. No unit tests (manual tool). - Depends
  on: 8
- [x] 11. Profile and N\* (under 1 h, x6, 3 repeats, the user's short-perf rule): the caps confirmed,
  `PreviewItemsPerFrame` raised towards rule 2's product target only by measurement, `GridMaxPoints`
  confirmed or raised (800 stays unless measured), N\* bisected by the `paths` flick and the `p` release, `Lab06.WorkWarningLevel` set to
  it, the gates and memory measured (manual checks 3 and 4), the card and stage SVG byte sizes recorded at the
  defaults and at the largest prerendered size (a budget miss lowers `SvgMaxPoints`/`CompactSvgMaxPoints`,
  never the paths), results recorded; the defaults and curated sizes retuned per DEC-151 in `Lab06` (and
  the LAB06 tests that pin them, the golden fixtures excepted - they use explicit sizes; check),
  `Lab06Text`'s copy, doc 04's LAB06 section (default M 200; 'nor above the defaults' 100 000'; the Try
  this table; the link example 'M = 200 (its default)'), `measure.mjs`'s defaults (`L6_DEFAULT`,
  `l6done`), and `flick()` honouring `valueKey` with `releaseToFinal` on `l6-ns-p-*`. Tests:
  `Lab06_WorkWarningLevel_IsNStarValue`. - Depends on: 9, 10
- [x] 12. Manual checks 1 and 2 (browsers with DEC-21's first-look check, determinism) recorded, and doc
  04's LAB06 pointer line to this spec's copy. No tests (manual; documentation). - Depends on: 11

## Review

Round 1, 2026-10-20 (range 0287b858..85d54b7c; app: a Release publish of Quant.Bff in Production):

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| CR-1 | code | major | `Lab06StageSvg.razor:200, :204` | integer path positions formatted in the current culture (U+2212 under sv-SE etc. breaks `points`) | fixed (1e001b5c) |
| CR-2 | code | major | *Results* 3, Open questions 18 | `l6-reopen-default` has no valid verdict | accepted - re-measured: longest task pass, final draw within noise (1 143 raw, about 1 087 scaled by the control); no lever, no residual (tech-lead) |
| UI-1 | ui | major | `Lab06StageSvg.razor:565`, `lab-stage.js` drawWalksTime | the arcsine label over the bars, contrast 1.74:1 / 3.03:1 | fixed (1e001b5c) |
| UX-1 | ux | minor | `Lab06Text.cs:307, 384, 390, 404` | no singular at M = 1 (try-one-vs-crowd) | fixed (e6645445; product-owner's singular forms, *LAB06 copy* One path) |

Security: no finding.

Round 2, 2026-10-20 (range 85d54b7c..1e001b5c; code, ui, ux): CR-1, UI-1 and UX-1 confirmed closed, no new
finding.

## Open questions

Answered:

1. **Page structure** - on Q-019's base (DEC-113's per-lab contract), the islands copied from LAB05
   *(Q-020)*. Tech-lead's rule for a new lab (Q-019 DEC-111, DEC-113; DEC-130).
2. **Stage kind** - layout v7, `KindWalks = 6`, with the renumbering clause; the paths drawn as LAB02's
   path grid (tech-lead, DEC-130's consequences), not a shared renderer. Default proposed by tech-lead;
   the table and tweens worded by the spec writer on Q-020's pattern.
3. **Layout, paths chart, positions chart, time chart, panel, readouts, catalogue** - DEC-140..145 and
   DEC-147: the carry-over rules product-owner set for LAB06 and LAB07 pages (DEC-86, 87, 88, 89, 92,
   115, 116, 117, 119, 120, 122) applied, with product-owner's LAB06 defaults (time above zero in, 20
   bins, the arcsine only at p = 0.5 with its caption, path 1 highlighted, "Showing 200 of {M} paths",
   the paths y range as mean ± 4 sd at K, positions over DEC-22's range). Default proposed by
   product-owner.
4. **The position chart's x axis is the paths chart's y range** (so the two read as one picture and
   neither follows the progress) and the two small plots' y rules - spec writer, on DEC-73 and DEC-116's
   "axes from parameters only"; confirmed by product-owner, 2026-10-19, with the one-half-step padding of
   the paths y range (DEC-141, DEC-142).
5. **The `p` drag** - a continuous move with the progressive preview and the AfterMove refill, LAB02's
   non-affine rule (rule 1); at the defaults it previews ("Preview: first 20 of 500 steps"). Mechanism
   confirmed by tech-lead, 2026-10-19; the preview look accepted and the defaults K 500, M 500 kept by
   product-owner, 2026-10-19 (DEC-149).
6. **Caps** - preview 10 000 to start (floor 5 000), raised by the profile only with a measurement
   towards product-owner's target of whole walks at the defaults (up to 250 000); hold 40 000 (floor: the
   64x advance at the default M); refill = hold. Confirmed by tech-lead, 2026-10-19, with the preview
   start at 10 000 (its F3); `GridMaxPoints` 800 stays a default, raised to 1 600 only by measurement.
7. **Copy and Methodology** - DEC-146 and DEC-148, drafted by the spec writer on Q-020's pattern and the
   product-owner's LAB06 answers (question, prerequisites, presets, Try this intents); confirmed by
   product-owner, 2026-10-19, with amendments (the description, the Theory lead, spread, LAB06-2 and
   arcsine sentences, three Try-this texts, the summary's drawn clause, two Methodology additions, and
   "paths" for labels and counts that refer to M).
8. **Performance and memory** - the `l6-` cases, the N\* probes with two fallbacks (250 000, 100 000; tech-lead, start gate), Q-012's gates, under
   1 h. Spec writer on Q-020's pattern.
9. **No code now** - the user asked on 2026-10-19 to design this spec without code; it stops at Accepted.
10. **Spec review, 2026-10-19 (main agent; tech-lead's independent review not yet run), applied.** The
    N\* flick is a `paths` flick at t = K (a `steps` flick leaves progress where it was, so it would
    measure no fill) - also amended in Q-021's R1; the grid's rounding stated in integers; layout [23]
    named; the DEC-54 position markers built from `Binomial` since no snapshot exists; rule 3's
    wording; the product-stop claim corrected (at M 600 the K stop is 8 000). Checked against the code
    and the accepted specs: Q-019's hook order (3a, 3b), `ReleasesIntoAfterMove`, `OnDiscreteChange`,
    `RequestTransition`; LAB02's non-affine release rule and caps; `Playback.MaxFrameMs` 50;
    `StageLayout`'s shared indices; `Binomial`'s public `DisplayRange` and `Mass`; About's *Next* text
    on `main` (Q-020 drops "Hypothesis tests" first).
11. **Advisor reviews, 2026-10-19, applied.** Tech-lead (independent technical review, no escalation):
    the `p` drag mechanism confirmed (F2); the preview cap starts at 10 000 (F3); every `p`-drag,
    release and N\* case opens at t = K through `l6done`, the `p`-drag gates at p95 <= 82.1 ms, the
    snapshot and theory cost reported from `l6-step-max` (F4, F6); N\* by the `paths` flick and a `p`
    release, the worse deciding, with the budget at about 44 runs (F5); the four-step memory growth (F1);
    the renumbering clause cited to tech-lead (F7); task 10 gains the p-release cases (F8); nothing
    contradicts CLAUDE.md, docs/Architecture or doc 03 (F9). Product-owner (no escalation): the shared
    axis confirmed with one half-step of padding (two test renames); the copy confirmed with amendments;
    the position caption names the previewed step (`Positions_Preview_CaptionNamesPrefixStep`); the
    summary omits the drawn clause at M <= 200 (`Summary_FewPaths_OmitsFirstDrawnClause`); "paths" in
    labels and counts that refer to M (`Readouts_ShareSecondLineCountsPathsAboveZero` renamed); the
    preview product target of whole walks, raised only by measurement; the start gate confirms
    DEC-130..135 are on `main`. Where they met (the preview cap) the main agent combined them: start
    at 10 000, raise by measurement up to 250 000.

12. **Start gate, 2026-10-19 (main agent; tech-lead; product-owner), applied.** Rebased onto `main` after
    Q-019 and Q-020 merged; every *(Q-019)* and *(Q-020)* member re-checked on `main` (`LabSession`'s
    hooks and constructor, `LabStageFrame`, `FillPolicy`, `StageLayout.Version` 6 with kind 6 free,
    `measureSmallPair`, `LabCatalogue`, About's *Next*, Methodology's paragraphs, the `l5-` cases); the
    dependency wording updated, the LAB02 cap citation moved to `Lab02Session.cs:64-71`, the two
    host tests marked as renames of their LAB05 forms, `EffectiveMax` through `Lab06Controls`. Tech-lead:
    `OnOpened` also clears `_moveBeganComplete` (LAB02/LAB03's precedent; no test, the stale flag is
    never read after an open); the hold cap stays 40 000 - LAB05's 2.6 us per item includes DEC-68's
    fixed per-input cost, so it is no per-item price - and `l6-playback-64x-default` records the hold
    frame, a miss being rule 2's residual; R1's fail branch extended to 100 000 (Q-021 *Open questions*
    14). Product-owner: the readouts keep the shared reason "Too many draws to compute in advance." (a
    step is a draw; the summary names steps). The *(Q-021)* members wait for Q-021's merge.

13. **Q-021 task 1 finding, 2026-10-19 (main agent).** No LAB06 link can drop `steps` (without `paths`
    M is 500 and K <= 10 000 stays at the limit), so the page's link test checks that `steps=10000` alone
    is kept without a notice; `DroppedSteps_OverProductLimit_NamesStepsLabel` (a text test) stays.

14. **Start gate against Q-021's code, 2026-10-19 (main agent; tech-lead).** Every *(Q-021)* member
    re-checked against the finished Q-021 branch (types, signatures, throw and undefined rules, keys,
    curated items, R1..R5); the position bars read the lower bound from `Binomial.DisplayRange` at
    the prefix, since `Lab06Snapshot` exposes none; the accuracy reference is Q-021 item 5. Tech-lead:
    the readouts' theory and Steps at `Progress`, the empirical values at `Prefix`; the undefined
    reasons mapped by `Lab06Text.ForUndefined`; two readout tests added. Re-confirmed after Q-021
    merges: DEC-130..135 on `main`, layout version 7 and kind 6 free.

15. **Task 5 finding, 2026-10-19 (main agent).** `Lab06ChartModel.Update` takes the seed (and
    `compact`), as `Lab02ChartModel` does: `Lab06Parameters` carries no seed, and a seed change must
    rebuild the drawn paths. The frame (task 7) passes `Session.Seed`.

16. **SVG stand-in size, 2026-10-19 (task 8 finding).** At the defaults the prerender drew 200 paths x
    501 points (about 1.3 MB of SVG, on the page and again in the /labs card). Tech-lead: thin the SVG
    stand-in's points only (never the paths, DS-14), integer data coordinates under a transform, budgets
    128 KB card / 512 KB stage, host-tested; LAB02 has no such rule (M <= 50) - a possible Tier 0
    follow-up. Product-owner: the smoother walks during the hand-off and without script are accepted
    (Default). Work in task 9; sizes recorded in task 11 - DEC-150.

17. **Task 11 findings, 2026-10-20 (main agent; tech-lead; product-owner).** Tech-lead: the N\* reading
    per case - the `paths` flick from the last input, the `p` case from the release (ENG-61's "after
    the drag stops"; the input's own preview frame is drag cost, gated by `l6-drag-p-*`); manual check
    3 amended. Measured N\* = 100 000 steps: at 100 000 (K 200, M 500) the flick 385.8 ms, the p release
    363.2 ms - pass; at 250 000 the flick 547.3 ms - fail (p release 472.5 ms); at 500 000 the flick
    878.6 ms, the p release about 693-747 ms - fail; `Lab06.WorkWarningLevel` = 100 000. No code fix
    (one refill task plus the decided 200 ms morph or grow; the flick's about 240 ms is the size
    slider's input dispatch; Q-016's size-drag render lever not tried, a follow-up); the residual named
    for 05's *Current state* (*Architecture docs at merge*). Product-owner (DEC-56): N\* is below the
    defaults' 250 000, so the sizes are retuned by lowering M, keeping K - default M 200; try-one-vs-crowd
    asks to raise M to 200; try-sqrt-spread M 50, try-drift-wins M 20, try-arcsine M 100, try-certain
    M 200; presets unchanged; at M 200 every walk is drawn and the caption hidden (DS-14 still applies
    above 200); the copy amended - DEC-151. Worked in task 11.

18. **Reopen gate, 2026-10-20 (main agent; tech-lead; product-owner).** `l6-reopen-default` missed (1 828.9 /
    1 578.8 ms; gate 1 100 / 950). The navigation creates a new island instance (diagnosed with temporary
    instrumentation): Open 84 ms, ShowSession 75-85 ms, `Lab06StageSvg` build 1 159 ms. Levers, all
    byte-identical (tech-lead): L1 integer appends; L2 k-prefix and position-text caches with
    `Lab06ChartModel.PathYs` - the SVG body fell to 384 ms but the longest task stayed about 2 050 ms (the
    render batch and DOM apply of ~270 KB). Then B1 (DEC-152, product-owner, amends DEC-150): the client
    render's stand-in at 51 points, the server prerender at 201. Re-measured on 1e001b5c: longest task pass, final draw
    within noise (*Results* 3); CR-2 closed (tech-lead).

Open: none.
