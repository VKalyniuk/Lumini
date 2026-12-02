# LAB03 - Central limit theorem

What is implemented for LAB03 at `/labs/central-limit-theorem`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

**The LAB03 page** (spec Q-014; DEC-70..73 in
[`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
`Components/Pages/Labs/CentralLimitTheorem.razor` has the literal route `/labs/central-limit-theorem`
(`Lab03.Slug`) and LAB02's page shape: the title "Central limit theorem - Quant", a meta
description, the static h1, a `<noscript>` notice, the island `Lab03Lab` (`@rendermode
InteractiveWebAssembly`, prerendered, the raw query as `Query`) and the Caveats, on the same
named-area grid; `noindex`, no cookie, no new CSP source. The island follows LAB02's lifecycle
and composes the lab-generic leaves with its own `Lab03Panel`, `Lab03Stage`,
`Lab03StageLegend`, `Lab03Readouts`, `Lab03TheoryBlock` (not `Lab03Theory`, which would hide
the engine record) and `Lab03WhatYouSee`; per lab, in `Labs/Lab03CentralLimitTheorem/`, are `Lab03Session` with
`ILab03Computation` and `Lab03RunComputation`, `Lab03StageFrame`, `Lab03ChartModel`,
`Lab03Controls`, `Lab03LinkNotices`, `Lab03ReadoutRoll`, `Lab03StageSvg` and `Lab03Preview`,
each a copy of its LAB02 counterpart's structure (since spec Q-019 the session and stage frame
derive from `LabSession` and `LabStageFrame`, see *Lab-generic and per-lab types*). Its text is
`Text/Lab03Text` and
`Formulas.Lab03Theory`.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab03Text.Paper` - de Moivre 1733, in Latin, the year 1733, the citation
`Lab03Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Two charts, always both

**Two charts, always both** (DEC-70, DEC-72). The stage is the histogram of the replicates'
standardised means Z = √n·(x̄ − μ)/σ - filled density bars, height `count / (total *
width)` - with the dashed normal curve φ(z) at 401 points; the *Source* chart is a smaller
chart under it (its own `0 0 800 200` viewBox, axes and titles), theory only: a continuous
source as its dashed pdf over its `BinRange`, a discrete one as LAB01's outlined pmf markers
over its `DisplayRange`, never filled bars, with μ marked by a solid 1px theory line; its plot
is at least 3rem tall (`Lab03ChartModel.SourceMinPlotRem`, in the SVG and the canvas alike,
so "Probability" fits its y title's span at phone widths; spec Q-025, see *Chart y titles*).
There is no view choice and no view key. **Show** (`show`, the `LabSegmented` "Histogram shows" with
"Z" / "Raw means") is a View change: no fill; the bins are mapped by `Lab03Bins.ToRawMean`
with the density scaled by √n/σ, so each bar keeps its area, and the overlay becomes
N(μ, σ²/n); it morphs.

### Axes

**Axes** (DEC-70, DEC-73). The x range comes from the parameters only, never from data or
progress: for a continuous source exactly [-4, 4] (40 bins of 0.2); for a discrete one the
engine's **lattice-aligned bins** (Q-013), with the axis [-4, 4] **widened** to their outer
edges, never narrower, so a bar is never cut; under raw means the same axis mapped by
`Lab03Bins.ToRawMean` and **clamped to the sample mean's bound** (spec Q-045, L3a): [0, .) for
an Exponential or Poisson source, [0, trials] for a Binomial one, [a, b] for a Uniform one -
exactly at it for a continuous source, half a bin (0.5 / n) outside it for a discrete one,
whose bars sit on the 1 / n lattice (A4). The normal overlay then ends at the bound at its
height there, with no drop line and not renormalised. A replicate outside the bins counts only
in the below/above readouts. Z-mode ticks are every integer inside the axis, raw-mode ticks the
round ticks of `ChartTicks` on the raw axis (inside `XFirst`..`XLast` for a discrete source).
**Ends and tops** (L3b; *Axis ends* in [../lab-framework.md](../lab-framework.md)): every axis of
both charts is labelled at its ends by its `*LabelTicks()` member - the y axes at 0 and their
top, a discrete x at its outermost support values in view (`XFirst`, `XLast`, `SourceXFirst`,
`SourceXLast`). The histogram's y top is `ChartTicks.HeldMax` of the larger of the tallest bar
and the overlay's peak, the Source chart's of its pdf or pmf maximum, both held in
`Lab03Tops(Y, SourceY)` by `Lab03StageFrame` during a run and re-fitted with a morph when the
content leaves the held band; a reopen fits them afresh. `Lab03ChartModel` maps
with the shown snapshot's `Bins` and `Theory`, which are the current parameters' after an
affine model change (Q-013's `Retarget`), so during an affine drag the raw axis and the
Source chart follow every frame while the bars in Z stay.

### The means kind

**The means kind** (`[1] Kind` 3, `StageLayout.KindMeans`). It keeps
LAB01's meaning for `[2]` YAxis (always density), `[3]` BarCount, `[4]` OverlayCount, `[7]`
BarsOffset and `[8]` OverlayOffset, with `[5]` and `[9]` 0 (no sample strip), and adds `[12]`
SourceKind (0 pdf curve, 1 pmf markers), `[13]` SourcePointCount, `[14]` SourceOffset, `[15]`
SourcePlotHeight (viewBox units), `[16]` Show (0 Z, 1 raw), `[17]` HasCaption, `[18]` n,
`[19]` TickCount and `[20]` TickOffset. Its geometry header is **8 long** - `[0..3]` the
histogram's x/y ranges, `[4..7]` the Source chart's - so the bars start at offset 8, each
packed as **explicit edges** `x0, x1, height` so lattice-aligned bins fit; μ sits one entry
past the Source points, and the histogram's x tick values are **packed** at `TickOffset`, so
the SVG and the module draw the same ticks. The kind has its own `Unpack`. In
`lab-stage/core.js`, the generic `measure()` turns on its **`secondPlot`** for `KindMeans` as for the paths
kind (its height from `[15]`), `yTickLabels` gives both plots one y-label gutter, and
`drawMeansFrame` composes the bar, curve and marker helpers factored out of `drawLab01Frame`
with the shared grid, axes and plot-text helpers. `sameShape` asks for the same bar, overlay
and Source point counts, else the module cross-fades; `between()` treats kind 3 as LAB01's
kinds - a morph lerps every geometry entry block by block and draws the target's ticks
inside the moving axis, a grow lerps the y range and the bar and overlay heights and leaves
the Source chart at the target's. A compact (card) stage has no second plot, so a card draws
the histogram only.

### `Labs/Lab03CentralLimitTheorem/Lab03Session`

**`Labs/Lab03CentralLimitTheorem/Lab03Session`** owns one `Lab03Run` behind `ILab03Computation`
(`Lab03RunComputation`, which creates it unfilled) and follows `Lab02Session`'s fill pattern
with `itemsPerUnit = n + 1`. Its `Playback` runs 1x = 200 replicates per second, and Step adds
one replicate. An affine model drag (Normal, Uniform, Exponential) fills nothing - Z does not
move - and draws the raw view, the Source chart and the theory exactly every frame, its
release never reaching `AfterMove`; a Binomial or Poisson model drag previews by replicate
prefix (DEC-44, "Preview: first N of k replicates") and its release uses the refill cap under
LAB02's conditions; an n or `reps` drag, a typed size, playback, Step and the scrubber hold
(DEC-46), `reps` growing and n updating per ready rung. Transitions: a distribution or seed
change cross-fades, an n, model or Show change morphs (a discrete source's n change alters
the bin count, so the module cross-fades by shape), a `reps` change grows, a drag asks for
none. Its caps, profiled by Q-011's rule-7 method, are LAB02's values: `PreviewItemsPerFrame`
10 000 (at least the default work, R (n + 1) = 8 000), `HoldItemsPerFrame` 20 000 (at least
the 64x advance at n = 30, 19 840; about 1.2 us an item, hold frames 25-26 ms p50) and
`RefillItemsPerFrame` 22 000.

### The product stop

**The product stop** (R4; DEC-59). n (1..500) and `reps` (1..20 000) move on ladders whose
range labels and `aria-valuemax` stay static, so the n thumb never jumps when R changes. A
drag or key move, Home and End included, goes through the lab-generic
`LabControls.ProductStop` (by way of `Lab03Controls.ProductStop`, called where LAB02 calls
`UniformStop`) against `Lab03.Definition.EffectiveMax(id, values)`: a value within it is
unchanged; above it the move stops at the largest rung at or below it that lies strictly
between the current and the proposed value, or stays where it is, with the UX-15 boundary
cue either way. A typed value is checked by `Definition.Check`, and `ConstraintViolated` on
n or `reps` is **refused** with `Lab03Text`'s message naming the other size and the allowed
maximum ("n × R must be at most 2 000 000: with R = <R>, n can be at most <max>."), keeping
the last valid value; a link over the limit opens the default `reps` with a notice
(`Lab03LinkNotices`).

### The panel's refresh on a size change

**The panel's refresh on a size change** (spec Q-016). The work-warning line is its own
lab-generic component, `LabWorkWarning` (a getter read at render, `Refresh()` renders the line
alone), which LAB02's and LAB03's panels render; the island refreshes that line whenever its
text changes and the whole panel only when n or R changes other than by a drag's own rung (the
release - `DragEnded`, which a key move's end also sends -, a typed value, a key press, a
preset, Reset). During an n drag R is fixed, so the dragged size's cue message stays right; the
other size's is stale only until the release. LAB02 refreshes the line, not the panel, too.

### The work warning and the bounded fill before live

**The work warning and the bounded fill before live** (DEC-49, DEC-54). Under the Replicates
control, muted and not announced, "n × R = <total> draws" (`NumberFormat.WorkTotal`) while
n × R > `Lab03.WorkWarningLevel` = N* = **200 000** (measured, see *Current state*), in the
prerender as live. The prerender, the constructor and `Reopen` fill completely only at or
below the level; above it `Lab03ChartModel.NotComputed` draws both charts' axes, the overlay
and the Source chart (they are theory) with no bars and the DEC-54 caption in the main
histogram only, the empirical readouts show "—" with the reason while Replicates r / R and
every theory value come from `Lab03Theory.For(parameters)`, and the live island fills
through the hold, its first complete frame drawn with no morph. No curated item sets n × R
above the level.

### Readouts and Theory

**Readouts and Theory** (DEC-60). `Lab03ReadoutRoll` gives, at the shown result: Replicates
r / R; the mean, standard deviation, skewness and excess kurtosis of Z against 0, 1, γ₁/√n
and γ₂/n - under raw means of x̄ against μ and σ/√n, skewness and kurtosis unchanged - and the
below and above range counts, named with LAB01's aria-hidden "◂ " and " ▸" (spec Q-025, F17); "—" with its reason when undefined ("Needs at least N
replicates.", "Undefined - all replicate means are equal."), with DEC-45's marks during a
preview. Below 768 px a strip shows Replicates and the standard deviation and skewness
pairs. `Lab03Readouts` renders once per frame through `Flush`, with `LabLiveRegion` for its
announcements (`Lab03Text.ReadoutAnnouncement`), as Q-012 set for LAB01 and LAB02. The
Theory block shows Z and the scaled skewness and kurtosis, then μ, σ, γ₁ and γ₂ for the
selected source only. Share copies `/labs/central-limit-theorem?` + `LabLink.Format`.

### The card preview

`Lab03Preview` (Card mode only) opens the entry's `HeroQuery`, runs it
to the end and shows the Completed histogram as the compact `Lab03StageSvg`, then goes live
on the compact stage, playing once at 4x on hover or focus; `LabPreview` switches to it on
`Lab03.Id`.

## Engine tests

- **LAB03 golden runs and moments** (spec Q-013). `Lab03RunTests` pins each source's default
  run at (n, R) = (1, 4 000) and (5, 4 000), seed `3f9a01c2`, as engine v1: Z of three
  replicates, two observations, and at progress 1, 2, 1 000 and 4 000 every bin count,
  below, above and the moments of Z. The margin also covers the **lattice**: no Z within 1e-9
  of a bin edge, which lattice-aligned bins guarantee by construction (every lattice point is
  half a spacing from an edge); a discrete Z is checked against the integer sum it stands for.
  `RunningMomentsTests` checks the bias-adjusted skewness and excess kurtosis (G1, G2) against
  a two-pass computation in the test, not against the implementation. The LAB03-5 check runs
  Exponential n = 5, R = 20 000 over seeds 0..49, with the mean of the 50 estimates of each
  of mean, sd and skewness within four standard errors of 0, 1 and `2 / sqrt(5)`.

## Manual browser checks

- **The LAB03 page** (spec Q-014). The means kind's drawing (density bars at explicit edges,
  lattice bars for Binomial and Poisson and the widened axis, the Source chart's pdf curve or pmf
  markers with the mu line, both charts sharing one y-label gutter), the Show morph, the
  cross-fade on a discrete `n` change, the n drag 1 -> 50 towards the bell, the product stop on
  both sliders (drags, keys, Home/End) with its cue and the typed refusal, the work warning, the
  stage tag and "≈" marks during a Binomial p drag, the card preview, About, the Labs menu and
  the home's three featured labs, and LAB01 and LAB02 unchanged.

## Current state

- ✅ The LAB03 page at `/labs/central-limit-theorem` (spec Q-014): server-rendered with its island prerendered as inline SVG - both charts, the Z (or raw means) histogram with its normal curve and the smaller Source chart under it, always shown (DEC-70, DEC-72), Show a morphing View change - then live on the Canvas 2D stage through the layout table's means kind (`StageLayout.KindMeans`); lattice-aligned bins with the widened axis for a discrete source; the product stop on the n and R sliders through `LabControls.ProductStop` and the typed refusal (DEC-59); the fill before live bounded at `Lab03.WorkWarningLevel` = N* = 200 000 draws (DEC-54), with the work warning above it (DEC-49); LAB03 in the catalogue after LAB02 with its card preview, the Labs menu, About's *Available now* and the home's three featured labs, the hero still LAB01 (DEC-71); its session and stage frame on the lab-generic bases since spec Q-019 (see *Lab-generic and per-lab types*). Checked by host and unit tests, by hand in headless Chrome with the CSP enforced (Firefox not run: the local Playwright build did not match), with determinism against desktop .NET at three states, and measured with `test/Quant/perf/measure.mjs`'s `l3-` cases (x6, median of 3 repeats, idle rAF 18 ms): N* = 200 000 - every release (Binomial p, Poisson λ, a `reps` flick) within 230-264 ms to the final draw at 200 000, 541-604 ms at 500 000; memory (ENG-65) 51.1 MB at the default, 121.6 MB at n = 500, R = 4 000, 144.8 MB in the retained case and 144.7 MB on the growth path, against 256 MB; `Reopen` 778.9 ms to the final draw (longest task 651.4 ms); a speed change's longest task 31.7 ms; the affine drag, distribution and Show changes and Step within their gates (see the archived [spec Q-014](../../../Specs/archive/quant/Q-014-lab03-page.md), *Results*). See *The LAB03 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/central-limit-theorem`, `/es/labs/central-limit-theorem` and `/uk/labs/central-limit-theorem`; `LabTextEs`/`LabTextUk` and `Lab03TextEs`/`Lab03TextUk` translate the lab and `FormulaTextEs`/`FormulaTextUk` its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB03's x6 misses** (spec Q-014, *Results*; median of 3 repeats, idle rAF 18 ms), named, not re-gated, as Q-012 decided. **The drags**: `l3-drag-p-default` 89.5 ms, `l3-drag-n-2m` 114.3 ms and `l3-drag-reps-2m` 109.2 ms against LAB02's recorded 82.1 ms - DEC-68's fixed per-input cost, and on the size drags the input dispatch per rung, which spec Q-016 cut by rendering the work-warning line alone and the panel only on the release: `l3-drag-n-2m` input dispatch 19.0 -> 11.2 ms per update, p95 127.5 -> 112.6 ms (same session, idle rAF 32 ms; DEC-68's note); they are accepted for release 1.0 (DEC-180). **The cold first click**: under spec Q-016's corrected reading `l3-seed-default` 135.5 ms (click 1 132.2, its own task 130.8) and `l3-dist-default` 197.0 ms (the first visit to Binomial, 93.6 ms of render) - the same two residuals as LAB01's (the click's own task; a distribution's first-visit layout), accepted for release 1.0 (DEC-180). **64x playback**: `l3-playback-64x-default` 48.6 ms against an aim of 33 ms (p50 9-10 ms) - a few heavy frames set the p95, as Q-012 found for LAB01 and LAB02.
