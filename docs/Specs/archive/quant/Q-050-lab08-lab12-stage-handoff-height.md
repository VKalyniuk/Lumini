# Q-050 - LAB08-LAB12 stage height at the hand-off

- **Status:** Implemented
- **Tier:** 1, with a Plan
- **Services:** Quant (Quant.Web: `wwwroot/js/lab-stage/core.js`, kinds `brownian.js`, `capm.js`,
  `option-value.js`, `monte-carlo-pricing.js`, `hedge.js`, `local-volatility.js`, `fourier.js`;
  `Lab10StageSvg.razor`, `Lab10HedgeChartModel.cs`, `Lab11StageSvg.razor`, `Lab11ChartModel.cs`,
  `Text/ChartTitleWidths.cs`; `test/Quant/ui-check/`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/quant/labs/lab08..lab12,
  docs/Architecture/quant/status.md

Tier 1: Quant.Web and its ui-check, as Q-047 (tech-lead). Q-047's Tier 2 triggers carry: a change to the
CSP, `StageLayout.Version`, a packed layout or geometry header table (index, length, value range or
meaning), or a Quant.Bff hosting file makes it Tier 2. Every kind reads the caption it shows from flags
already in its layout (tech-lead review).

Follow-up of Q-047 H7. Rule IDs below are named in tests and commits.

## Problem

ui-check's `handoff-height` (Q-047 H5) fails on LAB08-LAB12 at their default state (SVG/canvas px in
Q-047 *Review*, *Results*): a layout shift when the stage goes live. Read from the code:

1. **LAB08, LAB09 predate Q-047 H4b.** Their kinds reserve a bare `captionLine` (17.92 px) where the SVG
   has `h-5 mb-1` (24 px), drop the small heading's `mb-1` and draw headings at `plot.y - captionLine`
   (`drawTestsHeading`, `core.js:2315`): LAB08 -16.2 px at every width, also in `incr=on`.
2. **LAB09 small pair.** `measureSmallPair` reserves an x-title line (`core.js:1654-1659`) the
   decomposition chart lacks (`Lab09StageSvg.razor:507`); stacked, the canvas shares one y-title column
   (`core.js:1707-1728`) where the SVG steps each chart's own (`:171-174`); LAB08's and LAB09's
   `ChartTitleWidths` entries are estimates (`ChartTitleWidths.cs:49-66`).
3. **LAB10-LAB12 caption rows.** The kinds reserve captions the current parameters cannot show
   (`option-value.js:139-147`, `monte-carlo-pricing.js:207-213`, `hedge.js:303-306,348-349`,
   `local-volatility.js:363-380`, `fourier.js:366-369,388,398`); the SVG holds the caption shown in a
   `min-h-5` row. The canvas drops the headings' `mb-1` and LAB12 puts `tickRow / 2` where the SVG has
   `mb-1`. LAB12 is 71.5 px taller at 320.
4. **LAB11 scale column.** The canvas measures the end labels always with "≤ "/"≥ ", the SVG only when
   clipped (`Lab11StageSvg.razor:182,463`); the canvas puts the labels 10 px right of the bar, the SVG
   `gap-2`, 8 px (`local-volatility.js:374,635`).

## Outcome

- At the hand-off, LAB01-LAB12 live stages have the prerender's height within 1 px at 320, 360, 768 and
  1280 px, in every state G1 lists, checked by ui-check.
- Every caption row of LAB08-LAB12 is as tall as its tallest reachable caption (DEC-426), in both views.
- LAB08's and LAB09's y-title widths are browser measurements.

## Out of scope

- A caption row resizing on a parameter change: expected (DEC-426), never during playback.
- The other Q025 cases on the new hand-off states; LAB08/LAB09 stay `dockOnly`.
- `intervals.js`'s private caption constants (`:71-77`): a Tier 0 cleanup.
- Island retention, LAB11 release time, the tablet drawer: their own `status.md` items.

## Contracts

No `*.Sdk` surface. No new core helper: the kinds adopt Q-047 H4b's exports - `CaptionRowRem`,
`CaptionGapRem`, `HeadingMarginRem`, `captionRowPx`, `captionRowMiddle`, `drawCaptionInRow` - as
`walks.js:187,197,399-402` and `tests.js:179,185-204` do (tech-lead). The SVG is the reference.

