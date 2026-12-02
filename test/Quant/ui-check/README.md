# Quant layout check

`check.mjs` checks the layout of the Quant pages in a real browser. It is the tool of spec Q-025
(*Contracts > Test tooling*, *Acceptance > ui-check run*), of spec Q-027 (*Acceptance > Layout
checks*), of spec Q-045 (*Acceptance*, ui-check), of spec Q-047 (*Contracts > V and H*) and of
spec Q-073 (*Acceptance*, ui-check). It
covers the twelve labs:

| Lab | Path | In `LABS` |
|---|---|---|
| LAB01 | `/labs/distributions` | |
| LAB02 | `/labs/law-of-large-numbers` | |
| LAB03 | `/labs/central-limit-theorem` | |
| LAB04 | `/labs/estimation-and-confidence-intervals` | |
| LAB05 | `/labs/hypothesis-tests` | also at `reps=5` |
| LAB06 | `/labs/random-walks` | scrubber at `steps=10000&t=0` (LAB06 has no n) |
| LAB07 | `/labs/monte-carlo` | also at `est=mean` (the mean-value square's y title) |
| LAB08 | `/labs/bachelier-and-brownian-motion` | `dockOnly` |
| LAB09 | `/labs/sharpe-and-the-capm` | `dockOnly` |
| LAB10 | `/labs/black-scholes-and-replication` | also at `tab=monte-carlo`, `tab=hedging`, `tab=hedging&maturity=0` |
| LAB11 | `/labs/dupire-and-local-volatility` | also at `surface=implied`, `surface=error`; no scrubber; `noPlayback` (`no-playback-readouts`) |
| LAB12 | `/labs/carr-madan-and-fft-pricing` | also at `n=16`; no scrubber; `noPlayback` (`no-playback-readouts`) |
| LAB14 | `/labs/linear-regression-and-least-squares` | scrubber at `n=1000&t=0` (its largest n); `handles` (`stage-handles-not-focusable`) |

- Q-025's findings F01, F03, F06, F07, F08 and F21, on every lab and the formulas on
  `/methodology`, at phone and tablet widths. LAB06 and LAB07 run them like LAB01-LAB05 (spec
  Q-047 V1). On LAB08 and LAB09 (`dockOnly` in `LABS`) only the two F01 dock checks run: they
  share the dock and the Theory formula boxes (spec Q-025, Open questions 25).
- Q-027's cases (finding id `Q027`; its rules 9, 11 and 12): the one page frame (DS-16), no dead
  strip in the desktop lab grid (DS-17), the explanation's two columns stacked tight (Review
  UI-1), Share at the panel's edge (DEC-201) and Theory formulas that
  fit their column (DEC-196), on all twelve labs and on `/`, `/labs`, `/about`, `/methodology`
  and a 404 path, at phone, tablet and desktop widths.
