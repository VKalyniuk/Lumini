# Quant as a model platform

*An idea paper, not a decision. The owner placed it in this folder on 2026-11-17 as a PDF of an
AI assistant's answer, written in Ukrainian; it was translated to English on 2026-11-22 so that
every agent reads it at the same cost as the rest of the repository. Nothing here is Decided
or Default. The owner decided on 2026-11-22 that the first B2B core is the Portfolio Lab, not
this platform (DEC-595 in [`../spec/07-decisions.md`](../spec/07-decisions.md)); the paper is
kept as a direction for later stages. The original PDF is not committed.*

## The main idea

This is a fundamentally different architecture for Quant: not a library of programmed
financial models, but a platform for creating, running, exploring and publishing quantitative
models. Macroeconomics is only one possible direction; the same engine can carry models of
corporate finance, investment valuation, risk, pricing, demand forecasting and so on.

**A model is data, not application code.** A model is described declaratively and stored in
the database, and one general computation engine runs it on real time series, parameters,
formulas and scenarios.

## 1. Architecture

| Layer | Holds |
| --- | --- |
| Quant Model Studio | A visual editor of models, formulas, dependencies and scenarios |
| Model Definition | The declarative specification of a model: versions, variables, formulas, dependencies |
| Data Layer | Real data: time series, APIs, uploaded files, data versions |
| Scenario Layer | Assumptions, coefficients, shocks, constraints, forecast horizons |
| Quant Execution Engine | Computation, parameter estimation, simulation, dependency checks |
| Outputs | Charts, forecasts, reports |

Program code defines what the platform can do, not the particular economic models. The general
operations - `lag`, `rolling_mean`, `regression`, `sum`, `growth_rate`, `forecast`, `simulate` -
are implemented once, and dozens of models are then built from them without changing Quant's
code. Code does not disappear: the engine's code is separated from the economic logic of each
model.

## 2. What a model consists of

Six independent entities:

| Entity | Purpose |
| --- | --- |
| Datasets | Real data: GDP, inflation, exchange rate, imports, wages |
| Variables | Input, derived, endogenous and output variables |
| Parameters | Coefficients that are set by hand or estimated on history |
| Equations | Formulas and relations between variables |
| Scenarios | Alternative sets of parameters and assumptions |
| Outputs | Forecasts, charts, tables, metrics, simulation results |

**Model Definition is separate from Model Run.** The first describes the model's logic; the
second is one run: the model version, the input data versions, the parameters, the scenario,
the results and the diagnostics. A model can be run on one data set today and on a new one a
month later, and both results reproduced exactly.

## 3. Worked example: an inflation forecast

The model *Ukraine Inflation Forecast* is not programmed as its own page with formulas. It is
created in Model Studio by describing its mathematical structure.

### Step 1. Connect real data

A catalog of data sources, as potential integrations - not a claim that each API already
offers every series needed:

- **National Bank of Ukraine** - official exchange rate, inflation, policy rate, reserves,
  monetary statistics;
- **State Statistics Service of Ukraine** - consumer price indices, industrial production,
  wages, GDP, employment;
- **World Bank** - international macro indicators, country comparisons, historical series;
- **IMF** - macro forecasts, balance of payments, public finance, international statistics.

Quant builds unified time series on top of them, for example `UA.CPI.INDEX`, `UA.CPI.YOY`,
`UA.FX.USD_UAH`, `UA.NBU.POLICY_RATE`, `UA.GDP.REAL`, `GLOBAL.BRENT.USD`.

Every series carries metadata as well as values: source, observation frequency, unit,
publication date, observation status, revision history. It matters especially to tell apart
the period a value is published for and the date the value became known; otherwise a backtest
of historical forecasts can use data from the future.

### Step 2. Parameters

Inflation is described through price inertia, the exchange rate and energy prices. A
simplified model for illustration:

```
pi_t = alpha + beta1 * pi_(t-1) + beta2 * de_t + beta3 * doil_t + eps_t
```

`pi_t` is monthly inflation, `de_t` the monthly log change of the exchange rate, `doil_t` the
monthly log change of the oil price, `eps_t` a random residual. The coefficients below are
purely illustrative, not estimated on Ukrainian data.

A "Model Playground" mock-up shows the deterministic part of the equation: alpha (base
inflation) 0.30, beta1 (inflation inertia) 0.65, beta2 (exchange-rate effect) 0.12, beta3 (oil
effect) 0.03; with last month's inflation 0.8%, a monthly USD/UAH change of 2.0% and a monthly
oil price change of 3.0%, the forecast of next month's inflation is 1.15% (no residual, no
confidence interval).

The principle: the model does not change when the user changes coefficients or input
assumptions. Only the result of running it changes.

### Step 3. Formulas, declaratively

