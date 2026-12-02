# LAB13 - Joint distributions, covariance and correlation

What is implemented for LAB13, at `/labs/joint-distributions-covariance-and-correlation`. Descriptive:
the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and
hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md). The engine is spec
Q-063 ([archived](../../../Specs/archive/quant/Q-063-lab13-model.md)), the page spec Q-064
([archived](../../../Specs/archive/quant/Q-064-lab13-page.md), copy in its
[copy file](../../../Specs/archive/quant/Q-064-lab13-page.copy.md); DEC-448, DEC-449, DEC-455 in
[`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)). The product rules are doc 04's
*LAB13* section.

## Page

- **The page** (spec Q-064). Quant.Bff's `Components/Pages/Labs/JointDistributionsCovarianceAndCorrelation.razor` has
  the literal route `/labs/joint-distributions-covariance-and-correlation` (`Lab13.Slug`, DEC-448) and
  LAB09's page shape: title and description from `Lab13Text`, the static h1, the no-script notice, the
  island, Caveats; noindex, the per-request nonce, no cookie, no new CSP source. The island's second
  root is `LabPaper` over `Lab13Text.Paper` (Galton 1888, the citation `Lab13Text.PaperCitation`, no
  language note). `[PageText(SiteText, CatalogueText, LabText, Lab13Text, FormulaText)]`: the page is
  offered in en, es and uk (translation by recipe; `Lab13TextEs`, `Lab13TextUk`).
- **Per lab**, in `Labs/Lab13JointDistributions/`: `ILab13Computation` (`ILabComputation` plus `X`,
  `Y`, `IndependentX`, `IndependentY`, `InSlice`), `Lab13RunComputation` (one `Lab13Run`, created
  `Unfilled` on the first `Retarget`), `Lab13Result`, `Lab13Session`, `Lab13StageFrame`, `Lab13Axes`,
  `Lab13ChartModel`, `Lab13Controls`, `Lab13LinkNotices`, `Lab13ReadoutRoll` and the components
  `Lab13Lab` (the `ILabStage`), `Lab13Panel`, `Lab13Stage`, `Lab13StageSvg`, `Lab13StageLegend`,
  `Lab13Readouts`, `Lab13WhatYouSee`, `Lab13TheoryBlock` and `Lab13Preview` - on Q-019's contract
  (DEC-113), as LAB09's set, with progress (playback, Step, the scrubber). Text is `Text/Lab13Text`
  (translatable by the *Conversion rules*) and `Formulas.Lab13*`; `QuantText.Lab13`. Both y titles
  (`ScatterAxisY` "Y", `SliceAxisY` "Density") have `ChartTitleWidths` entries.
- **The independent view** is `Lab13Parameters.IndependentView` (normal family and `z` on), never `z`
  alone: the points show (σₓZ₁, σᵧZ₂), the ellipses the unrotated `L` (σₓ, 0, σᵧ), the slice and
  marginals follow the shown pair, and the caption row adds "Showing the independent pair (Z₁, Z₂)".
  Covariance, r and both matrices always read the correlated sample.
- **Listed** (DEC-449): `LabCatalogue.Built` has LAB13 after LAB05 in `LabGroup.ProbabilityAndStatistics`
  (10 minutes, hero query `v=1&s=3f9a01c2`), so the catalogue, the Labs menu and About's *Available now*
  list it; `Featured`, the hero and About's *Next* are unchanged. Its card title, question and
  prerequisites are `CatalogueText`'s `Lab13*` members, in en, es and uk. `LabPreview`'s
  `case Lab13.Id` is `Lab13Preview`: the Completed state of the defaults, compact - the scatter, both
  marginal strips and the ellipses; it plays once at 4x on hover or focus. Methodology carries
  `StreamsLab13` (between LAB05's and LAB06's streams) and `JointFamilies` (after `Families`), in en,
  es and uk (DEC-34).

### The session

- **Hooks** (`Lab13Session`, as `Lab09Session`): `UnitsPerSecond` 25 (`PointsPerSecond`), `SizeOf` and
  `WorkTotal` n, `ItemsPerUnit` 1. `TransitionBetween`: the seed cross-fades; `family`, `rho`, `sx`, `sy`
  morph the same points; the independent view morphs (same P); `n` grows; `x0` and `ellipse` redraw
  with no tween of the points; a drag asks for none. `rho`, `sx`, `sy` and `x0` are continuous, `n` held.
- **Fill** (rule 1): a seed or `n` change fills; a model or view change over a complete run fills
  nothing, so every drag frame is final. Caps `PreviewItemsPerFrame` = `HoldItemsPerFrame` =
  `RefillItemsPerFrame` = 5 000, the largest n. Before live the run fills completely only when
  `n <= WorkWarningLevel` (DEC-54); above it the axes and ellipses, no points. `Open` and `FromLink`
  take the level (default `Lab13.WorkWarningLevel`), kept on reopen.
- **Held axes**: `Lab13Axes(XMin, XMax, YMin, YMax)` = `± Lab13.AxisRange σ` from the parameters only,
  never from progress (DS-19). A model drag holds the drag-start axes (`HeldAxes`, DEC-218); an `x0` or
  `n` drag holds none; the release clears them and morphs a moved axis. `Lab13StageFrame` builds with
  `HeldAxes ?? AxesFor(parameters)`.
- **Disabled controls** (rule 5, LAB13-4): `IsDisabled(id)` is exactly "does not apply"
  (`LabDefinition.Applies`): `rho` for the parabola, `z` and `ellipse` outside the normal family;
  `DisabledNote(id)` is `CorrelationParabolaNote` or `NormalFamilyOnlyNote`. A disabled control keeps
  its value for when it applies again and is not written to the link.

### The stage

- **Kind 15** (layout v15; its table is in the framework, *The joint kind's table*), module
  `lab-stage/kinds/joint.js`, no `pointer` hook. `Lab13ChartModel.Update(snapshot, parameters,
  computation, axes, compact)` packs the shown pair transformed (as the CAPM kind), at most 5 000
  points, into reused buffers, allocating nothing per frame once sized.
- **Joint chart**: x "X", y "Y" over the held axes; the marginal strips inside the frame (top for X,
  right for Y, 15 % of each side), `empirical` bars, no theory curve. Points 3px `empirical` at reduced
  alpha; in-slice points `highlight` with a 1px surface-colour ring; the slice band a `highlight` fill
  at low alpha behind the points. A point beyond the axes is not drawn, never clamped, and is counted
  in the always-reserved caption row; captions join with " · ". The 1σ and 2σ ellipses (normal family,
  `ellipse` on) dashed `theory`, `L·(k cos t, k sin t)`, so they morph with the points.
- **Slice chart**, under the scatter at full width and small-plot height: the heading "Y for X near
  {xc}" (xc = x₀σₓ, plain prose, 3 significant digits), then an always-reserved caption row holding the
  no-theory note or the empty-slice message (review V1); `SliceHistogram` as `highlight` bars in
  density over `±AxisRange σᵧ`, drawn on the held `YMin`/`YMax`; the normal family's theory density at
  the band centre a `theory` curve (41 points).
- **Legend** (`Lab13StageLegend`), one after both charts, grouped "Scatter" and "Slice"; the
  ellipses' entry only while they are drawn, the theory density's only with slice theory (review V4).
- **Compact** (the card) draws the scatter, both strips and the ellipses at the default state; no band,
  no slice.
- **SVG stand-in** (`Lab13StageSvg`): the circles in two `<g>` (out of and in the slice) carrying class
  and opacity, each `<circle>` only cx, cy, r in whole viewBox units; bars and ellipse paths with two
  decimals; 256 KB at `n=5000&t=5000`, 128 KB for the card. Its y gutter and ticks equal the canvas's
  (review V2, V9).

### Panel and readouts

- **Panel** (`Lab13Controls`, in definition order): Family a select; ρ -0.99..0.99 step 0.01 page 0.1;
  σₓ, σᵧ 0.5..2 step 0.01 page 0.25; n a ladder 2, 5, 10, 20, 50, 100, 200, 500, 1 000, 2 000, 5 000
  (page 3 rungs); x₀ -2.5..2.5 step 0.05 page 0.5; the independent pair and the ellipses as
  checkboxes, disabled and off outside the normal family with their note. Static range labels;
  `LabWorkWarning` under n.
- **Readouts** (`Lab13ReadoutRoll`, rule 4): rows in the copy's order, sample and theory columns, 3
  significant digits, DEC-45's provisional mark, the '—' rule with the copy's reason ("Needs at least
  2 points.", the slice's two reasons, "The sample covariance is singular."), the readout cadence. Σ
  and L as 2 x 2 grids (L's upper-right a literal 0), stacked below 768 px, each entry with a screen
  reader name; the slice rows follow the shown pair, their theory from `Lab13Theory`'s nullable values
  (a non-normal family shows '—' with the note). `PhoneStrip`: n, r and the slice count.

## Performance

Measured at x6 by Q-012's method (Release publish, Production, Chrome, median of 3, same-session idle
rAF 32.6 ms; spec Q-064, *Review*). The level is **`WorkWarningLevel` 5 000**, the largest n, so the
work warning is unreachable (N\* = 5 000):

- **Level cases** (ENG-61, final draw <= 500 ms): `l13-flick-n-max` 339 ms, `l13-seed-max` 485 ms -
  both pass, so the level stays.
- **Drags** (p95, gate 33 ms): `l13-drag-rho-default` 103 ms, `l13-drag-sx-default` 91 ms;
  `l13-drag-rho-max` 123 ms (1.2x the default, so no profile and no lower point cap).
- **Other cases**: `l13-step-max` 105 ms against ENG-62's 100 ms; `l13-playback-64x-default` p95
  104 ms (p50 2.4 ms); `l13-toggle-z-max` final draw 490 ms; `l13-memory-max` 63 MB.
- **Residuals** (accepted for 1.0 under DEC-180): the two default drags over 33 ms (DEC-68's kind) and
  `l13-step-max` over 100 ms.
- **Bins** (Q-063 R5): 36 marginal and 24 slice bins read well at n 500 and 5 000, ρ 0.6 and 0.99;
  unchanged.

## Engine

### Files and types

- **Folder.** `Labs/Lab13JointDistributions/`, namespace `.Labs`, one file per type: `Lab13` (ids,
  `Slug`, `PointStreamName` "point", `ProgressUnit` "point", `WorkWarningLevel` 5 000, the family
  constants `StudentDegrees` 3, `MixtureWeight` 0.05, `ParabolaNoise` 0.5, `SliceHalfWidth` 0.25,
  `AxisRange` 4.5, `MarginalBinCount` 36, `SliceBinCount` 24, `SingularThreshold` 1e-12, choice indexes,
  `Definition`, presets, Try this), `Lab13Family`, `Lab13Parameters`, `Lab13Theory`, `Lab13Run`,
  `Lab13Snapshot`. Shared at the LabEngine root: `UndefinedReason.SingularCovariance`. Nothing is
  shared with LAB09; a second user of the families or the sample matrix (LAB14) moves them to the root.
- **Carried values.** `Lab13Parameters.From` follows `Lab02Parameters`: every value is carried, a
  non-applying one unchecked but representable (DEC-29). `IndependentView` is `ShowsIndependent` in the
  normal family only, and every use of the independent pair goes through it.
- **Accessors.** `X`, `Y`, `IndependentX`, `IndependentY`, `InSlice` are O(1), allocate nothing, throw
  `ArgumentOutOfRangeException` outside `0..n-1` and `InvalidOperationException` at or above `Ready`.

### Computation

- **Draws.** Point `i` is item `i` of `("lab13", "point")` with its own generator, drawing `Z1`, `Z2`,
  `G1`, `G2`, `G3` (normal) then `M` (uniform), six per point whatever the family. The run stores `Z1`,
  `Z2`, `W = G1^2 + G2^2 + G3^2` and `M` (buffers grown in `Fill`, at most 160 KB); nothing a parameter
  touches is stored, so a model or view change computes no item.
- **Families** (standardised `(U, V)`, mean 0, variance 1, correlation rho): normal `(Z1, rho Z1 +
  sqrt(1 - rho^2) Z2)`; Student t the normal pair times `sqrt(1 / W)` (`W > 0` always); mixture with a
  unit-spread cluster - `(Z1, Z2)` shifted by `(d, sign(rho) d)` with probability 0.05, `d^2 = |rho| /
  (B (1 - |rho|))`, `B = p (1 - p)`, then recentred and divided by `sqrt(1 + B d^2)`, so rho 0 is the
  normal family; parabola `(Z1, (Z1^2 - 1 + 0.5 Z2) / sqrt(2.25))`, correlation 0. `X = sigma_x U`,
  `Y = sigma_y V`.
- **Snapshot.** One O(k) fold per snapshot (as `Lab07Run`) of Welford sums in `(U, V)`, the slice and
  the histograms. Moments use divisor `k - 1` in standardised units, then scale, so r is bit-identical
  under a change of sigma; r is clamped to [-1, 1]. Sample L is undefined with `SingularCovariance` when
  `det <= 1e-12 S11 S22` (every k = 2, and zero spread). Reasons in order: `NeedsAtLeastObservations(2)`;
  r `NoSpread`; L `SingularCovariance`; slice mean needs 1 point, its SD 2.
- **Slice and histograms.** The shown pair is `(Z1, Z2)` in the independent view, else `(U, V)`; a
  point is in the slice when `|S - x0| <= 0.25`. `MarginalX`/`MarginalY` are 36 bins over `+-4.5 sigma`
  of the shown x and y, `SliceHistogram` 24 bins over `+-4.5 sigma_y`; `Below`/`Above` count the rest.
  The slice theory (normal family only, `HasSliceTheory`) is read at the band centre: mean
  `rho sigma_y x0`, SD `sigma_y sqrt(1 - rho^2)` (independent view 0 and `sigma_y`); otherwise null.
- **Updates.** A model or view change computes nothing; a seed change drops the points; `n` grown or
  shrunk keeps them, `Ready = min(valid, n)`. After any sequence the run equals a new run.

### Link, presets and Try this

Keys in order `family`, `rho` (not for the parabola), `sx`, `sy`, `n`, `x0`, `z` and `ellipse` (normal
family only); ranges and defaults are doc 04's. Presets `independent`, `strong-positive`, `negative`,
`heavy-tails` set family and rho; Try this, in order, `try-scale`, `try-same-r`,
`try-zero-not-independent`, `try-small-sample`, `try-condition`, `try-cholesky`, `try-near-singular`,
each its values on the defaults with the seed kept and progress at the end.

## Engine tests

- **Tolerances.** Doubles at 1e-12; LAB13-3 entrywise `|(L L^T - Sigma)_ij| <= 1e-12 sqrt(Sigma_ii
  Sigma_jj)` for theory (four rho and the parabola) and sample.
- **Goldens** (engine v1, seed `3f9a01c2`): `X`, `Y` at points 0..4 and every snapshot value at k 2, 20
  and 500, for the defaults and each family (at the defaults, k 500: r 0.5621096569338184, slice count
  51). A change to any of them is an engine version bump (ENG-44).
- **Statistical tests** (ENG 3.8). Seeds 0..199 per family at the defaults, pooled: mean r within 4 SE
  of theory; normal, mixture and parabola variances and covariance likewise; the t's moments are exempt
  (infinite fourth moment). The slice mean and variance are tested against the exact truncated-normal
  band moments, not the displayed band-centre theory. The mixture's r has a measured finite-n bias of
  about 1.3 SE at n 500 (spec Q-063, *Acceptance*). `NoSpread` and extreme variates are reached through
  the internal seam `Lab13Run.FromVariates`.

## Manual browser checks

- **Tests** (spec Q-064, *Acceptance*). Unit tests: `Lab13SessionTests` (hooks, the level, held axes,
  caps, transitions, disabled controls, playback, presets and Try this), `Lab13StageFrameTests`,
  `Lab13ChartModelTests` (kind 15's packing and flags, the shown pair, in-slice flags, points outside,
  band, ellipses, marginals under a σ drag, slice theory and empty slice, compact mode, buffer reuse),
  `Lab13StageSvgTests` (whole-unit circles in two groups, two-decimal paths), `Lab13ControlsTests`,
  `Lab13ReadoutRollTests`, `Lab13LinkNoticesTests`, `Lab13TextTests`, `StageLayoutTests` (kind 15,
  version 15), `ChartTitleWidthsTests`, `MethodologyTextTests`, `QuantTextTests`, `LabCatalogueTests`;
  the engine's `LabDefinitionTests.Lab13_WorkWarningLevel_IsFiveThousand`. Host tests:
  `QuantBffHostTests.Lab13` (the page, paper, formulas, prerendered scatter, marginals, ellipses and
  slice, the parabola's disabled ρ, the Student t slice note, the 256 KB SVG gate at n 5 000, no work
  warning at the defaults, the es redirect), `.HomeLabs` (listed after LAB05, the 128 KB card gate, the
  card in es and uk), `.StageModules` (`kinds/joint.js`), `.Shell` and `.MethodologyAbout`.
- **Browser** (spec Q-064, *Review*, run by the main agent, Chrome, enforced CSP): no console error;
  the four families, band, slice, slice note, the `z` morph, disabled controls with their notes, both
  themes and the card in en, es and uk; ui-check `lab13` 74 of 77, the 3 left a tool limit (the dot grid
  is wrapped to avoid the strips; the geometry checked by eye). SVG and canvas match: one shared y
  gutter, the same ticks at 8 widths, the slice heading in plain prose. Determinism (rule 8): at the
  defaults (t 500) the browser readouts equal .NET's to the digits shown (r 0.562, covariance 0.561,
  slice 51, L 0.990 / 0.567 / 0.834).
- **Observations**, not defects: on a phone the scatter is about 100 px tall (2:1 with the strips); the
  card's right strip sits apart from the scatter; the readout summary prose writes "near 1.00".

## Current state

- ✅ The LAB13 page at `/labs/joint-distributions-covariance-and-correlation` (spec Q-064):
  server-rendered with its island prerendered as inline SVG, then live on the Canvas 2D stage through
  layout v15's joint kind - the scatter with its marginal strips, the slice band, the ellipses, the
  slice histogram with its theory or note, the panel with its disabled controls, the readouts with the
  two matrices, playback, Try this, presets, Share and Copy; listed in the catalogue, the Labs menu and
  About, with its card preview; Methodology (`StreamsLab13`, `JointFamilies`). Checked by host and
  unit tests and the spec's review round.
- ✅ The LAB13 engine (spec Q-063): engine v1's LAB13 values and the LAB13 link keys are fixed.
- ✅ The level `WorkWarningLevel` 5 000, measured (*Performance*).
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/joint-distributions-covariance-and-correlation`,
  `/es/labs/joint-distributions-covariance-and-correlation` and
  `/uk/labs/joint-distributions-covariance-and-correlation`; `Lab13TextEs`/`Lab13TextUk` translate the
  lab, with `LabText`'s and `FormulaText`'s translations; the card (`CatalogueText`) and Methodology
  are in en, es and uk too. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Residuals at x6 (DEC-180): the ρ and σₓ drags over DEC-68's 33 ms and `l13-step-max` over
  ENG-62's 100 ms - see *Performance*.
