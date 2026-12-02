# Q-047 - Lab stage hand-off and focus order

- **Status:** Implemented
- **Tier:** 1, with a Plan
- **Services:** Quant (Quant.Web: the stage module `wwwroot/js/lab-stage/core.js` and its kinds,
  `Text/ChartTitleWidths.cs`, every `Lab*Lab.razor`; `test/Quant/ui-check/`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/status.md

Tier 1: inside Quant.Web and its ui-check. As in Q-027, a change to the CSP (BuildingBlocks.Bff
`ContentSecurityPolicy`), `StageLayout.Version`, a packed layout or geometry header table (index,
length, value range or meaning), or a Quant.Bff hosting file raises it to Tier 2 (T7).

Sibling of **Q-045** (the axis audit). They run in parallel; **Q-047 merges first**, and Q-045 rebases
onto `main` before its review round and switches its gutters to `labelColumnPx` (T6). The LAB02 σ = 0
summary is a Tier 0 PR.

## Problem

Three open items of `docs/Architecture/quant/status.md`, *Not yet implemented*:

1. **Q-026 was never verified.** PR 150 (`d941542c`, `d24bd3ec`, `890460d1`) merged without review,
   ui-check or browser pass. Its LAB06/LAB07 `ChartTitleWidths` entries (`Text/ChartTitleWidths.cs:39-49`)
   are estimates; ui-check marks LAB06 and LAB07 `dockOnly` (`check.mjs:108-109`), so `casesFor`
   (`:246`) never measures them.
2. **The canvas stage is not the height of the SVG prerender** (8-32 px on LAB02-LAB07), a layout
   shift when the stage goes live:
   - `measure()`'s paired branch (`core.js:1420-1436`) puts `PadTop` once above the first plot;
     each SVG chart frame has its own `pt-2` (`Lab02StageSvg.razor:340`, `Lab03StageSvg.razor:203`);
   - the canvas y-label gutter is the widest label measured in px (`core.js:1385-1388`,
     `measureSmallPair()` `:1636-1639`, and the kinds' own measures), while the SVG reserves
     characters times `Lab01ChartModel.CharRem` (`Lab02StageSvg.razor:175,344`, `Lab11StageSvg.razor:256-257`);
   - LAB04's stack caption row is `PadTop + captionLine` = 25.9 px on the canvas (`intervals.js:170`)
     against `pt-2` + `h-5` + `mb-1` = 32 px in the SVG (`Lab04StageSvg.razor:330-349`).
   No ui-check case compares the two; LAB03's script-on Source match was removed (`check.mjs:1053-1056`).
3. **Focus order**: on LAB01-LAB12 the island's DOM order is Share, notices, stage, readouts, dock
   (`Lab02Lab.razor:9-14,64-75`), so Tab reaches the readouts before the parameter panel.

## Outcome

- LAB06's and LAB07's y-title width entries are browser measurements; ui-check runs the y-title and
  math cases on both labs with none failing.
- At the hand-off every lab's live stage has the prerender's height, checked by ui-check.
- On every lab the DOM, reading and focus order is inputs before outputs (DEC-415).
- Q-026's change has had a code, security, UI and UX review and a browser pass.

## Out of scope

- Axis ranges, end labels and tick bands: Q-045.
- LAB02's chart summary at σ = 0: a Tier 0 PR.
- Island retention on same-page navigation: a later framework spec (`status.md`).
- A LAB08-LAB12 stage that needs more than the gutter and pad alignment below: a follow-up spec (T5c).

## Contracts

No `*.Sdk` surface. Rules, each named by its ID in tests and commits.

### Q-026's verification (V)

- **V1.** `LABS` in `check.mjs` drops `dockOnly` for `lab06` and `lab07`: they run `Q025_SCRIPT`
  and `Q025_NOSCRIPT` at `Q025_WIDTHS` and `scrubber-width`, like LAB01-LAB05; `lab06` gets
  `scrubberState: 'steps=10000&t=0'` (LAB06 has no n, `Lab06.cs:46-63`), `lab07` keeps
  `SCRUBBER_STATE` (`n=100000&t=0`).
- **V2.** Every LAB06 and LAB07 entry in `ChartTitleWidths` (`Lab06Text.StageAxisY`,
  `PositionsAxisY`, `TimeAxisY`; `Lab07Text.SquareAxisYHitOrMiss`, `SquareAxisYMeanValue`,
  `ConvergenceAxisY`, `SpreadAxisY`) is the browser measurement rounded up to 0.05 em. Since
  `ytitle-width-table` prints only on a miss (`check.mjs:559-562`), it also reports the measured
  L/W2/W3 of every LAB06/LAB07 title on every run, script off at 360 px in the default state; the
  comment at `:39-42` says "measured in the browser (spec Q-047)".
- **V3.** The `/implement` review round covers Q-026's diff (`1439e042..890460d1`) with this spec's,
  by the code, security, UI and UX reviewers; a blocker or major finding in Q-026's files is fixed
  here, a minor one becomes a `status.md` follow-up item.
- **V4.** `test/Quant/ui-check/README.md` names the twelve labs it covers.

### The hand-off (H)

- **H1.** `core.js` exports `labelColumnPx(texts)` next to `plain()`: `max(text.length) * CharRem *
  tokens.rootPx`, with `const CharRem = 0.45` commented "Mirrors Labs/Lab01ChartModel.cs CharRem".
  The SVG is the reference; the canvas mirrors it. No `tabular-nums`.
- **H2.** Every canvas y-label gutter of every kind is `labelColumnPx` of its labels: `measure()`
  (replacing `widest`, `:1385-1388`; LAB01, LAB02, LAB03), the three `widest(...)` in
  `measureSmallPair()` (`:1636-1639`), and every kind measure that sizes label columns by
  `measureText` (`walks`, `tests`, `capm`, `intervals`, `brownian`, `fourier`, `local-volatility`,
  `hedge`, `option-value`, `monte-carlo`, `monte-carlo-pricing`).
- **H3.** Each SVG frame with `pt-2` gets one `PadTop` above it on the canvas - one per frame, so LAB10's
  `HedgePriceRow` (three stacked plots in one frame, `Lab10StageSvg.razor:996`) gets one; the
  paired branch places the second plot at `PadTop + plotHeight + under + ChartGapRem * rem + PadTop`.
  The comment at `core.js:404-409` states the rule.
- **H4.** LAB04's stack caption row is 1.5 rem on the canvas: `measureIntervals` sets
  `plot.y = PadTop + 1.5 * rem`, and `drawStackCaption` centres the caption in the 1.25 rem row above
  the 0.25 rem gap.
- **H4b.** (review UI-1, main agent) H4's rule holds for every caption row of LAB05-LAB07 too: a
  caption row is 1.25 rem plus a 0.25 rem gap on the canvas, above the main plot and in the caption
  rows `walks`, `tests` and `monte-carlo` pass to `measureSmallPair`, and a small chart's heading row
  keeps the SVG's 0.25 rem `mb-1`; LAB07's caption rows reserve one line at every width, as Q-026's
  SVG does (UI-2).
- **H4c.** (review UI-1 residuals, main agent; the SVG is the reference) Side by side,
  `measureSmallPair` gives each frame its own `pr-3` (column = (chart + PadRight - ChartGap) / 2 -
  PadRight) and sizes each small plot by its own width, the row as tall as the taller frame; LAB05's
  families spacer in `Lab05StageSvg.razor` is the mono label column (`font-mono text-xs`), as its
  sibling power plot's.
- **H5.** ui-check case `handoff-height` (finding `Q047`) reads the stage's chart box, legend
  excluded: script off the SVG wrapper `[data-lab-stage] > div:first-child` (hidden once live),
  script on after the first paint `[data-lab-stage] > canvas` (as `Lab02Stage.razor:17-24`; all
  twelve stages share it); border-box heights equal within a new `HANDOFF_EPS = 1` px (`EPS` stays
  0.5), on LAB01-LAB12 at their default state, at 320, 360, 768 and 1280 px.
- **H6.** LAB03's script-on `source-min-plot` (F08) again also compares the canvas Source plot's
  height with the SVG's, within `HANDOFF_EPS`.
- **H7.** A LAB08-LAB12 lab still failing `handoff-height` after H2-H3 moves to a follow-up spec,
  noted in `status.md` (T5c).
- **H8.** Start gate, before code: one ui-check probe shows a measured label width <= chars *
  `CharRem` on every lab, the JetBrains Mono subset holds U+202F and U+2212, and every StageSvg
  plot frame named in H3 has its own `pt-2`; a miss is a spec commit before code. Gate result: frames
  pass (LAB10's hedge stack is one frame, H3); U+2212 and every label glyph are 0.6 em; U+202F is not
  in the subset and falls back to a narrower glyph (Consolas 0.55 em), so labels stay <= chars *
  `CharRem` and both views count characters alike - accepted, no font change (main agent).

### Focus order (F, DEC-415)

- **F1.** On LAB01-LAB12 the island's DOM order is Share, the paper (LAB08-LAB12), the tab strip
  or surface selector (LAB10, LAB11), notices, stage, the dock (`quant-lab-dock`: panel, then the
  playback bar where the lab has one), readouts, explanation. Each `Lab*Lab.razor` moves the dock before its readouts component and its
  header comment's reading-order list follows. No CSS `order`, no split dock.
- **F2.** From 1200 px the page without script is pixel-identical to `main`; with script it differs
  only by H's stage heights (review, main agent) (grid areas place every item;
  `.quant-lab-dock` is `display: contents`, `Styles/app.css:761-763,922-939`). Below 1200 px the
  playback bar, and without script the panel, sit under the stage above the readouts; the drawer
  and the pinned dock behave as today.

## Domain

None: Quant.Web's stage module, page markup, a text table and the ui-check tool.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- ChartTitleWidths_Lab06AndLab07Entries_MatchMeasuredValues       (V2: values pinned)
- ChartTitleWidths_EveryEntry_WidthsDescend                       (existing, stays green)

Kmg.Lumini.Quant.Bff.IntegrationTests
- Get_EveryLab_DockPrecedesReadouts                               (F1, theory over LAB01-LAB12)
- Get_EveryLab_ReadoutsPrecedeExplanation                         (F1)
```

ui-check, run by the main agent at the review round on a Release publish in Production with the CSP
enforced, output in *Results* (as Q-027), none failing: LAB06 and LAB07 every `Q025_*` case and
`scrubber-width` (V1, V2); `handoff-height` (H1-H5, H7); F08 with H6; every existing case.

Manual (main agent, headless Chrome), no console error or CSP violation:
- LAB06 and LAB07 at 320, 360, 768 and 1280 px in both themes (Q-026, `status.md`).
- LAB02-LAB07 at 320 and 1280 px in both themes, no visible jump when the stage goes live.
- LAB01-LAB12 at 1200 and 1440 px, script on and off, screenshot identical to `main` (F2).
- Tab order after Share (F1).

## Architecture docs at merge

- `quant/lab-framework.md`: *The stage module* - `labelColumnPx`, the pad rule and `handoff-height`
  (H1-H5); *The island and its prerender* - the reading order (F1, DEC-415). The `Lab*Lab.razor`
  header comments are updated in code.
- `quant/labs/*.md`: LAB04's caption row (H4); LAB06/LAB07 title widths measured (V2).
- `quant/status.md`: remove "Q-026's verification", Q-025's paired-chart offset and LAB04 caption
  residuals, and Q-027's stage-height and focus-order findings; add any H7 or V3 follow-up.

## Plan

0. **Start gate (main agent, before wave 1):** H8 - a scratch probe on a Release publish measures
   y-label widths against chars * `CharRem` on every lab, checks the font subset for U+202F and
   U+2212, and greps every StageSvg plot frame named in H3 for `pt-2`; a miss is a spec commit first.
1. **ui-check** (`test/Quant/ui-check/`): V1, V2's report line, V4, H5, H6 - the tool only.
2. **Stage module** (`wwwroot/js/lab-stage/core.js` and kinds): H1-H4 - one chain over the same
   files (helper, then every gutter, then the pads and LAB04's caption row).
3. **Focus order** (every `Lab*Lab.razor`, host tests): F1, F2.
4. **Measured title widths** (`Text/ChartTitleWidths.cs`): V2 - run task 1's `ytitle-width-table` on a
   Release publish, pin the LAB06/LAB07 entries; needs task 1's report line.

The review round (`/implement`) then runs ui-check (with `handoff-height`), the manual checks and V3's
reviewers over this branch plus Q-026's range; H7 and V3 follow-ups go to `status.md` at close-out.
Nothing is deployed in order; no migration; no SDK contract.

## Tasks

Wave 1: 1, 2, 3 - Wave 2: 4

- [x] 1. ui-check: `lab06`/`lab07` without `dockOnly` and LAB06's `scrubberState` (V1), the measured
  L/W2/W3 report line for LAB06/LAB07 titles (V2), the README's twelve labs (V4), `handoff-height`
  with `HANDOFF_EPS` (H5) and F08's canvas Source match (H6) - Depends on: none
- [x] 2. Stage module: `labelColumnPx` and `CharRem` (H1), every canvas y gutter through it (H2),
  `PadTop` per SVG frame in `measure()`'s paired branch with the `core.js:404-409` comment (H3),
  LAB04's 1.5 rem caption row in `measureIntervals`/`drawStackCaption` (H4); existing Web unit and
  host tests stay green - Depends on: none
- [x] 3. Focus order: every `Lab*Lab.razor` moves `quant-lab-dock` before its readouts and updates
  its header comment (F1, F2); tests `Get_EveryLab_DockPrecedesReadouts`,
  `Get_EveryLab_ReadoutsPrecedeExplanation` - Depends on: none - Mechanical: yes
- [x] 4. `ChartTitleWidths`' LAB06/LAB07 entries set to task 1's measured L/W2/W3 rounded up to
  0.05 em, the `:39-42` comment (V2); tests `ChartTitleWidths_Lab06AndLab07Entries_MatchMeasuredValues`,
  `ChartTitleWidths_EveryEntry_WidthsDescend` (existing) - Depends on: 1

## Review

review=full: code, security, UI and UX reviewers over this branch `24d2496a..02e93cad` and Q-026's
`1439e042..890460d1` (V3), each finding put to a skeptic. Round 2 (UI, `02e93cad..37e9c8ae`): PASS,
none; UI-1 and UI-2 closed. Security: PASS, none. UX: PASS, none.

| ID | Sev | Where | Problem | Disposition |
|---|---|---|---|---|
| UI-1 | blocker | kinds `walks.js`, `tests.js`, `monte-carlo.js` | LAB05-LAB07 canvas caption rows 17.9 px against the SVG's 24 px, and the small charts' heading `mb-1` missing: a 20-31 px jump at the hand-off | fixed e1734876 (H4b, H4c by main agent: caption rows, per-frame `pr-3`, own-width small plots, LAB05 families spacer, LAB04 miss column) |
| UI-2 | major | `monte-carlo.js:194` | below 768 px LAB07 reserved two caption lines on the canvas, the SVG one since Q-026 (+31.5 px) | fixed e1734876 |
| UI-3 | major | `check.mjs:1155` | the `handoff-height` selector missed LAB12, whose model line comes first | fixed 37e9c8ae (`div:first-of-type`) |
| UI-4 | major | `check.mjs:704,709,1123` | the Source plot reader counted the axis stroke | fixed 37e9c8ae |
| UI-5 | minor | `app.css:683-684` | the layout comment's order | fixed 37e9c8ae |
| CR-1 | minor | `check.mjs` `LABS` `lab07` | the mean-value title was never visited | fixed 37e9c8ae (`est=mean` state) |

Pre-existing, not fixed here (follow-ups in `status.md`): the tablet drawer keeps focus under it when
Tab leaves the panel (WCAG 2.4.11, `app.css:791-808`, UX round 1); LAB04/LAB07 grid lines continuous
in the SVG, dotted on the canvas; LAB07's convergence x labels show 1 000 on the canvas but not in the
SVG at 360 px (Q-045's axis-end work touches this axis); LAB08-LAB12 `handoff-height` (H7).

Results. ui-check on a Release publish of 37e9c8ae, Production, CSP enforced, Chrome 156: 1155 cases,
1136 pass, 19 fail - all `Q047` `handoff-height` on LAB08-LAB12 (H7), SVG/canvas px:

| Lab | 320 | 360 | 768 | 1280 |
|---|---|---|---|---|
| lab08 | 332.6/316.4 | 362.6/346.4 | 668.6/652.4 | 764.6/748.4 |
| lab09 | 551.4/515.4 | 621.2/575.4 | 639.1/622.9 | 735.1/728.7 |
| lab10 | 195.6/221.4 | 215.6/223.4 | 419.6/409.5 | 483.6/473.5 |
| lab11 | 398.7/402.5 | 413.7/417.5 | 724.1/701.8 | 836.1/813.8 |
| lab12 | 650.8/722.3 | 670.8/724.4 | 645.3/663.0 | pass |

Before the fix (round 1 on 02e93cad): 34 of 1124 failed. Measured title widths (V2, L/W2/W3 em ->
entry): Position S 4.583/3.766/3.766 -> 4.6/3.8/3.8; Probability 4.900 -> 4.9; Density 3.507 -> 3.55;
U₂ 1.069 -> 1.1; Height √(1 − U₁²) 7.493/4.204/3.089 -> 7.5/4.25/3.1; π̂ 0.715 -> 0.75. Manual: F1 Tab
order verified on all twelve labs (panel, playback, readouts); F2 script off at 1200/1440 px
pixel-identical to `main` 1b68b319 on all 24 pages, script on differing only by the stage heights (H).
Start gate H8: U+202F is not in the mono subset and falls back narrower (accepted).

## Open questions

- T7: tier? Tier 1 with a Plan, Q-027's Tier 2 triggers carried; decided by tech-lead (a Quant.Web-only change).
- T5a: canvas gutter by characters or by measuring? Characters via `labelColumnPx`, no `tabular-nums`; default proposed by tech-lead (the SVG cannot measure; mono font, deterministic; H8 checks the residual).
- T5b: the check? `handoff-height`, finding `Q047`, 1 px, four widths, default state; decided by tech-lead (border-box of the same element both ways).
- T5c: LAB08-LAB12? In, only where `handoff-height` fails; decided by tech-lead (shared measure code, their SVGs already use `CharRem`).
- T6: order with Q-045? Parallel, Q-047 merges first; decided by tech-lead (Q-045 then adopts `labelColumnPx`).
- P14: focus order? Option (a), dock before readouts on every lab; decided by product-owner, DEC-415 (inputs before outputs, DOM = visual order).
- V3 scope: which Q-026 review findings are fixed here? Blocker and major; minor to a `status.md` follow-up; decided by main agent (review protocol).
- H5 element: which box? The chart box, legend excluded - SVG wrapper vs canvas under `[data-lab-stage]`; decided by main agent (the legend is HTML outside both views).
