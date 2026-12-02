# Q-020 - The LAB05 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab05.WorkWarningLevel`'s value), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/hypothesis-tests`, DEC-101), adds a chart kind to the stage
module's layout table (version 6), and sets LAB05's performance and memory acceptance with its N\*
(Q-018 R1). When the tier is unclear the higher one is taken (CLAUDE.md).

The third spec of DEC-100's set: **Q-018** (LAB05 model, computation and link; branch
`spec/Q-018-lab05-model`, Accepted, with two amendments made for this page - commit `ff4483f`, then
`9519e2c`, which replaces its `RunningFamilyRate` with `FamilyHasRejection`), **Q-019** (lab session
extraction; branch `spec/Q-019-lab-session-extraction`, Accepted, with the amendment `4c5b43e` adding
`OnHeldDragStarting`) and **Q-020** (this page). Q-018 merges only after this spec has passed
`/spec-review`. This spec's code starts only after **both Q-018 and Q-019 have merged**, on a branch
rebased onto `main` then, behind a **start gate** that re-checks every type and member named here
that exists only in those specs today, and fixes any drift in a spec commit before code. LAB05 is
listed in the catalogue, the Labs menu and About only when this spec merges (DEC-33). By the user's
instruction of 2026-10-19 the three specs are designed now and **no code is written** until the user
says so: this spec stops at Accepted. Decisions of this spec are DEC-115 onwards (DEC-115..123 so far).

## Problem

Q-018 specifies LAB05's engine - `Normal.Cdf`, `Lab05Run`, `Lab05Test`, `Lab05Snapshot`,
`Lab05Theory` and `Lab05.Definition` with its product limit and link - and Q-019 specifies the shared
session, frame and control table a new lab builds on (Q-019 DEC-113). Nothing shows LAB05, so the fifth
lab of release 1.0 would stay invisible. Q-018 left five requirements on this spec (*Requirements on
Q-020*):

- **R1** measure N\* at x6 over {200 000, 500 000, 1 000 000, 2 000 000} by an n flick and retune
  `Lab05.WorkWarningLevel` (initially 200 000); check once that a mu drag at R = 10 000 holds ENG-61;
- **R2** a replicate costs up to `n + 1` items; a mu, mu0, sigma, alpha or family drag fills nothing;
- **R3** a test is coloured and a rejection counted from `Lab05Test.Rejected` only, never from
  comparing `PValue` with alpha;
- **R4** the engine's histogram is over `W = Z - Delta`; the page maps a bin edge to Z by
  `Theory.Delta + edge`, and the Z axis's extent is this spec's;
- **R5** the panel reads `Lab05.Definition.EffectiveMax(id, values)` for the `n` and `reps` maxima and
  stops a drag there.

On the page side Quant.Web has per-lab sets for LAB01-LAB04 and five chart kinds
(`StageLayout.KindContinuous` .. `KindIntervals`, layout version 5): none draws a test-statistic
histogram with rejection regions over two shifting densities, a power curve and a grid of families.

## Outcome

- `/labs/hypothesis-tests` is a server-rendered page whose island prerenders as inline SVG and goes
  live in WebAssembly on the Canvas 2D stage: the test-statistic chart as the stage, the power curve and
  the families chart under it, the panel, readouts, playback, Try this, presets, Share and Copy - the
  LAB04 page's behaviour on Q-019's base types.
- Dragging Significance level α moves the critical lines and the shaded rejection regions every frame
  and recounts the rejections exactly, with no fill; dragging μ, μ₀ or σ moves the bars and the true
  density across a held axis and changes no count; on release the axis morphs (DEC-116, DEC-117).
- The families chart shows the last 100 complete families of m tests as tiles, filled when a family
  holds a rejection, with the share of families against 1 − (1 − p)ᵐ (DEC-118).
- The panel never offers `n * R` above 2 000 000 (R5); a typed value over it is refused with the
  product-limit message; the work warning shows above `Lab05.WorkWarningLevel`.
- LAB05 is listed after LAB04 in the catalogue, the Labs menu and About's *Available now*; the featured
  labs stay LAB01-LAB03 and the hero stays LAB01 (DEC-122).
- Measured at x6 by Q-012's method, LAB05 meets the gates in *Acceptance*; N\* is recorded and
  `Lab05.WorkWarningLevel` set to it; memory stays under 256 MB.

## Out of scope

- **The engine** (Q-018) and **the base types** (Q-019): only the amendments already made on their
  branches; anything else this page finds missing is a finding for the main agent, an amendment there,
  not code here.
- **A generic island, panel, readouts or chart model**: the islands stay per lab (Q-019 DEC-111); LAB05
  copies LAB04's Razor set.
