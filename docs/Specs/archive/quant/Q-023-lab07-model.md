# Q-023 - LAB07 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-013, Q-015 and Q-018: it fixes a public URL format (the LAB07 link keys and the
product limit's link rule, ENG-40) and pins engine-versioned values (LAB07's two streams, the hit
test and both estimators, ENG-44). Those are one-way doors once a link has been shared. All of it
lives in the zone's engine library.

This spec is one of the four that close LAB06 and LAB07 (DEC-130, written by spec Q-021; product-owner,
numbering, order and ranges by tech-lead): **Q-021** LAB06 model, **Q-022** LAB06 page, **Q-023**
(this spec) LAB07 "Monte Carlo" - model, computation and link, no UI - and **Q-024** the LAB07 page.
Q-018 has merged; Q-023's code may merge only after the Q-024 spec has passed
`/spec-review` (DEC-100's rule); LAB07 is listed in the catalogue, the Labs menu and About only once
Q-024 merges (DEC-33). By the user's instruction of 2026-10-19 these specs are designed now and **no
code is written** until the user says so.

**Decision numbers.** Q-021 DEC-130..139, Q-022 DEC-140..154, Q-023 DEC-155..164, Q-024
DEC-165..179; an unused number stays unused (DEC-100). This spec uses DEC-155..158.

**The run member pattern** (Q-009, as `Lab04Run` and `Lab05Run` follow it): `Retarget`,
`Fill(target, maxItems)`, `Ready`, `Max`, `IsComplete`, `Update` (= `Retarget` then `Fill(Max,
int.MaxValue)`), `Snapshot(progress)` (requires `progress <= Ready`), `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)`. No shared interface is extracted.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB05 on `main` (`Labs/Lab01/` .. `Labs/Lab05/`).
LAB07 is defined in `docs/Quant/spec/04-labs-probability-statistics.md` (*LAB07 - Monte
Carlo*), and none of it exists:

- **No LAB07 definition.** Doc 04 names the parameters (N 1..1 000 000, estimator, R 1..1 000), the
  views, the readouts and LAB07-1..5; it has no path, no URL keys, no presets, no "Try this", no
  stream line and no joint limit on N x R. At its stated maxima the work is about 1e9 point pairs,
  which no browser computes within ENG-61; the other labs cap their total work (LAB03 and LAB05 at
  `n * R <= 2 000 000`).
- **No estimate of pi.** Nothing draws points on the unit square, counts hits under the quarter
  circle, sums the mean-value heights `4 sqrt(1 - U1^2)`, or tracks R independent replicate runs
  advancing point by point with the main run ("the replicate view fills in alongside", doc 04), so
  there is no `pi-hat`, no spread of `pi-hat` over replicates and no theoretical standard error.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab07/` (namespace `.Labs`), behind the existing banned-API
  analyzer, with no new project, no new package and no change to any existing production file.
- Given LAB07's parameters, a seed and a progress `k` (points), the library returns:
  - any main-run point `i` (its U1, U2, hit flag and mean-value height);
  - over the first `k` points of the main run: the hit count, `pi-hat` for the selected estimator,
    `abs(pi-hat - pi)`, and the running `pi-hat` at any `j <= k`;
  - over all R runs (the main run is run 1) at `k` points each: the mean and standard deviation of
    `pi-hat`, and the histogram of `pi-hat` in standard-error units;
  - the theory: `pi`, both per-point variances, the selected one, and the standard error
    `sqrt(v / k)`.

  Every value is undefined with a reason wherever it is undefined (`pi-hat` at `k = 0`, LAB07-1).
  Every generated value is bit-exact across devices: it uses only IEEE add, multiply, divide,
  compare and `Math.Sqrt`, never libm.
- `Lab07Run` follows the run member pattern with the point as its progress unit; `Fill` in chunks of
  any size and `Update` give the same values (LAB07-3).
- A LAB07 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab07.Definition`. A bad
  link opens the defaults for what it got wrong and names those keys (ENG-42); a link over
  `N * R <= 5 000 000` drops `reps` and names it. No valid link can make the run throw.
- Live parameters hold by construction: an estimator change draws nothing and keeps `Ready`; N and R
  are prefix-stable (ENG-13); a seed change keeps progress (ENG-15); the result depends only on the
  current inputs (ENG-02, ENG-03).
- The LAB07 section of doc 04 carries the path, URL keys, the product limit, the streams, preset ids,
  Try-this sets and the readouts' undefined thresholds (a task).
- Nothing is user-visible yet (Q-024). LAB01-LAB05's generated values do not change, their runs are
  untouched, and `EngineVersion.Current` stays 1.

## Out of scope

- **Everything on the page** (Q-024): the island and prerender, the three charts (square,
  convergence, spread), the first 20 000 points as dots and the density raster past them (DS-14,
  ENG-64; tech-lead: the raster is a cell-count grid built by Quant.Web's chart model from
  `Point(i)`), axes, the panel, readouts and their formatting and wording, the playback rate
  (1x = 1 000 points/s), copy (LAB07-4's explanation, preset and Try-this texts), catalogue card,
  menu, About.
- **The work warning display** (ENG-63) and the retuning of `Lab07.WorkWarningLevel`: Q-024.
- **Browser performance and memory measurement**: Q-024.
- **Other integrands or dimensions** (a general Monte Carlo integrator): not offered (doc 04 estimates
  pi only).

### Requirements on Q-024

- **R1, work warning, N\* and the default R.** `Lab07.WorkWarningLevel` starts at 100 000 pairs
  (`N * R`), DEC-53's floor, 100 000: the measured levels on `main` split (LAB02 and LAB04 100 000,
  LAB03 and LAB05 200 000) and a LAB07 main-run point costs more than a replicate pair, so the start
  takes the conservative row; the defaults and curated items are set for it. Q-024 measures N\* at x6
  by Q-020's method (task 11) on the 1-2-5 ladder from 100 000 to 1 000 000 - a `reps` flick
  from 1 to 1 000 at t = N, since an `n` flick fills nothing in LAB07 - probing 200 000, then 500 000
  and 1 000 000 on a pass or 100 000 on a fail, 3 repeats, at most three probes. The level becomes the
  largest passing probe, never below 100 000 (DEC-53); a failure at 100 000 is a finding. The default
  and curated sizes then take that row (product-owner):

  | Level | Default (n 20 000) reps | switch-estimator (n 2 000) reps | four-times-n (n 500 -> 2 000) reps | one-run-vs-many (n 1 000) reps | first-points (n 100) reps | many-points (n 100 000) reps | try-long-run n (reps 1) |
  |---|---|---|---|---|---|---|---|
  | 100 000 (initial) | 5 | 50 | 50 | 100 | 200 | 1 | 100 000 |
  | 200 000 | 10 | 100 | 100 | 200 | 200 | 2 | 200 000 |
  | 500 000 | 20 | 200 | 200 | 200 | 200 | 5 | 500 000 |
  | 1 000 000 | 50 | 200 | 200 | 200 | 200 | 10 | 1 000 000 |

  Each copy line that names a size (the Try this texts, the `many-points` label, the `try-long-run`
  text, the announcement example) takes the row's numbers. `n` changes only for `try-long-run`. This
  happens before LAB07 is listed, so no shared link changes meaning; the pinned golden values use
  explicit parameter sets, so none changes. A seed change at `N = 1 000 000, R = 5` is checked once
  against ENG-61 (the main-run path).
- **R2, fill plan.** A progress unit (one point) costs up to R items (one point pair per run):
  `FillPolicy` plans with R items per progress unit. An estimator change fills nothing.
- **R3, counters.** The page shows N, k and hits from the snapshot only (`Points`, `Hits`), never from
  the points it draws (LAB07-2).
- **R4, the spread histogram in standard-error units.** The engine's histogram is over
  `T = (pi-hat - pi) / sqrt(v_hit / k)` (*Domain*, item 6); the page maps a bin edge to `pi-hat` by
  `pi + edge * Snapshot.SpreadScale`. Both estimators use the hit-or-miss scale (product-owner: the
  same axis, so the mean-value estimator visibly narrows).
- **R5, the panel** reads `Lab07.Definition.EffectiveMax(id, values)` for the `n` and `reps` maxima
  and stops a drag there (Q-014's `LabControls.ProductStop`).
- **R6, the square** reads main-run points through `Lab07Run.Point(i)` (pure, any `i` in `0..N-1`);
  the raster past the first 20 000 points and its checkpoints are Quant.Web's.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB07 link
format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### LAB07 (`Labs/Lab07/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab07` (static) | `const string Id = "lab07"`; `const string Slug = "monte-carlo"`; `const string PointStreamName = "points"`; `const string ReplicateStreamName = "reps"`; `const string ProgressUnit = "point"`; `const int WorkLimit = 5_000_000`; `const int WorkWarningLevel = 100_000`; `const double SpreadRange = 4`; `const int SpreadBinCount = 40`; `static LabDefinition Definition`; parameter-id constants `PointsId`, `EstimatorId`, `ReplicatesId` |
| `Lab07Estimator` (enum) | `HitOrMiss = 0` (`hit`), `MeanValue = 1` (`mean`); the value is the choice index of `est` (as `Lab04Method`) |
| `Lab07Parameters` (`sealed record`) | `int Points` (N); `Lab07Estimator Estimator`; `int Replicates` (R); `static Lab07Parameters From(ParameterValues values)` with the `Lab04Parameters.From` rules (a broken product limit throws, as `Lab05Parameters`); `ParameterValues ToValues()` |
| `Lab07Point` (`readonly record struct`) | `double U1`; `double U2`; `bool Hit`; `double Height` (the mean-value height `4 sqrt(1 - U1^2)`) |
| `Lab07Theory` (`sealed record`) | `const double HitVariance` per-point variance of `4 1{hit}`, `pi (4 - pi)`; `const double MeanValueVariance`, `32 / 3 - pi^2` (both as C# constant expressions over `Math.PI`); `Lab07Estimator Estimator`; `double Pi` (`Math.PI`); `double VariancePerPoint` (the selected one); `Estimate StandardErrorAt(int k)` (`sqrt(VariancePerPoint / k)` for `k >= 1`; undefined with `NeedsAtLeastObservations(1)` at 0; a negative `k` throws `ArgumentOutOfRangeException`); `static Lab07Theory For(Lab07Parameters parameters)` (validates, then an internal `Of`, as `Lab04Theory`) |
| `Lab07Run` (`sealed class`, no interface, mutable, single owner) | `Lab07Run(Lab07Parameters parameters, Seed seed)`; `static Lab07Run Unfilled(Lab07Parameters parameters, Seed seed)`; `void Retarget(...)`; `void Update(...)`; `int Fill(int target, int maxItems)`; `int Max` (= N); `int Ready`; `bool IsComplete`; `Lab07Parameters Parameters`; `Seed Seed`; `int Points`; `int Replicates`; `Lab07Point Point(int i)`; `Estimate RunningEstimate(int k)`; `Lab07Snapshot Snapshot(int progress)`; `Lab07Snapshot Provisional(int progress)`; internal `ItemsComputed`, `PairsComputed` |
| `Lab07Snapshot` (`sealed class`) | `int Progress`; `int Prefix`; `bool IsProvisional => Prefix < Progress`; `int Points` (= `Prefix`); `int Hits`; `Estimate Estimate` (main run, selected estimator); `Estimate AbsoluteError`; `Estimate StandardError` (theory at `Prefix`); `Estimate ReplicateMean`; `Estimate ReplicateStandardDeviation`; `double SpreadScale` (`sqrt(HitVariance / Prefix)`, 0 at `Prefix` 0); `ContinuousHistogram Spread` (over T, a copy the caller owns); `Lab07Theory Theory` |

Indexes are 0-based in code: point `i` in code is doc 04's point `i + 1`; run 0 is the main run
(doc 04's "the run", product-owner's "replicate 1"); runs `1..R-1` are the other replicates.

**Accessors.** `Point(i)` is a pure function of the seed and `i`, for `i` in `0..N-1` regardless of
`Ready`; outside it throws `ArgumentOutOfRangeException`. It is not counted in `ItemsComputed`.
`RunningEstimate(k)` is the main run's `pi-hat` over points `0..k-1` for the selected estimator, `k`
in `1..Ready`; `k` outside `1..N` throws `ArgumentOutOfRangeException`, `k > Ready`
`InvalidOperationException` (as `Lab04Run.RunningCoverage`); it equals the snapshot's `Estimate` at
`Prefix = k`, in O(1).

**Progress contract.** Q-015's, with LAB07's names: the progress unit is the point; `Ready` is the
largest `k <= N` such that every run `0..R-1` has its first `k` points computed for the current seed;
`Max` = N. `Fill(target, maxItems)` raises `Ready` towards `min(target, Max)` one point at a time; the
point `Ready` costs one item for each run whose computed count equals `Ready`; it stops after the last
point that fits and computes nothing for one that does not; a negative argument throws. Within the
points that fit, runs may be advanced in any order (each run is independent), so `Ready`, the values
and `ItemsComputed` are those of the point-by-point rule. `Retarget` computes no point and changes
nothing when it throws (the violations and the theory are computed before any state changes).
`Unfilled` allocates no per-run buffer. `Update` is `Retarget` then `Fill(Max, int.MaxValue)`; the
constructor leaves the run complete.

**Snapshots.** `Snapshot(p)` requires `p` in `0..N` (`ArgumentOutOfRangeException`) and `p <= Ready`
(`InvalidOperationException`). `Provisional(p)`, for `p` in `0..Max`, is the snapshot at
`min(p, Ready)` with `Progress = p` (the ENG-14 prefix is the first `Ready` points of every run); it
equals `Snapshot(p)` when `p <= Ready`. Every snapshot returns fresh objects the caller owns.

### LAB07 definition

Path `/labs/monte-carlo`, title "Monte Carlo" (DEC-48's slug rule). Progress unit `point`; the size
parameter for progress is `n`. Parameters, in this order (DEC-155, product-owner; keys checked by
tech-lead):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `n` | `n` | Integer | Size | 1 .. 1 000 000 | 20 000 |
| `est` | `est` | Choice (`hit`, `mean`) | Model | - | `hit` |
| `reps` | `reps` | Integer | Size | 1 .. 1 000 | 5 |

- Every parameter always applies; no constraint; product limit `ProductLimit("n", "reps",
  5 000 000)` (Q-013's rule: `n`'s maximum `min(1 000 000, floor(5 000 000 / R))`, R's
  `min(1 000, floor(5 000 000 / N))`, a link over it drops `reps`, or `n` if `reps` was not in the
  link, with the ENG-42 notice). `v`, `s`, `t` follow DEC-29; `t` is in `0..N`.
- No view key: the square, the convergence and the spread are always shown.
- `Lab07.WorkWarningLevel` = 100 000 is the initial ENG-63 level (R1); no curated item and no
  default sets `N * R` above it (DEC-56's rule). Default seed `3f9a01c2` (DEC-21). The default `reps`
  is 5, the largest 1-2-5 value with 20 000 x R at or below the level (product-owner); doc 04's 200
  becomes 5 at close-out (DEC-155, DEC-56).
- **L = 5 000 000** (DEC-155; tech-lead's review): the largest total LAB02 ships (5 000 000 draws,
  measured 5.8-6.2 s at x6) and LAB06's limit, for a pair costing about one LAB02 draw; it allows the
  defaults and N = 1 000 000 at R <= 5; it may be raised later without breaking a link, never
  lowered.

**Presets** (DEC-156, product-owner; UX-16): `hit-or-miss` (sets `est` hit), `mean-value` (sets `est`
mean), `few-points` (sets `n` 1 000), `many-points` (sets `n` 100 000 and `reps` 1; R follows R1's
table); each keeps every other value, the seed and progress (clamped to N, ENG-13). From any state each
is valid: `few-points` gives at most 1 000 x 1 000, `many-points` 100 000. At `reps` 1 `many-points`
shows one run, so the replicate standard deviation reads "Needs at least 2 replicates." (DEC-158), as
`try-long-run` does.

**Try this** (DEC-157, product-owner, sizes included): each sets only the listed values, keeps the
seed, and ends at progress *End*, in this order. Sizes are for the initial level 100 000; Q-024's N\*
re-tunes them by R1's table (DEC-56):

| Id | Sets | N x R |
|---|---|---|
| `try-switch-estimator` | `est` hit, `n` 2 000, `reps` 50 (the text asks to switch to mean value: about 1.84x narrower) | 100 000 |
| `try-four-times-n` | `est` hit, `n` 500, `reps` 50 (the text asks to set N to 2 000: the spread halves) | 25 000 (100 000 after the text's change) |
| `try-one-run-vs-many` | `est` hit, `n` 1 000, `reps` 100 (LAB07-4: one run can be lucky) | 100 000 |
| `try-first-points` | `est` hit, `n` 100, `reps` 200 (`pi-hat` moves in steps of 4 / k) | 20 000 |
| `try-long-run` | `est` hit, `n` 100 000, `reps` 1 (one long run; the spread needs 2 replicates) | 100 000 |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB07 generation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB07 generation

1. **Main-run points** (decided by tech-lead, LAB01's per-item layout, doc 04 LAB01): point `i`
   (0-based) of run 0 uses the first and second `NextUniform()` of `new
   Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab07", "points"), (ulong)i))` as U1 and
   U2. Any point is computed directly from `i`, which `Point(i)` and the page's raster use.
2. **Replicate points** (decided by tech-lead, LAB03's layout): run `r` in `1..R-1` uses `new
   Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab07", "reps"), (ulong)r))`; its point
   `i` is the `(2i + 1)`-th and `(2i + 2)`-th `NextUniform()`. Item 0 of `"reps"` is never used, so
   run `r`'s points do not depend on R, and the runs are independent of each other and of run 0.
   **The main run is one of the R runs** (main agent, confirmed by tech-lead's review): the spread
   over R runs includes it, and the work is `N * R` pairs, not `N * (R + 1)`. A main-run point costs
   more than a replicate pair (a stream key and generator seeding per point, LAB01's layout); fill
   planning counts both as one item - see Q-024 rule 2.
3. **Per-point values.** `hit_i = u1 * u1 + u2 * u2 <= 1.0`, evaluated as written: two products and
   one sum, each rounded to double, no `Math.FusedMultiplyAdd` (WebAssembly has no implicit fused
   multiply-add and RyuJIT does not contract; the hit count is an integer, so a contraction could
   flip a point on the circle). `height_i = 4 * Math.Sqrt(1 - u1 * u1)` (`Math.Sqrt` is correctly
   rounded, not libm). Both are computed for every point of every run in one pass (tech-lead), so an
   estimator change computes nothing.
4. **Estimates.** Over the first `k` points of a run, `H_k` = the hit count (an integer) and `S_k` =
   the heights summed in point order from 0.0 by plain addition. `pi-hat` is `4.0 * H_k / k`
   (hit-or-miss) or `S_k / k` (mean value), undefined with `NeedsAtLeastObservations(1)` at `k = 0`
   (LAB07-1). Every value is therefore bit-exact on every device.
5. **Storage.** Run 0 keeps `int[] _hitsPrefix` and `double[] _heightPrefix` (`H_j`, `S_j` for every
   `j <= computed`, grown like `Lab04Run.EnsureCapacity` up to N + 1), so `RunningEstimate` and the
   snapshot read it in O(1): at most 12 MB at N = 1 000 000. Runs `1..R-1` keep a live state (the
   generator, `H`, `S`, the computed count) and a checkpoint every 32 points (a copy of the generator,
   `H` and `S`): 44 bytes per 32 pairs; one state at L holds about 7 MB of checkpoints. Since buffers
   never shrink, after any history run `r` holds at most `min(1 000 000, floor(5 000 000 / (r + 1)))`
   points, about 30 M pairs over runs `1..999`: about 41 MB of checkpoints plus run 0's 12 MB. The
   interval 32 is not normative (it changes no value) and Q-024 may tune it. Per run one count,
   `_computed[r]`, which an N or R change never lowers; only a seed change resets it. Runs beyond R
   keep their state for a regrow (Lab04Run's `_retained`). Buffers never shrink. Everything is within ENG-65's 256 MB.
6. **Spread.** At `k >= 1`, run `r`'s `pi-hat_r` (selected estimator) comes from run 0's prefix arrays
   or, for `r >= 1`, from its live state when `k = _computed[r]`, else from its checkpoint
   `floor(k / 32)` advanced `k mod 32` points on a copy of the generator (at most `31 (R - 1)` pairs
   per snapshot, not counted in `PairsComputed`). The snapshot
   folds, in run order `0..R-1`, `pi-hat_r` into a `RunningStatistics` (mean, and the standard
   deviation over R runs, which needs 2) and `T_r = (pi-hat_r - Math.PI) / SpreadScale` into a
   `ContinuousHistogram` on `[-4, 4]` in 40 bins of 0.2 with Below and Above (LAB03's rule, DEC-60),
   where `SpreadScale = Math.Sqrt(Lab07Theory.HitVariance / k)` for both estimators (product-owner).
   At `k = 0` nothing is folded: the mean and deviation are undefined with
   `NeedsAtLeastObservations(1)`, the histogram is empty and `SpreadScale` is 0. At `R = 1` the
   deviation is undefined with `NeedsAtLeastObservations(2)` (from `RunningStatistics`). Hit-or-miss
   values sit on a lattice of spacing `4 / sqrt(k v_hit)` in T, wider than a bin below `k` = 149, so
   the histogram is a comb there; that is the estimator's discreteness, shown as it is (Q-024 may say
   so in its copy).
7. **Main-run readouts** at `k = Prefix`: `Points = k`, `Hits = H_k` of run 0, `Estimate` per item 4,
   `AbsoluteError = abs(Estimate - Math.PI)` (undefined with the estimate), `StandardError =
   Theory.StandardErrorAt(k)`. No new `UndefinedReason`.
8. **Theory** (`Lab07Theory`): `HitVariance = Math.PI * (4 - Math.PI)` (= `16 (pi/4)(1 - pi/4)`, about
   2.696766); `MeanValueVariance = 32.0 / 3 - Math.PI * Math.PI` (about 0.797062); the selected one is
   `VariancePerPoint`. `For(parameters)` needs no run and equals a snapshot's `Theory`.
9. **Fill.** Point by point from `Ready` (*Progress contract*): for each run whose computed count is
   below the target, compute its next points (item 1 or 2, then item 3), update `H` and `S` (run 0:
   append to the prefix arrays; runs `r >= 1`: the live state, and a checkpoint at every multiple of
   32), one item per pair. `ItemsComputed` and `PairsComputed` count the pairs computed by `Fill`.
10. **Updates** through `Retarget` (then `Fill`) or `Update` (decided by the spec writer from
    Lab03Run's table; tech-lead reviews):

    | Change | What it does | Ready |
    |---|---|---|
    | seed | resets every run's generator and computed count | 0 |
    | `est` | nothing computed; the snapshot reads the other sum | kept |
    | N grown | nothing computed | the minimum computed count over runs `0..R-1`, at most N: kept, or higher after a shrink kept data beyond the old N (the *Progress contract*; task 4 finding) |
    | N shrunk | nothing computed; data beyond N kept | `min(Ready, N)` |
    | R grown | runs below the retained count keep their data; new runs start at 0 | the minimum computed count over runs `0..R-1`, at most N |
    | R shrunk | nothing computed; runs beyond R kept | the same minimum, which may rise |

    After any sequence of updates the run gives the same values as a new run with the final inputs
    filled to the same `Ready`.

## Acceptance

Tolerances: every LAB07 value is bit-exact (item 4); only the statistical tests use a tolerance.

- **Golden values** from this implementation, seed `3f9a01c2`, at `(n 2 000, est hit, reps 50)` and at
  `(n 100, est mean, reps 3)`, pinned as engine v1 (explicit sets, not the defaults, so R1 may change
  the default R): `Point(i)` for `i` = 0, 1 and N - 1; `Hits`, `Estimate`, `ReplicateMean` and
  `ReplicateStandardDeviation` at progress 1, 2, 31, 32, 33, 100 and N; every spread count, Below and
  Above at N.
- **Golden margin first**: over every pair of every run in the two fixtures, no `u1 * u1 + u2 * u2`
  within 1e-12 of 1, and over the pinned snapshots no `T_r` within 1e-9 of a bin edge. Estimator,
  retarget and chunk tests compare bitwise with a new run, no margin.
- **Statistical tests** (3.8, LAB07-5; spec writer, Q-018's pooled pattern): one run at `n 400,
  reps 1 000` (400 000 pairs, paid once in a shared `Lazy` pool), both estimators by retargeting
  `est` (no draws). With `sigma_k = sqrt(v / k)` and the per-point excess kurtosis `g2` (hit-or-miss
  -0.066968, mean value 0.493943; mpmath, cited in the test), the standard error of a sample standard
  deviation over R runs is `SE = (sigma_k / 2) sqrt(g2 / (k R) + 2 / (R - 1))`: the
  `ReplicateStandardDeviation` within 4 SE of `sigma_k` for each estimator, and the `ReplicateMean`
  within `4 sigma_k / sqrt(R)` of pi. The pooled hit share over all 400 000 pairs is within 4
  binomial SE of pi / 4.
- **Test sizes** (the user's rule, 08): every test at most 1 M pairs and well under a second; sequence,
  chunk and retarget tests at `n <= 200`, `reps <= 20`; checkpoint tests at progress around 31, 32,
  33, 64 and 65.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

Lab07TheoryTests
- For_HitVariance_IsPiTimesFourMinusPi
- For_MeanValueVariance_IsThirtyTwoThirdsMinusPiSquared
- For_VariancePerPoint_FollowsEstimator
- StandardErrorAt_IsRootVarianceOverK
- StandardErrorAt_Zero_IsUndefinedNeedingOne
- StandardErrorAt_Negative_Throws
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests
- Defaults_Lab07_AreTheTableDefaults
- Lab07_DefinitionInvariants_Hold
- Lab07_SlugAndKeys_AreTheDecidedValues
- Lab07_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab07_NoCuratedItemOrDefault_IsAboveTheWorkWarningLevel
- Lab07_ProductLimit_IsPointsTimesRepsFiveMillion                 (EffectiveMax("reps") = 5 at n 1 000 000; EffectiveMax("n") = 5 000 at R 1 000)

PresetTests
- ApplyTo_EveryLab07Preset_SetsOnlyItsValues
- ApplyTo_EveryLab07PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                         (Links/)
- Format_Lab07Defaults_IsVersionAndSeedOnly
- Format_Lab07EstimatorAndReps_WritesThem                       (est=mean)
- Format_Lab07OverTheProductLimit_Throws

LabLinkParseTests                                          (Links/)
- Parse_Lab07FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab07OverTheProductLimit_ResetsRepsAndRejectsIt         (n=1000000&reps=1000)
- Parse_Lab07PointsAloneAtTheMaximum_IsAtTheLimitAndKept         (n=1000000 alone: 1 000 000 x the default 5 = 5 000 000, at the limit, nothing rejected; at the default `reps` 5 no LAB07 link can reach the "drop `n`" branch)
- Parse_Lab07UnknownEstimator_FallsBackAndNamesKey              (est=exact)

Lab07ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- From_OverTheProductLimit_Throws
- ToValues_From_RoundTrips

Lab07RunTests
- Point_MainRun_ReadsTheLab07PointsStreamItemIFirstTwoUniforms
- Point_IsPureAndIndependentOfReadyAndR
- Point_HitIsPlainSumOfSquaresAtMostOne
- Point_HeightIsFourRootOneMinusU1Squared
- Point_OutOfRange_Throws
- Snapshot_ReplicateR_ReadsTheLab07RepsStreamRInPairs            (r 1 and 2 recomputed from the stream; item 0 unused)
- Snapshot_ReplicatesDoNotDependOnR
- Snapshot_AtZero_EstimateErrorAndSpreadUndefinedHistogramEmpty  (LAB07-1)
- Snapshot_AtOne_EstimateIsDefined                                (LAB07-1)
- Snapshot_HitsAndPoints_CountEveryMainRunPoint                   (LAB07-2)
- Snapshot_HitOrMissEstimate_IsFourHitsOverK
- Snapshot_MeanValueEstimate_IsHeightSumOverK
- Snapshot_ReplicateMeanAndSd_AreOverAllRRunsIncludingTheMainRun
- Snapshot_OneRun_SdNeedsTwo
- Snapshot_SpreadIsOverTInHitScale_ForBothEstimators
- Snapshot_AcrossCheckpoints_EqualsRecomputeFromZero              (k 0, 31, 32, 33, 63, 64, 65; chunks of 7 and 1; k = `_computed[r]` after an R shrink, from the live state)
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot         (ENG-02, ENG-03)
- RunningEstimate_AtK_EqualsSnapshotEstimateAtK
- RunningEstimate_OutOfRangeOrBeyondReady_Throws
- Provisional_AtOrBelowReady_EqualsSnapshot
- Provisional_AboveReady_TakesValuesAtReady
- Provisional_OutsideZeroToMax_Throws
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_InChunksOfAnySize_EqualsUpdate                             (LAB07-3)
- Fill_NegativeArguments_Throw
- Fill_MaxItemsBelowOnePointCost_ComputesNothing
- Fill_PointCost_IsRunsBehindReady                                (after an R grow, a point costs only the new runs)
- Constructor_LeavesRunComplete
- Unfilled_ReadyIsZeroAndComputesNothing
- Unfilled_ThenFill_EqualsUpdate
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged
- Retarget_EstimatorChange_KeepsReadyAndDrawsNothing
- Retarget_EstimatorChange_EqualsNewRun
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_PointsGrown_KeepsReady
- Retarget_PointsShrunk_ReadyIsMinOfReadyAndN
- Retarget_ReplicatesGrown_ReadyIsMinimumComputedAndOldRunsKept
- Retarget_ReplicatesShrunk_ReadyMayRise
- Retarget_DuringPartialFill_SupersedesOldInputs
- Update_PointsGrownThenShrunk_RestoresIdenticalSnapshots          (ENG-13)
- Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots      (ENG-13)
- Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs          (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite        ((1, 1), (1 000 000, 1) by Point and RunningEstimate reads only up to 2 000, (5 000, 1 000) skipped: see below)
- Snapshot_HitFixture_MatchesPinnedV1GoldenValues
- Snapshot_MeanValueFixture_MatchesPinnedV1GoldenValues
- Snapshot_PooledHitShareWithinFourBinomialStandardErrorsOfQuarterPi
- Snapshot_ReplicateSdWithinFourStandardErrorsOfRootVOverK_BothEstimators   (LAB07-5)
- Snapshot_ReplicateMeanWithinFourStandardErrorsOfPi_BothEstimators
```

`Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite` runs `(n, reps)` = (1, 1), (1, 1 000) and
(1 000, 10) filled completely (about 11 000 pairs), and (1 000 000, 1) unfilled with `Fill(2 000,
int.MaxValue)` only; the corner (5 000, 1 000) is skipped (5 M pairs), so no corner costs more than
the size rule; every defined value is finite and
`pi-hat` is in [0, 4]. LAB07-4 (what is explained) is Q-024's acceptance. LAB01-LAB05's tests keep
passing unchanged.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: LAB07's generation (the two streams, the main run
  among the R runs, the plain IEEE hit test, both estimators in one pass, run 0's prefix arrays and
  the replicate checkpoints); `Labs/Lab07/` in the lab folder list.
- `08-Testing-Strategy.md`: a "LAB07 golden runs and spread" bullet with the circle and T-bin margins
  and the sample-sd standard error.
- Product spec (a task): the LAB07 section of doc 04 gains "Path: /labs/monte-carlo (DEC-155)",
  prerequisites and time, the stream and transform lines, the product limit, a *URL keys* table,
  presets, Try this, the readouts' undefined thresholds (DEC-158), and the parameter table's R default
  5 marked "(DEC-155, DEC-56)".

## Plan

Engine only, inside out, as Q-015 and Q-018: tech-lead's review first (a spec commit, no production
code), then the LAB07 definition with its link, then the theory, then the run with its snapshot, then
the pinned values; the product spec text after the review, in parallel. No `*.Sdk`, no endpoint, no
migration, no deployment order.

**Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts
only when the user says so.**

- **Task 1 (G1).** Tech-lead's independent technical review, applied by amendment as one spec commit
  (*Open questions* 13). The desktop cost check G2 first planned here is removed: a desktop JIT cannot
  decide the WebAssembly cost, and L is set from LAB02's and LAB06's precedent instead (tech-lead).
- **One-way doors**: the LAB07 link keys and the product limit's value and link rule (task 2), engine
  v1 LAB07 generation (task 4), pinned by the golden test (task 5).
- **Order constraints.** Q-018 has merged; this spec's PR merges only after the Q-024 spec has
  passed `/spec-review` (DEC-100's rule).
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `LabLinkFormatTests.cs`,
  `LabLinkParseTests.cs` gain LAB07 methods in task 2 only; `Lab07RunTests.cs` in tasks 4 and 5 (5
  adds tests only). No existing production file changes. **Expected rebase conflicts**: Q-021's
  definition task appends to the same four test files (Q-018's LAB05 methods are already on `main`);
  whichever of Q-021 and Q-023 merges later resolves them by keeping both sides. `07-decisions.md`
  and doc 04 conflict only at appended rows and
  separate sections (DEC-130: number order).
- **Test sizes**: every task's tests follow *Acceptance*'s size rule (at most 1 M pairs per test,
  sequence and retarget tests at `n <= 200`, `reps <= 20`); a task runs only
  `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the solution build and tests
  once before its commit.
- **Waves**: {1} -> {2, 6} -> {3} -> {4} -> {5}.

## Tasks

- [x] 1. G1: tech-lead's review applied by amendment (a spec commit). No production code, no tests
  (documentation). - Depends on: none
- [x] 2. LAB07 definition and link: `Lab07` (ids, slug, both stream names, `WorkLimit` (5 000 000),
  `WorkWarningLevel`, spread bins, `Definition` with the product limit, presets and Try this, a
  Choice helper as in `Lab04.cs`), `Lab07Estimator`, `Lab07Parameters`. Tests:
  `Defaults_Lab07_AreTheTableDefaults`, `Lab07_DefinitionInvariants_Hold`,
  `Lab07_SlugAndKeys_AreTheDecidedValues`, `Lab07_PresetsAndTryThis_HaveTheDecidedIdsAndValues`,
  `Lab07_NoCuratedItemOrDefault_IsAboveTheWorkWarningLevel`,
  `Lab07_ProductLimit_IsPointsTimesRepsFiveMillion`,
  `ApplyTo_EveryLab07Preset_SetsOnlyItsValues`,
  `ApplyTo_EveryLab07PresetAndTryThis_FromAnyPresetState_IsValid`,
  `Format_Lab07Defaults_IsVersionAndSeedOnly`, `Format_Lab07EstimatorAndReps_WritesThem`,
  `Format_Lab07OverTheProductLimit_Throws`, `Parse_Lab07FormattedLink_RoundTripsWithNoRejectedKey`,
  `Parse_Lab07OverTheProductLimit_ResetsRepsAndRejectsIt`,
  `Parse_Lab07PointsAloneAtTheMaximum_IsAtTheLimitAndKept`,
  `Parse_Lab07UnknownEstimator_FallsBackAndNamesKey`, `From_Defaults_IsTheTypedDefaults`,
  `From_InvalidValues_Throws`, `From_OverTheProductLimit_Throws`, `ToValues_From_RoundTrips`.
  **One-way door: the link keys and the limit.** - Depends on: 1
- [x] 3. `Lab07Theory` with `For` (validating) and internal `Of`, `StandardErrorAt`. Tests:
  `For_HitVariance_IsPiTimesFourMinusPi`, `For_MeanValueVariance_IsThirtyTwoThirdsMinusPiSquared`,
  `For_VariancePerPoint_FollowsEstimator`, `StandardErrorAt_IsRootVarianceOverK`,
  `StandardErrorAt_Zero_IsUndefinedNeedingOne`, `StandardErrorAt_Negative_Throws`,
  `For_InvalidParameters_Throws`. - Depends on: 2
- [x] 4. `Lab07Run` with `Lab07Point` and `Lab07Snapshot`: the two streams, the plain hit test and
  heights in one pass, run 0's prefix arrays, the replicate live states and checkpoints every 32,
  `_computed` and the retained runs, the point-cost `Fill`, `Retarget`/`Ready`/`Unfilled`/`Update`,
  `Point`, `RunningEstimate`, the spread per snapshot, `Snapshot`, `Provisional`. Tests:
  `For_EqualsSnapshotTheory`, `Point_MainRun_ReadsTheLab07PointsStreamItemIFirstTwoUniforms`,
  `Point_IsPureAndIndependentOfReadyAndR`, `Point_HitIsPlainSumOfSquaresAtMostOne`,
  `Point_HeightIsFourRootOneMinusU1Squared`, `Point_OutOfRange_Throws`,
  `Snapshot_ReplicateR_ReadsTheLab07RepsStreamRInPairs`, `Snapshot_ReplicatesDoNotDependOnR`,
  `Snapshot_AtZero_EstimateErrorAndSpreadUndefinedHistogramEmpty`, `Snapshot_AtOne_EstimateIsDefined`,
  `Snapshot_HitsAndPoints_CountEveryMainRunPoint`, `Snapshot_HitOrMissEstimate_IsFourHitsOverK`,
  `Snapshot_MeanValueEstimate_IsHeightSumOverK`,
  `Snapshot_ReplicateMeanAndSd_AreOverAllRRunsIncludingTheMainRun`, `Snapshot_OneRun_SdNeedsTwo`,
  `Snapshot_SpreadIsOverTInHitScale_ForBothEstimators`,
  `Snapshot_AcrossCheckpoints_EqualsRecomputeFromZero`, `Snapshot_ProgressOutOfRange_Throws`,
  `Snapshot_BeyondReady_Throws`, `Snapshot_EachCall_ReturnsFreshObjects`,
  `Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot`,
  `RunningEstimate_AtK_EqualsSnapshotEstimateAtK`, `RunningEstimate_OutOfRangeOrBeyondReady_Throws`,
  `Provisional_AtOrBelowReady_EqualsSnapshot`, `Provisional_AboveReady_TakesValuesAtReady`,
  `Provisional_OutsideZeroToMax_Throws`, `Fill_StopsAtTargetAndMaxItems_ReturnsReady`,
  `Fill_InChunksOfAnySize_EqualsUpdate`, `Fill_NegativeArguments_Throw`,
  `Fill_MaxItemsBelowOnePointCost_ComputesNothing`, `Fill_PointCost_IsRunsBehindReady`,
  `Constructor_LeavesRunComplete`, `Unfilled_ReadyIsZeroAndComputesNothing`,
  `Unfilled_ThenFill_EqualsUpdate`, `Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged`,
  `Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged`,
  `Retarget_EstimatorChange_KeepsReadyAndDrawsNothing`, `Retarget_EstimatorChange_EqualsNewRun`,
  `Retarget_SeedChange_ResetsReadyToZero`, `Retarget_PointsGrown_KeepsReady`,
  `Retarget_PointsShrunk_ReadyIsMinOfReadyAndN`,
  `Retarget_ReplicatesGrown_ReadyIsMinimumComputedAndOldRunsKept`,
  `Retarget_ReplicatesShrunk_ReadyMayRise`, `Retarget_DuringPartialFill_SupersedesOldInputs`,
  `Update_PointsGrownThenShrunk_RestoresIdenticalSnapshots`,
  `Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots`,
  `Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun`,
  `Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs`,
  `Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite`. **One-way door: engine v1 LAB07
  generation.** - Depends on: 3
- [x] 5. Pinned v1 golden values (margins first) and the statistical tests (one shared lazy pool).
  Tests: `Snapshot_HitFixture_MatchesPinnedV1GoldenValues`,
  `Snapshot_MeanValueFixture_MatchesPinnedV1GoldenValues`,
  `Snapshot_PooledHitShareWithinFourBinomialStandardErrorsOfQuarterPi`,
  `Snapshot_ReplicateSdWithinFourStandardErrorsOfRootVOverK_BothEstimators`,
  `Snapshot_ReplicateMeanWithinFourStandardErrorsOfPi_BothEstimators`. **One-way door: the pinned
  values.** - Depends on: 4
- [x] 6. Product spec: the LAB07 section of `04-labs-probability-statistics.md` (path, prerequisites
  and time, the stream and transform lines, the product limit, URL keys, presets, Try this, the
  readouts' undefined thresholds, the R default 5). No tests (documentation). - Depends on: 1

## Open questions

Answered:

1. **The four specs closing LAB06 and LAB07** - Q-021, Q-022, Q-023, Q-024, model plus page per lab,
   LAB06 before LAB07 in every listing, two writers in parallel, DEC ranges as above. Product-owner
   (order), tech-lead (split, numbering, ranges, gating) - DEC-130, recorded by Q-021.
2. **Link and model** (path, title, prerequisites, keys `n`, `est`, `reps`, no view key, curated items
   and defaults under the level). Default proposed by product-owner, keys checked by tech-lead -
   DEC-155.
3. **Replicate semantics** - all R runs advance point by point with the main run; at progress k the
   spread shows each run's `pi-hat` after k points; the main run is run 1 and is marked on the spread.
   Default proposed by product-owner - DEC-155. The streams (main run per item, replicates in pairs on
   their own stream) decided by tech-lead; counting the main run among the R runs (main agent,
   confirmed by tech-lead's review).
4. **Product limit** `N * R <= 5 000 000`. Product-owner required a joint limit allowing the defaults
   and N = 1 000 000 at small R (a Default); tech-lead's review set L = 5 000 000 from LAB02's and
   LAB06's precedent and removed the desktop cost gate - DEC-155.
5. **Initial level and defaults** - `Lab07.WorkWarningLevel` starts at 100 000 (DEC-53's floor)
   with default `reps` 5, and R1's table re-tunes defaults and curated sizes to the measured level,
   never below 100 000. Decided by product-owner (follow-up of 2026-10-19), which replaces the first
   draft's initial level of 4 000 000, corrected at the start gate 2026-10-19 (the first premise,
   LAB02-LAB04 measured 200 000, was wrong) - DEC-155.
6. **Presets** - `hit-or-miss`, `mean-value`, `few-points` (N 1 000), `many-points` (N 100 000, R 1 at the initial level 100 000 - R 2 before the start gate, 15 -
   R from R1's table). Decided by product-owner - DEC-156.
7. **Try this** - five items with the sizes in the table; `try-long-run` at R 1 and n = the level.
   Decided by product-owner, sizes included - DEC-157.
8. **Readouts** - Points k / N; hits (hit-or-miss only); `pi-hat` vs pi; `abs(pi-hat - pi)`; the
   theoretical SE `sqrt(v / k)`; the sd of `pi-hat` over R runs vs `sqrt(v / k)`; '—' with "Needs at
   least 1 point." at k = 0. Default proposed by product-owner - DEC-158.
9. **Bit-exactness, one pass, hit test** - decided by tech-lead (industry practice; no FMA).
10. **Storage** (run 0 prefix arrays, replicate checkpoints every 32, the spread recomputed per
    snapshot, from the live state at `_computed[r]`) and the update table - spec writer from the
    Lab04Run and Lab05Run precedents, reviewed by tech-lead (13).
11. **Spec review, 2026-10-19 (main agent, as spec writer), applied.** The memory bound after a
    history of size changes (buffers never shrink: about 90 MB of checkpoints, within ENG-65); the
    "never below 20" floor on a lowered default R removed from R1 (an invented requirement - the floor
    is product-owner's when R1 applies); DEC-158 no longer words the page's "needs 2 runs" message
    (Q-024's copy); the link test for a lone `n` over the limit. Every type and member named from
    `main` verified (`Lab04Run.EnsureCapacity`, `Lab04Run.RunningCoverage`, `Lab04Run._retained`,
    `LabControls.ProductStop`, `FillPolicy`, `LabDefinition.EffectiveMax`, `ProductLimit`).
    Tech-lead's independent review followed (13).

12. **No code now** - the user asked on 2026-10-19 to design these specs without writing their code;
    this spec stops at Accepted.

13. **Tech-lead's independent review, 2026-10-19, applied** (task 1, G1; no escalation). The work model
    and streams confirmed (run 0 the main run, runs `1..R-1` on `"reps"`, work N x R), with the note
    that a main-run point costs more than a replicate pair; L = 5 000 000 now, from LAB02's 5 000 000
    draws (measured 5.8-6.2 s at x6) and LAB06's limit, and the desktop cost gate G2 removed; R1's N\*
    method changed to a `reps` flick at t = N (an `n` flick fills nothing in LAB07) on the ladder
    100 000 .. 1 000 000; the replicate snapshot reads the live state at `k = _computed[r]`; the memory
    bound restated for L (about 41 MB of checkpoints after any history); the `_retained` citation is
    `Lab04Run`'s; the product-limit test renamed `Lab07_ProductLimit_IsPointsTimesRepsFiveMillion`, the
    corners test's skipped corner (5 000, 1 000), the checkpoint test extended to the live state. Its
    findings on the page are applied in Q-024.
14. **Product-owner's reviews, 2026-10-19, applied** (review and follow-up; no escalation). The initial
    level 200 000 with the default `reps` 10 and the curated sizes above; R1's table and probe ladder
    (the follow-up supersedes the review's sizes); DEC-155's attribution "product-owner (requirement,
    sizes, Default), tech-lead (limit, streams, keys)"; DEC-156's `many-points` label "100 000 points,
    2 replicates"; DEC-158's R = 1 message "Needs at least 2 replicates."; the copy and page decisions
    are applied in Q-024 (corrected to 100 000 and `reps` 5 at the start gate, 15).
15. **Start gate, 2026-10-19 (main agent; product-owner).** Rebased onto `main` after Q-018..Q-020
    merged; the initial level 100 000 and R1's 100 000 row for the defaults and curated sizes
    (product-owner; the first premise, LAB02-LAB04 at 200 000, was wrong: LAB02 100 000, LAB03
    200 000, LAB04 100 000, LAB05 200 000); the N\* method cited to Q-020 (task 11, probes 200 000 /
    500 000 / 1 000 000); the dependency wording updated (Q-018 merged). With the default `reps` 5,
    `n=1000000` alone sits at the limit, so the lone-`n` link test checks that it is kept; if R1's
    retune raises the default `reps` above 5, the profile task restores the drop-`n` test
    (`Parse_Lab07OverTheProductLimitWithoutReps_ResetsN`) in place of it.

Open: none.
