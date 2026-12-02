# Q-040 - The LAB12 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab12-carr-madan-and-fft-pricing.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/frontend.md, docs/Architecture/01-Solution-Structure.md
- **Copy:** [Q-040-lab12-page.copy.md](Q-040-lab12-page.copy.md)

Tier 2: it publishes a public path (`/labs/carr-madan-and-fft-pricing`, DEC-237), adds a chart
kind to the stage module's layout table (version 14) and closes the roadmap's finance labs (About's
*Next*).

The second of three LAB12 specs (**Q-039**: model, computation and link; **Q-043**: timings and
performance, split out of this spec). Q-039 merges only after this spec has passed `/spec-review`.
Code starts after **Q-039 and Q-038 (layout version 13) have merged**, on this branch rebased onto
`main`, behind a **start gate** (task 1) that re-checks every member marked *(Q-039)* or *(Q-038)* and
fixes any drift in a spec commit before code. LAB12 is listed in the catalogue, the Labs menu and
About only when this spec merges (DEC-33). Decisions: DEC-376..395.
**Q-043**'s code starts after this spec merges.

## Problem

Q-039 specifies LAB12's engine and link and leaves R1-R4 on this page (its *Requirements on Q-040*; R1's measurement is Q-043's).
Nothing shows LAB12: no chart kind draws option prices against strike with method nodes, a log-scale
error chart or an oscillating integrand with a truncation marker.

## Outcome

- `/labs/carr-madan-and-fft-pricing` prerenders as inline SVG and goes live on the Canvas 2D stage, in
  `BachelierAndBrownianMotion.razor`'s shape on Q-019's base types, with **no playback bar** (Q-032):
  the price-vs-strike chart as the stage, the error and integrand pair under it, the panel, readouts
  and grid facts.
- A model drag re-prices the strip and the analytic curve every frame over held axes and re-folds the
  Monte Carlo within the preview cap (rule 1); a seed or paths change moves only the Monte Carlo marks
  (R4); LAB12 joins the catalogue, menu and About (rule 5).

## Out of scope

- **The engine** (Q-039), the no-progress mode (Q-032), the measure tokens and badge (Q-042): a missing
  member is a finding for the main agent, an amendment there, not code here.
- **Merton** (O-06), puts, a second model, a log price axis.
- **The timings, the performance gates, N\* and the two levels' values** (Q-043).
- Any change to other labs' pages beyond the catalogue, menu, About, the layout version bump.

## Contracts

No `*.Sdk` and no endpoint: the contract is the public path, the page and island, layout version 14,
and the plain C# types below. Members marked *(Q-039)* or *(Q-038)* exist only in that spec until it
merges; Q-032, Q-035, Q-042 and Q-044 are on main. Page text not quoted below is in the copy file
(*LAB12 copy*, *Methodology copy*), verbatim: for `Text/Lab12Text`, `Formulas.Lab12*`, the
Methodology paragraphs, the panel, rule 7 and their text tests.

### Page and island

- Quant.Bff `Components/Pages/Labs/CarrMadanAndFftPricing.razor`, `@page
  "/labs/carr-madan-and-fft-pricing"` (`Lab12.Slug` *(Q-039)*), in `BachelierAndBrownianMotion.razor`'s
  shape (text from `Lab12Text`, the island's second root `LabPaper` with `Lab12Text.Paper`; noindex,
  the per-request nonce, no cookie, no new CSP source). **One-way door: the public path.**
- **Paper** (DEC-238): year 1999, citation "P. Carr, D. Madan, *Option valuation using the
  fast Fourier transform*, Journal of Computational Finance 2(4), 61–73, 1999", URL
  https://doi.org/10.21314/JCF.1999.043, link line "Paper: {citation}" (no language suffix; English).
- The island `Labs/Lab12CarrMadanAndFftPricing/Lab12Lab.razor` and its set: LAB08's files with `Lab08`
  -> `Lab12` (the 17 files beside `Lab12Lab.razor`), plus `Lab12GridFacts`.
  No `LabPlaybackBar` and none of the Space, ArrowRight, Home and End playback shortcuts (`Session.HasProgress` false, Q-032 C2). The y-title constants and
  `ChartTitleWidths` entries as Q-029 SR-1; `ui-check/check.mjs` `PAGES` gains
  `{ id: 'lab12', path: '/labs/carr-madan-and-fft-pricing', ... }`.
- **Shared-model line** (FIN-05, question 8): one line directly above the stage, the stage's heading
  for FIN-03, rendered by `Lab12Lab.razor` inside the island from `Session.Parameters` (so it follows a
  drag; tech-lead), verbatim after the Q badge: "European call price · geometric
  Brownian motion, no dividends · S₀ = {s0} · r = {rate} % · σ = {sigma} % · T = {T} {years}", {years}
  "year" when T = 1, else "years"; rate and σ shown in percent (FIN-02). No chart repeats the
  parameters; the method parameters stay in the grid facts (LAB12-5).
- Quant.Bff `Components/Pages/Methodology.razor` renders `StreamsLab12` after `StreamsLab11` and
  `FourierPricing` after the LAB11 method paragraph.

### The per-lab contract (Q-019 DEC-113)

- `ILab12Computation : ILabComputation<Lab12Parameters, Lab12Snapshot>` and nothing else (Q-043 adds
  the timing members): every value comes from the snapshot (its `Strip` and `Theory` included).
