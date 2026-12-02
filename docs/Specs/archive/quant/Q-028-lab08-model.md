# Q-028 - LAB08 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-021: it fixes a public URL format (the LAB08 link keys, ENG-40) and pins engine-versioned
values (LAB08's generation, its Brownian sums, prices and the GBM overlay, ENG-44). Both are one-way
doors once a link has been shared. All of it lives in the zone's engine library.

This is the first of two specs (decided by tech-lead): **Q-028** (this spec) is LAB08 "Bachelier and
Brownian motion" - model, computation and link, no UI; **Q-029** is the LAB08 page. Q-028 merges
only after the Q-029 spec has passed `/spec-review` (DEC-100's rule); LAB08 is listed in the
catalogue, the Labs menu and About only once Q-029 merges (DEC-33). Decision numbers: Q-028
DEC-206..215, Q-029 DEC-216..235; an unused number stays unused.

**The run member pattern** (Q-009, as `Lab06Run` follows it): `Retarget`, `Fill(target, maxItems)`,
`Ready`, `Max`, `IsComplete`, `Update`, `Snapshot(progress)`, `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)`. No shared interface is extracted.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB07 (`Labs/Lab01Distributions/` .. `Labs/Lab07MonteCarlo/`).
LAB08 is defined in `docs/Quant/spec/05-labs-quant-finance.md` (*LAB08 - Bachelier and Brownian
Motion*), and none of it exists:

- **No LAB08 definition.** No path, URL keys, presets or "Try this". Doc 05 names the parameters, the
  stream `("lab08", "z", j)`, the views, the readouts and LAB08-1..4.
- **No Brownian paths.** Nothing draws `M` paths of `K` standard normal increments, keeps the scaled
  sums `W(t_k) = sqrt(T/K) (Z_1 + ... + Z_k)`, prices `S_t = S0 + nu t + sigma_abs W_t` and the GBM
  overlay on the same `W`, or computes at step `k` the moments of `S` and `W` over all paths, the
  share below zero, the distribution of `S_k` or the histogram of every increment so far.
- `ContinuousHistogram` (`ContinuousHistogram.cs:185`) bins a value only by `Add`; a run that stores a
  bin per increment cannot ask for the bin without counting it.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab08BachelierAndBrownianMotion/` (namespace `.Labs`):
  `Lab08.cs`, `Lab08Parameters.cs`, `Lab08Run.cs`, `Lab08Snapshot.cs`, `Lab08Theory.cs`; no new project
  or package. The engine gains `ContinuousHistogram.IndexOf` (internal) and the undefined reason
  `NoGeometricVolatility`.
- Given LAB08's parameters, a seed and a progress `k` (steps), the library returns, within Q-003's
  tolerances (relative 1e-12, or absolute 1e-12 near zero; normals go through `Normal.InverseCdf`, so
  nothing is bit-exact across platforms), and exactly for counts:
  - every path's `W`, `S` and GBM value at every step `0..k`;
  - over all `M` paths at step `k`: mean and sample variance of `W_k` and `S_k`, the count and share
    with `S_k < 0`, the histogram of `S_k`, and the histogram of every increment `Z_i`, `i <= k`;
  - per step `i <= k`: the mean and sample variance of `W_i` over all paths (the running series);
  - the theory at any step. Every value is undefined with a reason wherever it is undefined.
- `Lab08Run` follows the run member pattern with the step as its progress unit, all paths advancing
  together; `Fill` in chunks of any size and `Update` give the same values. A model change (S0,
  sigma_abs, nu, T) computes nothing.
- A LAB08 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab08.Definition`; a bad
  link opens the defaults for what it got wrong and names those keys (ENG-42). No valid link can make
  the run throw or yield NaN.
- Live parameters hold by construction: a model change re-transforms the stored sums (ENG-12, LAB08-4:
  a T change rescales the same paths); M is prefix-stable (ENG-13); a K change reuses the stored draws
  (`B_i`, bin codes and per-step aggregates unchanged), draws only new steps and re-transforms with the
  new scale, so every value equals a new run with the new K (ENG-15, ENG-03); a seed change keeps
  progress (ENG-15); the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB08 section of doc 05 carries the decisions below (a task).
- Nothing is user-visible yet (Q-029). LAB01-LAB07's values do not change; `EngineVersion.Current`
  stays 1.

## Out of scope

- **Everything on the page** (Q-029): the island and prerender, the paths chart with its mean line,
  band and emphasised zero line, the distribution and increments charts, the 200 drawn paths (DS-14),
  the highlighted path 1, the units on sigma_abs and nu (LAB08-3, FIN-02), the cross-fade on a K change
  and the morph on T (LAB08-4's view part), the year, historical note and paper link, the playback
  rate (1x = 12.5 steps/s), all copy (LAB08-1's explanation, captions such as "The GBM overlay needs
  S0 > 0."), catalogue card, menu, About.
- **The work warning display** (ENG-63), the retuning of `Lab08.WorkWarningLevel`, performance and
  memory measurement: Q-029.
- **A compute worker**: not in Q-028 or Q-029 (decided by tech-lead). If Q-029's measurement misses
  beyond DEC-180's accepted residuals after retuning, a separate Tier 2 spec takes up the parked levers.
- **FIN-03's P/Q badge**: LAB08 has one measure (P); whether the page shows a badge is Q-029's.

### Requirements on Q-029

- **R1, work warning and N\*.** `Lab08.WorkWarningLevel` starts at 250 000 steps (`K x M`, the
  defaults). Q-029 measures N\* at x6 by the Q-011 method, adaptively (250 000; then 500 000 on a pass or 100 000 on a
  fail - equivalent to probing all three, the gate being monotone; amended per Q-029, tech-lead): a `paths`
  flick from 1 at t = K, a seed change and a `paths` shrink (it re-folds, *Domain* item 4), each read
  from the last input, 3 repeats; and checks that a `sigma` and a `horizon` drag at the defaults hold
  ENG-61 (no fill, 200 paths x K points redrawn). If N\* < 250 000, product-owner lowers the default M
  first (DEC-56, DEC-151); every curated item is already at or below 100 000 (DEC-206).
- **R2, fill plan.** A step costs `M` items, drawn or re-folded: `FillPolicy` plans with `M` items per
  progress unit. A model change never refills.
- **R3, all paths count.** Every readout and both histograms come from the snapshot, over all `M`
  paths (ENG-41); only the paths chart draws the first 200, reading `Brownian` (packed as the
  unscaled sums; the stage module computes `S` and the GBM twin from the model values, Q-029 DEC-217,
  tech-lead), and the running mean and variance chart reads `BrownianMeanAt` and `BrownianVarianceAt`.
  `Price` and `TryGbmPrice` stay in the engine, tested, for the snapshot's own use and later labs.
- **R4, K is Structure and the progress size.** K is LAB08's first integer Structure parameter that is
  also the progress size: the session's Structure branch cross-fades and clamps the step to the new K
  (ENG-15); `t` stays a step index (DEC-206).
- **R5, GBM at S0 = 0.** When `Theory.GbmVolatility` is undefined the overlay is not drawn and the
  caption explains it; the `gbm` toggle keeps its value (DEC-209).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB08 link
format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

| Type | Shape |
|---|---|
| `Lab08` (static) | `const string Id = "lab08"`; `Slug = "bachelier-and-brownian-motion"`; `StreamName = "z"`; `ProgressUnit = "step"`; `const int WorkWarningLevel = 250_000`; `const double BandZ = 2`; `const int PriceBinCount = 40`; `const int IncrementBinCount = 40`; `const double IncrementRange = 4` (bins on `[-4, 4]`); `static LabDefinition Definition`; ids `InitialPriceId`, `VolatilityId`, `DriftId`, `HorizonId`, `StepsId`, `PathsId`, `GbmId`, `IncrementsId`; choice indexes `Off = 0`, `On = 1` |
| `Lab08Parameters` (`sealed record`) | `InitialPrice` (S0), `Volatility` (sigma_abs), `Drift` (nu), `Horizon` (T), `Steps` (K), `Paths` (M), `bool ShowGbm`, `bool ShowIncrements`; `static From(ParameterValues)` with `Lab06Parameters.From`'s rules, the two view choices read as bools as `Lab02Parameters` reads `band` (tech-lead); `ParameterValues ToValues()` |
| `Lab08Theory` (`sealed record`) | the parameters' model values and `Steps`; `double TimeAt(int k)`; `PriceMeanAt(k)`; `PriceVarianceAt(k)`; `BandHalfWidthAt(k)`; `BrownianVarianceAt(k)` (= `TimeAt(k)`); `NegativeShareAt(k)`; `PriceDensityAt(int k, double x)` (`k` in 1..K, else `ArgumentOutOfRangeException`); `static double IncrementDensity(double z)`; `(double Lower, double Upper) PriceRange`; `Estimate GbmVolatility`; `Estimate GbmDrift`; `static For(Lab08Parameters)` (validates) and internal `Of` |
| `Lab08Run` (`sealed class`, mutable, single owner) | constructor `(Lab08Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= K); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Steps`; `Paths`; `double Brownian(int path, int step)` (W); `double Price(int path, int step)` (S); `bool TryGbmPrice(int path, int step, out double price)`; `Estimate BrownianMeanAt(int step)`; `Estimate BrownianVarianceAt(int step)`; `Snapshot`; `Provisional`; internal `ItemsComputed` |
| `Lab08Snapshot` (`sealed class`) | `Progress`; `Prefix`; `IsProvisional`; `Paths`; `double Time` (`t` at `Prefix`, like every other value; `Progress` is only the requested step); `Estimate BrownianMean`, `BrownianVariance`, `PriceMean`, `PriceVariance`; `int NegativeCount`; `Estimate NegativeShare`; `ContinuousHistogram Prices` (a copy the caller owns); `IReadOnlyList<long> IncrementCounts` (40); `long IncrementsBelow`; `long IncrementsAbove`; `Lab08Theory Theory` |

Paths are 0-based in code (doc 05's path `j + 1`, stream item `j`); steps are 1-based, step 0 is the
start. **Accessors** (`Brownian`, `Price`, `TryGbmPrice`, `BrownianMeanAt`, `BrownianVarianceAt`)
throw `ArgumentOutOfRangeException` for a path outside `0..M-1` or a step outside `0..K`, and
`InvalidOperationException` for a step above `Ready`; all are O(1). `Brownian`, `Price` and
`TryGbmPrice` allocate nothing; `BrownianMeanAt` and `BrownianVarianceAt` allocate one `Estimate` when
defined (the undefined ones are shared static instances, as `Lab06Run.cs:29-30`; tech-lead). `TryGbmPrice` returns
`false` (price 0) when `Theory.GbmVolatility` is undefined or the point is not finite; it never
allocates, so the page can call it per grid point (`Estimate` is a class). `BrownianMeanAt(0)` and
`BrownianVarianceAt(0)` are undefined with `NeedsAtLeastObservations(1)`; `BrownianVarianceAt(i)` at
`M = 1` with `NeedsAtLeastObservations(2)`.

**Progress contract** - Q-021's, with LAB08's names: the progress unit is the step across all paths;
`Ready = min(K, min over j < M of _valid[j], _aggregated)`; `Fill(target, maxItems)` raises `Ready`
towards `min(target, Max)` in step order, a step costing `M` items (each path drawn or re-folded),
stopping after the last step whose cost fits and computing nothing for one that does not; a negative
argument throws. `Retarget` computes nothing, is O(M) and changes nothing when it throws. `Unfilled`
allocates no path buffer. `Update` is `Retarget` then `Fill(Max, int.MaxValue)`; the constructor
leaves the run complete. `Snapshot(k)` requires `k` in `0..K` and `k <= Ready`; `Provisional(k)` is
the snapshot at `min(k, Ready)` with `Progress = k`. A snapshot is O(M + bins), returns fresh objects,
and depends only on the parameters, the seed and the prefix.

### LAB08 definition

Title "Bachelier and Brownian motion", path `/labs/bachelier-and-brownian-motion` (DEC-206). Progress
unit `step`; the size parameter for progress is `steps`. Parameters in this order:

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `s0` | `s0` | Real | Model | 0 .. 200 | 100 |
| `sigma` | `sigma` | Real | Model | 0.5 .. 50 | 20 |
| `nu` | `nu` | Real | Model | -50 .. 50 | 0 |
| `horizon` | `horizon` | Real | Model | 0.1 .. 5 | 1 |
| `steps` | `steps` | Integer | Structure | 10 .. 1 000 | 250 |
| `paths` | `paths` | Integer | Size | 1 .. 5 000 | 1 000 |
| `gbm` | `gbm` | Choice (`off`, `on`) | View | | `off` |
| `incr` | `incr` | Choice (`off`, `on`) | View | | `off` |

- Every parameter always applies; no constraint; no product limit (`1 000 x 5 000` is the 5 M
  ceiling). `v`, `s`, `t` follow DEC-29; `t` is in `0..K`. Default seed `3f9a01c2` (DEC-21).
- 200 paths are drawn and path 1 (code 0) is highlighted, not a parameter (DEC-206; the page's).

**Presets** (DEC-211; each sets all four model values and keeps sizes, view keys, seed and progress):
`standard` (s0 100, sigma 20, nu 0, horizon 1), `drift-up` (nu 20, else standard), `drift-down`
(nu -20, else standard), `near-zero` (s0 20, else standard).

**Try this** (DEC-212; each sets only the listed values, keeps the seed, ends at progress *End*; every
`K x M <= 100 000`), in this order:

| Id | Sets | K x M |
|---|---|---|
| `try-one-path` | s0 100, sigma 20, nu 0, horizon 1, steps 250, paths 1 | 250 |
| `try-scaling` | s0 100, sigma 20, nu 0, horizon 4, steps 250, paths 400 | 100 000 |
| `try-negative-prices` | s0 20, sigma 20, nu 0, horizon 5, steps 250, paths 400 | 100 000 |
| `try-gbm-agrees` | gbm on, s0 100, sigma 5, nu 0, horizon 0.25, steps 250, paths 400 | 100 000 |
| `try-gbm-diverges` | gbm on, s0 40, sigma 20, nu 0, horizon 5, steps 250, paths 400 | 100 000 |
| `try-increments` | incr on, s0 100, sigma 20, nu 0, horizon 1, steps 250, paths 400 | 100 000 |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB08 generation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB08 generation

1. **Base normals.** Step `i` (1-based) of path `j` (0-based) uses the `i`-th `NextNormal()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab08", "z"), (ulong)j))`. No model
   parameter and not K enter the draws, so the draws are prefix-stable in K and M.
2. **Sums and transform.** `B_0 = 0`, `B_i = B_(i-1) + Z_i` in `double`, sequentially.
   `scale = Math.Sqrt(T / K)`; `t_k = k * T / K` (left to right); `W = scale * B_k`;
   `S = S0 + nu * t_k + sigma_abs * W`. No value is clipped or floored (LAB08-1).
3. **GBM overlay** (DEC-208, DEC-209; decided by tech-lead): `sigma_g = sigma_abs / S0`,
   `a = sigma_g * sigma_g`, `mu = nu / S0`. The overlay is undefined for the whole state, with the new
   reason `NoGeometricVolatility`, when `S0 == 0` or `a` is not finite (a link like `s0=1e-310`).
   Otherwise a point is `S0 * Math.Exp((mu - 0.5 * a) * t_k + sigma_g * W)`; at `k = 0` it is `S0`
   exactly; a point that is not finite is undefined (`TryGbmPrice` false). With `a` finite no
   `inf - inf` can arise, so no point is NaN. `GbmVolatility` = `sigma_g`, `GbmDrift` = `mu`, both
   undefined with the same reason.
4. **Buffers and aggregates** (decided by tech-lead). Per path: `double[] _brownian` (entry `i - 1` =
   `B_i`), `byte[] _increments` (entry `i - 1` = `Z_i`'s bin code: 0 below, 1..40 bin `b - 1`, 41
   above, from `IndexOf` on a fixed `ContinuousHistogram(-4, 4, 40)`, DEC-210), the generator kept by
   ref and `_valid[j]`; no Z, W or S buffer. A buffer grows to exactly the K needed and never shrinks;
   the worst retained total is 5 000 x 1 000 steps at 9 B, 45 MB, within ENG-65. Per step `i`
   (1..1 000): `_meanB[i]`, `_m2B[i]` folded over paths `0..M-1` in path order with
   `RunningStatistics`' update order (ENG-50, Welford), and `_incrementCounts`, a flat
   `(1 000 + 1) x 42` array of counts cumulative over steps `1..i` (row `i` = row `i - 1` plus step
   `i`'s codes). `_aggregated` counts the folded steps; `Fill` folds step `i` only after every current
   path holds step `i`, in step order.
5. **Fill.** For each current path from its valid count up to the target step: draw `Z_i`, store
   `B_i` and its bin code; then fold the newly complete steps. `ItemsComputed` counts `M` per step
   drawn or re-folded.
6. **Snapshot** at `k = Prefix` over the current `M` paths:
   - `BrownianMean = scale * meanB_k`; `BrownianVariance = (scale * scale) * (m2B_k / (M - 1))`;
     `PriceMean = S0 + nu * t_k + sigma_abs * BrownianMean`; `PriceVariance = (sigma_abs * sigma_abs)
     * BrownianVariance`;
   - `NegativeCount` the paths with `S_k < 0` (strict), `S_k` computed as item 2;
     `NegativeShare = NegativeCount / M`;
   - `Prices`: a `ContinuousHistogram(PriceRange.Lower, PriceRange.Upper, 40)` with one `Add` per path
     (DEC-210: the range is the run's band envelope, so it contains S0 and moves only with model
     parameters, never with progress; at `k = 0` every path falls in S0's bin);
   - `IncrementCounts`, `IncrementsBelow`, `IncrementsAbove`: row `k` of `_incrementCounts`; all 0 at
     `k = 0`; counts plus below and above total `k * M`;
   - at `k = 0` (DEC-207) every mean, variance and share is undefined with
     `NeedsAtLeastObservations(1)`; for `k >= 1` and `M = 1` both variances are undefined with
     `NeedsAtLeastObservations(2)`. The theory is always defined.
7. **Theory** (`Lab08Theory`, `k` in `0..Steps`, `ArgumentOutOfRangeException` outside):
   `TimeAt(k) = k * T / K`; `PriceMeanAt = S0 + nu * t`; `PriceVarianceAt = sigma_abs * sigma_abs * t`;
   `BandHalfWidthAt = BandZ * sigma_abs * Math.Sqrt(t)`; `BrownianVarianceAt = t`;
   `NegativeShareAt(k) = Normal.Cdf(-(S0 + nu * t) / (sigma_abs * Math.Sqrt(t)))`, and 0 at `k = 0`
   (`S0 >= 0`); `PriceDensityAt(k, x)` the density of `N(PriceMeanAt(k), PriceVarianceAt(k))`, `k` in
   `1..K`; `IncrementDensity(z)` the standard normal density; `PriceRange` is the envelope over
   `t` in `[0, T]` of `S0 + nu t -+ a sqrt(t)`, `a = q * sigma_abs`, `q = -Normal.InverseCdf(0.001)`
   (ENG-52, `NormalDistribution`'s quantile; DEC-210 amended at review), in closed form with
   `t* = a * a / (4 * nu * nu)`: upper `S0 + nu * T + a * Math.Sqrt(T)` when `nu >= 0` or `t* >= T`, else
   `S0 + a * a / (4 * -nu)`; lower `S0 + nu * T - a * Math.Sqrt(T)` when `nu <= 0` or `t* >= T`, else
   `S0 - a * a / (4 * nu)`; at `nu = 0` it is ENG-52's range of the horizon's distribution.
   `For(parameters)` needs no run and equals a snapshot's `Theory` member by member, the `Estimate`s
   compared by `IsDefined`, `Value` and `Reason` (`Estimate` has no value equality; Lab02's precedent).
8. **Updates** through `Retarget` (decided by tech-lead):

   | Change | What it does |
   |---|---|
   | model (S0, sigma_abs, nu, T) or view | nothing; `Ready` unchanged |
   | seed | new base key; every retained path reseeded, `_valid` 0; `_aggregated` 0 |
   | K grown or shrunk | nothing; paths continue their streams; aggregates kept (indexed by step); values re-transform with the new scale (ENG-15) |
   | M grown or shrunk | new generators for new paths (`_valid` 0); paths at or above M kept for a regrow; `_aggregated` 0 |

   `Ready` is always the formula of the progress contract. After any sequence of updates the run gives
   the same values as a new run with the final inputs.

`ContinuousHistogram.IndexOf(double x)` (internal): -1 below, `0..n-1` a bin, `n` above, through the
existing private `BinOf`, so DEC-22's edge rule holds by construction; it counts nothing; NaN throws
`ArgumentOutOfRangeException`, as `Add` does; `Add` is unchanged.

## Acceptance

Tolerances (decided by tech-lead): doubles (`B`, `W`, `S`, GBM, means, variances, theory) at relative
1e-12 or absolute 1e-12 near zero; `B` at absolute 1e-11 where `|B| < 1` (a sum of up to 1 000
normals; the test says so); `Normal.Cdf` values at relative 1e-12 against mpmath at 60 digits; counts
exact, after a golden-margin assert (no `Z` within 1e-9 relative of an increment edge, no `S_k` within
1e-9 of a price edge or of 0, `08-Testing-Strategy.md`).

- **Golden values** from this implementation, seed `3f9a01c2`, at explicit (K 250, M 1 000), the
  defaults today, and not re-pinned if Q-029 lowers the default M and at (s0 10, sigma
  20, nu 5, horizon 1, K 50, M 20): `Brownian` and `Price` for paths 0, 1, M - 1 at steps 1, 2, K/2,
  K; `TryGbmPrice` at the same points (gbm values with s0 100); every snapshot value at progress 1, 2,
  K/2 and K, with every `Prices` and increment count.
- **Statistical tests** (3.8; shared `Lazy` pools, as Lab06RunTests; decided by tech-lead at review).
  LAB08-2 at the defaults, pooled over seeds 0..3 (1 M draws): the mean of `S_K` within 4 SE of 100 and
  the sample variance within 4 SE of 400. The share and the increment bins on a second pool, s0 10,
  sigma 20, nu 5, horizon 1, K 100, M 500, seeds 0..9 (500 000 draws), because at the defaults
  `Phi(-5)` is about 3e-7 and the share test has no power: the pooled mean of `S_K` within 4 SE of 15,
  the pooled variance within 4 SE of 400, the share with `S_K < 0` within 4 binomial SE of
  `Phi(-0.75)`, each of the 42 increment cells within 4 binomial SE of its `Normal.Cdf` difference.
  Every variance test uses `Var(s^2) = 2 (sigma_abs^2 T)^2 / (N - 1)` with `N` the pooled count (exact
  for normal `S_K`).
- **Test sizes** (08): every test at most 1 M items and well under a second; sequence, chunk and
  retarget tests at `K <= 100`, `M <= 50`; the all-paths test at M 400 (above 200 drawn), K 20.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

ContinuousHistogramTests
- IndexOf_EdgesAndOutside_MatchAdd                                (-1, inner edge to upper bin, upper to last, n above)
- IndexOf_NaN_Throws

Lab08TheoryTests
- TimeAt_IsKTimesHorizonOverSteps
- PriceMeanAt_IsInitialPricePlusDriftTimesTime
- PriceVarianceAt_IsSigmaSquaredTimesTime
- BandHalfWidthAt_IsTwoSigmaRootTime
- BrownianVarianceAt_IsTime
- NegativeShareAt_ReferenceValues                                 (mpmath: defaults at K, s0 0 -> 0.5, s0 20 horizon 5)
- NegativeShareAt_StepZero_IsZero                                 (s0 0 included)
- PriceDensityAt_IsNormalDensity
- PriceDensityAt_StepZero_Throws
- IncrementDensity_IsStandardNormalDensity
- PriceRange_ZeroDrift_IsHorizonQuantilesAndIndependentOfSteps
- PriceRange_StrongDrift_ContainsInitialPrice                     (nu 5 sigma 0.5 T 1; nu 50 sigma 0.5 T 5)
- PriceRange_InteriorExtremum_IsTheEnvelopeMaximumOrMinimum       (nu -5 sigma 1 T 5 and nu -50 sigma 50 T 5 upper; mirrored lower; nu -0.5 sigma 1 T 5 has t* = 9.55 >= T, the end branch)
- PriceRange_ContainsEveryStepsBand
- GbmVolatilityAndDrift_AreSigmaAndNuOverInitialPrice
- GbmVolatilityAndDrift_InitialPriceZeroOrSubnormal_AreUndefinedWithReason
- AtStep_KOutsideZeroToSteps_Throws
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests
- Defaults_Lab08_AreTheTableDefaults
- Lab08_DefinitionInvariants_Hold
- Lab08_SlugKeysAndClasses_AreTheDecidedValues                   (steps Structure, paths Size, gbm and incr View)
- Lab08_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab08_NoCuratedItem_IsAboveOneHundredThousand
- Lab08_HasNoProductLimit

PresetTests
- ApplyTo_EveryLab08Preset_SetsTheFourModelValuesOnly
- ApplyTo_EveryLab08PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                                 (Links/)
- Format_Lab08Defaults_IsVersionAndSeedOnly
- Format_Lab08EveryKey_WritesThem

LabLinkParseTests                                                  (Links/)
- Parse_Lab08FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab08RealCorners_RoundTripExactly                         (s0 0, 200; nu -50; horizon 0.1)
- Parse_Lab08OutOfRange_FallsBackAndNamesKey                       (s0=-1, sigma=0.1, steps=5, gbm=maybe)

Lab08ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- ToValues_From_RoundTrips

Lab08RunTests
- Brownian_PathJ_IsScaledSumOfTheLab08ZStreamJInOrder
- Brownian_StepZero_IsZero
- Price_IsInitialPricePlusDriftTimePlusSigmaW
- Price_NeverClipped_GoesNegative                                  (LAB08-1: s0 0)
- TryGbmPrice_IsGeometricWithDriftOnTheSameW                      (DEC-208)
- TryGbmPrice_AtStepZero_IsInitialPrice
- TryGbmPrice_InitialPriceZero_IsFalse
- TryGbmPrice_SubnormalInitialPrice_IsFalseNotNaN                  (s0 1e-310, 1e-200)
- TryGbmPrice_TinyInitialPrice_IsFiniteOrFalse                    (s0 1e-150)
- Accessors_OutOfRangeOrBeyondReady_Throw
- BrownianPriceAndTryGbmPrice_DoNotAllocate                       (GC.GetAllocatedBytesForCurrentThread around a loop)
- BrownianMeanAndVarianceAt_AreWelfordOverAllPathsScaled
- BrownianMeanAndVarianceAt_StepZeroOrOnePath_AreUndefined
- Snapshot_MomentsOfWAndS_FollowTheStatedFormulas
- Snapshot_StatisticsUseAllPaths_NotTheFirst200                   (M 400)
- Snapshot_NegativeShare_IsStrictlyBelowZeroOverAllPaths
- Snapshot_AtZero_EveryEstimateNeedsOneStepAndPricesHoldS0
- Snapshot_OnePath_VariancesNeedTwo
- Snapshot_Prices_UseTheHorizonRangeAtEveryStep
- Snapshot_IncrementCounts_AreEveryZUpToKOverAllPaths             (against a reference from the stream; total k x M)
- Snapshot_IncrementCounts_EdgeValueGoesToUpperBin
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_SmallDriftRun_MatchesPinnedV1GoldenValues
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot        (ENG-02, ENG-03)
- Provisional_AtOrBelowReady_EqualsSnapshot
- Provisional_AboveReady_TakesValuesAtReady
- Provisional_OutsideZeroToMax_Throws
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_InChunksOfAnySize_EqualsUpdate
- Fill_NegativeArguments_Throw
- Fill_MaxItemsBelowOneStepCost_ComputesNothing
- Constructor_LeavesRunComplete
- Unfilled_ReadyIsZeroAndComputesNothing
- Unfilled_ThenFill_EqualsUpdate
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_ModelOrViewChange_ComputesNothingAndKeepsReady         (LAB08-4: a T change rescales the same B)
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_StepsGrown_KeepsReadyAndAggregates
- Retarget_StepsShrunk_ReadyIsMinOfReadyAndK
- Retarget_PathsGrownOrShrunk_ResetsAggregatesAndRefoldEqualsNewRun
- Retarget_DuringPartialFill_SupersedesOldInputs
- Update_StepsGrown_KeepsStoredSumsAndDrawsOnlyNewSteps          (ItemsComputed = new steps x M; every value equals a new run, ENG-15)
- Update_StepsShrunkThenGrown_DrawsOnlyNewSteps
- Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots         (ENG-13)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs        (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined
- Snapshot_DefaultsPooledMeanAndVarianceWithinFourStandardErrors    (LAB08-2)
- Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors
- Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors
- Snapshot_PooledNegativeShareWithinFourBinomialStandardErrors
- Snapshot_PooledIncrementBinsWithinFourBinomialStandardErrors
```

`Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined` runs one run per `(K, M)` in
(10, 1), (1 000, 1), (10, 5 000) and (1 000, 50), retargeted through all 16 model corners (s0 0 and
200, sigma 0.5 and 50, nu -50 and 50, horizon 0.1 and 5) and once through s0 1e-310; every value finite
or undefined with a reason, never NaN. LAB08-1's explanation and LAB08-3 are Q-029's acceptance. LAB01-LAB07's tests keep passing.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: LAB08's generation (one normal stream item per path,
  the double Brownian sums and byte increment codes, the per-step Welford and cumulative increment
  aggregates, a model change computing nothing, an M change re-folding, the GBM overlay's undefined
  rule); `Labs/Lab08BachelierAndBrownianMotion/` in the lab folder list; `ContinuousHistogram.IndexOf`.
- `08-Testing-Strategy.md`: a "LAB08 golden runs and Brownian statistics" bullet (goldens at 1e-12
  with the golden margin, the pooled mean, variance, share and per-bin tests).
- Product spec (a task): doc 05's LAB08 section gains the path and prerequisites, a *URL keys* table,
  the GBM formula with drift (DEC-208), the S0 = 0 rule (DEC-209), "Distribution of S_t" at the
  current step with the band-envelope range (DEC-207, DEC-210), the increments bins, presets and Try this.

## Plan

Engine only, inside out, as Q-021: the LAB08 definition, link and theory first, then the run with
its snapshot and the histogram member it needs, then the pinned values and statistical tests; the
product spec text in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order.

- **One-way doors**: the LAB08 link keys (task 1); engine v1 LAB08 generation (task 2), pinned by the
  golden tests (task 3).
- **Order constraint.** This spec's PR merges only after the Q-029 spec has passed `/spec-review`
  (DEC-100's rule). Code starts now (the user asked on 2026-10-20 to run Q-028 and Q-029 end to end).
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `Links/LabLinkFormatTests.cs`,
  `Links/LabLinkParseTests.cs` gain LAB08 methods in task 1 only; `ContinuousHistogram.cs`,
  `ContinuousHistogramTests.cs` and `UndefinedReason.cs` change in tasks 2 and 1 respectively;
  `Lab08RunTests.cs` in tasks 2 and 3 (3 adds tests only); `Lab08TheoryTests.cs` in tasks 1 and 2 (2
  adds `For_EqualsSnapshotTheory` only); doc 05 in task 4 only. No existing production behaviour
  changes.
- **Test sizes**: every task's tests follow *Acceptance*'s size rule; a task runs only
  `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the solution build and tests
  once before its commit.

## Tasks

Waves: Wave 1: 1, 4 - Wave 2: 2 - Wave 3: 3.

- [x] 1. LAB08 definition, link and theory: `Lab08` (ids, slug, stream, level, constants, `Definition`
  with presets and Try this), `Lab08Parameters` (bool views as `Lab02Parameters`), `Lab08Theory` with
  `For`/`Of`, `PriceRange` envelope, GBM volatility and drift, and the reason `NoGeometricVolatility`.
  Tests: `Defaults_Lab08_AreTheTableDefaults`, `Lab08_DefinitionInvariants_Hold`, `Lab08_SlugKeysAndClasses_AreTheDecidedValues`, `Lab08_PresetsAndTryThis_HaveTheDecidedIdsAndValues`, `Lab08_NoCuratedItem_IsAboveOneHundredThousand`, `Lab08_HasNoProductLimit`, `ApplyTo_EveryLab08Preset_SetsTheFourModelValuesOnly`, `ApplyTo_EveryLab08PresetAndTryThis_FromAnyPresetState_IsValid`, `Format_Lab08Defaults_IsVersionAndSeedOnly`, `Format_Lab08EveryKey_WritesThem`, `Parse_Lab08FormattedLink_RoundTripsWithNoRejectedKey`, `Parse_Lab08RealCorners_RoundTripExactly`, `Parse_Lab08OutOfRange_FallsBackAndNamesKey`, `From_Defaults_IsTheTypedDefaults`, `From_InvalidValues_Throws`, `ToValues_From_RoundTrips`, and every `Lab08TheoryTests` name except `For_EqualsSnapshotTheory`. **One-way door: the link keys.** - Depends on: none
- [x] 2. `Lab08Run` with `Lab08Snapshot` and `ContinuousHistogram.IndexOf`: per-path generators, the
  `double` Brownian and `byte` increment-code buffers with `_valid`, the per-step Welford and cumulative
  increment aggregates with `_aggregated`, `Retarget`/`Fill`/`Ready`/`Unfilled`/`Update` with the
  update table, the accessors (`Brownian`, `Price`, `TryGbmPrice`, `BrownianMeanAt`,
  `BrownianVarianceAt`), `Snapshot` and `Provisional`. Tests: `IndexOf_EdgesAndOutside_MatchAdd`, `IndexOf_NaN_Throws`, `For_EqualsSnapshotTheory`, and every `Lab08RunTests` name in *Acceptance* except `Snapshot_Defaults_MatchesPinnedV1GoldenValues`, `Snapshot_SmallDriftRun_MatchesPinnedV1GoldenValues` and the five `Pooled` tests. **One-way door: engine v1 LAB08 generation.** - Depends on: 1
- [x] 3. Pinned v1 golden values (with the golden-margin asserts) and the statistical tests (shared
  lazy pools: defaults over seeds 0..3, drift pool over seeds 0..9). Tests: `Snapshot_Defaults_MatchesPinnedV1GoldenValues`, `Snapshot_SmallDriftRun_MatchesPinnedV1GoldenValues`, `Snapshot_DefaultsPooledMeanAndVarianceWithinFourStandardErrors`, `Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors`, `Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors`, `Snapshot_PooledNegativeShareWithinFourBinomialStandardErrors`, `Snapshot_PooledIncrementBinsWithinFourBinomialStandardErrors`. **One-way door: the pinned values.** Mechanical: yes. - Depends on: 2
- [x] 4. Product spec: doc 05's LAB08 section gains the path and prerequisites (DEC-206), a *URL keys*
  table, the GBM formula with drift (DEC-208) and the S0 = 0 rule (DEC-209), "Distribution of S_t" at
  the current step with the band-envelope range and the increments bins (DEC-207, DEC-210), the
  readouts and the k = 0 rule, presets and Try this (DEC-211, DEC-212). No tests (documentation).
  Mechanical: yes. - Depends on: none

## Review

Round 1, 2026-10-20, range `adea570f..8426569f`: `code-reviewer` only (the change touches
`Kmg.Lumini.Quant.LabEngine` and docs; no Api, BFF, Infrastructure, BuildingBlocks, auth or frontend,
so no security, UI or UX reviewer). Verdict PASS, no findings.

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| MA-1 | main agent (diff review of task 3) | minor | `Lab08RunTests.cs:14-18` | `Small =Defaults` and its size-rule comment displaced above `PinnedDefaults` | fixed, `fix(quant): review round 1, MA-1` |

No blocker or major was fixed, so there is no round 2; MA-1's fix was verified from its diff.

## Open questions

Answered:

1. **Spec split, numbering, ranges, merge order, folder** - Q-028 model and Q-029 page; DEC-206..215
   and DEC-216..235; Q-028 merges after Q-029's spec review; folder
   `Lab08BachelierAndBrownianMotion`; engine version stays 1. Decided by tech-lead.
2. **Title, path, keys, classes, view keys, drawn paths, work level, curated sizes** - default proposed
   by product-owner (DEC-206): keys `s0`, `sigma`, `nu`, `horizon`, `steps` (Structure), `paths`,
   `gbm`, `incr`; initial level 250 000 (tech-lead), curated items at or below 100 000 (DEC-53's floor,
   so no retuning after N\*).
3. **Readouts at the current step; k = 0 undefined** - decided by product-owner (DEC-207), DEC-48's and
   DEC-134's rule; the doc's "S_T" is the value at End.
4. **GBM drift mu = nu / S0** - default proposed by product-owner (DEC-208): with the doc's driftless
   formula any nu separates the means at once, against the overlay's stated purpose; equal to doc 05's
   formula at nu = 0.
5. **GBM at S0 = 0** - decided by product-owner (DEC-209): S0 keeps [0, 200]; the overlay is undefined
   with a reason and the page explains it. Reason `NoGeometricVolatility` and the non-finite rule
   decided by tech-lead (IEEE overflow analysis).
6. **Histogram ranges and bins** - default proposed by product-owner (DEC-210): prices 40 bins on the
   ENG-52 envelope of the run's band (the fan-out stays visible; amended at review after spec-reviewer SR-1:
   the horizon-only range left S0 outside under strong drift, against DS-19); increments LAB03's 40 x 0.2 on [-4, 4].
   Tech-lead had proposed the increment bins on +-Phi^-1(0.999); the product decision wins and changes
   only the fixed histogram the bin codes come from.
7. **Presets and Try this** - default proposed by product-owner (DEC-211, DEC-212).
8. **Storage, aggregates, Ready, accessors, operation order, tolerances, statistical tests, no
   worker** - decided by tech-lead (Lab06Run's precedent; ENG-50; Q-021's pooled tests).
9. **`TryGbmPrice` instead of an `Estimate`-returning accessor** - main agent: `Estimate` is a class
   (`Estimate.cs:8`), and the paths chart reads up to 200 x 1 000 points per frame.

10. **Spec review, 2026-10-20 (spec-reviewer, tech-lead), applied.** SR-1 price range (above, product-owner);
    SR-2/D4 LAB08-2 tested at the defaults (4 seeds, 1 M draws), share and bins on the drift pool;
    SR-3 `IndexOf` NaN throws; SR-4 allocation test; SR-5 `GbmDrift` named in its test; D1 a K change is
    ENG-15 (re-transform), ENG-13 for M only; D2 the `Estimate` accessors allocate; D3 the variance SE uses
    the pooled N; D5 member-wise theory equality; N1 `Time` at `Prefix`; N2 `Lab02Parameters`' bool
    views; N3 `PriceDensityAt` exception, all 16 corners plus s0 1e-310. All decided by tech-lead except
    SR-1.

Open: none.
