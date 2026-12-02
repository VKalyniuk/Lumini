# Q-069 - The LAB15 page, Smile tab

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/01-Solution-Structure.md
- **Copy:** [Q-069-lab15-page-smile.copy.md](Q-069-lab15-page-smile.copy.md)

Tier 2: it publishes a public path (`/labs/heston-and-stochastic-volatility`, DEC-448) and adds a
chart kind to the stage module's layout table.

Set plan: Q-062, *Set plan* (DEC-456). The engine is **Q-067** (`spec/Q-067-lab15-model-pricer-and-smile`);
members marked *(Q-067)* exist only there until it merges. **Q-070** (`spec/Q-070-lab15-page-paths`)
adds the Paths tab and lists the lab. Q-067's code starts after this spec passed review; this
spec's code starts after **Q-067 merged**, on this branch rebased onto `main`, behind a start gate
(task 1) that re-checks every *(Q-067)* member, the layout version and kind number, and the work
level (rule 2). LAB15 is not listed until Q-070 merges (DEC-33). Decisions: DEC-561..580.

Precedents: LAB12 for the page shell, the shared-model line and percent controls; LAB11
(`Lab11Session`, `Lab11ChartModel`) for staged items, held views and data-derived scales.

## Problem

After Q-067 the engine computes LAB15's smile, term structure and surface, but no page shows them:
no route, island, session, chart model, stage kind, panel, readouts or copy exist for LAB15 in
Quant.Bff or Quant.Web. The page's lesson - which parameter shapes the smile (doc 05 LAB15, LAB15-6)
- is nowhere.

## Outcome

- `/labs/heston-and-stochastic-volatility` renders LAB15 with the Smile view: the shared-model line
  with the Q badge, the smile chart, the term structure and the surface heatmap, the Feller readout,
  the ATM volatility and skew readouts, the panel with the eight model controls, presets, the Smile
  Try this, the paper header (Heston 1993), Theory, What you see and Caveats.
- Every value on the page comes from `Lab15Snapshot` *(Q-067)*; nothing on it depends on the seed
  (FIN-04). A link with `tab=paths` opens Smile with ENG-42's notice naming "Tab" (Q-067 R3).
- The page is reachable by its path and prerendered by the BFF, but no catalogue card, Labs-menu
  entry or About line lists it (DEC-33; Q-070 lists it). Its title and Methodology paragraph exist in
  English, Spanish and Ukrainian (DEC-561).
- LAB01-LAB14's pages and charts are unchanged except the layout version they assert.

## Out of scope

- **The Paths tab** and its controls (`kstar`, `paths`, `steps`), the tab bar, the playback bar, the
  catalogue card, its question and prerequisites (en/es/uk), `Lab15Preview` and `LabPreview`'s case
  (tech-lead, A3), the listing, the Paths stream in Methodology (Q-070).
- **Spanish and Ukrainian page text** (DEC-455: the Tier 0 recipe after Q-070 merges).
- **A 3D surface** (DEC-331), **a tooltip** (no `pointer` hook, as LAB12), **a LAB11 refactor**.

## Contracts

No `*.Sdk` and no endpoint: the contract is the public path, the page and island, the layout
version, and the plain C# types below. Page text is in the copy file, verbatim, for `Text/Lab15Text`,
`Formulas.Lab15*`, `CatalogueText`, `MethodologyText` and their text tests; this spec cites its
sections in *italics*.

### Page and island

- Quant.Bff `Components/Pages/Labs/HestonAndStochasticVolatility.razor`, `@page
  "/labs/heston-and-stochastic-volatility"` (`Lab15.Slug` *(Q-067)*), in
  `CarrMadanAndFftPricing.razor`'s shape: title and description from `Lab15Text`, the static h1, the
  no-script notice, the island, *Caveats*; noindex, the per-request nonce, no cookie, no new CSP
  source. **One-way door: the public path.**
- **Paper** (DEC-454, DEC-418, DEC-419): `LabPaper` over `Lab15Text.Paper` (*Paper*), plain text, no
  link, no language note (English).
- The island `Labs/Lab15HestonAndStochasticVolatility/Lab15Lab.razor` and its set: LAB12's files
  with `Lab12` -> `Lab15` (`ILab15Computation`, `Lab15RunComputation`, `Lab15Result`,
  `Lab15Session`, `Lab15StageFrame`, `Lab15ChartModel`, `Lab15Controls`, `Lab15LinkNotices`,
  `Lab15ReadoutRoll`, `Lab15ModelLine`, `Lab15Panel`, `Lab15Stage`, `Lab15StageSvg`,
  `Lab15StageLegend`, `Lab15Readouts`, `Lab15WhatYouSee`, `Lab15TheoryBlock`) without
  `Lab12GridFacts`, `Lab12StrikePrice`, `Lab12Timing`, `Lab12Timings` and a preview, plus
  `Lab15Feller.razor`. No tab bar while the page has one tab; no `LabPlaybackBar` and no playback
  shortcuts on Smile (Q-032 C2). The y-title constants and `ChartTitleWidths` entries as Q-029 SR-1;
  `ui-check/check.mjs` `PAGES` gains `{ id: 'lab15', path: '/labs/heston-and-stochastic-volatility', ... }`.
