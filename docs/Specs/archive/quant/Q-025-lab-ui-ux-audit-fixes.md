# Q-025 - LAB01-LAB05 UI and UX audit fixes

- **Status:** Implemented
- **Tier:** 1
- **Services:** Quant (Quant.Web: the shared lab components, `Styles/app.css`, `Text/`, the stage
  module `wwwroot/js/lab-stage.js`, the LAB02-LAB05 stages and readouts; Quant.Bff only through the
  prerendered pages it hosts)
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: a change inside one zone (the Quant frontend) that fixes the presentation and accessibility
of pages already shipped. It adds no public path, no SDK contract, no engine version, no
persistence and no deployment change; it needs more than one commit, so it keeps `Plan`.

The source is the read-only audit of 2026-10-20: `ui-reviewer` and `ux-reviewer`
(`.claude/review-protocol.md`) on each of LAB01-LAB05, run against a Release build of `main` at
0287b858. Each finding carries its reviewer's screenshot or DOM measurement; the main agent
reproduced seven of the majors (F01, F06, F07, F08, F16, F21, F22) in the running app or from the
screenshots. Tier 1 is confirmed by tech-lead, with the condition that a task needing a change to
the CSP (`BuildingBlocks.Bff` `ContentSecurityPolicy`), `StageLayout.Version` or a packed layout
table, or a Quant.Bff hosting file raises the spec to Tier 2. Decisions of this spec are
DEC-181..DEC-191.

## Problem

The labs meet their specs' unit and host tests, but the audit found 24 problems in what a visitor
sees and operates, 13 of them major. The ids below are this spec's; the audit's own ids are in
brackets.

**Shared (every lab, or several)**

| Id | Sev. | Where | Problem |
|---|---|---|---|
| F01 | major | `Styles/app.css` (`.quant-lab-grid` `padding-bottom: 12rem`, `.quant-lab-dock`, below 768 px) | The pinned dock (playback bar and sheet handle, about 227 px at 390 px) is taller than the 12rem the grid reserves, and the footer sits outside the grid: the footer is never visible and focused controls (Try this, footer links) are fully covered (WCAG 2.4.11). [LAB01 UX-1] |
| F02 | major | `Labs/LabTryThis.razor`, each `LabNNLab.razor` Try this handler | A Try this click changes the stage, panel and playback bar, which are all scrolled off screen; focus stays on the button and nothing in view changes. [LAB01 UX-2] |
| F03 | major | the `Name(...)` fragment in `Lab01Readouts.razor` .. `Lab05Readouts.razor` | A readout name's explanation is a `role="tooltip"` span shown only by `group-hover`; the name is not focusable and nothing references the tooltip, so keyboard, touch and screen-reader users never get it (WCAG 2.1.1, 1.3.1, 1.4.13; UX-42 asks hover *or focus*). [LAB01 UX-3] |
| F04 | major | `Labs/LabSlider.razor` (`Cue()`, `CueMs = 1500`, the cue `<p>`) | The boundary cue that says why a slider stopped is a plain `<p>`, not a live region and not referenced by the range input, and it disappears after 1.5 s. On LAB03 (n × R ≤ 2 000 000) and LAB05 it is the only explanation of a stop. (WCAG 4.1.3, UX-15) [LAB01 UX-6, LAB03 UX-1] |
| F05 | major | `LabSlider.razor` range input, `LabPlaybackBar.razor` scrubber (`accent-empirical`) | The range track is drawn by the browser, not from `control-boundary`: in light theme its edge is about 2.1:1 against DEC-38's 3:1. [LAB01 UI-1] |
| F06 | major | `LabPlaybackBar.razor` (scrubber and `<output>` in one row) | Below 768 px a long progress text squeezes the scrubber: 16 px wide at 320 px with n = 100 000, unusable, and its width jumps while k grows. [LAB01 UI-2] |
| F07 | major | `Text/Formulas.cs` output, `math` rule in `Styles/app.css` | MathML script levels shrink with no floor: the exponent of the Normal density is 9.6 px and its inner square 6.8 px, against "no text below 0.75rem" (DEC-41). [LAB01 UI-3] |
| F08 | major | `Lab02/Lab02StageSvg.razor` and `Lab03/Lab03StageSvg.razor` (the rotated y title in grid column 1) | In the prerender and no-script view below about 560 px, the rotated y title is taller than the plot and sets the grid row's height; the y labels, placed in % of the row, no longer match the plot ("0.05" sits under the x axis) and the x tick row floats below a gap. [LAB02 UI-1, LAB03 UI-1] |
| F09 | minor | `LabSession.ApplyTypedValue`, `Lab01Session.ApplyTypedValue` | Text that does not parse ("1,5", "abc", empty) is refused with the range message ("μ must be between −10 and 10."), which is wrong for 1,5. [LAB01 UX-4] |
| F10 | minor | `Labs/LabNotices.razor` `DismissAsync` | Dismissing the last link notice sets no focus target; focus falls to `<body>` (WCAG 2.4.3). [LAB01 UX-5] |
| F11 | minor | `Formatting/NumberFormat.cs` output in Manrope text | The group separator U+202F is 0.1em wide in Manrope, so "5 000" in sans text (summaries, tooltips, messages) reads "5000". [LAB01 UI-4] |
| F12 | minor | `Lab02StageLegend.razor`, `Lab04StageLegend.razor` band swatch `bg-theory/15` | The band swatch uses a raw alpha 0.15 instead of the band's token `--quant-band-fill-alpha` (0.12 light, 0.14 dark), so it does not match the band it names (DS-04). [LAB02 UI-4] |

**LAB02**

| Id | Sev. | Where | Problem |
|---|---|---|---|
| F13 | major | `lab-stage.js` `drawPlotText` | The Error chart's message is one unwrapped line: at phone widths it runs over the y labels and title and is cut at the canvas edge ("…on a log s"); the SVG wraps it, so it also changes at the hand-off. [LAB02 UI-2] |
| F14 | major | `lab-stage.js` `OthersAlpha = 0.45`, `Lab02StageSvg.razor`, `Lab02StageLegend.razor` | The other sequences, empirical at alpha 0.45, are 1.76:1 (light) and 2.97:1 (dark) against the stage, below A11Y-01's 3:1 for data colours; in light no reduced alpha reaches 3:1, so DEC-51 and A11Y-01 cannot both hold. [LAB02 UI-3] |
| F15 | minor | `Labs/Lab02Stage.razor` canvas `aria-label` | The live canvas, which draws both charts, is named only "Running means of the sequences"; the Error chart's name leaves the accessibility tree when the island goes live. [LAB02 UX-1] |
| F16 | minor | `Lab02Readouts.razor`, `Lab02Text.InsideBandTarget` | Under Cauchy the theory cell still shows "≈ 0.95" beside "Inside the band —", though the page says there is no band. [LAB02 UX-2] |

**LAB03**

| Id | Sev. | Where | Problem |
|---|---|---|---|
| F17 | minor | `Lab03Readouts.razor` range counts, `Lab03Text` caveat | The caveat speaks of "◂ below" and "above ▸", but LAB03's readouts say plain "Below range" / "Above range" (LAB01 adds the arrows). [LAB03 UX-2] |

**LAB04**

| Id | Sev. | Where | Problem |
|---|---|---|---|
| F18 | minor | `Lab04Panel.razor` (`data-method-helper`), `LabSegmented.razor` | The Method helper line is not tied to the radio group (`aria-labelledby` only), so a screen reader never reads what t and z do. [LAB04 UX-1] |
| F19 | minor | `lab-stage.js` `drawBiasPlot` | The bias plot's end labels "s²ₙ₋₁" and "s²ₙ" are drawn in `empirical`: 3.78:1 on white in light theme, below 4.5:1 for 0.8rem text; the SVG uses `text-muted`. [LAB04 UI-1] |
| F20 | minor | `lab-stage.js` `drawEndLabels` | End labels have no knock-out: a label spread off its line is struck through by the other lines (default run, `s²ₙ₋₁`). [LAB04 UI-2] |

**LAB05**

| Id | Sev. | Where | Problem |
|---|---|---|---|
| F21 | major | `Lab05/Lab05StageSvg.razor` (`data-family-caption`, `absolute whitespace-nowrap`) | The families caption does not wrap: in the prerender the page scrolls sideways at phone widths in the default state (scrollWidth 432 at 360 px; 862 at 768 px with `reps=5`), against DEC-43 / A11Y-07. [LAB05 UI-1] |
| F22 | major | `lab-stage.js` `drawFamiliesPlot`, `measureTests` | Live, the same caption is one `fillText` line in one reserved row: cut at the canvas edge on phones ("…the first complete"), and for R < m on desktop too. [LAB05 UI-2] |
| F23 | major | `lab-stage.js` `drawFamiliesPlot`, `Lab05StageSvg.razor` share bar, `Lab05StageLegend.razor` | The share bar's fill is empirical at 0.55 alpha with no edge (2.00:1 in light) and its [0, 1] track is the decorative `border` (about 1.2:1 in both themes), so the data mark and its scale fail A11Y-01. [LAB05 UI-3] |
| F24 | minor | `lab-stage.js` `drawPowerPlot`, `Lab05StageSvg.razor` power chevron | With μ left of the power axis the "‹" chevron is drawn into the y-label gutter over the label "1". [LAB05 UI-4] |

## Outcome

An observer with a browser and the ui-check script (*Contracts*, `test/Quant/ui-check/`) can check:

1. On every lab page below 768 px the footer scrolls fully into view above the pinned dock, and
   every element that takes keyboard focus ends above the dock's top (F01).
2. A Try this click brings the stage into view when it is not fully visible, keeps focus on the
   button, and says "Set up: <title>." once through the live region, followed by the readouts'
   usual announcement (F02).
3. Every readout name and every "—" explains itself on hover, on keyboard focus and on tap, and
   Escape hides the explanation while focus stays (F03).
4. A slider stopped by a constraint keeps its reason visible until that slider or a coupled
   parameter changes; the range input names it in `aria-describedby`, and a screen reader hears
   it once per stop (F04).
5. Range tracks and thumbs reach 3:1 through `control-boundary` in both themes; the scrubber is
   never narrower than its minimum and keeps its width while k grows (F05, F06).
6. No text inside a formula computes below 12 px (0.75rem) (F07).
7. In every lab's prerender and no-script view at 320 and 360 px the y labels line up with the
   plot and the y title overlaps no other text (F08).
8. A comma decimal and other unparseable text get their own messages; dismissing the last link
   notice leaves focus on the lab's heading (F09, F10).
9. Grouped numbers in sans text show a visible gap (U+00A0); mono text keeps U+202F (F11).
10. LAB02-LAB05's findings F12-F24 are fixed as *Domain* states them, and no lab page scrolls
    sideways at 320, 360 or 768 px in any state the ui-check visits (F21).

## Out of scope

- Performance: the DEC-68 / DEC-180 residuals stay accepted. The range styling must not add
  per-input cost; that is checked (manual check 3), not optimised.
