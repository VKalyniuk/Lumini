# LAB14 - Linear regression and least squares

What is implemented for LAB14, at `/labs/linear-regression-and-least-squares`. Descriptive: the code
wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in
[../frontend.md](../frontend.md); the map in [../README.md](../README.md). The engine is spec Q-065
([archived](../../../Specs/archive/quant/Q-065-lab14-model.md)), the page spec Q-066
([archived](../../../Specs/archive/quant/Q-066-lab14-page.md), copy in its
[copy file](../../../Specs/archive/quant/Q-066-lab14-page.copy.md); DEC-448, DEC-449, DEC-455,
DEC-511..513 in [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)). The product
rules are doc 04's *LAB14* section.

## Page

- **The page** (spec Q-066). Quant.Bff's `Components/Pages/Labs/LinearRegressionAndLeastSquares.razor` has the literal
  route `/labs/linear-regression-and-least-squares` (`Lab14.Slug`, DEC-448) and LAB09's page shape:
  title and description from `Lab14Text`, the static h1, the no-script notice, the island, Caveats;
  noindex, the per-request nonce, no cookie, no new CSP source. The island's second root is `LabPaper`
  over `Lab14Text.Paper` (Legendre 1805, a book in French: `CitationLanguage` "fr", `IsBook`, "1805 · About the book").
  `[PageText(SiteText, CatalogueText, LabText, Lab14Text, FormulaText)]`: the page is offered in en,
  es and uk (translation by recipe; `Lab14TextEs`, `Lab14TextUk`).
- **Per lab**, in `Labs/Lab14LinearRegressionAndLeastSquares/`: `ILab14Computation` (`ILabComputation`
  plus `X`, `Y`), `Lab14RunComputation` (one `Lab14Run`, created `Unfilled` on the first `Retarget`),
  `Lab14Result`, `Lab14Session`, `Lab14StageFrame`, `Lab14Axes`, `Lab14ChartModel` (with
  `Lab14Handle`, `Lab14MapRing`), `Lab14DragTarget` (`LineLeft` 0, `LineRight` 1, `Extra` 2,
  `MapPoint` 3), `Lab14Controls`, `Lab14LinkNotices`, `Lab14ReadoutRoll`, `Lab14LegendState` and the
  components `Lab14Lab` (the `ILabStage`, with `StageDrag`), `Lab14Panel`, `Lab14Stage`,
  `Lab14StageSvg`, `Lab14StageLegend`, `Lab14Readouts`, `Lab14WhatYouSee`, `Lab14TheoryBlock` and
  `Lab14Preview` - on Q-019's contract (DEC-113), as LAB09's set, with progress. Text is
  `Text/Lab14Text` (translatable by the *Conversion rules*; `Lab14NoSpread { X, Y, Residuals }`) and
  `Formulas.Lab14*`; `QuantText.Lab14`. The three y titles (scatter, SSE map, residuals) have
  `ChartTitleWidths` entries.
- **Listed** (DEC-449): `LabCatalogue.Built` has LAB14 after LAB13 in `LabGroup.ProbabilityAndStatistics`
  (12 minutes, hero query `v=1&s=3f9a01c2`); `Featured`, the hero and About's *Next* are unchanged. Its
  card title, question and prerequisites are `CatalogueText`'s `Lab14*` members, in en, es and uk.
  `LabPreview`'s `case Lab14.Id` is `Lab14Preview`: the Completed state of the defaults, compact (the
  points, the true and the least-squares line); it plays once at 4x on hover or focus. Methodology
  carries `StreamsLab14` after `StreamsLab13`, in en, es and uk.

### The session

- **Hooks** (`Lab14Session`, as `Lab09Session`): `UnitsPerSecond` 2.5 (`PointsPerSecond`), `SizeOf` and
  `WorkTotal` n, `ItemsPerUnit` 1. `TransitionBetween`: the seed cross-fades; a model value, the extra
  point and a slider change of `c0`/`c1` morph; `n` grows; `squares` and `reverse` cross-fade; a drag
  asks for none. `IsContinuous` is overridden (the base counts Model only): b0, b1, noise, h, c0, c1,
  xo, yo are continuous, `n` held; any continuous move holds the drag-start `Lab14Axes` (`HeldAxes`),
  the release clears them and morphs a moved axis.
