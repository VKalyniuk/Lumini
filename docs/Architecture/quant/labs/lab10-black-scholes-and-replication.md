# LAB10 - Black-Scholes and replication

What is implemented for LAB10, at `/labs/black-scholes-and-replication`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md).

## Page

- **The LAB10 page, tabs Price and Monte Carlo** (spec Q-035, [archived](../../../Specs/archive/quant/Q-035-lab10-page-price-and-monte-carlo.md);
  DEC-296..315 in [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)).
  Quant.Bff's `Components/Pages/Labs/BlackScholesAndReplication.razor` has the literal route
  `/labs/black-scholes-and-replication` (`Lab10.Slug`, DEC-237) and LAB08's page shape (noindex,
  per-request nonce, no cookie, no new CSP source), the paper area over `Lab10Text.Paper` (Black and
  Scholes 1973, citation, plain text, no language note, DEC-238). Per lab, in
  `Labs/Lab10BlackScholesAndReplication/`, are `ILab10Computation` (adding `RunningEstimateAt(k)` on
  Monte Carlo, read from the now public `Lab10Run.MonteCarloRun`), `Lab10RunComputation`,
  `Lab10Result`, `Lab10Session`, `Lab10Axes`, `Lab10StageFrame`, `Lab10ChartModel` (dispatching on the
  tab to `Lab10PriceChartModel` or `Lab10MonteCarloChartModel`, one reusable model per tab),
  `Lab10Controls`, `Lab10LinkNotices`, `Lab10ReadoutRoll`, `Lab10MeasureMap` (`Lab10Measure` to
  `LabMeasure`) and the components `Lab10Lab`, `Lab10Panel`, `Lab10Stage`, `Lab10StageSvg`,
  `Lab10StageLegend`, `Lab10Readouts`, `Lab10WhatYouSee` and `Lab10TheoryBlock` - the sixth lab on
  Q-019's contract (DEC-113). Its text is `Text/Lab10Text` (copy in the archived
  spec's [copy file](../../../Specs/archive/quant/Q-035-lab10-page-price-and-monte-carlo.copy.md)) and
  `Formulas.Lab10*`.
