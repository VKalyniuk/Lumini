# LAB05 - Hypothesis tests

What is implemented for LAB05 at `/labs/hypothesis-tests`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB05 page** (spec Q-020; DEC-115..123 in
  [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  `Components/Pages/Labs/HypothesisTests.razor` has the literal route `/labs/hypothesis-tests` (`Lab05.Slug`,
  DEC-101) and LAB04's page shape: the title, a meta description, the static h1, a `<noscript>`
  notice, the island `Lab05Lab` (`@rendermode InteractiveWebAssembly`, prerendered, the raw query
  as `Query`) and the Caveats; `noindex`, no cookie, no new CSP source. The island copies LAB04's
  Razor set with its own `Lab05Panel`, `Lab05Stage`, `Lab05StageLegend`,
  `Lab05Readouts`, `Lab05TheoryBlock` and `Lab05WhatYouSee` (DEC-111); per lab, in `Labs/Lab05HypothesisTests/`,
  are `ILab05Computation` and `Lab05RunComputation`, `Lab05Result`, `Lab05Session` (on
  `LabSession`), `Lab05StageFrame` (on `LabStageFrame`), `Lab05ChartModel`, `Lab05Controls`,
  `Lab05LinkNotices`, `Lab05ReadoutRoll`, `Lab05StageSvg`, `Lab05Preview` and the panel's
  `Lab05AlphaHelper` - the first lab built
  on Q-019's contract (DEC-113). Its text is `Text/Lab05Text` and `Formulas.Lab05Theory`; the
  family rate is two block formulas, under H₀ with α and at μ with power(μ), and a block formula
  wider than its column starts at the left edge and scrolls in its own `.quant-formula` box
  (`app.css`, `math[display="block"]`; DEC-121's amendment; one box per formula since spec
  Q-025); since spec Q-027 both family-rate formulas and the power formula are broken onto two
  lines (`BlockTwoLines`, see *The LAB01 page*), so none scrolls at 1200 px.
  - **Three charts, one canvas** (DEC-115). The stage is the **test-statistic chart**; "Power
    curve" and "Families of tests" are two smaller charts under it, side by side (power left) from
    a 768 px viewport and stacked below; all three always shown, no view key; one legend after all
    three in three groups; each chart has a caption row above its plot, always reserved. A card
    and compact mode draw only the bars with their split fill, the H₀ curve, the shaded regions and
    the critical lines.
  - **The test-statistic chart** (DEC-116). The bars are the engine's 40 bins over W = Z - Δ,
    moved by Δ and never re-binned, so a μ, μ₀ or σ change moves them and changes no count; each
    bar is clipped to the axis at draw time, and its part with |Z| > c is filled negative, split at
    the critical line - drawing only, every count and colour comes from `Lab05Test.Rejected`. The
    x axis is `[min(0, Δc) - 4, max(0, Δc) + 4]`, Δc = clamp(Δ, -8, 8), from the parameters only;
    y as in *Axes* below. The H₀ density (dashed, "H₀") and the true density
    at Δ (dotted, "true μ"), only "H₀ (true)" when `Theory.IsNullTrue`; when Δ lies beyond the
    axis the "true μ" label sits at the nearer edge with a chevron (`TrueLabelX`,
    `TrueLabelBeyond`). The critical lines at ±c with the shaded rejection regions; the latest
    test a triangle at its Z, clamped with a chevron; counters "◂ {Below} below" / "above {Above}
    ▸" for bins wholly outside the axis and "{Beyond} tests beyond the axis" in the caption row.
  - **The power curve** (DEC-117). x `[μ₀ - 2σ, μ₀ + 2σ]` from μ₀ and σ only, y `[0, 1]`; 401
    points of `Theory.PowerAt`, cached in the model by (μ₀, σ, n, α and the axis), so n and α
    recompute the curve without moving its axis; the α line; the ring at the theoretical power and
    the filled dot at the empirical rate (from one replicate), both clamped to the nearer edge
    with a chevron when μ is outside the axis; with μ left of the axis the chevron is drawn inside
    the plot right of the ring, pointing left, clear of the y labels (spec Q-025, F24).
  - **The families chart** (DEC-118). A 10 x 10 grid of 100 slots, one tile per complete family of
    m tests, oldest first, filled negative when `FamilyHasRejection(b)`; when a family is in
    progress a dashed tile follows the newest complete one, and at k >= 100 the grid shows the most
    recent 99. Captions "Last {n} of {k} families", "{k} families", and the two no-family
    captions, R < m winning. The caption **wraps** (spec Q-025, F21, F22; DEC-55's rule): its row
    is as tall as the widest wrap of the notes reachable for the run's R and m at their final
    values - "none possible" only when R < m, else "none yet", "all" and "last" - never of the
    current k. In the SVG the caption cell is a one-cell grid of the visible caption and
    `invisible`, `aria-hidden` sizer spans with those notes, and from 768 px the power chart's
    caption row carries the same sizers, so both rows are equally tall; on the canvas
    `measureTests` reserves the caption line times the largest `wrapCaption` count at the
    families plot's width and `drawFamiliesPlot` draws the note wrapped into it. A residual
    difference between the two wraps at the hand-off is accepted. A share bar under the grid: the
    empirical fill to the family rate (none at k = 0) at alpha 0.55 with a 1px full `empirical`
    edge, on a [0, 1] track outlined 1px in `control-boundary` (DEC-189, refining DEC-118), a
    dashed tick at 1 - (1 - p)ᵐ and a muted tick at p labelled "α" or "power"; the canvas, the
    SVG and the legend swatch match.
  - **Held axes and exact model drags** (rules 1 and 6). A μ, μ₀ or σ drag (through
    `OnMoveStarting`) and an n drag (through `OnHeldDragStarting`) hold the whole drag-start
    `Lab05ChartModel.AxesFor(Parameters)` in `Lab05Session.HeldAxes`; `OnMoveEnded` clears it and
    asks for a morph when the axes moved. An α or family drag holds nothing. μ, μ₀, σ, α and family
    drags fill nothing - the engine recounts the ready replicates' rejection flags or regroups the families, `Ready` is kept, and every input
    draws the exact result; n and `reps` drags hold (DEC-46) with `itemsPerUnit = n + 1`. Playback
    runs 1x = 50 replicates per second. Caps: preview 30 000 (the default work R(n + 1) = 26 000),
    hold 20 000, refill = hold.
  - **The panel** (DEC-119). Sliders with fields for μ₀, μ, σ (step 0.05, page 0.5), n (LAB03's
    ladder), Significance level α (a ladder 0.001..0.5, its muted helper line "Reject H₀ when |Z| >
    c" rendered alone as `Lab05AlphaHelper`), R (a ladder) and the family size m (step 1, page 10).
    n and R carry the **product stop** at `n x R` <= `Lab05.WorkLimit` = 2 000 000
    (`Lab05Session.StopAt`, `Lab05Controls.ProductStop`), and a typed value over it is refused with
    the product-limit message; the work warning through `LabWorkWarning` under Replicates.
  - **The work warning and the bounded fill before live** (DEC-49, DEC-54). `Lab05.WorkWarningLevel`
    = N* = **200 000** (measured, see *Current state*). Above it the prerender draws the axes, both
    curves, the critical lines and regions, the bars at height 0, the power curve with its ring and
    the families theory tick, with no latest triangle, dot, trailing tile, family caption or
    counters (the NoData flag), and the DEC-54 caption in the stage; empirical readouts "—" with
    the reason, theory shown.
  - **Readouts** (DEC-104, DEC-120). Replicates r / R; the rejection rate with "{rejections} /
    {completed} rejected", labelled "False rejection rate" against α under H₀ and "Empirical
    power" against Power otherwise; the family share with "{k} / {blocks} families" against
    1 - (1 - α)ᵐ or 1 - (1 - power)ᵐ; the latest p-value, "< 1e−99" below 10⁻⁹⁹. Below 768 px a strip
    shows Replicates, the rate and Families (`Lab05ReadoutRoll.PhoneStrip`).
  - **The card preview.** `Lab05Preview` opens the entry's `HeroQuery`, runs it to the end and shows
    the Completed test-statistic chart as the compact `Lab05StageSvg`, playing once at 4x on hover
    or focus; `LabPreview` switches to it on `Lab05.Id`.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab05Text.Paper` - Neyman and Pearson 1933, the year 1933, the citation
`Lab05Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Axes

**Axes** (spec Q-045, L5; rules in *Axis ends* in [../lab-framework.md](../lab-framework.md)).
The test-statistic chart's x (`ZMin`..`ZMax`) and y and the power curve's x (`MuMin`..`MuMax`)
are labelled at both ends (`XLabelTicks()`, `YLabelTicks()`, `PowerXLabelTicks()`); the power
curve's y stays [0, 1]. The test-statistic y runs from a labelled 0 to `ChartTicks.HeldMax` of the
larger of the tallest bar and the pdf peak 1/sqrt(2 pi), held in `Lab05Tops(YMax)` by
`Lab05StageFrame` during a run and re-fitted with a morph when the content leaves the held band;
a reopen fits it afresh. **The true distribution at the edge** (L5a, DEC-403): with |Delta| > 8
(the clamp) the true curve and its bars are cut at the plot edge, its label "true mu" at
`TrueLabelX` with no chevron; with Delta beyond the axis span the label sits at the nearer edge
with `TrueLabelBeyond`'s outward chevron and reads "true: Delta = {Delta}"
(`Lab05Text.TrueBeyondLabel`), and `Lab05Text.ChartSummary` adds "the true distribution lies
beyond the axis at Delta = {Delta}", Delta by `NumberFormat.Prose.Real`.

### The stage at the hand-off

The canvas takes the prerender's height (spec Q-047; *The hand-off height* in
[lab-framework.md](../lab-framework.md)): both small charts' caption rows are 1.25 rem plus the
0.25 rem gap, side by side each frame keeps its own `pr-3`, and the families chart's spacer in
`Lab05StageSvg` is the mono label column (`font-mono text-xs`), as its sibling power plot's, so
both frames reserve the same y-label column.

## Engine tests

- **LAB05 golden runs and rejection rates** (spec Q-018). `Lab05RunTests` pins the defaults and
  (mu 0.5, n 1, R 200), seed `3f9a01c2`, as engine v1: three replicates' Z, p-value and flag,
  the rejection and family counts, rates and latest p-value at progress 1, 2, 100 and R, and
  every histogram count with Below and Above at R. The margins come first: no `| |Z| - c |`
  within 1e-9 relative of the critical value (the **rejection edge**) and no `W` within 1e-9 of
  a bin edge, over every replicate. Recount and regroup tests compare bitwise with a new run, no
  margin, and assert that nothing was drawn. LAB05-5 pools the defaults over seeds 0..39 (40 000
  tests, 1 M draws) once in a shared `Lazy` pool: the rejection rate within four binomial
  standard errors of alpha, the same runs retargeted to mu 0.5 by recount only within four of
  the power, and their 2 000 families within four of `1 - 0.95^20`. Checkpoint tests use R up
  to 2 500 at n 1 or 2, so checkpoints above 0 are written and read.

## Manual browser checks

- **The LAB05 page** (spec Q-020). The tests kind's drawing (the split rejected bar parts, the
  counters and the beyond-axis caption with |Δ| > 8 and the clamped "true μ" label, both curves
  and "H₀ (true)" under H₀, the latest-test triangle), the small pair side by side from 768 px and
  stacked below, the tile grid's 100-slot rule and captions and the share bar, the α drag moving
  the regions, the μ, μ₀, σ and n drags over held axes and the morph on release (kind 5's tween
  after an m change and an R grow), the product stop on both sliders and the typed refusal, an
  above-level link with t > 0 drawing no NoData marks, the fallback glyphs (ᵐ and the subscripts),
  the card preview, About, the Labs menu, Methodology and the home, LAB04 unchanged after
  `measureSmallPair`, run in headless Chrome and Microsoft Edge.

## Current state

- ✅ The LAB05 page at `/labs/hypothesis-tests` (spec Q-020): server-rendered with its island prerendered as inline SVG - the test-statistic chart with the engine's bins moved by Δ, the split rejected bar parts, both densities, the critical lines and shaded regions, the latest-test triangle and the beyond-axis counters, and under it the power curve and the families tile grid with its share bar, side by side from 768 px (DEC-115..118) - then live on the Canvas 2D stage through the layout table's tests kind (`StageLayout.KindTests`), on Q-019's session and stage-frame bases; exact model drags (μ, μ₀, σ, α, family) with no fill, the axes held during a μ, μ₀, σ or n drag and morphing on release; the product stop on n and R at n × R = 2 000 000 with the typed refusal; the fill before live bounded at `Lab05.WorkWarningLevel` = N* = 200 000 draws (DEC-54), with the work warning above it (DEC-49) and the NoData state; LAB05 in the catalogue after LAB04 with its card preview, the Labs menu, About's *Available now* and Methodology (DEC-123), the featured labs still LAB01-LAB03 and the hero LAB01 (DEC-122). Checked by host and unit tests, by hand in headless Chrome and Microsoft Edge with the CSP enforced at 320-1440 px (Firefox not available locally; one finding, the family-rate formula overflowing its column, fixed by splitting it in two, DEC-121), with determinism against desktop .NET at three states - the counts and the rates from them equal exactly, theory values and p-values to the four significant digits shown (the 1e-9 comparison of every value was not possible: the stage module is pinned by an integrity hash, so its frames cannot be read from the page) - and measured with `test/Quant/perf/measure.mjs`'s `l5-` cases (x6, median of 3 repeats, idle rAF 17.5-18 ms): N* = 200 000 - an n flick at R 10 000 reaches its final draw 483.4 ms after the last input at 200 000 (n 20), 849.6 ms at 500 000; memory (ENG-65, x1) 53.1 MB at the default and 121.8 MB on the growth path (n 1 -> 500 -> 200 at R 4 000, then R 10 000), against 256 MB; `Reopen` 881.2 ms to the final draw (longest task 725.9 ms); Step at n 200, R 10 000 64.9 ms (see the archived [spec Q-020](../../../Specs/archive/quant/Q-020-lab05-page.md), *Acceptance*, *Results*). See *The LAB05 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by the recipe): `/labs/hypothesis-tests`, `/es/labs/hypothesis-tests` and `/uk/labs/hypothesis-tests`; `LabTextEs`/`LabTextUk` and `Lab05TextEs`/`Lab05TextUk` translate the lab, `FormulaTextEs`/`FormulaTextUk` its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB05's x6 misses** (spec Q-020, *Results*; median of 3 repeats, idle rAF 17.5-18 ms), named, not re-gated, as DEC-68 residuals accepted for release 1.0 (DEC-180). **The drags**: `l5-drag-mu-default` 71.3 ms, `l5-drag-mu-max` 74.7 ms (n 200, R 10 000, m 1) and `l5-drag-alpha-default` 86 ms against the 70.3 ms affine-drag gate, and `l5-drag-n-max` 130.4 ms against 82.1 - DEC-68's fixed per-input cost, the n drag adding the hold fill per rung. **The preview and hold frames**: no `l5-` case exercises the preview path; read from the hold frames of `l5-drag-n-max`, a 20 000-item hold update costs about 52.5 ms (at most about 2.6 µs per item with the fixed cost), so a 30 000-item preview frame is estimated at about 79 ms and the hold frame itself at about 52 ms, both above one 33 ms frame; the caps stay at 30 000 / 20 000 / 20 000 (the preview's floor is the default work, 26 000). **64x playback**: `l5-playback-64x-default` (n 25, R 10 000) 47.5 ms, reported; above n = 124 a 64x playback outruns the fill and shows DEC-46's hold (DEC-115, accepted under DEC-180). **The cold first click**: `l5-seed-default` 74.2 ms against the same sessions' `l4-seed-default` 66.7 ms, about 11 % above LAB04, reported.
