# Q-035 - The LAB10 page: price and Monte Carlo

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module, `LabSession.AdjustLink`; LabEngine: `Lab10.MonteCarloWorkWarningLevel`'s value, public `Lab10Run.MonteCarloRun`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md, docs/Architecture/quant/lab-framework.md
- **Copy:** [Q-035-lab10-page-price-and-monte-carlo.copy.md](Q-035-lab10-page-price-and-monte-carlo.copy.md)

Tier 2: it publishes a public path (`/labs/black-scholes-and-replication`, DEC-237), adds two chart
kinds to the stage layout table (version 11), adds a base-session hook and a public LabEngine
member, is the first lab with tabs and measure badges (Q-042), and sets tab B's performance
acceptance with its N\* (Q-033 R1).

The third of four LAB10 specs (DEC-236): Q-033 and Q-034 (the model, merged), **Q-035** (this page,
tabs Price and Monte Carlo), Q-036 (tab Hedging; LAB10 listed in the catalogue, the Labs menu and
About only when Q-036 merges, DEC-33, DEC-239). This spec's code starts after **Q-042 has merged**,
behind a **start gate** that re-checks every member marked *(Q-042)* and that layout version 11 and
kinds 10 and 11 are still free. Decisions DEC-296, DEC-299, DEC-303, DEC-304 and DEC-313..315 (in
Q-042) of the range DEC-296..315.

## Problem

Q-033 specifies LAB10's definition, link, `BlackScholes`, `Lab10Pricing`, `Lab10MonteCarloRun` and
the composite `Lab10Run`, and leaves R1-R4 on the page (N\*, fill plan, progress per tab, per-tab
progress memory). Nothing shows LAB10: Quant.Web has per-lab sets for LAB01-LAB09 and ten chart
kinds (0-9, layout version 10), none draws an option value curve with its payoff, and no lab has tabs.
Q-042 supplies the tab strip and FIN-03's P or Q badge; nothing places them on a page.

## Outcome

- `/labs/black-scholes-and-replication`, as LAB08's page, with the paper header (Black and Scholes
  1973) and a **tab strip** "Price" and "Monte Carlo" (Q-036 adds "Hedging"; DEC-271).
- **Price** draws the option value against spot over `[0.25 K, 2 K]` with the payoff at expiry and a
  marker at S0, with price, Greeks and the put–call parity check as readouts; no playback bar;
  dragging T morphs the curve towards the payoff; μ changes nothing on the tab (LAB10-2).
- **Monte Carlo** plays N paths at 1 000 paths/s (1x): the running estimate with its ±1.96 SE band
  converges on a log axis against the analytic price, and the histogram of S_T fills against its
  lognormal density; under P the estimate carries the P caption and moves with μ.
- Every measure-dependent chart and readout carries a P or Q badge (DEC-296).
- LAB10 is reachable by URL but not listed (DEC-33); a `tab=hedging` link opens Price until Q-036.
- Tab B meets the gates in *Acceptance* at x6; N\* sets `Lab10.MonteCarloWorkWarningLevel`.

## Out of scope

- **The engine** beyond `Lab10Run.MonteCarloRun`'s visibility (Q-033, Q-034, merged).
- **Tab Hedging**, its work level seam (`hedgeWorkWarningLevel`), `Lab10Preview`, the catalogue,
  menu and About (Q-036).
