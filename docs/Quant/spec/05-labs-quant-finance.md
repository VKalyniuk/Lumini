# 5. Labs: Quantitative Finance (LAB08–LAB12, LAB15)

**Decided:** the Learning Lab includes the five topics of Roman Paolucci's video [*The 5 papers that built modern quant finance*](https://www.youtube.com/watch?v=ZwS1gMGegrM) ([author's summary](https://www.linkedin.com/posts/rmp99_the-5-papers-that-built-modern-quant-finance-activity-7417279343862919170-UJSt)). Demonstrations, methods and numbers below are Defaults. All data are synthetic; no quotes, no trading.

| Lab | Topic | Paper | Video | Release |
| --- | --- | --- | --- | --- |
| LAB08 | Bachelier, Brownian motion | 1900 | 02:07 | 1.1 |
| LAB09 | Sharpe, CAPM | 1964 | 05:37 | 1.1 |
| LAB10 | Black–Scholes, replication | 1973 | 09:04 | 1.1 |
| LAB11 | Dupire, local volatility | 1994 | 13:52 | 1.2 |
| LAB15 | Heston, stochastic volatility | 1993 | — | 1.3 |
| LAB12 | Carr–Madan, Fourier–FFT pricing | 1999 | 17:02 | 1.2 |

The table is in catalogue order (DEC-449). LAB15 is added at the owner's request of 2026-10-29; it is not one of the video's five papers (DEC-447). About's references stay the five papers (DEC-420, DEC-454).

Each lab page shows the year, a historical essay of two to three paragraphs about the paper, and the paper's citation (no link) (DEC-418, DEC-419); LAB10's also shows the model and the Black–Scholes PDE after the essay (DEC-425). The demonstrations use a modern teaching parametrisation, not the original notation.

## Shared conventions

| ID | Rule |
| --- | --- |
| FIN-01 | Time is in years. Rates are continuously compounded per year. No dividends unless stated. |
| FIN-02 | Arithmetic volatility (LAB08) has units price/√year; geometric volatility (LAB10–LAB12) is a fraction/√year, shown in %. |
| FIN-03 | Real-world measure **P** and risk-neutral measure **Q** are never mixed. Every chart and readout that depends on a measure shows a P or Q badge in the `measure-p` / `measure-q` colour. |
| FIN-04 | Deterministic results (analytic prices, FFT prices, PDE surfaces) do not depend on the seed; the seed drives only synthetic data and Monte Carlo. |
| FIN-05 | When methods are compared, the model, contract, parameters and estimated quantity are identical and shown once above the comparison. Monte Carlo statistical error and deterministic grid error are reported separately. |
| FIN-06 | Option contracts are European, on one non-dividend-paying underlying, with S₀ > 0 and K > 0. |

---

## LAB08 — Bachelier and Brownian Motion

**Question:** what is Brownian motion, and what does a price model built on it look like?

Path: `/labs/bachelier-and-brownian-motion` (DEC-206).

The page's copy (title, description, paper note, presets, Try this, readouts, captions) was decided in the *LAB08 copy* of spec Q-029 (`docs/Specs/archive/quant/Q-029-lab08-page.md`, DEC-223, DEC-224) and is held in Quant.Web's `Text/Lab08Text`.

Prerequisites: first-year calculus and basic probability; the Random walks lab helps. Estimated time: about 10 min (DEC-206).

Brownian motion on a grid of K steps over horizon T: `W(t_k) = √(T/K) · (Z₁ + … + Z_k)`, with t_k = kT/K. Arithmetic (Bachelier) price: `S_t = S₀ + ν·t + σ_abs·W_t`.

Because K is fixed while T is a Model parameter, changing T rescales the same paths (Brownian scaling) and they morph rather than regenerate.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Initial price S₀ | [0, 200] | 100 | M |
| Volatility σ_abs (price/√yr) | [0.5, 50] | 20 | M |
| Drift ν (price/yr) | [−50, 50] | 0 | M |
| Horizon T (years) | [0.1, 5] | 1 | M |
| Steps K | 10 … 1 000 | 250 | St |
| Paths M | 1 … 5 000 | 400 (DEC-232) | S |
| Overlay GBM with the same shocks | on / off | off | V |
| Show increments | on / off | off | V |

Paths drawn: 200; path 1 is highlighted and is not a parameter. Progress unit: time step. 1× = 12.5 steps/s. Path j uses stream `("lab08", "z", j)`. Every parameter always applies; there is no product limit (K × M ≤ 5 000 000 holds by the ranges). Default seed `3f9a01c2` (DEC-21). The work level is 100 000, DEC-53's floor: Q-029's measurement at x6 missed ENG-61 at both 250 000 and 100 000, so the default M was lowered from 1 000 to 400 and the defaults sit at the level (DEC-232, refining DEC-206's initial 250 000); no curated item sets K × M above 100 000 (DEC-206).

### URL keys

ENG-40 with these keys, in this order (DEC-206). Keys are lowercase. A key is written only when it differs from its default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `s0` | initial price S₀ | [0, 200] | always |
| `sigma` | volatility σ_abs | [0.5, 50] | always |
| `nu` | drift ν | [−50, 50] | always |
| `horizon` | horizon T | [0.1, 5] | always |
| `steps` | steps K | {10…1 000} | always |
| `paths` | paths M | {1…5 000} | always |
| `gbm` | GBM overlay | `off`, `on`; default `off` | always |
| `incr` | increments view | `off`, `on`; default `off` | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress k | {0…K}; absent opens `ready` at 0 | written if not 0 |

### GBM overlay

`S₀·exp((μ − σ²/2)·t + σ·W_t)` with σ = σ_abs/S₀ and μ = ν/S₀, driven by the same W as the Bachelier path (DEC-208). Both models then share the drift and the diffusion at S₀ and differ only in geometry, so the user sees where they agree (short horizons, small σ) and where they diverge (only Bachelier goes negative). At ν = 0 it is `S₀·exp(−½σ²t + σW_t)`.

**S₀ = 0** (DEC-209). S₀ keeps [0, 200]. At S₀ = 0 the GBM values are undefined, because σ and μ divide by S₀. The `gbm` toggle stays enabled, keeps its value and is still written in the link; the page draws no overlay and says "The GBM overlay needs S₀ > 0."; the overlay returns as soon as S₀ > 0.

### Views

- **Paths** (primary) with the mean S₀ + νt and band ± 2σ_abs√t; the zero line (1.5px, labelled "0") drawn only when 0 is in the price range, never added to it (DEC-218).
- **Distribution of S_t** (secondary, always shown, DEC-207): histogram of S at the current step k (t_k = kT/K) over all M paths vs N(S₀ + νt_k, σ_abs²t_k); the region below 0 tinted. At End it is S_T. A time caption names t_k.
- **Increments** (tertiary, toggle `incr`): histogram of every Z_i, i ≤ k, over all M paths vs N(0, 1), and the running mean and variance of W_t vs 0 and t.

**Histogram ranges and bins** (DEC-210). Distribution of S_t uses 40 equal bins over the envelope of the run's band: lower = min over t in [0, T] of (S₀ + νt − q·σ_abs√t), upper = max over t in [0, T] of (S₀ + νt + q·σ_abs√t), with q = −InverseCdf(0.001) as in ENG-52. The range contains S₀ and every step's band, equals ENG-52's range of N(S₀ + νT, σ_abs²T) when ν = 0, and moves only with the model parameters, never with progress (DS-18, DS-19). The theory curve is N(S₀ + νt_k, σ_abs²t_k) for k ≥ 1; values outside the range go to the below/above counters. Increments uses LAB03's 40 bins of 0.2 on [−4, 4] against N(0, 1), with below/above counters.

### Readouts

At the current step k over all M paths (DEC-207); at End they are for S_T:

| Empirical (over all M paths at step k) | Theory |
| --- | --- |
| Time t / T ("0.500 / 1.000 years"), second line "step k of K" | — |
| mean of S_t | S₀ + νt |
| sample variance of S_t (divisor M − 1, ENG-50) | σ_abs²t |
| mean of W_t | 0 |
| sample variance of W_t | t |
| share with S_t < 0 (strict) | Φ(−(S₀ + νt)/(σ_abs√t)) |

**k = 0 rule** (DEC-207, as DEC-134). Every empirical readout is '—' (undefined) at k = 0, with "Needs at least 1 step."; the variances are '—' at M = 1, with "Needs at least 2 paths." The theory is always defined; at t = 0 it is S₀, 0 and a share of 0. At k = 0 the distribution holds every path in S₀'s bin with no theory curve, and Increments is empty.

### Presets

"Standard (S₀ = 100, σ = 20)" `standard` (S₀ = 100, σ_abs = 20, ν = 0, T = 1) · "Upward drift (ν = 20)" `drift-up` (ν = 20) · "Downward drift (ν = −20)" `drift-down` (ν = −20) · "Near zero (S₀ = 20)" `near-zero` (S₀ = 20); the others as `standard`. A preset sets all four model values and keeps the sizes, the view keys, the seed and progress (DEC-211).

### Try this

Each experiment sets only the listed values and keeps the seed. Progress *End* sets progress to the new K. Unlisted model values are as `standard`, and K is 250 throughout (DEC-212). In this order:

| Id | Sets | Progress |
| --- | --- | --- |
| `try-one-path` | M = 1; the text asks to raise M to 400 | End |
| `try-scaling` | T = 4, M = 400; drag T between 1 and 4 | End |
| `try-negative-prices` | S₀ = 20, T = 5, M = 400 | End |
| `try-gbm-agrees` | gbm on, σ_abs = 5, T = 0.25, M = 400 | End |
| `try-gbm-diverges` | gbm on, S₀ = 40, T = 5, M = 400 | End |
| `try-increments` | incr on, M = 400 | End |

### Acceptance criteria

- **LAB08-1** Negative values are never clipped or floored; the explanation states that the Bachelier model allows negative prices.
- **LAB08-2** Moment readouts pass the statistical test (3.8) at defaults.
- **LAB08-3** Units are displayed on σ_abs and ν.
- **LAB08-4** Changing T morphs paths; changing K regenerates them (cross-fade).

---

## LAB09 — Sharpe and CAPM

**Question:** what part of an asset's risk is market risk, what do α and β mean, and how well can we estimate them?

Path: `/labs/sharpe-and-the-capm` (DEC-237). Prerequisites: basic statistics (mean, variance, a straight-line fit); the Hypothesis tests lab helps. Estimated time: about 10 min (a default, Q-030 question 7).

The page's copy (title, description, paper note, presets, Try this, readouts, captions, the panel's percent texts) was decided in spec Q-031's copy file (`docs/Specs/archive/quant/Q-031-lab09-page.copy.md`) and is held in Quant.Web's `Text/Lab09Text`.

LAB09 works in months and simple excess returns per month; FIN-01's years apply to LAB08 and LAB10-LAB12 (DEC-240).

Per period (month): market excess return `x_t = m_x + s_x·Z_{x,t}`; asset excess return `y_t = α + β·x_t + s_ε·Z_{ε,t}`, with independent standard normal shocks. All returns are for the same period; R_f enters only when raw returns are displayed.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Market mean excess return m_x (per month) | [−2 %, 3 %] | 0.6 % | M |
| Market volatility s_x | [1 %, 10 %] | 4.5 % | M |
| True β | [−1, 3] | 1.2 | M |
| True α | [−2 %, 2 %] | 0 | M |
| Idiosyncratic volatility s_ε | [0, 10 %] | 5 % | M |
| Risk-free rate R_f (per month) | [0, 1 %] | 0.25 % | M |
| Periods n | 3 … 2 000 | 120 | S |
| Show raw returns (add R_f) | on / off | off | V |

Progress unit: period. 1× = 6 periods/s.

Link values are fractions per month (`0.006` is 0.6 %), as LAB04's `conf` and LAB05's `alpha`; the page shows percent (DEC-240). Every parameter always applies; there is no product limit. The work level is 2 000, confirmed by measurement (spec Q-031, *Review*). Default seed `3f9a01c2` (DEC-21).

**Streams and the SML assets.** Two stream names, `market` and `asset`: the market is generator 0 of `("lab09", "market")`; asset `a` is generator `a` of `("lab09", "asset")`, with 0 the studied asset and 1..5 the SML assets in the order of β ∈ {0.5, 0.8, 1.0, 1.5, 2.0}. The SML assets have α = 0 and the same s_ε as the studied asset (Q-030 question 12). No model value enters the draws, so they are prefix-stable in n.

### URL keys

ENG-40 with these keys, in this order. Keys are lowercase. A key is written only when it differs from its default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `mx` | market mean m_x | [−0.02, 0.03] | always |
| `sx` | market volatility s_x | [0.01, 0.10] | always |
| `beta` | true β | [−1, 3] | always |
| `alpha` | true α | [−0.02, 0.02] | always |
| `se` | idiosyncratic volatility s_ε | [0, 0.10] | always |
| `rf` | risk-free rate R_f | [0, 0.01] | always |
| `n` | periods n | {3…2 000} | always |
| `raw` | show raw returns | `off`, `on`; default `off` | always |

### Undefined rules

In this order of precedence (LAB09-3): at k = 0 every empirical value is '—' ("Needs at least 1 observation."); at k = 1 the variances, β̂, α̂, R² and the decomposition are '—' (needs 2); at k ≤ 2 every standard error, the t-statistic and the p-value are '—' (needs 3); when the market shocks have zero spread, β̂, α̂, every standard error, the residual standard error, the t-statistic, the p-value, the decomposition, R² and every SML β are '—' ("No spread in the market returns."); the market variance stays defined at 0 and the asset variance stays defined. R² and the asset variance are '—' when the asset's variance is 0; the t-statistic and the p-value are '—' when α̂'s standard error is 0 (s_ε = 0, or so small that it underflows). The theory is always defined, except the theory R² at β = 0 and s_ε = 0. α̂ is significant when the two-sided p-value of a Student t with k − 2 degrees of freedom is below 5 %.

### Presets

Each sets β, α and s_ε and keeps the market, R_f, n, the raw switch, the seed and progress: `typical` (β = 1.2, α = 0, s_ε = 5 %) · `defensive` (β = 0.6, α = 0, s_ε = 3 %) · `aggressive` (β = 1.8, α = 0, s_ε = 8 %) · `index-fund` (β = 1, α = 0, s_ε = 0).

### Try this

Each experiment sets only the listed values, the defaults otherwise, keeps the raw switch and the seed, and sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-one-year` | n = 12 | wide standard errors; raise n |
| `try-noise-alpha` | α = 0, n = 60 | a non-zero α̂ that is noise (LAB09-2) |
| `try-true-alpha` | α = 0.5 %, s_ε = 2 %, n = 240 | a real α, usually significant |
| `try-diversifiable` | β = 1, s_ε = 10 %, n = 120 | R² about 0.17: most risk is idiosyncratic |
| `try-sml` | n = 2 000 (or the largest rung at or below a lowered work level) | the five SML assets close to the line |

### Views

- **Scatter** (primary): (x_t, y_t), newest point highlighted; true line α + βx (`theory`) and OLS line α̂ + β̂x (`empirical`).
- **Risk decomposition** (secondary): stacked bar of total variance = systematic β²s_x² + idiosyncratic s_ε², theory vs sample (β̂²·var(x) + var(residuals), which equals var(y) exactly for OLS).
- **Security Market Line** (tertiary): five extra synthetic assets with β ∈ {0.5, 0.8, 1.0, 1.5, 2.0}, α = 0, same s_ε, plotted as (β̂, mean excess return) against the line E[y] = β·m_x. Demonstrates the equilibrium relation versus estimation noise.

### Readouts

| Empirical | Theory |
| --- | --- |
| β̂ = Cov(x, y)/Var(x), with standard error | β |
| α̂ with standard error and t-statistic | α |
| R² | β²s_x² / (β²s_x² + s_ε²) |
| systematic share of variance | same as R² |

Standard errors: s_e² = SSR/(n − 2); se(β̂) = s_e/√Σ(x − x̄)²; se(α̂) = s_e·√(1/n + x̄²/Σ(x − x̄)²).

### Acceptance criteria

- **LAB09-1** The explanation separates the CAPM equilibrium statement E[R_i] − R_f = β_i(E[R_m] − R_f) from the regression used to estimate α and β.
- **LAB09-2** With true α = 0, a non-zero α̂ is shown with its t-statistic and labelled as estimation noise unless it is significant.
- **LAB09-3** Zero sample variance of x blocks estimation with a reason; for n < 3 standard errors are undefined.
- **LAB09-4** Statistical test at defaults: β̂ and α̂ unbiased within ±4 SE; R² readout identity holds exactly.

---

## LAB10 — Black–Scholes and Replication

**Question:** why does an option have a unique price that does not depend on the expected return, and what happens when hedging is not continuous?

Model: geometric Brownian motion with exact steps `S_{t+Δt} = S_t·exp((b − ½σ²)Δt + σ√Δt·Z)`, with b = μ under P and b = r under Q. Constant r and σ, no dividends, no costs unless set.

Formulas: model dS_t = μS_t dt + σS_t dW_t; Black–Scholes PDE ∂V/∂t + ½σ²S²∂²V/∂S² + rS∂V/∂S − rV = 0, V(T, S) = payoff(S); d₁ = [ln(S₀/K) + (r + ½σ²)T]/(σ√T), d₂ = d₁ − σ√T; C = S₀Φ(d₁) − Ke^{−rT}Φ(d₂); P = Ke^{−rT}Φ(−d₂) − S₀Φ(−d₁). Limits: T = 0 → payoff; σ = 0 → C = max(S₀ − Ke^{−rT}, 0), P = max(Ke^{−rT} − S₀, 0).

The lab has three tabs sharing the contract and model parameters.

The copy of the Price and Monte Carlo tabs (title, description, paper note, captions, presets, Try this, readouts, Methodology) was decided in the copy file of spec Q-035 (`docs/Specs/archive/quant/Q-035-lab10-page-price-and-monte-carlo.copy.md`, DEC-296..315), the Hedging tab's copy (with the catalogue card and About's *Next*) in the copy file of spec Q-036 (`docs/Specs/archive/quant/Q-036-lab10-page-hedging.copy.md`, DEC-316..321); both are held in Quant.Web's `Text/Lab10Text`.

### Common parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Type | call / put | call | M |
| Spot S₀ | [10, 300] | 100 | M |
| Strike K | [10, 300] | 100 | M |
| Maturity T (years) | [0, 3] | 1 | M |
| Rate r | [−2 %, 10 %] | 3 % | M |
| Volatility σ | [0, 100 %] | 20 % | M |
| Expected return μ (P only) | [−20 %, 30 %] | 8 % | M |

### Tab A — Price (deterministic, no playback)

- Option value vs spot over [0.25K, 2K] for the current T, with the payoff at expiry and a marker at S₀. Dragging T morphs the curve towards the payoff.
- Readouts: price; Δ, Γ, vega, θ; put–call parity check C − P vs S₀ − Ke^{−rT} with the difference.
- A visible note and test: moving μ does not move anything in this tab.

### Tab B — Monte Carlo under Q

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Paths N | 1 … 200 000 | 20 000 | S |
| Measure | Q / P ("what if we ignore risk-neutrality") | Q | M |

S_T = S₀·exp((b − ½σ²)T + σ√T·Z_i), estimate e^{−rT}·mean(payoff), standard error from the sample. Progress unit: path; 1× = 1 000 paths/s.

Work level: N\* = 50 000 paths, measured in spec Q-035 (`Lab10.MonteCarloWorkWarningLevel`); above it the tab shows the DEC-54 state and the work notice. N\* is above the default N and every Try this value, so DEC-56's lowering does not apply.

Views: convergence of the estimate with ±1.96·SE band against the analytic price; histogram of S_T against its lognormal density. With measure P the result is labelled "discounted expected payoff under P — not the arbitrage-free price" and it moves with μ.

### Tab C — Delta hedging under P

Simulate M paths under P on a fine grid of n = round(252·T) steps (T is the step count: Δt = T/n, remaining time τᵢ = (n − i)·T/n). The hedger knows only its own model, so V₀, every delta and the marked model value use the hedge volatility σ_h, while the paths use the true σ (DEC-287). The replicating portfolio starts with V₀ = the model price at σ_h: it holds Δ₀ shares and cash B₀ = V₀ − Δ₀S₀ − κ|Δ₀|S₀ (the first purchase pays the cost). Each step, in this order: cash accrues, B ← B·e^{rΔt}; the price moves to Sᵢ; at a rebalancing date Δ is reset to the model delta at (Sᵢ, τᵢ, σ_h), the trade is financed from cash and the proportional cost κ·|ΔΔ|·Sᵢ is deducted (self-financing, LAB10-5). Rebalancing dates are steps 0, k, 2k, ... below n; there is no trade and no cost at T, and the shares held are not sold. Portfolio Πᵢ = ΔSᵢ + B. At T: hedge error e = V_T − payoff.

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Paths M | 1 … 2 000 | 100 (DEC-319) | S |
| Rebalancing | daily / weekly / monthly / quarterly (every 1 / 5 / 21 / 63 steps) | weekly | M |
| Hedge volatility σ_h | [1 %, 100 %], linked to σ by default | = σ | M |
| Transaction cost κ | [0, 1 %] | 0 | M |

Rebalancing frequency is a Model parameter: the paths stay the same and only the hedge changes, so the error histogram morphs as the user switches frequency. Progress unit: time step (all paths). 1× ≈ 12 steps/s. Disabled with a reason when T = 0 or σ = 0.

Intermediate error. Before T the error at step i is the mark-to-model error eᵢ = Πᵢ − Cᵢ, with Cᵢ the model option value at (Sᵢ, τᵢ, σ_h) (the payoff at T), so the histogram fills as progress advances and ends in the e above. At step 0 it is −κ|Δ₀|S₀ on every path.

Views: one highlighted path (path 1 only) showing S_t, Δ_t, V_t and the model option value C(t, S_t); histogram of e over all paths; small chart of sd(e) against the number of rebalances for all four frequencies, with the approximate reference sd ≈ e^{rT}·√(π/4)·σ·vega/√(number of rebalances), valued at maturity like e (Kamal & Derman, labelled approximate, near-the-money). The reference uses the true σ and vega, whatever σ_h and κ.

As built (spec Q-036, DEC-318): three rows on one time axis - "Price S" (path 1, the strike, the rebalancing dates), "Hedge and model value" (Π_t of the selected frequency under P against C(t, S_t) at σ_h under Q, the gap at T labelled "e") and "Delta Δ" (a step line) - over the "Hedge error" histogram (40 bars over the error range, counters below and above) and "Spread against rebalances", log-log, with the four frequencies' markers and the reference drawn as a straight line. Price and value y fit path 1's computed prefix and widen as it grows; a model drag previews a step prefix and holds the axes, while `maturity` and `hpaths` hold (DEC-317).

Work level: N\* = 25 200 path-steps (M · n), measured at x6 in spec Q-036 (`Lab10.HedgeWorkWarningLevel`); above it the tab shows the DEC-54 state and the work notice. N\* is below the former default M = 500 at T = 1, so DEC-56 lowers the default M and the Hedging Try this items to 100 (DEC-319).

Error range (DEC-289). The histogram's range is fixed by the parameters and the selected frequency, never by progress, and a frequency switch morphs it. With g = e^{rT} and L = max(4·reference sd, 10⁻⁶·S₀): c = g·(V(σ_h) − V(σ)) is the expected drift from a wrong σ_h, C = g·κ·S₀·(|Δ₀| + √(2/π)·Γ₀·S₀·σ·√(T·rebalances)) a Leland-type estimate of the expected cost (Δ₀, Γ₀ at σ_h; 0 if Γ₀ is not finite), and the range is [min(0, c) − 1.5·C − L, max(0, c) + L] (costs are a one-sided loss with their own spread). It is ±4 references at σ_h = σ and κ = 0 and always contains 0; errors outside are counted below and above. Disabled when T = 0 or σ = 0 (or σ_h is so small that the last step has no diffusion).

### Page, path and URL keys

Path `/labs/black-scholes-and-replication` (DEC-237). One page with tabs "Price", "Monte Carlo", "Hedging", the active one the first lab key `tab` (DEC-271). The shared parameters, μ included, sit above the tab section; a tab's own parameters show only on its tab but keep their keys whatever the tab, so a tab switch loses nothing. One seed; each stochastic tab keeps its own progress, and `t` is the active tab's progress, never written on Price (DEC-269). Rates, volatilities and the cost are fractions per year in the link and in code (`sigma=0.2` is 20 %); the panel shows percent (DEC-278, FIN-02).

ENG-40 with these keys, in this order. Keys are lowercase. A key is written only when it differs from its default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `tab` | active tab | `price` (default), `monte-carlo`, `hedging` | always |
| `type` | option type | `call` (default), `put` | always |
| `s0` | spot S₀ | [10, 300] | always |
| `strike` | strike K | [10, 300] | always |
| `maturity` | maturity T | [0, 3] | always |
| `rate` | rate r | [−0.02, 0.10] | always |
| `sigma` | volatility σ | [0, 1] | always |
| `mu` | expected return μ | [−0.20, 0.30] | always |
| `paths` | paths N | {1…200 000} | always (shown on Monte Carlo) |
| `measure` | measure | `q` (default), `p` | always (shown on Monte Carlo) |
| `hpaths` | paths M | {1…2 000} | always (shown on Hedging) |
| `rebal` | rebalancing | `daily`, `weekly` (default), `monthly`, `quarterly` | always (shown on Hedging) |
| `hvol` | hedge volatility | `same` (default), `own` | always (shown on Hedging) |
| `sigmah` | hedge volatility σ_h | [0.01, 1] | only when `hvol = own` |
| `cost` | transaction cost κ | [0, 0.01] | always (shown on Hedging) |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |
| `t` | progress | Monte Carlo {0…N}; Hedging {0…round(252·T)}; absent opens `ready` at 0 | written if not 0; never on Price |

With `hvol = same` the hedge volatility is σ and a non-default `sigmah` is not written (DEC-278).

### Presets

DEC-273. All are calls with K = 100, T = 1, r = 3 %; each sets type, S₀, K, T, r and σ and keeps μ, the tab, the tab parameters, sizes, seed and progress.

| Id | Label | S₀ | σ |
| --- | --- | --- | --- |
| `at-the-money` | At the money (S₀ = K = 100) | 100 | 20 % |
| `in-the-money` | In the money (S₀ = 120) | 120 | 20 % |
| `out-of-the-money` | Out of the money (S₀ = 80) | 80 | 20 % |
| `high-volatility` | High volatility (σ = 60 %) | 100 | 60 % |

### Try this

DEC-274. Ten items; the block lists only the active tab's items (3-5 per tab, doc 02). Each sets the at-the-money values plus its own and the tab, keeps the seed, and ends at End on Monte Carlo and Hedging; Price keeps the progress.

| Id | Tab | Sets |
| --- | --- | --- |
| `try-mu-moves-nothing` | Price | μ = 25 % |
| `try-near-expiry` | Price | T = 0.05 |
| `try-parity` | Price | put |
| `try-monte-carlo-converges` | Monte Carlo | N = 20 000, Q |
| `try-wrong-measure` | Monte Carlo | N = 20 000, P, μ = 20 % |
| `try-deep-out-of-the-money` | Monte Carlo | K = 160, N = 20 000, Q |
| `try-hedge-weekly` | Hedging | M = 100 (DEC-319), weekly, σ_h = σ, κ = 0 |
| `try-hedge-daily` | Hedging | as weekly, daily |
| `try-wrong-hedge-volatility` | Hedging | as weekly, σ_h = 30 % |
| `try-costs` | Hedging | as weekly, daily, κ = 0.5 % |

### Limits, Greeks and the terminal histogram

- **Greeks at the limits (DEC-276).** At T = 0 or σ = 0 the Greeks are undefined: shown "—" with "Needs T > 0 and σ > 0."; there are no one-sided limits. The price stays defined by the limits above (LAB10-3).
- **Convergence band (DEC-277).** Centred on the measure's expected value with the theory standard error, Expected ± 1.96·SE(n), as LAB07 (DEC-166). The readout standard error is the sample one. The Black–Scholes price line is always drawn; under P a second line "Expected under P" is drawn.
- **Distribution of S_T (DEC-275).** 40 equal bins over the lognormal 0.001 and 0.999 quantiles, or [0.5m, 1.5m] when σ√T = 0 or the computed range collapses. The range is fixed by the parameters and never moves with progress; counters show samples outside. The strike line "K" and the in-the-money tint are drawn only where K lies in the range; K never widens it (DEC-210, DEC-218).

### Acceptance criteria

- **LAB10-1** Put–call parity holds within 1e-12 relative for all parameters in range.
- **LAB10-2** Price and Monte Carlo under Q are unaffected by μ.
- **LAB10-3** T = 0 and σ = 0 return the limits above; closed-form formulas are evaluated only for T > 0 and σ > 0.
- **LAB10-4** Monte Carlo under Q is within ±4 SE of the analytic price (statistical test).
- **LAB10-5** Self-financing: at every rebalancing, the cash change equals −(share change)·S − cost, checked as an invariant in tests.
- **LAB10-6** With σ_h = σ and κ = 0, mean hedge error is within ±4 SE of 0 and sd(e) decreases as frequency increases. The explanation states that discrete hedging leaves a residual error and that perfect replication requires continuous trading.

---

## LAB11 — Dupire and Local Volatility

**Question:** how can a whole surface of option prices be turned back into a volatility that depends on time and price, and why is that fragile?

Deterministic lab, no playback. r = q = 0. S₀ = 100 and is not a parameter.

Path: `/labs/dupire-and-local-volatility` (DEC-237). The computation and the link are specified in Q-037 (`docs/Specs/archive/quant/Q-037-lab11-model.md`) and described in `docs/Architecture/quant/labs/lab11-dupire-and-local-volatility.md`. The page's copy (title, description, paper note, panel, selector, heatmap and slice words, readouts, checks, caveats, About, Methodology) was decided in the copy file of spec Q-038 (`docs/Specs/archive/quant/Q-038-lab11-page.copy.md`) and is held in Quant.Web's `Text/Lab11Text`.

### Pipeline

1. **True local volatility** from the family `σ_loc(t, S) = σ₀ · (1 + s·tanh(x) + c·tanh²(x)) · (1 + τ·t)`, with x = ln(S/S₀). Bounded and strictly positive over the allowed ranges. Setting s = c = τ = 0 gives constant σ, the first control case.
2. **Synthetic call surface** C(T, K) from the forward Dupire PDE `∂_T C = ½·σ_loc²(T, K)·K²·∂²_K C`, C(0, K) = max(S₀ − K, 0), boundaries C(T, K_min) = S₀ − K_min and C(T, K_max) = 0. Grid K ∈ [0.25·S₀, 2.5·S₀] with 201 nodes, T ∈ (0, 2] with 100 steps; Crank–Nicolson with 4 implicit half-steps at the start. Only model-generated surfaces are used; a hand-drawn smile is never an input.
3. **Quotes**: the surface sampled on a coarser quote grid (every 4th strike, every 2nd maturity), optionally with noise ε·Z per quote (seeded).
4. **Smoothing** (optional): Gaussian kernel across strikes, bandwidth h.
5. **Implied volatility** per quote by Black–Scholes inversion (bracketing method).
6. **Recovered local volatility** `σ̂_loc²(T, K) = 2·∂_T C / (K²·∂²_K C)` by central finite differences on the quote grid.
7. **Validity mask**: a cell is invalid if ∂²_K C is below a threshold (1e-8·S₀ per unit K²), ∂_T C < 0, the result is non-finite or negative, or the cell is on the grid edge. Invalid cells are shown hatched; they are never silently clipped or filled.
8. **Repricing**: solve the PDE again with σ̂_loc; invalid cells use the nearest valid value, and the view states how many cells were substituted. Report the price difference.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Base volatility σ₀ | [5 %, 60 %] | 20 % | M |
| Skew s | [−0.5, 0.5] | −0.3 | M |
| Curvature c | [0, 0.5] | 0.1 | M |
| Term slope τ (per year) | [−0.3, 0.5] | 0 | M |
| Quote noise ε (price units) | [0, 0.05] | 0 | M |
| Smoothing bandwidth h | [0, 0.1·S₀] | 0 | M |
| Maturity slice T* | [0.02, 1.98], snapped to a quote maturity (DEC-334) | 0.5 | V |
| Surface display | 3D / heatmap | *Deferred (DEC-331): surfaces are 2D heatmaps only; the 3D view is not built.* | V |

All recomputation is fast enough to be live (a PDE on 201 × 100 nodes per change); progressive preview applies if not.

### Link keys, grid and mask

| Key | Parameter | Range | Default |
| --- | --- | --- | --- |
| `sigma0` | σ₀ (fraction, shown in %) | 0.05 .. 0.60 | 0.20 |
| `skew` | s | −0.5 .. 0.5 | −0.3 |
| `curv` | c | 0 .. 0.5 | 0.1 |
| `slope` | τ | −0.3 .. 0.5 | 0 |
| `noise` | ε | 0 .. 0.05 | 0 |
| `smooth` | h (price units) | 0 .. 10 | 0 |
| `tstar` | T* | 0.02 .. 1.98 | 0.5 |
| `surface` | shown surface | `local`, `price`, `implied`, `recovered`, `error` | `recovered` |

An out-of-range `tstar` falls back to the default and names the key (ENG-42). Default seed `3f9a01c2` (DEC-21).

- **Quote grid**: 51 strikes (every 4th fine strike, spacing 4.5, 25 .. 250) and 50 maturities 0.02, 0.06, .., 1.98 (the odd fine steps, DEC-334). The top maturity row is an edge row, so no cell at T = 1.98 is valid.
- **T\* snapping**: T* is snapped to the nearest quote maturity, a tie to the lower; the field, heading, marker and canonical link show the snapped value (DEC-334).
- **Mask order**: the first failing rule decides a cell's status: grid edge, then ∂²_K C below 1e-6 (1e-8·S₀ per unit K² at S₀ = 100), then ∂_T C < 0, then a non-finite result, then a negative one. Invalid cells include the edge cells.
- **Slack**: the no-arbitrage checks use an absolute slack of 1e-10 in price units.
- **Repricing rule**: a non-valid cell takes the nearest valid cell (smallest dm² + dq² on the quote grid, then the lower maturity, then the lower strike); the second solve uses the table bilinearly in (T, K), flat beyond its edges. The price difference is reported over the interior region (K ∈ [60, 160], T ∈ [0.1, 2]). With no valid cell nothing is repriced and the readout is undefined.
- **Presets** (DEC-338), each setting σ₀, s, c and τ and keeping noise, smoothing, views and seed: `flat` (0.20, 0, 0, 0), `equity-skew` (0.20, −0.3, 0.1, 0; the defaults), `smile` (0.20, 0, 0.4, 0), `rising-term` (0.20, −0.3, 0.1, 0.4).

### Views

- **Surfaces** (primary, switchable): true σ_loc, call prices C, implied σ_imp, recovered σ̂_loc with the invalid mask, and |σ̂_loc − σ_loc| error. Axes: maturity, strike (or spot for local vol), value.
- **Slice at T*** (secondary): σ_loc(T*, ·), σ̂_loc(T*, ·) and σ_imp(T*, ·) on one chart against strike — shows that the implied smile is flatter than the local one.
- **No-arbitrage checks** (panel): bounds max(S₀ − K, 0) ≤ C ≤ S₀; −1 ≤ ∂_K C ≤ 0; ∂²_K C ≥ 0; ∂_T C ≥ 0 — each pass/fail with count of violating quotes.

### Try this

Raise the noise ε from 0 to 0.01: invalid cells bloom in the wings and short maturities — the second derivative amplifies noise. Then raise smoothing h and watch them recover at the cost of bias.

Five curated items (DEC-339), each setting only the listed values and keeping the seed:

| Id | Sets |
| --- | --- |
| `try-flat-control` | σ₀ 0.20, s 0, c 0, τ 0, ε 0, h 0, surface recovered |
| `try-implied-flatter` | σ₀ 0.20, s −0.3, c 0.1, τ 0, ε 0, h 0, T* 0.5 |
| `try-noise` | the defaults' model values, ε 0.01, h 0, surface recovered |
| `try-smoothing` | the defaults' model values, ε 0.01, h 4, surface recovered |
| `try-term` | σ₀ 0.20, s −0.3, c 0.1, τ 0.4, ε 0, h 0, surface local |

### Acceptance criteria

- **LAB11-1** Constant σ (s = c = τ = 0, ε = 0): implied volatility equals σ₀ within 1e-4 and σ̂_loc equals σ₀ within 0.002 on the acceptance region T ≥ 0.5, |ln(K/S₀)| < σ₀√T (DEC-341). On the interior region K ∈ [0.6, 1.6]·S₀, T ∈ [0.1, 2] the error at short maturities and in the wings is larger (a method limit) and is shown on the page.
- **LAB11-2** Default family (ε = 0): |σ̂_loc − σ_loc| ≤ 0.01 on the acceptance region (DEC-341).
- **LAB11-3** With ε = 0 and h = 0 all no-arbitrage checks pass; with h > 0 the checks count what smoothing does to the quotes (DEC-340).
- **LAB11-4** Implied and local volatility are always labelled differently and never drawn as the same series.
- **LAB11-5** Invalid cells are visible and counted; substitutions in repricing are reported.
- **LAB11-6** Surfaces are independent of the seed when ε = 0.

---

## LAB12 — Carr–Madan and Fourier–FFT Pricing

**Question:** how can a whole strip of option prices be computed at once from a characteristic function, and what controls its accuracy?

Model: GBM under Q (same as LAB10, no dividends). Characteristic function of s_T = ln S_T:
`φ(u) = exp( i·u·(ln S₀ + (r − ½σ²)T) − ½σ²u²T )`.

With log-strike k = ln K and damping a > 0:
`ψ(v) = e^{−rT}·φ(v − (a + 1)i) / (a² + a − v² + i(2a + 1)v)`,
`C(k) = (e^{−a·k}/π) · ∫₀^∞ Re[ e^{−i·v·k} ψ(v) ] dv`.

Discretisation: v_j = j·η, j = 0…N − 1; strike spacing λ = 2π/(N·η); log-strike grid k_u = ln S₀ − N·λ/2 + λ·u, u = 0…N − 1, centred at the money. Simpson weights w_j = (η/3)·(3 + (−1)^{j+1} − δ_{j0}). The sum over j is one FFT of length N. Prices at arbitrary strikes are interpolated in k.

FFT is a numerical method for a given model; it is never presented as a different model.

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| S₀, r, σ, T | as LAB10 (T ∈ [0.05, 3]) | as LAB10 | M |
| Grid size N = 2ⁿ | n = 6 … 16 | n = 12 (4 096) | St |
| Frequency step η | [0.01, 1] | 0.25 | St |
| Damping a | [0.1, 5] | 1.5 | M |
| Quadrature | Simpson / trapezoid | Simpson | St |
| Interpolation in k | linear / cubic | cubic | St |
| Monte Carlo paths (reference) | 1 000 … 200 000 | 50 000 | S |
| Strike for integrand view | [0.5·S₀, 2·S₀] | S₀ | V |

Work level: N\* = 50 000 paths (`Lab12.WorkWarningLevel`, DEC-56's floor, the default) and grid exponent n = 14 (`Lab12.GridWarningExponent`), measured at x6 in spec Q-043 (DEC-379); above the paths level the page shows the DEC-54 state and the work notice, above n = 14 the grid warning line only. The 50 000 paths flick misses ENG-61 and is a named residual (DEC-379).

### Views

- **Price vs strike** (primary): FFT grid nodes as dots, analytic Black–Scholes curve, Monte Carlo at 7 strikes with ±1.96·SE bars (Q badge).
- **Error vs strike** (secondary, log scale): |FFT − analytic| and the Monte Carlo SE, on the same strike window [0.5·S₀, 2·S₀].
- **Integrand** (tertiary): Re[e^{−ivk}ψ(v)] against v for the chosen strike, with the truncation point N·η marked — shows why η, N and a matter.
- **Grid facts**: λ (= Δk), price-strike spacing near S₀ (≈ S₀·λ), k range, the trade-off λ·η = 2π/N.

### Readouts

Max absolute error in [0.7·S₀, 1.4·S₀]; measured time per strike for analytic, FFT (whole strip) and Monte Carlo — labelled "measured on this device; no speed advantage is guaranteed".

### Page, path and URL keys

Path `/labs/carr-madan-and-fft-pricing` (DEC-237). The computation and the link are specified in Q-039 (`docs/Specs/archive/quant/Q-039-lab12-model.md`) and described in `docs/Architecture/quant/labs/lab12-carr-madan-and-fft-pricing.md`. The page's copy (title, description, paper note, shared-model line, panel, chart words, captions, readouts, grid facts, caveats, About, Methodology) was decided in the copy file of spec Q-040 (`docs/Specs/archive/quant/Q-040-lab12-page.copy.md`, DEC-376, DEC-377) and is held in Quant.Web's `Text/Lab12Text`. No progress: the lab has no progress unit in the link, so there is no `t` key and no `ready` state; the Monte Carlo reference is computed in full for the chosen path count. Rates and volatilities are fractions per year in the link and in code (`sigma=0.2` is 20 %); the page shows percent (FIN-02).

ENG-40 with these keys, in this order. Keys are lowercase. A key is written only when it differs from its default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `s0` | spot S₀ | [10, 300] | always |
| `rate` | rate r | [−0.02, 0.10] | always |
| `sigma` | volatility σ | [0, 1] | always |
| `maturity` | maturity T | [0.05, 3] | always |
| `n` | grid exponent n (N = 2ⁿ) | {6…16}; default 12 | always |
| `eta` | frequency step η | [0.01, 1]; default 0.25 | always |
| `damping` | damping a | [0.1, 5]; default 1.5 | always |
| `quad` | quadrature | `simpson` (default), `trapezoid` | always |
| `interp` | interpolation in k | `cubic` (default), `linear` | always |
| `paths` | Monte Carlo paths | {1 000…200 000}; default 50 000 | always |
| `kstar` | integrand strike K\*/S₀ | [0.5, 2]; default 1 | always |
| `v` | engine version | ENG-40 | always written |
| `s` | seed | ENG-40 | always written |

### Method details (engine v1)

- **Trapezoid rule**: w₀ = η/2 and wⱼ = η for j = 1 … N − 1, with no end correction at j = N − 1 (as Simpson's has none); the truncation at N·η is its own error term.
- **Interpolation stencils**: with f = N/2 + ln(K/S₀)/λ and i = ⌊f⌋, linear uses nodes i, i + 1; cubic is the 4-point Lagrange polynomial over nodes i − 1 … i + 2 (local, exact for cubics). A stencil node without a finite price makes the price undefined (`NonFiniteGridPrice`).
- **Grid**: node N/2 is the money exactly (strike S₀); the accuracy window [0.7·S₀, 1.4·S₀] is checked at its grid nodes (max node error) and at 141 strikes K = S₀·(0.7 + 0.005·i), i = 0 … 140 (max interpolated error).
- **Monte Carlo reference**: path i takes the first normal of the stream `("lab12", "z", i)`; S_T = S₀·exp((r − σ²/2)·T + σ√T·Z_i); seven strikes K_s = S₀·2^((s − 3)/3), s = 0 … 6 (about 0.5·S₀ to 2·S₀), each with e^{−rT}·mean(payoff) and standard error from the sample. FFT and analytic prices do not depend on the seed. Default seed `3f9a01c2` (DEC-21). Work level: 200 000 paths (the maximum).

### Presets

Each sets S₀, r, σ and T and keeps the grid, damping, the method choices, the paths, K\* and the seed:

| Id | S₀ | r | σ | T |
| --- | --- | --- | --- | --- |
| `standard` | 100 | 3 % | 20 % | 1 |
| `short-dated` | 100 | 3 % | 20 % | 0.05 |
| `long-dated` | 100 | 3 % | 20 % | 3 |
| `high-volatility` | 100 | 3 % | 60 % | 1 |

### Try this

Each sets the `standard` model values plus the listed value, the defaults otherwise, and keeps the seed. In this order:

| Id | Sets |
| --- | --- |
| `try-coarse-grid` | n = 6 |
| `try-coarse-frequency` | η = 1 |
| `try-weak-damping` | a = 0.1 |
| `try-trapezoid` | quadrature = trapezoid |
| `try-linear` | interpolation = linear |
| `try-few-paths` | paths = 1 000 |

### Measured tolerances (O-07, spec Q-039)

At the defaults (S₀ = 100, n = 12, η = 0.25, a = 1.5), measured by the engine and matching a numpy prototype:

| Quantity | Measured | Tolerance |
| --- | --- | --- |
| Worst node error over [70, 140], Simpson | 2.17e-7 (u = 1996, K ≈ 72.68) | 1e-6 (LAB12-2) |
| Worst node error, trapezoid | 5.0e-14 | 1e-6 |
| Worst interpolated error over the 141 strikes, cubic | 3.0e-7 (K = 77.5) | 1e-4 (LAB12-2) |
| Worst interpolated error, linear (not the default; `try-linear`) | 7.4e-4 (K = 110) | none |
| Largest node change doubling N (n 12 to 13, η fixed) | 0 (truncation only) | 1e-6 (LAB12-3) |

The tolerances hold, so O-07 is answered for LAB12 with the values of document 5 unchanged. Linear interpolation exceeds 1e-4 by design: it is the method's limit and is shown on the page.

### Acceptance criteria

- **LAB12-1** a > 0 is enforced; the condition E_Q[S_T^{a+1}] < ∞ is stated (always true for GBM, checked for any future model).
- **LAB12-2** At defaults, |FFT − analytic| ≤ 1e-6 at grid nodes and ≤ 1e-4 after interpolation, for strikes in [0.7·S₀, 1.4·S₀] (S₀ = 100). Confirmed by measurement in spec Q-039 ([O-07](08-open-questions.md)); the interpolated bound is for the default cubic interpolation.
- **LAB12-3** Doubling N with η fixed changes node prices in the window by ≤ 1e-6.
- **LAB12-4** FFT and analytic prices do not depend on the seed; Monte Carlo does and shows its SE.
- **LAB12-5** Grid parameters, quadrature, interpolation, error and time are all visible next to the comparison.

**Possible extension** ([O-06](08-open-questions.md)): a second model without a simple closed form (Merton jump-diffusion), where FFT and Monte Carlo are compared against a series reference. This is where the method's value is clearest.

---

## LAB15 — Heston and Stochastic Volatility

**Question:** what happens to option prices when volatility is itself random, and which parameter shapes the implied-volatility smile?

Path: `/labs/heston-and-stochastic-volatility` (DEC-448). Prerequisites: option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps. Estimated time: about 15 min. Release 1.3.

Under Q only (FIN-03; every chart and readout carries the Q badge):
dS_t = r·S_t dt + √v_t·S_t dW_t^S, dv_t = κ(θ − v_t)dt + ξ√v_t dW_t^v, dW^S dW^v = ρ dt.
Prices come from Heston's semi-closed form: the characteristic function of ln S_T, inverted by numerical integration (DEC-452); the numerically stable form of the characteristic function and the quadrature are Q-067's. Monte Carlo serves only as the Paths tab's check (FIN-05: same model, contract and parameters, shown once above the comparison; statistical and quadrature error reported separately).

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Spot S₀ | [10, 300] | 100 | M |
| Rate r | [−2 %, 10 %] | 3 % | M |
| Initial variance v₀ | [0.0025, 0.25] | 0.04 | M |
| Long-run variance θ | [0.0025, 0.25] | 0.04 | M |
| Mean reversion κ | [0.1, 10] | 2 | M |
| Vol of vol ξ | [0.01, 1.5] | 0.3 | M |
| Correlation ρ | [−0.95, 0.95] | −0.7 | M |
| Longest maturity T (years) | [0.1, 3] | 1 | M |
| Check strike K/S₀ (Paths tab) | [0.5, 2] | 1 | M |
| Paths (Paths tab) | 100 … 20 000 | 100 | S |
| Steps per year (Paths tab) | 12 … 504 | 252 | St |

v₀ and θ are variances, each with the secondary label "≈ √v %" (0.04 shows "≈ 20 % vol") (DEC-452). The smile tab shows the maturities T/4, T/2 and T.

### Feller condition

A readout on both tabs: "2κθ = … vs ξ² = …", labelled "Feller condition holds" when 2κθ ≥ ξ², else "Feller condition violated: variance can reach 0". A violation is allowed, never clamped (DEC-452). At the defaults 2κθ = 0.16 ≥ ξ² = 0.09: the condition holds; `equity-skew` and `try-variance-hits-zero` violate it.

### Page, path and URL keys

One page with tabs "Smile" and "Paths", in that order, the active one the first key `tab` (as LAB10, DEC-271); the model parameters sit above the tabs, a tab's own parameters show only on it but keep their keys. The shared model line sits above the stage on both tabs (as LAB12). Rates and variances are fractions in the link and in code; the panel shows the rate in percent. The Paths tab has progress (unit: path, 1× = 100 paths/s, `t` its progress); the Smile tab has none (Q-032's mode).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `tab` | active tab | `smile` (default), `paths` | always |
| `s0` | spot | [10, 300] | always |
| `rate` | rate | [−0.02, 0.10] | always |
| `v0` | initial variance | [0.0025, 0.25] | always |
| `theta` | long-run variance | [0.0025, 0.25] | always |
| `kappa` | mean reversion | [0.1, 10] | always |
| `xi` | vol of vol | [0.01, 1.5] | always |
| `rho` | correlation | [−0.95, 0.95] | always |
| `maturity` | longest maturity | [0.1, 3] | always |
| `kstar` | check strike / S₀ | [0.5, 2] | always |
| `paths` | paths | {100…20 000} | always |
| `steps` | steps per year | {12…504} | always |

Work level: N\* = 25 200 path-steps (paths · total steps), measured at x6 in spec Q-070 (`Lab15.PathsWorkWarningLevel`); above it the Paths tab shows the DEC-54 state and the work notice. N\* is below 200 × 252, so DEC-56 lowers the default paths to 100 (DEC-581); `try-variance-hits-zero` and the presets use the default.

### Views

- **Paths tab**: the first 50 paths of S and of v on two stacked charts, with the paths reaching v = 0 marked; the histogram of ln S_T against the normal density of ln S_T under Black–Scholes with the at-the-money implied volatility at T; the check readout.
- **Smile tab**: implied volatility against K/S₀ ∈ [0.7, 1.4] for T/4, T/2 and T; the at-the-money term structure over (0, T]; a 2D implied-volatility heatmap over (K/S₀ ∈ [0.7, 1.4], maturity), no 3D (DEC-331).

### Readouts

| Tab | Empirical | Theory |
| --- | --- | --- |
| Paths | Monte Carlo call price at K with standard error | semi-closed-form price at K |
| Paths | share of paths whose variance reached 0 | — |
| Smile | — | ATM implied volatility at T; skew IV(0.9 S₀) − IV(1.1 S₀) at T |
| both | — | Feller readout |

An implied volatility is '—' when the out-of-the-money price is below 10⁻⁹ S₀ or below 1000 times the pricer's reported truncation bound, lies outside the no-arbitrage bounds, or the root is not found ("No implied volatility for this price."); such heatmap cells are masked (DEC-533).

### Presets

Each sets v₀, θ, κ, ξ and ρ and keeps S₀, r, T, the Paths tab's values, the tab, the seed and progress: `equity-skew` (0.04, 0.04, 2, 0.5, −0.7) · `symmetric-smile` (0.04, 0.04, 2, 0.8, 0) · `near-black-scholes` (0.04, 0.04, 2, 0.01, 0) · `rising-term` (0.02, 0.06, 1.5, 0.4, −0.5).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, and ends at *End* on the Paths items; the Smile items keep the progress (DEC-532). In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-flip-skew` | ρ = 0.6 | the skew turns: ρ sets its sign |
| `try-vol-of-vol` | ξ = 1.2 | a deeper smile: ξ sets the curvature |
| `try-fast-reversion` | κ = 8 | the term structure flattens quickly to √θ |
| `try-falling-term` | v₀ = 0.09 | ATM volatility falls from 30 % towards 20 % |
| `try-black-scholes` | ξ = 0.01, ρ = 0 | an almost flat smile at 20 % |
| `try-variance-hits-zero` | tab paths, ξ = 1, κ = 1 | variance paths touch 0 (Feller violated) |

### Acceptance criteria

- **LAB15-1** With ξ = 0.01, ρ = 0 and v₀ = θ, every implied volatility on the smile is within 0.001 of √v₀.
- **LAB15-2** The semi-closed-form price agrees with an independent reference (Q-067 names it) within relative 1e-6 at the reference points, and respects the no-arbitrage bounds over the parameter corners wherever the pricer reports no truncation bound. At the slow-decay corners (small v₀ and κθT, large ξ, |ρ| near 1) the pricer may report a truncation bound E instead; there an implied volatility whose out-of-the-money price is below 1000 E is '—', as below the price floor (DEC-533).
- **LAB15-3** Statistical test (3.8) at the defaults (Feller holds) and steps 252: over 200 seeds, the mean Monte Carlo price is within ±4 SE of the semi-closed form, where SE is the standard error of that 200-seed mean (one run's SE / √200); the discretisation bias at steps 252 is at most one such SE, which Q-068 measures, and if it is larger Q-068 raises the steps the test uses and records the value.
- **LAB15-4** The Feller readout labels as stated, and the violation never clamps a parameter.
- **LAB15-5** Every chart and readout carries the Q badge (FIN-03); the semi-closed-form prices and implied volatilities do not depend on the seed (FIN-04).
- **LAB15-6** The explanation states what ρ, ξ, κ and θ do to the smile and term structure, and that the characteristic function priced here is the one Carr–Madan's FFT inverts in LAB12.

### LAB15 measured tolerances and reference points

Measured at Q-067 (S0 100 throughout). **Tolerances.** Doubles agree at relative 1e-12 or absolute 1e-12 near zero; the pinned goldens at 1e-12; LAB15-2's reference points at relative 1e-6. The Black-Scholes limit (xi 0.01, rho 0, v0 = theta, T 1) is within 3e-6 S0 of `BlackScholes.Price` at root v0; the measured worst is 2.39e-6 S0 at K/S0 1.0375, the O(xi^2) difference of the two models, not an error.

**Corner sweep** (T in {0.0025, 0.1, 3}; v0 and theta in {0.0025, 0.25}; xi in {0.01, 1.5}; rho = +-0.95; kappa in {0.1, 10}; K/S0 in {0.5, 0.7, 1, 1.4, 2}; S0 in {10, 300}; single-strike, grid and ATM sets; references checked against 30-digit mpmath):

- Where the truncation bound is 0, every price is within 7.9e-16 S0 of the reference (worst: single strike, T 0.0025, theta 0.25, kappa 10, xi 1.5, K/S0 1.4) and at most 3.6e-16 S0 outside the no-arbitrage interval.
- Where a bound E is reported (424 prices, all at v0 0.0025 and xi 1.5), none is further than E from the reference; the worst error is 2.7e-2 E.
- The reference points are within relative 1.3e-11 of the reference, none with a bound; the characteristic function is within 2.2e-16 of mpmath at the nodes of T 3, kappa 10, xi 0.01, theta 0.25 (the cancelling form: 1.1e-10).
- At the worst slow-decay corner (v0 = theta 0.0025, kappa 0.1, xi 1.5, rho -0.95) the smile rows at T/4, T/2 and T have an undefined implied volatility at 17, 11 and 0 of 57 strikes at T 3, r 0.1, and 48, 39 and 30 at T 0.1.

**Reference points.** 16 parameter sets (the defaults, the four doc 05 presets, 11 one-key corners from the defaults) and Fang and Oosterlee 2008's Heston case (their 10-digit 5.785155450 against 5.785155434 here, 1.6e-8 apart), at K/S0 0.7, 1 and 1.4, as call prices to 10 significant digits (the tests hold 25) from an independent mpmath P1/P2 script; points below 1e-6 S0 are dropped (T 0.1 at K/S0 1.4, 3.4e-14 S0). The tests are in `Lab15HestonTests`.

| Set | v0 | theta | kappa | xi | rho | T | r | C(70) | C(100) | C(140) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| defaults | 0.04 | 0.04 | 2.0 | 0.3 | -0.7 | 1.0 | 0.03 | 32.55214506 | 9.242521074 | 0.1479906813 |
| equity-skew | 0.04 | 0.04 | 2.0 | 0.5 | -0.7 | 1.0 | 0.03 | 32.7368261 | 8.929410454 | 0.07686230145 |
| symmetric-smile | 0.04 | 0.04 | 2.0 | 0.8 | 0.0 | 1.0 | 0.03 | 32.477957 | 8.469842861 | 0.9537965509 |
| near-black-scholes | 0.04 | 0.04 | 2.0 | 0.01 | 0.0 | 1.0 | 0.03 | 32.23525746 | 9.413176236 | 0.6321656765 |
| rising-term | 0.02 | 0.06 | 1.5 | 0.4 | -0.5 | 1.0 | 0.03 | 32.55726525 | 9.016211221 | 0.2544457322 |
| xi 1.5 | 0.04 | 0.04 | 2.0 | 1.5 | -0.7 | 1.0 | 0.03 | 33.00610546 | 7.260209642 | 0.08411178821 |
| rho -0.95 | 0.04 | 0.04 | 2.0 | 0.3 | -0.95 | 1.0 | 0.03 | 32.64287346 | 9.231351122 | 0.0139494119 |
| rho 0.95 | 0.04 | 0.04 | 2.0 | 0.3 | 0.95 | 1.0 | 0.03 | 32.06887974 | 9.05922847 | 1.553186072 |
| kappa 0.1 | 0.04 | 0.04 | 0.1 | 0.3 | -0.7 | 1.0 | 0.03 | 32.76854259 | 8.907851705 | 0.09825231497 |
| kappa 10 | 0.04 | 0.04 | 10.0 | 0.3 | -0.7 | 1.0 | 0.03 | 32.33091716 | 9.405293814 | 0.4273815833 |
| T 0.1 | 0.04 | 0.04 | 2.0 | 0.3 | -0.7 | 0.1 | 0.03 | 30.20970824 | 2.656163742 | dropped |
| T 3 | 0.04 | 0.04 | 2.0 | 0.3 | -0.7 | 3.0 | 0.03 | 37.86765729 | 17.75181901 | 3.98292226 |
| v0 0.0025 | 0.0025 | 0.04 | 2.0 | 0.3 | -0.7 | 1.0 | 0.03 | 32.25318819 | 7.540634953 | 0.01355354961 |
| v0 0.25 | 0.25 | 0.04 | 2.0 | 0.3 | -0.7 | 1.0 | 0.03 | 34.69920762 | 15.38293534 | 3.408820375 |
| theta 0.0025 | 0.04 | 0.0025 | 2.0 | 0.3 | -0.7 | 1.0 | 0.03 | 32.24979502 | 6.770637464 | 0.002334803417 |
| theta 0.25 | 0.04 | 0.25 | 2.0 | 0.3 | -0.7 | 1.0 | 0.03 | 35.29542134 | 16.88270719 | 4.927905973 |
| Fang and Oosterlee 2008 | 0.0175 | 0.0398 | 1.5768 | 0.5751 | -0.5711 | 1.0 | 0.0 | - | 5.785155434 | - |

---

## References

- L. Bachelier, *Théorie de la spéculation*, 1900. <https://numdam.org/articles/10.24033/asens.476/>
- W. F. Sharpe, *Capital Asset Prices*, 1964. <https://doi.org/10.1111/j.1540-6261.1964.tb02865.x>
- F. Black, M. Scholes, *The Pricing of Options and Corporate Liabilities*, 1973. <https://doi.org/10.1086/260062>
- B. Dupire, *Pricing with a Smile*, Risk, 1994.
- P. Carr, D. B. Madan, "Option valuation using the fast Fourier transform", Journal of Computational Finance 2(4), 1999. <https://doi.org/10.21314/JCF.1999.043>
- M. Kamal, E. Derman, *When You Cannot Hedge Continuously: The Corrections of Black–Scholes*, 1999.