- LAB06 and LAB07 (Q-022, Q-024, merged before this change). Shared fixes reach them as they are:
  the dock, the slider cue and `.quant-range`, the playback row, the formula floor, the typed-value
  messages (F09), `LabNotices` focus (F10), `drawPlotText` wrapping, and Try this feedback (F02,
  added to `Lab06Lab`/`Lab07Lab`). The shared changes are guarded so their own charts stay exactly
  as merged: `drawPlotAxes` keeps today's one-line centred y title for a string `yTitle`; LAB06's
  walks keep alpha 0.45 (`WalksOthersAlpha`); LAB07 passes one caption height to
  `measureSmallPair` for both sides. Adopting `LabTip`, `ChartYTitle`/`drawYTitle` (DEC-190), the
  band-alpha swatches (F12), the others-paths contrast (F14 / A11Y-01), `plainProse`/
  `NumberFormat.Prose` (F11), run-independent caption rows (DEC-55's rule) and ui-check pages in
  LAB06/LAB07 is spec Q-026 ("LAB06 and LAB07 audit alignment", Tier 1, not yet written). Until
  Q-026 merges, LAB06/07 do not yet wrap or shift long y titles as DEC-190 requires; each of their
  views stays consistent with the other.
- LAB07's caption rows grow when the current k's caption wraps further (`rowOf`, `lab-stage.js`
  ~4271, Q-024 UI-1). This departs from DEC-55's rule as F22 applies it. It is logged and fixed in
  Q-026 (rows sized from the reachable templates, with sizer spans in `Lab07StageSvg`).
- Real screen readers, and Firefox or Safari where none is available: the manual checks record
  what was not run, as `08-Testing-Strategy.md` allows.
- Platform.Web: the audit covered Quant only.
- The engine, the URL format, `StageLayout.Version` and the packed layout tables, the CSP and
  Quant.Bff hosting (the Tier 2 condition above).

## Contracts

No SDK contract, endpoint or public path changes. Inside Quant.Web this spec adds:

### Stage module (`wwwroot/js/lab-stage.js`) and `LabStageInterop`

- No new wrap function: the existing module-private `wrapCaption(context, text, maxWidth) ->
  string[]` (`lab-stage.js` ~4330, Q-024 UI-1) breaks only at U+0020 (never at U+202F or U+00A0,
  so a number stays whole), gives a word wider than `maxWidth` a line of its own, unbroken, and
  returns [] for empty text. It is the wrap used by `drawPlotText`, `yTitleLines` and the families
  caption (decided by tech-lead).
- `revealStage(stageId)`, exported and imported as
  `[JSImport("revealStage", ModuleName)] public static partial void RevealStage(int stageId)` in
  `LabStageInterop`. If the stage box (`[data-lab-stage]`) is fully in view - top >= 12 px and
  bottom <= `innerHeight` minus `--quant-dock-height` (0 when unset) - it does nothing. Otherwise
  it scrolls so the box's top lands 12 px (the control spacing token, DEC-41) below the viewport
  top, clamped to the scroll range: instantly under reduced motion or when `tokens.uiMs` is 0,
  else a requestAnimationFrame tween over `tokens.uiMs` with an ease-out cubic, cancelled by
  `wheel`, `touchstart` or `keydown`. It never touches focus (DEC-181; mechanism decided by
  tech-lead).
- `--quant-dock-height`: `start()` finds
  `stage.box.closest(".quant-lab-grid")?.querySelector(":scope > .quant-lab-dock")`; when there is
  one, a single ResizeObserver per page writes the dock's border-box block size in px to
  `document.documentElement.style`; `stop()` of that grid's last stage disconnects it and removes
  the property. Previews and home cards have no dock and do nothing (decided by tech-lead).
- The tooltip Escape listener: a `document` `keydown` listener, separate from the stage keys and
  not gated on them. On Escape: if `document.activeElement.closest("[data-tip]")` is a trigger, it
  sets `data-tip-dismissed` on it and calls `preventDefault()`; otherwise, only when no
  `:popover-open` element exists, it sets `data-tip-dismissed` on the last `[data-tip]:hover`
  without calling `preventDefault()`; otherwise it does nothing, so the sheet, popovers and other
  Escape uses are untouched. `focusout` and a capture-phase `pointerleave` remove
  `data-tip-dismissed` from the `[data-tip]` element left. In the prerender and without script
  Escape does nothing, because the module is not loaded (decided by tech-lead, review).
- `focusHeading()`, exported and imported as
  `[JSImport("focusHeading", ModuleName)] public static partial void FocusHeading()` in
  `LabStageInterop`: finds the page's `.quant-lab-title` h1, sets `tabindex="-1"` when it has none
  (the markup has none; `FocusOnNavigate` adds it only after it runs), and focuses it. The module
  header's export list is updated (review).
- `drawYTitle(context, metrics, plot, lines, left, alpha)` (new) replaces the y-title drawing in
  `drawPlotAxes` (with its `yTitleX` override, used by `drawBiasPlot` and `drawPowerPlot` and also
  by LAB06's positions and time plots and LAB07's spread plot, folded into `left` for the array
  form) and LAB01's own block in `drawLab01Frame`: B is the widest line;
  `top = max(plot.y, plot.y + plot.h/2 - B/2)`; line i is drawn rotated -90 degrees at
  `left + titleLine * (i + 0.5)`, the first line leftmost (DEC-190). `drawPlotAxes` takes `yTitle`
  as either `string[]` (lines; drawn by `drawYTitle`, LAB01-05) or `string` (drawn exactly as
  today: one line rotated -90 degrees, centred at `yTitleX ?? titleLine / 2`,
  `plot.y + plot.h / 2`, by the module-private `drawYTitleOneLine`). The string form and `yTitleX`
  stay only for LAB06/07's six calls, which are unchanged (`lab-stage.js` ~3890, 4070, 4166, 4429,
  4664, 4745). Q-026 removes them.
- `yTitleLines(context, text, fonts, span)` (new): one line when `measureText(text) <= span`,
  else `wrapCaption(context, text, span)` capped at three lines (DEC-190 as amended by task 1). Every LAB01-05 measure function
  that reserves `titleLine` (`measure`, `measureIntervals`, `measureSmallPair`, `measureTests`)
  reserves `titleLine * lines`: it lays the plot out with a one-line gutter, takes S1 = plot
  height + `XLabelGapRem·rem` + tick row, and when L > S1 takes a two-line gutter, lays the plot
  out again and wraps at the new S2; when `wrapCaption(context, text, S2)` gives more than two lines
  it takes a three-line gutter likewise and wraps at S3 (the canvas's equivalent of W2 > S2). The lines are kept on the metrics per chart; shared gutters
  take the larger line count, as in the SVG (decided by tech-lead). `measureWalks` (~3782) and
  `measureMonteCarlo` (~4247) also reserve `titleLine`; they keep one line (the string form
  above).
- `drawPlotText(context, metrics, rect, lines, alpha)`: its third argument becomes any rect
  `{x, y, w, h}`; each line is wrapped with `wrapCaption` to `rect.w - 2·TagPadXRem·rem`; the solid
  `tokens.surface` backing is sized to the widest wrapped line and the line count and centred in
  the rect; text stays at `tokens.captionRem`; the backing may run past the rect over axes,
  ticks and title, nothing is clipped, and the canvas height is untouched. Callers other than
  LAB02's Error chart keep passing their plot and gain wrapping only (decided by tech-lead).
- `plainProse(value)`: `plain()`'s grouping with U+00A0, used only where a number is substituted
  into a sans caption; tick labels keep `plain()`.
- `OthersAlpha` is replaced by `tokens.othersAlpha` (read in `readTokens()` from
  `--quant-others-alpha`, falling back to 0.45 when absent, per the module's token convention)
  for LAB02. LAB06's `strokeWalks` uses a module constant `WalksOthersAlpha = 0.45` (DEC-51,
  unchanged until Q-026). The comments that name `OthersAlpha` follow.

### Styles (`Styles/app.css`)

- `.quant-range` in `@layer components`, used by the `LabSlider` range input and the
  `LabPlaybackBar` scrubber in place of `accent-empirical`: `appearance: none`, a transparent
  background, a block size of at least 24 px; `::-webkit-slider-runnable-track` and
  `::-moz-range-track` with a 1px `--quant-control-boundary` edge and `--quant-radius-chip`;
  `::-webkit-slider-thumb` and `::-moz-range-thumb` in `empirical` with a `--quant-control-boundary`
  boundary; the filled part as a track background
  `linear-gradient(to right, var(--quant-empirical) var(--quant-range-fill), <track colour> 0)` on
  WebKit/Blink and `::-moz-range-progress` on Firefox; a `:focus-visible` ring in
  `--quant-theory`; `:disabled` at opacity 0.6; and
  `@media (forced-colors: active) { .quant-range { appearance: auto; } }`. `--quant-range-fill` is
  rendered inline by Blazor as `(value - min) / (max - min) · 100%` in invariant format (0 when
  min == max), never written by the stage module, because the scrubber also moves without input
  events (decided by tech-lead).
- Below 768 px the reserved space goes after the footer, which is a sibling of `<main>`
  (`MainLayout.razor`), not inside the grid:
  `:root[data-motion]:has(.quant-lab-dock) body { padding-bottom: calc(var(--quant-dock-height, F)
  + var(--quant-space-4)); }` and
  `:root[data-motion]:has(.quant-lab-dock) { scroll-padding-bottom: var(--quant-dock-height, F); }`;
  the grid's `padding-bottom: 12rem` is removed. F is the closed dock's height at 320 px in rem,
  rounded up, measured by the task; it covers the time before the island starts, when the dock is
  already pinned. The observer reports the whole dock in every sheet state, so with the sheet half
  or fully open the reserved space grows with it; that is intended - what the open sheet covers
  can still be scrolled above it (review).
- The MathML script floor in `@layer base`: `font-size: max(0.75rem, 0.71em)` on exactly the
  positions where MathML Core's UA stylesheet raises `math-depth` - the non-first children of
  `msub`, `msup`, `msubsup`, `munderover`, and of `mover` without `accent="true"`; `mfrac` parts
  only where they are compact (`math:not([display="block" i]) mfrac > *`, and an `mfrac` nested in
  a script or another `mfrac`). The task takes the exact selectors from the MathML Core UA
  stylesheet and the elements `Text/Formulas.cs` emits. Rejected:
  `math * { font-size: max(0.75rem, 1em) }`, which removes all script shrinking because `1em` is
  the parent's size (decided by tech-lead).
- `--quant-others-alpha`: 1 in light; in dark the lowest of 0.5, 0.55, 0.6 and 0.7 that
  `TokenContrastTests` shows at 3:1 or more over the stage and over the band fill (DEC-184);
  defined in all three theme blocks, as `--quant-band-fill-alpha` is.
- Unitless alpha tokens cannot go through Tailwind's opacity modifier (`bg-theory/(--x)` compiles
  to an invalid `color-mix` percentage). SVG marks use the existing arbitrary-property pattern -
  `[fill-opacity:var(--quant-band-fill-alpha)]`, `[stroke-opacity:var(--quant-others-alpha)]`;
  HTML legend swatches use an arbitrary value with `calc(var(--…) * 100%)` inside `color-mix`, or
  an inner element with `opacity: var(--…)`. The swatches are `Lab02StageLegend.razor` (band and
  others) and `Lab04StageLegend.razor` (band) (review).
