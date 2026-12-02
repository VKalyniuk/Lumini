# Q-031 - The LAB09 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab09.WorkWarningLevel`'s value only), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab09-sharpe-and-the-capm.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/01-Solution-Structure.md
- **Copy:** [Q-031-lab09-page.copy.md](Q-031-lab09-page.copy.md) - every page text quoted below lives there

Tier 2: it publishes a public path (`/labs/sharpe-and-the-capm`, DEC-237), adds a chart kind to the stage module's
layout table (version 10), and sets LAB09's performance acceptance (Q-030 R1).

The second spec of the LAB09 pair (DEC-236). Q-030 has merged. Its code starts after **Q-044**
(`DisplayScale`) merged, behind a **start gate** (*Plan*).

## Problem

Q-030 specifies LAB09's engine and link and leaves R1-R5 on this page (*Requirements on Q-031*). Nothing shows
LAB09. Quant.Web has per-lab sets for LAB01-LAB08 and nine chart kinds (layout version 9, `StageLayout.cs:257`):
none draws a scatter of paired returns with two regression lines, a stacked variance bar pair, or a line of expected
return against beta with estimated points.

## Outcome

- `/labs/sharpe-and-the-capm` is a page in `BachelierAndBrownianMotion.razor`'s shape on Q-019's base types: the
  scatter as the stage, the risk decomposition and the Security Market Line side by side under it, the panel,
  readouts, playback, Try this, presets, Share and Copy, and the paper header (Sharpe 1964).
- Playback adds one period at a time at 6 periods/s (1x); the newest point is highlighted, the OLS line, the
  decomposition and the SML points follow the current prefix. A model drag over a complete run draws nothing new
  from the engine (R2): every frame re-reads the transformed points and an O(1) snapshot over held axes, and the
  axes morph on release. `raw` moves points and lines, never a readout (R4).
- LAB09 joins the catalogue, the Labs menu and About (rule 6). Measured at x6 by Q-012's method, LAB09 meets the
  gates in *Acceptance*; `Lab09.WorkWarningLevel` is confirmed or set to N\*.

## Out of scope

