# Q-010 - LAB02 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-005: it fixes a public URL format (the LAB02 link keys, ENG-40) and engine-versioned
values (LAB02's generation and the Cauchy transform, ENG-44). Both are one-way doors once a link
has been shared. All of it lives in the zone's engine library.

This is the first spec of LAB02, "Law of large numbers". It follows the precedent of the first
slice (DEC-26). **Q-010** (this spec) covers the LAB02 engine: model, computation and link, with
no UI. **Q-011** covers the LAB02 page, the lab-generic page refactor out of today's `Lab01*` page
types, and LAB02's performance and memory measurements. Q-010 merges only after the Q-011 spec
has passed `/spec-review`; LAB02 is listed in the catalogue, the Labs menu and About only once
Q-011 merges (DEC-33). Split proposed by tech-lead, accepted by product-owner - DEC-47. DEC-26 let
LAB02 start once Q-007 merged, and Q-007 has merged (PR 126).

**Dependency on Q-009.** Q-009 (ENG-14) adds no engine interface. It states a run member pattern
that `Lab01Run` and `Lab02Run` implement by name, without a shared interface (one is extracted
only when code must hold runs polymorphically):

- `void Retarget(parameters, Seed seed)` - `Update`'s bookkeeping without filling; nothing
  changes when it throws;
- `int Fill(int target, int maxItems)` - extends `Ready` towards `min(target, Max)` by computing
  at most `maxItems` items, in index order, and returns the new `Ready`;
- `int Ready` - the progress units fully computed for the current inputs; `int Max`;
  `bool IsComplete => Ready == Max`;
- `Snapshot(int progress)` requires `progress <= Ready` (`InvalidOperationException` otherwise;
  beyond `Max` stays `ArgumentOutOfRangeException`);
- `Provisional(int progress)`, valid for `0..Max` - the snapshot at prefix `Ready` with
  `Progress = progress` and `Prefix = Ready` (`IsProvisional => Prefix < Progress`), equal to
  `Snapshot(progress)` when `progress <= Ready`;
- `Update` is `Retarget(...)` then `Fill(Max, int.MaxValue)`.

Quant.Web's scheduling policy (`FillPolicy`) takes plain numbers (ready, max, progress, change
kind, timestamp, and two per-frame item caps - one for provisional frames, one for held frames
and filling on), so the LAB02 page reuses it with no engine type. The
preview prefix is "the first Ready progress units across every other size dimension". **This
spec's code starts only after Q-009 merges**, and `Lab02Run` follows that pattern (decided by
tech-lead, Q-009 arbitration).

## Problem

`Kmg.Lumini.Quant.LabEngine` can run one lab. `Labs/Lab01/` holds `Lab01`, `Lab01Parameters`,
`Lab01Run`, `Lab01Snapshot` and `Lab01Theory`, on top of the generic `Parameters/`, `Links/` and
`Distributions/` (spec Q-005). LAB02 is defined in
`docs/Quant/spec/04-labs-probability-statistics.md` (*LAB02 - Law of Large Numbers*), and none of
it exists:

- **No LAB02 definition.** No parameters, no URL keys, no path, no presets, no "Try this".
  Unlike LAB01 after Q-005, the LAB02 section of doc 04 names no path, keys, preset ids or
  experiments.
- **No Cauchy distribution.** The counter-example uses `x0 + gamma * tan(pi * (U - 1/2))`.
  `ContinuousDistribution` (`Distributions/ContinuousDistribution.cs`) requires a finite
  `double Mean`, a `double Variance` and a `BinRange`. Cauchy has none of them, so it cannot
  derive from that class as it stands.
- **No multi-sequence generation.** `Lab01Run` draws one observation per stream item
  (`StreamKey.Item(base, i)`, first uniform). LAB02 has M independent sequences of n
  observations, and sequence `j` uses stream `("lab02", "obs", j)`. No run type holds
  M x n observations or their running means.
