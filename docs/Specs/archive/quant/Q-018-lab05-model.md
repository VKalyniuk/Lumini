# Q-018 - LAB05 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-013 and Q-015: it fixes a public URL format (the LAB05 link keys, ENG-40), adds a
special function every later lab may use (the normal CDF, `Normal.Cdf`), and pins engine-versioned
values (LAB05's generation, its statistics and rejection flags, ENG-44). Those are one-way doors once
a link has been shared. All of it lives in the zone's engine library.

This is the first of the next three specs (DEC-100, product-owner; numbering, order and ranges by
tech-lead): **Q-018** (this spec) is LAB05 "Hypothesis tests" - model, computation and link, no UI;
**Q-019** is "Lab session extraction" (Quant.Web, Tier 2, no user-visible change; its spec is
written after Q-017's code merges, because it must name `Lab04Session` and `Lab04StageFrame`);
**Q-020** is the LAB05 page (its spec after Q-019's is accepted, its code after Q-018 and Q-019
merge). Q-018 merges only after the Q-020 spec has passed `/spec-review`; LAB05 is listed in the
catalogue, the Labs menu and About only once Q-020 merges (DEC-33). By the user's instruction of
2026-10-19 these three are designed now and **no code is written** for them until the user says so;
this spec is reviewed and planned, and its tasks wait.

**Decision numbers.** Q-017 DEC-86..99, Q-018 DEC-100..109, Q-019 DEC-110..114, Q-020 from
DEC-115; an unused number stays unused (DEC-100).

**The run member pattern** (Q-009, as `Lab04Run` follows it): `Retarget`, `Fill(target,
maxItems)`, `Ready`, `Max`, `IsComplete`, `Update` (= `Retarget` then `Fill(Max,
int.MaxValue)`), `Snapshot(progress)` (requires `progress <= Ready`), `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)`. No shared interface is extracted.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB04 (`Labs/Lab01/` .. `Labs/Lab04/`). LAB05 is defined
in `docs/Quant/spec/04-labs-probability-statistics.md` (*LAB05 - Hypothesis Tests*), and none of it
exists:

- **No LAB05 definition.** No path, URL keys, presets or "Try this"; doc 04 names only the
  parameters, views, readouts and acceptance criteria.
- **No normal CDF.** Power `Phi(-z + delta) + Phi(-z - delta)` and the p-value `2 Phi(-|Z|)` need
  `Phi` with its small tail precise (a p-value can be tiny). The engine has `Normal.InverseCdf`
  (AS241) and `StudentT` (Q-015), and no `Normal.Cdf`; Q-015's *Out of scope* line "`Normal.Cdf`
  not added" is superseded here.
- **No replicate tests.** Replicate `r` draws `n` normal observations; nothing computes its test
  statistic `Z_r = sqrt(n)(xbar_r - mu0) / sigma`, its rejection flag `|Z_r| > z_(1-alpha/2)`, its
  p-value, the rejection rate, the histogram of Z, or the families of `m` consecutive tests with at
  least one rejection (doc 04, LAB05-4).

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Normal.Cdf` (Cody's ANORM) and `Labs/Lab05/` (namespace
  `.Labs`), behind the existing banned-API analyzer, with no new project and no new package.
- Given LAB05's parameters, a seed and a progress `p` (replicates), the library returns, within the
  Q-003 tolerances (integer-derived values bit-exact; relative 1e-12, or absolute 1e-12 near zero,
  through libm; `Normal.Cdf`'s small side within relative 1e-13 of reference values):
  - every replicate's Z, p-value and rejection flag;
  - the rejection count and rate, the complete families and those with at least one rejection, the
    p-value of the latest test, and the histogram of the standardised statistic, over the first `p`
    replicates, the running rejection rate at any `k <= p`, and whether each complete block holds a rejection;
  - the theory: the critical value, delta, power, the expected rejection rate (alpha under H0,
    power otherwise), the expected family rate `1 - (1 - rate)^m`, and the power at any mu.

  Every value is undefined with a reason wherever it is undefined.
- `Lab05Run` follows the run member pattern with the replicate as its progress unit; `Fill` in chunks
  of any size and `Update` give the same values.
- A LAB05 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab05.Definition`. A
  bad link opens the defaults for what it got wrong and names those keys (ENG-42); a link over
  `n * R <= 2 000 000` drops `reps` and names it. No valid link can make the run throw.
- Live parameters hold by construction:
  - a mu, mu0, sigma or alpha change draws nothing and changes no histogram count: the engine
    computes in standard form (*Domain*, item 3); it recounts the rejection flags of the ready
    replicates;
  - a family size change regroups the flags, draws nothing and keeps `Ready`;
  - `n` and `R` are prefix-stable (ENG-13); a seed change keeps progress (ENG-15);
  - the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB05 section of doc 04 carries the path, URL keys, the product limit, preset ids, Try-this
  sets and the rules decided below (a task).
- Nothing is user-visible yet (Q-020). LAB01-LAB04's generated values do not change, their runs are
  untouched, and `EngineVersion.Current` stays 1.

## Out of scope

- **Everything on the page** (Q-020): the island and prerender, the three charts (test statistic,
  power curve, families), their axes and how a bar straddling a critical value is drawn, the panel,
  readouts and their formatting and wording (the label switch "False rejection rate" / "Empirical
  power", the "< 1e−99" p-value floor, DEC-104), the playback rate (1x = 50 replicates/s), copy
  (LAB05-2's and LAB05-3's explanations, preset and Try-this texts), catalogue card, menu, About.
- **The work warning display** (ENG-63) and the retuning of `Lab05.WorkWarningLevel`: Q-020.
- **Performance and memory measurement**: Q-020.
- **A t test or estimated sigma**: not offered (doc 04: known sigma).

### Requirements on Q-020

- **R1, work warning and N\*.** `Lab05.WorkWarningLevel` starts at 200 000 draws (`n * R`). Q-020
  measures N\* at x6 by the Q-011 method over {200 000, 500 000, 1 000 000, 2 000 000} (an `n` flick
  release at R fixed, as Q-017 found the `reps` flick measures no fill; 3 repeats; bisect, at most
  three probes) and retunes the level; if it ends below a curated item, product-owner lowers that
  item's `reps`, not its `n` (DEC-56's rule). It also checks once that a mu drag at R = 10 000 holds
  ENG-61 at x6 (the recount path).
- **R2, fill plan.** A replicate costs up to `n + 1` items: `FillPolicy` plans with `n + 1` items per
  progress unit. A mu, mu0, sigma, alpha or family drag fills nothing.
- **R3, rejection flag.** The page colours a test and counts a rejection from `Lab05Test.Rejected`
  only, never by comparing `PValue` with alpha.
- **R4, the histogram in W.** The engine's histogram is over `W = Z - Delta` (*Domain*, item 5); the
  page maps a bin edge to Z by `Theory.Delta + edge`. The Z axis's extent is Q-020's (product).
- **R5, the panel** reads `Lab05.Definition.EffectiveMax(id, values)` for the `n` and `reps` maxima
  and stops a drag there (Q-014's `LabControls.ProductStop`).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB05 link
format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### Normal CDF (`Normal.cs`)

`public static double Cdf(double x)` next to `InverseCdf` (decided by tech-lead):

- NaN throws `ArgumentOutOfRangeException`; +infinity gives 1, -infinity 0; `Cdf(0)` is exactly 0.5.
- Symmetric by construction: the small side `S` is computed on `|x|` and returned for `x < 0`,
  `1 - S` for `x > 0`. A caller wanting a small tail calls `Cdf(-Math.Abs(x))`; there is no
  separate upper-tail member.
- Accuracy domain, against mpmath at 60 digits: `S` within relative 1e-13 wherever `S >= 1e-300`
  (about `|x| <= 37`); below that `S` is subnormal (from about `|x|` 37.5) and 0 beyond about 38.5,
  never negative or NaN at any finite `x` (`double.MinValue` and `double.MaxValue` included), and `F`
  stays in [0, 1].

### LAB05 (`Labs/Lab05/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab05` (static) | `const string Id = "lab05"`; `const string Slug = "hypothesis-tests"`; `const string StreamName = "obs"`; `const string ProgressUnit = "replicate"`; `const int WorkLimit = 2_000_000`; `const int WorkWarningLevel = 200_000`; `const double ZRange = 4`; `const int BinCount = 40`; `static LabDefinition Definition`; parameter-id constants `Mu0Id`, `MuId`, `SigmaId`, `ObservationsId`, `AlphaId`, `ReplicatesId`, `FamilySizeId` |
| `Lab05Parameters` (`sealed record`) | `Mu0`, `Mu`, `Sigma`, `Observations` (n), `Alpha`, `Replicates` (R), `FamilySize` (m); `static Lab05Parameters From(ParameterValues values)` with the `Lab04Parameters.From` rules (a broken product limit throws); `ParameterValues ToValues()` |
| `Lab05Test` (`sealed record`) | `int Replicate`; `double Z`; `double PValue`; `bool Rejected` |
| `Lab05Theory` (`sealed record`) | `double Alpha`; `double CriticalValue` (`-Normal.InverseCdf(Alpha / 2)`); `double Delta` (`Math.Sqrt(n) * (Mu - Mu0) / Sigma`); `bool IsNullTrue` (`Mu == Mu0`); `double Power`; `double ExpectedRejectionRate` (`IsNullTrue ? Alpha : Power`); `double ExpectedFamilyRate` (`1 - Math.Pow(1 - ExpectedRejectionRate, FamilySize)`); `double PowerAt(double mu)` (any finite mu; NaN or an infinity throws `ArgumentOutOfRangeException`; the same Delta expression, so `PowerAt(Parameters.Mu) == Power` bitwise); `static Lab05Theory For(Lab05Parameters parameters)` (validates, then an internal `Of` builds the theory, as `Lab04Theory`) |
| `Lab05Run` (`sealed class`, no interface, mutable, single owner) | `Lab05Run(Lab05Parameters parameters, Seed seed)`; `static Lab05Run Unfilled(Lab05Parameters parameters, Seed seed)`; `void Retarget(...)`; `void Update(...)`; `int Fill(int target, int maxItems)`; `int Max` (= R); `int Ready`; `bool IsComplete`; `Lab05Parameters Parameters`; `Seed Seed`; `int Observations`; `int Replicates`; `Lab05Test Test(int replicate)`; `double RunningRejectionRate(int k)`; `bool FamilyHasRejection(int b)`; `Lab05Snapshot Snapshot(int progress)`; `Lab05Snapshot Provisional(int progress)`; internal `ItemsComputed`, `ObservationsComputed` |
| `Lab05Snapshot` (`sealed class`) | `int Progress`; `int Prefix`; `bool IsProvisional => Prefix < Progress`; `int Rejections`; `int Completed` (= `Prefix`); `Estimate RejectionRate`; `int FamilyRejections`; `int CompleteBlocks`; `Estimate FamilyRate`; `Estimate LatestPValue`; `ContinuousHistogram Histogram` (over W, a copy the caller owns); `Lab05Theory Theory` |

Indexes are 0-based in code: replicate `r` in code is doc 04's replicate `r + 1`, and stream item `r`.

**Accessors.** `Test(r)` throws `ArgumentOutOfRangeException` outside `0..R-1` and
`InvalidOperationException` for `r >= Ready`; `PValue = 2 * Normal.Cdf(-Math.Abs(Z))`, defined
(subnormal beyond `|Z|` about 37.5, 0 beyond about 38.5). `RunningRejectionRate(k)` is the rate over
replicates `0..k-1` for `k` in `1..Ready`; `k` outside `1..R` throws `ArgumentOutOfRangeException`,
`k > Ready` `InvalidOperationException` (as `Lab04Run.RunningCoverage`); it equals the snapshot's
`RejectionRate` at `Prefix = k`. `FamilyHasRejection(b)` is true when block `b` (replicates `b m .. b m + m - 1`)
holds at least one rejection, that is `_familyPrefix[b + 1] - _familyPrefix[b] == 1`, for `b` in
`0..Ready / m - 1`; a `b` outside `0..R / m - 1` throws `ArgumentOutOfRangeException` (so every `b` throws
when R < m), and `b >= Ready / m` throws `InvalidOperationException`; for a complete block it equals
"some `Test(r).Rejected`" over the block's replicates.

**Progress contract.** Q-015's, verbatim with LAB05's names: the progress unit is the replicate;
`Ready` is the number of leading replicates computed and folded for the current inputs; `Max` = R;
`Fill(target, maxItems)` raises `Ready` towards `min(target, Max)` in replicate order, replicate `r`
costing `max(0, n - valid(r))` observations plus 1 fold, stopping after the last replicate that fits
and computing nothing for one that does not; a negative argument throws. `Retarget` computes no
observation and changes nothing when it throws (the violations, the theory, `Delta` and the critical
value are computed before any state changes). `Unfilled` allocates no replicate buffer. `Update` is
`Retarget` then `Fill(Max, int.MaxValue)`; the constructor leaves the run complete.

**Snapshots.** `Snapshot(p)` requires `p` in `0..R` (`ArgumentOutOfRangeException`) and `p <= Ready`
(`InvalidOperationException`). `Provisional(p)`, for `p` in `0..Max`, is the snapshot at
`min(p, Ready)` with `Progress = p`; it equals `Snapshot(p)` when `p <= Ready`. Every snapshot returns
fresh objects the caller owns.

### LAB05 definition

Path `/labs/hypothesis-tests` (DEC-48's slug rule). Progress unit `replicate`; the size parameter for
progress is `reps`. Parameters, in this order (DEC-101, product-owner; keys checked by tech-lead):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `mu0` | `mu0` | Real | Model | -5 .. 5 | 0 |
| `mu` | `mu` | Real | Model | -5 .. 5 | 0 |
| `sigma` | `sigma` | Real | Model | 0.1 .. 5 | 1 |
| `n` | `n` | Integer | Size | 1 .. 500 | 25 |
| `alpha` | `alpha` | Real | Model | 0.001 .. 0.5 | 0.05 |
| `reps` | `reps` | Integer | Size | 1 .. 10 000 | 1 000 |
| `family` | `family` | Integer | Model | 1 .. 100 | 20 |

- Every parameter always applies; no constraint; product limit `ProductLimit("n", "reps",
  2 000 000)` (Q-013's rule: `n`'s maximum `min(500, floor(2 000 000 / R))`, R's `min(10 000,
  floor(2 000 000 / n))`, a link over it drops `reps` with the ENG-42 notice). `v`, `s`, `t` follow
  DEC-29; `t` is in `0..R`. `alpha` is a fraction in the link (`alpha=0.01`), shortest round-trip.
  The key `family` avoids `m`, which means Binomial trials in LAB01-LAB03 links.
- No view key: the test statistic, the power curve and the families are always shown.
- `Lab05.WorkWarningLevel` = 200 000 is the initial ENG-63 level (R1); no curated item sets `n * R`
  above it (DEC-56's rule). Default seed `3f9a01c2` (DEC-21).
- **Rejection** is strict: `|Z| > z_(1-alpha/2)` (doc 04). The p-value and the flag may disagree
  only within about 1e-13 relative of the rejection edge (`Cdf(-c)` equals alpha / 2 only to that
  tolerance); the flag is normative (R3).
- `Lab05.cs` needs an `Integer(id, key, ParameterClass, ...)` helper taking the class, because
  `family` is an Integer of class Model (as `Lab03.cs`; `Lab04.cs`'s helper hard-codes Size).

**Presets** (DEC-102, product-owner; UX-16), Cohen's d benchmarks: `no-effect` (mu 0),
`small-effect` (mu 0.2), `medium-effect` (mu 0.5), `large-effect` (mu 0.8); each sets `mu0` 0,
`sigma` 1 and its `mu`, and keeps `n`, `alpha`, `reps`, `family`, seed and progress.

**Try this** (DEC-103, product-owner): each sets only the listed values, keeps the seed, and ends at
progress *End*, in this order:

| Id | Sets | n x R |
|---|---|---|
| `try-false-rejections` | `mu0` 0, `mu` 0, `sigma` 1, `n` 25, `alpha` 0.05, `reps` 1 000, `family` 20 | 25 000 |
| `try-family-of-20` | the same with `reps` 2 000 | 50 000 |
| `try-small-effect` | `mu0` 0, `mu` 0.2, `sigma` 1, `n` 25, `alpha` 0.05, `reps` 1 000 | 25 000 |
| `try-grow-n` | `mu0` 0, `mu` 0.2, `sigma` 1, `n` 25, `alpha` 0.05, `reps` 500 (the text asks to drag n to 200: 100 000) | 12 500 |
| `try-alpha-tradeoff` | `mu0` 0, `mu` 0.5, `sigma` 1, `n` 25, `alpha` 0.05, `reps` 1 000 | 25 000 |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's `Normal.Cdf` and LAB05's
generation, added without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, the normal CDF

1. **`Normal.Cdf`** (decided by tech-lead; industry practice, no Lumini precedent: W. J. Cody, Math.
   Comp. 23 (1969) 631-637; ACM TOMS Algorithm 715, ANORM, 1993): on `a = |x|`,
   - `a <= 0.66291`: `S = 0.5 - a * A(a^2) / B(a^2)`;
   - `0.66291 < a <= sqrt(32)`: `S = E(a) * P(a) / Q(a)`;
   - `a > sqrt(32)`: with `y = 1 / a^2`, `S = E(a) / a * (1 / sqrt(2 pi) - y * R(y) / T(y))`;
   - `a >= 40` returns `S = 0` before the far-tail branch (the true `S(40)` is about 1.5e-349, below
     the smallest subnormal, so 0 is the correctly rounded value; it also keeps `16 a` from
     overflowing at `|x|` near `double.MaxValue`, where `0 * inf` would give NaN);
   - the published ANORM rational-function coefficients; `E(a) = exp(-a^2 / 2)` split to keep its
     rounding small: `xs = Math.Truncate(a * 16) / 16`, `del = (a - xs) * (a + xs)`, `E =
     Math.Exp(-xs * xs / 2) * Math.Exp(-del / 2)`.
   - **Licence** (default proposed by tech-lead, the AS241 posture of `Normal.cs`): the C# is written
     independently from the published description; only the numeric coefficient constants are taken,
     with their source cited in the doc comment. TOMS 715's code (ACM Software License, separate
     licence for commercial use) and R's `pnorm.c` (GPL) are neither copied nor translated. `Math.Exp`
     is libm, not banned, under the existing tolerance.
   - **Prototype first** (Q-015's lesson): task 1 prototypes exactly this in float64 against mpmath
     at 60 digits on a dense grid over [-37.5, 0] plus the test points, before any C#; a miss of
     1e-13 anywhere in the domain stops the task and returns to tech-lead.

### Engine v1, LAB05 generation

2. **Base uniforms** (decided by tech-lead, Lab04Run's pattern): observation `j` of replicate `r`
   (both 0-based) uses the `(j + 1)`-th `NextUniform()` of `new
   Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab05", "obs"), (ulong)r))`; its
   standardised value is `e_j = Normal.InverseCdf(u_j)`.
3. **Standard form.** With `_rootN = Math.Sqrt(n)` and `m_r` the Welford mean of `e_0 .. e_(n-1)`,
   `W_r = _rootN * m_r`, stored per replicate; `Delta = Math.Sqrt(n) * (Mu - Mu0) / Sigma` (this exact
   expression); `Z_r = W_r + Delta`. This is algebraically `sqrt(n)(xbar_r - mu0) / sigma` with
   `xbar_r = mu + sigma m_r`. A mu, mu0 or sigma change moves every Z by the new Delta and draws
   nothing.
4. **Buffers.** Per replicate one jagged prefix buffer `_prefixMean[r][j]`, the Welford mean of `e_0
   .. e_j` in the bitwise `RunningStatistics` form `mean += (e - mean) / (j + 1)`, grown to `max(n,
   min(2 * length, 500))` like `Lab04Run.EnsureCapacity`. No uniform buffer (one distribution) and
   no M2 buffer (sigma is known). One count per replicate, `_valid[r]` = uniforms drawn = entries
   valid, which an `n` change **never lowers** (Q-015's rule); only a seed change resets it. Buffers
   never shrink (`_valid` is never lowered and `EnsureCapacity` only grows), so earlier states can
   leave every replicate at capacity 500: at most 40 MB (10 000 x 500 doubles) plus about 0.6 MB of
   per-replicate arrays; about 16 MB for one state at the product limit. Both are within ENG-65's
   256 MB; Q-020 measures memory.
5. **Histogram in W.** A `ContinuousHistogram` over `W` on `[-4, 4]` in 40 bins of 0.2 (`ZRange`,
   `BinCount`, LAB03's rule DEC-60), with Below and Above. In Z, edge `i` is `Theory.Delta +
   Histogram.Edge(i)`: the bins move with Delta (ENG-52's morphing) and the counts never change on a
   model change. A live accumulator plus a checkpoint every 1 000 replicates (11 slots), Lab03Run's
   pattern; a snapshot starts from checkpoint `floor(p / 1 000)` and folds at most 999 W values, so
   every value equals a refold from 0.
6. **Rejection flag and recount.** One helper, `Rejects(w) => Math.Abs(w + _delta) >
   _criticalValue`, used by Fill and the recount, so a recount equals a new run bit for bit. Per
   replicate `_rejected[r]`; `int[] _rejectedPrefix` (length R + 1). When Delta or the critical value
   changes bitwise, the flags of replicates `0..Ready-1` and the prefix are recounted, O(Ready) <=
   10 000, no observation computed, not counted in `ItemsComputed`.
7. **Families** (corrected by tech-lead's review: no running flag, which an R shrink below a block
   start would leave holding a later block's flags). Block `b` holds replicates `b m .. b m + m - 1`;
   at prefix `k`, `CompleteBlocks = k / m` (integer division), so a trailing incomplete block is
   excluded (LAB05-4). `int[] _familyPrefix` (length R + 1, valid at `0..k / m`) counts the blocks
   among `0..b-1` with at least one rejection, derived from the rejection prefix only: when `(r + 1)
   % m == 0`, Fill writes `_familyPrefix[b + 1] = _familyPrefix[b] + (_rejectedPrefix[(b + 1) * m] -
   _rejectedPrefix[b * m] > 0 ? 1 : 0)`. `Regroup()` is the same loop over blocks `0..Ready / m - 1`,
   O(Ready / m), drawing nothing. So an R shrink needs no regroup and an `m` change mid-fill is
   safe.
8. **Fill.** For each replicate in order from `Ready`: extend its prefix buffer to `n` (counting the
   observations), read `m_r`, compute `W_r`, the flag, fold W into the histogram and the flag into the
   prefixes and the family state, write a checkpoint every 1 000 replicates, counting 1 item.
9. **Snapshot** at `k = Prefix`: `Rejections = _rejectedPrefix[k]`, `Completed = k`, `RejectionRate =
   Rejections / k`; `CompleteBlocks = k / m`, `FamilyRejections = _familyPrefix[k / m]`, `FamilyRate =
   FamilyRejections / CompleteBlocks`; `LatestPValue` = test `k - 1`'s p-value; the histogram per item
   5. At `k = 0`, `RejectionRate` and `LatestPValue` are undefined with `NeedsAtLeastObservations(1)`;
   while `CompleteBlocks == 0`, `FamilyRate` is undefined with `NeedsAtLeastObservations(m)`; the
   histogram's own values at 0 come from `ContinuousHistogram`; the theory and per-test values are
   always defined. No new `UndefinedReason`.
10. **Theory** (`Lab05Theory`): `CriticalValue = -Normal.InverseCdf(Alpha / 2)` (an exact argument,
    unlike `1 - Alpha / 2`); `Power = Normal.Cdf(-CriticalValue + Delta) + Normal.Cdf(-CriticalValue -
    Delta)`; `ExpectedRejectionRate = IsNullTrue ? Alpha : Power`; `ExpectedFamilyRate = 1 -
    Math.Pow(1 - ExpectedRejectionRate, FamilySize)` (exact for independent tests; shown also when mu
    differs from mu0, DEC-104); `PowerAt(mu)` the same formula with Delta at that mu. `For(parameters)`
    needs no run and equals a snapshot's `Theory`.
11. **Updates** through `Retarget` (then `Fill`) or `Update` (decided by tech-lead):

    | Change | What it does | Ready |
    |---|---|---|
    | seed | resets generators and `_valid`; recreates the histogram and checkpoint 0 | 0 |
    | `n` | never lowers `_valid`; W, the flags and the prefixes become invalid; recreates the histogram and writes checkpoint 0 | 0 |
    | Delta or the critical value changed bitwise (`mu`, `mu0`, `sigma`, `alpha`) | recount, then regroup; histogram untouched | kept |
    | `family` only | regroup | kept |
    | R grown | new generators for the new replicates | kept |
    | R shrunk | the histogram steps back from the checkpoint below R | `min(Ready, R)` |

    Combined changes: a seed or `n` change wins and nothing is recounted; otherwise the R shrink
    first, then the recount, then the regroup (once, if the recount ran or `family` changed). After any sequence of updates the run gives the same
    values as a new run with the final inputs.

## Acceptance

Tolerances and fixtures are Q-003's, Q-013's and Q-015's: integer-derived values (counts, flags)
bit-exact; values through `System.Math` at relative 1e-12, or absolute 1e-12 near zero;
`Normal.Cdf` at relative 1e-13 against mpmath at 60 digits, the source cited in the test.

- **Golden values** from this implementation, seed `3f9a01c2`, at the defaults and at (mu 0.5, n 1,
  R 200), pinned as engine v1: `Test(r)` (Z, PValue, Rejected) for `r` = 0, 1 and R - 1; Rejections,
  RejectionRate, FamilyRejections, CompleteBlocks and LatestPValue at progress 1, 2, 100 and R; every
  histogram count, Below and Above at R.
- **Golden margin first**: over every replicate `0..R-1`, no `| |Z_r| - CriticalValue |` within 1e-9
  relative of the critical value (the rejection edge), and no `W_r` within 1e-9 of a bin edge; both
  read the public `Test(r).Z`. Recount and regroup tests compare bitwise with a new run, no margin.
- **Statistical tests** (3.8, LAB05-5; decided by tech-lead): the defaults (n 25, R 1 000, alpha
  0.05, m 20) over seeds 0..39 - 40 000 tests from 1 000 000 draws, pooled once in a shared
  `Lazy<PooledRun>` (Lab04RunTests' `PooledDefaults` precedent) so the draws are paid once, with the
  binomial SE at the theoretical p: the pooled rejection rate within 4
  binomial SE of alpha; the same runs retargeted to mu 0.5 (Delta 2.5, recount only, no draws) within
  4 binomial SE of `Power`; the same runs' 2 000 families within 4 binomial SE of `1 - 0.95^20`.
- **Test sizes** (the user's rule, 08): every test at most 1 M draws and well under a second;
  sequence, chunk and retarget tests at `n <= 20`, `R <= 300` with `family` in {1, 7, 20} so
  incomplete trailing blocks occur; checkpoint tests may use R up to 2 500 at `n` 1 or 2 (at most
  5 000 draws), so checkpoints above 0 are written and read. Tests named "DrawsNothing" and the
  recount tests assert that both `ItemsComputed` and `ObservationsComputed` are unchanged.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

NormalTests
- Cdf_ReferenceValues_WithinRelativeOneEMinusThirteen           (x 0, +-1e-3, +-0.5, +-0.66291 both sides, +-1, +-1.959963984540054, +-3, +-5, +-sqrt(32) both sides, +-10, +-20, +-30, +-37; small side)
- Cdf_SmallSideBelowFloor_IsNonNegativeAndNotNaN                (-38, -40, -1e10, double.MinValue, double.MaxValue)
- Cdf_IsSymmetric_SmallSideIdentical                            (Cdf(x) == 1 - Cdf(-x) bitwise for x > 0)
- Cdf_InverseCdf_RoundTrips                                     (p over decades 1e-300 .. 0.5; relative 1e-13 + 1e-14 * x^2, x = InverseCdf(p))
- Cdf_Infinity_IsOneAndZero
- Cdf_Zero_IsHalf
- Cdf_NaN_Throws
- Cdf_DecadeGrid_IsNonDecreasing

Lab05TheoryTests
- For_CriticalValue_IsMinusInverseCdfOfHalfAlpha
- For_Delta_IsRootNMuMinusMu0OverSigma
- For_Power_AtMuEqualsMu0_IsAlpha                                (relative 1e-12)
- For_Power_ReferenceValues                                     (delta 2.5 at alpha 0.05 and 0.01; mpmath)
- For_ExpectedRates_FollowIsNullTrue
- For_ExpectedFamilyRate_IsOneMinusOneMinusRateToTheM
- PowerAt_EqualsPowerAtTheParametersMu                           (bitwise)
- PowerAt_NonFiniteMu_Throws
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests
- Defaults_Lab05_AreTheTableDefaults
- Lab05_DefinitionInvariants_Hold
- Lab05_SlugAndKeys_AreTheDecidedValues                          (the family key is `family`; no LAB05 key is `m`)
- Lab05_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab05_NoCuratedItem_IsAboveTheWorkWarningLevel
- Lab05_ProductLimit_IsNTimesRepsTwoMillion                      (EffectiveMax("reps") = 4 000 at n 500; EffectiveMax("n") = 200 at R 10 000)

PresetTests
- ApplyTo_EveryLab05Preset_SetsMu0SigmaAndMuOnly
- ApplyTo_EveryLab05PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                         (Links/)
- Format_Lab05Defaults_IsVersionAndSeedOnly
- Format_Lab05AlphaAndFamily_WritesThem
- Format_Lab05OverTheProductLimit_Throws

LabLinkParseTests                                          (Links/)
- Parse_Lab05FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab05AlphaCorners_RoundTripExactly                       (0.001, 0.5)
- Parse_Lab05OverTheProductLimit_ResetsRepsAndRejectsIt
- Parse_Lab05AlphaOutsideRange_FallsBackAndNamesKey              (alpha=0, 0.6, NaN)

Lab05ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- From_OverTheProductLimit_Throws
- ToValues_From_RoundTrips

Lab05RunTests
- Test_ReplicateR_ReadsTheLab05ObsStreamRInOrder
- Test_ZIsRootNXbarMinusMu0OverSigmaFromTheObservations          (data form within absolute 1e-9 at mu 3.7, mu0 -1.2, sigma 2.3)
- Test_PValue_IsTwiceCdfOfMinusAbsZ
- Test_Rejected_IsStrictAbsZOverCriticalValue
- Test_OutOfRangeOrBeyondReady_Throws
- RunningRejectionRate_OutOfRangeOrBeyondReady_Throws
- FamilyHasRejection_OutOfRangeOrBeyondReady_Throws                  (R < m included)
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_MuHalfNOne_MatchesPinnedV1GoldenValues
- Snapshot_AtZero_RateAndPValueNeedOneFamilyNeedsM
- Snapshot_CountsRateFamiliesAndHistogram_AreOverTheFirstPReplicates
- Snapshot_AtK_EqualsRunningRejectionRateAtK
- FamilyHasRejection_EqualsAnyRejectedTestInTheBlock                  (m 7 and 20, after a family change mid-fill and an R shrink across a block start, against a new run)
- Snapshot_IncompleteTrailingBlock_IsExcluded                    (LAB05-4)
- Snapshot_HistogramIsOverW_EdgesMapToZByDelta
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot        (ENG-02, ENG-03)
- Snapshot_AcrossCheckpoints_EqualsRefoldFromZero                 (p 0, 999, 1 000, 1 001, 1 999, 2 000, 2 500; chunks of 333 and 1)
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
- Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged
- Retarget_ModelChange_KeepsHistogramAndDrawsNothing
- Retarget_AlphaChange_RecountsEqualToNewRun
- Retarget_FamilySizeChange_RegroupsEqualToNewRunAndDrawsNothing
- Retarget_ModelChangeWithReplicatesShrunk_EqualsNewRun
- Retarget_ReplicatesShrunkMidBlockThenGrown_FamiliesEqualNewRun   (m 7 and 20, a shrink across a block start)
- Retarget_FamilySizeChangeDuringPartialFill_EqualsNewRun
- Retarget_ReplicatesShrunkAcrossCheckpointWithAlphaAndFamilyChange_EqualsNewRun (2 500 -> 1 500, then back to 2 500)
- Retarget_ObservationsChangeAfterCheckpoints_SnapshotsEqualNewRun
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_NChange_ResetsReadyAndKeepsPrefixBelowSmallerN
- Retarget_ReplicatesGrown_KeepsReady
- Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR
- Retarget_DuringPartialFill_SupersedesOldInputs
- Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots   (ENG-13)
- Update_ObservationsShrunkThenGrown_EqualsNewRunAndComputesOnlyNewEntries (ENG-13)
- Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots   (ENG-13)
- Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs        (ENG-02, ENG-03; includes a shrink across a block start)
- Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite
- Snapshot_Defaults_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfAlpha (LAB05-5)
- Snapshot_MuHalf_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfPower    (LAB05-5)
- Snapshot_Defaults_PooledFamilyRateWithinFourBinomialStandardErrors
```

`Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite` runs one run per `(n, R)` in (1, 1),
(1, 10 000) and (500, 1 000) - about 510 000 draws - retargeted through `mu0` +-5, `mu` +-5, `sigma`
0.1 and 5, `alpha` 0.001 and 0.5 and `family` 1 and 100 by recount only; Z finite, PValue in [0, 1]
(0 allowed at Delta about 2 236), theory finite. LAB05-1, LAB05-2 and LAB05-3 (what is shown and
explained) are Q-020's acceptance. LAB01-LAB04's tests keep passing unchanged.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: `Normal.Cdf` (Cody ANORM) among the primitives;
  LAB05's generation (standard form `Z = W + Delta`, the histogram in W, the strict rejection flag
  with its recount, the families by integer blocks); `Labs/Lab05/` in the lab folder list.
- `08-Testing-Strategy.md`: `Normal.Cdf` joins the special-functions bullet; a "LAB05 golden runs and
  rejection rates" bullet with the rejection-edge and W-bin margins.
- Product spec (a task): the LAB05 section of doc 04 gains "Path: /labs/hypothesis-tests (DEC-101)",
  prerequisites and time, a *URL keys* table, the product limit, presets, Try this, the strict
  rejection rule and p-value, and the readouts' undefined thresholds (DEC-104).

## Plan

Engine only, inside out, as Q-015: the normal CDF and the LAB05 definition with its link first
(independent), then the theory, then the run with its snapshot, then the pinned values; the product
spec text in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order.

**Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts
only when the user says so.**

- **One-way doors**: the `Normal.Cdf` method (task 1), the LAB05 link keys and the product limit's
  link rule as LAB05 uses it (task 2), engine v1 LAB05 generation (task 4), pinned by the golden test
  (task 5).
- **Order constraints.** This spec's PR merges only after the Q-020 spec has passed `/spec-review`
  (DEC-100). It runs on its own branch off `main`; Q-016 and Q-017 touch no LabEngine file except Q-017
  task 11 (`Lab04.cs`, `LabDefinitionTests.cs`).
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `LabLinkFormatTests.cs`,
  `LabLinkParseTests.cs` gain LAB05 methods in task 2 only; `NormalTests.cs` and `Normal.cs` change in
  task 1 only; `Lab05RunTests.cs` in tasks 4 and 5 (5 adds tests only). No existing production file
  changes except `Normal.cs`. **Expected rebase conflict**: Q-017 task 11 edits `LabDefinitionTests.cs`
  (LAB04's level test); whichever merges second resolves it by keeping both sides.
- **Test sizes**: every task's tests follow *Acceptance*'s size rule (at most 1 M draws per test;
  `n <= 20`, `R <= 300` except checkpoint tests at R up to 2 500 with `n` 1 or 2); a task runs only
  `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the solution build and tests
  once before its commit.
- **Waves**: {1, 2, 6} -> {3} -> {4} -> {5}.

## Tasks

- [x] 1. `Normal.Cdf` per *Domain* item 1 (Cody's ANORM, the `a >= 40` cutoff, the exp split), with
  coefficient constants cited at their source; **a float64 prototype against mpmath at 60 digits comes
  first**, and a miss of 1e-13 stops the task. Tests: `Cdf_ReferenceValues_WithinRelativeOneEMinusThirteen`, `Cdf_SmallSideBelowFloor_IsNonNegativeAndNotNaN`, `Cdf_IsSymmetric_SmallSideIdentical`, `Cdf_InverseCdf_RoundTrips`, `Cdf_Infinity_IsOneAndZero`, `Cdf_Zero_IsHalf`, `Cdf_NaN_Throws`, `Cdf_DecadeGrid_IsNonDecreasing`. **One-way door: the CDF method.**
  - Depends on: none
- [x] 2. LAB05 definition and link: `Lab05` (ids, slug, stream, `WorkLimit`, levels, bins,
  `Definition` with the product limit, presets and Try this, the Integer helper with a class),
  `Lab05Parameters`. Tests: `Defaults_Lab05_AreTheTableDefaults`, `Lab05_DefinitionInvariants_Hold`, `Lab05_SlugAndKeys_AreTheDecidedValues`, `Lab05_PresetsAndTryThis_HaveTheDecidedIdsAndValues`, `Lab05_NoCuratedItem_IsAboveTheWorkWarningLevel`, `Lab05_ProductLimit_IsNTimesRepsTwoMillion`, `ApplyTo_EveryLab05Preset_SetsMu0SigmaAndMuOnly`, `ApplyTo_EveryLab05PresetAndTryThis_FromAnyPresetState_IsValid`, `Format_Lab05Defaults_IsVersionAndSeedOnly`, `Format_Lab05AlphaAndFamily_WritesThem`, `Format_Lab05OverTheProductLimit_Throws`, `Parse_Lab05FormattedLink_RoundTripsWithNoRejectedKey`, `Parse_Lab05AlphaCorners_RoundTripExactly`, `Parse_Lab05OverTheProductLimit_ResetsRepsAndRejectsIt`, `Parse_Lab05AlphaOutsideRange_FallsBackAndNamesKey`, `From_Defaults_IsTheTypedDefaults`, `From_InvalidValues_Throws`, `From_OverTheProductLimit_Throws`, `ToValues_From_RoundTrips`. **One-way door: the link keys.** - Depends on: none
- [x] 3. `Lab05Theory` with `For` (validating) and internal `Of`, `PowerAt`. Tests: `For_CriticalValue_IsMinusInverseCdfOfHalfAlpha`, `For_Delta_IsRootNMuMinusMu0OverSigma`, `For_Power_AtMuEqualsMu0_IsAlpha`, `For_Power_ReferenceValues`, `For_ExpectedRates_FollowIsNullTrue`, `For_ExpectedFamilyRate_IsOneMinusOneMinusRateToTheM`, `PowerAt_EqualsPowerAtTheParametersMu`, `PowerAt_NonFiniteMu_Throws`, `For_InvalidParameters_Throws`. - Depends on:
  1, 2
- [x] 4. `Lab05Run` with `Lab05Test` and `Lab05Snapshot`: per-replicate generators, the prefix-mean
  buffer and `_valid`, W and Delta, the histogram in W with checkpoints, the rejection helper and
  recount, families from the rejection prefix and `Regroup`, `Retarget`/`Fill`/`Ready`/`Unfilled`/
  `Update`, `Test`, `RunningRejectionRate`, `FamilyHasRejection`, `Snapshot`, `Provisional`. Tests: `For_EqualsSnapshotTheory`, `Test_ReplicateR_ReadsTheLab05ObsStreamRInOrder`, `Test_ZIsRootNXbarMinusMu0OverSigmaFromTheObservations`, `Test_PValue_IsTwiceCdfOfMinusAbsZ`, `Test_Rejected_IsStrictAbsZOverCriticalValue`, `Test_OutOfRangeOrBeyondReady_Throws`, `RunningRejectionRate_OutOfRangeOrBeyondReady_Throws`, `FamilyHasRejection_OutOfRangeOrBeyondReady_Throws`, `FamilyHasRejection_EqualsAnyRejectedTestInTheBlock`, `Snapshot_AtZero_RateAndPValueNeedOneFamilyNeedsM`, `Snapshot_CountsRateFamiliesAndHistogram_AreOverTheFirstPReplicates`, `Snapshot_AtK_EqualsRunningRejectionRateAtK`, `Snapshot_IncompleteTrailingBlock_IsExcluded`, `Snapshot_HistogramIsOverW_EdgesMapToZByDelta`, `Snapshot_ProgressOutOfRange_Throws`, `Snapshot_BeyondReady_Throws`, `Snapshot_EachCall_ReturnsFreshObjects`, `Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot`, `Snapshot_AcrossCheckpoints_EqualsRefoldFromZero`, `Provisional_AtOrBelowReady_EqualsSnapshot`, `Provisional_AboveReady_TakesValuesAtReady`, `Provisional_OutsideZeroToMax_Throws`, `Fill_StopsAtTargetAndMaxItems_ReturnsReady`, `Fill_InChunksOfAnySize_EqualsUpdate`, `Fill_NegativeArguments_Throw`, `Fill_MaxItemsBelowOneReplicateCost_ComputesNothing`, `Constructor_LeavesRunComplete`, `Unfilled_ReadyIsZeroAndComputesNothing`, `Unfilled_ThenFill_EqualsUpdate`, `Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged`, `Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged`, `Retarget_ModelChange_KeepsHistogramAndDrawsNothing`, `Retarget_AlphaChange_RecountsEqualToNewRun`, `Retarget_FamilySizeChange_RegroupsEqualToNewRunAndDrawsNothing`, `Retarget_ModelChangeWithReplicatesShrunk_EqualsNewRun`, `Retarget_ReplicatesShrunkMidBlockThenGrown_FamiliesEqualNewRun`, `Retarget_FamilySizeChangeDuringPartialFill_EqualsNewRun`, `Retarget_ReplicatesShrunkAcrossCheckpointWithAlphaAndFamilyChange_EqualsNewRun`, `Retarget_ObservationsChangeAfterCheckpoints_SnapshotsEqualNewRun`, `Retarget_SeedChange_ResetsReadyToZero`, `Retarget_NChange_ResetsReadyAndKeepsPrefixBelowSmallerN`, `Retarget_ReplicatesGrown_KeepsReady`, `Retarget_ReplicatesShrunk_ReadyIsMinOfReadyAndR`, `Retarget_DuringPartialFill_SupersedesOldInputs`, `Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots`, `Update_ObservationsShrunkThenGrown_EqualsNewRunAndComputesOnlyNewEntries`, `Update_ReplicatesGrownThenShrunk_RestoresIdenticalSnapshots`, `Update_SeedChangeAfterReplicatesShrunkThenGrown_EqualsNewRun`, `Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs`, `Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite`. **One-way door:
  engine v1 LAB05 generation.** - Depends on: 3
- [x] 5. Pinned v1 golden values (margins first) and the statistical tests (one shared lazy pool).
  Tests: `Snapshot_Defaults_MatchesPinnedV1GoldenValues`, `Snapshot_MuHalfNOne_MatchesPinnedV1GoldenValues`, `Snapshot_Defaults_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfAlpha`, `Snapshot_MuHalf_PooledRejectionRateOver40SeedsWithinFourBinomialStandardErrorsOfPower`, `Snapshot_Defaults_PooledFamilyRateWithinFourBinomialStandardErrors`. **One-way door: the pinned values.** - Depends on: 4
- [x] 6. Product spec: the LAB05 section of `04-labs-probability-statistics.md` (path, prerequisites
  and time, URL keys, the product limit, presets, Try this, the strict rejection rule and p-value, the
  readouts' undefined thresholds). No tests (documentation). - Depends on: none

## Open questions

Answered:

1. **The next three specs** - Q-018 LAB05 model, Q-019 lab session extraction, Q-020 LAB05 page;
   gating and ranges as above. Default proposed by product-owner, numbering, order and ranges decided
   by tech-lead - DEC-100. Q-019 and Q-020 can be specced accurately only after Q-017's code and Q-019's
   spec respectively (tech-lead).
2. **Link and model** (path, keys with `family`, alpha as a fraction, no view key, the strict rule,
   the product limit, curated items under the level). Default proposed by product-owner - DEC-101.
3. **Product limit** - kept at `n * R <= 2 000 000`. Product-owner made "no limit" conditional on the
   cost not growing with n; tech-lead's design draws n observations per replicate, so it does, and the
   limit stands (main agent). Tech-lead had proposed no limit (memory 40 MB at 5 M draws was within
   ENG-65); with the limit one state at the limit holds about 16 MB (at most 40 MB, since buffers
   never shrink) and the N\* probes end at 2 000 000.
4. **Presets** - Cohen's d benchmarks. Default proposed by product-owner - DEC-102.
5. **Try this** - five items. Default proposed by product-owner - DEC-103.
6. **Readouts** - the label switch on exact equality, the family theory also off H0, the undefined
   thresholds, the "< 1e−99" floor for the page. Default proposed by product-owner - DEC-104.
7. **Generation, storage, the histogram in W, recount, families, retarget table** - decided by
   tech-lead (Lab04Run and Lab03Run precedents).
8. **`Normal.Cdf`** - Cody's ANORM, relative 1e-13, prototype first. Decided by tech-lead (industry
   practice).
9. **Work warning level** 200 000, retuned by Q-020. Default proposed by tech-lead.
10. **No code now** - the user asked on 2026-10-19 to design the next three specs without writing
    their code; this spec stops at Accepted.

11. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: families derived
    from the rejection prefix (a running flag broke after an R shrink below a block start), Regroup
    O(Ready / m), and the order R shrink -> recount -> regroup once; `Normal.Cdf` returns 0 from
    `a >= 40` (16 a overflowed to a NaN near `double.MaxValue`), the subnormal and 0 wording, the
    symmetric test bitwise; checkpoint tests at R up to 2 500 (the R <= 300 rule wrote no checkpoint
    above 0); the round-trip tolerance `1e-13 + 1e-14 x^2`; the memory ceiling 40 MB (buffers never
    shrink); the `n` row recreates the histogram; the p-value may disagree with the flag only within
    about 1e-13 of the edge; `For`/`Of`, `PowerAt`'s domain; `Lab05.cs`'s Integer helper with a class;
    the licence wording (coefficients only, cited; no TOMS 715 or pnorm.c code); the shared Lazy pool;
    eight tests added, `Lab05_FamilyKey_IsNotM` folded into the keys test. Main agent: none beyond
    these.

12. **`FamilyHasRejection(b)`** (a Q-020 requirement, found while designing the LAB05 page): the
    families chart is a grid of the last 100 complete families (DEC-118), each filled when it holds a
    rejection; `_familyPrefix` gives that at O(1) and stays right after a regroup, where reading
    `Test(r)` over up to 10 000 tests per frame would allocate. It replaces the `RunningFamilyRate`
    accessor first proposed for a running-share chart that product-owner then replaced by the grid.
    Decided by tech-lead; added before any code (this spec has none yet).

Open: none.
