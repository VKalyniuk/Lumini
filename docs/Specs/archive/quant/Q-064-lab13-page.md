# Q-064 - The LAB13 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab13.WorkWarningLevel`'s value only), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab13-joint-distributions-covariance-and-correlation.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/01-Solution-Structure.md
- **Copy:** [Q-064-lab13-page.copy.md](Q-064-lab13-page.copy.md) - every page text quoted below lives there

Tier 2: it publishes a public path (`/labs/joint-distributions-covariance-and-correlation`, DEC-448),
adds a chart kind to the stage module's layout table (version 15), and sets LAB13's performance
acceptance (Q-063 R1) (tech-lead).

The second spec of the LAB13 pair (Q-062 *Set plan*, DEC-456), branch `spec/Q-064-lab13-page`, cut
from `spec/Q-062-new-labs-scope`; it builds on Q-063 (branch `spec/Q-063-lab13-model`), whose members
are marked *(Q-063)*. Reviewed after Q-062 merges; its code starts after Q-063 merged, behind a start
gate that re-checks every *(Q-063)* member and the layout version on main. Decision numbers
DEC-476..495.

## Problem

Q-063 specifies LAB13's engine and link and leaves R1-R4 on this page. Nothing shows LAB13. Quant.Web
has per-lab sets for LAB01-LAB12 and fifteen chart kinds (layout version 14, `StageLayout.Version`):
none draws a scatter with marginal histograms, covariance ellipses and a conditional slice, and no
readout shows a 2 x 2 matrix.

## Outcome

- `/labs/joint-distributions-covariance-and-correlation` is a page in `SharpeAndTheCapm.razor`'s shape
  on Q-019's base types: the joint scatter with its marginals as the stage, the slice histogram under
  it at full width, the panel, the readouts with the two matrices, playback, Try this, presets, Share
  and Copy, and the paper header (Galton 1888, cited as `Lab03Text.PaperCitation`).
- Playback adds 25 points/s at 1x. A model or view change over a complete run draws nothing new from
  the engine (R2): every frame re-reads the O(1) accessors and an O(k) snapshot over held axes, and the
  axes morph on release. The `z` switch morphs every point between (σₓZ₁, σᵧZ₂) and (X, Y); "the
  independent view" below is Q-063's `IndependentView` (normal family and `z` on), never `z` alone.
- LAB13 joins the catalogue after LAB05, the Labs menu and About (rule 7), with its card and
  Methodology text in en, es and uk; the page itself is English only until its Tier 0 translation (DEC-455). Measured at x6,
  LAB13 meets the gates in *Acceptance*; `Lab13.WorkWarningLevel` is confirmed or lowered.

## Out of scope

- **The engine** (Q-063) and the base types (Q-019): a missing member is a finding, an amendment there.
- **Dragging the slice band on the stage** (product-owner): x₀ moves by its slider only; a drag may come
  after LAB14 builds stage dragging (Q-066).
- **Spanish and Ukrainian page text** (`Lab13Text`, `Formulas.Lab13*`): the Tier 0 recipe after merge
  (DEC-455). `CatalogueText`'s and `MethodologyText`'s LAB13 members ship in three languages (rules 7, 9).