- The `--quant-range-fill` gradient stop sits at value % of the track, so it drifts from the thumb's
  centre by up to half a thumb width near the ends; accepted (review).

### Components

- `Labs/ChartYTitle.razor` (new), implementing DEC-190 in the SVG prerender and no-script view.
  Terms: P is the plot's height, S is P plus the x-tick row (1.5rem in both views), L is the
  title's one-line length at `text-label`. Parameters: `Text`; `Placement`, a literal class string
  spanning the plot row and the x-tick row (for example `"col-start-1 row-start-2 row-span-2"`, so
  Tailwind's scanner sees it); `Lines`, a CSS length expression for the column's width. Markup:
  `<div class="relative {Placement} text-label" style="width:{Lines}">` holding
  `<div class="absolute inset-0 flex flex-col items-center justify-center-safe">` with the title
  `<span style="max-height:{Extent}" class="shrink-0 rotate-180 [writing-mode:vertical-rl] text-center
  text-text">` and a 1.5rem `aria-hidden` spacer standing for the tick row. The title and spacer
  centre together in S, so the title's centre is the plot's centre; when L > P the group
  overflows and `safe` alignment falls back to the start, so the title's top meets the plot's
  top and it runs down into the tick row, never upward; when L > S the vertical text wraps by
  itself at a word break, because the box's height is definite. Being absolute, it never sizes a
  row (F08). L is the title's one-line width and W2 the longer line of its best two-line break at a space (W2 =
  L for a single word); both are measured once at text-label, rounded up to 0.05em, and held in
  `ChartTitleWidths` as a `ChartTitleWidth(OneLineEm, TwoLineEm, ThreeLineEm)` - W_k the longer line of
  the best k-line break at spaces (W3 = W2 for titles of fewer than three words; L >= W2 >= W3 > 0).
  The span is B wide: `Extent = ChartYTitle.ExtentFor(width)` = `calc(Lem - clamp(0em, (Lem - 100%) *
  1000, (L-W2)em) - clamp(0em, (W2em - 100%) * 1000, (W2-W3)em))`, B the widest line of the
  fewest-line break that fits S (L, W2 or W3, from 100%), so the group's centring and safe fallback
  place a wrapped title exactly; charts sharing a column take `ChartYTitle.Widest` over each chart's
  `LinesFor` (a CSS max()), and LAB04's `min-h-[250px]` stack passes `minPlotRem` (tech-lead, task 12
  finding). The column is one line when
  L <= S1, two when L > S1 and W2 <= S2, three otherwise: `Lines` is `calc(clamp(1lh, 1lh + (L -
  S1) * 1000, 2lh) + clamp(0lh, min(L - S1, W2 - S2) * 1000, 1lh))` (S2 the span at the two-line
  column; a new or changed y title is measured again, both values; tech-lead, task 1 finding),
  with `S1 = (100cqw - 1lh - 1rem - Y) * H/800 + 1.5rem` (Y the y-label column, H/800 the plot's
  viewBox ratio, 1rem the two column gaps) inside the chart wrapper's `@container` (the task adds
  `@container` to LAB01's wrapper if it lacks it). L comes from `Text/ChartTitleWidths` (new): each
  y-title string with its one-line width in em at Manrope 0.875rem, measured once in the browser
  and rounded up to 0.05em, so it widens slightly early, never late. Charts that share a y-label
  column today (LAB02's and LAB03's two charts, LAB04's and LAB05's narrow small charts) take the
  larger L. It replaces the rotated in-flow span at all seven call sites, ten rendered frames:
  `Lab01StageSvg.razor` (1), `Lab02StageSvg.razor` (the `Chart` fragment, 2), `Lab03StageSvg.razor`
  (the `Chart` fragment, 2), `Lab04StageSvg.razor` (`StackChart` and `SmallChart` twice, 3) and
  `Lab05StageSvg.razor` (`TestsChart` and `PowerChart`, 2). `Lab01ChartModel.TitleLineRem`
  (1.225rem = 1lh at `text-label`) stays the one-line value: LAB05's families column-1 sizer takes
  the power title's `Lines` expression in the narrow layout and keeps `TitleLineRem` from 768 px;
  legend insets (`PlotInsetRem`) keep the one-line value, and a legend about 1.2rem left of a
  plot widened by a two-line title is accepted. Rejected: an in-flow title (an auto row grows to
  its longest line - F08 again) and `h-0 min-h-full` (inconsistent for orthogonal flow) (decided
  by tech-lead). The `safe` alignment and orthogonal wrapping are proved first by a spike task at
  320, 360 and 768 px; if either misbehaves, this design returns to tech-lead.
- `Labs/LabTip.razor` (new): a readout explanation - trigger and tooltip - with string
  parameters only, so it skips re-rendering when nothing changed: `Id` (the tooltip id), `Text`
  (the trigger: a name or "—"), `Tip` (the tooltip text), `Before` and `After` (optional, each
  rendered in an `aria-hidden` span around `Text`: LAB01's and, by F17, LAB03's "◂ " / " ▸"),
  `TriggerClass` (literal classes for the trigger's font **and its positioning**: `relative` in
  the full card; none in the phone strip, which keeps its `dl` as the tooltip's anchor so a
  tooltip near the right edge cannot widen the page) and `TipClass` (literal placement and width
  classes). Markup: a trigger `<span data-tip tabindex="0" aria-describedby="@Id" class="group/tip cursor-help
  underline decoration-dotted decoration-text-muted focus-visible:outline-2
  focus-visible:outline-offset-2 focus-visible:outline-theory @TriggerClass">@Text` holding the
  tooltip `<span id="@Id" role="tooltip" class="invisible absolute bottom-full z-10 pb-1
  group-hover/tip:visible group-focus/tip:visible group-data-[tip-dismissed]/tip:invisible!
  @TipClass">` around an inner `<span class="block rounded-control border border-border bg-surface
  px-2 py-1 font-sans text-caption text-text normal-case shadow-popup">@Tip</span>`. The tooltip is
  inside the trigger, so hovering it keeps the trigger hovered; the transparent `pb-1` replaces
  today's `mb-1` gap, which drops hover on the way. It replaces all 14 `role="tooltip"` uses in
  `Lab01Readouts.razor`..`Lab05Readouts.razor`: the `Name(...)` fragments, the undefined "—" of
  `Value(...)`, the phone strip's `Inline(...)` and the F16 cell; it also makes the phone strip's names
  LabTips, with the full card's tip text - a label that names a sample | theory pair carries both card
  tips, sample first, joined as two sentences, one tooltip per label (review UX-2, product-owner). Ids: the existing
  `labNN-readout-tip-<readout>` for "—" (with the existing `-strip` suffix in the phone strip), and
  `labNN-name-tip-<key>` for names (`labNN-name-tip-<key>-strip` in the phone strip), `<key>` a stable identifier per name that does not change with
  the name's text (LAB03's names change with Raw) (decided by tech-lead, review; behaviour
  DEC-186).
- `LabSegmented` gains `[Parameter] public string? DescribedById`, rendered as
  `aria-describedby` on the `role="radiogroup"` div.

### C# types

- `NumberFormat.ProseGroupSeparator` (U+00A0) and the nested static class `NumberFormat.Prose`
  with `Plain(double)`, `Real(double, int)` (Open question 26), `Integer(long)`, `Progress(long, long)` and `WorkTotal(long)`, sharing the
  existing grouping (`Layout`, `AppendGrouped`) through a separator argument. A number shown in a
  mono place - readouts, tick labels, slider end labels, typed fields, the progress `<output>`,
  the speed select, the seed - keeps `NumberFormat.*`; a number inside a sentence, message,
  tooltip, caption, summary or Try this text uses `NumberFormat.Prose.*`. Strings read only by
  assistive technology (`aria-valuetext`, the live region) are unchanged. `TryParse` already
  ignores both spaces (decided by tech-lead; DEC-183).
- `LabSession` gains `protected abstract string Symbol(ParameterDefinition parameter)`, the
  parameter's symbol as the lab's `MessageFor` already writes it, implemented by `Lab02Session` ..
  `Lab07Session`; `Lab06Session` and `Lab07Session` return the symbols their `MessageFor` already
  writes (p, K, M; N, R); `ApplyTypedValue` uses it for `NumberMessage`. `Lab01Session` uses its own
  symbols the same way. `ParameterCheck` (LabEngine) is unchanged (review).
- `LabText.SetUp(string title)` returns `"Set up: {title}."`; `LabText.NumberMessage(string
  symbol, double min, double max)` returns `"{symbol} must be a number between {min} and {max}."`;
  `LabText.CommaDecimalMessage` is `"Use a point for decimals, like 1.5."` (DEC-181, DEC-182).
- `ReadoutAnnouncer.Note(string text)`: a one-shot note. `Poll` returns it before any pending
  report, under the same `MinIntervalMs` gap, sets the last-announced time and clears the note,
  leaving the pending report and the last announced readout text as they were; `IsPending` is
  true while a note waits; `Report(..., provisional: true)` drops the pending report but never the
  note (decided by tech-lead).
- `Lab02ReadoutRoll.InsideBandTargetReason` (`string?`): `LabText.ForUndefined(reason)` of the
  theory mean when that is undefined, else null; set in both constructors (the snapshot one and the
  above-level one) and in `Set` and `SetAboveLevel`, which mutate the live instance on every update,
  so a live change between Normal and Cauchy updates it. No new `Lab02Readout` member: the cell is
  a fixed reference, not a readout (decided by tech-lead, review).
- `Lab02Text.StageChartsLabel` (`static readonly`, since it lower-cases the second label's first
  letter): "Running means of the sequences, and below, errors of the running means on log-log
  axes", built from `RunningMeansChartLabel` and `ErrorChartLabel`.