- **No way to say a mean does not exist.** `Estimate.Undefined` takes an `UndefinedReason`, and
  the only one is `NeedsAtLeastObservations` (`UndefinedReason.cs`). LAB02-5 needs E[X], the
  band and everything derived from them to be undefined for Cauchy, and that is not about the
  number of observations.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Distributions/CauchyDistribution`, the reason
  `NoFiniteMean`, and `Labs/Lab02/` (namespace `.Labs`), all behind the existing banned-API
  analyzer, with no new project and no new package.
- Given LAB02's parameters, a seed and a progress `k`, the library returns the following. Each
  holds on every platform within the Q-003 tolerances: bit-exact for integer-derived values;
  relative 1e-12, or absolute 1e-12 near zero, through libm.
  - every sequence's running mean at `k`;
  - every sequence's running mean at any `1..k`, for the page to draw;
  - each `|x̄ₖ - E[X]|`;
  - the standard error `σ/√k` and the band half-width `1.96·σ/√k`;
  - the share of sequences inside the band;
  - the theoretical values.

  Every value is undefined with a reason wherever it is undefined: at `k = 0`, and for Cauchy.
- `Lab02Run` follows Q-009's run member pattern (no shared interface) with the observation index
  across all M sequences as its progress unit: `Fill` in chunks of any size and `Update` give the
  same values, and `Provisional(k)` shows the paths up to `Ready` while a drag runs ahead of the
  fill (DEC-44).
- A LAB02 link round-trips through the existing `LabLink.Format` and `LabLink.Parse` over
  `Lab02.Definition`. A bad link opens the defaults for whatever it got wrong and names those keys
  (ENG-42). No valid link can make the run throw.
- Live parameters hold by construction:
  - a model change re-transforms the same base uniforms (ENG-12);
  - both size parameters, `n` and M, are prefix-stable (ENG-13, LAB02-4);
  - a distribution or seed change keeps progress (ENG-15);
  - the result depends only on the current inputs (ENG-02, ENG-03).
- The LAB02 section of `04-labs-probability-statistics.md` carries the path, the URL keys, the
  preset ids and the Try-this sets decided below, as Q-005 did for LAB01 (a task).
- Nothing is user-visible yet: there is no page and no reference from Quant.Web (Q-011).
- LAB01's generated values do not change, `Lab01Run` is untouched, and `EngineVersion.Current`
  stays 1. LAB02 extends engine v1 without changing an existing value, as LAB01 did.

## Out of scope

- **Everything on the page**: the island, the prerender, the stage and its two views (running
  means, error on log-log axes), the log x-axis, drawing the band, the highlight, the panel,
  readouts and their formatting, the playback rate (1x = 100 observations/s), copy (LAB02-2's
  explanation, preset and Try-this titles), the wording of "undefined - LLN does not apply" and
  of `band` under Cauchy (LAB02-5's display), prerequisites and estimated time for the catalogue
  card, and the catalogue, Labs-menu and About entries. All of these go to **Q-011**, with the
  lab-generic page refactor of today's `Lab01*` page types.
- **Which points of a path are drawn** (decimation along `k`, ENG-64). The engine exposes the
  exact running mean at any `k`, and Q-011's chart model chooses the points.
- **Progressive preview and its contract** (ENG-14): **Q-009**. `Lab02Run` follows Q-009's
  run member pattern by name; it adds no interface, no worker and no checkpoints.
- **The total-work warning display** (ENG-63) and its decision (DEC-49): Q-011. This spec only
  exposes the level, `Lab02.WorkWarningLevel`.
- **Performance and memory measurement of LAB02**: Q-011, by the Q-006 method (see *Requirements
  on Q-011*).
- **Skewness, kurtosis, histograms**: not LAB02's (LAB01, LAB03).
- **Sharing the catalogue transforms with LAB01**: `Lab02Run` repeats them and `Lab01Run` is
  untouched; whether to extract a shared type is decided by the LAB03 spec (decided by tech-lead).

### Requirements on Q-011

- **R5, performance** (numbered after R1-R4 of the Q-009 arbitration). By extrapolation from
  LAB01, regeneration at 5 M draws may miss ENG-61 (500 ms) without a worker. Q-009 fixes the
  fill per frame as counts of items, never adaptive to time (a preview cap of 10 000 for LAB01,
  and a hold cap set from the measured seed-change slice cost). At 10 000 items per frame a full
  result for `N = n x M` draws takes `N / 10 000` frames, so ENG-61's 500 ms holds only up to
  about 150 000 draws at 30 fps (300 000 at 60 fps); 1 M draws is 100 frames (1.7-3.3 s) and
  5 M is 500 frames (8-17 s). LAB02's per-frame item count is Q-011's decision, from the
  measured per-item cost; it is page scheduling, not part of this engine contract. Q-011
  measures a seed or distribution change and a drag release at `n x M` = 100 000, 1 M and 5 M.
  If no frame-budget-safe count meets ENG-61 at 5 M, or any other miss at the product's
  maximum, it is an escalation in Q-011; a combined limit such as `n x M <= 2 000 000` is a
  product change only product-owner may decide, and it is not set here.
- **Memory.** Q-011 measures peak heap against ENG-65 (256 MB), at the maximum and on the
  growth path; see *Domain*, item 8.
- **A `seqs` change holds.** Under Q-009's prefix definition, growing M sets `Ready` to 0, so a
  provisional frame during a `seqs` drag would retract the existing paths and regrow them,
  against LAB02-4 (doc 04: existing sequences stay unchanged). `seqs` is a Size parameter, and
  DEC-46 (amended in Q-009) makes a size drag hold: the last complete view stays and updates per
  ready value. Q-011 applies that rule to `seqs` and confirms it with product-owner.
- **Cross-device check.** Q-011's browser check tests Cauchy running means against the 1e-9
  cross-device tolerance (`Math.Tan` near the pole), alongside the catalogue distributions.
- **Work warning.** Q-011 shows "n x M = <total> draws" (muted, informational, never blocking)
  when `n x M > Lab02.WorkWarningLevel`, and records it as DEC-49; it may retune the level from
  its measurement.
- **Copy.** Preset and Try-this copy must not promise exact outcomes (for example "close to
  95 %", not "95 %").

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB02
link format. The Q-003 argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`, and an undefined value is an `Estimate.Undefined`, never `NaN`.

### Undefined reason

`public sealed record NoFiniteMean : UndefinedReason;` in `UndefinedReason.cs`. The quantity
needs a finite theoretical mean, and the distribution has none (Cauchy). `Lab02Run` holds it in a
cached static `Estimate`, as `RunningStatistics` holds `NeedsOne` (decided by tech-lead).

### Cauchy (`Distributions/`)

`public sealed class CauchyDistribution`, **not** derived from `ContinuousDistribution`, with no
`Mean`, `Variance`, `BinRange` or `Density` (decided by tech-lead). Its members are:

- `CauchyDistribution(double location, double scale)`: `location` finite, `scale` finite and
  greater than 0, else it throws.
- `double FromUniform(double u)`: `location + scale * Math.Tan(Math.PI * (u - 0.5))`. `u` must be
  in (0, 1), checked by `DiscreteCdf.EnsureOpenUnit`.
- `double Location`;
- `double Scale`.

At the extreme uniforms of ENG-32 (DEC-19), `2^-53` and `1 - 2^-53`, the result is finite and
`|x - location| < 1e16 · scale`, so every running mean stays finite.

### LAB02 (`Labs/Lab02/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab02` (static) | `const string Id = "lab02"`; `const string Slug = "law-of-large-numbers"`; `const string StreamName = "obs"`; `const string ProgressUnit = "observation"`; `const double BandZ = 1.96`; `const int WorkWarningLevel = 1_000_000`; `static LabDefinition Definition`; parameter-id constants |
| `Lab02Distribution` (enum) | `Normal`, `Uniform`, `Exponential`, `Binomial`, `Poisson`, `Cauchy` (choice indexes 0-5) |
| `Lab02XAxis` (enum) | `Log`, `Linear` |
| `Lab02Parameters` (`sealed record`) | typed view: `Distribution`, `Mu`, `Sigma`, `A`, `B`, `ExponentialRate`, `PoissonRate`, `Trials`, `Probability`, `CauchyLocation`, `CauchyScale`, `Observations`, `Sequences`, `XAxis`, `ShowBand` (`= band == 0`, choice index 0 is `on`); `static Lab02Parameters From(ParameterValues values)` with the `Lab01Parameters.From` rules; `ParameterValues ToValues()` |
| `Lab02Run` (`sealed class`, no interface, mutable, single owner) | `Lab02Run(Lab02Parameters parameters, Seed seed)`; `void Retarget(Lab02Parameters parameters, Seed seed)`; `void Update(Lab02Parameters parameters, Seed seed)`; `int Max` (= `Observations`); `int Ready`; `bool IsComplete`; `int Fill(int target, int maxItems)`; `Lab02Parameters Parameters`; `Seed Seed`; `int Observations`; `int Sequences`; `double Observation(int sequence, int i)`; `double RunningMean(int sequence, int k)` for `k` in `1..Ready`; `Lab02Snapshot Snapshot(int progress)`; `Lab02Snapshot Provisional(int progress)` |
| `Lab02Snapshot` (`sealed class`) | `int Progress`; `int Prefix` (the computed prefix the values are taken at; `= Progress` for `Snapshot`); `bool IsProvisional => Prefix < Progress`; `IReadOnlyList<Estimate> Means` (x̄ₖ per sequence, in sequence order); `IReadOnlyList<Estimate> Errors` (`abs(x̄ₖ - E[X])` per sequence); `Estimate StandardError` (`σ / Math.Sqrt(k)`); `Estimate BandHalfWidth` (`BandZ * StandardError`); `Estimate InsideBandShare`; `Lab02Theory Theory` |
| `Lab02Theory` (`sealed record`) | `Estimate Mean`; `Estimate StandardDeviation` (both `NoFiniteMean` for Cauchy); `static Lab02Theory For(Lab02Parameters parameters)` - the theory from the parameters alone, equal to a snapshot's `Theory` for the same parameters, with no run (for Q-011's prerender above the work-warning level, DEC-54) |

