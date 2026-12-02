# Q-066 - The LAB14 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab14.WorkWarningLevel`'s value only), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab14-linear-regression-and-least-squares.md, docs/Architecture/quant/lab-framework.md, docs/Architecture/01-Solution-Structure.md
- **Copy:** [Q-066-lab14-page.copy.md](Q-066-lab14-page.copy.md) - every page text and visual metric quoted below lives there
- **Branch:** `spec/Q-066-lab14-page`, off `main`; its model is Q-065 on `spec/Q-065-lab14-model`

Tier 2: a public path (DEC-448), a chart kind, the first drag interaction, LAB14's performance
acceptance (Q-065 R1). Q-062 *Set plan* (DEC-456), range DEC-511..530; code starts after Q-065 merged.

## Problem

Q-065 specifies LAB14's engine and link and leaves R1-R5 to this page, but nothing shows LAB14.
Quant.Web has LAB01-LAB13 and sixteen chart kinds at layout v15 (`KindJoint = 15`,
`StageLayout.cs:501`), none draws a draggable line, an error surface or a residual plot, and the stage
module reads the pointer only for LAB11's tooltip, with no bridge export that sets a parameter.

## Outcome

- `/labs/linear-regression-and-least-squares` in `SharpeAndTheCapm.razor`'s shape on Q-019's base types:
  the scatter as the stage, the SSE map and the residual plot under it, and the paper header (Legendre
  1805, a book in French).
- Playback at 2.5 points/s; a model, trial or extra change draws nothing new (Q-065 R2).
- The trial line's two handles, the extra point and the map's trial point are dragged with a pointer;
  each has its sliders (WCAG 2.5.7).
- LAB14 joins the catalogue after LAB13 (DEC-449), the Labs menu, About and Methodology, its card and
  methodology text in en/es/uk (DEC-455); the page in English, in Q-060's converted form.
- LAB14 meets *Acceptance*; `Lab14.WorkWarningLevel` is confirmed or set to N\*.

## Out of scope

- **The engine** (Q-065) and the base types (Q-019): a missing member is a finding, an amendment there.
- **Spanish and Ukrainian lab-page text**: a Tier 0 recipe PR after merge (DEC-455).
- Robust SEs, a 3D surface, per-point tooltips, dragging points (DEC-450, DEC-331, DEC-86); a map
  colour bar.