- `Labs/SliderCue.cs` (new, plain type): the boundary cue's state for one slider. `Stop(values,
  message)` records the `ParameterValues` snapshot and the message and reports whether the text
  is new (a stop at the same boundary with the same values and message is not); `Text(values,
  message)` returns the message while the current values and message still equal the snapshot,
  else null; `TypedApplied()` clears it. `LabSlider` owns one and renders from it, so no clearing
  call comes from the island (review: `Lab03Lab.SliderKey` refreshes the panel right after the
  stop, and keyboard moves reach the slider only as a re-render).

### Test tooling

`test/Quant/ui-check/` (new; manual, not in CI): `check.mjs`, `README.md`, `package.json` and its
lock, pinning `playwright-core` 1.56.1 as `test/Quant/perf` does, registered in `Lumini.slnx`
under `/test/Quant/ui-check/`. `node check.mjs <baseUrl>` against a Release publish runs, on
LAB01-LAB05 at 320, 360 and 768 px with script on and off: no sideways scroll
(`scrollWidth <= clientWidth`); with the dock pinned, every focused element's rect ends above the
dock's top and the footer scrolls into view; the scrubber's width at `n=100000&t=0` (the label's
width depends on n only, so no 100 000 run is computed) is at least its minimum; no element
inside `math` on the lab pages and `/methodology` computes below 12 px; no y title box intersects
another text box or leaves column 1's allowed span (*Domain* rule 8); every y title's measured
one-line width is at most its `ChartTitleWidths` entry; on every lab page each
`role="tooltip"` has an id that a `tabindex="0"` element names in `aria-describedby`. It prints one line per case and exits non-zero on a
failure (decided by tech-lead).

## Domain

No aggregate, engine or migration. The rules, by finding:

1. **F01.** Below 768 px the page's bottom space, after the footer, is the measured dock height
   plus `space-4`, with the static fallback before the island starts; `scroll-padding-bottom` keeps focused
   controls above the dock; the footer is reachable (DEC-35, product-owner).
2. **F02.** When a Try this applies, the island's `ApplyTryThis` (`Lab01Lab` .. `Lab07Lab`), in
   its `Applied` branch after the panel and playback-bar refreshes and behind
   `OperatingSystem.IsBrowser()`, calls `LabStageInterop.RevealStage(_stageId)` and
   `_announcer.Note(LabText.SetUp(LabNNText.TryThisTitle(id)))`. Focus stays on the button; the
   readouts' own announcement follows under A11Y-06 as after any discrete change, once (DEC-181).
3. **F03.** Every readout name and every "—" in `Lab01Readouts` .. `Lab05Readouts` (full card and
   phone strip) is a `LabTip`: focusable, described by its tooltip, shown on hover, focus and tap,
   hoverable, hidden by Escape with focus kept, shown again after blur or pointer leave; names
   carry a dotted `text-muted` underline and `cursor-help`; tab order is the name, then the
   value's "—" when present (DEC-186).
4. **F04.** `LabSlider` renders an always-present `<p id="{prefix}-{param}-cue" aria-live="polite">`
   instead of the conditional cue `<p>`, never `display: none` (no `empty:hidden`), because a live
   region that is not rendered when its text arrives is announced unreliably; the range input's
   `aria-describedby` is the cue id while it holds text, followed by `DescribedBy` when set (the
   field keeps `WithDescribedBy`). Its text comes from the slider's `SliderCue`
   (*Contracts*): `Cue()` calls `Stop` with the current `Values()` and `CueMessage`, so a drag still
   pressing the same boundary sets no new text; each render shows `Text(Values(), CueMessage)`, so
   the cue disappears as soon as this slider's value or a coupled parameter's value differs from the
   stop, whether the change came by drag, key, preset or typed value elsewhere; a typed value that
   applies to this slider clears it. No clearing call comes from the island. `CueMs` and the
   delayed clear are removed (DEC-187).
5. **F05.** Both range inputs use `.quant-range` and render `--quant-range-fill`.
6. **F06.** Below 768 px the progress `<output>` takes its own row under the scrubber (the row
   wraps, the output takes the full basis); at every width the output has a minimum inline size of
   its widest label for the current n (`Progress(n, n)`, in `ch`), so the scrubber keeps its width
   while k grows.
7. **F07.** The script floor of *Contracts*. A formula with a second-level script is written with
   `exp(…)` on the baseline: the Normal density becomes
   `f(x) = 1/(σ√(2π)) · exp(−(x − μ)²/(2σ²))`, the fraction stacked inside the parentheses; a
   one-level exponent keeps `e^` (`e^(−λx)`); a formula uses one notation everywhere it appears
   (Theory, Methodology, tooltips) (DEC-188). The task's commit lists every `Formulas` member it
   rewrote.
8. **F08.** All ten chart frames use `ChartYTitle`, and the canvas draws its y titles with
   `drawYTitle`; the plot row is as tall as its SVG. A y title is at least `text-label`
   (0.875rem), centred on the plot, shifted down only as far as needed for its top to meet the
   plot's top, may run down to the bottom of the x-tick row but never into the heading or caption
   rows, and wraps at word breaks into the fewest lines that fit, at most three - column 1 widened by
   one line per added line - only when it is longer than that span (DEC-190 as amended: three lines
   only on the narrowest phones; a title needing more at 320 px is a copy defect); it is never clipped, shrunk or shortened, overlaps no other text,
   and follows the same rule in the prerender, the no-script view and the canvas (DEC-190).
9. **F09.** Both `ApplyTypedValue` paths (`LabSession`, `Lab01Session`), when
   `NumberFormat.TryParse` fails: a real parameter whose text parses once every comma is replaced
   by a point is refused with `LabText.CommaDecimalMessage`; any other text for a real parameter
   with `LabText.NumberMessage`; any unparseable text for a whole-number parameter, comma text
   included, with the existing `LabText.WholeNumberMessage`. Range, gap and product-limit messages
   are unchanged; the last valid value stays (DEC-182). The symbol comes from `Symbol(...)`
   (*Contracts*).
10. **F10.** `LabNotices.DismissAsync`, when no notice remains, calls
    `LabStageInterop.FocusHeading()` behind `OperatingSystem.IsBrowser()`, after the render that
    removes the last notice (its existing `OnAfterRenderAsync` path), so focus lands on the lab's
    `h1` (review).
11. **F11.** Sans text formats its numbers with `NumberFormat.Prose.*` (*Contracts*); canvas
    captions use `plainProse`. `HomeText.HeroAlternative` is an `aria-label` only and stays as it is
    (review). The task's commit lists the
    `NumberFormat.` uses in `Text/` it left on U+202F because they render in mono (DEC-183).
12. **F12.** The band swatch in `Lab02StageLegend` and `Lab04StageLegend` takes its alpha from
    `--quant-band-fill-alpha` instead of `bg-theory/15`, by the mechanism of *Contracts* (Styles).
13. **F13.** LAB02's Error chart message ("Every error is 0: nothing to show on a log scale.",
    "Undefined - LLN does not apply.") wraps within the Error chart's full width and is centred
    over the whole chart area - the y title, the y-label gutter, the plot and the x-tick row, not
    the heading - on a solid `surface` backing in caption size; it may cover the axes, ticks and
    title while shown, and the chart's height never changes (DEC-191). Canvas: `drawPathsFrame`
    passes `{ x: 0, y: error.plot.y, w: error.plot.x + error.plot.w, h: error.plot.h +
    XLabelGapRem·rem + tickRow }` to `drawPlotText`. SVG: `Lab02StageSvg`'s `Chart` fragment gains
    `bool overlayOnChart`, true only for the Error chart; then the overlay leaves the plot cell
    and becomes the grid's last child, `<div class="relative col-span-3 col-start-1 row-span-2
    row-start-1 pointer-events-none">` holding the existing `absolute inset-0` centring box; the
    message takes a new `ErrorMessageClass`, `max-w-full rounded-control bg-surface px-2 py-1
    text-center text-caption text-text-muted` (solid `bg-surface` instead of `bg-surface/85`,
    `text-caption` instead of `text-label`, no `max-w-md`); a caption in the same block keeps
    `MessageClass` (decided by tech-lead).
14. **F14.** LAB02's other sequences use `--quant-others-alpha` on the canvas, in `Lab02StageSvg`
    and in the `Lab02StageLegend` swatch, 1px empirical; sequence 1 keeps its highlight role, 2px
    and dark glow (DEC-184).
15. **F15.** The LAB02 canvas's `aria-label` is `Lab02Text.StageChartsLabel`.
16. **F16.** LAB02's theory cell beside Inside the band renders a `LabTip` "—" with id
    `lab02-readout-tip-insidebandtarget` when `Lab02ReadoutRoll.InsideBandTargetReason` is not
    null, else `Lab02Text.InsideBandTarget`; it follows live changes between Normal and Cauchy
    (DEC-185).