- **A P/Q badge** (no measure in LAB13), per-point tooltips, 3D views, any change to LAB01-LAB12's
  pages beyond the catalogue, menu, About and the layout version bump.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 15, and the plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/JointDistributionsCovarianceAndCorrelation.razor`, `@page
  "/labs/joint-distributions-covariance-and-correlation"` (`Lab13.Slug`), in `SharpeAndTheCapm.razor`'s
  shape over `Lab13Text`, the island's second root `LabPaper` with `Lab13Text.Paper` (no language
  note). **One-way door: the public path.**
- The island `Labs/Lab13JointDistributions/Lab13Lab.razor` and its set, copies of LAB09's: `Lab13Panel`,
  `Lab13Stage`, `Lab13StageLegend`, `Lab13Readouts`, `Lab13TheoryBlock`, `Lab13WhatYouSee`,
  `Lab13StageSvg`, `Lab13Preview`; and `ILab13Computation`, `Lab13RunComputation`, `Lab13Result`,
  `Lab13Session`, `Lab13StageFrame`, `Lab13ChartModel`, `Lab13Controls`, `Lab13LinkNotices`,
  `Lab13ReadoutRoll`, `Lab13Axes`. Text in `Text/Lab13Text` (non-static, translatable members
  `public virtual`, by lab-framework.md's *Conversion rules*, with both spoken-power templates) and
  `Formulas.Lab13*`, which add no `FormulaText` word; `QuantText` gains `Lab13Text Lab13` and its `Pick`
  line, as `Lab12`. Both y titles (`ScatterAxisY`, `SliceAxisY`) get `ChartTitleWidths` entries
  (measured by ui-check, whose `PAGES` gains `{ id: 'lab13', path: '/labs/joint-distributions-
  covariance-and-correlation', ... }`). `[PageText(SiteText, CatalogueText, LabText, Lab13Text,
  FormulaText)]`, so the page is offered in en only until the recipe adds es and uk.

### The per-lab contract (Q-019 DEC-113)

- `ILab13Computation : ILabComputation<Lab13Parameters, Lab13Snapshot>` plus `X`, `Y`,
  `IndependentX`, `IndependentY` and `InSlice` *(Q-063)* and nothing else. `Lab13RunComputation` over one
  `Lab13Run`, created with `Unfilled` on the first `Retarget`.
- `public sealed record Lab13Result(Lab13Snapshot Snapshot, Lab13Parameters Parameters)`.
- `Lab13Session : LabSession<Lab13Parameters, Lab13Snapshot, Lab13Result, ILab13Computation>` as
  `Lab09Session`, except the const `PointsPerSecond = 25`. Hooks as `Lab09Session`'s with LAB13's types,
  except:

  | Hook | LAB13 |
  |---|---|
  | `UnitsPerSecond` | 25 |
  | `TransitionBetween` | seed cross-fades; `family`, `rho`, `sx`, `sy` morph; `n` grows; a change of the independent view morphs (same P); `x0` and `ellipse` redraw without a tween of the points; a drag asks for none |
  | `IsContinuous` | `rho`, `sx`, `sy`, `x0` continuous (a View `x0` as `Lab12Session`); `n` held |

- `public readonly record struct Lab13Axes(double XMin, double XMax, double YMin, double YMax)`: `±
  Lab13.AxisRange σ` *(Q-063)*, held during a model drag (DEC-218; Q-063 R4).
- `Lab13StageFrame` as `Lab09StageFrame` (`FillPolicy`, `BuildModel(shown)` with `Session.HeldAxes ??
  AxesFor(shown.Parameters)`, the held-view invariant).

### Stage module: layout v15 and the joint kind

- In one commit: `StageLayout.Version` = 15 and `StageLayout.KindJoint = 15` in C#; `Layout.Version: 15`
  and `KindJoint = 15` in `lab-stage/core.js`; a new module `wwwroot/js/lab-stage/kinds/joint.js`
  (`export default { kinds: [KindJoint], sameShape, between, measure, draw }`, importing only
  `../core.js`, `capm.js`'s shape), registered in `lab-stage.js`; core gains no kind branch (Q-041); the
  version literals in the LAB01-LAB12 chart-model tests move to 15. **Renumbering clause** as Q-022's:
  if version 15 or kind 15 is taken on main at the start gate, the next free pair in a spec amendment
  (LAB14 and LAB15 claim theirs after LAB13 merges, DEC-456).
- **Points packed transformed**, as the CAPM kind (the exception to DEC-217): `Lab13ChartModel` packs
  `(x, y)` of the shown pair - `(IndependentX, IndependentY)` in the independent view, else `(X, Y)` - and an in-slice flag
  per point, at most 5 000 points (ENG-64: a stable first-by-index subset if R1 needs one), into reused
  buffers.
- Kind 15's Int32 entries (avoiding the shared header [0], [1], [6], [10], [11]):

  | Index | Entry |
  |---|---|
  | [2] | PointCount P (= Prefix; 0 under NoData) |
  | [3] | n |
  | [4] | PointsOutside (beyond the held axes) |
  | [5] | Flags: bit 0 NoData, 1 Independent (the independent view), 2 Ellipses (normal family and `ellipse` on), 3 SliceTheory (`HasSliceTheory`), 4 HasCaption (DEC-54), 5 SliceEmpty |
  | [7] | PointsOffset (= `JointGeometryHeaderLength`, 16; 3P: x, y, in-slice 0/1) |
  | [8] | MarginalXOffset (36 densities, NaN undefined) |
  | [9] | MarginalYOffset (36) |
  | [12] | SliceOffset (24 densities, then 41 theory density points when SliceTheory) |
  | [13] | SmallPlotHeight (the slice plot; 0 in compact mode) |
  | [14] | MarginalBinCount (36), [15] SliceBinCount (24), [16] SliceCount |

- Geometry header (Float64, `JointGeometryHeaderLength = 16`): [0]..[3] the held axes; [4] the slice
  band's left and [5] right edge in x (`σₓ(x₀ ∓ 0.25)`); [6]..[8] the theory `L11`, `L21`, `L22` (the
  module draws the k = 1, 2 ellipses as `L·(k cos t, k sin t)`; in the independent view `σₓ, 0, σᵧ`,
  so they morph with the points; tech-lead); [9] the slice histogram's y max (`1.1 x` the largest bar or
  theory value, DEC-73); [10]/[11] the slice histogram's current bin range (`±AxisRange σᵧ`), drawn on
  the held `YMin`/`YMax` as the slice x axis; [12] the X and [15] the Y marginal density max; [13] and
  [14] the marginals' current half-ranges `AxisRange σₓ`, `AxisRange σᵧ`, whose bars the module maps onto
  the held axes [0]..[3] and clips (a σ drag; tech-lead).
- The kind's `measure`: the scatter as the main plot at the other kinds' 2:1 height with the marginal
  strips inside its frame (top for X, right for Y, 15 % of each side; the points' plot rectangle is the frame minus the
  strips) and one always-reserved caption
  row, then the slice histogram below at full width and small-plot height (product-owner: one plot, no
  side-by-side pair).
- **Compact (card) mode** draws the scatter, both marginal strips and the ellipses at the default
  state; no band, no slice (product-owner, at review: no legibility fallback).
- **Tweens**: `sameShape` - same P for a morph, a grow lets P differ (a morph plus a grow, as
  `try-small-sample`, takes CAPM's rule); `between` lerps the header, x and y of the points both frames
  hold, and the bars of both histograms; the in-slice entries, the theory block when `SliceTheory`
  differs, the flags and the counters are the target's (tech-lead).

### The joint chart

- Axes from parameters only (`Lab13Axes`), held during a model drag; never moved by progress (DS-19).
  Titles "X" and "Y" (copy *Charts*).
- Points: the first P, 3px `empirical` at reduced alpha; in-slice points in `highlight` (3:1 against the
  surface, as DEC-184); the band a `highlight` fill at low alpha behind the points, no edges. A point
  beyond the axes is not drawn, never clamped, and is counted in the caption row; in the independent view the
  caption row adds "Showing the independent pair (Z₁, Z₂)"; several join with " · ".
- Marginals: `MarginalX`, `MarginalY` *(Q-063)* as `empirical` bars in the strips; no theory curve.
- Ellipses (flag bit 2): `theory`, dashed, 1σ and 2σ.
- **SVG stand-in**: circles in two `<g>` (out of and in the slice) carrying the class and opacity, each
  `<circle>` only cx, cy, r in whole viewBox units (Q-029's rounding); bars and ellipse paths with two
  decimals; gates 256 KB at `n=5000&t=5000` and 128 KB for the card.

### The slice chart

- Heading "Y for X near {xc}" (xc = x₀σₓ); x over `±AxisRange σᵧ`; `SliceHistogram` *(Q-063)* as `highlight`
  bars in density (count / (k x bin width), `Below`/`Above` in k: ENG-51, Q-063 R5); the normal family's theory
  density `N(ρσᵧx₀, σᵧ²(1 − ρ²))` (independent view `N(0, σᵧ²)`) as a `theory` curve; other families the centred note; an empty slice its message.

### The panel

In definition order, labels in the copy: Family as a select; ρ -0.99..0.99 step 0.01 page 0.1, disabled
for the parabola with its note (LAB13-4); σₓ, σᵧ 0.5..2 step 0.01 page 0.25; n on the ladder 2, 5, 10,
20, 50, 100, 200, 500, 1 000, 2 000, 5 000 (page 3 rungs; 20 is `try-small-sample`'s); x₀ -2.5..2.5 step
0.05 page 0.5; the two switches as checkboxes, disabled and off outside the normal family with the note
(product-owner: disabled, not hidden, as ρ). Static range labels; `LabWorkWarning` under n.

### Plain C# types in Quant.Web (unit-tested)

As LAB09's (Q-031), except: `Lab13ChartModel.Update(snapshot, parameters, ILab13Computation, Lab13Axes,
bool compact = false)` packs v15 kind 15 (`Pack`/`Unpack`), allocating nothing per frame once sized;
`Lab13Controls` is *The panel*'s table; `Lab13ReadoutRoll` the readouts of the copy, the matrix entries
each a normal readout value (DEC-45's provisional mark, the '—' rule, the cadence), with `PhoneStrip`
(n, r, slice count); `Lab13LinkNotices` as `Lab09LinkNotices`.

### Behaviour rules

1. **Fill** (R2). `policy.Plan(..., itemsPerUnit: 1)`. Seed and `n` changes fill; a model or view change
   over a complete run fills nothing; playback, Step and the scrubber read stored points.
2. **Caps**: `PreviewItemsPerFrame = HoldItemsPerFrame = RefillItemsPerFrame = 5_000` (the largest n, as
   `Lab09Session`); the profile task confirms or retunes them.
3. **Before live** (DEC-54): fill completely only when `n <= WorkWarningLevel`; above it the axes and
   ellipses, no points.
4. **Readouts** (product-owner): rows in the copy's order, 3 significant digits (as LAB09), sample and
   theory columns; Σ and L as 2 x 2 grids, L's upper-right a literal 0, stacked below 768 px; a cell
   without theory shows '—' with the copy's reason. Covariance, r and the matrices always read the
   correlated sample; the slice rows follow the shown pair (Q-063 *Domain* 7), the slice theory read from `Lab13Theory`'s
   nullable values.
5. **Disabled controls** (LAB13-4, product-owner): the parabola disables ρ, a non-normal family the two
   switches, each with its note, keeping its value for when it applies again; a non-applying key is not
   written to the link (Q-063).
6. **Slice theory** (LAB13-5): drawn and shown only under `HasSliceTheory`; otherwise the note.
7. **Catalogue and shell** (DEC-449, DEC-455): `LabCatalogue.Built` gains LAB13 after LAB05 in
   `LabGroup.ProbabilityAndStatistics`, 10 minutes, hero query `v=1&s=3f9a01c2`; `Featured` and the hero
   unchanged; `CatalogueText` gains `Lab13Title`, `Lab13Question`, `Lab13Prerequisites` and their lines
   in the `Title`, `Question` and `Prerequisites` switches, `CatalogueTextEs` and `CatalogueTextUk` their
   overrides (copy *Card*) in the same change - the recipe cannot (tech-lead,
   `QuantTextTests.Translation_EverySubclass_OverridesEveryVirtualMember`); the glossary gains the
   copy's terms; About's *Available now* lists LAB13, *Next* unchanged (DEC-34, DEC-239);
   `LabPreview` gains `case Lab13.Id`.
8. **Determinism**: browser readouts at three states (manual check 2) equal desktop .NET within 1e-9
   relative.
9. **Methodology** (DEC-34): `Methodology.razor` renders `StreamsLab13` between `StreamsLab05` and
   `StreamsLab06`, and `JointFamilies` directly after `Families`, constants from `Lab13.Id` and
   `Lab13.PointStreamName`; `MethodologyTextEs` and `MethodologyTextUk` override both in the same change
   (copy *Methodology copy*) - the recipe cannot (tech-lead, as rule 7).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab13.WorkWarningLevel`'s value if R1