- **Shared-model line** (FIN-05, FIN-03; as `Lab12ModelLine`): one line directly above the stage, its
  heading, from `Session.Parameters`, after the Q badge (*Model line*).
- **Title and Methodology in three languages** (product-owner, P3, P5; DEC-561):
  `CatalogueText.Lab15Title` and its line in `Title(labId)`, overridden in `CatalogueTextEs` and
  `CatalogueTextUk`; `MethodologyText.StochasticVolatility` (the body only), overridden in
  `MethodologyTextEs` and `MethodologyTextUk` (*Catalogue title and Methodology in es/uk*).
  `Methodology.razor` renders it after `FourierPricing`. The glossary
  (`docs/Quant/spec/09-translation-glossary.md`) carries the title, terms and names.
- **`LabSlider.SecondaryText`** (tech-lead, A2): optional `[Parameter] public Func<double, string>?
  SecondaryText`; when set, `<span id="@SecondaryId" data-slider-secondary class="font-mono
  text-caption text-text-muted">@SecondaryText(Value)</span>` follows the field and the field's
  `aria-describedby` gains its id; it re-renders with every drag frame. `ControlSpec` unchanged.

### The per-lab contract (Q-019 DEC-113)

- `ILab15Computation : ILabComputation<Lab15Parameters, Lab15Snapshot>` and nothing else.
  `Lab15RunComputation.Fill(target, maxItems)` on Smile calls `Run.Fill(target, maxItems)` when
  `maxItems` is `int.MaxValue` (the complete fill, `LabSession.cs:608`), else `Run.Fill(target,
  maxItems, ceiling)`; the ceiling is a constructor parameter defaulting to
  `Lab15Session.SmileCharacteristicFunctionsPerFrame`, injected by tests as `FillPolicy`'s caps.
- `public sealed record Lab15Result(Lab15Snapshot Snapshot, Lab15Parameters Parameters)`.
- `public sealed class Lab15Session : LabSession<Lab15Parameters, Lab15Snapshot, Lab15Result,
  ILab15Computation>`: shell as `Lab12Session`, staged items and held axes as `Lab11Session`; no
  `gridWarningExponent`, no `GridWarning`; work level `public const int SmileWorkWarningLevel = 41`
  (`Lab15Run.SmileMax`, rule 2); caps `PreviewItemsPerFrame = 40` (`Lab15Run.SmileMaturityItemCount`,
  the smile and term items) and `HoldItemsPerFrame = RefillItemsPerFrame = 41` (rule 1); `public
  const int SmileCharacteristicFunctionsPerFrame`, 1 000, set by the review-round measurement below the
  defaults' 7 973 phi (Q-067 Domain 3): ENG-61 missed at the defaults (tech-lead, DEC-565). `HasProgress` follows the tab through Q-067's `ProgressMaxOf`;
  Q-070 changes nothing here.