- Q-045's case (finding id `Q045`; A1-A4, DS-20): every numeric axis of LAB01-LAB07 labelled at
  both ends (`axis-ends`, Q-027's `l2-axis-ends` widened from LAB02), at 360 and 1280 px.
- Q-047's case (finding id `Q047`; H5): the stage's chart box is as tall live as prerendered
  (`handoff-height`), on all twelve labs at their hand-off states (spec Q-050 G1), at 320, 360,
  768 and 1280 px.
- Q-056's case (finding id `Q056`; rules 2 and 4): every dot grid overlay of the SVG prerender
  sits on its plot (`dot-grid`), on all twelve labs at their default state, at 360, 768 and
  1280 px.
- Q-066's case (finding id `Q066`; rule 4, WCAG 2.5.7): the canvas drag handles take no keyboard
  focus (`stage-handles-not-focusable`), on LAB14 at its default state, at 360 and 1280 px.
- Q-073's cases (finding id `Q073`; rules 1-4 and 6, DEC-597, option b1): from 1200 px the
  playback bar directly under the stage, the readouts card directly under the playback bar (under
  the stage on LAB11 and LAB12) and as wide as the stage, the parameter panel's second slider
  visible without scrolling the panel, the stage's width, the explanation in two equal halves of
  the frame and its text at a 75ch measure, on every lab at its default state, script on and off,
  at 1200 (x800), 1280, 1440 and 1920 px.

It is a manual tool, like `test/Quant/perf`: no `.csproj`, so `dotnet test` ignores it, and nothing
here runs in CI.

## Method

- Playwright (`playwright-core` 1.56.1, the only dependency) drives the **system Chrome**
  (`channel: "chrome"`); nothing is downloaded. Headless by default.
- The viewports are **320 x 640, 360 x 740, 768 x 1024, 1200 x 800, 1280 x 800, 1440 x 900 and
  1920 x 1080**, each with **script on** and **script off**:
  - script on: on a lab page the script waits until the stage is live (the Play button enabled),
    then 500 ms for the dock's observer and the first frames, then two animation frames; any other
    page waits the same 500 ms (the home and catalogue previews) and two animation frames;
  - script off (`javaScriptEnabled: false`): the prerender as the no-script view shows it, the
    same markup the page shows before the island starts.
- A page is opened at a width and in a view only when one of its cases runs there (the case
  table names them), and once for all of them. Q-025's checks keep 320, 360 and 768 px; Q-027's
  run at the widths its *Acceptance* names, so no phone check runs at a desktop width.
- The 404 page is opened at `/ui-check-no-such-page`; any unknown path answers it with status 404.
- LAB08 and LAB09 get Q-025's `focus-above-dock` and `footer-above-dock` with script on only, and
  every Q-027 case.
- `handoff-height` opens each lab at each of its hand-off states - the default, each `states`
  entry and each `handoffStates` entry (LAB08 `incr=on`, LAB09 `raw=on`), never the scrubber state
  (spec Q-050 G1) - at a hand-off width once without script
  and once with it (after the stage is live and the first paint) and compares the border-box
  heights of the stage's chart box, legend excluded: the SVG wrapper `[data-lab-stage] >
  div:first-of-type` without script (hidden once the stage is live; LAB12's first child is its model line, a `<p>`), the live
  `[data-lab-stage] > canvas` with script. They agree within `HANDOFF_EPS` (1 px; `EPS` stays
  0.5 px for the other rectangles).
- `MEASURED_TITLES` lists the labs and states whose y titles are measured (LAB06 at the default,
  LAB07 also at `est=mean` - the mean-value square's title -, LAB08 also at `incr=on`, LAB09 also
  at `raw=on`): a visit of their own, script off at 360 px, whatever `dockOnly` says, prints every
  y title's measured L, W2 and W3 on a `# ytitle-measured` line, pass or fail: the values those
  labs' `ChartTitleWidths` entries are pinned to, rounded up to 0.05 em (spec Q-047 V2, Q-050
  G2). `--filter` matches these visits as `<at> ytitle-measured`.