- **`LabTabs`, `LabMeasureBadge` and the `measure-p` / `measure-q` tokens** (Q-042).
- **A generic island or chart model** (Q-019 DEC-111): LAB10 copies LAB08's Razor set.
- **A Greeks chart**, a strike or time slider on the curve, per-point tooltips: none (DEC-86's rule).
- **Implied volatility** (Q-037).

## Contracts

No `*.Sdk`, no endpoint: the public path, the page and island, the stage layout version 11 and the
plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/BlackScholesAndReplication.razor`, `@page
  "/labs/black-scholes-and-replication"` (`Lab10.Slug`), as
  `BachelierAndBrownianMotion.razor`: noindex, per-request nonce, no cookie, no new CSP source.
  **One-way door: the public path.**
- **Paper** (DEC-238): `Lab10Text.Paper = new LabPaperEntry(1973, PaperNote,
  AboutText.References[2], "https://doi.org/10.1086/260062")`, no language suffix.
- **Tab strip** (Q-042 rules 1-5): the island renders `LabTabs` *(Q-042)* after `LabPaper`, tabs
  "Price" and "Monte Carlo", `Href` the absolute path plus `LabLink.Format(lab, values.With(tab),
  seed, 0)`; `OnSelect` is `Session.ApplyParameter(Lab10.TabId, index)`, a discrete change; the `tab`
  parameter's `SliderKey` is answered with `LabTabsModel.Key`, then `FocusActive`; `Lab10Stage`'s
  root figure takes the panel id, `role="tabpanel"` and `aria-labelledby` the active tab.
- The island `Labs/Lab10BlackScholesAndReplication/Lab10Lab.razor` and LAB08's set renamed `Lab10*`
  (no Preview), with two chart models, `Lab10PriceChartModel` and `Lab10MonteCarloChartModel`, behind
  `Lab10ChartModel` (dispatches on the tab). Copy in `Text/Lab10Text` and `Formulas.Lab10*`, y-title
  constants with `ChartTitleWidths` entries; ui-check `PAGES` gains lab10 (both tabs).
- The playback bar renders only while `Session.HasProgress`, so not on Price.

### The per-lab contract (Q-019 DEC-113)

- `ILab10Computation : ILabComputation<Lab10Parameters, Lab10Snapshot>` plus `Estimate
  RunningEstimateAt(int k)` (tab B); `Lab10RunComputation` over one `Lab10Run`, created with
  `Unfilled` on the first `Retarget`, returns `Run.MonteCarloRun!.RunningEstimateAt(k)`.
  **LabEngine**: `Lab10Run.MonteCarloRun` becomes public (`Lab10MonteCarloRun?`, null before tab B
  has been active), as `HedgeRun` (Q-034) - the snapshot carries no per-k trace (tech-lead).
- `public sealed record Lab10Result(Lab10Snapshot Snapshot, Lab10Parameters Parameters)`.
- `public sealed class Lab10Session : LabSession<Lab10Parameters, Lab10Snapshot, Lab10Result,
  ILab10Computation>`, as `Lab08Session`: consts `PathsPerSecond = 1_000`, `PreviewItemsPerFrame`,
  `HoldItemsPerFrame`, `RefillItemsPerFrame`, `RelativePath`; `Open(query,
  computation = null, workWarningLevel = Lab10.MonteCarloWorkWarningLevel)` and `FromLink` with the
  same seams, `Tab`, `HeldAxes`.
- Hooks as `Lab08Session` for the run and fill (`ParametersFrom`, `OnMoveStarting`, `OnMoveEnded`,
  `Symbol` with LAB10's types) and as `Lab09Session` for the percent fields, except:

  | Hook | LAB10 (tabs A and B) |
  |---|---|
  | `SizeOf` | `Lab10.Definition.ProgressMaxOf(p.ToValues()) ?? 1`, pure; 1 is `Lab10Run.Max` on Price (tech-lead); its test opens the defaults, each preset and offered Try this, both tabs |
  | `UnitsPerSecond` | 1 000 on B (A has no playback) |
  | `ItemsPerUnit` | 1 |
  | `WorkTotal` | A: 1; B: N |
  | `ProgressAfterChange` | on a `tab` change: save the outgoing tab's progress, return the incoming tab's remembered one or 0 (`ready`) on a first entry; else `progress ?? 0` |
  | `TransitionBetween` | `tab` cross-fades; a model id morphs on A and B, except `mu` on A and under Q (none); `paths` grows; `seed` cross-fades in the base; a drag asks for none |
  | `ControlSpecOf` | `null` for a choice, else `Lab10Controls.Spec(parameter.Id)` (as `Lab09Session`; tech-lead) |
  | `MessageFor` | `OutOfRangeMessage(parameter)`; `ConstraintViolated` and `NotAChoice` throw (tech-lead) |
  | `IsContinuous` | the model sliders on A and B; `paths` held |
  | `ReleasesIntoAfterMove()` | true on A and B (a model move refolds, never refills; tech-lead) |
  | `OnOpened()` | clears `HeldAxes` and the per-tab progress memory |

- **Opening a hedging link before Q-036** (DEC-299; no Hedging UI before Q-036): `LabSession` gains
  `protected virtual LinkParseResult AdjustLink(LinkParseResult link) => link`, called first in
  `OpenFrom`, so `Open`, `FromLink` and `Reopen` all pass through it before the size and the first
  retarget; `Lab10Session` overrides it to return `link with { Values = link.Values.With(Lab10.TabId,
  (int)Lab10Tab.Price) }` when the tab is Hedging - every other value kept, no notice, the canonical
  query then has no `tab`. Q-036 removes the override; the hook stays (tech-lead).
- **Try this** (DEC-274): the block lists only the active tab's items (Price 3, Monte Carlo 3); the
  four Hedging items are not offered before Q-036 (DEC-299).
- `public readonly record struct Lab10Axes(...)`: A `(SpotMin, SpotMax, ValueMax)`; B
  `(PathsXMax, EstimateMin, EstimateMax, TerminalMin, TerminalMax)`, one struct with both groups.
  A model drag holds A's three and B's (default proposed by tech-lead, as `Lab08Session`'s
  `HeldAxes`): a K drag moves the strike line on a fixed axis; the release morphs to the new axes.
- `Lab10StageFrame : LabStageFrame<Lab10Session, Lab10Parameters, Lab10Result, Lab10ChartModel>`
  with `new FillPolicy(PreviewItemsPerFrame, HoldItemsPerFrame, RefillItemsPerFrame)`.

### Stage module: layout v11, kinds 10 and 11

- `StageLayout.Version` = 11, `KindOptionValue = 10`, `KindMonteCarloPricing = 11` in C#, and
  `Version` 11 with the two `Kind*` constants in `lab-stage/core.js`, in one commit; two kind
  modules `lab-stage/kinds/option-value.js` and `kinds/monte-carlo-pricing.js`, each `export default
  { kinds, sameShape, between, measure, yTitles, draw }` as `kinds/capm.js`, registered in
  `lab-stage.js`; core gains no kind branch. The shared header and kinds 0-9 unchanged; the version
  literals in the LAB01-LAB09 chart-model tests move to 11.
- **Tab switch**: the kind changes, so `sameShape` is false and the base cross-fade paints both
  frames with the target kind's metrics; each kind's `draw` takes its plot rectangles from its own
  layout entries and clips to `metrics`, and the cross-kind cross-fade is accepted (250 ms; default
  proposed by tech-lead).
- **Kind 10 (Price)** Int32 entries (`LayoutLength` 24, the last index [23]): [2] CurvePointCount (241), [3] Type (0 call, 1 put), [9] CurveOffset
  (241 values), [12] PayoffOffset (241 values), [13] Flags: bit 0 NoData, bit 1 Expired (T = 0: the
  curve equals the payoff), bit 2 NoDiffusion (σ = 0), bit 3 HasCaption. Geometry header (Float64,
  `OptionValueGeometryHeaderLength = 8`): [0] XMin `0.25 K`, [1] XMax `2 K`, [2] YMin 0, [3] YMax
  (held during a drag), [4] S0, [5] value at S0, [6] K, [7] `K e^{−rT}` (the parity reference, drawn
  as a tick). Its `draw` puts a Q pill (`drawMeasurePill` *(Q-042)*) after the heading; no entry,
  the measure is always Q.
- **Kind 11 (Monte Carlo)** Int32 entries: [2] TracePointCount, [3] BandPointCount (241), [4]
  Measure (0 Q, 1 P), [5] N, [7] Type (0 call, 1 put; the in-the-money side), [8] TraceOffset (log-grid k, estimate; NaN = gap), [9]
  BandOffset (k, lower, upper), [12] BarsOffset (40 x 3: x0, x1, density), [13] DensityOffset (241
  densities over the terminal axis; 0 entries when undefined), [14] HistogramPlotHeight, [15]
  TerminalBelow, [16] TerminalAbove, [17] Flags: bit 0 NoData, bit 1 PathsZero, bit 2 NoDiffusion
  (no density curve), bit 3 MeasureP, bit 4 HasCaption. Geometry header (`MonteCarloPricingGeometryHeaderLength
  = 10`): [0] XMin 1, [1] XMax `max(N, 10)` (held), [2] YMin, [3] YMax (the estimate axis), [4] Price
  (Q), [5] Expected (the measure's target), [6] TerminalXMin, [7] TerminalXMax, [8] K, [9]
  DensityYMax. Its `draw` puts the [4] measure's pill after each heading. Paths so far is the
  shared header's Prefix; the counters [15]/[16] follow the run's current `TerminalRange`, not a held
  axis.
- The kinds' `measure`: kind 10 one main plot with a reserved caption row, kind 11 a convergence
  plot over a full-width histogram; compact mode (core's own `measure`) draws the main plot only,
  in each `draw`. `between`: kind 10 lerps the header, curve and payoff; kind 11 the header, band,
  bars and density, taking the target's trace. The SVG stand-in draws the pills with
  `LabMeasurePillSvg` *(Q-042)*.

### The Price chart (question 9)

- Heading "Option value" with the Q badge; x "Spot S" over `[0.25 K, 2 K]`; y "Option value" from 0
  to `1.1 x max(curve, payoff)` over the x range (DEC-73), held during a drag, morphed on release.
- The value curve `Lab10Pricing.ValueAt` at 241 evenly spaced spots, solid `theory`; the
  payoff at expiry dashed `text-muted`; a vertical 1px strike line "K"; a highlight marker at (S0,
  price) labelled with the price; a short x-axis tick at `K e^{−rT}` labelled "Ke⁻ʳᵀ".
- Caption row: the copy's *Price chart* captions (T = 0 wins when T = 0 and σ = 0).
- **SVG stand-in**: curve and payoff at 241 points in two decimals; gate 128 KB at the defaults.

### The Monte Carlo charts (question 9)

- **Convergence** (heading "Monte Carlo estimate"): LAB07's convergence chart (DEC-166, DEC-205,
  DEC-210), except: x "Paths n" on a log axis from 1 to `max(N, 10)`, held during a drag; y "Option
  value" fixed by the band at `n = 10` around `Expected`, joined with the price line (and the
  Expected line under P), padded 10 %. The trace `RunningEstimateAt(k)` on LAB02's log grid
  up to the prefix (empirical); the band `Expected ± 1.96 · StandardErrorAt(k)` (theory fill, DEC-277);
  the price line (theory, dashed, "Black–Scholes price", Q badge), always drawn; under P a
  second dashed line at `Expected` in `measure-p`, "Expected under P".
- **Distribution of S_T** (heading "Distribution of S_T") under it, full width: x "Price at maturity
  S_T" over `TerminalRange`; y "Density" by DEC-73; 40 bars (density `count / (n ·
  width)`), counters "◂ {below} below" / "above {above} ▸"; the lognormal density dashed theory (none
  at σ√T = 0, with the copy's caption); a 1px strike line "K" and the in-the-money region tinted
  `positive` at alpha 0.08, both only where K lies in the range, and K never widens it (DEC-275).
- Headings carry the badge: Q, or P when measure = P, with the copy's *Monte Carlo under P* caption.
- At n = 0 no trace and no bars, the band and price drawn; above the level, rule 3 with
  `LabText.AboveLevelCaption`.

### The panel (DEC-303)

Shared section, in definition order: "Option" segmented Call / Put; "Spot S₀" slider 10..300 step 1
page 10; "Strike K" 10..300 step 1 page 10; "Maturity T (years)" 0..3 step 0.01 page 0.25; "Rate r
(%)" −2..10 step 0.1 page 1; "Volatility σ (%)" 0..100 step 1 page 5; "Expected return μ (%)"
−20..30 step 1 page 5. The percent sliders store fractions (DEC-278) shown and typed in percent via
`ControlSpec.DisplayScale = 100` (Q-044) and `ControlSpecOf`, so the link carries `rate=0.031`.
Under μ the copy's *Panel, under μ* line on Price and on Monte Carlo under Q. Tab section: no heading
on Price (DEC-271 amended); Monte Carlo's heading "Monte Carlo under Q" or "Monte Carlo under P":
"Paths N" on the 1-2-5 ladder 1..200 000; "Measure" segmented "Q (risk-neutral)" / "P (real
world)". `LabWorkWarning` under Paths N. Fields take any value in range; static range labels.

### Behaviour rules

1. **Fill** (R2). Tab A: one item, every frame final. Tab B: `itemsPerUnit` 1; a model drag over a
   complete run re-folds N items within the preview cap per frame (provisional above it) and releases
   into the refold; `paths` drags, typed sizes and a seed change hold (DEC-46).
2. **Caps**: one `FillPolicy` for every tab (the base frame owns one), `PreviewItemsPerFrame =
   20_000`, `HoldItemsPerFrame = RefillItemsPerFrame = 50_000` (default proposed by tech-lead; hold
   >= Q-036's largest M, 2 000; tab C weights its items rather than adding a policy).
3. **Before live** (DEC-54) on B: fill only when `N <= MonteCarloWorkWarningLevel`; above it the
   axes, band, price and density, empirical readouts "—" with the reason.
4. **Tab switch** (question 3): a discrete change with cross-fade; the incoming tab's progress is its
   remembered one, 0 and `ready` on a first entry; a playing playback pauses and the incoming tab does
   not play (DEC-304); the canonical query follows (`t` absent on Price).
5. **μ on Price and under Q** moves nothing: no fill, no transition, identical frame (LAB10-2).
6. **Determinism**: browser readouts at three states equal desktop .NET within 1e-9 relative.
7. **Methodology** (DEC-34): `StreamsLab10` and `BlackScholesPricing` paragraphs after LAB08's,
   drafted at the start gate (after LAB09's streams), approved by product-owner and added to the copy file (its *Drafted at
   the start gate*) before `MethodologyTextTests` is written.
8. **Copy** (question 9): every text in the copy file, verbatim in `Text/Lab10Text` and
   `Formulas.Lab10*`, with its typography rules.
9. **Measure in text alternatives** (DEC-315 *(Q-042)*): Price's chart name, summary sentence and
   readout-table caption begin `LabText.UnderQ`; Monte Carlo's begin the active measure's lead; the
   announcement states the lead only when the measure changes; `Lab10Measure` maps to `LabMeasure`.

## Domain

No aggregate, persistence or migration. LabEngine changes `Lab10.MonteCarloWorkWarningLevel`'s value
(R1) and makes `Lab10Run.MonteCarloRun` public. If N\* is below 20 000, product-owner lowers the
default N and the three Monte Carlo Try this items' `paths = 20 000` in `Lab10.cs` (DEC-56). Host
tests build an above-level query from the constant.

## Acceptance

```
One bullet per class, its test names comma-separated; a note in parentheses follows its test.

Kmg.Lumini.Quant.Web.UnitTests

- StageLayoutTests: Version_IsEleven, Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices
- Lab01ChartModelTests .. Lab09ChartModelTests: (changed) the round-trip tests assert version 11
- Lab10ControlsTests: ControlSpec_SharedAndTabParameters_HaveOneEach, Sliders_HaveTheDecidedStepsPagesAndUnits,
  Ladder_PathsHoldsDefaultAndCuratedValues, TabSection_ShowsOnlyTheActiveTabsParameters,
  TabSection_HeadingNoneOnPriceAndFollowsMeasureOnMonteCarlo, Mu_OnPriceOrUnderQ_ShowsMovesNothingLine,
  PercentSliders_StoreFractionsShowPercent
- LabSessionTests: OpenFrom_AdjustLink_RunsBeforeSizeAndRetarget (Open, FromLink and Reopen)
- Lab10SessionTests: Lab08SessionTests' six shared names (FromLink_OpensParsedState .. ComputationError_*); and
  FromLink_HedgingTab_OpensPriceKeepingOtherValues, Open_HedgingTab_OpensPrice,
  Reopen_HedgingTab_OpensPriceKeepingOtherValues, SizeOf_IsProgressMaxOfOrOneInEveryListedState, TryThis_OffersOnlyActiveTabsItemsAndNoHedgingItem
 , ApplyTypedValue_Percent_StoresFraction, MessageFor_OutOfRange_NamesPercentBounds,
  PathsDragAndSeed_Hold, WorkWarning_AboveLevelOnMonteCarlo_IsShownNeverOnPrice,
  PriceTab_HasNoProgressAndNoPlayback,
  MonteCarloTab_OneX_AddsAThousandPathsPerSecond, TabSwitch_CrossFadesAndRestoresRememberedProgress,
  TabSwitch_FirstEntry_OpensAtZeroReady, TabSwitch_WhilePlaying_Pauses,
  Reopen_ClearsTabProgressMemoryAndHeldAxes, MuChange_OnPriceOrUnderQ_FillsNothingAndAsksNoTransition,
  MuChange_UnderP_Refolds, ModelDrag_OnPrice_IsContinuousAndFinal,
  ModelDrag_OnMonteCarlo_HoldsAxesAndRefoldsWithinPreviewCap,
  ModelDragEnd_ReleasesIntoRefoldAndAsksForMorphWhenAxisMoved,
  Preset_SetsTheContractValuesKeepsTabSizesSeedAndProgress, TryThis_SetsItsTabAndEndsAtMax,
  TryThis_OnPrice_IgnoresProgress, CanonicalQuery_TabFirstAndNoProgressOnPrice,
  Caps_AreTheDecidedValues
- Lab10StageFrameTests: Step_PriceTab_PacksKindTen, Step_MonteCarloTab_PacksKindEleven,
  Step_TabSwitch_PacksTargetKindWithCrossFade, Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph,
  Summary_LeadsWithMeasureAndAnnouncesOnlyOnChange
- Lab10PriceChartModelTests: Axes_XIsQuarterToTwiceStrikeYCoversCurveAndPayoff,
  Curve_IsPricingValueAtOverTheSpotRange, Payoff_IsIntrinsicAtExpiry, Flags_ExpiredAndNoDiffusion,
  Caption_ExpiredOrNoDiffusion_ExpiredWinsWhenBoth, Header_CarriesSpotValueStrikeAndDiscountedStrike,
  Pack_RoundTripsThroughLayoutV11KindOptionValue, Pack_ReusedBuffers_AllocateNothingPerFrame
- Lab10MonteCarloChartModelTests: Convergence_LogAxisFromOneToMaxOfNAndTen,
  Convergence_TraceIsRunningEstimateOnLogGridUpToPrefix, Convergence_BandIsExpectedPlusMinus196TheorySe,
  Convergence_YRangeIsParameterFixed, Measure_P_FlagsAndExpectedLine,
  Distribution_BarsAreDensitiesOverTerminalRange, Distribution_StrikeLineAndTintOnlyWhenStrikeInRange
 , Distribution_CountersFromBelowAndAbove, Distribution_NoDiffusion_NoCurveAndCaption,
  PathsZero_NoTraceNoBars, NotComputed_HasNoTraceOrBars, Pack_RoundTripsThroughLayoutV11KindMonteCarloPricing,
  Compact_DrawsConvergenceOnly
- Lab10ReadoutRollTests: PriceReadouts_PriceGreeksAndParity, PriceReadouts_GreeksUndefinedAtExpiryOrNoDiffusion,
  PriceReadouts_VegaPerPercentPoint, PriceReadouts_ThetaPerYearAndPerDay,
  MonteCarloReadouts_EstimateSeAndErrorAgainstTheory, MonteCarloReadouts_UnderP_ShowExpectedUnderP,
  MonteCarloReadouts_AtZeroOrOnePath_Undefined, Badges_QOnPriceAndByMeasureOnMonteCarlo,
  Caption_LeadsWithUnderQOrUnderP
- Lab10LinkNoticesTests: RejectedKeys_NameTheirLabels
- Lab10TextTests: Paper_IsYearNoteCitationAndDoi, Explanation_StatesPriceDoesNotDependOnMu,
  UnderP_LabelSaysNotTheArbitrageFreePrice, Units_OnRatesAndVolatilitiesArePercent,
  TryThisAndPresets_PromiseNoExactOutcome, TryThisAndPresets_AreTheDecidedTitlesTextsAndLabels, Copy_HasNoSpacedHyphenDash
- MethodologyTextTests: Lab10_StreamsAndBlackScholesPricing_AreVerbatim
- ChartTitleWidthsTests: (changed) the y-title lists carry the LAB10 titles

Kmg.Lumini.Quant.LabEngine.UnitTests

- LabDefinitionTests: Lab10_MonteCarloWorkWarningLevel_IsNStarValue (R1), (changed)
  Lab10_ConstantsAreTheDecidedValues (no level assertion)
- Lab10RunTests: MonteCarloRun_IsNullBeforeTabBAndTheActiveSubRunAfter

Kmg.Lumini.Quant.Bff.IntegrationTests

- QuantBffHostTests (Lab10): Lab08's seven Get_Lab08_* page tests with Lab10 for Lab08; and
  Get_Lab10_PaperLinkIsTheDoiWithoutScript,
  Get_Lab10_TabStripIsLinksWithTablistRoles (no script needed; aria-selected on Price),
  Get_Lab10_MonteCarloTabQuery_PrerendersThatTabWithPlaybackBar, Get_Lab10_PriceTab_PrerendersNoPlaybackBar,
  Get_Lab10_HedgingTabQuery_PrerendersPriceTab (DEC-299), Get_Lab10_TabPanelIsTheStageRegion (one real
  tabpanel element), Get_Lab10_PrerendersValueCurvePayoffAndMarker,
  Get_Lab10_PrerendersQBadgeOnPriceAndPBadgeUnderMeasureP, Get_Lab10_UnderP_PrerendersNotTheArbitrageFreePriceCaption,
  Get_Lab10_PriceSvgIsAtMost128KB, Get_Labs_DoesNotListLab10 (DEC-33, until Q-036),
  Get_Methodology_HasLab10StreamsAndBlackScholesPricing
```

**Manual verification**, recorded by the review round: Chromium with enforced CSP, no console error;
both tabs, the tab strip's keys and focus (Q-042), no-script tab links; live, a tab click fetches no
document and keeps playback state; tab switch at 375 and 1440 px with no overdraw outside the stage;
badges and pills in both themes; the T drag
morph onto the payoff; μ moving nothing on Price; measure P label; layout at 320, 375, 768, 1200,
1440 px; reduced motion; determinism at three states within 1e-9.

**Performance** (R1) - `measure.mjs` gains `PAGE10`, `l10done(N)` = `tab=monte-carlo&paths=N&t=N`
and `l10a-`/`l10b-` cases; uninstrumented Release, x6, median of 3, read from the last input:

| Case | Setup | Gate |
|---|---|---|
| `l10a-drag-maturity-default` | Price defaults | p95 <= 33 ms; a miss is DEC-68's residual (DEC-180) |
| `l10b-drag-sigma-default` | `l10done(20000)` | p95 <= 33 ms; as above |
| `l10b-seed-default` | `l10done(20000)`, kind `hold` | final draw <= 500 ms (ENG-61) |
| `l10b-tab-switch-default` | defaults, kind `clicks` on `#lab10-tab-monte-carlo` | final draw <= 500 ms |
| `l10b-reopen-default` | default to default with `s=7` | reported against `l4-reopen-default` same session |
| `l10b-memory-max` | N 200 000 at t = N | heap < 256 MB (ENG-65) |

N\*: Q-029's N\* method on the 1-2-5 ladder from 20 000 (probes: a `paths` flick 1 -> N, a seed
change, a sigma release, <= 500 ms to the final draw; DEC-53's floor rule applied to paths).

## Architecture docs at merge

- `quant/labs/lab10-black-scholes-and-replication.md` (Q-033 creates it): the page and its Price and
  Monte Carlo tabs, the session hooks and per-tab progress memory, the one shared fill policy, the
  charts and panel, the hedging-link rule until Q-036, the host and perf cases and the measured N\*.
- `quant/lab-framework.md`: *The layout table* - layout v11, kind modules 10 and 11; the
  `LabSession.AdjustLink` hook.
- Doc 05: the LAB10 pointer line to this copy and the measured N\*.

## Plan

Quant.Web inside out, as Q-031: the stage layout and the plain types first, then the session and the chart
models, then the island and the page. No `*.Sdk`, no endpoint, no migration, no deployment order.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-042 merges, rebase onto `main`;
  check every member marked *(Q-042)*, that layout version 11 and kinds 10 and 11 are free, and draft the copy
  file's *Drafted at the start gate* texts with product-owner's approval.
  *Result (2026-10-24, rebased onto `383c17fe`, Q-042's merge):* passed - `LabTabs` (`FocusActive`, `Href`,
  `OnSelect`, `PanelId`), `LabTabsModel.Key`, `LabMeasure`, `LabMeasureBadge`, `LabMeasurePillSvg`,
  `drawMeasurePill`, `LabText.UnderQ`/`UnderP`, `LabSession.HasProgress`/`ProgressAfterChange`,
  `ControlSpec.DisplayScale` exist; layout version 10 and kind 9 are the highest taken; `Lab10Run.MonteCarloRun`
  is still internal, as this spec expects. No drift.
- **One-way door**: the public path `/labs/black-scholes-and-replication` (task 5).
- **Review round, not a task**: the perf cases of task 6 and R1's N\*. A pass at 20 000 keeps the constant and
  records the measured times in `Lab10.cs`'s comment; another N\* lands the constant, its test and, below 20 000,
  product-owner's lowered defaults (*Domain*) as a review-round fix group.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js` and `QuantBffHostTests.StageModules.cs`
  in task 1 only; `Formulas.cs`, `ChartTitleWidths.cs`, `MethodologyText.cs` and the LabEngine in task 2 only;
  `LabSession.cs` in task 3 only; `QuantBffHostTests.Lab10.cs`, `.MethodologyAbout.cs` and Quant.Bff in task 5
  only; `test/Quant/perf/measure.mjs` and `ui-check/check.mjs` in task 6 only.
- **Test sizes**: a task runs `Kmg.Lumini.Quant.Web.UnitTests` (and `Kmg.Lumini.Quant.LabEngine.UnitTests` or
  `Kmg.Lumini.Quant.Bff.IntegrationTests` when it touches them) while working, and the solution build and tests
  once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 6 - Wave 2: 3, 4 - Wave 3: 5.

- [x] 1. Layout v11 and kinds 10 and 11: `StageLayout` (version, `KindOptionValue`, `KindMonteCarloPricing`, both kinds' indices and geometry header lengths), `lab-stage/core.js` (`Version`, the two `Kind*`), the new `lab-stage/kinds/option-value.js` and `kinds/monte-carlo-pricing.js` (`measure` with caption row and full-width histogram, `draw` with the pills via `drawMeasurePill`, compact mode, `sameShape`, `between`, own-rectangle clipping for the cross-kind cross-fade) and their registration in `lab-stage.js`; the version literals in the LAB01-LAB09 chart-model tests move to 11. Tests: `Version_IsEleven`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed `Lab01ChartModelTests`..`Lab09ChartModelTests`, the changed `QuantBffHostTests.StageModules.cs`. - Depends on: none
- [x] 2. Text, plain types and the engine's visibility: `Lab10Text` (the whole copy file, the y titles, `Paper`, the work warning, `RejectedKeyLabel`), `Formulas.Lab10*`, `MethodologyText.StreamsLab10`/`BlackScholesPricing`, `ChartTitleWidths` entries, `Lab10Controls` (percent controls at `DisplayScale` 100), `Lab10LinkNotices`, `ILab10Computation`, `Lab10RunComputation`, `Lab10Result`, `Lab10Axes`, the `Lab10Measure` to `LabMeasure` map; LabEngine `Lab10Run.MonteCarloRun` public. Tests: every `Lab10ControlsTests`, `Lab10LinkNoticesTests` and `Lab10TextTests` name, `Lab10_StreamsAndBlackScholesPricing_AreVerbatim`, the changed `ChartTitleWidthsTests`, `MonteCarloRun_IsNullBeforeTabBAndTheActiveSubRunAfter`, `Lab10_MonteCarloWorkWarningLevel_IsNStarValue` (20 000 until the review round) and the changed `Lab10_ConstantsAreTheDecidedValues`. - Depends on: none
- [x] 3. `LabSession.AdjustLink` (called first in `OpenFrom`), `Lab10Session` (hooks table, caps, held `Lab10Axes`, per-tab progress memory, transitions, rules 1-5, the hedging-link override, the level seam, Try this per tab) and `Lab10ReadoutRoll` (Price and Monte Carlo readouts, badges, undefined reasons, measure leads); every `Lab10Text` member of the copy file's post-wave-1 block (names, summaries, captions, announcements, legend, `NoSpread`). Tests: `OpenFrom_AdjustLink_RunsBeforeSizeAndRetarget`, every `Lab10SessionTests` and `Lab10ReadoutRollTests` name. - Depends on: 2
- [x] 4. `Lab10ChartModel` dispatching to `Lab10PriceChartModel` and `Lab10MonteCarloChartModel` (axes, held axes, curve, payoff, trace on LAB02's log grid, band, bars, density, counters, flags, captions, `NotComputed`, `Pack`/`Unpack` into v11 kinds 10 and 11, reused buffers) with `Lab10StageSvg.razor` (both kinds, pills via `LabMeasurePillSvg`, two-decimal points); it adds no `Lab10Text` member. Tests: every `Lab10PriceChartModelTests` and `Lab10MonteCarloChartModelTests` name. - Depends on: 1, 2
- [x] 5. The island and the page: `Lab10StageFrame` (one `FillPolicy`, kind per tab, summary leads), `Lab10Lab` with `LabTabs`, `Lab10Panel`, `Lab10Stage` (the tabpanel figure), `Lab10Readouts`, `Lab10TheoryBlock`, `Lab10WhatYouSee`, `Lab10StageLegend.razor`; Quant.Bff `BlackScholesAndReplication.razor` and the LAB10 paragraphs in `Methodology.razor`; LAB10 stays out of the catalogue, menu and About. Tests: every `Lab10StageFrameTests` name and every `QuantBffHostTests` name of *Acceptance* (`QuantBffHostTests.Lab10.cs`, `Get_Methodology_HasLab10StreamsAndBlackScholesPricing`). - Depends on: 3, 4
- [x] 6. Tooling: `measure.mjs` gains `PAGE10`, `l10done(N)`, every `l10a-`/`l10b-` case of the perf table and the N\* probe cases (`paths` flick, seed change, sigma release), and its README rows; `ui-check/check.mjs` `PAGES` gains lab10 with both tabs. No unit tests (tooling). Mechanical: yes. - Depends on: none

## Review

Round 1 (`review=none`, the owner's default): `security-reviewer` only, selected because the range touches Quant.Bff
and JavaScript served to the browser (`kinds/option-value.js`, `kinds/monte-carlo-pricing.js`) - **PASS, no
findings** on `383c17fe..409bb8c8`. `code-reviewer`, `ui-reviewer` and `ux-reviewer` not run (review=none). No round 2.

**Performance (R1)** - `test/Quant/perf/measure.mjs` on `409bb8c8` with the tooling fix of r1-a, Release publish,
Production, Chrome 155 headless, idle rAF 18 ms, x6, median of three invocations (memory at x1, once):

| Case | Median | Gate |
|---|---|---|
| `l10a-drag-maturity-default` | p95 73.8 ms | 33 ms: missed, DEC-68's residual (DEC-180) |
| `l10b-drag-sigma-default` | p95 116.9 ms | as above |
| `l8-drag-sigma-default` | p95 95.4 ms | same-session reference |
| `l10b-seed-default` | click to final draw (worst of 3 clicks) 414.0 ms | <= 500 ms: pass |
| `l10b-tab-switch-default` | click to first draw (worst click) 218.6 ms | <= 500 ms: pass |
| `l10b-reopen-default` | navigation to final draw 1 009.5 ms | reported; `l4-reopen-default` 915.3 ms same session |
| `l10b-memory-max` | JS heap 6.7 MB, WebAssembly 55.4 MB, renderer private peak 146.2 MB | < 256 MB: pass |

**N\* = 50 000** (last input to final draw at x6; paths flick / seed change / sigma release): 20 000 - 362.1 / 412.3
/ 379.5 ms, pass; 50 000 - 489.0 / 446.0 / 416.2 ms, pass; 100 000 (one run) - 663.5 / 635.5 / 474.1 ms, fail.
`Lab10.MonteCarloWorkWarningLevel` = 50 000 (r1-a); N\* is above the default N and the Try this values, so DEC-56's
lowering does not apply.

**Manual verification** - in part: `test/Quant/ui-check/check.mjs --filter "^lab10"` on the same publish, 101 cases,
both tabs, 320-1920 px, with and without script, none failed; no page error, console error or CSP violation in any
run. Not run: the hand checks (themes, keys and focus on the tab strip, reduced motion, the T drag morph, μ moving
nothing, live tab click fetching no document) and determinism against desktop .NET; they stay open in the lab's
architecture file.

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1 | - | `Lab10.cs` | the measured N\* to set | fixed (r1-a): 50 000 and its times |
| T1 | minor | `measure.mjs`, `ui-check/check.mjs` | both wait for the Play button, which Price lacks, and the shared scrubber state opens Price | fixed (r1-a): a per-case live selector and a per-lab scrubber state |

Decided while implementing (main agent, spec commits): kind 11's `[7] Type`; the summary, announcement, name,
legend and `NoSpread` copy (product-owner, copy file); `Lab10ChartModel.AxesFor` as the one axes source (task 5).
Implementer choices not set by the spec: the tablist's accessible name is `Lab10Text.Title`; `Lab10Text.PathsProgress`
"k / N paths" for the playback bar; the convergence axis is padded by 1 when its span is 0.

## Open questions

Answered:

1. Tabs, catalogue only at Q-036, playback on a tab switch, a hedging link before Q-036? Contracts and rule 4 - product-owner (DEC-271, DEC-239, DEC-304, DEC-299).
2. Layout v11 one kind per tab, Q-029's performance method with DEC-180, `ReleasesIntoAfterMove` true on B? Yes - tech-lead.
3. Per-tab progress? `ProgressAfterChange`, a first entry at 0 `ready` - tech-lead and product-owner (Q-032).
4. Charts, panel, units, copy? The chart, panel and copy sections - default proposed by product-owner.
5. Caps? Rule 2 - tech-lead (one policy decided; values default proposed).
6. Spec review: public `Lab10Run.MonteCarloRun` (F1), `LabSession.AdjustLink` (F2), two kind modules (F3), `ControlSpecOf`/`OutOfRangeMessage` as LAB09 (F5), pure `SizeOf` (F6), hedge level seam and `Lab10Preview` to Q-036 (F10) - tech-lead; cross-kind cross-fade with the target's metrics (F4) and axes held during a model drag (F9) - default proposed by tech-lead.
7. Review fixes without a decision (Q-042's obligations, stale facts, tests, copy drafted at the start gate, size) - spec-reviewer SR-5..SR-10, tech-lead F7, F8, F11.

Open: none.
