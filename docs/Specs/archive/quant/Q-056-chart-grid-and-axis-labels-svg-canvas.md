# Q-056 - Chart grid and axis labels: SVG as the canvas

- **Status:** Implemented
- **Tier:** 1, with a Plan
- **Services:** Quant (Quant.Web: `Labs/ChartTickBands.cs`, a new `Labs/ChartDotGrid.razor`,
  `Styles/app.css`, every `Labs/Lab*/Lab*StageSvg.razor`, `wwwroot/js/lab-stage/kinds/distributions.js`,
  `core.js` comment only), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/status.md,
  docs/Architecture/quant/labs/lab07-monte-carlo.md

Tier 1: one frontend project, no contract, no persistence; it touches twelve labs' SVG stand-ins
through two shared pieces.

## Problem

Pre-existing hand-off mismatches between a stage's SVG stand-in (prerender, no-script, client
render before the canvas's first draw) and its canvas, from spec Q-047's review (`status.md`,
*Not yet implemented*):

1. **Grid.** Every `Lab*StageSvg.razor` draws 1 px `stroke-border` hairlines at the y ticks (LAB04,
   LAB09-LAB12 also at x), Compact included. The canvas draws DEC-41's dot grid (`core.js`
   `drawGrid`, `--quant-grid-style: dots`, `--quant-grid-major-alpha: 0`) on the plots whose kind
   calls `drawGrid` outside compact; LAB11's `local-volatility.js` and LAB05's families plot
   (`tests.js` `drawFamiliesPlot`) never call it, and compact canvases skip it except LAB01's
   (`distributions.js:59`, unguarded). So at the hand-off lines become dots on the lab pages and
   the home hero, lines vanish on LAB11, LAB05's families and eleven cards, and LAB01's card turns
   lines into dots. `status.md` names only LAB04/LAB07. The split came from spec Q-008
   (`lab-framework.md`: "the SVG prerender keeps plain grid lines"), not a product rule.
2. **Labels.** The SVG thins tick labels at the floors of `ChartTickBands.StageBands` (`ClassesFor`
   runs `visibleAt(band.MinRem)`): 15.625, 24, 32, 40, 48, then 49..63, so one decision holds for
   up to 8 rem. The canvas thins at its real plot width. LAB07's convergence x axis at the default
   N = 20 000 keeps "1 000" from a container of about 17 rem, so at 360 px the canvas shows it and
   the SVG does not.
3. **LAB07's small pair below 768 px.** Both views draw the y column at the shared `_smallChars`
   (`Lab07StageSvg.razor:755-756`), but `BuildConvergence` and `BuildSpread` thin with their own
   `_convergenceChars` / `_spreadChars`, so the SVG can keep labels that overlap at the drawn width
   (DEC-40).

## Outcome

At every hand-off - lab pages, the home hero, the catalogue cards - in both themes, the plot grid
does not change: the same dots at the same places with the same alpha, faded under the bars the
canvas fades, or no grid in either view. At any container width the SVG and the canvas part on a
tick label only within 1 rem of where the canvas changes its decision, except LAB07's small pair
from 768 px, where the SVG may hide a label early by rule 9's bound, never show one the canvas
hides.

## Out of scope

- The canvas, except rule 6: `drawGrid` and its `none` / `lines` branches stay; the SVG draws dots
  whatever `--quant-grid-style` says, so the token stays `dots`.
- Glow: canvas only. `ChartTickBands.Bands` and the two-argument `ClassesFor`: unchanged.
- Where two faded bars overlap, the canvas's even-odd outer clip leaves full-alpha dots in the
  overlap and the SVG does not; histogram bars sit side by side, so it is accepted.

## Contracts

None. No `*.Sdk` surface, endpoint or URL key changes.

## Domain

No aggregate or migration. The rules, all in Quant.Web:

### Dot grid

1. **Where.** A plot gets the dot grid when its canvas kind calls `drawGrid` for it outside compact:
   every plot of LAB01-LAB10 and LAB12 except LAB05's families plot; LAB01's in the home hero too.
   Task 1 lists them per lab. A Compact SVG, LAB11 and LAB05's families plot render none.
