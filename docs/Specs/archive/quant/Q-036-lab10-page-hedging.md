# Q-036 - The LAB10 page: delta hedging

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab10.HedgeWorkWarningLevel`'s value, and the default M only if DEC-56 lowers it), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/frontend.md
- **Copy:** [Q-036-lab10-page-hedging.copy.md](Q-036-lab10-page-hedging.copy.md) - the Hedging tab's text, captions, work warning, card and About lines

Tier 2: it adds a chart kind to the stage module's layout table (version 12), completes the public
LAB10 page with its third tab, lists LAB10 in the catalogue, the Labs menu and About (DEC-33, DEC-239
*(Q-030)*), and sets tab C's performance and memory acceptance with its N\* (Q-034 R1).

The last of four LAB10 specs (DEC-236 *(Q-030)*): Q-033, Q-034 (models), Q-035 (page, tabs Price and
Monte Carlo), **Q-036** (this spec). Q-034 merges only after this spec has passed `/spec-review`.
This spec's code starts after **Q-034 and Q-035 have merged**, behind a **start gate** that re-checks
every member marked *(Q-034)* or *(Q-035)* - among them Q-034's public `Lab10Run.HedgeRun`
(`Lab10HedgeRun?`, null until tab C is active) - and that layout version 12, kind 12 and header slot
[22] are free (renumbering clause as Q-022's). Decisions DEC-316..330.

## Problem

Q-034 specifies `Lab10HedgeRun`, `Lab10HedgeSnapshot` and `Lab10HedgeTheory` and leaves R1-R4 on
the page (its *Requirements on Q-036*: N\*, fill plan, T as Structure, path 1 only). Q-035's page
shows Price and Monte Carlo only, opens a `tab=hedging` link on Price (its DEC-299 *(Q-035)*), and
LAB10 is not listed.

## Outcome

- The tab strip gains "Hedging" (DEC-271 *(Q-033)*); a `tab=hedging` link opens it; Q-035's DEC-299
  rule is removed, and the four Hedging Try this items are offered on the Hedging tab (DEC-274
  *(Q-033)*).
- **Hedging** plays M paths under P at 12 steps/s (1x) in the views of *The Hedging charts*: path
  1's rows grow to the right in time, the hedge-error histogram over all M paths fills and, at the
  end, is doc 05's `e = V_T − payoff`.
- Switching the rebalancing frequency computes nothing: path 1's hedge, the histogram and the
  highlighted point morph (doc 05).
- At T = 0 or σ = 0 the tab has no playback and says why (doc 05's "disabled with a reason").
- Badges: P on the paths, the portfolio and the hedge error; Q on the model value (DEC-296
  *(Q-042)*).
- LAB10 is listed after LAB09 in the "Quantitative Finance" group of the catalogue and the Labs menu
  and in About's *Available now*; *Next* drops Black–Scholes.
- Measured at x6, tab C meets the gates in *Acceptance*; N\* recorded; memory under 256 MB.

## Out of scope

- **The engine** (Q-034) and the Price and Monte Carlo tabs (Q-035).
- **A choice of highlighted path, per-path tooltips, a P&L attribution chart**: none (DEC-86).
- **Hedging other than delta** (gamma, vega hedges): none.

## Contracts

No `*.Sdk`, no endpoint. The contract is the tab, the stage module's layout version 12, the
catalogue entry and the plain C# types below.

### The per-lab contract, extended

- `ILab10Computation` gains `double Price(int step)`, `double ModelValue(int step)`,
  `double Delta(Lab10Rebalancing f, int step)`, `double Portfolio(Lab10Rebalancing f, int step)`
  (path 1, through `Lab10Run.HedgeRun` *(Q-034)*) and nothing else; everything else from the
  snapshot (R4). No accessor is read above `Ready`.
- `Lab10Session` hooks on tab C:

  | Hook | LAB10 Hedging |
  |---|---|
  | `SizeOf` | `ProgressMaxOf(values)` where it is not null, `HedgeSteps(T)` *(Q-033)*; else the run's `Max`, 0 when T = 0 or σ = 0 (Q-032 C1, Q-033 R5; tech-lead) |
  | `UnitsPerSecond` | 12 (doc 05's "≈ 12 steps/s") |
  | `ItemsPerUnit` | `M x HedgeItemWeight` (R2), a `Lab10Session` const, initially 1; `Lab10RunComputation` divides `maxItems` by it |
  | `WorkTotal` | in Monte Carlo-level units on tab C (DEC-316, tech-lead): `ceil(M x steps x L / H)` in `long`, `L` the session's injected `WorkWarningLevel`, `H` its `HedgeWorkWarningLevel`, a seam this spec adds (an optional `hedgeWorkWarningLevel`, default `Lab10.HedgeWorkWarningLevel`, after `workWarningLevel` on `Open`/`FromLink`, stored before the first fill and kept by `Reopen`; tech-lead, start gate), so `ShowsWorkWarning` is exactly `M x steps > H`; 1 on Price, 0 on a disabled tab C; `Open`/`FromLink` reject `H <= 0` and `L <= 0`; the warning line is the copy file's |
  | `ProgressAfterChange` *(Q-032)* | Q-035's per-tab memory; on tab C, `progress` not null and `to` without progress (σ or T reaching 0) saves `Playback.Progress` into Q-035's tab C slot, never overwritten while without progress; `progress` null and `to` with progress (σ or T leaving 0) restores it, the base clamping to the new step count and seeking; 0 on a first entry (DEC-266); the release refold keeps the step |
  | `TransitionBetween` | `rebal` morphs (nothing computed); `maturity` cross-fades and clamps (R3); `hpaths` grows; any other model id on tab C morphs from the refolded prefix, `sigmah` under `hvol=same` computes nothing; a drag asks for none |
  | `IsContinuous` | on tab C (DEC-317): true for `s0`, `strike`, `rate`, `sigma`, `mu`, `sigmah`, `cost` (DEC-44); false for `maturity` (R3), `hpaths` (DEC-46); `rebal`, `type`, `hvol` are discrete |
  | `OnMoveStarting(id)` | a model id: held axes as Q-035's, with `Lab10Axes`' C group; not used for the remembered step |
  | `ReleasesIntoAfterMove()` | true (a model move refolds the stored normals and never refills, `Lab08Session.cs:142`) |

- `Lab10Axes` gains a C group: `PriceYMin`, `PriceYMax`, `ValueYMin`, `ValueYMax`, `ErrorXMin`,
  `ErrorXMax`, `ErrorYMax`, `SpreadYMin`, `SpreadYMax`.
- `Lab10Session` gains a public `RequestPrefixMorph()` wrapping the protected
  `RequestTransition(Transition.Morph)` (behaviour rule 6).
- The shared section's sliders follow the tab C rule while Hedging is active: they preview, except
  `maturity`, which holds.
- **Preview during a drag** (DEC-317): as LAB06's and LAB08's step-prefix preview (DEC-44,
  DEC-45), except: the prefix the preview cap allows (`20 000 / (M x HedgeItemWeight)` steps) draws
  path 1, the value and delta rows and the hedge-error histogram at that step; the tag is LAB06's,
  "Preview: first {N} of {k} steps" ("Preview: {N} of {k}" below 768 px); the spread chart shows
  what it would at that progress and invents nothing for steps not computed; release refolds to the
  full result as an instant swap.
- `Lab10HedgeChartModel` joins `Lab10ChartModel`'s dispatch (kind 12).

### Stage module: layout v12 and the hedge kind

- `StageLayout.Version` = 12 and `KindHedge = 12` in C#, and `Layout.Version` 12 and `KindHedge` in
  `lab-stage/core.js`, in one commit; kinds 0-11 unchanged; version literals in the LAB01-LAB10
  chart-model tests move to 12.
- A new module `lab-stage/kinds/hedge.js` (Q-041's module graph, lab-framework.md), imported and
  registered in `lab-stage.js`: `kinds: [KindHedge]`; `sameShape` = the same n and grid (P may
  differ); `between` = `betweenHedge`, lerping the header, the points both frames hold (the smaller
  P, as `betweenBrownian`), the bars and the spread points, dates and flags the target's; `measure` =
  three aligned rows sharing the time axis (price, value, delta; heights 3:3:2), then
  `measureSmallPair` *(Q-020)*: error histogram left, spread chart right, side by side from 768 px,
  compact mode the price and value rows only; `draw`. Its `HedgeLayout` and flag constants live in
  that file.
- Kind 12 Int32 entries ([6], [10], [11] are the shared header's): [2] Steps n, [3] PointsPerSeries
  P (path 1's grid points up to the prefix), [4] Rebalancing (0..3), [5] M, [7] GridOffset (LAB06's
  `GridFor(n)`, `GridMaxPoints = 800`), [8] PriceOffset (P), [9] ModelValueOffset (P), [12]
  PortfolioOffset (P), [13] DeltaOffset (P, a step line), [14] DatesOffset (rebalancing dates up to
  the prefix, as step indexes) and [15] DateCount, [16] ErrorBarsOffset (40 x 3: x0, x1, density),
  [17] SpreadOffset (4 x 2: rebalances, sd; NaN = not drawn), [18] SmallPlotHeight, [19] ErrorBelow,
  [20] ErrorAbove, [21] Type, [23] Flags: bit 0 NoData, bit 1 StepZero, bit 2 Disabled, bit 3
  HasCaption, bit 4 Costs (κ > 0), bit 5 OwnVolatility (σ_h ≠ σ).
- Geometry header (Float64, `HedgeGeometryHeaderLength = 14`): [0] T, [1] PriceYMin, [2] PriceYMax,
  [3] ValueYMin, [4] ValueYMax, [5] DeltaYMin (0 call, −1 put), [6] DeltaYMax (1 call, 0 put), [7] K,
  [8] ErrorXMin, [9] ErrorXMax (`Theory.ErrorRange` *(Q-034)*), [10] ErrorYMax, [11] the reference
  constant `c = Theory.ReferenceStandardDeviation(f).Value x √Theory.RebalancesOf(f)` *(Q-034)*
  (= e^{rT} √(π/4) σ vega, the same for every f), taken from the snapshot's theory and never
  recomputed in Web; the module draws `c / √n`; [12] SpreadYMin, [13] SpreadYMax.

### The Hedging charts (DEC-318, default proposed by product-owner)

Row headings "Price S", "Hedge and model value", "Delta Δ", "Hedge error", "Spread against
rebalances"; captions and the disabled text are in the copy file.

- **Price** (P badge): x "Time t (years)" over [0, T]; y "Price S" over path 1's S on 0..Ready with
  S0 and K, padded 10 %, minimum span S0 ± 5 %; path 1 in `highlight` 2px; the strike line "K";
  rebalancing dates as 1px ticks on the time axis.
- **Value**: Π_t of the selected frequency (empirical, P badge) and the model value C(t, S_t) at σ_h
  (theory dashed, Q badge); y "Value" over both on 0..Ready with V0, padded 10 %, minimum span V0 ± 1
  % of S0; the gap at T is path 1's hedge error, labelled "e".
- **Delta**: the step line Δ_t of the selected frequency in `empirical`, y "Delta Δ" fixed [0, 1]
  (call) or [−1, 0] (put).
- **Hedge error** (P badge): x "Hedge error e" over `ErrorRange` *(Q-034, DEC-289)*; y "Density" by
  DEC-73; 40 bars over all M paths at the current step, counters "◂ below" / "above ▸"; a 1px line at
  0; the captions say "model value" for k < n and "payoff" at k = n (DEC-287 *(Q-034)*).
- **Spread against rebalances** (log-log, so 1/√n is a straight line): x "Rebalances" log axis over
  [1, `Theory.Steps`]; y "Spread of e" log axis fixed by the parameters, from the reference curve over
  [1, Steps], padded (DS-18, DS-19); markers: the four `StandardDeviationByFrequency` at
  `RebalancesByFrequency` *(Q-034)* (selected in `highlight`, the others `empirical`); a non-positive
  or undefined sd is packed NaN, not drawn and not in the range; a marker outside is clamped with the
  off-scale cue; the reference `c / √n` dashed theory, drawn at every step, k = 0 included; the
  caption by state (k = 0, 0 < k < n, k = n, M = 1).
- **Axes in time**: price and value y fit the computed prefix 0..Ready, not the playback position,
  morph as Ready grows (rule 6) and reach DEC-318's whole-run axes at Ready = Steps. A continuous
  model drag holds price y, value y, histogram x and density y and spread y at their drag-start values;
  preview data outside is cut at the plot edge, a single marker clamped with the off-scale cue, the
  histogram counts below/above; on release the held axes clear and morph to the refolded run's (as
  `OnMoveEnded`, LAB05-LAB07). Time x follows only T. A `rebal` switch still morphs at once.
- **Disabled** (flag bit 2): no charts and no playback bar; the charts' area keeps its height and
  shows the disabled text. Reached during a drag (σ through 0) that frame shows it in place, no layout
  shift; the live region announces it once when it starts and once when the charts return.
- **SVG stand-in**: the rows on `GridFor` points, 40 bars, 4 markers, decimals as Q-029's; at most
  256 KB.
- Each y title is a constant with a `ChartTitleWidths` entry.

### The panel (default proposed by product-owner, *Open questions* 8)

Tab section "Delta hedging under P": "Paths M" 1-2-5 ladder 1..2 000 (default 100, DEC-319); "Rebalancing"
segmented Daily / Weekly / Monthly / Quarterly; "Hedge volatility" checkbox "Same as σ" (`hvol`),
with the "Hedge volatility σₕ (%)" slider 1..100 step 1 page 5 shown when unchecked; "Transaction cost
κ (%)" 0..1 step 0.05 page 0.25. σₕ and κ store fractions and show percent through
`ControlSpec.DisplayScale = 100` *(Q-044)* (DEC-278 *(Q-033)*). `LabWorkWarning` under Paths M.

### Catalogue, shell, Methodology

- `LabCatalogue.Built` gains LAB10 after LAB09 in `LabGroup.QuantitativeFinance`, hero query
  `v=1&s=3f9a01c2` (the Price tab: the card draws kind 10 in compact mode, no fill); `LabPreview`
  gains `case Lab10.Id`; the Labs menu and About's *Available now* list it; `Featured` and the hero
  unchanged (DEC-239 *(Q-030)*).
- About's *Next* (DEC-239) and the card's prerequisites and minutes are the copy file's (default
  proposed by product-owner, *Open questions* 8); the card's question is the header question.
- Methodology (DEC-34): `StreamsLab10Hedge` and `DeltaHedging` after Q-035's paragraphs.

### Behaviour rules

1. **Fill** (R2): a model drag previews and releases into the refold of `M x steps` (DEC-317); a
   discrete model change refolds through `FillPolicy`'s hold; `rebal` is immediate with a morph.
2. **Caps**: Q-035's one shared `FillPolicy` (preview 20 000, hold and refill 50 000 items); the hold
   cap stays at or above the largest M (2 000), else `Fill` makes no progress. Tab C's cost is
   weighted by `HedgeItemWeight` (*Performance*), never by a per-tab policy.
3. **Before live** (DEC-54): fill only when `M x steps <= HedgeWorkWarningLevel`; above it the axes,
   strike, reference line and empty histogram, empirical readouts "—" with the reason.
4. **Maturity change** (R3): cross-fade and clamp the step to the new count.
5. **Determinism**: browser readouts at three tab C states equal desktop .NET within 1e-9 relative,
   or absolute 1e-9 x max(S0, K) for the error statistics.
6. **Prefix axes**: (1) the ranges depend only on (values, seed, Ready), computed by
   `Lab10HedgeChartModel` from path 1's series over 0..`Session.Ready`, and only widen; (2) they are
   recomputed at most once per stage frame, after that frame's fill and only when `Session.Ready`
   changed; if the header's PriceY/ValueY differ from the last drawn, the Lab10 frame calls
   `RequestDraw()` and `RequestPrefixMorph()`; none while `Session.IsContinuousMove`; a change's own
   transition replaces the pending morph, a provisional frame drops it; (3) no throttling in C#: the
   stage module retargets a running morph from the frame on screen (`core.js` draw/paint), settling
   one morph duration after Ready = Steps, instant under reduced motion.

### Hedging copy (default proposed by product-owner, *Open questions* 8)

The tab label, panel heading, What you see, Theory, Formulas, Readouts, Caveats, the four Try this
texts (DEC-274 *(Q-033)*), the chart captions, the work warning, the card and About's *Next* are
verbatim in the copy file; `Lab10Text`, `LabCatalogue` and About take them from there, and their
tests assert them. Summary, announcement, accessible names and legend follow Q-029's pattern, drafted
at the start gate and approved by product-owner.

## Domain

No aggregate, persistence or migration. LabEngine changes `Lab10.HedgeWorkWarningLevel` to 25 200 (R1, N\*
measured at x6) and, per DEC-56, `hpaths`'s default and the Hedging Try this items' M to 100 (DEC-319);
Q-034's default goldens set M 500 explicitly and are unaffected.

## Acceptance

Test sizes: at most 1 M path-steps per test; session and chart-model tests at M <= 50 and T <= 0.25
unless the test is about the defaults.

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsTwelve
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: kind 12)

Lab01ChartModelTests .. Lab10PriceChartModelTests, Lab10MonteCarloChartModelTests
- (changed) the round-trip tests assert version 12

Lab10ControlsTests
- HedgingSection_HasPathsRebalancingHedgeVolatilityAndCost
- HedgeVolatilitySlider_ShownOnlyWhenNotSame
- HedgeVolatilityAndCost_StoreFractionsShowPercent                  (DEC-278)
- Ladder_HedgePathsHoldsDefaultAndCuratedValues                     (1, 100, 2 000)

Lab10SessionTests
- FromLink_HedgingTab_OpensHedging                                  (replaces Q-035's FromLink_HedgingTab_OpensPriceKeepingOtherValues)
- Reopen_HedgingTab_OpensHedging
- HedgingTab_TwelveStepsPerSecondAndPathsPerStep
- ItemsPerUnit_OnHedging_IsPathsTimesHedgeItemWeight
- HedgingTab_DisabledAtMaturityOrSigmaZero_HasNoProgress
- SigmaDragThroughZero_ProgressAboveReady_RestoresStepShownAtDragStart
- SigmaLeavesZero_StepsShrunk_RestoresRememberedStepClamped
- SigmaStaysZero_FurtherChanges_KeepRememberedStep
- RebalancingChange_FillsNothingAndMorphs                           (R2)
- MaturityChange_CrossFadesAndClampsStep                            (R3)
- IsContinuous_OnHedging_ModelSlidersButNotMaturityOrPaths          (DEC-317)
- TransitionBetween_OnHedgingModelChange_Morphs
- TransitionBetween_SigmahUnderSame_ComputesNothing
- ModelDrag_OnHedging_PreviewsStepPrefixThenRefolds                 (DEC-317, DEC-44)
- ModelDrag_OnHedging_HoldsTabCAxesUntilRelease
- OnMoveStarting_HedgingTab_HoldsShownDensityYMax                    (OQ 30)
- MaturityDrag_OnHedging_Holds                                      (DEC-317, R3)
- ModelDrag_OnHedging_ReleasesIntoRefold
- HedgeVolatilityRelease_RefoldsWithoutRefill
- HedgePathsChange_Grows
- WorkWarning_ScaledToHedgeLevel                                    (DEC-316: M x steps = H and H + 1, injected levels)
- WorkTotal_OneOnPriceZeroWhenDisabled
- Open_HedgeLevelZeroOrLess_Throws
- Open_WorkLevelZeroOrLess_Throws
- SizeOf_IsProgressMaxOfOrRunMaxInEveryListedState                  (changed: hedging states; 0 when disabled)
- TryThis_OnHedging_OffersTheFourHedgingItems                       (DEC-274)
- TryThis_OffersOnlyActiveTabsItems                                 (Q-035's TryThis_OffersOnlyActiveTabsItemsAndNoHedgingItem, changed)

Lab10StageFrameTests
- Step_HedgingTab_PacksKindTwelveWithPathsAsItemsPerUnit
- Frame_ReadyGrowsWhilePaused_RedrawsOnceWithMorph
- Policy_HoldCapAtLeastLargestHedgePaths

Lab10HedgeChartModelTests
- Rows_ShareTheTimeAxis
- PriceRow_PathOneWithStrikeAndDateTicks
- PriceRow_ReadyBelowSteps_AxisFromComputedPrefixOnly
- PrefixAxes_ReadyGrows_WidenOnlyAndEqualWholeRunAtSteps
- AxesFor_LeavesErrorYMaxUnheld                                      (OQ 30)
- DensityYMax_IsHeadroomTimesTallestBar
- DensityYMax_AllBarsZero_IsHeadroom
- ValueRow_PortfolioOfSelectedFrequencyAndModelValue
- DeltaRow_StepLineHoldsBetweenDates
- DeltaRow_RangeByOptionType
- ErrorBars_DensitiesOverAllPathsAndErrorRange
- ErrorBars_CountersFromBelowAndAbove
- ErrorCaption_BeforeMaturityAgainstModelValue_AtMaturityAgainstPayoff (DEC-287)
- Preview_TagIsFirstNOfKSteps                                       (DEC-317)
- Spread_FourFrequenciesAtTheirRebalanceCounts
- Spread_ReferenceConstant_IsTheoryReferenceTimesRootRebalances
- Spread_ZeroOrUndefinedSpread_NotDrawn
- Spread_YAxis_ParameterFixedAcrossProgress
- SpreadCaption_StepZero_SaysNoSpreadYet
- SpreadCaption_BeforeMaturity_SaysSoFar
- SpreadCaption_AtMaturity_SaysAgainstRebalances
- SpreadCaption_OnePath_NeedsTwoPaths
- RebalancingChange_SameShapeForMorph
- Disabled_FlagAndNoSeries
- NotComputed_HasNoSeriesOrBars
- Pack_RoundTripsThroughLayoutV12KindHedge
- Compact_DrawsPriceAndValueRowsOnly
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab10ReadoutRollTests
- HedgeReadouts_TimeRebalancesPremiumMeanAndSpread
- HedgeReadouts_OnePath_SpreadNeedsTwo
- HedgeReadouts_Disabled_SayWhy
- HedgeReadouts_Preview_EmpiricalProvisionalTheoryUnmarked          (DEC-45, DEC-317)
- Badges_POnPathsAndErrorQOnModelValueAndPremium                    (DEC-296)

Lab10TextTests
- Hedging_ExplanationStatesDiscreteResidualAndContinuousTrading     (LAB10-6)
- Hedging_DisabledReasonIsVerbatim
- Hedging_MeanErrorNoteAndCostCaveat_AreVerbatim                    (C6)
- Hedging_TryThisTexts_AreVerbatimAndPromiseNoExactOutcome          (DEC-274)
- Hedging_WorkWarning_ShowsPathsTimesSteps

MethodologyTextTests
- Lab10_StreamsHedgeAndDeltaHedging_AreVerbatim

LabCatalogueTests
- Built_HasLab01ToLab10InOrder                                      (renamed from Built_HasLab01ToLab09InOrder)
- Lab10_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion
- Featured_IsStillLab01ToLab03

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab10_HedgeWorkWarningLevel_IsNStarValue                          (R1; replaces Q-034's Lab10Tests.HedgeWorkWarningLevel_IsDefaultPathsTimesDefaultSteps)

Lab10HedgeTheoryTests
- ErrorRange_CuratedParametersAtMaxPaths_HoldOver99PercentOfFinalErrors (DEC-320, renamed)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab10)
- Get_Lab10_TabStripHasThreeTabs
- Get_Lab10_HedgingTabQuery_PrerendersPathRowsHistogramAndSpread
- Get_Lab10_HedgingDisabled_PrerendersReasonAndNoPlaybackBar
- Get_Lab10_Hedging_PrerendersPBadgesAndQOnModelValue
- Get_Lab10_HedgingAboveWarningLevel_PrerendersNoDataWithCaption
- Get_Lab10_HedgingSvgIsAtMost256KB                                 (largest SVG at or below the level: T 3, daily, 756 points per series)
- Get_Labs_ListsLab10AfterLab09InQuantitativeFinance
- Get_Labs_Lab10CardPreview_PrerendersValueCurve
- Get_AnyPage_LabsMenuListsLab10UnderQuantitativeFinance            (renamed from ...Lab09...)
- Get_About_ListsLab10UnderNowAndNextWithoutBlackScholes             (changed)
- Get_Home_FeaturesThreeLabsWithoutLab10AndHeroStaysLab01           (renamed from ...WithoutLab09...)
- Get_Methodology_HasLab10HedgeStreamsAndDeltaHedging
- (removed) Q-035's `Get_Lab10_HedgingTabQuery_PrerendersPriceTab` and `Get_Labs_DoesNotListLab10`
```

