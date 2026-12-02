# Q-062 copy - the product sections of LAB13, LAB14 and LAB15

The text below is inserted into `docs/Quant/spec/` by Q-062's task, as it stands. Every value is a
Default (doc 04's *How to read the parameter tables*) unless a DEC is cited. The model specs (Q-063,
Q-065, Q-067, Q-068) may change a range, a default or a formula detail with a reason; the change is
then written back here first.

## Into doc 01, section 1.4, after the Release 1.2 row

| Probability and statistics, Quantitative finance | LAB13 Joint distributions, covariance and correlation · LAB14 Linear regression and least squares · LAB15 Heston and stochastic volatility | Release 1.3 |

Below the table: "LAB13-LAB15 were added at the owner's request of 2026-10-29 (DEC-447); release 1.3
is done when all three pages exist in every language."

## Into doc 04's header

Title "# 4. Labs: Probability and Statistics (LAB01–LAB07, LAB13–LAB14)"; the works table gains
LAB13 Galton, co-relations and their measurement, 1888 and LAB14 Legendre, *Nouvelles méthodes pour
la détermination des orbites des comètes* (a book, in French, with its appendix on least squares),
1805 (DEC-454). The line "Release 1.0." becomes "LAB01–LAB07 Release 1.0, LAB13–LAB14 Release 1.3 (DEC-447)." One sentence: "The catalogue shows LAB13 and LAB14 after LAB05 (DEC-449)."

## Into doc 04, after LAB07: LAB13

```
## LAB13 — Joint Distributions, Covariance and Correlation

**Question:** how do two random quantities move together, what do covariance and correlation measure, and what do they miss?

Path: `/labs/joint-distributions-covariance-and-correlation` (DEC-448). Prerequisites: LAB01. Estimated time: about 10 min. Release 1.3.

A pair (U, V) with mean 0 and variance 1 each and correlation ρ is drawn from the chosen family, then scaled: X = σ_x·U, Y = σ_y·V. The families (DEC-451):

| Family | (U, V) | Pearson correlation |
| --- | --- | --- |
| Normal | U = Z₁, V = ρZ₁ + √(1 − ρ²)·Z₂ | ρ |
| Student t, ν = 3 | the normal pair times √((ν − 2)/W), W ~ χ²_ν, independent of Z | ρ |
| Mixture | an independent standard-normal pair as the main cloud plus an outlier cluster of weight 5 % at distance d along the diagonal (sign of ρ), standardised; d grows with \|ρ\| and is 0 at ρ = 0, where the mixture is the independent normal pair | ρ |
| Parabola | U = Z₁, V = (Z₁² − 1 + τ·Z₂)/√(2 + τ²), τ = 0.5 | 0, whatever ρ |

The mixture's cluster distance d is solved from ρ in Q-063; at ρ = 0 there is no separate cluster. With the parabola, ρ does not apply: the control is disabled with the note "Correlation is 0 for this family."

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| Family | normal, student-t, mixture, parabola | normal | M |
| Correlation ρ | [−0.99, 0.99] | 0.6 | M |
| Scale σ_x | [0.5, 2] | 1 | M |
| Scale σ_y | [0.5, 2] | 1 | M |
| Points n | 2 … 5 000 | 500 | S |
| Slice centre x₀ (in units of σ_x) | [−2.5, 2.5] | 1 | V |
| Show the independent pair (Z₁, Z₂) | on / off | off | V |
| Covariance ellipses | on / off | on | V |

Progress unit: point. 1× = 25 points/s. One stream per point; no model value enters the draws, so the cloud is prefix-stable in n and a model change morphs the same points (UX-13).

### URL keys

ENG-40 with these keys, in this order, lowercase, written only when different from the default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `family` | family | `normal`, `student-t`, `mixture`, `parabola` | always |
| `rho` | correlation ρ | [−0.99, 0.99] | family is not `parabola` |
| `sx` | σ_x | [0.5, 2] | always |
| `sy` | σ_y | [0.5, 2] | always |
| `n` | points | {2…5 000} | always |
| `x0` | slice centre | [−2.5, 2.5] | always |
| `z` | independent pair | `off`, `on` | family is `normal` |
| `ellipse` | ellipses | `on`, `off` | family is `normal` |

### Views

- **Joint** (primary): the scatter of (X, Y) with marginal histograms on both axes; the 1σ and 2σ covariance ellipses for the normal family. With `z` on, the points show (σ_x Z₁, σ_y Z₂) and turning it off morphs each point to its correlated position (the Cholesky step as motion, UX-12).
- **Conditional slice** (secondary): the points with |X/σ_x − x₀| ≤ 0.25 highlighted on the scatter; beside it the histogram of their Y with, for the normal family only, the density N(ρσ_y x₀, σ_y²(1 − ρ²)); other families show "Theory not available for this family" (PRD-03).
- **Matrices** (panel): the covariance matrix Σ and its Cholesky factor L, theory and sample.

### Readouts

| Empirical | Theory |
| --- | --- |
| sample covariance | ρσ_xσ_y (0 for the parabola) |
| Pearson r | ρ (0 for the parabola) |
| sample variances | σ_x², σ_y² |
| sample Σ and its Cholesky factor | Σ = [[σ_x², ρσ_xσ_y], [ρσ_xσ_y, σ_y²]], L = [[σ_x, 0], [ρσ_y, σ_y√(1 − ρ²)]] |
| slice: points, mean and SD of Y | normal only: ρσ_y x₀ and σ_y√(1 − ρ²) |

Undefined: n < 2 makes the sample covariance, r and the sample matrices '—' ("Needs at least 2 observations."); a slice with fewer than 2 points makes its SD '—', with none its mean too; a sample Σ that is not positive definite makes the sample L '—' ("The sample covariance is singular.").

### Presets

Each sets the family and ρ and keeps the scales, n, the view switches, the seed and progress: `independent` (normal, ρ = 0) · `strong-positive` (normal, 0.8) · `negative` (normal, −0.6) · `heavy-tails` (student-t, 0.6).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, and sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-scale` | σ_x = 2 | the covariance doubles; r does not move |
| `try-same-r` | family mixture | the same r as the default, a different picture |
| `try-zero-not-independent` | family parabola | r near 0, yet Y is a function of X plus noise |
| `try-small-sample` | ρ = 0, n = 20 | sample r far from 0 by chance |
| `try-condition` | ρ = 0.8, x₀ = 2 | the conditional mean moves, the conditional SD shrinks |
| `try-cholesky` | z = on | the independent pair; turn it off to watch L act |
| `try-near-singular` | ρ = 0.99 | L's lower-right entry near 0: almost one dimension |