One possible specification form - a conceptual DSL that still has to be formalized: the
forecast calendar, missing values, unit rules and where the future values of `fx_change` and
`oil_change` come from must all be defined.

```yaml
model:
  id: ua-inflation-forecast
  version: 1.0
  frequency: monthly
inputs:
  inflation:
    dataset: UA.CPI.MOM
  fx:
    dataset: UA.FX.USD_UAH
  oil:
    dataset: GLOBAL.BRENT.USD
parameters:
  alpha:          { default: 0.30 }
  beta_inflation: { default: 0.65 }
  beta_fx:        { default: 0.12 }
  beta_oil:       { default: 0.03 }
variables:
  fx_change:
    formula: log(fx / lag(fx, 1)) * 100
  oil_change:
    formula: log(oil / lag(oil, 1)) * 100
```

YAML should not be the internal format. The model is better stored as structured JSON in
PostgreSQL with schema validation, and YAML used for import, export and versioning. The user
need not see this description at all: a model built in the UI generates its declarative
structure.

*Translator's note: the example's input `UA.CPI.MOM` is not in the series catalog of step 1,
and the inflation equation itself is not written in the YAML.*

## 4. Model Studio

A mock-up: a header "Quant Studio / Ukraine Inflation Forecast", status "Validated", tabs
Model, Data, Parameters, Scenarios, Runs, Results; an explorer with counts (3 datasets, 4
variables, 4 parameters, 3 equations, 1 output); a model graph from the CPI, USD/UAH and Brent
datasets through the inflation equation to the forecast output; "Version 1.0 - Monthly" and a
"Run model" button. A concept, not a working editor.

Four main parts:

1. **Model Explorer** - the model's tree: datasets, variables, parameters, equations, results,
   for quick moves between components.
2. **Equation Editor** - a math-expression editor with completion and checks of types,
   frequency, units and variable references. Adding hryvnias to percentages must be a
   validation error, not a silent number.
3. **Dependency Graph** - a visual map of links: which variables affect the result, and the
   path from a forecast back to the source data.
4. **Execution Workspace** - runs, scenarios, computation, diagnostics and comparison of
   results.

Drag-and-drop should not be the only way to build a model; for complex econometrics it gets in
the way. Best is a graphical editor, parameter tables and a text formula editor, all three on
one structure.

## 5. Estimating coefficients from history

This is the line between an interactive calculator and a real quantitative modelling platform.
Three modes of working with parameters:

- **Manual** - the analyst sets coefficient values: sliders, typed numbers, assumption sets.
- **Estimated** - Quant estimates coefficients from history by OLS, ridge, lasso, maximum
  likelihood and so on, and shows estimation errors and diagnostics.
- **Calibrated** - parameters are fitted to an objective: minimum forecast error, agreement
  with market prices or other observed quantities.

The first version would limit automatic estimation to OLS and regularized linear regression,
with an architecture that adds other methods as separate computation operators.

The user builds the inflation model, connects historical series for a chosen period and
presses *Estimate Parameters*. Quant:

1. checks the data are available, aligns frequencies and calendars;
2. builds the regressor matrix;
3. estimates the coefficients;
4. computes diagnostics: residuals, standard errors, R², stability;
5. creates a new Parameter Set without overwriting the original assumptions.

The user can then take the estimated coefficients and change just one by hand - the useful
interplay between statistical estimation and expert judgement.

## 6. Scenarios as entities

A scenario is not a set of values saved in the UI. It is an object of its own holding changes
of parameters, input series, assumptions and run conditions. A mock-up compares Base,
Optimistic and Stress scenarios on external financing (10 bn USD, illustrative), a USD/UAH
change (+3%) and an oil price change (+2%); all values are demonstrations, not forecasts.

The key gain: one scenario serves several models. A shared scenario `UA_2027_Stress` sets
future paths of the exchange rate, inflation, external aid and energy prices, and runs the
inflation model, the GDP model, the balance-of-payments model, the state budget model and a
company's private financial model.

It must then be explicit which variables are external assumptions and which are computed by
other models; otherwise two models may both try to determine the same exchange rate or
inflation.

## 7. Model composition

Three models - *Ukraine FX Forecast*, *Ukraine Inflation Forecast*, *Ukraine GDP Forecast* -
become components of *Ukraine Macro Outlook*: external assumptions (financing, imports,
energy) feed the FX, inflation and GDP models, which together give a consistent set of
forecasts per scenario.

That example has one-way links; in a fuller macro model they run both ways (the exchange rate
moves inflation, and inflation moves the rate). The engine therefore supports two kinds of
model:

- **DAG models** - an acyclic dependency graph, run in topological order, recomputing only the
  nodes that changed;
- **Simultaneous systems** - equations with mutual dependencies, needing an iterative or
  numerical solution, convergence checks and conditions for a solution to exist.

Start with DAGs and design for systems of equations as a separate class of solvers. A component
model is connected through a versioned interface of input and output variables, never by
reaching into its internal formulas.

