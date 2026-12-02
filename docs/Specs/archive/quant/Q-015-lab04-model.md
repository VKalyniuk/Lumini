# Q-015 - LAB04 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-005, Q-010 and Q-013: it fixes a public URL format (the LAB04 link keys, ENG-40), adds
a special function every later lab may use (the Student t distribution), and pins engine-versioned
values (LAB04's generation, its intervals and cover flags, ENG-44). Those are one-way doors once a
link has been shared. All of it lives in the zone's engine library.

This is the first spec of LAB04, "Estimation and confidence intervals", by the LAB03 precedent
(DEC-58): **Q-015** (this spec) is the engine - model, computation and link, no UI; **Q-017** is the
LAB04 page. Q-016 ("Discrete change first frame", Quant.Web only) runs in parallel with this spec;
Q-017's code starts only after both Q-015 and Q-016 have merged. Q-015 merges only after the Q-017
spec has passed `/spec-review`; LAB04 is listed in the catalogue, the Labs menu and About only once
Q-017 merges (DEC-33). Lab session extraction is not one of the three; Q-017 decides it once LAB04's
session shape is known - DEC-74 (product-owner; numbering, order and ranges by tech-lead).

**Decision numbers.** Q-015 and Q-016 run on parallel branches, and both add rows to
`docs/Quant/spec/07-decisions.md`. This spec uses DEC-74..DEC-80; Q-016 DEC-81..DEC-85; Q-017 from
DEC-86. A number a spec does not use stays unused (decided by tech-lead).

**The run member pattern** (Q-009, as `Lab03Run` follows it): `Retarget`, `Fill(target,
maxItems)`, `Ready`, `Max`, `IsComplete`, `Update` (= `Retarget` then `Fill(Max,
int.MaxValue)`), `Snapshot(progress)` (requires `progress <= Ready`), `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)`. No shared interface is extracted.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01, LAB02 and LAB03 (`Labs/Lab01/` .. `Labs/Lab03/`). LAB04 is
defined in `docs/Quant/spec/04-labs-probability-statistics.md` (*LAB04 - Estimation and Confidence
Intervals*), and none of it exists:

- **No LAB04 definition.** No path, URL keys, presets or "Try this"; doc 04 names only parameters,
  views, readouts and acceptance criteria.
- **No Student t distribution.** The t interval needs `t_{1-alpha/2, n-1}` for 1 to 199 degrees of
  freedom, and the naive z method's theoretical coverage needs the t CDF,
  `2 F_{t,n-1}(z_{1-alpha/2}) - 1`. The engine has `Normal.InverseCdf` (AS241) and `LogFactorial`,
  and no t distribution or gamma function. Doc 03 3.6 sets the t quantile's tolerance at relative
  1e-10.
- **No replicate intervals.** Replicate `r` draws `n` normal observations; nothing computes its mean
  and sample standard deviation, the interval `xbar_r +- q s_r / sqrt(n)`, whether it covers mu, or
  the running coverage, mean width and the running averages of `s^2_(n-1)` and `s^2_n` (Part A).
- **No `c4(n)`.** The expected width `2 q sigma c4(n) / sqrt(n)` needs
  `c4(n) = sqrt(2 / (n - 1)) Gamma(n / 2) / Gamma((n - 1) / 2)`.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `StudentT` (CDF and inverse CDF for integer degrees of
  freedom) and `Labs/Lab04/` (namespace `.Labs`), behind the existing banned-API analyzer, with no
  new project and no new package.
- Given LAB04's parameters, a seed and a progress `p` (replicates), the library returns, within the
  Q-003 tolerances (integer-derived values bit-exact; relative 1e-12, or absolute 1e-12 near zero,
  through libm; the t quantile within relative 1e-10 of reference values):
  - every replicate's interval, its cover flag, and the last 100 intervals up to `p`;
  - the coverage (covered / completed, both counts), the mean interval width, and the averages of
    `s^2_(n-1)` and `s^2_n` over the first `p` replicates, and each of them at any `k <= p`;
  - the theory: the quantile `q`, the theoretical coverage, `E[width]`, `sigma^2` and
    `(n - 1) sigma^2 / n`.

  Every value is undefined with a reason wherever it is undefined.
- `Lab04Run` follows the run member pattern with the replicate as its progress unit; `Fill` in
  chunks of any size and `Update` give the same values.
- A LAB04 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab04.Definition`. A
  bad link opens the defaults for what it got wrong and names those keys (ENG-42). No valid link can
  make the run throw.
- Live parameters hold by construction:
  - a mu or sigma change rebuilds nothing and changes no cover flag: the procedure is pivotal, and
    the engine computes it in standard form (*Domain*, item 3);
  - a confidence or method change computes no observation and recounts the cover flags of the
    completed replicates;
  - `n` and `R` are prefix-stable: changing `n` keeps `R` and the first `min(n_old, n_new)`
    observations of every replicate (ENG-13); changing `R` keeps every remaining replicate;
  - a seed change keeps progress (ENG-15);
  - the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB04 section of doc 04 carries the path, URL keys, preset ids, Try-this sets and the rules
  decided below (a task).
- Nothing is user-visible yet: no page and no reference from Quant.Web (Q-017).
- LAB01's, LAB02's and LAB03's generated values do not change, their runs are untouched, and
  `EngineVersion.Current` stays 1.

## Out of scope

- **Everything on the page** (Q-017): the island and prerender, the interval stack, the running
  coverage chart and its band (`c +- 1.96 sqrt(c (1 - c) / r)`, computed by the page from
  `Lab04Theory.Coverage`, DEC-78), the estimator-bias chart, the panel, readouts and their
  formatting and wording (including "needs 1 replicate"), the playback rate (1x = 10 replicates/s),
  copy (LAB04-3's and LAB04-4's explanations, preset and Try-this texts), catalogue card, Labs menu,
  About, the home's featured labs, and the decision on lab session extraction.
- **The work warning display** (ENG-63) and the retuning of `Lab04.WorkWarningLevel` from a
  measurement: Q-017 (see *Requirements on Q-017*).
- **Performance and memory measurement**: Q-017.
- **A confidence interval for the variance** (LAB04-4): not offered. The averages of `s^2` are
  estimator-bias readouts, not an interval.
- **`Normal.Cdf`**: not added; the naive coverage needs only `StudentT.Cdf` at `z_{1-alpha/2}`.
- **A shared t-quantile cache or LAB05's tests**: LAB05 reuses `StudentT` when it is specified.

### Requirements on Q-017

- **R1, work warning and N\*.** `Lab04.WorkWarningLevel` starts at 400 000 draws (`n * R`), the
  largest value the ranges allow, so the notice is never shown until measured. Q-017 measures N\*
  at x6 by the Q-011 method over {100 000, 200 000, 400 000} (an `n` drag release and a `reps` drag
  release, 3 repeats) and retunes the level to the largest passing value; if it ends below 100 000,
  product-owner lowers `try-large-n`'s `reps`, not its `n` (DEC-56's rule, DEC-75).
- **R2, fill plan.** A replicate costs up to `n + 1` items (*Domain*, item 6): Q-017's `FillPolicy`
  plan uses `n + 1` items per progress unit. A confidence, method, mu or sigma drag fills nothing.
- **R3, series.** The running coverage and the bias charts read `Lab04Run.RunningCoverage(k)`,
  `RunningUnbiasedVariance(k)` and `RunningBiasedVariance(k)` (as `Lab02ChartModel` reads
  `Lab02Run.RunningMean`); the interval stack reads the snapshot's `RecentIntervals`.
- **R4, cover flag.** The page colours an interval and draws its "miss" marker from
  `Lab04Interval.Covered` only, never from comparing `Lower`/`Upper` with mu.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB04
link format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### Student t (`StudentT.cs`, next to `Normal.cs`)

`public static class StudentT` (decided by tech-lead):

- `public const int MaxDegreesOfFreedom = 1_000`.
- `public static double Cdf(double t, int degreesOfFreedom)`: `F_{t,df}(t)`. `df` outside
  `1..MaxDegreesOfFreedom` throws `ArgumentOutOfRangeException`; a NaN `t` throws
  `ArgumentOutOfRangeException`; `t` = +infinity gives 1 and -infinity 0; a huge finite `|t|`
  (e.g. 1e200) gives 1 or 0 to within its tail, never 0.5.
- `public static double InverseCdf(double p, int degreesOfFreedom)`: the `t` with `Cdf(t, df) = p`;
  exactly 0 for `p` = 0.5. `df` outside `1..MaxDegreesOfFreedom` throws; `p` outside the open
  interval (0, 1), or NaN, throws `ArgumentOutOfRangeException`, as `Normal.InverseCdf`.
- `internal static double GammaHalfRatio(int k)`: `Gamma(k / 2) / Gamma((k - 1) / 2)` for `k >= 2`
  (item 2), used by the density and by `Lab04Theory.C4Of`; it lives here because the root namespace
  must not depend on `.Labs`.
- Accuracy domain, for `df` in `1..MaxDegreesOfFreedom`, against mpmath at 60 digits:
  - **Cdf:** the smaller side `S = min(F, 1 - F)` is within relative 1e-12 of the reference wherever
    it is at least 1e-300; below that it may lose precision or underflow to 0. It is never negative
    or NaN, and `F` stays in [0, 1].
  - **InverseCdf:** within relative 1e-10 of the reference, or absolute 1e-12 where `|t| < 0.01`,
    for every `p` with `min(p, 1 - p) >= 1e-300`. Below that it returns a finite value of the correct
    sign, or +-infinity where the quantile exceeds `double.MaxValue` (df 1 only). It never throws for
    `p` in (0, 1) and never returns NaN.
  - The cap of 1 000 keeps the continued fraction and the density exponent within the stated error;
    LAB05 may widen it with its own tests (non-breaking).

The method is pinned as engine v1 (*Domain*, item 1).

### LAB04 (`Labs/Lab04/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab04` (static) | `const string Id = "lab04"`; `const string Slug = "estimation-and-confidence-intervals"`; `const string StreamName = "obs"`; `const string ProgressUnit = "replicate"`; `const int WorkWarningLevel = 400_000`; `const int IntervalStackSize = 100`; `static LabDefinition Definition`; parameter-id constants `MuId`, `SigmaId`, `ObservationsId`, `ConfidenceId`, `MethodId`, `ReplicatesId` |
| `Lab04Method` (enum) | `StudentT`, `NaiveZ` (choice indexes 0, 1) |
| `Lab04Parameters` (`sealed record`) | `Mu`, `Sigma`, `Observations` (n), `Confidence` (1 - alpha), `Method`, `Replicates` (R); `static Lab04Parameters From(ParameterValues values)` with the `Lab03Parameters.From` rules; `ParameterValues ToValues()` |
| `Lab04Interval` (`sealed record`) | `int Replicate`; `double Lower`; `double Upper`; `bool Covered` |
| `Lab04Theory` (`sealed record`) | `double Quantile` (`q`); `double Coverage` (`1 - alpha` for t, `2 F_{t,n-1}(q) - 1` for naive z); `double ExpectedWidth` (`2 q sigma c4(n) / sqrt(n)`); `double C4`; `double Variance` (`sigma^2`); `double ExpectedBiasedVariance` (`(n - 1) sigma^2 / n`); `static Lab04Theory For(Lab04Parameters parameters)`; `internal static double C4Of(int n)` |
| `Lab04Run` (`sealed class`, no interface, mutable, single owner) | `Lab04Run(Lab04Parameters parameters, Seed seed)`; `static Lab04Run Unfilled(Lab04Parameters parameters, Seed seed)`; `void Retarget(...)`; `void Update(...)`; `int Fill(int target, int maxItems)`; `int Max` (= R); `int Ready`; `bool IsComplete`; `Lab04Parameters Parameters`; `Seed Seed`; `int Observations`; `int Replicates`; `Lab04Interval Interval(int replicate)`; `double RunningCoverage(int k)`; `double RunningUnbiasedVariance(int k)`; `double RunningBiasedVariance(int k)`; `Lab04Snapshot Snapshot(int progress)`; `Lab04Snapshot Provisional(int progress)` |
| `Lab04Snapshot` (`sealed class`) | `int Progress`; `int Prefix`; `bool IsProvisional => Prefix < Progress`; `int Covered`; `int Completed` (= `Prefix`); `Estimate Coverage`; `Estimate MeanWidth`; `Estimate MeanUnbiasedVariance`; `Estimate MeanBiasedVariance`; `IReadOnlyList<Lab04Interval> RecentIntervals`; `Lab04Theory Theory` |

Indexes are 0-based in code: replicate `r` in code is doc 04's replicate `r + 1`, and stream item
`r`; `k` counts replicates (`1..Ready` for the running accessors).

**Accessors.** `Interval(r)` throws `ArgumentOutOfRangeException` outside `0..R-1` and
`InvalidOperationException` for `r >= Ready`. `RunningCoverage(k)`, `RunningUnbiasedVariance(k)`
and `RunningBiasedVariance(k)` are the values over replicates `0..k-1`, for `k` in `1..Ready`;
`k` outside `1..R` throws `ArgumentOutOfRangeException`, `k > Ready` throws
`InvalidOperationException` (as `Lab02Run.RunningMean`). Each equals the snapshot's estimate at
`Prefix = k`.

**Progress contract.** The progress unit is the replicate. `Ready` is the number of leading
replicates whose statistics have been computed and folded for the current inputs; `Max` = R.
`Fill(target, maxItems)` raises `Ready` towards `min(target, Max)` in replicate order: replicate `r`
costs `max(0, n - valid(r))` observations plus 1 fold, and `Fill` stops after the last replicate
that fits within `maxItems`; it computes nothing for a replicate that does not fit. A negative
argument throws `ArgumentOutOfRangeException`. `Retarget` computes no observation and leaves the run
unchanged when it throws: the parameters' violations, `q` and the theory are computed before any
state changes. `Unfilled` creates a run retargeted to its inputs with `Ready = 0` and no replicate
buffer allocated. `Update` is `Retarget` then `Fill(Max, int.MaxValue)`, and the constructor leaves
the run complete.

**Snapshots.** `Snapshot(p)` requires `p` in `0..R` (`ArgumentOutOfRangeException`) and `p <=
Ready` (`InvalidOperationException`). `Provisional(p)`, for `p` in `0..Max`, is the snapshot at
`min(p, Ready)` with `Progress = p` and `Prefix = min(p, Ready)`; it equals `Snapshot(p)` when
`p <= Ready`. `RecentIntervals` holds the intervals of replicates `max(0, Prefix - 100) ..
Prefix - 1` in replicate order. Every snapshot returns fresh objects the caller owns.

### LAB04 definition

Path `/labs/estimation-and-confidence-intervals` (a slug is the title lowercased and hyphenated,
DEC-48). Progress unit `replicate`; the size parameter for progress is `reps`. Parameters, in this
order (DEC-75, product-owner; keys checked by tech-lead):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `mu` | `mu` | Real | Model | -10 .. 10 | 0 |
| `sigma` | `sigma` | Real | Model | 0.1 .. 5 | 1 |
| `n` | `n` | Integer | Size | 2 .. 200 | 10 |
| `conf` | `conf` | Real | Model | 0.50 .. 0.999 | 0.95 |
| `method` | `method` | Choice `t` `z` | Model | 0 .. 1 | 0 (`t`) |
| `reps` | `reps` | Integer | Size | 1 .. 2 000 | 200 |

- Every parameter always applies; there is no constraint and no product limit (`n * R` is at most
  400 000 within the ranges). `v`, `s`, `t` follow DEC-29; `t` is in `0..R`. The method's values
  `t` and `z` are values, not keys, so they do not collide with the progress key `t`.
- `conf` is a fraction in the link (`conf=0.99`); `LabLink.Format` writes it with
  `double.ToString(CultureInfo.InvariantCulture)`, the shortest round-trip form, so 0.5 and 0.999
  round-trip exactly.
- No view key: the interval stack, the running coverage and the estimator bias are always shown
  (DEC-75).
- `Lab04.WorkWarningLevel` = 400 000 is the initial ENG-63 level (R1); no curated item sets `n * R`
  above it (DEC-56's rule).
- Default seed `3f9a01c2` (DEC-21).

**Presets** (DEC-76, product-owner; UX-16): each sets only `conf` and keeps every other value, the
seed and progress - `conf-90` (`conf` 0.90), `conf-95` (0.95), `conf-99` (0.99).

**Try this** (DEC-77, product-owner): each sets only the listed values, keeps the seed, and ends at
progress *End* (the new R), in this order:

| Id | Sets | n x R |
|---|---|---|
| `try-drag-confidence` | `mu` 0, `sigma` 1, `n` 10, `conf` 0.95, `method` t, `reps` 200 | 2 000 |
| `try-move-mu-sigma` | `mu` 0, `sigma` 1, `n` 10, `conf` 0.95, `method` t, `reps` 2 000 | 20 000 |
| `try-naive-z` | `method` z, `n` 3, `conf` 0.95, `reps` 2 000 | 6 000 |
| `try-large-n` | `method` z, `n` 100, `conf` 0.95, `reps` 1 000 | 100 000 |
| `try-bias-small-n` | `method` t, `n` 2, `reps` 2 000 | 4 000 |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's Student t method and
LAB04's generation, added without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, Student t and c4

1. **`StudentT`** (decided by tech-lead, replacing the A&S finite series after task 1's prototype;
   industry practice, no Lumini precedent: A&S 26.5.8 and 26.7.1, Numerical Recipes 6.4 and 9.4, as
   R's `pt` and Cephes `stdtr`):
   - **Geometry without overflow or cancellation.** With `a = df / 2.0` and `w = |t| / Math.Sqrt(df)`:
     for `w <= 1`, `x = 1 / (1 + w * w)`, `y = w * w / (1 + w * w)` and `P0 = w * Math.Pow(1 + w * w,
     -(df + 1) / 2.0)`; for `w > 1`, `v = Math.Sqrt(df) / |t|`, `x = v * v / (1 + v * v)`, `y = 1 / (1
     + v * v)` and `P0 = Math.Pow(v, df) * Math.Pow(1 + v * v, -(df + 1) / 2.0)`. So `x = df / (df +
     t^2)`, `y = 1 - x` and `P0 = x^a * sqrt(y)` are each computed directly, never as `1 - something`.
     The beta prefactor is `P = P0 * G(df + 1) / Math.Sqrt(Math.PI)`, with `G` from item 2. `t` =
     +-infinity returns 1 and 0 explicitly; `t` = 0 returns exactly 0.5.
   - **`Cdf` small side** `S = I_x(a, 1/2) / 2`: if `x < (a + 1) / (a + 2.5)`, `S = P * CF(a, 1/2, x)
     / (2a)`; otherwise `S = (1 - P * CF(1/2, a, y) / 0.5) / 2`. `CF(p, q, z)` is the continued
     fraction of A&S 26.5.8 by the modified Lentz method (floor 1e-300 for a vanishing denominator);
     it stops at `|delta - 1| <= 1e-15`, or after 1 000 iterations, returning the current value.
     `F = S` for `t < 0` and `F = 1 - S` for `t > 0`.
   - **`InverseCdf`** works from the tail, as `Normal.InverseCdf` does: `tail = p` for `p < 0.5`,
     else `1 - p` (exact, Sterbenz); it solves `S(t) = tail` for `t > 0` and applies the sign; `p` =
     0.5 returns exactly 0. `df` 1 and 2 use their closed forms in `tail`: `t = 1 / Math.Tan(Math.PI
     * tail)` and `t = (1 - 2 * tail) / Math.Sqrt(2 * tail * (1 - tail))`. For `df >= 3`, it solves
     `g(u) = Math.Log(S(e^u)) - Math.Log(tail) = 0` in `u = ln t` by safeguarded Newton (rtsafe):
     - Newton step `du = g * S / (t * f(t))`, the density `f = G(df + 1) / Math.Sqrt(df * Math.PI) *
       (1 + w^2)^(-(df + 1) / 2.0)` computed in the `w` / `v` form above;
     - initial bracket `[Math.Log(-Normal.InverseCdf(tail)), -Math.Log(Math.PI) - Math.Log(tail)]`
       (the normal quantile below; `1 / (pi * tail)`, an upper bound on the Cauchy quantile, above);
     - start: the Cornish-Fisher expansion of A&S 26.7.5 about `-Normal.InverseCdf(tail)`, clamped
       into the bracket;
     - after each evaluation the bracket end on the side of `g`'s sign moves to `u` (`g > 0` raises
       the lower end);
     - a step is replaced by bisection of the bracket when it leaves the bracket, when it would not
       halve the step before last, or when `g` or the step is not finite (`S` underflowed to 0);
     - it stops when `|du| <= 1e-14` or the bracket is narrower than 1e-14; after 60 iterations it
       returns `e^u` for the current bracketed `u`, deterministic and never throwing - bisection alone
       fits 60 iterations within the bracket's width (at most about 780 in `ln t`).
   - `Math.Atan` is not used. `Math.Tan`, `Math.Pow`, `Math.Log` and `Math.Exp` are libm, not banned
     (`BannedSymbols.txt`; `Math.Pow` is already used by `RunningMoments`), under the existing libm
     tolerance, as `Math.Tan` is for Cauchy (Q-010).
2. **c4 and the gamma ratio** (decided by tech-lead): `G(k) = StudentT.GammaHalfRatio(k) =
   Gamma(k / 2) / Gamma((k - 1) / 2)` by the exact recurrence `G(2) = 1 / Math.Sqrt(Math.PI)`,
   `G(k + 1) = ((k - 1) / 2.0) / G(k)`, using only division and `Math.Sqrt` (correctly rounded);
   `c4(n) = Math.Sqrt(2.0 / (n - 1)) * G(n)` in `Lab04Theory.C4Of`. The t density's ratio
   `Gamma((df + 1) / 2) / Gamma(df / 2)` is `G(df + 1)`.

### Engine v1, LAB04 generation

3. **Base uniforms and standard form** (decided by tech-lead). One generator per replicate:
   observation `j` of replicate `r` (both 0-based) uses the `(j + 1)`-th `NextUniform()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab04", "obs"), (ulong)r))`; its
   standardised value is `e_j = Normal.InverseCdf(u_j)` and the observation is `mu + sigma e_j`.
   Everything is computed in standard form: with `m_r` the mean and `M2_r` the second central sum
   of `e_0 .. e_(n-1)`,
   - `s0_r = Math.Sqrt(M2_r / (n - 1))`, `h0_r = q * s0_r / Math.Sqrt(n)`;
   - **covered** iff `Math.Abs(m_r) <= h0_r` (closed, DEC-75);
   - `Lower = mu + sigma * (m_r - h0_r)`, `Upper = mu + sigma * (m_r + h0_r)`.

   This is algebraically the data-only interval `xbar_r +- q s_r / sqrt(n)` with `xbar_r = mu + sigma
   m_r` and `s_r = sigma s0_r`; mu enters only as the known truth that judges coverage (LAB04-2). So a
   mu or sigma change rebuilds nothing and keeps every cover flag bit for bit. The cover flag is the
   standard-form test, normatively; `Lower <= mu <= Upper` agrees with it except within rounding of
   the edge. `s0_r = 0` (all `e_j` equal, probability about 2^-52 per pair) is a defined
   zero-width interval, covered iff `m_r == 0`; no special case.
4. **Buffers** (decided by tech-lead). Per replicate two jagged `double[]` prefix buffers, grown to
   `max(n, min(2 * length, 200))` like `Lab03Run.EnsureCapacity`: `_prefixMean[r][j]` and
   `_prefixM2[r][j]`, the Welford mean and second central sum of `e_0 .. e_j`, in the bitwise
   `RunningStatistics` form `d = e - mean; mean += d / (j + 1); m2 += d * (e - mean)`. No uniform
   buffer is kept: LAB04 has one distribution, so nothing re-transforms a uniform, and only a seed
   change regenerates. Per-replicate fixed arrays of 2 000 hold the generators and one count per
   replicate, `_valid[r]`: the uniforms drawn and the prefix entries valid, always equal (the
   invariant `valid == drawn`, since an entry is computed exactly when its uniform is drawn). An
   `n` change **never lowers** `_valid[r]`: entries at or above `n` stay valid for a regrow, so a
   shrink then a regrow continues each generator where it stopped (ENG-13); only a seed change resets
   them. Worst case 2 x 200 x 2 000 doubles = 6.4 MB.
5. **Replicate-level prefix arrays** (decided by tech-lead), length R + 1, filled in replicate order
   by `Fill`: `_s0Mean[k]` (the running mean of `s0` over replicates `0..k-1`, Welford form),
   `_m2Mean[k]` (the running mean of `M2`), both independent of `q`, and `int[] _coveredPrefix`
   (`_coveredPrefix[k]` the cover flags of replicates `0..k-1` summed), the only one that depends on
   `q`. Fill and the recount evaluate the cover flag through one private helper with the identical
   expression `Math.Abs(m) <= q * s0 / rootN` (`rootN = Math.Sqrt(n)`), so a recount equals a new
   run bit for bit. They are a checkpoint at every
   replicate, so a value at `k` equals a refold from 0 by construction; no other checkpoint is kept.
   The run also keeps `m_r` and `s0_r` per replicate (arrays of 2 000) for the intervals and the
   recount.
6. **Fill.** For each replicate in order from `Ready`: extend its prefix buffers to `n` (counting
   the observations computed), read `m_r = _prefixMean[r][n-1]` and `M2_r = _prefixM2[r][n-1]`,
   compute `s0_r` and the cover flag, and fold them into the arrays of item 5, counting 1 item.
7. **Snapshot** at `k = Prefix`: `Covered = _coveredPrefix[k]`, `Completed = k`;
   `Coverage = Covered / k`; `MeanWidth = 2 * q * sigma * _s0Mean[k] / Math.Sqrt(n)`;
   `MeanUnbiasedVariance = sigma^2 * _m2Mean[k] / (n - 1)`; `MeanBiasedVariance = sigma^2 *
   _m2Mean[k] / n`; `RecentIntervals` per the contract. At `k = 0` the four estimates are undefined
   with `NeedsAtLeastObservations(1)`, `Covered` and `Completed` are 0 and `RecentIntervals` is
   empty. Per-replicate values are never undefined (`n >= 2`, LAB04-1). The theory is always
   defined.
8. **Theory** (`Lab04Theory`): `z_q = Normal.InverseCdf(1 - (1 - conf) / 2)`; for t,
   `q = StudentT.InverseCdf(1 - (1 - conf) / 2, n - 1)` and `Coverage = conf`; for naive z, `q =
   z_q` and `Coverage = 2 * StudentT.Cdf(z_q, n - 1) - 1`; `ExpectedWidth = 2 * q * sigma * c4(n)
   / Math.Sqrt(n)`; `Variance = sigma^2`; `ExpectedBiasedVariance = (n - 1) * sigma^2 / n`.
   `Lab04Theory.For(parameters)` needs no run and equals a snapshot's `Theory` for the same
   parameters.
9. **Updates** (ENG-12, ENG-13, ENG-15) through `Retarget` (then `Fill`) or `Update` (decided by
   tech-lead):

   | Change | What it does | Ready |
   |---|---|---|
   | seed | resets every generator, drawn count and prefix count | 0 |
   | `n` | never lowers a replicate's `_valid`; entries at or above the new `n` stay for a regrow; the replicate-level arrays become invalid | 0 |
   | `mu`, `sigma` | nothing (the snapshot maps with the new values) | kept |
   | `q` changed bitwise (`conf`, `method`, or both) | recomputes the cover flags of replicates `0..Ready-1` and `_coveredPrefix[1..Ready]` from the stored `m_r` and `s0_r`, O(Ready) <= 2 000; no observation | kept |
   | R grown | new replicates get generators for their stream items | kept |
   | R shrunk | nothing | `min(Ready, R)` |

   Changes combined in one call: with a seed or `n` change, `Ready` = 0 and nothing is recounted;
   otherwise an R shrink applies first, then the recount over `0..newReady-1`. The theory and `q` are
   computed before any state changes. Fill always recomputes `m_r`, `s0_r` and the cover flag from
   the prefix buffers, so replicates at or above `Ready` need no recount. The recount is not counted
   in `ItemsComputed`. A seed change also invalidates retained replicates beyond R and entries beyond
   `n`. The internal counters `ItemsComputed` and `ObservationsComputed` (as `Lab03Run`'s) let tests
   see what a change computes. After any sequence of updates the run gives the same values as a
   new run with the final inputs. Clamping progress after an R change is the page's job (ENG-13).

## Acceptance

Tolerances and fixtures are Q-003's and Q-013's: integer-derived values (counts, cover flags)
bit-exact; values through `System.Math` at relative 1e-12, or absolute 1e-12 near zero; the t
quantile at relative 1e-10 against reference values generated with R (`qt`, `pt`) or mpmath, the
source cited in the test.

- **Golden values** from this implementation, seed `3f9a01c2`, at the defaults and at `try-naive-z`
  (`n` 3, z), pinned as engine v1: `Interval(r)` for `r` = 0, 1 and R - 1, and `Covered`,
  `Coverage`, `MeanWidth` and both variance means at progress 1, 2, 100 and R.
- **Golden margin first** (`08-Testing-Strategy.md`): every golden run that pins cover counts first
  asserts, over every replicate `0..R-1` (the pinned counts are cumulative), that no replicate has
  `abs(abs(m_r) - h0_r)` within 1e-9 relative of `h0_r`; both golden runs have mu 0 and sigma 1, so
  `m_r = (Lower + Upper) / 2` and `h0_r = (Upper - Lower) / 2` from the public `Interval(r)`, within
  ulps the margin absorbs. The margin exceeds the libm drift of `q` and `e` (about 1e-14) and `q`'s
  reference tolerance (1e-10), so a `StudentT` within tolerance cannot flip a pinned flag. Recount
  tests compare against a new run on the same platform, bitwise, with no margin.
- **Statistical test** (3.8, LAB04-5; decided by tech-lead): the defaults (`n` 10, R 200, `conf`
  0.95) over seeds 0..49, pooled per method - 10 000 independent replicates from 100 000 draws: the
  share of covered intervals lies within 4 x `sqrt(c (1 - c) / 10 000)` of `c`, with `c` = 0.95 for
  t and `Lab04Theory.For(defaults with method z).Coverage` for naive z. The two tests share one run
  per seed and switch the method by `Retarget` (no new draws). The same runs give one aggregate check
  each of the mean width, the mean `s^2_(n-1)` and the mean `s^2_n` against `ExpectedWidth`,
  `sigma^2` and `(n - 1) sigma^2 / n`, within 4 standard errors taken from the 50 per-seed values.
- **Test sizes** (the user's rule, 2026-10-19; default proposed by tech-lead): every test of this
  spec generates at most 1 M draws in total and runs well under a second; one aggregate check per
  statistic, fixed seeds; the sequence, chunk and retarget tests use small sizes (`n <= 20`,
  `R <= 300`). The rule applies from this spec on; LAB03's larger tests are a separate Tier 0
  follow-up, not changed here.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

StudentTTests
- InverseCdf_ReferenceValues_WithinRelativeOneEMinusTen           (df 1, 2, 3, 9, 29, 199, 1 000; p 0.75, 0.975, 0.9995)
- InverseCdf_FarTails_WithinRelativeOneEMinusTen                  (tail 1e-8, 2^-53, 1e-100, 1e-300, both signs; df 1, 2, 3, 29, 199, 1 000)
- InverseCdf_DecadeGrid_IsStrictlyIncreasing                      (p over the decades 1e-300 .. 0.5 .. 1 - 1e-16; df 3, 199, 1 000)
- InverseCdf_BelowTheFloor_IsFiniteOrInfiniteWithCorrectSign      (tail 4.9e-324; df 1, 3, 1 000)
- InverseCdf_NearHalf_WithinAbsoluteOneEMinusTwelve               (p 0.5 +- 1e-9, +- 1e-14; df 3, 1 000)
- Cdf_ReferenceValues_WithinRelativeOneEMinusTwelve               (small side; df 1, 2, 3, 9, 29, 199, 1 000 x t +-1e3, +-40, +-20, +-10, +-5, +-3, +-0.5, +-1e-3, 0)
- Cdf_SmallSideBelowFloor_IsNonNegativeAndNotNaN                  ((1e200, 1 000), (-1e10, 1 000))
- Cdf_InverseCdf_RoundTrips
- Cdf_DfOneAndTwo_MatchClosedForm                                 (atan(1/|t|)/pi; 1 / (sqrt(2 + t^2)(sqrt(2 + t^2) + |t|)))
- Cdf_Infinity_IsOneAndZero
- InverseCdf_LowerHalf_IsNegatedUpperHalf
- InverseCdf_LargeDf_ApproachesNormalInverseCdf
- InverseCdf_OutOfRange_Throws
- InverseCdf_Half_IsZero
- InverseCdf_DfAboveCap_Throws
- Cdf_HugeAndInfiniteT_IsOneAndZero                               (1e200, infinity; df 1 at -1e200 within relative 1e-12)
- Cdf_InvalidArguments_Throw

Lab04TheoryTests
- C4_ReferenceValues_WithinRelativeOneEMinusTwelve
- For_StudentT_QuantileIsTAndCoverageIsConfidence
- For_NaiveZ_QuantileIsZAndCoverageIsTwoFtMinusOne                   (R reference 2*pt(qnorm(0.975), 9) - 1)
- For_ExpectedWidth_IsTwoQSigmaC4OverRootN
- For_Variances_AreSigmaSquaredAndBiasedExpectation
- For_EqualsSnapshotTheory
- For_InvalidParameters_Throws

LabDefinitionTests
- Defaults_Lab04_AreTheTableDefaults
- Lab04_DefinitionInvariants_Hold
- Lab04_SlugAndKeys_AreTheDecidedValues
- Lab04_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab04_NoCuratedItem_IsAboveTheWorkWarningLevel
- Lab04_ObservationsRange_StartsAtTwo                                (LAB04-1)
- Lab04_HasNoConstraintOrProductLimit

PresetTests
- ApplyTo_EveryLab04Preset_SetsOnlyConfidence
- ApplyTo_EveryLab04PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                         (Links/)
- Format_Lab04Defaults_IsVersionAndSeedOnly
- Format_Lab04NaiveZAndConfidence_WritesMethodAndConf

LabLinkParseTests                                          (Links/)
- Parse_Lab04FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab04ConfidenceCorners_RoundTripExactly                       (0.5, 0.999)
- Parse_Lab04NOne_FallsBackToDefaultAndNamesKey                       (LAB04-1)
- Parse_Lab04UnknownMethod_IsRejected
- Parse_Lab04ConfidenceOutsideRange_FallsBackAndNamesKey             (conf=1, 0.4999, NaN)

Lab04ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- ToValues_From_RoundTrips

Lab04RunTests
- Interval_ReplicateR_ReadsTheLab04ObsStreamRInOrder
- Interval_IsXbarPlusMinusQSOverRootNFromTheObservations              (LAB04-2: the data-only form agrees within 1e-12)
- Interval_Covered_IsStandardFormTestAndAgreesWithBoundsOffTheEdge   (mu 3.7, sigma 2.3)
- Interval_OutOfRangeOrBeyondReady_Throws
- RunningAccessors_OutOfRangeOrBeyondReady_Throw
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_NaiveZNThree_MatchesPinnedV1GoldenValues
- Snapshot_AtZero_EveryEstimateUndefinedNeedingOne
- Snapshot_CoverageMeanWidthAndVariances_AreOverTheFirstPReplicates
- Snapshot_AtK_EqualsAccessorsAtK
- Snapshot_RecentIntervals_AreTheLastHundredInOrder
- Snapshot_RecentIntervals_BelowHundred_StartsAtZero
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot             (ENG-02, ENG-03)
- Provisional_AtOrBelowReady_EqualsSnapshot
- Provisional_AboveReady_TakesValuesAtReady
- Provisional_OutsideZeroToMax_Throws
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_InChunksOfAnySize_EqualsUpdate
- Fill_NegativeArguments_Throw
- Fill_MaxItemsBelowOneReplicateCost_ComputesNothing
- Constructor_LeavesRunComplete
- Unfilled_ReadyIsZeroAndComputesNothing
- Unfilled_ThenFill_EqualsUpdate
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_NBelowTwo_ThrowsAndChangesNothing                          (LAB04-1)
- Retarget_MuOrSigmaChange_RebuildsNothingAndKeepsEveryCoveredFlag    (pivotal)
- Retarget_ConfidenceChange_KeepsReadyAndComputesNoObservation
- Retarget_MethodChange_RecountsCoverEqualToNewRun
- Retarget_ConfidenceChangeWithReplicatesShrunk_EqualsNewRun
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_NChange_ResetsReadyAndKeepsPrefixBelowSmallerN
- Retarget_ReplicatesGrown_KeepsReady
- Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR
- Retarget_DuringPartialFill_SupersedesOldInputs
- Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots       (ENG-13)
- Update_ObservationsShrunkThenGrown_EqualsNewRunAndComputesOnlyNewEntries (ENG-13)
- Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun
- Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots         (ENG-13)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs             (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndIntervalsAreFinite
- Snapshot_DefaultsStudentT_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors (LAB04-5)
- Snapshot_DefaultsNaiveZ_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors  (LAB04-5)
- Snapshot_Defaults_MeanWidthAndVarianceMeansOver50SeedsWithinFourStandardErrors      (Part A)
```

`Update_ParameterRangeCorners_DoNotThrowAndIntervalsAreFinite` runs one run per `(n, R)` corner -
(2, 1), (2, 2 000) and (200, 2 000) - retargeted through the 16 combinations of `mu` +-10, `sigma`
0.1 and 5, `conf` 0.5 and 0.999 and both methods; they are pivotal, so they draw nothing new (about
404 000 draws in all).
`Lab04_DefinitionInvariants_Hold` runs `LabDefinitionInvariants.AssertHold`. LAB04-3 and LAB04-4
(the explanations) are Q-017's acceptance. LAB01's, LAB02's and LAB03's tests keep passing
unchanged.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: `StudentT` (the incomplete-beta continued fraction,
  safeguarded Newton in ln t); LAB04's generation (one generator
  per replicate, prefix mean and M2 in standard form, the pivotal cover flag, replicate-level prefix
  arrays instead of checkpoints); `01`'s Quant lab engine list of lab folders gains `Labs/Lab03/` (missing
  today) and `Labs/Lab04/`, and `StudentT` joins its primitives sentence.
- `08-Testing-Strategy.md`, numeric tests: the t reference method (mpmath at 60 digits); the cover-edge margin;
  the size rule for tests (at most 1 M draws per test, well under a second, one aggregate check),
  applying from Q-015 on.
- Product spec (a task): the LAB04 section of `04-labs-probability-statistics.md` gains "Path:
  /labs/estimation-and-confidence-intervals (DEC-75)", prerequisites and time, a *URL keys* table in
  LAB03's format, presets, Try this, the closed cover rule, and the readouts' undefined threshold.

## Plan

Engine only, inside out: the Student t functions and the LAB04 definition with its link first
(independent), then the theory, then the run with its snapshot, then the pinned values; the product
spec text in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order.

- **One-way doors**: the `StudentT` method (task 1), the LAB04 link keys (task 2), engine v1 LAB04
  generation (task 4), pinned by the golden test (task 5).
- **Order constraints.** This spec's PR merges only after the Q-017 spec has passed `/spec-review`
  (DEC-74). Q-016 runs in parallel on its own branch and touches no LabEngine file.
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `LabLinkFormatTests.cs`,
  `LabLinkParseTests.cs` gain LAB04 methods in task 2 only; `Lab04RunTests.cs` in tasks 4 and 5 (5
  adds tests only). No existing production file changes.
- **Test sizes**: every task's tests follow *Acceptance*'s size rule; a task runs only
  `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the solution build and tests
  once before its commit.
- **Waves**: {1, 2, 6} -> {3} -> {4} -> {5}.

## Tasks

- [x] 1. `StudentT` (`Cdf`, `InverseCdf`, `MaxDegreesOfFreedom`, `GammaHalfRatio`) per *Domain*
  items 1 and 2, with reference values from R or mpmath cited in the test. Tests: every
  `StudentTTests` name. **One-way door: the t method.** - Depends on: none
- [x] 2. LAB04 definition and link: `Lab04` (ids, slug, stream, levels, `Definition` with presets
  and Try this), `Lab04Method`, `Lab04Parameters`. Tests: every `LabDefinitionTests`, `PresetTests`,
  `LabLinkFormatTests`, `LabLinkParseTests` and `Lab04ParametersTests` name of this spec. **One-way
  door: the link keys.** - Depends on: none
- [x] 3. `Lab04Theory` with `C4Of` and `For`. Tests: every `Lab04TheoryTests` name except
  `For_EqualsSnapshotTheory`. - Depends on: 1, 2
- [x] 4. `Lab04Run` with `Lab04Interval` and `Lab04Snapshot`: per-replicate generators, the prefix
  mean and M2 buffers, the replicate-level prefix arrays, the cover helper and recount,
  `Retarget`/`Fill`/`Ready`/`Unfilled`/`Update`, `Interval`, the running accessors, `Snapshot`,
  `Provisional`. Tests: `For_EqualsSnapshotTheory` and every `Lab04RunTests` name except the four in
  task 5. **One-way door: engine v1 LAB04 generation.** - Depends on: 3
- [x] 5. Pinned v1 golden values (margins first) and the statistical tests. Tests:
  `Snapshot_Defaults_MatchesPinnedV1GoldenValues`, `Snapshot_NaiveZNThree_MatchesPinnedV1GoldenValues`,
  `Snapshot_DefaultsStudentT_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors`,
  `Snapshot_DefaultsNaiveZ_PooledCoverageOver50SeedsWithinFourBinomialStandardErrors`,
  `Snapshot_Defaults_MeanWidthAndVarianceMeansOver50SeedsWithinFourStandardErrors`. **One-way door:
  the pinned values.** - Depends on: 4
- [x] 6. Product spec: the LAB04 section of `04-labs-probability-statistics.md` (path, prerequisites
  and time, URL keys, presets, Try this, the closed cover rule, the readouts' undefined threshold).
  No tests (documentation). - Depends on: none

## Open questions

Answered:

1. **Order and split.** Q-015 (this), Q-016 "Discrete change first frame" and Q-017 LAB04 page are
   the next three; Q-015 and Q-016 in parallel, Q-017's code after both merge; Q-015 merges only
   after the Q-017 spec has passed review; LAB04 listed only when Q-017 merges; lab session
   extraction decided in Q-017. Default proposed by product-owner, numbering, order and DEC ranges
   decided by tech-lead - DEC-74. DEC-58's shape.
2. **Link and model** (path, title, prerequisites, keys `conf` and `method`, no view key, no product
   limit, closed cover rule, curated items under the work warning level). Default proposed by
   product-owner - DEC-75. `conf` as a fraction follows R's and SciPy's confidence-level arguments.
3. **Presets** - three confidence levels (UX-16 asks for 2-5). Default proposed by product-owner -
   DEC-76.
4. **Try this** - doc 04's three plus `try-large-n` (the contrast to naive z) and
   `try-bias-small-n` (Part A). Default proposed by product-owner - DEC-77.
5. **Readouts** - coverage with both counts, mean width, mean `s^2_(n-1)` and `s^2_n` against their
   theory; undefined below 1 replicate; the band closed, computed by the page. Default proposed by
   product-owner - DEC-78.
6. **Generation and storage** (one generator per replicate, standard-form prefix mean and M2, no
   uniform buffer, cover flag in standard form). Decided by tech-lead. Lab03Run's pattern without
   the parts LAB04 never reads; makes the pivotal claim exact.
7. **Retarget table and Fill cost** (`conf`/`method` recount in O(Ready); `n + 1` items per
   replicate). Decided by tech-lead.
8. **Snapshot and series** (readouts in the snapshot, the series through run accessors, no
   checkpoints). Decided by tech-lead. LAB02's accessor precedent.
9. **Student t and c4** (exact integer-df series, Newton plus bisection, gamma-ratio recurrence; no
   `Normal.Cdf`). Decided by tech-lead (industry practice; no Lumini precedent).
10. **Work warning level** 400 000, retuned by Q-017. Default proposed by tech-lead.
11. **LAB04-5 and the test-size rule.** Decided by tech-lead; the size rule default proposed by
    tech-lead from the user's instruction that tests run fast on small data.
12. **Pivotality under rounding** (product-owner asked whether `try-move-mu-sigma`'s text must say
    "up to rounding"): no - the cover flag is computed in standard form and does not read mu or
    sigma, so it is bit-identical. Main agent, from item 3.

13. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: `InverseCdf`
    works from the tail (the symmetry `-InverseCdf(1 - p)` throws for `p < 2^-54`) and returns 0 at
    0.5; an `n` change never lowers a replicate's valid count, with one count per replicate
    (`valid == drawn`), since no uniform buffer is kept; the tail series for `Cdf` at `t^2 >= df`,
    overflow-free angles, explicit infinities, a bracket between the normal and Cauchy quantiles,
    no throw after 60 iterations, `-(df + 1) / 2.0`, and a df cap of 1 000 with a stated accuracy
    domain (default proposed by tech-lead); one cover-flag helper, combined-change order and the
    bitwise-`q` recount; the range-corner test retargeted (6.4 M to 404 k draws) and the 1 M size
    rule for every test, from this spec on; `GammaHalfRatio` in `StudentT`; the cover test renamed;
    R4 on Q-017; eleven tests added. Main agent: none beyond these.

14. **StudentT method replaced** (found in task 1, whose float64 prototype against mpmath at 60 digits
    showed the A&S finite series cancelling in the lower tail at large df - `Cdf(-10, 1 000)` 1e-15
    against 8.3e-23 - and Newton in t converging linearly in the power-law tail). Decided by
    tech-lead: the incomplete-beta continued fraction for the small side, rtsafe in ln t, an accuracy
    domain with a 1e-300 floor, the df cap of 1 000 kept; supersedes the finite series and the
    tail-remainder form. No LAB04 value depends on the choice (every method meeting the domain agrees
    within 1e-12 at p 0.75..0.9995, df 1..199). Restricting the claims was rejected: the defects lie
    where LAB05 is likely to work.

Open: none.
