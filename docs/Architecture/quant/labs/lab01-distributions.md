# LAB01 - Distributions

What is implemented for LAB01 at `/labs/distributions`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB01 page** (spec Q-006). `Components/Pages/Labs/Distributions.razor` has the literal route
  `/labs/distributions`. It is static SSR: the title "Distributions - Quant", a meta
  description, a static **h1** - present without script, and the node `FocusOnNavigate`
  (`Routes.razor`, selector `h1`) finds, which the island never replaces - a `<noscript>`
  notice, the island `Lab01Lab` with `@rendermode InteractiveWebAssembly` and the request's raw
  query string as its `Query` parameter, and the Caveats block. The page's layout is
  `.quant-lab-grid` in `Styles/app.css`: below 1200 px a wrapping flex box of one column (a flex
  box, not a grid, so the phone stage can stick to the top of the viewport while the sheet is half
  open), from 1200 px a CSS grid of named areas; the island's root elements are its items, so
  its Share button sits in the title row beside the static h1, and the DOM order is the reading
  order: Share, the paper, notices, the stage, the dock (the parameter panel, then the playback
  bar), the readouts, What you see, Theory, Try this, then the page's Caveats (spec Q-047, see
  *The island and its prerender* in `lab-framework.md`). **The desktop grid** (spec Q-073,
  DEC-597, superseding DEC-196's explanation layout; DEC-201): three columns
  `minmax(0, 1fr) calc(50% - 1.5 * var(--quant-space-6) - 360px) 360px`, the middle one sized so
  the first track and the last two, with the gap between them, are two equal halves of the frame.
  Areas, row by row: `title title share`, `noscript` and `paper` across all three, `tabs tabs .`,
  then `notices`, `stage`, `playback` and `readouts`, each spanning the first two tracks, with
  `panel` beside all four, then `explain trythis trythis` and `explain caveats caveats`; the
  last row is `1fr`. The title spans the first two tracks and Share stands in the panel track,
  starting at its left edge and centred on the title. The playback bar stands directly under the
  stage and the readouts directly under the playback bar, as wide as the stage and at their
  natural height; the panel (`contain: size`, stretched, at least 24rem, scrolling on its own)
  takes the height of its four rows and opens no gap between them. The explanation spans the
  frame as two independently stacked halves in DOM order - on the left the `.quant-lab-explain`
  wrapper (area `explain`; `display: contents` below 1200 px, a block from 1200 px) with What you
  see over Theory, on the right Try this over Caveats - and the excess of the taller half trails
  below. Each explanation block carries `.quant-lab-prose`, the 65ch measure below 1200 px; from
  1200 px the block is as wide as its half (`max-width: none`) and its `p`, `ul`, `ol`,
  `blockquote` and `dl` are capped at 75ch (DS-17), while headings, formulas, figures and tables
  may use the block's width (a class, not the `max-w-prose` utility, which would beat
  `@layer components`). Below 1200 px the layout is unchanged. *What you see* is rendered by the island
  (`Lab01WhatYouSee`), so it is in the prerendered HTML too. From 768 px to 1200 px, with script,
  the parameter panel is a right-side drawer; below 768 px, with script, the **dock**
  (`.quant-lab-dock`: the panel as a bottom sheet over the playback bar) is pinned to the bottom.
  **The dock's space** (spec Q-025, F01; DEC-35) is reserved after the footer, which is a sibling
  of `<main>` (`MainLayout`), not in the grid: below 768 px the body's bottom padding is
  `--quant-dock-height` plus `--quant-space-4` and the root's `scroll-padding-bottom` is
  `--quant-dock-height`, so the footer scrolls fully into view and a focused control ends above
  the dock. The stage module measures the dock and writes `--quant-dock-height` (see *The stage
  module*); before the island starts the closed dock's measured height at 320 px, 16rem, stands
  in. The whole dock is measured in every sheet state, so a half or fully open sheet reserves
  more and what it covers can still be scrolled above it. Each Theory formula scrolls sideways in
  its own `.quant-formula` box (overflow-x auto, overflow-y hidden, 0.375rem block padding) and no
  wrapper of several formulas scrolls, so no focusable scroll box is taller than the space above
  the dock (spec Q-025, Open question 25; every lab, LAB06 and LAB07 included). That scroll box is
  the fallback: no Theory formula is wider than 380 px (spec Q-027, rule 12), a cap kept although
  Theory's column at 1200 px is now a half of about 570 px (spec Q-073). The wider ones - `FamilyRate` (LAB05's two family-rate formulas), `NaiveZQuantile`,
  `StudentTQuantile` and `Lab05Power` - are built by `Formulas.BlockTwoLines`: one
  `<math display="block">` (two would be announced as two formulas) holding a one-column,
  two-row `<mtable class="quant-formula-lines">`, broken before the relation sign or before
  ", coverage", the second row indented 1em by an `<mspace>`, both left-aligned by
  `app.css`'s `.quant-formula mtable.quant-formula-lines mtd` rule (`columnalign` is not in
  MathML Core), at every width. Every `[` and `]` of E[...] and Var[...] is
  `<mo stretchy="false">`, so the brackets keep text height beside a fraction (spec Q-027,
  rule 13; DEC-200; every lab).

### The paper area

