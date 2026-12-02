# Q-031 - LAB09 page copy

Page copy of spec [Q-031](Q-031-lab09-page.md), verbatim. Read by the tasks that write `Text/Lab09Text`,
`Formulas.Lab09*`, `Text/MethodologyText`, the `Lab09Controls` labels and the chart labels, and by the
spec's *Behaviour rules* 5 and 8. Default proposed by product-owner with corrections (Q-031 *Open
questions* 7). Doc 05's LAB09 section points here (a task).

## LAB09 copy

Verbatim in `Text/Lab09Text` and `Formulas.Lab09*`; typography as Q-029 (" - " as the prose dash; −, ×,
·, √, ≈, ±, β, α, ε, ₓ, ²; β̂ and α̂ with combining circumflex; a _x subscript is written ₓ - mₓ, sₓ - in every
string below, while s_ε, R_f, R_i, R_m and β_i keep the underscore, as LAB08's S_T; product-owner, question 21):

- **Title** "Sharpe and the CAPM". **Description** "Simulate an asset's monthly returns against the
  market, estimate its beta and alpha by regression, and see which part of its risk the market rewards."
- **Header question** "What part of an asset's risk is market risk, what do α and β mean, and how well
  can we estimate them?"
- **Paper** (`Lab09Text.Paper`, DEC-238): year 1964; note "In 1964 William Sharpe asked how the prices
  of risky assets settle when every investor builds a diversified portfolio in the way Harry Markowitz
  had proposed. His answer, now called the capital asset pricing model, says that only the risk an asset
  shares with the whole market - measured by its beta - earns a premium; the rest can be diversified
  away and earns nothing. Jack Treynor, John Lintner and Jan Mossin reached the same model independently
  at about the same time. In 1990 Sharpe shared the Nobel Memorial Prize in Economic Sciences with
  Markowitz and Merton Miller." (facts verified by product-owner); citation `AboutText.References[1]`,
  unchanged (Journal of Finance 19(3), 1964); URL https://doi.org/10.1111/j.1540-6261.1964.tb02865.x.
- **What you see** "Each dot is one month, with the market's excess return across and the asset's
  excess return up. The dashed line is the true relation y = α + βx; the solid line is the least-squares
  fit through the dots so far, whose slope and intercept are the estimates β̂ and α̂. Below left, the
  asset's variance split into market risk β²s_x² and its own risk s_ε², in theory and in the sample.
  Below right, five more assets with α = 0 and betas from 0.5 to 2, and the studied asset highlighted,
  plotted as estimated beta against mean excess return beside the Security Market Line E[y] = β·m_x.
  With raw returns shown, the scatter's dots and lines move up and right by R_f, and the Security Market
  Line and its points move up by R_f."
- **Theory, CAPM vs regression** (LAB09-1) "Two different statements meet here. The CAPM is an
  equilibrium claim about expected returns: E[R_i] − R_f = β_i(E[R_m] − R_f), so an asset earns more only
  by carrying more market risk, and its alpha is 0. Here E[R_m] − R_f is m_x. The regression y = α + βx
  + ε is a way to measure β and α from data; it can be run for any asset, whether the CAPM holds or not.
  A non-zero α̂ is evidence against the CAPM only when it is large against its estimation noise, its
  standard error."
- **Theory, risk split** "The variance of y is β²s_x² + s_ε². The first part moves with the market and
  cannot be diversified away; the second is the asset's own and averages out in a portfolio of many
  assets. R² is the market's share."
- **Formulas** (MathML): `y_t = α + βx_t + ε_t`; `β̂ = Cov(x, y)/Var(x)`; `α̂ = ȳ − β̂x̄`; `s_e² =
  SSR/(n − 2)`; `se(β̂) = s_e/√Σ(x − x̄)²`; `se(α̂) = s_e·√(1/n + x̄²/Σ(x − x̄)²)`; `t = α̂/se(α̂)`; the
  theory value `R² = β²s_x²/(β²s_x² + s_ε²)`, labelled as theory; `E[R_i] − R_f = β_i(E[R_m] − R_f)`.
- **Caveats**: (1) "One month is one dot. With the defaults' 120 months, β̂ typically misses β by about
  0.1 and α̂ misses α by about 0.5 % a month; four times the months halves both."; (2) "All returns are
  excess returns over R_f unless raw returns are shown; the readouts always use excess returns."; (3)
  "Changing a model value transforms the same random shocks; more months add new ones at the end."; (4)
  "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every month."; (5)
  "The returns are simulated from the model above, not market data; real returns have fatter tails and
  betas that drift."
- **Presets** (labels): `typical` "Typical stock (β = 1.2)", `defensive` "Defensive stock (β = 0.6)",
  `aggressive` "Aggressive stock (β = 1.8)", `index-fund` "Index fund (β = 1, no own risk)".
- **Try this** (Q-030 *Try this* order, five items; title - text):
  - `try-one-year` "One year is not enough" - "Twelve months of returns: β̂ carries a standard error of
    about 0.3. Raise Periods n to 600 and watch the standard errors shrink like 1/√n - about seven
    times."
  - `try-noise-alpha` "Alpha out of nothing" - "The true α is 0, yet α̂ is not. Its t-statistic tells
    whether it stands out from estimation noise: with a true α of 0, about one run in 20 still looks
    significant at 5 %. Change the seed to see other runs."
  - `try-true-alpha` "A real alpha" - "A true α of 0.5 % a month with little own risk, s_ε = 2 %. Over
    240 months - 20 years - α̂ usually stands several standard errors away from 0."
  - `try-diversifiable` "Mostly own risk" - "With β = 1 and s_ε = 10 %, most of the variance is the
    asset's own: R² is about 0.17. In a portfolio of many such assets the own risk averages out and
    only the market risk remains."
  - `try-sml` "The Security Market Line" - "Over 2 000 months - about 170 years - the five assets settle
    near the line E[y] = β·m_x: higher beta, higher mean return. They still scatter a little, because
    even 170 years pin a mean down only roughly." (If R1 lowers the level, "{n} months" and the years
    rounded, F2.)