### Acceptance criteria

- **LAB13-1** Statistical test at the defaults, per family: the sample r is within 4 standard errors of the theory value, with the standard error estimated over seeds.
- **LAB13-2** Changing σ_x or σ_y leaves the sample r unchanged (relative 1e-12) and scales the sample covariance by the same factor.
- **LAB13-3** L·Lᵀ = Σ within relative 1e-12, theory and sample.
- **LAB13-4** With the parabola, the theory r is exactly 0 and the ρ control is disabled with its note.
- **LAB13-5** The conditional density is drawn only for the normal family.
- **LAB13-6** The explanation states that correlation measures linear dependence only, that ρ = 0 implies independence for the bivariate normal but not in general, and why a 3×3 correlation matrix can be impossible (positive semidefiniteness); these are Theory text, not controls (DEC-451).
```

## Into doc 04, after LAB13: LAB14

```
## LAB14 — Linear Regression and Least Squares

**Question:** which straight line fits a cloud of points best, how sure can we be of its slope, and what can break it?

Path: `/labs/linear-regression-and-least-squares` (DEC-448). Prerequisites: LAB04, LAB05; LAB13 helps. Estimated time: about 12 min. Release 1.3.

Generic notation, no finance (DEC-450): x_i ~ Uniform(−3, 3), y_i = b₀ + b₁x_i + s·(1 + h|x_i|)·ε_i with independent standard normal ε_i. h > 0 makes the noise grow with |x| (heteroskedasticity). An optional extra point (x_o, y_o) is placed by the user, not drawn: dragged on the scatter or set by its x_o and y_o sliders (WCAG 2.5.7). With the extra point, n in the fit and in the leverage formula counts it; the Points control counts drawn points only.

The user's trial line is c₀ + c₁x. OLS gives b̂₀, b̂₁; SSE(c₀, c₁) = Σ(y_i − c₀ − c₁x_i)².

### Parameters

