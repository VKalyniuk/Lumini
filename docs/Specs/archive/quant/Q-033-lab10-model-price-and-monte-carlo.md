# Q-033 - LAB10 model: definition, price and Monte Carlo

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md, docs/Architecture/01-Solution-Structure.md

Tier 2, as Q-028: it fixes a public URL format (the whole LAB10 link, all three tabs, ENG-40) and
pins engine-versioned values (the Black–Scholes closed forms, the tab B Monte Carlo generation,
ENG-44), both one-way doors once a link is shared.

Split, order and decision ranges: DEC-236 and Q-030's *Set plan* (Q-034 tab C run, Q-035/Q-036 the
page). "The run member pattern" is Q-009's, as `Lab07Run` and `Lab08Run` follow it.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB08. Doc 05's *LAB10 - Black–Scholes and Replication* exists
only on paper:

- **No LAB10 definition or link** - doc 05 names parameters and three tabs, but no keys, presets,
  Try this, path or tab key.
- **No option pricing** - `Normal.Cdf`/`InverseCdf` exist, but no Black–Scholes price, Greeks,
  T = 0 / σ = 0 limits or put–call parity (LAB10-1..3), which LAB10, LAB11 and LAB12 all need.
- **No tab B run** - nothing simulates `S_T` under Q or P, estimates the discounted payoff with its
  standard error and running estimate, or bins `S_T` against its lognormal density (LAB10-2, -4).
  LAB10 is the first lab whose `ProgressBound` varies by a choice (`LabLink.cs:50`).

## Outcome

- `LabEngine` gains `BlackScholes.cs` and `OptionType.cs` at its root and
  `Labs/Lab10BlackScholesAndReplication/` (namespace `.Labs`): `Lab10.cs`, `Lab10Parameters.cs`,
  `Lab10Tab.cs`, `Lab10Measure.cs`, `Lab10Rebalancing.cs`, `Lab10Pricing.cs`, `Lab10Run.cs`,
  `Lab10Snapshot.cs`, `Lab10MonteCarloRun.cs`, `Lab10MonteCarloSnapshot.cs`,
  `Lab10MonteCarloTheory.cs`; one new `public sealed record NoTimeOrVolatility : UndefinedReason` in
  `UndefinedReason.cs` (as `NoGeometricVolatility`). No new project or package.
- `BlackScholes` meets Q-003's tolerances against mpmath, the T = 0 and σ = 0 limits exactly, and
  put–call parity within `1e-12 x max(S0, K)` everywhere in range (LAB10-1, LAB10-3).
- `Lab10Run` keeps each tab's sub-run and its filled prefix across a tab switch.
- On tab B, given parameters, seed and progress `n` (paths), the library returns the estimate
  `e^{-rT} mean(payoff)`, its standard error, the running estimate at every `k <= n`, the histogram of
  `S_T` and the theory, under Q or P; under Q nothing depends on μ (LAB10-2).
- A LAB10 link round-trips through `LabLink.Format`/`Parse` on all three tabs, tab C keys included;
  a bad link opens the defaults for what it got wrong (ENG-42); no valid link throws or yields NaN.
- Tab B meets ENG-02, ENG-03, ENG-12, ENG-13 and ENG-15 by construction (*Domain* 6).
- Doc 05's LAB10 section carries the decisions below (a task). Nothing is user-visible yet (Q-035).
  LAB01-LAB08's values do not change; `EngineVersion.Current` stays 1.

## Out of scope

- **Tab C's computation** (Q-034): this spec defines its keys and an empty hedge state on tab C.
- **Everything on the page** (Q-035, Q-036, Q-042).
- **Implied volatility** (Q-037).
- **Dividends, American exercise, costs on tab B**: none (FIN-01, FIN-06).

### Requirements on Q-035 and Q-036

- **R1, work warning.** `Lab10.MonteCarloWorkWarningLevel` starts at 20 000 paths (the default N);
  Q-035 measures tab B's N\* at x6 by Q-029's method (a `paths` flick, a seed change, a model release
  at t = N) and retunes it. Q-034 owns tab C's level.
- **R2, fill plan.** On tab B a path is one item and a model change re-folds every stored path (N
  items, sliced by `FillPolicy`); on tab A the whole state is one item.
- **R3, progress per tab.** `ProgressMaxOf` is null on tab A, N on tab B, Q-034's step
  count on tab C; `t` in a link is the active tab's progress.
- **R4, tab switch.** A `tab` change retargets nothing on inactive sub-runs; the session (Q-035) keeps
  each stochastic tab's last progress through `ProgressAfterChange`; a first entry opens at
  progress 0, `ready` (DEC-266); a switch pauses playback and the incoming tab does not play
  (DEC-304, Q-035).
