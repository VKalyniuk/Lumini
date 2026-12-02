# 6. Portfolio Lab (Stage 2)

Outline for the stage after the Learning Lab. It is not built until decisions D01–D09 ([document 8](08-open-questions.md)) are closed. Everything here is a Default carried over from draft v0.3, condensed. The Learning Lab never depends on anything in this document (PRD-05).

## 6.1 Purpose and audience

Help users judge the uncertainty of a portfolio outcome. A backtest shows the one path that happened; simulations explore other paths under stated assumptions; comparing models shows how much conclusions depend on the model.

Audience: users in customer organizations - Lumini accounts with a Quant membership (D01, O-12, DEC-593, DEC-594); open-lab visitors reach it through PRD-09. It is the first B2B module (DEC-592).

Questions it answers: how did the portfolio behave over a chosen history; which distributions of wealth, return and drawdown do different models produce; how do results change with weights or parameters; what data and assumptions underlie the result.

## 6.2 Scope of the first Portfolio Lab release

| Capability | Result |
| --- | --- |
| Portfolio builder | Instruments from a limited catalogue, weights, capital, period |
| Historical backtest | Wealth curve and drawdown over the common data period |
| Risk metrics | Total return, CAGR, annualised volatility, maximum drawdown |
| Simulation | Gaussian Monte Carlo, historical bootstrap, block bootstrap |
| Model comparison | Comparable tables and charts under identical settings |
| Optimisation | Long-only minimum-variance candidate |
| Visualisation | Wealth, drawdown, quantile bands, terminal distributions — following the live-interaction and design rules of document 2 |

Constraints: daily data, USD, a limited catalogue of liquid ETFs, long only, no leverage, weights sum to 1, no contributions or withdrawals (D03–D05). Excluded: trade execution, brokers, market option analytics, short positions, crypto derivatives, real-time data, marketplace. Accounts, persistence, export and payments are decided in D09; the Learning Lab remains public regardless.

## 6.3 Main scenario

The user chooses instruments, weights, capital and period. The system validates input and data availability, runs the backtest, and shows risk. The user sets a horizon, path count and seed, runs the three models on the same history, compares distributions, changes weights and repeats.

## 6.4 Requirements

| ID | Requirement |
| --- | --- |
| PF-01 | Catalogue shows stable instrument ID, ticker, name, currency and available period; the ticker is not the internal key. |
| PF-02 | Weights are non-negative, instruments unique, capital positive, start before end. Weights not summing to 1 (tolerance D05) are never silently normalised. |
| PF-03 | The common period and observation count are shown; shortening the requested period requires confirmation. |
| PF-04 | The wealth curve starts at the entered capital; a control series matches a hand calculation within tolerance. |
| PF-05 | Undefined metrics carry a reason; empty is never shown as zero. |
| PF-06 | Every result records data source and version, actual dates, calculation version and configuration. |
| PF-07 | Gaussian Monte Carlo uses the joint covariance of log returns; bootstrap samples whole cross-sectional return vectors for a date; block length is explicit. |
| PF-08 | Simulation output: median, 5 % and 95 % quantiles of terminal wealth, share of paths ending below initial capital, distribution of maximum drawdown. |
| PF-09 | Comparisons use identical portfolio, capital, horizon, data and rebalancing; incompatible runs are not tabulated together. |
| PF-10 | Same data, versions and seed reproduce results within tolerance; changing weights creates a new snapshot. |
| PF-11 | Runs have statuses queued → running → succeeded / failed; one model's failure does not hide others' results. |
| PF-12 | The optimiser minimises historically estimated variance with w ≥ 0 and Σw = 1; it reports the estimation period, objective and convergence, and is verified on a known example; degenerate cases return a distinct error. |
| PF-13 | Market data keys stay on the server and never reach the browser, results or logs. |
| PF-14 | Quantile bands are per step and never presented as one possible path. |

## 6.5 Calculation rules

- **Returns:** simple r_t = P_t/P_{t−1} − 1; log g_t = ln(P_t/P_{t−1}). Portfolio simple return = Σ w_{i,t−1}·r_{i,t}; wealth V_t = V_{t−1}·(1 + r_{p,t}).
- **Prices:** daily total-return or adjusted series with unambiguous dividend and split treatment (D04). Intersection of available dates; no forward-filling; removed dates and actual period are shown.
- **Rebalancing:** buy-and-hold (weights drift) and month-end (apply the last common session's return, then reset weights). Fractional shares. Zero costs in the prototype, shown as an assumption.
- **Metrics:** total return V_end/V_start − 1; CAGR (V_end/V_start)^{1/T} − 1 with T = calendar days / 365.25; annualised volatility = sample sd of daily simple returns × √252; drawdown D_t = V_t / max(V_0…V_t) − 1, maximum drawdown −min D_t. Sharpe, Sortino, VaR and CVaR need horizon, probability, risk-free rate and method decisions (D07) before inclusion.
- **Gaussian Monte Carlo:** estimate mean vector and covariance of daily log returns, draw joint normal g, convert with exp(g) − 1. Do not substitute the mean of log returns for the mean of simple returns.
- **Historical bootstrap:** resample whole date vectors with replacement.
- **Block bootstrap:** fixed-length blocks of consecutive dates, no wrap-around, start chosen among positions where the full block exists; last block truncated to the horizon.
- **Optimiser:** minimise wᵀΣw, Σw = 1, w ≥ 0, Σ from daily simple returns over the common period. Results evaluated on the calibration period are labelled in-sample.