Spec Q-049 (DEC-420, DEC-421): the island's second root after Share is
`LabPaper` over `Lab01Text.Paper` - Pearson 1895, the year 1895, the citation
`Lab01Text.PaperCitation` as plain text (see [../lab-framework.md](../lab-framework.md),
*The paper area*).

### Axes

**Axes** (spec Q-045, L1; rules in *Axis ends* in [../lab-framework.md](../lab-framework.md)).
`Lab01ChartModel.XLabelTicks()` and `YLabelTicks()` label both ends of each axis: a continuous
x at `XMin` and `XMax`; a Binomial or Poisson x, whose bars fill slots over `DisplayRange`, at
its outermost support values `XMin + 0.5` and `XMax - 0.5` (A4), never a half-slot value. y
runs from a labelled 0 to `ChartTicks.HeldMax` of the larger of the tallest bar and the
overlay's peak (`Lab01Tops(YMax)` held by `Lab01StageFrame`, re-fitted with a morph when the
content leaves the held band); a `YAxis` toggle (Density / Frequency) and a reopen fit it
afresh. Frequency is a share of the observations in (0, 1], a continuous axis, not a count. The
SVG chart frame carries `data-chart="histogram"`; `distributions.js` draws through
`drawPlotAxes` with `endLabels`, and the canvas y gutter is sized from those texts.

## Current state

- ✅ The LAB01 page at `/labs/distributions` (spec Q-006): server-rendered, with its island prerendered as inline SVG, then live in WebAssembly on a Canvas 2D stage drawn by Quant's own `lab-stage.js`; the top bar's Labs menu and Motion choice. Checked by host and unit tests and by hand in Chromium and Firefox. See *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (spec Q-060): `/labs/distributions`, `/es/labs/distributions` and `/uk/labs/distributions`; `LabTextEs`/`LabTextUk` and `Lab01TextEs`/`Lab01TextUk` translate the lab, `FormulaTextEs`/`FormulaTextUk` its formulas' words, and `Lab01ChartText`'s translations (spec Q-059) its stage. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ✅ **ENG-14 progressive preview** on the LAB01 page (spec Q-009): the run fills in slices on the main thread with an incremental, checkpointed snapshot; a model or bins drag at large n shows a stated prefix with the stage tag and provisional readouts, and every other change holds the last complete view until the new one is ready. Checked by unit tests and by hand in Chromium and Firefox, and re-measured with the committed `test/Quant/perf/measure.mjs`: at x6 release to final (211-283 ms, budget 500), the scrubber (37.5 ms, budget 100) and Step (68 ms, budget 100) now pass, and every drag passes at x1 (see the archived [spec Q-009](../../../Specs/archive/quant/Q-009-progressive-preview.md), *Results*). See *Progressive fill and provisional frames* under *Quant frontend (Blazor Web App)*.
- ⏳ Not yet implemented: **the remaining LAB01 performance misses at x6** (spec Q-012, *Results*, x6, median of 3 repeats, idle rAF 18 ms): drags of mu and Binomial p at n = 5 000 at 75.6 and 81.6 ms against 33 ms (Q-009's other drag cases, at n = 100 000 and of bins, 68-82 ms, not re-measured) - the fixed per-input cost of Blazor dispatch, the slider's render, interpreted .NET and style/layout, about 50-64 ms p50, a named residual the owner accepted for release 1.0 without a real-phone measurement (DEC-68, DEC-180) - spec Q-025's manual check 3 read `drag-mu-5k` at p95 75.7 ms, p50 54.9 ms, against the same session's base 70.4 / 52.0 ms (Release, median of three p95s; see the Q-025 item below); playback at 64x at 46.0 ms, unchanged against the same-session base within noise; and the longest task of a seed, distribution, preset or Reset change at n = 5 000 at 122.3, 202.9, 172.9 and 210.5 ms against one x6 frame - the first frame after the click: .NET 40-80 ms (the whole 5 000-item fill in one frame, the readouts, the panel), the cold first click the worst of six, and on a distribution change 75-100 ms of style/layout. Spec Q-016 measured what these are, with a corrected reading that now counts the click's own task (Q-012's and Q-014's discrete numbers were read without it, so they understate the change): **the cold first click** is set by the click's own task - Blazor's first event dispatch and render with interpreted .NET, 93-180 ms at x6 against 23-46 ms warm (`seed-5k` 139.8 ms, of it 124.6 ms input) - plus the frame's cold buckets (the fill, 52-57 ms against 20-27 warm; the URL write, the readouts' flush and V8 GC, +5-10 ms each); **a distribution's first visit** costs a cold layout of about 90-113 ms against about 10 ms on a repeat visit (`dist-5k` 208.7 ms) - it is not the panel's slider swap Q-012 named: neither CSS containment nor keeping the sliders rendered changed the layout's object counts. A warm-up that does not render reaches neither, a two-frame refill at small n would save about 10 ms of a warm click, and none of the three levers was built; both residuals are accepted for release 1.0 (spec Q-016, DEC-180). Load to live at n = 100 000 (about 1.8 s at x6, boot and first render) stays a known residual. Open item O-08 (reference devices) is closed without a real ENG-60 phone (DEC-180): x6 CPU throttling stays the proxy, and testers measure on real phones during release testing.
