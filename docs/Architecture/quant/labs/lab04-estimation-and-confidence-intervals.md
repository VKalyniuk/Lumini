# LAB04 - Estimation and confidence intervals

What is implemented for LAB04 at `/labs/estimation-and-confidence-intervals`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB04 page** (spec Q-017; DEC-86..95 in
  [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  `Components/Pages/Labs/EstimationAndConfidenceIntervals.razor` has the literal route
  `/labs/estimation-and-confidence-intervals` (`Lab04.Slug`) and LAB03's page shape: the title, a
  meta description, the static h1, a `<noscript>` notice, the island `Lab04Lab` (`@rendermode
  InteractiveWebAssembly`, prerendered, the raw query as `Query`) and the Caveats; `noindex`, no
  cookie, no new CSP source. The island follows LAB03's lifecycle with its own `Lab04Panel`,
  `Lab04Stage`, `Lab04StageLegend`, `Lab04Readouts`, `Lab04TheoryBlock` and `Lab04WhatYouSee`; per
  lab, in `Labs/Lab04EstimationAndConfidenceIntervals/`, are `Lab04Session` with `ILab04Computation` and `Lab04RunComputation`,
  `Lab04StageFrame`, `Lab04ChartModel`, `Lab04Controls`, `Lab04LinkNotices`, `Lab04ReadoutRoll`,
  `Lab04StageSvg` and `Lab04Preview`, each a copy of its LAB03 counterpart's structure without the
  product stop, the Show control and the AfterMove release (since spec Q-019 the session and stage
  frame derive from `LabSession` and `LabStageFrame`). Its text is `Text/Lab04Text` and
  `Formulas.Lab04Theory` (both methods' formulas, so the Theory block never re-renders).
  - **Three plots, one canvas** (DEC-86, DEC-92). The stage is the **interval stack**; Running
    coverage and Estimator bias are two smaller plots under it, side by side (coverage left) from a
    768 px viewport (the module's `wideQuery`, Tailwind `md:` in the SVG) and stacked below; all
    three always shown, no view key; one legend after all three charts in three groups. A card
    draws the stack only. The canvas reserves above each small plot what the SVG small chart
    has - its `pt-2` (the frame's `PadTop`) and its heading's `mb-1`, 0.75rem - so the plots sit
    where the prerender's do and each heading ends 0.25rem above its plot (spec Q-025, review
    UI-1; spec Q-047, H3). Side by side each small frame keeps its own `pr-3` and each plot is
    sized by its own width (spec Q-047, H4c; see *The small plots* in
    [lab-framework.md](../lab-framework.md)).
  - **The stack** (DEC-87, DEC-92). 100 fixed row slots, newest on top; each interval a segment
    from Lower to Upper, positive when `Lab04Interval.Covered`, negative otherwise - colour and
    mark from `Covered` only; μ a dashed theory line; a **miss column** outside the viewBox with a
    short negative mark on each missed row (adjacent marks join); an end past the plot edge is
    drawn to the edge with an open **chevron**, an interval wholly beyond an edge as the chevron
    alone; a reserved **caption row** above the plot holds "Last 100 of N intervals" (above 100
    completed), "μ" and "miss" - the plot draws no text. The caption row is 1.5 rem in both views
    (spec Q-047, H4): the SVG's `h-5` row and its `mb-1`; on the canvas `measureIntervals` puts the
    stack at `PadTop + 1.5 rem` and `drawStackCaption` centres the caption in the 1.25 rem row
    above the 0.25 rem gap. The canvas's miss column is the wider of the "miss" label and the
    mark, plus one column gap, as the SVG's grid (H4c). The stack is `max(w / 2, 250 px)` tall and
    a segment `clamp(pitch - 0.5, 1, 2)` px thick. The x axis is `[μ - 4σ, μ + 4σ]` from the
    parameters only, a decided domain exempt from DS-18 (spec Q-045, L4a; DEC-402): an interval
    beyond it is cut, and the axis is labelled at both ends (A1); during a continuous μ or σ drag it **holds** at the drag-start range
    (`Lab04Session.HeldStackRange`, set when the drag starts, cleared on its end with a pending
    morph when the range differs) and the data move across it; on release it morphs.
  - **Exact model drags** (rule 1). A μ, σ or confidence drag and a method change fill nothing:
    the engine's recount (O(R)) keeps `Ready`, so every input frame draws the exact result; the
    release is always Discrete. n and `reps` drags hold (DEC-46) with `itemsPerUnit = n + 1`.
    Playback runs 1x = 10 replicates per second. Caps: preview 10 000, hold 20 000, refill = hold.
  - **Coverage and bias plots** (DEC-86). Coverage: x `[1, R]`, y `[0, 1]`, the running coverage,
    the theoretical coverage with its band (the band painted by the helper LAB02's `drawBand`
    shares), and under naive z the nominal 1 - α line. The band ends at y = 0 and y = 1 with its
    fill and no edge stroke there (spec Q-045, L4c): the SVG draws its polygon and `data-band-edge`
    edges unclamped inside the exact-plot `BandClip`, the canvas's `paintBand` clips to the plot.
    Bias: y `[0, 1.25σ²]` (`BiasYMax` = `BiasYVariances` x σ², L4b), ticks by `ChartTicks.For` with
    both ends labelled, a running s² above it clipped without a cue (DEC-402); the two running
    variance means against σ² and (n - 1)σ²/n. Both x axes are `[1, R]` labelled at 1 and R with
    `count: true` (L4d). End labels kept apart by `ChartTicks.Spread` (the module's
    `spread()`), drawn in `text-muted` on a `surface` backing in the canvas and the SVG alike
    (spec Q-025, F19, F20); the y title is "Variance" (DEC-95).
  - **The panel.** Sliders with fields for μ, σ, n (a 41-rung ladder), Confidence 1 - α (a 68-rung
    ladder, each rung the double nearest its literal) and R, Method as a `LabSegmented` with its
    helper line, which the group names in `aria-describedby` (spec Q-025, F18); no product stop
    (LAB04 has no constraint or limit); the work warning through `LabWorkWarning` under
    Replicates.
  - **The work warning and the bounded fill before live** (DEC-49, DEC-54). `Lab04.WorkWarningLevel`
    = N* = **100 000** (measured, see *Current state*). Above it the prerender draws the axes, the
    theory lines and the band with no intervals or series and the DEC-54 caption in the stack, the
    readouts show "—" with the reason, and the summary says that the replicates are computed in the
    browser (DEC-94).
  - **Readouts** (DEC-78, DEC-89). Replicates r / R; coverage with "{covered} / {completed} cover μ"
    against the theoretical coverage; mean width against E[width]; the two variance means against
    σ² and (n - 1)σ²/n; "—" with "Needs at least 1 replicate." below one replicate. Below 768 px a
    strip shows Replicates, Coverage and Width (`Lab04ReadoutRoll.PhoneStrip`).
  - **The card preview.** `Lab04Preview` opens the entry's `HeroQuery`, runs it to the end and shows
    the Completed stack as the compact `Lab04StageSvg`, playing once at 4x on hover or focus.

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab04Text.Paper` - Neyman 1937, the year 1937, the citation
`Lab04Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

## Engine tests

- **LAB04 golden runs and coverage** (spec Q-015). `Lab04RunTests` pins the defaults and the
  naive z at n = 3 as engine v1 (intervals of three replicates, cover counts, coverage, mean
  width and both variance means at progress 1, 2, 100 and R). The margin is the **cover
  edge**: no replicate with `| |m| - h0 |` within 1e-9 relative of `h0`, over every replicate.
  LAB04-5 pools the defaults over seeds 0..49 (10 000 replicates, 100 000 draws), the two
  methods sharing one run by `Retarget`, within four binomial standard errors of 0.95 (t) and
  of `2 F_t(z) - 1` (z); the same runs check the mean width and both variance means.

## Manual browser checks

- **The LAB04 page** (spec Q-017). The intervals kind's drawing (the stack newest on top, the miss
  column, chevrons at both edges, the caption row, the 250 px phone stack), the three plots side
  by side from 768 px and stacked below, the confidence drag's colour switches exactly at μ, the
  μ drag over the held axis and the morph on release, the method's nominal line, the bias end
  labels apart, LAB02's band unchanged after the band helper refactor, the card preview, About,
  the Labs menu and the home, and no horizontal overflow at 320-1440 px.

## Current state

- ✅ The LAB04 page at `/labs/estimation-and-confidence-intervals` (spec Q-017): server-rendered with its island prerendered as inline SVG - the interval stack with its miss column, chevrons and caption row, Running coverage and Estimator bias under it, side by side from 768 px (DEC-86, DEC-87, DEC-92) - then live on the Canvas 2D stage through the layout table's intervals kind (`StageLayout.KindIntervals`); exact model drags (μ, σ, confidence, method) with no fill, the stack's axis held during a μ or σ drag and morphing on release; the fill before live bounded at `Lab04.WorkWarningLevel` = N* = 100 000 draws (DEC-54), with the work warning above it (DEC-49) and its own summary (DEC-94); LAB04 in the catalogue after LAB03 with its card preview, the Labs menu and About's *Available now*, the featured labs still LAB01-LAB03 and the hero LAB01 (DEC-91); its session and stage frame on the lab-generic bases since spec Q-019. Checked by host and unit tests, by hand in headless Chrome with the CSP enforced at 320-1440 px, with determinism against desktop .NET bit for bit at three states, and measured with `test/Quant/perf/measure.mjs`'s `l4-` cases (x6, median of 3 repeats, idle rAF 32 ms): N* = 100 000 - an n flick at R 2 000 reaches its final draw 392.7 ms after the last input at 100 000, 547.3 ms at 200 000; memory (ENG-65) 53.1 MB at the default and 87.7 MB on the growth path (n 2 -> 200 at R 2 000), against 256 MB; `Reopen` 774.3 ms to the final draw (longest task 664.0 ms); Step at n 200, R 2 000 72.7 ms (see the archived [spec Q-017](../../../Specs/archive/quant/Q-017-lab04-page.md), *Results*). See *The LAB04 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/estimation-and-confidence-intervals`, `/es/labs/estimation-and-confidence-intervals` and `/uk/labs/estimation-and-confidence-intervals`; `Lab04TextEs`/`Lab04TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations for the shared words and the formulas. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB04's x6 misses** (spec Q-017, *Results*; median of 3 repeats, idle rAF 32 ms), named, not re-gated. **The drags**: `l4-drag-conf-default` 77.8 ms and `l4-drag-conf-max` 85.3 ms against the 70.3 ms affine-drag gate (same-session `l2-drag-mu-10k` 63.8), and `l4-drag-n-max` 118.0 ms against 82.1 - DEC-68's fixed per-input cost: the confidence drag's .NET frame equals LAB02's affine drag, the excess is rendering three plots (style/layout/paint 13.4 against 9.1 ms per update), plus 8.1 ms at n 200, R 2 000 for the O(R) recount and the stack; the n drag adds the hold fill per rung. **The cold first click** (`l4-seed-default` 117.6 ms, `l4-method-default` 128.7 ms, within noise of the same-session LAB03 cases): Q-016's residual. **64x playback**: 50.6 ms against an aim of 33 ms. **Not verified**: LAB03's N* of 200 000 was read from the release (Q-014), while LAB04's is read from the last input (Q-017); whether LAB03's 200 000 holds read from the last input has not been measured.
