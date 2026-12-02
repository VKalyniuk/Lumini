# Q-030 - LAB09 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab09-sharpe-and-the-capm.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-028: it fixes a public URL format (the LAB09 link keys, ENG-40) and pins engine-versioned
values (LAB09's generation and its regression readouts, ENG-44), one-way doors once a link is shared.
All of it lives in the zone's engine library. `Lab09Run` follows the run member pattern (Q-009, as
`Lab08Run`); no shared interface is extracted.

### Set plan (DEC-236..239, carried by this spec's branch)

- **Specs:** Q-030 LAB09 model, computation and link (no UI); Q-031 LAB09 page; Q-032 labs without
  progress (LabEngine and Quant.Web base types, no user-visible change for LAB01-LAB08); Q-033 LAB10 model
  for the Price and Monte Carlo tabs (with the whole LAB10 definition and link, and `BlackScholes` at the
  engine root); Q-034 LAB10 model for the Hedging tab; Q-035 LAB10 page for Price and Monte Carlo; Q-036
  LAB10 page for Hedging; Q-037 LAB11 model; Q-038 LAB11 page; Q-039 LAB12 model; Q-040 LAB12 page;
  split out later, Q-042 shared lab tabs, measure badge and tokens (from Q-035) and Q-043 LAB12
  timings and performance (from Q-040).
- **Order:** code merges lab by lab (LAB09, LAB10, LAB11, LAB12) as DEC-236; Q-032 merges before Q-033's
  code starts; Q-034 after Q-033; Q-042's code before Q-035's; Q-036 after Q-034 and Q-035; Q-037 and
  Q-039 after Q-032 and Q-033; Q-043 after Q-040. LAB09 is listed with Q-031, LAB10 only with Q-036 (DEC-33).
- **Decision ranges:** Q-030 DEC-236..245, Q-031 DEC-246..265, Q-032 DEC-266..270, Q-033 DEC-271..285,
  Q-034 DEC-286..295, Q-035 DEC-296..315 (DEC-296 used by Q-042), Q-036 DEC-316..330, Q-037 DEC-331..345, Q-038 DEC-346..365,
  Q-039 DEC-366..375, Q-040 DEC-376..395; DEC-233..235 stay unused (Q-029's range); an unused number stays
  unused.
- **Papers** (DEC-238; titles DEC-237, restated by each page spec): LAB11 Dupire, "Pricing with a
  smile", Risk, January 1994 (no DOI); LAB12 Carr and Madan, "Option valuation using the fast Fourier transform", Journal of Computational Finance 2(4),
  61-73, 1999.
- **About** (DEC-239): after LAB09, *Next* reads "more of quantitative finance, built on the papers that
  shaped the field: Black–Scholes option pricing, Dupire's local volatility, and Carr–Madan option pricing
  with the fast Fourier transform."; the LAB12 page moves "a Portfolio Lab for exploring long-term
  portfolios." into *Next*.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB08 (`Labs/Lab01Distributions/` ..
`Labs/Lab08BachelierAndBrownianMotion/`). LAB09 is defined in `docs/Quant/spec/05-labs-quant-finance.md`
(*LAB09 - Sharpe and CAPM*, LAB09-1..4), and none of it exists: no definition
(path, URL keys, presets, Try this) and no engine for the regression, the risk split and the five
Security Market Line assets. `RunningStatistics` (`RunningStatistics.cs:9`) folds one series; nothing folds a co-moment.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab09SharpeAndTheCapm/` (namespace `.Labs`): `Lab09.cs`,
  `Lab09Parameters.cs`, `Lab09Run.cs`, `Lab09Snapshot.cs`, `Lab09Theory.cs` and the internal
  `Lab09Sums.cs`; no new project, package or root type (the co-moment fold is LAB09's own). One root type
  changes: `StudentT.MaxDegreesOfFreedom` rises from 1 000 to 2 000 (`StudentT.cs:11`), because
  `AlphaPValue` needs `k - 2` degrees of freedom up to 1 998 (Q-015 lets a later lab widen the cap with its own tests).
- Given LAB09's parameters, a seed and a progress `k` (periods), the library returns, within Q-003's
  tolerances (*Acceptance*; nothing is bit-exact across platforms), every
  period's market and asset excess return (`0..k-1`), the readouts over the first `k` periods listed in
  *Contracts*, and the theory; every value is undefined with a reason wherever it is undefined (LAB09-3).
- `Fill` in chunks of any size and `Update` give the same values, the period being the progress unit. A
  model change computes nothing (*Domain* 4, 7).
- A LAB09 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab09.Definition`; a bad
  link opens the defaults for what it got wrong and names those keys (ENG-42). No valid link can make
  the run throw or yield NaN.