- **Fill** (Q-065 R2): a model, trial or extra change keeps the run's prefix, so a drag over a complete
  run fills nothing and every drag frame is final; a seed or `n` change fills. Caps 1 000, the largest
  n. Above `WorkWarningLevel` the DEC-54 model (axes and lines, no points).
- **`ApplyStageDrag(target, a, b, final)`**: `LineLeft`/`LineRight` carry the handle's new y and become
  `(c0, c1)` by `Lab14ChartModel.LineThroughHandles` (handles at x = -2 and 2), the other handle's y
  kept; `Extra` is `(xo, yo)`, `MapPoint` `(c0, c1)`. The dragged handle's y and xo, yo are quantised
  to the slider step and clamped in handle space, so the other handle never moves. A move calls
  `LabSession.ApplyParameters(..., drag: true)`; `final` applies no value - after a move it ends the
  drag, without one (a click) it changes nothing. `Extra` with the extra point off answers `false`.
- **`FitOls()`** reads the shown snapshot's fit (during playback the frame on screen) and applies the
  least-squares intercept and slope, full precision, clamped to the sliders, as one non-drag change;
  disabled with the fit's undefined reason, or without a hint when there is no result (DEC-54). The
  clamp note shows after a clamped fit until any change that moves a line (c0, c1, a Model or Size
  value, the seed, progress, a preset, Try this, Reset, Reopen, Open); `squares` and `reverse` leave
  it.

### The stage

- **Kind 16** (layout v16; its table is in the framework, *The regression kind's table*), module
  `lab-stage/kinds/regression.js`, with the `drag` hook. `Lab14ChartModel.Update` packs the points as
  drawn, (x, y), at most 1 000, into reused buffers, allocating nothing per frame once sized.
- **Scatter axes** (`AxesFor`, from the model values only, DS-19): x [-3.3, 3.3], or [-6.6, 6.6] with
  the extra point (integer ticks, ends unlabelled, DEC-194; DEC-513); y the union of
  `Lab14Theory.YRange`, the true line at both x ends and y_o, plus 5 % of its span per end rounded
  outward to the tick step (DEC-399); a collapsing range opens to +-1. The trial line never sets y
  (DEC-511): it, its error segments and squares are clipped at the plot edges with no cue, as are the
  OLS and without-extra lines; a trial handle beyond y is drawn whole on the nearest edge with LAB07's
  outward chevron (DEC-166), its hit target there. Held during any drag.
- **Scatter**: points empirical at reduced alpha, the newest highlighted; the true line dashed theory,
  OLS solid empirical, without the extra point dashed empirical (extra on and both fits defined,
  LAB14-4), reverse dotted empirical; the trial line highlight 2 px with its two handles; error
  segments and, with `squares`, true squares on screen. A point beyond the axes is counted in the
  caption row.
- **SSE map**, left of the residual plot from 768 px, stacked below: c0 [-10, 10], c1 [-5, 5], 41 x 41
  cell centres from `Lab14Fit.SseAt`, refilled only when the fit changes (prefix, model, extra, seed),
  never on c0/c1; colour `log10(1 + SSE / base)` on the heat ramp, base = max(Sse, 1e-12 m) (at Sxx = 0
  max(lowest cell, 1e-12 m)). Contours, while the OLS centre is finite: exact ellipses at L x {1.25,
  1.5, 2, 3, 5, 9}, 96 points each, L = Sse, or at Sse = 0 the SSE one cell step from the centre,
  min(m dc0^2, (Sxx + m XMean^2) dc1^2); one caption line names the levels. The OLS ring (outside the
  map: clamped per axis with the outward chevron) and the trial dot. At Sxx = 0 the cells only, with
  "No spread in x" captions; under m < 2 (MapNoData) the map and residuals are empty with "Needs at
  least 2 points.".
- **Residual plot**: the OLS residuals against x on the scatter's x axis, y +-1.1 x ResidualMax (the
  widest noise times q, widened for the extra point's residual), a zero line, the extra point's
  residual highlighted.
- **Legend** (`Lab14StageLegend`), one after all charts, grouped Scatter, SSE map, Residuals; each
  conditional entry only while drawn. **Compact** (the card): points, true and OLS lines; no drag.
- **SVG stand-in** (`Lab14StageSvg`): the points one group of circles; 256 KB at n 1 000.

### Drag targets

- The trial line's handles (x = -2, 2), the extra point (with `extra` on) and the map's trial point,
  each with a 24 px target (WCAG 2.5.8); not focusable - their sliders are the keyboard path (WCAG
  2.5.7). Hit: the nearest centre whose target holds the point, ties Extra, LineRight, LineLeft (the
  reverse of the paint order). `move` returns the value at pointerdown plus the pointer delta in data
  units (a pinned handle starts from its true y). Cursor `grab` over a handle for a hover-capable pointer, `grabbing` while dragging.

### Panel and readouts

- **Panel** (`Lab14Controls`, in definition order): b0 step 0.1 page 1; b1, s, h step 0.05 page 0.25;
  n on the ladder 3, 5, 10, 20, 30, 50, 100, 200, 500, 1 000 (page 3 rungs); c0 step 0.05 page 0.5,
  c1 0.01 page 0.1, then Fit OLS with its hint and clamp note; the extra point a checkbox, xo and yo
  step 0.1 page 1, shown only while it is on; `squares` and `reverse` checkboxes. The steps of c0, c1,
  xo and yo are also the drag's resolution.
- **Readouts** (`Lab14ReadoutRoll`): rows in the copy's order, sample and theory columns, 3
  significant digits; reverse rows only with `reverse`, extra rows only with the extra point. A row
  that never has a theory value draws no theory cell (DEC-512); a dash with a reason is only for a
  theory value undefined now. `NoSpread` reads "No spread in x.", "No spread in y." or "The residuals
  have no spread." by Q-065's precedence. The constant-noise note exactly when h > 0 (LAB14-5).
  `PhoneStrip`: points, the slope estimate against b1, your SSE.

## Performance

Measured at x6 by Q-012's method (Release publish, Production, Chrome, median of 3; spec Q-066,
*Review*). The level is **`WorkWarningLevel` 1 000**, the largest n (N\* = 1 000):