| Parameter | Range | Default | Class |
| --- | --- | --- | --- |
| True intercept b₀ | [−5, 5] | 1 | M |
| True slope b₁ | [−3, 3] | 0.8 | M |
| Noise s | [0, 3] | 1 | M |
| Heteroskedasticity h | [0, 2] | 0 | M |
| Points n | 3 … 1 000 | 50 | S |
| Trial intercept c₀ | [−10, 10] | 0 | V |
| Trial slope c₁ | [−5, 5] | 0 | V |
| Extra point | on / off | off | M |
| Extra point x_o | [−6, 6] | 5 | M |
| Extra point y_o | [−15, 15] | −5 | M |
| Residual squares | on / off | off | V |
| Reverse regression (x on y) | on / off | off | V |

Progress unit: point. 1× = 2.5 points/s. The extra point is shown and included in the fit at every progress, from the first frame. The trial line moves by its sliders and by dragging its two handles on the scatter or the point on the SSE map; every drag has its slider (WCAG 2.5.7). "Fit OLS" sets c₀, c₁ to b̂₀, b̂₁ of the shown sample.

### URL keys

ENG-40 with these keys, in this order, lowercase, written only when different from the default (DEC-29).

| Key | Parameter | Values / range | Applies when |
| --- | --- | --- | --- |
| `b0` | true intercept | [−5, 5] | always |
| `b1` | true slope | [−3, 3] | always |
| `noise` | noise | [0, 3] | always |
| `h` | heteroskedasticity | [0, 2] | always |
| `n` | points | {3…1 000} | always |
| `c0` | trial intercept | [−10, 10] | always |
| `c1` | trial slope | [−5, 5] | always |
| `extra` | extra point | `off`, `on` | always |
| `xo` | extra point x | [−6, 6] | `extra` is `on` |
| `yo` | extra point y | [−15, 15] | `extra` is `on` |
| `squares` | residual squares | `off`, `on` | always |
| `reverse` | reverse regression | `off`, `on` | always |

### Views

- **Scatter** (primary): the points, the true line (`theory`), the OLS line (`empirical`), the trial line with its handles and its residuals as vertical segments (as squares when `squares` is on). With the extra point, the OLS line without it is drawn dashed. With `reverse`, the x-on-y line is drawn too.
- **SSE map** (secondary): SSE over (c₀, c₁) as a 2D heatmap with contours, the OLS minimum marked and the trial point on it; no 3D (as LAB11, DEC-331).
- **Residuals** (tertiary): OLS residuals against x; with h > 0 they fan out.

### Readouts

| Empirical | Theory |
| --- | --- |
| SSE of the trial line, SSE of OLS | — |
| b̂₀, b̂₁ with standard errors and 95 % confidence intervals | b₀, b₁ |
| t-statistic and two-sided p-value for b̂₁ = 0 | — |
| R² and r | b₁²·3 / (b₁²·3 + s²(1 + 3h + 3h²)) |
| residual standard error s_e | s√(1 + 3h + 3h²) |
| with `reverse`: slope of x on y; product of the two slopes (equals r²) | — |
| with the extra point: b̂₁ without it, its leverage 1/n + (x_o − x̄)²/Σ(x − x̄)² | — |

Standard errors as LAB09: s_e² = SSE/(n − 2), with Student t at n − 2 degrees of freedom. With h > 0 a note under the readouts says the classical standard errors assume constant noise and are not trustworthy here (robust standard errors are not shown, DEC-450).

Undefined: at n < 2 every empirical value is '—' (needs 2); at n ≤ 2 the standard errors, intervals, t and p are '—' (needs 3); with no spread in x, b̂₁, b̂₀ and everything after them are '—' ("No spread in x."); with no spread in y, R², r and the reverse slope are '—'; t and p are '—' when se(b̂₁) is 0.

### Presets

Each sets b₁, s and h and keeps b₀, n, the trial line, the extra point, the view switches, the seed and progress: `clean` (0.8, 0.3, 0) · `noisy` (0.8, 2.5, 0) · `fan` (0.8, 1, 1.5) · `flat` (0, 1, 0).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, and sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-fit` | c₀ = 1, c₁ = 0.8 | the true line is close to, but not, the least-squares line |
| `try-leverage` | extra on, x_o = 6, y_o = −10 | a far point drags the slope |
| `try-no-leverage` | extra on, x_o = 0, y_o = 10 | a central outlier moves the intercept, barely the slope |
| `try-fan` | h = 2 | the residual fan; the classical standard errors understate the slope's uncertainty |
| `try-few` | n = 5 | wide confidence intervals |
| `try-two-lines` | s = 2, reverse on | two different lines; their slopes multiply to r² |
| `try-no-slope` | b₁ = 0, n = 30 | the slope test usually finds nothing |

### Acceptance criteria

- **LAB14-1** SSE at the OLS fit is at most the SSE of any trial line; "Fit OLS" makes them equal (relative 1e-12).
- **LAB14-2** Statistical test at the defaults: b̂₀ and b̂₁ unbiased within 4 SE over seeds; the 95 % intervals cover the true value in 95 % ± 3 % of 2 000 seeds at h = 0.
- **LAB14-3** The product of the y-on-x and x-on-y slopes equals r² (relative 1e-12).
- **LAB14-4** With the extra point, both fits are shown and the leverage readout equals its formula.
- **LAB14-5** With h > 0 the constant-noise note is shown; with h = 0 it is not.
- **LAB14-6** The explanation states OLS as minimising SSE, the normal equations, the slope as r·s_y/s_x, and the link to LAB09's β̂ without repeating LAB09's finance (DEC-450).
```