- **The engine** (Q-030) and the base types (Q-019): a missing member is a finding, an amendment there.
- **A generic island, panel, readouts or chart model** (Q-019 DEC-111): LAB09 copies LAB08's Razor set.
- **A P/Q badge** (question 2); the `measure-p`/`measure-q` tokens come with Q-042.
- **Per-point tooltips**, a choice of highlighted point, log axes: none (DEC-86's rule).
- **A compute worker or AOT** (DEC-180's parked levers); performance optimisation beyond the gates.
- Any change to LAB01-LAB08's pages beyond the catalogue, menu, About and the layout version bump.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage module's layout
version 10, and the plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/SharpeAndTheCapm.razor`, `@page "/labs/sharpe-and-the-capm"` (`Lab09.Slug`), in `BachelierAndBrownianMotion.razor`'s shape over `Lab09Text`, the island's second root `LabPaper`
  with `Lab09Text.Paper` (`Language` null). **One-way door: the public path.**
- The island `Labs/Lab09SharpeAndTheCapm/Lab09Lab.razor` and its set, copies of LAB08's: `Lab09Panel`, `Lab09Stage`,
  `Lab09StageLegend`, `Lab09Readouts`, `Lab09TheoryBlock`, `Lab09WhatYouSee`, `Lab09StageSvg`, `Lab09Preview`; and
  `ILab09Computation`, `Lab09RunComputation`, `Lab09Result`, `Lab09Session`, `Lab09StageFrame`, `Lab09ChartModel`,
  `Lab09Controls`, `Lab09LinkNotices`, `Lab09ReadoutRoll`. Text in `Text/Lab09Text` and `Formulas.Lab09*`;
  `Lab09Text` holds the five y titles (scatter and SML each excess and raw, the decomposition; copy *Charts*), each
  with a `ChartTitleWidths` entry (measured by
  ui-check, whose `PAGES` gains `{ id: 'lab09', path: '/labs/sharpe-and-the-capm', ... }`).

### The per-lab contract (Q-019 DEC-113)

- `ILab09Computation : ILabComputation<Lab09Parameters, Lab09Snapshot>` plus `double MarketExcess(int period)` and
  `double AssetExcess(int period)` and nothing else (R3). `Lab09RunComputation` over one `Lab09Run`,
  created with `Unfilled` on the first `Retarget`.
- `public sealed record Lab09Result(Lab09Snapshot Snapshot, Lab09Parameters Parameters)`.
- `public sealed class Lab09Session : LabSession<Lab09Parameters, Lab09Snapshot, Lab09Result, ILab09Computation>` as
  `Lab08Session`, except the const `PeriodsPerSecond = 6` (for `StepsPerSecond`). No product stop.
- Hooks as `Lab08Session`'s with LAB09's types (`Lab09Parameters.From`, `Lab09LinkNotices.For`, `Lab09Result`,
  `Lab09ChartModel.AxesFor`, `Lab09Text.ParameterSymbol`), except:

  | Hook | LAB09 |
  |---|---|
  | `SizeOf` | n |
  | `UnitsPerSecond` | 6 |
  | `ItemsPerUnit` | 1 (R2) |
  | `WorkTotal` | n |
  | `TransitionBetween` | seed cross-fades (the base); a model value morphs; `n` grows; `raw` morphs (a translation by `R_f` over raw-independent axes; question 6); a drag asks for none |
  | `IsContinuous` | default: the six model sliders continuous; `n` held |

  `public readonly record struct Lab09Axes(double XMin, double XMax, double YMin, double YMax, double
  SmlXMin, double SmlXMax, double SmlYMin, double SmlYMax)`: the scatter's and the SML's ranges, held
  together.
- `Lab09StageFrame : LabStageFrame<Lab09Session, Lab09Parameters, Lab09Result, Lab09ChartModel>` as
  `Lab08StageFrame` (`new FillPolicy(PreviewItemsPerFrame, HoldItemsPerFrame, RefillItemsPerFrame)`;
  `BuildModel(shown)` uses `Session.HeldAxes ?? AxesFor(shown.Parameters)`, and the model is built only in a frame
  that takes `Shown`, when the run is at the shown inputs - `Lab08StageFrame`'s held-view invariant).

### Stage module: layout v10 and the CAPM kind

- In one commit: `StageLayout.Version` = 10 and `StageLayout.KindCapm = 9` in C#; `Layout.Version: 10` and
  `KindCapm = 9` in `lab-stage/core.js`; a new kind module `wwwroot/js/lab-stage/kinds/capm.js` (`export default {
  kinds: [KindCapm], sameShape, between, measure, draw }`, importing only `../core.js`, its layout constants and flags
  its own, `brownian.js`'s shape), imported and registered in `lab-stage.js`; core gains no kind branch (Q-041). The
  shared header and kinds 0-8 unchanged; the version literals in the LAB01-LAB08 chart-model tests move to 10.
  Renumbering clause as Q-022's: if version 10 or kind 9 is taken at the start gate, the next free pair in a spec
  amendment.
- **Points are packed transformed** (question 13; kind 9 is the exception to DEC-217's module transform):
  `Lab09ChartModel` packs `(x_t, y_t)` (plus `R_f` each when `raw` is on) for `t < Prefix` from the two accessors,
  at most 2 000 pairs, O(1) reads, into reused buffers; no module-side transform.
- Kind 9's Int32 entries (question 13; they avoid the shared header [0], [1], [6], [10], [11]):

  | Index | Entry |
  |---|---|
  | [2] | PointCount P (= Prefix; 0 under NoData) |
  | [3] | n |
  | [4] | PointsOutside (points beyond the held scatter axes) |
  | [5] | Flags: bit 0 NoData, bit 1 Raw, bit 2 OlsLine (Beta and Alpha defined), bit 3 HasCaption (DEC-54), bit 4 SmlEstimates (SML betas defined) |
  | [7] | PointsOffset (= `CapmGeometryHeaderLength`, 16; 2P: x, y) |
  | [8] | DecompositionOffset (= 16 + 2P; 4: theory systematic, theory idiosyncratic, sample systematic, sample idiosyncratic; NaN undefined) |
  | [9] | SmlOffset (= DecompositionOffset + 4; 6 x 3: true beta, estimated beta, mean excess return - the five SML assets in `SmlBetas` order, then the studied asset; NaN undefined) |
  | [12] | SmallPlotHeight (400; 0 in compact mode, as LAB07 and LAB08) |
  | [13] | SmlOutside (SML points beyond the held SML axes) |

- Geometry header (Float64, `CapmGeometryHeaderLength = 16`): [0] XMin, [1] XMax, [2] YMin, [3] YMax (the scatter,
  held during a drag); [4] true intercept (`alpha`, or `RawIntercept` when raw), [5] true slope `beta`;
  [6] OLS intercept (`Alpha`, plus `R_f (1 - Beta)` when raw), [7] OLS slope `Beta` (NaN when undefined); [8]
  DecompositionYMax; [9] SmlXMin, [10] SmlXMax, [11] SmlYMin, [12] SmlYMax; [13] SML line slope `m_x`; [14]
  `SmlShift`, the SML's vertical shift - `R_f` when raw, else 0 (the module draws the line `E = SmlShift + beta m_x`
  and adds it to the SML points and theory ticks; question 6; the scatter's points and lines are already shifted in
  C#); [15] `RiskFree` = R_f; a line spans [XMin + SmlShift, XMax - RiskFree + SmlShift].
- The kind's `measure`: the scatter as the main plot at the other kinds' 2:1 height with one always-reserved caption
  row (question 5), then the small pair below it (decomposition left, SML right), side by side from 768 px, stacked
  below.
- **Compact (card) mode** draws the scatter and both lines only (as DEC-147).
- **Tweens**: the kind's `sameShape` - same P for a morph; a grow lets P differ - and `between` lerps the header,
  the points both frames hold, the decomposition and the SML values (as `brownian.js`); flags and counters are the
  target's.

### The scatter (question 10)

- x over `Lab09Theory.MarketRange`, y over `AssetRange`, each upper end + `R_f`, whether `raw` is on or off: the
  axes hold both states, so toggling `raw` translates dots and lines by `R_f` (UX-12 morph) and never rescales
  (DS-18, DEC-198); each line spans its own state's market range. Ranges stated under DS-18's clause (question 19).
  When the asset's variance is 0 (beta 0, s_eps 0; R5) y is `AssetMean` +- q s_x. Titles in the copy; ticks in
  percent. The axes come from the model values only, so they never move with progress (DS-19).
- Points: the first `P` periods, 3px empirical at reduced alpha; the newest (period `P - 1`) in the highlight role,
  5px. A point beyond the axes is not drawn, never clamped, and is counted in the caption when c > 0. **Caption
  row**: the outside count; the DEC-54 caption; several join with " · ".
- Lines (own state's range): the true line `alpha + beta x` dashed theory; the OLS line `Alpha + Beta x` solid
  empirical 2px, drawn only under flag bit 2.
- **SVG stand-in** (question 15): the circles inside one `<g>` carrying the class and opacity, each `<circle>`
  holding only cx, cy and r in whole viewBox units (Q-029's rounding rule); the two lines with two decimals; gates
  256 KB at `n=2000&t=2000` and 128 KB for the card (every card's gate, LAB07's 2 000 dots included).

### The risk decomposition (question 5)

- Two stacked bars, theory and sample: systematic (`beta² s_x²`, sample `SystematicVariance`) at the bottom in the
  stage's data role, idiosyncratic (`s_eps²`, sample `IdiosyncraticVariance`) above in a lighter fill; y from 0 to
  `1.1 x max(theory total, sample total)` (DEC-73), or `1.1 s_x²` when both are 0 (R5); a label above each bar with its share (R²). Undefined sample
  parts draw no bar and show the caption.

### The Security Market Line (question 5)

- The line `E[y] = beta m_x` dashed theory over the x range; the five SML assets as empirical dots at `(SmlBeta,
  SmlMean)`, each with a faint theory tick at its true `(beta_i, beta_i m_x)`; the studied asset as a
  highlight dot at `(Beta, AssetMean)` (Q-030 question 12). With `raw` on (question 6) the line is `E[R] = R_f +
  β·m_x` and the points and ticks sit at mean + `R_f`.
- **Ranges** (question 17; a private helper of `Lab09ChartModel.AxesFor`, not in the engine), from the model values
  at `n`, with `q = -Normal.InverseCdf(0.001)` and the true betas {`SmlBetas`, `beta`}: SE of beta = `s_eps / (s_x
  sqrt(n - 1))`; SE of mean_i = `sqrt(beta_i² s_x² + s_eps²) / sqrt(n)`; x `[min beta - q SE, max beta + q SE]`; y
  `[min (beta_i m_x - q SE_i), max (beta_i m_x + q SE_i) + R_f]`, widened to hold the line `beta m_x` (+ `R_f`) at
  both x ends (DS-19), raw-independent as the scatter's. The ranges need not contain beta 0. Held during a drag, so the points settle towards the
  line as progress grows. An SML point outside the range is not drawn and is counted in the chart's caption (at
  small n the beta-hat tails are t-heavy).

### The panel (question 11)

In definition order, labels in the copy, percent shown for the model values that are returns: m_x -2..3 step 0.05
page 0.5; s_x 1..10 step 0.1 page 1; β -1..3 step 0.05 page 0.25; α -2..2 step 0.05 page 0.5; s_ε 0..10 step 0.1
page 1; R_f 0..1 step 0.05 page 0.25; n on the ladder 3, 6, 12, 24, 36, 60, 120, 240, 360, 600, 1 200, 2 000 (page 3
rungs; 600 is named by `try-one-year`); the user-facing unit word is "months" everywhere (F5); a checkbox for `raw`.
Fields take any value in range; static range labels; `LabWorkWarning` under Periods n.

**Percent display over fraction storage** (question 18): the link and the parameters hold fractions (DEC-240), the
panel shows percent through Q-044's `ControlSpec.DisplayScale`: LAB09's five percent controls use 100; the steps above are
percent, held in stored units in `Lab09Controls` (m_x step 0.0005); refusal and range texts are in percent (copy
*Panel*).

### Plain C# types in Quant.Web (unit-tested)

As LAB08's (Q-029), except: `Lab09ChartModel.Update(snapshot, parameters, ILab09Computation, Lab09Axes, bool compact
= false)` (no seed) packs the points, lines, decomposition, SML values, flags, `NotComputed` (NoData) into v10 kind
9 (`Pack`/`Unpack`), reusing its buffers so `Pack` allocates nothing per frame once sized; `Lab09Controls` is the
control table of *The panel*; `Lab09ReadoutRoll` the readouts of the copy with DEC-45 marks and `PhoneStrip`;
`Lab09LinkNotices` as `Lab08LinkNotices`.

### Behaviour rules

1. **Fill** (R2). `policy.Plan(..., itemsPerUnit: 1)`, `FillPolicy` unchanged. Seed and `n` changes fill; a model
   drag over a complete run fills nothing and every frame is final; playback, Step and the scrubber read stored
   periods.
2. **Caps** (question 14): `PreviewItemsPerFrame = 2_000`, `HoldItemsPerFrame = 2_000`, `RefillItemsPerFrame =
   HoldItemsPerFrame` (as `Lab08Session`), the largest n, so any fill completes in one frame; the profile task
   confirms or retunes them.
3. **Before live** (DEC-54): fill completely only when `n <= WorkWarningLevel` (always, unless R1 lowers the level);
   above it the axes, the true line, the theory bars and the SML line, no points.
4. **Axes**: from parameters only; held at the drag start during a model drag, points and lines past them clipped
   (Q-029 DEC-218's rule), a moved axis morphing on release; `n` grows; under reduced motion every change jumps.
5. **LAB09-2's label** (question 8): the α̂ readout has three lines - the value, "t = {t}, p = {p}", then the label
   in caption type, one of the copy's four cases by significance and whether the true α is 0. No label when
   `AlphaSignificant` is null; the reason is shown. The live announcement uses the same sentence.
6. **Catalogue and shell** (DEC-239, question 12): `LabCatalogue.Built` gains LAB09 after LAB08 in
   `LabGroup.QuantitativeFinance`, hero query `v=1&s=3f9a01c2` (the defaults run to the end; n 120 is cheap);
   `Featured` and the hero unchanged; About's *Next* becomes the post-LAB09 sentence of Q-030's *Set plan* and
   "Sharpe and the CAPM" joins *Available now*; `LabPreview` gains `case Lab09.Id`.
7. **Determinism**: browser readouts at three states (manual check 2) equal desktop .NET within 1e-9 relative.
8. **Methodology** (DEC-34): Quant.Bff `Methodology.razor` renders the copy's `StreamsLab09` after `StreamsLab08`
   and `Regression` after `BrownianMotion`, constants from `Lab09.Id`, `Lab09.MarketStreamName`,
   `Lab09.AssetStreamName`.

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab09.WorkWarningLevel`'s value - and then
`try-sml`'s `n` and text - if R1's measurement lowers it (Q-030 R1, F2). Until then no above-level query exists: the
above-level states are covered by Web unit tests with an injected level (`Open(..., workWarningLevel)`, as
`Lab08Session.cs:110`), and host tests build an above-level query from `Lab09.WorkWarningLevel` only if R1 lowers
it, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsTen  (renamed from Version_IsNine)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices  (changed: covers kind 9)
Lab01ChartModelTests .. Lab08ChartModelTests: (changed) the round-trip tests assert version 10
Lab09ControlsTests
- ControlSpec_EveryLab09Parameter_HasOne
- Sliders_HaveTheDecidedStepsPagesAndPercentUnits
- Ladder_PeriodsHoldsDefaultAndCuratedValues  (3, 12, 60, 120, 240, 600, 2 000)
- Labels_SayMonths  (F5)
- RangeLabels_AreStatic
- PercentControls_UseDisplayScaleHundred
Lab09SessionTests
- as Lab08SessionTests: FromLink_OpensParsedState, FromLink_InvalidKey_OpensDefaultWithNotice, Reopen_ClearsHeldAxes,
  SeedChange_CrossFadesAndKeepsProgress (ENG-15), TypedValue_OutOfRange_IsRefusedKeepingLastValid, ShareUrl_IsAbsoluteLab09Link,
  CanonicalQuery_IsLabLinkFormatOfCurrentState, ComputationError_SetsFailedAndKeepsLastSnapshot (ENG-04)
- Open_AtOrBelowLevel_FillsSynchronously  (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously  (injected level)
- ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes  (R2)
- ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved
- PeriodsChange_Grows
- RawToggle_Morphs  (question 6)
- ModelValueTyped_Morphs
- TypedValue_Percent_StoresFractionAndRefusesInPercent  ("0.6" stores 0.006; Q-044)
- TypedValue_TrailingPercent_IsAccepted  (Q-044)
- TypedValue_CommaWithPercent_GetsCommaDecimalMessage
- PeriodsDrag_Holds  (DEC-46)
- Playback_OneX_AddsSixPeriodsPerSecond
- Preset_SetsBetaAlphaAndIdiosyncraticKeepsTheRest  (Q-030 *Presets*)
- TryThis_End_SetsProgressToNewN  (Q-030 *Try this*)
- ItemsPerUnit_IsOne  (R2)
- Caps_AreTheDecidedValues
Lab09StageFrameTests
- Step_ModelDrag_BuildsWithTheHeldAxes
- Step_ModelDragRelease_DrawsWithMorph
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph  (DEC-54)
Lab09ChartModelTests
- Axes_AreMarketAndAssetRangesFromModelValues  (question 10)
- Axes_RawOnOrOff_SpanBothStates  (R4, question 6)
- Axes_ZeroAssetVariance_FallsBackToMarketHalfWidth  (R5)
- Points_ArePrefixPairsFromTheAccessors  (R3)
- Points_Raw_AddRiskFreeToBoth  (R4)
- Points_OutsideHeldAxes_AreCountedInTheCaption
- Lines_TrueAlwaysOlsOnlyWhenDefined
- Lines_Raw_InterceptsShiftByRiskFreeTimesOneMinusSlope
- Pack_OffsetsFollowTheHeaderAndPointCount  (PointsOffset 16, DecompositionOffset 16 + 2P, SmlOffset + 4)
- Decomposition_PacksTheoryAndSampleParts  (question 5)
- Decomposition_YMaxIsElevenTenthsOfLargerTotal  (DEC-73)
- Decomposition_ZeroTotals_YMaxFallsBack  (R5)
- Sml_PacksFiveAssetsAndTheStudiedAsset  (question 5)
- Sml_RangesFromModelValuesContainEveryTruePoint
- Sml_RangesAreTheTrueBetasAndMeansWidenedByQStandardErrors  (tech-lead's helper)
- Sml_YRange_HoldsTheLineAtBothEnds  (m_x 3 %, s_x 1 %, n 2 000; DS-19)
- Sml_Raw_ShiftIsRiskFreeOtherwiseZero  (question 6; header [14])
- Sml_PointsOutsideHeldAxes_AreCountedInTheCaption
- NotComputed_HasNoPointsOrSampleBars  (NoData)
- Pack_RoundTripsThroughLayoutV10KindCapm
- Pack_FlagsCarryEveryBit
- Compact_DrawsScatterAndLinesOnlyWithZeroSmallPlotHeight
- Pack_ReusedBuffers_AllocateNothingPerFrame
Lab09StageSvgTests
- Circles_SwedishCulture_WritesWholeUnitsOnly
- Lines_Default_WritesTwoDecimals
Lab09ReadoutRollTests
- Readouts_AreBetaAlphaAndRSquaredAgainstTheory  (Q-030 item 4)
- Readouts_AlphaLabel_FollowsSignificanceAndTrueAlpha  (LAB09-2, rule 5: all four cases, third line)
- Readouts_UndefinedReasons_NeedTwoOrThreeMonthsOrNoSpread  (LAB09-3)
- Readouts_AssetVarianceNoSpread_NamesSampleOrTheoryCase  (Q-030 question 13, F6)
- Readouts_AlphaTooltip_SaysKMinusTwoDegreesOfFreedom  (F7)
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- Readouts_RawToggle_ChangesNoReadout  (R4)
- PhoneStrip_IsPeriodsBetaAndAlphaT
Lab09LinkNoticesTests
- RejectedKeys_NameTheirLabels
Lab09TextTests
- Undefined_Reasons_AreVerbatim
- Explanation_SeparatesCapmFromRegression  (LAB09-1)
- TryThisAndPresets_PromiseNoExactOutcome
- Summary_StepZeroAndAboveLevelVariants
- Summary_RawOn_EndsWithTheRiskFreeSentence
- TryThis_FiveItemsWithoutPureMarket  (Q-030 question 9)
- Announcement_NamesEveryEstimateWithItsTheory
- Paper_IsYearNoteCitationAndUrl
MethodologyTextTests
- Lab09_StreamsAndRegression_AreVerbatim
ChartTitleWidthsTests: (changed) the y-title lists carry LAB09's five titles
LabCatalogueTests
- Built_HasLab01ToLab09InOrder  (changed from ...Lab08...)
- Lab09_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab09_WorkWarningLevel_IsTwoThousand: kept if R1 passes; renamed Lab09_WorkWarningLevel_IsNStarValue if it lowers

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests.Lab09.cs (new partial)
- Get_Lab09_RendersTitlePaperExplanationAndFormulasOnTheServer  (LAB09-1)
- Get_Lab09_PaperLinkIsTheDoiWithoutLanguage  (DEC-238)
- as LAB08's: Get_Lab09_PrerendersTheIslandAsWebAssemblyComponent, Get_Lab09_PrerendersControlsDisabled,
  Get_Lab09_WithQuery_PrerendersThatState, Get_Lab09_InvalidQuery_PrerendersTheNotice,
  Get_Lab09_HasNoscriptNotice, Get_Lab09_CarriesNonceNoindexAndNoSetCookie
- Get_Lab09_PrerendersScatterDecompositionAndSml
- Get_Lab09_MaxPeriods_SvgIsAtMost256KB  (n=2000&t=2000)
- Get_Lab09_PointsAreOneGroupOfCircles  (question 15)
- Get_Lab09_DefaultQuery_HasNoWorkWarning
- Get_Lab09_PercentControl_ShowsPercentFieldValueTextAndAllowedRange  (Q-044 rule 4)
- Get_Lab09_ShowsNoMeasureBadge  (question 2)
QuantBffHostTests.HomeLabs.cs
- Get_Labs_ListsLab09AfterLab08InQuantitativeFinance
- Get_Labs_Lab09CardPreview_SvgIsAtMost128KB
- Get_Labs_Lab09CardPreview_PrerendersCompletedScatterSvg
- Get_Home_FeaturesThreeLabsWithoutLab09AndHeroStaysLab01  (changed from ...Lab08...)
QuantBffHostTests.StageModules.cs: (changed) StageModules lists ./js/lab-stage/kinds/capm.js
QuantBffHostTests.Shell.cs
- Get_AnyPage_LabsMenuListsLab09UnderQuantitativeFinance
- Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs  (changed: the menu ends at LAB09)
QuantBffHostTests.MethodologyAbout.cs
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder  (changed: nine; Next is Q-030's *Set plan* sentence)
- Get_Methodology_HasLab09StreamsAndRegression
```

**Test sizes** (08): defaults or `n <= 240`, except the SVG-size test at n 2 000.

**Manual verification**, recorded in this spec by the review round:

1. **Browsers** - Chromium, enforced CSP: no console error; the scatter with both lines, the newest point, the
   outside caption; raw on and off; the decomposition and the SML side by side and stacked at 320, 375, 767, 768,
   1200 and 1440 px; model drags over held axes and the release morph; presets, Try this, playback, Share; both
   themes, reduced motion; the paper header and its link; the card, About, the menu; DEC-21's first look at
   seed `3f9a01c2`.
2. **Determinism** (rule 7) - the defaults, `try-true-alpha` and n 2 000.
3. **Performance** (R1) - `measure.mjs` gains `PAGE09`, `l9done(n)` = `n=n&t=n` and `l9-` cases; uninstrumented
   Release, Production, x6, median of 3:

   | Case | Setup | Gate |
   |---|---|---|
   | `l9-drag-beta-default` | `l9done(120)` | p95 <= 33 ms; a miss is DEC-68's residual (DEC-180) |
   | `l9-drag-se-default` | `l9done(120)` | as above |
   | `l9-drag-beta-max` | `l9done(2000)` | reported |
   | `l8-drag-sigma-default` | LAB08 defaults, same session | reported as the reference |
   | `l9-flick-n-max` | n 3 -> 2 000 at t = n | final draw <= 500 ms (ENG-61; R1) |
   | `l9-seed-max` | `l9done(2000)`, `kind: 'hold'` | final draw <= 500 ms (ENG-61; R1) |
   | `l9-playback-64x-default` | `l9done(120)` at t = 0, 64x | reported |
   | `l9-step-max` | n 2 000, t 1 000 | reported against 100 ms (ENG-62), as `l8-step-max` |
   | `l9-reopen-default` | default to default with `s=7` | reported against `l4-reopen-default` |
   | `l9-memory-max` | `l9done(2000)` | reported, as `l8-memory-max` |

   R1: both 2 000 cases pass -> `Lab09.WorkWarningLevel` stays 2 000, and `Lab09.cs`'s doc comment
   records the measured times (as `Lab08.cs:26-32`); a fail -> N\* by bisection on the `n` ladder,
   product-owner lowering no default (120 is far below), `try-sml` following the lowered level (Q-030
   R1, F2) - a finding for tech-lead.

## Architecture docs at merge

- `quant/labs/lab09-sharpe-and-the-capm.md` (created by Q-030): *Page* (page, island, CAPM charts, percent panel,
  this spec's lab-local decisions), *Manual browser checks* (host and perf cases, the measured level), *Current
  state*.
- `quant/lab-framework.md`: *The layout table* - layout v10 (the "version 9" text) and a *The CAPM kind's table*
  entry (points packed transformed in C#, the exception to DEC-217); *The stage module* - `capm` in the kind list.
- `quant/README.md` (LAB09 no longer "engine only"), `quant/frontend.md` (routes, hero queries, catalogue, About
  *Next*), `quant/status.md`, `08-Testing-Strategy.md` (a "LAB09 page (Q-031)" entry), the regenerated `docs/.index`.
- `01-Solution-Structure.md`, *Quant frontend: lab-generic and per-lab types*: `Labs/Lab09SharpeAndTheCapm/` in
  Quant.Web.
- Doc 05: the pointer line to the copy and the measured level.

## Plan

Quant.Web inside out, as Q-029: the stage layout and the plain types first, then the session and the chart model,
then the island, the page and the shell. No `*.Sdk`, no endpoint, no migration, no deployment order.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-044 merges, rebase this branch onto
  `main` (a `docs/.index/` conflict is resolved by re-running `index`); check that `ControlSpec.DisplayScale`,
  `DisplayUnit`, `LabSession.ControlSpecOf` and `OutOfRangeMessage` exist as Q-044 specifies, and that layout
  version 10 and kind 9 are free; record any drift in a spec commit before wave 1.
  *Result (2026-10-23, rebased onto `178b7663`, Q-044's merge):* passed - the four Q-044 members exist, layout
  version 9 and kind 8 are the highest taken; no drift.
- **One-way door**: the public path `/labs/sharpe-and-the-capm` (task 5).
- **Review round, not a task**: the perf cases of task 7 and R1's outcome. A pass records the measured times in
  `Lab09.cs`'s comment and keeps `Lab09_WorkWarningLevel_IsTwoThousand`; a fail lands N\*, `try-sml` and the renamed
  test as a review-round fix group.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js` and `QuantBffHostTests.StageModules.cs` in
  task 1 only; `Formulas.cs`, `ChartTitleWidths.cs`, `CatalogueText.cs`, `MethodologyText.cs` in task 2 only;
  task 5 adds `QuantBffHostTests.Lab09.cs`, task 6 changes `.HomeLabs`, `.Shell` and `.MethodologyAbout`;
  `test/Quant/perf/measure.mjs` and `ui-check/check.mjs` in task 7 only. Tasks 5 and 6 touch disjoint files; task 5
  lands first, so the catalogue never links to a missing page.
- **Test sizes**: *Acceptance*'s rule; a task runs `Kmg.Lumini.Quant.Web.UnitTests` and, when it touches the BFF,
  `Kmg.Lumini.Quant.Bff.IntegrationTests` while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 7 - Wave 2: 3, 4 - Wave 3: 5, 6.

- [x] 1. Layout v10 and `KindCapm = 9`: `StageLayout` (version, kind, kind-9 indices, `CapmGeometryHeaderLength`), `lab-stage/core.js` (`Layout.Version`, `KindCapm`), the new `lab-stage/kinds/capm.js` (`measure` with the 2:1 scatter, caption row and small pair; the scatter, decomposition and SML drawing with `SmlShift`; compact mode; `sameShape`, `between`) and its registration in `lab-stage.js`; the version literals in the LAB01-LAB08 chart-model tests move to 10. Tests: `Version_IsTen`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed `Lab01ChartModelTests`..`Lab08ChartModelTests`, the changed `QuantBffHostTests.StageModules.cs`. - Depends on: none
- [x] 2. Text and plain types: `Lab09Text` (all of the copy file but *Methodology copy*, the five y titles, `Paper`, `ForUndefined`, `ParameterSymbol`), `Formulas.Lab09*`, `CatalogueText.Lab09*`, `MethodologyText.StreamsLab09`/`Regression`, `ChartTitleWidths` entries, `Lab09Controls` (percent controls at `DisplayScale` 100, unit "%"), `Lab09LinkNotices`, `ILab09Computation`, `Lab09RunComputation`, `Lab09Result`. Tests: every `Lab09ControlsTests`, `Lab09LinkNoticesTests` and `Lab09TextTests` name, `Lab09_StreamsAndRegression_AreVerbatim`, the changed `ChartTitleWidthsTests`. - Depends on: none
- [x] 3. `Lab09Session` (hooks, caps, held `Lab09Axes`, transitions, fill rule 1, the level seam, `ControlSpecOf` and `OutOfRangeMessage` for the percent controls) and `Lab09ReadoutRoll` (readouts, LAB09-2's label, undefined reasons, phone strip). Tests: every `Lab09SessionTests` and `Lab09ReadoutRollTests` name. - Depends on: 2
- [x] 4. `Lab09ChartModel` (`AxesFor` with the both-states ranges, R5 fallbacks and the private SML range helper; transformed points, lines, decomposition, SML values, flags, `NotComputed`, `Pack`/`Unpack` into v10 kind 9, reused buffers) with `Lab09StageSvg.razor` (circles in one `<g>`, whole-unit circles, two-decimal lines) and `Lab09StageLegend.razor`. Tests: every `Lab09ChartModelTests` and `Lab09StageSvgTests` name. - Depends on: 1, 2
- [x] 5. The island and the page: `Lab09StageFrame`, `Lab09Lab` with `Lab09Panel`, `Lab09Stage`, `Lab09Readouts`, `Lab09TheoryBlock`, `Lab09WhatYouSee`; Quant.Bff `SharpeAndTheCapm.razor`. Tests: every `Lab09StageFrameTests` name and every `QuantBffHostTests.Lab09.cs` name. - Depends on: 3, 4
- [x] 6. Catalogue and shell: `LabCatalogue.Built` gains LAB09 in `QuantitativeFinance` with hero query `v=1&s=3f9a01c2`; `Lab09Preview` and `LabPreview`'s case; the Labs menu; About (*Available now*, *Next*); Quant.Bff `Methodology.razor`. Tests: every `LabCatalogueTests` name, every `QuantBffHostTests.HomeLabs.cs`, `.Shell.cs` and `.MethodologyAbout.cs` name of *Acceptance*. - Depends on: 3, 4
- [x] 7. Tooling: `measure.mjs` gains `PAGE09`, `l9done(n)` and every `l9-` case of the perf table plus the N\* probe cases, and its README rows; `ui-check/check.mjs` `PAGES` gains lab09. No unit tests (tooling). Mechanical: yes. - Depends on: none

## Review

Round 1 (`review=none`, the owner's default): `security-reviewer` only, selected because the range touches Quant.Bff
and JavaScript served to the browser (`kinds/capm.js`) - **PASS, no findings**. `code-reviewer`, `ui-reviewer` and
`ux-reviewer` not run (review=none). No round 2.

**Performance (R1)** - `test/Quant/perf/measure.mjs` on `b381ce80`, Release publish, Production, Chrome 155
headless, idle rAF 18 ms, x6, median of three invocations (memory at x1, once):

| Case | Median | Gate |
|---|---|---|
| `l9-drag-beta-default` | p95 76.2 ms | 33 ms: missed, DEC-68's residual (DEC-180) |
| `l9-drag-se-default` | p95 73.0 ms | as above |
| `l9-drag-beta-max` | p95 86.9 ms | reported |
| `l8-drag-sigma-default` | p95 100.5 ms | reference |
| `l9-flick-n-max` | last input to final draw 299.2 ms | <= 500 ms: pass |
| `l9-seed-max` | click to final draw (worst of 3 clicks) 409.9 ms | <= 500 ms: pass |
| `l9-playback-64x-default` | p95 58.4 ms | reported |
| `l9-step-max` | p95 75.3 ms | reported against 100 ms |
| `l9-reopen-default` | navigation to final draw 801.4 ms | reported |
| `l9-memory-max` | JS heap peak 7.8 MB, WebAssembly 46.1 MB, renderer private peak 170.9 MB | reported |

R1 passes: `Lab09.WorkWarningLevel` stays 2 000 and `Lab09.cs` records the times (review fix r1-a);
`Lab09_WorkWarningLevel_IsTwoThousand` kept; the N\* probes were not needed.

**Manual verification** - check 1 in part: `test/Quant/ui-check/check.mjs --filter "^lab09"` on the same publish, 40
cases at 320, 360, 768, 1200, 1280, 1440 and 1920 px, with and without script, none failed, no page error.
Not run in this round: the hand checks of check 1 (themes, reduced motion, drags and the release morph, presets,
Try this, playback, Share, the card's first look) and check 2 (determinism against desktop .NET); they stay open in
the lab's architecture file.

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1 | - | `Lab09.cs` | the measured level and times to record | fixed (review fix r1-a) |

## Open questions

Answered:

1. Set plan, titles, paper links, catalogue rule? DEC-236..239 (Q-030 *Open questions* 1-4).
2. P/Q badge? None - decided by product-owner; FIN-03's badges start with LAB10.
3. Layout version and kind? 10 and 9, with Q-022's renumbering clause - decided by tech-lead.
4. Performance stance? Q-029's method at x6, 3 repeats, level from N\*, drag misses DEC-68's residual under DEC-180, no worker, no timings asserted - decided by tech-lead.
5. Layout? Scatter as the stage at the 2:1 main-plot height, decomposition left and SML right under it, all always shown, no view key - decided by product-owner.
6. Raw toggle? A UX-12 morph translating dots and lines by R_f over axes spanning both states (DS-18, DEC-198); no readout changes - decided by product-owner.
7. Copy? The copy file, with product-owner's corrections - default proposed by product-owner.
8. LAB09-2's label? Four cases as the α̂ readout's third line (F8) - default proposed by product-owner.
9. Systematic share and R²? One readout, "R² (market share of variance)"; no market or residual volatility readout - decided by product-owner: doc 05 marks the share "same as R²".
10. Points beyond the axes? Not drawn, never clamped, counted in the caption; same on the SML - decided by product-owner (SML rule by tech-lead): DEC-219, DEC-229 precedent.
11. Panel? Steps and pages as *The panel*, "Periods n (months)", the ladder with 600 - default proposed by product-owner.
12. Card? Hero query `v=1&s=3f9a01c2`, the defaults run to the end (120 dots, both lines) - decided by product-owner.
13. Kind 9 table, header, transformed points, a kind module? As *Stage module* - decided by tech-lead.
14. Caps? All 2 000 - decided by tech-lead: one unit of the largest size fits.
15. SVG gates? 256 KB at n 2 000, 128 KB for the card, circles in one `<g>` - default proposed by tech-lead.
16. Perf cases? As drafted plus `l9-step-max`, measured times in `Lab09.cs`'s comment - decided by tech-lead.
17. SML ranges? A private helper of `Lab09ChartModel`, not the engine, outside points counted - default proposed by tech-lead.
18. Percent display over fraction storage? `ControlSpec.DisplayScale`, split out to Q-044, which merges first (budget: past the hard limit, two specs) - decided by tech-lead.
19. DS-18's 80 % on the scatter and SML axes? Stated ranges under DS-18's clause, q unchanged; the SML y holds the line at both ends (DS-19) - default proposed by product-owner.
20. Degenerate axes (R5)? Scatter y `AssetMean` +- q s_x, decomposition `1.1 s_x²` - default proposed by tech-lead, accepted by product-owner.
21. Wave 1 gaps? [15] `RiskFree` (tech-lead); summary above level, announcement (product-owner); ₓ - default proposed by product-owner.

Open: none.