2. **Overlay.** `ChartDotGrid.razor` renders, as the first child of the plot's `relative` wrapper,
   `<div aria-hidden="true" data-dot-grid class="quant-dot-grid pointer-events-none absolute">`
   with `style` from `public static string ChartDotGrid.Style()`: `inset` of 0 widened by 0.75 px
   (`top:-0.75px; right:-0.75px; bottom:0.75px; left:0.75px`), so dots on the axes are left out and
   edge dots stay whole, as `drawGrid`'s loops from `plot.x + step` and `bottom - step`. Every plot
   `<svg>` with a grid has a viewBox that is exactly its plot; task 1 checks this, and a plot that
   is not gets a rule here before its task. LAB01's plot `<svg>` gets the wrapper
   `<div class="relative col-start-3 row-start-1">`, as LAB02's and LAB03's have.
3. **CSS.** `.quant-dot-grid` in `Styles/app.css`, beside the grid tokens: 1.5 px squares in
   `--quant-text` every `--quant-grid-step` from the box's bottom-left corner (`conic-gradient`,
   `background-size`, `background-position`), at `opacity: var(--quant-grid-alpha)`. No script and
   no `<style>` element (CSP: `style-src 'self'`, inline `style` attributes allowed).
4. **Order.** The plot's `<svg>` is positioned (`relative`) after the overlay, so the grid paints
   under the data and the axes, as the canvas draws the grid first.
5. **Hairlines.** Every `Lab*StageSvg.razor` drops its `stroke-border` tick hairlines, x and y,
   Compact included; in a fragment shared by Compact and the full chart the loop goes, and the
   overlay and fade render only outside Compact. Axis lines, tick marks, labels, LAB01's strip
   baseline and LAB07's square frame stay.
6. **Cards.** `distributions.js` calls `drawGrid` only when not `compact`, as `tests.js:310`.
7. **Fade.** In a plot whose canvas kind passes rects to `drawGrid` (distributions, means, tests,
   walks, brownian, hedge, monte-carlo, monte-carlo-pricing), one `<path data-grid-fade d=...>`
   from `public static string ChartDotGrid.FadePath(IEnumerable<(double X, double Y, double Width,
   double Height)> rects)` - viewBox units, invariant, two decimals as the labs' `F`, one closed
   same-winding subpath per rect, so overlaps union under nonzero - over exactly those rects. It is
   the first data fill of the plot (inside the bars' clip group as its first child if the bars are
   clipped), before regions, bands and bars, as the canvas paints grid, then regions, then bars. It
   is `fill-surface` (the stage box's and the hero's `bg-surface`) at `fill-opacity: calc(1 -
   var(--quant-grid-under-data-alpha) / var(--quant-grid-alpha))`, so a dot under it ends at the
   under-data alpha, as the canvas's `min(gridAlpha, under)`. No rects, no element.
8. **Comments.** The ones that say the SVG keeps hairlines (`core.js` above `drawGrid`, `app.css`
   above `--quant-grid-style`) state rules 1 and 5.

### Tick bands

9. **LAB07.** `BuildConvergence` and `BuildSpread` thin x and y with
   `Lab01ChartModel.PlotWidthRem(containerRem, SmallLabelChars(model))`, the column both views draw
   below 768 px; `_convergenceChars` / `_spreadChars` stay the `md:` column widths. From 768 px a
   plot whose own column is narrower hides a label up to (`SmallLabelChars` - own) x `CharRem`
   early, never late, never overlapping (DEC-40). Convergence y labels are one character, so the
   bound falls on the convergence plot only.
10. **Bands.** `ChartTickBands.StageBands` is `FloorRem`, then one band per rem from 16 to 63,
    each built as the 49..63 rows (`new(16, Show: "@min-[16rem]:inline", Hide:
    "@min-[16rem]:hidden")`); every `Bands` entry stays, in order. Its summary says so.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- ChartDotGrid.FadePath_NoRects_Empty                                    (rule 7)