The highlighted sequence is always sequence 1 (`j = 0`). It is not a parameter and has no key;
the readouts "per highlighted sequence" are sequence 1's, read from `Means[0]` and `Errors[0]`
(default proposed by product-owner). An `hl` key can be added later without breaking links.

**Progress contract** (Q-009). The progress unit is the observation index across all sequences:
a prefix `k` means the first `k` observations of every sequence. The run keeps per-sequence
valid counts for `u`, `s` and `r`; `Ready = min(n, min over j < M of the count valid for the
current distribution and model)`, recomputed in `Retarget` in O(M). It may rise on an M shrink,
when the removed sequences were the shortest. `Fill(target, maxItems)` raises `Ready` towards
`min(target, Max)` in index order and returns the new `Ready`. `maxItems` counts the observations
actually computed across all sequences (items, as in Q-009), not progress units: a sequence
already valid beyond `Ready` costs nothing. `Fill` stops after the last progress unit it can
complete within the cap, so `FillPolicy` passes its item count directly, with no division by M.
A negative `target` or `maxItems` throws `ArgumentOutOfRangeException`. LAB02's items per frame
are Q-011's decision (*Requirements on Q-011*, R5). `Retarget` records the new inputs and sets
`Ready` from the valid counts (*Domain*, item 7), computing nothing; nothing changes when it
throws. `static Lab02Run Unfilled(Lab02Parameters parameters, Seed seed)` creates a run retargeted to
those inputs that has computed nothing (`Ready` = 0, no uniform drawn), so a page can create a run
at any size without a fill (Q-011, DEC-54). `Update` is `Retarget` then `Fill(Max, int.MaxValue)`, and the constructor leaves the run
as `Update` does, complete. The snapshot at `k` is O(M) from the stored running means, so LAB02
needs no checkpoints.

**Provisional snapshot** (Q-009, DEC-44: during a drag the stage shows the prefix state). The
preview prefix is "the first Ready progress units across every other size dimension"; for LAB02
the running-mean paths at a prefix are simply the paths up to `Ready`. `Provisional(k)`, for `k`
in `0..Max`, returns the snapshot computed at `min(k, Ready)` with `Progress = k` and
`Prefix = min(k, Ready)`; it equals `Snapshot(k)` when `k <= Ready`, and beyond `Ready` it is the
snapshot at `Ready` with `Prefix = Ready`. LAB02 has no recent strip, so there is no exact-strip
analogue: every value in a provisional snapshot is the exact value at `Prefix`.

Ownership is the same as `Lab01Run` (Q-005). The run owns its buffers and reuses them across
`Retarget`, `Fill` and `Update`, so a drag allocates no per-item storage, and it shares no array
out. Every `Snapshot` returns fresh objects that the caller owns. `Snapshot(progress)` throws
`ArgumentOutOfRangeException` for `progress` outside `0..Observations`, and
`InvalidOperationException` for `progress > Ready`. `RunningMean` and `Observation` throw
`ArgumentOutOfRangeException` outside `0..Sequences-1` and `1..Observations` (`0..Observations-1`
for `i`), and `InvalidOperationException` beyond `Ready`. The page clamps.

`ParameterValues` holds every parameter, applying or not, so switching back to a distribution
restores its values within a session. That follows the LAB01 precedent (DEC-29).

### LAB02 definition

The path is `/labs/law-of-large-numbers` (DEC-18; a lab's slug is its title lowercased and
hyphenated, DEC-48). The progress unit is `observation`, meaning observation index `k`; all
sequences advance together. The size parameter for progress is `n`. The parameters, in this
order, follow doc 04 (LAB02 and the shared catalogue). Keys decided by product-owner on
tech-lead's proposal (DEC-48).

| Id | Key | Kind | Class | Range | Default | Applies when `dist` is |
|---|---|---|---|---|---|---|
| `dist` | `dist` | Choice `normal` `uniform` `exp` `binom` `pois` `cauchy` | Structure | 0 .. 5 | 2 (`exp`) | always |
| `mu` | `mu` | Real | Model | -10 .. 10 | 0 | normal |
| `sigma` | `sigma` | Real | Model | 0.05 .. 5 | 1 | normal |
| `a` | `a` | Real | Model | -10 .. 10 | 0 | uniform |
| `b` | `b` | Real | Model | -10 .. 10 | 1 | uniform |
| `exp-rate` | `lambda` | Real | Model | 0.1 .. 5 | 1 | exp |
| `binom-trials` | `m` | Integer | Model | 1 .. 200 | 20 | binom |
| `binom-p` | `p` | Real | Model | 0 .. 1 | 0.3 | binom |
| `pois-rate` | `lambda` | Real | Model | 0.1 .. 50 | 4 | pois |
| `cauchy-x0` | `x0` | Real | Model | -5 .. 5 | 0 | cauchy |
| `cauchy-gamma` | `gamma` | Real | Model | 0.1 .. 5 | 1 | cauchy |
| `n` | `n` | Integer | Size | 1 .. 100 000 | 2 000 | always |
| `seqs` | `seqs` | Integer | Size | 1 .. 50 | 5 | always |
| `x` | `x` | Choice `log` `lin` | View | 0 .. 1 | 0 (`log`) | always |
| `band` | `band` | Choice `on` `off` | View | 0 .. 1 | 0 (`on`) | every distribution except cauchy |

Notes:

- **Catalogue rows.** These are the LAB01 rows with LAB01's ids and keys (DEC-29), so a learner
  moving between labs sees the same keys. That includes the shared `lambda` key, read against the
  range of whichever rate applies, and the Uniform minimum width `Constraint(a, b, 0.01)`.
- **M is `seqs`.** `m` is already the Binomial trials key, and keys are unique among parameters
  that can apply together (Q-005 definition invariants).
- **`v`, `s`, `t`** follow DEC-29's rules: keys lowercase, a non-applying key is neither written
  nor reported, the other distributions' values are kept for the session.
- **`band` under Cauchy** does not apply: it is not written, a link's `band=off` with Cauchy is
  ignored silently, and the session value is kept (decided by product-owner).
- **Cauchy parameters** are Model parameters: they enter only the transform of the same base
  uniform (ENG-11).
