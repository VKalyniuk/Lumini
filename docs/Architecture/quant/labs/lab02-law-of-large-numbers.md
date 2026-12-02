# LAB02 - Law of large numbers

What is implemented for LAB02 at `/labs/law-of-large-numbers`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

**The LAB02 page** (spec Q-011; DEC-48..54 and DEC-56 in
[`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
`Components/Pages/Labs/LawOfLargeNumbers.razor` has the literal route `/labs/law-of-large-numbers` and LAB01's
page shape: the title "Law of large numbers - Quant", a meta description, the static h1, a
`<noscript>` notice, the island `Lab02Lab` (`@rendermode InteractiveWebAssembly`, prerendered,
the raw query as `Query`) and the Caveats, on the same named-area grid; `noindex`, no cookie,
no new CSP source. The island follows LAB01's lifecycle (prerender SVG until the first draw,
`data-stage-live`, the start-failure notice, `Reopen` on a same-page navigation, `stop` on
disposal) and composes the lab-generic leaves with its own `Lab02Panel`, `Lab02Stage`,
`Lab02StageLegend`, `Lab02Readouts`, `Lab02TheoryBlock` (not `Lab02Theory`, which would hide
the engine record) and `Lab02WhatYouSee`; its text is `Text/Lab02Text`.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab02Text.Paper` - Bernoulli 1713, a book in Latin (`IsBook`), the year 1713, the citation
`Lab02Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Two charts, always both

**Two charts, always both** (DEC-50). *Running means* is the stage - each sequence's x̄ₖ
against k, the dashed E[X] line and the band E[X] ± 1.96·σ/√k, sequence 1 highlighted,
every one of the M paths drawn - and *Error* a smaller chart under it (its own `0 0 800 200`
viewBox, log x scale, ticks and titles): |x̄ₖ − E[X]| of every path on log-log axes with the
reference line σ/√k, drawn with the band on or off. There is no view choice and no view key.
The `x` control (Log / Linear) applies to Running means only. A zero error is not drawn (a
gap); when every drawn error with k >= 1 is 0 the Error chart says so; under Cauchy it is
empty with "Undefined - LLN does not apply.", and Running means has no line and no band. The
Error chart's message (spec Q-025, F13; DEC-191) wraps within the chart's full width and is
centred over the whole chart area - the y title, the y-label gutter, the plot and the x-tick
row, not the heading - on a solid `surface` backing at caption size; it may cover the axes
while shown and never changes the chart's height: on the canvas `drawPathsFrame` passes that
rect to `drawPlotText`, in the SVG the message is an overlay spanning the chart's grid
(`Lab02StageSvg`'s `Chart` fragment with `overlayOnChart`). The live canvas is named for both
charts (`Lab02Text.StageChartsLabel`, F15).

### `Labs/Lab02LawOfLargeNumbers/Lab02ChartModel`

**`Labs/Lab02LawOfLargeNumbers/Lab02ChartModel`** builds both charts from a `Lab02Snapshot`, the
computation's `RunningMean(j, k)` and the view parameters. One k-grid shared by every path,
depending on the x axis and n only (never on progress): at most two points per column of the
800-unit plot (`GridMaxPoints` 1 600), every integer k where a log column is wider than one
step, k = 1 always, and the current progress appended; y is the exact running mean at each
grid point up to the progress, or up to `Prefix` in a provisional frame, with no envelope.
Progress that crosses grid points appends only the newly covered points. The Error chart
always uses the log grid for n: under x = Log both charts share one grid block and one y
block; under x = Linear the pack adds the log grid and an M × G block of running means at
it (Q12). Axis ranges come from the parameters only (`WriteRanges`; spec Q-027), never from
the progress or the band toggle, so a view toggle never rescales an axis (DEC-198). **Running
means y** (rules 1-4, DEC-198): E[X] ∓ `RangeHeadroom` (1.1) · `Lab02.BandZ` (1.96) · σ - the
band at k = 1 with headroom - each end clamped to the support (Uniform [a, b], Exponential and
Poisson [0, ∞), Binomial [0, trials], Normal unbounded); a clamped end is the support bound
exactly, an unclamped one is rounded outward to one decimal finer than
`ChartTicks.NiceStepFor(low, high, 5)` and clamped again (Exp(1) [0, 3.2], Normal(0, 1)
[-2.2, 2.2]), so the band at k = 1 covers at least 80 % of the axis; σ = 0 keeps E[X] ±
`ZeroSigmaHalfSpan` clamped to the support, Cauchy x₀ ± 10γ. **Error y** (rules 5-6,
DEC-197): for finite σ > 0 and n >= 2, with L = 0.5·log10(n) the reference's log span and
c = log10(σ) - L/2 its log midpoint, the axis spans S = max(1.2·L, `ErrorMinDecades` 1)
decades centred on c (`ErrorMarginShare` 0.1 each side), not rounded - the reference covers
1/1.2 of it from n = 47, and n <= 46 is DEC-197's named one-decade setting; σ = 0 and Cauchy
keep the fallback [0.01, 1] with their message; errors beyond it are clipped at the plot
edge. Its ticks are `ChartTicks.LogTicks` - the decades inside, plus the 2x and 5x multiples
when fewer than two decades fall inside. **x**: a log domain [1, max(n, 2)] (Error x always),
at n = 1 the linear [0, 2] below. Every mapped coordinate is clamped to ±1e5 px in the SVG and
the module.
The model computes the Error points, gaps and message kind itself, owns its points in
reused buffers, and is built only in a frame that takes `Shown`, so a hold re-packs it
without reading the run. **The paths kind** (`[1] Kind` 2) takes path count, points per
path, highlight index, x axis, n, has-line, has-band, the grid, y, band and Error offsets,
the Error plot height and message kind and the caption flag from the kind's entries; its
geometry header carries E[X] and σ (NaN under Cauchy), so the reference line needs no band
block. `lab-stage/kinds/paths.js` draws it (DEC-51): the band as a `theory` fill at
`--quant-band-fill-alpha` with 1px `theory` edges, E[X] as the 2px dashed `theory` line,
sequence 1 in `highlight` at 2px (glow in dark only), the other sequences in `empirical` at
`--quant-others-alpha`, 1px - full colour in light, 0.5 in dark, at least 3:1 over the stage
and over the band (spec Q-025, F14; DEC-184, refining DEC-51's reduced alpha) - in the canvas,
`Lab02StageSvg` and the `Lab02StageLegend` swatch alike; the legend's band swatch (and
`Lab04StageLegend`'s) takes `--quant-band-fill-alpha`, the band's own token (F12). Its `sameShape` compares the grid's identity (n and x from the layout):
a morph needs the same grid and path count, a grow the same grid with any path count (so an
M change grows, new or removed paths fading); a changed grid cross-fades.

### Axis end labels

**Axis end labels** (DS-20; spec Q-027 rule 9, DEC-202). The model keeps two lists per axis:
`XTicks`/`YTicks`/`ErrorXTicks`/`ErrorYTicks`, the grid ticks (no grid lines since Q-056), and
`XLabelTicks`/`YLabelTicks`/`ErrorXLabelTicks`/`ErrorYLabelTicks`, `ChartTicks.WithEnds` over
them - the exact axis end added wherever no grid tick lies within 5 % of the axis length
(log10 length on a log axis). An added end gets a tick mark and a label;
its text is `ChartTicks.EndLabel` - the exact grouped integer on the count axes ("2 000"), 3
significant digits on real axes ("3.2", "0.0153", "1.46"), E notation below 1e-4 - while
regular labels keep `NumberFormat.Plain`. `ChartTicks.ClearEnds` drops a regular label an
added end would overlap, then `Thin` runs as before on the kept labels. The y-label gutter is
sized from the label texts on both charts, so the SVG and the canvas keep one gutter. The
stage module mirrors the helpers (`withEnds`, `logTicks`, `clearEnds`, `endLabel`, each marked
"Mirrors Labs/ChartTicks.cs"); `drawPathsFrame` passes the grid lists to `drawGrid` and the
label lists with end flags to `drawPlotAxes`, which runs `clearEnds` only when flags are
given, so other labs thin exactly as before. LAB02's SVG labels use
`ChartTickBands.StageBands` - one band per rem from 16rem to 63rem above the floor (spec Q-056)
- so the prerender decides its thinning at the widths the canvas reaches and both drop the same
labels within 1rem.

### Single points and n = 1

**Single points and n = 1** (spec Q-027 rules 7-8; DEC-199, DEC-203, DEC-205). A path with one
drawn point - every path on the first playback frame, at any n - is a filled dot in its role
colour, 6 px across for sequence 1 (marker glow on the canvas in dark), 4 px for the others,
on the Error chart likewise; sequence 1 is drawn last. In the SVG it is a zero-length subpath
with a round cap and a non-scaling stroke, on the canvas `drawDots` after the axes. A dot
outside the y range is drawn whole on the nearest y edge with LAB07's open chevron (DEC-166)
pointing out of the plot on the plot side of the dot; the SVG draws the chevron as a fixed-px
inline SVG in the plot's HTML overlay (`Chevrons`), so it keeps its size at every width as the
dot does (review UI-2); an error of exactly 0 stays a gap. At n = 1 the Running means x axis
is linear [0, 2] (ticks 0, 1, 2) whatever the `x` setting, which stays enabled and applies
again from n = 2; the dots sit at k = 1 mid-plot, and with the band on the band is an I-shaped
whisker at k = 1 in the theory role (1 px, 8 px caps, E[X] ± `BandHalfWidth(0)` clamped to the
y range, no cap on a support bound, none at all at σ = 0; `drawWhisker` on the canvas); E[X]
stays dashed. The Error chart then draws no points or reference (`ErrorPointsPerPath` 0,
`HasTooFewObservations`) and shows `Lab02Text.TooFewObservations` "Needs at least 2
observations to show a trend." in DEC-191's layout (the canvas reads it from
`data-error-too-few`); Cauchy keeps its Undefined message. `Lab02Text.ChartSummary` says so at
n = 1: the band "drawn as a vertical bar" and "the error chart is empty". No layout slot or
value is added: n = 1 is read from layout [7], and [5] is 1 whenever n = 1.

At σ = 0 the band has zero width and is not drawn or listed in the legend at any n
(`HasBand` requires σ > 0, layout [9] carries it to the canvas; DEC-397); the band checkbox stays
enabled and keeps its value, and the summary leaves the band clause out. The summary's Error
clause follows the drawn model's `ErrorMessage`, which the island hands to `Lab02Readouts` with
each draw (`ShowErrorMessage`), not σ: when every drawn error is 0 (`ErrorAllZero`), at σ = 0
"the error chart is empty: every error is 0, so there is nothing to show on a log scale", and
with σ > 0, by chance at a small k, "every error is 0 so far, which a log scale cannot show, so
only the typical error σ/√k is drawn"; at k = 0 the clause is the usual one.

### The band at a hard bound

**The band at a hard bound** (DS-19; spec Q-027 rule 10). The SVG clips the band polygon and
its two edges with their own exact-plot clipPath (`…-clip-{chart}-band`, no `PlotClipPx`),
as the canvas's `paintBand` does, so where the band meets a support bound (Exp(1) at 0) it
ends there with its fill and nothing of it shows outside the plot; paths, E[X] and the
reference keep the inflated clip.

### `Labs/Lab02LawOfLargeNumbers/Lab02Session`

**`Labs/Lab02LawOfLargeNumbers/Lab02Session`** owns one `Lab02Run` behind `ILab02Computation`
(`Lab02RunComputation`, which creates it with `Lab02Run.Unfilled`, so creating it computes
nothing at any size) and follows `Lab01Session`'s fill pattern: `Refresh(policy,
timestamp)`, the `Shown`/`Complete` pairs, the change kinds. Its `Playback` runs 1x = 100
observations per second, and Step adds one observation to every sequence. A model-slider
drag previews (DEC-44); an n or M drag, key press or typed value holds (DEC-46, DEC-50), and
existing paths never retract. The session records (n, M) when a continuous move starts:
`AfterMove` (the refill cap) applies on release only if neither grew, else the release is
`Discrete`; an affine model drag (Normal, Uniform, Exponential, Cauchy) fills nothing and
draws the exact result every frame. `x` and `band` redraw without a fill; `x` and every n
change cross-fade (the grid changes, progress clamped to the new n), an M change grows,
structure and seed changes cross-fade. An `x` change during a hold waits for the hold to end;
a `band` change applies at once. Its caps, from task 19's profile at M = 50 (Q-009 rule 7's
method, about 28 ms of fill per x6 frame): `PreviewItemsPerFrame` 10 000 (the default work,
2 000 × 5), `HoldItemsPerFrame` 20 000 (the Binomial/Poisson seed change at about 1.35 us per
item is the costliest hold item; at least playback's 16 000 items per frame at 64x and
M = 50) and `RefillItemsPerFrame` 22 000 (the Binomial/Poisson running-mean rebuild, at least
the hold cap). `Lab02StageFrame` is Q-009's per-frame step with these caps and items per
unit = M; a drag release not filled in its frame holds with the old result and then draws
once with the session's pending transition (none after a drag).

### The bounded fill before live

**The bounded fill before live** (ENG-62; DEC-54). The fills that run before the stage is
live - the server prerender, the session's constructor and `Reopen` - complete
synchronously only when n × M <= `Lab02.WorkWarningLevel` (N* = 100 000, the measured
ENG-61 boundary, DEC-53). Above it nothing is computed: an anonymous GET never draws millions
of values on the server. The prerender and the no-script view
(`Lab02ChartModel.NotComputed`, `Lab02ReadoutRoll.AboveLevel`) draw both charts' axes, the
line and the band where they apply, no paths, and in each chart the caption "Too many draws
to compute in advance - this run is computed in your browser."; the draw-dependent readouts
show "—" with "Too many draws to compute in advance.", while Observations, E[X] and σ/√k come
from `Lab02Theory.For(parameters)` with no run. Live, `HasResult` is false until the first
complete frame: the stage draws the not-computed model without the caption, the
draw-dependent readouts show "—" with "Computing…" (not announced), the fill runs through
the DEC-46 hold ("Updating…" after 1 s), and the first complete frame draws with no morph. A
computation failure in that window sets the playback state `Failed` and keeps that state; unlike
`Lab01Session`, `Lab02Session` never throws there.

### The work warning

**The work warning** (ENG-63, DEC-49). Under the Sequences control, muted, never blocking
and not announced, "n × M = <total> draws" while n × M > `Lab02.WorkWarningLevel`, in the
prerender as live; the total is `NumberFormat.WorkTotal` - a grouped integer below
1 000 000 ("500 000"), from 1 000 000 millions with one decimal and a no-break space before
"M" ("2.5 M"). No curated item - a Try this, a preset, a preview's state, the default - sets
n × M above the level (DEC-56; `try-long-run` and `try-cauchy` run at n = 20 000, M = 5), so
a size above it is reached only by the learner's own n or M change.

### Readouts and Theory

`Lab02ReadoutRoll` gives, at the shown k: Observations k / n, x̄ₖ
of sequence 1 and E[X], |x̄ₖ − E[X]| of sequence 1, σ/√k and the share of sequences inside
the closed band against "≈ 0.95", with DEC-45's marks during a preview and "—" with reasons
at k = 0 and under Cauchy (`NoFiniteMean`) - under Cauchy the "≈ 0.95" theory cell too
(`Lab02ReadoutRoll.InsideBandTargetReason`, kept current by `Set` and `SetAboveLevel`, so it
follows a live change between Normal and Cauchy; spec Q-025, F16, DEC-185); below 768 px a strip shows Observations, x̄ₖ |
E[X] and |x̄ₖ − E[X]| | σ/√k, with "All readouts" for the rest, as LAB01. `Lab02Readouts`
renders once per frame through `Flush`, with `LabLiveRegion` for its announcements, and the
island's speed change renders the bar alone, as LAB01's (spec Q-012). The
Theory block shows x̄ₖ and the band formula, then E[X] and σ for the selected distribution
only (none for Cauchy), and switches with the shown result. `Lab02LinkNotices` words the
link's notices with LAB02's labels; Share copies `/labs/law-of-large-numbers?` +
`LabLink.Format`.

## Engine tests

- **LAB02 golden runs** (spec Q-010). `Lab02RunTests` pins each distribution's default run,
  Cauchy included (seed `3f9a01c2`, n = 2 000, M = 5), as engine v1: the means, errors,
  standard error, band half-width and share inside the band at k = 1, 2, 1 000 and 2 000, and
  an observation with j > 0 and i > 0. Margins come first, as above: the Binomial and Poisson
  runs assert that no base uniform they use lies within 1e-9 of a CDF step, and every pinned
  share first asserts that no `|Errors[j] - BandHalfWidth|` lies within 1e-9 relative of the
  half-width, so the count inside the closed band is exact on every platform. Fill in chunks,
  retargeting, `Provisional` and `Unfilled` then `Fill` are checked against a fresh run as for
  LAB01.
- **Band coverage by an exact case.** A confidence band's coverage is tested only where it is
  exact, never against a normal approximation: for a Normal source the running mean x̄ₖ is
  exactly N(μ, σ²/k), so the 1.96·σ/√k band covers with probability `2·Φ(1.96) − 1 =
  0.9500042` at every k. `Snapshot_NormalDefaults_BandCoverageWithinFourBinomialStandardErrors`
  runs the Normal defaults at n = 100, M = 50 over seeds 0..199 (10 000 indicators) and checks
  the share inside the band within four binomial standard errors of that value. The other
  distributions get no coverage test, because their band's true coverage at a finite k is not
  0.95 (ENG-53).

## Manual browser checks

- **The LAB02 page** (spec Q-011). The paths kind's drawing (the band's fill and edges, the
  highlight and its glow in dark only, the per-transition `sameShape` - a morph or grow only on
  the same grid, an M change growing), both charts with log/linear on Running means only,
  Cauchy's display and the unselectable band checkbox, the all-zero Error message, the work
  warning, the DEC-54 captions in the prerender and their removal live, a `seqs` drag that never
  retracts paths, the card preview, About and the Labs menu, and LAB01 unchanged after the
  extraction.

## Current state

- ✅ The LAB02 page at `/labs/law-of-large-numbers` (spec Q-011): server-rendered with its island prerendered as inline SVG - both charts, Running means and the smaller Error chart under it, always shown (DEC-50) - then live on the Canvas 2D stage through the layout table's paths kind (`StageLayout.KindPaths`); the fill before live bounded at `Lab02.WorkWarningLevel` = N* = 100 000 draws (DEC-54), with the work warning above it (DEC-49); LAB02 in the catalogue after LAB01 with its card preview, the Labs menu, About's *Available now* and the home's featured labs, the hero still LAB01 (DEC-52); LAB01 moved onto the lab-generic leaf components, `LabControls`, `LabStageBridge`/`LabStageInterop` and `StageLayout` with no behaviour change (Q-009's LAB01 cases rerun within noise). Checked by host and unit tests and measured with `test/Quant/perf/measure.mjs`'s `l2-` cases: ENG-61 holds up to N* at x6, every release at 100 000 within 481 ms (release to final draw, the reading ENG-61 is judged by); memory (ENG-65, the JS heap plus the .NET WebAssembly linear memory) 172 MB at steady state and 205 MB on the growth path at n = 100 000, M = 50, against 256 MB (see the archived [spec Q-011](../../../Specs/archive/quant/Q-011-lab02-page.md), *Results*). See *The LAB02 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/law-of-large-numbers`, `/es/labs/law-of-large-numbers` and `/uk/labs/law-of-large-numbers`; `LabTextEs`/`LabTextUk` and `Lab02TextEs`/`Lab02TextUk` translate the lab and `FormulaTextEs`/`FormulaTextUk` its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB02 above N\* and its x6 misses** (spec Q-011, *Results (task 20)*, and spec Q-012, *Results*; p95 at x6). **The ENG-61 residual above N\*** (DEC-53): the releases ENG-61 binds miss from n × M = 200 000 - a Binomial p / Poisson λ or trials model-drag release (559 ms at 200 000 with M = 5, 657-810 ms at 500 000, 1.2-1.4 s at 1 M, 5.8-6.2 s at 5 M) and a `seqs` release (571-627 ms at 200 000, 0.9 s at 500 000, 1.6-1.8 s at 1 M); the cause is the frame count - about 22 000 items per refill frame at about 24 ms - plus the final frame, and above N\* the page holds with "Updating…" and the work warning, as DEC-53 accepts. The margin at 100 000 is 19 ms, to be re-checked on a real device. **The ENG-62 residuals**, at the default size as Q-012 measured them (median of 3 repeats, idle rAF 18 ms): the drags (`l2-drag-mu-10k` 70.3 ms, `l2-drag-p-10k` 82.1 ms against 33 ms) - the same fixed per-input cost as LAB01's (DEC-68); at larger sizes Q-011's drag frames stand (affine 61-183 ms, Binomial/Poisson/trials 78-96 ms, n and `seqs` 80-248 ms - the .NET chart model and `Pack` of M paths every frame, the stage module and layout); the longest task of a discrete change (`l2-seed-normal-10k` 105.7 ms, `l2-dist-10k` 158.3 ms against one x6 frame), the first frame after the click as on LAB01 - spec Q-016's corrected reading: `l2-seed-normal-10k` 145.4 ms set by the cold click's own task (129.4 ms input), `l2-dist-10k` 204.1 ms by the first visit's render and frame (cold Pack and draw on LAB02), named as on LAB01; playback at 64x (`l2-playback-64x-lin-100k` 85.1 ms, unchanged against the same-session base) - .NET 14-58 ms, stage JS 19-50 ms and GC per heavy frame, not the paths' strokes, and at n = 2 000 the case has few drawing frames, so its p95 is the completion frame; and Step at 1 M at 104.1 ms against 100 (Q-011's 116 ms at 5 M not re-measured). The ENG-61 residual and the drags are accepted for release 1.0 (DEC-180), with x6 CPU throttling as the proxy for the ENG-60 phone.