- `public sealed record Lab12Result(Lab12Snapshot Snapshot, Lab12Parameters Parameters)`.
- `public sealed class Lab12Session : LabSession<Lab12Parameters, Lab12Snapshot, Lab12Result,
  ILab12Computation>`, as `Lab08Session` except: consts `PreviewItemsPerFrame = 10_000`,
  `HoldItemsPerFrame = 50_000`, `RefillItemsPerFrame = HoldItemsPerFrame` (question 17); `Open(query,
  computation = null, workWarningLevel = Lab12.WorkWarningLevel, gridWarningExponent =
  Lab12.GridWarningExponent)`, the same on `FromLink`, both levels kept on reopen (the two-level seam as
  `Lab10Session`'s two-level `Open`/`FromLink`, the property assigned before `Initialise`; tech-lead);
  `GridWarning` (non-null when `Parameters.GridExponent > gridWarningExponent`; it drives only the
  warning line; any stall mechanism above the level is Q-043's, which sets the level below 16 if it
  measures a stall). No progress, no product stop.
- Hooks: as `Lab08Session`'s with LAB12's types (`ParametersFrom`, `LinkNotices`, `ResultOf`,
  `Symbol`, `OnMoveStarting`, `OnMoveEnded`, `OnOpened` over `Lab12ChartModel.AxesFor`); the fill as
  `Lab10Session`'s (`ReleasesIntoAfterMove` true, rule 1); except:

  | Hook | LAB12 |
  |---|---|
  | `SizeOf`, `WorkTotal` | paths (the work items) |
  | `UnitsPerSecond` | 1 (never read, Q-032 rule 10) |
  | `ItemsPerUnit` | 1 (R2) |
  | `TransitionBetween` | `n`, `eta`, `quad`, `interp` cross-fade; `s0`, `rate`, `sigma`, `maturity`, `damping` morph; `paths` and the seed cross-fade (only the Monte Carlo marks differ, R4); `kstar` redraws at once; a drag asks for none |
  | `IsContinuous` | the five model sliders and `kstar` continuous; `n`, `eta` and `paths` held |
  | `ControlSpecOf` | as `Lab10Session` (Q-044, DEC-396): `Lab12Controls`' spec, scale 100 and unit % for rate and sigma |
  | `MessageFor` | `OutOfRangeMessage` for a scaled parameter, as LAB10 |

  `public readonly record struct Lab12Axes(double StrikeMin, double StrikeMax, double PriceMax, double
  IntegrandXMax)`: `[0.5 S0, 2 S0]`, `1.1 x CallPrice(0.5 S0)` and the integrand's x range (below).
- `Lab12StageFrame` as `Lab08StageFrame` (both constructors, the warm-model hand-over on reopen
  included; tech-lead), with `new FillPolicy(PreviewItemsPerFrame, HoldItemsPerFrame,
  RefillItemsPerFrame)` and `BuildModel(shown)` on `Session.HeldAxes ?? AxesFor(shown.Parameters)`.

### Stage module: layout v14 and the Fourier kind

- `KindFourier = 14` and `Layout.Version` 14 in `wwwroot/js/lab-stage/core.js` and `StageLayout`, in
  one commit. A new `wwwroot/js/lab-stage/kinds/fourier.js` default-exports `{ kinds: [KindFourier],
  sameShape, between, measure, draw, yTitles }`, built like `kinds/hedge.js`, imported and registered
  with `registerKind` in `lab-stage.js`; `decades` and `measureSmallPair` come from core.
  `FourierIntegrandPointCount` lives in `StageLayout` and the kind file. No `pointer` hook (Q-041's
  optional one): LAB12 has no tooltip. The shared header and earlier kinds unchanged; every chart-model
  test that asserts `layout[StageLayout.VersionIndex]` moves to 14. Version 13 and kind 13 are Q-038's;
  renumbering clause as Q-022's: if 14 is taken (or 13 still free) at the start gate, this spec takes
  the next free pair in a spec amendment.
- Kind 14's Int32 entries (question 9; `LayoutLength` 24, the shared header [0], [1], [6], [10], [11]
  untouched, [19]..[22] 0). [6] Progress and [11] Prefix stay shared: Progress = paths (pinned,
  Q-032), Prefix = the Monte Carlo paths used, which drives the stage tag.

  | Index | Entry | Index | Entry |
  |---|---|---|---|
  | [2] | DrawnNodeCount D (<= 241) | [3] | McCount (7; 0 under NoData) |
  | [4] | CurvePointCount A (241) | [5] | GridExponent n (for `sameShape`) |
  | [7] | QuadratureNodeCount Q (the `v_j` inside the integrand axis; 0 when above 400) | [8] | WindowNodeCount (every node in `[0.5 S0, 2 S0]`, for the caption) |
  | [9] | NodesOffset (D x 3: strike, FFT price, absolute error; NaN = no price, a gap) | [12] | CurveOffset (A x 3: strike, analytic price, interpolated error; NaN = undefined, a gap) |
  | [13] | McOffset (7 x 4: strike, price, 1.96 SE half width for the price chart, SE for the error chart; NaN = undefined) | [14] | IntegrandOffset (I = 481 values over `[0, IntegrandXMax]`) |
  | [15] | QuadratureOffset (Q values at `v_j`) | [16] | SmallPlotHeight (400; 0 in compact mode) |
  | [17] | NodesOffChart (nodes in the window off the chart, *The price chart*) | [18] | ErrorsBelowFloor (drawn grid errors at or below `ErrorFloor`) |
  | [23] | Flags: bit 0 NoData (no Monte Carlo yet, DEC-54), bit 1 Provisional Monte Carlo, bit 2 TruncationBeyondAxis, bit 3 NodesThinned, bit 4 HasCaption | | |

  The integrand point count I is `FourierIntegrandPointCount = 481`. Geometry header (Float64,
  `FourierGeometryHeaderLength = 13`): [0] StrikeMin, [1]
  StrikeMax, [2] PriceMax, [3] ErrorYMin, [4] ErrorYMax (values, not exponents: `decades(min, max)`
  takes values), [5] IntegrandXMax, [6] IntegrandYMin, [7] IntegrandYMax, [8] TruncationPoint (N eta),
  [9] K\*, [10] S0, [11] ErrorFloor (1e-12), [12] FrequencyStep eta (the module places the quadrature
  dots at `j eta`). D is constant under a model morph (node offsets from ln S0 do not depend on S0);
  the stride subset provably never exceeds 241 (`count <= (W - 1) / stride + 1 < 242`).