- **No limits beyond the ranges.** The ranges cap the work at `n x M <= 5 000 000` draws.
  `Lab02.WorkWarningLevel` = 1 000 000 is the ENG-63 level for Q-011's display (product-owner's
  level; tech-lead's 100 000, LAB01's maximum, is the technical lower bound).

**Presets** (default proposed by product-owner; UX-16 allows 2-5).
Each sets only the distribution and its parameters, and keeps `n`, M, `x`, `band`, seed and
progress:

| Id | Sets |
|---|---|
| `bell-curve` | Normal, `mu` 0, `sigma` 1 |
| `waiting-times` | Exp, `lambda` 1 |
| `coin-flips` | Bin, `m` 20, `p` 0.5 |
| `rare-events` | Pois, `lambda` 1.5 |
| `heavy-tails` | Cauchy, `x0` 0, `gamma` 1 |

LAB01's `flat` is not a LAB02 preset.

**Try this** (default proposed by product-owner). Each sets only the listed values and keeps the
seed; progress *End* sets progress to the new `n` (DEC-29):

| Id | Sets | Progress |
|---|---|---|
| `try-more-sequences` | Normal, `mu` 0, `sigma` 1, `n` 2 000, `seqs` 50, `band` on | End |
| `try-long-run` | Exp, `lambda` 1, `n` 100 000, `seqs` 5 | End |
| `try-no-noise` | Bin, `m` 20, `p` 1, `n` 2 000 | End |
| `try-cauchy` | Cauchy, `x0` 0, `gamma` 1, `n` 100 000, `seqs` 5 | End |
| `try-one-sequence` | Exp, `lambda` 1, `n` 2 000, `seqs` 1, `x` lin | End |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept, as for LAB01.

## Domain

There is no aggregate, no persistence and no migration. The normative content is engine v1's
LAB02 generation. It adds to engine v1 without changing any existing value, so
`EngineVersion.Current` stays 1.

### Engine v1, LAB02 generation

1. **Base uniforms** (ENG-10, ENG-31). One generator per sequence (decided by tech-lead):
   observation `i` (0-based) of sequence `j` (0-based) is the `(i + 1)`-th `NextUniform()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab02", "obs"), (ulong)j))`. The
   same `U_(j,i)` serves every distribution and every parameter value. The run keeps each
   sequence's generator state (a `Xoshiro256StarStar[]` stored by value and advanced by `ref`) and
   the count drawn per sequence. After a shrink of `n` or M, the drawn values and the generator
   stay valid for a regrow; a seed change resets all of them; growing M seeds new generators for
   the new `j`.
2. **Transforms** (ENG-16). For the five catalogue distributions these are exactly LAB01's forms
   (Q-005, engine v1 LAB01 item 2), repeated in `Lab02Run`: Normal
   `mu + sigma * Normal.InverseCdf(U)`, Uniform `a + (b - a) * U`, Exponential
   `-Math.Log(1 - U) / rate`, and Binomial and Poisson `InverseCdf(U)`. Cauchy is
   `x0 + gamma * Math.Tan(Math.PI * (U - 0.5))`. `Observation(j, i)` computes the observation on
   demand from the stored uniform (and standardised variate), in O(1), or one inverse-CDF lookup
   for Binomial and Poisson.
3. **Buffers** (decided by tech-lead). Per sequence, three jagged `double[][]` buffers (one array
   per sequence), grown like `Lab01Run.EnsureCapacity` and capped at 100 000:
   - `u`, the uniforms;
   - `s`, the standardised variates: Normal `Normal.InverseCdf(u)`, Exponential
     `-Math.Log(1 - u)`, Cauchy `Math.Tan(Math.PI * (u - 0.5))`; not used for Uniform, Binomial
     or Poisson;
   - `r`, the running means of item 4.

   There is no observations buffer.
4. **Running means** (ENG-50, LAB02-1). `r` is the mean part of Welford's update,
   `mean += (x - mean) / k`, in index order over values `0..k-1`, so it is bitwise equal to
   `RunningStatistics.Mean` over the same values and depends on the first `k` values only. The
   values are:
   - **affine families**: the standardised values - `s` for Normal, Exponential and Cauchy, `u` for
     Uniform - and `RunningMean(j, k)` is the affine map of `r`: Normal `mu + sigma * r`, Uniform
     `a + (b - a) * r`, Exponential `r / rate`, Cauchy `x0 + gamma * r`;
   - **Binomial and Poisson**: the observations, and `RunningMean(j, k)` is `r`.

   So a Model change on an affine family touches no buffer. `RunningMean` equals the mean of the
   observations within the Q-003 tolerance, not bitwise.
5. **Theory.** For the five catalogue distributions, `E[X]` is the `Mean` and `σ` is
   `Math.Sqrt(Variance)` of the current `*Distribution` instance (`NormalDistribution`,
   `UniformDistribution`, ...), as `Lab01Run` builds `Lab01Theory` (`Lab01Run.cs`, `Update`, lines 116-130);
   there is no other form. Cauchy has both undefined, `NoFiniteMean`.
6. **Snapshot** (ENG-41) at progress `k`, O(M) from `r` (decided by product-owner for the band and
   `k`):
   - `Means[j]` is `RunningMean(j, k)`; it is undefined (`NeedsAtLeastObservations(1)`) at
     `k = 0`, for every distribution, Cauchy included.
   - **Cauchy**: `Theory.Mean`, `Theory.StandardDeviation`, every `Errors[j]`, `StandardError`,
     `BandHalfWidth` and `InsideBandShare` are `NoFiniteMean` at every `k`, `k = 0` included. `NoFiniteMean`
     takes precedence over `NeedsAtLeastObservations`.
   - **Catalogue distributions**:
     - `Errors[j]` is `abs(Means[j] - E[X])`, undefined (`NeedsAtLeastObservations(1)`) at `k = 0`.
     - `StandardError` is `σ / Math.Sqrt(k)`, undefined at `k = 0` the same way, and 0 for a
       degenerate source (σ = 0, LAB02-3).
     - `BandHalfWidth` is `BandZ * StandardError`, computed in that form so it is bitwise
       `1.96 * (σ / Math.Sqrt(k))`; undefined at `k = 0` the same way, and 0 for a degenerate
       source.
     - `InsideBandShare` is the number of sequences with `Errors[j] <= BandHalfWidth`, divided by
       M. The band is closed, so at σ = 0 every sequence is inside and the share is 1. It is
       undefined at `k = 0` the same way.

   Every readout is at the current progress `k`, not at `n`. A snapshot depends only on
   (parameters, seed, `k`), and it is computed whether or not the band is shown (`band` is a
   View parameter, ENG-11). A provisional snapshot (`Provisional(k)` with `k > Ready`) carries
   every value above at `Prefix = Ready` instead of `k`, with `Progress = k`.
