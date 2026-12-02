# Q-035 - LAB10 copy: Price and Monte Carlo tabs

Page copy of spec [Q-035](Q-035-lab10-page-price-and-monte-carlo.md) (question 9, default proposed
by product-owner). Verbatim in `Text/Lab10Text` and `Formulas.Lab10*`; typography as Q-029's, but
no " - " prose dash (C8: Quant.Web copy uses colons and commas; "—" only for undefined readouts).
Used by the copy task, the chart and panel rules that name a caption here, `Lab10TextTests`,
`MethodologyTextTests` and the host tests that look for a text.

## Page

- **Title** "Black–Scholes and replication". **Description** "Price a European option with the
  Black–Scholes formula, check the price by Monte Carlo under the risk-neutral measure, and see how
  closely a delta hedge copies the option when it can trade only at discrete dates."
- **Header question** (doc 05) "Why does an option have a unique price that does not depend on the
  expected return, and what happens when hedging is not continuous?"
- **Paper note** "In 1973 Fischer Black and Myron Scholes showed that a stock option can be copied
  by holding a changing number of shares and borrowing or lending the rest, adjusted continuously.
  If the copy costs a certain amount, the option must cost the same, or someone could make a riskless
  profit. The price that follows depends on the stock's volatility but not on its expected return.
  Robert Merton gave another derivation the same year and extended it; Merton and Scholes received
  the 1997 Nobel memorial prize in economics for the method, Black having died in 1995."
- **Tab labels** "Price", "Monte Carlo" (DEC-271).

## Captions

- **Price chart** caption row: at T = 0 "At expiry the value is the payoff."; at σ = 0 (T > 0) "With
  no volatility the price at maturity is certain: the value is its payoff, discounted at r."; at
  T = 0 and σ = 0 together the T = 0 caption.
- **Distribution of S_T** at σ√T = 0: "With no volatility every path ends at S₀e^{bT}."
- **Monte Carlo under P**: "Discounted expected payoff under P: not the arbitrage-free price."
- **Panel, under μ**: "Moves nothing on this tab." on Price; "Moves nothing under Q." on Monte Carlo
  under Q.

## What you see

- **Price** "The curve is the Black–Scholes value of the option for every spot price between a
  quarter of the strike and twice the strike, with the other inputs as set. The dashed line is the
  payoff at maturity; as T falls to 0 the curve sinks onto it. The marker is the value at today's
  spot S₀. The tick on the spot axis marks Ke⁻ʳᵀ, the strike discounted to today."
- **Monte Carlo** "Each path draws one price at maturity S_T from the model and pays the option on
  it. The top chart shows the average discounted payoff as paths accumulate, on a log scale, inside
  the band where 95 % of such averages fall, against the Black–Scholes price. The histogram shows
  where the paths ended, against the lognormal density."

## Presets and Try this

- **Presets** (DEC-273 *(Q-033)*): `at-the-money` "At the money (S₀ = K = 100)", `in-the-money` "In
  the money (S₀ = 120)", `out-of-the-money` "Out of the money (S₀ = 80)", `high-volatility` "High
  volatility (σ = 60 %)".
- **Try this** (DEC-274 *(Q-033)*; title / text):
  - `try-mu-moves-nothing` "Expected return does not matter" / "μ is set to 25 %. Drag it anywhere
    from −20 % to 30 %: the price, the Greeks and the curve do not move. The option's price does not
    depend on the stock's expected return."
  - `try-near-expiry` "Close to maturity" / "T = 0.05, about 18 days. The curve hugs the payoff
    except near the strike, where Gamma Γ is several times larger than at T = 1. Drag T back up to 1
    and watch the curve lift off the payoff."
  - `try-parity` "Calls and puts are tied" / "The same contract as a put. The parity readout compares
    C − P with S₀ − Ke⁻ʳᵀ: the difference stays at rounding level whatever you drag."
  - `try-monte-carlo-converges` "Averages find the price" / "20 000 paths under Q. The running average
    wanders at first, then settles inside the band around the Black–Scholes price; the standard error
    falls like 1/√n."
  - `try-wrong-measure` "The wrong measure" / "The same paths under P with μ = 20 %. The average still
    converges, but to the discounted expected payoff under P, far above the Black–Scholes price. That
    number is not a price: an option sold at it could be hedged for a riskless profit."
  - `try-deep-out-of-the-money` "Rare payoffs, noisy estimate" / "A call struck at 160 with S₀ = 100.
    Only about one path in a hundred ends in the money, so the estimate rests on a few hundred paths
    and its standard error is large next to the price."

## Theory

- **Theory lead** "Under the risk-neutral measure Q every asset grows on average at the riskless
  rate r, so the price of an option is its expected payoff under Q, discounted at r. The expected
  return μ of the real-world measure P never enters: the hedge removes the risk that μ would pay
  for."
