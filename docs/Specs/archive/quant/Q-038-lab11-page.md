# Q-038 - The LAB11 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: no engine value), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab11-dupire-and-local-volatility.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/frontend.md

Tier 2: a public path (DEC-237), a layout-table kind (v13, kind 13), the first heatmap and its colour
tokens, LAB11's performance acceptance.

Second of the LAB11 pair after **Q-037** (model; branch `spec/Q-037-lab11-model`), which merges only
after this spec has passed `/spec-review`. It builds on the merged Q-032, Q-035, Q-036, Q-041, Q-042 and
Q-044. Code starts after Q-037 merges, behind a **start gate** (main agent, before wave 1): re-check
every member marked *(Q-037)*, read `StageLayout.Version` and the highest kind (12 and 12 today) and
take the next pair (renumbering clause), fix drift in a spec commit. LAB11 is listed (catalogue, menu,
About) only when this spec merges (DEC-33). Decisions DEC-346..365; DEC-349 unused.

## Problem

Q-037 specifies LAB11's engine and leaves requirements **R1-R5** on this page (its *Requirements on
Q-038*). Nothing shows LAB11, and no chart kind (up to 12, Q-036) draws a surface as colour, a colour
scale, a hatched mask or a cross-section.

## Outcome

- `/labs/dupire-and-local-volatility` prerenders its island as inline SVG and goes live in WebAssembly
  on the Canvas 2D stage, in `BachelierAndBrownianMotion.razor`'s shape (paper header DEC-216, DEC-230)
  with a surface selector, the heatmap stage, the "Slice at T\*" chart, readouts and the no-arbitrage
  checks; no playback bar (Q-032).
- Five surfaces as heatmaps (R2) with colour scales, the mask hatched and counted (R3, LAB11-5), a
  tooltip and a T\* line (DEC-331); LAB11 is listed after LAB10 (DEC-239).
- Measured at x6 by Q-012's method, LAB11 meets the gates in *Acceptance* or names its residuals under
  DEC-180.

## Out of scope

- **The engine** (Q-037).
- **3D surfaces** (DEC-331): a later spec; `quant/status.md` marker "LAB11 3D surface view".
- **Picking T\* on a heatmap** (DEC-331, amended here; question 14): T\* is set by its slider.
- **Keyboard navigation of heatmap cells** (question 13).
- **A compute worker or AOT** (DEC-180's parked levers).
- Any change to LAB01-LAB10's pages beyond the catalogue, menu, About and the layout version bump.

## Contracts

No `*.Sdk`, no endpoint, no new JS-to-.NET call. Members marked *(Q-037)* exist only in that spec
until it merges.

### Page, island and paper

- Quant.Bff `Components/Pages/Labs/DupireAndLocalVolatility.razor`, `@page
  "/labs/dupire-and-local-volatility"` (`Lab11.Slug` *(Q-037)*), as `BachelierAndBrownianMotion.razor`:
  title and description from `Lab11Text`, the static h1, the no-script notice, the island, Caveats;
  noindex, the per-request nonce, no cookie, no new CSP source. **One-way door: the public path.**
- The island `Labs/Lab11DupireAndLocalVolatility/Lab11Lab.razor` (the `ILabStage`, registered as
  `Lab08Lab`) and its set: every file of `Labs/Lab08BachelierAndBrownianMotion/` as its `Lab11*` copy,
  plus `Lab11Checks`; the no-progress parts as LAB10's (`Lab10Lab.razor` gates the playback bar and
  the shortcuts on `Session.HasProgress`, `Lab10Session` the percent controls).
- The paper header is `LabPaper` with `Lab11Text.Paper` (year 1994, citation `AboutText.References[3]`,
  URL DEC-238, whose check tests the HTTP status only), `Language` null (English).
- The surface selector (question 6) is a `LabSegmented` above the stage, visible group label "Surface",
  options in `Lab11Surface` order *(Q-037)* "Local", "Prices", "Implied", "Recovered", "Error"
  (wrapping at 320 px).

### The per-lab contract (Q-019 DEC-113, Q-032)

- `ILab11Computation : ILabComputation<Lab11Parameters, Lab11Snapshot>` and nothing else: every
  surface comes from the snapshot. `public sealed record Lab11Result(Lab11Snapshot Snapshot,
  Lab11Parameters Parameters)`.
- `public sealed class Lab11Session : LabSession<Lab11Parameters, Lab11Snapshot, Lab11Result,
  ILab11Computation>`: the three cap consts, `RelativePath`; `Open`, `FromLink`, `IsProvisional`,
  `Theory`; `ParametersFrom`, `LinkNotices`, `ResultOf`, `Symbol` as Lab08's; `UnitsPerSecond` 1; hooks:

  | Hook | LAB11 |
  |---|---|
  | `SizeOf` | `Lab11Grid.WorkItems` (2 850) *(Q-037)*: the run's work-item `Max` is the fill target (Q-032 C1) |
  | `ItemsPerUnit` | 1 (R1) |
  | `WorkTotal` | `Lab11Grid.WorkItems`, never above `Lab11.WorkWarningLevel` (no warning) |
  | `TransitionBetween` | `sigma0`, `skew`, `curv`, `slope`, `noise`, `smooth` morph; `surface` cross-fades; `tstar` redraws at once |
  | `ControlSpecOf` | `Lab11Controls`' spec for every non-choice parameter (sigma0 at display scale 100, unit %; Q-044) |
  | `MessageFor` | `OutOfRangeMessage(parameter)`; `ConstraintViolated` and `NotAChoice` throw |
  | `IsContinuous` | the six model sliders and `tstar` continuous |
  | `ReleasesIntoAfterMove()` | false: a drag fills in slices, the release fills the rest |
  | `OnMoveStarting` / `OnMoveEnded` | a model id holds the scales and slice y range (`HeldScales`, as `Lab08Session.HeldAxes`); the end clears them and requests `Transition.Morph` (DEC-353) |
  | `AdjustLink` | snaps the link's `tstar` (below) |
  | `Normalise` (new base hook) | snaps `tstar` (below) |