- ChartDotGrid.FadePath_TwoRects_OneClosedSubpathEach                    (rule 7)
- ChartDotGrid.FadePath_Rects_SameWinding                                (rule 7)
- ChartDotGrid.FadePath_Values_InvariantTwoDecimals                      (rule 7)
- ChartDotGrid.Style_InsetsWidenedByHalfDot                              (rule 2)
- ChartTickBands.StageBands_ExtendBandsToWidestStageInSteps              (rule 10, rewritten: floor first, every Bands entry in order, every step after the floor <= 1 rem, last 63)
- Lab07StageSvg.SmallLabelChars_ConvergenceNeverWider_SpreadSetsSharedColumn (rule 9)
- Lab07StageSvg.ConvergenceAxis_SpreadLabelsWider_ThinsAtSharedColumn    (rule 9)
- Lab07StageSvg.SpreadAxis_ConvergenceLabelsWider_ThinsAtSharedColumn    (rule 9)

Kmg.Lumini.Quant.Bff.IntegrationTests (QuantBffHostTests.DotGrid.cs)
- Get_LabStage_GriddedPlotsHaveOneDotGrid       (rules 1, 2, 4; theory: the twelve lab URLs at default, LAB10 at ?tab=price, monte-carlo, hedging)
- Get_LabStage_UngriddedPlotsHaveNone           (rule 1; LAB11, LAB05's families plot)
- Get_LabStage_NoTickHairlines                  (rule 5; no `line.stroke-border` inside a plot `<svg>`)
- Get_LabStage_BarPlotsHaveOneFadeSubpathPerBar (rule 7; the bar labs at a state with bars, reusing the queries of QuantBffHostTests.Lab05.cs and .AxisBands.cs; bars are `rect[data-bar]`, `rect[data-time-bar]`)
- Get_Home_HeroHasDotGridAndFade                (rules 1, 7)
- Get_Labs_CardsHaveNoGrid                      (rules 1, 5; no `[data-dot-grid]`, no tick hairline, on all twelve cards)
Kmg.Lumini.Quant.Bff.IntegrationTests (QuantBffHostTests.Lab07.cs)
- Get_Lab07_ConvergenceThousandShownBelow20Rem  (rules 10, 9; default, N = 20 000: "1 000" carries `hidden` and `@min-[Nrem]:inline`, 16 <= N <= 19 - the shared column of rule 9, which the canvas also draws below 768 px, moves it from about 17 to 19 rem)
```

Rules 3, 6 and 8 have no unit test (CSS, a JS guard, comments). `test/Quant/ui-check/check.mjs`
gains `Q056 dot-grid` with its row in `test/Quant/ui-check/README.md`: at 360, 768 and 1280 px,
default state, each overlay box plus 0.75 px lands on its SVG plot's bottom-left within 0.5 px.
Parity with the canvas is the existing `handoff-height` check plus a browser look at the hand-off
in both themes on every lab, the hero and a card, a manual check of `/implement`'s review.

## Architecture docs at merge

- `quant/lab-framework.md`: the grid sentence ("the SVG prerender keeps plain grid lines") becomes
  rules 1, 2, 5 and 7; the tick-band paragraph says one band per rem from 16 to 63.
- `quant/labs/lab07-monte-carlo.md`: the small pair thins at the shared column (rule 9's bound).
- `quant/status.md`: the grid item and the LAB07 360 px item leave *Not yet implemented*.
- Other lab files under `quant/labs/` only where they describe SVG grid lines.

Final review: no code, UI or UX reviewer - review=none (owner's default). `security-reviewer` ran (the range changes browser JavaScript): PASS, no findings. Wave 1 gate: tasks 1 and 2 together moved LAB07's "1 000" to the 19rem band (rule 9's shared column); the acceptance was corrected in a spec commit and the test fixed (f75f181a). Browser check (local AppHost, Chrome, LAB03 at 1536 px, light): the SVG shows the dot grid, and the canvas dots sit at the overlay's predicted centres within 0.5 px. The ui-check `Q056 dot-grid` case was not run.

## Open questions

- Which grid style do both views draw? DEC-41's dot grid in the SVG too, no tick hairlines -
  decided by product-owner (DEC-41 is Decided; the hairlines were Q-008's implementation choice).
- Scope? Every plot as its canvas: lab pages and the hero; no grid on LAB11, LAB05's families and
  the cards, LAB01's compact canvas stopping its grid - decided by product-owner (DEC-432,
  amended after review: a hand-off with no change, and 11 of 12 cards already draw none).
- Cause and fix of LAB07's "1 000" at 360 px? Band coarseness, not `CharRem` - decided by
  tech-lead; after review, every rem 16..63, since 16..23 alone leaves 8 rem steps to 48.
- LAB07 small pair's thinning column? `SmallLabelChars`, with the Outcome's bounded carve-out -
  decided by tech-lead (own columns overlap below 768 px; viewport-split classes need a second
  literal table).
- SVG grid mechanism? An HTML overlay with a CSS background and an exact fade backing, since a
  `<pattern>` in an 800-wide scaled viewBox cannot hold 24 CSS px without script - default
  proposed by tech-lead.

## Plan

1. The shared pieces and LAB07's thinning (tasks 1 and 2, in parallel): `ChartDotGrid` with its
   CSS, the per-rem `StageBands`, the `distributions.js` compact guard and the comments; LAB07's
   shared-column thinning in `Lab07StageSvg`. Nothing renders the overlay yet, so every page
   builds unchanged; the bands change label classes only.
2. The twelve stand-ins (task 3): each `Lab*StageSvg.razor` drops its hairlines and, where rule 1
   says, renders the overlay and the fade, with the host tests over all of them. One task, since
   the host theory spans every lab and the edits repeat one pattern.

The ui-check run and the browser look at the hand-offs
belong to the review round; the check's script and README row land in task 3.

## Tasks

Wave 1: 1, 2 - Wave 2: 3

- [x] 1. Shared pieces: `Labs/ChartDotGrid.razor` (`Style`, `FadePath`; rules 2, 7),
  `.quant-dot-grid` in `Styles/app.css` (rule 3), `ChartTickBands.StageBands` floor plus every
  rem 16..63 with its summary (rule 10), `distributions.js` `drawGrid` only when not `compact`
  (rule 6), the `core.js` and `app.css` comments (rule 8). Tests: the five `ChartDotGrid.*`, the
  rewritten `StageBands_ExtendBandsToWidestStageInSteps`, `Get_Lab07_ConvergenceThousandShownBelow20Rem`.
  Depends on: none
- [x] 2. `Lab07StageSvg.razor`: the convergence and spread axes thin at `SmallLabelChars(model)`
  through public static axis builders the tests call (rule 9). Tests: the three `Lab07StageSvg.*`.
  Depends on: none
- [x] 3. Every `Lab*StageSvg.razor` (LAB01-LAB12): tick hairlines gone, Compact included (rule 5);
  on the plots of rule 1 the `relative` wrapper (LAB01's new), `ChartDotGrid` first and the plot
  `<svg>` `relative` (rules 2, 4); the fade path on the rule 7 plots as their first data fill.
  `QuantBffHostTests.DotGrid.cs` and `Q056 dot-grid` in `test/Quant/ui-check/check.mjs` with its
  `README.md` row. Tests: the six `QuantBffHostTests.DotGrid` names. Depends on: 1, 2

## Review

Spec review (spec-reviewer SR-1..SR-8, tech-lead D1-D12), all accepted and folded in: plots
without a canvas grid (SR-1, D2), the band steps 24-48 (D1, SR-5), cards' live canvas (D3), fade
order (D4), LAB01's wrapper and the plot-rect claim (SR-2, D5, D6), Compact-shared fragments (D7),
named members (SR-3, SR-4, D8, D9), explicit URLs, states and selectors (SR-6, SR-7, D10, D11),
the 0.5 px check's subject and README row (D12), the stage background (SR-8).