- **Readouts** (name - tooltip), theory at `Progress`, empirical at `Prefix` (Q-031 *Open questions* 8-9; R² and the
  systematic share are one readout, product-owner):
  - "Periods" "{k} / {n} months" - "Months simulated and the sample size n."
  - "β̂" "{beta} (SE {se})" - "Least-squares slope with its standard error." against "β" - "The true
    beta."
  - "α̂" "{alpha} (SE {se})", the second line "t = {t}, p = {p}" and rule 5's label as the third -
    "Least-squares intercept with its standard error, t-statistic and two-sided p-value, from Student's t
    with k − 2 degrees of freedom over the k months so far." against "α" - "The true alpha."
  - "R² (market share of variance)" - "β̂²·Var(x)/Var(y), the share of the sample variance explained by
    the market." against "R²" - "β²s_x²/(β²s_x² + s_ε²)."
- **Undefined** (`Lab09Text.ForUndefined`; Q-030 *Domain* 5): "Needs at least 2 months."; "Needs at least 3
  months."; "The market returns have no spread."; "The residuals have no spread."; "The asset returns
  have no spread." (sample `RSquared` `NoSpread`, sample asset variance 0); "The asset has no variance:
  β = 0 and s_ε = 0." (theory `RSquared` `NoSpread`).
- **Work warning** "n = <total> months". **Phone strip**: "Periods"; "β̂ | β"; "α̂ t".
- **Live announcement**: "{k} of {n} months. Beta estimate {b}, true {beta}. Alpha estimate {a}, t
  {t}, {label}. R² {r}, theory {rt}." - {a} and the true α in percent with " %"; the label without its final
  period; ", {label}" left out when `AlphaSignificant` is null (product-owner, question 21).
- **Summary** (`#lab09-summary`): "{k} monthly returns of an asset against the market, with the true line
  of slope β = {beta} and the fitted line of slope {b}. Below, the variance split into market and own
  risk, and five assets beside the Security Market Line."; k = 0: "No months yet: the true line of slope
  β = {beta} and the Security Market Line are drawn."; above the level (DEC-54), at any k: "Too many months
  to compute in advance: {n} months are computed in your browser. Shown meanwhile: the true line of slope
  β = {beta}, the theory bar of the variance split and the Security Market Line." (product-owner, question
  21); singular at k = 1; when raw is on, every variant
  ends with " Raw returns are shown: every return includes R_f = {rf} %."
