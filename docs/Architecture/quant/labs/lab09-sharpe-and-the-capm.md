# LAB09 - Sharpe and the CAPM

What is implemented for LAB09 at `/labs/sharpe-and-the-capm`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB09 page** (spec Q-031, [archived](../../../Specs/archive/quant/Q-031-lab09-page.md); DEC-236..240 in
  [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  `Components/Pages/Labs/SharpeAndTheCapm.razor` has the literal route `/labs/sharpe-and-the-capm` (`Lab09.Slug`,
  DEC-237) and LAB08's page shape, the paper area over `Lab09Text.Paper` (Sharpe 1964, citation, plain text, no language
  note). Per lab, in `Labs/Lab09SharpeAndTheCapm/`, are `ILab09Computation` (adding
  `MarketExcess(period)` and `AssetExcess(period)`), `Lab09RunComputation`, `Lab09Result`,
  `Lab09Session` (`PeriodsPerSecond` 6, one item per period), `Lab09Axes` (the scatter's and the
  SML's ranges, held together), `Lab09StageFrame`, `Lab09ChartModel`, `Lab09Controls`,
  `Lab09LinkNotices`, `Lab09ReadoutRoll`, `Lab09StageSvg`, `Lab09StageLegend` and `Lab09Preview` -
  the fifth lab on Q-019's contract (DEC-113). Its text is `Text/Lab09Text` (copy in the archived
  spec's [copy file](../../../Specs/archive/quant/Q-031-lab09-page.copy.md)) and `Formulas.Lab09*`.
  - **Charts** (the CAPM kind, see *The CAPM kind's table* in [../lab-framework.md](../lab-framework.md)).
    The **scatter** as the stage at the 2:1 main-plot height with one always-reserved caption row:
    the first P months' (x_t, y_t) as dots, the newest in the highlight role, the true line dashed
    and the OLS line solid (only when beta-hat and alpha-hat are defined). Its axes come from the
    model values only (`Lab09Theory.MarketRange`/`AssetRange`, each upper end + R_f) and hold both
    the excess and the raw state, so `raw` translates dots and lines by R_f (a UX-12 morph) and
    never rescales; each line spans its own state's market range. With zero asset variance (beta 0,
    s_eps 0) y is `AssetMean` +- q s_x. Under it, side by side from 768 px: the **risk
    decomposition** (theory and sample stacked bars, systematic below, R² above each, y to 1.1 x the
    larger total or `1.1 s_x²` when both are 0) and the **Security Market Line** (the line
    `beta m_x` dashed, the five SML assets' dots with faint theory ticks, the studied asset in the
    highlight role; raw on adds R_f to all). The SML's ranges are a private helper of
    `Lab09ChartModel.AxesFor` (q = 3.09 standard errors around the true betas and means, widened to
    hold the line at both ends). A point beyond either chart's axes is not drawn, never clamped,
    and counted in that chart's caption.
  - **Stage rows** (spec Q-050, A1, A3-A4; *The hand-off height* in
    [../lab-framework.md](../lab-framework.md)): the scatter sits under one caption row,
    `PadTop + (CaptionRowRem + CaptionGapRem) x rem`, always reserved, and its x title wraps at the
    plot's width (`capmXTitleLines`); the decomposition and the SML each sit under a heading row,
    `HeadingMarginRem` and one caption row and its gap, captions drawn at `captionRowMiddle(plot)`.
    The pair is `measureSmallPair` with `xTitle: [false, true]` - the decomposition has no x title -
    and `ownTitleColumns`, each small plot stepping its own y title. The y titles' `ChartTitleWidths`
    entries are measured in the browser (spec Q-050, G3; the raw titles at `raw=on`).
  - **Points packed transformed**: `Lab09ChartModel` packs the shifted points itself (the CAPM
    kind's exception to DEC-217), reusing its buffers; header `[14]` SmlShift and `[15]` RiskFree let
    the module shift the SML and place each scatter line over `[XMin + SmlShift, XMax - RiskFree +
    SmlShift]`. A model drag over a complete run fills nothing; the axes are held for the drag and
    morph on release. Caps: preview, hold and refill 2 000 items per frame (the largest n).
  - **The percent panel**: the link and the parameters hold fractions per month (DEC-240); the five
    return controls (m_x, s_x, alpha, s_eps, R_f) show percent through
    `ControlSpec.DisplayScale` 100 and unit "%" (spec Q-044), steps held in stored units in
    `Lab09Controls`; n is a ladder 3 .. 2 000 in "months"; `raw` a checkbox.
  - **Level**: `Lab09.WorkWarningLevel` = 2 000, the largest n, so the page always computes in
    advance; the DEC-54 state (axes, true line, theory bar, SML line) remains for a lowered level.
  - **Copy decisions** (Q-031 *Open questions* 21): the DEC-54 summary says what is shown above the
    level; the live announcement gives alpha in percent with " %" and leaves the LAB09-2 label out
    when `AlphaSignificant` is null; the α̂ readout's third line is LAB09-2's label (four cases);
    the market symbols are written mₓ and sₓ, while s_ε and R_f keep the underscore.
  - **The SVG stand-in**: the circles in one `<g>` carrying class and opacity, each `<circle>` with
    whole-unit cx, cy and r; the lines with two decimals. Budgets: 256 KB at `n=2000&t=2000`, 128 KB
    for the card.
  - **The card preview.** `Lab09Preview` opens the hero query `v=1&s=3f9a01c2` (the defaults, 120
    dots, both lines), runs it to the end and shows the compact scatter; `LabPreview` switches to it
    on `Lab09.Id`.

## Engine tests

- **LAB09 definition, link and theory** (spec Q-030). `LabDefinitionTests`, `PresetTests`,
  `LabLinkFormatTests`, `LabLinkParseTests` and `Lab09ParametersTests` check the keys `mx`, `sx`,
  `beta`, `alpha`, `se`, `rf`, `n`, `raw` (fractions per month, DEC-240), their ranges and
  defaults, the four presets and five Try this items with their full `Values`, the work level
  2 000 and the SML betas {0.5, 0.8, 1.0, 1.5, 2.0}. `Lab09TheoryTests` check the variance split,
  R² (`NoSpread` at beta 0 and s_eps 0), the asset mean, the raw intercept, the SML and the ENG-52
  ranges, and that `Lab09Theory.For` equals a snapshot's `Theory`.
- **LAB09 golden runs and regression statistics** (spec Q-030). `Lab09RunTests` pins two fixtures,
  seed `3f9a01c2`, as engine v1: the defaults (n 120) and (beta -0.5, alpha 0.01, se 0, n 20):
  `MarketShock`, `AssetShock`, `MarketExcess` and `AssetExcess` at periods 0, 1, n/2 and n - 1, and
  every snapshot estimate at progress 1, 2, 3, n/2 and n, doubles at relative 1e-12, with a
  golden-margin assert (no alpha p-value within 1e-9 of 0.05). The readouts are checked against a
  direct two-pass OLS in the test at se >= 0.01, and by exact identities at se 0 and subnormal se
  (R² exactly 1, alpha exactly the true alpha). The statistical tests reuse one `Unfilled` run over
  seeds 0..399 at the defaults: the mean of beta-hat and alpha-hat and of each SML mean within four
  standard errors, the mean reported beta standard error within 15 % of beta-hat's spread over
  seeds, and the share of significant alphas within four binomial standard errors of 5 %. Sequence
  tests compare against a new run: a model or view change computes nothing, an n growth draws only
  the new periods, a seed change redraws.

## Manual browser checks

- **The LAB09 page** (spec Q-031). Unit tests (`Lab09ChartModelTests`, `Lab09ControlsTests`,
  `Lab09LinkNoticesTests`, `Lab09ReadoutRollTests`, `Lab09SessionTests`, `Lab09StageFrameTests`,
  `Lab09StageSvgTests`) pin the CAPM kind's packing and both-states axes, the percent controls, the
  session's caps and transitions, the readouts and LAB09-2's label; `StageLayoutTests` covers kind 9
  and version 10. Host tests (`QuantBffHostTests.Lab09`) check the server-rendered page - title,
  paper, formulas, the disabled prerendered controls, a query's state and an invalid query's
  notice, the noscript notice, nonce, noindex and no cookie, the prerendered scatter, decomposition
  and SML, the circles in one group, the percent control's field and range, no work warning at the
  defaults, no measure badge - and the SVG budget (256 KB at n 2 000); `.HomeLabs`, `.Shell` and
  `.MethodologyAbout` check the catalogue card (at most 128 KB), the Labs menu and Methodology.
  ui-check gains `lab09`. `measure.mjs` gains `PAGE09` and `l9done(n)` with the `l9-` cases: the
  drags (`l9-drag-beta-default`, `l9-drag-se-default`, `l9-drag-beta-max`), `l9-flick-n-max`,
  `l9-seed-max`, `l9-playback-64x-default`, `l9-step-max`, `l9-reopen-default`, `l9-memory-max` and
  the N* probes `l9-ns-{n,seed}-{1200,600,360}`.
  Measured at x6 (Release publish, Production, median of 3), both 2 000 cases pass ENG-61's 500 ms -
  the n flick in 299 ms, a seed change in 410 ms - so the work level stays 2 000 (N\* = the largest n,
  the notice unreachable); the model drags' p95 of 73-87 ms is DEC-68's residual (DEC-180). ui-check
  `lab09` passed at 320-1920 px. The times and the other cases are in the archived spec's *Review*.
- **Not yet run** (spec Q-031, *Review*): the hand checks of its manual check 1 - both themes, reduced
  motion, the drags and the release morph, presets, Try this, playback, Share, the card's first look -
  and check 2, browser readouts against desktop .NET at three states (rule 7).

## Current state

- ✅ The LAB09 page at `/labs/sharpe-and-the-capm` (spec Q-031): server-rendered with its island prerendered as inline SVG - the CAPM scatter with the true and fitted lines, the risk decomposition and the Security Market Line - then live on the Canvas 2D stage through layout table version 10 and its CAPM kind; the percent panel; the paper header (Sharpe 1964); LAB09 in the catalogue after LAB08 under Quantitative Finance with its card preview, the Labs menu, About's *Available now* and *Next*, and Methodology (`StreamsLab09`, `Regression`); `Lab09.WorkWarningLevel` = 2 000. Checked by host and unit tests and the spec's review round (spec Q-031, *Review*).
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/sharpe-and-the-capm`, `/es/labs/sharpe-and-the-capm` and `/uk/labs/sharpe-and-the-capm`; `Lab09TextEs`/`Lab09TextUk` translate the lab, `LabText`'s and `FormulaText`'s translations (spec Q-060) its shared words and its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- The engine (spec Q-030): `Lab09`, `Lab09Parameters`, `Lab09Theory`, `Lab09Run`, `Lab09Snapshot` and the internal `Lab09Sums` in `src/Quant/Kmg.Lumini.Quant.LabEngine/Labs/Lab09SharpeAndTheCapm/`; the generation is in [../../01-Solution-Structure.md](../../01-Solution-Structure.md), *LAB09's generation*. The link format and engine v1's LAB09 values are fixed.
- ⏳ Not yet verified by hand: manual checks 1 (in part) and 2 of spec Q-031 - see *Manual browser checks*.