## Into doc 05's header

Title "# 5. Labs: Quantitative Finance (LAB08–LAB12, LAB15)"; the table gains, between LAB11 and
LAB12, "| LAB15 | Heston, stochastic volatility | 1993 | — | 1.3 |", and after the table: "The table
is in catalogue order (DEC-449). LAB15 is added at the owner's request of 2026-10-29; it is not one
of the video's five papers (DEC-447). About's references stay the five papers (DEC-420, DEC-454)."

## Into doc 05, after LAB12: LAB15

```
## LAB15 — Heston and Stochastic Volatility

**Question:** what happens to option prices when volatility is itself random, and which parameter shapes the implied-volatility smile?

Path: `/labs/heston-and-stochastic-volatility` (DEC-448). Prerequisites: LAB10, LAB11; LAB13 helps. Estimated time: about 15 min. Release 1.3.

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
| Paths (Paths tab) | 100 … 20 000 | 2 000 | S |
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

An implied volatility is '—' when the price lies outside the no-arbitrage bounds or the root is not found ("No implied volatility for this price."); such heatmap cells are masked.

### Presets

Each sets v₀, θ, κ, ξ and ρ and keeps S₀, r, T, the Paths tab's values, the tab, the seed and progress: `equity-skew` (0.04, 0.04, 2, 0.5, −0.7) · `symmetric-smile` (0.04, 0.04, 2, 0.8, 0) · `near-black-scholes` (0.04, 0.04, 2, 0.01, 0) · `rising-term` (0.02, 0.06, 1.5, 0.4, −0.5).

### Try this

Each sets only the listed values, the defaults otherwise, keeps the seed, sets progress to *End*. In this order:

| Id | Sets | Shows |
| --- | --- | --- |
| `try-flip-skew` | ρ = 0.6 | the skew turns: ρ sets its sign |
| `try-vol-of-vol` | ξ = 1.2 | a deeper smile: ξ sets the curvature |
| `try-fast-reversion` | κ = 8 | the term structure flattens quickly to √θ |
| `try-falling-term` | v₀ = 0.09 | ATM volatility falls from 30 % towards 20 % |
| `try-black-scholes` | ξ = 0.01, ρ = 0 | an almost flat smile at 20 % |
| `try-variance-hits-zero` | tab paths, ξ = 1, κ = 1 | variance paths touch 0 (Feller violated) |
| `try-few-paths` | tab paths, paths = 100 | the Monte Carlo check's error bar widens; the semi-closed form does not move |

### Acceptance criteria

- **LAB15-1** With ξ = 0.01, ρ = 0 and v₀ = θ, every implied volatility on the smile is within 0.001 of √v₀.
- **LAB15-2** The semi-closed-form price agrees with an independent reference (Q-067 names it) within relative 1e-6 at the reference points, and respects the no-arbitrage bounds over the parameter corners.
- **LAB15-3** Statistical test (3.8) at the defaults (Feller holds) and steps 252: over 200 seeds, the mean Monte Carlo price is within ±4 SE of the semi-closed form, where SE is the standard error of that 200-seed mean (one run's SE / √200); the discretisation bias at steps 252 is at most one such SE, which Q-068 measures, and if it is larger Q-068 raises the steps the test uses and records the value.
- **LAB15-4** The Feller readout labels as stated, and the violation never clamps a parameter.
- **LAB15-5** Every chart and readout carries the Q badge (FIN-03); the semi-closed-form prices and implied volatilities do not depend on the seed (FIN-04).
- **LAB15-6** The explanation states what ρ, ξ, κ and θ do to the smile and term structure, and that the characteristic function priced here is the one Carr–Madan's FFT inverts in LAB12.
```