7. **Updates** (ENG-12, ENG-13, ENG-15) through `Retarget` (then `Fill`) or `Update`:
   In every case `Ready` is recomputed from the per-sequence valid counts (*Progress contract*).
   - **Seed changed**: every generator, drawn count and buffer is reset; `Ready` = 0.
   - **`n` changed**: growing it appends observations to every sequence and keeps the existing
     ones (`Ready` unchanged); shrinking it removes observations from the end
     (`Ready = min(Ready, n)`).
   - **M changed**: growing it appends whole sequences `M..M'-1` and keeps sequences `0..M-1`
     unchanged and not recomputed. `Ready` is 0 right after `Retarget`, since a new sequence has
     no valid count, and rises with `Fill`. Shrinking it removes sequences from the end (LAB02-4);
     `Ready` may rise.
   - **Distribution changed**: `s` and `r` are rebuilt from the same `u`; `Ready` = 0, no new
     uniforms.
   - **Model change**: on an affine family nothing is rebuilt and `Ready` is unchanged; on
     Binomial or Poisson `r` is rebuilt from the same `u` and `Ready` = 0.
   - **View change** (`x`, `band`): nothing is rebuilt and `Ready` is unchanged.

   A seed, distribution or Binomial/Poisson model change invalidates every retained sequence,
   including those kept beyond M and beyond `n` after a shrink: their valid counts drop as
   above, so a later regrow recomputes them for the current inputs and never shows stale values.

   After any sequence of updates, the run gives the same snapshots and running means as a new run
   with the final inputs. Clamping progress after a change of `n` is the page's job (ENG-13).
8. **Memory** (ENG-65). At the maximum sizes (`n x M = 5 000 000`) the three buffers hold
   `3 x 40 MB = 120 MB`, inside the 256 MB limit (default proposed by tech-lead). That is the
   steady state. Growth goes through `EnsureCapacity`, which copies, so when `n` grows at M = 50
   the old and new arrays coexist until the GC runs (about 180 MB peak), and WASM memory never
   shrinks. Q-011 measures peak heap on the growth path (`n` dragged from 1 to 100 000 at
   M = 50), not only the steady state; if it is over, the next lever is to replay each sequence
   from its stream key instead of storing `u`.

## Acceptance

The tolerances and fixtures are those of Q-003 and Q-005:

- Integer-derived values are bit-exact.
- Anything that goes through `System.Math` is checked at relative 1e-12, or absolute 1e-12 near
  zero.
- Golden values come from this implementation, at seed `3f9a01c2` with the defaults
  (`n = 2 000`, M = 5), for each distribution's defaults, Cauchy included, and are pinned as engine
  v1. Each golden run pins `Means`, `Errors`, `StandardError`, `BandHalfWidth`,
  `InsideBandShare` and at least one `Observation(j, i)` with `j > 0` and `i > 0`, at the
  progress points `k` = 1, 2, 1 000 and 2 000.
- **Golden margin first** (`08-Testing-Strategy.md`, *Golden margin first*). The Binomial and
  Poisson golden runs first assert that no base uniform they use lies within 1e-9 of a CDF step.
  Every pinned `InsideBandShare` first asserts that no `|Errors[j] - BandHalfWidth|` lies within
  1e-9 relative of `BandHalfWidth`, so the count inside the closed band is exact on every
  platform.

The statistical tests follow 3.8:

- **Mean**: for each catalogue default except Cauchy, run `n = 1 000`, M = 1, over seeds 0..199.
  The mean of the 200 values of `x̄ₙ` must lie within 4 x (their sample SD / sqrt(200)) of E[X].
  That is one check per distribution.
- **Coverage**: Normal defaults, `n = 100`, M = 50, seeds 0..199, giving 10 000 indicators. The
  share inside the band must be within ±4 binomial standard errors of `2·Φ(1.96) − 1 =
  0.9500042`. For a Normal source, x̄ₖ is exactly N(μ, σ²/k), so this is the band's exact coverage.
  The other distributions get no coverage test, because their band is a normal approximation and
  its true coverage at a finite `k` is not 0.95 (ENG-53).