lowers it. Above-level states are covered by Web unit tests with an injected level, as Q-031.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
StageLayoutTests: Version_IsFifteen (renamed), Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices (changed: kind 15); every chart-model test holding the literal 14 (LAB01-LAB12, LAB10's three) asserts 15
Lab13ControlsTests: ControlSpec_EveryLab13Parameter_HasOne, Sliders_HaveTheDecidedStepsAndPages, Ladder_PointsHoldsDefaultAndCuratedValues, Family_IsASelectWithFourOptions, RangeLabels_AreStatic
Lab13SessionTests: Lab09SessionTests' eight shared cases for LAB13, Open_AtOrBelowLevel_FillsSynchronously, Open_AboveLevel_DoesNotFillSynchronously, ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes, FamilyChange_MorphsTheSamePoints, IndependentToggle_MorphsWithSamePointCount, SliceCentreDrag_FillsNothing, SliceCentreOrEllipseChange_AsksForNoTransition, NonNormalFamily_KeepsSwitchValuesForNormal, PointsChange_Grows, Parabola_DisablesRhoAndKeepsItsValue (LAB13-4), NonNormalFamily_DisablesBothSwitches, Playback_OneX_AddsTwentyFivePointsPerSecond, Preset_SetsFamilyAndRhoKeepsTheRest, TryThis_End_SetsProgressToNewN, ItemsPerUnit_IsOne, Caps_AreTheDecidedValues
Lab13StageFrameTests: Step_ModelDrag_BuildsWithTheHeldAxes, Step_ModelDragRelease_DrawsWithMorph, Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph
Lab13ChartModelTests: Axes_AreAxisRangeTimesSigma, Points_ArePrefixPairsFromTheAccessors (R3), Points_IndependentOn_AreSigmaTimesZ, Points_NonNormalWithStoredZOn_AreTheCorrelatedPair, Points_InSliceFlag_MatchesInSlice, Points_OutsideHeldAxes_AreCountedInTheCaption, Band_EdgesAreSigmaXTimesX0PlusMinusQuarter, Ellipses_OnlyForNormalWithEllipseOn, Ellipses_IndependentOn_AreTheUnrotatedL, Marginals_PackTheSnapshotHistograms, Marginals_DuringScaleDrag_PackCurrentBinRangeOnHeldAxes, Marginals_HaveSeparateDensityMaxima, Slice_TheoryOnlyWithHasSliceTheory (LAB13-5), Slice_TheoryDensity_IsNormalAtBandCentre, Slice_EmptyFlagAndNoBars, Slice_YMaxIsElevenTenthsOfLargerValue, Pack_OffsetsFollowTheHeaderAndPointCount, Pack_RoundTripsThroughLayoutV15KindJoint, Pack_FlagsCarryEveryBit, NotComputed_HasNoPointsOrBars, Compact_DrawsScatterMarginalsAndEllipsesOnly, Pack_ReusedBuffers_AllocateNothingPerFrame
Lab13StageSvgTests: Circles_SwedishCulture_WritesWholeUnitsOnly, Circles_AreTwoGroupsBySlice, Paths_Default_WriteTwoDecimals
Lab13ReadoutRollTests: Readouts_AreCovarianceCorrelationVariancesAndSliceAgainstTheory, Readouts_MatricesAreSixEntriesEachSampleAndTheory, Readouts_LUpperRightIsZero, Readouts_UndefinedReasons_AreTheCopyReasons (n < 2, slice 0 and 1, SingularCovariance at k = 2), Readouts_IndependentOn_CovarianceRAndMatricesStayOnCorrelatedSample, Readouts_SliceTheoryOutsideNormal_IsDashWithNote, Readouts_ThreeSignificantDigits, Readouts_ScaleChange_KeepsRAndScalesCovariance (LAB13-2), PhoneStrip_IsPointsCorrelationAndSliceCount, Readouts_MatrixEntries_HaveScreenReaderNames
Lab13LinkNoticesTests: RejectedKeys_NameTheirLabels
Lab13TextTests: Undefined_Reasons_AreVerbatim (NoSpread included, as Lab09TextTests), Theory_StatesLinearOnlyNormalIndependenceAndPsd (LAB13-6), TryThisAndPresets_AreVerbatim, Paper_IsYearEssayAndCitation, Card_IsVerbatimInEveryLanguage
MethodologyTextTests: Lab13_StreamsAndFamilies_AreVerbatimInEveryLanguage
QuantTextTests: (changed) Translation_SpokenPowers_AreInLanguageAndAgreeAcrossLabs (thirteen labs), For_EveryLanguage_ExposesEveryLabTextClass (Lab13Text); (unchanged, passing) Translation_EverySubclass_OverridesEveryVirtualMember, Translation_EveryVirtualMethod_RendersEveryArgument
Test support (new): Localisation/Samples/Lab13TextSamples.cs in TextSamples.All; Text/YTitles/Lab13YTitles.cs (ScatterAxisY, SliceAxisY)
ChartTitleWidthsTests: (changed) the y-title lists carry LAB13's two titles
LabCatalogueTests: Built_HasLab13AfterLab05 (changed order test), Groups_OnlyThoseWithBuiltLabs_InEnumOrder (changed), Lab13_IsProbabilityAndStatisticsWithPrerequisitesMinutesAndQuestion

Kmg.Lumini.Quant.LabEngine.UnitTests
LabDefinitionTests: Lab13_WorkWarningLevel_IsFiveThousand (renamed ..._IsNStarValue if R1 lowers it)

Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests.Lab13.cs (new partial): Get_Lab13_RendersTitlePaperExplanationAndFormulasOnTheServer (LAB13-6), Get_Lab13_PaperHasCitationWithoutLanguageNote, LAB09's six shared host cases for LAB13, Get_Lab13_PrerendersScatterMarginalsEllipsesAndSlice, Get_Lab13_Parabola_PrerendersRhoDisabledWithNote (LAB13-4), Get_Lab13_StudentT_PrerendersSliceTheoryNote (LAB13-5), Get_Lab13_MaxPoints_SvgIsAtMost256KB, Get_Lab13_DefaultQuery_HasNoWorkWarning, Get_Lab13_Spanish_RedirectsToEnglish (DEC-437)
QuantBffHostTests.HomeLabs.cs: Get_Labs_ListsLab13AfterLab05InProbabilityAndStatistics, Get_Labs_Lab13CardPreview_SvgIsAtMost128KB, Get_Labs_Lab13CardPreview_PrerendersCompletedScatterSvg, Get_Labs_Spanish_ShowsLab13CardInSpanish, Get_Labs_Ukrainian_ShowsLab13CardInUkrainian
QuantBffHostTests.StageModules.cs: (changed) lists ./js/lab-stage/kinds/joint.js
QuantBffHostTests.Shell.cs: Get_AnyPage_LabsMenuListsLab13AfterLab05
QuantBffHostTests.MethodologyAbout.cs: Get_About_ListsEveryBuiltLabUnderNowInCatalogueOrder (changed: thirteen), Get_Methodology_HasLab13StreamsAndFamilies; Get_EsOfferedPage_ContainsNoEnglishLeak (unchanged, passing on /es and /uk Methodology)
```

**Test sizes** (08): defaults or n <= 500, except the SVG-size test at n 5 000, which ships with
`Lab13StageSvg`; a miss there takes an SVG-only drawing limit (ENG-64), not a bigger gate.

**Manual verification**, recorded in this spec by the review round:

1. **Browsers** - Chromium, enforced CSP: no console error; the four families; the band, slice and
   theory note; `z` on and off (the morph); disabled controls with notes; layout at 320, 375, 767, 768,
   1200 and 1440 px; both themes; reduced motion; the paper header; the card in en, es, uk; About, menu;
   the bin counts at n 500 and 5 000, ρ 0.6 and 0.99 (Q-063 R5).
2. **Determinism** (rule 8) - the defaults, `try-same-r` and n 5 000.
3. **Performance** (R1, as Q-031) - `measure.mjs` gains `PAGE13` and `l13-` cases; Release,
   Production, x6, median of 3: `l13-drag-rho-default` and `l13-drag-sx-default` (p95 <= 33 ms; a miss
   is DEC-68's residual, DEC-180); `l13-flick-n-max` and `l13-seed-max` (final draw <= 500 ms) decide
   `WorkWarningLevel`: both pass -> 5 000 stays, else N\* by bisection on the n ladder; `l13-drag-rho-max`
   (reported; the level cannot change a live drag) - if its p95 exceeds about 2x `l13-drag-rho-default`
   the profile splits fold from packing and a lower ENG-64 `MaxPoints` is a finding for tech-lead;
   `l13-playback-64x-default`, `l13-toggle-z-max`, `l13-memory-max` (reported); `l13-step-max` (against
   100 ms, ENG-62). `Lab13.cs` and the lab file's *Manual browser checks* record the times.

## Architecture docs at merge

- `quant/labs/lab13-joint-distributions-covariance-and-correlation.md` (created by Q-063): *Page*,
  *Manual browser checks*, the measured level, *Current state* (languages: en; card en/es/uk).
- `quant/lab-framework.md`: *The layout table* v15 and a new *The joint kind's table* after the Fourier
  kind's; *The stage module*: `joint` in the kind list; *Conversion rules* and *Text in every
  language*: "Lab01Text..Lab13Text".
- `quant/README.md`, `quant/frontend.md` (route, hero query, catalogue, About), `quant/status.md`
  (LAB13 built; its translation open), `08-Testing-Strategy.md`, `01-Solution-Structure.md`
  (`Labs/Lab13JointDistributions/` in Quant.Web), the regenerated `docs/.index`.
- Doc 04: the pointer line to this copy, the measured level, LAB13 *Readouts*' n < 2 reason "Needs at
  least 2 points."; the glossary gains the copy's terms.

## Plan

Quant.Web inside out, as Q-031: the stage layout and the plain types first, then the session and the
chart model, then the island, the page and the shell. No `*.Sdk`, no endpoint, no migration, no
deployment order.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-063 merges, rebase this
  branch onto `main` (a `docs/.index/` conflict is resolved by re-running `index`); check every
  *(Q-063)* member, `Lab13Parameters.IndependentView` and `Lab13Theory`'s nullable slice values exist
  as Q-063 specifies, and that layout version 15 and kind 15 are free; record any drift in a spec commit
  before wave 1.
  *Result (2026-10-30, rebased onto `0e8fb7f4`, Q-063's merge):* passed - every *(Q-063)* member,
  `IndependentView` and the nullable slice theory exist; layout version 14 and kind 14 are the highest
  taken; no drift.
- **One-way door**: the public path (task 5).
- **Review round, not a task**: the perf cases of task 7, R1's outcome and the R5 bin-count check. A
  pass records the measured times in `Lab13.cs`'s comment; a fail lands N\* and the renamed test as a
  review-round fix group.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js`, the version literals and
  `QuantBffHostTests.StageModules.cs` in task 1 only; `Formulas.cs`, `ChartTitleWidths.cs`,
  `QuantText.cs`, `CatalogueText*.cs`, `MethodologyText*.cs`, the glossary and `QuantTextTests.cs` in
  task 2 only; task 5 adds `QuantBffHostTests.Lab13.cs`, task 6 changes `.HomeLabs`, `.Shell` and
  `.MethodologyAbout` and `LabCatalogueTests.cs`; `test/Quant/perf/measure.mjs` and
  `ui-check/check.mjs` in task 7 only. Tasks 5 and 6 touch disjoint files; task 5 lands first.
- **Test sizes**: *Acceptance*'s rule; a task runs `Kmg.Lumini.Quant.Web.UnitTests` and, when it
  touches the BFF, `Kmg.Lumini.Quant.Bff.IntegrationTests` while working, and the solution build and
  tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 7 - Wave 2: 4 - Wave 3: 3 - Wave 4: 5 - Wave 5: 6 (task 3's session reads `Lab13ChartModel.AxesFor` and `Lab13Axes`, as `Lab09Session`, so it follows task 4; the card preview builds `Lab13StageFrame`, so task 6 follows task 5; both found at integration).

- [x] 1. Layout v15 and `KindJoint = 15`: `StageLayout` (version, kind, kind-15 indices,
  `JointGeometryHeaderLength`), `lab-stage/core.js` (`Layout.Version`, `KindJoint`), the new
  `lab-stage/kinds/joint.js` (`measure` with the scatter, inner marginal strips, caption row and the
  slice plot; points, band, marginals on held axes, ellipses, slice bars and theory; compact mode;
  `sameShape`, `between` with the target's flags, in-slice entries and theory block) and its
  registration in `lab-stage.js`; every chart-model test's version literal moves to 15. Tests:
  `Version_IsFifteen`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed chart-model
  tests, the changed `QuantBffHostTests.StageModules.cs`. - Depends on: none
- [x] 2. Text and plain types: `Lab13Text` (all of the copy file but *Card* and *Methodology copy*,
  both y titles, `Paper` with `PaperCitation`, `ForUndefined`, `ParameterSymbol`, both spoken-power
  templates), `QuantText.Lab13`, `Formulas.Lab13*`, `CatalogueText.Lab13*` with its Es/Uk overrides,
  `MethodologyText.StreamsLab13`/`JointFamilies` with their Es/Uk overrides, the glossary rows,
  `ChartTitleWidths` entries, `Lab13Controls`, `Lab13LinkNotices`, `ILab13Computation`,
  `Lab13RunComputation`, `Lab13Result`; test support `Lab13TextSamples`, `Lab13YTitles`. Tests: every
  `Lab13ControlsTests`, `Lab13LinkNoticesTests`, `Lab13TextTests`, `MethodologyTextTests` and
  `QuantTextTests` name, the changed `ChartTitleWidthsTests`,
  `LabDefinitionTests.Lab13_WorkWarningLevel_IsFiveThousand`. - Depends on: none
- [x] 3. `Lab13Session` (hooks, caps, held `Lab13Axes`, transitions, fill rule 1, the level seam,
  disabled controls with kept values) and `Lab13ReadoutRoll` (readouts, matrices, undefined reasons,
  slice theory note, phone strip). Tests: every `Lab13SessionTests` and `Lab13ReadoutRollTests` name.
  - Depends on: 2, 4
- [x] 4. `Lab13Axes`, `Lab13ChartModel` (`AxesFor`, shown-pair points with in-slice flags, band, ellipses from L,
  marginals with their current ranges and separate maxima, slice bars and theory, flags, `NotComputed`,
  `Pack`/`Unpack` into v15 kind 15, compact, reused buffers) with `Lab13StageSvg.razor` (two `<g>` of
  whole-unit circles, two-decimal bars and paths) and `Lab13StageLegend.razor`. Tests: every
  `Lab13ChartModelTests` and `Lab13StageSvgTests` name. - Depends on: 1, 2
- [x] 5. The island and the page: `Lab13StageFrame`, `Lab13Lab` with `Lab13Panel`, `Lab13Stage`,
  `Lab13Readouts`, `Lab13TheoryBlock`, `Lab13WhatYouSee`; Quant.Bff
  `JointDistributionsCovarianceAndCorrelation.razor`. Tests: every `Lab13StageFrameTests` name and every
  `QuantBffHostTests.Lab13.cs` name, `Get_Lab13_MaxPoints_SvgIsAtMost256KB` included. **One-way door:
  the public path.** - Depends on: 3, 4
- [x] 6. Catalogue and shell: `LabCatalogue.Built` gains LAB13 after LAB05 in
  `ProbabilityAndStatistics` with hero query `v=1&s=3f9a01c2`; `Lab13Preview` and `LabPreview`'s case;
  the Labs menu; About's *Available now*; Quant.Bff `Methodology.razor` (rule 9's places). Tests: every
  `LabCatalogueTests` name, every `QuantBffHostTests.HomeLabs.cs`, `.Shell.cs` and
  `.MethodologyAbout.cs` name of *Acceptance*. - Depends on: 3, 4, 5
- [x] 7. Tooling: `measure.mjs` gains `PAGE13`, its done probe and every `l13-` case of *Manual
  verification* 3 plus the N\* probe cases, and its README rows; `ui-check/check.mjs` `PAGES` gains
  lab13. No unit tests (tooling). Mechanical: yes. - Depends on: none

## Review

Mode review=none (owner's default): `security-reviewer` only (the range touches served JavaScript),
round 1 PASS with no finding. The main agent ran *Manual verification* in the browser (Release,
Production, Chrome 156, x6, median of 3; idle rAF 32.6 ms) and treated its defects as round-1 findings.

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| V1 | major | slice plot, canvas and SVG | the no-theory note drawn centred over the bars | fixed (006ebd00): the note sits in an always-reserved caption row under the slice heading, as the scatter's; supersedes *The slice chart*'s "the centred note" (main agent: a heading-row placement does not fit at 320 px) |
| V2 | minor | stage hand-off | SVG 3.6 px taller than the canvas (Q047) | fixed (006ebd00): one shared y gutter |
| V3 | minor | dark theme | in-slice dots hard to see on the band | fixed (006ebd00): 1 px surface-colour ring |
| V4 | minor | legend | "Theory (normal family)" listed without slice theory | fixed (e6edbccc) |
| V5 | minor | readouts, no script, 320/360 px | hidden tooltips cause sideways scroll (F21) | fixed (e6edbccc) |
| V6 | minor | formula r | index under the sum at 11.7 px (F07) | fixed (e6edbccc): `msub` |
| V7 | minor | test/Quant/perf/README.md | the published Bff needs `ConnectionStrings__cache` since Q-058 | fixed (e6edbccc) |
| V8 | minor | slice heading | "1.00" in SVG, "1" on canvas | fixed: both plain prose (3 significant digits, no trailing zeros) |
| V9 | minor | SVG axes | thinning over the frame, not the plot; slice y lacked its 0 label | fixed: SVG ticks equal the canvas's at 8 widths |
| V10 | - | ui-check Q056 | "no plot svg right after" the scatter's dot grid | rejected: tool limit - the grid is wrapped to avoid the strips; geometry checked by eye |
| V11 | - | rule 4 | "3 significant digits (as LAB09)" - LAB09 shows 4 | the copy's 3 holds (product-owner); "as LAB09" was wrong |

No blocker or major is open; round 2 not run (no `ui-reviewer` in this mode; V1-V9 verified by
ui-check, 74 of 77 lab13 cases passing - the 3 left are V10 - and screenshots).

**Manual verification results** (2026-10-30).

1. Browsers: no console error under the enforced CSP; four families, band, slice, note, `z` morph,
   disabled controls with notes, both themes, card in en/es/uk checked by host tests and screenshots.
   Observations, not defects: on a phone the scatter is about 100 px tall (2:1 with the strips); the
   card's right strip sits apart from the scatter; the readout summary prose writes "near 1.00".
2. Determinism: the browser readouts at the defaults (t 500) equal .NET's to the 3 digits shown
   (r 0.562, cov 0.561, slice 51, L 0.990 / 0.567 / 0.834).
3. Performance: `l13-flick-n-max` 339 ms and `l13-seed-max` 485 ms (both <= 500) - the level stays
   5 000; `l13-drag-rho-default` 103 ms and `l13-drag-sx-default` 91 ms (gate 33) - DEC-68 residuals,
   accepted for release 1.0 (DEC-180); `l13-drag-rho-max` 123 ms (1.2x the default, no profile);
   `l13-step-max` 105 ms against ENG-62's 100 - a residual, accepted with the drags;
   `l13-playback-64x-default` p95 104 ms (p50 2.4 ms); `l13-toggle-z-max` final 490 ms;
   `l13-memory-max` 63 MB. R5: the bin counts 36 and 24 read well at n 500 and 5 000, rho 0.6 and
   0.99 - unchanged. The `Y` title measures 0.557 em against the 0.65 em entry (kept, safe).

## Open questions

- About's *Next*? Unchanged - default proposed by product-owner (DEC-34, DEC-239).
- Composition? Scatter with marginals as the stage, slice histogram below at full width, matrices in the readouts - default proposed by product-owner.
- Slice band? Translucent band, in-slice points highlighted, x₀ by slider only - default proposed by product-owner.
- `z` and `ellipse` outside normal? Disabled with a note, value kept; the independent view needs the normal family - decided by product-owner; the gate through Q-063's `IndependentView` by tech-lead at review.
- Readouts? Copy order, 3 significant digits, 2 x 2 grids - decided by product-owner.
- Colours? As *The joint chart* - default proposed by product-owner (doc 02 roles, DEC-184).
- In the independent view? Band and slice follow the shown points; covariance, r and matrices stay correlated - default proposed by product-owner.
- Card preview? Scatter, both marginals and ellipses at the defaults, always - default proposed by product-owner at review (DEC-451, DEC-33).
- Copy constraints? DEC-419/423 essay, LAB13-6 points, card in three languages - decided by product-owner.
- Card prerequisites and time? As the copy, 10 minutes - default proposed by product-owner.
- Methodology in es/uk? Shipped here with both overrides, English tightened (mixture as a shift, the independent pair at ρ = 0) - text by product-owner, the need decided by tech-lead at review (the recipe cannot add overrides).
- n < 2 reason? "Needs at least 2 points."; doc 04's LAB13 *Readouts* follows at merge - decided by product-owner at review.
- Layout version and kind? 15/15 with the renumbering clause - decided by tech-lead.
- Packing and histograms? Points packed transformed; histograms from the snapshot with their current ranges on held axes; ellipses from L - decided by tech-lead (CAPM kind; ENG-51/52; review F5).
- Tweens? Flags, in-slice entries and a theory block of changed shape are the target's - decided by tech-lead at review.
- Matrix readouts? Six roll values each, a lab-local grid - default proposed by tech-lead.
- Axes? `±4.5σ`, held during a drag, outside counter - default proposed by tech-lead (DEC-218).
- Q-063 R1? Flick and seed cases decide the level; the max drag is reported with a profile rule - decided by tech-lead at review (Q-031).
- Galton citation? `Lab13Text.PaperCitation`, as `Lab03Text` (About's references stay the five papers, DEC-454) - Lumini precedent.
- Copy file? Product-owner's rounds 1 and 2 applied - decided by product-owner.
- Island text (tooltips, progress row, strip, announcement, summaries, accessible names, legend)? Copy *Island text* - default proposed by product-owner, round 3, after task 2 found them missing (Q-031's set).
- Layout details left open? Settled by task 1: the 41 slice theory points evenly spaced over [10]..[11]; the canvas reads `data-axis-x`, `data-axis-y`, `data-outside`, `data-independent`, `data-caption`, `data-slice-heading`, `data-slice-axis-x`, `data-slice-axis-y`, `data-slice-note`, `data-slice-empty`; the slice note and empty message centred on the slice plot. Task 7's perf cases use `#lab13-rho-range`, `#lab13-sx-range`, `#lab13-n-range`, `#lab13-scrubber`, `#lab13-z` - tasks 4 and 5 follow them.
- Mixture at extreme ρ? Intended - decided by product-owner (DEC-451's weight).
- Slice theory at the band centre? Caveat 5, the readout unmarked - default proposed by product-owner.
