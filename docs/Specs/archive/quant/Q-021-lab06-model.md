# Q-021 - LAB06 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-013, Q-015 and Q-018: it fixes a public URL format (the LAB06 link keys, ENG-40) and
pins engine-versioned values (LAB06's generation, its positions and its statistics, ENG-44). Those
are one-way doors once a link has been shared. All of it lives in the zone's engine library.

This is the first of the next four specs (DEC-130, product-owner; numbering, order and ranges by
tech-lead): **Q-021** (this spec) is LAB06 "Random walks" - model, computation and link, no UI;
**Q-022** is the LAB06 page; **Q-023** is LAB07 "Monte Carlo" - model, computation and link;
**Q-024** is the LAB07 page. The LAB06 chain and the LAB07 chain are specced in parallel by two
writers. Code merges in this order: Q-018 and Q-019, then Q-020; Q-021 any time after Q-018; Q-022
after Q-020 and Q-021; Q-023 any time after Q-018; Q-024 after Q-022 and Q-023. Q-018, Q-019 and Q-020 have merged (PR 142 the last, start gate
2026-10-19). Q-021 merges only
after the Q-022 spec has passed `/spec-review` (DEC-100's rule); LAB06 is listed in the catalogue,
the Labs menu and About only once Q-022 merges (DEC-33). By the user's instruction of 2026-10-19
these specs are designed now and **no code is written** for them until the user says so; this spec
is reviewed and planned, and its tasks wait.

**Decision numbers.** Q-020 up to DEC-129, Q-021 DEC-130..139, Q-022 DEC-140..154, Q-023
DEC-155..164, Q-024 DEC-165..179; an unused number stays unused (DEC-100); a spec that runs out
takes the next free number from DEC-180 and says so in its header.

**The run member pattern** (Q-009, as `Lab02Run` follows it): `Retarget`, `Fill(target,
maxItems)`, `Ready`, `Max`, `IsComplete`, `Update` (= `Retarget` then `Fill(Max,
int.MaxValue)`), `Snapshot(progress)` (requires `progress <= Ready`), `Provisional(progress)`,
`Unfilled(parameters, seed)` and `Theory.For(parameters)`. No shared interface is extracted.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB05 (`Labs/Lab01/` .. `Labs/Lab05/`).
LAB06 is defined in `docs/Quant/spec/04-labs-probability-statistics.md` (*LAB06 - Random Walks*),
and none of it exists:

- **No LAB06 definition.** No path, URL keys, product limit mechanics, presets or "Try this"; doc 04
  names the parameters, the limit `K x M <= 5 000 000`, the stream `("lab06", "steps", j)`, the
  views, the readouts and the acceptance criteria.
- **No walks.** Nothing draws `M` paths of `K` steps `eps_i = +1 if U_i < p else -1`, keeps the
  positions `S_k`, or computes at a step `k` the mean, the variance and the share with `S_k > 0`
  over all `M` paths, the distribution of `S_k` against the exact pmf, or the fraction of steps each
  path spends above zero against the arcsine law.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab06/` (namespace `.Labs`), behind the existing
  banned-API analyzer, with no new project, no new package and no new engine primitive (the
  position pmf is `Binomial`).
- Given LAB06's parameters, a seed and a progress `k` (steps), the library returns, bit-exact where
  the value comes from integers and IEEE division or square root alone, and within the Q-003
  tolerances (relative 1e-12, or absolute 1e-12 near zero) where it goes through libm:
  - every path's position `S_i` for `i` in `0..k`;
  - over all `M` paths at step `k`: the mean and the sample variance of `S_k`, the count and share
    with `S_k > 0`, the histogram of `S_k` over DEC-22's display range of `Binomial(k, p)` with its
    exact masses, and the histogram of each path's fraction of steps `1..k` with `S > 0` in 20 bins;
  - the theory at any step: mean `k(2p - 1)`, variance `4kp(1 - p)`, the band half width
    `2 sqrt(4kp(1 - p))`, the share `P(Bin(k, p) > k / 2)`, and the arcsine law's bin masses.

  Every value is undefined with a reason wherever it is undefined.
- `Lab06Run` follows the run member pattern with the step as its progress unit, all paths advancing
  together; `Fill` in chunks of any size and `Update` give the same values.
- A LAB06 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab06.Definition`. A
  bad link opens the defaults for what it got wrong and names those keys (ENG-42); a link over
  `K x M <= 5 000 000` drops `paths` (or `steps` when `paths` was not in the link) and names it. No
  valid link can make the run throw.
- Live parameters hold by construction:
  - a `p` change re-derives every path's positions from the same base uniforms (ENG-10, ENG-12): it
    re-reads each path's stream from its start, so the values equal a new run's bit for bit;
  - `K` and `M` are prefix-stable (ENG-13, LAB06-4); a seed change keeps progress (ENG-15);
  - the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB06 section of doc 04 carries the path, prerequisites, the transform, URL keys, the product
  limit, preset ids, Try-this sets, the readouts' thresholds and the time-above-zero rule (a task).
- Nothing is user-visible yet (Q-022). LAB01-LAB05's generated values do not change, their runs are
  untouched, and `EngineVersion.Current` stays 1.

## Out of scope

- **Everything on the page** (Q-022): the island and prerender, the three charts (paths, position
  distribution, time above zero), the 200 drawn paths (DS-14) and the per-path drawing grid, the
  axes, the highlighted path 1, the panel, readouts and their wording ("Needs at least 1 step.",
  "Needs at least 2 paths."), the arcsine caption off `p = 0.5`, the playback rate (1x = 25
  steps/s), copy (LAB06-2's explanation, preset and Try-this texts), catalogue card, menu, About.
- **The work warning display** (ENG-63) and the retuning of `Lab06.WorkWarningLevel`: Q-022.
- **Performance and memory measurement**: Q-022.
- **A lazy or incremental `p` change** (flipping only the steps whose uniform lies between the old and
  the new `p`): a flipped step shifts every later position, so a `p` change is O(K x M) with or without
  stored uniforms; storing them (8 bytes per step) would put the retained bound at about 264 MB, over
  ENG-65 (*Domain*, item 3; tech-lead, review 2026-10-19).
- **Feller's tie convention** for time above zero (a step ending at 0 counts as positive when it
  came from above): not used; the strict count is the product definition (DEC-135).

### Requirements on Q-022

- **R1, work warning and N\*.** `Lab06.WorkWarningLevel` starts at 500 000 steps (`K x M`). Q-022
  measures N\* at x6 by the Q-011 method, starting at 500 000: on a pass it probes 1 000 000, then
  2 000 000; on a fail it probes 250 000 (the defaults), then 100 000; at most three probes, so
  5 000 000 is never probed (a `paths` flick from 1 at K fixed with progress t = K, so every new walk
  is filled - a `steps` flick leaves the progress where it was and measures no fill; amended for
  Q-022; the fail branch extended to 100 000 by tech-lead at the start gate, 2026-10-19; 3 repeats),
  and a `p` release at the same size (the worse of the two decides each probe; tech-lead,
  review 2026-10-19), and retunes the level; if it
  ends below a curated item or the defaults (250 000), product-owner lowers that item's `paths`
  first (DEC-56's rule); if 100 000 fails, the level is 100 000 (DEC-53's floor) and the miss is a named
  residual. It also checks once that a `p` drag at the defaults holds ENG-61 at x6 with
  the progressive preview (a `p` change re-derives every step).
- **R2, fill plan.** A step costs `M` items (one per path): `FillPolicy` plans with `M` items per
  progress unit. A `p` change sets `Ready` to 0 and refills from the stream (ENG-14's preview is the
  first `Ready` steps of all paths).
- **R3, all paths count.** Every readout and both small charts come from the snapshot, which is
  over all `M` paths (LAB06-2, ENG-41); only the paths chart draws the first 200 (DS-14), reading
  `Position(j, i)`.
- **R4, the panel** reads `Lab06.Definition.EffectiveMax(id, values)` for the `steps` and `paths`
  maxima and stops a drag there (Q-014's `LabControls.ProductStop`).
- **R5, the position chart** maps an up-count `j` to the position `2j - k`; the bars are the
  snapshot's `Positions` (over up-counts) with `PositionMasses` as the theory.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB06 link
format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### LAB06 (`Labs/Lab06/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab06` (static) | `const string Id = "lab06"`; `const string Slug = "random-walks"`; `const string StreamName = "steps"`; `const string ProgressUnit = "step"`; `const int WorkLimit = 5_000_000`; `const int WorkWarningLevel = 500_000`; `const double BandZ = 2`; `const int TimeAboveBinCount = 20`; `static LabDefinition Definition`; parameter-id constants `UpProbabilityId`, `StepsId`, `PathsId` |
| `Lab06Parameters` (`sealed record`) | `UpProbability` (p), `Steps` (K), `Paths` (M); `static Lab06Parameters From(ParameterValues values)` with the `Lab05Parameters.From` rules (a broken product limit throws); `ParameterValues ToValues()` |
| `Lab06Theory` (`sealed record`) | `double UpProbability`; `int Steps`; `bool IsFair` (`UpProbability == 0.5`); `double MeanAt(int k)` (`k * (2 p - 1)`); `double VarianceAt(int k)` (`4 * k * p * (1 - p)`); `double BandHalfWidthAt(int k)` (`Lab06.BandZ * Math.Sqrt(VarianceAt(k))`); `double PositiveShareAt(int k)` (`P(Bin(k, p) > k / 2)` from `Binomial(k, p).Mass`, *Domain* item 6); `static double ArcsineCdf(double x)` (`2 / pi * asin(sqrt(x))` on [0, 1]); `static double ArcsineMass(int bin)` (`ArcsineCdf((bin + 1) / 20.0) - ArcsineCdf(bin / 20.0)`); `static Lab06Theory For(Lab06Parameters parameters)` (validates, then an internal `Of`, as `Lab04Theory`) |
| `Lab06Run` (`sealed class`, no interface, mutable, single owner) | `Lab06Run(Lab06Parameters parameters, Seed seed)`; `static Lab06Run Unfilled(Lab06Parameters parameters, Seed seed)`; `void Retarget(...)`; `void Update(...)`; `int Fill(int target, int maxItems)`; `int Max` (= K); `int Ready`; `bool IsComplete`; `Lab06Parameters Parameters`; `Seed Seed`; `int Steps`; `int Paths`; `int Position(int path, int step)`; `Lab06Snapshot Snapshot(int progress)`; `Lab06Snapshot Provisional(int progress)`; internal `ItemsComputed` |
| `Lab06Snapshot` (`sealed class`) | `int Progress`; `int Prefix`; `bool IsProvisional => Prefix < Progress`; `int Paths` (M); `Estimate Mean`; `Estimate Variance`; `int PositiveCount`; `Estimate PositiveShare`; `DiscreteHistogram Positions` (over up-counts, a copy the caller owns); `IReadOnlyList<double> PositionMasses`; `IReadOnlyList<int> TimeAboveCounts` (length 20); `Lab06Theory Theory` |

Indexes are 0-based in code for paths: path `j` in code is doc 04's path `j + 1`, and stream item `j`.
Steps are 1-based as in doc 04: `S_0 = 0` and step `i` (1..K) is the path's `i`-th uniform.

**Accessors.** `Position(path, step)` is `S_step` of that path: `path` outside `0..M-1` or `step`
outside `0..K` throws `ArgumentOutOfRangeException`, `step > Ready` `InvalidOperationException`;
`Position(path, 0)` is 0. O(1), no allocation (Q-022's paths chart reads it per grid point, as
LAB02's chart reads `RunningMean`).

**Progress contract.** Q-010's, verbatim with LAB06's names: the progress unit is the step across all
paths; `Ready` is the minimum over the current paths of the steps valid for the current inputs,
capped at K (so it drops to 0 when M grows or `p` changes, and may rise when M shrinks); `Max` = K;
`Fill(target, maxItems)` raises `Ready` towards `min(target, Max)` in step order, step `i` costing one
item per current path whose valid count is below `i`, stopping after the last step whose cost fits
and computing nothing for one that does not; a negative argument throws. `Retarget` computes no step
and changes nothing when it throws (the violations and the theory are computed before any state
changes). `Unfilled` allocates no path buffer. `Update` is `Retarget` then `Fill(Max,
int.MaxValue)`; the constructor leaves the run complete.

**Snapshots.** `Snapshot(k)` requires `k` in `0..K` (`ArgumentOutOfRangeException`) and `k <= Ready`
(`InvalidOperationException`). `Provisional(k)`, for `k` in `0..Max`, is the snapshot at
`min(k, Ready)` with `Progress = k`; it equals `Snapshot(k)` when `k <= Ready`. Every snapshot returns
fresh objects the caller owns, and is computed in O(M + k) from the stored positions (the
`Binomial(k, p)` constructor builds its CDF table, `Binomial.cs:114-123`), one `Binomial` instance per
snapshot, no checkpoint: the snapshot builds exactly one `Binomial(k, p)` and takes `DisplayRange` and
`PositionMasses` from it; `PositiveShareAt(k)` builds its own when called, so a page that needs it per
frame reads it once per frame, not per readout (tech-lead, review 2026-10-19; default proposed).

### LAB06 definition

Path `/labs/random-walks` (DEC-48's slug rule), title "Random walks". Progress unit `step`; the size
parameter for progress is `steps`. Parameters, in this order (DEC-131, product-owner; keys checked by
tech-lead):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `p` | `p` | Real | Model | 0 .. 1 | 0.5 |
| `steps` | `steps` | Integer | Size | 1 .. 10 000 | 500 |
| `paths` | `paths` | Integer | Size | 1 .. 5 000 | 500 |

- Every parameter always applies; no constraint; product limit `ProductLimit("steps", "paths",
  5 000 000)` (Q-013's rule: `steps`' maximum `min(10 000, floor(5 000 000 / M))`, `paths`'
  `min(5 000, floor(5 000 000 / K))`; a link over it drops `paths`, or `steps` when `paths` was not in
  the link, with the ENG-42 notice - `ProductLimit`'s existing reset rule). `v`, `s`, `t` follow
  DEC-29; `t` is in `0..K`. `p` is written shortest round-trip (`p=0.55`); it means a probability, as
  `p` does in LAB01-LAB03 links.
  (The `steps` branch is unreachable at the decided ranges and defaults - 10 000 x 500 = 5 000 000 - and
  stays as the shared rule; *Open questions* 15.)
- No view key: the paths, the position distribution and the time above zero are always shown
  (DEC-135). The highlighted path is always path 1 (code 0), not a parameter (DEC-48's rule).
- `Lab06.WorkWarningLevel` = 500 000 is the initial ENG-63 level (R1); no curated item sets `K x M`
  above it, and none above the defaults' 250 000 (DEC-56's rule, kept robust to a lower N\*).
  Default seed `3f9a01c2` (DEC-21; Q-022 may override it only with the reason DEC-21 asks for).
- `Lab06.cs`'s helpers: `Real(...)` and `Integer(id, key, ...)` with the class fixed to Size
  (`Lab04.cs`'s shape; every LAB06 integer is a size).

**Presets** (DEC-132, product-owner; UX-16): `fair` (p 0.5), `slight-drift` (p 0.55), `drift-down`
(p 0.45), `strong-drift` (p 0.75); each sets only `p` and keeps `steps`, `paths`, seed and progress.

**Try this** (DEC-133, product-owner): each sets only the listed values, keeps the seed, and ends at
progress *End*, in this order:

| Id | Sets | K x M |
|---|---|---|
| `try-one-vs-crowd` | `p` 0.5, `steps` 500, `paths` 1 (the text asks to raise paths to 500) | 500 |
| `try-sqrt-spread` | `p` 0.5, `steps` 2 000, `paths` 100 | 200 000 |
| `try-drift-wins` | `p` 0.55, `steps` 5 000, `paths` 50 | 250 000 |
| `try-arcsine` | `p` 0.5, `steps` 1 000, `paths` 250 | 250 000 |
| `try-certain` | `p` 1, `steps` 500, `paths` 500 | 250 000 |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB06 generation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB06 generation

1. **Base uniforms** (decided by tech-lead, `Lab02Run`'s layout: one stream item per path with
   sequential outputs): step `i` (1-based) of path `j` (0-based) uses the `i`-th `NextUniform()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab06", "steps"), (ulong)j))`.
2. **Transform.** `eps_i = U_i < p ? +1 : -1` (strict), `S_0 = 0`, `S_i = S_(i-1) + eps_i`, in `int`.
   With ENG-32's open interval `U` in `[2^-53, 1 - 2^-53]`, `p = 0` gives every step -1 and `p = 1`
   every step +1 exactly (LAB06-3); the step is monotone in `p` (doc 04). Every value of the run is
   an integer or one IEEE division or square root of integers, so the generation and the empirical
   statistics are bit-exact on every platform (no libm, no rejection-edge margin).
3. **Buffers** (tech-lead, review 2026-10-19; replaces the stored-uniform default): per path two `int` buffers, the positions `_positions[j][i - 1] = S_i` and the
   above-zero prefix `_above[j][i - 1]` = the number of steps `1..i` with `S > 0`, and one count
   `_valid[j]`; **no uniform buffer** (LAB04's posture). A path's generator state is kept, so
   appending steps continues its stream; `_valid` is never lowered by a `K` change. Invariant: path
   `j`'s generator has produced exactly `_valid[j]` uniforms (as `Lab02Run`'s drawn count). A buffer grows to
   exactly the K needed (no doubling) and never shrinks. Memory: 8 bytes per step, 40 MB for one
   state at the product limit; since buffers never shrink, the worst retained total over any sequence
   of states is bounded by path `j` holding `min(10 000, floor(5 000 000 / (j + 1)))` steps, about
   16.5 M steps or 132 MB, within ENG-65's 256 MB. Storing the uniforms too (8 more bytes per step)
   would put that bound at about 264 MB, over ENG-65, which is why a `p` change re-reads the stream.
4. **Fill.** For each current path, from its valid count up to the target step: draw the next uniform,
   step, store `S_i` and the above prefix `_above[i - 1] = _above[i - 2] + (S_i > 0 ? 1 : 0)`,
   counting 1 item per step (`ItemsComputed`). All paths are filled to the same `stop`, so a preview
   prefix is the first `Ready` steps of every path (ENG-14).
5. **Snapshot** at `k = Prefix` over the current `M` paths, in path order:
   - `sum = sum of S_k` and `sumSquares = sum of S_k^2` in `long` (exact: `|S_k| <= 10 000`,
     `M <= 5 000`); `Mean = (double)sum / M`; `Variance` the sample variance
     `(double)(M * sumSquares - sum * sum) / ((double)M * (M - 1))` (ENG-50's `k - 1` divisor, over
     paths; the numerator exact in `long` and below `2^53`); `PositiveCount` the paths with `S_k > 0`,
     `PositiveShare = (double)PositiveCount / M`;
   - `Positions`: a `DiscreteHistogram` over the up-count `u = (S_k + k) / 2` on
     `new Binomial(k, p).DisplayRange` (DEC-22's range; values outside count in Below and Above), one
     `Add` per path; `PositionMasses[x - Lower] = Binomial.Mass(x)` over the same range, from the same
     instance. At `k = 0` the range is the single value 0 (a degenerate binomial) holding every path;
   - `TimeAboveCounts[b]`: the number of paths whose fraction `a / k` of steps ending strictly above
     zero (`a = _above[k - 1]`; a step ending at 0 counts as neither above nor below, DEC-135) falls in bin `b = min(19, (20 * a) / k)`, integer division - so a fraction
     on an inner edge goes to the upper bin and 1 to the last, closed bin (DEC-22), with no floating
     point; all 0 at `k = 0`;
   - at `k = 0`, `Mean`, `Variance` and `PositiveShare` are undefined with
     `NeedsAtLeastObservations(1)` (DEC-134: "Needs at least 1 step."); for `k >= 1` and `M = 1`,
     `Variance` is undefined with `NeedsAtLeastObservations(2)` (two paths); the theory is always
     defined. No new `UndefinedReason`; Q-022 words a `NeedsAtLeastObservations(2)` as paths.
6. **Theory** (`Lab06Theory`): the closed forms of the table above, for `k` in `0..Steps`
   (`ArgumentOutOfRangeException` outside); `PositiveShareAt(k)` is `P(S_k > 0) = P(up-count >
   floor(k / 2))` from the masses of one `Binomial(k, p)`: for `p <= 0.5` the sum of `Mass(x)` for `x`
   from `k` down to `floor(k / 2) + 1` (small terms first, so a tiny upper tail keeps its relative
   accuracy, where `1 - Cdf` would round it to 0 or 1e-16), for `p > 0.5` one minus the sum of
   `Mass(x)` for `x` from 0 up to `floor(k / 2)`; 0 at `k = 0`, exactly 0 or 1 at `p` 0 or 1 (a
   degenerate binomial);
   `ArcsineCdf` throws outside [0, 1] or at NaN, `ArcsineMass` outside `0..19`. `For(parameters)`
   needs no run and equals a snapshot's `Theory`.
7. **Updates** through `Retarget` (then `Fill`) or `Update` (decided by tech-lead, Lab02Run's
   table; the `p` row by the main agent per item 3):

   | Change | What it does | Ready |
   |---|---|---|
   | seed | new base key; every retained path reseeded, `_valid` 0 | 0 |
   | `p` changed | every retained path reseeded, `_valid` 0 (the same uniforms are re-read) | 0 |
   | K grown | nothing; paths continue their streams | min over the paths' valid counts, capped at K (may rise to steps kept from before a shrink) |
   | K shrunk | nothing; `_valid` kept beyond K for a regrow | `min(Ready, K)` |
   | M grown | new generators for the new paths, `_valid` 0 | 0 until they catch up |
   | M shrunk | nothing; paths at or above M kept for a regrow | min over the remaining paths, capped at K |

   `Ready` is always `min(K, min over j < M of _valid[j])`. `p` "changes" when the new value is not
   `double.Equals` the current one (0 and -0 are one value; the comparison `U < p` cannot tell them
   apart).

   Combined changes: a seed or `p` change wins and the size rows only set the counts. After any
   sequence of updates the run gives the same values as a new run with the final inputs.

## Acceptance

Tolerances and fixtures are Q-003's and Q-010's: positions, counts, `Mean`, `Variance` and the shares
bit-exact (integers and one IEEE operation); the closed-form theory through `System.Math` at relative
1e-12, or absolute 1e-12 near zero; values from `Binomial.Mass` (`PositionMasses`, `PositiveShareAt`)
at relative 1e-9 against mpmath at 60 digits, the source cited in the test - `ln pmf` is a difference
of log-factorials near `k ln k`, about 1e5 at `k` 10 000, so its absolute rounding is about 2e-11
(the `Binomial` tests' own posture).

- **Golden values** from this implementation, seed `3f9a01c2`, at the defaults and at (p 0.55,
  K 200, M 300), pinned as engine v1: `Position(j, i)` for `j` = 0, 1 and M - 1 at `i` = 1, 2, 100 and
  K; `Mean`, `Variance`, `PositiveCount`, every `Positions` count with Below and Above, and every
  `TimeAboveCounts` entry at progress 1, 2, 100 and K. No margin is needed (item 2).
- **Statistical tests** (3.8; decided by tech-lead's rule for LAB05): at p 0.5 and p 0.55, K 100,
  M 500 over seeds 0..9 (500 000 steps per `p`, pooled once in a shared `Lazy` as Lab04RunTests'
  `PooledDefaults`): the pooled mean of `S_100` within 4 SE of `100 (2p - 1)`; the pooled sample
  variance within 4 SE of `400 p (1 - p)`, the SE from the exact fourth central moment of
  `2 Bin(100, p)`; the pooled share with `S_100 > 0` within 4 binomial SE of `PositiveShareAt(100)`.
- **Test sizes** (the user's rule, 08): every test at most 1 M steps and well under a second; sequence,
  chunk and retarget tests at `K <= 300`, `M <= 50`; the LAB06-2 test at M 400 (more than the 200
  drawn) and K 20.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

Lab06TheoryTests
- MeanAt_IsKTimesTwoPMinusOne
- VarianceAt_IsFourKPOneMinusP
- BandHalfWidthAt_IsTwoRootVariance
- PositiveShareAt_IsBinomialMassAboveHalfK              (k odd and even; k 0 gives 0)
- PositiveShareAt_PZeroAndOne_AreZeroAndOne                      (k >= 1)
- PositiveShareAt_ReferenceValues                                 (mpmath: p 0.5 k 1, 2, 100, 10 000; p 0.55 k 1 000)
- PositiveShareAt_SmallUpperTail_KeepsRelativeAccuracy            (p 0.45, k 10 000; p 0.3, k 2 000; mpmath)
- MeanVarianceBandAndShareAt_KOutsideZeroToSteps_Throw
- ArcsineCdf_ReferenceValues                                     (0, 0.25 -> 1/3, 0.5 -> 1/2, 1)
- ArcsineCdf_OutsideUnitOrNaN_Throws
- ArcsineMass_SumsToOneAndIsSymmetric
- ArcsineMass_OutsideBins_Throws
- IsFair_IsExactlyHalf
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests
- Defaults_Lab06_AreTheTableDefaults
- Lab06_DefinitionInvariants_Hold
- Lab06_SlugAndKeys_AreTheDecidedValues
- Lab06_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab06_NoCuratedItem_IsAboveTheDefaultWork                      (each K x M <= 250 000 <= WorkWarningLevel)
- Lab06_ProductLimit_IsStepsTimesPathsFiveMillion                (EffectiveMax("paths") = 500 at K 10 000; EffectiveMax("steps") = 1 000 at M 5 000)

PresetTests
- ApplyTo_EveryLab06Preset_SetsPOnly
- ApplyTo_EveryLab06PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                         (Links/)
- Format_Lab06Defaults_IsVersionAndSeedOnly
- Format_Lab06PStepsAndPaths_WritesThem
- Format_Lab06OverTheProductLimit_Throws

LabLinkParseTests                                          (Links/)
- Parse_Lab06FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab06PCorners_RoundTripExactly                           (0, 1, 0.55)
- Parse_Lab06OverTheProductLimit_ResetsPathsAndRejectsIt
- Parse_Lab06StepsAloneAtTheMaximum_IsAtTheLimitAndKept         (steps=10000 alone: 10 000 x the default 500 = 5 000 000, at the limit, nothing rejected; see *Open questions* 15)
- Parse_Lab06POutsideRange_FallsBackAndNamesKey                  (p=-0.1, 1.1, NaN)

Lab06ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- From_OverTheProductLimit_Throws
- ToValues_From_RoundTrips

Lab06RunTests
- Position_PathJ_ReadsTheLab06StepsStreamJInOrder
- Position_EveryIncrementIsPlusOrMinusOne                         (LAB06-1)
- Position_HasTheParityOfTheStep                                  (LAB06-1)
- Position_StepZero_IsZero
- Position_UpIsStrictUniformBelowP                               (eps = +1 exactly when U < p, from the stream)
- Position_OutOfRangeOrBeyondReady_Throws
- Snapshot_PZero_EveryPathIsMinusKAndVarianceIsZero               (LAB06-3)
- Snapshot_POne_EveryPathIsPlusKAndVarianceIsZero                 (LAB06-3)
- Snapshot_StatisticsUseAllPaths_NotTheFirst200                   (LAB06-2: M 400, against a reference over all 400)
- Snapshot_MeanAndVariance_AreExactIntegerSumsOverPaths          (bitwise against the stated formula)
- Snapshot_OnePath_VarianceNeedsTwo
- Snapshot_AtZero_MeanVarianceAndShareNeedOne
- Snapshot_AtZero_PositionsHoldEveryPathAtZeroAndTimeAboveIsEmpty
- Snapshot_Positions_AreUpCountsOverTheBinomialDisplayRange       (Below and Above counted)
- Snapshot_PositionMasses_AreBinomialMassesOverTheRange
- Snapshot_TimeAbove_CountsStepsWithStrictlyPositivePosition      (against a reference from the stream; a step ending at 0 not counted)
- Snapshot_TimeAbove_EdgeFractionGoesToUpperBinAndOneToLast
- Snapshot_PositiveShare_IsStrictlyAboveZeroOverAllPaths
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_PDriftShortRun_MatchesPinnedV1GoldenValues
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
- Retarget_OverTheProductLimit_ThrowsAndLeavesRunUnchanged
- Retarget_PChange_ResetsReadyAndRefillEqualsNewRun
- Retarget_SameP_KeepsReadyAndComputesNothing
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_StepsGrown_KeepsReady
- Retarget_StepsShrunk_ReadyIsMinOfReadyAndK
- Retarget_PathsGrown_ReadyIsZeroUntilNewPathsCatchUp
- Retarget_PathsShrunk_ReadyIsMinOverRemainingPaths
- Retarget_DuringPartialFill_SupersedesOldInputs
- Update_StepsGrownThenShrunk_RestoresIdenticalSnapshots         (ENG-13, LAB06-4)
- Update_StepsGrown_LeavesExistingStepsUnchanged                  (LAB06-4)
- Update_StepsShrunkThenGrown_ComputesOnlyNewSteps
- Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots         (ENG-13)
- Update_PChangeThenBack_RestoresIdenticalSnapshots
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs        (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite
- Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors
- Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors
- Snapshot_PooledPositiveShareWithinFourBinomialStandardErrors
```

`Update_ParameterRangeCorners_DoNotThrowAndValuesAreFinite` runs one run per `(K, M)` in (1, 1),
(10 000, 1), (1, 5 000) and (1 000, 50) - about 65 000 steps - retargeted through `p` 0, 0.5 and 1;
every value finite or undefined with a reason, theory finite. LAB06's explanation of LAB06-2 (all
paths count) is Q-022's acceptance. LAB01-LAB05's tests keep passing unchanged.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: LAB06's generation (one stream item per path, the
  strict up-step, positions and the above-zero prefix in `int`, no uniform buffer, a `p` change
  re-reading the streams, the up-count histogram over the binomial display range, the integer
  time-above bins); `Labs/Lab06/` in the lab folder list.
- `08-Testing-Strategy.md`: a "LAB06 golden runs and walk statistics" bullet (bit-exact goldens, the
  pooled mean, variance and share tests).
- Product spec (a task): the LAB06 section of doc 04 gains "Path: /labs/random-walks (DEC-131)",
  prerequisites and time, the transform line, the product limit, a *URL keys* table, presets, Try
  this, the readouts' thresholds (DEC-134) and the time-above-zero rule (DEC-135).

## Plan

Engine only, inside out, as Q-018: the LAB06 definition with its link first, then the theory, then the
run with its snapshot, then the pinned values; the product spec text in parallel. No `*.Sdk`, no
endpoint, no migration, no deployment order.

**Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts
only when the user says so.**

- **One-way doors**: the LAB06 link keys and the product limit's link rule as LAB06 uses it (task 1),
  engine v1 LAB06 generation (task 3), pinned by the golden test (task 4).
- **Order constraints.** This spec's PR merges only after the Q-022 spec has passed `/spec-review`
  (DEC-130); Q-018, its other condition, has merged. It runs on its own branch off `main`.
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs`, `LabLinkFormatTests.cs`,
  `LabLinkParseTests.cs` gain LAB06 methods in task 1 only; `Lab06RunTests.cs` in tasks 3 and 4 (4
  adds tests only); `docs/Quant/spec/04-labs-probability-statistics.md` in task 5 only. No existing
  production file changes. **Expected rebase conflicts**: Q-023 adds LAB07 methods to the same four
  test files; whichever merges later resolves by keeping both sides (LAB06 methods after the LAB05 ones
  already on `main`, LAB07 after LAB06). `07-decisions.md`: rows DEC-130..135 follow DEC-123, the
  highest row on `main`, in number order.
- **Test sizes**: every task's tests follow *Acceptance*'s size rule (at most 1 M steps per test;
  `K <= 300`, `M <= 50` except the LAB06-2 test at M 400 and the pooled tests); a task runs only
  `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the solution build and tests
  once before its commit.
- **Waves**: {1, 5} -> {2} -> {3} -> {4}.

## Tasks

- [x] 1. LAB06 definition and link: `Lab06` (ids, slug, stream, `WorkLimit`, levels, `BandZ`,
  `TimeAboveBinCount`, `Definition` with the product limit, presets and Try this), `Lab06Parameters`.
  Tests: `Defaults_Lab06_AreTheTableDefaults`, `Lab06_DefinitionInvariants_Hold`, `Lab06_SlugAndKeys_AreTheDecidedValues`, `Lab06_PresetsAndTryThis_HaveTheDecidedIdsAndValues`, `Lab06_NoCuratedItem_IsAboveTheDefaultWork`, `Lab06_ProductLimit_IsStepsTimesPathsFiveMillion`, `ApplyTo_EveryLab06Preset_SetsPOnly`, `ApplyTo_EveryLab06PresetAndTryThis_FromAnyPresetState_IsValid`, `Format_Lab06Defaults_IsVersionAndSeedOnly`, `Format_Lab06PStepsAndPaths_WritesThem`, `Format_Lab06OverTheProductLimit_Throws`, `Parse_Lab06FormattedLink_RoundTripsWithNoRejectedKey`, `Parse_Lab06PCorners_RoundTripExactly`, `Parse_Lab06OverTheProductLimit_ResetsPathsAndRejectsIt`, `Parse_Lab06StepsAloneAtTheMaximum_IsAtTheLimitAndKept`, `Parse_Lab06POutsideRange_FallsBackAndNamesKey`, `From_Defaults_IsTheTypedDefaults`, `From_InvalidValues_Throws`, `From_OverTheProductLimit_Throws`, `ToValues_From_RoundTrips`. **One-way door: the link keys.** - Depends on: none
- [x] 2. `Lab06Theory` with `For` (validating) and internal `Of`, the closed forms, `PositiveShareAt`
  from the masses (small side first), `ArcsineCdf`, `ArcsineMass`. Tests: `MeanAt_IsKTimesTwoPMinusOne`, `VarianceAt_IsFourKPOneMinusP`, `BandHalfWidthAt_IsTwoRootVariance`, `PositiveShareAt_IsBinomialMassAboveHalfK`, `PositiveShareAt_PZeroAndOne_AreZeroAndOne`, `PositiveShareAt_ReferenceValues`, `PositiveShareAt_SmallUpperTail_KeepsRelativeAccuracy`, `MeanVarianceBandAndShareAt_KOutsideZeroToSteps_Throw`, `ArcsineCdf_ReferenceValues`, `ArcsineCdf_OutsideUnitOrNaN_Throws`, `ArcsineMass_SumsToOneAndIsSymmetric`, `ArcsineMass_OutsideBins_Throws`, `IsFair_IsExactlyHalf`, `For_InvalidParameters_Throws`. - Depends on: 1
- [x] 3. `Lab06Run` with `Lab06Snapshot`: per-path generators, the position and above-zero buffers with
  `_valid` (no uniform buffer, exact growth), the strict up-step, `Retarget`/`Fill`/`Ready`/
  `Unfilled`/`Update` with the retarget table, `Position`, `Snapshot` (long sums, the up-count
  histogram over the binomial display range with its masses, the integer time-above bins),
  `Provisional`. Tests: every `Lab06RunTests` name in *Acceptance* except the two `MatchesPinnedV1GoldenValues` tests and the three `Pooled` tests, plus `For_EqualsSnapshotTheory`. **One-way door: engine v1 LAB06 generation.** - Depends on: 2
- [x] 4. Pinned v1 golden values and the statistical tests (one shared lazy pool per p). Tests: `Snapshot_Defaults_MatchesPinnedV1GoldenValues`, `Snapshot_PDriftShortRun_MatchesPinnedV1GoldenValues`, `Snapshot_PooledMeanOver10SeedsWithinFourStandardErrors`, `Snapshot_PooledVarianceOver10SeedsWithinFourStandardErrors`, `Snapshot_PooledPositiveShareWithinFourBinomialStandardErrors`. **One-way door: the pinned values.** - Depends on: 3
- [x] 5. Product spec: the LAB06 section of `04-labs-probability-statistics.md` (path, prerequisites
  and time, the transform line, the product limit, URL keys, presets, Try this, the readouts'
  thresholds, the time-above-zero rule). The third *Views* bullet ("Time above zero (optional, p = ½
  only)", which contradicts DEC-135) becomes, verbatim (product-owner, review 2026-10-19): "- **Time
  above zero** (always shown, DEC-135): histogram of each path's fraction of steps 1..k that end
  strictly above 0 (a step ending at 0 counts as neither above nor below), 20 bins on [0, 1]; the
  arcsine density 1/(π√(x(1−x))) overlaid only at p = ½, labelled as a large-k approximation." No tests
  (documentation). - Depends on: none

## Open questions

Answered:

1. **The next four specs** - Q-021 LAB06 model, Q-022 LAB06 page, Q-023 LAB07 model, Q-024 LAB07
   page; order, gating and ranges as in the header. Order proposed by product-owner (LAB06 before
   LAB07, a model and a page spec each); split, numbering, merge order and ranges decided by
   tech-lead - DEC-130.
2. **Link and model** (path, title, prerequisites, keys `p`, `steps`, `paths`, no view key, the
   product limit dropping `paths`, path 1 highlighted, curated items under the level). Default
   proposed by product-owner, keys and limit mechanics by tech-lead - DEC-131.
3. **Presets** - `fair`, `slight-drift`, `drift-down`, `strong-drift`, each setting only p. Default
   proposed by product-owner - DEC-132.
4. **Try this** - five items; product-owner named them and left the sizes to the spec writer under
   the level. Sizes chosen by the main agent at or below the defaults' 250 000, so a lower N\* never
   pushes a curated item over the level; confirmed by product-owner, 2026-10-19 - DEC-133.
5. **Readouts** - Steps k / K; mean vs `k(2p - 1)`; variance vs `4kp(1 - p)`; share with `S_k > 0` vs
   `P(Bin(k, p) > k / 2)`; '—' with "Needs at least 1 step." at k = 0. Default proposed by
   product-owner - DEC-134. The variance's divisor `M - 1` and its undefined state at M = 1 follow
   ENG-50 (main agent).
6. **Time above zero** - in release 1.0, always shown, 20 bins on [0, 1], the arcsine curve only at
   p = 0.5. Default proposed by product-owner. The counting rule (steps `1..k` with `S > 0`, a step
   ending at 0 counts as neither above nor below) proposed by tech-lead and confirmed by
   product-owner, 2026-10-19 (doc 04's "fraction of steps with S > 0" read literally; its "optional"
   Views bullet is corrected by task 5) - DEC-135.
7. **Generation, streams, the strict up-step, Ready across paths, the retarget table** - decided by
   tech-lead (Lab02Run precedent).
8. **No uniform buffer** - decided by tech-lead at review, 2026-10-19 (Lab04Run's precedent; float or
   byte storage would break bit-exactness, a sign bit cannot be re-transformed), from the memory bound
   in *Domain* item 3.

9. **Work warning level** 500 000, retuned by Q-022. Default proposed by tech-lead.
10. **No code now** - the user asked on 2026-10-19 to design these specs without writing their code;
    this spec stops at Accepted.
11. **Spec review, 2026-10-19 (main agent; tech-lead's independent review not yet run - see below),
    applied.** `PositiveShareAt` from the masses with the small side summed small-first (`1 - Cdf`
    lost a tiny tail entirely), with two reference tests; binomial-derived values at relative 1e-9
    (log-factorial cancellation), the rest bit-exact or 1e-12; `Ready` stated once as
    `min(K, min valid)` (the K-grown row said "kept" though it may rise after a shrink); `p`'s change
    test by `double.Equals`, not bits; the time-above bins asserted empty at k = 0. Checked against the
    code: `ProductLimit`'s reset rule (second id when in the query, else first), `Binomial`'s
    `MaxTrials` 100 000 and degenerate `DisplayRange`, `DiscreteHistogram`'s Below/Above, ENG-50's
    divisor, `Lab02Run`'s Ready-across-sequences and growth, `StreamKey.Item`; the long sums cannot
    overflow (`M * sumSquares <= 2.5e15 < 2^53`).

13. **Advisor reviews, 2026-10-19, applied.** Tech-lead (independent technical review, no escalation):
    item 8 decided (no uniform buffer, the generator invariant, the incremental-flip reason); R1 adds a
    `p` release per probe, the worse of the two deciding; the snapshot is O(M + k) with one `Binomial`
    per snapshot; `MeanVarianceBandAndShareAt_KOutsideZeroToSteps_Throw` renamed; nothing contradicts
    CLAUDE.md, docs/Architecture or doc 03. Product-owner (no escalation): the strict tie rule
    confirmed (DEC-135) with doc 04's Views bullet fixed in task 5; the Try-this sizes confirmed
    (DEC-133).

12. **R1's flick** (a Q-022 requirement, found while designing the LAB06 page): a `paths` flick at
    t = K, not a `steps` flick. Spec writer; added before any code.

14. **Start gate, 2026-10-19 (main agent; tech-lead).** Rebased onto `main` after Q-018, Q-019 and Q-020
    merged; every type and member named from `main` re-checked (no drift beyond the dependency
    wording, now updated). R1's fail branch extended to 100 000 (250 000, then 100 000, DEC-53's floor
    if both fail), since every measured N\* so far is 100 000-200 000 and the old branch could end
    without a level - decided by tech-lead.

15. **Task 1 finding, 2026-10-19 (main agent).** No LAB06 link can drop `steps`: without `paths` in the
    link M is the default 500, and K <= 10 000 gives at most 5 000 000, the limit itself. The shared
    `ProductLimit` rule is unchanged; the test for it became
    `Parse_Lab06StepsAloneAtTheMaximum_IsAtTheLimitAndKept`, as Q-023 did for LAB07's lone `n` (its *Open
    questions* 15). Decided by the main agent: the decided ranges and defaults already settle it.

Open: none.