- **Level cases** (ENG-61, final draw <= 500 ms): `l14-flick-n-max` 293 ms, `l14-seed-max` 461 ms -
  both pass, so the level stays.
- **Drags** (p95, gate 33 ms): `l14-drag-c1-default` 93 ms, `l14-drag-handle-default` 91 ms,
  `l14-drag-handle-max` 105 ms, `l14-drag-map-default` 87 ms, `l14-drag-map-max` 99 ms,
  `l14-drag-yo-max` 95 ms (its last input to final draw 424 ms, one run 504 ms); LAB13's
  `l13-drag-rho-default` measured 102 ms in the same session. `StageDrag` calls per frame: mean 0.27,
  max 1.
- **Residuals** (accepted for 1.0 under DEC-180): every drag over 33 ms (DEC-68's kind).

## Engine

### Files and types

- **Folder.** `Labs/Lab14LinearRegressionAndLeastSquares/`, namespace `.Labs`, one file per type:
  `Lab14` (ids, each its URL key, `Slug`, `XStreamName` "x", `NoiseStreamName` "eps", `ProgressUnit`
  "point", `WorkWarningLevel` 1 000, `SignificanceLevel` 0.05, `ConfidenceLevel` 0.95,
  `DesignHalfWidth` 3, choice indexes `Off`/`On`, `Definition`, presets, Try this), `Lab14Parameters`,
  `Lab14Theory`, `Lab14Run`, `Lab14Fit`, `Lab14Snapshot` and the internal `Lab14Sums`. No root type
  changed and nothing is shared with LAB09 or LAB13: LAB09's OLS lives in `Lab09Run` over CAPM sums.
- **Carried values.** `Lab14Parameters.From` follows `Lab13Parameters`: every value is carried; `xo`
  and `yo` with the extra point off are not range-checked but finite, and the engine reads them only
  when `HasExtra`.
- **Accessors.** `DesignUniform`, `Shock`, `X`, `Y` are O(1), allocate nothing and follow `Lab09Run`'s
  argument rules. `Y` is the model transform of the stored draws.
- **Seam.** The internal static `Lab14Run.Assemble(progress, parameters, in Lab14Sums)` is the one
  readout computation `Snapshot` and `Provisional` call, and the tests' way to reach `Sxx = 0`.

### Computation

- **Draws.** Two streams, one generator each: point `i` takes the `(i + 1)`th `NextUniform()` of
  `("lab14", "x")`, `U_i`, and the `(i + 1)`th `NextNormal()` of `("lab14", "eps")`, `eps_i`. No
  parameter enters the draws; the extra point draws nothing. A point is 1 item.
- **Transform.** `x_i = -3 + 6 U_i`, `a_i = |x_i| eps_i`, `y_i = b0 + b1 x_i + s (eps_i + h a_i)`; no
  value is clipped.
- **Aggregates.** A trivariate Welford fold over `(x, eps, a)` in point order stores, per prefix, the
  three means and the six co-moments (`Lab14Sums`, 9 doubles, shaped as `Lab09Sums`). Storage is two
  draw buffers and nine aggregate arrays grown to the largest `n` used, at most 88 KB.
- **Closed transforms.** The drawn prefix's `XMean`, `YMean`, `Sxy`, `Sse` and `Syy` are closed forms
  of the stored sums and the model values (`Sse = s^2 (Snn - Snx^2 / Sxx)`, floored at 0), so a model
  or view change computes nothing and a prefix read is O(1).
- **The extra point** (`extra`, `xo`, `yo`, Model class) is never in the run: a snapshot merges it into
  the prefix's centred sums by Chan's update, with `Sse` grown by the deleted-residual identity
  `e^2 / (1 + 1/k + dx^2 / Sxx)` when the prefix fit is defined. It is shown and fitted from progress 0
  (`Count = k + 1`); `FitWithoutExtra` is the unmerged prefix fit, null when the point is off, as is
  `ExtraLeverage` (`1/m + (x_o - XMean')^2 / Sxx'`).
- **Fit readouts** (`Lab14Fit`): slope, intercept, their standard errors and 95 % t-intervals
  (`StudentT.InverseCdf` at `m - 2`), the slope's t and two-sided p (from the small side),
  `SlopeSignificant` at 5 %, residual SE, `Sse`, `RSquared`, `Correlation`, `ReverseSlope` (x on y) and
  `SlopeProduct`. `Correlation` is clamped to [-1, 1] and `SlopeProduct` to [0, 1], as `Lab13Run`'s r.
  `Sxx` is public, for the page's exact SSE contours.
- **Trial SSE.** `SseAt(c0, c1)` is a non-allocating `double`, `Sse + (c1 - Slope)^2 Sxx + m (YMean -
  c0 - c1 XMean)^2`, or `Syy + m (...)^2` with no spread in x; it throws at `Count = 0` and for a
  non-finite argument. `Snapshot.TrialSse` is `SseAt(c0, c1)`, `NeedsAtLeastObservations(1)` at
  `m = 0`.
- **Undefined**, tested on computed values, in doc 04's order: `m = 0` the means; `m < 2` every other
  fit value; `m <= 2` the standard errors, intervals, t and p (`NeedsAtLeastObservations(3)`);
  `Sxx = 0`, `Syy = 0` and a zero slope SE give `NoSpread`. The theory's `RSquared` and `Correlation`
  are `NoSpread` when the computed `3 b1^2 + NoiseVariance` is 0.
- **Theory** (`Lab14Theory`): `NoiseVariance = s^2 (1 + 3h + 3h^2)`, `RSquared = 3 b1^2 / (3 b1^2 +
  NoiseVariance)`, `Correlation` with the slope's sign, `LineAt`, and `YRange` from the model values
  only (the line over the design widened by the widest noise's 0.999 normal quantile).
- **Updates.** Through `Retarget`, as `Lab09Run`: model or view - nothing; seed - both generators
  reseeded and the points dropped; `n` grown or shrunk keeps them. After any sequence the run equals a
  new run.

### Link, presets and Try this

Keys in order `b0`, `b1`, `noise`, `h`, `n`, `c0`, `c1`, `extra`, `xo`, `yo` (`xo`, `yo` only when
`extra` is on), `squares`, `reverse`; ranges and defaults are doc 04's. The noise key is `noise`, never
`s` (the seed key). Presets `clean`, `noisy`, `fan`, `flat` set `b1`, `noise` and `h`; Try this, in
order, `try-fit`, `try-leverage`, `try-no-leverage`, `try-fan`, `try-few`, `try-two-lines`,
`try-no-slope`, each its values on the defaults with the seed kept and progress at the end.

## Engine tests

- **Tolerances.** Doubles at relative 1e-12 or absolute 1e-12 near zero; LAB14-1 (`SseAt` at the fit
  equals `Sse`, and no trial is below it) at absolute `1e-12 max(Syy, 1)`; `SlopeSignificant` only away
  from the 5 % edge.
- **Golden runs** (engine v1, seed `3f9a01c2`): `DesignUniform`, `Shock`, `X`, `Y` at points 0, 1,
  n/2, n - 1 and every snapshot value at progress 0, 1, 2, 3, n/2, n, at the defaults (n 50; at n 50
  intercept 0.966020920421813, slope 0.842449680121987, R^2 0.7858108018518781) and at `try-leverage`'s
  values (slope with the extra point 0.3115330581208798, leverage 0.2135641252587146). A change to any
  of them is an engine version bump (ENG-44).
- **Regression statistics.** Fit, standard errors, intervals, t and p, R^2, the reverse slope and
  `SseAt` against a direct two-pass OLS in the test over `X`/`Y` (plus the extra point, at k 0, 1, 2,
  3, n); `SlopeProduct = Correlation^2` (LAB14-3); the leverage formula (LAB14-4); zero, tiny and
  subnormal slope and noise finite or undefined; `SseAt` and the accessors allocate nothing.
- **Coverage tests** (ENG 3.8). At the defaults, seeds 0..399: mean intercept and slope within 4 SE of
  the truth, the mean reported slope SE within 15 % of the slope's spread; seeds 0..1 999: each 95 %
  interval covers its true value in 95 % +- 3 % of seeds (LAB14-2). At `try-fan`'s values (h 2, n 50),
  seeds 0..1 999: the classical slope interval covers in under 92 % of seeds - the sandwich variance
  gives about 88 %, about 5 SE away; the derivation is in the test's comment. These two 2 000-seed
  tests are the only ones over a second.

## Manual browser checks

- **Tests** (spec Q-066, *Acceptance*). Unit tests: `Lab14SessionTests` (hooks, held axes, the stage
  drag, Fit OLS, the clamp note, transitions), `Lab14ChartModelTests` (kind 16's packing and flags,
  axes and padding, handles and the hit order, the map and its level base, Sxx = 0, MapNoData,
  residuals, buffer reuse), `Lab14StageFrameTests`, `Lab14StageSvgTests`, `Lab14ControlsTests`,
  `Lab14ReadoutRollTests`, `Lab14LinkNoticesTests`, `LabSessionTests` (`ApplyParameters`),
  `LabStageRegistryTests` (`StageDrag`), `StageLayoutTests` (version 16), `ChartTitleWidthsTests`,
  `QuantTextTests`, `LabCatalogueTests`. Host tests: `QuantBffHostTests.Lab14` (the page, paper in
  French, formulas, the prerendered scatter, map and residuals, the 256 KB SVG gate at n 1 000, no work
  warning at the defaults, the es/uk fallback, the card and Methodology in every language),
  `.HomeLabs`, `.StageModules` (`kinds/regression.js`), `.Shell` and `.MethodologyAbout`.
- **Browser** (spec Q-066, *Review*, Chrome, enforced CSP): ui-check `lab14` 79 of 79 at the review's
  second round, `stage-handles-not-focusable` included; the round-1 fixes (title widths, subscripts,
  formula brackets, theory cells, padded axes, reworded prose) seen in light and dark at 360 and
  1280 px. Not run: the phone touch check on Android Chrome and iOS Safari (a touch on a handle
  drags, elsewhere the page scrolls).

## Current state

- ✅ The LAB14 page at `/labs/linear-regression-and-least-squares` (spec Q-066): server-rendered with its
  island prerendered as inline SVG, then live on the Canvas 2D stage through layout v16's regression
  kind - the scatter with the trial line and its handles, the extra point, squares and the reverse
  line, the SSE map with its contours, the residual plot, the panel with Fit OLS, the readouts,
  playback, Try this, presets, Share and Copy; listed in the catalogue, the Labs menu and About, with
  its card preview; Methodology (`StreamsLab14`). Checked by host and unit tests and the review rounds.
- ✅ The LAB14 engine (spec Q-065): engine v1's LAB14 values and the LAB14 link keys are fixed.
- ✅ The level `WorkWarningLevel` 1 000, measured (*Performance*).
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/linear-regression-and-least-squares`,
  `/es/labs/linear-regression-and-least-squares` and `/uk/labs/linear-regression-and-least-squares`;
  `Lab14TextEs`/`Lab14TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations; the
  card (`CatalogueText`) and Methodology are in en, es and uk too. See
  [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Residuals at x6 (DEC-180): every drag over DEC-68's 33 ms - see *Performance*.
