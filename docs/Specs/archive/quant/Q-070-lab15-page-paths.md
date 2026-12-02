# Q-070 - The LAB15 page, Paths tab

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/frontend.md
- **Copy:** [Q-070-lab15-page-paths.copy.md](Q-070-lab15-page-paths.copy.md)

Tier 2: it adds a chart kind to the stage module's layout table, a stochastic tab with playback to a
public page, and lists the lab in the catalogue, the Labs menu and About in three languages.

Set plan: Q-062, *Set plan* (DEC-456). The Paths run is **Q-068** (`spec/Q-068-lab15-model-paths`),
the definition **Q-067** (`spec/Q-067-lab15-model-pricer-and-smile`), the page with Smile **Q-069**
(`spec/Q-069-lab15-page-smile`); members marked *(Q-067)*, *(Q-068)* or *(Q-069)* exist only there
until they merge. Q-068's code starts after this spec passed review; this spec's code starts after
**Q-068 and Q-069 merged**, behind a start gate re-checking those members and the free layout
version and kind. LAB15 is listed when this spec merges (DEC-33). Decisions: DEC-581..600.

## Problem

After Q-069 the LAB15 page shows only the Smile view and is unlisted; a `tab=paths` link opens Smile
with a notice (Q-067 R3). Nothing shows the simulated paths of S and v, the terminal distribution
against Black–Scholes, the share of variance paths reaching 0 or the Monte Carlo check against the
semi-closed form (doc 05 LAB15, LAB15-3, LAB15-4), and no catalogue entry exists in any language.

## Outcome

- The page has tabs "Smile" then "Paths" (`LabTabs`, Q-042), Smile the default; Paths draws the
  first 50 paths of S and of v, the histogram of ln S_T against the normal density at the ATM implied
  volatility, the check readout (Monte Carlo price ± SE beside the semi-closed form, FIN-05), the share
  of paths whose variance reached 0 and the Feller readout, with playback (unit path, 1× = 100
  paths/s) and its own progress `t`.
- `tab=paths` opens Paths; Q-069's tab notice and its `AdjustLink` for `tab=paths` are gone. Each tab
  keeps its progress across switches.
- LAB15 is listed after LAB11 and before LAB12 in Quantitative Finance (DEC-449): catalogue card,
  Labs menu, About's *Available now*, in English, Spanish and Ukrainian (DEC-455).
- `Lab15.PathsWorkWarningLevel` is measured and set (Q-068 R1); the default `paths` is the largest of
  2 000, 1 000, 500, 200 with `paths x 252 <= PathsWorkWarningLevel` (DEC-56; DEC-581); steps stay 252. If
  even 200 x 252 is above the level, the number returns to product-owner.

## Out of scope

- **Spanish and Ukrainian page text** for `Lab15Text` (DEC-455: Tier 0 recipe after this merges).
- **LAB12's Heston selector** (DEC-453). **A timings spec**, unless the measurement misses ENG-61/62.
- **LAB11's Ukrainian card term**: `CatalogueTextUk.Lab11Prerequisites` writes "імплайд-волатильність"
  against the glossary's "імпліцитна волатильність"; a separate Tier 0 PR fixes it (product-owner).
- **Featured labs and the hero**: unchanged.

## Contracts

No `*.Sdk`, no endpoint. Page text not quoted here is in the copy file, verbatim. `StepCount` below
is `Lab15.StepCount(T, steps)` *(Q-068)*, the total step count.

### The per-lab contract, extended