- Hooks as `Lab12Session`'s with LAB15's types, except:

  | Hook | LAB15, Smile |
  |---|---|
  | `SizeOf`, `WorkTotal` | 41: the 40 maturity items, then the surface item (Q-067 R2) |
  | `TransitionBetween` | the eight model parameters morph; a preset morphs; `tab`, `kstar`, `paths`, `steps` ask for none on Smile; the seed cross-fades, as on every lab (tech-lead); a drag none |
  | `IsContinuous` | the eight model sliders continuous |
  | `ControlSpecOf` | `Lab15Controls`' spec; scale 100 and unit % for `rate` (Q-044, DEC-396); v₀ and θ unscaled (rule 6) |
  | `MessageFor` | `OutOfRangeMessage` for the scaled `rate`, as LAB12 |
  | `AdjustLink` | `tab=paths` opens Smile with `tab` rejected (ENG-42's notice naming "Tab"), the Paths keys kept (Q-067 R3) |
  | `OnMoveStarting`, `OnMoveEnded` | rule 3 |

  No `steps` hook (tech-lead, A4). `Lab15Controls` gives `tab`, `kstar`, `paths` and `steps` a
  `ParameterLabel` (*Panel*; DEC-564).
- `public readonly record struct Lab15Axes(double VolatilityMin, double VolatilityMax, double
  MaturityMax)`: `AxesFor(parameters, snapshot, surface)` (rule 3).
- `Lab15StageFrame` as `Lab12StageFrame`: `BuildModel(shown)` on `Session.HeldAxes ?? AxesFor(...)`
  and `markHeld: Session.IsContinuousMove` (as `Lab10StageFrame`); `IsBehind(model) =>
  model.HoldsSurface && !model.MarksHeldSurface` (as `Lab07StageFrame`).
- `Lab15ChartModel` keeps the last complete smile, term structure and surface (as `Lab11ChartModel`'s
  held surfaces): `bool HoldsSmile` (`Ready` < 40: smile, term and surface drawn from the held ones),
  `bool HoldsSurface` (`Ready` < 41, drawn from the held surface); `Update(snapshot, parameters,
  axes, compact, bool markHeld)` stores `MarksHeldSmile = HoldsSmile && markHeld` and
  `MarksHeldSurface = HoldsSurface && markHeld`; `Pack(bool updating)` sets `SmileFlagSmileHeld` /
  `SmileFlagSurfaceHeld` when marked and writes TagKind `None` then, else `Updating` or `None` as
  before. `IsBehind` unchanged (`HoldsSmile` implies `HoldsSurface`).

### Stage module: the smile kind

- Layout version 17 and `KindSmile = 17` (tech-lead, TL-1: main is at layout v16 - `KindJoint` 15
  Q-064, `KindRegression` 16 Q-066 merged), in `wwwroot/js/lab-stage/core.js` and `StageLayout`, in
  one commit; the start gate re-checks that v16 is still current. A new
  `wwwroot/js/lab-stage/kinds/smile.js` default-exports `{ kinds: [KindSmile], sameShape, between,
  measure, draw, yTitles }`, built like `kinds/fourier.js`, registered in `lab-stage.js`.
- **Heat cells** (tech-lead, TL-2): smile.js imports `heatRamp` and `heatColor` from `core.js` and
  draws its own cells, hatch and colour bar, as `kinds/regression.js` does (Q-066);
  `kinds/local-volatility.js` is unchanged. The one extraction: `core.js` `drawTag`'s pill painting
  becomes the export `drawPlotTag(context, plot, text, opacity)`, which `drawTag` calls with no
  change in output (A1). No kind imports another kind.
- **Held panels** (A1, DEC-531 as amended): with flag bit 3 smile.js paints the surface cells and
  hatch at `alpha * HeldSurfaceAlpha` (0.45, as fourier.js `ProvisionalAlpha`), not the axes or
  heading, and draws with `drawPlotTag` at the surface plot's top right the canvas's
  `data-tag-surface-held-wide` or, below 768 px (core's `wideQuery`), `data-tag-held-narrow`, full
  opacity, no fade. With bit 4 it dims the smile and term lines and markers the same way and tags
  each panel alike: `data-tag-smile-held-wide`, `data-tag-term-held-wide`, narrow
  `data-tag-held-narrow` (*Chart titles*; `Lab15Text.SurfaceHeldTagWide`, `SmileHeldTagWide`,
  `TermHeldTagWide`, `HeldTagNarrow`, on the canvas in `Lab15Stage.razor`). Compact never draws a
  tag; `Lab15StageSvg` ignores both bits; nothing is announced.
- Int32 entries (`LayoutLength` 24, the shared header untouched; [6] Progress = 41 (`SizeOf`); [11]
  Prefix = `Ready` of the drawn snapshot (below 40 while smile and term are held, 40 while only the
  surface is, else 41); [15] and [17]..[22] are 0):

  | Index | Entry | Index | Entry |
  |---|---|---|---|
  | [2] | SmileStrikeCount (57) | [3] | SmileMaturityCount (3) |
  | [4] | TermPointCount (40) | [5] | SurfaceStrikeCount (29) |
  | [7] | SurfaceMaturityCount (20) | [8] | UndefinedCount (the drawn `Lab15Surface.UndefinedCount`) |
  | [9] | SmileOffset (3 x 57: volatility, NaN = undefined, a gap) | [12] | TermOffset (40 x 2: maturity, volatility) |
  | [13] | SurfaceOffset (20 x 29 volatilities, NaN = masked) | [14] | MarkersOffset (ATM at T, IV at 0.9 and 1.1 at T) |
  | [16] | SmallPlotHeight (as LAB12) | [23] | Flags: bit 0 NoData, 1 HasUndefined, 2 Compact, 3 SurfaceHeld (`StageLayout.SmileFlagSurfaceHeld = 8`), 4 SmileHeld (`SmileFlagSmileHeld = 16`) |

  Surface cell (j, i), j = 1..20, i = 0..28, covers K/S₀ = 0.7 + 0.025 i ± 0.0125 clipped to
  [0.7, 1.4] and T from T(j−1)/20 to T j/20. Geometry header (Float64): MoneynessMin (0.7),
  MoneynessMax (1.4), VolatilityMin, VolatilityMax, MaturityMax (T), √θ, √v₀, ScaleMin, ScaleMax (the
  heatmap's colour range = the volatility axis).
- `measure`: the smile chart as the main plot; below it a small pair from `measureSmallPair` - term
  structure left, surface right - side by side from 768 px, as LAB12. **Compact mode** draws the
  three smiles only.
- **Tweens**: `sameShape` requires the same counts; `between` lerps the header, the smiles, the term
  structure, the surface values and the markers; a NaN in either end is the target's (no lerp
  through a gap); flags and counters are the target's.

### The charts

Titles, headings, labels and the caption are in *Chart titles*.

- **Smile** (stage): x over [0.7, 1.4], ticks every 0.1; y in percent over the axes' range. Three
  `theory`-role lines, T solid, T/2 dashed, T/4 dotted, each labelled at its right end (no
  colour-only distinction, 2.6); gaps where undefined. A 1px dashed `text-muted` vertical at 1
  labelled; dots at 0.9 and 1.1 on the T line (the skew readout's points).
- **Term structure** (small, left): heading with the Q badge; x over (0, T]; y as the smile's; the
  40-point line; a labelled dashed horizontal at √θ; a labelled dot at (0, √v₀).
- **Surface** (small, right): heading with the Q badge; x as the smile; y maturity; the 20 x 29 cells
  on the heat ramp over [ScaleMin, ScaleMax] with the colour bar, masked cells hatched; the caption
  when [8] > 0.

### The panel

In definition order with Q-067's ranges, labels in *Panel*: S₀ step 1; r step 0.1 in percent; v₀
and θ step 0.0025, each with `LabSlider.SecondaryText` = `Text.Lab15.ApproximateVolatility(v)`
(cached delegates; DEC-452); κ step 0.1; ξ step 0.01; ρ step 0.05; T step 0.05. The Paths tab's
three controls are not rendered (Q-070).

### Behaviour rules

1. **Fill, staged** (Q-067 R2, DEC-531 as amended; tech-lead, A1). Forty-one items: the 40 maturity
   items (smile and term structure), then the surface. During a continuous model drag each frame
   fills the maturity items up to `SmileCharacteristicFunctionsPerFrame`; the surface is never
   computed in a drag (a ceiling fill computes it only in a call of its own; tech-lead, DEC-566);
   where the ceiling stops the smile short (about 5 items a frame at the defaults, DEC-565), the smile and term structure are the last complete ones too, held
   together (the page never mixes maturities from two parameter sets); the surface is held alone or
   with them. Each held panel is **dimmed (DEC-45) with its own canvas-only, unannounced tag** at
   its plot's top right (*Chart titles*); no stage-level tag for this. On release each panel morphs
   in place and its dim and tag clear on the frame its data is complete; past 1 s DEC-46's Updating
   tag shows; announcements carry settled values only. A discrete change leaves panels behind,
   unmarked (DEC-46). If the review round's x6 measurement shows all 41 items fit one 33 ms frame at
   the defaults, `PreviewItemsPerFrame` becomes 41, nothing is held at the defaults, and the choice
   is recorded as a review fix.
2. **Before live**: always fill completely: `SizeOf` (41) is always at or below
   `SmileWorkWarningLevel` (41; tech-lead, TL-8); Q-070 replaces the constant with path-step units; the
   start gate re-checks it.
3. **Axes** (tech-lead, TL-6): x fixed. The volatility axis is the union of `Lab15Smile.VolatilityRange`
   *(Q-067)* and the drawn `Lab15Surface.VolatilityRange` *(Q-067)* (the held one during a drag) with
   √θ and √v₀, plus 10 % of its span at each end (as `Lab11ChartModel.SlicePaddingShare`), rounded
   out to whole percent. As LAB11: `OnMoveStarting` (model key) holds `AxesFor(Parameters,
   Shown.Snapshot, drawn surface)` as `HeldAxes`; `OnMoveEnded` clears them and always requests
   `Morph` (DS-12); while held, curves beyond the axes are clipped at the plot edges. Under reduced
   motion every change jumps. `MaturityMax` is T. With no defined value the axis is 10..30 % and
   NoData shows (*Readouts*).
4. **Badge** (FIN-03; product-owner, P4, DEC-563): the Q badge in the shared-model line, the two
   small charts' headings and the readouts block heading; the Feller readout sits in the readouts
   block under its Q badge and carries no badge of its own.
5. **Feller readout** (LAB15-4): *Readouts*' Feller lines, never clamping or warning a control.
6. **Variance labels**: the v₀ and θ fields show the variance (four decimals) and, through
   `LabSlider.SecondaryText`, the approximate volatility (*Panel*); a typed value is a variance.
7. **Readouts**: ATM implied volatility at T; skew at T (percentage points, signed); the Feller
   readout last; undefined values "—" with `NoImpliedVolatility`'s message. `PhoneStrip`: ATM, skew,
   Feller.
8. **Try this and presets**: the page lists the presets and only the Try this items without `tab
   paths` (DEC-274's rule, as LAB10); a Paths item reached by link opens Smile with the notice.
9. **Determinism** (default proposed by tech-lead, TL-11): at three states (defaults,
   `try-vol-of-vol`, ξ 1.5 ρ −0.95 T 3), browser against desktop .NET: each implied volatility within
   1e-9 relative where the out-of-the-money price is at least 1e-6 x S₀, else within 1e-6; the
   undefined cells identical except those whose price is within 1e-12 x S₀ of the floor.
10. **Methodology** (DEC-34): `StochasticVolatility` (*Methodology*).
11. **Formulas** (product-owner): in *Formulas*' order: the SDEs, Heston's price with its note, and
    Lewis's single integral under its lead.

## Domain

No aggregate, persistence or migration, and no LabEngine change.

## Acceptance

One line per test class; "as LAB12's:" names tests LAB12 has under the same name (`Lab12` ->
`Lab15`), "new:" starts the LAB15-only ones.

```
Kmg.Lumini.Quant.Web.UnitTests
StageLayoutTests (Labs/): Version_IsSeventeen, Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices (covers the smile kind)
every chart-model test asserting layout[StageLayout.VersionIndex]: asserts 17
LabSliderTests: new: Render_WithSecondaryText_ShowsItBesideTheField, RangeInput_WithSecondaryText_RendersTheNewValuesText, Render_WithoutSecondaryText_RendersNoSecondary
Lab15ControlsTests: ControlSpec_EveryLab15ModelParameter_HasOne, Sliders_HaveTheDecidedStepsAndUnits, RateShowsPercentAndStoresFraction, VarianceFields_ShowVarianceAndApproximateVolatility, PathsTabControls_AreNotRendered, NonRenderedParameters_HaveLabels
Lab15SessionTests: as LAB12's: FromLink_OpensParsedState, FromLink_InvalidKey_OpensDefaultWithNotice, Open_AtOrBelowLevel_FillsSynchronously, TypedValue_OutOfRange_IsRefusedKeepingLastValid, ShareUrl_IsAbsoluteLab15Link, ComputationError_SetsFailedAndKeepsLastSnapshot, HasProgress_IsFalse, CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutT; new: FromLink_TabPaths_OpensSmileWithTabNoticeAndKeepsPathsKeys, CanonicalQuery_FromTabPathsLink_OmitsTab, ModelDrag_RecomputesSmileAndTermEachFrameAndLeavesSurfaceUncomputed, ModelDragRelease_ComputesTheSurface, ModelDrag_HoldsTheAxes, ModelDragEnd_ClearsHeldAxesAndAsksForMorph, TransitionBetween_ModelAndPresetMorph_PathsKeysAskNone, TypedVarianceField_StoresVariance, PathsKeysAndSeedChange_FillNothingOnSmile, Preset_SetsTheFiveVarianceProcessValuesKeepsTheRest, TryThis_ListsOnlySmileItems, TryThis_SetsTheListedValuesAndKeepsTheSeed, Caps_PreviewFortyHoldAndRefillFortyOne, ModelDrag_PastTheCeiling_HoldsSmileAndTermUntilFortyItems
Lab15StageFrameTests: Step_PassesTheCappedItems, Reopen_WarmModelHandOver_DrawsWithoutRebuild, Step_ModelDrag_BuildsWithTheHeldAxes, Step_ModelDragRelease_DrawsWithMorph, Step_ModelDrag_PacksSurfaceHeldFlag, Step_ModelDragRelease_HoldsViewUntilSurfaceThenMorphs, Step_ModelDragReleasePastOneSecond_PacksUpdatingWithoutMark, Step_TypedValue_SurfaceBehind_HoldsUnmarked
Lab15ChartModelTests: Axes_UnionOfSmileAndSurfaceRangesWithHeadroomIncludesRootThetaAndRootV0, Axes_NoDefinedValue_IsTenToThirtyWithNoData, Smile_ThreeMaturitiesAt57Strikes_UndefinedIsAGap, Term_FortyPointsOverZeroToT, Surface_TwentyByTwentyNine_UndefinedIsMasked, Markers_AreAtmAndTheSkewPoints, UndefinedCount_IsPackedAndFlagged, Between_NaNEnd_TakesTarget, Compact_DrawsSmilesOnly, Svg_ProjectsAsTheModule, Pack_RoundTripsThroughTheNewLayoutVersion, Pack_ReusedBuffers_AllocateNothingPerFrame, Model_DoesNotDependOnSeed (LAB15-5), Update_SurfaceItemIncomplete_DrawsHeldSurface, Pack_HeldSurfaceDuringDrag_SetsSurfaceHeldFlagAndNoStageTag, Pack_HeldSurfaceAfterDiscreteChange_NoSurfaceHeldFlag, Pack_UpdatingWhileMarked_TagIsNone, Svg_SurfaceHeldFlag_DrawsNoMark, Update_MaturityItemsIncomplete_DrawsHeldSmileTermAndSurface, Pack_HeldSmileDuringDrag_SetsSmileHeldFlag, Svg_SmileHeldFlag_DrawsNoMark
Lab15RunComputationTests: new: Fill_FrameFill_PassesTheCharacteristicFunctionCeiling, Fill_CompleteFill_HasNoCeiling
Lab15ReadoutRollTests: Readouts_AreAtmSkewAndFeller, Readouts_UndefinedVolatility_DashWithReason, Feller_HoldsAndViolatedLabels (LAB15-4), PhoneStrip_IsAtmSkewAndFeller
Lab15LinkNoticesTests: RejectedKeys_NameTheirLabels
Lab15TextTests: Explanation_StatesWhatRhoXiKappaThetaDoToTheSmile (LAB15-6), Formulas_ShowHestonP1P2ThenLewisIntegral, Explanation_NamesTheCharacteristicFunctionThatLab12Inverts (LAB15-6), Undefined_ReasonsAreVerbatim, TryThisAndPresets_AreVerbatim, Paper_IsYearEssayAndCitation, SharedModelLine_YearSingularAtOneAndPercentRate, Feller_TextsAreVerbatim, Caveats_AreVerbatim, ApproximateVolatility_IsRootVarianceInPercentOneDecimal
MethodologyTextTests: Lab15_StochasticVolatility_IsVerbatim (en, es, uk)
QuantTextTests: For_EveryLanguage_ExposesEveryLabTextClass gains Lab15Text; Translation_SpokenPowers_AreInLanguageAndAgreeAcrossLabs counts 15 English lab classes (14 today); Translation_EverySubclass_OverridesEveryVirtualMember passes with the new CatalogueText and MethodologyText members
ChartTitleWidthsTests: the y-title lists carry the LAB15 titles

Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests (Lab15): as LAB12's: Get_Lab15_PrerendersTheIslandAsWebAssemblyComponent, Get_Lab15_PrerendersControlsDisabled, Get_Lab15_WithQuery_PrerendersThatState, Get_Lab15_InvalidQuery_PrerendersTheNotice, Get_Lab15_HasNoscriptNotice, Get_Lab15_CarriesNonceNoindexAndNoSetCookie, Get_Lab15_RendersTitlePaperExplanationAndFormulasOnTheServer, Get_Lab15_HasNoPlaybackBarOrPlaybackShortcuts, Get_Lab15_PaperCitationIsPlainTextWithoutScript; new: Get_Lab15_SharedModelLineCarriesTheQBadge (LAB15-5), Get_Lab15_SmallChartAndReadoutHeadingsCarryTheQBadge (LAB15-5; the Feller readout is a child of the badged readouts block), Get_Lab15_PrerendersSmileTermAndSurface, Get_Lab15_PrerendersTheFellerReadout, Get_Lab15_Defaults_SvgIsAtMost512KB, Get_Labs_DoesNotListLab15, Get_Methodology_HasStochasticVolatility
```

**Manual verification**, recorded by the review round: Chromium with the CSP enforced, no console
error; the three charts at 320, 375, 767, 768, 1200 and 1440 px, both themes, reduced motion; each
Smile Try this shows its claim (skew flips with ρ, deeper smile with ξ, flat term structure with κ 8,
falling term with v₀ 0.09, flat smile at ξ 0.01); masked cells at ξ 1.5, T 0.1; a drag at the
corner stays smooth, dims and tags each held panel, and morphs on release (rule 1); `drawTag`'s output
unchanged after the `drawPlotTag` extraction (any lab's Updating tag); determinism (rule 9).

**Review-round measurement** (not an answer; tech-lead, TL-10): at x6 by Q-029's method on the finished page (`measure.mjs`, `l15-` cases), recorded
in *Review*: p50 and p95 of one maturity item and of the surface item at the defaults and at the
worst capped corner (v₀ = θ 0.0025, κ 0.1, ξ 1.5, ρ −0.95; T 3 and T 0.1), and a drag frame's fill
under the ceiling. `SmileCharacteristicFunctionsPerFrame` is set to the largest value whose fill p95
fits 33 ms less the frame's other work, never below the defaults' 7 973 phi (if it must be, ENG-61
is missed at the defaults: a finding against Q-067 to tech-lead). A maturity item over 33 ms p95 at
the corner is a finding against Q-067 R2 (split a node set across items); a surface item over
100 ms likewise (split it by maturity row); a release over 500 ms is a residual, as LAB11; the
synchronous fill before live at a corner link is a load-time residual. It includes `Lab15Theory`'s
on-demand sets (up to 2 x 8 704 phi per snapshot, outside the ceiling); in a corner drag frame they
are a finding against Q-067 Domain 7 (compute them lazily).

## Architecture docs at merge

- `quant/labs/lab15-heston-and-stochastic-volatility.md`: *Page* (page and island, shared-model
  line, the three charts, the held panels, panel, Feller readout, the unlisted state), *Manual
  browser checks*.
- `quant/lab-framework.md`: *The layout table* - version 17 and a *The smile kind's table* heading;
  *The stage module* - `drawPlotTag`; the controls - `LabSlider.SecondaryText`.
- `01-Solution-Structure.md`: `Labs/Lab15HestonAndStochasticVolatility/` in Quant.Web.
- `quant/status.md`, *Not yet implemented*: "LAB15's Paths tab and listing follow in Q-070."

## Plan

Quant.Web inside out, as Q-066; no `*.Sdk`, endpoint, migration or deployment order.

- **Start gate (main agent, before wave 1).** After Q-067 merges, rebase onto `main`; (a) re-check
  every *(Q-067)* member and the counts 57, 3, 40, 29, 20; (b) v16 and kind 16 still the highest,
  else renumber task 1 and `Version_IsSeventeen`; (c) rule 2's level; (d) the product-owner drafts the island text (the charts' accessible names and SVG
  summaries, the legend, the announcement) into the copy. Drift goes into one spec commit. **Passed** on `main` at PR 228: no drift; `SmileMax` 41 = the level; island text drafted.
- **Canvas words** (tasks 1 and 6; *Chart titles*): `data-axis-strike`, `-volatility`, `-maturity`,
  `data-term-heading`, `data-surface-heading`, `data-label-atm`, `-maturity` ({0} T), `-root-theta`,
  `-root-v0`, `data-caption-undefined` ({0} n), `-one`, `data-tag-surface-held-wide`,
  `data-tag-smile-held-wide`, `data-tag-term-held-wide`, `data-tag-held-narrow`.
- **One-way doors**: layout v17 (task 1), the public path (task 6). **Review round, not a task**:
  *Manual verification*, rule 9, the ui-check run, and the *Review-round measurement* (`l15-` cases
  in `test/Quant/perf/measure.mjs`), which sets `SmileCharacteristicFunctionsPerFrame`; if all 41
  items fit 33 ms at the defaults, rule 1's switch is a review fix.
- **Shared files** each in one task, but `StageLayoutTests.cs` (1, then 4a); task 2 regenerates
  `docs/.index` (glossary). **Test sizes**: the defaults; no large runs.

## Tasks

Waves: Wave 1: 1, 2, 3 - Wave 2: 4a, 5 - Wave 3: 4b, 4c - Wave 4: 6. Task 4 split in three at its implementer's stop (about 3 500 lines in one unit; main agent, along the spec's own seams).

- [x] 1. Stage module: `StageLayout` v17, `KindSmile`, its indices, header,
  `SmileFlagSurfaceHeld` and `SmileFlagSmileHeld`; `core.js` v17 and `drawPlotTag`;
  `kinds/smile.js`, registered in `lab-stage.js`; version literals to 17. Tests: `Version_IsSeventeen`, the version assertions,
  `StageModulesTests`. **One-way door: layout version.** - Depends on: none
- [x] 2. Text and plain types: `Lab15Text`, `QuantText.Lab15`, `Formulas.Lab15*`, `CatalogueText`
  and `MethodologyText` with Es/Uk, the glossary, `ChartTitleWidths`, `Lab15Controls`,
  `Lab15LinkNotices`, `ILab15Computation`, `Lab15RunComputation`, `Lab15Result`. Tests: every
  `Lab15ControlsTests`, `Lab15LinkNoticesTests`, `Lab15TextTests`, `MethodologyTextTests`,
  `QuantTextTests` and `ChartTitleWidthsTests` entry, the two `Lab15RunComputationTests`. - Depends
  on: none
- [x] 3. `LabSlider.SecondaryText`. Tests: the three `LabSliderTests`. Mechanical: yes - Depends on:
  none
- [x] 4a. `Lab15Axes`, `Lab15ChartModel`. Tests: every `Lab15ChartModelTests` name but the three
  `Svg_*`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`. - Depends on: 1, 2
- [x] 4b. `Lab15Session`, its `SmileCharacteristicFunctionsPerFrame` one value with
  `Lab15RunComputation.DefaultCharacteristicFunctionsPerFrame`. Tests: every `Lab15SessionTests` name. -
  Depends on: 4a
- [x] 4c. `Lab15StageSvg`, `Lab15StageLegend`. Tests: `Svg_ProjectsAsTheModule`,
  `Svg_SurfaceHeldFlag_DrawsNoMark`, `Svg_SmileHeldFlag_DrawsNoMark`. - Depends on: 4a
- [x] 5. `Lab15ReadoutRoll`, `Lab15Readouts`, `Lab15Feller`, `Lab15ModelLine`, `Lab15WhatYouSee`,
  `Lab15TheoryBlock`. Tests: every `Lab15ReadoutRollTests` name. - Depends on: 2
- [x] 6. Island and page: `Lab15StageFrame`, `Lab15Lab`, `Lab15Panel`, `Lab15Stage`; Quant.Bff's
  page and `Methodology.razor`; ui-check `lab15`. Tests: every `Lab15StageFrameTests` and
  `QuantBffHostTests` (Lab15) name. **One-way door: the public path.** - Depends on: 3, 4b, 4c, 5

## Review

review=none (owner's default): `security-reviewer` only, selected by the range (a `*.Bff` page and
browser JavaScript). The spec's review-round items - *Manual verification*, rule 9, the ui-check run
and the *Review-round measurement* - ran as well, by a general-purpose agent on the running page.

**Security, round 1:** PASS, no finding (query parsed only by `LabLink.Parse`, notices and formulas
from constants, `smile.js` draws only, no cookie, CSP source, route or secret).

**Measurement** (x6, Release publish, Q-029 method, median of 3; `l15-` cases in `measure.mjs`; ms):

| Case | frame p50 | frame p95 | release to final draw | longest task after release |
|---|---|---|---|---|
| `l15-drag-s0-default` (no fill: the frame's other work) | 14 | 41 | 272 | 36 |
| `l15-drag-xi-default` (40 maturity items, ceiling 10 000) | 3.8 | 178 | 463 | 108 |
| `l15-drag-xi-corner-t3` | 390 | 549 | 5 699 | 1 651 |
| `l15-drag-xi-corner-t01` | 300 | 415 | 4 223 | 1 731 |

Per item (scaled from a desktop harness, no in-page hook): defaults one maturity item about 3 ms
p50 / 16 ms p95, surface about 94 ms; corner 40-75 ms p50 / 200-400 ms p95, surface 1.6-1.7 s.
Not re-measured after DEC-565/566; the engine follow-up re-measures with the same cases.

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1-1 | blocker | `Lab15Session.SmileCharacteristicFunctionsPerFrame` | 40 maturity items take ~164 ms at the defaults; no ceiling at or above 7 973 phi fits 33 ms | decided by tech-lead (DEC-565): 1 000 phi; fixed (f61ffb63) |
| R1-1b | blocker | `Lab15Run.FillItems`, `FillPolicy.Plan` | under a ceiling a drag frame ran on into the surface item (0 phi) and reached Final mid-drag (also at the corner with 10 000) | decided by tech-lead (DEC-566): the surface only as a call's first item; fixed (f61ffb63) |
| R1-2 | major | `Lab15Run` maturity items | a corner maturity item over 33 ms p95 (Q-067 R2) | residual: engine follow-up |
| R1-3 | major | `Lab15Surface` | surface item 1.65-1.73 s at the corner, ~108 ms at the defaults (limit 100 ms) | residual: engine follow-up |
| R1-4 | major | release | release to final draw 5.7 s / 4.2 s at the corner, over 500 ms | residual, as LAB11 |
| R1-5 | major | `Lab15Run` snapshot, `Lab15Theory.Of` | theory on every snapshot, ~100-150 ms of a corner drag frame outside the ceiling (Q-067 Domain 7) | residual: engine follow-up |
| R1-6 | minor | `Lab15StageSvg` | SVG and canvas heights differ (ui-check Q047, 6 fails) | fixed (995c50cd): title width measured, nowrap heading, caption row and surface spacer; ui-check lab15 109/109 |
| R1-7 | minor | `smile.js`, `Lab15StageSvg` | smile end labels cover the curves and sit far from short curves | fixed (995c50cd): each at its curve's end, spread in the ends' vertical order |
| R1-8 | minor | end labels | "T = 0.03" against the legend's "T = 0.025" | fixed (995c50cd) |
| R1-9 | minor | `Lab15Readouts` | no space before the unit ("2.910pp"); "—" and Feller "0.09000" also flagged | space fixed (995c50cd); "≈" and "—" match LAB12, Feller follows the four-significant-digit rule: rejected |

Residual (ENG-61): at x6 the defaults' smile costs ~164 ms, so a model drag refreshes the smile and
term structure about every 8 frames, held and dimmed in between; the corner misses every budget.
The engine follow-up (a new Q spec): split a corner maturity item's node set and the surface item by
maturity row, make `Lab15Theory.Of` lazy, cut the per-phi cost, re-measure, raise the ceiling.

**Implementation choices** (main agent, LAB11 precedent): the volatility axis never goes below 0
(`Lab11ChartModel.SliceYAxis`; the corner's padded minimum is about −1.6 %), and a span that rounds
to nothing widens by 1 % at each end (`Lab15ChartModel.AxesFor`).

**Manual verification:** no console error or CSP violation at 320-1440 px, both themes, reduced
motion, no sideways scroll; every Smile Try this shows its claim (skew +2.910 to −2.435 pp with ρ
0.6, 7.671 pp with ξ 1.2, flat term with κ 8, falling term with v₀ 0.09, 0.0002 pp at ξ 0.01);
134 hatched cells at ξ 1.5, T 0.1; the held surface dims, tags and morphs on release (a held smile
and term were not captured on screen; covered by `Lab15StageFrameTests`); `drawTag` unchanged by code
(a pure extraction); rule 9 partial - prerender and live readouts match at the three states, the
1e-9 IV comparison has no in-page hook. Not checked: the SVG and canvas heights between 400 and
767 px, where the SVG gives each small plot its own label gutter, as LAB12.

## Open questions

- 1 tab bar with one tab? None until Q-070 adds Paths - decided by product-owner (a one-tab bar is a control that does nothing; the page is unlisted until then).
- 2 smile per drag frame? Staged (rule 1), all only if x6 shows they fit - default proposed by tech-lead, the dimmed tagged hold decided by product-owner (DEC-531); **gate**: the review-round measurement on the page, LAB11/LAB12 precedent (tech-lead).
- 3 telling the smiles apart? Dash and end label, all `theory` role - decided by product-owner (A11Y-05; all three are model output).
- 4 heatmap drawing? smile.js draws its own cells, hatch and colour bar over core.js's `heatRamp` and `heatColor`, as regression.js (Q-066); LAB11 untouched; only `drawPlotTag` is extracted - decided by tech-lead (from the code, TL-2).
- 5 the copy? Confirmed with corrections (essay paragraphs 1 and 2, `try-vol-of-vol`, the ξ bullet, What you see, Formulas) - decided by product-owner. Before merge every Try this claim is checked on the running page (manual verification).
- 6 held-surface mechanism? Flag bit 3 (bit 4 for smile and term), `HoldsSurface`/`MarksHeldSurface`, `drawPlotTag`, `IsBehind` as LAB07 - decided by tech-lead (A1).
- 7 the "≈ % vol" label? `LabSlider.SecondaryText` - decided by tech-lead (A2).
- 8 the card preview? Q-070's, with the card - decided by tech-lead (A3).
- 9 `steps` off a rung? No hook in Q-069 - decided by tech-lead (A4).
- 10 axes? Union of the smile and drawn surface ranges with √θ, √v₀, 10 % headroom, held during a drag, morph on release - tech-lead (TL-6); the 10 % is the main agent's default from LAB11's `SlicePaddingShare` (spec review).
- 11 layout number and work level? v17 on v16; `SmileWorkWarningLevel = 41` - decided by tech-lead (TL-1, TL-8, re-cut).
- 12 determinism tolerance? Rule 9 - default proposed by tech-lead (TL-11).
- 13 Caveats? Four paragraphs (*Caveats*) - decided by product-owner (P1, DEC-562).
- 14 labels for keys not on the panel? *Panel*'s four, "Check strike K/S₀" not K* - decided by product-owner (P2, DEC-564).
- 15 island text? *Island text* in the copy - decided by product-owner (start gate (d)).
- 15 es/uk title, Methodology, card question? Title and Methodology here in three languages, question and prerequisites in Q-070 - decided by product-owner (P3, P5, DEC-561).
- 16 Feller badge? Under the readouts block's Q badge, none of its own - decided by product-owner (P4, DEC-563).
- 17 Smile run in 41 items with a phi ceiling, caps 40/41 - decided by tech-lead (2026-10-30, after Q-067's gate).
- 18 held smile and term: dimmed with per-panel tags, held together - product-owner (DEC-531 amended).