- **Accessible names** stage "Monthly asset returns against market returns, with the true and the
  fitted line"; decomposition "Variance of the asset split into market and own risk, theory and sample";
  SML "Mean excess return against beta for five assets and the studied asset, with the Security Market
  Line"; canvas "Returns, risk split and Security Market Line".
- **Legend**: "Scatter": "Months (dots)", "Newest month", "True line α + βx (dashed)", "Fitted line α̂ +
  β̂x"; "Risk split": "Market risk", "Own risk"; "SML": "Five assets (estimated)", "Studied asset", "True
  position (tick)", "E[y] = β·m_x (dashed)".
- **Card**: question as the header question; "Prerequisites: basic statistics (mean, variance, a
  straight-line fit); the Hypothesis tests lab helps · About 10 min" (Q-030 *Open questions* 7).


## Charts

- **Scatter**: x "Market excess return x (% per month)", y "Asset excess return y (% per month)"; with
  `raw` on x "Market return (% per month)", y "Asset return (% per month)" (no letters x and y, which the
  theory defines as excess returns). Caption "{c} of {P} months beyond the chart's
  edges" when c > 0.
- **Risk decomposition**: heading "Variance of y: market and own risk"; bars "Theory" and "Sample"; y
  "Variance ((% per month)²)"; above each bar "R² = {value}"; undefined sample parts: "Needs at least 2
  months.".
- **Security Market Line**: heading "Security Market Line"; x "Beta β", y "Mean excess return (% per
  month)", with `raw` on "Mean return (% per month)" and the legend's line "E[R] = R_f + β·m_x (dashed)";
  caption "{c} of 6 assets beyond the chart's edges".

## Panel

In definition order: "Market mean excess return m_x (% per month)"; "Market volatility s_x (% per
month)"; "True beta β"; "True alpha α (% per month)"; "Idiosyncratic volatility s_ε (% per month)";
"Risk-free rate R_f (% per month)"; "Periods n (months)"; the checkbox "Show raw returns (add R_f)".
Percent controls state their ranges in percent (Q-044): "{symbol} must be between {min} % and {max} %.",
"{symbol} must be a number between {min} % and {max} %." (DEC-182), the hidden "Allowed range {min} % to
{max} %.", and the static range labels "−2 %" / "3 %".

## LAB09-2's label (rule 5)

- not significant, true α = 0: "Not significant at 5 %: within estimation noise.";
- not significant, true α ≠ 0: "Not significant at 5 %: the true α is not 0, but the data cannot yet
  tell it from noise.";
- significant, true α ≠ 0: "Significant at 5 %.";
- significant, true α = 0: "Significant at 5 %, yet the true α is 0: a false positive, about 1 run in
  20.".

## Methodology copy

In `Text/MethodologyText`, constants from `Lab09.Id`, `Lab09.MarketStreamName`, `Lab09.AssetStreamName`
*(Q-030)*:

- `StreamsLab09`: "In Sharpe and the CAPM the market draws its shocks from the stream (\"lab09\",
  \"market\", 0) and asset a from (\"lab09\", \"asset\", a): asset 0 is the studied asset and assets 1 to
  5 are the Security Market Line's, with betas 0.5, 0.8, 1, 1.5 and 2. Month t, numbered from 1, uses the
  tth normal of each stream, so more months continue every stream."
- `Regression`: "Each month's returns are x = m_x + s_x·Z_x and y = α + β·x + s_ε·Z, with Z_x and Z
  standard normals. The estimates are ordinary least squares over the months so far, kept as running
  sums of the shocks (Welford's update for means and co-moments), so changing a model value
  transforms the same sums. Standard errors use s_e² = SSR/(n − 2); the p-value of α̂ is two-sided from
  Student's t with n − 2 degrees of freedom."