- `measure`: the price chart as the main plot with one reserved caption row;
  below it a small pair from `measureSmallPair` - error left, integrand right - side by side
  from 768 px. **Compact (card) mode** draws the analytic curve and the FFT nodes only.
- **Tweens**: `sameShape` requires the same D, A, I, n and McCount [3] for a morph, never Q (it
  moves with the integrand axis); `between`
  lerps the header except ErrorYMin and ErrorYMax [3], [4], which are the target's (no log-jump lerp),
  the node strikes and prices, the curve, the Monte Carlo marks and the integrand values; the
  quadrature dots, flags and counters are the target's.

### The price chart (stage)

- x "Strike K" over `[0.5 S0, 2 S0]`; y "Call price" over `[0, 1.1 x CallPrice(0.5 S0)]` from the
  parameters (DEC-73's headroom on the window's largest analytic price); the K\* marker a 1px dashed
  vertical `text-muted` line labelled "K*".
- **Analytic**: `CallPrice` at 241 strikes even over the window, dashed theory, legend "Black–Scholes
  formula (dashed)" (one string, stage and legend alike; C3).
- **FFT nodes**: dots (r = 2.5) in the `empirical` role, every node in the window when there are at most
  241, else the even-stride subset through node N/2, `N/2 + j x stride`, `stride = ceil(window nodes /
  241)` (DEC-150's stride; a deviation from ENG-64's first-by-index rule because a strike grid's first
  nodes are far out of the money; main agent, per DEC-150; flag bit 3 and the caption "Showing 241 of
  {count} grid nodes"). A node is off the chart when its price is above PriceMax or below -1e-3 x
  PriceMax: a small triangle at the edge, counted in [17], caption "{n} nodes off the chart"; a price in
  [-1e-3 x PriceMax, 0) is drawn at 0 and not counted.
- **Monte Carlo**: the seven `McPrices` as diamonds with ±1.96·SE bars (`highlight` role, never the
  nodes' colour), legend "Monte Carlo ± 1.96 SE"; none under NoData; under bit 1 at reduced alpha with
  the stage tag. The caption row joins its captions with " · ".

### The error chart (question 11)

- Heading "Error against the analytic price" with the Q badge (rule 4); x as the price chart; y log
  "Absolute error" over the decades from `ErrorFloor = 1e-12` (Q-003's absolute tolerance, fixed) up to
  the decade above the largest drawn value; decade ticks (`decades()` in the module).
- Node errors as dots (the same subset); the interpolated error as a 1px line (gaps where undefined);
  the Monte Carlo **standard error** (not 1.96·SE; doc 05) as diamonds, legend "Monte Carlo standard
  error (diamonds)", so grid and statistical error stay apart by marker and legend (FIN-05). The
  accuracy window `[0.7 S0, 1.4 S0]` a light band labelled "accuracy window". Values at or below the
  floor (counted as `<= 1e-12`, as [18]) sit on it; caption "{n} grid errors below 10⁻¹² drawn at
  10⁻¹²", singular "1 grid error below 10⁻¹² drawn at 10⁻¹²", only when n > 0.

### The integrand chart (question 12)

- Heading "Integrand at K* = {K}" with the Q badge (rule 4); x "Frequency v" over `[0, IntegrandXMax]`,
  `IntegrandXMax = 1.1 x min(N eta, DecayPoint)` *(Q-039)*; y "Re[e^{−ivk} ψ(v)]" over the data's range
  with DEC-73's headroom and 0 included.
- `IntegrandAt(v, K*)` at 481 even points as a 1.5px line; the quadrature nodes `v_j` inside the axis
  as dots when at most 400 (so a coarse eta shows); the truncation point `N eta` as a 1.5px `warning`
  vertical line labelled "N·η"; when `N eta` is beyond the axis (bit 2) an end label "N·η = {value} →".

### The panel (question 13)

In definition order, with Q-039's ranges (rate and σ in percent) and the labels in the copy (*Panel*):
S0 step 1; rate step 0.1 and σ step 1, both shown in percent and stored as fractions in the link
(DEC-366; the panel's percent-to-fraction step gives canonical link decimals, LAB09's mechanism); T step
0.05 (the four as Q-035's controls, checked at the start gate, with T's minimum 0.05); N a ladder 64,
128, ..., 65 536 (n 6..16); η step 0.01; a step 0.1; quadrature and interpolation segmented; paths a
ladder 1 000, 2 000, 5 000, 10 000, 20 000, 50 000, 100 000, 200 000; K\* showing and accepting the
multiple, 0.50..2.00 step 0.01 page 0.1, with the price beside it (the field shows the URL's value).
`LabWorkWarning` under paths and under Grid size when above their levels.

### Plain C# types in Quant.Web (unit-tested)

`Lab12Session` and `Lab12StageFrame` per the contract above; `Lab12Controls` the control table over
`LabControlTable`; `Lab12LinkNotices` as `Lab08LinkNotices`; and:

| Type | Shape |
|---|---|
| `Lab12ChartModel` | reuses its packed buffers; `AxesFor(parameters)`, `From`/`Reusable`/`Copy`/`Update(snapshot, parameters, Lab12Axes, bool compact = false)`: the node subset, analytic curve and interpolated error, Monte Carlo marks (half width and SE), integrand and quadrature nodes, counters, flags, `NotComputed` (NoData), `Pack`/`Unpack` into v14 kind 14; one C# projection helper the SVG stand-in shares |
| `Lab12ReadoutRoll` | the readouts with DEC-45 marks; `PhoneStrip` |

### Behaviour rules

1. **Fill** (R2; tech-lead). `policy.Plan(..., itemsPerUnit: 1)`, `FillPolicy` unchanged. A model drag
   (s0, rate, sigma, maturity) re-folds the Monte Carlo from the stored normals, at most
   `PreviewItemsPerFrame` per frame; above that the Monte Carlo marks are provisional (bit 1, stage
   tag); the strip, curve, errors and integrand are exact every frame. The release is AfterMove and
   refills at the refill cap, as `Lab10Session`. A seed or paths change fills the Monte Carlo under the
   Hold view (DEC-46), then transitions; bit 1 is set only for a model drag. A damping, structure or
   view change fills nothing (`Ready` unchanged), so its frame is final; its cost is the strip inside
   `Snapshot`.
2. **Before live** (DEC-54): fill completely only when `paths <= WorkWarningLevel`; above it the strip,
   the analytic curve, the errors and the integrand (all deterministic) and no Monte Carlo marks (flag
   bit 0, `LabText.AboveLevelCaption`), the Monte Carlo readouts "—" with the reason. Tested by
   `NotComputed_HasNoMonteCarlo`, `Readouts_AboveLevelPrerender_DashWithReasonDeterministicShown` and
   `Open_AboveLevel_DoesNotFillSynchronously`; the above-level host test moves to Q-043 when it sets
   the level.
3. **Axes**: x and the price y from parameters only (`AxesFor`); the error y and the integrand y follow
   the data (DEC-73). A model drag holds `AxesFor`'s ranges; on release a moved axis morphs; a structure
   change cross-fades; under reduced motion every change jumps (`LabStageFrame`; tested by
   `Lab01StageFrameTests.Step_ReducedMotion_DrawsWithoutTransition`). Strikes are always taken from the
   current parameters' window [0.5 S0, 2 S0] (the 241 curve strikes, the nodes, K\* =
   IntegrandMoneyness x Spot, the integrand range); the plot is drawn in the held `Lab12Axes` and
   clipped to the plot rect; x overflow is clipped, not counted (tech-lead).
4. **Badge** (FIN-03, question 8): the Q badge sits in the shared-model line (the stage's heading) and
   in the headings of the error chart, the integrand chart and the readouts block; the grid facts and
   Q-043's timings carry none (they do not depend on a measure).
5. **Catalogue and shell** (DEC-239, hero question 15): `LabCatalogue.Built` gains LAB12
   after LAB11 in `LabGroup.QuantitativeFinance`, hero query `v=1&s=3f9a01c2&paths=1000` (the card draws
   no Monte Carlo); About's *Available now* gains "Carr–Madan and FFT pricing"; `AboutText.Next` becomes
   "a Portfolio Lab for exploring long-term portfolios."; `AfterThatLabel`, `AfterThat` and their row in
   `About.razor` are removed; `LabPreview` gains `case Lab12.Id`; `Featured` and the hero unchanged.
6. **Determinism**: at three states, browser against desktop .NET: node, interpolated and Monte Carlo
   prices in the strike window within 1e-9 relative; error readouts within 1e-9 x S0 absolute; values
   below 1e-12 x S0 not compared.
7. **Methodology** (DEC-34): the paragraphs in the copy's *Methodology copy*.

## Domain

No aggregate, persistence or migration, and no LabEngine change: the levels keep Q-039's starting
values until Q-043 sets them; host tests take levels from the constants, never literals (rule 2).

## Acceptance

One line per test class; "as LAB08's:" names tests LAB08 has under the same name (`Lab08` -> `Lab12`), "new:"
starts the LAB12-only ones.

```
Kmg.Lumini.Quant.Web.UnitTests
StageLayoutTests (Labs/): Version_IsFourteen (on main today Version_IsTwelve, 13 after Q-038), Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices (covers kind 14)
Lab01..Lab09, Lab10Price/MonteCarlo/Hedge ChartModelTests, Lab10StageFrameTests, Lab11 (after Q-038): every test asserting layout[StageLayout.VersionIndex] asserts 14
Lab12ControlsTests: ControlSpec_EveryLab12Parameter_HasOne, Sliders_HaveTheDecidedStepsPagesAndUnits, Ladder_GridSizeIsPowersOfTwoFrom64To65536, Ladder_PathsHoldsDefaultAndCuratedValues (1 000, 50 000, 200 000), QuadratureAndInterpolation_AreSegmented, IntegrandStrike_ShowsMultipleAndPrice, RateAndVolatility_ShowPercentAndStoreFractions
Lab12SessionTests: as LAB08's: FromLink_OpensParsedState, FromLink_InvalidKey_OpensDefaultWithNotice, Open_AtOrBelowLevel_FillsSynchronously, Open_AboveLevel_DoesNotFillSynchronously (injected level), ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved, TypedValue_OutOfRange_IsRefusedKeepingLastValid, ShareUrl_IsAbsoluteLab12Link, ComputationError_SetsFailedAndKeepsLastSnapshot; new: HasProgress_IsFalse, Open_EveryReachableState_SizeAgreesAndHasNoProgress, ModelDrag_RefoldsMonteCarloWithinPreviewCapAndHoldsTheAxes, DampingOrStructureChange_FillsNothing, StructureChange_CrossFades, SeedOrPathsChange_FillsUnderHoldThenCrossFadesMonteCarloOnly, IntegrandStrikeDrag_IsContinuousWithoutTransition, Preset_SetsTheFourModelValuesKeepsTheRest, TryThis_SetsTheListedValuesAndKeepsTheSeed, WorkWarningAndGridWarning_AboveTheirLevels_AreShown (injected levels), GridWarning_NeverGatesFillBeforeLive, Reopen_KeepsBothInjectedLevels, CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutT, ItemsPerUnit_IsOne, Caps_AreTheDecidedValues, TypedValue_RatePercent_IsReadInDisplayUnitsAndRefusedInPercent
Lab12StageFrameTests: Step_PassesOneItemPerPath, Reopen_WarmModelHandOver_DrawsWithoutRebuild, Step_ModelDrag_BuildsWithTheHeldAxes, Step_ModelDrag_AbovePreviewCap_DrawsProvisionalMonteCarlo, Step_ModelDragRelease_DrawsWithMorph, Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph
Lab12ChartModelTests: Axes_StrikeWindowAndPriceMaxFromParameters, Update_HeldAxesWiderThanWindow_SamplesTheCurrentWindowWithoutThrowing, Nodes_AllWhenAtMost241_ElseStrideSubsetThroughTheMoney, Nodes_OffChart_AreCountedAndFlagged, Nodes_RoundingNegativeNearZero_AreDrawnAtZeroNotCounted, Curve_IsAnalyticAndInterpolatedErrorAt241Strikes, Curve_UndefinedInterpolation_IsAGap, MonteCarlo_SevenMarksWithHalfWidthsAndStandardErrors_NoneUnderNoData, MonteCarlo_Provisional_SetsFlag, Errors_LogRangeFromFloorToDecadeAboveLargest, Errors_MonteCarloIsStandardErrorNotHalfWidth, Errors_AtOrBelowFloor_CountedForCaptionWithSingular, Integrand_AxisIsElevenTenthsOfMinOfTruncationAndDecay, Integrand_YRangeIncludesZeroWithHeadroom, Integrand_QuadratureNodesOnlyWhenAtMost400, Integrand_TruncationBeyondAxis_SetsFlag, KStar_IsPackedInGeometry, Pack_GridExponentAndFrequencyStepInLayout, Nodes_StrideSubsetNeverExceeds241, SeedChange_ChangesOnlyMonteCarloEntries, Caption_JoinsWithMiddleDot, NotComputed_HasNoMonteCarlo, Compact_DrawsCurveAndNodesOnly, Svg_ProjectsAsTheModule, Pack_RoundTripsThroughLayoutV14KindFourier, Pack_FlagsCarryEveryBit, Pack_ReusedBuffers_AllocateNothingPerFrame
Lab12ReadoutRollTests: Readouts_AreNodeAndInterpolatedErrorsKStarAndMonteCarloAtMoney, Readouts_ErrorBelowOneEMinusTwelve_ShowsLessThanFloor, Readouts_MonteCarloUndefinedBeforeFill_WithReason, Readouts_AboveLevelPrerender_DashWithReasonDeterministicShown, PhoneStrip_IsNodeErrorKStarAndMonteCarlo
Lab12LinkNoticesTests: RejectedKeys_NameTheirLabels
Lab12TextTests: Explanation_StatesTheMomentConditionAndAPositive, Explanation_CallsFftAMethodNotAModel, Undefined_ReasonsAreVerbatim, TryThisAndPresets_AreVerbatim, Summary_DefaultAndAboveLevelVariants, Paper_IsYearNoteCitationAndUrl, SharedModelLine_YearSingularAtOneAndPercentValues
MethodologyTextTests: Lab12_StreamsAndFourierPricing_AreVerbatim
ChartTitleWidthsTests: the y-title lists carry the LAB12 titles
LabCatalogueTests: Built_HasLab01ToLab12InOrder, Lab12_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion, Featured_IsStillLab01ToLab03
AboutTextTests: Next_IsThePortfolioLabAndThereIsNoAfterThat

Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests (Lab12): as LAB08's: Get_Lab12_PrerendersTheIslandAsWebAssemblyComponent, Get_Lab12_PrerendersControlsDisabled, Get_Lab12_WithQuery_PrerendersThatState, Get_Lab12_InvalidQuery_PrerendersTheNotice, Get_Lab12_HasNoscriptNotice, Get_Lab12_CarriesNonceNoindexAndNoSetCookie, Get_Labs_Lab12CardPreview_SvgIsAtMost128KB; new: Get_Lab12_RendersTitlePaperExplanationAndFormulasOnTheServer, Get_Lab12_PaperLinkIsTheDoiWithoutScript, Get_Lab12_SharedModelLineCarriesTheQBadge, Get_Lab12_ErrorIntegrandAndReadoutHeadingsCarryTheQBadge, Get_Lab12_HasNoPlaybackBarOrPlaybackShortcuts, Get_Lab12_PrerendersPriceErrorAndIntegrandCharts, Get_Lab12_PrerendersGridFactsNextToTheComparison, Get_Lab12_Defaults_SvgIsAtMost512KB, Get_Labs_ListsLab12CardInQuantitativeFinance, Get_AnyPage_LabsMenuListsLab12UnderQuantitativeFinance, Get_About_ListsEveryBuiltLabUnderNowAndNextIsThePortfolioLab, Get_Home_FeaturesThreeLabsWithoutLab12AndHeroStaysLab01, Get_Methodology_HasLab12StreamsAndFourierPricing
```

**Test sizes** (08): defaults or n <= 12 and paths <= 50 000, except the stride test at n 16.

**Manual verification**, recorded by the review round:

1. **Browsers** - Chromium, enforced CSP: no console error; the three charts, the K\* marker, the
   node subset caption at n 16, nodes off the chart at `try-coarse-frequency`, the error floor at
   `try-trapezoid`, the truncation marker inside and beyond the axis; the integrand at sigma 0 and at
   kstar 2 (about 4 points per oscillation; the coarseness recorded as a known limitation); no
   playback bar; the small pair at 320, 375, 767, 768, 1200 and 1440 px; both themes, reduced motion;
   the paper header; the card, About, the menu.
2. **Determinism** - rule 6 at the defaults, `try-coarse-grid` and (n 16, paths 200 000).

## Architecture docs at merge

- `quant/labs/lab12-carr-madan-and-fft-pricing.md` (Q-039 creates it): *Page* (page and island,
  shared-model line, the three charts, panel, the `gridWarningExponent` seam), *Manual browser checks*, host cases.
- `quant/lab-framework.md`, *The layout table*: layout v14 and a *The Fourier kind's table* heading.
- `quant/frontend.md`, *Methodology and About*: About's *Next* the Portfolio Lab, no *After that*.
- `01-Solution-Structure.md`: `Labs/Lab12CarrMadanAndFftPricing/` in Quant.Web.
- Doc 05: the pointer line to the copy; doc 01's roadmap view unchanged (DEC-34).
- `quant/status.md`, *Not yet implemented*: "LAB12's work levels are Q-039's unmeasured starting levels;
  timings readouts, performance gates and N\* follow in Q-043."

## Plan

Quant.Web inside out, as Q-038: the stage layout and the plain types first, then the session and the chart
model, then the island, the page and the listing. No `*.Sdk`, no endpoint, no migration, no LabEngine
change; no published SDK contract changes. **Order**: every task assumes Q-039's LabEngine types (`Lab12`,
`Lab12Parameters`, `Lab12Theory`, `Lab12Snapshot` with its `Strip`, `Lab12Run`, the presets and Try this)
and Q-038's layout v13 / kind 13 are on `main`; no code lands before both merge.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-039 and Q-038 merge, rebase
  onto `main`; re-check every member marked *(Q-039)* or *(Q-038)* against the merged code (`Lab12.Slug`,
  `Lab12.WorkWarningLevel`, `Lab12.GridWarningExponent`, `Lab12Theory.CallPrice`, `McStrikes`, `DecayPoint`,
  `IntegrandAt`, the strip's nodes, prices and errors, `ErrorFloor`, the Q-035 controls with T's minimum
  0.05, and the LAB11 chart-model tests' version assertions); read `StageLayout.Version` and the highest
  `Kind*` (12 and 12 at planning, 13 and 13 expected after Q-038) and take the next free pair (renumbering
  clause: a taken pair moves task 1's literals and `Version_IsFourteen`'s name in a spec amendment); fix any
  drift in a spec commit before wave 1.
  *Result (2026-10-26, main 4faa1db1):* passed - `StageLayout.Version` 13, highest kind 13
  (`KindLocalVolatility`), so v14 / kind 14 stand; every *(Q-039)* / *(Q-038)* member is on main (`Lab12Strip`
  exposes `FirstWindowNode`, `LastWindowNode`, `TryNodePrice`, `MaxNodeError`, `MaxInterpolatedError`,
  `PriceAt`, `IntegrandAt`, `LogStrike`, `Strike`; `Lab12Run.Unfilled(Lab12Parameters, Seed)`); `ErrorFloor`
  is this page's constant. No drift.
- **One-way doors**: the public path `/labs/carr-madan-and-fft-pricing` and LAB12's listing in the
  catalogue, the Labs menu and About (task 5).
- **Review round, not a task**: determinism (rule 6) and the browser checks (*Manual verification*); the
  timings, perf cases, N\* and the levels' values are Q-043's.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js` and the version assertions of the
  LAB01-LAB11 tests in task 1 only; `StageLayoutTests.cs` in tasks 1 and 4; `Lab12Text.cs`, `Formulas.cs`,
  `MethodologyText.cs`, `ChartTitleWidths.cs`, `Lab12Controls.cs` and `ILab12Computation.cs` in task 2 only;
  `Lab12ChartModel.cs` and its test file are created by task 2 (`Lab12Axes` and `AxesFor` only, which the
  session holds) and completed by task 4; `Lab12Session.cs` and `Lab12ReadoutRoll.cs` in task 3 only;
  `LabCatalogue.cs`, `LabPreview.razor`, `AboutText.cs`, Quant.Bff (`About.razor` included), every
  `QuantBffHostTests.*.cs` and `ui-check/check.mjs` in task 5 only (task 5 may trim `Lab12StageSvg.razor` if
  a host size budget fails).
- **Test sizes** (08): defaults or n <= 12 and paths <= 50 000, the stride test at n 16; no 1M runs. A task
  runs `Kmg.Lumini.Quant.Web.UnitTests` (and `Kmg.Lumini.Quant.Bff.IntegrationTests` when it touches
  Quant.Bff) while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2 - Wave 2: 3, 4 - Wave 3: 5.

- [x] 1. Layout v14 and the Fourier kind: `StageLayout` (version 14, `KindFourier`, kind 14's indices and
  flags, `FourierGeometryHeaderLength`, `FourierIntegrandPointCount`), `lab-stage/core.js` (`Version`,
  `KindFourier`), the new `lab-stage/kinds/fourier.js` (`sameShape`, `between`, `measure` with the caption
  row and `measureSmallPair`, compact mode, `draw` with K\* marker, nodes and off-chart triangles, curve
  gaps, Monte Carlo diamonds and bars, the log error chart with floor and accuracy band, the integrand
  with quadrature dots and the N·η line or end label, `yTitles`) and its registration in `lab-stage.js`;
  the version assertions of the LAB01-LAB11 tests move to 14. Tests: `Version_IsFourteen`, the changed
  `Lab01ChartModelTests` .. `Lab09ChartModelTests`, `Lab10PriceChartModelTests`,
  `Lab10MonteCarloChartModelTests`, `Lab10HedgeChartModelTests`, `Lab10StageFrameTests` and the LAB11
  tests. - Depends on: none
- [x] 2. Text, plain types and the axes: `Lab12Text` (the whole copy file, the chart titles and y-title
  constants, the shared-model line, `Paper`, `RejectedKeyLabel`), `Formulas.Lab12*`, `MethodologyText`'s
  `StreamsLab12` and `FourierPricing`, `ChartTitleWidths` entries, `Lab12Controls`, `Lab12LinkNotices`,
  `ILab12Computation`, `Lab12RunComputation`, `Lab12Result`, and `Lab12ChartModel.cs` with only
  `Lab12Axes` and `AxesFor`. Tests: every `Lab12ControlsTests`, `Lab12LinkNoticesTests` and
  `Lab12TextTests` name, `Lab12_StreamsAndFourierPricing_AreVerbatim`, the changed `ChartTitleWidthsTests`,
  `Axes_StrikeWindowAndPriceMaxFromParameters`, `Integrand_AxisIsElevenTenthsOfMinOfTruncationAndDecay`.
  - Depends on: none
- [x] 3. `Lab12Session` (caps, the two-level `Open`/`FromLink` kept on reopen, `GridWarning`, the hooks
  table, held axes at a model drag and the morph at its release, the Monte Carlo re-fold within the preview
  cap, transitions, presets and Try this, the percent hooks) with `Lab12ReadoutRoll` (readouts, the floor
  and undefined reasons, the above-level dash, `PhoneStrip`). Tests: every `Lab12SessionTests` and
  `Lab12ReadoutRollTests` name. - Depends on: 2
- [x] 4. `Lab12ChartModel` completed (reusable buffers, node subset and stride, off-chart and near-zero
  nodes, analytic curve and interpolated error at 241 strikes, Monte Carlo marks with half width and SE,
  log error range and floor count, integrand y range and quadrature nodes, flags, captions,
  `NotComputed`, compact mode, `Pack`/`Unpack` into v14 kind 14, the projection helper) and
  `Lab12StageSvg.razor` (kind 14 through that helper). Tests: every `Lab12ChartModelTests` name not in
  task 2, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices` (kind 14 added). - Depends on: 1, 2
- [x] 5. The island, the page and the listing: `Lab12StageFrame` (`FillPolicy` with the caps, one item per
  unit, held axes, warm-model hand-over), `Lab12Lab` (shared-model line with the Q badge, no playback bar
  or shortcuts), `Lab12Panel`, `Lab12Stage`, `Lab12Readouts`, `Lab12GridFacts`, `Lab12TheoryBlock`,
  `Lab12WhatYouSee`, `Lab12StageLegend`, `Lab12Preview`; Quant.Bff `CarrMadanAndFftPricing.razor` and the
  LAB12 paragraphs in `Methodology.razor`; `LabCatalogue` (LAB12 after LAB11, hero query), `LabPreview`
  (`case Lab12.Id`), the Labs menu, `AboutText` (*Available now*, *Next*, `AfterThatLabel` and `AfterThat`
  removed with their `About.razor` row); `ui-check/check.mjs` `PAGES` gains lab12. **One-way doors: the
  public path and the listing.** Tests: every `Lab12StageFrameTests`, `LabCatalogueTests` and
  `AboutTextTests` name and every `QuantBffHostTests` name of *Acceptance*. - Depends on: 3, 4

## Review

review=none (owner's default): `security-reviewer` (selected by browser JavaScript and Quant.Bff) PASS, no
finding. The review-round browser checks and determinism (perf is spec Q-043's) ran as a measurement agent
at b8c746ab (round 1) and dc41950c (round 2).

| ID | Sev | Where | Problem | Disposition |
|---|---|---|---|---|
| V-1 | minor | values the spec left to the implementer | page steps, N display, citation, summary slot, singular caption, Monte Carlo label, decade ticks, caption rows, colours, compact triangles | product-owner DEC-376 (copy file, last section); integrand dashed and citation reused from About applied in task 5 |
| V-2 | minor | Grid size field | typed N read as the exponent (4096 refused) | fixed in task 5: optional `ControlSpec.DisplayLadder` (shared, opt-in) |
| D1 | major | `Lab12Readouts.razor` K\* group | sideways scroll 15 px at 1200-1440 | fixed f316fcfb (stacked) |
| D2 | major | integrand after a sigma/maturity drag | curve stretched against the quadrature dots: `fourier.js`'s release morph lerped samples by index across different x ranges | fixed 58272cec (resample); test `Integrand_HeldAxes_CurveAndQuadratureShareTheVScale` |
| D3 | minor | subset caption and summary | said 241 while the canvas drew the real count (eta 1: 225 of 903) | product-owner DEC-377; fixed dc41950c (r1-c) |
| D4 | minor | price chart canvas | caption rows overlapping the top tick label | fixed 58272cec |
| D5 | minor | integrand at 320 px, script off | y title off the plot | fixed (r1-c): small plots at least 8rem (`measureSmallPair` gains an optional minimum, default 0) |
| D6 | minor | SVG small charts | marks at ~40 % size | fixed (r1-c): px overlay |
| D7 | minor | `LabSlider` field, pre-existing | typing an unchanged value leaves the field ungrouped ('4096') | shared behaviour, not this change; follow-up (`docs/Architecture/quant/status.md`) |
| D8 | minor | Monte Carlo readouts at 1200-1920 | readout group overlap | fixed (r1-c): stacked |
| T-1 | minor | Try this | kept earlier Try this values (try-trapezoid after try-coarse-frequency showed error 114 under 'The simpler rule wins here') | product-owner DEC-377: each Try this sets the standard model values and the error-source defaults, then its one value; fixed de9db55b (`Lab12.cs`, refines Q-039 question 10) |

Results (round 2) passed: ui-check lab12 98/98; no sideways scroll at 320-1920 px in both themes;
the integrand dots within 0.11 px of the curve over every drag and release frame; 0 caption/tick
overlaps in 32 cases; the eta 1 caption identical on canvas and prerender. Determinism (rule 6) passed in
round 1: prerender, WASM and reload string-identical at the defaults, try-coarse-grid, try-few-paths and
n 16 with 200 000 paths. No console error or CSP violation. Observations, not defects: at the defaults the
225 dots hide the dashed analytic curve almost entirely; the error axis's decade ticks are uneven at some
widths (DS-20 end label plus a 3-decade step); `test/Quant/perf/README.md` should say a fresh worktree
needs `dotnet build -c Release` before the publish (app.css 404 otherwise).

## Open questions

1. Split, numbering, merge order? v14 kind 14 after Q-038's 13, code after Q-039, renumbering clause - tech-lead (DEC-236); Q-043 split by the 28 KB limit - main agent (owner, 2026-10-23).
2. Title, path, paper link? As in *Page and island* - product-owner (DEC-237, DEC-238).
3. Catalogue and About? LAB12 after LAB11, *Next* the Portfolio Lab, no *After that* - product-owner (DEC-239).
4. Badge? Q, from Q-042: risk-neutral pricing - product-owner.
5. Playback? None, Q-032's no-progress mode - tech-lead.
6. Timings, where and how? Q-043 (its question 2).
7. Performance stance? Q-043 (its question 3).
8. Shared-model line and badges? Call price and model, rate and σ in %; Q on every measure-dependent heading - product-owner (FIN-05, FIN-03).
9. Layout v14 kind 14? As tabled - tech-lead.
10. Copy? The copy file, facts checked, C3-C7 corrected - product-owner.
11. Error chart? Floor fixed at 1e-12, Monte Carlo as its SE - product-owner (Q-003, doc 05).
12. Integrand chart? As drafted - product-owner default; axis always finite - tech-lead.
13. Panel? K\* as a multiple with its price; rate and σ in percent, stored as fractions (DEC-366) - product-owner.
14. Timings, what counts? Q-043 (its question 4).
15. Card? Hero `paths=1000`, 15 min - product-owner (LAB07/LAB08 precedent).
16. Methodology? `StreamsLab12` and `FourierPricing` as in the copy - product-owner.
17. Caps? Hold and refill 50 000, preview 10 000 - tech-lead: a LAB12 item is a re-fold of seven payoffs, measured by Q-043 (its question 5).
18. Defects found at review? Applied - tech-lead.
19. Listed on merge with Q-039's starting levels (200 000 paths, n 16) as provisional; Q-043 sets them, as LAB08 (DEC-232) - product-owner.
20. Review fixes 2026-10-26 (fill model and stage module, tech-lead; percent hooks, tests and budget, spec-reviewer; defaults: paths cross-fade, GridWarning line only, tweens, off-chart tolerance, shared-model line, integrand at sigma 0 - tech-lead).

Open: none.
