# LAB07 - Monte Carlo

What is implemented for LAB07 at `/labs/monte-carlo`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

**The LAB07 page** (spec Q-024; DEC-165..176 in
[`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
`Components/Pages/Labs/MonteCarlo.razor` has the literal route `/labs/monte-carlo` (`Lab07.Slug`, DEC-155) and
LAB05's page shape: the title, a meta description, the static h1, a `<noscript>` notice, the
island `Lab07Lab` (`@rendermode InteractiveWebAssembly`, prerendered, the raw query as `Query`)
and the Caveats; `noindex`, no cookie, no new CSP source. The island copies LAB05's Razor set
with its own `Lab07Panel`, `Lab07Stage`, `Lab07StageLegend`, `Lab07Readouts`,
`Lab07TheoryBlock` and `Lab07WhatYouSee` (DEC-111), and LAB06's stand-in rules; per lab, in
`Labs/Lab07MonteCarlo/`, are `ILab07Computation` (adding `Point(i)` and `RunningEstimate(k)`) and
`Lab07RunComputation`, `Lab07Result`, `Lab07Session` (on `LabSession`), `Lab07StageFrame` (on
`LabStageFrame`), `Lab07ChartModel`, `Lab07Raster`, `Lab07Controls`, `Lab07LinkNotices`,
`Lab07ReadoutRoll`, `Lab07StageSvg` and `Lab07Preview` - the third lab built on Q-019's
contract (DEC-113). Its text is `Text/Lab07Text` and `Formulas.Lab07Theory`.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab07Text.Paper` - Metropolis and Ulam 1949, the year 1949, the citation
`Lab07Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Three charts, one canvas

**Three charts, one canvas** (DEC-165). The stage is the **unit square**; "Convergence" and
"Spread of replicates" are two smaller charts under it, side by side (convergence left) from a
768 px viewport and stacked below, through `measureSmallPair`; all three always shown, no view
key; one legend after the charts. The square is a 1:1 plot under an always-reserved caption
row: from 768 px its side is at most `ViewBoxHeight x scale` (the height of the other kinds'
2:1 main plot at that width), left-aligned at the y gutter with the area right of it empty;
below 768 px its side is the stage width minus the small pair's shared gutter, so it is
exactly as wide as the convergence plot stacked under it (review UI-3, product-owner). The
square's caption and the spread caption **wrap** to their chart's full width - in the SVG no
`whitespace-nowrap` or absolute position, on the canvas a wrapping caption row - so nothing
scrolls sideways at 320 px (review UI-1); a 0.25rem gap plus half a tick row keeps the square's
"1" y label clear of its caption (review UI-4). Every caption row reserves one line at every
width, as Q-026's SVG does, and is 1.25 rem plus the 0.25 rem gap on the canvas, its plots
padded per SVG frame (spec Q-047, H4b, H4c, review UI-2; *The hand-off height* in
[lab-framework.md](../lab-framework.md)). The y titles' `ChartTitleWidths` entries are browser
measurements rounded up to 0.05 em (spec Q-047, V2; Q-026 had estimated them): "U₂" 1.069 em,
"Height √(1 − U₁²)" 7.493/4.204/3.089, "π̂" 0.715, "Density" 3.507.

### The square

**The square** (DEC-165). [0, 1]² with ticks at 0 and 1 only, the quarter circle dashed
theory and the area under it lightly filled. The main run's first `min(k, 20 000)` points
(`Lab07ChartModel.DotLimit`) are dots read through `ILab07Computation.Point(i)` (R6) - under
hit or miss at (U₁, U₂), inside in the positive role and outside in the negative, from Q-023's
hit flag; under mean value at (U₁, √(1 − U₁²)) on the curve in the empirical role; the y title
"U₂" or "Height √(1 − U₁²)" - and an estimator switch slides each dot vertically between the
two. Past 20 000 a **density raster**: `Lab07Raster` counts the hits and misses of points
20 000 .. k - 1 per cell of a 100 x 100 grid, drawn under the dots as one ImageData scaled onto
the square without smoothing, a cell in the positive role when its hits are at least its
misses, else the negative, at alpha 0.5 x total / the largest cell total x `RasterAlpha`; the
raster is packed under both estimators with `RasterAlpha` 1 under hit or miss and 0 under mean
value, so a switch fades it rather than changing the frame's shape. Its cache key is the seed
alone: a forward k folds only the new points, an N change keeps the grids, a backward k
restarts from the checkpoint at or below it (both grids every 10 000 points from 20 000, at
most 98, about 8 MB), a seed change restarts from empty. The caption, past the dot limit,
reads "First 20 000 of {k} points shown as dots; the rest as density." (hit or miss) or "First
20 000 of {k} points shown." (mean value); below it the row stays empty. Only the main run is
drawn; the other replicates appear only in the spread.

### The convergence chart

**The convergence chart** (DEC-166). x a log axis from 1 to max(N, 10) with decade ticks,
labelled at both ends with `count: true` (spec Q-045, L7c; *Axis ends* in
[../lab-framework.md](../lab-framework.md)); y the estimate's bound [0, 4], a decided domain
(L7a, DEC-405), its grid `Lab07ChartModel.ConvergenceYTicks` = `ChartTicks.For(0, 4, 5)` above 0
(mirrored by `MonteCarloConvergenceTicks` in `monte-carlo.js`) and its labels with both ends, 0
included; a dashed line at π labelled "π"; the trace
`RunningEstimate(k)` over 1..Prefix on LAB02's grid (at most 1 600 points), in the highlight
role, clipped at the plot's edge, none at Prefix 0; the band π ± 1.96·√(v/k) for the selected
estimator over the whole axis as a theory fill on its own 401-point log grid, so an estimator
switch visibly narrows or widens it. The band ends at 0 and 4 with its fill and no edge stroke
there: the SVG draws its polygon and edges unclamped inside the exact-plot `BandClip`, the
canvas's `paintBand` clips to the plot.

### The spread chart

**The spread chart** (DEC-166, DEC-171). The engine's 40 bins over T mapped to π̂ by `π + edge
x SpreadScale` (Q-023 R4) with heights `count / (R x 0.2 x SpreadScale)`, so they share the π̂
density scale of the curve N(π, v/k) for the selected estimator (401 points); the x axis
π ± 4·√(v_hit/k) for both estimators (`Lab07ChartModel.SpreadAxisAt(k)`), clamped to the
estimate's bound [0, 4] (L7b, DEC-405; the estimator is a view toggle), k the snapshot's
Prefix - with no snapshot the session's progress - so it tightens as k grows and is never held,
and the mean value's narrower spread shows on the same axis; the curve N(π, v/k) ends at the
bound. y from a labelled 0 to `ChartTicks.HeldMax` of max(tallest bar, the curve's peak), held in
`Lab07Tops(SpreadY)` by the StageFrame during a run and re-fitted with a morph when the content
leaves the held band; a reopen fits it afresh. Both spread axes are labelled at their ends
(L7c). The main run's π̂ as a highlight triangle under the axis (clamped with a chevron
outside it), counters "◂ {n} below" / "above {n} ▸", and the caption "{R} replicates at {k}
points each", "No points yet." at k = 0. **At R = 1** (DEC-171) no bars and no counters (flag
bit 1 HasSpread is R >= 2 and Prefix >= 1): the curve, the marker and the caption "One
replicate: the spread needs at least 2." stay, y is fitted to the curve's peak, and the legend
leaves out the bars entry.

### Fill, caps and drags

**Fill, caps and drags** (rules 1-2, 6). A point costs R items, one per replicate
(`ItemsPerUnit` = R, Q-023 R2); an estimator switch fills nothing and morphs the dots, trace,
band and bars. There is no continuous model drag, so no preview: n and reps drags, typed
sizes, playback, Step and the scrubber hold (DEC-46); n and reps grow, a seed change
cross-fades and keeps the progress. During an n drag `OnHeldDragStarting` holds the
convergence x axis's end in `Lab07Session.HeldAxes` (`Lab07Axes(ConvergenceMax)`); the
release clears it and asks for a morph when it moved. Playback 1x = 1 000 points per second.
Caps: hold 20 000 items per frame (LAB04's measured value, above the 1x floor at the default
R), refill = hold, preview 10 000 (unused, kept for the base's contract).

### The point-read budget and the catch-up

The chart model's dot cache and the raster fold
share `Lab07Session.PointReadsPerFrame` = 6 000 main-run point reads per frame, dots first.
While either is behind the shown k the model reports `IsBehind`, and `Lab07StageFrame`
overrides the base's `IsBehind` hook with it (see *Lab-generic and per-lab types*): a
catch-up with no transition to keep (a scrub, playback, or a held transition past its 1 s
cap) draws what the model has
with the "Updating…" tag until it catches up, while a seed change's cross-fade or an
estimator morph holds the last view for at most 1 s and then draws once with its transition
(review CR-1). **The warm model hand-over**: before the stage is live the island builds its
model with a reusable model and raster at the shown inputs without the budget
(`ShowSession`), and hands both to the frame (`Lab07StageFrame(session, model, raster)`), so
the frame's first build reads no point and is not behind (task 12; it brought the reopen
within its gate). The server prerender folds without the budget too, bounded because it
fills only when N x R <= the work level (rule 3), so it reads fewer than N x R points.

### The SVG stand-in's shape and size

**The SVG stand-in's shape and size** (DEC-172, DEC-173). The canvas draws up to 20 000 dots
as 3 px circles. The stand-in draws the first min(k, `SvgMaxDots` = 2 000) as zero-length
subpaths `M{x} {y}h0` with round caps and a non-scaling stroke as wide as the canvas dot, in
one `<path>` per role (`data-dots-hit` and `data-dots-miss`, one `data-dots` under mean
value), in whole thousandths of the side (`SvgDotScale` = 1000, written from a static table of
the 1 001 texts) under one `matrix` transform onto the plot square - no per-dot number
formatting; the raster as at most 625 unit `rect`s (a 25 x 25 grid summed from the 100 x 100
one) under the same kind of transform, one `<g>` per role with `crispEdges`, the opacity from a
static 101-entry table; the trace and the band at `Lab07ChartModel.SvgPointIndices(count,
SvgMaxPoints = 201)` (DEC-150's stride, always the last point); the 40 bars and the curve as
they are. Built once per model reference; the same 2 000-dot bound in the server prerender,
the card and the browser's own render (the pre-agreed 500-dot client cut was measured, gained
nothing and was not kept). Budgets, host-tested: the card's `<svg>` at most 128 KB (measured
20 727 B), the square, convergence and spread `<svg>`s at the past-dot-limit state
`n=40000&reps=1&t=40000` at most 512 KB together (about 82 KB).

**The small pair's thinning** (spec Q-056, rule 9). `ConvergenceAxes(model)` and `SpreadAxes(model)`
(public static) thin both axes at `SmallLabelChars(model)`, the shared y column both views draw below
768 px, so no kept label overlaps there; from 768 px the convergence plot, whose y labels are one
character, may hide a label up to (`SmallLabelChars` - 1) x `CharRem` early, never late.

### The panel

**The panel** (DEC-167). "Points N" on the 1-2-5 ladder 1..1 000 000 and "Replicates R" on
the 1-2-5 ladder 1..1 000 (every curated size and N\* probe a rung), with static range labels,
and "Estimator" as a two-way `LabSegmented` (Hit or miss / Mean value). n and reps carry the
**product stop** at `N x R` <= 5 000 000 (`Lab07Session.StopAt`, `Lab07Controls.ProductStop`,
landing on the largest rung at or below `EffectiveMax`, Q-023 R5), and a typed value over it
is refused with the product-limit message. Under Replicates R a hint, linked to both its
inputs through `LabSlider.DescribedBy` (review UX-2), and the work warning "N × R = <total>
points" through `LabWorkWarning`.

### The work warning and the bounded fill before live

**The work warning and the bounded fill before live** (DEC-49, DEC-54). `Lab07.WorkWarningLevel`
= N* = **100 000** points (measured, see *Current state*; the level unchanged), and the
defaults (N 20 000, R 5) and every preset and Try this sit at or below it (Q-023 R1's 100 000
row). Above it the prerender draws the square's frame and curve with no dots or raster, the
convergence axes, the π line and the band with no trace, the spread axis at the progress with
the curve and no bars or marker (the NoData flag), and the DEC-54 caption in the square;
empirical readouts "—" with the reason, theory shown.

### Readouts

**Readouts** (DEC-158, DEC-167). Points k / N; Hits "{hits} / {k} inside", under hit or miss
only (under mean value the row is absent, its space not reserved); Estimate π̂ against π; Error
|π̂ − π|; Standard error √(v/k) of the selected estimator; Spread over R replicates against
√(v/k). k and the hits come from the snapshot only (Q-023 R3). The empirical values are "—" at
k = 0 ("Needs at least 1 point."), the spread also at R = 1 ("Needs at least 2 replicates.");
theory and Points are at the snapshot's progress, the empirical values and the hits line at its
prefix. Below 768 px a strip shows Points, π̂ | π and Spread | √(v/k)
(`Lab07ReadoutRoll.PhoneStrip`).

### The card preview

**The card preview** (DEC-169). `Lab07Preview` opens the entry's `HeroQuery`
(`v=1&s=3f9a01c2&reps=1`, the default main run), runs it to the end and shows the Completed
square as the compact `Lab07StageSvg`, playing once at 4x on hover or focus; `LabPreview`
switches to it on `Lab07.Id`. Compact mode keeps every kind's card box (width x width/2) and
draws the unit square at equal scales, side h = the box height, centred horizontally, the side
bands empty - its frame, the quarter circle with its fill and the first 2 000 dots only, no
raster, labels, ticks, captions, counters, marker or legend. The card's frame is built compact
and its model reads at most 2 000 dots (review CR-2).

## Engine tests

- **LAB07 golden runs and spread** (spec Q-023). `Lab07RunTests` pins two fixtures, seed
  `3f9a01c2`, as engine v1: hit-or-miss (N 2 000, R 50) and mean value (N 100, R 3), each with
  three main-run points' uniforms, hit flag and height, the hits, `pi-hat` and the replicate mean
  and standard deviation at progress 1, 2, 31, 32, 33, 100 and N (across the first replicate
  checkpoint), and every spread count with Below and Above at N, bit for bit. The margins come
  first: no pair of any run within 1e-12 of the circle (`|u1^2 + u2^2 - 1|`, so no hit can flip)
  and no `T_r` within 1e-9 of a bin edge at any pinned progress. At pinning the nearest
  `u1^2 + u2^2` was 9.3e-6 from 1 and the nearest `T_r` 7.5e-4 from a bin edge (hit-or-miss
  fixture), 1.2e-3 and 1.2e-3 (mean-value fixture). LAB07-5 runs one pool (N 400, R 1 000,
  400 000 pairs) once in a shared `Lazy`, retargeted to the mean value with nothing drawn: the
  replicate standard deviation within four standard errors of `sqrt(v / k)` for both
  estimators, the standard error of a **sample sd** over R runs being
  `(sigma_k / 2) sqrt(g2 / (k R) + 2 / (R - 1))` with the per-point excess kurtosis `g2` from
  mpmath (-0.066968 hit-or-miss, 0.493943 mean value); the replicate mean within four standard
  errors of pi; and the pooled hit share within four binomial standard errors of pi / 4.
  Sequence, chunk, checkpoint and retarget tests use N <= 200 and R <= 20 (N 100 crosses the
  checkpoints at 32 and 64) and compare bitwise with a new run.

## Manual browser checks

- **The LAB07 page** (spec Q-024). The Monte Carlo kind's drawing (the square's dots coloured by
  hit and, past 20 000 points, the density raster under them, the estimator switch sliding the
  dots onto the curve and back with the raster fading, the trace on the log axis inside its band,
  the spread's axis tightening as k grows and its bars narrowing on the switch, R = 1 drawing no
  bars, the label backings, the wrapping captions), the small pair side by side from 768 px and
  stacked below with no sideways scroll at 320, 375, 767, 768, 1200 and 1440 px, the product stop
  on both sliders and the typed refusal, the work warning, presets, Try this, Play, Step and
  Share, both themes and reduced motion, an above-level link with t > 0 drawing no dots, trace,
  bars or marker (NoData), the SVG stand-in's dots matching the canvas dots in size and colour at
  the hand-off, the card preview centred, About's roadmap without Later, the Labs menu and the
  home, and LAB05 and LAB06 unchanged after the layout bump, run on a Release publish in
  Production in Chrome and Microsoft Edge; and determinism at the defaults (t = 20 000),
  `try-switch-estimator` switched to mean value and `n=1000000&reps=1&t=1000000` against desktop
  .NET's `Lab07Run` snapshot, with the canvas pixels (SHA-256) compared across loads and
  browsers.

## Current state

- ✅ The LAB07 page at `/labs/monte-carlo` (spec Q-024): server-rendered with its island prerendered as inline SVG - the unit square with the main run's first 20 000 points as dots coloured by hit and, past them, the 100 x 100 density raster, and under it the convergence of the estimate on a log axis inside its band and the spread of the R replicates on an axis that tightens with k, side by side from 768 px (DEC-165, DEC-166) - then live on the Canvas 2D stage through layout table version 8 and its Monte Carlo kind, on Q-019's session and stage-frame bases; the estimator switch filling nothing and sliding the dots onto the curve and back, fading the raster and narrowing the band and the spread; the convergence axis held during an n drag; the shared point-read budget with the `LabStageFrame.IsBehind` catch-up (hold then transition, 1 s cap; review CR-1) and the warm model hand-over; the product stop on n and R at N × R = 5 000 000 with the typed refusal; the fill before live bounded at `Lab07.WorkWarningLevel` = N* = 100 000 points (DEC-54), with the work warning above it (DEC-49) and the NoData state; R = 1 drawing no spread bars (DEC-171); the SVG stand-in as two dot paths in thousandths, at most 625 cell rects and a 201-point trace (DEC-172, DEC-173); LAB07 in the catalogue after LAB06 with its card preview, the Labs menu, About's *Available now* with the roadmap moved up one stage, and Methodology (DEC-169, DEC-170), the featured labs still LAB01-LAB03 and the hero LAB01. Checked by host and unit tests, by hand in Chrome 155 and Microsoft Edge 155 on a Release publish in Production with the CSP enforced - 39 steps each at 320-1440 px, no console error, violation or HTTP status >= 400, the stand-in's dots matching the canvas dots at the hand-off (Firefox not installed, not checked) - with determinism at the defaults (t = 20 000), `try-switch-estimator` switched to mean value and `n=1000000&reps=1&t=1000000`: the readouts identical across loads and both browsers and equal to desktop .NET's `Lab07Run` snapshot at the shown precision, canvas pixels (SHA-256) identical - and measured with `test/Quant/perf/measure.mjs`'s `l7-` cases (x6, 3 repeats, Release): N* = 100 000 by the `reps` flick (200 000 632.2 ms, a miss; 100 000 458.4 ms, a pass), the level unchanged; `l7-scrub-back-long` released to its final draw in 87.8-90.3 ms in one frame (the raster's checkpoint rebuild meets ENG-62's 100 ms); the reopen 1 038.8 / 849.5 ms to final draw / longest task after the warm-model hand-over (gate 1 100 / 950; 1 253.3 / 823.7 before it; the same session's `l5-reopen-default` control 942.4 / 820.0); memory (ENG-65, x1) 52.7 MB at the default and 122.4 MB on the growth path, against 256 MB; the card `<svg>` 20 727 B (budget 128 KB) and the stage at the past-dot-limit state about 82 KB (budget 512 KB); the server prerender's fold `t=100000` 6.3-6.8 ms against `t=0` 3.1-4.7 ms, reported (see the archived [spec Q-024](../../../Specs/archive/quant/Q-024-lab07-page.md), *Acceptance*, *Results*). See *The LAB07 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/monte-carlo`, `/es/labs/monte-carlo` and `/uk/labs/monte-carlo`; `Lab07TextEs`/`Lab07TextUk` translate the lab, with the shared `LabText` and `FormulaText` translations. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB07's x6 misses** (spec Q-024, *Results*; 3 repeats, Release), named, not re-gated. **The drags**: `l7-switch-estimator-default` p95 217.0 ms against 70.3 ms and `l7-drag-n-max` 130.1 ms against 82.1 ms - DEC-68's residual (DEC-180). **LAB07 above N\* (100 000)**: `l7-seed-long` (n 1 000 000, R 5) 23 808 ms to the final draw, 415 frames at 12 019 items per hold frame - DEC-53's residual above N\*, accepted by DEC-174. **The try-long-run catch-up**: a seed change at the `try-long-run` state (n 100 000, R 1) 2 268.7 ms, re-reading the main run's points for the dots and the raster at 6 000 reads per frame; R1's rung-down not applied - a named residual (DEC-175). **1x playback**: `l7-playback-1x-default` p95 48.1 ms (p50 18) against 33 ms - the shared 100 ms readout cadence re-rendering the readouts and the playback bar, a named residual (DEC-176). **Rule 2's hold residuals**: `l7-playback-16x-default` p95 80.0 ms at about 2 857 items per hold frame, .NET 29.3 %; the R = 1 hold frame p50 about 88 ms, .NET 51.2 %, bound by point reads; the `R + 2` test not decidable, so `ItemsPerUnit` stays R. **The cold first click**: `l7-seed-default` later 175.6 ms against the same session's `l5-seed-default` 66.3, reported. **`l7-scrub-back-long`** 424.6 ms from the last input, about 335 ms of it the input's own dispatch, reported. **Follow-ups** (spec Q-024, *Open questions* 20 and review UI-2): a Tier 1 spec "Math symbols in the UI font" for Greek, the subscripts and √ in the fallback face (see *Quant design tokens*, **Fonts**); `measure.mjs --samples` overflowing on long traces (Tier 0).
