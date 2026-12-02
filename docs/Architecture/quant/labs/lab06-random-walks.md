# LAB06 - Random walks

What is implemented for LAB06 at `/labs/random-walks`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB06 page** (spec Q-022; DEC-140..152 in
  [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  `Components/Pages/Labs/RandomWalks.razor` has the literal route `/labs/random-walks` (`Lab06.Slug`, DEC-131) and
  LAB05's page shape: the title, a meta description, the static h1, a `<noscript>` notice, the
  island `Lab06Lab` (`@rendermode InteractiveWebAssembly`, prerendered, the raw query as `Query`)
  and the Caveats; `noindex`, no cookie, no new CSP source. The island copies LAB05's Razor set
  with its own `Lab06Panel`, `Lab06Stage`, `Lab06StageLegend`, `Lab06Readouts`,
  `Lab06TheoryBlock` and `Lab06WhatYouSee` (DEC-111); per lab, in `Labs/Lab06RandomWalks/`, are
  `ILab06Computation` (adding `Position(path, step)`) and `Lab06RunComputation`, `Lab06Result`,
  `Lab06Session` (on `LabSession`), `Lab06StageFrame` (on `LabStageFrame`), `Lab06ChartModel`,
  `Lab06Controls`, `Lab06LinkNotices`, `Lab06ReadoutRoll`, `Lab06StageSvg` and `Lab06Preview` -
  the second lab built on Q-019's contract (DEC-113). Its text is `Text/Lab06Text` and
  `Formulas.Lab06Theory`.
  - **Three charts, one canvas** (DEC-140). The stage is the **paths chart**; "Positions at step
    k" and "Time above 0" are two smaller charts under it, side by side (positions left) from a
    768 px viewport and stacked below; all three always shown, no view key; one legend after all
    three in three groups; each small chart has a heading and a caption row above its plot. A card
    and compact mode draw only the paths, the band and the mean line.
  - **The paths chart** (DEC-141). x "Step k" over `[0, K]`; y "Position S" from p and K only
    (`Lab06ChartModel.AxesFor`, `Lab06Axes`; see *Axes*). One k
    grid shared by every drawn path, from K only, of at most `GridMaxPoints` = 800 points (every
    step when K < 800); a path's points are its positions at the grid points up to the prefix, then
    the prefix itself; a reusable model reads only the newly covered grid points, and a p, seed or
    M change rebuilds. The first `min(M, 200)` paths are drawn (DS-14) - path 1 in the highlight
    role, 2px, the others empirical at reduced alpha, 1px - while every readout and both small
    charts count all M paths (LAB06-2); the band `k(2p - 1) ± 2√(4kp(1 - p))` as a theory fill
    with 1px edges and the dashed mean line `k(2p - 1)`. The caption row, always reserved, reads
    "Showing 200 of {M} paths" when M > 200.
  - **The position chart** (DEC-142). x "Position Sₖ" over the paths chart's y range, so it reads
    as a cross-section of the paths; y "Probability" (*Axes*). One bar
    per up-count j of the snapshot's `Positions` at `S = 2j - Prefix`, 2 wide, the lower bound
    read from `Binomial.DisplayRange` at the prefix (the shown result's p during a p drag); the pmf
    from `PositionMasses` as LAB01's outlined markers; counters "◂ {Below} below" / "above {Above}
    ▸" add the engine's Below and Above and the bars wholly outside the axis; the caption "Step {k}
    of {K}" names the snapshot's prefix, so during a preview the previewed step.
  - **The time-above-zero chart** (DEC-143). x "Share of steps above 0" over [0, 1], y "Density"
    (*Axes*); 20 density bars from `TimeAboveCounts`. At p = 0.5 (the Fair
    flag, from `Theory.IsFair`) the arcsine density, dashed theory, 401 points, clipped at the top
    and labelled "arcsine (large k)" on a surface backing; off p = 0.5 no curve and the caption
    "The arcsine curve applies only at p = 0.5."; at k = 0 no bars and "No steps yet.".
  - **The p drag: preview, held axes and refill** (rules 1-3, DEC-149). p is continuous and
    replays every walk (R2), so each input retargets the run (`Ready` 0) and a frame fills at most
    `PreviewItemsPerFrame` = 10 000 items, drawing the first `Ready` steps of every walk with
    DEC-44's marks and the tag "Preview: first {0} of {1} steps" (at the defaults "Preview: first
    50 of 500 steps"). `OnMoveStarting` holds the drag-start `Lab06ChartModel.AxesFor(Parameters)`
    in `Lab06Session.HeldAxes`, so the paths chart's y range and the position chart's x range stay
    put; `OnMoveEnded` clears it and asks for a morph when the axes moved. The release is AfterMove
    (the refill cap) when the move began complete and neither K nor M grew, else Discrete
    (LAB02's non-affine rule). K and M drags, typed sizes, playback, Step and the scrubber hold
    (DEC-46) with `itemsPerUnit = M`; a K change cross-fades, an M change grows, a seed change
    cross-fades and keeps the progress. Playback runs 1x = 25 steps per second. Caps: preview
    10 000 (floor: one step at the largest M, 5 000), hold 40 000 (the 64x advance at M 500),
    refill = hold.
  - **The SVG stand-in's size** (DEC-150, DEC-152). The canvas draws every grid point; the SVG
    stand-in draws each path, the band and its edges at a thinned subset of the grid
    (`Lab06ChartModel.SvgPointIndices(count, maxPoints)`: indices 0, s, 2s, ... with `s =
    ceil((G - 1) / (max - 1))`, always the last point, every point when `G <= max`), the paths in
    whole-number data coordinates under one matrix transform inside the clipped group. `max` is
    `StandInMaxPoints(interactive, compact)`: `SvgMaxPoints` = 201 for the stage in the server
    prerender, `CompactSvgMaxPoints` = 51 in a card and in the browser's own render of the
    stand-in before the canvas draws (DEC-152). Budgets, host-tested at the defaults: the card's
    `<svg>` at most 128 KB, the stage's paths `<svg>` at most 512 KB.
  - **The panel** (DEC-144). "Up-probability p" (slider 0..1, step 0.01, page 0.1, any value in
    [0, 1] typed), "Steps K" (a ladder 1..10 000) and "Paths M" (a ladder 1..5 000), page 5 rungs,
    with static range labels. K and M carry the **product stop** at `K x M` <= 5 000 000
    (`Lab06Session.StopAt`, `Lab06Controls.ProductStop`, landing on the largest rung at or below
    `EffectiveMax`), and a typed value over it is refused with the product-limit message; the work
    warning through `LabWorkWarning` under Paths M.
  - **The work warning and the bounded fill before live** (DEC-49, DEC-54). `Lab06.WorkWarningLevel`
    = N* = **100 000** steps (measured, see *Current state*), and the defaults (K 500, M 200) and
    every Try this sit at it (DEC-151). Above it the prerender draws the paths chart's axes, the
    band and the mean line with no paths, the position chart's axes and the binomial markers at the
    shown step with no bars or counters, the time chart's axes with the arcsine curve at p = 0.5
    and no bars (the NoData flag), and the DEC-54 caption in the stage; empirical readouts "—" with
    the reason, theory shown.
  - **Readouts** (DEC-134, DEC-145). Steps k / K; Mean position against E[Sₖ] = k(2p - 1);
    Variance of positions (divisor M - 1) against Var(Sₖ) = 4kp(1 - p); Share above 0 with
    "{count} / {M} paths above 0" (singular at M = 1) against P(Sₖ > 0). Every empirical value is
    "—" at k = 0 ("Needs at least 1 step."), the variance also at M = 1 ("Needs at least 2
    paths."); theory and Steps are at the snapshot's progress, the empirical values at its prefix,
    so only they carry DEC-45's mark during a preview. Below 768 px a strip shows Steps, the mean
    and the share above 0 (`Lab06ReadoutRoll.PhoneStrip`).
  - **The card preview.** `Lab06Preview` opens the entry's `HeroQuery`, runs it to the end and shows
    the Completed paths as the compact `Lab06StageSvg`, playing once at 4x on hover or focus;
    `LabPreview` switches to it on `Lab06.Id`.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab06Text.Paper` - Pearson 1905, the year 1905, the citation
`Lab06Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Axes

**Axes** (spec Q-045, L6; rules in *Axis ends* in [../lab-framework.md](../lab-framework.md)).
**The paths y range** (L6a, DEC-404), from p and K only: with c = K(2p - 1) and
sd = sqrt(4Kp(1 - p)), `first` and `last` are min(0, c) - `RangeSigmas` sd and max(0, c) +
`RangeSigmas` sd (`RangeSigmas` = 2.5) moved inward to the K-parity lattice
(`LatticeAtOrAbove`, `LatticeAtOrBelow`), widened outward on the lattice to take the band's ends
c -+ `Lab06.BandZ` sd and the start 0, kept inside [-K, K]; the range is `Lab06Axes(first - 1,
last + 1)` (`RangePadding` 1), half a bar beyond each (A4). The position chart's x is the same
range; `walks.js` reads it from the header, no JS mirror, and `Lab06Session.HeldAxes` holds it
during a p drag. **Ends** (L6c): every axis is labelled at its ends; the paths y and positions x
at the outermost lattice values `first`, `last` (`SupportMin`, `SupportMax`), with paths x
[0, K], positions x and paths y on `count: true`, so an end prints as the exact value. **Tops**:
the positions y top is `ChartTicks.HeldMax` of the tallest bar or pmf value (`PositiveOrOne`),
the time y top of max(tallest bar, `TimeDensityFloor` 2.0), both held in
`Lab06Tops(PositionsYMax, TimeYMax)` by the StageFrame during a run and re-fitted with a morph
when the content leaves the held band; a reopen fits them afresh.
**The arcsine density** (L6b, A6) has poles at 0 and 1: it leaves through the plot top with no
cue and never sets the time y range.

### Y-title widths

The y titles' `ChartTitleWidths` entries (`StageAxisY` "Position S", `PositionsAxisY`
"Probability", `TimeAxisY` "Density") are browser measurements rounded up to 0.05 em (spec
Q-047, V2; Q-026 had estimated them): measured L/W2/W3 4.583/3.766/3.766, 4.900 and 3.507 em.
ui-check runs the Q-025 y-title and math cases on LAB06 and reports the measured widths on every
run. The canvas's caption rows follow *The hand-off height* in [lab-framework.md](../lab-framework.md).

## Engine tests

- **LAB06 golden runs and walk statistics** (spec Q-021). `Lab06RunTests` pins two fixtures, seed
  `3f9a01c2`, as engine v1: the defaults at pinning (p 0.5, K 500, M 500; the default M is 200
  since spec Q-022, DEC-151, and the fixture keeps its explicit sizes) and a drift (p 0.55, K 200,
  M 300), each with the positions of paths 0, 1 and M - 1 at steps 1, 2, 100 and K, and at
  progress 1, 2, 100 and K the mean and sample variance bit for bit, the count above zero, every
  up-count count over the binomial display range (its lower bound pinned) with Below and Above,
  and every time-above-zero bin. Every value is an integer or one IEEE operation on integers, so
  no margin is needed; for the record, the closest base uniform to p was about 2e-6 away (defaults)
  and about 1e-5 (drift) at pinning. The statistical tests pool K 100, M 500 over seeds 0..9 (5 000
  paths, 500 000 steps per p) at p 0.5 and p 0.55, once per p in a shared `Lazy`, by exact `long`
  sums of `S_100`: the mean within four standard errors of `100 (2p - 1)`; the sample variance
  within four of `400 p (1 - p)`, its standard error from the exact fourth central moment of
  `2 Bin(100, p)`, `Var(s^2) = mu4 / N - sigma^4 (N - 3) / (N (N - 1))`; and the share with
  `S_100 > 0` within four binomial standard errors of `PositiveShareAt(100)`. Sequence, chunk,
  retarget and update tests use small sizes (K <= 300, M <= 50, the all-paths test at M 400) and
  compare bitwise with a new run, asserting through the items computed what a change recomputes:
  only the new steps or paths for a K or M growth, nothing for a regrow to steps already kept, and
  every step for a p change.

## Manual browser checks

- **The LAB06 page** (spec Q-022). The walks kind's drawing (path 1 highlighted over the other
  drawn paths, the band and the mean line, "Showing 200 of {M} paths" at M > 200 and no caption
  at the default M 200, the position bars and markers following playback with the counters, the
  time-above-zero bars with the arcsine curve and its label at p = 0.5 and the caption off it),
  the small pair side by side from 768 px and stacked below at 320-1440 px, the p drag's preview
  tag over held axes and the morph on release, the K cross-fade and the M grow, the product stop
  on both sliders and the typed refusal, presets, Try this, playback and Share, both themes and
  reduced motion, an above-level link with t > 0 drawing the band, the mean and the DEC-54 caption
  only, DEC-21's first look at seed `3f9a01c2`, the card preview, About, the Labs menu and the
  home, run on a Release publish in Production in Chrome and Microsoft Edge; and determinism at
  the defaults, `try-drift-wins` and K 10 000, M 500 against desktop .NET's `Lab06Run`, with the
  canvas pixels (SHA-256) compared across loads and browsers.

## Current state

- ✅ The LAB06 page at `/labs/random-walks` (spec Q-022): server-rendered with its island prerendered as inline SVG - the paths chart with the first 200 walks on an 800-point k grid, path 1 highlighted, the band and the mean line, and under it the position distribution (the paths chart's y range as its x axis, the binomial markers and the below/above counters) and the time above zero (20 bins, the arcsine curve at p = 0.5 only), side by side from 768 px (DEC-140..143) - then live on the Canvas 2D stage through layout table version 7 and its walks kind, on Q-019's session and stage-frame bases; the p drag as a progressive preview of the first steps of every walk over held axes, refilled on release with a morph when the axes moved (DEC-149); the product stop on K and M at K × M = 5 000 000 with the typed refusal; the fill before live bounded at `Lab06.WorkWarningLevel` = N* = 100 000 steps (DEC-54), with the work warning above it (DEC-49) and the NoData state, and the default M lowered to 200 so the defaults and every Try this sit at it (DEC-151); the SVG stand-in thinned to 201 points per path in the prerender and 51 in the card and the browser's render (DEC-150, DEC-152); LAB06 in the catalogue after LAB05 with its card preview, the Labs menu, About's *Available now* and Methodology (DEC-148), the featured labs still LAB01-LAB03 and the hero LAB01 (DEC-147). Checked by host and unit tests, by hand in Chrome and Microsoft Edge on a Release publish with the CSP enforced at 320-1440 px (Firefox not available locally; DEC-21's first look at seed `3f9a01c2` not misleading), with determinism against desktop .NET at three states - counts exact, values equal at the four significant digits shown, canvas pixels identical across loads and browsers - and measured with `test/Quant/perf/measure.mjs`'s `l6-` cases (x6, median of 3 repeats, Release): N* = 100 000 - at 100 000 (K 200, M 500) the paths flick reaches its final draw 385.8 ms after the last input and the p release 363.2 ms after the release; the p release at the defaults 397.8 ms; memory (ENG-65, x1) 62.7 MB at the default and 206.3 MB on the four-step growth path, against 256 MB; the card `<svg>` 103 263 B (budget 128 KB) and the stage paths `<svg>` at the defaults 268 890 B (budget 512 KB) (see the archived [spec Q-022](../../../Specs/archive/quant/Q-022-lab06-page.md), *Acceptance*, *Results*). See *The LAB06 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/random-walks`, `/es/labs/random-walks` and `/uk/labs/random-walks`; `Lab06TextEs`/`Lab06TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations for the words every lab shares and its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB06's x6 misses** (spec Q-022, *Results*; median of 3 repeats, Release), named, not re-gated. **LAB06 above N\* (100 000)**: the paths flick 547 ms at 250 000 (last input), 879 ms at 500 000; the p release 473 ms at 250 000, 693-747 ms at 500 000 (release); one refill task plus the 200 ms release morph or grow, plus the size slider's input dispatch (about 240 ms at x6) on the flick; Q-016's size-drag render lever not tried. **The drags**: `l6-drag-p-default` 98.0 ms, `l6-drag-p-max` 101.5 ms and `l6-drag-steps-max` 187.8 ms p95 per update against LAB02's 82.1 ms - DEC-68's residual (DEC-180). **64x playback**: `l6-playback-64x-default` (K 2 000, M 500) hold frame p95 115.5 ms at 34 483 items per hold frame, .NET 41.7 % - rule 2's named residual, the hold cap kept at 40 000. **The cold first click**: `l6-seed-default` longest task 232.4 / 185.1 ms against the same session's `l5-seed-default` 127.7 / 93.3, about 2x, reported. **Step**: `l6-step-max` (K 10 000, M 500) 144.2 ms against ENG-62's 100 ms, reported. **LAB06 reopen at the defaults**: 1 143 / 926.7 ms to final draw / longest task (x6, gate 1 100 / 950), the final draw within noise of the gate (same-session LAB05 control +5.2 %); the stage stand-in is drawn at 51 points on the client, 201 in the prerender (DEC-152).