## 8. Technical architecture

Five service components - not necessarily separate microservices at first; they can start as
modules of one application. Model Studio in the client talks to them through an API.

| Component | Responsibility | Technology direction |
| --- | --- | --- |
| Model Registry | Model definitions, versions, formulas, dependencies | PostgreSQL, JSONB |
| Data Catalog | Sources, time series, change history, units, calendars | PostgreSQL, TimescaleDB or Parquet |
| Model Compiler | Checks formulas, types and units; builds the execution graph | Own DSL, AST, dependency graph |
| Execution Engine | Vector computation, estimation, simulation, numerical methods | Python, NumPy, SciPy, statsmodels |
| Results Store | Run results, forecasts, diagnostics, artifacts | PostgreSQL and object storage |

The paper proposes Python for the computation core for its mature ecosystem (NumPy, SciPy,
pandas, statsmodels, scikit-learn, plus optimisation, Bayesian and time-series libraries), but
not arbitrary user Python as the main way to build models. Instead the Model Compiler:

1. parses the declarative formulas;
2. checks that only allowed operators are used;
3. checks dependencies, types and units;
4. builds an execution plan;
5. hands the plan to the computation core.

That keeps reproducibility, performance and security under control. Python code as an
extension can come later, run in isolated environments with resource limits.

*Note: Lumini's stack is .NET 10 (`CLAUDE.md`, Tech stack); the Python choice is the paper's
proposal, not a decision.*

## 9. Two levels of working with models

- **Public Model Library** - ready models published as learning, research or analytical
  tools. A user opens a model, reads its methodology, changes the allowed parameters, runs an
  own scenario and compares results. Examples: Inflation Forecast, FX Dynamics, Monte Carlo,
  GDP Growth.
- **Private Model Workspace** - models owned by an organization and using its private data.
  Analysts build their own models, connect internal data sets, use public macro models as
  dependencies and form private scenarios. Examples: Revenue Forecast, Cash Flow, Investment
  Valuation, Liquidity Stress Test.

Both use one Model Definition Schema and one Execution Engine, so a public inflation model is
not only an interactive page but a reusable component of a private corporate model. Access to
data and models stays in the existing organization infrastructure.

## 10. Stages

Building a universal equivalent of MATLAB, Excel, Jupyter and a Bloomberg Terminal at once is
too much.

| Stage | Content | Result |
| --- | --- | --- |
| 01 Model Runtime - foundation | Declarative model definition, time series, a base library of math operations, DAG, versioning, runs with parameters | A new model is created without changing application code |
| 02 Model Studio - builder | Formula editor, data catalog, parameter tables, dependency graph, scenarios, result visualization | An analyst creates and edits models in the web UI alone |
| 03 Statistical Modeling | Parameter estimation, diagnostics, backtesting, forecasts, confidence and prediction intervals | Quant becomes a tool of empirical economic analysis |
| 04 Model Composition | Dependencies between models, reuse of results, shared scenarios, component version management | Large macro and corporate systems from small models |

## 11. Critical architectural decisions

Worth building into the first version even if their full use comes much later:

- **Reproducibility.** Every run records the model version, a data snapshot, the parameters,
  the runtime environment and the random seed when one is used. Never rely only on references
  to the current values of external APIs.
- **Time semantics.** Monthly, quarterly and annual series never mix automatically. Frequency
  conversion, aggregation and lags are explicit.
- **Resolving future values.** When a formula needs next quarter's exchange rate, the engine
  knows where it comes from: a scenario, another model, or a forecasting procedure.
- **Estimation separate from forecasting.** Estimating coefficients on history is its own
  operation with its own result. Coefficients are never re-estimated silently on each scenario
  run.
- **Published versions are immutable.** A new edition of an economic model never breaks a
  company's private model that used the previous version.
- **Model tests.** A model supports checks of its results: range limits, financial identities,
  allowed gaps, numerical stability and regression tests.

## 12. Where to go

Not dozens of macro models first, but a full general core proven on three concrete models:

| Model | What it tests in the architecture |
| --- | --- |
| Inflation Forecast | Time series, formulas, lags, coefficient estimation |
| Exchange Rate Scenario | External assumptions, scenarios, forecast paths |
| Corporate Revenue Forecast | A private model composed with public macro indicators |

Together they cover the base path: from an external data source through a mathematical model
to a scenario forecast used by another model.

The main unit of the Quant product is then neither a page, a chart nor even a model, but a
versioned computational experiment - the **Model Run**. The model says how we think the system
works; the data show what we observed; parameters and scenarios set the conditions of the
computation; the Model Run records the result we got. On that structure Quant becomes not a
site of interesting economic charts but a platform where users form quantitative hypotheses,
test them on real data, explore scenarios and use the results for financial decisions.