- **Formulas** (MathML): d₁, d₂, C, P as doc 05; parity `C − P = S₀ − Ke^{−rT}`; `S_T =
  S₀·exp((r − ½σ²)T + σ√T·Z)`; estimate `e^{−rT}·(1/n)Σ payoff_i`; SE `s/√n`.
- **Theory, μ** (LAB10-2) "Change μ on the Price tab: nothing moves. Under P with μ ≠ r, the Monte
  Carlo average converges to a different number, the discounted expected payoff under P. It is not a
  price: an option sold at it could be hedged for a riskless profit."
- **Caveats**: "European options on one stock with no dividends; constant r and σ."; "The Monte
  Carlo band is where 95 % of averages of n paths fall; the trace leaves it about one time in
  twenty."; "Greeks: vega per percentage point of σ, theta per year (and per calendar day)."
  (question 9).

## Readouts

- **Price** (Q badge): "Price" with the tooltip "Black–Scholes value at S₀."; "Delta Δ"; "Gamma Γ";
  "Vega (per 1 % of σ)"; "Theta Θ (per year)" with the second line "{θ/365} per calendar day";
  "Put–call parity" `C − P` against `S₀ − Ke^{−rT}` with the second line "difference {d}". Undefined
  Greeks "Needs T > 0 and σ > 0." (DEC-276 *(Q-033)*).
- **Monte Carlo** (badge by measure): "Paths" n / N; "Estimate" with "± SE" against "Price" (Q) and,
  under P, "Expected under P"; "Standard error" against "Theory SE"; "Error" `|estimate − price|`
  with the second line "{z} standard errors". Undefined "Needs at least 1 path." / "Needs at least 2
  paths.".
- **Summary** (`#lab10-summary`), **live announcement**, **accessible names**, **legend**: one line
  each per tab in the pattern of Q-029's, each measure-dependent one led by `LabText.UnderQ` /
  `UnderP` (DEC-315), drafted by the implementer and approved by product-owner at the start gate
  (question 9).

## Drafted at the start gate

The start gate adds to this file, approved by product-owner, before the tests that read them are
written: the Methodology paragraphs `StreamsLab10` and `BlackScholesPricing` (rule 7), the work-warning
line under Paths N (as `Lab08Text.WorkWarning`), and the rejected-key labels of `Lab10LinkNotices`
(the panel labels above). The above-level caption and reason are `LabText`'s shared ones.

Approved by product-owner at the start gate (2026-10-24):

- `MethodologyText.StreamsLab10`, in the streams section after `StreamsLab09`, the stream id and name from
  `Lab10.Id` and `Lab10.MonteCarloStreamName`: "In Black–Scholes and replication each Monte Carlo path is one
  stream: path i, numbered from 0, takes its standard normal Z as the first normal of the stream ("lab10",
  "mc", i), so path 0 is path 1 on the chart. No model value enters the draw: changing a model value, the option
  or the measure transforms the same draws, and more paths add new streams at the end."
- `MethodologyText.BlackScholesPricing`, in the statistics section after `Regression` and before `NormalCdf`:
  "Black–Scholes and replication prices a European option on a stock without dividends by the Black–Scholes
  formula, with Φ computed as below. A Monte Carlo path's price at maturity is S_T = S₀·exp((b − ½σ²)T + σ√T·Z),
  with b = r under Q and b = μ under P, and its discounted payoff is e⁻ʳᵀ·max(S_T − K, 0) for a call or
  e⁻ʳᵀ·max(K − S_T, 0) for a put. The estimate is the mean of the discounted payoffs over the paths so far and its
  standard error is s/√n, with s their sample standard deviation; both are running statistics in path order
  (Welford). At T = 0 the price is the payoff; when σ = 0 and T > 0 it is the limit max(S₀ − Ke⁻ʳᵀ, 0) for a call
  and max(Ke⁻ʳᵀ − S₀, 0) for a put. In both cases the Greeks are not defined."
- `Lab10Text.WorkWarning(long paths)`: `$"N = {NumberFormat.Prose.WorkTotal(paths)} paths"` ("N = 200 000 paths").
- Rejected-key labels: `s`, `t`, `v` as LAB09 (`LabText.Seed`, `ProgressKeyLabel`, `EngineVersionKeyLabel`);
  every other key by `Lab10Text.ParameterLabel(id)`: tab "Tab", type "Option", s0 "Spot S₀", strike "Strike K",
  maturity "Maturity T (years)", rate "Rate r (%)", sigma "Volatility σ (%)", mu "Expected return μ (%)",
  paths "Paths N", measure "Measure", hpaths "Paths M", rebal "Rebalancing", hvol "Hedge volatility", sigmah
  "Hedge volatility σₕ (%)", cost "Transaction cost κ (%)" (the hedging ones from Q-036's panel, which reuses
  these entries).

Approved by product-owner after wave 1 (2026-10-24; missed at the start gate), verbatim into `Lab10Text`:

- **Shared.** Lead = `LabMeasureBadge.Lead(measure)` (`LabText.UnderQ`/`UnderP`), the text after it lower case.
  Formats as LAB07-LAB09: inputs `Prose.Plain`, theory `Prose.Real`, estimates `NumberFormat.Estimate`, counts
  `Prose.Integer`, k / N `Prose.Progress`, announcements `RealSpoken`/`EstimateSpoken`; undefined "—"; `{type}`
  "call" or "put". The legend gets no lead (DEC-315); a value of the other measure names it in its label. The
  readouts table gains `<caption class="sr-only">`. An announcement is led only when its measure differs from the
  previous announcement's (a tab switch from Monte Carlo under P to Price counts); the first after load is not.
- **Price, chart name** (also the canvas name): UnderQ + "Black–Scholes value of the option against the spot
  price, with its payoff at expiry and the strike K".
- **Price, summary**: UnderQ + "the value of a {type} with strike K = {K}, maturity T = {T} years, r = {r} % and
  σ = {σ} %, for spot prices from {0.25K} to {2K}, against its payoff at expiry. At S₀ = {S0} the price is
  {price}; Ke⁻ʳᵀ = {kert}." At T = 0 append " At expiry the value is the payoff." (wins at σ = 0); at σ = 0 and
  T > 0 append " With no volatility the price at maturity is certain: the value is its payoff, discounted at r."
  `{price}`, `{kert}` `Prose.Real`; `{0.25K}`, `{2K}` `Prose.Plain`.
- **Price, readout caption**: UnderQ + "Black–Scholes price, Greeks and put–call parity".
- **Price, announcement** (LAB08's triggers: final values after a release, a discrete change or a tab switch):
  "{lead?}Price {p}. Delta {Δ}, Gamma {Γ}, Vega {v} per 1 % of σ, Theta {θ} per year. Put–call parity: C − P
  {cp}, S₀ − Ke⁻ʳᵀ {ref}, difference {d}."
- **Price, legend** "Option value": "Black–Scholes value (line)", "Payoff at expiry (dashed)", "Strike K
  (vertical line)", "Price at S₀ (marker)", "Ke⁻ʳᵀ, the strike discounted to today (tick)".
- **Monte Carlo, names**: convergence Lead + "Monte Carlo estimate of the option's value after each number of
  paths, on a log scale, with the band ± 1.96 standard errors and the Black–Scholes price" (under P + ", and the
  expected discounted payoff under P"); distribution Lead + "Distribution of the price at maturity S_T over the
  paths so far, against the lognormal density, with the strike K"; canvas Lead + "Monte Carlo estimate and the
  distribution of S_T".
- **Monte Carlo, summary, k ≥ 1**: Lead + "{k} / {N} paths of a {type} with strike K = {K}: the estimate is {est}
  with standard error {se}, against the Black–Scholes price {price}{P: ", and the expected discounted payoff under
  P {expected}"}. {itm} of {k} paths end in the money. The estimate's convergence on a log scale inside the band
  ± 1.96 standard errors, and below, the distribution of S_T against the lognormal density." At σ√T = 0 drop "
  against the lognormal density" and append " With no volatility every path ends at S₀e^{bT}."; under P append "
  Discounted expected payoff under P: not the arbitrage-free price."
- **Monte Carlo, summary, k = 0**: Lead + "no paths yet of {N}, for a {type} with strike K = {K}. Drawn: the band
  and the Black–Scholes price {price}{P: ", and the expected discounted payoff under P {expected}"}." plus the same
  σ√T and P sentences. **Above the level** (DEC-54): Lead + "too many paths to compute in advance: {N} paths are
  computed in your browser. Shown meanwhile: the band, the Black–Scholes price{P: ", the expected discounted
  payoff under P"} and the lognormal density." (at σ√T = 0 without " and the lognormal density", plus the
  no-volatility sentence), plus the P sentence.
- **Monte Carlo, readout caption**: Lead + "Monte Carlo paths, estimate, standard error and error".
- **Monte Carlo, announcement**: "{lead?}{k} / {N} paths. Estimate {e}, price {p}{P: ", expected under P {x}"}.
  Standard error {se}, theory {tse}. Error {err}, {z} standard errors." - ", {z} standard errors" left out when z
  is undefined.
- **Monte Carlo, legend** "Monte Carlo estimate": "Running estimate (line)", "Band ± 1.96 standard errors
  (shaded)", "Black–Scholes price (dashed)" (under P "Black–Scholes price, under Q (dashed)"), under P "Expected
  under P (dashed)"; "Distribution of S_T": "Paths at each S_T (filled bars)", "Lognormal density (dashed)" (not
  at σ√T = 0), "Strike K (vertical line)" and "In the money (tinted)" (only when K is in the range).
- **`ForUndefined(NoSpread)`**: "The discounted payoffs have no spread: every path pays the same."