- Live parameters hold by construction (ENG-02, ENG-03, ENG-12, ENG-13, ENG-15).
- Nothing is user-visible yet (Q-031). LAB01-LAB08's values do not change; `EngineVersion.Current`
  stays 1.

## Out of scope

- **Everything on the page** (Q-031): the island and prerender, the scatter with its lines, the risk
  decomposition bars, the SML chart, the raw-returns display, the paper header, all copy (LAB09-1's
  explanation, LAB09-2's "estimation noise" label), playback (1x = 6 periods/s), catalogue, menu, About.
- **The work warning display** (ENG-63), the retuning of `Lab09.WorkWarningLevel` and every performance
  measurement: Q-031.

### Requirements on Q-031

- **R1, work warning.** `Lab09.WorkWarningLevel` starts at 2 000 periods, the largest `n`, so the
  warning is unreachable unless Q-031's measurement lowers it: an `n` flick 3 -> 2 000 at `t = n` and a
  seed change at `n` 2 000 must reach the final draw within 500 ms at x6 (ENG-61), else N\* by bisection
  on the `n` ladder (Q-029's method). If R1 lowers the level, `try-sml` takes the largest `n` rung at or
  below N\* (DEC-56: no curated item above the level) and its text names that number of months (F2). A
  period draws seven normals plus a fold, about 7x a LAB08 item; the measurement confirms the preview
  items per frame.
- **R2, fill plan.** A period costs 1 item (seven normals): `FillPolicy` plans with 1 item per progress
  unit. A model change never refills.
- **R3, scatter from the accessors.** The scatter reads `MarketExcess` and `AssetExcess` for the
  periods shown (at most 2 000 O(1) reads, no allocation); readouts, the decomposition and the SML come
  from the snapshot. `MarketShock` and `AssetShock` are the base normals, pinned by the golden tests.
- **R4, raw returns.** With `raw` on, every plotted return and both lines shift by `R_f` (intercept
  `alpha + R_f (1 - beta)`), and so does the SML chart: points at mean + `R_f`, the line `E[R] = R_f +
  beta m_x` (Q-031's decision); no readout and no decomposition value changes.
- **R5, degenerate cases.** `RSquared` `NoSpread` has two causes (market without spread, asset without
  spread): Q-031's copy decides which label shows. At beta 0 and se 0 `AssetRange` has zero width: the
  chart handles a degenerate axis.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB09 link
format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

| Type | Shape |
|---|---|
| `Lab09` (static) | `const string Id = "lab09"`; `const string Slug = "sharpe-and-the-capm"`; `const string MarketStreamName = "market"`; `const string AssetStreamName = "asset"`; `const string ProgressUnit = "period"` (all `const`: `MethodologyText` builds constants from them, as `Lab08.cs:15-24`); `const int WorkWarningLevel = 2_000`; `const double SignificanceLevel = 0.05`; `static IReadOnlyList<double> SmlBetas` = {0.5, 0.8, 1.0, 1.5, 2.0}; `static LabDefinition Definition`; ids `MarketMeanId`, `MarketVolatilityId`, `BetaId`, `AlphaId`, `IdiosyncraticVolatilityId`, `RiskFreeId`, `PeriodsId`, `RawId`; choice indexes `Off = 0`, `On = 1` |
| `Lab09Parameters` (`sealed record`) | `MarketMean` (m_x), `MarketVolatility` (s_x), `Beta`, `Alpha`, `IdiosyncraticVolatility` (s_eps), `RiskFree` (R_f), `Periods` (n), `bool ShowRaw`; `static From(ParameterValues)` with `Lab08Parameters.From`'s rules; `ParameterValues ToValues()` |
| `Lab09Theory` (`sealed record`) | the parameters' model values; `SystematicVariance` (`beta² s_x²`); `IdiosyncraticVariance` (`s_eps²`); `TotalVariance`; `Estimate RSquared`; `AssetMean` (`alpha + beta m_x`); `RawIntercept` (`alpha + R_f (1 - beta)`); `double SmlMeanAt(double beta)` (`beta m_x`); `(double Lower, double Upper) MarketRange`, `AssetRange`; `static For(Lab09Parameters)` (validates) and internal `Of` |
| `Lab09Run` (`sealed class`, mutable, single owner) | constructor `(Lab09Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= n); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Periods`; `double MarketShock(int period)`; `double AssetShock(int period)` (asset 0's); `double MarketExcess(int period)`; `double AssetExcess(int period)`; `Snapshot`; `Provisional`; internal `ItemsComputed` |
| `Lab09Snapshot` (`sealed class`) | `Progress`; `Prefix`; `IsProvisional`; `Periods`; `Estimate MarketMean`, `MarketVariance`, `AssetMean`, `AssetVariance`; `Estimate Beta`, `BetaStandardError`, `Alpha`, `AlphaStandardError`, `AlphaT`, `AlphaPValue`; `bool? AlphaSignificant`; `Estimate ResidualStandardError`, `RSquared`, `SystematicVariance`, `IdiosyncraticVariance`; `IReadOnlyList<Estimate> SmlBeta`, `SmlMean` (5 each, in `SmlBetas` order); `Lab09Theory Theory` |
| `Lab09Sums` (internal `readonly record struct`) | `K` plus 15 named scalar fields (no inline arrays): `zbar_x`, `Sxx`, per asset `zbar_a` and `Sxa`, and `S00` (asset 0 only) - the aggregates at one prefix |
| `Lab09Run.Assemble` (internal static) | `Lab09Snapshot Assemble(int progress, Lab09Parameters parameters, in Lab09Sums sums)` (the prefix is `sums.K`): the one pure readout computation `Snapshot` and `Provisional` call (the test seam of T5, as `Lab03Moments.Of`) |
| `StudentT` (root, changed) | `MaxDegreesOfFreedom` 1 000 -> 2 000; nothing else changes |

Periods are 0-based in code (period `t` is doc 05's `t + 1`); progress `k` is the number of periods
shown, `0..n`. **Accessors** as `Lab08Run`'s, per period `0..n-1`: O(1), no allocation.

**Progress contract** - as `Lab08Run` (Q-028), a period costing 1 item, `Ready = min(n, _valid)`. A
snapshot is O(1) in k apart from one `StudentT.Cdf` call (O(df), at most about 2 000 iterations).

### LAB09 definition

Title "Sharpe and the CAPM", path `/labs/sharpe-and-the-capm` (DEC-237). Progress unit `period`; the size
parameter for progress is `n`. Values are fractions per month in the link and in code (`0.006` is
0.6 %), as LAB04's `conf` and LAB05's `alpha`; the page shows percent (DEC-240). Parameters in this order:

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `mx` | `mx` | Real | Model | -0.02 .. 0.03 | 0.006 |
| `sx` | `sx` | Real | Model | 0.01 .. 0.10 | 0.045 |
| `beta` | `beta` | Real | Model | -1 .. 3 | 1.2 |
| `alpha` | `alpha` | Real | Model | -0.02 .. 0.02 | 0 |
| `se` | `se` | Real | Model | 0 .. 0.10 | 0.05 |
| `rf` | `rf` | Real | Model | 0 .. 0.01 | 0.0025 |
| `n` | `n` | Integer | Size | 3 .. 2 000 | 120 |
| `raw` | `raw` | Choice (`off`, `on`) | View | | `off` |

Every parameter always applies; no constraint; no product limit. `v`, `s`, `t` follow DEC-29; `t` is in
`0..n`. Default seed `3f9a01c2` (DEC-21). "Reset to defaults" is `Definition.Defaults()` with seed and
progress kept.

**Presets** (each sets `beta`, `alpha` and `se` and keeps the market, `rf`, `n`, `raw`, the seed and
progress): `typical` (beta 1.2, alpha 0, se 0.05), `defensive` (beta 0.6, alpha 0, se 0.03),
`aggressive` (beta 1.8, alpha 0, se 0.08), `index-fund` (beta 1, alpha 0, se 0).

**Try this** (as LAB08's, `Lab08.cs`: `Values` holds all six model ids - *Sets*' values, the defaults
otherwise - plus `n`; `raw` and the seed kept; progress *End*), in this order; no `try-pure-market` (question 9):

| Id | Sets | Shows |
|---|---|---|
| `try-one-year` | n 12 | twelve points: wide standard errors, raise n |
| `try-noise-alpha` | alpha 0, n 60 | a non-zero `alpha-hat` that is noise (LAB09-2) |
| `try-true-alpha` | alpha 0.005, se 0.02, n 240 | a real alpha, usually significant |
| `try-diversifiable` | beta 1, se 0.10, n 120 | R² about 0.17: most risk is idiosyncratic |
| `try-sml` | n 2 000 (or the largest rung at or below a lowered level, R1) | the five SML assets close to the line |

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB09 generation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB09 generation

1. **Base normals** (question 17). Two stream names, seven generators: the market
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, Lab09.Id, Lab09.MarketStreamName), 0))`
   and asset `a` (0 the studied asset, 1..5 the SML assets in `SmlBetas` order)
   `StreamKey.Item(StreamKey.Base(seed, Lab09.Id, Lab09.AssetStreamName), (ulong)a)`. Period `t`
   (0-based) uses the `(t + 1)`-th `NextNormal()` of each: `Z_x,t` and `Z_a,t`. No model parameter enters
   the draws, so they are prefix-stable in `n`.
2. **Transform.** `x_t = m_x + s_x Z_x,t`; asset 0 `y_t = alpha + beta x_t + s_eps Z_0,t`; SML asset `i`
   `y_i,t = beta_i x_t + s_eps Z_i,t` (alpha 0, the same `s_eps`, question 12). No value is clipped.
3. **Per-prefix aggregates** (question 15). For each period `k` (1..n), folded in period order with a
   bivariate Welford update over the base normals. The market is updated once per period:
   `d = Z_x - zbar_x; zbar_x += d / k; Sxx += d * (Z_x - zbar_x)`. Then, with the same `d`, for each
   asset `a` (0..5): `e = Z_a - zbar_a; zbar_a += e / k; Sxa += d * (Z_a - zbar_a)`, and for asset 0
   only `S00 += e * (Z_0 - zbar_0)` (the SML readouts never use `Saa` of assets 1..5). Stored per
   period: `zbar_x`, `Sxx`, six `zbar_a`, six `Sxa` and `S00` - 15 doubles, so a prefix read is O(1)
   and an `n` change keeps them.
4. **Readouts at prefix `k`** (doc 05 formulas, written as transforms of item 3 so a model change is
   O(1) and the identities hold exactly in the rounding sense below; `c_a = Sxa / Sxx`):
   - `MarketMean = m_x + s_x zbar_x`; `MarketVariance = s_x² Sxx / (k - 1)`;
   - `Beta = beta + (s_eps / s_x) c_0`;
   - `Alpha = alpha + s_eps (zbar_0 - c_0 (zbar_x + m_x / s_x))` (so `Alpha = alpha` exactly when
     `s_eps = 0`);
   - `SSR = s_eps² (S00 - c_0 Sxa_0)`, floored at 0; `ResidualStandardError = sqrt(SSR / (k - 2))`;
     `BetaStandardError = s_e / (s_x sqrt(Sxx))`; `AlphaStandardError = s_e sqrt(1/k + MarketMean² /
     (s_x² Sxx))`; `AlphaT = Alpha / AlphaStandardError`; `AlphaPValue = 2 StudentT.Cdf(-|t|, k - 2)`
     (the small side computed directly, no `1 - Cdf` cancellation);
     `AlphaSignificant = AlphaPValue < SignificanceLevel`, null when the p-value is undefined
     (two-sided Student t with `k - 2` degrees of freedom at 5 %, question 13);
   - `AssetMean` from the transform of asset 0; `SystematicVariance = Beta² MarketVariance`;
     `IdiosyncraticVariance = SSR / (k - 1)`; `AssetVariance = SystematicVariance +
     IdiosyncraticVariance` (equal to the sample variance of `y` with divisor `k - 1`, doc 05: "equals
     var(y) exactly for OLS"); `RSquared = SystematicVariance / AssetVariance`, in `[0, 1]` and exactly 1
     at `s_eps = 0` - the "systematic share" and R² are one value (LAB09-4's identity, exact by
     construction);
   - SML asset `i`: `SmlBeta[i] = beta_i + (s_eps / s_x) c_i`; `SmlMean[i] = beta_i MarketMean + s_eps
     zbar_i`.
5. **Undefined** (LAB09-3; questions 13, 21, 22). In this order of precedence: `k = 0` - every value
   `NeedsAtLeastObservations(1)`; `k = 1` - variances, `Beta`, `Alpha`, R², decomposition, SML betas
   `NeedsAtLeastObservations(2)`; `k <= 2` - every standard error, `ResidualStandardError`, `AlphaT` and
   `AlphaPValue` `NeedsAtLeastObservations(3)`; `Sxx = 0` (all market shocks equal) - `Beta`,
   `Alpha`, `BetaStandardError`, `AlphaStandardError`, `ResidualStandardError`, `AlphaT`,
   `AlphaPValue`, `SystematicVariance`, `IdiosyncraticVariance`, `RSquared` and every `SmlBeta`
   `NoSpread`; `MarketVariance` stays defined at 0; `AssetVariance` stays defined as `s_eps² S00 /
   (k - 1)` (`Sxa_0 = 0` whenever `Sxx = 0`). `AssetVariance = 0` (any k >= 2) - `AssetVariance` and
   `RSquared` `NoSpread`. `AlphaStandardError = 0` (`s_eps` 0, or so small that SSR underflows) -
   `AlphaT` and `AlphaPValue` `NoSpread`. Every `NoSpread` condition is tested on the computed value
   (`AlphaStandardError == 0`, `AssetVariance == 0`, `Sxx == 0`), never on a parameter. The theory's
   `RSquared` is `NoSpread` when `TotalVariance = 0` (beta 0 and s_eps 0).
6. **Theory** (`Lab09Theory`): as the table in *Contracts*; `MarketRange = m_x -+ q s_x` and
   `AssetRange = AssetMean -+ q sqrt(TotalVariance)`, `q = -Normal.InverseCdf(0.001)` (q as ENG-52's 0.1 % quantile), both
   from the model values only; `For(parameters)` equals a snapshot's `Theory` member by member
   (`Estimate`s compared by `IsDefined`, `Value`, `Reason`).
7. **Updates** through `Retarget`:

   | Change | What it does |
   |---|---|
   | model or view | nothing; `Ready` unchanged |
   | seed | new base keys; the seven generators reseeded; `_valid` 0 |
   | n grown | nothing; streams continue; aggregates kept |
   | n shrunk | nothing; `Ready = min(Ready, n)`; periods above n kept for a regrow |

   After any sequence of updates the run gives the same values as a new run with the final inputs.

**Storage** (question 23): two `double[]` shock buffers (market, asset 0; the SML assets' normals fold
straight into the aggregates) and fifteen `double[]` aggregate arrays, each growing to the largest `n`
used and never shrinking - at most 2 000 x 17 x 8 B, 272 KB, within ENG-65.

**`StudentT`** (question 16): `MaxDegreesOfFreedom` becomes 2 000; `Cdf` and `InverseCdf` keep their
accuracy domain (Q-015: `Cdf` relative 1e-12, `InverseCdf` relative 1e-10 or absolute 1e-12 where
|t| < 0.01, tails down to 1e-300), checked against mpmath rows (60 digits,
generated by the implementer; question 24) at df 1 998 and 2 000; a `Cdf` tail row mpmath puts below
1e-300 is dropped; the 1.7311/1.7313 pair straddles the continued fraction's branch switch t*² =
3df/(df+2). If a row misses tolerance, the task stops and returns to tech-lead; `n` is not capped. The cap change and its mpmath tests are their own step, before the run that needs df 1 998.

## Acceptance

Tolerances: doubles at relative 1e-12 or absolute 1e-12 near zero; `StudentT.Cdf` as its own tests;
`AlphaSignificant` compared only away from the 5 % edge (a golden-margin assert, p not within 1e-9 of
0.05). The transform tests compare against a direct two-pass OLS over `MarketExcess`/`AssetExcess` in
the test, its SSR the sum of squared residuals (not `Syy - Sxy²/Sxx`, which cancels at small `s_eps`),
and `AssetVariance` against the test's two-pass sample variance of `y` at 1e-12. The four direct-OLS
equality tests (`*_EqualDirectOls*`, `*_EqualsOneMinusSsrOverSst`, `*_EqualsTwoPassSampleVarianceOfY`)
run at se >= 0.01 (the defaults, `try-true-alpha`'s 0.02); small and zero s_eps are covered by the exact identities and `Snapshot_SubnormalIdiosyncratic_*`.

- **Golden values** from this implementation, seed `3f9a01c2`, at the defaults (n 120) and at (beta
  -0.5, alpha 0.01, se 0, n 20): `MarketShock`, `AssetShock`, `MarketExcess`, `AssetExcess` at periods
  0, 1, n/2, n - 1; every snapshot value at progress 1, 2, 3, n/2 and n.
- **Statistical tests** (3.8; one `Unfilled` run `Update`d per seed, as Lab08's
  `RunPooled`; question 19): defaults over seeds 0..399 (n 120, 336 000 normals): the
  mean of `Beta` within 4 SE of 1.2 and of `Alpha` within 4 SE of 0 (SE the sample standard deviation
  over seeds / 20) (LAB09-4); the mean reported `BetaStandardError` within 15 % of the sample standard
  deviation of `Beta`; each SML asset's mean `SmlMean` within 4 SE of `beta_i m_x`; the share of seeds
  with `AlphaSignificant` within 4 binomial SE of 0.05.
- **Test sizes** (08): every test under a second; sequence, chunk and retarget tests at `n <= 100`.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

StudentTTests
- Cdf_HighDegreesOfFreedom_MatchesMpmathReferences  (df 1 998, 2 000; t 0.001, 0.5, -+1.7311, -+1.7313, 1.96, 3, 5, 10, 20, 40)
- InverseCdf_HighDegreesOfFreedom_MatchesMpmathReferences  (p 0.75, 0.975, 0.9995, 0.04, 0.05, 1e-8, 1.1102230246251565e-16, 1e-100, 1e-300, 0.99999999)
- MaxDegreesOfFreedom_IsTwoThousand  (new; the existing cap tests read the constant)
- SomeDegreesOfFreedom gains 1_998 and 2_000; InverseCdf_DecadeGrid_IsStrictlyIncreasing and InverseCdf_BelowTheFloor_* gain [InlineData(2000)]

Lab09TheoryTests
- Variances_AreBetaSquaredSigmaXSquaredAndSigmaEpsSquared
- RSquared_IsSystematicOverTotal
- RSquared_ZeroBetaAndZeroIdiosyncratic_IsUndefinedNoSpread
- AssetMean_IsAlphaPlusBetaMarketMean
- RawIntercept_IsAlphaPlusRiskFreeTimesOneMinusBeta
- SmlMeanAt_IsBetaTimesMarketMean
- Ranges_AreEng52QuantilesOfModelValues
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests, PresetTests, LabLinkFormatTests, LabLinkParseTests (Links/), Lab09ParametersTests
- as LAB08's, for Lab09; LAB09 only:
- Lab09_PresetsAndTryThis_HaveTheDecidedIdsAndValues  (four presets, five Try this; the full Values dictionaries)
- Lab09_NoCuratedItem_IsAboveWorkWarningLevel  (DEC-56, F2)
- Lab09_WorkWarningLevel_IsTwoThousand
- Lab09_SmlBetas_AreTheFiveDocValues
- ApplyTo_EveryLab09Preset_SetsBetaAlphaAndIdiosyncraticOnly
- Parse_Lab09RealCorners_RoundTripExactly  (mx -0.02, sx 0.1, se 0, rf 0.01)
- Parse_Lab09OutOfRange_FallsBackAndNamesKey  (beta=4, n=2, raw=maybe)

Lab09RunTests
- as `Lab08RunTests`, same names, for periods (Update_ParameterRangeCorners_*: 64 model corners x n 3, 2 000); LAB09 only:
- Shocks_AreTheLab09MarketAndAssetStreamsInOrder
- Excess_IsTheModelTransformOfTheShocks
- Accessors_DoNotAllocate
- Snapshot_BetaAlphaAndStandardErrors_EqualDirectOls  (doc 05 formulas)
- Snapshot_AlphaTAndPValue_AreStudentTWithNMinusTwo
- Snapshot_AlphaPValue_SmallP_ComputedFromTheSmallSide  (no 1 - Cdf cancellation)
- Snapshot_AlphaPValue_AtTwoThousandPeriods_IsDefined  (df 1 998; try-sml's size)
- Snapshot_Decomposition_SumsToAssetVariance  (LAB09-4)
- Snapshot_AssetVariance_EqualsTwoPassSampleVarianceOfY
- Snapshot_RSquared_EqualsOneMinusSsrOverSst  (LAB09-4)
- Snapshot_ZeroIdiosyncratic_RSquaredIsExactlyOne  (the index-fund preset's values)
- Snapshot_ZeroIdiosyncratic_AlphaIsTrueAlphaAndTIsNoSpread
- Snapshot_SubnormalIdiosyncratic_IsFiniteOrUndefined  (se 5e-324, 1e-160; alpha 0, 0.02: no throw, no NaN)
- Snapshot_SmlAssets_EqualDirectOlsOfEachAsset
- Snapshot_AtZeroOneAndTwo_UndefinedWithTheStatedReasons  (LAB09-3)
- Snapshot_ZeroMarketSpread_BlocksEstimationWithNoSpread  (LAB09-3; `Assemble`, `Sxx = 0`, T5; *Domain* 5's list, `MarketVariance`, `AssetVariance`)
- Snapshot_ZeroMarketSpreadAndZeroIdiosyncratic_AssetVarianceIsNoSpread
- Snapshot_ZeroBetaAndZeroIdiosyncratic_RSquaredAndAssetVarianceAreNoSpread  (computed 0, so `NoSpread`)
- Assemble_NegativeRoundedSsr_IsFlooredAtZero  (T5)
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_ZeroIdiosyncraticRun_MatchesPinnedV1GoldenValues
- Retarget_PeriodsShrunk_ReadyIsMinOfReadyAndN
- Update_PeriodsGrownThenShrunk_DrawsOnlyNewPeriodsAndRestoresSnapshots  (ENG-13)
- Snapshot_PooledBetaAndAlphaWithinFourStandardErrors  (LAB09-4)
- Snapshot_ReportedBetaStandardErrorMatchesSpreadOverSeeds
- Snapshot_PooledSmlMeansWithinFourStandardErrors
- Snapshot_AlphaSignificantShareWithinFourBinomialStandardErrors
```

LAB09-1 (the explanation) and LAB09-2's label are Q-031's acceptance. LAB01-LAB08's tests keep passing.

## Architecture docs at merge

- `quant/labs/lab09-sharpe-and-the-capm.md` (new, LAB08's file shape): *Engine tests* - the LAB09 golden
  runs and regression statistics; *Current state* - engine only, the page is Q-031's; registered in
  `Lumini.slnx` under `/docs/Architecture/quant/labs/`. `quant/README.md`: a LAB09 row (engine only, the new file).
- `01-Solution-Structure.md`, *Quant lab engine*: a *LAB09's generation* entry (two stream names, seven
  generators, per-prefix bivariate Welford aggregates of the base normals, every readout a closed
  transform so a model change computes nothing); `Labs/Lab09SharpeAndTheCapm/` in the lab folder list;
  the `StudentT` entry's df cap 2 000.
- `08-Testing-Strategy.md`, the StudentT accuracy domain: df 1..2 000 (it says 1..1 000); the references straddle the continued-fraction switch.
- Product spec (a task): doc 05's LAB09 section gains the path and prerequisites, a *URL keys* table,
  the SML assets' streams and alpha 0, the undefined rules, presets and Try this, and the note "LAB09
  works in months and simple excess returns per month; FIN-01's years apply to LAB08 and LAB10-LAB12." (F3).

## Plan

Engine only, inside out, as Q-028: the `StudentT` cap, the LAB09 definition, link and theory, then the
run with its snapshot, then the pinned values and statistical tests; the product spec text in parallel.
No `*.Sdk`, no endpoint, no migration, no deployment order, no new project (no `Lumini.slnx` change
until close-out).

- **One-way doors**: the LAB09 link keys (task 2); engine v1 LAB09 generation (task 3), pinned by the
  golden tests (task 4).
- **Order constraint**: the code waits for nothing - LAB09 is the first lab of the set (*Set plan*).
- **Shared files.** `StudentT.cs` and `StudentTTests.cs` change in task 1 only; `LabDefinitionTests.cs`,
  `PresetTests.cs`, `Links/LabLinkFormatTests.cs`, `Links/LabLinkParseTests.cs` gain LAB09 methods in task
  2 only; `Lab09TheoryTests.cs` in tasks 2 and 3 (3 adds `For_EqualsSnapshotTheory` only);
  `Lab09RunTests.cs` in tasks 3 and 4 (4 adds tests only); doc 05 in task 5 only.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 5 - Wave 2: 3 - Wave 3: 4.

- [x] 1. `StudentT.MaxDegreesOfFreedom` 1 000 -> 2 000 with the mpmath references at df 1 998 and 2 000
  (60 digits, generated by the implementer) and `SomeDegreesOfFreedom` / `[InlineData(2000)]` extended.
  Tests: every `StudentTTests` entry in *Acceptance*. A row that misses tolerance stops the task
  (question 24). - Depends on: none
- [x] 2. LAB09 definition, link and theory: `Lab09` (ids, slug, stream names, level, SML betas,
  `Definition` with presets and Try this - full `Values` dictionaries), `Lab09Parameters`, `Lab09Theory`
  with `For`/`Of` and the ranges. Tests: every `Lab09TheoryTests` name except `For_EqualsSnapshotTheory`,
  and the `LabDefinitionTests`, `PresetTests`, `LabLink*Tests` and `Lab09ParametersTests` entries (LAB08's
  for Lab09, plus the LAB09-only names). **One-way door: the link keys.** - Depends on: none
- [x] 3. `Lab09Run` with `Lab09Sums`, `Assemble` and `Lab09Snapshot`: the seven generators, market and
  asset-0 shock buffers with `_valid`, the per-prefix aggregates with the SML normals folded in,
  `Retarget`/`Fill`/`Ready`/`Unfilled`/`Update`, the accessors, `Snapshot` and `Provisional`. Tests:
  `For_EqualsSnapshotTheory` and every `Lab09RunTests` entry except the two `*_MatchesPinnedV1GoldenValues`
  and the four pooled/share tests. **One-way door: engine v1 LAB09 generation.** - Depends on: 1, 2
- [x] 4. Pinned v1 golden values (with the golden-margin assert on `AlphaSignificant`) and the
  statistical tests (one reused run over seeds 0..399). Tests: `Snapshot_Defaults_MatchesPinnedV1GoldenValues`,
  `Snapshot_ZeroIdiosyncraticRun_MatchesPinnedV1GoldenValues`, `Snapshot_PooledBetaAndAlphaWithinFourStandardErrors`,
  `Snapshot_ReportedBetaStandardErrorMatchesSpreadOverSeeds`, `Snapshot_PooledSmlMeansWithinFourStandardErrors`,
  `Snapshot_AlphaSignificantShareWithinFourBinomialStandardErrors`. **One-way door: the pinned values.**
  Mechanical: yes. - Depends on: 3
- [x] 5. Product spec: doc 05's LAB09 section as *Architecture docs at merge*'s product-spec item (path
  and prerequisites, *URL keys* table, SML streams and alpha 0, undefined rules, presets and Try this,
  the months note, F3). No tests (documentation). Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default). `security-reviewer` not selected: the range touches only `Kmg.Lumini.Quant.LabEngine`, its tests and docs. The integrator reviewed every task diff; task 5 went back once (path line, Try this defaults, the zero-spread list).

## Open questions

Answered:

1. Set plan? *Set plan* (DEC-236) - default proposed by tech-lead (split, numbering, ranges, order), listing by product-owner.
2. Titles and paths of LAB09-LAB12? DEC-237 - decided by product-owner, DEC-48's slug rule.
3. Paper links? The publisher's canonical record, the DOI when there is one (DEC-238) - default proposed by product-owner.
4. Catalogue and About per page? DEC-239 - decided by product-owner, DEC-222's precedent.
5. P/Q badge on LAB09? None - decided by product-owner, recorded in Q-031.
6. Numerics placement and engine version? LAB09's fold stays in its folder; engine version 1 - decided by tech-lead.
7. Keys, units, prerequisites? The table's keys as fractions per month (DEC-240); the card text is in Q-031's copy - decided by product-owner (prerequisites a default).
8. Presets? As *Presets* - default proposed by product-owner.
9. Try this? The five items (doc 02's 3-5), no `try-pure-market`; `index-fund` shows R² = 1 - default proposed by product-owner (F1, F4).
10. `try-sml` and the work level (F2)? `try-sml` follows a lowered level (R1) - decided by product-owner.
11. Months or years (F3)? Months: the lab section wins over FIN-01; doc 05 gains the note - decided by product-owner.
12. SML assets? Alpha 0 and the studied asset's `s_eps`; the studied asset plotted at (β̂, mean excess return) as the highlight dot - decided by product-owner.
13. Undefined rules and significance? *Domain* 5; 5 %, two-sided Student t, `k - 2` df; the `NoSpread` labels are Q-031's copy (F6) - decided by product-owner.
14. Do raw returns move the SML too? Yes, R4 - default proposed by product-owner, recorded in Q-031.
15. Aggregates over base normals (T1)? *Domain* 3-5 - decided by tech-lead.
16. `StudentT` cap (T1 g)? 1 000 -> 2 000, mpmath tests at df 1 998 and 2 000 - decided by tech-lead.
17. Streams (T2)? Two `const` names, `market` (item 0) and `asset` (items 0..5), `Lab09.Id` in `StreamKey.Base` - decided by tech-lead (LAB07's precedent).
18. Item cost and level (T3)? 1 item per period; level 2 000, unreachable unless Q-031 lowers it - decided by tech-lead.
19. Statistical tests (T4)? 400 fixed seeds (336 000 normals) from one reused run - decided by tech-lead: the 15 % bound is about 4.3 SE of the sample SD.
20. `Sxx = 0` seam (T5)? `Lab09Run.Assemble` over `Lab09Sums`, internal and pure - decided by tech-lead.
21. `k = 1` standard errors; what `NoSpread` tests? `k <= 2`; the computed value, never a parameter, SSR underflow included - raised by spec-reviewer.
22. `Sxx = 0` and `AssetVariance`? Defined as `s_eps² S00 / (k - 1)`; `AssetVariance = 0` makes it and `RSquared` `NoSpread` - decided by tech-lead.
23. Shock storage? Market and asset 0 only, the SML normals folded straight in - default proposed by tech-lead (two-way door).
24. `StudentT` references? Q-015's accuracy; the *Acceptance* rows, straddling the continued-fraction switch - decided by tech-lead.
25. Try this values, `Lab09Sums`? Six model ids plus `n`, as LAB08; `K` and 15 named scalars - raised by spec-reviewer.

Open: none.