- LAB05 is also opened at `reps=5`, where R < m gives the families caption its longest note.
- LAB03 is also opened at `dist=pois&n=5&t=100` at 320 and 360 px, script on and off: a discrete
  source titles its flat Source chart "Probability mass", whose one word "Probability" (4.9em)
  needs the Source plot's least height of 3rem to fit its span (spec Q-025, Open questions 24).
  With script on, the canvas's Source plot is read from its pixels: near the SVG plot's left edge,
  the longest vertical run of ink (anything unlike the canvas's corner) is the y axis and its top
  the plot's top, and the lowest row whose ink runs across 90 % of the plot's width is the x axis.
  The SVG is measured in the same stage by lifting `data-stage-live` for the measurement and
  putting it back in the same task. The canvas's y axis may sit left of the SVG's (its gutter is
  its own), so the reader takes the rightmost long vertical run up to the SVG plot's left edge.
  The canvas plot's least height is checked, and its height against the SVG plot's within
  `HANDOFF_EPS` (spec Q-047 H6; the offset spec Q-025, Open questions 24 left is gone).
- The axis ends (`axis-ends`) are read with script off at 360 x 740 and 1280 x 800 on LAB01-LAB07,
  at the states of `AXIS_ENDS`, from the SVG prerender. `AXIS_ENDS` is a table: per lab its id,
  path and states (the default and its L-rule states: LAB01 `dist=exp`, `dist=pois`; LAB02 `x=lin`,
  `dist=normal`, `n=1`; LAB03 `show=mean&n=5`; LAB04 `sigma=0.7`; LAB05 `mu=2` (Delta 10) and
  `mu=2.6` (Delta 13); LAB06 `p=0.7`; LAB07 `est=mean`), its charts by `data-chart` name and per
  chart its numeric axes, each with its expected end as an inset share of the axis from both plot
  edges: 0 for the plot edge, or on a discrete bar axis (spec Q-045, A4) the outermost support
  value, h / (last - first + 2h) inside the edge (LAB01 `dist=pois`: 0.5 / 13; LAB06's paths y and
  positions x: 1 / 110 at the default, 1 / 302 at `p=0.7`). A chart without y labels (LAB04's
  stack) lists x only. The plot is the chart's largest visible `<svg>` outside `aria-hidden` parts,
  the tick labels the HTML spans around it (the StageSvgs: the x labels `-translate-x-1/2 text-xs`
  under the plot, the y labels `-translate-y-1/2 text-xs` in the label column), each placed by a
  percentage of the plot. A label is visible when it has a box (the thinning classes hide it with
  `display: none`), and its centre is its position on the axis; on a log axis the screen distance
  is the log10 distance. A span the selectors match must lie outside the plot (below it for x,
  left of it for y): an in-plot span - LAB05's curve labels (`text-caption`), a marker - is no
  tick label, and one that matched would fail the case.
- LAB02's off-scale dots' chevrons (`l2-chevron-clear`) are read with script off at 360 x 740 and
  1440 x 900 at `s=00000003&t=1`, a seed whose sequence 1 draws above both charts at k = 1: each
  chevron (`[data-dot-chevron]`, `[data-error-dot-chevron]`) is matched to the nearest dot of the
  same role, whose centre is its `M x y h0` subpath mapped through the plot's screen CTM and whose
  radius is half its computed stroke width.
- The page ships no hook. Every check reads the DOM, computed styles and canvas pixels through
  `page.evaluate` (the DevTools protocol, outside the page's CSP), which works with script off
  too; only the y-title width measurement adds an off-screen span and removes it again, and the
  Source measurement lifts `data-stage-live` for one task.

## Cases

Each line names the finding, the page, the state, the width, the view and the check:
`PASS F08 lab02@320/noscript ytitle-in-span`. A check that does not apply in a view prints nothing
(the dock is pinned only below 768 px with script on; the SVG's y titles show only without
script, since the live canvas replaces them).

| Check | Finding | View | Passes when |
|---|---|---|---|
| `no-sideways-scroll` | F21 | both | `scrollWidth <= clientWidth` of the document |
| `focus-above-dock` | F01 | script, dock pinned | Tab from the top through the page: every focused element outside the dock ends above the dock's top |
| `footer-above-dock` | F01 | script, dock pinned | scrolled to the end, the footer's bottom is above the dock's top |
| `focus-above-dock`, `footer-above-dock` | F01 | script, dock pinned, LAB08 and LAB09 | as above |
| `scrubber-width` | F06 | script, at `n=100000&t=0` (LAB06: `steps=10000&t=0`) | the scrubber is at least its CSS `min-width` wide, or 160 px (10rem) when the CSS sets none |
| `math-min-12px` | F07 | script off, and `/methodology` | no element inside `math` holding text computes below 12 px (0.75rem, DEC-41) |
| `ylabels-on-plot` | F08 | script off | every y tick label's centre lies between the plot's top and bottom |
| `ytitle-in-span` | F08 | script off | every y title lies in column 1's allowed span (*Domain* rule 8): not above the plot's top, not below the x-tick row (the plot plus 1.5rem), not into the plot (a title right of the plot, LAB11's colour scale title, from the right); centred on the plot when it is no taller, else its top at the plot's top |
| `ytitle-no-overlap` | F08 | script off | no y title's text box intersects another text box of its chart |
| `ytitle-width-table` | F08 | script off | the y title's measured one-line width L (a horizontal span in its font, `text-label`) and the longer line of its best two-line break at a space W2 (the title itself for one word) and the longest line of its best three-line break W3 (W2 for fewer than three words) are at most its `ChartTitleWidths` entry (L, W2, W3) |
| `ytitle-scan` | F08 | script off, LAB01 at `y=freq` | at every width from 320 to 400 px in 2 px steps (height 640), the y title's text boxes overlap neither the y-label column nor the page gutter (left of the content box of `<main>`) |
| `ytitle-scan` | F08 | script off, LAB03 at `dist=pois&n=5&t=100` | at every width from 320 to 380 px in 2 px steps (height 640), every y title passes `ytitle-in-span` and `ytitle-no-overlap` |
| `source-min-plot` | F08 | both, LAB03 at `dist=pois&n=5&t=100`, 320 and 360 px | the Source chart's plot box is at least 3rem (`Lab03ChartModel.SourceMinPlotRem`) tall: the SVG's with script off, the canvas's with script on, which is also as tall as the SVG's within 1 px (`HANDOFF_EPS`, spec Q-047 H6) |
| `ylabels-on-plot`, `ytitle-in-span`, `ytitle-no-overlap`, `ytitle-width-table` | F08 | script off, LAB03 at `dist=pois&n=5&t=100`, 320 and 360 px | as above, with "Probability mass" on the flat Source chart |
| `tooltips-named` | F03 | both | every `role="tooltip"` has an id that a `tabindex="0"` element names in `aria-describedby` |
| `frame-edges` | Q027 | both; every page; 320, 360, 768, 1280, 1440, 1920 | the content-box left edge (border-box left + padding-left) of the layout's header and footer inner `div` and the border-box left edges of the h1 (the title row) and the page body (`main`'s first child) are equal within 1 px; the content-box right edges of the header and footer inner `div` and, on a page whose body spans the frame (the labs, `/`, `/labs`), the body's right edge likewise (rule 11, DS-16) |
| `no-dead-strip` | Q027 | both; the twelve labs, `/`, `/labs`; 1280, 1440, 1920 | no gap wider than 3rem between two horizontally adjacent blocks, box to box (the h1 box, not its text): on a lab the direct children of `.quant-lab-grid` (an element with `display: contents`, the dock, stands for its children, and so does the explanation wrapper `.quant-lab-explain`, a block from 1200 px: What you see and Theory each count as their own box, so the strip between each and Try this / Caveats is measured - spec Q-073); on `/` and `/labs` the page body's direct children and the children of every grid in it outside a chart (`role="img"`); two blocks are adjacent when their vertical extents overlap and the right one is the nearest that starts at or right of the left one's right edge (rule 11, DS-17) |
| `share-at-panel-edge` | Q027 | both; the twelve labs; 1200, 1280, 1440, 1920 | `.quant-lab-share`'s left edge equals `.quant-lab-params`' within 1 px; from 1200 px the panel stands in the grid with or without script (rule 11, DEC-201) |
| `explain-stacks-tight` | Q027 | both; the twelve labs; 1200, 1280, 1440, 1920 | the explanation's two columns stack each on its own (Review UI-1): Theory's border-box top equals What you see's bottom plus Theory's computed `margin-top`, and Caveats' top equals Try this's bottom plus Caveats' `margin-top`, within 1 px; the sections are found by their headings' ids (`<lab>-whatyousee-heading`, `-theory-heading`, `-trythis-heading`, `-caveats-heading`) (rule 11) |
| `formula-fits` | Q027 | both; the twelve labs, `/methodology`; 1200 | every visible `.quant-formula > math` is at most 380 px (`FORMULA_MAX_PX`) wide - the Theory column at 1200 px under DEC-196; from spec Q-073 Theory fills the left half of the frame, about 570 px at 1200 (DEC-597), and 380 stays the cap, well inside it - measured on its content, and every `.quant-formula` has `scrollWidth <= clientWidth + EPS`; `/methodology` sets its formula boxes without the class, so the parent of every block `math` counts as a box too (rule 12) |
| `l2-chevron-clear` | Q027 | script off; LAB02 at `s=00000003&t=1`; 360, 1440 | in both charts at least one off-scale dot's chevron, and for each: its tip (the edge of its box nearer the dot) is 2 px (within 0.5 px) from the dot's edge, and its box does not overlap the dot's box (rule 7, DEC-205; review round 2, UI-2) |
| `axis-ends` | Q045 | script off; LAB01-LAB07 at the states of `AXIS_ENDS`; 360, 1280 | both ends of each listed axis of each chart carry a visible tick label whose centre lies within 5 % of the axis length of its expected end - the plot edge, or the A4 support value at its inset share (rule 9, DS-20; spec Q-045, A1-A4) - and no span the label selectors match lies in the plot |
| `handoff-height` | Q047 | both; the twelve labs at their default state, `states` and `handoffStates` (spec Q-050 G1); 320, 360, 768, 1280 | the border-box height of `[data-lab-stage] > div:first-of-type` (the SVG wrapper, legend excluded; LAB12's stage opens with its model line, a `<p>`, so it is not the first child) without script equals that of `[data-lab-stage] > canvas` with script, after the stage is live and the first paint, within 1 px (`HANDOFF_EPS`) (spec Q-047 H5) |
| `dot-grid` | Q056 | script off; the twelve labs at their default state; 360, 768, 1280 | every `[data-dot-grid]` in the stage is followed by its plot `<svg>`, and the overlay's border box with its bottom-left corner moved 0.75 px left and down lies on the SVG's bottom-left corner within 0.5 px (`EPS`) (spec Q-056, rules 2 and 4) |
| `stage-handles-not-focusable` | Q066 | script; the labs with `handles` in `LABS` (LAB14) at their default state; 360, 1280 | the page has a `[data-lab-stage] canvas` and none has a `tabindex` of 0 or more; Tab from the top through the page (until focus returns to an element already seen or to the body, at most 400 presses) never lands on a `canvas`, where the drag handles are drawn (spec Q-066, rule 4) |
| `readouts-under-playback` | Q073 | both; every lab at its default state; 1200 (x800), 1280, 1440, 1920 | the readouts card's (`[grid-area:readouts]`) top equals the playback bar's (`[grid-area:playback]`) bottom plus the card's computed `margin-top` - on a page that shows no playback bar the stage's (`[grid-area:stage]`) bottom - and its left and right edges equal the stage's, within 1 px; the card's `scrollHeight` is at most its `clientHeight` (spec Q-073, rules 2, 6b and 6c) |
| `playback-under-stage` | Q073 | as `readouts-under-playback`, on a page that shows a playback bar (not LAB11, LAB12, LAB10's Price tab or LAB15's Smile tab) | the bar's top equals the stage's bottom plus the bar's `margin-top`, within 1 px; there is no growth exception, a gap fails (rules 2, 6a) |
| `panel-sliders-visible` | Q073 | as `readouts-under-playback` | the panel (`[grid-area:panel]`, `.quant-lab-params`) is at least 24rem tall, and its second `input[type="range"]` ends within the panel's visible height (its padding box) with the panel unscrolled (rule 6d); after the line, pass or fail, it reports and does not gate (rule 6e) the preset row's bottom (the parent of the first `[data-preset]`) against the panel's visible height, the card's height and, at 1200x800, the stage's top |
| `stage-width` | Q073 | as `readouts-under-playback` | the stage's width equals the frame (the content box of `.quant-lab-grid`) less 360 px and `--quant-space-6`, within 1 px (rule 1) |
| `no-playback-readouts` | Q073 | both; LAB11 and LAB12 (`noPlayback` in `LABS`); 1200, 1280, 1440, 1920 | no playback bar is shown, and the card's top equals the stage's bottom plus its `margin-top` and its left and right edges the stage's, within 1 px (rules 4, 6b) |
| `explain-halves` | Q073 | as `readouts-under-playback` | with a half `(frame - --quant-space-6) / 2`, the left one at the frame's left edge and the right one at its right edge: What you see and Try this start at their halves' left edges, What you see and Theory end at the left half's right edge, Try this and Caveats at the frame's right edge, within 1 px; the sections are found by their headings' ids (rule 3) |
| `prose-measure` | Q073 | as `readouts-under-playback` | every visible `p`, `li`, `blockquote` and `dd` in `.quant-lab-prose` is at most 75 times the width of "0" in its computed font (measured on a canvas, as the `ch` unit is) plus 1 px wide (rule 3, DS-17) |

`n=100000&t=0` shows the widest progress label of n = 100 000 without computing a run: the
label's width depends on n only. The 160 px fallback is this script's floor for "the scrubber's
minimum"; the audit measured 16 px at 320 px.

The y-title checks find a chart as a `role="img"` wrapper that holds a vertical title (computed
`writing-mode: vertical-*`), take its largest visible SVG outside `aria-hidden` parts as the plot
and its `-translate-y-1/2` spans left of the plot as the y tick labels; the title's and the other
text's boxes are the client rects of their text nodes. The `ChartTitleWidths` entry (L, W2, W3) is
read from the title span's own `max-height`, which `ChartYTitle` renders in em,
`calc(L - clamp(0em, (L - 100%) * 1000, L - W2) - clamp(0em, (W2 - 100%) * 1000, W2 - W3))`
(spec Q-025, *Components* and Open questions 23): L is its first `<number>em`, W2 the
`<number>em` before the second `- 100%`, and W3 that W2 less the last `<number>em`. A shared
column's width (a `max()` of each chart's `LinesFor`) is not read, so every title is checked
against its own entry. A title with no such style (the in-flow title before Q-025, or a span
sized by `max-h-full`) fails with "no ChartTitleWidths entry".

The LAB01 scan covers the step between two and three lines, which rests on the width table rather
than on measurement in CSS: "Frequency (share of observations)" needs three lines at about
323-338 px (spec Q-025, Open questions 22), so a W2 too small shows as an overlap somewhere in the
range. The page is opened once and only the viewport width changes between steps.

## Running it

Once, in this folder: `npm ci` (needs network access; `node_modules/` is git-ignored).

1. Publish and start a Release build on Production, as `test/Quant/perf/README.md` (*Running
   it*, step 2) describes: `dotnet build src/Quant/Kmg.Lumini.Quant.Bff -c Release`,
   `dotnet publish src/Quant/Kmg.Lumini.Quant.Bff -c Release -o <dir>`, then
   `<dir>/Kmg.Lumini.Quant.Bff.exe --urls http://localhost:5099 --contentRoot <dir>` with
   `ASPNETCORE_ENVIRONMENT=Production`, and check that `<url>/css/app.css` returns 200.
2. In this folder:

   ```
   node check.mjs http://localhost:5099
   node check.mjs http://localhost:5099 --filter "^lab05.*@320/"
   ```

   `--filter <regex>` runs only the cases whose id (the line without `PASS`/`FAIL` and the
   finding) matches; `node check.mjs --list` prints every id. `--headed` uses a visible window.

A full run opens about 200 pages and takes several minutes; `--filter` narrows it, for example
`--filter " (frame-edges|no-dead-strip|explain-stacks-tight|share-at-panel-edge|formula-fits|l2-chevron-clear)$"` for
Q-027's cases only, or `--filter " (readouts-under-playback|playback-under-stage|panel-sliders-visible|stage-width|no-playback-readouts|explain-halves|prose-measure|no-dead-strip)$"`
for Q-073's (with the `no-dead-strip` it changed). It prints the commit it ran from (with a note when the working tree has
changes) and the Chrome version first, one line per case, and a summary line with the failed
findings last. It exits with 1 when a case failed or a page threw an error, and with 2 on a usage
or browser error.

## Results

The output goes into the spec that asked for the run (Q-025, Q-027: *Results*; Q-073: *Review*), with the commit;
nothing is committed here. On the base of Q-025 (`main` at 5231caaa) the F01, F03, F06, F07, F08
and F21 checks fail, which is what the script is for. Likewise on the base of Q-027 (`main` at
4f820f7b) the Q027 cases fail: `frame-edges` from 1280 px on every page and at 768 px on About
and Methodology (the header and footer content in a centred 1024 px box, each page its own
centred width), `no-dead-strip` on the labs (a strip of about 254 px
at 1280 between the explanation and Readouts), `share-at-panel-edge` (Share right after the
title), `formula-fits` on LAB04 and LAB05 and `l2-axis-ends` (now `axis-ends`; for example the log x axis ending at
2 000 with "1 000" its last label, at 91 %), while the Q-025 checks pass.