**Manual verification**: Chromium with enforced CSP, no console error; the three tabs by keyboard and
without script; playback on Hedging, the rebalancing morph, the maturity cross-fade, the prefix axes
growing, a σ drag through 0, the disabled state at T = 0 and σ = 0; determinism at three tab C
states; the small pair at 320, 375, 767, 768, 1200, 1440 px; both themes, reduced motion; the card,
menu and About. **ui-check**: the lab10 entry gains `tab=hedging` and `tab=hedging&maturity=0`; its
output is recorded in *Results* (08-Testing-Strategy.md).

**Performance** (R1) - `measure.mjs` gains `l10c-` cases and `l10cdone(M)` = `tab=hedging&hpaths=M&t=252`;
Release, x6, median of 3 unless the row says otherwise. Before the N\* probes the perf task reports
the ms per 10 000 hedge path-steps at x6 and sets `HedgeItemWeight` from it.

| Case | Setup | Gate |
|---|---|---|
| `l10c-drag-sigmah-default` | `l10cdone(100)&hvol=own` | p95 <= 33 ms (a miss is DEC-68's residual, DEC-180); final draw <= 500 ms after release (ENG-61) |
| `l10c-rebal-switch-default` | `l10cdone(100)` | first draw of the morph <= 100 ms after the click (ENG-62) |
| `l10c-rebal-final-default` | as the switch, kind hold | final draw <= 100 ms + `MorphMs` |
| `l10c-seed-default` | `l10cdone(100)`, kind hold, three seed clicks (as `l8-seed-default`) | final draw <= 500 ms |
| `l10c-playback-1x-default` | t = 0, 1x | p95 <= 33 ms |
| `l10c-playback-64x-max` | M 2 000, t = 0, 64x, `items` per hold frame (as `l8-playback-64x-default`) | reported |
| `l10c-step-max` | M 2 000, T 3, t 378 | reported against 100 ms (ENG-62) |
| `l10c-memory-max` | x1, `--throttles 1`, one repeat (as `l8-memory-max`); tab B at N 200 000, t = N, `then:` tab C at M 2 000, T 3, t = 756 (as `l3-memory-retained`) | WebAssembly memory plus JS heap < 256 MB (ENG-65) |

N\*: probes at t = steps, three cases each (an `hpaths` flick 1 -> M, a seed change, a σ_h release
with `hvol=own`), <= 500 ms to the final draw, T = 1 (252 steps), M on its ladder: 500 (126 000); on
a pass 1 000, then 2 000; on a fail 200, then 100. `Lab10.HedgeWorkWarningLevel` = the largest
passing `M x 252`; below the defaults product-owner lowers the default M (DEC-56, *Domain*).

## Architecture docs at merge

- `quant/labs/lab10-black-scholes-and-replication.md`, *Page*: tab C's views, axes, panel and copy
  pointer, the scaled work total, the preview on model drags with `maturity` held, the item weight,
  N\*; its test sections: tab C's host and perf cases.
- `quant/lab-framework.md`, *The layout table*: version 12 and the hedge kind module.
- `quant/frontend.md`, *One lab registry* and *Methodology and About*: LAB10 listed.
- Doc 05: LAB10's pointer line to the copy, the hedging views as built, the measured N\*.

## Plan

Quant.Web inside out, as Q-035: the stage layout and the plain types first, then the session and the chart
model, then the island, the page and the listing. No `*.Sdk`, no endpoint, no migration, no deployment order;
no published SDK contract changes.

- **Start gate (main agent, before wave 1; not an implementer task).** Rebase onto `main` after Q-034 and
  Q-035; check every member marked *(Q-034)* or *(Q-035)*, that layout version 12, kind 12 and header slot [22]
  are free, and draft the copy file's start-gate texts with product-owner's approval.
  *Result (2026-10-24, rebased onto `4573be78`, Q-035's merge):* `Lab10Run.HedgeRun` (public,
  `Lab10HedgeRun?`), `Lab10HedgeRun.Price`/`ModelValue`/`Delta`/`Portfolio`, `Lab10HedgeSnapshot`
  (`StandardDeviationByFrequency`, `RebalancesByFrequency`, `Errors`, `Theory`), `Lab10HedgeTheory`
  (`ErrorRange`, `ReferenceStandardDeviation`, `RebalancesOf`, `Steps`), `Lab10.HedgeSteps`,
  `Lab10.HedgeWorkWarningLevel` (126 000), Q-035's per-tab progress memory, `ControlSpec.DisplayScale`,
  `measureSmallPair` and `betweenBrownian` exist; layout version 11 and kind 11 are the highest taken, so
  version 12, kind 12 and slot [22] are free. **Drift**: the session's `hedgeWorkWarningLevel` marked
  *(Q-035)* does not exist; this spec adds the seam (*Open questions* 28). The prefix-axes owner is decided in
  *Open questions* 29. The start-gate texts are in the copy file's *Drafted at the start gate*.
- **One-way door**: LAB10's listing in the catalogue, the Labs menu and About (task 5).
- **Review round, not a task**: the perf cases of task 6, the ms per 10 000 hedge path-steps at x6 that set
  `HedgeItemWeight`, and R1's N\*. A pass at M 500 (126 000) keeps the constant and records the measured
  times in `Lab10.cs`'s comment; another N\* lands the constant, its test and, below 126 000, product-owner's
  lowered default M (*Domain*) as a review-round fix group. ui-check's two new lab10 entries run there too.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js` and `QuantBffHostTests.StageModules.cs`
  in task 1 only; `Lab10Text.cs`, `Formulas.cs`, `ChartTitleWidths.cs`, `MethodologyText.cs`, `Lab10Controls.cs`,
  `Lab10Axes.cs`, `ILab10Computation.cs` and the LabEngine in task 2 only (task 3 also touches
  `Lab10RunComputation.cs`, after task 2); `Lab10HedgeChartModel.cs` is created by task 2 (the static
  `AxesFor` only) and completed by task 4; `Lab10Session.cs` and `Lab10ReadoutRoll.cs` in task 3 only;
  `LabCatalogue.cs`, `LabPreview.razor`, `AboutText.cs`, Quant.Bff and every `QuantBffHostTests.*.cs` but
  StageModules in task 5 only; `test/Quant/perf/measure.mjs` and `ui-check/check.mjs` in task 6 only.
- **Test sizes**: as *Acceptance* (<= 1 M path-steps per test, M <= 50 and T <= 0.25 unless about the
  defaults). A task runs `Kmg.Lumini.Quant.Web.UnitTests` (and `Kmg.Lumini.Quant.LabEngine.UnitTests` or
  `Kmg.Lumini.Quant.Bff.IntegrationTests` when it touches them) while working, and the solution build and
  tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 6 - Wave 2: 3, 4 - Wave 3: 5.

- [x] 1. Layout v12 and the hedge kind: `StageLayout` (version 12, `KindHedge`, kind 12's indices and
  `HedgeGeometryHeaderLength`), `lab-stage/core.js` (`Version`, `KindHedge`), the new `lab-stage/kinds/hedge.js`
  (`HedgeLayout` and flags, `sameShape`, `betweenHedge`, `measure` with the three rows and `measureSmallPair`,
  compact mode, `draw` with the P/Q pills, the disabled text in place, the off-scale cue, the log-log spread
  chart with `c / √n`) and its registration in `lab-stage.js`; the version literals in the LAB01-LAB10
  chart-model tests move to 12. Tests: `Version_IsTwelve`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`,
  the changed `Lab01ChartModelTests`..`Lab10PriceChartModelTests`, `Lab10MonteCarloChartModelTests`, the changed
  `QuantBffHostTests.StageModules.cs`. - Depends on: none
- [x] 2. Text, plain types and the engine constant: `Lab10Text` (the whole copy file, the start-gate texts,
  the y titles, the hedge captions, `WorkWarning` for M x n, the disabled reason), `Formulas.Lab10Hedge*`,
  `MethodologyText.StreamsLab10Hedge`/`DeltaHedging`, `ChartTitleWidths` entries, `Lab10Controls`' Hedging
  section (Paths M ladder, Rebalancing, Same as σ, σₕ and κ at `DisplayScale` 100), `ILab10Computation`'s four
  path-1 accessors and `Lab10RunComputation`'s, `Lab10Axes`' C group, and `Lab10HedgeChartModel.cs` with only
  the pure `AxesFor(parameters, theory, computation, ready)` and `DensityYMax(shown)` (*Open questions* 29, 30); LabEngine
  `Lab10_HedgeWorkWarningLevel_IsNStarValue` (126 000 until the review round) replacing
  `Lab10Tests.HedgeWorkWarningLevel_IsDefaultPathsTimesDefaultSteps`. Tests: every `Lab10ControlsTests` and
  `Lab10TextTests` name, `Lab10_StreamsHedgeAndDeltaHedging_AreVerbatim`, the changed `ChartTitleWidthsTests`,
  `PrefixAxes_ReadyGrows_WidenOnlyAndEqualWholeRunAtSteps`, `PriceRow_ReadyBelowSteps_AxisFromComputedPrefixOnly`,
  `AxesFor_LeavesErrorYMaxUnheld`, `DensityYMax_IsHeadroomTimesTallestBar`, `DensityYMax_AllBarsZero_IsHeadroom`,
  `Lab10_HedgeWorkWarningLevel_IsNStarValue`. - Depends on: none
- [x] 3. `Lab10Session` on tab C (the hooks table, the hedge-level seam with both levels rejected <= 0,
  `HedgeItemWeight` with `Lab10RunComputation` dividing `maxItems` by it, the C group and the shown density y
  held at drag start,
  `RequestPrefixMorph`, tab C's remembered step on σ or T reaching and leaving 0, the DEC-299 override removed,
  the Hedging Try this items; Q-035's `workWarningLevel: 0` tests move to 1) and `Lab10ReadoutRoll`'s Hedging
  readouts, badges, undefined and disabled reasons and preview marks. Tests: every `Lab10SessionTests` and
  `Lab10ReadoutRollTests` name. - Depends on: 2
- [x] 4. `Lab10HedgeChartModel` completed (rows on `GridFor` points, strike and date ticks, value and delta
  rows, 40 error bars and counters, the spread markers and reference constant from the snapshot's theory, the
  parameter-fixed spread y, captions by state, flags, preview tag, `NotComputed`, compact mode, `Pack`/`Unpack`
  into v12 kind 12, reused buffers), its dispatch in `Lab10ChartModel`, and kind 12 in `Lab10StageSvg.razor`
  (at most 256 KB). Tests: every `Lab10HedgeChartModelTests` name not in task 2. - Depends on: 1, 2
- [x] 5. The island, the page and the listing: `Lab10StageFrame` (kind 12, M x weight items per unit, rule
  6(2) with the last-drawn price and value y), `Lab10Lab` (the third tab, its playback, the disabled state, the
  announcement), `Lab10Panel`, `Lab10Stage`, `Lab10Readouts`, `Lab10TheoryBlock`, `Lab10WhatYouSee`,
  `Lab10StageLegend.razor`; `LabCatalogue` (LAB10 after LAB09, card), `LabPreview` (`case Lab10.Id`), the Labs
  menu, `AboutText` (*Available now*, *Next*); Quant.Bff `Methodology.razor`'s LAB10 hedge paragraphs. Tests:
  every `Lab10StageFrameTests` and `LabCatalogueTests` name and every `QuantBffHostTests` name of *Acceptance*,
  Q-035's two removed. - Depends on: 3, 4
- [x] 6. Tooling: `measure.mjs` gains `l10cdone(M)`, every `l10c-` case of the perf table (with the memory
  case's `then:` step) and the N\* probe cases (`hpaths` flick, seed change, σₕ release with `hvol=own`), and
  its README rows; `ui-check/check.mjs`'s lab10 entry gains `tab=hedging` and `tab=hedging&maturity=0`. No unit
  tests (tooling). Mechanical: yes. - Depends on: none

## Review

Round 1 (`review=none`, the owner's default): `security-reviewer` only, selected because the range touches
Quant.Bff and JavaScript served to the browser (`kinds/hedge.js`) - **PASS, no findings** on
`4573be78..4c9ffac4`. `code-reviewer`, `ui-reviewer` and `ux-reviewer` not run (review=none).

**Performance (R1), first run** - `measure.mjs` on `4c9ffac4`, Release publish, Production, Chrome 155
headless, idle rAF 32.5 ms (18 ms in Q-035's session), x6, median of three invocations (memory x1, once), at the
then default M 500:

| Case | Median | Gate |
|---|---|---|
| `l10c-drag-sigmah-default` | p95 131.8 ms; release to final draw 783.5 ms | 33 ms (DEC-68's residual); 500 ms: fail |
| `l10c-rebal-switch-default` | click to first draw 106.1 ms | 100 ms: fail |
| `l10c-seed-default` | click to final draw 873.1 ms | 500 ms: fail |
| `l10c-playback-1x-default` | p95 57.5 ms, p50 21 ms | 33 ms: fail |
| `l10c-playback-64x-max` | p95 67.7 ms, p50 3-4 ms, 56 000 items per hold frame | reported |
| `l10c-step-max` | 87.9 ms | 100 ms: pass |
| `l10c-memory-max` | JS heap 6.8 MB + WebAssembly 138 MB = 144.8 MB | < 256 MB: pass |

**Item weight**: 42-44 ms per 10 000 hedge path-steps at x6 (tab B about 50 ms per 10 000 paths), so
`HedgeItemWeight` stays 1 (tech-lead).

**N\* = 25 200** (last input to final draw at x6; `hpaths` flick / seed change / σₕ release): M 500 - 1 055.9 /
883.4 / 759.7 ms, fail (median of 3); M 200 - 625.4 / 622.7 / 436.2 ms, fail; M 100 - 460.5 / 443.5 / 402.9 ms,
pass. `Lab10.HedgeWorkWarningLevel` = 25 200; below the defaults, product-owner lowers the default M and the
Hedging Try this items to 100 (DEC-319, DEC-56), and the `-default` cases are re-measured at M 100 (tech-lead).

**ui-check** (`--filter "^lab10"`): the `tab=hedging&maturity=0` state timed out waiting for a Play button it
does not have (T2); without it 132 cases, 129 pass, 3 fail (U1). No page error, console error or CSP violation.
After r1-a and r1-b: 151 cases, all pass.

**Re-measure at M 100** (final code `c16182e0`, before on `46586137` in the same session, idle rAF 31.2 ms, x6,
median of 3): `l10c-rebal-switch-default` first draw 119 -> 84.5 ms (click task 61 -> 29 ms), pass;
`l10c-rebal-final-default` final draw 378 -> 301.4 ms, 1.4 ms over 300; `l10c-seed-default` 475.4 -> 426.6 ms,
pass; `l10c-drag-sigmah-default` p95 141.9 ms (DEC-68's kind), release to final 280.7 ms, pass;
`l10c-playback-1x-default` p95 51.7 ms, p50 19.5 ms. Residuals: DEC-322 (product-owner; the one-rAF rule
tech-lead's). The fixes were all minor or decided, so there is no round 2; their diffs were reviewed by the
orchestrator.

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1 | - | `Lab10.cs` | the measured N\* to set; default M above it | r1-a: level 25 200, default and Try this M 100 (DEC-319) |
| P1 | major | `l10c-seed-default`, `-drag-sigmah-default` | final draw over 500 ms at M 500 | by R1: re-measured at M 100 (tech-lead) |
| P2 | minor | `l10c-rebal-switch-default`, `-rebal-final-default` | first draw 123 ms and final draw over 300 ms at M 100 | r1-c (`c16182e0`): the option and rebalancing choices render their `LabSegmented` alone (`Lab10Controls.ChoiceRendersPanel`, `LabSegmented.Check`), the summary built only on change, `measureHedge` reuses its box; final draw 1.4 ms over, a named residual (DEC-322, product-owner) |
| P3 | minor | `l10c-playback-1x-default` | p95 57.5 ms against 33 ms, p50 21 ms | p50 19.5 ms at M 100: a residual of DEC-176's kind (DEC-322, product-owner) |
| U1 | minor | `Lab10StageSvg.razor`, no-script prerender | the price and value y titles sit 10-12 px off their plot's centre (F08) at 320, 360 and 768 px | r1-a |
| T1 | minor | `measure.mjs` | the rebalancing final draw is not measured; the seed and σₕ N\* cases' headline is not the gated value (also Q-035's `l10b-ns-sigma-*`) | r1-b: `l10c-rebal-final-default` (hold, `toFinal`), `valueKey`s |
| T3 | minor | `measure.mjs` | a trace over 512 MB throws in `JSON.parse`; a throwing case leaves its context open | r1-c: such a trace parsed event by event, `try`/`finally`, the clicks kind prints the click's task, hold honours `warmup` (only `l10c-rebal-final-default` declares one) |
| T2 | minor | `ui-check/check.mjs` | `tab=hedging&maturity=0` waits for a Play button it has none of | r1-b: the non-playback live selector first |
| C1 | - | `Lab10.cs`, copy | the Try this claims at M 100 on the default seed | weekly and wrong σₕ hold; daily's ratio is 0.38 and costs' spread 2.8 x the cost-free one, so product-owner rewords both (DEC-321), r1-a |
| C2 | - | `Lab10HedgeTheoryTests` | DEC-289's > 99 % inside fails at M 100 by one path (weekly 99.0 %, wrong σₕ 98.0 %) | checked at M 2 000 on each curated state's parameters (DEC-320, product-owner), r1-a |

## Open questions

Answered:

1. Order, listing at this spec's merge, *Next* frame? - tech-lead and product-owner (DEC-236,
   DEC-239 *(Q-030)*).
2. Badges on tab C? P on paths and error, Q on the model value - product-owner (DEC-296 *(Q-042)*).
3. Layout and performance method? Layout v12 kind 12, Q-029's method - tech-lead.
4. Tab C memory when T or σ leave 0? Restored clamped - decided in Q-032 *(Q-032)*.
5. Work warning with two levels? Scaled into the base's one level (DEC-316) - tech-lead.
6. Tab C drags? Preview, `maturity` and `hpaths` hold (DEC-317) - product-owner after tech-lead.
7. Views? Three aligned rows plus the small pair, log-log spread (DEC-318) - default proposed by
   product-owner.
8. Panel, copy, card? As *The panel* and the copy file - default proposed by product-owner.
9. Per-tab fill caps? No, one shared `FillPolicy`, tab C weighted by `HedgeItemWeight` - tech-lead.
10. `SizeOf` when disabled? The run's `Max` (0), not `ProgressMaxOf ?? 0` on every tab - tech-lead.
11. Memory case? `l10c-memory-max` retains tab B's maximum sub-run too - tech-lead.
12. Path 1's price? `Price(int step)` through Q-034's `Lab10Run.HedgeRun` - tech-lead (spec review).
13. Reference constant? The theory's reference x √rebalances, never recomputed in Web - tech-lead
    (spec review).
14. Stage module? A kind module `lab-stage/kinds/hedge.js` (Q-041) - tech-lead (spec review).
15. Price/value y? Fit 0..Ready, reach DEC-318's axes at Steps; a drag holds tab C's axes - default
    proposed by product-owner (spec review).
16. Prefix-axes mechanism? Behaviour rule 6 - default proposed by tech-lead (spec review).
17. Spread axes and step 0? x [1, Steps], y fixed from the reference, reference at every k -
    product-owner (spec review).
18. Reference and spread caption copy? As the copy file - product-owner (spec review).
19. σ through 0 in a drag? Disabled state in place, announced once - product-owner (spec review).
20. Its remembered step? Saved by `ProgressAfterChange` on reaching 0 - tech-lead (spec review);
    restored on leaving 0, not at release - main agent (spec review).
21. Rebalancing switch gate? First draw <= 100 ms, final <= 100 ms + `MorphMs` - tech-lead (spec
    review).
22. Memory case method? x1, one repeat, WebAssembly plus JS heap - tech-lead (spec review).
23. Item weight? Decided now, `HedgeItemWeight` from the profile - tech-lead (spec review).
24. N\* probes, 64x and seed cases? As *Performance* - tech-lead (spec review).
25. Determinism tolerance? 1e-9 relative, 1e-9 x max(S0, K) absolute for errors - tech-lead (spec
    review).
26. Work level L <= 0? Rejected like H - tech-lead (spec review).
27. Test sizes, SVG state, ui-check? As *Acceptance* - tech-lead (spec review).
28. The hedge level seam, absent at the start gate? Q-036 adds it; both levels rejected when <= 0 -
    tech-lead (start gate).
29. Tab C's prefix axes? One pure `Lab10HedgeChartModel.AxesFor(parameters, theory, computation, ready)`;
    the session calls it at drag start, the stage frame keeps the last-drawn price and value y (rule 6(2)) -
    tech-lead (start gate).
30. Held density y? `Lab10HedgeChartModel.DensityYMax(shown)` (DEC-73), set by the session at drag start;
    `AxesFor` leaves `ErrorYMax` NaN, read as not held - tech-lead (task 2).

Open: none.