```
Kmg.Lumini.Quant.LabEngine.UnitTests

CauchyDistributionTests                                  (Distributions/)
- FromUniform_IsLocationPlusScaleTimesTanOfPiTimesUMinusHalf
- FromUniform_HalfIsTheLocation
- FromUniform_ExtremeUniforms_AreFiniteAndWithin1e16TimesScale
- FromUniform_OutsideOpenUnit_Throws
- Constructor_InvalidArguments_Throw

LabDefinitionTests
- Defaults_Lab02_AreTheTableDefaults
- Lab02_DefinitionInvariants_Hold
- Lab02_SlugAndKeys_AreTheDecidedValues
- Lab02_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab02_WorkWarningLevel_IsOneMillionDraws
- Check_Lab02UniformNarrowerThanMinGap_IsConstraintViolated

PresetTests
- ApplyTo_EveryLab02Preset_SetsOnlyTheDistributionAndItsParameters
- ApplyTo_EveryLab02PresetAndTryThis_FromAnyPresetState_IsValid

LabLinkFormatTests                                       (Links/)
- Format_Lab02Defaults_IsVersionAndSeedOnly
- Format_Lab02Cauchy_WritesCauchyKeysAndNoBand

LabLinkParseTests                                        (Links/)
- Parse_Lab02FormattedLink_RoundTripsOnApplyingParametersWithNoRejectedKey
- Parse_Lab02BinomialTrialsAndSequences_AreDistinctKeys
- Parse_Lab02CauchyKeysUnderAnotherDistribution_AreIgnoredSilently
- Parse_Lab02BandUnderCauchy_IsIgnoredSilently

Lab02ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidApplyingValues_Throws
- From_InvalidNonApplyingValues_AreCarriedNotChecked
- ToValues_From_RoundTrips

Lab02RunTests
- Observation_SequenceJ_ReadsTheLab02ObsStreamJInOrder
- Observation_BeyondReady_Throws
- Snapshot_EachDistributionDefault_MatchesPinnedV1GoldenValues
- Snapshot_ProgressZeroEachCatalogueDistribution_MeansErrorsBandAndShareAreUndefinedNeedingOne
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_BeyondReady_Throws                                           (Q-009)
- Snapshot_EachCall_ReturnsFreshObjects
- Fill_StopsAtTargetAndMaxItems_ReturnsReady                            (Q-009)
- Fill_InChunksOfAnySize_EqualsUpdate                                   (Q-009)
- Retarget_DuringPartialFill_SupersedesOldInputs                        (Q-009)
- Provisional_AtOrBelowReady_EqualsSnapshot                             (Q-009)
- Provisional_PrefixIsReadyProgressIsK                                  (Q-009, DEC-44)
- Ready_AfterRetarget_IsTheShortestCurrentPrefixOverAllSequences
- Retarget_AffineFamilyModelChange_KeepsReady
- Retarget_SeedOrDistributionChange_ResetsReadyToZero
- RunningMean_UsesOnlyTheFirstKObservations                            (LAB02-1)
- RunningMean_StandardisedMean_EqualsRunningStatisticsMeanBitwise       (LAB02-1)
- RunningMean_AffineFamiliesAtRangeCorners_EqualsMeanOfObservationsWithinTolerance
- RunningMean_OutOfRange_Throws
- RunningMean_BeyondReady_Throws
- Snapshot_DegenerateBinomial_BandZeroMeansExactShareOne                 (LAB02-3)
- Update_SequencesGrown_LeavesExistingSequencesUnchanged                 (LAB02-4)
- Update_SequencesGrownThenShrunk_RestoresIdenticalSnapshots             (LAB02-4)
- Snapshot_CauchyAtAnyProgressIncludingZero_TheoryErrorsBandAndShareAreUndefinedNoFiniteMean (LAB02-5)
- Snapshot_CauchyProgressZero_MeansAreUndefinedNeedingOne               (LAB02-5)
- Snapshot_CauchyFromProgressOne_MeansAreDefinedAndFinite               (LAB02-5)
- Snapshot_InsideBandShare_CountsClosedBandOverAllSequences
- Snapshot_Errors_AreAbsoluteDistanceToTheMean
- Snapshot_StandardError_IsSigmaOverRootK
- Snapshot_BandHalfWidth_IsZTimesSigmaOverRootK
- Constructor_LeavesRunComplete
- Fill_NegativeArguments_Throw
- Provisional_OutsideZeroToMax_Throws
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_DiscreteModelChange_ResetsReadyToZero
- Retarget_ViewChange_RebuildsNothingAndKeepsReady
- Retarget_SequencesGrownThenShrunkBeforeFill_RestoresReady
- Retarget_ObservationsShrunk_ReadyIsMinOfReadyAndN
- Update_ParameterRangeCorners_DoNotThrowAndMeansAreFinite
- Snapshot_Theory_MatchesTheCatalogue
- Snapshot_CatalogueTransforms_MatchLab01ForTheSameUniform
- Update_ModelChange_KeepsTheSameUniforms                               (ENG-12)
- Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots          (ENG-13)
- Update_ObservationsChange_LeavesRemainingItemsUnchanged                (ENG-13)
- Update_DistributionSwitch_ReusesTheSameUniforms                        (ENG-15)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs                (ENG-02, ENG-03)
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot                (ENG-02, ENG-03)
- Snapshot_EachCatalogueDefault_MeanOfEstimatesOver200SeedsWithinFourStandardErrors (3.8)
- Snapshot_NormalDefaults_BandCoverageWithinFourBinomialStandardErrors   (3.8)
- Unfilled_ReadyIsZeroAndComputesNothing                                  (Q-011, DEC-54)
- Unfilled_ThenFill_EqualsUpdate
- TheoryFor_EqualsSnapshotTheory                                          (Q-011, DEC-54)
```

`Snapshot_CatalogueTransforms_MatchLab01ForTheSameUniform` pins the claim that LAB02's catalogue
transforms are LAB01's forms. The existing `Lab01RunTests` keep passing unchanged, since
`Lab01Run` is not touched.

`RunningMean_StandardisedMean_EqualsRunningStatisticsMeanBitwise` checks `r` against
`RunningStatistics.Mean` over the standardised values (affine families) or the observations
(Binomial, Poisson). `RunningMean_AffineFamiliesAtRangeCorners_EqualsMeanOfObservationsWithinTolerance`
checks the mapped mean against the mean of the observations at the Q-003 tolerance (relative
1e-12, or absolute 1e-12 near zero) at `k = 100 000`, at the range corners: Normal `mu` 10,
`sigma` 0.05; Uniform `a` -10, `b` 10; Uniform `a` 9.99, `b` 10; Exponential `lambda` 0.1;
Cauchy `x0` 5, `gamma` 5. The tolerance is checked at these points, not guaranteed in general:
Welford's worst-case error grows like `k * eps`.

`Retarget_ViewChange_RebuildsNothingAndKeepsReady` covers both `x` and `band`.
`Update_ParameterRangeCorners_DoNotThrowAndMeansAreFinite` runs Cauchy `gamma` 5 with `x0` -5
and 5, Binomial `m` 200 with `p` 0 and 1, Poisson `lambda` 50, and Uniform at the minimum gap
at -10 and at 10, each at `n` = 1 with M = 1 and M = 50.

LAB02-2 (the explanation) and the display side of LAB02-5 (the "undefined - LLN does not apply"
wording, no line and no band drawn) are text and rendering, so they belong to Q-011's acceptance.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: the library also holds LAB02's generation and
  the Cauchy distribution. Non-catalogue distributions live in `Distributions/` outside the
  `ContinuousDistribution` hierarchy; a multi-sequence lab uses one stream item per sequence with
  sequential outputs; the affine running-mean cache (running mean of standardised values, mapped
  by the model parameters); `Lab02Run` follows Q-009's run member pattern (no shared interface)
  with the observation index across all sequences as its unit, and `Provisional(k)` gives the
  snapshot at `Ready` with `Progress = k`.
- `08-Testing-Strategy.md`, numeric tests: the exact-coverage test for a Normal source, as the
  method for band coverage.
- Product spec (task, as Q-005's task 5): in the LAB02 section of
  `04-labs-probability-statistics.md`, add "Path: /labs/law-of-large-numbers (DEC-48)", a *URL
  keys* table in LAB01's format, the preset ids and a *Try this* subsection with the experiments'
  sets. The same task amends LAB02's *Readouts* to the current progress `k`, per DEC-48: x̄ₖ,
  |x̄ₖ - E[X]| and σ/√k for the highlighted sequence, and the share inside the closed band.
  DEC-47 and DEC-48 are already in `07-decisions.md` (spec commit).

## Plan

Engine only, inside out: the reason and the distribution, then the definition and its link, then
the run's generation and fill, then its snapshot, theory and the pinned values, and the product
spec text in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order. The one-way
doors are the LAB02 link keys (task 2) and engine v1's LAB02 values (tasks 3 and 4, pinned by
the golden test in task 4).

- **Order constraints.** Implementation starts after Q-009 merges, and this branch is rebased
  onto `main` then (Q-009 changes `Lab01Run` and states the run pattern `Lab02Run` follows).
  This spec's PR merges only after the Q-011 spec has passed `/spec-review` (DEC-47).