- **Per-bar or per-tile tooltips**: no stage has chart tooltips (DEC-86's rule).
- Any change to LAB01-LAB04's pages beyond the shared catalogue, menu, About and the layout version
  bump; the `measureSmallPair` helper factored out of kind 4 changes no LAB04 behaviour.
- A compute worker or AOT (O-08 open; DEC-68's residual applies to LAB05's drags too).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 6, and the plain C# types below. Members marked *(Q-018)* or *(Q-019)* exist
only in those specs today; the start gate checks each.

### Page and island

- Quant.Bff `Components/Pages/Labs/HypothesisTests.razor`, `@page "/labs/hypothesis-tests"`
  (`Lab05.Slug` *(Q-018)*), in the shape of `EstimationAndConfidenceIntervals.razor`: title and
  description from `Lab05Text`, the header, *What you see*, the island, Theory, caveats; noindex, the
  per-request nonce, no cookie, no new CSP source. **One-way door: the public path.**
- The island `Labs/Lab05Lab.razor` and its page-level components in `Labs/`: `Lab05Panel`,
  `Lab05Stage`, `Lab05StageLegend`, `Lab05Readouts`, `Lab05TheoryBlock`, `Lab05WhatYouSee`; per lab in
  `Labs/Lab05/`: `ILab05Computation`, `Lab05RunComputation`, `Lab05Session`, `Lab05StageFrame`,
  `Lab05ChartModel`, `Lab05Controls`, `Lab05LinkNotices`, `Lab05ReadoutRoll`, `Lab05StageSvg`,
  `Lab05Preview`. Text in `Text/Lab05Text` and `Formulas.Lab05Theory`. The Razor files are copies of
  LAB04's structure (Q-019 DEC-111); the session and frame derive from Q-019's base.
- Reused as they are: `LabSlider`, `LabSegmented`, `LabParameterSheet`, `LabPlaybackBar`, `LabHeader`,
  `LabNotices`, `LabTryThis`, `LabControls`, `FillPolicy`, `LabStageBridge`, `LabStageInterop`,
  `StageLayout` (version 6 below), `Playback`, `ReadoutCadence`, `ReadoutAnnouncer`, `ReadoutTween`,
  `UrlSyncPolicy`, `ShortcutPolicy`, `PreviewPolicy`, `LabCatalogue`, `NumberFormat`, `ChartTicks`
  (with `Spread`), `LabLiveRegion`, `PlaybackBarView`, `LabWorkWarning`, and Q-019's `LabSession`,
  `LabStageFrame`, `ILabChartModel`, `LabControlTable`, `LabText` *(Q-019)*.

### The per-lab contract (Q-019 DEC-113; decided by tech-lead)

- `ILab05Computation : ILabComputation<Lab05Parameters, Lab05Snapshot>` *(Q-019 base)* plus
  `bool FamilyHasRejection(int b)` and `Lab05Test Test(int replicate)` *(Q-018)*; `Lab05RunComputation`
  over one `Lab05Run`, created with `Unfilled` on the first `Retarget`.
- `public sealed record Lab05Result(Lab05Snapshot Snapshot, Lab05Parameters Parameters)`.
- `public sealed class Lab05Session : LabSession<Lab05Parameters, Lab05Snapshot, Lab05Result,
  ILab05Computation>`: consts `ReplicatesPerSecond = 50`, `PreviewItemsPerFrame`,
  `HoldItemsPerFrame`, `RefillItemsPerFrame`, `RelativePath`; a private ctor calling
  `base(Lab05.Definition, computation, workWarningLevel, RelativePath, "LAB05")` then `Initialise`;
  static `Open(string?, ILab05Computation? = null, int workWarningLevel = Lab05.WorkWarningLevel)` and
  `FromLink`; public `IsProvisional`, `Prefix`, `Theory`, `WorkWarning`, `ItemsPerReplicate`,
  `HeldAxes`, `EffectiveMax(id)`, `StopAt(id, current, proposed)`.
- Hooks:

  | Hook | LAB05 |
  |---|---|
  | `ParametersFrom` | `Lab05Parameters.From` |
  | `SizeOf` | R |
  | `UnitsPerSecond` | 50 |
  | `ItemsPerUnit` | `n + 1` (R2) |
  | `WorkTotal` | `(long)n * R` |
  | `LinkNotices` | `Lab05LinkNotices.For` (with the dropped-`reps` notice) |
  | `ResultOf` | `new Lab05Result(snapshot, parameters)` |
  | `TransitionBetween` | seed cross-fades; mu0, mu, sigma, alpha, n and family morph; reps grows; a drag asks for none |
  | `MessageFor` (instance) | `ConstraintViolated` on n or reps gives `Lab05Text.ProductLimitMessage(id, otherSize, (long)EffectiveMax(id))`; `NotAChoice` throws; else the range or whole-number message |
  | `IsContinuous` | default (Model class): mu0, mu, sigma, alpha, family continuous; n and reps held |
  | `OnMoveStarting(id)` | mu, mu0 or sigma: `HeldAxes = Lab05ChartModel.AxesFor(Parameters)`, the whole drag-start axes, before `ApplyValues` (Q-019 rule 3a); alpha and family hold nothing |
  | `OnHeldDragStarting(id)` *(Q-019 amendment)* | n: `HeldAxes = AxesFor(Parameters)` as above; reps does nothing |
  | `OnMoveEnded()` | clears `HeldAxes`; `RequestTransition(Transition.Morph)` when the held axes differ from `AxesFor(Parameters)` |
  | `OnOpened()` | clears `HeldAxes` |
  | `ReleasesIntoAfterMove` | default false: every model change keeps Ready |

  `public readonly record struct Lab05Axes(double ZMin, double ZMax, double MuMin, double MuMax)`;
  `HeldAxes` holds the whole drag-start `AxesFor(Parameters)` for a mu, mu0, sigma or n drag (one rule:
  neither mu nor n moves the power axis, so holding it as well changes nothing visible and needs no
  two-part merge; decided by tech-lead's review).
- Product stop, per lab as LAB03's: `EffectiveMax(id)` = `Lab05.Definition.EffectiveMax(id, Values)`;
  `StopAt` = `Lab05Controls.ProductStop(id, current, proposed, Values)` over its private
  `LabControlTable.ProductStop` *(Q-019)*; the island's drag calls `StopAt` as `Lab03Lab.razor` does.
- `public sealed class Lab05StageFrame : LabStageFrame<Lab05Session, Lab05Parameters, Lab05Result,
  Lab05ChartModel>` with `new FillPolicy(caps)`; `BuildModel(shown)` uses `Session.HeldAxes ??
  Lab05ChartModel.AxesFor(shown.Parameters)`; `NotComputedModel` the current parameters' own axes; no
  `RepackHeld`; its constructor ends with `BuildHeldIfNotLive()` (Q-019 DEC-113).
- `Lab05ChartModel : ILabChartModel`; `Lab05Controls` static over a private `LabControlTable`, its
  `Table` declared after `Specs` and the ladders.

### Stage module: layout v6 and the tests kind (default proposed by tech-lead)

- `StageLayout.Version` = 6 and a new kind `StageLayout.KindTests = 5`, changed in C# and
  `lab-stage.js` in one commit; the shared header and kinds 0-4 unchanged; the version literals in the
  LAB01-LAB04 chart-model tests move to 6.
- Kind 5's layout entries (Int32; every real value is in the geometry):

  | Index | Entry |
  |---|---|
  | [2] | BarCount (40) |
  | [3] | TileCount T (0..100, complete tiles shown) |
  | [4] | CompleteBlocks k |
  | [5] | R |
  | [7] | BarsOffset |
  | [8] | CurvesOffset (H0 then true, C points each) |
  | [9] | PowerOffset |
  | [12] | TilesOffset |
  | [13] | PowerPlotHeight (400) |
  | [14] | FamiliesPlotHeight (400) |
  | [15] | HasCaption (DEC-54) |
  | [16] | Below |
  | [17] | Above |
  | [18] | TickCount |
  | [19] | TickOffset |
  | [20] | CurvePointCount C (401) |
  | [21] | PowerPointCount Q (401) |
  | [22] | m |
  | [23] | Flags: bit 0 NullTrue, bit 1 LatestRejected, bit 2 NoData |

  The module derives HasLatest = Prefix [11] > 0, the trailing tile = Prefix > k·m, and the family
  caption state from k, R and m - each only when **NoData** is clear. NoData is set by
  `Lab05ChartModel.NotComputed`, prerendered and live (the live DEC-54 model passes `caption: false`, so
  HasCaption cannot gate this, and it packs Prefix = progress as LAB04's does): with NoData the module and
  the SVG draw no latest triangle, no empirical dot, no dashed trailing tile, no family caption and no
  counters, and `NotComputed` packs T = k = Below = Above = 0 (decided by tech-lead's review).
- Geometry header (Float64, `TestsGeometryHeaderLength = 19`): [0..3] ZMin, ZMax, 0, YMax; [4] c; [5]
  Delta; [6] LatestZ (0 when Prefix = 0); [7..10] power MuMin, MuMax, 0, 1; [11] mu0; [12] mu; [13]
  Power; [14] RejectionRate (0 when Prefix = 0); [15] alpha; [16] FamilyRate (0 when k = 0, and then no
  fill is drawn); [17] ExpectedFamilyRate; [18] p = ExpectedRejectionRate. Then: bars (x0, x1, density)
  x 40; H0 curve (x, y) x C; true curve x C; power (mu, PowerAt) x Q; tiles (0/1) x T, oldest first;
  ticks. No series and no band, so no decimation.
- `measure()` gains a kind-5 branch; the two-small-plots half of `measureIntervals` is factored into
  `measureSmallPair(context, chart, fonts, top, labelsLeft, labelsRight, unitsLeft, unitsRight,
  captionLine)`, which kind 4 and kind 5 both call: kind 4 passes `captionLine` 0, so kind 4 does not
  change; kind 5 passes `captionSize * TitleLeading`, reserving one caption row above each small plot
  under its heading (DEC-115's always-reserved rows). The families captions ("Last {n} of {k} families",
  "{k} families", the two no-family captions) are drawn in the families plot's row; the power plot's row
  stays empty but reserved. Kind 5's main plot is a histogram the
  `KindMeans` way (y-label gutter, `ViewBoxHeight * scale`) under one always-reserved caption row (the
  kind-4 caption-row pattern). The small pair sits side by side from a 768 px viewport (`wideQuery`,
  `md:` in the SVG), power left; the families plot has no y labels (gutter `titleLine + 2 ColumnGap`).
- **Compact (card) mode** draws only the bars with their split fill, the unlabelled H0 curve, the
  shaded regions and the critical lines: no true curve or label, ticks, captions, counters, triangle or
  legend (DEC-118's still; `Lab05Preview` the same).
- **Tweens** (in the same commit as the v6 layout): `sameShape` gains a `KindTests` branch - true for the
  same kind, for Morph and Grow alike (there are always 40 bars and C = Q = 401 points) - and a
  `betweenTests` lerps, block by block at each frame's own offsets, the geometry header [0..18], the
  bars (x0, x1, density), both curves and the power points; tiles, ticks, counters, flags and captions
  are taken from the target frame. Without it kind 5 would fall through to the LAB01 default, which reads
  [3] and [4] as BarCount and OverlayCount (`lab-stage.js:943-945`) - in kind 5 TileCount and
  CompleteBlocks - and the generic lerp would blend tiles and ticks by raw index across shifting
  offsets (decided by tech-lead's review).

### The stage drawing (DEC-116; technical half by tech-lead)

- **Bars are not re-binned.** Bar i is packed as `[Delta + Histogram.Edge(i), Delta +
  Histogram.Edge(i + 1)]` with height `count / (Total * width)`, `Total` including Below and Above
  (LAB03's `WriteBars`; ENG-52's morphing; R4); when `Total == 0` (Prefix 0) every bar has height 0 on
  its `W edges + Delta` and YMax is `1.1 / √(2π)` (LAB03's rule, `Lab03ChartModel.cs:463-480`; the formula
  would otherwise divide by zero). The module and SVG clip each bar to [ZMin, ZMax] at draw
  time; the count stays 40, so morphs keep `sameShape`. The part of a bar with `|Z| > c` is filled
  negative, split at the critical line - drawing only; every count and readout comes from the flags
  (R3).
- **Counters.** Below = `Histogram.Below` + the counts of bins whose Z upper edge is <= ZMin; Above =
  `Histogram.Above` + the counts of bins whose Z lower edge is >= ZMax; **Beyond** = Below + Above (named
  so in the text and the code; `k` is only CompleteBlocks); a bar partly inside is drawn clipped, not
  counted beyond. Drawn as "◂ {Below} below" / "above {Above} ▸" at the plot's bottom corners, and
  "{Beyond} tests beyond the axis" in the caption row when Beyond > 0.
- **Z axis** from the shown parameters: `Δc = clamp(Delta, −8, 8)`, `[min(0, Δc) − 4, max(0, Δc) +
  4]`, LAB01's round ticks (as `Lab04ChartModel.XTicks()`). **YMax** = 1.1 x max(the tallest of all 40
  bars, 1/sqrt(2π)) (DEC-73), so a mu, mu0 or sigma drag never rescales y.
- **Curves.** 401 points (`Lab03ChartModel.CurvePointCount`) over the axis, `exp(−z²/2)/√(2π)`; H0 at 0
  (dashed, "H₀"), the true density at Delta (dotted, "true μ"); when `Theory.IsNullTrue` *(Q-018)*
  (flag bit 0, so the page never compares doubles) only the H0 curve, labelled "H₀ (true)". Labels sit
  above their peaks, kept apart with `ChartTicks.Spread` / `spread()` (minGap = the wider label plus one
  ColumnGap). **When Δ lies beyond the Z axis** (ordinary: a held n drag from 25 to 200 at μ 0.8 keeps the
  axis at [-4, 8] while Δ reaches 11.3; and always when |Δ| > 8) the "true μ" label sits at the nearer
  axis edge in the label row, inset to stay inside the plot, with an open chevron in the curve's colour
  pointing outward ("true μ ▸" / "◂ true μ"), as the latest triangle and the power markers do; it is never
  omitted while the dotted curve is drawn (product-owner, DEC-116). The model exposes `TrueLabelX`
  (clamped to [ZMin, ZMax]) and `TrueLabelBeyond` (-1, 0 or 1), clamped at draw time.
- **Rejection regions**: critical lines at ±c (`Theory.CriticalValue` *(Q-018)*); the regions filled
  from the axis edge to −c and from +c to the other edge; "Reject H₀" above each in the caption row.
- **Latest-test triangle**: `Test(Prefix − 1)` read once per model build (one allocation per frame,
  Prefix <= Ready in that frame); its Z at geometry [6], its Rejected flag as flag bit 1; clamped to the
  axis edge with a chevron when outside; not drawn at Prefix 0 nor under NoData (the model's
  `HasLatest`).

### The power curve (DEC-117; technical half by tech-lead)

- The axis `[mu0 − 2σ, mu0 + 2σ]` from mu0 and sigma only, through `Lab05ChartModel.AxesFor`; held on
  mu0 and sigma drags, morphing on release. 401 points from `snapshot.Theory.PowerAt` *(Q-018)*, cached
  in the reusable model with the key (Mu0, Sigma, n, Alpha, MuMin, MuMax), so n and alpha recompute the
  curve but never move its axis. y [0, 1].
- The ring at (mu, `Theory.Power`), the filled dot at (mu, `RejectionRate`) when Prefix >= 1 and NoData is
  clear (the model's `HasEmpiricalDot`); when mu is
  outside the axis both sit at the nearer edge with a chevron, clamped at draw time; the model exposes
  `PowerMarkerX` (clamped) and `PowerMarkerBeyond` (−1, 0 or 1) for the SVG. The α line horizontal.

### The families chart (DEC-118; technical half by tech-lead)

- Tiles are `FamilyHasRejection(b)` *(Q-018)* for the shown window, oldest first in reading order, in a
  10 x 10 grid of 100 slots; tile side `min(w / 10, gridHeight / 10)`, left-aligned, the grid filling
  the plot height minus one share-bar row.
- **The 100-slot rule** (DEC-118, product-owner): the grid never exceeds 100 tiles. With no family in
  progress it shows the last `min(k, 100)` complete families; when a family is in progress (`Prefix >
  k·m`) the dashed tile takes the slot after the newest complete tile, and at k >= 100 the grid shows
  the most recent 99 complete families. The caption counts the complete tiles shown, never the dashed
  one: "Last {n} of {k} families" (n = 100 or 99; named `shown` in code), and "{k} families" when every
  complete family is shown. The trailing tile's own rejections are not read; the model exposes
  `HasTrailingFamily` (Prefix > k·m and NoData clear).
- Captions when no family is complete: "No complete family: R = {R} replicates are fewer than the family
  size m = {m}." whenever R < m, at any r (it wins); otherwise "No complete family yet: the first
  completes at replicate {m}." (m <= R and r < m, r = 0 included). At R < m the dashed tile shows for
  r > 0, by DEC-118's r mod m rule. Under NoData no family caption is drawn.
- **Share bar** under the grid on [0, 1]: the empirical fill to `snapshot.FamilyRate` (none when k =
  0), a dashed theory tick at `Theory.ExpectedFamilyRate`, a thin text-muted tick at
  `Theory.ExpectedRejectionRate` labelled "α" (H0 true) or "power"; both ticks always drawn.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape |
|---|---|
| `Lab05ChartModel` | as LAB04's (`From`, `Reusable`, `Copy`, `Lab04ChartModel.cs:226, 267, 297`): from the shown `Lab05Snapshot` and the computation: `AxesFor(parameters)`, `Update(snapshot, parameters, ILab05Computation, Lab05Axes)`, bars and counters (`Below`, `Above`, `Beyond`), the two curves and their labels (`TrueLabelX`, `TrueLabelBeyond`), the critical values, the latest test (`HasLatest`), the power curve cache and markers (`PowerMarkerX`, `PowerMarkerBeyond`, `HasEmpiricalDot`), the tiles and share bar (`HasTrailingFamily`), `NotComputed` (NoData), `Pack`/`Unpack` into layout v6 kind 5 with reused buffers |
| `Lab05Controls` | the control table (DEC-119) over `LabControlTable`: mu0 and mu on a 0.05 grid with 2 decimals, sigma 0.05 / 0.5, the n ladder, the alpha ladder (rungs `Math.Round(start + i * step, decimals)` per segment, as LAB04's conf), the R ladder, the m slider step 1 page 10; static range labels; `ProductStop` |
| `Lab05Session` | per the contract above |
| `Lab05StageFrame` | per the contract above |
| `Lab05ReadoutRoll` | the readouts from the shown snapshot (DEC-120) with DEC-45 marks; `PhoneStrip` as Lab04ReadoutRoll's |
| `Lab05LinkNotices` | as `Lab04LinkNotices`, with the dropped-`reps` notice |

### Behaviour rules

1. **Fill** (decided by tech-lead; R2). `policy.Plan(..., itemsPerUnit: n + 1)`, `FillPolicy`
   unchanged. mu, mu0, sigma, alpha and family drags are Continuous and keep Ready (recount O(Ready) <=
   10 000, regroup O(Ready / m)), so every input draws the exact result; DEC-44's provisional marks
   appear only when a model drag starts while a discrete fill is still behind (Q-017 rule 1). n and reps
   drags, typed sizes, playback, Step and the scrubber hold (DEC-46).
2. **Caps** in `Lab05Session`, confirmed by the profile task: `PreviewItemsPerFrame = 30_000` (floor:
   the default work R(n + 1) = 1 000 x 26 = 26 000; LAB04's 10 000 is below it), `HoldItemsPerFrame =
   20_000` (LAB04's measured value; floor: the 64x advance at the default n, 64 x 50/s x 50 ms
   (`Playback.MaxFrameMs`) = 160 replicates x 26 = 4 160), `RefillItemsPerFrame = HoldItemsPerFrame`.
   Above n = 124 a 64x playback outruns the fill and shows the hold - a named, accepted residual
   (DEC-115). A cap that cannot reach its floor in the frame budget is a finding. No `l5-` case
   exercises the preview path, so the profile task reads ms per item from the hold frames of
   `l5-drag-n-max` and `l5-playback-64x-default` and records the estimated preview frame cost, 30 000 x
   that figure, with no new run; an estimate above one 33 ms frame at x6 is a finding filed as a DEC-68
   residual, and the cap is not lowered below its 26 000 floor (decided by tech-lead's review).
3. **Before live** (DEC-54): fill completely only when `n * R <= WorkWarningLevel` (200 000, then N\*);
   above it the DEC-54 state - the Z axis, both curves, the critical lines and regions, the 40 bars at
   height 0 with edges `Delta + W edge`, the power curve with its ring and no dot, the families theory
   tick with no tiles or fill, no latest triangle, no empirical dot, no trailing tile, no family caption
   and no counters (the NoData flag), and `LabText.AboveLevelCaption` *(Q-019)* in the stage; empirical
   readouts "—" with the reason, theory shown; the above-level summary sentence. The level seam through
   the base (`Open`/`FromLink(..., int workWarningLevel)`); above-level tests inject a lower level.
4. **Panel** (DEC-119) with the product stop on n and reps (R5), the typed refusal with the product-limit
   message, the α helper line, and `LabWorkWarning` under Replicates.
5. **Readouts** (DEC-104, DEC-120), the label switch on `Theory.IsNullTrue`, the p-value floor.
6. **Axes** (DEC-116, DEC-117): all from parameters only. One rule: a mu, mu0, sigma or n drag holds the
   whole drag-start `AxesFor(Parameters)` (n through `OnHeldDragStarting`); an alpha or family drag holds
   nothing (neither axis depends on them); on release a moved axis morphs; a discrete change morphs data
   and axes together; under reduced motion every change jumps.
7. **Layout** (DEC-115).
8. **Catalogue and shell** (DEC-122): `LabCatalogue.Built` gains LAB05 after LAB04 with its card text and
   hero query `v=1&s=3f9a01c2`; `Featured` stays `Built.Take(3)`; the hero stays LAB01; the menu,
   `/labs` and About read the catalogue; About's *Next* sentence drops "Hypothesis tests" (the Q-017
   task-8 precedent; `AboutText.cs:49`), so the existing About host test's *Next* assertion changes; the
   card strings live in `CatalogueText.Lab05Title`, `Lab05Question` and `Lab05Prerequisites`
   (`LabCatalogue.cs:19-54`), not in `Lab05Text`; `LabPreview` gains `case Lab05.Id` -> `Lab05Preview`
   (DEC-118's still).
9. **Determinism.** Browser readouts at three states equal the desktop .NET values within 1e-9 relative
   (manual check 2).
10. **Methodology** (DEC-34, DEC-123): the paragraphs in *Methodology copy*.
11. **Fonts.** ᵐ (U+1D50) and the subscripts fall back as LAB04's do (Q-017 rule 11); formulas use
    MathML.

### LAB05 copy (Default, product-owner - DEC-120, DEC-121)

Held verbatim in `Text/Lab05Text` (and `Formulas.Lab05Theory`); typography as Q-014/Q-017 (" - " as
the prose dash; −, ×, ·, √, ≈, Φ, Δ, ᵐ; "95 %" spacing):

- **Title** "Hypothesis tests". **Description** "Test a hypothesis about a mean on sample after sample,
  count how often a true hypothesis is rejected anyway, and see what the significance level, power and
  families of tests mean."
- **Header question** "What do significance level, false rejections and power mean?"
- **What you see** "Each replicate draws n new observations from a normal population N(μ, σ²) and tests
  the hypothesis H₀: μ = μ₀, with σ known. The large chart collects the test statistics Z of all tests so
  far as bars, against the dashed curve N(0, 1) that Z follows when H₀ is true and the dotted curve N(Δ,
  1) that it follows at the true μ. The shaded tails beyond the critical values ±z₁₋α/₂ are the
  rejection regions: a test whose Z lands there rejects H₀. The power curve below gives the probability
  of a rejection at every true mean, with the current μ marked by its empirical rejection rate. The
  families chart groups consecutive tests into families of m and fills each family that has at least
  one rejection. Next to the charts, each readout sits beside its theory."
- **Theory lead** "Draw n independent observations from a normal distribution with mean μ and known
  standard deviation σ, and test the hypothesis H₀: μ = μ₀. The statistic Z = √n·(x̄ − μ₀)/σ follows
  the standard normal N(0, 1) when H₀ is true, and N(Δ, 1) with Δ = √n·(μ − μ₀)/σ when it is not. The
  two-sided test at level α rejects H₀ when |Z| > z₁₋α/₂, the critical value; for α = 0.05 that is about
  1.96."
- **Formulas** (`Formulas.Lab05Theory`, MathML): Z = √n·(x̄ − μ₀)/σ; reject H₀ when |Z| > z₁₋α/₂; p =
  2·Φ(−|Z|); Δ = √n·(μ − μ₀)/σ; power(μ) = Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ); P(reject | H₀) = α;
  P(at least one of m tests rejects | H₀) = 1 − (1 − α)ᵐ; P(at least one of m tests rejects | μ) = 1 −
  (1 − power(μ))ᵐ (two block formulas, eight in all).
- **Theory, power** "Power is the probability of rejecting H₀ when it is false. With α fixed it depends
  on Δ = √n·(μ − μ₀)/σ alone: a larger effect, more observations or a smaller σ move N(Δ, 1) further from
  H₀ and raise it. Cohen's benchmarks call an effect d = (μ − μ₀)/σ of 0.2 small, 0.5 medium and 0.8
  large; at n = 25 and α = 0.05 their power is about 0.17, 0.71 and 0.98. At μ = μ₀ the power curve
  touches α: there every rejection is a false one."
- **Theory, LAB05-3** "One test and many tests. α is the level of one test: when H₀ is true, a single
  test rejects it with probability α. Run m independent tests of true hypotheses and the probability that
  at least one of them rejects is 1 − (1 − α)ᵐ - about 0.64 for 20 tests at α = 0.05. In a family of
  tests a false rejection is the rule rather than the exception, which is why corrections exist:
  Bonferroni's, for example, tests each hypothesis at α/m."
- **Theory, p-value** "The p-value of a test, 2·Φ(−|Z|), is the probability, if H₀ were true, of a
  statistic at least as far from 0 as the one observed. The test rejects exactly when p < α. A p-value is
  not the probability that H₀ is true. When H₀ is true, p is equally likely to fall anywhere between 0
  and 1, so a p-value below 0.05 turns up in about one test in twenty by chance alone."
- **Theory, LAB05-2** "Every replicate is a new test on a new sample: its n observations are its own and
  are never shared with another replicate, so the rates count separate experiments. Testing one growing
  sample again and again until it rejects - peeking - is a different procedure, and its false rejection
  rate is larger than α."
- **Caveats** (one paragraph each):
  1. "Rates are long-run shares. With r tests the rejection rate wobbles around its theory by about √(p(1
     − p)/r): at r = 1 000 and α = 0.05 that is about 0.007, so a run that ends at 0.043 or 0.058 is
     ordinary. With 50 families of 20 the family share wobbles by about 0.07."
  2. "Not rejecting H₀ does not show that it is true. The test controls how often a true H₀ is rejected;
     when its power is low it also keeps a false H₀ most of the time."
  3. "Changing n extends each replicate's own sample instead of drawing a new one, so the picture moves
     smoothly. At any one n the R tests are independent of one another, but the tests you see at n = 25
     and at n = 50 share draws and are not independent repetitions of each other."
  4. "The chart covers a stated range of Z. Tests beyond it are counted in ◂ below and above ▸ and in
     every readout, not dropped; with a large effect the whole sample can lie beyond the axis, and then
     nearly every test rejects. A bar that crosses a critical value is drawn in both colours, split at
     the line; the counts come from each test's own decision."
  5. "Only complete families count. With r tests and family size m there are ⌊r/m⌋ complete families;
     the tests after the last of them form an incomplete family, shown dashed and left out of the family
     share."
  6. "μ is known here only so the lab can tell a false rejection from a correct one. In practice you see
     the result of one test and do not know which kind it is."
- **Presets** (labels only, DEC-102): `no-effect` "No effect", `small-effect` "Small effect (d = 0.2)",
  `medium-effect` "Medium effect (d = 0.5)", `large-effect` "Large effect (d = 0.8)".
- **Try this** (title - text), in DEC-103's order:
  - `try-false-rejections` "No effect, some rejections" - "Here μ = μ₀, so H₀ is true and every rejection
    is a false one. About 5 % of the 1 000 tests land beyond the critical values ±1.96, and the false
    rejection rate settles near α = 0.05. That is what α promises: how often a true H₀ is rejected - not
    the chance that a given rejection is wrong."
  - `try-family-of-20` "A family of 20 tests" - "Still no effect, now 2 000 tests in 100 families of 20.
    Each test rejects with probability 0.05, but a family has at least one false rejection with
    probability 1 − 0.95²⁰, about 0.64. Watch the family share settle near 0.64 while the rate per test
    stays near 0.05. Then drag Family size m: at m = 1 the two agree, and at m = 100 the theory is about
    0.99."
  - `try-small-effect` "A small effect is easy to miss" - "Now μ = 0.2, a small effect (d = 0.2), with 25
    observations per test. The dotted curve sits only one unit right of H₀, and the power is about 0.17:
    most tests miss an effect that is really there. A result that is not significant is not evidence of
    no effect."
  - `try-grow-n` "More data, more power" - "The same small effect with 500 tests. Drag Observations per
    replicate n slowly from 25 up to 200. Δ = √n·(μ − μ₀)/σ grows, the dotted curve moves away from H₀,
    the power curve narrows, and the power climbs from about 0.17 to about 0.81. Under H₀ the false
    rejection rate would stay at α at every n."
  - `try-alpha-tradeoff` "A stricter α costs power" - "A medium effect (μ = 0.5, d = 0.5) with n = 25 has
    power about 0.71 at α = 0.05. Drag Significance level α down to 0.01: the critical values move out
    from ±1.96 to ±2.58 and the power falls to about 0.47. Then set True mean μ to 0, equal to μ₀: every
    rejection is now false, and the rate follows α."
- **Labels** "Hypothesised mean μ₀", "True mean μ", "Known std. deviation σ", "Observations per
  replicate n", "Significance level α", "Replicates R", "Family size m"; the α helper line "Reject H₀ when
  |Z| > {c}" (c to 4 significant digits); rejected-key labels as LAB03's `RejectedKeyLabel`; the
  product-limit messages LAB03's, with `Lab05.WorkLimit` *(Q-018)*.
- **Readouts** (name - tooltip):
  - "Replicates", written "120 / 1 000 replicates" ("1 / 1 replicate") - "Tests computed so far, out of R.
    Each replicate draws n new observations and runs one test."
  - "False rejection rate" (μ = μ₀) - "Share of the completed tests that reject H₀ although it is true." /
    "Empirical power" (μ ≠ μ₀) - "Share of the completed tests that reject H₀. Here H₀ is false, so every
    rejection is correct." Second line "48 / 1 000 rejected". Against "α" - "The significance level: the
    probability that one test rejects a true H₀." or against "Power" - "The probability that one test
    rejects H₀ at the true μ: Φ(−z₁₋α/₂ + Δ) + Φ(−z₁₋α/₂ − Δ)."
  - "Families with a false rejection" (μ = μ₀) - "Share of the complete families of m consecutive tests in
    which at least one test rejects the true H₀. A trailing family with fewer than m tests is not
    counted." / "Families with at least one rejection" (μ ≠ μ₀) - "Share of the complete families of m
    consecutive tests with at least one rejection. A trailing family with fewer than m tests is not
    counted." Second line "31 / 50 families". Against "1 − (1 − α)ᵐ" - "The probability that at least one
    of m independent tests rejects, each with probability α." or against "1 − (1 − power)ᵐ" - "The
    probability that at least one of m independent tests rejects, each with probability equal to the
    power."
  - "Latest p-value" (second line "Rejected" / "Not rejected", from the latest test's Rejected flag) -
    "The p-value of the latest test, 2·Φ(−|Z|). The test rejects H₀ when |Z| > z₁₋α/₂, that is when p <
    α. Values below 10⁻⁹⁹ show as < 1e−99."
- **Undefined** "Needs at least 1 replicate."; "Needs at least {m} replicates for one family." ("Needs at
  least 1 replicate for one family." at m = 1); second lines not shown at r = 0. Above the level DEC-54's
  shared strings (`Lab02Text.AboveLevelCaption`, `AboveLevelReason`, `Computing`, through `LabText`
  *(Q-019)*), the caption on the stage only.
- **Stage tag** "Updating…"; DEC-44's "Preview: first {0} of {1} replicates" / "Preview: {0} of {1}" only
  in the rule-1 case. **Work warning** "n × R = <total> draws".
- **Phone strip** (under 768 px): "Replicates" r / R; then "False rejections | α" (μ = μ₀) or "Power |
  theory"; then "Families | theory" ("—" while no family is complete). The p-value and count lines stay
  in the full card.
- **Live announcement** (final values, "—" when undefined; values illustrative): "1 000 / 1 000
  replicates. False rejection rate 0.04800, 48 / 1 000 rejected, α 0.05000. Families with a false
  rejection 0.6200, 31 / 50 families, 1 − (1 − α)ᵐ 0.6415. Latest p-value 0.3711, not rejected." Off H₀ it
  uses "Empirical power … Power …" and "Families with at least one rejection … 1 − (1 − power)ᵐ …".
- **Summary** (`#lab05-summary`, A11Y-04):
  - r >= 1: "{r} / {R} tests of H₀: μ = {mu0} at level α = {alpha}, each on {n} new draws with σ =
    {sigma} known, while the true mean is {mu}. Their statistics Z as bars, against the dashed curve N(0,
    1) and the dotted curve N(Δ, 1) with Δ = {delta}, and the rejection regions beyond ±{c} shaded;
    {rejections} of {r} reject H₀. Below, the power curve with the empirical rate at μ, and {blocks}
    complete families of {m} tests, {k} of them with at least one rejection." When μ = μ₀, "and the
    dotted curve N(Δ, 1) with Δ = {delta}" becomes "which Z follows here, since H₀ is true"; when blocks
    = 0 the last clause is "and no complete family of {m} tests yet".
  - r = 0: "No tests yet: 0 / {R} tests of H₀: μ = {mu0} at level α = {alpha}, each on {n} draws with σ =
    {sigma} known, while the true mean is {mu}. The curves N(0, 1) and N(Δ, 1) with Δ = {delta}, and the
    rejection regions beyond ±{c}; below, the power curve and families of {m} tests."
  - Above the level, before the first complete live frame: "Too many draws to compute in advance: {r} /
    {R} tests, each on {n} draws at level α = {alpha}, are computed in your browser. Shown meanwhile: the
    curves N(0, 1) and N(Δ, 1) with the rejection regions beyond ±{c}, and the power curve."
  - {r} / {R} by `NumberFormat.Progress`; real values to 4 significant digits.
- **Accessible names** stage "Histogram of the test statistics Z with the null and true distributions and
  the rejection regions"; power "Power curve: the probability of a rejection at each true mean μ, with the
  empirical rate at the current μ"; families "Families of m consecutive tests, filled when at least one
  test rejects"; canvas "Test statistics, the power curve and families of tests".
- **Legend** (one, three groups): "Test statistic": "Tests by their Z (filled bars)", "Part of a bar
  beyond a critical value (rose)", "Z under H₀, N(0, 1) (dashed)", "Z at the true μ, N(Δ, 1) (dotted)",
  "Rejection region, area α under H₀ (shaded)", "Critical values ±z₁₋α/₂ (thin lines)", "Latest test
  (triangle)"; "Power curve": "Power at each true μ (dashed)", "Power at the current μ (ring)",
  "Empirical rejection rate at the current μ (filled dot)", "α (thin line)", "μ beyond the chart
  (arrow)"; "Families": "Family with at least one rejection (filled)", "Family with no rejection
  (outline)", "Incomplete family, not counted (dashed outline)", "Share of families (bar)", "Theory 1 − (1
  − p)ᵐ (dashed tick)", "Rate of one test, α or power (thin tick)".
- **Axes and headings** stage x "Test statistic Z", y "Density"; power x "True mean μ", y "P(reject)";
  share bar "Share of families"; headings "Power curve", "Families of tests".
- **Canvas words** (data attributes, as LAB04's): "H₀", "H₀ (true)", "true μ", "Reject H₀", "α",
  "power", "{k} tests beyond the axis" / "1 test beyond the axis", "◂ {k} below", "above {k} ▸", "Last {n}
  of {k} families", "{k} families", and the two no-family captions.
- **Card** question "What do significance level, false rejections and power mean?"; "Prerequisites:
  high-school algebra; the Estimation and confidence intervals lab helps · About 10 min".

Doc 04's LAB05 section gains the pointer line to this copy (a task).

### Methodology copy (Default, product-owner - DEC-123)

Verbatim in `Text/MethodologyText`; constants use `Lab05.Id` and `Lab05.StreamName`:

- (a) `StreamsLab05`, after `StreamsLab04`: "In Hypothesis tests each replicate is one stream, with a
  generator of its own: replicate r, numbered from 0, draws its observations from the stream (\"lab05\",
  \"obs\", r), and its observation j, also numbered from 0, is the (j + 1)th uniform of that stream.
  Growing the sample size n continues every replicate's stream, and adding replicates adds new streams at
  the end."
- (b) `HypothesisTests`, after `C4`: "Hypothesis tests computes every test in standard form. A
  replicate's n standardised values are e = Φ⁻¹(U); with ē their mean, W = √n·ē depends on the draws
  alone, and the test statistic is Z = W + Δ with Δ = √n·(μ − μ₀)/σ - exactly √n·(x̄ − μ₀)/σ. So changing
  μ, μ₀ or σ moves every Z by the same Δ and draws nothing. The histogram is built over W, in 40 bins of
  width 0.2 from −4 to 4; on the chart the bins move with Δ while their counts stay. A test rejects H₀
  when |Z| > z₁₋α/₂, strictly, so a statistic exactly on the critical value does not reject. The decision
  is made from Z, and the p-value 2·Φ(−|Z|) is reported beside it; the two can disagree only within
  rounding distance of the critical value, and there the decision counts."
- (c) `Families`, next: "Families are consecutive blocks of tests. With family size m, the first family
  holds the first m tests, the second the next m, and so on, so after r tests there are ⌊r/m⌋ complete
  families. The tests after the last complete family form an incomplete one, which is left out of the
  family share until it is complete. Changing m regroups the same tests and draws nothing."
- (d) `NormalCdf`, next: "Quant computes the normal cumulative distribution function Φ itself, by W. J.
  Cody's rational Chebyshev approximations (1969): one rational function for |x| up to about 0.66, a
  second up to √32, and an asymptotic form beyond, with exp(−x²/2) split into two factors so its rounding
  stays small. The smaller tail Φ(−|x|) is computed directly, never as 1 minus the other, so tiny p-values
  keep their precision; Φ(x) for x > 0 is 1 minus that tail. Beyond |x| of about 38.5 the tail is smaller
  than the smallest positive 64-bit number, and Quant returns 0."
- (e) Accuracy, a new item after the Student t item: "The normal cumulative distribution function Φ has no
  closed form either; its smaller tail agrees with high-precision reference values to a relative error of
  10⁻¹³ or better down to about 10⁻³⁰⁰. Readouts show a p-value below 10⁻⁹⁹ as \"< 1e−99\"."
- (f) References, after Wichura: "W. J. Cody, \"Rational Chebyshev approximations for the error
  function\", Mathematics of Computation 23(107), 1969." The implementing task confirms the title and the
  issue number against `Normal.cs`'s source comment and drops "(107)" if it cannot (the Q-017 "5.2"
  precedent).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab05.WorkWarningLevel`'s value (R1) and
its test. If N\* comes out below a curated item's size (the largest is 50 000), lowering that item's
`reps` (engine data from Q-018) is a spec amendment decided by product-owner (DEC-56's rule). Host tests
build any above-level query from `Lab05.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsSix                                                     (renamed from Version_IsFive)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 5)

Lab01ChartModelTests / Lab02ChartModelTests / Lab03ChartModelTests / Lab04ChartModelTests
- (changed) the round-trip tests assert version 6; kinds 0-4 keep their indices

Lab05ControlsTests
- ControlSpec_EveryLab05Parameter_HasOne
- Ladder_ObservationsIsLab03Ladder
- Ladder_ObservationsHoldsProbeAndStopValues                        (10, 20, 25, 50, 100, 200, 500)
- Ladder_AlphaHitsEndsAndDecidedSteps
- Ladder_AlphaRungsHaveAtMostThreeDecimals
- Ladder_ReplicatesHoldsStopValues                                  (1 000, 4 000, 5 000, 10 000)
- FamilySlider_StepOnePageTen
- MuAndMu0_StepFiveHundredths
- ProductStop_StopsAtEffectiveMax                                   (R5)
- RangeLabels_AreStatic

Lab05SessionTests
- FromLink_OpensParsedState
- FromLink_InvalidKey_OpensDefaultWithNotice
- FromLink_OverProductLimit_DropsRepsWithNotice
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously                          (injected level)
- Reopen_AboveLevel_DoesNotFillSynchronously
- Reopen_KeepsInjectedLevel
- HasResult_FalseUntilFirstCompleteFrame
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState
- AlphaDrag_RecountsWithoutFillAndHoldsNoAxes
- FamilyDrag_RegroupsWithoutFill
- MuMu0SigmaOrObservationsDrag_HoldsTheDragStartAxes                (DEC-116, DEC-117; n via OnHeldDragStarting)
- MuMu0OrSigmaDragEnd_AsksForMorph
- ObservationsDragEnd_AsksForMorphWhenAxisMoved
- Reopen_ClearsHeldAxes                                             (OnOpened)
- ModelDrag_ReleaseNeverReachesAfterMove
- ModelDrag_WhileFilling_IsProvisionalUntilFilled                   (DEC-44)
- ObservationsDrag_Holds_UpdatesPerReadyRung                        (DEC-46, R2)
- ReplicatesDrag_Holds
- ReplicatesChange_Grows
- Drag_AsksForNoTransition
- SeedChange_CrossFadesAndKeepsProgress                             (ENG-15)
- ReplicatesChange_ClampsProgress                                   (ENG-13)
- Playback_OneX_AddsFiftyReplicatesPerSecond
- Step_AddsOneReplicate
- Preset_SetsMu0SigmaAndMuKeepsSizesSeedAndProgress                 (DEC-102)
- TryThis_End_SetsProgressToNewReplicates                           (DEC-103)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid
- ProductLimit_TypedValueRefusedWithProductLimitMessage             (R5)
- StopAt_ObservationsAndReplicates_StopAtEffectiveMax               (R5)
- WorkWarning_AboveLevel_IsShown                                    (injected level)
- WorkWarning_AtOrBelowLevel_IsHidden
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteHypothesisTestsLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                   (ENG-04)
- ItemsPerReplicate_IsObservationsPlusOne                           (R2)
- Caps_PreviewAtLeastDefaultWork                                    (>= 26 000)
- Caps_HoldAtLeastPlaybackAdvanceAtDefaultObservations              (>= 4 160)

Lab05StageFrameTests
- Step_UsesLab05Caps                                                (the one named run at n 200, R 10 000)
- Step_PassesObservationsPlusOneAsItemsPerUnit
- Step_MuDrag_BuildsWithTheHeldAxes
- Step_ObservationsDrag_BuildsWithTheHeldAxes
- Step_MuDragRelease_DrawsWithMorph
- Step_AlphaDrag_DrawsEachInputWithoutTransition
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag
- Step_Hold_KeepsPendingTransition
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph              (DEC-54)

Lab05ChartModelTests
- ZAxis_FromParametersOnly                                          (DEC-116)
- ZAxis_ClampsDeltaAtEight
- XTicks_AreRoundTicksOverTheZAxis
- Bars_AreWEdgesShiftedByDelta                                      (R4)
- Bars_CountsUnchangedByModelChange
- Bars_DensityIncludesBelowAndAboveInTotal
- Counters_CountWBelowAboveAndBinsWhollyOutsideTheAxis
- YMax_IsHeadroomOverTallestBarOrPdfPeak                            (DEC-73)
- Bars_AtPrefixZero_AreZeroHeight
- Pdfs_H0AtZeroTrueAtDelta
- Curves_NullTrue_DrawsH0OnlyFlagged
- CurveLabels_SpreadApart
- TrueMuLabel_DeltaBeyondAxis_ClampedToNearerEdgeWithChevron        (DEC-116)
- CriticalValues_ArePlusMinusTheoryCriticalValue
- Latest_IsTestAtPrefixMinusOne
- Latest_RejectedFromTestRejected                                   (R3)
- Latest_AtPrefixZero_IsAbsent
- Power_IsPowerAtOverTheRange
- PowerRange_IsMu0PlusMinusTwoSigma                                 (DEC-117)
- PowerRange_IndependentOfMuNAndAlpha
- Power_ObservationsOrAlphaChange_RecomputesTheCachedCurve
- PowerRing_IsTheoryPower
- EmpiricalDot_OnlyFromOneReplicate
- PowerMarkers_MuOutsideAxis_ClampToNearerEdgeWithChevron
- Tiles_AreLastHundredCompleteFamiliesOldestFirst                   (DEC-118)
- Tiles_FlagIsFamilyHasRejection
- Tiles_TrailingIncompleteFamily_IsMarkedAndUnfilled
- Tiles_NeverMoreThanHundredSlots                                   (k 99 + one in progress = 100 tiles; k 100 with none; k 100 with one = 99 + 1; k 250 with and without)
- FamilyNote_AllShown_SaysKFamilies
- FamilyNote_AboveHundred_SaysLastHundredOfK
- FamilyNote_AboveHundredWithOneInProgress_SaysLastNinetyNineOfK
- FamilyNote_NoneCompleteYet_NamesReplicateM
- FamilyNote_RepsBelowFamilySize_NamesRAndM
- FamilyNote_RepsBelowFamilySizeAtZero_NamesRAndM
- ShareBar_FillIsSnapshotFamilyRateTicksAreExpectedFamilyRateAndP
- ShareBar_NoCompleteFamily_HasNoFill
- Update_WithHeldAxes_PacksThem
- AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData                (DEC-54)
- NotComputed_AtProgressAboveZero_HasNoLatestDotTrailingTileOrFamilyCaption (NoData)
- Update_CopiesValues_HeldViewNeverReadsTheRun
- Pack_RoundTripsThroughLayoutV6KindTests
- Pack_GeometryHeaderIsNineteenLong
- Pack_FlagsCarryNullTrueLatestRejectedAndNoData
- Compact_DrawsBarsH0RegionsAndCriticalLinesOnly                   (DEC-118)
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab05ReadoutRollTests
- Readouts_RateLabelSwitchesOnIsNullTrue                            (DEC-104)
- Readouts_RejectionsFromSnapshotOnly                               (R3)
- Readouts_LatestPValueSecondLineFromRejectedFlag
- Readouts_PValueBelowFloor_IsLessThanOneEMinus99
- Readouts_FamilyRateUndefinedBelowM
- Readouts_AtZeroReplicates_UndefinedNeedingOne
- Readouts_Provisional_MarksEmpiricalValuesOnly                     (DEC-45)
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- PhoneStrip_IsReplicatesRateFamilies

Lab05LinkNoticesTests
- RejectedAlpha_NamesSignificanceLevelLabel
- RejectedFamily_NamesFamilySizeLabel
- DroppedReps_OverProductLimit_NamesReplicatesLabel

Lab05TextTests
- Undefined_NeedsOneReplicateAndMForAFamily_AreVerbatim
- ProductLimitMessage_NamesTheOtherSizeAndTheMaximum
- WorkWarning_UsesTimesSignAndReadsDraws
- TryThisAndPresets_PromiseNoExactOutcome
- Explanation_SeparatesOneTestFromAFamily                           (LAB05-3)
- Explanation_EveryReplicateIsANewSample                            (LAB05-2)
- Summary_NullTrueAndNoFamilyVariants
- Summary_AboveLevel_NamesProgressAndComputedInBrowser
- Announcement_NamesEveryPairWithItsTheory
- AlphaHelper_IsRejectWhenAbsZOverCToFourSignificantDigits          (rule 4)

MethodologyTextTests
- Lab05_AllSixParagraphs_AreVerbatim                                (DEC-123, (a)-(f))

LabCatalogueTests
- Built_HasLab01ToLab05InOrder                                      (DEC-122; renamed from Built_HasLab01ToLab04InOrder)
- Lab05_HasPrerequisitesMinutesAndQuestion
- Featured_IsStillLab01ToLab03                                      (existing)
- Hero_IsStillLab01                                                 (existing)

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab05_WorkWarningLevel_IsNStarValue                               (R1; new - Q-018 has no level-value test)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab05)
- Get_HypothesisTests_RendersTitleExplanationAndFormulasOnTheServer
- Get_HypothesisTests_PrerendersTheIslandAsWebAssemblyComponent
- Get_HypothesisTests_PrerendersControlsDisabled
- Get_HypothesisTests_WithQuery_PrerendersThatState
- Get_HypothesisTests_InvalidQuery_PrerendersTheNotice
- Get_HypothesisTests_OverTheProductLimit_PrerendersRepsNotice
- Get_HypothesisTests_HasNoscriptNotice
- Get_HypothesisTests_PrerendersHistogramPowerAndFamilies
- Get_HypothesisTests_PrerendersRejectionRegionsAndCriticalLines
- Get_HypothesisTests_PrerendersRejectedBarPartsBeyondTheCriticalValue
- Get_HypothesisTests_PrerendersBeyondAxisCaption                   (|Delta| > 8)
- Get_HypothesisTests_PrerendersTileGridAndShareBar
- Get_HypothesisTests_RepsBelowFamilySize_PrerendersNoFamilyCaption
- Get_HypothesisTests_DefaultQuery_HasNoWorkWarning
- Get_HypothesisTests_AboveWarningLevel_PrerendersWorkWarning
- Get_HypothesisTests_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts
- Get_HypothesisTests_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                (existing, now covers the route)
- Get_Labs_ListsLab05CardAfterLab04WithMetaLine                     (DEC-122)
- Get_Labs_Lab05CardPreview_PrerendersCompletedTestStatisticSvg     (DEC-118)
- Get_AnyPage_LabsMenuListsLab05
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                    (changed: five, and its Next assertion no longer starts with "Hypothesis tests")
- Get_Home_FeaturesThreeLabsWithoutLab05AndHeroStaysLab01
- Get_Methodology_HasLab05StreamsAndNormalCdf                       (rule 10)
```

**Test sizes** (the user's rule, 2026-10-19): unit and host tests use the defaults or small sizes (`n <=
20`, `R <= 300`) except the one named run at n 200, R 10 000 (`Step_UsesLab05Caps`).

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium, enforced CSP: no console error or violation; the stage with the split bars,
   counters and the beyond-axis caption (a query with |Δ| > 8), both curves and "H₀ (true)" under H₀, the
   latest-test triangle; the small pair side by side and stacked at 320, 375, 767, 768, 1200 and 1440 px;
   the tile grid with the 100-slot rule and its captions, the share bar; the α drag moving the regions;
   the μ, μ₀, σ and n drags over held axes and the release morphs; the product stop on both sliders and
   the typed refusal; presets, Try this, playback, Share; both themes, reduced motion; the card preview,
   About, the menu, the home unchanged; LAB04 unchanged after `measureSmallPair` (briefly); the morph on
   release after a mu or an n drag, a typed m change and an R grow (kind 5's `betweenTests`); the "true μ"
   label clamped with its chevron when Δ is beyond the axis; an above-level link with t > 0 drawing no
   triangle, dot, trailing tile, family caption or counters (NoData); rule 11's fallback glyphs (ᵐ and the
   subscripts).
2. **Determinism** - browser readouts at three states (defaults; `try-alpha-tradeoff`; n 200, R 10 000)
   against desktop .NET values within 1e-9 relative.
   **Results of checks 1 and 2 (task 12, 2026-10-19).** Release publish, Production, CSP enforced; headless
   Chrome and Microsoft Edge (Firefox not available locally). Check 1 passes in both: no console error, CSP
   violation or HTTP error; the stage under H₀ (split bars, counters, "H₀ (true)", both curves, latest
   triangle); beyond-axis captions and counters with the clamped "true μ" label; side by side from 768 px
   and stacked below, no sideways scroll from 320 to 1440 px, the phone strip and parameter sheet at 375;
   the tile grid with "Last 100 of 200 families", the dashed tile and the share bar; α by keyboard moving
   the regions; μ, μ₀, σ and n drags holding the axes and morphing on release; the product stops and the
   typed refusal; all presets and Try this; playback, Step and Share; dark theme, reduced motion; the
   catalogue card, menu, About and Methodology; NoData above the level; rule 11's glyphs. One finding - the
   family-rate formula overflowed its column - fixed as Open question 15 records and re-checked at 1280
   and 375 px (LAB04's formulas unchanged). Check 2: counts and the rates derived from them equal the
   desktop .NET values exactly at all three states (defaults at t 1 000: 49 / 1 000 rejected, 33 / 50
   families; `try-alpha-tradeoff`: 692 / 1 000, 50 / 50; n 200, R 10 000: 476 / 10 000, 313 / 500);
   theory values and p-values agree to the four significant digits shown. The 1e-9 comparison of every
   value was not possible: the stage module is pinned by an integrity hash, so its frames cannot be read
   from the page; the counts' exact match covers the engine's determinism.
3. **Performance** (R1; default proposed by tech-lead) - `measure.mjs` gains `PAGE05` and `l5-` cases;
   uninstrumented Release, Production, x6, median of 3, no reruns of a noisy run (it is reported):

   | Case | Setup | Gate |
   |---|---|---|
   | `l5-drag-mu-default` | n 25, R 1 000 | p95 <= 70.3 ms; a miss is DEC-68's residual |
   | `l5-drag-mu-max` | n 200, R 10 000, family 1 | p95 <= 70.3 (R1's mu drag at R 10 000); a miss is DEC-68's residual |
   | `l5-drag-alpha-default` | the recount path | p95 <= 70.3; a miss is DEC-68's residual |
   | `l5-drag-n-max` | n 1 -> 200 at R 10 000, held | p95 <= 82.1; a miss is DEC-68's residual |
   | `l5-playback-64x-default` | | reported |
   | `l5-seed-default` | `kind: 'hold'` | `later`, against the same session's `l4-seed-default` |
   | `l5-step-max` | n 200, R 10 000, t 5 000 | reported against 100 ms (ENG-62) |
   | `l5-reopen-default` | | <= 1 100 ms to final draw, <= 950 ms longest task |

   N\* (R1): query `n=1&reps=10000&t=10000`, one n flick to the probe's rung, read from the last input to
   the final draw (Q-017's decision), pass at <= 500 ms; probes 200 000 (n 20), 500 000 (n 50), 1 000 000
   (n 100), 2 000 000 (n 200); start at 200 000; if it passes probe 500 000 then 1 000 000; if it fails
   probe 100 000 (n 10, the one fallback, still above every curated item); at most three probes, so
   2 000 000 is never probed - a pass at 1 000 000 sets the level there, which also keeps an above-level
   state reachable for the host tests; if the 100 000 fallback fails, that is a finding for the main agent
   (Q-017's "below 100 000 is a finding"); `Lab05.WorkWarningLevel` = the largest passing size. No reps
   flick (it measures no fill). The caps' preview estimate as rule 2.
4. **Memory** (x1, one repeat each, Q-017's precedent) - `l5-memory-default` and `l5-memory-growth` (n
   through its rungs 1 -> 500 at R 4 000, then n set to 200, then reps to 10 000 - a two-step growth, so
   the task extends `measure.mjs`'s `memory` kind, which takes one `grow` slider today, `measure.mjs:312`,
   to a second step): JS heap plus .NET linear memory at most 256 MB (ENG-65).

   Budget: 24 gate runs + up to 9 N\* runs + 2 memory runs, about 35 runs, about 30 min plus one publish,
   under 1 h (the user's short-perf rule).

   **Results (task 11, 2026-10-19).** Uninstrumented Release, Production, CSP enforced, headless Chrome,
   idle rAF 17.5-18 ms, x6, three invocations, no reruns; 35 runs in about 26 min. Medians, ms:

   | Case | Reading | Median (runs) | Gate | Verdict |
   |---|---|---|---|---|
   | `l5-drag-mu-default` | p95 | 71.3 (86 / 71.3 / 70.4) | <= 70.3 | miss by 1.0, DEC-68 residual |
   | `l5-drag-mu-max` | p95 | 74.7 | <= 70.3 | miss, DEC-68 residual |
   | `l5-drag-alpha-default` | p95 | 86 | <= 70.3 | miss, DEC-68 residual |
   | `l5-drag-n-max` | p95 | 130.4 | <= 82.1 | miss, DEC-68 residual |
   | `l5-playback-64x-default` (n 25, R 10 000, task 10's setup) | frame p95 | 47.5 | reported | - |
   | `l5-seed-default` | `later` | 74.2 (same sessions' `l4-seed-default` 66.7) | reported | about 11 % above LAB04 |
   | `l5-step-max` | p95 | 64.9 | 100 (ENG-62) | pass |
   | `l5-reopen-default` | to final draw / longest task | 881.2 / 725.9 | 1 100 / 950 | pass |

   N\*: 200 000 (n 20) 483.4 ms, pass; 500 000 (n 50) 849.6 ms, miss; 1 000 000 not probed and the
   100 000 fallback not needed. `Lab05.WorkWarningLevel` = 200 000, the initial value now measured; every
   curated item stays at or below it (largest 100 000). Memory (x1): `l5-memory-default` 53.1 MB
   (JS 7 + .NET 46.1), `l5-memory-growth` 121.8 MB (JS 6.8 + .NET 115), both within 256 MB. Caps (rule 2):
   the hold frames of `l5-drag-n-max` cost about 52.5 ms per 20 000-item hold update, at most about
   2.6 µs per item with the fixed cost; the preview estimate 30 000 x 2.6 µs is about 79 ms, above one
   33 ms frame - a finding filed as a DEC-68 residual, and the cap stays at 30 000 (its floor is 26 000);
   the hold frame itself (about 52 ms at 20 000) is also above one frame, recorded with it. All three
   caps unchanged (30 000 / 20 000 / 20 000).

## Architecture docs at merge

- `05-BFF-Topology.md`: *The LAB05 page* (path, island on Q-019's base, the three charts, the held axes,
  the tile grid, the exact model drags, the product stop), layout table version 6 and kind 5, the
  `measureSmallPair` helper; *Current state* with LAB05's results and residuals (the 64x hold above n =
  124 among them).
- `01-Solution-Structure.md`: Quant.Web's `Labs/Lab05/`.
- `08-Testing-Strategy.md`: the `l5-` cases and the N\* fallback probe.
- Product spec: doc 04's LAB05 pointer line to this spec's copy; `07-decisions.md` DEC-115..123.

## Plan

Inside out, as Q-017, on Q-019's base: the start gate first (a spec commit that re-checks every member
named *(Q-018)* or *(Q-019)* against the merged code and fixes drift), then the layout table with the
module's tween and the shared measure helper, and the text, controls and computation seam; then the
session, the chart model and the readout roll; the frame; the components, island, page and the module's
kind-5 drawing; the catalogue and shell, and the measurement script; the profile; the manual checks. No
`*.Sdk`, endpoint, migration or deployment order.

- **Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts only
  when the user says so, after Q-018 and Q-019 merge.** The branch is then rebased onto `main`.
- **One-way door**: the public path `/labs/hypothesis-tests` (task 8).
- **Shared files.** `StageLayout.cs` and the LAB01-LAB04 chart-model test literals: task 2.
  `lab-stage.js`: tasks 2 (constants, `sameShape`/`betweenTests`, `measureSmallPair`) and 8 (kind-5
  drawing), in that order. `Text/Lab05Text.cs`, `Formulas`, `MethodologyText`, `CatalogueText`: task 3.
  `LabCatalogue.cs`, `LabPreview.razor`, `AboutText.cs`, `Methodology.razor` and the shell host tests:
  task 9. `measure.mjs` and the perf README: task 10. `Lab05.cs` (the level) and `LabDefinitionTests.cs`:
  task 11.
- **Test sizes**: the user's rule - defaults or `n <= 20`, `R <= 300`, one named run at n 200, R 10 000;
  a task runs its own test project while working, and the solution build and tests once before its
  commit.
- **Waves**: {1} -> {2, 3} -> {4, 5, 6} -> {7} -> {8} -> {9, 10} -> {11} -> {12}.

## Tasks

- [x] 1. Start gate (a spec commit, no code): after Q-018 and Q-019 merge, rebase onto `main` and
  re-check every member marked *(Q-018)* or *(Q-019)* - `Lab05Run` (`Unfilled`, `Snapshot`,
  `Provisional`, `Test`, `FamilyHasRejection`), `Lab05Snapshot` (`Histogram`, `Rejections`,
  `RejectionRate`, `FamilyRate`, `CompleteBlocks`, `LatestPValue`, `Prefix`), `Lab05Theory` (`PowerAt`,
  `IsNullTrue`, `CriticalValue`, `Delta`, `ExpectedFamilyRate`, `ExpectedRejectionRate`, `Power`),
  `Lab05.Slug`, `Lab05.WorkLimit`, `Normal.Cdf`, `LabSession`'s hooks (`OnMoveStarting`,
  `OnHeldDragStarting`, `OnMoveEnded`, `OnOpened`, `RequestTransition`, `Initialise`), `LabStageFrame`
  (`BuildHeldIfNotLive`), `ILabChartModel`, `LabControlTable.ProductStop`, `LabText.AboveLevel*` - and
  record any drift as a spec amendment. No tests (documentation). - Depends on: none
- [x] 2. Layout table version 6 and `KindTests`: `StageLayout` (Version 6, `KindTests` = 5, the kind-5
  indices, `TestsGeometryHeaderLength` = 19), `lab-stage.js`'s tables and version, `sameShape`'s
  `KindTests` branch and `betweenTests`, `measureSmallPair` factored out of `measureIntervals` with
  `captionLine` (kind 4 unchanged), the version literals in the LAB01-LAB04 chart-model tests. Tests:
  `Version_IsSix`, the changed round-trip literals. - Depends on: 1
- [x] 3. `Text/Lab05Text` (the *LAB05 copy* and canvas words, verbatim), `Formulas.Lab05Theory`,
  `CatalogueText.Lab05*`, `MethodologyText` (a)-(f), `Lab05Controls` (ladders with `Math.Round` rungs,
  over a private `LabControlTable`), `Lab05LinkNotices`, `ILab05Computation`, `Lab05RunComputation`,
  `Lab05Result`. Tests: `ControlSpec_EveryLab05Parameter_HasOne`, `Ladder_ObservationsIsLab03Ladder`, `Ladder_ObservationsHoldsProbeAndStopValues`, `Ladder_AlphaHitsEndsAndDecidedSteps`, `Ladder_AlphaRungsHaveAtMostThreeDecimals`, `Ladder_ReplicatesHoldsStopValues`, `FamilySlider_StepOnePageTen`, `MuAndMu0_StepFiveHundredths`, `ProductStop_StopsAtEffectiveMax`, `RangeLabels_AreStatic`, `RejectedAlpha_NamesSignificanceLevelLabel`, `RejectedFamily_NamesFamilySizeLabel`, `DroppedReps_OverProductLimit_NamesReplicatesLabel`, `Undefined_NeedsOneReplicateAndMForAFamily_AreVerbatim`, `ProductLimitMessage_NamesTheOtherSizeAndTheMaximum`, `WorkWarning_UsesTimesSignAndReadsDraws`, `TryThisAndPresets_PromiseNoExactOutcome`, `Explanation_SeparatesOneTestFromAFamily`, `Explanation_EveryReplicateIsANewSample`, `Summary_NullTrueAndNoFamilyVariants`, `Summary_AboveLevel_NamesProgressAndComputedInBrowser`, `Announcement_NamesEveryPairWithItsTheory`, `AlphaHelper_IsRejectWhenAbsZOverCToFourSignificantDigits`, `Lab05_AllSixParagraphs_AreVerbatim`. - Depends on: 1
- [x] 4. `Lab05Session` on `LabSession` (hooks, held axes, product stop and refusal, caps at their
  floors, the level seam, DEC-54). Tests: `FromLink_OpensParsedState`, `FromLink_InvalidKey_OpensDefaultWithNotice`, `FromLink_OverProductLimit_DropsRepsWithNotice`, `Open_AtOrBelowLevel_FillsSynchronously`, `Open_AboveLevel_DoesNotFillSynchronously`, `Reopen_AboveLevel_DoesNotFillSynchronously`, `Reopen_KeepsInjectedLevel`, `HasResult_FalseUntilFirstCompleteFrame`, `AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState`, `AlphaDrag_RecountsWithoutFillAndHoldsNoAxes`, `FamilyDrag_RegroupsWithoutFill`, `MuMu0SigmaOrObservationsDrag_HoldsTheDragStartAxes`, `MuMu0OrSigmaDragEnd_AsksForMorph`, `ObservationsDragEnd_AsksForMorphWhenAxisMoved`, `Reopen_ClearsHeldAxes`, `ModelDrag_ReleaseNeverReachesAfterMove`, `ModelDrag_WhileFilling_IsProvisionalUntilFilled`, `ObservationsDrag_Holds_UpdatesPerReadyRung`, `ReplicatesDrag_Holds`, `ReplicatesChange_Grows`, `Drag_AsksForNoTransition`, `SeedChange_CrossFadesAndKeepsProgress`, `ReplicatesChange_ClampsProgress`, `Playback_OneX_AddsFiftyReplicatesPerSecond`, `Step_AddsOneReplicate`, `Preset_SetsMu0SigmaAndMuKeepsSizesSeedAndProgress`, `TryThis_End_SetsProgressToNewReplicates`, `TypedValue_OutOfRange_IsRefusedKeepingLastValid`, `ProductLimit_TypedValueRefusedWithProductLimitMessage`, `StopAt_ObservationsAndReplicates_StopAtEffectiveMax`, `WorkWarning_AboveLevel_IsShown`, `WorkWarning_AtOrBelowLevel_IsHidden`, `CanonicalQuery_IsLabLinkFormatOfCurrentState`, `ShareUrl_IsAbsoluteHypothesisTestsLink`, `ComputationError_SetsFailedAndKeepsLastSnapshot`, `ItemsPerReplicate_IsObservationsPlusOne`, `Caps_PreviewAtLeastDefaultWork`, `Caps_HoldAtLeastPlaybackAdvanceAtDefaultObservations`. - Depends on: 3
- [x] 5. `Lab05ChartModel` (`AxesFor`, `From`, `Reusable`, `Copy`, `Update` with the held axes, bars and
  counters, curves and labels, the latest test, the power cache and markers, tiles and share bar,
  `NotComputed` with NoData, `Pack`/`Unpack` into v6 kind 5). Tests: `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, `ZAxis_FromParametersOnly`, `ZAxis_ClampsDeltaAtEight`, `XTicks_AreRoundTicksOverTheZAxis`, `Bars_AreWEdgesShiftedByDelta`, `Bars_CountsUnchangedByModelChange`, `Bars_DensityIncludesBelowAndAboveInTotal`, `Counters_CountWBelowAboveAndBinsWhollyOutsideTheAxis`, `YMax_IsHeadroomOverTallestBarOrPdfPeak`, `Bars_AtPrefixZero_AreZeroHeight`, `Pdfs_H0AtZeroTrueAtDelta`, `Curves_NullTrue_DrawsH0OnlyFlagged`, `CurveLabels_SpreadApart`, `TrueMuLabel_DeltaBeyondAxis_ClampedToNearerEdgeWithChevron`, `CriticalValues_ArePlusMinusTheoryCriticalValue`, `Latest_IsTestAtPrefixMinusOne`, `Latest_RejectedFromTestRejected`, `Latest_AtPrefixZero_IsAbsent`, `Power_IsPowerAtOverTheRange`, `PowerRange_IsMu0PlusMinusTwoSigma`, `PowerRange_IndependentOfMuNAndAlpha`, `Power_ObservationsOrAlphaChange_RecomputesTheCachedCurve`, `PowerRing_IsTheoryPower`, `EmpiricalDot_OnlyFromOneReplicate`, `PowerMarkers_MuOutsideAxis_ClampToNearerEdgeWithChevron`, `Tiles_AreLastHundredCompleteFamiliesOldestFirst`, `Tiles_FlagIsFamilyHasRejection`, `Tiles_TrailingIncompleteFamily_IsMarkedAndUnfilled`, `Tiles_NeverMoreThanHundredSlots`, `FamilyNote_AllShown_SaysKFamilies`, `FamilyNote_AboveHundred_SaysLastHundredOfK`, `FamilyNote_AboveHundredWithOneInProgress_SaysLastNinetyNineOfK`, `FamilyNote_NoneCompleteYet_NamesReplicateM`, `FamilyNote_RepsBelowFamilySize_NamesRAndM`, `FamilyNote_RepsBelowFamilySizeAtZero_NamesRAndM`, `ShareBar_FillIsSnapshotFamilyRateTicksAreExpectedFamilyRateAndP`, `ShareBar_NoCompleteFamily_HasNoFill`, `Update_WithHeldAxes_PacksThem`, `AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData`, `NotComputed_AtProgressAboveZero_HasNoLatestDotTrailingTileOrFamilyCaption`, `Update_CopiesValues_HeldViewNeverReadsTheRun`, `Pack_RoundTripsThroughLayoutV6KindTests`, `Pack_GeometryHeaderIsNineteenLong`, `Pack_FlagsCarryNullTrueLatestRejectedAndNoData`, `Compact_DrawsBarsH0RegionsAndCriticalLinesOnly`, `Pack_ReusedBuffers_AllocateNothingPerFrame`. - Depends on: 2, 3
- [x] 6. `Lab05ReadoutRoll` (readouts, label switch, p-value floor, phone strip, DEC-45 marks). Tests:
  `Readouts_RateLabelSwitchesOnIsNullTrue`, `Readouts_RejectionsFromSnapshotOnly`, `Readouts_LatestPValueSecondLineFromRejectedFlag`, `Readouts_PValueBelowFloor_IsLessThanOneEMinus99`, `Readouts_FamilyRateUndefinedBelowM`, `Readouts_AtZeroReplicates_UndefinedNeedingOne`, `Readouts_Provisional_MarksEmpiricalValuesOnly`, `Readouts_AboveLevelPrerender_DashWithReasonTheoryShown`, `PhoneStrip_IsReplicatesRateFamilies`. - Depends on: 3
- [x] 7. `Lab05StageFrame` on `LabStageFrame` (caps, n + 1 items per unit, held axes,
  `BuildHeldIfNotLive`). Tests: `Step_UsesLab05Caps`, `Step_PassesObservationsPlusOneAsItemsPerUnit`, `Step_MuDrag_BuildsWithTheHeldAxes`, `Step_ObservationsDrag_BuildsWithTheHeldAxes`, `Step_MuDragRelease_DrawsWithMorph`, `Step_AlphaDrag_DrawsEachInputWithoutTransition`, `Step_ProvisionalFrame_DrawsWithoutTransitionAndTag`, `Step_Hold_KeepsPendingTransition`, `Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph`. - Depends on: 4, 5
- [x] 8. The components (`Lab05Stage` with the canvas words, `Lab05StageLegend`, `Lab05StageSvg`,
  `Lab05Panel` with `LabWorkWarning`, `Lab05Readouts`, `Lab05TheoryBlock`, `Lab05WhatYouSee`), the island
  `Lab05Lab.razor`, the page `HypothesisTests.razor`, `Lab05Preview`, and the module's kind-5 drawing in
  `lab-stage.js` (`drawTestsFrame`: bars with the split fill, curves and clamped labels, regions,
  counters, latest triangle, the power plot with clamped markers, the tile grid, share bar and captions,
  compact). **One-way door: the public path.** Tests: `Get_HypothesisTests_RendersTitleExplanationAndFormulasOnTheServer`, `Get_HypothesisTests_PrerendersTheIslandAsWebAssemblyComponent`, `Get_HypothesisTests_PrerendersControlsDisabled`, `Get_HypothesisTests_WithQuery_PrerendersThatState`, `Get_HypothesisTests_InvalidQuery_PrerendersTheNotice`, `Get_HypothesisTests_OverTheProductLimit_PrerendersRepsNotice`, `Get_HypothesisTests_HasNoscriptNotice`, `Get_HypothesisTests_PrerendersHistogramPowerAndFamilies`, `Get_HypothesisTests_PrerendersRejectionRegionsAndCriticalLines`, `Get_HypothesisTests_PrerendersRejectedBarPartsBeyondTheCriticalValue`, `Get_HypothesisTests_PrerendersBeyondAxisCaption`, `Get_HypothesisTests_PrerendersTileGridAndShareBar`, `Get_HypothesisTests_RepsBelowFamilySize_PrerendersNoFamilyCaption`, `Get_HypothesisTests_DefaultQuery_HasNoWorkWarning`, `Get_HypothesisTests_AboveWarningLevel_PrerendersWorkWarning`, `Get_HypothesisTests_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts`, `Get_HypothesisTests_CarriesNonceNoindexAndNoSetCookie`, `Get_EveryComponentRoute_SetsOnlyAllowListedCookies`. - Depends on: 6, 7
- [x] 9. Catalogue and shell: `LabCatalogue` (LAB05 after LAB04, hero query), `LabPreview`'s case, the
  Labs menu, About (*Next* drops "Hypothesis tests"), `Methodology.razor` (the six paragraphs). Tests:
  `Built_HasLab01ToLab05InOrder`, `Lab05_HasPrerequisitesMinutesAndQuestion`, `Featured_IsStillLab01ToLab03`, `Hero_IsStillLab01`, `Get_Labs_ListsLab05CardAfterLab04WithMetaLine`, `Get_Labs_Lab05CardPreview_PrerendersCompletedTestStatisticSvg`, `Get_AnyPage_LabsMenuListsLab05`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_Home_FeaturesThreeLabsWithoutLab05AndHeroStaysLab01`, `Get_Methodology_HasLab05StreamsAndNormalCdf`. - Depends on: 8
- [x] 10. `measure.mjs`: `PAGE05`, the `l5-` gate cases, the N\* n flicks with the fallback probe, the
  memory cases with the two-step growth (the `memory` kind extended), and the README rows. No unit tests
  (manual tool). - Depends on: 8
- [x] 11. Profile and N\* (under 1 h, x6, 3 repeats, the user's short-perf rule): the caps confirmed
  (the preview estimate from hold-frame ms per item), N\* bisected by the n flick, `Lab05.WorkWarningLevel`
  set to it, the gates and memory measured (manual checks 3 and 4), results recorded. Tests:
  `Lab05_WorkWarningLevel_IsNStarValue`. - Depends on: 9, 10
- [x] 12. Manual checks 1 and 2 (browsers, determinism) recorded, and doc 04's LAB05 pointer line to
  this spec's copy. No tests (manual; documentation). - Depends on: 11

## Open questions

Answered:

1. **Page structure** - on Q-019's base (DEC-113's per-lab contract), the islands copied from LAB04
   (Q-019 DEC-111). Decided by tech-lead.
2. **Stage kind** - layout v6, `KindTests = 5`, a histogram main plot with the small pair from the
   factored `measureSmallPair`; the reconciled Int32 table and 19-long geometry header. Default proposed by
   tech-lead.
3. **Bars** - the engine's W bins moved by Delta, not re-binned (re-binning from bin counts is impossible
   and would break the invariant counts); clipped at draw; counters for bins wholly outside. Default
   proposed by tech-lead, the bin rule worded by product-owner (DEC-116).
4. **Layout, encodings, power curve, families, panel, readouts, copy, catalogue, Methodology** - DEC-115..123.
   Default proposed by product-owner.
5. **The families chart moved from a running share to a tile grid** - product-owner's final decision
   (DEC-118) replaced the running-share line and band of tech-lead's first design; tech-lead reconciled the
   technical design. The `RunningFamilyRate` accessor first added to Q-018 for that line (commit
   `ff4483f`) was replaced by `FamilyHasRejection(b)` (commit `9519e2c`), O(1) from `_familyPrefix`;
   reading `Test(r)` over up to 10 000 tests per frame was rejected (it allocates). Decided by tech-lead.
6. **The 100-slot rule** - the dashed in-progress tile takes the last slot and the grid shows 99 complete
   families at k >= 100; the caption counts the complete tiles shown. Default proposed by product-owner
   (DEC-118).
7. **Holding the Z axis during an n drag** - n is Held, so Q-019's `OnMoveStarting` never fires for it;
   Q-019 gained `OnHeldDragStarting` (commit `4c5b43e`). Decided by tech-lead.
8. **The power axis** `[mu0 − 2σ, mu0 + 2σ]` (product-owner, DEC-117; it replaced tech-lead's
   window `max(6σ/√n, 1.25|μ − μ₀|)`), its markers clamped with chevrons (tech-lead).
9. **Fill, caps, holds, before live, the level seam** - as rules 1-3. Decided by tech-lead (rules), default
   proposed by tech-lead (caps); the 64x hold above n = 124 accepted as a named residual (DEC-115).
10. **Performance and memory** - the `l5-` cases, the N\* probes with one fallback, Q-012's gates. Default
    proposed by tech-lead, under 1 h by the user's rule.
11. **No code now** - the user asked on 2026-10-19 to design this spec without code; it stops at Accepted.

12. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: kind 5's
    `sameShape` branch and `betweenTests`, else an m change cross-fades and tiles and ticks blend by raw
    index; the NoData flag (bit 2) from `NotComputed`, since an above-level link with t > 0 packs Prefix =
    progress and would draw a triangle, a dot and a dashed tile; the "true μ" label clamped with a chevron
    when Δ is beyond the axis (`TrueLabelX`, `TrueLabelBeyond`; the product half decided by product-owner,
    DEC-116); `measureSmallPair`'s `captionLine` for DEC-115's reserved small-plot caption rows; the
    preview cap checked by ms per item from hold frames; the perf edges (the fallback's failure is a
    finding, 2 000 000 never probed, every drag gate a DEC-68 residual on a miss, memory x1 one repeat,
    the two-step memory growth and its `measure.mjs` extension); bars and the latest test at Prefix 0 and
    the power-cache test; one held-axes rule for mu, mu0, sigma and n, `Reopen_ClearsHeldAxes`,
    `BuildHeldIfNotLive`; `Beyond` and `shown` against `k`; the compact contents; R < m's caption wins;
    the acceptance hygiene (renamed and existing markers, the About *Next* assertion, the new level test,
    all six Methodology paragraphs, the α helper test, the named n 200 run, rule 11 in manual check 1,
    `From`/`Reusable`/`Copy`, the card strings in `CatalogueText`). Q-018's `RunningRejectionRate` is
    kept (the optional drop is not taken). Main agent: none beyond these.

13. **Start gate (task 1), 2026-10-19, main agent.** Rebased onto `main` 17d446ee after Q-018 (PR 139) and
   Q-019 (PR 141) merged; the 07-decisions rebase conflict resolved by keeping both sides in number order
   (DEC-100..104 then DEC-115..123). Every member marked *(Q-018)* or *(Q-019)* in task 1 exists on
   `main` as named (`Lab05Run`, `Lab05Snapshot`, `Lab05Theory` members, `Lab05.Slug`, `Lab05.WorkLimit`,
   `Normal.Cdf`, the `LabSession` hooks, `LabStageFrame.BuildHeldIfNotLive`, `ILabChartModel`,
   `LabControlTable.ProductStop`, `LabText.AboveLevelCaption`/`AboveLevelReason`/`Computing`), and
   `StageLayout.Version` is still 5 with kinds 0-4, so version 6 and kind 5 stay free. No drift; no
   amendment.

14. **Plan gap found in wave 3, 2026-10-19, main agent.** Task 4's session calls `Lab05ChartModel.AxesFor`
   and types `HeldAxes` as `Lab05Axes`, both task 5's, while task 4 depended only on task 3. Run in
   parallel, task 4 compiled against a stub holding exactly those two members; integration lands task 4
   with the stub, then task 5's full `Lab05ChartModel.cs` replaces it (same signatures). No behaviour or
   test changes.

15. **Family-rate formula split, 2026-10-19 (manual check 1 finding), product-owner.** The single formula
   with "with p = α when μ = μ₀ and p = power(μ) otherwise" was 804 px wide (cut in a 634 px column at
   1280 and 343 px at 375) and reused p, which the p-value formula above it means. It becomes two block
   formulas, P(at least one of m tests rejects | H₀) = 1 − (1 − α)ᵐ and P(at least one of m tests rejects
   | μ) = 1 − (1 − power(μ))ᵐ, centred like the others; a formula still wider than its column scrolls
   inside its box from the left edge, never clipped at its start. DEC-121 gets an amendment note.

Open: none.