- **Drag on any other lab**; the drag hook is general but only kind 16 uses it.
- **A compute worker or AOT** (DEC-180's parked levers).
- Other pages' changes beyond the catalogue, menu, About, Methodology and the layout bump.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 16 with its drag hook and bridge export, and the plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/LinearRegressionAndLeastSquares.razor`, `@page
  "/labs/linear-regression-and-least-squares"` (`Lab14.Slug`), in `SharpeAndTheCapm.razor`'s shape over
  `Lab14Text`, the island's second root `LabPaper` with `Lab14Text.Paper` (`CitationLanguage: "fr"`,
  `PaperLanguage` "in French", `PaperIsBook = true`, as `Lab02Text`). **One-way door: the public path.**
- The island `Labs/Lab14LinearRegressionAndLeastSquares/Lab14Lab.razor` and its set, LAB09's names
  with `Lab14` (`Lab14Panel` ... `Lab14Preview`, `Lab14Session` ... `Lab14Axes`).
- Text: `Text/Lab14Text` (non-static, virtual members, `QuantText.Lab14` built with `Pick`, no Es/Uk
  factory entry; *Conversion rules* of `lab-framework.md`) with `Lab14NoSpread { X, Y, Residuals }`,
  `Formulas.Lab14*`; the three y titles each with a `ChartTitleWidths` entry; ui-check's `LABS` gains lab14.
- `n` on a ladder as LAB09's periods: `Lab14Controls.PointsLadder` = 3, 5, 10, 20, 30, 50, 100, 200,
  500, 1 000, a page of 3 rungs; an in-range non-rung URL `n` behaves as LAB09's.

### The per-lab contract (Q-019 DEC-113)

- `ILab14Computation : ILabComputation<Lab14Parameters, Lab14Snapshot>` plus `double X(int point)` and
  `double Y(int point)` only (R3); `Lab14RunComputation` over one `Lab14Run` (`Unfilled` on first `Retarget`).
- `public sealed record Lab14Result(Lab14Snapshot Snapshot, Lab14Parameters Parameters)`.
- `Lab14Session` as `Lab09Session`, except `const double PointsPerSecond = 2.5` and the hooks:

  | Hook | LAB14 |
  |---|---|
  | `SizeOf` / `WorkTotal` | n |
  | `UnitsPerSecond` / `ItemsPerUnit` | 2.5 / 1 (Q-065 R2) |
  | `TransitionBetween` | seed cross-fades; a model value morphs; `n` grows; `extra` morphs (x range, lines; the point fades); `c0`, `c1` morph on a slider change, none during a drag; `squares`, `reverse` `CrossFade` |
  | `IsContinuous` | overridden (the base counts Model only, `LabSession.cs:762`): the data sliders, `c0`, `c1`, `xo`, `yo`; `n` held. `OnMoveStarting` holds the axes for any id (`Lab09Session.cs:128-134`) |

- **Two values as one change**: `LabSession` gains `public LabChange ApplyParameters(string
  firstId, double first, string secondId, double second, bool drag = false)`: one invalid value refuses
  both, the second checked against `Values.With(firstId, first)`; continuous iff both ids are; the
  move hook runs once with `firstId` first; else `ApplyParameter`'s logic (`LabSession.cs:366-394`).
- `public enum Lab14DragTarget { LineLeft, LineRight, Extra, MapPoint }`, the module's handle ids.
- **Two-value drag.** `Lab14Session.ApplyStageDrag(Lab14DragTarget target, double a, double b, bool
  final)`: `LineLeft`/`LineRight` arrive as the handle's new y and become `(c0, c1)` by
  `Lab14ChartModel.LineThroughHandles` (handles at x = -2 and 2: `c1 = (yR - yL) / 4`, `c0 = (yL + yR)
  / 2`), the other handle's y from the current `c0`, `c1`; `MapPoint` is `(c0, c1)`, `Extra` `(xo,
  yo)`. The dragged handle's y, and `xo`, `yo`, are quantised to the slider step in handle space and
  clamped there, so the other handle never moves (rule 3); `MapPoint` clamps each value. A move calls
  `ApplyParameters` with `drag: true`; `final` applies no value: after a move it calls `DragEnd()`,
  with no move (a click) it changes nothing. `Extra` with `extra` off answers `false`.
  `Lab14Lab.StageDrag` follows `Lab09Lab.SliderKey` (`Lab09Lab.razor:510-548`), `Dragging` then
  `DragEnded`.
- **Fit OLS.** `Lab14Session.FitOls()` reads the shown snapshot's `Fit` (during playback the frame on
  screen, no pause): when `Intercept` and `Slope` are defined it applies both, full precision, clamped
  to the sliders' ranges, as one non-drag change and returns whether it clamped; otherwise it changes
  nothing (Q-065 R5). Disabled with the fit's undefined reason (copy) while the shown fit is undefined,
  without a hint with no result (DEC-54). The clamp note clears on any change that moves a line: `c0`,
  `c1`, any Model or Size value, the seed, progress, a preset, Try this, Reset, Reopen, Open; only
  `squares` and `reverse` leave it.
- `public readonly record struct Lab14Axes(double XMin, double XMax, double YMin, double YMax, double
  ResidualMax)`; the SSE map's axes are fixed (the sliders' ranges), so they are not held.
- `Lab14StageFrame : LabStageFrame<...>` as `Lab09StageFrame`.

### Stage module: layout v16, the regression kind and the drag hook

- In one commit: `StageLayout.Version` = 16 and `KindRegression = 16` in C# and in `lab-stage/core.js`;
  `kinds/regression.js` (`capm.js`'s shape plus `drag`), registered in `lab-stage.js`; kinds 0-15
  unchanged; the LAB01-LAB13 chart-model tests' version literals move to 16 and
  `StageLayoutTests.Version_IsFifteen` becomes `Version_IsSixteen` (Q-031's clause). It also moves `heatRamp`, `heatColor`, `parseHex` and the ramp cache (`rampKey`, `ramp`) from
  `kinds/local-volatility.js` into `core.js`, exporting `heatRamp` and `heatColor` only.
- **The `drag` hook** (optional, general): `drag: { hit(stage, x, y), move(stage, handle, x0, y0, x, y)
  }`. Core registers its listeners lazily in `draw`, on the first frame whose kind has `drag`, only
  for a stage not started Compact (`stage.dragListeners` null), removes them in `stop`
  (`core.js:800-802`), and dispatches every event through `stage.shown`'s kind, as `pointerAt` does
  (`core.js:776-784`). `hit` returns a handle id or null: the nearest centre within its 24 px target,
  ties `Extra`, `LineRight`, `LineLeft`, painted in reverse order. On a
  handle's `pointerdown` core records the position, takes pointer capture and sets `grabbing`; `move`
  returns the handle's values at pointerdown plus the pointer delta in data units. Core coalesces
  `pointermove`s and sends one `StageDrag` per animation frame; `pointerup`, `pointercancel` and
  `lostpointercapture` send `final = true`. Hit-testing uses `getBoundingClientRect`; a hover-capable
  pointer's non-drag `pointermove` sets `grab` over a handle; a pointerdown on nothing does nothing.
- **Touch:** default `touch-action`; a `touchstart` listener `{ passive: false }` calls
  `preventDefault()` only when `hit` returns a handle; no drag-mode toggle; the `pointer` hook unchanged.
- **The bridge**, the `SliderKey` path: `[JSExport] LabStageBridge.StageDrag(int stageId, int handle,
  double a, double b, bool final)` -> `LabStageRegistry.StageDrag(int id, ...)` (`TryGet(id, out var
  stage) && stage.StageDrag(...)`) -> `ILabStage.StageDrag(int handle, double a, double b, bool final)
  => false`, a default member, so the other labs' components stay unchanged.
- Kind 16's Int32 entries (avoiding the shared [0], [1], [6], [10], [11]):

  | Index | Entry |
  |---|---|
  | [2] | PointCount P (= Prefix; 0 only under NoData) |
  | [3] | n |
  | [4] | PointsOutside (beyond the held scatter axes) |
  | [5] | Flags: bit 0 NoData (no result), 1 OlsLine, 2 Extra, 3 WithoutExtraLine, 4 Squares, 5 Reverse, 6 HasCaption, 7 Heteroskedastic, 8 MapNoData (m < 2: map and residuals empty, OLS marks off, caption "Needs at least 2 points.") |
  | [7] | PointsOffset (= `RegressionGeometryHeaderLength`, 22; 2P: x, y) |
  | [8] | MapOffset (= 22 + 2P; G x G SSE values, slope-major, G = `Lab14ChartModel.MapSize` = 41) |
  | [9] | m, the fit's observation count |
  | [12] | SmallPlotHeight (400; 0 in compact mode) |
  | [13] | ResidualsOffset (= MapOffset + G²; P + 1 residuals, the extra point's last, NaN when undefined) |

- Geometry header (Float64, 22): [0]-[3] scatter XMin, XMax, YMin, YMax (held during a drag); [4]/[5]
  true intercept and slope; [6]/[7] OLS intercept and slope, the contours' centre (NaN when
  undefined); [8]/[9] c0, c1; [10]/[11] the fit without the extra point (NaN when off); [12]/[13] x_o,
  y_o; [14]/[15] the reverse line in y-on-x form (NaN when off or undefined); [16] ResidualMax;
  [17]/[18] map SSE minimum and maximum; [19] XMean; [20] `Fit.Sxx`; [21] the level base L.
- `measure` as `capm.js`: the scatter at 2:1 with a caption row, the map left and residuals right from
  768 px, else stacked; `data-plot-box` (measure.mjs only) is JSON, CSS px from the canvas's corner:
  `{scatter:{x,y,w,h,xMin,xMax,yMin,yMax}, map:{...} or null}`, written when it changes.
  **Compact**: the scatter with the true and OLS lines, no drag.
- **Tweens**: `sameShape` is "same P when morphing" (as `sameShapeCapm`, `kinds/capm.js:139-141`),
  flags left out; `between` lerps the header (x range, lines), the points both frames hold, the map
  cells and residuals, and fades the extra point by `e` when bit 2 differs (else the target's value).

### The scatter

- x over [-3.3, 3.3] with `extra` off, [-6.6, 6.6] on (DS-12's morph; integer ticks, ends unlabelled,
  DEC-194). y (`AxesFor`) is the union of `Lab14Theory.YRange`, the true line at XMin and XMax, and
  `y_o` when on, plus 5 % of its span per end rounded outward to the tick step (DEC-399, DEC-513); held
  during any drag, refit on release (DS-19). Points outside are counted in the caption.
- **DEC-511** (DS-19 exception): the trial line, its residual segments and squares never set y and are
  clipped at the plot edges with no cue, as are the OLS and without-extra lines (DEC-205). A trial
  handle outside y is drawn whole, centred on the nearest edge at its x, with the outward chevron in
  the highlight role (DEC-166), its hit target there; dragging it still sets its true value.
- Lines: true dashed theory, OLS solid empirical (bit 1), without the extra point dashed empirical
  (bit 3), reverse dotted empirical (bit 5), the trial line in the highlight role with handles at x =
  -2 and 2; residual squares are true squares on screen (area proportional to e²); metrics in the copy.

### The SSE map and the residual plot

- **SSE map**: c0 over [-10, 10] (x), c1 over [-5, 5] (y), the trial sliders' ranges (Q-065).
  `Lab14ChartModel` fills G x G cell centres with `Fit.SseAt` (Q-065 R4) into a reused buffer,
  recomputed only on a fit change (prefix, model, extra, seed), never on `c0`/`c1`; it colours `log10(1 + SSE / SseMin')`, `SseMin' = max(Sse, 1e-12 m)`, on the nine-stop heat ramp
  (`tokens.heat`, DEC-352) in LAB11's direction; the minimum may lie inside a cell at large n
  (accepted). No colour-scale bar: a caption line (copy). Contours are exact ellipses, drawn parametrically (96 points) from [6], [7], [9], [19], [20], at L x {1.25,
  1.5, 2, 3, 5, 9} (a module constant), L = `Sse` when > 0, else the SSE one cell step from the
  centre, min(m dc0², (Sxx + m XMean²) dc1²) (dc0 = 20/G, dc1 = 10/G), computed in `Lab14ChartModel`
  and held in [21]. Contours and the OLS ring are drawn exactly when
  [6] is finite (also covers m = 1). At Sxx = 0 the map shows the cells only (from `SseAt`), colour
  base max(Sse, 1e-12 m) when `Sse` is defined, else max([17], 1e-12 m); [6], [7], [14], [15], [21]
  NaN, [19] XMean, [20] 0. An OLS ring outside the map is drawn whole at the
  nearest edge point, clamped per axis, with the outward chevron in the empirical role.
- **Residuals**: OLS residuals of the shown points against x on the scatter's x axis, y `+-1.1
  ResidualMax` (the theory's widest noise times q, widened for the extra point's residual); a zero
  line; the extra point's residual highlighted.

### The panel and readouts

- Groups and labels as the copy's *Panel*; the extra point's sliders only when `extra` is on; Fit OLS
  under the trial sliders.
- Readouts as the copy's *Readouts* from `Lab14Snapshot` and `Lab14Theory`, PRD-03; the reverse rows
  only with `reverse`, the extra rows only with `extra` (`ExtraLeverage` null when off); the
  constant-noise note exactly when h > 0 (LAB14-5); `SlopeSignificant` adds no label.
- `NoSpread` reads one of three sentences by Q-065 *Domain* 9's precedence: `Sxx = 0`
  X (b̂₀, b̂₁, SEs, intervals, t, p, R², r, residual SE, SSE least squares, leverage, b̂₁ without the
  point on its own Sxx, reverse rows, the Fit OLS hint); `Syy = 0` Y (R², r, slope of x on y, product
  of slopes); `SlopeStandardError = 0` Residuals (t, p; intervals at zero width); the theory's R², r
  Y. "SSE, your line" is never NoSpread.

### Catalogue, menu, About and Methodology

- `LabCatalogue.Built` gains `new(Lab14.Id, Lab14.Slug, LabGroup.ProbabilityAndStatistics, 12,
  "v=1&s=3f9a01c2")` after LAB13's entry (DEC-449); menu and About's *Available now* follow.
  `LabPreview`'s `case Lab14.Id` is `Lab14Preview`, a still (compact kind 16).
- `CatalogueText.Lab14Title`, `Lab14Question`, `Lab14Prerequisites` (in `Title`, `Question`,
  `Prerequisites`) and `MethodologyText.StreamsLab14`, each with Es/Uk overrides (copy); the glossary
  gains the copy's *Glossary*; About's *Next* unchanged (DEC-239).

### Behaviour rules

1. Scatter, residuals and readouts follow the prefix; the extra point and trial line are always present.
2. A trial-line, extra-point or model drag never refills the run or moves the held axes.
3. A handle drag moves only its target; the other handle stays at its y.
4. Every drag target has its sliders; the canvas handles are not focusable (WCAG 2.5.7).
5. Fit OLS sets c0, c1 to the shown fit, clamped; the clamp note shows only after a clamped fit.
6. The trial point's map cell equals `Fit.SseAt` at its centre (relative 1e-12); `TrialSse` equals
   `Fit.Sse` after an unclamped Fit OLS (LAB14-1).
7. The OLS line without the extra point shows only with `extra` on and both fits defined (LAB14-4).
8. The constant-noise note shows exactly when h > 0 (LAB14-5).
9. The Theory block states the copy's five paragraphs (LAB14-6).

## Domain

No aggregate, persistence or migration; no engine value changes. `Lab14.WorkWarningLevel` changes only if
R1's measurement lowers it.

## Acceptance

Performance at x6 by Q-012's method (DEC-114). A new scenario kind `canvasDrag` presses at a data point
mapped through `data-plot-box` (the right handle at x = 2, y = c0 + 2 c1, moved vertically; the map
point at (c0, c1), moved in 2D) and moves N steps. `l14-drag-c1-default` (slider),
`l14-drag-handle-default`, `l14-drag-handle-max`, `l14-drag-map-default`, `l14-drag-map-max`
(`canvasDrag`, n 50 and 1 000) and `l14-drag-yo-max` (n 1 000, extra on; Q-065 R1): p95 <= 33 ms, a
miss is DEC-68/DEC-180's residual (`measure.mjs:581-583`); `l14-drag-handle-default` records
`StageDrag` calls per frame. `l14-flick-n-max` (rung 0 to 1 000 at t = n, `L14_N_LADDER`) and
`l14-seed-max`: final draw within 500 ms (ENG-61) or N\* by bisection (R1). Before merge, a phone check
(Android Chrome, iOS Safari): a touch on a handle drags, elsewhere scrolls. ui-check case
`stage-handles-not-focusable` on lab14: Tab never lands on a canvas handle.

```
Kmg.Lumini.Quant.Web.UnitTests

Lab14SessionTests
- as Lab09SessionTests, for Lab14; LAB14 only:
- ApplyStageDrag_LineLeft_KeepsRightHandleY
- ApplyStageDrag_HandleOutOfRange_ClampsInHandleSpace
- ApplyStageDrag_QuantisesToSliderStep
- ApplyStageDrag_ExtraWhenOff_ReturnsFalse
- ApplyStageDrag_FinalWithoutMove_ChangesNothing
- ApplyStageDrag_Final_EndsTheMoveAndReleasesHeldAxes
- ApplyStageDrag_DuringDrag_NeverRefillsTheRun
- FitOls_DefinedFit_SetsTrialToFitAndTrialSseEqualsSse  (LAB14-1)
- FitOls_FitOutsideRanges_ClampsAndReportsIt
- FitOls_UndefinedFit_ChangesNothing
- FitOls_UndefinedFit_HintNamesTheReason
- FitOls_DuringPlayback_UsesShownSnapshot
- FitOls_NoResult_Disabled
- ClampNote_ClearsOnAnyChangeThatMovesALine
- ClampNote_ViewSwitch_Stays
- TransitionBetween_TrialChange_MorphsBySliderNoneByDrag
- TransitionBetween_ExtraToggle_Morphs

Lab14ChartModelTests
- as Lab09ChartModelTests (layout version 16, kind 16, the table's offsets); LAB14 only:
- LineThroughHandles_IsInterceptAndSlopeOfTheTwoHandles
- Map_CellsAreSseAtCellCentres
- Map_TrialCell_EqualsSseAtCellCentre
- Map_ZeroNoise_IsFiniteEverywhere  (cells and the level base)
- Map_ZeroNoise_ContoursVisible
- Map_ZeroNoise_LevelBaseIsOneCellStepSse
- Map_ZeroNoiseCentreOnCellCentre_LevelBaseIsPositive  (b0 = b1 = 0, s = 0)
- Map_NoSpreadInX_CellsAreSseAtAndHeaderCentreAndLevelBaseAreNaN  (`Assemble`, Sxx 0, m >= 2)
- Map_NoSpreadInX_ColourBaseIsLowestCell
- Map_HeaderHoldsCentreMXMeanSxxAndLevelBase
- Map_UnderTwoPoints_IsMapNoDataWithCaption
- Map_OlsOutside_RingClampedWithChevron
- Update_MapFill_AllocatesNothing
- Residuals_AreOlsResidualsWithExtraLast
- AxesFor_ExtraOn_YHoldsTrueLineOverShownX
- AxesFor_ExtraOn_ExtraPointAlwaysInside  (inside by at least the margin)
- Axes_TrialLineOutsideRange_DoesNotWidenY
- Axes_DuringDrag_AreHeld
- Handles_OutsideYRange_ArePinnedWithChevron
- Hit_OverlappingTargets_NearestWinsTieByOrder
- Flags_WithoutExtraLine_OnlyWhenExtraOnAndBothFitsDefined  (LAB14-4)
- Flags_Heteroskedastic_ExactlyWhenHIsPositive  (LAB14-5)
- Pack_EveryProgress_HasExtraPointAndTrialLine
- Pack_PointsAndResiduals_FollowThePrefix
- Pack_DoesNotAllocateAfterFirstFrame

Lab14ControlsTests, Lab14LinkNoticesTests, Lab14ReadoutRollTests, Lab14StageFrameTests, Lab14StageSvgTests
- as LAB09's; LAB14 only:
- Controls_ExtraSliders_ShowOnlyWhenExtraIsOn
- Readouts_ReverseRows_OnlyWithReverse_ExtraRowsOnlyWithExtra
- Readouts_ConstantNoiseNote_ExactlyWhenHIsPositive  (LAB14-5)
- Readouts_SlopeProduct_ShowsRSquared  (LAB14-3; theory column the theory R²)
- Readouts_ReverseSlope_IsDxDy
- ForUndefined_EachNoSpreadCase_ReadsItsSentence
- Readouts_ZeroNoise_TAndPNameResidualsNoSpread
- StageSvg_DrawsTrialLineHandlesExtraPointAndMap

LabSessionTests
- ApplyParameters_Drag_AppliesBothAsOneContinuousChange
- ApplyParameters_OneInvalid_RefusesBoth

LabStageRegistryTests
- StageDrag_UnknownStage_ReturnsFalse
- StageDrag_StageWithDefaultMember_ReturnsFalse

LabCatalogueTests
- Built_Lab14_FollowsLab13InProbabilityAndStatistics  (DEC-449)

Localisation/QuantTextTests
- (existing) Translation_EverySubclass_OverridesEveryVirtualMember  (CatalogueText, MethodologyText)
- Lab14Text_HasNoTranslationYet_PageIsEnglishOnly  (DEC-455)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests.Lab14
- as QuantBffHostTests.Lab09; LAB14 only:
- Lab14_Page_RendersIslandPrerenderAndPaperInFrench  (lang="fr" citation, "Book:")
- Lab14_TheoryBlock_StatesLeastSquaresNormalEquationsRAndLab09Link  (LAB14-6)
- Lab14_EsAndUkUrls_FallBackToEnglishWithTag  (DEC-437)
- Catalogue_EsAndUk_ShowLab14CardTranslated  (DEC-455)
- Methodology_EveryLanguage_HasStreamsLab14
```

## Architecture docs at merge

- `quant/labs/lab14-...md`: *Page*, measurements, *Current state*; `quant/README.md`'s LAB14 row.
- `quant/lab-framework.md`: the `drag` hook, touch rule, `canvasDrag`, `data-plot-box`, a fade inside a
  morph, `StageDrag`, `ApplyParameters`, the heat ramp in `core.js`, the regression kind's table, v16.
- `quant/status.md`: LAB14 implemented, es/uk text pending; `01-Solution-Structure.md`: kind 16, drag.

## Plan

Quant.Web inside out, as Q-064; no `*.Sdk`, endpoint, migration or deployment order.

- **Start gate (main agent, before wave 1).** After Q-065 merges, rebase onto `main`; check Q-065's
  members (`Fit.SseAt` a double, `Fit.Sxx`, `ExtraLeverage` nullable, `TrialSse`, `YRange`) and that v16
  and kind 16 are free; draft the island text (tooltips, summaries, announcement, legend, accessible
  names) in the copy. *Done 2026-10-30*: rebased onto `d45abfe0` (PR 222), members present, v15 the
  highest, island text in the copy.
- **One-way doors**: layout version 16 (task 1), the public path (task 6).
- **Review round, not a task**: the perf cases, R1's outcome (times in `Lab14.cs`'s comment), the
  phone check and the ui-check run.
- **Shared files** each in one task; tasks 1 and 4 share the hit rule. **Test sizes** as Q-064's.

## Tasks

Waves: Wave 1: 1, 2, 3, 7 - Wave 2: 4, 5 - Wave 3: 6

- [x] 1. Stage module: layout v16, `KindRegression = 16`, `kinds/regression.js`, the `drag` hook and
  touch rule, the heat ramp in `core.js`, version literals to 16. Tests: `Version_IsSixteen`, the changed chart-model tests,
  the changed `QuantBffHostTests.StageModules.cs`. **One-way door: layout version.** - Depends on: none
- [x] 2. Text and plain types: `Lab14Text`, `QuantText.Lab14`, `Formulas.Lab14*`, catalogue and
  methodology text with Es/Uk, the glossary, `ChartTitleWidths`, `Lab14Controls`, `Lab14LinkNotices`,
  the computation types. Tests: every `Lab14ControlsTests`, `Lab14LinkNoticesTests` and `QuantTextTests` name.
  - Depends on: none
- [x] 3. Framework: `LabSession.ApplyParameters` and the `StageDrag` path (`LabStageBridge`,
  `LabStageRegistry`, `ILabStage` default member). Tests: every `LabSessionTests` and
  `LabStageRegistryTests` name. - Depends on: none
- [x] 4. `Lab14Axes`, `Lab14ChartModel`, `Lab14StageSvg`, `Lab14StageLegend`, then `Lab14Session`.
  Tests: every
  `Lab14ChartModelTests`, `Lab14StageSvgTests` and `Lab14SessionTests` name. - Depends on: 1, 2, 3
- [x] 5. `Lab14ReadoutRoll` (rows, reverse and extra rows, the constant-noise note, NoSpread
  sentences). Tests: every `Lab14ReadoutRollTests` name. - Depends on: 2
- [x] 6. Island, page and shell: `Lab14StageFrame`, `Lab14Lab` and its components, the Quant.Bff
  page, the catalogue, `Lab14Preview`, the Labs menu, About, Methodology. Tests: every `Lab14StageFrameTests`,
  `LabCatalogueTests` and `QuantBffHostTests.Lab14` name. **One-way door: the public path.** - Depends
  on: 3, 4, 5
- [x] 7. Tooling: `measure.mjs` `canvasDrag` and the `l14-` cases; ui-check lab14 and
  `stage-handles-not-focusable`. No unit tests. - Depends on: none

## Review

Round 1 (2026-10-30). security-reviewer: PASS, no findings.

| ID | Sev. | Place | Problem | Disposition |
|---|---|---|---|---|
| R1-1 | major | `ChartTitleWidths` | map y title "Slope c₁" 2.618em at 320-768 px, table 2.5em (F08) | fixed (r1-a) |
| R1-2 | minor | `Lab14Text` | raw "_" notation | fixed (r1-a): Unicode subscripts |
| R1-3 | minor | `Formulas.Lab14*` | se() brackets ~3x their content | fixed (r1-a): non-stretchy |
| R1-4 | minor | readouts | roll ~600 px taller than the text | decided by product-owner (DEC-512) |
| R1-5 | major | `AxesFor` | extra point on the plot corner and edges | decided by product-owner (DEC-513) |
| R1-6 | minor | Theory, note, summary | hatted Greek, "\|r\|", "\|x\|" misrender | fixed (r1-a): reworded |

Measured at x6, 3 runs: every LAB14 drag misses p95 <= 33 ms (p95 87-105 ms, p50 66-79 ms; LAB13's
`l13-drag-rho-default` 101.9 ms on the same machine): DEC-180 residuals. `l14-drag-yo-max` release
351/504/424 ms (one run over 500). n flick 293 ms, seed 460 ms at n 1 000: `Lab14.WorkWarningLevel`
stays 1 000. `StageDrag` calls per frame mean ~0.27, max 1. ui-check lab14: 79 cases, only F08 failed;
`stage-handles-not-focusable` passes. Renamed for RepoLint's four-part rule:
`TransitionBetween_TrialChangeBySlider_Morphs_ByDrag_None` and
`Readouts_ReverseRows_OnlyWithReverse_ExtraRows_OnlyWithExtra` (now as in *Acceptance*).

Round 2 (narrow, browser re-check of R1-1..R1-6 at 52cac564): ui-check lab14 79/79 pass; every fix
confirmed in light and dark at 360 and 1280; nothing new.

## Open questions

Answered 2026-10-29..30 (TL tech-lead, PO product-owner, SR spec-reviewer):

- Drag in the framework: hook, `StageDrag` path, `ApplyParameters` - TL.
- Layout v16 after LAB13's v15 - TL.
- Drag listeners lazy, non-Compact - TL (B1).
- Tweens: same P; extra fades by `e` - TL (B2).
- Heat ramp to `core.js`, `parseHex` and cache private - TL (B3).
- No colour-scale bar; a contour caption - TL, PO (B4, PO-2a).
- Map fill only on a fit change - TL (B5).
- Contours: exact parametric ellipses, outer ones visible at Sse 0 - TL (B6), PO (PO-2b).
- L at zero SSE: one cell-step SSE - TL.
- Map at Sxx = 0 - TL.
- `canvasDrag`, `data-plot-box`, p95 <= 33 ms - TL (B7); slider steps (copy *Panel*) - PO.
- Points ladder, page 3 rungs - PO.
- Drag value: start plus pointer delta; a click changes nothing - TL (R1).
- `final` ends the move; hover `grab`; `getBoundingClientRect` - TL (R2).
- `ApplyParameters` continuous iff both, hook once; `IsContinuous` overridden - TL (R3).
- Drag quantised to the slider step in handle space; Fit OLS full precision - TL (R4).
- One `StageDrag` per animation frame - TL (R5).
- Bit 0 no result; bit 8 MapNoData (m < 2) - TL (R6), SR (SR-2).
- y holds the true line over the shown x and `y_o`, never the trial line - PO (PO-1a).
- Trial line off-range: DEC-511, a DS-19 exception - PO (PO-1b).
- Off-range marks with an outward chevron - PO (PO-1c).
- NoSpread: three sentences by Q-065's precedence - PO (PO-3), SR (SR-4).
- Clamp note clears on any change that moves a line - PO (PO-4).
- Overlapping handles: nearest centre, then a fixed order - PO (PO-5), SR (SR-8).
- Fit OLS reads the shown snapshot; no hint without a result - PO (PO-6).
- Touch: default `touch-action`, `preventDefault` on a hit, no toggle - TL, PO.
- Residual squares true squares on screen - PO.
- x widens with the extra point, morphed - PO (DS-12); padding DEC-513.
- Firmin Didot 1805; Courcier 1806 not cited - PO.
- About's *Next* unchanged - PO.
- 24 px handle targets, visuals in the copy - PO (WCAG 2.5.8).
- Spanish "leverage" is "palanca" - PO.
- Eight copy fixes in the copy file - PO.
- Island text, caveats, formulas, Theory link title - PO (start gate).
- Stale facts, tests, size - SR (SR-5, SR-6, SR-10, SR-11).
