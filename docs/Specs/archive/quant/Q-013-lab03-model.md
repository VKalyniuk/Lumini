# Q-013 - LAB03 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-005 and Q-010: it fixes a public URL format (the LAB03 link keys, ENG-40), adds a
definition-level rule every lab's link parsing honours (a product limit between two parameters),
and pins engine-versioned values (LAB03's generation, its standardised means and its bins,
ENG-44). Those are one-way doors once a link has been shared. All of it lives in the zone's
engine library.

This is the first spec of LAB03, "Central limit theorem", by the LAB02 precedent (DEC-47):
**Q-013** (this spec) is the engine - model, computation and link, no UI; **Q-014** is the
LAB03 page. Q-013 merges only after the Q-014 spec has passed `/spec-review`; LAB03 is listed in
the catalogue, the Labs menu and About only once Q-014 merges (DEC-33). Q-012 ("Lab render
cost", Quant.Web only) runs in parallel with this spec; Q-014's code starts only after both
Q-012 and Q-013 have merged - DEC-58 (product-owner, order confirmed by tech-lead).

**Decision numbers.** Q-012 and Q-013 run on parallel branches, and both add rows to
`docs/Quant/spec/07-decisions.md`. This spec uses DEC-58..DEC-64; Q-012 starts at DEC-65; Q-014
at DEC-70 (decided by tech-lead: separate ranges up front, so the two branches never collide).

**The run member pattern** (Q-009, as `Lab02Run` follows it): `Retarget`, `Fill(target,
maxItems)`, `Ready`, `Max`, `IsComplete`, `Update` (= `Retarget` then `Fill(Max,
int.MaxValue)`), `Snapshot(progress)` (requires `progress <= Ready`), `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)` (Q-010 task 6). No shared interface is
extracted: no code holds runs polymorphically yet.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01 (`Labs/Lab01/`) and LAB02 (`Labs/Lab02/`). LAB03 is
defined in `docs/Quant/spec/04-labs-probability-statistics.md` (*LAB03 - Central Limit
Theorem*), and none of it exists:

- **No LAB03 definition.** No path, URL keys, presets or "Try this". The doc 04 section names
  only parameters, views, readouts and acceptance criteria.
- **No replicate generation.** Replicate `r` draws `n` observations from stream
  `("lab03", "obs", r)`; observation `j` is its `j`-th uniform. `Lab02Run` draws M sequences of
  observations and keeps running means per sequence (`Lab02Run.cs`); nothing computes the
  standardised mean `Z_r = sqrt(n) * (xbar_r - mu) / sigma` of each replicate, or a histogram
  and moments over replicates.
- **No higher moments.** LAB03's readouts are the mean, standard deviation, skewness and excess
  kurtosis of Z over the replicates so far. `RunningStatistics` (`RunningStatistics.cs`) has
  the mean, variance and standard deviation only, and no catalogue distribution
  (`Distributions/ContinuousDistribution.cs`, `DiscreteDistribution.cs`) exposes its skewness or
  excess kurtosis, which doc 04's catalogue table lists and LAB03's theory needs (`g1 / sqrt(n)`,
  `g2 / n`).
- **No lattice-aligned bins.** For a discrete source, Z lives on a lattice of spacing
  `1 / (sigma * sqrt(n))`; doc 04 requires bins that are whole multiples of it, aligned to it, so
  bars do not alias. `ContinuousHistogram` takes a range and a bin count, nothing derives them
  from a lattice.
- **No limit across two parameters.** `n * R <= 2 000 000`. `Constraint`
  (`Parameters/Constraint.cs`) is a minimum gap between two parameters (`upper - lower >=
  MinGap`); a product of two parameters cannot be expressed, so neither `LabDefinition.Check`,
  `Violations` nor `LabLink.Parse` can enforce it, and the panel cannot know a control's
  effective maximum.
- **A spread of exactly zero.** All Z can be equal (Binomial `m = 1`, `p = 0.01`, `n = 1`: every
  draw is 0 with probability 0.99 each); skewness and kurtosis are then undefined, and no
  `UndefinedReason` (`UndefinedReason.cs`) says so.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `RunningMoments`, the reasons `NoSpread`, the parameter rule
  `ProductLimit`, skewness and excess kurtosis on the catalogue distributions, and `Labs/Lab03/`
  (namespace `.Labs`), all behind the existing banned-API analyzer, with no new project and no new
  package.
- Given LAB03's parameters, a seed and a progress `p` (replicates), the library returns, within
  the Q-003 tolerances (bit-exact for integer-derived values; relative 1e-12, or absolute 1e-12
  near zero, through libm):
  - the histogram of `Z_1 .. Z_p` over LAB03's bins, with the below and above counts;
  - the mean, standard deviation, skewness and excess kurtosis of `Z_1 .. Z_p`, and the same four
    for the raw means `xbar_r`;
  - the bins, for the continuous and the discrete (lattice-aligned) case, with their mapping to
    raw means;
  - the theoretical values for Z and for the raw means, and the source's moments.

  Every value is undefined with a reason wherever it is undefined.
- `Lab03Run` follows the run member pattern with the replicate as its progress unit; `Fill` in
  chunks of any size and `Update` give the same values.
- A LAB03 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab03.Definition`.
  A bad link opens the defaults for what it got wrong and names those keys (ENG-42); a link over
  `n * R <= 2 000 000` drops `reps` to its default and names it. No valid link can make the run
  throw.
- Live parameters hold by construction:
  - a model change re-transforms the same base uniforms (ENG-12); on a continuous source it
    changes no Z at all;
  - `n` and `R` are prefix-stable: changing `n` keeps `R` and the first `min(n_old, n_new)`
    observations of every replicate (ENG-13, LAB03-3); changing `R` keeps every remaining
    replicate;
  - a distribution or seed change keeps progress (ENG-15);
  - the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB03 section of doc 04 carries the path, URL keys, preset ids, Try-this sets and the
  rules decided below (a task); doc 03's ENG-40 example uses real keys.
- Nothing is user-visible yet: no page and no reference from Quant.Web (Q-014).
- LAB01's and LAB02's generated values do not change, `Lab01Run` and `Lab02Run` are untouched, and
  `EngineVersion.Current` stays 1.

## Out of scope

- **Everything on the page** (Q-014): the island and prerender, the Z / raw-means histogram and
  the source view, the phi(z) and N(mu, sigma^2/n) overlays, the axis (whether it widens to the
  outer bin edges or clips at +-4 for a lattice whose bins reach past them), the panel and its
  dynamic maxima (read from `LabDefinition.EffectiveMax`), the refusal wording for a typed value
  over the limit, readouts and their formatting (the wording of `NoSpread` and of "needs N
  replicates"), the playback rate (1x = 200 replicates/s), copy (LAB03-4's explanation, preset and
  Try-this texts), catalogue card, Labs menu, About, and the home hero (DEC-26 refinement,
  product-owner's proposal: keep LAB01).
- **The work warning display** (ENG-63) and the retuning of `Lab03.WorkWarningLevel` from a
  measurement: Q-014 (see *Requirements on Q-014*).
- **Performance and memory measurement**: Q-014, by the Q-011 method.
- **Sharing the catalogue transforms** across `Lab01Run`, `Lab02Run` and `Lab03Run`: not done.
  `Lab03Run` repeats the standard forms; Q-010 open question 5 is closed (decided by tech-lead).
- **Cauchy in LAB03**: not offered (no finite sigma, LAB03-2).

### Requirements on Q-014

- **R1, work warning and N\*.** `Lab03.WorkWarningLevel` starts at 200 000 draws (`n * R`), the
  warning shown when `n * R` is above it. Q-014 measures N\* at x6 by the Q-011 method
  (Exponential and Poisson at 200 000, x6, 3 repeats) and retunes the level; if 200 000 misses,
  product-owner lowers the curated items so none sits above N\* (DEC-56's rule, DEC-60).
- **R2, fill plan.** A replicate costs up to `n + 1` items (*Domain*, item 5): Q-014's
  `FillPolicy` plan uses `n + 1` items per progress unit. An `n` drag holds (DEC-46: a size drag
  holds); at the defaults each `n` step refills 4 000 replicates.
- **R3, memory.** Q-014 measures peak memory (JS heap plus .NET linear memory, as Q-011) in three
  cases: steady state at `n = 500`, `R = 4 000`; the retained case `R = 4 000, n = 500` then
  `R = 20 000, n = 100`; and the growth path `n` 1 -> 500 at `R = 4 000`. The engine's own bound
  is 123 MB (*Domain*, item 3); if a case is over 256 MB, the lever is to replay `u` from its
  stream key.
- **R4, the panel** reads `Lab03.Definition.EffectiveMax(id, values)` for the `n` and `reps`
  maxima, so a control never offers a value over the limit.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB03
link format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### Undefined reasons

- `public sealed record NoSpread : UndefinedReason;` in `UndefinedReason.cs`: the quantity divides
  by a spread, and every value is the same (the second central moment is exactly 0). A count
  reason (`NeedsAtLeastObservations`) takes precedence over it (decided by tech-lead).
- The doc comment of `NeedsAtLeastObservations` adds 3 for a skewness and 4 for an excess
  kurtosis.

### Running moments

`public sealed class RunningMoments` next to `RunningStatistics` (which stays untouched; decided
by tech-lead):

- `long Count`; `Estimate Mean` (from 1); `Estimate Variance` (`M2 / (k - 1)`, from 2);
  `Estimate StandardDeviation` (from 2); `Estimate Skewness` (from 3); `Estimate ExcessKurtosis`
  (from 4); `void Add(double x)` (non-finite throws `ArgumentOutOfRangeException`, as
  `RunningStatistics.Add`); `internal RunningMoments Copy()`.
- The update is the one-pass M2/M3/M4 update (Pébay; Terriberry), in this order for each value:
  `n1 = k; k += 1; d = x - mean; dn = d / k; dn2 = dn * dn; t1 = d * dn * n1;
  mean += dn; M4 += t1 * dn2 * (k*k - 3k + 3) + 6 * dn2 * M2 - 4 * dn * M3;
  M3 += t1 * dn * (k - 2) - 3 * dn * M2; M2 += t1`. Its `Mean` is bitwise
  `RunningStatistics.Mean` over the same values; its `Variance` equals
  `RunningStatistics.Variance` within relative 1e-12.
- The estimators are the bias-adjusted sample skewness and excess kurtosis (Joanes and Gill 1998,
  `G1` and `G2`, as Excel `SKEW`/`KURT` and pandas; decided by tech-lead):
  - `G1 = sqrt(k (k - 1)) / (k - 2) * (M3 / k) / (M2 / k)^1.5`, undefined below 3 with
    `NeedsAtLeastObservations(3)`;
  - `G2 = (k - 1) / ((k - 2)(k - 3)) * ((k + 1) * ((M4 / k) / (M2 / k)^2 - 3) + 6)`, undefined
    below 4 with `NeedsAtLeastObservations(4)`.
  - Both are undefined with `NoSpread` when `M2 == 0` exactly and the count is reached. The
    standard deviation is then 0, defined.

### Distribution moments

`ContinuousDistribution` and `DiscreteDistribution` gain `public abstract double Skewness` and
`public abstract double ExcessKurtosis`, with doc 04's catalogue formulas: Normal 0, 0; Uniform 0,
-6/5; Exponential 2, 6; Binomial `(1 - 2p) / sqrt(m p (1 - p))`, `(1 - 6 p (1 - p)) / (m p
(1 - p))`; Poisson `1 / sqrt(lambda)`, `1 / lambda`. A degenerate Binomial (variance `m p (1 - p)` = 0: `p` in {0, 1}, or `m = 0`, which
`BinomialDistribution` accepts) has neither: both throw `InvalidOperationException` ("undefined for a degenerate distribution")
rather than return `NaN` (main agent, by the Q-003 rule that no engine value is `NaN`; tech-lead
proposed `NaN`). LAB03 cannot reach that case (`p` in [0.01, 0.99]); LAB01 and LAB02 do not read
these members.

### Product limit (`Parameters/`)

- `public sealed record ProductLimit(string FirstId, string SecondId, double Max)` with
  `bool Holds(double first, double second) => first * second <= Max`. A limit applies when both
  of its ends apply under the current values; otherwise it is not checked.
- `LabDefinition` gains a non-positional `public IReadOnlyList<ProductLimit> ProductLimits { get;
  init; } = [];`, set by LAB03 with an object initializer, so LAB01's and LAB02's definitions
  compile unchanged, no member checks for null and `Deconstruct` is unchanged (decided by
  tech-lead).
- Invariants, asserted like every other definition invariant by the test helper
  `LabDefinitionInvariants.AssertHold` (the record checks none at runtime): both ids exist and
  are **Integer** parameters (a Real end could fail `Holds` by one ulp at `Max / other`, and
  LAB03 needs none - default proposed by tech-lead); both ends have `Min > 0`;
  `Max >= first.Min * second.Max` and `Max >= first.Max * second.Min`, so an effective maximum
  never falls below a `Min`; the defaults satisfy every limit.
- `LabDefinition.Check(id, value, values)` returns `ParameterCheck.ConstraintViolated` when a
  limit on `id` breaks; `Violations` reports both ends of a broken limit, as for a `Constraint`.
- `public double EffectiveMax(string id, ParameterValues values)`: the parameter's `Max`, lowered
  for every applying limit on `id` to `floor(limit.Max / other)`; when `id` does not apply, or no
  limit on it applies, it is `Max`; an unknown id throws. For LAB03 it gives `n`'s maximum `min(500, floor(2 000 000 / R))` and
  `reps`' maximum `min(20 000, floor(2 000 000 / n))`.
- `LabLink.Parse`: constraints and limits are resolved in one fixed-point loop (extending
  `ResolveConstraints`): a broken constraint resets its ends as today; a broken limit resets
  `SecondId` to its default when it came from the query, else `FirstId` when it came from the
  query, and rejects that key (ENG-42); repeat until nothing changes. The invariants make the
  defaults satisfy everything, so the loop settles. LAB03 names `n` first and `reps` second, so
  `?n=500&reps=20000` opens `n = 500`, `R = 4 000` with `reps` rejected
  (`500 * 4 000 = 2 000 000`). In LAB03 only a link carrying both keys can break the limit, since
  the largest `n` times the default R is exactly the limit. Decided by
  tech-lead; the rule is product-owner's (DEC-59). `LabLink.Format` is unchanged.

### LAB03 (`Labs/Lab03/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab03` (static) | `const string Id = "lab03"`; `const string Slug = "central-limit-theorem"`; `const string StreamName = "obs"`; `const string ProgressUnit = "replicate"`; `const int WorkLimit = 2_000_000`; `const int WorkWarningLevel = 200_000`; `const double ZRange = 4`; `const double TargetBinWidth = 0.2`; `const int ContinuousBinCount = 40`; `static LabDefinition Definition`; parameter-id constants |
| `Lab03Distribution` (enum) | `Normal`, `Uniform`, `Exponential`, `Binomial`, `Poisson` (choice indexes 0-4) |
| `Lab03Show` (enum) | `Z`, `Mean` |
| `Lab03Parameters` (`sealed record`) | `Distribution`, `Mu`, `Sigma`, `A`, `B`, `ExponentialRate`, `PoissonRate`, `Trials`, `Probability`, `Observations` (n), `Replicates` (R), `Show`; `static Lab03Parameters From(ParameterValues values)` with the `Lab02Parameters.From` rules; `ParameterValues ToValues()` |
| `Lab03Bins` (`sealed record`) | `double Lower`; `double Upper`; `int Count`; `double Width`; `bool IsLattice`; `double LatticeSpacing` (`h`; 0 when not a lattice); `int PointsPerBin` (`k`; 0 when not a lattice); `double ToRawMean(double z)` (`mu + sigma * z / sqrt(n)`); `static Lab03Bins For(Lab03Parameters parameters)` |
| `Lab03Moments` (`sealed record`) | `Estimate Mean`; `Estimate StandardDeviation`; `Estimate Skewness`; `Estimate ExcessKurtosis` |
| `Lab03Theory` (`sealed record`) | `double ZMean` (0); `double ZStandardDeviation` (1); `double ZSkewness` (`g1 / sqrt(n)`); `double ZExcessKurtosis` (`g2 / n`); `double SourceMean` (mu); `double SourceStandardDeviation` (sigma); `double SourceSkewness` (g1); `double SourceExcessKurtosis` (g2); `double MeanStandardError` (`sigma / sqrt(n)`); `ContinuousDistribution? Continuous`; `DiscreteDistribution? Discrete` (exactly one set, for the source view); `static Lab03Theory For(Lab03Parameters parameters)` |
| `Lab03Run` (`sealed class`, no interface, mutable, single owner) | `Lab03Run(Lab03Parameters parameters, Seed seed)`; `static Lab03Run Unfilled(Lab03Parameters parameters, Seed seed)`; `void Retarget(...)`; `void Update(...)`; `int Fill(int target, int maxItems)`; `int Max` (= R); `int Ready`; `bool IsComplete`; `Lab03Parameters Parameters`; `Seed Seed`; `int Observations`; `int Replicates`; `Lab03Bins Bins`; `double Observation(int replicate, int j)`; `double Z(int replicate)` for a replicate below `Ready`; `Lab03Snapshot Snapshot(int progress)`; `Lab03Snapshot Provisional(int progress)` |
| `Lab03Snapshot` (`sealed class`) | `int Progress`; `int Prefix`; `bool IsProvisional => Prefix < Progress`; `Lab03Bins Bins`; `ContinuousHistogram Histogram` (a copy the caller owns: counts, below, above, total over `Z_1 .. Z_Prefix`); `Lab03Moments Z`; `Lab03Moments RawMeans`; `Lab03Theory Theory` |

Indexes are 0-based in code: replicate `r` in code is doc 04's replicate `r + 1`, and stream item
`r`; observation `j` in code is the `(j + 1)`-th uniform of its replicate.

`Lab03Moments` for the raw means is the affine image of Z's: mean `mu + MeanStandardError *
mean(Z)`, standard deviation `MeanStandardError * sd(Z)`, skewness and excess kurtosis equal to
Z's (scale-free), each undefined exactly when Z's is, with the same reason.

**Progress contract.** The progress unit is the replicate. `Ready` is the number of leading
replicates whose Z has been folded into the accumulators for the current inputs; `Max` = R.
`Fill(target, maxItems)` raises `Ready` towards `min(target, Max)` in replicate order: replicate
`r` costs `max(0, n - valid(r))` observations plus 1 fold, and `Fill` stops after the last
replicate that fits within `maxItems` (so any progress needs `maxItems >= n + 1` at worst). A
negative argument throws `ArgumentOutOfRangeException`; when the next replicate does not fit
within `maxItems`, `Fill` computes nothing for it (no partial observation work) and returns
`Ready` unchanged. `Retarget` computes no observation - an `R` shrink below `Ready` refolds at
most 999 retained Z from a checkpoint - and leaves the run unchanged when it throws: the
distribution, the `Bins` and the empty `ContinuousHistogram` (whose constructor can throw) are
built before any state changes, as `Lab01Run.Retarget` does. `Unfilled` creates a run retargeted to its inputs with
`Ready = 0` and no buffer allocated. `Update` is `Retarget` then `Fill(Max, int.MaxValue)`, and
the constructor leaves the run complete.

**Snapshots.** `Snapshot(p)` requires `p` in `0..R` (`ArgumentOutOfRangeException`) and `p <=
Ready` (`InvalidOperationException`). `Provisional(p)`, for `p` in `0..Max`, is the snapshot at
`min(p, Ready)` with `Progress = p` and `Prefix = min(p, Ready)`; it equals `Snapshot(p)` when
`p <= Ready`. Every snapshot returns fresh objects the caller owns. `Z(r)` and
`Observation(r, j)` throw `ArgumentOutOfRangeException` outside `0..R-1` and `0..n-1`, and
`InvalidOperationException` for `r >= Ready`.

### LAB03 definition

Path `/labs/central-limit-theorem` (a slug is the title lowercased and hyphenated, DEC-48).
Progress unit `replicate`; the size parameter for progress is `reps`. Parameters, in this order
(DEC-59, product-owner; keys checked by tech-lead):

| Id | Key | Kind | Class | Range | Default | Applies when `dist` is |
|---|---|---|---|---|---|---|
| `dist` | `dist` | Choice `normal` `uniform` `exp` `binom` `pois` | Structure | 0 .. 4 | 2 (`exp`) | always |
| `mu` | `mu` | Real | Model | -10 .. 10 | 0 | normal |
| `sigma` | `sigma` | Real | Model | 0.05 .. 5 | 1 | normal |
| `a` | `a` | Real | Model | -10 .. 10 | 0 | uniform |
| `b` | `b` | Real | Model | -10 .. 10 | 1 | uniform |
| `exp-rate` | `lambda` | Real | Model | 0.1 .. 5 | 1 | exp |
| `binom-trials` | `m` | Integer | Model | 1 .. 200 | 20 | binom |
| `binom-p` | `p` | Real | Model | 0.01 .. 0.99 | 0.3 | binom |
| `pois-rate` | `lambda` | Real | Model | 0.1 .. 50 | 4 | pois |
| `n` | `n` | Integer | Size | 1 .. 500 | 1 | always |
| `reps` | `reps` | Integer | Size | 1 .. 20 000 | 4 000 | always |
| `show` | `show` | Choice `z` `mean` | View | 0 .. 1 | 0 (`z`) | always |

- Constraint `(a, b, 0.01)` as LAB01; product limit `ProductLimit("n", "reps", 2 000 000)`.
- The catalogue rows are LAB01's ids and keys (DEC-29), except Binomial `p`'s range, so every
  source has `sigma > 0` at every value (LAB03-2). `v`, `s`, `t` follow DEC-29; `t` is in `0..R`.
- `Lab03.WorkWarningLevel` = 200 000 is the initial ENG-63 level (R1); no curated item sets
  `n * R` above it (DEC-56's rule).

**Presets** (DEC-60, product-owner): each sets only the source and its parameters and keeps `n`,
`reps`, `show`, seed and progress - LAB01's five, same ids and values: `bell-curve` (Normal 0, 1),
`flat` (Uniform 0, 1), `waiting-times` (Exp 1), `coin-flips` (Bin 20, 0.5), `rare-events`
(Pois 1.5).

**Try this** (DEC-60, product-owner): each sets only the listed values, keeps the seed, and ends
at progress *End* (the new R):

| Id | Sets | n x R |
|---|---|---|
| `try-drag-n` | Exp, `lambda` 1, `n` 1, `reps` 4 000 | 4 000 |
| `try-normal-in` | Normal, `mu` 0, `sigma` 1, `n` 1, `reps` 4 000 | 4 000 |
| `try-uniform-fast` | Uniform, `a` 0, `b` 1, `n` 5, `reps` 4 000 | 20 000 |
| `try-rare-events` | Bin, `m` 1, `p` 0.01, `n` 30, `reps` 4 000 | 120 000 |
| `try-raw-means` | Exp, `lambda` 1, `n` 50, `reps` 4 000, `show` mean | 200 000 |

`try-drag-n` comes first: its text (Q-014) asks the learner to drag `n` to 50, the signature
interaction of doc 04. "Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB03 generation,
added without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB03 generation

1. **Base uniforms** (ENG-10, ENG-31). One generator per replicate (decided by tech-lead):
   observation `j` of replicate `r` (both 0-based) is the `(j + 1)`-th `NextUniform()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab03", "obs"), (ulong)r))`. The
   run keeps each replicate's generator state and its drawn count, so growing `n` continues the
   stream. The same uniform serves every distribution and parameter value.
2. **Standard forms** (ENG-16; repeated, not shared - decided by tech-lead). Affine families use a
   standardised value `s(u)` with a known mean `m0` and deviation `d0`: Normal `Normal.InverseCdf(u)`,
   0, 1; Uniform `u`, 0.5, `Math.Sqrt(1.0 / 12)`; Exponential `-Math.Log(1 - u)`, 1, 1. Binomial and
   Poisson use the observation `FromUniform(u)` (an `int`) of the current `*Distribution`.
   `Observation(r, j)` is the current distribution's `FromUniform(u)`.
3. **Buffers** (default proposed by tech-lead). Per replicate two jagged `double[]` buffers, grown
   to `max(n, min(2 * length, 500))` like `Lab02Run.EnsureCapacity`:
   - `u`, the uniforms;
   - `c`, the prefix values: for an affine family the Welford running mean of `s` (`mean += (s -
     mean) / (j + 1)`, so `c[j]` is the mean of `s_0 .. s_j`, bitwise `RunningStatistics.Mean`);
     for Binomial and Poisson the integer prefix sum `S_j = x_0 + ... + x_j`, held exactly in a
     `double` (at most `n` times the largest draw, about 500 x 200, far below 2^53).

   No standardised or observations buffer is kept. Replicates beyond the current R and entries
   beyond `n` are kept for a regrow; per-replicate fixed arrays of 20 000 hold the generators, the
   drawn counts and the valid `c` counts. Worst ever: replicate `r`'s capacity is at most
   `min(500, 2 * floor(2 000 000 / (r + 1)))`, about 7.7 M entries per buffer, 123 MB for both;
   steady state at `n * R = 2 M` is 32 MB; generator state 640 KB.
4. **Z** (decided by tech-lead). With `c = c[n - 1]` of replicate `r`:
   - affine families: `Z_r = Math.Sqrt(n) * (c - m0) / d0`;
   - Binomial and Poisson: `Z_r = (S - n * mu) / (sigma * Math.Sqrt(n))`, `mu = Mean`,
     `sigma = Math.Sqrt(Variance)` of the current `*Distribution`, so a discrete Z lies within a
     few ulps of `(S - n mu) h`, and its bin is the one the integer `S` gives.

   Consequences: a model change on an affine family changes no Z (only the raw means and the
   source view move); the observation form `sqrt(n) * (mean(X) - mu) / sigma` agrees within
   absolute 1e-9 at the range corners (it loses precision by cancellation, so not 1e-12). At
   `n = 1`, `Z_r` is the standardised source value `(X - mu) / sigma` (LAB03-4's "at n = 1 the
   histogram is the standardised source itself").
5. **Fill** (decided by tech-lead). For each replicate in order from `Ready`: extend `u` and `c`
   to `n` (counting the observations computed), compute `Z_r`, and fold it into the live
   accumulators - a `ContinuousHistogram` over `Bins` and a `RunningMoments` - counting 1 item.
   Every 1 000 replicates it writes a checkpoint (an exact `Copy()` of both accumulators; 21
   slots), as `Lab01Run` does (`Lab01Run.cs`, `CheckpointInterval`). Checkpoint `j` is valid
   while `j * 1 000 <= Ready`; `Fill` rewrites it whenever it passes `j * 1 000` again. Whenever
   `Ready` drops to 0 (a seed, distribution, discrete-model or `n` change) the accumulators are
   recreated over the new `Bins` (which depend on `n`, mu and sigma for a discrete source) and
   checkpoint 0 is rewritten.
6. **Bins** (`Lab03Bins.For`; default proposed by tech-lead, DEC-60):
   - continuous sources: `[-4, 4]` in 40 bins of 0.2; `IsLattice` false;
   - discrete sources: `h = 1 / (sigma * Math.Sqrt(n))`;
     `k = max(1, (int)Math.Ceiling(0.2 * sigma * Math.Sqrt(n) - 1e-9))` (the smallest whole
     multiple of `h` that is at least 0.2); `w = k * h`. Anchor `Sc = (long)Math.Floor(n * mu +
     0.5)`, `A = Sc - (k - 1) / 2` (integer division), so for odd `k` one bin is centred on the
     lattice point nearest Z = 0. The supported sums inside the window are
     `Slo = max(0, ceil(n * mu - 4 / h))` and `Shi = min(supportMax, floor(n * mu + 4 / h))`,
     `supportMax = n * m` for Binomial and unbounded for Poisson. Groups run from
     `gLo = floorDiv(Slo - A, k)` to `gHi = floorDiv(Shi - A, k)`; `Lower = (A + gLo * k - 0.5 -
     n * mu) * h`, `Upper = (A + (gHi + 1) * k - 0.5 - n * mu) * h`, `Count = gHi - gLo + 1`.
     Every edge is on a half-integer sum, so every lattice point is `h / 2` from the nearest
     edge and `ContinuousHistogram`'s evenly spaced edges assign it exactly.
   - The outer edges may reach past +-4 by less than one bin. `Count` is at least 1 (by
     Chebyshev at least 15/16 of the mass lies in [-4, 4]) and at most 42. Bin Bin(1, 0.01) at
     `n = 1` has `h` about 10.05 and one bin from about -5.13 to 4.92.
   - Raw means use the same counts with edges mapped by `ToRawMean`.
   - Values outside go to `Below` / `Above` (ENG-52) and count in the total.
7. **Theory** (`Lab03Theory`; decided by tech-lead): from the current `*Distribution` -
   `SourceMean = Mean`, `SourceStandardDeviation = Math.Sqrt(Variance)`, `SourceSkewness` and
   `SourceExcessKurtosis` from the new members; `ZSkewness = g1 / Math.Sqrt(n)`,
   `ZExcessKurtosis = g2 / n` (exact for the mean of n i.i.d. draws); `MeanStandardError =
   sigma / Math.Sqrt(n)`. `Lab03Theory.For(parameters)` needs no run and equals a snapshot's
   `Theory` for the same parameters.
8. **Snapshot** at `p`: the accumulators at `p` - from the live ones when `p == Ready`, else from
   a copy of checkpoint `floor(p / 1 000)` plus at most 999 replicates folded in order - so every
   value equals a refold from 0. At `p = 0` the histogram is empty (its frequencies and shares
   undefined, `NeedsAtLeastObservations(1)`) and every moment is undefined with its count reason.
   A snapshot is computed whatever `show` is (a View parameter).
9. **Updates** (ENG-12, ENG-13, ENG-15) through `Retarget` (then `Fill`) or `Update` (decided by
   tech-lead):
   - **Seed changed**: every generator, drawn count and `c` count is reset; `Ready` = 0.
   - **Distribution changed**: every retained `c` is invalidated; `u` is kept; `Ready` = 0.
   - **Model change**: affine family - nothing is rebuilt and `Ready` is unchanged (no Z moves; the
     raw moments and theory follow the new parameters); Binomial or Poisson - every retained `c`
     is invalidated and rebuilt from the same `u`, `Ready` = 0.
   - **`n` changed**: `c` stays valid up to `min(n_old, n_new)`; `Ready` = 0 and the
     accumulators refold (a discrete source's bins also depend on `n`). A shrink computes no
     observation; a grow appends observations to every replicate's stream.
   - **`R` grown**: `Ready` unchanged; new replicates get generators for their stream items.
   - **`R` shrunk**: below `Ready`, `Ready = R` and the accumulators step back to it from their
     checkpoint (as `Lab01Run` steps back on a shrink); to or above `Ready`, nothing changes.
   - **View change** (`show`): nothing is rebuilt; `Ready` unchanged.

   A seed, distribution or discrete-model change also invalidates retained replicates beyond R
   and entries beyond `n`. After any sequence of updates the run gives the same values as a new
   run with the final inputs. Clamping progress after an `R` change is the page's job (ENG-13).

## Acceptance

Tolerances and fixtures are Q-003's and Q-005's: integer-derived values bit-exact; values through
`System.Math` at relative 1e-12, or absolute 1e-12 near zero.

- **Golden values** from this implementation, seed `3f9a01c2`, for each source's defaults at
  `(n, R)` = (1, 4 000) and (5, 4 000), pinned as engine v1: each pins `Z(r)` for `r` = 0, 1 and
  3 999, `Observation(r, j)` with `r > 0` and `j > 0` (at `n = 5`), the histogram's counts, below
  and above, and `Z` moments, at progress 1, 2, 1 000 and 4 000.
- **Golden margin first** (`08-Testing-Strategy.md`): each discrete golden run first asserts that
  no base uniform it uses lies within 1e-9 of a CDF step, and every golden run that pins counts
  asserts that no Z lies within 1e-9 of a bin edge.
- **Statistical test** (3.8, LAB03-5): Exponential `lambda` 1, `n = 5`, `R = 20 000`, seeds
  0..49. For each of the mean, standard deviation and skewness of Z, the mean of the 50 values lies
  within 4 x (their sample SD / sqrt(50)) of 0, 1 and `2 / sqrt(5)`.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

RunningMomentsTests
- Add_NonFinite_Throws
- Mean_IsBitwiseRunningStatisticsMean
- Variance_EqualsRunningStatisticsWithinTolerance
- Skewness_KnownSample_IsAdjustedFisherPearsonG1
- ExcessKurtosis_KnownSample_IsAdjustedG2
- Estimates_BelowTheirCounts_AreUndefinedNeedingOneTwoThreeFour
- SkewnessAndKurtosis_AllValuesEqual_AreUndefinedNoSpread
- SkewnessAndKurtosis_BelowCountAndNoSpread_CountReasonWins
- Copy_IsIndependent

DistributionMomentsTests                                   (Distributions/)
- SkewnessAndExcessKurtosis_EachCatalogueDistribution_MatchTheCatalogueFormulas
- SkewnessAndExcessKurtosis_DegenerateBinomial_Throw

ProductLimitTests                                          (project root, next to LabDefinitionTests)
- Holds_ProductAtOrBelowMax_IsTrue
- Check_ProductOverTheLimit_IsConstraintViolated
- Check_NonApplyingEnd_LimitNotChecked
- Violations_ProductOverTheLimit_ReportsBothEnds
- EffectiveMax_LowersToFloorOfLimitOverTheOther
- EffectiveMax_WithoutLimits_IsTheParameterMax
- EffectiveMax_LimitEndNotApplying_IsTheParameterMax
- EffectiveMax_UnknownId_Throws
- Parse_LimitBrokenFirstFromQuerySecondDefault_ResetsFirst          (synthetic two-parameter definition)

LabDefinitionTests
- Defaults_Lab03_AreTheTableDefaults
- Lab03_DefinitionInvariants_Hold
- Lab03_SlugAndKeys_AreTheDecidedValues
- Lab03_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab03_NoCuratedItem_IsAboveTheWorkWarningLevel
- Lab03_EveryApplyingRangeCorner_HasPositiveSigma                       (LAB03-2)
- Check_Lab03UniformNarrowerThanMinGap_IsConstraintViolated
- Lab01AndLab02_HaveNoProductLimits

PresetTests
- ApplyTo_EveryLab03Preset_SetsOnlyTheSourceAndItsParameters
- ApplyTo_EveryLab03PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                         (Links/)
- Format_Lab03Defaults_IsVersionAndSeedOnly
- Format_Lab03ShowMean_WritesShow
- Format_Lab03OverTheProductLimit_Throws

LabLinkParseTests                                          (Links/)
- Parse_Lab03FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab03OverTheProductLimit_ResetsRepsAndRejectsIt
- Parse_Lab03ConstraintAndLimitBothBroken_ResetsEachAndRejectsBothKeys
- Parse_Lab03BinomialPOutsideItsRange_IsRejected                         (LAB03-2)

Lab03ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidApplyingValues_Throws
- From_OverTheProductLimit_Throws
- From_InvalidNonApplyingValues_AreCarriedNotChecked
- ToValues_From_RoundTrips

Lab03BinsTests
- For_ContinuousSource_IsMinusFourToFourInFortyBins
- For_DiscreteSource_WidthIsSmallestLatticeMultipleAtLeastPointTwo
- For_DiscreteSource_EveryEdgeIsHalfASpacingFromTheLattice
- For_DiscreteSourceOddK_ABinIsCentredOnTheLatticePointNearestZero
- For_DiscreteSourceEvenK_EdgesStayOnHalfIntegerSums
- For_BinomialOneTrialPOneHundredthNOne_IsOneWideBin
- For_DiscreteSource_CountIsBetweenOneAndFortyTwo
- For_DiscreteSourceAtSupportEdge_GroupsClampToSupport
- ToRawMean_IsMuPlusSigmaZOverRootN

Lab03RunTests
- Observation_ReplicateR_ReadsTheLab03ObsStreamRInOrder
- Observation_BeyondReady_Throws
- Z_AffineFamilies_AgreeWithObservationForm                               (LAB03-1)
- Z_Discrete_IsExactlyOnTheLattice                                        (LAB03-1)
- Z_NEqualsOne_EqualsStandardisedCatalogueValue                           (LAB03-1, LAB03-4)
- Z_OutOfRangeOrBeyondReady_Throws
- Snapshot_EachSourceDefault_MatchesPinnedV1GoldenValues
- Snapshot_ProgressZero_HistogramEmptyAndMomentsUndefined
- Snapshot_HistogramCountsAndMoments_AreOverTheFirstPReplicates
- Snapshot_RawMeans_AreTheAffineImageOfZ
- Snapshot_AllZEqual_SkewnessAndKurtosisNoSpreadForZAndRawMeans
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot                 (ENG-02, ENG-03)
- Snapshot_Theory_MatchesTheCatalogueOverRootN
- TheoryFor_EqualsSnapshotTheory
- Provisional_AtOrBelowReady_EqualsSnapshot
- Provisional_PrefixIsReadyProgressIsP
- Provisional_OutsideZeroToMax_Throws
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_InChunksOfAnySize_EqualsUpdate
- Fill_NegativeArguments_Throw
- Fill_MaxItemsBelowOneReplicateCost_ComputesNothing
- Constructor_LeavesRunComplete
- Unfilled_ReadyIsZeroAndComputesNothing
- Unfilled_ThenFill_EqualsUpdate
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged
- Retarget_ReplicatesShrunkBelowReadyDuringPartialFill_EqualsNewRun
- Retarget_ObservationsChangeAfterCheckpoints_SnapshotsEqualNewRun
- Retarget_DuringPartialFill_SupersedesOldInputs
- Retarget_AffineModelChange_KeepsReadyAndEveryZ                          (ENG-12)
- Retarget_DiscreteModelChange_ResetsReadyToZero
- Retarget_SeedOrDistributionChange_ResetsReadyToZero
- Retarget_ObservationsChange_ResetsReadyAndComputesOnlyNewObservations
- Retarget_ReplicatesGrown_KeepsReady
- Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR
- Retarget_ViewChange_RebuildsNothingAndKeepsReady
- Update_ObservationsChange_KeepsRAndTheFirstMinObservations              (LAB03-3, ENG-13)
- Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots           (ENG-13)
- Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots             (ENG-13)
- Update_ModelChange_KeepsTheSameUniforms                                 (ENG-12)
- Update_DistributionSwitch_ReusesTheSameUniforms                         (ENG-15)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs                 (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndZIsFinite
- Snapshot_ExponentialNFiveTwentyThousandReplicates_MeanSdSkewnessOver50SeedsWithinFourStandardErrors (LAB03-5)
```

`Update_ParameterRangeCorners_DoNotThrowAndZIsFinite` runs Normal `mu` +-10 `sigma` 0.05; Uniform
at the minimum gap at -10 and 10; Exponential `lambda` 0.1 and 5; Binomial `m` 1 and 200 with `p`
0.01 and 0.99; Poisson `lambda` 0.1 and 50; each at `(n, R)` = (1, 1), (500, 4 000) and
(100, 20 000). `Z_Discrete_IsExactlyOnTheLattice` asserts `|Z * sigma * sqrt(n) + n * mu - S| <=
1e-9` and that the histogram bin equals the bin computed from the integer `S`.
`Snapshot_AllZEqual_SkewnessAndKurtosisNoSpreadForZAndRawMeans` uses Bin `m` 1, `p` 0.01, `n` 1
at a seed and R where every draw is 0, asserted as a precondition. `Lab03_DefinitionInvariants_Hold`
covers the limit invariants added to `LabDefinitionInvariants.AssertHold`. LAB03-4 (the explanation) and the display of the bins and overlays are Q-014's
acceptance. LAB01's and LAB02's tests keep passing unchanged.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: LAB03's generation (one generator per replicate,
  prefix means or integer prefix sums per replicate, Z in standardised form, checkpointed
  accumulators); `RunningMoments`; `NoSpread`; `ProductLimit` and `EffectiveMax`; the catalogue
  distributions' skewness and excess kurtosis; the catalogue transforms are repeated per lab by
  decision (Q-010 open question 5 closed).
- `08-Testing-Strategy.md`, numeric tests: the bias-adjusted moment estimators and their fixture
  method; the lattice-edge margin.
- Product spec (a task): the LAB03 section of `04-labs-probability-statistics.md` gains "Path:
  /labs/central-limit-theorem (DEC-59)", prerequisites and time (DEC-59), a *URL keys* table in
  LAB02's format, the product limit's link rule, the bins rule, presets and Try this; its
  *Readouts* table states the raw-means theory (mu, sigma/sqrt(n)) and the undefined thresholds.
  Doc 03's ENG-40 example becomes `/labs/central-limit-theorem?v=1&s=3f9a01c2&dist=exp&lambda=1.5&n=12&reps=2000`
  (main agent: the example used a path and a key that do not exist; `reps=2000`, not the default 4 000, which ENG-40 would omit - found in task 8).

## Plan

Engine only, inside out: the moments type, the distribution moments and the product limit first
(independent), then the LAB03 definition and its link, then the bins, then the run with its
snapshot, then the pinned values; the product spec text in parallel. No `*.Sdk`, no endpoint, no
migration, no deployment order.

- **One-way doors**: the `ProductLimit` link rule (task 3), the LAB03 link keys (task 4), engine v1
  LAB03 generation and bins (tasks 5, 6), pinned by the golden test (task 7).
- **Order constraints.** This spec's PR merges only after the Q-014 spec has passed `/spec-review`
  (DEC-58). Q-012 runs in parallel on its own branch and touches no LabEngine file.
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `LabLinkFormatTests.cs`,
  `LabLinkParseTests.cs` gain LAB03 methods in task 4 only; `LabDefinition.cs`, `LabLink.cs` and
  `LabDefinitionInvariants.cs` change in task 3 only; `Lab03Run.cs` in tasks 6 and 7 (7 adds tests
  only).
- **Waves**: {1, 2, 3, 8} -> {4} -> {5} -> {6} -> {7}.

## Tasks

- [x] 1. `NoSpread` in `UndefinedReason.cs` (and the `NeedsAtLeastObservations` comment) and
  `RunningMoments`. Tests: `Add_NonFinite_Throws`, `Mean_IsBitwiseRunningStatisticsMean`,
  `Variance_EqualsRunningStatisticsWithinTolerance`, `Skewness_KnownSample_IsAdjustedFisherPearsonG1`,
  `ExcessKurtosis_KnownSample_IsAdjustedG2`,
  `Estimates_BelowTheirCounts_AreUndefinedNeedingOneTwoThreeFour`,
  `SkewnessAndKurtosis_AllValuesEqual_AreUndefinedNoSpread`,
  `SkewnessAndKurtosis_BelowCountAndNoSpread_CountReasonWins`, `Copy_IsIndependent`. - Depends on: none
- [x] 2. `Skewness` and `ExcessKurtosis` on `ContinuousDistribution`, `DiscreteDistribution` and the
  five catalogue classes. Tests: `SkewnessAndExcessKurtosis_EachCatalogueDistribution_MatchTheCatalogueFormulas`,
  `SkewnessAndExcessKurtosis_DegenerateBinomial_Throw`. - Depends on: none
- [x] 3. `ProductLimit`, `LabDefinition.ProductLimits`, `Check`/`Violations`/`EffectiveMax`, the
  joint fixed-point resolution in `LabLink.Parse`, and the limit invariants in
  `LabDefinitionInvariants.AssertHold`. Tests: `Holds_ProductAtOrBelowMax_IsTrue`,
  `Check_ProductOverTheLimit_IsConstraintViolated`, `Check_NonApplyingEnd_LimitNotChecked`,
  `Violations_ProductOverTheLimit_ReportsBothEnds`, `EffectiveMax_LowersToFloorOfLimitOverTheOther`,
  `EffectiveMax_WithoutLimits_IsTheParameterMax`, `EffectiveMax_LimitEndNotApplying_IsTheParameterMax`,
  `EffectiveMax_UnknownId_Throws`, `Parse_LimitBrokenFirstFromQuerySecondDefault_ResetsFirst`.
  **One-way door: the limit's link rule.** - Depends on: none
- [x] 4. LAB03 definition and link: `Lab03` (ids, slug, stream, limits, levels, `Definition` with
  presets and Try this), `Lab03Distribution`, `Lab03Show`, `Lab03Parameters`. Tests:
  `Defaults_Lab03_AreTheTableDefaults`, `Lab03_DefinitionInvariants_Hold`,
  `Lab03_SlugAndKeys_AreTheDecidedValues`, `Lab03_PresetsAndTryThis_HaveTheDecidedIdsAndValues`,
  `Lab03_NoCuratedItem_IsAboveTheWorkWarningLevel`, `Lab03_EveryApplyingRangeCorner_HasPositiveSigma`,
  `Check_Lab03UniformNarrowerThanMinGap_IsConstraintViolated`, `Lab01AndLab02_HaveNoProductLimits`,
  `ApplyTo_EveryLab03Preset_SetsOnlyTheSourceAndItsParameters`,
  `ApplyTo_EveryLab03PresetAndTryThis_FromAnyPresetState_IsValid`,
  `Format_Lab03Defaults_IsVersionAndSeedOnly`, `Format_Lab03ShowMean_WritesShow`,
  `Format_Lab03OverTheProductLimit_Throws`, `Parse_Lab03FormattedLink_RoundTripsWithNoRejectedKey`,
  `Parse_Lab03OverTheProductLimit_ResetsRepsAndRejectsIt`,
  `Parse_Lab03ConstraintAndLimitBothBroken_ResetsEachAndRejectsBothKeys`,
  `Parse_Lab03BinomialPOutsideItsRange_IsRejected`, `From_Defaults_IsTheTypedDefaults`,
  `From_InvalidApplyingValues_Throws`, `From_OverTheProductLimit_Throws`,
  `From_InvalidNonApplyingValues_AreCarriedNotChecked`, `ToValues_From_RoundTrips`.
  **One-way door: the link keys.** - Depends on: 3
- [x] 5. `Lab03Bins` (continuous and lattice-aligned). Tests:
  `For_ContinuousSource_IsMinusFourToFourInFortyBins`,
  `For_DiscreteSource_WidthIsSmallestLatticeMultipleAtLeastPointTwo`,
  `For_DiscreteSource_EveryEdgeIsHalfASpacingFromTheLattice`,
  `For_DiscreteSourceOddK_ABinIsCentredOnTheLatticePointNearestZero`,
  `For_DiscreteSourceEvenK_EdgesStayOnHalfIntegerSums`,
  `For_BinomialOneTrialPOneHundredthNOne_IsOneWideBin`, `For_DiscreteSource_CountIsBetweenOneAndFortyTwo`,
  `For_DiscreteSourceAtSupportEdge_GroupsClampToSupport`, `ToRawMean_IsMuPlusSigmaZOverRootN`.
  - Depends on: 4
- [x] 6. `Lab03Run` with `Lab03Theory`, `Lab03Moments` and `Lab03Snapshot`: per-replicate
  generators, the `u`/`c` buffers, Z, the checkpointed accumulators, `Retarget`/`Fill`/`Ready`/
  `Unfilled`/`Update`, `Observation`, `Z`, `Snapshot`, `Provisional`, `Lab03Theory.For`. Tests: every
  `Lab03RunTests` name except the two in task 7. **One-way door: engine v1 LAB03 generation.**
  - Depends on: 1, 2, 5
- [x] 7. Pinned v1 golden values (margins first) and the LAB03-5 statistical test. Tests:
  `Snapshot_EachSourceDefault_MatchesPinnedV1GoldenValues`,
  `Snapshot_ExponentialNFiveTwentyThousandReplicates_MeanSdSkewnessOver50SeedsWithinFourStandardErrors`.
  **One-way door: the pinned values.** - Depends on: 6
- [x] 8. Product spec: the LAB03 section of `04-labs-probability-statistics.md` (path,
  prerequisites and time, URL keys, the limit's rules, bins, raw-means theory and undefined
  thresholds in *Readouts*, presets, Try this) and doc 03's ENG-40 example. No tests
  (documentation). - Depends on: none

## Open questions

Answered:

1. **Order and split.** Q-012, Q-013, Q-014 are the next three; Q-012 and Q-013 in parallel,
   Q-014's code after both merge; Q-013 merges only after the Q-014 spec has passed review; LAB03
   listed only when Q-014 merges. Default proposed by product-owner, order and parallelism decided
   by tech-lead - DEC-58.
2. **Link and model** (path, sources, Binomial `p` range, keys `reps` and `show`, the product
   limit's panel and link rules, prerequisites and time). Default proposed by product-owner -
   DEC-59. Follows DEC-29/DEC-48 patterns; the defaults sit exactly on the limit's edge at
   `n = 500`.
3. **Bins, readouts, presets, Try this.** Default proposed by product-owner - DEC-60; the lattice
   algorithm by tech-lead. A bin width of 0.2 gives 40 bins over [-4, 4]; lattice bins never alias.
4. **Generation and buffers** (one generator per replicate; `u` and `c` only; 123 MB worst).
   Default proposed by tech-lead. Stream layout as Q-010; no buffer LAB03 never reads.
5. **Z's normative form** (standardised for affine families, integer sum for discrete). Decided
   by tech-lead. Cancellation-free and lattice-exact.
6. **Progress and Ready** (replicate unit; `n` change refolds; `R` shrink steps back). Decided by
   tech-lead. Lab01's refold-counts-as-items and Lab02's last-completable-unit precedents.
7. **Snapshot method and estimators** (checkpoints every 1 000; `RunningMoments` with G1/G2;
   `NoSpread`). Decided by tech-lead (industry practice for the estimators: Joanes and Gill 1998).
   Their domains are exactly product-owner's thresholds of 3 and 4.
8. **Product limit placement** (`ProductLimit` on `LabDefinition`, `EffectiveMax`, link resets
   the second id). Decided by tech-lead. A LAB03-local rule could not reach link parsing.
9. **Work warning level** 200 000, retuned by Q-014's measurement. Default proposed by tech-lead.
10. **Shared catalogue transforms** - not extracted; Q-010 open question 5 closed. Decided by
    tech-lead.
11. **Source moments** on the distribution classes; a degenerate Binomial throws instead of
    returning `NaN`. Decided by tech-lead (placement), main agent (no `NaN`, the Q-003 rule).

12. **Spec review, 2026-10-17 (main agent and tech-lead), all applied.** Tech-lead: the LAB03
    "n from the query, default reps" link test is unbuildable (500 x 4 000 is on the limit) and
    moves to a synthetic definition; constraints and limits resolve in one fixed-point loop; the
    limit invariants live in `LabDefinitionInvariants`, ends Integer-only with `Min > 0` and
    products keeping `EffectiveMax` at or above `Min`; `ProductLimits` is a non-positional init
    property defaulting to `[]`; `Retarget` refolds on an `R` shrink and builds the bins first;
    checkpoint validity and reset are stated; `Fill` does no partial replicate; the discrete-Z
    wording and `FromUniform` corrected; eleven tests added. Main agent: the prefix-sum bound
    reworded; the Uniform minimum-gap check test added.

13. **A Binomial with `m = 0`** (found in task 2): its variance is also 0 and the formulas divide
    by it, so it throws like `p` in {0, 1}; the rule is "variance 0". Main agent: same reason as
    question 11, no engine value is `NaN`.

Open: none.