- **Shared files.** `Lab02Run.cs` (tasks 3, 4); `LabDefinitionTests.cs`, `PresetTests.cs`,
  `LabLinkFormatTests.cs`, `LabLinkParseTests.cs` gain LAB02 methods in task 2 only.
- **Waves**: {1, 2, 5} -> {3} -> {4}.

## Tasks

- [x] 1. `NoFiniteMean` in `UndefinedReason.cs` and `Distributions/CauchyDistribution`. Tests:
  `FromUniform_IsLocationPlusScaleTimesTanOfPiTimesUMinusHalf`, `FromUniform_HalfIsTheLocation`,
  `FromUniform_ExtremeUniforms_AreFiniteAndWithin1e16TimesScale`,
  `FromUniform_OutsideOpenUnit_Throws`, `Constructor_InvalidArguments_Throw`. - Depends on: none
- [x] 2. LAB02 definition and link: `Lab02` (ids, slug, stream, `BandZ`, `WorkWarningLevel`,
  `Definition` with presets and Try this), `Lab02Distribution`, `Lab02XAxis`, `Lab02Parameters`.
  Tests: `Defaults_Lab02_AreTheTableDefaults`, `Lab02_DefinitionInvariants_Hold`,
  `Lab02_SlugAndKeys_AreTheDecidedValues`, `Lab02_PresetsAndTryThis_HaveTheDecidedIdsAndValues`,
  `Lab02_WorkWarningLevel_IsOneMillionDraws`, `Check_Lab02UniformNarrowerThanMinGap_IsConstraintViolated`,
  `ApplyTo_EveryLab02Preset_SetsOnlyTheDistributionAndItsParameters`,
  `ApplyTo_EveryLab02PresetAndTryThis_FromAnyPresetState_IsValid`,
  `Format_Lab02Defaults_IsVersionAndSeedOnly`, `Format_Lab02Cauchy_WritesCauchyKeysAndNoBand`,
  `Parse_Lab02FormattedLink_RoundTripsOnApplyingParametersWithNoRejectedKey`,
  `Parse_Lab02BinomialTrialsAndSequences_AreDistinctKeys`,
  `Parse_Lab02CauchyKeysUnderAnotherDistribution_AreIgnoredSilently`,
  `Parse_Lab02BandUnderCauchy_IsIgnoredSilently`, `From_Defaults_IsTheTypedDefaults`,
  `From_InvalidApplyingValues_Throws`, `From_InvalidNonApplyingValues_AreCarriedNotChecked`,
  `ToValues_From_RoundTrips`. **One-way door: the link keys.** - Depends on: none
- [x] 3. `Lab02Run` generation and fill: one generator per sequence, the `u`/`s`/`r` jagged
  buffers, the affine running-mean cache, `Retarget`/`Fill`/`Ready`/`Max`/`IsComplete`/`Update`,
  `Observation`, `RunningMean`. Tests: `Observation_SequenceJ_ReadsTheLab02ObsStreamJInOrder`,
  `Observation_BeyondReady_Throws`, `Fill_StopsAtTargetAndMaxItems_ReturnsReady`,
  `Fill_InChunksOfAnySize_EqualsUpdate`, `Fill_NegativeArguments_Throw`,
  `Retarget_DuringPartialFill_SupersedesOldInputs`,
  `Ready_AfterRetarget_IsTheShortestCurrentPrefixOverAllSequences`,
  `Retarget_AffineFamilyModelChange_KeepsReady`,
  `Retarget_SeedOrDistributionChange_ResetsReadyToZero`,
  `Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged`,
  `Retarget_DiscreteModelChange_ResetsReadyToZero`,
  `Retarget_ViewChange_RebuildsNothingAndKeepsReady`,
  `Retarget_SequencesGrownThenShrunkBeforeFill_RestoresReady`,
  `Retarget_ObservationsShrunk_ReadyIsMinOfReadyAndN`, `Constructor_LeavesRunComplete`,
  `RunningMean_UsesOnlyTheFirstKObservations`,
  `RunningMean_StandardisedMean_EqualsRunningStatisticsMeanBitwise`,
  `RunningMean_AffineFamiliesAtRangeCorners_EqualsMeanOfObservationsWithinTolerance`,
  `RunningMean_OutOfRange_Throws`, `RunningMean_BeyondReady_Throws`,
  `Update_ModelChange_KeepsTheSameUniforms`, `Update_ObservationsChange_LeavesRemainingItemsUnchanged`,
  `Update_DistributionSwitch_ReusesTheSameUniforms`. **One-way door: engine v1 LAB02
  generation.** - Depends on: 1, 2
- [x] 4. `Lab02Snapshot`, `Lab02Theory`, `Snapshot` and `Provisional`, with the pinned v1 golden
  values (margins first). Tests: `Snapshot_EachDistributionDefault_MatchesPinnedV1GoldenValues`,
  `Snapshot_ProgressZeroEachCatalogueDistribution_MeansErrorsBandAndShareAreUndefinedNeedingOne`,
  `Snapshot_ProgressOutOfRange_Throws`, `Snapshot_BeyondReady_Throws`,
  `Snapshot_EachCall_ReturnsFreshObjects`, `Provisional_AtOrBelowReady_EqualsSnapshot`,
  `Provisional_PrefixIsReadyProgressIsK`, `Provisional_OutsideZeroToMax_Throws`,
  `Snapshot_DegenerateBinomial_BandZeroMeansExactShareOne`,
  `Update_SequencesGrown_LeavesExistingSequencesUnchanged`,
  `Update_SequencesGrownThenShrunk_RestoresIdenticalSnapshots`,
  `Snapshot_CauchyAtAnyProgressIncludingZero_TheoryErrorsBandAndShareAreUndefinedNoFiniteMean`,
  `Snapshot_CauchyProgressZero_MeansAreUndefinedNeedingOne`,
  `Snapshot_CauchyFromProgressOne_MeansAreDefinedAndFinite`,
  `Snapshot_InsideBandShare_CountsClosedBandOverAllSequences`,
  `Snapshot_Errors_AreAbsoluteDistanceToTheMean`, `Snapshot_StandardError_IsSigmaOverRootK`,
  `Snapshot_BandHalfWidth_IsZTimesSigmaOverRootK`,
  `Update_ParameterRangeCorners_DoNotThrowAndMeansAreFinite`, `Snapshot_Theory_MatchesTheCatalogue`,
  `Snapshot_CatalogueTransforms_MatchLab01ForTheSameUniform`,
  `Update_ObservationsGrownThenShrunk_RestoresIdenticalSnapshots`,
  `Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs`,
  `Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot`,
  `Snapshot_EachCatalogueDefault_MeanOfEstimatesOver200SeedsWithinFourStandardErrors`,
  `Snapshot_NormalDefaults_BandCoverageWithinFourBinomialStandardErrors`. **One-way door: the
  pinned v1 values.** - Depends on: 3
