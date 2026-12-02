# LAB08 - Bachelier and Brownian motion

What is implemented for LAB08 at `/labs/bachelier-and-brownian-motion`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB08 page** (spec Q-029; DEC-216..232 in
  [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  `Components/Pages/Labs/BachelierAndBrownianMotion.razor` has the literal route `/labs/bachelier-and-brownian-motion`
  (`Lab08.Slug`, DEC-206) and LAB07's page shape; the island `Lab08Lab` renders Share, then the paper
  area (`LabPaper`, see [../lab-framework.md](../lab-framework.md), *The paper area*), then the notices and the stage. Per lab, in
  `Labs/Lab08BachelierAndBrownianMotion/`, are `ILab08Computation` (adding `Brownian(j, k)`,
  `BrownianMeanAt(k)` and `BrownianVarianceAt(k)`) and `Lab08RunComputation`, `Lab08Result`,
  `Lab08Session` (on `LabSession`), `Lab08StageFrame` (on `LabStageFrame`), `Lab08ChartModel`,
  `Lab08Controls`, `Lab08LinkNotices`, `Lab08ReadoutRoll`, `Lab08StageSvg`, `Lab08StageLegend` and
  `Lab08Preview` - the fourth lab on Q-019's contract (DEC-113). Its text is `Text/Lab08Text` and
  `Formulas.Lab08Theory`; LAB08 is the first lab in the Quantitative Finance group.
  - **Charts.** The **paths chart**: x time in years [0, T], y price over its own parameter-fixed
    range, the envelope over the run of S0 + νt ∓ 2.5σ√t (DEC-229; [50, 150] at the defaults), so the
    ±2σ√t band spans at least 80 % (DS-18); the first 200 paths, path 1 highlighted, the mean line and
    the band, the zero line only when 0 is in range (DEC-218), and with `gbm` on the GBM twins dashed
    under the paths - path 1's in `highlight`, the others `text-muted` at the `--quant-twins-alpha`
    token (1 light, 0.7 dark); at S0 = 0 the overlay is undefined and the caption, the chart summary
    and the checkbox's description say "The GBM overlay needs S₀ > 0." (DEC-209, DEC-231). The
    **Distribution of Sₜ** under it: 40 bars over DEC-210's 99.8 % envelope, its own x range (not the
    paths range), the normal curve at the current step, the below-0 tint and the ◂ below / above ▸
    counters. With `incr` on, **Shocks Z** (40 bins on [−4, 4] against N(0, 1)) and **Moments of Wₜ**
    (y [−0.1T, 1.1T] of the held horizon) side by side from 768 px (DEC-220, DEC-228). Every value
    axis carries DS-20's end labels.
  - **Stage rows** (spec Q-050, A1; *The hand-off height* in [../lab-framework.md](../lab-framework.md)):
    the paths plot sits under one caption row, `PadTop + (CaptionRowRem + CaptionGapRem) x rem`,
    always reserved; the distribution, increments and moments charts each sit under a heading row,
    `HeadingMarginRem` and one caption row and its gap, and every caption draws at
    `captionRowMiddle(plot)`. The increments and moments pair is `measureSmallPair` with
    `ownTitleColumns`, each plot stepping its own y title. The y titles' `ChartTitleWidths` entries
    are measured in the browser (spec Q-050, G3; the moments title at `incr=on`).
  - **Model changes compute nothing.** The chart model packs the unscaled sums B, read only on a
    seed, M or K change or new grid points; the module transforms them (see the Brownian kind), so an
    S0, σ, ν or T drag repacks no path point; the axes are held for the drag and morph on release
    (DEC-218). `steps` (Structure) cross-fades and clamps the step; `paths` grows; the seed
    cross-fades. Caps: preview 10 000, hold and refill 50 000 items per frame (one step at M 5 000).
  - **Level and sizes** (DEC-232): `Lab08.WorkWarningLevel` = 100 000 (DEC-53's floor; both N* probes
    missed, see *Current state*), default K 250, M 400, every Try this at or below the level; above it
    the page holds with the work warning and the NoData state (DEC-54).
  - **Reopen.** As LAB07, the island hands its warm model, updated for the shown result, to the stage
    frame (`Lab08StageFrame(session, model, compact)`), so the first frame reads no sums.
  - **The SVG stand-in** (DEC-227): whole-number viewBox coordinates, no transform; 201 points per path
    in the prerender, 101 with the GBM twins, 51 in the browser's render and the card; the card draws
    no twins. Budgets: 512 KB for the stage at the defaults and at `try-gbm-diverges`, 128 KB for the
    card.
  - **The card preview.** `Lab08Preview` opens `v=1&s=3f9a01c2&paths=200`, runs it to the end and shows
    the compact paths (paths, band and mean only), with the live canvas once the stage module loads;
    `LabPreview` switches to it on `Lab08.Id`.

## Engine tests

- **LAB08 golden runs and Brownian statistics** (spec Q-028). `Lab08RunTests` pins two fixtures,
  seed `3f9a01c2`, as engine v1: explicit (K 250, M 1 000), not re-pinned if the default M changes,
  and (s0 10, sigma 20, nu 5, K 50, M 20): `Brownian`, `Price` and `TryGbmPrice` for three paths at
  four steps and every snapshot value with every price and increment count, doubles at relative
  1e-12 (absolute 1e-11 for `|B| < 1`), counts exact after the golden-margin asserts (no `Z` within
  1e-9 of an increment edge, no `S_k` within 1e-9 of a price edge or of 0). LAB08-2 pools the
  defaults over seeds 0..3 (1 M draws): the mean of `S_K` and its sample variance within four
  standard errors, `Var(s^2) = 2 (sigma_abs^2 T)^2 / (N - 1)` with N the pooled count. A drift pool
  (s0 10, sigma 20, nu 5, K 100, M 500, seeds 0..9) tests the share with `S_K < 0` against
  `Phi(-0.75)` and each of the 42 increment cells within four binomial standard errors, since at
  the defaults `Phi(-5)` leaves the share test no power. Sequence tests compare against a new run:
  a model change computes nothing, a K growth draws only the new steps, an M change re-folds.

## Manual browser checks

- **The LAB08 page** (spec Q-029). Unit tests pin the Brownian kind (`Lab08ChartModelTests`: the
  packed sums, the integer grid, the 2.5σ paths envelope with the band at >= 80 % of it at ν -50, 0
  and 50, the distribution's own held range, the cached moments and end slot so a model change re-reads
  no sum, the GBM header at S0 = 0, DS-20's end labels, the stand-in caps 201/101/51), the session
  (caps, held axes, transitions, model drags filling nothing), the stage frame (the warm model's first
  frame reading no sums), the readout roll and the copy; `StageLayoutTests` covers kind 8 and version
  9. Host tests (`QuantBffHostTests.Lab08`) check the server-rendered page - title, the paper header's
  single closed `<details>` with "1900 · About the paper", each paragraph once inside it, the
  citation as plain text without script, the `[grid-area:paper]` root after Share; see
  [../lab-framework.md](../lab-framework.md), *The paper area*), the
  prerendered paths and distribution, increments at `incr=on`, the GBM reason in the summary and
  under the checkbox at `s0=0&gbm=on`, at most 200 paths with the caption, the NoData prerender above
  the level, nonce, noindex and no cookie - and the SVG budgets: the stage at most 512 KB at the
  defaults and at `try-gbm-diverges`, the card at most 128 KB. `PaperViewsTests` reads `app.css` for
  the absence of a per-breakpoint paper rule; `TokenContrastTests` checks the twins' alpha token in both themes.
  ui-check gains `lab08` (dock checks) and its formula-fit check covers LAB08's Theory. `measure.mjs`
  gains `PAGE08` and `l8done(K, M)` with the `l8-` cases: the drags (`l8-drag-sigma-default`,
  `l8-drag-horizon-default`, `l8-drag-sigma-gbm-default`), the seed change, 64x playback, Step at the
  maximum, the reopen and memory cases, and the N* probes `l8-ns-{paths,seed,shrink}-{100k,250k,500k}`
  (a paths flick, a seed change and a paths shrink, each read from the last input). The first
  measurement is recorded in spec Q-029's *Review*; the re-measurement after its levers was not run
  (the user's decision of 2026-10-20) and is the follow-up named in
  *Current state* below.

## Current state

- ✅ The LAB08 page at `/labs/bachelier-and-brownian-motion` (spec Q-029): the first quantitative-finance lab. Server-rendered with its island prerendered as inline SVG - the paths chart (the first 200 of M Brownian price paths, path 1 highlighted, the mean line and the ±2σ√t band on the 2.5σ envelope, the zero line when in range, the GBM twins with `gbm` on) and the Distribution of Sₜ on DEC-210's 99.8 % envelope, with Shocks Z and Moments of Wₜ side by side under them when `incr` is on - then live on the Canvas 2D stage through layout table version 9 and its Brownian kind, the module transforming the packed sums so model drags fill nothing; the paper header (Bachelier 1900, a closed `<details>` below 1200 px); LAB08 in the catalogue under Quantitative Finance with its card preview, the Labs menu, About's *Available now* and *Next*, and Methodology; `Lab08.WorkWarningLevel` = 100 000 with default M 400 (DEC-232). Checked by host and unit tests and by the round-1 code, security, UI and UX review (spec Q-029, *Review*), with ui-check's LAB08 cases; the performance levers applied after the first measurement were not re-measured (see the item below). See *The LAB08 page* under *Quant frontend (Blazor Web App)*.
- ✅ **Offered in en, es and uk** (translation by the recipe): `/labs/bachelier-and-brownian-motion`, `/es/labs/bachelier-and-brownian-motion` and `/uk/labs/bachelier-and-brownian-motion`; `LabTextEs`/`LabTextUk` and `Lab08TextEs`/`Lab08TextUk` translate the lab and `FormulaTextEs`/`FormulaTextUk` its formulas' words. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ Not yet implemented: **LAB08's x6 misses and performance optimisation** (spec Q-029, *Review*, *Results*; 3 repeats, Release, idle rAF 31.3 ms - about 1.75x the 17.5-18 ms of earlier sessions, so read against same-session controls). **First measurement**, before the levers: the N* probes at 250 000 (K 250, M 1 000) - paths flick 1 055 ms, seed change 880, paths shrink 390 - and at 100 000 (K 250, M 400) - flick 567, seed 644, shrink 504 - against ENG-61's 500 ms, so both missed and the level is DEC-53's floor of 100 000; the drags at the defaults `l8-drag-sigma-default` 151 ms and `l8-drag-horizon-default` 167 ms p95 against 33 (same-session `l6-drag-p-default` 99; the horizon release's 4-7 draws are DEC-218's morph, not a refill); `l8-step-max` 118 ms against ENG-62's 100; `l8-playback-64x-default` 121 ms; `l8-reopen-default` 1 551 ms to final draw, longest task 1 377 ms, against Q-012's 1 100 / 950 (902.1 / 315.0 since spec Q-053 keeps the island, DEC-427) (same-session `l4-reopen-default` 904 / 757). **The levers** - default M 400 (DEC-232), `HoldItemsPerFrame` 50 000 and LAB07's warm-model reopen hand-over - **were applied but not re-measured**: the user decided on 2026-10-20 to merge without the re-measurement and to optimise later. So ENG-61 at DEC-53's floor is unverified and possibly missed - LAB08 would be the first lab to miss at the floor (LAB06 passed at 385.8 ms, LAB07 at 458.4) - and the reopen gate is unverified. **The follow-up spec**: re-measure at 100 000 with same-session controls (`l6-ns-paths-100k`, `l4-reopen-default`), the seed case read on its warm clicks (click 1 is DEC-180's cold-first-click residual); then levers on the per-frame fixed cost (the final draw is about 150 ms at x6), the caps, and DEC-180's parked levers - AOT or a compute worker (LAB08 is a named worker candidate); if a 100 000 case still misses, the owner chooses (tech-lead's framing): accept it as a named x6 residual under DEC-180, allow LAB08 below the floor (level 50 000, default M 200; changes DEC-53 for one lab), or hold for a lever spec. The drags (DEC-68), 64x playback, Step at 1 000 x 5 000, the hold frames and everything above N* are DEC-180's accepted residual classes.