- **The model and the PDE in the paper section** (spec Q-052, [archived](../../../Specs/archive/quant/Q-052-lab10-equations-in-paper-and-formula-size.md);
  DEC-425; first added to Theory by spec Q-051). `Lab10Lab` passes `LabPaper` `EquationsLead =
  Lab10Text.PaperEquations` and `Equations = Formulas.Lab10Paper`: `Lab10Model` (dS_t = μS_t dt + σS_t dW_t)
  and `Lab10Pde` (the Black–Scholes equation on two lines, V(T, S) = payoff(S), each line centred on
  the model's axis: a `quant-formula-centred` table, not the indented `quant-formula-lines`). Theory
  starts at d₁.
- **The Hedging tab** (spec Q-036, [archived](../../../Specs/archive/quant/Q-036-lab10-page-hedging.md);
  DEC-316..321). Adds `Lab10HedgeChartModel` (kind 12, in `Lab10ChartModel`'s dispatch) and the
  card preview `Lab10Preview`; its text is in `Lab10Text` (copy in the archived spec's
  [copy file](../../../Specs/archive/quant/Q-036-lab10-page-hedging.copy.md)). `ILab10Computation`
  gains path 1's `Price(step)`, `ModelValue(step)`, `Delta(f, step)` and `Portfolio(f, step)`, read
  through `Lab10Run.HedgeRun` and never above `Ready`; everything else comes from the snapshot.
- **Listed** (DEC-239): `LabCatalogue.Built` has LAB10 after LAB09 in `LabGroup.QuantitativeFinance`
  (hero query `v=1&s=3f9a01c2`, the Price tab; about 15 min), so the catalogue, the Labs menu and
  About's *Available now* list it; About's *Next* names Dupire and Carr-Madan only; `Featured` and the
  hero are unchanged. `Lab10Preview` (`LabPreview`'s `case Lab10.Id`) is a still: the compact Price
  chart (curve, payoff, marker) as SVG, then kind 10 drawn once on the canvas, no playback.
  Methodology carries `StreamsLab10` and `BlackScholesPricing`, then `StreamsLab10Hedge` and
  `DeltaHedging`, after LAB09's paragraphs (DEC-34).

### Tabs and the session

- **The tab strip** (the first lab with `LabTabs`, spec Q-042; see *Tabs and the measure badge* in
  [../lab-framework.md](../lab-framework.md)): after `LabPaper`, tabs "Price", "Monte Carlo" and
  "Hedging", the tablist named `CatalogueText.Lab10Title`; each tab's `Href` is the absolute path plus `LabLink.Format`
  of the values with that tab, so it works without script. A click is
  `Session.ApplyParameter(Lab10.TabId, index)`, a discrete change that cross-fades; the arrow keys go
  through `LabTabsModel.Key`, then `FocusActive`. `Lab10Stage`'s root figure is the tab panel.
- **`Lab10Session`** as `Lab08Session` (run, fill, held axes) and `Lab09Session` (percent fields):
  `PathsPerSecond` 1 000 on Monte Carlo, one item per path; `SizeOf` is
  `Lab10.Definition.ProgressMaxOf(values) ?? 1` on Price and Monte Carlo, so Price is one item,
  pinned, with no playback (the playback bar and the Space, ArrowRight, Home and End keys only while
  `HasProgress`); `WorkTotal` 1 on Price and N on Monte Carlo. Hedging's hooks are in *The Hedging
  tab's session*. `Open` and `FromLink` take the work level, default
  `Lab10.MonteCarloWorkWarningLevel`, and the hedge level, default `Lab10.HedgeWorkWarningLevel`.
- **Per-tab progress** (DEC-304): `ProgressAfterChange` on a `tab` change saves the outgoing tab's
  progress and returns the incoming tab's remembered one, 0 and `ready` on a first entry; a playing
  playback pauses and the incoming tab does not play. `OnOpened` clears the memory and `HeldAxes`.
  The canonical query has `t` only on Monte Carlo and Hedging.
- **Transitions**: the tab cross-fades, the seed cross-fades (the base), `paths` grows, a model value
  morphs - except μ on Price and on Monte Carlo under Q, which moves nothing (no fill, no
  transition, LAB10-2), and the Hedging tab's parameters on Price and Monte Carlo; a drag asks for
  none. Hedging's own rules are in *The Hedging tab's session*.
- **Try this** (DEC-274): `TryThisOffered` lists only the active tab's items - three on Price, three
  on Monte Carlo, the four Hedging items on Hedging. A `tab=hedging` link opens Hedging; LAB10 does
  not override `AdjustLink`.
- **Fill** (R2): one `FillPolicy` for every tab, owned by the base frame: preview 20 000, hold and
  refill 50 000 items per frame (`Lab10Session` constants; the hold stays at or above the largest M,
  2 000, else a Hedging step never fits).
  On Monte Carlo a model drag over a complete run re-folds the N paths within the preview cap
  (provisional above it) and every model release refolds (`ReleasesIntoAfterMove`); a `paths` drag,
  a typed size and a seed change hold (DEC-46). Price is final on every frame.
- **Held axes** (DEC-218): a model drag holds `Lab10ChartModel.AxesFor(parameters)`, the one source
  of the tabs' ranges in `Lab10Axes` - Price's `(SpotMin, SpotMax, ValueMax)`, Monte Carlo's
  `(PathsXMax, EstimateMin, EstimateMax, TerminalMin, TerminalMax)` and Hedging's C group (*The
  Hedging tab's session*) - so a K drag moves the strike line on a fixed axis; the release morphs
  when the axes moved. An N or M drag holds nothing.
- **Work level**: `Lab10.MonteCarloWorkWarningLevel` = 50 000 paths, the measured N\*; above it
  Monte Carlo shows the DEC-54 state (axes, band, price line, density; empirical readouts "—" with
  `LabText.AboveLevelCaption`) and `LabWorkWarning` under Paths N. Price has no level; Hedging's is
  scaled into this one (DEC-316, below).

### The Hedging tab's session

- **Size and speed**: `SizeOf` is `ProgressMaxOf(values)` - `HedgeSteps(T)` - where it is not null,
  else the run's `Max`, 0 when T = 0 or σ = 0 (the disabled tab: no playback bar). `UnitsPerSecond`
  is `HedgeStepsPerSecond` 12; `ItemsPerUnit` is `M x HedgeItemWeight` (a `Lab10Session` const, 1,
  from the profile in the archived spec's *Review*), and `Lab10RunComputation` divides the fill's
  `maxItems` by the weight, so tab C's cost is weighted, never given its own `FillPolicy`.
- **Work level** (DEC-316): `WorkTotal` is in Monte Carlo-level units, `ceil(M x n x L / H)` in
  `long`, L the session's `WorkWarningLevel` and H its `HedgeWorkWarningLevel` - the optional
  `hedgeWorkWarningLevel` after `workWarningLevel` on `Open`/`FromLink`, default
  `Lab10.HedgeWorkWarningLevel` (25 200 path-steps), kept by `Reopen`; either level `<= 0` throws -
  so `ShowsWorkWarning` is exactly `M x n > H`; 0 when disabled. Above it the DEC-54 state (axes,
  strike, reference line, empty histogram, empirical readouts "—") and `LabWorkWarning` under
  Paths M with `Lab10Text.HedgeWorkWarning` ("M × n = ... path-steps").
- **Progress memory**: Q-035's per-tab slots; on Hedging, σ or T reaching 0 saves the progress into
  the Hedging slot (never overwritten while without progress), and leaving 0 restores it, clamped to
  the new step count; the release refold keeps the step.
- **Transitions** (`TransitionBetween`): `rebal` morphs and computes nothing (the run folds all four
  frequencies); `maturity` cross-fades and clamps the step (R3); `hpaths` grows; any other model id
  morphs from the refolded prefix, `sigmah` under `hvol=same` computes nothing; a drag asks for none.
- **Drags** (DEC-317): `IsContinuous` is true for a model slider except `maturity` on Hedging, so
  S₀, K, r, σ, μ, σₕ and κ preview (the shared sliders too while Hedging is active) and `maturity`
  and `hpaths` hold; `rebal`, `type` and `hvol` are discrete. A preview draws the prefix the cap
  allows (`20 000 / (M x HedgeItemWeight)` steps) - path 1, the value and delta rows and the
  histogram at that step - with LAB06's tag ("Preview: first {N} of {k} steps"); the spread chart
  invents nothing for steps not computed. `ReleasesIntoAfterMove` is true: a release refolds the
  stored normals, an instant swap.
- **Held C axes** (`OnMoveStarting`, a model id, with a shown result): `Lab10Axes`' C group -
  `PriceYMin/Max`, `ValueYMin/Max`, `ErrorXMin/Max`, `ErrorYMax`, `SpreadYMin/Max` - from
  `Lab10HedgeChartModel.AxesFor(parameters, theory, computation, ready)`, the density y from
  `Lab10HedgeChartModel.DensityYMax(shown)` (DEC-73; `AxesFor` leaves `ErrorYMax` NaN, read as not
  held). Preview data outside is cut at the plot edge, a single marker clamped with the off-scale
  cue, the histogram counting below and above; the release clears them and morphs. Time x follows
  only T.
- **Prefix axes** (rule 6): price and value y fit path 1 over `0..Ready`, depend only on (values,
  seed, Ready), only widen and reach the whole-run axes at `Ready = Steps`. `Lab10StageFrame`
  overrides `LabStageFrame.OnFilled()`: once per frame after the fill, when `Ready` changed, it
  recomputes them and, when they differ from the drawn ones, calls `RequestDraw()` and
  `Session.RequestPrefixMorph()` (public, wrapping `RequestTransition(Transition.Morph)`) - never
  during a continuous move, with held axes, or while a change is still to be drawn (its own
  transition stands); a provisional frame drops it. No throttling in C#: `core.js` retargets a
  running morph from the frame on screen, and since the shared tween retarget (spec Q-045, see
  *Drawing, design tokens and stage flags* in [../lab-framework.md](../lab-framework.md)) the
  prefix morph survives the `Transition.None` draws of play instead of being dropped by the next one.
- **A choice renders its control alone** (review round 1): `Lab10Controls.ChoiceRendersPanel(id)` is
  true only for the measure and `hvol`, which other panel controls read; a type or `rebal` change
  renders only its `LabSegmented` through `LabSegmented.Check` (`Lab10Panel.RefreshChoice`, called
  from `Lab10Lab`).

### Charts and panel

- **Price** (the option value kind, see *The option value kind's table* in
  [../lab-framework.md](../lab-framework.md)): heading "Option value" with a Q pill; x "Spot S" over
  `[0.25 K, 2 K]`, y "Option value" from 0 to 1.1 x the larger of curve and payoff (DEC-73); the value
  curve (`Lab10Pricing.ValueAt` at 241 spots) solid theory, the payoff at expiry dashed, a 1px strike
  line "K", the marker at (S0, price) and an x-axis tick at `K e^{−rT}`. Under the heading and its
  `mb-1`, a caption row at the chart width as tall as the caption shown wraps to (T = 0 wins over
  σ = 0): the tab has no progress, so only a parameter change resizes it (spec Q-050, B1, B2).
- **Monte Carlo** (the Monte Carlo pricing kind): the convergence chart "Monte Carlo estimate" -
  LAB07's (DEC-166, DEC-205, DEC-210) on a log x "Paths n" from 1 to `max(N, 10)`, the band
  `Expected ± 1.96 SE(k)` (DEC-277), the dashed Black-Scholes price line always, under P a second
  dashed line at `Expected` in `measure-p`; its y is the band at n = 10 joined with the lines, padded a
  tenth of the span on each side (by 1 when the span is 0). Under it, full width, "Distribution of S_T":
  40 bars over `TerminalRange`, the lognormal density dashed (none at σ√T = 0), counters below and
  above the axis, a strike line and the in-the-money tint only where K lies in the range (DEC-275).
  Both headings carry the measure's pill (Q, or P with the copy's P caption). Each heading's caption
  row reserves only the caption the parameters show - convergence: the P caption, the DEC-54 one or
  both joined; distribution: the no-diffusion one at σ√T = 0 - so playback never resizes it; the
  shared y label column is at least `Lab10HedgeChartModel.ErrorLabelMinChars` (6) characters in both
  views (`Lab10MonteCarloChartModel.DensityLabelChars`), since the distribution's y rescales over
  playback (spec Q-050, B7, B9).
- **Text alternatives** (DEC-315): Price's chart name, summary and readout caption begin
  `LabText.UnderQ`, Monte Carlo's the active measure's lead; the announcement states the lead only
  when the measure changes. The SVG stand-in draws the pills with `LabMeasurePillSvg`; the Price SVG
  is at most 128 KB at the defaults.
- **The panel** (DEC-303): the shared section Option (Call / Put), S₀, K, T, r, σ and μ, the percent
  sliders typed and shown in percent through `ControlSpec.DisplayScale` 100 (spec Q-044) while the
  link holds fractions (`rate=0.031`); under μ the copy's line on Price and under Q. The Monte Carlo
  section "Monte Carlo under Q" / "under P": Paths N on the 1-2-5 ladder 1 .. 200 000 and Measure.
  The playback bar shows "k / N paths" (`Lab10Text.PathsProgress`).

### The Hedging charts and panel

- **Hedging** (the hedge kind, kind 12, `lab-stage/kinds/hedge.js`; see *The hedge kind's table* in
  [../lab-framework.md](../lab-framework.md); DEC-318): `Lab10HedgeChartModel` packs three rows on
  one time axis "Time t (years)" over [0, T] - "Price S" (path 1 in `highlight`, the strike line
  "K", the rebalancing dates as ticks), "Hedge and model value" (Π_t of the selected frequency,
  empirical, against the model value C(t, S_t) at σₕ, dashed theory; the gap at T labelled "e") and
  "Delta Δ" (a step line, y fixed [0, 1] for a call, [−1, 0] for a put) - then the small pair (side
  by side from 768 px): "Hedge error", 40 bars over all M paths at the current step over
  `Theory.ErrorRange` (DEC-289) with counters below and above and a line at 0, its caption "model
  value" before maturity and "payoff" at it; and "Spread against rebalances", log-log, x
  [1, `Theory.Steps`], the four `StandardDeviationByFrequency` markers (the selected one
  `highlight`; a non-positive or undefined sd not drawn) and the reference `c / √n` dashed at every
  step, c the snapshot theory's reference times √rebalances, never recomputed in Web. Path 1's
  series are on LAB06's `GridFor(n)` points. A compact stage draws the price and value rows only.
- **Caption rows** (spec Q-050, B1, B7): each small chart is its own frame with its own gutter and
  its own caption row under its heading, side by side as stacked; a row is as tall as the most lines
  its reachable captions wrap to - the error chart's "before maturity" at T and "at maturity", the
  spread chart's step-zero, so-far-at-T and at-maturity captions (M >= 2) or the one-path one
  (M = 1), each with its reference sentence - so playback never resizes it.
  `Lab10HedgeChartModel.ReachableErrorCaptions` and `ReachableSpreadCaptions` (empty when disabled
  or compact) are the SVG's `aria-hidden` `invisible` sizers in the caption's grid cell. The error
  histogram's y label column is max(widest label, 6) characters in both views
  (`Lab10HedgeChartModel.ErrorLabelChars`, `ErrorLabelMinChars`; spec Q-050, B9), so its rescale
  over playback moves no gutter or plot.
- **Badges** (DEC-296): P on the price row, the hedge value and the hedge error, Q on the model
  value.
- **Disabled** (T = 0 or σ = 0, flag bit 2): no charts and no playback bar; the charts' area keeps
  the height of the last frame that had charts and shows the copy's reason; opened Disabled it is
  16rem (the SVG's `min-h-64`, or the reason's wrapped height if taller), the prerender's (spec
  Q-050, B8). Reached during a σ drag it shows in place, and the live
  region announces it once when it starts and once when the charts return.
- **Text alternatives**: summary, announcement, accessible names and legend in Q-029's pattern (copy
  file). The SVG stand-in (`Lab10StageSvg`) draws the rows on `GridFor` points, 40 bars and 4
  markers, at most 256 KB.
- **The panel**: tab section "Delta hedging under P": Paths M on the 1-2-5 ladder 1 .. 2 000
  (default 100, DEC-319) with `LabWorkWarning` under it, Rebalancing Daily / Weekly / Monthly /
  Quarterly, the "Same as σ" checkbox (`hvol`) with the σₕ slider (1 .. 100 %) shown when unchecked,
  and κ (0 .. 1 %); σₕ and κ store fractions and show percent through `ControlSpec.DisplayScale`
  100. The playback bar shows steps (`Lab06Text.StepsProgress`). Readouts (`Lab10ReadoutRoll`): time and step, rebalances,
  premium V₀ (Q), mean hedge error ± SE and the spread against the reference.

## Engine

- **Files** (spec Q-033, [archived](../../../Specs/archive/quant/Q-033-lab10-model-price-and-monte-carlo.md)). At the
  LabEngine root `BlackScholes.cs` and `OptionType.cs`, shared by LAB10-LAB12; in
  `Labs/Lab10BlackScholesAndReplication/` `Lab10` (ids, constants, `HedgeSteps`, `StepsBetween`,
  `Definition`), `Lab10Parameters`, `Lab10Tab`, `Lab10Measure`, `Lab10Rebalancing`, `Lab10Pricing`
  (tab A), `Lab10MonteCarloTheory`, `Lab10MonteCarloRun`, `Lab10MonteCarloSnapshot` (tab B),
  `Lab10HedgeTheory`, `Lab10HedgeRun`, `Lab10HedgeSnapshot` (tab C, spec Q-034,
  [archived](../../../Specs/archive/quant/Q-034-lab10-model-hedging.md)), `Lab10Run` and
  `Lab10Snapshot` (the composite over the active tab; `Lab10Run.HedgeRun` is public for the page). `NoTimeOrVolatility` is the
  undefined reason for a Greek or density without diffusion. The generation is in
  [../../01-Solution-Structure.md](../../01-Solution-Structure.md), *LAB10's generation*.
- **Link.** All three tabs' keys are defined (doc 05, *Page, path and URL keys*): `tab` first,
  then the shared keys, `paths` and `measure` (tab B), `hpaths`, `rebal`, `hvol`, `sigmah`, `cost`
  (tab C). Rates, volatilities and the cost are fractions per year (DEC-278). LAB10's tab
  parameters apply on every tab - their keys survive a tab switch; which tab shows them is the
  page's rule. Only `sigmah` has an applicability, `hvol = own`. `Lab10Parameters` carries
  `OwnHedgeVolatility` so `hvol` round-trips.
- **Progress per tab.** `ProgressBound` is null on Price, `paths` on Monte Carlo and
  `HedgeSteps(maturity)` on Hedging while `BlackScholes.HasDiffusion` holds (null otherwise), so
  `t` is the active tab's progress and is never written on Price. `MonteCarloWorkWarningLevel` is
  50 000 paths, the N\* spec Q-035 measured (see *Page*); `HedgeWorkWarningLevel` 25 200
  path-steps (M 100 at T = 1), the N\* spec Q-036 measured at x6. Being below the former default
  M 500, it set `hpaths`'s default and the four Hedging Try this items' M to 100 (DEC-56, DEC-319).

## Engine tests

- **Black-Scholes** (spec Q-033). `BlackScholesTests` check prices and Greeks against mpmath at 60
  digits (Greeks by mpmath's numerical differentiation, the payoff variance by quadrature), the
  T = 0, sigma = 0 and underflowed-diffusion limits, put-call parity over a grid of the range, and
  that `PriceAndDelta` equals `Price` and `Delta` bit for bit.
- **Definition, link and tab A.** `LabDefinitionTests`, `PresetTests`, `LabLinkFormatTests`,
  `LabLinkParseTests`, `Lab10ParametersTests` and `Lab10PricingTests` check the keys, ranges,
  defaults, the four presets and ten Try this items, the progress bound per tab, `HedgeSteps` and
  the Greeks' undefined rules; since spec Q-036 the hedge level 25 200 on the M ladder at T = 1 and
  the default M 100.
- **Tab B.** `Lab10MonteCarloRunTests` pin two fixtures, seed `3f9a01c2`, as engine v1: the defaults
  (N 20 000) and (put, s0 80, strike 100, maturity 2, rate -0.01, sigma 0.35, P, mu 0.15, N 50).
  Statistical tests pool seeds 0..9 at the defaults: the estimate within four standard errors of
  the price under Q and of `Expected` under P, and the histogram cells within four binomial
  standard errors of their lognormal masses. Sequence tests compare against a new run, and a
  snapshot below `Ready` equals a fresh run at that progress. `Lab10RunTests` cover the tab
  switch and the delegation to each tab's sub-run.
- **Tab C** (spec Q-034). `Lab10HedgeTheoryTests` check the steps, V0 and delta at sigma_h, the
  reference at maturity, the error range (its floor deep out of the money, the cost and wrong-sigma_h
  terms) and that more than 99 % of final errors fall inside it at every curated hedging state's
  parameters (the default and the four Try this items) with M 2 000 (DEC-320).
  `Lab10HedgeRunTests` pin two fixtures, seed `3f9a01c2`, as engine v1: the defaults set explicitly
  (M 500, T 1, weekly) and (put, s0 90, strike 100, maturity 0.5, rate -0.01, sigma 0.3, mu 0.15,
  own sigmah 0.25, cost 0.002, M 20); `Price`, `ModelValue`, `Delta` at relative 1e-12, `Cash`,
  `Portfolio`, `Error` and the error statistics at absolute `1e-11 max(S0, K)`. They check
  self-financing at every date, the stream, retarget and sequence rules (shrink M, change the model,
  regrow), the buffer capacities against ENG-65, and pool seeds 0..7 at M 496 for LAB10-6: mean
  error within 4 SE of 0, spread falling with the frequency and within [0.5, 2] of the reference.

## Manual browser checks

- **The LAB10 page** (spec Q-035). Unit tests (`Lab10ControlsTests`, `Lab10LinkNoticesTests`,
  `Lab10PriceChartModelTests`, `Lab10MonteCarloChartModelTests`, `Lab10ReadoutRollTests`,
  `Lab10SessionTests`, `Lab10StageFrameTests`, `Lab10TextTests`) pin both kinds' packing and axes, the
  percent controls, the caps, the per-tab progress memory, the transitions (μ moving nothing on Price
  and under Q), the Try this per tab and the readouts;
  `LabSessionTests.OpenFrom_AdjustLink_RunsBeforeSizeAndRetarget` the base hook;
  `StageLayoutTests` kinds 10 and 11; `MethodologyTextTests` and
  `ChartTitleWidthsTests` the text; `LabDefinitionTests` the work level. Host tests
  (`QuantBffHostTests.Lab10`) check the server-rendered page - title, paper and its plain citation without
  script, formulas, the disabled prerendered controls, a query's state and an invalid query's notice,
  the noscript notice, nonce, noindex and no cookie, the tab strip as links with tablist roles and
  the tab panel as the stage region, the Monte Carlo tab with its playback bar and Price without one,
  the value curve, payoff and marker, the Q badge on Price and P under measure P, the P caption, the
  Price SVG at most 128 KB; `.MethodologyAbout` checks `StreamsLab10` and `BlackScholesPricing`. ui-check gains `lab10` (both
  tabs). `measure.mjs` gains `PAGE10` and `l10done(n)` with the `l10a-` (Price) and `l10b-` (Monte
  Carlo) cases: `l10a-drag-maturity-default`, `l10b-drag-sigma-default`, `l10b-seed-default`,
  `l10b-tab-switch-default`, `l10b-reopen-default`, `l10b-memory-max` and the N* probes
  `l10b-ns-{paths,seed,sigma}-{20000,50000,100000,200000}`.
  Measured at x6 (Release publish, Production, median of 3): a seed change reaches its final draw in
  414 ms and a tab switch its first draw in 219 ms, both within ENG-61's 500 ms; the drags' p95 of
  74-117 ms is DEC-68's residual (DEC-180); N\* = 50 000 (every probe passes at 50 000, fails at
  100 000), so the work level is 50 000. ui-check `lab10` passed at 320-1920 px. The times and the
  other cases are in the archived spec's *Review*.
- **Not yet run** (spec Q-035, *Review*): the hand checks - both themes, the tab strip's keys and
  focus, reduced motion, the T drag morphing the curve towards the payoff, μ moving nothing on Price
  and under Q, a live tab click fetching no document - and browser readouts against desktop .NET at
  three states (rule 6).

### The Hedging tab's checks

- **Tests** (spec Q-036). Unit tests: `Lab10HedgeChartModelTests` (kind 12's packing, the prefix
  axes, the spread markers and reference, the disabled and above-level states),
  `Lab10SessionTests` (the tab C hooks, the scaled `WorkTotal` and the level seam, the remembered
  step through σ or T at 0, the drags and held C axes, Try this per tab), `Lab10StageFrameTests` (the
  prefix morph through `OnFilled`), `Lab10ControlsTests` (the Hedging section,
  `ChoiceRendersPanel`), `Lab10ReadoutRollTests`, `Lab10TextTests`, `LabCatalogueTests`,
  `StageLayoutTests` (kind 12, version 12), `ChartTitleWidthsTests` and `MethodologyTextTests`.
  Host tests: `QuantBffHostTests.Lab10` - three tabs, a Hedging query prerendering the path rows,
  histogram and spread, the disabled reason without a playback bar, the P and Q badges, the
  above-level state, the Hedging SVG at most 256 KB; `.HomeLabs` - LAB10 listed after LAB09 with its
  card's value curve, the home page's featured three and hero unchanged; `.MethodologyAbout` and
  `.Shell` the About, Methodology and Labs menu entries. ui-check `lab10` adds `tab=hedging` and
  `tab=hedging&maturity=0`. `measure.mjs` adds the `l10c-` cases: `l10c-drag-sigmah-default`,
  `l10c-rebal-switch-default`, `l10c-rebal-final-default`, `l10c-seed-default`,
  `l10c-playback-1x-default`, `l10c-playback-64x-max`, `l10c-step-max`, `l10c-memory-max` and the
  N\* probes `l10c-ns-{hpaths,seed,sigmah}-{100,200,500,1000,2000}`.
- **Measured** at x6 on the final code (Release publish, Production, median of 3, M 100): a
  rebalancing switch reaches its first draw in 84.5 ms and its final draw in 301.4 ms, a seed change
  its final draw in 426.6 ms, a σₕ drag has p95 141.9 ms and its release reaches the final draw in
  280.7 ms; playback at 1x p95 51.7 ms, p50 19.5 ms; memory at M 2 000 144.8 MB (x1, once). N\* = 25 200
  path-steps (M 100 passes, M 200 fails). Residuals: the archived spec's *Review*, DEC-322.
- **Not yet run** (spec Q-036, *Review*): the hand checks of tab C - both themes, the keyboard (tab
  strip, panel, playback), reduced motion - and browser readouts against desktop .NET at three tab C
  states (rule 5).

## Current state

- ✅ The LAB10 page at `/labs/black-scholes-and-replication` (spec Q-035), tabs Price and Monte Carlo: server-rendered with its island prerendered as inline SVG - the option value curve with the payoff, and the Monte Carlo convergence chart over the distribution of S_T - then live on the Canvas 2D stage through the layout table's option value and Monte Carlo pricing kinds; the tab strip with the Q and P measure pills; the percent panel; the paper header (Black and Scholes 1973); Methodology (`StreamsLab10`, `BlackScholesPricing`); `Lab10.MonteCarloWorkWarningLevel` = 50 000. Checked by host and unit tests and the spec's review round (spec Q-035, *Review*).
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/black-scholes-and-replication`, `/es/labs/black-scholes-and-replication` and `/uk/labs/black-scholes-and-replication`; `Lab10TextEs`/`Lab10TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- The engine for tabs A and B and the whole LAB10 link (spec Q-033). The link format and engine v1's tab B values are fixed.
- ✅ The Hedging tab (spec Q-036): path 1's price, hedge and model value and delta rows over the hedge-error histogram and the log-log spread chart, through layout table version 12 and the hedge kind; the Hedging panel; the disabled state at T = 0 or σ = 0; `Lab10.HedgeWorkWarningLevel` = 25 200 and default M 100; Methodology (`StreamsLab10Hedge`, `DeltaHedging`). LAB10 listed in the catalogue, the Labs menu and About, with its card preview. Checked by host and unit tests and the spec's review round (spec Q-036, *Review*).
- ✅ The model and the Black–Scholes PDE in the paper section, after the essay, introduced by `PaperEquations` (specs Q-051, Q-052), at the formulas' one size (DEC-424). Checked by unit and host tests and by hand in Chromium at 1536 px.
- The hedging run (spec Q-034): engine v1's tab C values are fixed.
- ⏳ Not yet verified by hand: the hand checks and the determinism checks of specs Q-035 and Q-036 - see *Manual browser checks*.
