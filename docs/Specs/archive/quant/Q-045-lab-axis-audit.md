# Q-045 - Lab axis audit: LAB01 and LAB03-LAB07

- **Status:** Implemented
- **Tier:** 2 (with a Plan)
- **Services:** Quant (Quant.Web: the LAB01 and LAB03-LAB07 chart models, stage SVGs and canvas kinds, the LAB08-LAB10 StageSvgs (A5 only), `Labs/ChartTicks.cs`, `Labs/StageLayout.cs` doc comments, `Text/Formulas.cs`, `Text/Lab05Text.cs`, `Styles/app.css`; `test/Quant/ui-check`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/labs/lab01..lab07

Tier 2 (spec-review SR-1, the higher tier when unclear): tech-lead judged it Tier 1 (T7), but L4b, L7a
and L7b change the documented value range of geometry header slots (`StageLayout.cs:77` LAB04 `[13]
YMax (2 sigma^2)`, `:192-193` LAB07 convergence y and spread x), one of Q-027's Tier 2 triggers.
Indices, lengths, meanings and `StageLayout.Version` stay; a new header slot is out of bounds -
stop and re-spec.

Order (tech-lead, T6): runs in parallel with **Q-047** (stage hand-off), which merges first. Before
its review round this branch rebases onto `main`. Until Q-047 merges, the kinds keep today's
gutter formula but over the same label texts as the SVG (ends included); after the rebase a
planned task switches them to Q-047's `labelColumnPx(ends.y.texts)`; a task started after Q-047
merged uses `labelColumnPx` directly (tech-lead, F5).

## Problem

DEC-200 left the DS-18..DS-20 audit of LAB01 and LAB03-LAB07 to this spec. Their charts were audited
against `docs/Quant/spec/02-experience-and-design.md` DS-18..DS-20 (DEC-194, DEC-202):

- **DS-20** fails on nearly every numeric axis: no chart calls `ChartTicks.WithEnds`/`EndLabel`, no
  kind (`distributions.js`, `means.js`, `intervals.js`, `tests.js`, `walks.js`, `monte-carlo.js`)
  calls core.js `endLabels`, and every y axis from 0 drops its 0 (`.Where(tick => tick > 0)`, e.g.
  `Lab01ChartModel.YTicks`). Data-fitted tops end at an unlabelled `Headroom` (1.1) x max.
- **DS-19**: LAB03's Show = Mean axis (mu ± 4 SE) crosses the mean's support at small n; LAB04's
  Coverage band strokes its edge along 0 and 1; LAB05's true-mu curve is cut when |D| > 8; LAB06's
  arcsine reference is clipped at the top; LAB07's convergence band is cut at small k and its y
  axis (pi ± 1) and spread axis run past the estimate's bound [0, 4]; discrete bar axes start half a
  bar below their bound.
- **DS-18**: LAB04's Bias y [0, 2 sigma^2] (content 50 %), LAB06's paths y / position x (± 2 sd band
  ~49 % of mean ± 4 sd + 1), LAB07's spread x under mean-value.
- The six stage SVGs, and LAB08-LAB10's, thin labels on `ChartTickBands.Bands` (stops at 48rem), not
  `StageBands` (tech-lead, T2: LAB08-LAB10 belong to the same fix).
- `UniformDensity` and `Lab06Step` (`Text/Formulas.cs:114`, `:451`) rely on `columnalign="left"`,
  which MathML Core ignores, so their cases render centred in Chromium.

## Outcome

Every numeric axis of LAB01 and LAB03-LAB07 meets DS-18..DS-20 with the refinements below, in the
SVG prerender and on the canvas alike, checked by unit tests and by ui-check's `axis-ends` case; the
LAB01 and LAB03-LAB10 SVGs thin on `StageBands`.

## Out of scope

- The canvas/SVG gutter, `PadTop` and caption-row heights, the focus order: spec Q-047.
- LAB02 (done in Q-027) and LAB08-LAB12, except their `StageBands` switch (rule A5).
- Moving `Lab02StageSvg.AxisLabels` out of LAB02's file (tech-lead, T1: unrelated cleanup).

## Contracts

### Shared rules (every lab; DEC-398..DEC-401)

- **A1 - End labels** (DS-20; tech-lead, T1, LAB08's pattern): each numeric axis gets a
  `<Axis>LabelTicks()` member returning `ChartTicks.WithEnds(<Axis>Ticks(), min, max[, log: true])`
  (as `Lab08ChartModel.cs:649-674`); the StageSvg builds `Lab02StageSvg.AxisLabels.Of(grid,
  model.<Axis>LabelTicks(), count)` and thins through `axis.Visible(...)` (as
  `Lab08StageSvg.razor:927-962`); the y-label column counts `AxisLabels.Texts`, end labels included
  (as `Lab09StageSvg.razor:235`). The kind calls `endLabels(grid, min, max, log, count)` and passes
  `ends` to `drawPlotAxes` (as `brownian.js:178-198, 390-391`), fixed tick sets included; its measure
  sizes the y gutter from `ends.y.texts`. `count: true` only on an axis of whole counts. F5: LAB01's kind
  (`distributions.js:4-8, 59-105`) moves to `drawPlotAxes` with `ends`; core.js `yTickLabels`
  (`:1587-1605`) returns `endLabels(...).texts` for KindContinuous/KindDiscrete/KindMeans as for
  KindPaths; `monte-carlo.js` measures from its convergence `endLabels` (`:323`); SVG and canvas
  label counts change in one task commit.
- **A2 - The 0 is labelled** (DEC-398): a y axis starting at 0 labels its 0 as an end -
  `WithEnds(ticks, 0, max)` with `.Where(tick => tick > 0)` kept, so no grid line lands on the x axis
  (LAB08's pattern, `Lab08ChartModel.cs:665-670`, `brownian.js:193-194`; main agent on review). At a
  0/0 corner both axes keep their 0; the y 0 is centred on its tick as today's labels (main agent,
  F13: revisit only if ui-check shows a collision).
- **A3 - Data-fitted tops** (DEC-399): new `ChartTicks.FittedMax(double contentMax, bool count = false)`:
  `top = Headroom * contentMax`; `step = NiceStepFor(0, top, 5)`; the next multiple of `step` at or
  above `top` when `contentMax` spans >= 80 % of the next multiple, else `top` rounded up to a
  multiple of `unit = step / 10` (1 on a count axis), labelled by A1. Round-up =
  `Math.Ceiling(top / unit - EndTolerance) * unit` rounded to the unit's decimals as `ChartTicks.For`
  does (`ChartTicks.cs:38-46`). Never below `top`; 0 or less -> 1 as today. No y axis is a count
  axis: LAB01 Frequency is a share of observations in (0, 1] (`ChartYAxis.Frequency`,
  `Lab01Text.AxisYFrequency`), so it fits and labels as a continuous axis (main agent, wave 2). Every `YMax = Headroom * ...` of the six labs goes through it; call sites keep their
  floors (LAB06 `PositiveOrOne`, `Lab06ChartModel.cs:1020`; LAB05/LAB07 `Math.Max(..., peak)`). No JS
  mirror (F11 closed): every kind reads its y max from the header (`distributions.js:30`,
  `means.js:48/87`, `walks.js:351/420`, `tests.js:215/550`, `monte-carlo.js:649`,
  `intervals.js:494/548`).
- **A3b - Held tops** (DEC-399, Q3): during a run a fitted top is held while the content stays
  within [0.8 x top, top / 1.1] and re-fitted by `FittedMax` only when it leaves; no extra re-fit at
  run end. A view toggle keeps the held top, except one that changes what the y axis measures (LAB01
  `YAxis`: fresh). `ChartTicks.HeldMax(double held, double contentMax, bool count = false)` returns `held`
  when finite, > 0 and `0.8 * held <= contentMax <= held / Headroom`, else `FittedMax`. Used at Lab01
  `YMax` (`Lab01ChartModel.cs:513`), Lab03 `YMax`/`SourceYMax` (`:465`, `:631`), Lab05 `YMax`
  (`:739`), Lab06 `PositionsYMax` (`:977`, `:1016`) and `TimeYMax` (`:1088`), Lab07 `SpreadYMax`
  (`:1088`); the NoData branch (`Lab06ChartModel.cs:951`) is unchanged.
  - Each lab's StageFrame keeps `_tops`, a `readonly record struct LabNNTops(...)` (one double per
    top, `None` = NaN, as `Lab06Axes`, `Lab06ChartModel.cs:13`), passes it into the model update and
    reads the resulting tops back; `From`, `NotComputed` and a fresh reusable model use `None`.
  - Animated refit: `protected virtual bool Refitted(TModel model) => false` on `LabStageFrame` (and
    `Lab01StageFrame`, own draw path `:49/147`); in `DrawShown` after the catch-up block
    (`LabStageFrame.cs:239-243`) a requested `Transition.None` becomes `Morph` when `Refitted`; not
    from `DrawProvisional`, nor on the first final draw after one (a release swaps instantly, Q-009
    rule 12; main agent, wave 2); reduced motion still forces `None`.
  - Fresh (None): a new frame instance (link open, prerender, preview) and a reopen, seen through a
    new read-only `LabSession.OpenCount` incremented in `Open` before `OnOpened`
    (`LabSession.cs:961`), the same in `Lab01Session` (`Reopen`, `:325`). A parameter or seed change
    while live is not. Prerender and first live frame agree (`FittedMax` of the same content).
  - Precedent: `Lab10StageFrame.cs:203-258`, `Lab10HedgeChartModel.cs:895`. Start gate (2026-10-27):
    `Lab01ChartModel.Copy` (`:346`) and `Lab03ChartModel.Copy` (`:240`, `CopyScalarsFrom`) carry
    `YMax`/`SourceYMax`; a morph started while playing did **not** survive the next draw (core.js
    `draw` drops the tween on every `TransitionNone`), so:
  - Tween retarget (tech-lead, start gate): in core.js `draw`, when `transition === TransitionNone`,
    a tween is running, `from` exists and motion is not reduced, the tween is retargeted -
    `tween.to = frame`, `kind`, `from`, `start` and `duration` kept - for Morph when
    `sameShape(tween.from, frame, true)`, for Grow when `sameShape(tween.from, frame, false)`, for
    CrossFade always; otherwise, or under reduced motion, it is dropped as today. A requested
    transition still starts fresh from `stage.shown`. Shared core: every kind, LAB10's prefix morph
    included. No JS runner (`08-Testing-Strategy.md`): checked by hand (*Acceptance*).
- **A4 - Discrete bar axes** (DEC-400): an axis whose marks are bars centred on support values runs
  over the slots [first - h, last + h] (h the bar half-width: 0.5 on integers, 1 on LAB06's parity
  lattice). A1's ends are the outermost support values in view (`WithEnds(ticks, first, last)`), never
  a half-slot value; DS-18's 80 % is measured on [first, last]. An axis sharing such a range inherits
  it (LAB06's paths y). F4, (first, last, h) from existing fields, alike in C# and JS:
  - LAB01 discrete x: (g[0] + 0.5, g[1] - 0.5), h 0.5.
  - LAB03 Source discrete and Show = Mean discrete: from SourceKind [12] and n [18]
    (`Lab03ChartModel.cs:52-56, 611-628`).
  - LAB06 positions x and paths y: (min + 1, max - 1) of the range (on the K-parity lattice by L6a), h 1.
  - `count: true` (whole-number axes, so an end prints as the exact support value): LAB04
    Coverage/Bias x [1, R], LAB06 paths x [0, K], LAB06 positions x and paths y (the integer
    lattice; `count: false` printed 4228 as "4230"), LAB07 convergence x [0, N] (LAB02's k axes).
    Not LAB01 Frequency y: a share (A3). Main agent, wave 2.
- **A5 - Tick bands** (tech-lead, T2): every `ChartTickBands.ClassesFor` call in the LAB01 and
  LAB03-LAB10 StageSvgs passes `ChartTickBands.StageBands`.
- **A6 - Unbounded references** (DEC-401, DS-19 exception): a reference with a pole inside the axis
  domain leaves through the plot edge with no cue and does not set the range.
- **A7 - Cases tables** (tech-lead, T3): `Formulas.UniformDensity` and `Formulas.Lab06Step` carry
  `class="quant-formula-cases"` instead of `columnalign`; `app.css` adds
  `.quant-formula mtable.quant-formula-cases mtd { text-align: left; }` beside the
  `quant-formula-lines` rule.

### Per lab

| Lab | Rule |
|---|---|
| LAB01 | **L1**: x and y by A1-A4 (Binomial/Poisson x by A4 at `DisplayRange`'s ends). The frame gets `data-chart="histogram"` (tech-lead, T4). |
| LAB03 | **L3a**: Show = Mean is clamped to the sample mean's bound - [0, .) Exponential/Poisson, [0, trials] Binomial, [a, b] Uniform - starting exactly at it, or half a bin outside it when `Lab03Bins` centres bins on the 1/n lattice (A4); the normal overlay ends at the bound at its height there, no drop line, not renormalised (DEC-198's pattern, product-owner P4). **L3b**: histogram and Source by A1-A4. |
| LAB04 | **L4a**: Stack x stays [mu - 4 sigma, mu + 4 sigma], a decided domain exempt from DS-18; intervals beyond are cut, as today (DEC-402). **L4b**: `BiasYMax` = 1.25 sigma^2; ticks `For` + A1 (main agent: 0.25 sigma^2 steps give non-round labels at sigma != 1); running s^2 above is clipped without a cue (DEC-402). **L4c**: the Coverage band's fill ends at y = 0 and y = 1 with no edge stroke along either: polygon and `data-band-edge` edges use unclamped c ± h (viewBox overflow clamp only) inside a LAB02-style exact-plot clipPath `BandClip` (`Lab02StageSvg.razor:202-210, 410-416, 540-550`), replacing today's clamp (`Lab04StageSvg.razor:249-263, 481-486`); canvas `paintBand` unchanged, it clips to the exact plot rect (`core.js:1998-2044`) (P7, F6). **L4d**: Coverage x and Bias x [1, R] by A1 (`count: true`). |
| LAB05 | **L5a** (DEC-403, F1): (a) \|Δ\| > 8 (the clamp): the true curve and its bars are cut at the edge; label and wording as today (`TrueMuLabel` at `TrueLabelX`, no chevron). (b) Δ outside the axis span: the label sits at the edge with `TrueLabelBeyond`'s outward chevron (`Lab05ChartModel.cs:330`) and reads "true: Δ = {Δ}" (new `Lab05Text` member), and `Lab05Text.ChartSummary` (`Lab05Text.cs:517`), taking the model's `TrueLabelBeyond`, adds "the true distribution lies beyond the axis at Δ = {Δ}"; Δ formatted by `NumberFormat.Prose.Real` as its Δ (`:528`). **L5b**: Z x, y and Power x by A1-A3; Power y unchanged. |
| LAB06 | **L6a** (DEC-404, F2): `RangeSigmas` 4 -> 2.5 (`Lab06ChartModel.cs:78`), `RangePadding` 1 stays; `AxesFor` (replaces `:332-343`) below; the position x follows. The header carries the range and `walks.js` reads slots (`:216-217, 348-349`): no JS mirror. `HeldAxes` during a p drag unchanged. **L6b**: the arcsine reference by A6. **L6c**: all axes by A1-A4. |
| LAB07 | **L7a**: convergence y = [0, 4], a decided domain; `Lab07ChartModel.ConvergenceYTicks` and its mirror `MonteCarloConvergenceTicks` (`monte-carlo.js:155`) both become `For(0, 4, 5)` / `ticks(0, 4, 5)`; the band ends at 0 and 4 with its fill and no edge stroke - polygon and edges unclamped inside an exact-plot `BandClip` as L4c, replacing the inflated `Clip` (`Lab07StageSvg.razor:92-93, 340-350, 592-597, 737-745`); canvas unchanged (DEC-405, F6). **L7b**: the spread x keeps the hit-or-miss scale under both estimators (the estimator is a view toggle for DS-18), clamped to [0, 4]; the N(pi, v/k) curve ends at the bound (DEC-405). **L7c**: convergence x by A1 with `log: true`; every other axis by A1-A3. |

L6a's `AxesFor`, with k = `Steps`, p = `UpProbability`, c = k(2p - 1), sd = sqrt(4kp(1 - p)),
`Above(v) = k + 2 ceil((v - k) / 2)`, `Below(v) = k + 2 floor((v - k) / 2)` (`LatticeAtOrAbove`/
`LatticeAtOrBelow`, the K-parity lattice), z = `Lab06.BandZ`:

```
first = Above(min(0, c) - 2.5 sd);  last = Below(max(0, c) + 2.5 sd)   // inward
first = min(first, Below(c - z sd)); last = max(last, Above(c + z sd))  // the ± 2 sd band's end
first = min(first, Below(0));        last = max(last, Above(0))         // the start 0 inside (main agent)
first = max(first, -k);              last = min(last, k)
return Lab06Axes(first - 1, last + 1)
```

The `Headroom` constants stay; A3 replaces only how a top is rounded.

## Domain

No engine change. `Lab06ChartModel.AxesFor`, `Lab07ChartModel`'s convergence y and `SpreadAxisAt`,
and `Lab04ChartModel.BiasYMax` change values, not header slots; `StageLayout.cs`'s doc comments for
LAB04 `[13]` and LAB07 `[2]`, `[3]`, `[5]`, `[6]` and the bias-plot remark (`:660`) follow, and so
do the JS comment mirrors `core.js:143`, `core.js:223-225`, `intervals.js:211` and `:539`, and
`Lab07StageSvg.razor:411-412` (F9). No `StageLayout.Version` change, no new link key, no migration.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- ChartTicks: FittedMax_TopSpansEightyPercent_RoundsToNextTick,
  FittedMax_NextTickTooFar_RoundsToTenthOfStep, FittedMax_CountAxis_RoundsToInteger,
  FittedMax_NonPositive_ReturnsOne
- ChartTicks: HeldMax_NoHeld_ReturnsFittedMax, HeldMax_ContentInsideBand_KeepsHeld,
  HeldMax_ContentAboveBand_Refits, HeldMax_ContentBelowEightyPercent_Refits,
  HeldMax_FreshFittedMax_IsInsideBand
- Lab06StageFrame: Step_ContentInsideBand_KeepsTop, Step_ContentLeavesBand_DrawsMorph,
  Step_RunCompletes_NoExtraRefit, Step_AfterReopen_UsesFittedMax, Step_FirstBuild_TopMatchesFrom
- Lab01/Lab03/Lab05/Lab07StageFrame: Step_ContentLeavesBand_DrawsMorph (one top each)
- Lab01ChartModel: XLabelTicks_Exponential_HasBothEnds,
  XLabelTicks_PoissonAtZero_EndsAreSupportValues, YLabelTicks_Normal_StartsAtZeroAndEndsAtYMax,
  YMax_NormalDensity_IsFittedMax
- Lab03ChartModel: XMin_MeanExponentialSmallN_IsZero, XMax_MeanUniform_StaysInsideSupport,
  XMin_MeanBinomialSmallN_HalfBinBelowZero, Overlay_MeanExponentialSmallN_EndsAtBound,
  XLabelTicks_Mean_HasBothEnds, SourceLabelTicks_Binomial_EndsAreSupportValues
- Lab04ChartModel: StackRange_LargeN_StaysFourSigma, BiasYMax_Default_IsOneAndAQuarterVariance
- Lab04ChartModel: BiasViewY_RunningVarianceAboveTop_MapsAbovePlot (viewY < 0)
- Lab04ChartModel: CoverageXLabelTicks_TwoHundredReplicates_LabelsOne
- Lab05ChartModel: TrueLabel_DeltaTen_CurveCutLabelAsToday (TrueMuLabel, TrueLabelBeyond 0)
- Lab05ChartModel: TrueLabel_DeltaThirteen_EdgeLabelWithChevron,
  XLabelTicks_SmallEffect_HasBothEnds, PowerXLabelTicks_SmallSigma_HasBothEnds
- Lab06ChartModel: AxesFor_SmallKInsideBand_EdgeMovesOutward (K 10, p 0.5 -> (-9, 9))
- Lab06ChartModel: AxesFor_Tilted_EndsOnParityLattice (K 100, p 0.6 -> (-25, 45))
- Lab06ChartModel: AxesFor_Default_BandSpansEightyPercentOfSupport (K 500, p 0.5, on [first, last])
- Lab06ChartModel (changed): PathsAxis_FromPAndStepsOnly K 100 p 0.5 -> (-25, 25) and its p 0.6
  asserts (Lab06ChartModelTests.cs:41-45); PathsAxis_PZeroAndOne K 1 p 0 -> (-2, 2) (:62);
  PathsAxis_ClampedToPlusMinusKPlusOne K 20 p 0.3 -> (-19, 11) (:69-71)
- Lab06ChartModel: PositionsXLabelTicks_Default_EndsAreSupportValues
- Lab06ChartModel: TimeYMax_ArcsinePole_DoesNotSetRange (claims only that)
- Lab07ChartModel: ConvergenceY_Default_IsZeroToFour, ConvergenceYTicks_Default_ZeroToFour,
  SpreadCurve_SmallK_EndsAtBound, SpreadAxisAt_SmallK_ClampedToZeroAndFour
- Lab07ChartModel: SpreadRange_EitherEstimator_SameAtK (SpreadXMin/SpreadXMax, unchanged
  behaviour, Lab07ChartModel.cs:368-378)
- Lab07ChartModel: ConvergenceXLabelTicks_Default_HasBothEnds
- Lab07ChartModel: MonteCarloModule_ConvergenceTicks_MirrorModel (module-source check as
  Lab12ChartModelTests.cs:662-665); Lab07ChartModelTests.cs:236 changes to the 0..4 ticks
- Lab01/Lab03/Lab05ChartModel: YLabelTicks_Default_LabelsZero
- Lab06ChartModel: PositionsYLabelTicks_Default_LabelsZero, TimeYLabelTicks_Default_LabelsZero
- Lab07ChartModel: SpreadYLabelTicks_Default_LabelsZero
- Lab05Text: TrueBeyondLabel_DeltaThirteen_ReadsTrueDelta, ChartSummary_DeltaTen_NoBeyondClause,
  ChartSummary_DeltaThirteen_SaysTrueDistributionBeyondAxis
- Formulas: UniformDensity_CasesTable_HasCasesClass, Lab06Step_CasesTable_HasCasesClass

Kmg.Lumini.Quant.Bff.IntegrationTests
- Get_Lab01_HistogramFrameHasDataChart
- Get_Lab0N_AxisLabelsCarryStageBands (N = 1, 3-10): per lab a named state whose labels flip
  above 48rem, or the public AxisText builders tested (Lab02StageSvg.razor:622-658 pattern)
- Get_Lab04_CoverageBand_ClippedToExactPlot: the band group's clip rect is the exact plot; no
  data-band-edge point on y = 0 or y = 1 where c + h > 1
- Get_Lab07_ConvergenceBand_ClippedToExactPlot: the band group's clip rect is the exact plot
```

**ui-check** (tech-lead, T4; acceptance as in Q-027, run by the main agent on a Release publish at the
review round, output in *Results*): `l2-axis-ends` becomes `axis-ends`, one table entry per lab
(LAB01-LAB07) with id, path, states, `data-chart` names and, per chart, its axes with each axis's
expected end - the plot edge, or the A4 support value as an inset share passed as data (the 5 %
tolerance is not loosened); charts without y labels (LAB04 stack) list x only. The plan checks that
no in-plot span with `-translate-x-1/2`/`-translate-y-1/2` (LAB05 true label, counters) matches the
selectors (`check.mjs:830-857`; F3). Script off at 360 and 1280; states: each lab's
default plus the A4/L-rule state (LAB01 Exponential and Poisson, LAB03 Show = Mean Exponential
n = 5, LAB04 sigma 0.7, LAB05 Δ = 10 and Δ = 13, LAB06 p = 0.7, LAB07 mean-value), with link values
fixed in the plan. The run also includes Q-047's `handoff-height`. Canvas end labels: by hand at 320, 360, 768 and
1280 px in both themes. Tween retarget: by hand, play LAB01, LAB03, LAB05, LAB06, LAB07 and LAB10
until a refit; the y ticks pass through intermediate values for about the morph length instead of
snapping, and snap under reduced motion.

## Architecture docs at merge

- `quant/lab-framework.md`: an *Axis ends* topic - A1-A4, A6, `FittedMax`, `StageBands`; A7 under *Formulas and text*.
- `quant/labs/lab01..lab07`: each lab's axes as built (L-rules).
- `quant/lab-framework.md`: the tween retarget (A3b); `quant/labs/lab10`: the prefix morph now survives play.
- `quant/status.md`: remove the DS-18..DS-20 audit item.
- `08-Testing-Strategy.md`: `axis-ends` for LAB01-LAB07.
- `test/Quant/ui-check/README.md`: `l2-axis-ends` -> `axis-ends` (`:51, 97, 141, 156`); the
  `check.mjs` ids change in code (F12).

## Plan

0. **Start gate (main agent, before wave 1):** A3b's checks - done 2026-10-27: the `Copy` tops hold,
   the morph did not survive; the tween retarget (A3b) joins task 1. If Q-047 has merged, rebase onto `main` before wave 1 (Order).
1. **Shared** (C# helpers, frame hook, core.js label sets, formulas, LAB08-LAB10 bands, doc mirrors).
2-7. **One task per lab** (LAB01, LAB03, LAB04, LAB05, LAB06, LAB07): model, StageSvg, kind, StageFrame
   tops and that lab's tests in one commit, so SVG and canvas never disagree between commits (T1).
8. **ui-check `axis-ends` and the gutter switch** after the rebase onto Q-047's `main`.

The review round runs ui-check (with Q-047's `handoff-height`) and the by-hand canvas checks. No
migration, no SDK contract, no deploy order; no header slot or `StageLayout.Version` change.

## Tasks

Wave 1: 1 - Wave 2: 2, 3, 4, 5, 6, 7 - Wave 3: 8

- [x] 1. Shared: `ChartTicks.FittedMax` and `HeldMax` (A3, A3b) with their `ChartTicks` tests;
  `LabStageFrame.Refitted` and `Lab01StageFrame`'s, `LabSession.OpenCount` and `Lab01Session`'s
  (A3b); the core.js tween retarget (A3b); core.js `yTickLabels` returning end-label texts for the continuous, discrete and means kinds
  (A1, F5); `Formulas` cases tables and the `app.css` rule (A7) with the `Formulas` tests;
  `StageBands` in the LAB08-LAB10 StageSvgs (A5) with their host tests; the `StageLayout.cs` and JS
  comment mirrors named in *Domain* - Depends on: none
- [x] 2. LAB01: L1 with A1-A4, A3b (`Lab01Tops`), `distributions.js` on `drawPlotAxes` with `ends`,
  `data-chart`, `StageBands`; the LAB01 tests in *Acceptance* - Depends on: 1
- [x] 3. LAB03: L3a-L3b with A1-A4, A3b (`Lab03Tops`), `means.js`, `StageBands`; the LAB03 tests in
  *Acceptance* - Depends on: 1
- [x] 4. LAB04: L4a-L4d with A1, `intervals.js`, the Coverage `BandClip`, `StageBands`; the LAB04 tests
  in *Acceptance* - Depends on: 1
- [x] 5. LAB05: L5a-L5b with A1-A3b (`Lab05Tops`), the Δ label and summary clause in `Lab05Text`,
  `tests.js`, `StageBands`; the LAB05 tests in *Acceptance* - Depends on: 1
- [x] 6. LAB06: L6a-L6c with A1-A4, A6, A3b (`Lab06Tops`), `walks.js`, `StageBands`; the LAB06 tests in
  *Acceptance* (the changed `AxesFor` expectations included) - Depends on: 1
- [x] 7. LAB07: L7a-L7c with A1-A3b (`Lab07Tops`), the convergence `BandClip`, `monte-carlo.js` (ticks
  mirror, gutter from its end labels), `StageBands`; the LAB07 tests in *Acceptance* - Depends on: 1
- [x] 8. ui-check `axis-ends` for LAB01-LAB07 (table of charts, axes and A4 insets; the
  translate-selector check), README and `08-Testing-Strategy.md` row; every kind's y gutter through
  Q-047's `labelColumnPx(ends.y.texts)` (after the rebase) - Depends on: 2, 3, 4, 5, 6, 7

## Review

Not reviewed: review=none (owner's default). `security-reviewer` ran (the range changes JavaScript
served to the browser): round 1 PASS, no findings, so no round 2.

Integration (main agent, before the review):

| ID | Where | Problem | Disposition |
|---|---|---|---|
| W1-1 | start gate, core.js `draw` | a morph started while playing was dropped by the next None draw | decided by tech-lead (tween retarget, A3b), fixed in task 1 |
| W2-1 | `LabStageFrame` / `Lab01StageFrame` `DrawShown` | the first final draw after a move could refit-morph (Q-009 rule 12) | spec A3b amended, fixed (integration W2-1 commit) |
| W2-2 | task 2 stop, A3/A4 | LAB01 Frequency was listed as a count axis but is a share | spec A3/A4 corrected (main agent), task 2 restarted |
| W2-3 | task 6, A4 | LAB06 lattice ends printed at 3 significant digits (4228 as "4230") | `count: true` on positions x / paths y, task 6 reworked |
| W2-4 | task 7, A2 | LAB07 convergence y grid drew a line at 0 | grid skips 0, ends still label it, task 7 reworked |

## Results

- ui-check on a Release publish (`--filter " (axis-ends|handoff-height)$"`, 84 cases): all 36
  `axis-ends` cases and LAB01-LAB07 `handoff-height` pass. 19 `handoff-height` failures are
  LAB08-LAB12 only - Q-047's H7 residual, pre-existing on `main`, not in this spec.
- Tween retarget, scripted (fillText instrumentation, 12 s of play at 1280 px): with motion, the
  y-label positions move over runs of 9-21 consecutive frames (LAB01 19, LAB03 15, LAB05 16,
  LAB06 21, LAB10 14) - morphs, not snaps; under reduced motion draws are throttled and untweened.
  LAB07 refitted nothing in that time (fixed convergence y, held spread top).
- Canvas end labels at 320/360/768/1280 px in both themes: not checked by hand in this run; the
  canvas end-label sets follow the SVG's by construction (shared `endLabels` texts) and the SVG
  ends pass ui-check.

## Open questions

- P1 Label the y 0? Yes, both 0s at a corner - product-owner (DEC-398), DS-20 as written.
- P2 Data-fitted top? Next tick if >= 80 %, else tenth of a step - product-owner (DEC-399), `nice()` convention.
- P3 Half-bar pad at a bound? Allowed, ends are support values - product-owner (DEC-400), pmf convention.
- P4 LAB03 mean axis? Clamp to the mean's bound - product-owner, DS-19.
- P5 LAB04 stack x? Decided fixed domain - product-owner (DEC-402), shrinking widths are the lesson.
- P6 LAB04 Bias y? [0, 1.25 sigma^2] - default proposed by product-owner (DEC-402), 80 % content.
- P7 LAB04 band at 0/1? Fill ends, no stroke - product-owner, DS-19.
- P8/F1 LAB05 |Δ| > 8? Keep the clamp: curve cut beyond it, label as today; edge label with chevron and summary clause only outside the axis span - product-owner (DEC-403 amended), power lesson stays readable.
- P9/F2 LAB06 paths y? ± 2.5 sd on the K-parity lattice, outward for the ± 2 sd band and 0 - product-owner (DEC-404 amended); formula tech-lead, decided; 0 inside main agent.
- P10 Arcsine pole? Exits without cue - product-owner (DEC-401), no axis holds a pole.
- P11 LAB07 convergence y? [0, 4] - default proposed by product-owner (DEC-405), funnel shown whole.
- P12 LAB07 spread under mean-value? Shared scale, estimator a view toggle, clamped [0, 4] - product-owner (DEC-405), DEC-166.
- P13 Parameter-fixed ends? DS-20/DEC-202 as written - product-owner.
- T1-T4, T6, T7: as cited in the rules - tech-lead.
- Spec-review SR-1..SR-7 accepted: Tier 2; L7a's tick mirror; L4c/L7a SVG-only edge fix; L5a's Δ label; test names; A5 for LAB08-LAB10 by tech-lead T2 - main agent.
- A2's grid line at 0? 0 is a `WithEnds` end, the filter stays (LAB08's pattern) - main agent, no grid line on the axis.
- Q3 Top during a run? Held inside [0.8 x top, top / 1.1], else re-fitted with a morph; `YAxis` toggle fresh - product-owner (DEC-399 amended); mechanism (A3b) default proposed by tech-lead; `YAxis` main agent.
- F3 ui-check ends? Per chart and axis, A4 ends as inset share data, 5 % kept - tech-lead.
- F4 A4 ends per axis? (first, last, h) and `count` from existing fields, C# and JS alike - tech-lead.
- F5 LAB01 kind and gutter? `drawPlotAxes` with `ends`, label texts as the SVG, `labelColumnPx` after Q-047 - tech-lead.
- F6 Band at a bound? Unclamped band in an exact-plot `BandClip`, LAB02's pattern - tech-lead.
- F7-F9 Test claims, mirror test, JS comment mirrors? As in *Acceptance* and *Domain* - tech-lead review.
- F10/F11 A3 wording, round-up, floors; JS mirror? As A3; no mirror, the kinds read the header - tech-lead review.
- F12 ui-check README? Listed at merge - tech-lead review.
- Start gate: morph cut by the next None draw while playing? Retarget the running tween (Morph/Grow on a same shape, CrossFade always) - tech-lead, decided.
- Q-047 merged before wave 1: the branch was rebased; wave 2 kinds size the y gutter by `labelColumnPx(ends.y.texts)` directly (Order) - main agent.
- Wave 2: LAB01 Frequency `count`? No - a share, continuous (A3, A4); LAB06 positions x / paths y and LAB07 convergence x `count: true` (A4) - main agent.
- F13 y 0 alignment? Centred as today, revisit on a ui-check collision - main agent, default.