- **R5, SizeOf.** The session's `SizeOf` is `ProgressMaxOf(values)` where not null, else the run's
  `Max`: 1 on Price, 0 on a disabled Hedging tab (Q-032 C1; tech-lead) - 0 on Price would never
  compute the price.
- **R6, links.** LAB12 copies this spec's keys, units and ranges for `s0`, `rate`, `sigma` and
  `maturity` (maturity there 0.05..3); a change here before LAB12's start gate changes LAB12 too.
- **R7, hedging before Q-036.** Until Q-036, Q-035's page offers only Price and Monte Carlo: a link
  with `tab=hedging` opens Price with ENG-42's rejected-value notice naming "Tab", keeps the hedging
  keys (DEC-271), its canonical link omits `tab`, and it never constructs or plays a `Lab10Run` on
  tab C (product-owner, tech-lead; the bound there is non-null while `Max` is 0).

## Contracts

No `*.Sdk`, no endpoint: the contract is the library's public surface and the LAB10 link. Q-003's
argument rules hold (`ArgumentException`/`ArgumentOutOfRangeException`; undefined is
`Estimate.Undefined`, never `NaN`).

### BlackScholes (LabEngine root, static)

Arguments in decimal units (rates and volatilities as fractions per year), `spot > 0`, `strike > 0`,
`maturity >= 0`, `volatility >= 0`, all finite, else `ArgumentOutOfRangeException`. `OptionType` is
`Call` or `Put` (`OptionType.cs` at the root, used by LAB11 and LAB12 too). **Diffusion predicate**
(tech-lead, spec-reviewer): every "closed form" branch below, in `Lab10Pricing`, the theory and the
hedging bound tests one internal predicate, `v = volatility * Math.Sqrt(maturity)` as computed `> 0`,
never `T > 0 and σ > 0` (`sigma=5e-324` makes `v` 0 with `σ > 0`; Q-034 uses the same predicate).

| Member | Value |
|---|---|
| `double Price(OptionType type, double spot, double strike, double maturity, double rate, double volatility)` | for `v > 0` doc 05's closed forms (LAB10-1); at `T = 0` the payoff; at `v = 0`, `T > 0` doc 05's σ = 0 limit (LAB10-3) |
| `double Delta(...)`, `Gamma`, `Vega`, `Theta` (same arguments) | the closed forms for `v > 0` only, else `ArgumentOutOfRangeException`; the textbook forms; Delta of a put `Φ(d1) − 1`; Vega per unit σ; Theta `∂V/∂t` per year |
| `double DiscountedExpectedPayoff(OptionType type, double spot, double strike, double maturity, double rate, double drift, double volatility)` | `e^{−rT} E[payoff]` when `S_T` is lognormal with drift `b` = `drift`: `e^{(b−r)T} x Price(type, S, K, T, b, σ)`; equals `Price` when `b = r` |
| `double DiscountedPayoffVariance(... same as above)` | `e^{−2rT} Var(payoff)` under drift `b`, closed form (*Domain* 3); 0 when `σ√T = 0` |

`φ` is computed in place (`Math.Exp(-x * x / 2) / Math.Sqrt(2 * Math.PI)`). An internal
`PriceAndDelta(type, spot, strike, maturity, rate, volatility, out double delta)` computes `d1` once;
`Price`, `Delta` and Q-034's hedge call it, so they give bit-identical doubles (tech-lead).

### LAB10 definition

Title "Black–Scholes and replication", path `/labs/black-scholes-and-replication` (DEC-237).
`Lab10` (static): `Id = "lab10"`, `Slug = "black-scholes-and-replication"`,
`MonteCarloStreamName = "mc"`, `HedgeStreamName = "hedge"` (Q-034), all `const string`;
`ProgressUnit = "path"` (one string, `LabDefinition.cs:16`; nothing reads it) plus
`MonteCarloProgressUnit = "path"` and `HedgeProgressUnit = "step"`; `MonteCarloWorkWarningLevel =
20_000`, `TerminalBinCount = 40`, `static int HedgeSteps(double maturity)`, the parameter ids below,
choice indexes, `Definition`.

Parameters in this order (DEC-271, question 5); rates, volatilities and the cost are fractions per year
in the link and in code (`sigma=0.2` is 20 %), the panel shows percent (DEC-278);
`Lab10Parameters.From` converts nothing:

| Id | Key | Kind | Class | Range | Default | Tab |
|---|---|---|---|---|---|---|
| `tab` | `tab` | Choice (`price`, `monte-carlo`, `hedging`) | View | | `price` | |
| `type` | `type` | Choice (`call`, `put`) | Model | | `call` | all |
| `s0` | `s0` | Real | Model | 10 .. 300 | 100 | all |
| `strike` | `strike` | Real | Model | 10 .. 300 | 100 | all |
| `maturity` | `maturity` | Real | Model | 0 .. 3 | 1 | all |
| `rate` | `rate` | Real | Model | −0.02 .. 0.10 | 0.03 | all |
| `sigma` | `sigma` | Real | Model | 0 .. 1 | 0.2 | all |
| `mu` | `mu` | Real | Model | −0.20 .. 0.30 | 0.08 | all |
| `paths` | `paths` | Integer | Size | 1 .. 200 000 | 20 000 | B |
| `measure` | `measure` | Choice (`q`, `p`) | Model | | `q` | B |
| `hpaths` | `hpaths` | Integer | Size | 1 .. 2 000 | 500 | C |
| `rebal` | `rebal` | Choice (`daily`, `weekly`, `monthly`, `quarterly`) | Model | | `weekly` | C |
| `hvol` | `hvol` | Choice (`same`, `own`) | Model | | `same` | C |
| `sigmah` | `sigmah` | Real | Model | 0.01 .. 1 | 0.2 | C, applies when `hvol = own` |
| `cost` | `cost` | Real | Model | 0 .. 0.01 | 0 | C |

- **Every tab-specific parameter applies on every tab** (no `AppliesWhen` on `tab`; question 5): its key
  is written whenever it differs from its default, so a tab switch never loses state (DEC-271); the
  page shows it only on its tab. `tab` and `hvol` are among the always-applying Choices `LabLink`
  reads first (`LabLink.cs:215-220`). `sigmah` has `AppliesWhen(hvol, [own])` (DEC-278): with `hvol = same` the hedge
  volatility is σ and a non-default `sigmah` is not written, as LAB01's per-distribution keys.
- **`HedgeSteps(T)`** = `Math.Max(1, (int)Math.Round(252 * T, MidpointRounding.AwayFromZero))` for
  `T > 0` (at most 756), `ArgumentOutOfRangeException` for `T <= 0` or non-finite; the one function
  used by `ProgressBound` and Q-034's theory (tech-lead).
- The definition sets `ProgressBound` and no `SizeParameterId`, so `ProgressMaxOf(values)`
  is: null on `price`; `paths` on `monte-carlo`; on `hedging` `HedgeSteps(maturity)` when
  `v > 0`, else null. The bound is a static, pure lambda (Q-032).
- No constraint, no product limit. `v`, `s`, `t` follow DEC-29; default seed `3f9a01c2` (DEC-21).

**Presets** (DEC-273; each sets `type`, `s0`, `strike`, `maturity`, `rate`, `sigma` and keeps μ, the
tab, the tab parameters, sizes, seed and progress): `at-the-money` (call, 100, 100, 1, 0.03, 0.2),
`in-the-money` (call, 120, 100, 1, 0.03, 0.2), `out-of-the-money` (call, 80, 100, 1, 0.03, 0.2),
`high-volatility` (call, 100, 100, 1, 0.03, 0.6).

**Try this** (DEC-274; the page lists only the active tab's items; each sets the listed values and
the tab and keeps the seed; every curated size at or below the tab's default; Price uses
`ProgressDirective.Keep`, Q-032 C4), in this order:

| Id | Tab | Sets | Progress |
|---|---|---|---|
| `try-mu-moves-nothing` | price | the `at-the-money` values, mu 0.25 | Keep |
| `try-near-expiry` | price | the `at-the-money` values, maturity 0.05 | Keep |
| `try-parity` | price | the `at-the-money` values, type put | Keep |
| `try-monte-carlo-converges` | monte-carlo | the `at-the-money` values, paths 20 000, measure q | End |
| `try-wrong-measure` | monte-carlo | the `at-the-money` values, paths 20 000, measure p, mu 0.2 | End |
| `try-deep-out-of-the-money` | monte-carlo | the `at-the-money` values, strike 160, paths 20 000, measure q | End |
| `try-hedge-weekly` | hedging | the `at-the-money` values, hpaths 500, rebal weekly, hvol same, cost 0 | End |
| `try-hedge-daily` | hedging | as `try-hedge-weekly`, rebal daily | End |
| `try-wrong-hedge-volatility` | hedging | as `try-hedge-weekly`, hvol own, sigmah 0.3 | End |
| `try-costs` | hedging | as `try-hedge-weekly`, rebal daily, cost 0.005 | End |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

### Types