- **T\* snaps** (R4, DEC-334, question 20). Slider stops (0.04 from 0.02) are quote maturities; every
  value is snapped before it is applied or opened, so `Values`, the field, the heading, the marker and
  the canonical query hold the snapped value, silently. The value is `LabControls.SliderValue(spec,
  0.02, 1.98, Lab11Grid.QuoteMaturityIndexOf(v))` (the engine gives only the index, clamped *(Q-037)*),
  the slice index m `QuoteMaturityIndexOf(v)`. Opening (`Open`, `FromLink`, `Reopen`): the `AdjustLink`
  override, `link with { Values = Snap(link.Values) }`. Applying: `LabSession` gains `protected virtual
  ParameterValues Normalise(ParameterValues values) => values;`, called only at the top of the private
  `ApplyValues` (before `TransitionBetween`): `ApplyParameter` (after its raw range check),
  `ApplyTypedValue`, presets, Try this, `Reset`. Idempotent; `ApplyTypedValue`'s XML doc ("applied
  unsnapped when valid") becomes "applied as the lab's `Normalise` leaves it"; LAB01-LAB10 unchanged.
- `Lab11StageFrame : LabStageFrame<Lab11Session, Lab11Parameters, Lab11Result, Lab11ChartModel>` with
  `new FillPolicy(PreviewItemsPerFrame, HoldItemsPerFrame, RefillItemsPerFrame)`, both Lab08
  constructors including the warm-model hand-over on reopen; while `HeldScales` is set the frame builds
  with them.
- **Held surfaces** (question 15). `Lab11ChartModel` is reusable and keeps the last complete quote-grid
  array per surface. A provisional frame draws the true local volatility from `Lab11Theory`, every
  surface whose stage is in `CompleteStages` *(Q-037, `Lab11Stages`)* from the snapshot, the rest from
  the held arrays. `TagKind => HoldsVisible ? Updating : None` through `Pack(bool updating)` into [10]:
  held means the selected heatmap's stage or the slice's implied line is incomplete; never
  `Provisional`, so every model drag is tagged from its first frame, and after a release the tag stays
  until the final frame. Other discrete changes keep DEC-46. `Lab11ReadoutRoll.Set` skips a readout
  whose stage is incomplete (keeps its target) and mutes it, `IsProvisionalIn =
  !CompleteStages.HasFlag(StageOf(readout))`.

### Stage module: layout v13 and the local-volatility kind

- `KindLocalVolatility = 13` and `Layout.Version` 13 in `lab-stage/core.js` and `StageLayout`, in one
  commit; kinds 0-12 unchanged; the version literals in the LAB01-LAB10 chart-model tests move to 13.
  Renumbering clause as Q-022's: if version 13 or kind 13 is taken when the start gate runs, this spec
  takes the next free pair in a spec amendment.
- A new `lab-stage/kinds/local-volatility.js` exports `{ kinds: [KindLocalVolatility], sameShape,
  between, measure, draw, pointer }`; the entry imports and registers it (Q-041's rule: one kinds file,
  two lines in the entry, one `Kind*` constant in core; `StageModulesTests` covers kind 13).
