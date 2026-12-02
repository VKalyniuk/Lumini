# Q-036 - LAB10 Hedging copy

The page text of spec [Q-036](Q-036-lab10-page-hedging.md), verbatim (default proposed by
product-owner; see the spec's *Open questions* 8). Read by the task that writes `Lab10Text`,
`LabCatalogue` and About for tab C, and by the `Lab10TextTests`, `Lab10HedgeChartModelTests`,
`LabCatalogueTests` and host tests that assert it. No " - " prose dash (Q-035's rule).

## Hedging tab

- **Tab label** "Hedging"; panel heading "Delta hedging under P" (DEC-271).
- **What you see** "The top rows follow path 1, one simulated price under the real-world measure P:
  the price; the value of the hedge, the premium received for the option invested in Δ shares and
  cash and rebalanced at the chosen frequency, against the option's model value; and the delta Δ
  held. Below, the hedge error over all M paths: the hedge's value minus the option's. The small chart
  compares the spread of that error for the four frequencies with an approximate rule."
- **Theory** (LAB10-6) "Black and Scholes priced the option by building it from shares and cash,
  rebalanced continuously. Real hedges trade at discrete dates, so a residual error remains; its
  spread falls roughly like one over the square root of the number of rebalances, and only
  continuous trading removes it. With transaction costs every trade pays, so the mean error sinks
  below zero, and further the more often the hedge trades. Pricing and hedging with a volatility σₕ
  other than the true σ moves the mean error away from zero: above it when σₕ is too high, below it
  when too low."
- **Formulas**: the self-financing rule `ΔB = −(Δ_new − Δ_old)·S − κ·|Δ_new − Δ_old|·S`; cash growth
  `B·e^{rΔt}`; `e = Δ·S_T + B_T − payoff`; reference `sd(e) ≈ e^{rT}·√(π/4)·σ·vega/√n`,
  with vega at the true σ and n the number of rebalances.
- **Readouts** (P badge unless noted): "Time" t / T with "step k of n"; "Rebalances" so far / total;
  "Premium V₀" (Q) with the tooltip "The model price at σₕ received for the option."; "Mean hedge
  error" ± SE against "0" with the note "Close to 0 when σₕ = σ and there are no costs." (LAB10-6
  holds with discrete trading; C6); "Spread of hedge error" against "≈ reference at
  maturity" (approximate).
  Undefined "Needs at least 2 paths."; disabled "Needs T > 0 and σ > 0.".
- **Caveats**: "The model value uses σₕ: the hedger marks the option to its own model."; "The error
  before maturity is the hedge's value minus the model value; at maturity it is against the payoff.";
  "The reference is Kamal and Derman's approximation for an option near the money, hedged at the true
  volatility with no costs; elsewhere it is rougher."; "Costs are paid on every trade, the first
  purchase of Δ₀ shares included; the shares held at maturity are not sold, so no cost is paid
  then."; "Only path 1 is drawn; the histogram and readouts count all M paths."
- **Try this** (DEC-274 *(Q-033)*; title / text):
  - `try-hedge-weekly` "A weekly hedge" / "100 sellers of the same option each hedge it weekly along
    their own price path under P. The errors centre near 0, with a spread close to the approximate
    rule and small next to the premium."
  - `try-hedge-daily` "Trade more, miss less" / "The same paths hedged daily: about five times as
    many trades, and the spread of the error falls by more than half. Only continuous trading would
    remove it." (DEC-321)
  - `try-wrong-hedge-volatility` "Hedging with the wrong volatility" / "The hedger prices and hedges
    with σₕ = 30 % while the stock moves with σ = 20 %. The mean error moves away from 0, here above
    it, because the option turned out cheaper than the hedger assumed. Set σₕ below σ to see the
    opposite."
  - `try-costs` "Costs push the other way" / "Daily hedging with a cost of 0.5 % on every trade. The
    mean error sinks well below 0, because every trade pays, and the spread widens too. Try weekly or
    monthly: fewer trades cost less, but each one misses more." (DEC-321)
- **Work warning** (LAB08's format, `Lab08Text.WorkWarning`): "M × n = {total} path-steps", n the
  step count, `{total}` by `NumberFormat.Prose.WorkTotal(M · n)`, "×" U+00D7.
- **Summary**, announcement, accessible names and legend in Q-029's pattern, drafted at the start
  gate and approved by product-owner.

## Charts

- **Hedge error** captions: for k < n "At t = {t} years: the hedge's value minus the option's
  model value.", at k = n "At maturity: the hedge's value minus the payoff."
- **Spread against rebalances**: the reference label "≈ Kamal–Derman". The caption's first sentence
  by state: k = 0 "At t = 0 every path has the same error, so there is no spread yet."; 0 < k < n "At
  t = {t} years: the spread so far, against the rebalances so far."; k = n "At maturity: the spread
  of the hedge error against the number of rebalances."; undefined (M = 1) "Needs at least 2
  paths."; every state followed by "Dashed: Kamal and Derman's approximate rule for the spread at
  maturity, near the money."
- **Disabled**: "Hedging needs a maturity T > 0 and a volatility σ > 0."

## Catalogue card and About

- Card prerequisites: "Prerequisites: basic probability and the normal distribution; the Bachelier
  and Brownian motion lab helps · About 15 min".
- About's *Next*: "more of quantitative finance, built on the papers that shaped the field: Dupire's
  local volatility and Carr–Madan option pricing with the fast Fourier transform."

## Drafted at the start gate

Approved by product-owner at the start gate (2026-10-24):

- **Shared.** Formats as Q-035's shared bullet: inputs `Prose.Plain` (r, σ, μ, σₕ and κ in the percent their
  controls show), path-1 values and V₀ `Prose.Real`, the mean, the standard error, the spread and the reference
  `NumberFormat.Estimate`, counts `Prose.Integer`, progress `Prose.Progress`, announcements
  `RealSpoken`/`EstimateSpoken`, undefined "—". Times t and T use `Lab08Text.Years` ("0.250"). `{type}` is
  "call" or "put". `{freq}` is "daily", "weekly", "monthly" or "quarterly". The tab is under P whatever
  `measure` is, so every lead is `LabText.UnderP`. The legend gets no lead. A Q value names its measure ("under
  Q"). No " - " prose dash.
- **`MethodologyText.StreamsLab10Hedge`**, in the streams section after `StreamsLab10`, the id and name from
  `Lab10.Id` and `Lab10.HedgeStreamName`: "In the hedging tab of Black–Scholes and replication each hedged path
  is one stream: path j, numbered from 0, draws its shocks from the stream ("lab10", "hedge", j), so path 0 is
  path 1 on the charts, and its step i, numbered from 1, uses the ith normal of that stream. No model value
  enters the draw: changing a model value, the option, the hedge volatility or the cost transforms the same
  draws, and all four rebalancing frequencies hedge the same paths. A longer maturity continues every path's
  stream, and more paths add new streams at the end."
- **`MethodologyText.DeltaHedging`**, in the statistics section after `BlackScholesPricing`: "Black–Scholes and
  replication hedges a sold option along M price paths under P, each on n = max(1, round(252T)) trading days
  with Δt = T/n and S_i = S_(i−1)·exp((μ − ½σ²)Δt + σ√Δt·Z_i). The hedger knows only its own model: the premium
  V₀, every delta Δ and the model value C_i are Black–Scholes values at the hedge volatility σₕ and the
  remaining time (n − i)T/n, and at step n the model value is the payoff. The hedger receives V₀, buys Δ₀
  shares and keeps the cash B₀ = V₀ − Δ₀S₀ − κ|Δ₀|S₀, so the first purchase pays the proportional cost κ. At
  each step the cash grows to B·e^{rΔt} and the price moves; on a rebalancing date, every 1, 5, 21 or 63
  trading days from step 0 and before step n, the hedge trades to the new delta and pays for the trade from its
  cash: B changes by −(Δ_new − Δ_old)·S − κ·|Δ_new − Δ_old|·S. Nothing is traded or paid at T. The hedge's
  value is Π_i = Δ·S_i + B_i and its error is e_i = Π_i − C_i, against the model value before T and against the
  payoff at T; e₀ = −κ|Δ₀|S₀. At each step the mean and the sample standard deviation of e over the M paths are
  computed in path order (Welford) and the mean's standard error is the standard deviation over √M; the
  standard deviation and the standard error need at least 2 paths. The reference spread at maturity is Kamal
  and Derman's approximation e^{rT}·√(π/4)·σ·vega/√R, with vega the Black–Scholes vega per unit of σ at the
  true σ and R = ⌈n/d⌉ the number of rebalancing dates, d trading days apart; it is meant for an option near the
  money hedged at σₕ = σ without costs. When σ√T or σₕ√Δt is 0 the tab is disabled."

### Hedging names, headings and axes

- Each y title a constant with a `ChartTitleWidths` entry:
  - `HedgePriceHeading` "Price S": x `HedgeTimeAxisX` "Time t (years)", y `HedgePriceAxisY` "Price S".
  - `HedgeValueHeading` "Hedge and model value": x "Time t (years)", y `HedgeValueAxisY` "Value".
  - `HedgeDeltaHeading` "Delta Δ": x "Time t (years)", y `HedgeDeltaAxisY` "Delta Δ".
  - `HedgeErrorHeading` "Hedge error": x `HedgeErrorAxisX` "Hedge error e", y `HedgeErrorAxisY` "Density".
  - `SpreadHeading` "Spread against rebalances": x `SpreadAxisX` "Rebalances", y `SpreadAxisY` "Spread of e".
- **Accessible names** (`LabText.UnderP` + the text): price chart "price of path 1 over time, with the strike K
  and the rebalancing dates"; value chart "value of path 1's hedge over time, against the option's model value
  under Q at σₕ"; delta chart "shares Δ held by path 1's hedge over time, changed on each rebalancing date";
  hedge error chart "distribution of the hedge error over all paths at the current time, with a line at 0";
  spread chart "spread of the hedge error against the number of rebalances for the four frequencies, on log
  scales, with Kamal and Derman's approximate rule"; canvas "delta hedge of path 1 and the distribution and
  spread of the hedge error".
- **Readout caption**: `LabText.UnderP` + "delta hedge: time, rebalances, premium under Q, mean and spread of
  the hedge error".

### Hedging summary

- **1 ≤ k < n**: UnderP + "{M} paths over T = {T} years: a {type} with strike K = {K}, sold for the premium V₀
  = {V0} under Q, priced and hedged at σₕ = {σₕ} % while the stock moves with σ = {σ} % and μ = {μ} %, r = {r}
  %, rebalanced {freq}{κ > 0: " at a cost of κ = {κ} % per trade"}. At t = {t} years, after {r} / {R}
  rebalances, path 1 has moved from S₀ = {S0} to {S} and its hedge is worth {Π} against the model value {C}.
  Over all paths the hedge error has mean {mean} with standard error {se} and spread {sd}, against Kamal and
  Derman's approximate spread at maturity {ref}. Below, the distribution of the hedge error and its spread
  against the number of rebalances for the four frequencies." `{r} / {R}` by `Prose.Progress` (rebalances so
  far and in total for the selected frequency); `{ref}` is `ReferenceStandardDeviation(selected)`.
- **At k = n**: "At t = {t} years, after" becomes "At maturity, after", and "against the model value {C}"
  becomes "against the payoff {C}".
- **At M = 1**: "{M} paths" becomes "1 path", and "Over all paths ... {ref}." becomes "Its hedge error is
  {mean}; the spread needs at least 2 paths." In the last sentence "and its spread against the number of
  rebalances for the four frequencies" becomes "and Kamal and Derman's approximate spread against the number of
  rebalances".
- **k = 0**: UnderP + the same first sentence, then "No time has passed: every path is at S₀ = {S0}, each hedge
  holds Δ₀ = {Δ0} shares and the cash B₀ = {B0}, and every hedge error is {e0}{κ > 0: ", the cost of the first
  purchase"}. Drawn: Kamal and Derman's approximate spread against the number of rebalances." (At M = 1 "{M}
  paths" becomes "1 path" and "every path is" becomes "the path is".)
- **Above the level** (DEC-54, before the first complete live frame, any k): UnderP + "too many steps to
  compute in advance: {M} paths of {n} steps are computed in your browser. Shown meanwhile: the strike, Kamal
  and Derman's approximate spread against the number of rebalances and the empty distribution of the hedge
  error." (At M = 1 "{M} paths ... are" becomes "1 path ... is".)
- **Disabled** (σ√T = 0 or σₕ√Δt = 0): the Disabled text with no lead: "Hedging needs a maturity T > 0 and a
  volatility σ > 0."
- **Compact preview**: none; the catalogue card draws the Price tab.

### Hedging announcement and legend

- **Announcement** (LAB08's triggers: final values after a release, a discrete change, a `rebal` switch or a
  tab switch): "{lead?}{t} / {T} years, {r} / {R} rebalances. Premium under Q {V0}. Mean hedge error {mean},
  standard error {se}. Spread {sd}, reference at maturity {ref}." At M = 1 the standard error and the spread
  read "—". The lead (`LabText.UnderP`) follows Q-035's rule: only when the previous announcement was under Q.
  Disabled: the live region says "Hedging needs a maturity T > 0 and a volatility σ > 0." once when the state
  starts, with no lead, and the remembered measure stays as it was; when the charts return, it gives the
  announcement above.
- **Legend** (no lead; group = the chart heading, in chart order): "Price S": "Path 1 (highlighted)", "Strike K
  (horizontal line)", "Rebalancing dates (ticks)". "Hedge and model value": "Value of the hedge Π (line)",
  "Model value at σₕ, under Q (dashed)", "Hedge error e at maturity (labelled gap)". "Delta Δ": "Shares held Δ
  (step line)". "Hedge error": "Paths at each hedge error (filled bars)", "Zero error (vertical line)". "Spread
  against rebalances": "Selected frequency (highlighted marker)", "Other frequencies (markers)", "≈
  Kamal–Derman, approximate rule (dashed)".