### Start gate (G)

- **G1.** `handoffCases` runs each lab at its default state, each `states` entry and each new
  `handoffStates` entry (never `scrubberState`); `lab08` gets `handoffStates: ['incr=on']`, `lab09`
  `['raw=on']`. The case id carries the state (`atOf`'s form), `caseIds` lists every state, the state goes
  to `open` and `liveFor(state)`, and heights are keyed by lab and state.
- **G2.** `MEASURED_TITLES` becomes `[{ id, states }]`: lab06 `[null]`, lab07 `[null, 'est=mean']` (the
  mean-value square's title, as Q-047 V2; amended at G4 by tech-lead), lab08 `[null, 'incr=on']`,
  lab09 `[null, 'raw=on']`; a measuring visit of its own, script off at 360 px, prints the
  `# ytitle-measured` lines whatever `dockOnly` says.
- **G3.** One ui-check run on a Release publish before kind code records the SVG/canvas px per lab, state
  and width and G2's widths (*Review*, *Results*); the LAB08 and LAB09 estimated `ChartTitleWidths` entries
  are pinned to it, their "not yet measured" comments replaced (as Q-047 V2).
- **G4.** A spec commit before kind code if G3 shows a failure *Problem* does not explain within 1 px
  (LAB11's scale title stepping to 2-3 lines in the SVG, `:191,471`, is a candidate), a state whose two
  views show different captions (LAB10's DEC-54 caption, `Lab10HedgeChartModel.cs:445-449`), or no
  line-count residual left after pinning (A4 then dropped). G3's outcome: LAB10 Hedging opened Disabled
  is a failure *Problem* did not explain (B8 added); LAB11's scale-title candidate is refuted at G1's
  states; no G1 state shows the DEC-54 caption (*Review*, *Results*; tech-lead).

### LAB08 and LAB09 (A)

- **A1.** `brownian.js` and `capm.js`: a main plot at `PadTop + (CaptionRowRem + CaptionGapRem) x rem`;
  a chart under a heading row (LAB08's distribution, every small frame) adds
  `(HeadingMarginRem + CaptionRowRem + CaptionGapRem) x rem`, which the measure keeps on its metrics and
  passes to `measureSmallPair` and to every `drawTestsHeading`; captions draw at `captionRowMiddle(plot)`.
- **A2.** `measureSmallPair`'s positional arguments stay; one trailing options object carries A3 and A4.
- **A3.** Option `xTitle: [left, right]` (default both true): a plot without one reserves no title line
  under it. LAB09's decomposition has none.
- **A4.** Option `ownTitleColumns` (default off; on for LAB08 and LAB09). Stacked, each plot steps its own
  title lines and has its own gutter (`titleLine x lines + bothLabels + 2 x columnGap`), `x`, `w` and `h`;
  side by side, each title steps at a plot width computed from `bothLabels`, each gutter keeping its own
  labels (`Lab09StageSvg.razor:173-174,601-602`). LAB04 (`Widest`, `Lab04StageSvg.razor:250-256`) and
  LAB12 (own label column per plot) keep today's rule. `handoff-height` stays green on LAB04-LAB07, LAB10
  hedging and LAB12.

### LAB10-LAB12 (B)

- **B1.** (DEC-426) A caption row is as tall as the most lines any caption reachable for the current
  parameters wraps to (time-dependent text at its final value), at the SVG's wrap width:
  `max(CaptionRowRem x rem, lines x captionLine)`, then `CaptionGapRem x rem`. Without progress (LAB10
  Price, LAB11, LAB12) that is the caption shown. Playback never resizes a row; a parameter change may, in
  that frame. During a cross-fade each frame draws its caption with `drawCaptionInRow`, clipped to the
  target's row. The kinds' "always reserved" comments state B1.
- **B2.** `option-value.js`: heading, `HeadingMarginRem`, B1's row at the chart width; `captionRowOf`
  (`:262-264`) agrees; the caption drawn with `drawCaptionInRow` (`:241`).
- **B3.** `local-volatility.js`: heat plot under heading, `HeadingMarginRem` and B1's row, the caption
  drawn by `drawCaptionInRow` from x 0 across the chart width (the SVG's `col-span-5`); `drawPilledHeading`
  at `PadTop`; the slice top adds `HeadingMarginRem x rem`; `captionRows`, `captionRoom` go (`:406-407`).
- **B4.** (DEC-426) LAB11's scale label column is as wide as the widest tick label with the first in its
  "≤ " and the last in its "≥ " form, clipped or not, in both views; a prefix is drawn only when flagged.
  New `Lab11ChartModel.ScaleLabelColumnChars(IReadOnlyList<string> plainTexts)` (unprefixed tick texts;
  one text takes only the "≤ " form, as the SVG's `else if`) sets both `scaleRem` (`:182`) and the
  column's `ch` width (`:463`); `scaleTicks(..., true)` gets the same one-tick guard.
- **B5.** LAB11's canvas scale labels start `ColumnGapRem x rem` right of the bar.
- **B6.** `fourier.js`: the price row from `priceCaption(l, data, false)`; `measureSmallPair`'s caption
  callback gets `(plotWidth, columnWidth)` (`column` side by side, `chart` stacked), and the error row is
  `HeadingMarginRem x rem` + B1's row of the floor caption shown, wrapped at `columnWidth`; the integrand's
  is `(HeadingMarginRem + CaptionGapRem) x rem`; `clearance` goes; the draws sit in the new rows.
- **B7.** LAB10 Monte Carlo and Hedging: `monte-carlo-pricing.js` reserves per row only the caption the
  parameters show (convergence: measure-P, DEC-54 or both joined; distribution: no-diffusion when
  σ√T = 0); `hedge.js` reserves the error row's "before maturity at T" and "at maturity" captions and the
  spread row's step-zero, so-far-at-T and at-maturity captions (M >= 2) or the one-path caption (M = 1),
  each with its reference sentence; both adopt A1's heading and caption rows. New
  `Lab10HedgeChartModel.ReachableErrorCaptions` and `ReachableSpreadCaptions` (empty when disabled or
  compact) give the SVG `aria-hidden` `invisible` sizers in the caption's grid cell
  (`Lab10StageSvg.razor:1181-1185,1241-1245`), as `Lab05StageSvg.razor:638-644`.
- **B8.** (DEC-426; added at G4 by tech-lead) LAB10 Hedging, Disabled (flag bit 2): when no earlier frame
  on the stage had charts (`stage.hedgeYEnds` unset), `measureHedgeBox` returns a non-compact box
  `max(16 x rem, the disabled text's wrapped height)` - the SVG's `min-h-64` (`Lab10StageSvg.razor:959`) -
  with the disabled text drawn centred in it. After a frame with charts a Disabled frame keeps that
  frame's box, as today (`hedge.js:291-296`), so a σ drag shifts nothing; the first frame with charts
  after a direct Disabled open resizes the box in that frame, a parameter change (B1). `hedge.js:41-44`
  and `:257-258` state the rule.
- **B9.** (DEC-426; added at the manual check by tech-lead) LAB10 Hedging: the error histogram's y label
  column is max(widest label, 6) characters in both views (`Lab10HedgeChartModel.ErrorLabelChars`,
  `ErrorLabelMinChars = 6`, mirrored in `hedge.js` for the error frame only). 6 is the widest
  `ChartTicks.EndLabel`/`NumberFormat.Plain` text for ErrorYMax in [0.01, 100 000): "0.0ddd" or "dd ddd".
  DEC-73's rescale stays; playback no longer moves the gutter, the plot or the spread chart below. The
  spread chart's column is constant over playback (prefix axes over the ready paths, not the shown prefix).
  The same floor holds for each DEC-73 density axis of LAB10: the Monte Carlo tab's shared y label column
  (convergence and distribution, `Lab10StageSvg.YLabelChars`, `monte-carlo-pricing.js`) is at least
  `ErrorLabelMinChars` characters in both views, since the distribution's DensityYMax rescales over
  playback (measured at the manual check: 350.8 to 356.2 px at 320, 782.8 to 788.2 px at 1280).

### The check (C)

- **C1.** `handoff-height` passes within `HANDOFF_EPS` (1 px) on LAB01-LAB12 at every G1 state and width.

## Domain

None: Quant.Web's stage module, two SVG components and chart models, a text table and the ui-check tool.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
- ChartTitleWidths_Lab08AndLab09Entries_MatchMeasuredValues          (G3, Text/ChartTitleWidthsTests.cs)
- ChartTitleWidths_EveryEntry_WidthsDescend                          (existing, stays green)
- ScaleLabelColumnChars_EndLongerWithPrefix_CountsPrefixedForm       (B4, Lab11ChartModelTests.cs)
- ScaleLabelColumnChars_OneText_CountsAtMostFormOnly                 (B4)
- ScaleLabelColumnChars_Empty_ReturnsZero                            (B4)
- ReachableErrorCaptions_Enabled_HoldsBeforeAndAtMaturity            (B7, Lab10HedgeChartModelTests.cs)
- ReachableSpreadCaptions_ManyPaths_HoldsStepZeroSoFarAndAtMaturity  (B7)
- ReachableSpreadCaptions_OnePath_HoldsOnePathCaptionOnly            (B7)
- ReachableCaptions_Disabled_AreEmpty                                (B7)
- DensityLabelChars_NarrowerThanMinimum_ReturnsMinimum               (B9, Lab10MonteCarloChartModelTests.cs)
- DensityLabelChars_WiderThanMinimum_ReturnsWidest                   (B9)
- ErrorLabelChars_ShortLabels_ReturnsMinimum                         (B9, Lab10HedgeChartModelTests.cs)
- ErrorLabelChars_WiderThanMinimum_ReturnsWidest                     (B9)
- ErrorLabelChars_Empty_ReturnsMinimum                               (B9)
- ErrorLabelMinChars_WidestEndLabelInBand_FitsMinimum                (B9)
```

ui-check, run by the main agent at the review round on a Release publish in Production with the CSP
enforced, output in *Results*, none failing: `handoff-height` at every G1 state (A1-A4, B1-B7, C1); G2's
measured lines printed; every existing case.

Manual (main agent, headless Chrome), no console error or CSP violation:
- LAB08-LAB12 at 320 and 1280 px in both themes, default and G1 states: no visible jump when the stage
  goes live; captions centred in their rows.
- LAB10 Hedging and Monte Carlo at 320 and 1280 px playing from 0 to n: no caption row moves, one canvas
  height (B1, B7, B9).
- LAB10 Price at maturity 0 and LAB12 at n = 16: the caption row resizes in the frame of the change (B1).

## Architecture docs at merge

- `quant/lab-framework.md`: *The hand-off height* - G1's states, A3-A4, B1; the option value, Monte Carlo
  pricing, hedge, local volatility and Fourier kind tables (~`:767`, ~`:772`, ~`:798`, ~`:838`, ~`:859`):
  "always reserved" becomes B1.
- `quant/labs/lab08..lab12-*.md`: each lab's caption rows (A1, B2-B7), LAB10 the rule per tab, LAB11 B4;
  LAB08 and LAB09 titles measured (G3).
- `quant/labs/lab10-*.md` Disabled (~`:171`): keeps the height of the last frame that had charts; opened
  Disabled, 16rem, the prerender's (B8).
- `quant/status.md`: remove "LAB08-LAB12 stage height at the hand-off"; add any G4 follow-up.

## Plan

1. **ui-check** (`test/Quant/ui-check/check.mjs`): G1, G2 - the tool only.
2. **Start gate (main agent, between the waves):** G3 - one ui-check run with task 1's tool on a Release
   publish of the spec branch: SVG/canvas px per lab, state and width, and the LAB08/LAB09 measured title
   widths, recorded under *Review*, *Results*; G4 - a spec commit first on a surprise. The measured widths
   go into task 2's brief.
3. **Shared pair, LAB08, LAB09, LAB12** (`core.js`, `brownian.js`, `capm.js`, `fourier.js`,
   `ChartTitleWidths.cs`): one chain - `measureSmallPair`'s options and caption callback, then the kinds
   that use them.
4. **LAB10** (`option-value.js`, `monte-carlo-pricing.js`, `hedge.js`, `Lab10HedgeChartModel.cs`,
   `Lab10StageSvg.razor`) and **LAB11** (`local-volatility.js`, `Lab11ChartModel.cs`,
   `Lab11StageSvg.razor`) in parallel with 3: `hedge.js` keeps `measureSmallPair`'s defaults.

The review round (`/implement`) runs ui-check (`handoff-height` at every G1 state, C1) and the manual
checks. Nothing is deployed in order; no migration; no SDK contract.

## Tasks

Wave 1: 1 - start gate (G3, G4) - Wave 2: 2, 3, 4

- [x] 1. ui-check: `handoffCases` over the default, `states` and new `handoffStates` (`lab08` `incr=on`,
  `lab09` `raw=on`) with state-carrying case ids, `caseIds`, `open`/`liveFor(state)` and heights keyed by
  lab and state (G1); `MEASURED_TITLES` as `[{ id, states }]` with its own script-off measuring visit at
  360 px for lab06-lab09 (G2) - Depends on: none
- [x] 2. `measureSmallPair`'s trailing options `xTitle` and `ownTitleColumns` and its
  `(plotWidth, columnWidth)` caption callback with the `core.js:1644-1646` comment (A2-A4, B6);
  `brownian.js` and `capm.js` caption and heading rows (A1); `fourier.js` (B1, B6); LAB08/LAB09
  `ChartTitleWidths` entries pinned to the gate's widths (G3); ui-check `MEASURED_TITLES` lab07
  `[null, 'est=mean']` and its README line (G2 as amended); tests
  `ChartTitleWidths_Lab08AndLab09Entries_MatchMeasuredValues`, `ChartTitleWidths_EveryEntry_WidthsDescend`
  (existing) - Depends on: 1
- [x] 3. LAB10: `option-value.js` (B1, B2), `monte-carlo-pricing.js` and `hedge.js` (B1, B7, B8, A1's rows),
  `Lab10HedgeChartModel.ReachableErrorCaptions`/`ReachableSpreadCaptions` and the `Lab10StageSvg.razor`
  sizers (B7); tests `ReachableErrorCaptions_Enabled_HoldsBeforeAndAtMaturity`,
  `ReachableSpreadCaptions_ManyPaths_HoldsStepZeroSoFarAndAtMaturity`,
  `ReachableSpreadCaptions_OnePath_HoldsOnePathCaptionOnly`, `ReachableCaptions_Disabled_AreEmpty` -
  Depends on: 1
- [x] 4. LAB11: `local-volatility.js` caption and heading rows (B1, B3), the scale column and its gap
  with the one-tick guard (B4, B5), `Lab11ChartModel.ScaleLabelColumnChars` at `Lab11StageSvg.razor:182,463`
  (B4); tests `ScaleLabelColumnChars_EndLongerWithPrefix_CountsPrefixedForm`,
  `ScaleLabelColumnChars_OneText_CountsAtMostFormOnly`, `ScaleLabelColumnChars_Empty_ReturnsZero` -
  Depends on: 1

## Review

This spec's decision was drafted as DEC-424 and is DEC-426: spec Q-052 took DEC-424 and DEC-425 on main
first, so the merge with main renumbered it.

Mode `review=none` (owner's default): `security-reviewer` only, selected by the browser JavaScript the
range changes. Round 1 on `c66d717f..80be8e08` (the branch's merge-base): PASS, no findings - canvas
layout arithmetic only, no HTML sinks, script sources, storage, navigation or network. No round 2.

Found at integration, by ui-check and the manual checks, each fixed by an implementer and integrated:

| ID | Severity | Place | Problem | Disposition |
|---|---|---|---|---|
| C1-a | major | `capm.js` | LAB09 stacked: the scatter's x title wraps to two lines in the SVG, the canvas reserved one (canvas 19.6 px short at 320/360) | fixed (fix commit "LAB09 scatter x title wraps") |
| C1-b | major | `hedge.js` | LAB10 Hedging: the SVG's two small charts are separate frames (own gutter, own caption row); `measureSmallPair` shared both (3.5-3.7 px) | fixed: a kind-local `measureHedgePair` (no core helper, Contracts) |
| M1 | major | `brownian.js` `drawBrownianMoments` | LAB08 `incr=on`: `ReferenceError: xMin is not defined`, the stage stops; pre-existing on main, a G1 state | fixed: the axis starts at 0, as its map |
| M2 | major | `hedge.js`, `Lab10StageSvg.razor` | LAB10 Hedging at 320: the error histogram's gutter follows its rescaling y labels (DEC-73), playback took four heights | decided by tech-lead (B9, Q15), fixed |
| M3 | minor | `monte-carlo-pricing.js`, `Lab10StageSvg.razor` | LAB10 Monte Carlo: the shared label column grows one character over playback (5.4 px) | B9 widened (tech-lead), fixed |

Final run on `80be8e08` (Release, Production, CSP enforced, Chrome 156.0.8078.48): ui-check 1 227 cases,
0 failed, 88 of them `handoff-height` over every G1 state and width (C1); G2's measured lines printed,
LAB07 also at `est=mean`. Manual (headless Chrome): LAB08-LAB12 at every G1 state, 320 and 1280 px, light
and dark - no console error or CSP violation; LAB10 Hedging and Monte Carlo playing from t = 0 - one canvas
height each (848.2 and 1236.3; 350.8 and 782.8 px). The resize in the frame of a parameter change (LAB10
Price at maturity 0, LAB12 at n = 16) was checked only as loaded states, both passing `handoff-height`,
not by changing the control live.

### Results

G3 baseline, ui-check `--filter "(handoff-height|ytitle-measured)"` on a Release publish in Production,
commit 098db587, Chrome 156.0.8078.48: 88 cases, 50 failed, all Q047 `handoff-height` on LAB08-LAB12;
LAB01-LAB07 pass at every state and width.

SVG / canvas px, `handoff-height`:

| Lab, state | 320 | 360 | 768 | 1280 |
|---|---|---|---|---|
| lab08 | 332.6 / 316.4 | 362.6 / 346.4 | 668.6 / 652.4 | 764.6 / 748.4 |
| lab08 `incr=on` | 737.8 / 681.9 | 807.8 / 771.5 | 921.5 / 895.3 | 1049.5 / 1023.3 |
| lab09 | 551.4 / 515.4 | 621.2 / 575.4 | 639.1 / 622.9 | 735.1 / 728.7 |
| lab09 `raw=on` | 571.0 / 544.8 | 611.4 / 604.8 | 639.1 / 622.9 | 744.9 / 728.7 |
| lab10 | 195.6 / 221.4 | 215.6 / 223.4 | 419.6 / 409.5 | 483.6 / 473.5 |
| lab10 `tab=monte-carlo` | 350.8 / 402.3 | 380.8 / 414.4 | 686.8 / 684.5 | 782.8 / 780.5 |
| lab10 `tab=hedging` | 837.4 / 889.4 | 917.4 / 915.7 | 1076.2 / 1071.7 | 1236.2 / 1231.7 |
| lab10 `tab=hedging&maturity=0` | 256.0 / 882.4 | 256.0 / 944.5 | 256.0 / 1100.5 | 256.0 / 1242.6 |
| lab11 | 398.7 / 402.5 | 413.7 / 417.5 | 724.1 / 701.8 | 836.1 / 813.8 |
| lab11 `surface=implied` | 398.7 / 402.5 | 413.7 / 417.5 | 716.9 / 701.8 | 828.9 / 813.8 |
| lab11 `surface=error` | 398.7 / 402.5 | 413.7 / 417.5 | 720.5 / 705.4 | 832.5 / 817.4 |
| lab12 | 650.8 / 722.3 | 670.8 / 724.4 | 645.3 / 663.0 | pass |
| lab12 `n=16` | 650.8 / 722.3 | 670.8 / 724.4 | 645.3 / 663.0 | pass |

G2's measured y titles (L, W2, W3 in em; LAB06 and LAB07 match their pinned entries), and the LAB08 and
LAB09 entries they pin, rounded up to 0.05 em:

| Title | Measured | Pinned (was) |
|---|---|---|
| LAB08 paths "Price S" | 3.138, 2.321, 2.321 | 3.15, 2.35, 2.35 (3.9, 2.8, 2.8, overridden by LAB10's 4, 3, 3) |
| LAB10 hedge price "Price S" | shared with LAB08 | 3.15, 2.35, 2.35 (4, 3, 3), LAB08's entry |
| LAB08 distribution, increments "Density" | 3.507 | 3.55 (unchanged) |
| LAB08 moments | 15.481, 8.290, 5.836 | 15.5, 8.3, 5.85 (16.5, 9.3, 5.9) |
| LAB09 scatter, excess | 16.820, 9.198, 6.114 | 16.85, 9.2, 6.15 (17.5, 9.5, 6) |
| LAB09 scatter, raw | 12.648, 6.695, 5.169 | 12.65, 6.7, 5.2 (13, 6.5, 5) |
| LAB09 SML, excess | 15.989, 9.094, 6.010 | 16, 9.1, 6.05 (16, 9, 5.5) |
| LAB09 SML, raw | 12.545, 6.695, 5.169 | 12.55, 6.7, 5.2 (12.5, 6.5, 5) |
| LAB09 decomposition | 12.125, 5.994, 4.257 | 12.15, 6.1, 4.3 (12.5, 6.25, 4); W2 raised to L/2 |

G4 (tech-lead):
- LAB10 `tab=hedging&maturity=0`: the SVG shows the `min-h-64` disabled text, the canvas, with no earlier
  frame with charts, measures the full charts' box (`hedge.js:292-296,313-358`). Not in *Problem*: B8.
- LAB11: explained by *Problem* 3-4. Two headings' dropped `mb-1` (-8 px) and the caption row (canvas 1
  line at 768+, -6.08 px; 2 lines at 320/360, +11.84 px) give -14.08 and +3.84 (B3); the 10 px label gap
  narrows the heat plot by 2 px, -1 px at aspect 0.5 (B5); the default surface's 7.2 px is the "≤ "/"≥ "
  prefixes the SVG adds only when clipped (B4). The scale title steps one line in both views at G1's
  states (Local and Implied share it): the candidate is refuted; a residual near half a title line after
  B3-B5 reopens it.
- DEC-54: no G1 state is above the work level (Monte Carlo N = 20 000 < 50 000; Hedging M x n = H, not
  above), and Disabled shows no warning.
- G2 amended: lab07 also at `est=mean`, the measurement `Lab07Text.SquareAxisYMeanValue` is pinned to.
- G3 pins (at task 2): the table is keyed by text, so LAB10 Hedging's "Price S" shares LAB08's measured
  entry and its duplicate estimated line goes; a pinned W2 is max(measured, L/2) rounded up to 0.05
  (as LAB11's error scale title), so LAB09's decomposition W2 is 6.1.

## Open questions

- Q1: tier? Tier 1 with a Plan, Q-047's triggers carried; decided by tech-lead (no layout entry needed).
- Q2: caption rows - worst case or reachable? Reachable for the current parameters, the caption shown without progress (B1, B7); decided by product-owner, DEC-426 (Q-025 F22's rule).
- Q3: LAB11 "≤/≥" width - when clipped, or always? Always, both views (B4); decided by product-owner, DEC-426 (DEC-55).
- Q4: LAB09 title lines - canvas mirrors the SVG, or the SVG uses `Widest`? Canvas mirrors, opt-in (A4); default proposed by tech-lead.
- Q5: measure LAB08/LAB09 titles here? Yes, before A4 (G2-G3); decided by tech-lead (spec review M3).
- Q6: check only the default state? No, every G1 state; decided by tech-lead (a Share URL lands on any state).
- Q7: start gate? The extended check and one baseline run (G3-G4); default proposed by tech-lead.
- Q8: a new core helper? No, per-kind edits on Q-047's exports; decided by tech-lead.
- Q9: G2 mechanism - drop LAB09's `dockOnly`, or a measuring visit? A measuring visit (G2); decided by tech-lead (spec review H1).
- Q10: outgoing caption during a cross-fade? Each frame in its row, clipped to the target's (B1); default proposed by tech-lead.
- Q11: LAB10 Hedging opened Disabled (G4) - canvas to the SVG's 16rem, or SVG to the charts' height? Canvas (B8); decided by tech-lead.
- Q12: G2 drops LAB07's `est=mean` measurement - amend? Yes, lab07 `[null, 'est=mean']`; decided by tech-lead.
- Q13: "Price S" is LAB08's and LAB10 Hedging's key, LAB10's estimate overriding the pin - which wins? LAB08's measurement, LAB10's line removed; decided by tech-lead.
- Q14: LAB09 decomposition's measured W2 is below L/2, the table's floor - pin it how? max(measured, L/2) rounded up, 6.1; decided by tech-lead.
- Q15: LAB10 error histogram's gutter follows its rescaling y axis (DEC-73), so playback moves the rows below at 320 px - fix how? A fixed least label column of 6 characters, both views (B9); decided by tech-lead. Widened to the Monte Carlo tab's density axis, as tech-lead's answer provided for.