- Kind 13's Int32 entries (`LayoutLength` 24; shared [0], [1], [6] (Progress = `Max`, 2 850), [10]
  (TagKind), [11] (Prefix = `Max`); question 17):

  | Index | Entry |
  |---|---|
  | [2] | QuoteStrikeCount (51) |
  | [3] | QuoteMaturityCount (50) |
  | [4] | Surface (`Lab11Surface`: 0 local, 1 price, 2 implied, 3 recovered, 4 error) |
  | [5] | SliceMaturityIndex m |
  | [7] | InvalidCount (of the selected surface's mask: recovered and error the recovered mask, implied its own undefined cells) |
  | [8] | SubstitutedCount |
  | [9] | CellsOffset (50 x 51 values, maturity-major; NaN for a hatched cell) |
  | [12] | StatusOffset (50 x 51 status codes `Lab11CellStatus` *(Q-037)*, for the tooltip; `StageLayout.LocalVolatilityStatusUndefined = 255` for an undefined implied cell) |
  | [13] | SliceOffset (51 x 3: true local, implied, recovered at the quote strikes; NaN = gap) |
  | [14] | SliceCurveOffset (241 true local volatilities over the strike axis) |
  | [15] | ScaleTickCount |
  | [16] | ScaleTickOffset |
  | [17] | SlicePlotHeight |
  | [23] | Flags: bit 0 NoData, bit 1 MeasureQ (price or implied surface shown), bit 2 HasCaption, bit 3 BelowScale, bit 4 AboveScale (set by C#, read by JS for the end ticks) |

  The held mask stays on the C# model (for tests), not in the layout.
- Geometry header (Float64, `LocalVolatilityGeometryHeaderLength = 10`): [0] KMin 25, [1] KMax 250,
  [2] TMin 0, [3] TMax 2, [4] ScaleMin, [5] ScaleMax, [6] T\* (snapped), [7] SliceYMin, [8] SliceYMax,
  [9] reserved 0. Cell `(m, q)` covers strikes `K_q +- 2.25` (clipped to the axis) and maturities
  `T_m +- 0.02`.
- `measure`: the heatmap with its colour-scale bar to the right and one always-reserved caption row;
  the slice chart below at full width. **Compact (card) mode**: the selected heatmap only, no scale, no
  tooltip.
- **Tweens**: `sameShape` (same surface and counts); `between` lerps the header, the cell values where
  both frames hold a number and the slice; statuses, NaN cells, the mask and flags are the target's.
- **Pointer** (question 2): the kind-module shape gains an optional `pointer(stage, x, y)` returning an
  overlay or null; core adds canvas `pointermove`/`pointerleave` in `start` (not `Compact`), removes them
  in `stop`, and handles Escape in its keydown after a focused `[data-tip]`, no popover open. A hover
  repaints from `stage.shown`, no .NET call; words are `data-*` templates from `Lab11Text`.

### The heatmap (questions 2, 7, 16)

Headings, scale titles, caption, marker and tooltip words: the copy file (*Heatmap, slice and checks*).

- x "Strike K" over [25, 250], ticks every 25; y "Maturity T (years)" over [0, 2], upward, ticks every
  0.5; a cell per quote (51 x 50). Prices and Implied carry the Q badge (Q-042).
- **Prices** shows `Quote(m, q)` *(Q-037)*, the quotes as Dupire consumes them (noise added, then
  smoothed); at noise 0 and h 0 they equal the model prices.
- **Colour**: DEC-352's ramp as nine tokens `--quant-heat-1` .. `--quant-heat-9` per theme in
  `Styles/app.css`, literal hex, read once with the other tokens; the canvas interpolates linearly
  between stops, the SVG stand-in quantises to the nine stops through Tailwind theme colours
  `heat-1..9`, whose class names appear as literal strings in C# (`"fill-heat-1"` .. `"fill-heat-9"`).
  Scales:
  - **Volatility** (true, implied and recovered share one): `[floor, top]`, `floor` the largest
    multiple of 5 % at or below `0.9 x` the smallest true local volatility on the quote grid (never
    below 0), `top` the smallest multiple of 5 % at or above `1.1 x` the largest (flat 20 % gives
    [15 %, 25 %]);
  - **Prices**: fixed [0, 75];
  - **Error**: sequential `[0, top]`, `top` the smallest 1-2-5 value at or above
    `max(0.01, MaxInteriorError)`, 0.01 when `MaxInteriorError` is undefined; no diverging scale.
  Values beyond the scale take the end colour, and when any drawn cell lies beyond, the end tick reads
  as "at most" / "at least" its value. Ticks: DEC-354. During a model drag the scales are held (DEC-353).
- **Hatch** (R3): a non-valid recovered or error cell, and an undefined implied cell, is drawn as 45°
  lines in `text-muted` at 1px every 4px over `surface`, never coloured; the caption row counts them;
  told apart by pattern, its lines 3:1 against `surface` (DEC-352).
- **SVG stand-in** (tech-lead): `HeatRuns` merges a row's runs of one class or hatch into one `<rect>`;
  one `<pattern>` per SVG, id unique per island and card; 512 KB stage, 128 KB card (as DEC-150).
- **T\* marker**: a 1.5px `highlight` line across the heatmap at T\*, labelled at its right.
- **Tooltip** (WCAG 1.4.13, product-owner): pinned above-right of its cell, corner to corner, flipped
  at the canvas edge, never over the cell or pointer; the hit test prefers the tooltip, so it is
  hoverable and keeps its cell; it goes on leaving both, `pointerleave` or Escape. Words: the copy file.

### The slice chart (question 8)

- Heading with T\* (2 decimals), Q badge; x "Strike K" over [25, 250]; y "Volatility (%)" on its own
  range: the true local volatility over `t` in `[0, T*]` at the quote strikes (`Lab11Theory`), padded
  10 % of the span each side, floored at 0 (DS-19), span at least 4 points, centred (DS-18). Recovered
  dots and a noisy implied line are cut at the plot edge (DS-19).
- True local volatility dashed in the `theory` role over 241 points; recovered as `empirical` dots at
  the quote strikes, invalid ones omitted with a short `text-muted` tick on the x axis; implied as a
  solid `highlight` line through the defined quote strikes, gaps where undefined. End labels never
  overlap (LAB11-4).

### The panel and checks (questions 9, 10)

In definition order; page text in `Q-038-lab11-page.copy.md` (rule 6):

| Label | Range | Step | Page | Display |
|---|---|---|---|---|
| "Base volatility σ₀" | 5 % .. 60 % | 1 % | 5 % | in % |
| "Skew s" | -0.5 .. 0.5 | 0.05 | 0.1 | 2 decimals |
| "Curvature c" | 0 .. 0.5 | 0.05 | 0.1 | 2 decimals |
| "Term slope τ (per year)" | -0.3 .. 0.5 | 0.05 | 0.1 | 2 decimals |
| "Quote noise ε (price units)" | 0 .. 0.05 | 0.001 | 0.005 | 3 decimals |
| "Smoothing bandwidth h (strike units)" | 0 .. 10 | 0.5 | 1 | 1 decimal |
| "Maturity slice T* (years)" | 0.02 .. 1.98 | 0.04 | 0.2 | 2 decimals, snapped |

Fields take any value in range (T\* snaps). Static range labels. No work warning. `Lab11Checks.razor`
under the readouts: a heading (Q badge) and four rows, each "pass" or a violation count with DEC-45's
mark and a formula tooltip (the copy file); when h > 0, one smoothing caption line under the rows
(DEC-340 *(Q-037)*), none at h = 0. The readouts' at-the-money group uses K = 101.5 (q = 17, no grid
node at K = 100) and says so.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape |
|---|---|
| `Lab11ChartModel` | reusable, no per-frame allocation once sized; `From`/`Reusable`/`Copy`/`Update(snapshot, parameters, bool compact = false)`; the held surfaces and the tag (question 15); scales, held scales, floor and end ticks; slice and its axis; flags; `HeatRuns`; `NotComputed`; `Pack`/`Unpack` into v13 kind 13 |
| `Lab11Controls` | the control table above over `LabControlTable` |
| `Lab11ReadoutRoll` | the readouts (question 10) with DEC-45 marks and held provisional values; `PhoneStrip` |
| `Lab11LinkNotices` | as `Lab08LinkNotices` |

### Behaviour rules

1. **Fill** (R1). `policy.Plan(..., itemsPerUnit: 1)` towards `Max` (2 850); a model drag gets
   provisional frames; the release fills with the hold cap (`RefillItemsPerFrame` unused: no
   AfterMove). `noise` and `smooth` restart at the quotes (Q-037); `tstar` and `surface` fill nothing but
   take a fresh snapshot (arrays copied); a `tstar` drag pauses an incomplete fill until release.
2. **Caps** (question 18): `PreviewItemsPerFrame = 300`, `HoldItemsPerFrame = 1 000`,
   `RefillItemsPerFrame = HoldItemsPerFrame`. For a model drag 300 ends exactly at Repriced (every stage
   but Implied); a noise or smooth drag computes 100 implied items per frame and discards them. Retune
   from the x6 profile: preview the largest stage boundary (100, 150, 200 or 300) whose drag frames keep
   p95 <= 33 ms; hold the largest cap that keeps release-to-final <= 500 ms with no single frame much
   over 50 ms.
3. **Before live** (DEC-54): the whole pipeline fills at open (2 850 items, at the level); the server
   prerender computes it synchronously.
4. **Catalogue and shell** (question 4): `LabCatalogue.Built` gains LAB11 after LAB10 in
   `LabGroup.QuantitativeFinance`, hero query `v=1&s=3f9a01c2` (the card draws the recovered heatmap,
   seed-independent at noise 0); `Featured` and the hero unchanged; About's *Available now* gains
   "Dupire and local volatility" and *Next* is the copy file's *About*; `LabPreview` gains
   `case Lab11.Id`.
5. **Determinism**: browser readouts at three states (defaults, `try-noise`, `try-smoothing`) equal
   desktop .NET within Q-037's per-quantity tolerances (its *Acceptance*), counts and statuses exact.
6. **Copy** (question 11): every text is the copy file's, verbatim in `Text/Lab11Text` and
   `Formulas.Lab11*`; Methodology (DEC-34) its *Methodology copy*.
7. **Notation** (question 12): σ_loc, σ_imp and σ̂_loc appear only in MathML formulas; everywhere else
   (HTML text, canvas labels, tooltips, readouts, legend, aria, announcement, summary) uses words ("true
   local volatility", "implied volatility", "recovered local volatility"; short "true local",
   "implied", "recovered"); no underscore notation is ever visible. No " - " prose dashes.

## Domain

No aggregate, persistence or migration; no engine value changes; caps live in `Lab11Session`. Host tests
build their queries from `Lab11.Definition`, never literals; a test "at K = 100" uses q = 17 (101.5).

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
StageLayoutTests (Labs/): Version_IsThirteen (renamed from Version_IsTwelve);
  Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices (changed: covers kind 13).
Lab01ChartModelTests .. Lab09ChartModelTests, Lab10PriceChartModelTests, Lab10MonteCarloChartModelTests,
  Lab10HedgeChartModelTests: (changed) the round-trip tests assert version 13.
StageModulesTests: (unchanged) kind 13 has exactly one registered kind module.
LabSessionTests: Normalise_Default_LeavesValuesUnchanged; ApplyValues_Normalise_RunsBeforeTransitionBetween.
Lab11ControlsTests: ControlSpec_EveryLab11Parameter_HasOne; Sliders_HaveTheDecidedStepsPagesAndUnits
  (sigma0 in %; T* step 0.04 from 0.02); RangeLabels_AreStatic.
Lab11SessionTests: FromLink_OpensParsedState; FromLink_InvalidKey_OpensDefaultWithNotice;
  Open_FillsSynchronously (DEC-54); Open_EveryReachableState_SizeAgreesAndHasNoProgress (Q-032 C1);
  HasProgress_IsFalse; ModelDrag_IsContinuousAndGetsProvisionalFrames; ModelDrag_Release_RequestsMorph;
  NoiseOrSmoothingChange_KeepsForwardSolve; SurfaceChange_CrossFadesAndFillsNothing;
  SliceMaturityChange_RedrawsWithoutTransitionAndFillsNothing;
  ApplyTypedValue_OffGridTStar_AppliesSnappedValue (R4, DEC-334);
  ApplyTypedValue_Sigma0_ReadsPercentAndRefusesInDisplayUnits (Q-044);
  FromLink_OffGridTStar_OpensSnappedAndCanonicalQueryCarriesIt; Reopen_OffGridTStar_OpensSnapped;
  CanonicalQuery_SnappedTStar_ParsesBackToSameValues;
  ApplyParameter_OutOfRangeTStar_RefusedWithRangeMessage;
  QuoteMaturityIndexOf_EverySliderValue_IsItsIndex (stop i maps to m = i, all 50);
  Preset_SetsTheFourModelValuesKeepsNoiseSmoothingViewsAndSeed (DEC-338);
  TryThis_SetsListedValuesAndKeepsSeed (DEC-339); TypedValue_OutOfRange_IsRefusedKeepingLastValid;
  CanonicalQuery_IsLabLinkFormatOfCurrentStateWithoutProgress; ShareUrl_IsAbsoluteLab11Link;
  ComputationError_SetsFailedAndKeepsLastSnapshot (ENG-04); Caps_AreTheDecidedValues.
Lab11StageFrameTests: Step_PassesOneItemPerUnit; Step_ModelDrag_DrawsHeldSurfacesWithUpdatingTag;
  Step_ModelDrag_LocalSelectedWithImpliedSliceHeld_SetsUpdatingTag (question 15);
  Step_Release_DrawsCompleteWithMorphAndClearsTag; Step_Reopen_HandsOverWarmModel.
Lab11ChartModelTests: Heatmap_IsQuoteGridMaturityMajor (R2); Heatmap_EachSurface_ReadsItsAccessor
  (Prices reads Quote, question 16); Hatch_NonValidRecoveredAndErrorCellsAreNaNWithStatus (R3);
  Hatch_UndefinedImpliedCellsAreNaNWithStatus255; Caption_PerSurface_CountsItsInvalidOrUndefinedCells;
  Scale_VolatilitySurfacesShareOneScale (DEC-352); Scale_VolatilityIsFiveMultipleFloorAndTop;
  Scale_PricesAreZeroTo75; Scale_ErrorIsOneTwoFiveAtOrAboveMaxError;
  Scale_ErrorWithNoValidCell_IsZeroToOnePercent; Scales_HeldDuringDrag_RefitOnRelease (DEC-353);
  Scale_CellsBeyond_EndTicksReadAtMostOrAtLeast; Slice_IsTrueLocalImpliedRecoveredAtSnappedMaturity
  (R4, R5); Slice_CurveIsTrueLocalVolatilityOver241Points; Slice_YAxisFitsTrueLocalPaddedWithMinimumSpan
  (DS-18); Marker_IsAtSnappedTStar; HeldSurfaces_ProvisionalUsesLastCompleteForIncompleteStages;
  Tag_IsUpdatingOnlyWhileAVisibleElementIsHeld (written to [10]; never Provisional);
  MeasureFlag_OnlyForPriceAndImplied (FIN-03); NotComputed_HasNoCells;
  Pack_RoundTripsThroughLayoutV13KindLocalVolatility; Pack_FlagsCarryEveryBit (bits 0-4);
  Pack_LastIndexIsTwentyThree; Compact_DrawsSelectedHeatmapOnly;
  Pack_ReusedBuffers_AllocateNothingPerFrame; HeatClasses_AreLiteralStrings;
  HeatRuns_MergeEqualClassCellsPerRow.
Lab11ReadoutRollTests: Readouts_AreInvalidCountErrorSliceValuesAndRepricing (question 10);
  Readouts_AtTheMoneyGroup_UsesStrike101Point5; Readouts_IncompleteStage_HoldsValueAsProvisional;
  Readouts_NoValidCell_UndefinedWithReason (MaxInteriorError, TryRepricedPrice false);
  Readouts_UndefinedImplied_ShowsReason; Checks_PassOrViolationCountPerRule;
  Checks_SmoothingCaption_OnlyWhenHAboveZero (DEC-340); PhoneStrip_IsInvalidErrorChecks.
Lab11LinkNoticesTests: RejectedKeys_NameTheirLabels.
Lab11TextTests: LocalAndImplied_AreLabelledApart (LAB11-4); Notation_NoUnderscoreSymbolsOutsideFormulas
  (rule 7); Copy_HasNoSpacedHyphenProseDash (rule 7); InvalidReasons_AreVerbatim;
  TryThisAndPresets_PromiseNoExactOutcome; Summary_WithAndWithoutNoise; Announcement_NamesEveryValue;
  Paper_IsYearNoteCitationAndUrl.
MethodologyTextTests: Lab11_StreamsAndLocalVolatility_AreVerbatim.
TokenContrastTests (Styles/): HeatRamp_LowEndMeetsThreeToOneAgainstSurfaceInBothThemes,
Hatch_LinesMeetThreeToOneAgainstSurfaceInBothThemes.
ChartTitleWidthsTests: (changed) the y-title lists carry the LAB11 heatmap and slice titles.
LabCatalogueTests: Built_HasLab01ToLab11InOrder (renamed from ..Lab10..);
  Lab11_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion; the four catalogue theories gain lab11.
Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests.Lab11.cs (new partial): Get_Lab11_RendersTitlePaperExplanationAndFormulasOnTheServer;
  Get_Lab11_PrerendersTheIslandAsWebAssemblyComponent; Get_Lab11_PrerendersControlsDisabled;
  Get_Lab11_PrerendersSurfaceSelectorInKeyOrder; Get_Lab11_HasNoPlaybackBarAndNoPlaybackShortcuts;
  Get_Lab11_WithQuery_PrerendersThatState; Get_Lab11_LinkedSliceMaturity_PrerendersSnappedValue (R4);
  Get_Lab11_InvalidQuery_PrerendersTheNotice; Get_Lab11_HasNoscriptNotice;
  Get_Lab11_PrerendersHeatmapHatchAndSlice (R3); Get_Lab11_PrerendersNoArbitrageChecks;
  Get_Lab11_PriceAndImpliedCarryTheQBadge (FIN-03); Get_Lab11_Defaults_StageSvgIsAtMost512KB;
  Get_Lab11_CarriesNonceNoindexAndNoSetCookie.
QuantBffHostTests.HomeLabs.cs: Get_Labs_ListsLab11CardAfterLab10;
  Get_Labs_Lab11CardPreview_SvgIsAtMost128KB; Get_Home_FeaturesThreeLabsWithoutLab11AndHeroStaysLab01.
QuantBffHostTests.Shell.cs: Get_AnyPage_LabsMenuListsLab11UnderQuantitativeFinance.
QuantBffHostTests.MethodologyAbout.cs: Get_About_ListsEveryBuiltLabUnderNowInLabOrder
  (changed: eleven; Next per rule 4); Get_Methodology_HasLab11StreamsAndLocalVolatility.
```

**Manual verification**, recorded by the review round:

1. **Browsers**: Chromium, enforced CSP, no console error: every surface with scale, end ticks and
   hatch; the tooltip hoverable and Escape;
   the T\* marker; slice labels and y axis; drags with held scales and the "Updating…" tag; no playback
   bar; both themes, reduced motion; 320-1440 px, selector wrap; paper, card, About, menu.
2. **Determinism**: rule 5.
3. **Performance** (question 5): `measure.mjs` gains `PAGE11` and `l11-` cases; Release, Production,
   x6, median of 3; no timing is asserted before measurement:

   | Case | Kind | Setup | Gate |
   |---|---|---|---|
   | `l11-load-default` | load | defaults | longest task before live, load to final draw: recorded |
   | `l11-drag-skew-default` | drag | defaults | p95 <= 33 ms; a miss is DEC-68's residual (DEC-180) |
   | `l11-drag-sigma0-default` | drag | defaults | as above |
   | `l11-drag-noise-default` | drag | `noise=0.01` | as above |
   | `l11-drag-implied-surface` | drag | `surface=implied`, skew drag | as above (the one held surface) |
   | `l11-drag-tstar-default` | drag | defaults | p95 <= 33 ms, allocation and GC recorded (a miss: Q-037 amendment, shared arrays) |
   | `l11-release-skew-default` | release | defaults, last input to final draw | <= 500 ms (ENG-61; a miss is a finding for tech-lead) |
   | `l11-surface-switch` | clicks | defaults | final draw <= 500 ms |
   | `l11-reopen-default` | reopen | default to `noise=0.01` | <= 1 100 ms to final draw |
   | `l11-memory` | memory | defaults | heap < 256 MB (ENG-65) |

   Profile (tech-lead): implied ms per item from the later release hold frames (1 000 implied items
   each); forward as the skew-drag preview frame minus the noise-drag frame plus 100 x implied; the
   other stages and each stage's largest item from a desktop `Stopwatch` tool ("not x6"); draw share,
   prerender time of page and card. Caps follow (rule 2); a stage whose largest item is over about 4x
   another's is re-cut in this spec's tasks, values unchanged.

## Architecture docs at merge

- `quant/labs/lab11-dupire-and-local-volatility.md` (Q-037 creates it): *Page* (page and island, held
  surfaces, scales and the tag, the T\* snap, the tooltip, the SVG stand-in), the host and perf cases
  with measurements, *Manual browser checks*.
- `quant/lab-framework.md`: *The layout table* gains kind 13's table (v13); *The stage module*: the
  kind-module shape gains `pointer?`, *Key routing* the canvas Escape; *Lab-generic and per-lab types*
  gains `LabSession.Normalise` (`ApplyValues` only).
- `quant/frontend.md`, *Quant design tokens*: the `--quant-heat-*` ramp and its literal Tailwind classes.
- `01-Solution-Structure.md`, *Quant frontend: lab-generic and per-lab types*: the Lab11 folder.
- Doc 02 gains the `heat` ramp tokens; doc 05 a pointer line to this copy.

## Plan

Quant.Web inside out, as Q-036: the stage layout and the plain types first, then the session and the chart
model, then the island, the page and the listing. No `*.Sdk`, no endpoint, no migration; no published SDK
contract changes. **Order**: every task assumes Q-037's LabEngine types (`Lab11`, `Lab11Surface`,
`Lab11Parameters`, `Lab11Grid`, `Lab11Theory`, `Lab11Stages`, `Lab11CellStatus`, `Lab11ArbitrageChecks`,
`Lab11Run`, `Lab11Snapshot`) are on `main`; no code lands before Q-037 merges.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-037 merges, rebase onto `main`;
  re-check every member marked *(Q-037)* against the merged code, read `StageLayout.Version` and the highest
  `Kind*` (12 and 12 at planning) and take the next free pair (renumbering clause: a taken pair moves task 1's
  literals and `Version_IsThirteen`'s name in a spec amendment); fix any drift in a spec commit before wave 1.
  *Result (2026-10-26, main 66093834):* passed - `StageLayout.Version` 12, highest kind 12 (`KindHedge`), so v13 / kind 13 stand; every *(Q-037)* member matches the merged engine (`Lab11.Slug`, `Lab11Surface` order, `Lab11Grid.WorkItems` 2 850, `QuoteMaturityIndexOf` clamped and decimal-midpoint ties (Q-037 tech-lead), `Lab11CellStatus : byte`, `Quote(m, q)` smoothed, DEC-340 low-strike edge, `noise`/`smooth` keep the forward solve). `LabControls.SliderValue` rounds to the spec's decimals, so a snapped T\* is the decimal double and re-snaps to itself. No drift.
- **One-way doors**: the public path `/labs/dupire-and-local-volatility` and LAB11's listing in the
  catalogue, the Labs menu and About (task 5).
- **Review round, not a task**: the perf cases of task 6 at x6 and the profile (*Manual verification* 3; the
  desktop `Stopwatch` timings are a review-round scratch harness, not committed); the caps retune (rule 2)
  lands `Lab11Session`'s constants and `Caps_AreTheDecidedValues` as a review-round fix group, and a stage
  re-cut, if the profile calls for one, as another (values unchanged). Determinism (rule 5) and the browser
  checks run there too.
- **Shared files.** `StageLayout.cs`, `lab-stage/core.js`, `lab-stage.js`, `Styles/app.css` and the version
  assertions of the LAB01-LAB10 chart-model tests in task 1 only; `Lab11Text.cs`, `Formulas.cs`,
  `MethodologyText.cs`, `ChartTitleWidths.cs`, `Lab11Controls.cs` and `ILab11Computation.cs` in task 2 only;
  `Lab11ChartModel.cs` is created by task 2 (the static scales and slice axis only, which the session holds)
  and completed by task 4; `LabSession.cs`, `Lab11Session.cs` and `Lab11ReadoutRoll.cs` in task 3 only;
  `LabCatalogue.cs`, `LabPreview.razor`, `AboutText.cs`, Quant.Bff and every `QuantBffHostTests.*.cs` in task 5
  only (task 5 may trim `Lab11StageSvg.razor` if a host size budget fails); `test/Quant/perf/measure.mjs`, its
  README and `ui-check/check.mjs` in task 6 only.
- **Test sizes**: the engine fills 2 850 items per state, so tests use the defaults; no 1M runs. A task runs
  `Kmg.Lumini.Quant.Web.UnitTests` (and `Kmg.Lumini.Quant.Bff.IntegrationTests` when it touches Quant.Bff)
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 6 - Wave 2: 3, 4 - Wave 3: 5.

- [x] 1. Layout v13, the local-volatility kind and the heat ramp: `StageLayout` (version 13,
  `KindLocalVolatility`, kind 13's indices and flags, `LocalVolatilityGeometryHeaderLength`,
  `LocalVolatilityStatusUndefined`), `lab-stage/core.js` (`Version`, `KindLocalVolatility`, the heat tokens read
  with the others, the optional `pointer` hook with canvas `pointermove`/`pointerleave` in `start`/`stop` and
  the Escape in keydown), the new `lab-stage/kinds/local-volatility.js` (`sameShape`, `between`, `measure`
  with scale bar, caption row and slice chart, compact mode, `draw` with hatch, end ticks, T\* marker, slice
  lines, dots and end labels, `pointer` with the pinned tooltip from `data-*` templates) and its registration
  in `lab-stage.js`; `Styles/app.css` `--quant-heat-1..9` per theme and the Tailwind `heat-1..9` colours; the
  version assertions of the LAB01-LAB10 chart-model tests move to 13. Tests: `Version_IsThirteen`,
  `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed `Lab01ChartModelTests` ..
  `Lab09ChartModelTests`, `Lab10PriceChartModelTests`, `Lab10MonteCarloChartModelTests` and
  `Lab10HedgeChartModelTests`, `StageModulesTests` (unchanged, kind 13),
  `HeatRamp_LowEndMeetsThreeToOneAgainstSurfaceInBothThemes`, `Hatch_LinesMeetThreeToOneAgainstSurfaceInBothThemes`. -
  Depends on: none
- [x] 2. Text, plain types and the scales: `Lab11Text` (the whole copy file, the heatmap and slice titles,
  tooltip templates, `Paper`, `RejectedKeyLabel`), `Formulas.Lab11*`, `MethodologyText`'s LAB11 streams and
  local volatility, `ChartTitleWidths` entries, `Lab11Controls`, `Lab11LinkNotices`, `ILab11Computation`,
  `Lab11RunComputation`, `Lab11Result`, and `Lab11ChartModel.cs` with only the pure scales (volatility,
  prices, error) and the slice y axis. Tests: every `Lab11ControlsTests`, `Lab11LinkNoticesTests` and
  `Lab11TextTests` name, `Lab11_StreamsAndLocalVolatility_AreVerbatim`, the changed `ChartTitleWidthsTests`,
  `Scale_VolatilitySurfacesShareOneScale`, `Scale_VolatilityIsFiveMultipleFloorAndTop`,
  `Scale_PricesAreZeroTo75`, `Scale_ErrorIsOneTwoFiveAtOrAboveMaxError`,
  `Scale_ErrorWithNoValidCell_IsZeroToOnePercent`, `Slice_YAxisFitsTrueLocalPaddedWithMinimumSpan`. -
  Depends on: none
- [x] 3. `LabSession.Normalise` (called at the top of `ApplyValues`, `ApplyTypedValue`'s XML doc) and
  `Lab11Session` (hooks table, caps, `HeldScales` at a model drag start and the morph at its end, the T\* snap
  in `AdjustLink` and `Normalise`, transitions, presets and Try this) with `Lab11ReadoutRoll` (readouts, the
  K = 101.5 group, held provisional values, undefined reasons, checks rows and the DEC-340 caption,
  `PhoneStrip`). Tests: `Normalise_Default_LeavesValuesUnchanged`,
  `ApplyValues_Normalise_RunsBeforeTransitionBetween`, every `Lab11SessionTests` and `Lab11ReadoutRollTests`
  name. - Depends on: 2
- [x] 4. `Lab11ChartModel` completed (reusable buffers, the quote-grid cells per surface, held surfaces and
  the tag, statuses and hatch, captions, held scales and end ticks, slice and its 241-point curve, marker,
  flags, `NotComputed`, compact mode, heat classes, `HeatRuns`, `Pack`/`Unpack` into v13 kind 13) and
  `Lab11StageSvg.razor` (kind 13, merged runs, one `<pattern>` per SVG with a unique id). Tests: every
  `Lab11ChartModelTests` name not in task 2. - Depends on: 1, 2
- [x] 5. The island, the page and the listing: `Lab11StageFrame` (`FillPolicy` with the caps, one item per
  unit, held scales, warm-model hand-over), `Lab11Lab` (no playback bar or shortcuts, registered as
  `Lab08Lab`), `Lab11Panel` with the surface selector, `Lab11Stage`, `Lab11Readouts`, `Lab11Checks.razor`,
  `Lab11TheoryBlock`, `Lab11WhatYouSee`, `Lab11StageLegend`, `Lab11Preview`; Quant.Bff
  `DupireAndLocalVolatility.razor` and the LAB11 paragraphs in `Methodology.razor`; `LabCatalogue` (LAB11 after
  LAB10, hero query), `LabPreview` (`case Lab11.Id`), the Labs menu, `AboutText` (*Available now*, *Next*).
  **One-way doors: the public path and the listing.** Tests: every `Lab11StageFrameTests` and
  `LabCatalogueTests` name and every `QuantBffHostTests` name of *Acceptance*. - Depends on: 3, 4
- [x] 6. Tooling: `measure.mjs` gains `PAGE11`, its done-condition and every `l11-` case of the perf table,
  and its README rows; `ui-check/check.mjs` `PAGES` gains lab11 with `surface=implied` and `surface=error`
  states. No unit tests (tooling). Mechanical: yes. - Depends on: none

## Review

review=none (owner's default): `security-reviewer` (selected by browser JavaScript and Quant.Bff) PASS, no
finding. The plan's review-round items (browser checks, determinism, x6 performance, profile, caps) ran
as a measurement agent at fc77a98f (round 1) and f766b956 (round 2); same-session idle rAF 31.2 ms.

| ID | Sev | Where | Problem | Disposition |
|---|---|---|---|---|
| I-1 | minor | `Lab11ChartModel` scale ticks | five even ticks (0, 18.75, ...) | product-owner DEC-354; fixed 6ddc1a90 |
| H-1 | major | DEC-352 hatch contrast | 3:1 against the hatch lines infeasible in dark | product-owner, DEC-352 amended; tests split |
| UI-1 | major | `Lab11StageSvg` at 320-768, script off | sideways scroll (readout tooltip, slice end labels) | fixed (r1-a) |
| UI-2 | major | same, 320 | heatmap ~40 px tall, x labels collide | fixed (r1-a): 8rem least, thinned labels |
| UI-3 | minor | same | colour-scale title into the plot | fixed (r1-a); ui-check rule for a right-side title |
| UI-4 | minor | `ChartTitleWidths` | no colour-scale title entry | fixed (r1-a), measured widths |
| UI-5 | minor | `local-volatility.js` at 320 | caption overruns the scale labels | fixed (r1-a): second caption row |
| P-1 | major | drags, tstar drag, release | ~100 ms per drawn frame in .NET | tech-lead FG-PERF: snapshot reuse, held surfaces by reference, cached true local, edge count, `Lab11Stage.ShouldRender` (r1-b); residual DEC-355 |
| P-2 | major | caps | Hold 1 000 frames ~177 ms (ENG-62) | tech-lead: Preview 300, Hold/refill 250 (r2-a); floor ~530 ms for any cap |
| P-3 | major | reopen 1 761 ms | island re-created on same-page navigation, synchronous fill | residual DEC-355; framework follow-up (status.md marker) |
| E-1 | minor | Implied surface, shortest maturities and wings; slice kink near K 38 at skew 0.2 | top colour where the model has none | tech-lead: method limit (time value <= 2.7e-5, vega <= 1.5e-8); product-owner: caveat 3 (r1-c) |
| E-2 | minor | try-smoothing largest error 243 % vs try-noise 101.7 % | max over valid cells grows as wing cells return | product-owner: tooltip and try-smoothing clause (r1-c) |

Results (x6, median of 3, round 2): drags p95 skew 161.6, sigma0 113.4, noise 154.2, implied-surface
147.8, tstar 91.6 ms; release to final 728.7 ms (Hold 250; 759.7 at 150, 632.6 at 1 000); surface switch
339.6 ms (pass); reopen 1 761 ms (l4 control 927; 0 hold frames); memory 51.5 MB (pass); load longest
task 2 558 ms. Determinism (rule 5) passes: prerender and WASM readouts identical at defaults,
try-noise, try-smoothing. Profile: implied ~0.17 ms per item at x6; Repriced item 200 and Quotes item 100
exceed 4x their medians but fall in every preview frame alike - not re-cut (tech-lead). ui-check lab11
107/107 after round 1. Residuals accepted for 1.0: DEC-355. Parked: Newton implied inversion (engine
Tier 1), fixed per-update cost, AOT/worker (DEC-180), island retention on reopen.

## Open questions

Answered (each by its section): 1 split, order, v13 kind 13, tech-lead (DEC-236); 2 2D only,
product-owner (DEC-331); 3 Q badge, product-owner; 4 catalogue, About, product-owner (DEC-239); 5
performance, tech-lead; 6 selector, product-owner; 7 colour scales, product-owner (DEC-352), tokens
tech-lead; 8 slice axis, product-owner, main agent; 9 panel, 10 readouts, 11 copy, 12 notation, 13 no cell keys, 14 no heatmap picking, 16 Prices shows quotes: product-owner;
15 held surfaces, tech-lead and product-owner; 17 layout, 18 caps, 19 start gate, tech-lead; 20 `tstar`
snap via `AdjustLink` and `Normalise`, tech-lead, silent (main agent).
21 review, tech-lead: kind module, pointer, LAB10's control hooks, move hooks, release morph, tag after release, flags 3-4, `HeatRuns` and budgets, tolerances, profile method,
fresh snapshots, held readouts. 22 review, product-owner: dashes, tooltip, reasons, held scales (DEC-353), drag tag, Error top,
DEC-340 caption; 23 DEC-354, DEC-352, product-owner.

Open: none.