| Type | Shape |
|---|---|
| `Lab10Parameters` (`sealed record`) | `Tab`, `Type`, `Spot`, `Strike`, `Maturity`, `Rate`, `Volatility`, `Drift` (μ), `Paths` (N), `Measure`, `HedgePaths` (M), `Rebalancing`, `OwnHedgeVolatility` (`hvol`), `HedgeVolatility` (σ or σ_h, as fractions), `Cost` (κ, a fraction); `static From(ParameterValues)` with `Lab08Parameters.From`'s rules; `ToValues()` (round-trips every applying parameter, as `LabLink.cs:11-12`; under `hvol = same` it writes `sigmah`'s default) |
| `Lab10Tab`, `Lab10Measure`, `Lab10Rebalancing` (enums, values = choice indexes) | `Price, MonteCarlo, Hedging`; `Q, P`; `Daily, Weekly, Monthly, Quarterly` with `Lab10.StepsBetween(Lab10Rebalancing)` = 1, 5, 21, 63 |
| `Lab10Pricing` (`sealed record`, tab A) | `static For(Lab10Parameters)`; `double Price`, `Estimate Delta`, `Gamma`, `Vega`, `Theta` (undefined with `NoTimeOrVolatility` at `v = 0`); `double CallPrice`, `PutPrice`, `ParityLeft` (`C − P`), `ParityRight` (`S0 − K e^{−rT}`), `ParityDifference`; `double ValueAt(double spot)` and `PayoffAt(double spot)` for the value curve; `(double Lower, double Upper) SpotRange` = `[0.25 K, 2 K]` |
| `Lab10MonteCarloTheory` (`sealed record`) | `double Price` (arbitrage-free, under Q), `double Expected` (the estimate's target: `DiscountedExpectedPayoff` with `b = r` under Q, `b = μ` under P), `double PayoffStandardDeviation` (`√DiscountedPayoffVariance`), `double StandardErrorAt(int n)` (`n >= 1`, else `ArgumentOutOfRangeException`); `(double Lower, double Upper) TerminalRange`; `Estimate TerminalDensityAt(double x)` (lognormal; undefined with `NoTimeOrVolatility` when `v = 0` or the density is not finite); `double Drift` (b); `static For(Lab10Parameters)` |
| `Lab10MonteCarloRun` (`sealed class`, mutable, single owner) | the run member pattern with the path as progress unit; `Max` = N; `double Normal(int i)`; `double TerminalPrice(int i)`; `Estimate RunningEstimateAt(int k)`; `Estimate RunningStandardErrorAt(int k)`; internal `ItemsComputed` |
| `Lab10MonteCarloSnapshot` (`sealed class`) | `Progress`, `Prefix` (the paths folded; no `Paths` member, which in Q-034's snapshot means M; tech-lead), `IsProvisional`, `Estimate Estimate`, `Estimate StandardError`, `Estimate Error` (`|estimate − Theory.Expected|`, the price under Q; product-owner), `Estimate ErrorInStandardErrors` (undefined with `NeedsAtLeastObservations(2)` below 2 paths, `NoSpread` when the sample SE is 0), `ContinuousHistogram Terminal` (a copy), `int InTheMoney`, `Lab10MonteCarloTheory Theory` |
| `Lab10Run` (`sealed class`) | the run member pattern over the active tab: tab A `Max` 1, one item computes `Lab10Pricing`; tab B the `Lab10MonteCarloRun`; tab C `Max` 0 until Q-034; `Snapshot(progress)` returns a `Lab10Snapshot` |
| `Lab10Snapshot` (`sealed class`) | `Tab`, `Lab10Pricing Pricing` (on every tab and progress, computed on demand; tab A's item only marks `Ready` 1), `Lab10MonteCarloSnapshot? MonteCarlo` (on tab B), `Progress`, `Prefix`, `IsProvisional`; Q-034 adds `Hedge` |

**Accessors** throw `ArgumentOutOfRangeException` outside `0..N-1` (`Normal`, `TerminalPrice`) or
`0..N` (`RunningEstimateAt`, `RunningStandardErrorAt`) and `InvalidOperationException` above
`Ready`; O(1) and allocation-free except the `Estimate`s (undefined ones shared statics, as
`Lab06Run.cs:29-30`).

**Progress contract** - Q-028's, with the path as item on tab B, except: on tab A `Max` is 1 and
`Ready` 0 or 1; `Lab10Run.Retarget` forwards only to the active tab's sub-run, and a sub-run
retargeted on activation with unchanged inputs keeps its `Ready`.

## Domain

No aggregate, persistence or migration.

1. **Tab B normals.** Path `i` (0-based) uses the first `NextNormal()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, Lab10.Id, Lab10.MonteCarloStreamName),
   (ulong)i))`, LAB07's per-item pattern (`Lab07Run.cs:443`; tech-lead), so N is prefix-stable. No
   model parameter enters the draw.
2. **Transform and fold.** `b = r` under Q, `b = μ` under P; `S_T = S0 * Math.Exp((b - 0.5 * σ * σ)
   * T + σ * Math.Sqrt(T) * Z)`; payoff `max(S_T − K, 0)` or `max(K − S_T, 0)`; `D = Math.Exp(-r *
   T) * payoff`. Paths fold in index order with `RunningStatistics`' update order (ENG-50, Welford);
   the run keeps `double[] _normals` (N <= 200 000, 1.6 MB) and per path the running mean and `m2`
   (two `double[]`, 3.2 MB), so `RunningEstimateAt(k)` and `RunningStandardErrorAt(k) =
   √(m2_k/(k − 1))/√k` are O(1). The estimate at `k = 0` is undefined
   (`NeedsAtLeastObservations(1)`), the standard error at `k <= 1` (`NeedsAtLeastObservations(2)`).
   Below `Ready` the histogram and `InTheMoney` follow `Lab01Run` (tech-lead): `double[] _terminal`
   (1.6 MB) filled in the fold, a checkpoint (histogram copy and in-the-money count) every
   `CheckpointInterval = 1_000` paths, and `Snapshot(p)` copies checkpoint `p / 1000` and folds at
   most 999 stored `S_T` - O(1 000 + bins) per snapshot, ~6.4 MB plus 200 checkpoints at N 200 000.
3. **Theory.** `Price` = `BlackScholes.Price` (never depends on μ or the measure); `Expected` and
   `PayoffStandardDeviation` from `DiscountedExpectedPayoff` and `DiscountedPayoffVariance` with drift
   `b`. With `m = S0 e^{bT}`, `v = σ√T > 0`, `d1 = (ln(S0/K) + (b + σ²/2)T)/v`, `d2 = d1 − v`:
   call `E = mΦ(d1) − KΦ(d2)`, `E2 = m² e^{σ²T} Φ(d1 + v) − 2KmΦ(d1) + K²Φ(d2)`; put
   `E = KΦ(−d2) − mΦ(−d1)`, `E2 = K²Φ(−d2) − 2KmΦ(−d1) + m² e^{σ²T} Φ(−d1 − v)`; variance
   `e^{−2rT} max(E2 − E², 0)`. At `v = 0` both follow from `S_T = m`. `StandardErrorAt(n) =
   PayoffStandardDeviation/√n` (the convergence band, DEC-277, as LAB07's DEC-166).
4. **Terminal histogram** (DEC-275). 40 equal bins on `TerminalRange` = `[exp(a − q v), exp(a + q
   v)]`, `a = ln S0 + (b − σ²/2)T`, `q = −Normal.InverseCdf(0.001)`; `[0.5 m, 1.5 m]` whenever the
   computed range is not strictly increasing over 40 bins (`v = 0`, or e.g. `sigma=1e-300`), tested by
   a private predicate repeating `ContinuousHistogram.cs:61-78`'s edge check, never by catching its
   exception, so `new ContinuousHistogram(lower, upper, 40)` never throws (tech-lead). The range moves only with model
   parameters, never with progress; values outside go to the below/above counts.
   `TerminalDensityAt(x)` is the lognormal density for `x > 0`, 0 for `x <= 0`.
5. **Tab A** (`Lab10Pricing.For`): `Price`, `CallPrice`, `PutPrice` by `BlackScholes.Price`; the
   Greeks by `BlackScholes` when `v > 0`, else undefined with `NoTimeOrVolatility`
   (DEC-276). A Greek not finite in range (Gamma at a tiny σ√T at the money) is undefined with the
   same reason, never `inf` (tech-lead). Nothing reads μ (LAB10-2).
6. **Updates** through `Retarget` on tab B; after any sequence the run equals a new run with the
   final inputs:

   | Change | What it does |
   |---|---|
   | model (type, s0, strike, maturity, rate, sigma, measure; mu under P) | the stored normals are kept; `Ready` 0, re-fold from path 0 (N items) |
   | mu under Q, any tab C parameter, view | nothing; `Ready` unchanged |
   | seed | new base key; normals and folds reset |
   | N grown | new normals drawn for new paths; `Ready` unchanged |
   | N shrunk | `Ready = min(Ready, N)`; stored normals beyond N kept for a regrow |

## Acceptance

Tolerances (Q-028's): doubles at relative 1e-12 or absolute 1e-12 near zero; Black–Scholes against
mpmath at 60 digits at relative 1e-12 (absolute 1e-12 below 1e-6); parity at `1e-12 x max(S0, K)`
(LAB10-1); `DiscountedPayoffVariance` also at absolute `1e-12 x e^{−2rT} E2` deep in the money,
where `E2 − E²` cancels (tech-lead); counts exact after a golden-margin assert. **Golden values** from this implementation,
seed `3f9a01c2`, defaults on tab B (N 20 000) and at (put, s0 80, strike 100, maturity 2, rate −0.01,
sigma 0.35, measure p, mu 0.15, N 50): `Normal` and `TerminalPrice` for paths 0, 1, N − 1; every
snapshot value at progress 1, 2, N/2 and N with every histogram count. **Statistical tests** (3.8):
LAB10-4 at the defaults over seeds 0..9 (200 000 paths): the pooled estimate within 4 SE of the
price; under P with mu 0.2, within 4 SE of `Expected`; histogram cells within 4 binomial SE of their
lognormal masses. **Test sizes**: at most 1 M items and well under a second per test; sequence,
chunk and retarget tests at N <= 1 000.

```
One bullet per class, its test names comma-separated; a note in parentheses follows its test.

Kmg.Lumini.Quant.LabEngine.UnitTests

- BlackScholesTests: Price_ReferenceValues_MatchMpmath (call and put at 8 points incl. r < 0, deep ITM and OTM),
  Price_MaturityZero_IsPayoff (LAB10-3), Price_VolatilityZero_IsDiscountedIntrinsic (LAB10-3),
  Price_DiffusionUnderflowsToZero_IsDiscountedIntrinsic (sigma 5e-324, maturity 0.04, s0 = strike, rate 0),
  Price_PutCallParity_HoldsOverAGridOfTheRange (LAB10-1: s0, strike, maturity, rate, sigma corners and interior),
  Greeks_ReferenceValues_MatchMpmath, Greeks_MaturityOrVolatilityZero_Throw, Delta_PutIsCallMinusOne,
  DiscountedExpectedPayoff_DriftEqualsRate_IsPrice, DiscountedPayoffVariance_ReferenceValues_MatchMpmath,
  DiscountedPayoffVariance_NoDiffusion_IsZero,
  InvalidArguments_Throw (spot or strike <= 0, maturity or volatility < 0, NaN),
  PriceAndDelta_EqualPriceAndDeltaBitForBit
- Lab10PricingTests: For_PriceAndGreeks_AreBlackScholes,
  For_MaturityOrVolatilityZero_GreeksUndefinedWithReason, For_DiffusionUnderflow_GreeksUndefinedWithReason,
  For_NearDegenerate_GreeksFiniteOrUndefined (sigma 1e-9 or 5e-324, maturity 1e-9, s0 = strike, rate 0),
  For_DriftChange_ChangesNothing (LAB10-2), Parity_LeftRightAndDifference,
  ValueAt_And_PayoffAt_OverSpotRange, SpotRange_IsQuarterToTwiceStrike
- LabDefinitionTests: Defaults_Lab10_AreTheTableDefaults, Lab10_DefinitionInvariants_Hold,
  Lab10_SlugKeysAndClasses_AreTheDecidedValues (tab View first; paths and hpaths Size),
  Lab10_TabSpecificParameters_ApplyOnEveryTab (question 5), Lab10_HedgeVolatility_AppliesOnlyWhenOwn,
  Lab10_ProgressMaxOf_IsNoneOnPricePathsOnMonteCarloStepsOnHedging (R3; none on hedging at T 0, sigma 0 or 5e-324),
  Lab10_HedgeSteps_RoundsHalfAwayWithAtLeastOne (T 0.001 -> 1, 1 -> 252, 3 -> 756, 0.125 -> 32; T <= 0 or NaN throws),
  Lab10_StepsBetween_IsOneFiveTwentyOneSixtyThree,
  Lab10_PresetsAndTryThis_HaveTheDecidedIdsAndValues (ten items, 3/3/4 by tab; Keep on price),
  Lab10_NoCuratedSize_IsAboveTheTabDefault, Lab10_ConstantsAreTheDecidedValues (streams, units, work level, bin count)
- PresetTests: ApplyTo_EveryLab10Preset_SetsTheContractValuesOnly,
  ApplyTo_EveryLab10PresetAndTryThis_FromAnyPresetState_IsValid
- LabLinkFormatTests (Links/): Format_Lab10Defaults_IsVersionAndSeedOnly,
  Format_Lab10PriceTab_WritesNoProgress, Format_Lab10EveryKey_WritesThemTabFirst,
  Format_Lab10SigmahWithHvolSame_IsNotWritten (DEC-278),
  Format_Lab10FractionValues_RoundTripExactly (rate=0.031, sigma=0.2, cost=0.005)
- LabLinkParseTests (Links/): Parse_Lab10FormattedLink_RoundTripsOnEveryTab,
  Parse_Lab10HedgingKeysOnPriceTab_AreKept (DEC-271),
  Parse_Lab10OutOfRange_FallsBackAndNamesKey (sigma=1.01, rate=-0.03, tab=greeks, rebal=hourly),
  Parse_Lab10SigmahWithHvolSame_IsIgnored
- Lab10ParametersTests (as Lab08ParametersTests, plus one): From_Defaults_IsTheTypedDefaults,
  From_InvalidValues_Throws, ToValues_From_RoundTrips, From_HedgeVolatilitySame_IsSigma
- Lab10MonteCarloTheoryTests: Price_IsBlackScholesUnderEitherMeasure (LAB10-2),
  Expected_UnderQIsPrice_UnderPMovesWithMu, StandardErrorAt_IsPayoffSdOverRootN, StandardErrorAt_NonPositiveN_Throws,
  TerminalRange_IsLognormalQuantilesAndDegenerateAtNoDiffusion,
  TerminalRange_CollapsedRange_UsesDegenerateRange (sigma 1e-300),
  TerminalDensityAt_IsLognormalAndUndefinedAtNoDiffusionOrOverflow, For_EqualsSnapshotTheory
- Lab10MonteCarloRunTests: Normal_PathI_IsFirstNormalOfLab10McStreamItemI,
  TerminalPrice_IsExactLognormalStep, Snapshot_EstimateIsDiscountedMeanPayoffAndSeIsSampleSdOverRootN,
  Snapshot_UnderQ_DoesNotDependOnMu (LAB10-2: two runs, mu -0.2 and 0.3, equal values),
  Snapshot_AtZero_UndefinedNeedsOnePath_SeNeedsTwo, RunningEstimateAt_IsWelfordPrefixMean,
  RunningStandardErrorAt_IsPrefixSampleSdOverRootK, Accessors_OutOfRangeOrAboveReady_Throw,
  Snapshot_AllPayoffsEqual_ErrorInStandardErrorsUndefinedNoSpread (sigma 0; strike 300 at small N),
  Snapshot_ErrorUnderP_IsMeasuredFromExpected, Snapshot_BelowReady_EqualsFreshRunAtThatProgress,
  Snapshot_Terminal_HistogramOverTheRangeWithCounters, Snapshot_PutUnderP_MatchesPinnedV1GoldenValues,
  Snapshot_ProgressOutOfRangeOrBeyondReady_Throws,
  Retarget_ModelChange_KeepsNormalsAndRefolds (ENG-12; ItemsComputed = N),
  Retarget_MuUnderQOrHedgeParameter_ComputesNothing,
  Update_ParameterRangeCorners_ValuesFiniteOrUndefined (all 2^6 corners of s0, strike, maturity, rate,
  sigma, mu; both types and measures; plus sigma 1e-9 with maturity 1e-9, and sigma 5e-324),
  Snapshot_PooledEstimateWithinFourStandardErrorsOfPrice (LAB10-4),
  Snapshot_PooledEstimateUnderPWithinFourStandardErrorsOfExpected,
  Snapshot_PooledTerminalBinsWithinFourBinomialStandardErrors; and, as Lab08RunTests with the same
  names (paths for Lab08's size; ENG-02, ENG-03, ENG-13)
- Lab10RunTests: PriceTab_MaxIsOneAndSnapshotCarriesPricing, MonteCarloTab_DelegatesToMonteCarloRun,
  MonteCarloTab_SnapshotCarriesPricing, HedgingTab_IsEmptyUntilQ034 (Max 0; replaced by Q-034),
  HedgingTab_SnapshotAboveMax_Throws (R7),
  TabSwitchAndBack_UnchangedInputs_KeepsMonteCarloReady (R4), TabSwitch_RetargetsOnlyTheActiveSubRun
```

## Architecture docs at merge

- `quant/labs/lab10-black-scholes-and-replication.md` (new): files, the composite `Lab10Run`, tab B's
  stream, normals, checkpoints and re-fold, the `v > 0` predicate, "tab parameters apply on every
  tab; the page decides which tab shows them", `NoTimeOrVolatility`, keys, presets, Try this, tests.
- `01-Solution-Structure.md`, *Quant lab engine*: `BlackScholes` and `OptionType` at the root.
- Doc 05 (a task): path, `tab` key, a *URL keys* table for all three tabs, fractions (DEC-278),
  presets, Try this, the Greeks rule at the limits and the terminal histogram.

## Plan

Engine only, inside out, as Q-030: `BlackScholes` with the `v > 0` predicate, then the LAB10
definition, link, parameters and tab A pricing, then tab B's theory, run and snapshots with the
composite `Lab10Run`, its pinned values and statistical tests; doc 05 in parallel. No `*.Sdk`, no
endpoint, no migration, no deployment order, no new project (no `Lumini.slnx` change).

- **One-way doors**: the LAB10 link keys (task 2); engine v1 tab B generation (task 3), pinned by its
  golden tests.
- **Order constraint**: none left - Q-032 has merged; the merge waits for Q-035's `/spec-review`
  (DEC-100's rule).
- **Shared files.** `UndefinedReason.cs` changes in task 1 only; `LabDefinitionTests.cs`,
  `PresetTests.cs`, `Links/LabLinkFormatTests.cs`, `Links/LabLinkParseTests.cs` gain LAB10 methods in
  task 2 only; doc 05 in task 4 only.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 4 - Wave 2: 2 - Wave 3: 3.

- [x] 1. `BlackScholes` (`Price`, the Greeks, `DiscountedExpectedPayoff`, `DiscountedPayoffVariance`,
  internal `PriceAndDelta` and the internal `v > 0` predicate), `OptionType`, `NoTimeOrVolatility`.
  Tests: every `BlackScholesTests` entry in *Acceptance* (mpmath references at 60 digits, generated by
  the implementer). - Depends on: none
- [x] 2. LAB10 definition, link and tab A: `Lab10` (ids, constants, `HedgeSteps`, `StepsBetween`,
  `Definition` with `ProgressBound`, presets and Try this), `Lab10Parameters`, `Lab10Tab`,
  `Lab10Measure`, `Lab10Rebalancing`, `Lab10Pricing`. Tests: every `Lab10PricingTests`,
  `Lab10ParametersTests`, and the LAB10 `LabDefinitionTests`, `PresetTests`, `LabLinkFormatTests` and
  `LabLinkParseTests` entries. **One-way door: the link keys.** - Depends on: 1
- [x] 3. Tab B and the composite run: `Lab10MonteCarloTheory`, `Lab10MonteCarloRun` (per-path stream,
  stored normals and terminal prices, Welford prefix arrays, checkpoints), `Lab10MonteCarloSnapshot`,
  `Lab10Run`, `Lab10Snapshot`. Tests: every `Lab10MonteCarloTheoryTests`, `Lab10MonteCarloRunTests`
  (pinned v1 golden values and pooled statistics included) and `Lab10RunTests` entry. **One-way door:
  engine v1 tab B generation.** - Depends on: 2
- [x] 4. Product spec: doc 05's LAB10 section as *Architecture docs at merge*'s doc 05 item. No tests
  (documentation). Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default). `security-reviewer` not selected: the range touches only `Kmg.Lumini.Quant.LabEngine`, its tests and docs. The integrator reviewed every task diff; recorded deviations: `Lab10Parameters.OwnHedgeVolatility` (task 2), one test renamed to RepoLint's four parts (task 3).

## Open questions

Answered:

1. Split, numbering, order? DEC-236 - tech-lead.
2. Tabs? DEC-271 - product-owner; `tab` a View parameter - tech-lead.
3. One definition, `BlackScholes` at the root, implied volatility later? Yes - tech-lead.
4. Title and path? DEC-237 - product-owner.
5. `AppliesWhen(tab)` on tab parameters? No, `LabLink` unchanged (it skips non-applying keys, `LabLink.cs:72`, `:144`) - tech-lead.
6. Fractions in the link, percent on the panel (`ControlSpec.DisplayScale`, Q-044)? Yes - product-owner (DEC-278).
7. Hedge volatility link form? `hvol` then `sigmah` with `AppliesWhen(hvol, [own])` - tech-lead; non-default `sigmah` unwritten under `same` - product-owner (DEC-278).
8. Presets and Try this? *Contracts* - product-owner (DEC-273, DEC-274).
9. Terminal histogram range? *Domain* 4 - product-owner (DEC-275), fallback tech-lead.
10. Greeks at the limits? Undefined, "Needs T > 0 and σ > 0." - product-owner (DEC-276).
11. Tab B stream? One item per path, LAB07's pattern - tech-lead.
12. Convergence band? Around `Expected` - product-owner (DEC-277).
13. Tab A work? One item, `Max` 1 (R5) - tech-lead.
14. Tab C step count? `HedgeSteps`, null bound exactly when the hedge is disabled - tech-lead.
15. Draft review defects? Fixed where marked *tech-lead*.
16. `v = σ√T` underflow at a valid tiny σ? One predicate `v > 0` (*Contracts*) - tech-lead, spec-reviewer (`spec-review`).
17. `ErrorInStandardErrors` at a zero SE? Undefined, `NoSpread` - tech-lead, spec-reviewer (`spec-review`).
18. Histogram below `Ready`? `Lab01Run`'s checkpoints (*Domain* 2) - tech-lead (`spec-review`).
19. `Error` under P? Against `Expected`; the bias shows as DEC-277's two lines; Q-035 labels it "Error vs price" / "Error vs expected under P" - product-owner (`spec-review`).
20. `tab=hedging` before Q-036? R7 - product-owner (ENG-42 fallback), tech-lead (`spec-review`).

Open: none.