17. **F17.** LAB03's range counts carry LAB01's aria-hidden "◂ " before "Below range" and " ▸"
    after "Above range" (`LabTip`'s `Before` / `After`) in the full readouts and the prerender -
    the phone strip has no range counts; the caveat is unchanged (product-owner).
18. **F18.** `Lab04Panel` gives the helper `id="lab04-method-helper"` and passes it to
    `LabSegmented` as `DescribedById`.
19. **F19.** `drawBiasPlot` draws every end label in `tokens.textMuted`, as `Lab04StageSvg` does.
20. **F20.** `drawEndLabels` backs each label with a `tokens.surface` rectangle at 0.85 of the
    frame's alpha (width + 4 px, one caption line), as the counters in `drawTestsPlot` do. The SVG
    end labels take `rounded-control bg-surface/85 px-1`. Every caller gets it (LAB04's coverage
    "1 − α" and bias labels, LAB05's α label).
21. **F21.** `Lab05StageSvg`'s `data-families-captions` cell drops `h-5` and the
    `absolute whitespace-nowrap` caption: a one-cell grid holds the visible caption and
    `invisible`, `aria-hidden` sizer spans with the note templates that can occur for the run's
    R and m - "none possible" only when R < m; "none yet", "all" and "last" only when R >= m -
    filled with the final values (R, m, floor(R/m), min(100, floor(R/m))), so the cell is as tall
    as the tallest reachable wrap at that width. From 768 px, where the power and families charts
    stand side by side, the power chart's `data-power-captions` row carries the same sizer spans,
    so both caption rows are equally tall and the two plots line up, as the canvas's shared top
    does (review).
22. **F22.** `measureTests` and `measureSmallPair` reserve `captionLine × N` for the families
    caption, N the largest `wrapCaption` count of the same reachable templates at the final values
    and the families plot width, never dependent on k (DEC-55's rule). `measureSmallPair` is shared
    by `measureIntervals`, `measureTests`, `measureWalks` and `measureMonteCarlo`, so it takes
    separate left and right caption heights. LAB04 (0.75rem, 0.75rem - the SVG small chart's pt-2 and its heading's mb-1; LAB04's small charts have no caption row, so the plot sits where the prerender's does and the top y label clears the heading; review UI-1, tech-lead), LAB06 (`captionLine`, `captionLine`) and
    LAB07 (`smallCaptionRow`, `smallCaptionRow`) pass equal values; `measureMonteCarlo` passes its
    existing `smallCaptionRow` as both the left and the right caption height, so LAB07's layout is
    unchanged. Side by side both rows take the larger, stacked only the families row grows
    (review); `drawFamiliesPlot` draws the current
    note wrapped into that row. A residual difference from the SVG's wrap at the hand-off is
    accepted, as the stage's height already changes there (decided by tech-lead).
23. **F23.** The share fill keeps alpha 0.55 and gets a 1px full `empirical` edge (the
    `--quant-empirical` token, already tested at 3:1 by `DataRolesOnStage`); the [0, 1] track
    is a 1px `control-boundary` outline; the dashed theory tick and the per-test tick are unchanged;
    canvas, SVG and the `Lab05StageLegend` swatch match (DEC-189).
24. **F24.** With μ left of the power axis, the chevron is drawn inside the plot to the right of
    the ring, pointing left, on the canvas (`drawPowerPlot`) and in the SVG.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

ReadoutAnnouncerTests
- Poll_NoteWithPendingReport_ReturnsNoteThenReportAfterInterval
- Poll_NoteAnnounced_NotReturnedAgain
- Report_ProvisionalAfterNote_KeepsNote
- IsPending_NoteWaiting_True
- Report_SameTextAfterNote_NotAnnounced

SliderCueTests
- Stop_SameBoundaryAgain_TextSetOnce
- Text_ValueMovesNotStopped_IsNull
- Text_CoupledValueChanges_IsNull
- Text_MessageChanges_IsNull
- TypedApplied_AfterStop_Clears

Lab01SessionTests
- ApplyTypedValue_CommaDecimal_RefusedWithCommaDecimalMessage
- ApplyTypedValue_NotANumber_RefusedWithNumberMessage
- ApplyTypedValue_WholeNumberParameterWithComma_RefusedWithWholeNumberMessage
- TypedValue_OutOfRange_IsNotAppliedAndReportsRangeMessage (existing; its "abc" assertion becomes
  NumberMessage)

Lab02SessionTests
- ApplyTypedValue_CommaDecimal_RefusedWithCommaDecimalMessage
- ApplyTypedValue_NotANumber_RefusedWithNumberMessage
- ApplyTypedValue_WholeNumberParameterWithComma_RefusedWithWholeNumberMessage

Lab03SessionTests, Lab04SessionTests, Lab05SessionTests
- ApplyTypedValue_NotANumber_RefusedWithNumberMessageNamingSymbol (one per lab, for its Symbol)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid (existing in Lab04 and Lab05; the unparsed
  assertion becomes NumberMessage)

Lab06SessionTests
- TypedValue_OutOfRange_IsRefusedKeepingLastValid (existing; the unparsed "abc" for p expects
  `LabText.NumberMessage("p", 0, 1)`, out-of-range 1.5 keeps `RangeMessage`)
- TypedValue_CommaDecimal_IsRefusedWithCommaMessage ("0,5" for p)

Lab07SessionTests unchanged (whole-number parameters only).

Lab02ReadoutRollTests
- InsideBandTargetReason_Cauchy_IsNoFiniteMeanText
- InsideBandTargetReason_Normal_IsNull
- InsideBandTargetReason_CauchyAboveLevel_IsNoFiniteMeanText
- InsideBandTargetReason_NormalAboveLevel_IsNull
- Set_NormalToCauchy_InsideBandTargetReasonIsNoFiniteMeanText
- SetAboveLevel_CauchyToNormal_InsideBandTargetReasonIsNull

NumberFormatTests
- ProsePlain_FourOrMoreDigits_GroupsWithNoBreakSpace
- ProseInteger_Negative_GroupsWithNoBreakSpace
- ProseProgress_GroupsBothSides
- ProseWorkTotal_BelowMillion_UsesNoBreakSpace
- Plain_FourOrMoreDigits_StillNarrowNoBreakSpace

LabTextTests
- SetUp_Title_EndsWithPeriod
- NumberMessage_Bounds_NamesSymbolAndRange
- CommaDecimalMessage_IsPointHint
- RangeMessage_LargeBounds_GroupsWithNoBreakSpace

Lab02TextTests
- StageChartsLabel_NamesBothCharts

ChartTitleWidthsTests
- ChartTitleWidths_EveryYTitle_HasWidth

FormulasTests
- NormalDensity_SecondLevelExponent_WrittenWithExp
- AllFormulas_NoScriptInsideAScriptArgument

TokenContrastTests
- OthersOnStageAndBand_BothThemes_AtLeast3To1 (over the stage, and over the band fill
  composited onto the stage first, since the ratio needs an opaque background)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (LAB01 in QuantBffHostTests.cs; LAB02-LAB05 in the .Lab02 .. .Lab05 partials)
- Get_Distributions_ReadoutNamesFocusableAndDescribed
- Get_LawOfLargeNumbers_EveryTooltipNamedByAFocusableTrigger
- Get_CentralLimitTheorem_EveryTooltipNamedByAFocusableTrigger
- Get_EstimationAndConfidenceIntervals_EveryTooltipNamedByAFocusableTrigger
- Get_HypothesisTests_EveryTooltipNamedByAFocusableTrigger
- Get_Distributions_SliderCueRegionPresentAndEmpty
- Get_Distributions_ChartYTitleOutOfRowFlow
- Get_LawOfLargeNumbers_ChartYTitleSpansPlotAndTickRows
- Get_LawOfLargeNumbers_ErrorMessageOverlaysWholeChart (and the existing Error-message test at
  `QuantBffHostTests.Lab02.cs:339`, whose regex reads the message from the Error chart, updated to
  the overlay's new place)
- Get_LawOfLargeNumbers_CauchyLink_TheoryCellShowsDashWithReason
- Get_LawOfLargeNumbers_NormalLink_TheoryCellShowsTarget
- Get_LawOfLargeNumbers_BandSwatchUsesBandAlphaToken
- Get_LawOfLargeNumbers_StageCanvasNamesBothCharts
- Get_CentralLimitTheorem_RangeCountsCarryArrows
- Get_EstimationAndConfidenceIntervals_MethodGroupDescribedByHelper
- Get_HypothesisTests_FamiliesCaptionWrapsWithSizers
- Get_HypothesisTests_ShareTrackUsesControlBoundary
```

Host tests that assert an exact prerendered sans string with a 4-digit number are updated to
U+00A0; the task names them in its commit.

**Coverage map** (every *Domain* rule a test or a named check):

| Rule | Unit | Host | ui-check / manual |
|---|---|---|---|
| 1 F01 | - | - | ui-check: focus above dock, footer reachable; manual 1 |
| 2 F02 | ReadoutAnnouncerTests, `SetUp_Title_EndsWithPeriod` | - | manual 2 |
| 3 F03 | - | `ReadoutNamesFocusableAndDescribed`, `EveryTooltipNamedByAFocusableTrigger` x4 | ui-check: tooltips named; manual 2 |
| 4 F04 | SliderCueTests | `SliderCueRegionPresentAndEmpty` | manual 2 |
| 5 F05 | (`control-boundary` already in TokenContrastTests) | - | manual 1, 3 |
| 6 F06 | - | - | ui-check: scrubber width |
| 7 F07 | `NormalDensity_SecondLevelExponent_WrittenWithExp`, `AllFormulas_NoScriptInsideAScriptArgument` | - | ui-check: math >= 12 px |
| 8 F08 | `ChartTitleWidths_EveryYTitle_HasWidth` | `ChartYTitleOutOfRowFlow`, `ChartYTitleSpansPlotAndTickRows` | ui-check: y title in span, no overlap, width table holds; manual 1 |
| 9 F09 | Lab01-Lab06SessionTests, LabTextTests | - | - |
| 10 F10 | - | - | manual 2 |
| 11 F11 | NumberFormatTests, `RangeMessage_LargeBounds_...` | updated exact-string tests | manual 1 (canvas captions) |
| 12 F12 | - | `BandSwatchUsesBandAlphaToken` | - |
| 13 F13 | - | `ErrorMessageOverlaysWholeChart` | manual 1 |
| 14 F14 | `OthersOnStageAndBand_...` | - | manual 1 |
| 15 F15 | `StageChartsLabel_NamesBothCharts` | `StageCanvasNamesBothCharts` | - |
| 16 F16 | Lab02ReadoutRollTests | `CauchyLink_...`, `NormalLink_...` | - |
| 17 F17 | - | `RangeCountsCarryArrows` | - |
| 18 F18 | - | `MethodGroupDescribedByHelper` | - |
| 19 F19 | (`text-muted` already tested) | - | manual 1 |
| 20 F20 | - | - | manual 1 |
| 21 F21 | - | `FamiliesCaptionWrapsWithSizers` | ui-check: no sideways scroll |
| 22 F22 | - | - | manual 1 |
| 23 F23 | (`empirical` already in `DataRolesOnStage`) | `ShareTrackUsesControlBoundary` | manual 1 |
| 24 F24 | - | - | manual 1 |

**Manual check 1 - drawing** (headless system Chrome, Release publish, CSP enforced; Firefox and
Safari when available, a run without them says so): at 320, 360, 768 and 1280 px, dark and light,
script on and the prerender: F05 track and thumb (pixel-read contrast >= 3:1 in light); F11 a
grouped number in a summary and a canvas caption; F08 the y titles at 320 and 360 px - LAB02's
Error title on two lines in the SVG and the canvas, every title inside its span; F13 LAB02's
all-zero and Cauchy messages at 320 px wrapped and centred over the whole Error chart, the same in
the prerender and live as far as fonts allow, and the chart's height unchanged; F14 the other sequences in light; F19-F20 LAB04's bias labels at the default run, on the canvas
and in the SVG;
F22 LAB05's families caption at the default and `reps=5&t=3`; F23 the share bar; F24
`mu=-3&n=100&t=1000`; no console error or CSP violation.

**Manual check 2 - behaviour**: F02 a Try this with the stage off screen (scrolls to 12 px, focus
stays, "Set up: …" then the readouts), with the stage in view (no scroll), under reduced motion
(instant); F03 hover, focus, tap, moving the pointer onto the tooltip, Escape (hidden, focus kept,
back after blur or pointer leave), Escape still closing the sheet and popovers when no tip is
targeted, a dismissed tip staying dismissed through playback renders; F04 LAB03 n stopped by
`reps=20000` (reason stays, announced once, cleared by the next free move); F10 dismissing both
notices of `/labs/distributions?v=9&s=zz&dist=exp&lambda=20&n=0` leaves focus on the h1.

**Manual check 4 - LAB06 and LAB07 unchanged**: LAB06 and LAB07 at 320 and 768 px after the
change: y titles, the walks' others paths, the Monte Carlo caption rows and the stage height
match main 5231caaa; a long canvas caption wraps instead of running off.

**Manual check 3 - drag cost**: `node measure.mjs <baseUrl> --throttles 6 --cases
"^(drag-mu-5k|l2-scrub-10k)$"`, run three times on each of the branch and the same-session base
`main` (the script has no repeat flag), interleaved: the median of the three p95s on each side no
worse than 1.10 × base for drag-mu-5k and l2-scrub-10k each (Open question 27; the earlier 1.05 gate
covers no case). No
100k-5M case is run.

**ui-check run**: `node test/Quant/ui-check/check.mjs <baseUrl>` passes on the branch; on the base
`main` it fails F01, F03, F06, F07, F08 and F21's cases (the script detects what it is for).

**Results** (task 19, 2026-10-20; Release publish, Production, CSP as published, headless system
Chrome 155; no Firefox, Safari or real screen reader available):

- ui-check: the branch 226 cases, 0 failed; base `main` 5231caaa 135 failed - F01 32, F03 36, F06 10,
  F07 21, F08 30, F21 6.
- Manual check 1: pass - 144 captures, no console error or CSP violation; F05 live track/thumb
  3.78:1 and 3.63:1 in light (base scrubber 2.12); F11 U+00A0 in summaries and canvas captions, mono
  readouts on U+202F; F08 LAB02 Error title on two lines in SVG and canvas at 320/360; F13 messages
  centred over the whole Error chart, height unchanged; F14, F19-F20, F22-F24 as specified. Sans
  literals with ASCII-space groups found and fixed (task 17 rework).
- Manual check 2: pass - F02 scroll to 12 px, focus kept, Set up note first, reduced motion instant,
  no scroll in view; F03 hover/focus/tap/Escape/blur as specified, dismissal kept through playback;
  F04 cue kept, announced once, cleared by the next free move; F10 focus on the h1.
- Manual check 3 (re-run on beb72cfa, interleaved, median of three p95s): drag-mu-5k 75.7 vs 70.4 ms
  (1.075; paired 1.069/1.077/1.081; p50 54.9 vs 52.0), l2-scrub-10k 57.3 vs 54.6 ms (1.049); both
  within 1.10 (Open question 27).
- Manual check 4: pass - LAB06/LAB07 canvases pixel-identical to `main` in all 8 states (320/768,
  default and `t=100`), stage heights, SVG paths and caption rows equal, no-script screenshots
  byte-identical; at 320 with script only the dock differs (F06, F01).

## Architecture docs at merge

- `docs/Architecture/08-Testing-Strategy.md`: the tree gains `test/Quant/ui-check/`; *Manual browser
  checks* gains the ui-check script and its cases, the MathML script floor, and LAB05's caption
  wrapping with no horizontal scroll at 320, 360 and 768 px.
- `docs/Architecture/05-BFF-Topology.md`: add to its lab page description (`:604-614`) that below
  768 px the pinned dock's space is reserved after the footer from the measured
  `--quant-dock-height` (written by the stage module); and correct its claim (`:609`) that the lab
  page "is a CSS grid of named areas" - below 1200 px it is a wrapping flex box, the grid applies from 1200 px
  (a docs-vs-code discrepancy found in review).
- `docs/Quant/spec/02-experience-and-design.md`: 2.7's grouping bullet amended per DEC-183; UX-15
  and UX-42 point to DEC-187 and DEC-186.
- `Styles/app.css`: the layout comment about the phone dock updated with the code.

## Plan

No migration, no SDK contract, no deployment order: every task is Quant.Web (and its tests), and
the branch deploys as one. Each task owns its files; two tasks that change the same file depend
on one another. Host tests a task adds go into a new partial of `QuantBffHostTests` named for the
task (`QuantBffHostTests.ChartTitles.cs`, `.SliderCue.cs`, `.Readouts.cs`), or into the lab
partial only that task touches, so parallel tasks do not collide (decided by tech-lead's split,
T8, refined for the review's additions).

1. **The y-title component first, proved on LAB01** (task 1): `ChartYTitle`, the width table and
   LAB01's frame, with the CSS spike at 320, 360 and 768 px recorded in the task's report. If
   `justify-center-safe` or orthogonal wrapping misbehaves, the task stops and DEC-190's build
   returns to tech-lead before tasks 12-16 start.
2. **Independent foundations in parallel** (tasks 2, 3, 5, 6, 7, 10, 11, 18): the stage module's
   page utilities and exports, the stylesheet and range inputs, formula notation,
   `NumberFormat.Prose`, typed-value messages, the LAB04 method helper, the readouts and tooltips,
   and the ui-check script.
3. **What builds on them** (tasks 4, 8, 9, 12, 13): the slider cue on the restyled slider, Try
   this feedback and notice focus on the new exports, the remaining chart frames on
   `ChartYTitle`, and the stage module's text layout.
4. **Colours and lab markup** (tasks 14, 15, 16): canvas colours and labels with the new token,
   then LAB02's and LAB05's stage markup.
5. **The sans-number sweep** (task 17) last among code tasks, because it touches the Text files
   and host tests the earlier tasks change.
6. **Verification** (task 19): the ui-check script on the branch and on base `main`, and manual
   checks 1-4; the main agent records the results in the spec (a spec commit), then the review
   step of `/implement` runs.

Parallel waves, by `Depends on`: {1, 2, 3, 5, 6, 7, 10, 11, 18} -> {4, 8, 9, 12, 13} -> {14}
-> {15, 16} -> {17} -> {19}.

## Tasks

- [x] 1. `ChartYTitle` and `Text/ChartTitleWidths`, used by `Lab01StageSvg` (F08, DEC-190), with
  the CSS spike at 320, 360 and 768 px reported; tests `ChartTitleWidths_EveryYTitle_HasWidth`,
  host `Get_Distributions_ChartYTitleOutOfRowFlow` (new partial `.ChartTitles.cs`) - Depends on:
  none
- [x] 2. Stage module page utilities: the dock ResizeObserver writing `--quant-dock-height`
  (F01), `revealStage` (F02), `focusHeading` (F10), the tooltip Escape listener (F03), and their
  `LabStageInterop` imports; no unit test (module, manual check 2) - Depends on: none
- [x] 3. Stylesheet and range inputs: `.quant-range` with `--quant-range-fill` rendered by
  `LabSlider` and `LabPlaybackBar` (F05), the playback row and output width (F06), the dock space
  after the footer and `scroll-padding-bottom` with the measured fallback F (F01), the MathML
  script floor (F07); checked by ui-check and manual checks 1 and 3 - Depends on: none
- [x] 4. `SliderCue` and `LabSlider`'s always-present cue live region (F04, DEC-187); tests
  `SliderCueTests` (5 names), host `Get_Distributions_SliderCueRegionPresentAndEmpty` (new partial
  `.SliderCue.cs`) - Depends on: 3
- [x] 5. Formula notation: second-level exponents as `exp(…)` in `Text/Formulas.cs` (F07,
  DEC-188); tests `NormalDensity_SecondLevelExponent_WrittenWithExp`,
  `AllFormulas_NoScriptInsideAScriptArgument` - Depends on: none
- [x] 6. `NumberFormat.ProseGroupSeparator` and `NumberFormat.Prose` (F11 API, DEC-183); tests
  `NumberFormatTests` (5 names) - Depends on: none
- [x] 7. Typed-value messages: `LabText.NumberMessage`, `LabText.CommaDecimalMessage`,
  `LabSession.Symbol` with its six overrides (`Lab02Session` .. `Lab07Session`), both
  `ApplyTypedValue` paths (F09, DEC-182); tests
  `LabTextTests.NumberMessage_Bounds_NamesSymbolAndRange`,
  `LabTextTests.CommaDecimalMessage_IsPointHint`, the Lab01 and Lab02 session tests (3 each), the
  Lab03-Lab05 `ApplyTypedValue_NotANumber_RefusedWithNumberMessageNamingSymbol`,
  `Lab06SessionTests.TypedValue_CommaDecimal_IsRefusedWithCommaMessage`, and the four existing
  tests updated (`Lab01SessionTests.TypedValue_OutOfRange_IsNotAppliedAndReportsRangeMessage`,
  `Lab04SessionTests`/`Lab05SessionTests`/`Lab06SessionTests.TypedValue_OutOfRange_IsRefusedKeepingLastValid`) -
  Depends on: none
- [x] 8. Try this feedback: `ReadoutAnnouncer.Note`, `LabText.SetUp`, and `ApplyTryThis` in
  `Lab01Lab` .. `Lab07Lab` calling `RevealStage` and `Note` (F02, DEC-181); tests
  `ReadoutAnnouncerTests` (5 names), `LabTextTests.SetUp_Title_EndsWithPeriod` - Depends on: 2, 7
- [x] 9. `LabNotices` focuses the lab's h1 through `FocusHeading` when the last notice is
  dismissed (F10); manual check 2 - Depends on: 2
- [x] 10. `LabSegmented.DescribedById` and `Lab04Panel`'s `lab04-method-helper` (F18); host
  `Get_EstimationAndConfidenceIntervals_MethodGroupDescribedByHelper` (`.Lab04.cs`) - Depends on:
  none
- [x] 11. `LabTip` in `Lab01Readouts` .. `Lab05Readouts` (F03, DEC-186), LAB03's range-count
  arrows (F17), and `Lab02ReadoutRoll.InsideBandTargetReason` with the LAB02 theory cell (F16,
  DEC-185); tests `Lab02ReadoutRollTests` (6 names), host
  `Get_Distributions_ReadoutNamesFocusableAndDescribed`, the four
  `..._EveryTooltipNamedByAFocusableTrigger`,
  `Get_LawOfLargeNumbers_CauchyLink_TheoryCellShowsDashWithReason`,
  `Get_LawOfLargeNumbers_NormalLink_TheoryCellShowsTarget`,
  `Get_CentralLimitTheorem_RangeCountsCarryArrows` (new partial `.Readouts.cs`) - Depends on: none
- [x] 12. `ChartYTitle` in `Lab02StageSvg` .. `Lab05StageSvg`, the remaining six call sites and
  nine frames (F08); host `Get_LawOfLargeNumbers_ChartYTitleSpansPlotAndTickRows`
  (`.ChartTitles.cs`) - Depends on: 1
- [x] 13. Stage module text layout, on the existing `wrapCaption`: `drawPlotText` taking a rect
  and LAB02's Error message over the chart area (F13 canvas, DEC-191); `drawYTitle`, `yTitleLines`
  and the measure functions' line counts, with `drawPlotAxes`' string `yTitle` form drawn by
  `drawYTitleOneLine` for LAB06/07's six calls (F08 canvas); the families caption reserve and
  wrapped draw with `measureSmallPair`'s separate caption heights, `measureMonteCarlo` passing
  `smallCaptionRow` for both (F22); `plainProse` in the canvas captions (F11
  canvas); manual check 1 - Depends on: 2
- [x] 14. Data colours and canvas labels: `--quant-others-alpha` in the three theme blocks, read by
  `readTokens` and used for LAB02's other sequences, LAB06's `strokeWalks` on
  `WalksOthersAlpha = 0.45` (F14 canvas, DEC-184); bias end labels in `textMuted` (F19); the
  `surface` backing in `drawEndLabels` and on the SVG end labels (F20); the share bar's edge and
  `control-boundary` track (F23 canvas, DEC-189); the power chevron inside the plot (F24 canvas);
  test `TokenContrastTests.OthersOnStageAndBand_BothThemes_AtLeast3To1` - Depends on: 3, 12, 13
  (the SVG end labels share `Lab04StageSvg`/`Lab05StageSvg` with task 12)
- [x] 15. LAB02 stage markup: the Error message overlay over the whole chart (F13 SVG), the other
  sequences' `--quant-others-alpha` in the SVG and legend (F14), the band swatches in
  `Lab02StageLegend` and `Lab04StageLegend` (F12), the canvas name `Lab02Text.StageChartsLabel`
  (F15); tests `Lab02TextTests.StageChartsLabel_NamesBothCharts`, host
  `Get_LawOfLargeNumbers_ErrorMessageOverlaysWholeChart` (and the existing Error-message test at
  `QuantBffHostTests.Lab02.cs:339` updated), `Get_LawOfLargeNumbers_BandSwatchUsesBandAlphaToken`,
  `Get_LawOfLargeNumbers_StageCanvasNamesBothCharts` (`.Lab02.cs`) - Depends on: 12, 14
- [x] 16. LAB05 stage markup: the families caption's reachable-template sizers in both caption
  rows and the narrow families sizer's width (F21), the share bar's edge and track in the SVG and
  legend (F23), the power chevron inside the plot (F24 SVG); host
  `Get_HypothesisTests_FamiliesCaptionWrapsWithSizers`,
  `Get_HypothesisTests_ShareTrackUsesControlBoundary` (`.Lab05.cs`) - Depends on: 12, 14
  (`Lab05StageSvg`'s α end label)
- [x] 17. Sans numbers: `NumberFormat.Prose` in every sans string of `Text/` and the components
  that compose sans sentences, the mono ones listed as left on U+202F (F11, DEC-183); test
  `LabTextTests.RangeMessage_LargeBounds_GroupsWithNoBreakSpace`, and the host and unit tests that
  assert an exact sans string with a 4-digit number updated, named in the commit - Depends on: 6,
  7, 8, 11, 15, 16
- [x] 18. `test/Quant/ui-check/` (`check.mjs`, `README.md`, `package.json` and lock, playwright-core
  1.56.1) with its cases, registered in `Lumini.slnx` under `/test/Quant/ui-check/`; manual tool,
  no unit test - Depends on: none
- [x] 20. Theory formulas scroll one by one (F01, Open question 25): `.quant-formula` (overflow-x auto,
  overflow-y hidden, padding-block 0.375rem) in `Styles/app.css` `@layer components`, with the
  `math[display="block"]` comment updated; `overflow-x-auto` removed from the shared formula wrappers of
  `Lab02TheoryBlock` .. `Lab07TheoryBlock` and `quant-formula` put on each per-formula div and on
  `Lab01Theory`'s formula div; the ui-check's `DOCK_LABS` (LAB06, LAB07) for `focus-above-dock` and
  `footer-above-dock` only, in `check.mjs` and `README.md`; host
  `Get_LabPages_TheoryFormulasEachScrollOnTheirOwn` (new partial `.TheoryFormulas.cs`); ui-check F01 at
  320 and 360x480 and manual check 4 (LAB06/07 Theory formulas look as on main at 320 and 768 px) -
  Depends on: 3, 12, 18
- [x] 21. `NumberFormat.Prose.Real` (Open question 26): the fixed-notation path takes the separator, the
  E-notation, zero, NaN and infinity paths unchanged, no spoken variant; every `NumberFormat.Real` inside
  a sans sentence of `Lab04Text` and `Lab05Text` (LAB04 confidence and coverage; LAB05 μ₀, α, σ, μ, Δ,
  the critical value, `AlphaHelper`) uses it, mono places keep `NumberFormat.Real`; the `NumberFormat`
  class summary names it; tests `NumberFormatTests.ProseReal_GroupedValue_UsesNoBreakSpace`,
  `ProseReal_UngroupedOrExponential_MatchesReal`, and the exact-string tests that change - Depends on: 17
- [x] 19. Verification: a Release publish of the branch and of base `main`; the ui-check run on
  both (the branch passes; `main` fails the F01, F03, F06, F07, F08 and F21 cases); manual checks 1-4; the results go into a *Results* block by a spec commit, and any failure goes back to the
  task that owns it - Depends on: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 20, 21

## Review

### Round 1 (range 5231caaa..1ebc08e5; app run under the AppHost from the branch)

Reviewers: code, security, ui, ux. Security: PASS, no finding.

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| CR-1 | code | blocker | `Lab01/02/03/05/06/07Lab.razor` `SliderKey` | The keyboard path called `Cue()` before applying the stopped value, so the next render cleared the cue on the press that reaches the limit | Fixed 150d8c59 (verified in the browser with and without the fix; no bUnit for a failing unit test) |
| UI-1 | ui | major | `lab-stage.js` `measureIntervals`, LAB04 `drawHeading` | LAB04's small-plot headings sat on their plots on the canvas (the "g" over the y label "1"); live stage ~30 px shorter than the prerender | Decided by tech-lead (Domain 22: 0.75rem as in the SVG's pt-2 + mb-1, heading 0.25rem above the plot); fixed eeb87c88 - 1117 vs 1123 px at 320, the rest pre-existing |
| UI-2 | ui | minor | `Lab05StageSvg.razor` power caption row | `md:pl-[2.225rem]` hard-coded instead of derived from `TitleLineRem` and the column gaps | Fixed 480f94af |
| UX-1 | ux | minor | `LabTip.razor` | The tooltip inside the trigger joined the trigger's accessible name, so it was read twice | Fixed 1919ec90 (`aria-hidden` on the tooltip) |
| UX-2 | ux | minor | `Lab01..05Readouts.razor` phone strip | The strip's names were plain text with no explanation | Decided by product-owner (strip names are LabTips; a pair label carries both card tips, sample first; DEC-186); fixed 1919ec90 |

### Round 2 (range 1ebc08e5..9f5e2139; app run under the AppHost from the branch)

Reviewers: code, ui, ux (the ones with a round-1 finding accepted). All PASS, no new finding; CR-1, UI-1,
UI-2, UX-1 and UX-2 confirmed closed - UI-1 checked live at 320, 360, 768 and 1280 px in both themes,
UX-1/UX-2 in Chrome's accessibility tree at 320 and 390 px, CR-1 by keyboard on LAB03, LAB06 and LAB07.
Not covered: real screen readers, Firefox and Safari (none available).


## Open questions

All answered; none escalated.

1. **Tier?** Tier 1 - decided by tech-lead: Quant.Web only; raised to Tier 2 if a task must
   change the CSP, `StageLayout.Version` or a packed layout table, or Quant.Bff hosting.
2. **F02 - what does a Try this click show?** Scroll the stage's top to 12 px below the viewport
   top unless the stage is fully in view (smooth 180 ms, instant under reduced motion), focus stays
   on the button, one polite "Set up: <title>.", the readouts' announcement still follows -
   default proposed by product-owner (DEC-181): the clicked control keeps focus (APG button), the
   scroll and the note fix "nothing in view changes", the top bar is not sticky so nothing is
   reserved above the stage. Mechanism (`revealStage`, `ReadoutAnnouncer.Note`) decided by
   tech-lead: an ElementReference cannot scroll with the UI token's duration, and one throttle
   avoids two live regions racing.
3. **F09 - wording for unparseable text?** Comma decimal "Use a point for decimals, like 1.5.";
   other text "<symbol> must be a number between <min> and <max>."; whole-number parameters keep
   the whole-number message - default proposed by product-owner (DEC-182): 2.7 refuses a comma
   decimal, so the message says why; a comma in a whole number more likely groups thousands.
4. **F11 - the U+202F gap in Manrope?** U+00A0 in sans running text, U+202F stays in mono -
   default proposed by product-owner (DEC-183; refines 2.7): the rule's aim is visible grouping;
   numbers in prose stay in the body face. Mechanism `NumberFormat.Prose` decided by tech-lead:
   Text strings feed both faces, so post-processing is wrong; a font-face override keeps the
   character the decision replaces and cannot be tested.
5. **F14 - DEC-51's reduced alpha against A11Y-01?** The other sequences meet 3:1: full empirical
   in light, the lowest tested alpha in dark - default proposed by product-owner (DEC-184; refines
   DEC-51): the whole bundle is the data the lab is about; emphasis stays by role, width and glow.
6. **F16 - the Cauchy theory cell?** "—" with "Undefined - LLN does not apply.", not hidden -
   decided by product-owner (DEC-185): UX-42 and ENG-54; hiding would move the layout (DEC-55).
   Data from `Lab02ReadoutRoll` decided by tech-lead.
7. **F03 - reaching readout explanations without a mouse?** Focusable names with a tooltip on hover
   and focus, Escape hides it, dotted underline - decided by product-owner (DEC-186; refines
   UX-42): the "—" spans already work this way. `LabTip` with a JS Escape listener decided by
   tech-lead: `@onkeydown` would re-render the readouts on every key, including Tab.
8. **F04 - how long the boundary cue stays?** Until that slider or a coupled parameter changes,
   announced once per stop - default proposed by product-owner (DEC-187; refines UX-15): "short
   cue" read as short text, not short-lived; on LAB03 and LAB05 it is the only explanation.
9. **F07 - may a nested exponent become `exp(…)`?** Yes, for second-level scripts; one notation
   per formula - default proposed by product-owner (DEC-188): DEC-41's 0.75rem floor holds, and
   `exp` is standard notation. The CSS floor decided by tech-lead.
10. **F01 - must the footer be reachable on phones?** Yes - decided by product-owner (applies
    DEC-35 and WCAG 2.4.11; no new DEC). Measured dock height decided by tech-lead: the closed
    dock's height varies with wrapping, the seed message and text zoom.
11. **F23 - the share bar?** 1px empirical edge on the fill, a control-boundary track - default
    proposed by product-owner (DEC-189; refines DEC-118): a text-muted track would merge with the
    per-test tick.
12. **F17 - arrows or a new caveat?** LAB01's arrows on LAB03 - decided by product-owner:
    LAB01, LAB03, LAB05 and Methodology already say "◂ below" / "above ▸".
13. **F05 - range styling?** `.quant-range` with an inline `--quant-range-fill` - default proposed
    by tech-lead: no extra render or interop per input; the JS cannot follow playback.
14. **F08 - fix in place or extract?** `ChartYTitle` at all seven call sites (ten frames) - default proposed by
    tech-lead: the same span in five files, and LAB01, LAB04 and LAB05 carry the same latent fault.
15. **F13/F22 - keeping SVG and canvas caption heights alike?** Reserve the maximum wrap over the
    four templates at final values, in JS and with sizer spans in the SVG - decided by tech-lead:
    C# cannot measure proportional text; the hand-off difference is accepted.
16. **Testing?** Unit tests for plain types, host tests for prerendered markup, a committed
    manual `test/Quant/ui-check/` script for layout, and manual checks for the canvas - decided by
    tech-lead, following `test/Quant/perf` and `08-Testing-Strategy.md`.
17. **R1 (review) - a y title longer than a short plot?** Centred on the plot, shifted down only as
    needed, into column 1's empty space down to the tick row, wrapping to two lines only beyond
    that; never clipped, shrunk or shortened; same in every view - default proposed by
    product-owner (DEC-190; refines DEC-40/DEC-42): at about 56 px even "Density" barely fits, so
    shorter wording would not suffice and would make copy depend on width. Built with
    `justify-center-safe`, orthogonal wrapping and a width table - default proposed by tech-lead:
    CSS cannot measure text, so the step from one to two lines rests on committed widths that the
    ui-check verifies; a spike task proves the CSS first.
18. **R2 (review) - the Error message at 320 px?** Wrapped over the whole Error chart area on a
    solid backing, may cover the axes, height unchanged, copy unchanged - default proposed by
    product-owner (DEC-191; refines DEC-50): the message shows only when the chart has nothing to
    draw, so covering the empty axes hides no data; growing the chart would jump the layout
    (DEC-55). Built by passing a chart-area rect to `drawPlotText` and an overlay spanning the SVG
    grid - decided by tech-lead.
19. **Review findings (tech-lead's independent review and the main agent's).** Applied in the spec:
    F01's space after the footer, not in the grid; `InsideBandTargetReason` kept current in `Set`
    and `SetAboveLevel`; the boundary cue derived in `SliderCue`, not cleared by the island;
    `focusHeading` for F10; `Symbol(...)` for F09 and the three existing tests it changes;
    `LabTip`'s `Before`/`After`/`Key` and trigger positioning; the alpha-token mechanism for
    swatches; reachable-template sizers and equal caption rows for F21/F22, and `measureSmallPair`'s
    separate caption heights; the narrowed Escape rule; `l2-scrub-10k` instead of a 100 000 case;
    ten frames, not seven; `HomeText` left alone; no duplicate edge contrast test; per-page tooltip
    host tests; `AllFormulas_NoScriptInsideAScriptArgument`; the LAB06/LAB07 follow-up; and the
    05-BFF-Topology discrepancy (the lab page is a grid only from 1200 px).
20. **Start gate after the rebase onto main 5231caaa, 2026-10-20 (main agent; tech-lead),
    applied.** Drift (main agent): the existing `wrapCaption` (Q-024 UI-1) replaces the planned
    `wrapLines`; `yTitleX` and the `titleLine` reserve also serve LAB06/07 (`measureWalks`,
    `measureMonteCarlo`); `measureSmallPair` has four callers; `Symbol` covers `Lab06Session`/
    `Lab07Session`; `Lab06SessionTests` gain F09 assertions, `Lab07SessionTests` unchanged; the
    cue joins `LabSlider`'s `DescribedBy` (Q-024 UX-2); the 05-BFF-Topology lines moved. Q1 scope
    (tech-lead): shared fixes reach LAB06/07 as they are, guarded so their charts stay as merged
    (string `yTitle` via `drawYTitleOneLine`, `WalksOthersAlpha`, one caption height for LAB07);
    their alignment with this spec's decisions is Q-026; manual check 4. Q2 (tech-lead): one
    caption-row rule (DEC-55 as F22 applies it); LAB07's growing rows are fixed in Q-026. Q3
    (tech-lead): a `surface` backing, as `drawTestsPlot`'s counters have, replaces F20's halo, in
    the canvas and the SVG; F13's solid backing stays. Also: F06 closes Q-024's follow-up "the
    shared playback bar's width follows its label"; Q-024 UI-2's fonts spec stays separate; U+00A0
    is inside Manrope's Latin range, so F11 needs no font change. Tasks 14 and 16 gain the
    dependencies their shared SVG files require.
21. **Task 1 finding, 2026-10-20 (product-owner).** At 320 px LAB01's "Frequency (share of
    observations)" needs three lines; DEC-190 is amended (general rule, cap 3: the fewest lines that
    fit, column 1 widened per line; more than three at 320 px is a copy defect). `ChartYTitle` and
    `yTitleLines` cap at three; a test checks every y title fits in three lines at 320 px
    (`ChartTitleWidths_EveryYTitle_FitsInThreeLinesAt320`).
22. **Task 1 finding 2, 2026-10-20 (tech-lead).** Stepping to three lines on `L > 2·S2` missed titles
    that need three lines at real word breaks (LAB01's Frequency between ~323 and 338 px). Decided: each
    `ChartTitleWidths` entry holds (L, W2), W2 the longer line of the best two-line break; the step is
    `min(L - S1, W2 - S2)`; the canvas steps when `wrapCaption` at S2 gives more than two lines. Tests:
    `LineCount_WidestTwoLineBreakExceedsS2_TakesThreeLines`, `LineCount_OneWordFitsOneLine_StaysOneLine`;
    the three-line fit at 320 px stays a necessary condition, the ui-check carries the cap (it also scans
    LAB01 at 320-400 px in 2 px steps for overlap). Rejected: a fixed margin; accepting the spill (DEC-190).
23. **Task 12 finding (tech-lead), 2026-10-20.** With `max-h-full` a wrapped title's span stayed S
    tall and `text-center` dropped it (S-B)/2 below the plot's top (LAB02 at 320/360 px), and a
    group with B <= P fell back to start 0.75rem off centre. Decided: the span's max-height is B,
    chosen in CSS from committed widths (L, W2, W3) against 100% (`ChartYTitle.ExtentFor`); the canvas's
    `yTitleLines` takes the fewest k whose W_k-width wrap fits the span, wraps with `wrapCaption` at B_k
    and centres the lines within B. `ChartYTitle.Widest` and `minPlotRem` confirmed. Tests:
    `ChartTitleWidths_EveryEntry_WidthsDescend`; the three-line fit at 320 px becomes exact (W3);
    the ui-check reads L, W2, W3 from the span's own style and checks W3 against the best three-line
    break. Rejected: text-align end (misplaces B <= P titles); loosening the check (DEC-190).
24. **Task 12 finding 2 (tech-lead; product-owner to confirm), 2026-10-20.** On LAB03's flat Source chart
    with a discrete source at 320 px "Probability" (one word, 4.9em) is longer than its title span (61 px)
    and runs into the x-title row; no wrap helps. Decided: the Source plot box gets a least height
    `Lab03ChartModel.SourceMinPlotRem = 3` (the SVG plot `preserveAspectRatio="none"` with `min-height`, as
    LAB04's stack; `LinesFor(..., minPlotRem)`), mirrored in `lab-stage.js` `measure()`'s KindMeans branch
    (`SourceMinPlotRem = 3`) so SVG and canvas agree (DEC-55). The three-line test becomes a per-chart
    table at each chart's worst-case y-label gutter and viewBox ratio, with a guard that every y title
    has a row; the ui-check gains LAB03 `dist=pois&n=5&t=100` at 320/360 px with and without script and
    a 320-380 px scan. Rejected: shorter copy, accepting the overflow (both DEC-190); a one-sided minimum
    (DEC-55). Taller Source chart confirmed by product-owner (DEC-190 amended: a least plot height
    for a title's longest word); least height 3rem decided by tech-lead. Tests:
    `LineCount_SourceDiscreteAt320WithMinPlot_FitsInThreeLines`,
    `Chart_SourceMinPlotRem_CoversLongestWordOfEitherSourceTitle`, `ChartTitleWidths_EveryYTitle_HasAChartRow`.
    Follow-up (tech-lead, 2026-10-20): the ui-check's script-on `source-canvas-match` (1 px canvas vs SVG) is
    removed; the script-on `source-min-plot` (canvas Source plot >= 3rem) stays. The canvas Source plot sits
    8 px higher than the SVG's (the canvas adds PadTop once above the first plot, while each SVG chart frame
    has its own `pt-2`) and is about 1.5 px taller (the canvas sizes the y-label column from the widest
    measured label, the SVG from `YLabelChars` in ch); measured 360 px canvas 195.0/53.0 vs SVG 203.6/51.5,
    320 px 175.0/50.0 vs 183.6/48.0 (top/height). Both predate Q-025, apply to LAB02 and LAB03 alike, and are
    accepted as a hand-off residual (as in item 22). Making the canvas mirror the SVG (PadTop before the
    second plot, the y-label column from char count x ch) is left to a follow-up Tier 1 spec (a planned-work
    marker in 05-BFF-Topology at merge). Rejected: a 1 px match within Q-025 (out of scope, changes other labs).
25. **Task 19 finding (tech-lead), 2026-10-20.** LAB04's shared Theory wrapper became one focusable scroll
    box taller than the space above the dock at 320 px and 360x480 (F01 acceptance 1). Decided: each
    formula scrolls in its own `.quant-formula` box (overflow-x auto, overflow-y hidden, padding-block
    0.375rem); no wrapper scrolls; LAB06/07 included as a shared F01 fix; the ui-check checks the dock on
    LAB06/07 through `DOCK_LABS`; host guard `Get_LabPages_TheoryFormulasEachScrollOnTheirOwn` - task 20.
    Rejected: a larger scroll-padding (cannot fit a box taller than the space); a max-height on the
    wrapper (a nested vertical scroller).
26. **Task 17 finding (tech-lead), 2026-10-20.** `NumberFormat.Prose` had no `Real`, so `Real` values in
    LAB04/LAB05 sans sentences kept U+202F (LAB05's Δ in the summary reaches 4 digits). Decided: add
    `Prose.Real` and use it at every sans-sentence `Real` call site in LAB04/LAB05 - under DEC-183 the place
    decides the separator, not the magnitude; `Prose` holds every `NumberFormat` member used in sans text;
    output is identical under 4 integer digits and no call site depends on a range argument - task 21.
    Rejected: a recorded residual (a known DEC-183 contradiction for a few lines); only the sites that can
    reach 4 digits (a range argument that breaks when input limits change).
27. **Task 19 finding (tech-lead), 2026-10-20.** Manual check 3: l2-scrub-10k p95 1.07-1.10 x base; the
    inline `--quant-range-fill` re-rendered on every scrub input costs one style recalc per update (~1 ms
    at x6). First decided: paint the fill from the thumb (a left-outset border-image band clipped by the
    input) - built and rejected: in Chrome 155 the band is clipped by the input's rectangular box and
    paints a square stub over the track's rounded left end and its edge, and no Blink-safe clip keeps it
    inside the pill without notching the thumb at the minimum. Decided: the fill stays the inline
    `--quant-range-fill` (decision 13): a thumb-painted fill cannot keep the track's rounded left end in
    Blink, and its ~1 ms per update at x6 (l2-scrub-10k ~1.07-1.10 x base, p95 well under ENG-62's
    100 ms) is the accepted cost of F05's fill. Manual check 3 reads the median of the three p95s per
    side; l2-scrub-10k is accepted up to 1.10 x base, drag-mu-5k keeps 1.05. Rejected: a square left end
    of the fill (a visible defect on the most-used control to save ~1 ms); a thick pill-shaped track
    holding the thumb (a redesign, not a fix).
    Follow-up (tech-lead), 2026-10-20: drag-mu-5k 1.075 x base by median p95 (75.7 vs 70.4 ms; p50
    54.9 vs 52.0). Input dispatch is unchanged; the extra cost is in the animation frame (+1.8 ms) and
    style/layout (+1.0 ms), probably the readouts re-rendered per frame with LabTip (t11) - the cost of
    F03/F08, not of the range styling, inside the DEC-68/DEC-180 drag residual (under 1 ms
    unthrottled). drag-mu-5k is accepted up to 1.10 x base. Rejected: a bisect and a Lab01Readouts
    restructure (out of proportion). A later LAB01 drag-cost spec would first keep Lab01Readouts' static
    names from rebuilding on every Flush, then memoize yTitleLines per (font, text, span).