- [x] 5. Product spec: the LAB02 section of `04-labs-probability-statistics.md` - path, URL keys
  table, preset ids, Try this sets, readouts at the current `k` with the closed band (DEC-48).
  No tests (documentation). - Depends on: none
- [x] 6. `Lab02Run.Unfilled(parameters, seed)` and `Lab02Theory.For(parameters)` (found in Q-011's
  spec review: its bounded fill before live, DEC-54, needs a run that computes nothing and theory
  without a run). Tests: `Unfilled_ReadyIsZeroAndComputesNothing`, `Unfilled_ThenFill_EqualsUpdate`,
  `TheoryFor_EqualsSnapshotTheory`. - Depends on: 4

## Open questions

Answered:

1. **Split.** Q-010 is the engine only (Cauchy, the new reason, `Labs/Lab02/`, the link, the
   doc 04 additions); Q-011 is the page, the lab-generic page refactor and the performance and
   memory measurements. Q-010 merges only after the Q-011 spec has passed review; LAB02 is listed
   only once Q-011 merges (DEC-33). Proposed by tech-lead, decided by product-owner - DEC-47. The
   page needs a lab-generic page design of its own and waits more directly on Q-009.
2. **Slug and URL keys.** `/labs/law-of-large-numbers`; keys as in *LAB02 definition*. Decided by
   product-owner, keys on tech-lead's proposal - DEC-48. A slug is the title, lowercased and
   hyphenated; keys stay LAB01's where shared.
3. **Highlighted sequence.** Always sequence 1, not a parameter, no key. Default proposed by
   product-owner - DEC-48. Simplest state; `hl` can be added later without breaking links.
4. **Cauchy's type and the undefined reason.** A standalone `CauchyDistribution` in
   `Distributions/` with no `Density`, and `NoFiniteMean`, which takes precedence over
   `NeedsAtLeastObservations` except for the running means. Decided by tech-lead. Making the
   catalogue's moments `Estimate`s would churn LAB01 for one counter-example.
5. **Shared catalogue sampling.** Repeated in `Lab02Run`, `Lab01Run` untouched, equality pinned
   by `Snapshot_CatalogueTransforms_MatchLab01ForTheSameUniform`; extraction is decided by the
   LAB03 spec. Decided by tech-lead. Two users do not yet justify an abstraction, and LAB01's
   golden values stay out of reach.
6. **Stream layout.** One generator per sequence, observation `i` as its `(i+1)`-th uniform,
   generator state kept per sequence. Decided by tech-lead. It is doc 04's reading of
   `("lab02", "obs", j)`, and stored generator state makes appending as cheap as random access.
7. **`band` under Cauchy.** Not applying: not written, not reported, a link's value ignored
   silently, the session value kept. Decided by product-owner - DEC-48. LAB02-5 draws no band,
   so the control has nothing to switch.
8. **Total-work warning.** `Lab02.WorkWarningLevel` = 1 000 000; the display ("n x M = <total>
   draws", muted, never blocking) and DEC-49 belong to Q-011, which may retune the level. Default
   proposed by product-owner (display level) with tech-lead's 100 000 noted as the technical
   lower bound; R5 added for Q-011. The level is a product signal, the cost is Q-011's to measure.
9. **Presets and Try this.** As in *LAB02 definition*: five presets without `flat`, plus
   `heavy-tails`; `try-one-sequence` replaces `try-linear-axis`. Default proposed by
   product-owner - DEC-48. UX-16 allows at most five presets, and every experiment ends at `n`
   so its point is visible.
10. **"Inside the band" and `k`.** The band is closed, and every readout is at the current
    progress `k`. Decided by product-owner - DEC-48. A degenerate source then has share 1
    (LAB02-3), and readouts follow the rest of the lab state.
11. **Memory.** Three jagged buffers (`u`, `s`, `r`), no observations buffer, the affine
    running-mean definition; 120 MB at the maximum. Default proposed by tech-lead. It drops a
    40 MB buffer and makes a model drag on an affine family free; Q-011 measures peak heap.
12. **Requirements on Q-009.** Decided by tech-lead (Q-009 arbitration): R1, Q-009 states a run
    member pattern (`Retarget`, `Fill(target, maxItems)`, `Ready`, `Max`, `IsComplete`,
    `Snapshot`, `Provisional`) that each lab implements by name, not an engine interface, and a
    lab states its progress unit (here, the observation index across all sequences); Quant.Web's
    `FillPolicy` takes plain numbers, so the LAB02 page reuses it with no engine type; R2 lapses
    (no worker in Q-009; decimating paths for drawing is the LAB02 chart model's job under
    ENG-64, in Q-011); R3 fits (snapshot from stored running means, no checkpoints); R4, no
    buffer is duplicated.
13. **Spec review, 2026-10-15 (main agent and tech-lead), all applied:** R5 states the
    per-frame arithmetic (a fixed item count per frame meets ENG-61 only up to about 150 000
    draws at 30 fps) and leaves LAB02's items per frame to Q-011, dropping "10 000 items / M";
    `Fill`'s `maxItems` counts observations computed, stops at the last completable unit, and
    negative arguments throw; `Ready` is the minimum of per-sequence valid counts, recomputed in
    `Retarget` in O(M), and may rise on an M shrink (M growth: 0 after `Retarget`, rising with
    `Fill`); `Lab02Snapshot.StandardError` added, `BandHalfWidth = BandZ * StandardError`, and
    the doc-04 task amends LAB02's readouts to the current `k`; theory is the `*Distribution`
    instance's `Mean` and `Math.Sqrt(Variance)`, one form only; golden margin for CDF steps and
    band edges, with pinned members and progress points named; the running-mean tolerance test
    moved to the affine range corners at `k = 100 000`, with the tolerance checked, not
    guaranteed; a new Q-011 requirement on previewing a `seqs` change; the growth-path memory
    peak and the replay-from-stream-key lever; `Observation`'s cost for Binomial/Poisson;
    invalidation of sequences retained beyond M and `n`; `ShowBand = band == 0`; ten new run
    tests. Decided by tech-lead. Main-agent review, same day: the intro's `Fill` cap is in items
    and `FillPolicy` takes two item caps (as Q-009 after its review); R5 names both caps; a
    `seqs` change holds, by DEC-46 as amended in Q-009 (a size drag holds), for Q-011 to apply.

14. **A run that computes nothing, theory without a run** (found in Q-011's spec review, tech-lead):
    Q-011's bounded fill before live (DEC-54) cannot be built if every way to create a `Lab02Run`
    fills it completely; `Lab02Run.Unfilled` and `Lab02Theory.For` are added (task 6). Decided by
    tech-lead.

Open: none.