- `ILab15Computation` gains the drawn paths' run accessors, as `ILab10Computation`'s Hedging ones (tech-lead, start gate): `double Spot(int path, int step)`, `double Variance(int path, int step)` (v+) and `bool ReachedZero(int path)`, delegating through a guarded private `PathsRun` to `Lab15Run.PathsRun` *(Q-068)* and read only while Paths is active, for paths below `Lab15Snapshot.Paths.DrawnPathCount`; every other Paths value comes from `Lab15Snapshot.Paths` *(Q-068)*.
- `Lab15Session` follows `Lab10Session`'s tab mechanics (Q-035): `HasProgress` true on Paths, false
  on Smile; per-tab progress memory through `ProgressAfterChange`; a first entry opens at progress 0,
  `ready` (DEC-266); a switch pauses playback and the incoming tab does not play (DEC-304). Hooks on
  Paths:

  | Hook | LAB15, Paths |
  |---|---|
  | `SizeOf` | `paths` (Q-068 R3) |
  | `WorkTotal` | `(long)paths * StepCount`, in path-steps (Q-068 R1; tech-lead, question 1) |
  | `UnitsPerSecond` | 100 |
  | `ItemsPerUnit` | `StepCount`: one item is one path-step, exact (as LAB08; question 1) |
  | `TransitionBetween` | `s0`, `rate`: re-transform, morph at once; `v0`, `theta`, `kappa`, `xi`, `rho`: re-simulate with the same draws, morph old to new when the refill ends; `maturity`, `steps`, the seed (`ApplySeed`, the base's): cross-fade (the point count changes); `paths`: grows; `kstar`: none, the check and its marker redraw at once; a drag asks for none (DEC-582) |
  | `IsContinuous` | `kstar`, `s0`, `rate` continuous, re-transforming without re-simulation (Q-068 R2, S11), so no preview count applies; `v0`, `theta`, `kappa`, `xi`, `rho` true only while the preview count N (rule 1) is at least `min(10, paths)`, else held (DEC-583); `maturity`, `steps`, `paths` held (DEC-46) |
  | `OnMoveStarting(id)` | holds every Paths axis, as LAB12's for `kstar` |

- **Caps in path-steps** (tech-lead): `PreviewItemsPerFrame`, `HoldItemsPerFrame`,
  `RefillItemsPerFrame` count path-steps on both tabs, measured at x6 (rule 7). Smile copies LAB10's
  item weight (`Lab10Session.HedgeItemWeight`, `Lab10RunComputation.Fill`): `Lab15Session.SmileItemWeight`
  is derived from the Preview cap so that `PreviewItemsPerFrame / SmileItemWeight` is 40 and
  `HoldItemsPerFrame / SmileItemWeight` at least 41 (Q-069's caps 40 and 41, after Q-067's re-cut into
  `Lab15Run.SmileMax` = 41 items); the ms per Smile item measured in the review round bounds
  `PreviewItemsPerFrame`; `ItemsPerUnit` on Smile is `SmileItemWeight`; `Lab15RunComputation.Fill`
  passes the run `maxItems / SmileItemWeight` and Q-069's phi ceiling
  (`Lab15Session.SmileCharacteristicFunctionsPerFrame`) on Smile (`int.MaxValue`, the complete fill,
  is passed unchanged and has no ceiling), and `maxItems` on Paths. The phi ceiling stays in
  characteristic functions; it is not converted to path-steps. Q-069's `SmileWorkWarningLevel = 41`
  becomes `Lab15Run.SmileMax * SmileItemWeight` path-steps.
- **Provisional constants** (tech-lead; set in tasks 2 and 5, measured in the review round, rule 7):
  `Lab15.PathsWorkWarningLevel = 126_000` path-steps (500 x 252); the `paths` default is DEC-581 as a
  constant expression over it (2 000, 1 000, 500 or 200); `PreviewItemsPerFrame = 20_000`,
  `HoldItemsPerFrame = 50_000`, `RefillItemsPerFrame = HoldItemsPerFrame` (LAB10's); `SmileItemWeight
  = PreviewItemsPerFrame / 40` = 500 (`HoldItemsPerFrame / SmileItemWeight` = 100, at least 41). Tests inject the level and caps
  (constructor parameters, as Lab10Session's hedgeWorkWarningLevel and FillPolicy's caps) or assert
  relations, never these literals.
- `Lab15Axes` gains a Paths group: `SpotMin`, `SpotMax`, `VarianceMax`, `LogMin`, `LogMax`,
  `DensityMax`, built without a snapshot from `Lab15Theory.For(parameters)` *(Q-067)*,
  `Lab15PathsRun.ReferenceVolatilityFor` and `LogTerminalRangeFor` *(Q-068)*; `VarianceMax` and
  `DensityMax` also read the snapshot (rule 2).
- Before live (DEC-54): fill completely only when `WorkTotal <= PathsWorkWarningLevel`; above it the
  Paths tab shows no paths, the paths area shows `LabText.AboveLevelCaption`; only the Monte Carlo
  price, its SE, the error in SEs and the zero share show "—", their reason `LabText.AboveLevelReason`
  before live and `LabText.Computing` once live (`AboveLevelReasonOf`, as LAB10's readouts; tech-lead,
  question 26); the semi-closed-form price and the Feller readout are shown (parameters only). The warning under paths is `Lab15Text.PathsWorkWarning(long paths, long
  stepCount)`, `stepCount` the total (copy, *Paths panel*; DEC-587), muted, never blocking, not
  announced (DEC-49).

### Stage module: the Heston paths kind

- Layout version 18 and `KindHestonPaths = 18` (tech-lead: Q-064 v15, Q-066 v16, Q-069 v17, in set
  order), in `core.js` and `StageLayout`, with Q-022's renumbering clause: the start gate re-checks
  them and a spec merging out of order renumbers. A new
  `wwwroot/js/lab-stage/kinds/heston-paths.js`, registered in `lab-stage.js`, default-exports `{ kinds:
  [KindHestonPaths], sameShape, between, measure, draw, yTitles }`, built like `kinds/brownian.js`
  (paths) and `kinds/monte-carlo-pricing.js` (histogram, density and counters).
- **Path grid** (tech-lead, LAB08/LAB10 hedge precedent): each drawn path is packed at the grid
  `Lab06ChartModel.GridFor(StepCount)` - at most 800 points, both ends included, integer steps; the
  SVG stand-in thins it further with `Lab06ChartModel.SvgPointIndices` and `StandInMaxPoints`
  (DEC-150, DEC-227).
- Int32 entries (shared header at `StageLayout`'s indices): [2] DrawnPathCount (<= 50), [3] GridCount
  G, [4] BinCount (40), [5] ZeroPathCount (drawn paths with the flag), [7] SpotOffset (D x G), [8]
  VarianceOffset (D x G), [9] ZeroFlagsOffset (D), [12] BinsOffset (40 shares), [13] DensityOffset
  (161 points), [14] GridOffset (G steps), [15] StepCount, [16] SmallPlotHeight, [17] BelowCount,
  [18] AboveCount; [23] Flags: bit 0 NoData, bit 1 Provisional, bit 2 KStarBelow, bit 3 KStarAbove.
  Geometry header: SpotMin, SpotMax, VarianceMax, T, LogMin, LogMax, DensityMax, θ (the reference
  line on the variance chart), ln K\* (the check strike on the histogram).
- `measure`: S paths as the main plot; below, variance paths full width; below that the histogram.
  **Compact** mode is not used (the card is Smile's, rule 5).
- **Tweens**: `sameShape` requires the same D, G and bins; `between` lerps the paths, the bins and
  the geometry; a cross-fade where the shape differs.

### The charts

- `Lab15PathsChartModel` packs the kind and owns `AxesFor`'s Paths group; `Lab15StageFrame`,
  `Lab15StageSvg`, `Lab15Readouts` and `Lab15ReadoutRoll` branch on `Session.Tab`.
- **Spot paths** (stage): x "Time t (years)" over [0, T]; y "Spot S" over `SpotMin..SpotMax`, the
  0.5 % and 99.5 % quantiles of the lognormal at `ReferenceVolatilityFor` from parameters, with no
  further headroom (a parameter range, not DEC-73's data range); paths are clipped at the plot edges;
  50 paths in the `empirical` role at low alpha, a path whose variance reached 0 in `highlight`;
  legend "Simulated paths (first 50)", "Variance reached 0".
- **Variance paths** (small, full width): heading "Variance v under Q" with the Q badge; y "Variance
  v" over [0, VarianceMax], `VarianceMax` the larger of 4 θ, 2 v₀ and the maximum `v⁺` over the 50
  stored paths; the same 50 paths of `v⁺` *(Q-068)*; a dashed `theory` horizontal at θ
  labelled "θ long run".
- **Terminal distribution** (small): heading "ln S_T against Black–Scholes" with the Q badge; x "ln
  S_T" over `LogTerminalRangeFor`; bars of the histogram over all k paths (ENG-41) up to `DensityMax`
  = 1.1 x the larger of the tallest bar and the density's peak (DEC-73); the normal density at the
  reference volatility as a dashed `theory` curve, legend "Black–Scholes at the ATM implied volatility
  (dashed)"; LAB08's counters "◂ {0} below" and "above {0} ▸" with its visibility rule, out-of-range
  paths counted, never dropped; a vertical at ln K labelled "K", or when outside the range pinned
  inside the plot at the nearer edge with an outward chevron, "◂ K" or "K ▸", never hidden (DEC-584).

### The panel and readouts

- Paths tab controls below the shared ones, labelled as Q-069's link notices ("Check strike K/S₀",
  "Monte Carlo paths", "Steps per year"; the tab "Tab"): K/S₀ 0.50..2.00 step 0.01 with the strike
  beside it (as LAB12's `kstar`), paths a ladder 100, 200, 500, 1 000, 2 000, 5 000, 10 000, 20 000,
  steps per year a ladder 12, 52, 126, 252, 504 with the rung name beside the value from
  `Lab15Text.StepsRungName(int)` in `Lab15Panel` (no `ControlSpec` change). An off-rung `steps` within
  12..504 is kept: a bare number without a rung name, the canonical link unchanged, an arrow key or
  drag moves to the next rung that way; ENG-42's notice only outside 12..504 or non-integer; no
  `AdjustLink` or normalisation for `steps` (DEC-585). `LabWorkWarning` under paths above the level.
- Readouts (Paths): "Monte Carlo price at K" ± SE, "Semi-closed-form price at K", "Error in
  standard errors", "Paths whose variance reached 0" (percent), and the Feller readout (Q-069 rule 5)
  in the same block under its Q badge, with no badge of its own (product-owner, Q-069 P4). The check
  pair sits under one heading with the shared-model line's parameters shown once (FIN-05); the
  semi-closed-form price carries no error bar; a nonzero `CheckTruncationBound` *(Q-067)* is a separate
  muted line under it (copy, *Paths readouts*; DEC-588), not in `PhoneStrip`. `PhoneStrip`: Monte Carlo ± SE, semi-closed form, zero
  share.

### Catalogue, shell, Methodology

- `LabCatalogue.Built` gains LAB15 after LAB11 and before LAB12 in `LabGroup.QuantitativeFinance`
  (DEC-449), hero query `v=1&s=3f9a01c2` (Smile); `Lab15Preview.razor` (handed over by Q-069) draws
  the Smile tab's compact kind as a still, and `LabPreview` gains `case Lab15.Id`; the Labs menu and
  About's *Available now* list it; `Featured` and the hero unchanged.
- `CatalogueText` gains `Lab15Question` and `Lab15Prerequisites` and their lines in the `Question` and
  `Prerequisites` switches (`Lab15Title` is Q-069's); `CatalogueTextEs` and `CatalogueTextUk` override
  both (copy, *Card*; DEC-455; `QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`).
- Methodology (DEC-34): `MethodologyText.StreamsLab15` after `StreamsLab11` and before `StreamsLab12`
  (DEC-449), with `MethodologyTextEs` and `MethodologyTextUk` overrides (copy, *Methodology*; DEC-586).
  It meets Q-068 R5: why paths reach 0 although Feller holds. New terms go into
  `docs/Quant/spec/09-translation-glossary.md` (copy, *Glossary*).

### Behaviour rules

1. **Fill.** One item is one path-step. A model drag on `v0`, `theta`, `kappa`, `xi` or `rho`: at
   drag start N = `min(50, paths, floor(PreviewItemsPerFrame / StepCount))`; if N >= `min(10,
   paths)` the first N paths are re-simulated each frame from the per-path streams, provisional,
   tagged "Preview: first {N} of {paths} paths" (LAB06/LAB10), and refilled on release (DEC-317);
   else Hold under DEC-46 (the last full view, "Updating..." after 1 s, the latest input wins, on
   release re-simulate and morph) (DEC-583). A `maturity` or `steps` change re-simulates under Hold
   at `HoldItemsPerFrame`, then cross-fades; `paths` fills only the new paths and grows; `s0`,
   `rate` and `kstar` re-simulate nothing (Q-068 R2, S11). At the defaults the preview must work; the
   StepCount at which it flips to Hold is recorded in *Review*.
2. **Axes** from parameters (`SpotMin`, `SpotMax`, `LogMin`, `LogMax`), except the data-driven
   `VarianceMax` and the histogram's `DensityMax` (DEC-73), which may rescale during playback and a
   fill. Every axis is held during a drag (`OnMoveStarting`); a re-simulation or release morphs a
   moved axis on its last frame. The highlight flag (variance reached 0) takes its new value at the
   end of a morph. Reduced motion jumps.
3. **Badge** (FIN-03, LAB15-5): the shared-model line, the variance and terminal charts' headings and
   the Paths readouts heading, the Feller readout under it.
4. **Tabs**: `LabTabs` with "Smile", "Paths"; the shared parameters above the tabs, Paths' own
   controls only on Paths; Try this offers the active tab's items (DEC-274); `try-variance-hits-zero`
   (default paths) switches to Paths; every Try this and preset stays
   at or below the level.
5. **Card**: the Smile tab's compact kind (Q-069), never the paths.
6. **Determinism**: at the defaults and `try-variance-hits-zero`, browser against desktop .NET: the
   check estimate and SE within 1e-9 relative; the zero share and bin counts identical provided no ln
   S_T lies within 1e-9 of a bin edge and no v_n within 1e-12 of 0, otherwise *Review* names the
   differing item.
7. **Work level and caps** (Q-068 R1; a gate, measured): at x6 by Q-029's method (a `paths` flick to
   20 000, a seed change, a model release at the end, a model drag) at steps 252 and 504, T 1 and 3,
   with `measure.mjs`'s new `l15p-` cases; `PathsWorkWarningLevel` (path-steps), the three caps and
   `SmileItemWeight` set within ENG-61/62; memory at the maximum sizes measured once (ENG-65); the
   worst-corner fill time (20 000 x 1 512) recorded in *Review* - lowering a maximum is
   product-owner's call. `ui-check`'s `check.mjs` lab15 entry gains a `tab=paths` case. The
   provisional constants (*Contracts*) are replaced in the review round by constant edits with their
   measured times in the doc comments (as `Lab10.cs`). A level below 50 400 (200 x 252) stops the
   review for product-owner (DEC-581).

## Domain

No aggregate, persistence or migration. LabEngine: the value of `Lab15.PathsWorkWarningLevel` (rule 7)
and the `paths` default (DEC-581). LAB15 is unlisted until this merges, so no published link depends
on the old default 2 000 *(Q-067)*; tests pinning it are re-checked.

## Acceptance

As Q-069's convention ("as LAB10's:" names `Lab10` -> `Lab15` tests of the same name). Prerender
tests on Paths use a query below the level, `tab=paths&paths=100&steps=52`.

```
Kmg.Lumini.Quant.Web.UnitTests
StageLayoutTests (Labs/): Version_IsTheStartGateVersion, Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices (covers the Heston paths kind)
every chart-model test asserting layout[StageLayout.VersionIndex]: asserts the new version
Lab15ControlsTests: KStar_ShowsMultipleAndStrike, Ladder_PathsHoldsDefaultAndCuratedValues (100, the default, 20 000), Ladder_StepsIsTwelveToFiveHundredFourWithNamedRungs, Steps_OffLadderValue_KeptWithoutRungName, PathsControls_RenderOnlyOnPaths
Lab15SessionTests: as LAB10's: TabSwitch_CrossFadesAndRestoresRememberedProgress, TabSwitch_FirstEntry_OpensAtZeroReady, TabSwitch_WhilePlaying_Pauses, TryThis_OffersOnlyActiveTabsItems, TryThis_SetsItsTabAndEndsAtMax, Open_AboveLevel_DoesNotFillSynchronously (injected level); new: SmileTab_HasNoProgressAndNoPlayback, HasProgress_FollowsTheTab, FromLink_TabPaths_OpensPaths, ModelDrag_PreviewsWhenTenPathsFitElseHolds (injected caps), ModelChange_MorphsAfterRefill, S0RateChange_MorphsWithoutResimulating, MaturityOrStepsChange_ResimulatesUnderHoldThenCrossFades, PathsChange_FillsOnlyNewPathsAndGrows, KStarDrag_IsContinuousAndResimulatesNothing, ItemsPerUnit_IsStepCount, WorkTotal_IsPathsTimesStepCount, Caps_AreInPathSteps_SmileItemWeighted (relations 40 and 41), DefaultPaths_IsLargestLadderRungAtOrBelowLevel (relation), TryThis_EveryPathsItem_IsAtOrBelowPathsWorkWarningLevel, PathsWorkWarning_IsTheCopyFormatInPathSteps, UnitsPerSecond_IsOneHundred, CanonicalQuery_WritesTOnlyOnPaths
Lab15RunComputationTests: Fill_OnSmile_DividesMaxItemsBySmileItemWeight (relation), Fill_OnSmile_CompleteFill_PassesIntMaxValueWithoutCeiling, Fill_OnPaths_PassesMaxItems
Lab15StageFrameTests: Step_PathsPassesItemsPerUnit, Step_Playback_HoldsSpotAndLogAxes, KStarDrag_HoldsAxes, Resimulation_MovedAxis_MorphsOnLastFrame
Lab15PathsChartModelTests: Axes_SpotAndLogFromParametersOnly, Axes_WithoutSnapshot_FromTheoryAndStaticRanges, Paths_FirstFiftyOfPrefix_ZeroFlaggedOnesHighlighted, Paths_GridIsGridForStepCount_SvgUsesSvgPointIndices, Variance_AxisIsLargestOfFourThetaTwoV0AndStoredPathsMax, Variance_ReferenceLineIsTheta, DensityMax_IsTallestBarOrDensityPeakTimesOnePointOne, Histogram_IsOverAllPaths (ENG-41), Histogram_CountsBelowAndAbove, Density_IsNormalAtReferenceVolatility, KStar_IsPackedInGeometry, KStar_OutsideRange_ClampedWithChevron, NotComputed_AboveLevel_HasNoPaths, Provisional_SetsFlag, Pack_RoundTripsThroughTheNewLayoutVersion, Pack_ReusedBuffers_AllocateNothingPerFrame
Lab15ReadoutRollTests: PathsReadouts_AreMonteCarloWithSeSemiClosedErrorInSeAndZeroShare, Check_SemiClosedFormCarriesNoErrorBar (FIN-05), PathsReadouts_TruncationBoundZero_ShowsNoQuadratureLine, PathsReadouts_TruncationBoundPositive_ShowsQuadratureLineInPriceFormat, PathsReadouts_TruncationBoundBelowPriceResolution_ShowsNoQuadratureLine, PathsReadouts_TruncationBoundPositive_ErrorInStandardErrorsUnchanged (DEC-588), PathsReadouts_UndefinedBeforeFill_WithReason, PathsReadouts_AboveLevel_MonteCarloDashSemiClosedAndFellerShown, PathsReadouts_FellerUnderTheQBadge, PhoneStrip_Paths_IsMonteCarloSemiClosedAndZeroShare
Lab15TextTests: PathsTryThisAndReadouts_AreVerbatim, PathsWhatYouSee_IsVerbatim, PathsWhatYouSee_SaysTheZeroShareDependsOnSteps, StepsRungName_NamesEveryRungAndNoOther
CatalogueTextTests: Lab15_QuestionAndPrerequisites_InEnglishSpanishAndUkrainian
QuantTextTests: Translation_EverySubclass_OverridesEveryVirtualMember (passes with the Lab15 members), Lab15Text_HasNoTranslationYet_PageIsEnglishOnly (as LAB14's)
MethodologyTextTests: Lab15_Streams_IsVerbatim (en, es, uk)
LabCatalogueTests: Built_HasLab15BetweenLab11AndLab12, Lab15_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion, Featured_IsUnchanged
ChartTitleWidthsTests: the y-title lists carry the Paths titles

Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests (Lab15): new: Get_Lab15_TabPaths_PrerendersPathsVarianceAndTerminalCharts, Get_Lab15_TabPaths_HasPlaybackBar, Get_Lab15_SmileTab_HasNoPlaybackBar, Get_Lab15_TabsAreSmileThenPaths, Get_Lab15_PathsChartsAndReadoutsCarryTheQBadge (LAB15-5), Get_Lab15_TabPaths_PrerendersTheCheckBesideTheSemiClosedForm (FIN-05), Get_Lab15_TabPaths_SvgIsAtMost512KB, Get_Labs_ListsLab15BetweenLab11AndLab12, Get_Es_Labs_ListsLab15InSpanish, Get_Uk_Labs_ListsLab15InUkrainian, Get_AnyPage_LabsMenuListsLab15UnderQuantitativeFinance, Get_About_ListsLab15UnderAvailableNow, Get_Labs_Lab15CardPreview_SvgIsAtMost128KB, Get_Labs_Lab15CardPreview_IsTheSmileCompactKind, Get_Methodology_HasLab15Streams
```

**Q-069 tests removed or replaced:** `HasProgress_IsFalse` -> `HasProgress_FollowsTheTab`;
`FromLink_TabPaths_OpensSmileWithTabNoticeAndKeepsPathsKeys` -> `FromLink_TabPaths_OpensPaths`;
`TryThis_ListsOnlySmileItems` -> `TryThis_OffersOnlyActiveTabsItems`; `PathsTabControls_AreNotRendered`
-> `PathsControls_RenderOnlyOnPaths`; `Get_Lab15_HasNoPlaybackBarOrPlaybackShortcuts` ->
`Get_Lab15_SmileTab_HasNoPlaybackBar` and `Get_Lab15_TabPaths_HasPlaybackBar`;
`Caps_PreviewFortyHoldAndRefillFortyOne` -> `Caps_AreInPathSteps_SmileItemWeighted`; `Get_Labs_DoesNotListLab15`
removed; `CanonicalQuery_FromTabPathsLink_OmitsTab` removed (plan: `tab=paths` opens Paths).

**Manual verification**, recorded by the review round: Chromium, CSP enforced, no console error;
the Paths tab at 320, 375, 768, 1200, 1440 px, both themes, reduced motion; playback, tab switches
keeping progress; `try-variance-hits-zero` highlights paths and a non-zero share; the card, menu and About in en, es and uk;
Methodology in en, es and uk; determinism (rule 6); the work level and caps (rule 7).

## Architecture docs at merge

- `quant/labs/lab15-heston-and-stochastic-volatility.md`: *Page* gains the Paths tab, the tabs, the
  listing, the measured level, caps and `SmileItemWeight`; *Manual browser checks*.
- `quant/lab-framework.md`, *The layout table*: version 18 and *The Heston paths kind's table*.
- `quant/frontend.md`, *Methodology and About*: LAB15 in *Available now*.
- Doc 05 LAB15: the measured work level and the `paths` default (DEC-581); `quant/status.md`: LAB15
  done; its es/uk page text open (DEC-455).

## Plan

Quant.Web inside out, as Q-036 and Q-069; no `*.Sdk`, endpoint, migration, published SDK contract
or deployment order.

- **Start gate (main agent, before wave 1).** After Q-067, Q-068 and Q-069 merge, rebase onto
  `main`; (a) re-check every *(Q-067)*, *(Q-068)* and *(Q-069)* member, Q-069's caps as merged (if
  they differ from 40 and 41, *Caps* keeps their ratio), the Q-069 tests named in
  *Acceptance* and where Q-067's `paths` default is declared; (b) v17 and kind 17 still the highest, else renumber task 1; (c) nothing is measured before wave 1: rule 7 runs in the review round on the finished page
  (`l15p-` cases), and the waves build on *Contracts*' provisional constants; (d) product-owner drafts every island
  text into the copy: the Paths canvas's and SVG's accessible names and summaries, the legend, the
  tab and playback announcement, the preview tag, the tooltips. Drift and values: one spec commit.
- **Canvas words** (tasks 1 and 7): `data-paths-axis-x`, `-axis-y`, `data-variance-heading`,
  `data-variance-axis-y`, `data-label-theta`, `data-terminal-heading`, `data-terminal-axis-x`,
  `data-label-strike`, `-strike-below`, `-strike-above`, `data-counter-below`, `-above` ({0}),
  `data-tag-preview-wide`, `-narrow` ({0} N, {1} paths), `data-tag-updating`.
- **One-way doors**: layout v18 (task 1), the listing (task 8). **Review round, not a task**: rule 7
  with the `l15p-` cases (a value that moves is a constant edit; a level below 200 x 252 goes to product-owner), rule 1's flip
  StepCount, rule 6, the ui-check run, *Manual verification*.
- **Shared files** each in one task, except `Lab15PathsChartModel.cs` (2, then 4),
  `StageLayoutTests.cs` (1, then 4), `Lab15ControlsTests.cs` (2, then 7) and
  `QuantBffHostTests.Lab15.cs` (8, then 7). Task 8 draws the card through Q-069's Smile session and
  frame, which tasks 5 and 7 extend without changing their signatures. Task 2 regenerates
  `docs/.index` (glossary). **Test sizes**: paths <= 100, steps <= 52, T <= 1 unless about the
  defaults; levels and caps injected.

## Tasks

Waves: Wave 1: 1, 2, 3 - Wave 2: 4, 5, 6, 8 - Wave 3: 7

- [x] 1. Stage module: `StageLayout` v18, `KindHestonPaths`, its indices, geometry header and flags;
  `core.js` v18; `kinds/heston-paths.js`, registered in `lab-stage.js`; version literals to 18;
  `QuantBffHostTests.StageModules.cs`. Tests: `Version_IsTheStartGateVersion`, the version
  assertions. **One-way door: layout version.** - Depends on: none
- [x] 2. Text, plain types, engine values: `Lab15Text`'s Paths members (copy, start-gate texts,
  `PathsWorkWarning`, `StepsRungName`), `CatalogueText`'s question and prerequisites and
  `MethodologyText.StreamsLab15` with Es/Uk, the glossary, `ChartTitleWidths`, `Lab15Controls` (K/S₀,
  both ladders), `Lab15Axes`' Paths group, `Lab15PathsChartModel.cs` with only the static `AxesFor`
  and `DensityMax`; `ILab15Computation`'s three path accessors with `Lab15RunComputation`'s delegation and the existing fakes updated (a fake without a run throws `NotSupportedException`); LabEngine's provisional `PathsWorkWarningLevel` (126 000) and the `paths` default as
  DEC-581's constant expression, tests pinning 2 000 re-checked. Tests: every `Lab15ControlsTests` name but
  `PathsControls_RenderOnlyOnPaths`; every `Lab15TextTests`, `CatalogueTextTests`, `QuantTextTests`,
  `MethodologyTextTests`, `ChartTitleWidthsTests` entry; `Axes_SpotAndLogFromParametersOnly`,
  `Axes_WithoutSnapshot_FromTheoryAndStaticRanges`,
  `Variance_AxisIsLargestOfFourThetaTwoV0AndStoredPathsMax`,
  `DensityMax_IsTallestBarOrDensityPeakTimesOnePointOne`, `PathAccessors_OnPaths_ReadTheRunsDrawnPaths`, `Spot_BeforePathsTabActive_Throws`. - Depends on: none
- [x] 3. Tooling: `measure.mjs`' `l15p-` cases (rule 7, memory once) and README rows; `check.mjs`'
  lab15 `tab=paths` case. No unit tests. Mechanical: yes - Depends on: none
- [x] 4. `Lab15PathsChartModel` completed (paths on `GridFor`, zero flags, histogram, counters,
  density, θ line, K and its chevron, flags, preview, `NotComputed`, `Pack` with reused buffers; the paths read through `ILab15Computation`'s accessors, its tests' `PathsComputation(Lab15Run)` fake as LAB10's `HedgeComputation`, recording the highest path and step read), its
  dispatch in `Lab15ChartModel`, kind 18 in `Lab15StageSvg`, `Lab15StageLegend`'s Paths items. Tests:
  every other `Lab15PathsChartModelTests` name,
  `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`. - Depends on: 1, 2
- [x] 5. `Lab15Session` on Paths (hooks table, per-tab progress, rule 1, *Caps*, held axes from
  `AxesFor`, Paths Try this, the level seam, no `AdjustLink`) and `Lab15RunComputation.Fill`. Tests:
  every `Lab15SessionTests` and `Lab15RunComputationTests` name (with
  `TryThis_EveryPathsItem_IsAtOrBelowPathsWorkWarningLevel` and
  `Fill_OnSmile_CompleteFill_PassesIntMaxValueWithoutCeiling`; levels and caps injected or related). - Depends on: 2
- [x] 6. `Lab15ReadoutRoll`'s Paths readouts, reasons (with `Lab15Text.PayoffsNoSpread` for `NoSpread`) and `PhoneStrip`; `Lab15Readouts.razor`'s check
  block with Feller under its Q badge. Tests: every `Lab15ReadoutRollTests` name. - Depends on: 2
- [x] 7. Island: `Lab15StageFrame` (Paths), `Lab15Lab` (`LabTabs`, `LabPlaybackBar` on Paths, the
  announcement; the frame's `FillPolicy` from `session.PreviewItemCap`, question 25), `Lab15Panel` (Paths controls, rung name, `LabWorkWarning`), `Lab15Stage` (canvas
  words), `Lab15WhatYouSee`. Tests: every `Lab15StageFrameTests` name,
  `PathsControls_RenderOnlyOnPaths`, every `Get_Lab15_*` name. - Depends on: 4, 5, 6, 8
- [x] 8. Listing: `LabCatalogue`, `Lab15Preview.razor`, `LabPreview`'s case, the Labs menu, About,
  Quant.Bff `Methodology.razor`'s `StreamsLab15`; `Get_Labs_DoesNotListLab15` removed. Tests: every
  `LabCatalogueTests` name and every other `QuantBffHostTests` name. **One-way door: the listing.** -
  Depends on: 2

## Open questions

- 1 fill weight? One item per path-step, `WorkTotal` and the level in path-steps - default proposed by tech-lead (exact, as LAB08 and LAB10); the warning wording by product-owner.
- 2 model sliders on Paths? Prefix preview, `maturity`, `steps`, `paths` held - decided by product-owner (DEC-317), feasible per tech-lead; **gate**: rule 7.
- 3 steps control? Ladder with named rungs, 126 "every 2 days" - decided by product-owner (LAB10's named frequencies).
- 4 the copy? Confirmed with corrections; "імпліцитна волатильність", LAB11's "імплайд" its own Tier 0 PR - decided by product-owner (glossary).
- 5 caps on two tabs? Path-step caps, Smile items weighted by `SmileItemWeight` - decided by tech-lead (TL-1, TL-2).
- 6 default paths? DEC-581 - decided by product-owner (P1, TL-3); provisional level and the expression form by tech-lead; ladder extended to 200 by product-owner (amended DEC-581).
- 7 transitions? DEC-582 - decided by product-owner (P3, SR-3, TL-4, TL-5).
- 8 preview or hold? DEC-583 - decided by product-owner (P2); the threshold a default proposed by product-owner.
- 9 the path grid? `GridFor`, SVG thinned by `SvgPointIndices` - decided by tech-lead (TL-6).
- 10 the variance axis? Rule 2's data exception, line at θ - decided by tech-lead (SR-4, SR-5, TL-7, TL-8).
- 11 axes before a snapshot? `Lab15Theory.For` and Q-068's static ranges - decided by tech-lead (TL-9).
- 12 readouts above the level? Only the Monte Carlo ones "—" - decided by tech-lead (TL-10).
- 13 off-rung steps? DEC-585 - decided by product-owner (P4), the method by tech-lead (TL-11, TL-12).
- 14 Methodology? DEC-586 - decided by product-owner (P5, P6; SR-1, SR-2, TL-13).
- 15 work warning? DEC-587 - decided by product-owner (P8; SR-7, TL-14).
- 16 histogram axis, counters, K? DEC-73, LAB08's counters, DEC-584; spot clipped - decided by product-owner (P7) and tech-lead (TL-19, TL-20).
- 17 tooling and determinism? Rule 7's cases, rule 6 - decided by tech-lead (TL-17, TL-18).
- 18 Feller on Paths? Under the readouts' Q badge - decided by product-owner (Q-069 P4).
- 19 check strike symbol? K on every LAB15 string; K\* stays LAB12's - decided by product-owner.
- 20 a nonzero quadrature bound on Paths? A separate muted line, `Lab15Text.QuadratureBound`, hidden at 0 or below the price's precision; error in SEs unchanged - decided by product-owner (DEC-588).
- 21 Smile caps 40/41 after Q-067's re-cut into 41 items with a phi ceiling - decided by tech-lead (2026-10-30).
- 22 how the page reads the drawn paths? `ILab15Computation` gains `Spot`, `Variance` and `ReachedZero`, as `ILab10Computation`; task 2 owns the seam so every fake builds from wave 1 - decided by tech-lead (start gate, 2026-10-31).
- 23 the island texts (accessible names, summaries, announcement, progress, tags, legend, tooltips)? The copy's *Island texts (start gate)* - default proposed by product-owner (start gate (d), 2026-10-31); the error tooltip says unsigned, as `Lab15PathsSnapshot.CheckError`.
- 24 the error in standard errors at standard error 0 (`NoSpread`)? "The discounted payoffs have no spread: every path pays the same.", `Lab15Text.PayoffsNoSpread` - decided by product-owner (precedent `Lab10Text.PayoffsNoSpread`, 2026-10-31).
- 25 a Paths model-drag preview that stops at N? A provisional Paths frame fills at most `PreviewPathCount` paths through a new `LabSession.ProvisionalUnitLimit` hook (null by default, every other lab unchanged), overridden by `Lab15Session` on Paths; the tag shows `Prefix`; the island's `FillPolicy` uses `session.PreviewItemCap` - decided by tech-lead (task 5 report, 2026-10-31); tests `Refresh_ModelDrag*` in `Lab15SessionTests`.
- 26 the above-level readouts' reason? `LabText.AboveLevelReason` before live, `LabText.Computing` once live; `AboveLevelCaption` is the charts' - decided by tech-lead (spec correction keeping task 6's code; precedent `LabSession.cs` 24-27, `Lab03ReadoutRoll`, 2026-10-31).
- 27 the work level below DEC-581's floor? Level 25 200, default paths 100, `try-few-paths` removed - default proposed by product-owner (amended DEC-581, review R1-1).
- 28 the Paths drag cost at the defaults? A residual for the engine follow-up owed by Q-069; caps unchanged - decided by tech-lead (review R1-2).

## Review

Round 1 (2026-10-31), `review=none` with the range selecting `security-reviewer`: **PASS**, no
findings (no endpoint, route, CSP, cookie or secret; `heston-paths.js` has no DOM-string sink,
fetch or storage). Before it, the island's above-level caption (*Contracts*, question 26) was
added as a fix (`HestonPathsFlagHasCaption`, bit 4 of [23], layout still v18).

### Measurements (rule 7, rule 1, rule 6)

x6, Release, Chrome 156 headless, Intel UHD 630; worst of 3 repeats unless stated; budget 500 ms.

| N path-steps | Seed change, worst click | Seed, warm clicks | xi release |
|---|---|---|---|
| 25 200 (100 x 252) | 466 / 507 / 492 (median 492, marginal) | 328-373 | 267 |
| 50 400 (200 x 252) | 570 / 550 / 538 (fail) | 422-482 | 267 |
| 75 600 (300 x 252) | median 611 (fail) | 433-487 | 379 |
| 126 000 (500 x 252) | ~700 (fail) | 524-571 (fail) | 482 |

- The seed change decides the level; below 50 400 it is mostly fixed cost (cold first click
  90-170 ms plus the cross-fade). By LAB10's reading the level is 25 200, below DEC-581's floor
  of 50 400, which returns the default paths to product-owner.
- Caps: hold frames p50 95-100 ms, refill p95 130-200 ms, ~2 µs per path-step; the preview at the
  defaults is 50 paths and the drag's work p95 160-206 ms, of which an s0 drag (no fill) is already
  p95 134 ms: ENG-61's 33 ms is missed by fixed per-frame cost, not by the caps. Worst corner
  30.24 M path-steps: 60.9 s over 608 hold frames. Memory at the maximum: WASM 55 MB, renderer
  peak 152 MB (limit 256 MB).
- Rule 1: the preview count falls below 10 only above StepCount 2 000; the maximum is 1 512, so a
  model drag never holds (1 512 steps previews 13 of 1 000 paths).
- Rule 6: browser and desktop .NET agree at the defaults and `try-variance-hits-zero` (estimate,
  SE, error in SEs, zero counts, 40 bins and drawn flags identical).
- ui-check: 136 pass, 8 fail, all `tab=paths` no-script: "Spot S" outside its span and wider than
  its `ChartTitleWidths` entries at 320/360/768; SVG stand-in about 10 px taller than the canvas.
- Manual verification: passed at 320-1440 px, both themes, reduced motion, CSP enforced, playback,
  tab switch, both Paths Try this items, above-level state, card/menu/About/Methodology in en, es
  and uk. Seen: "1 paths lie below" (summary plural), grey legend swatches in the no-script render.
- `l15p-flick-paths-*` measures nothing (on Paths `t` counts paths, the flick fills none): replace it.

### Findings and decisions

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1-1 | major | rule 7, `Lab15.PathsWorkWarningLevel` | measured level 25 200, below DEC-581's floor 50 400 | decided by product-owner: level 25 200 (median of 3, cold click included), default paths 100, `try-few-paths` removed (amended DEC-581); fixed (e63d6f18) |
| R1-2 | major | `Lab15Run.Assemble`, `Lab15PathsRun.Theory` | the defaults' Paths drag misses ENG-61: xi drag p95 160-206 ms, s0 drag p95 134 ms; a full `Lab15Theory` on every snapshot and a second one in the Paths run after any model, s0, rate or kstar change | residual (tech-lead): the engine follow-up owed by Q-069 (R1-5) takes it; caps unchanged |
| R1-3 | minor | `Lab15PathsChartModel.Write`, `Pack` | per-frame model and pack work suspected | rejected (tech-lead): 25 300 O(1) reads, 40 bins, 161 density points, small against the frame |
| R1-4 | minor | `ChartTitleWidths`, `Lab15StageSvg` | ui-check: "Spot S" outside its span and over its width entries at 320/360/768; no-script SVG about 10 px taller than the canvas | fixed (79c0f110): entry measured (3.05, 2.25, 2.25); the SVG's three Paths charts share one title column, as the canvas's one gutter; ui-check `^lab15` 144 pass |
| R1-5 | minor | `Lab15Text.PathsSummary` | "1 paths lie below" | fixed (e63d6f18), `PathsSummary_OnePathBelowRange_IsSingular` |
| R1-6 | minor | no-script legend | grey swatches for "Simulated paths" and "Variance reached 0" | fixed (79c0f110): computed colours were right; the 1 px swatch at the others' alpha read grey, now LAB10's `--quant-stroke-line` stroke at full alpha (the variance paths' swatch too) |
| R1-7 | minor | `measure.mjs` `l15p-flick-paths-*` | measures nothing on Paths | fixed (e63d6f18): `l15p-seed-default-*`, a seed change at 100 paths |

Residual (ENG-61, Paths): at x6 at the defaults a model drag previews the first 50 paths at about
5-6 fps and an s0 drag runs at about 7 fps; most of the cost is fixed per frame, not the preview
fill (25-30 ms). The caps stay: `PreviewItemsPerFrame` 20 000 (N = 50 at 252 steps; N >= 10 up to
StepCount 2 000, so the preview never holds within the ranges) and `HoldItemsPerFrame` 50 000. The
engine follow-up owed by Q-069 also takes: the theory computed once per change of its inputs and
shared by `Lab15Run` and `Lab15PathsRun`, a measured split of a Paths frame, and a re-measure with
the `l15p-` cases, revising the caps' doc comments.

Round 1's fixes were verified from their diffs; no round 2: no reviewer owned a blocker or a
major (R1-1 and R1-2 came from the measurements, not a reviewer).
