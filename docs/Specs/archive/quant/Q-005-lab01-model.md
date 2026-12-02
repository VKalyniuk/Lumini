# Q-005 - LAB01 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it fixes a public URL format (the LAB01 link keys, ENG-40) and engine-versioned values
(the distribution transforms and LAB01's generation, ENG-44) - both one-way doors once a link is
shared - inside the zone's engine library (decided by tech-lead).

This is the first of the specs for the first vertical slice (DEC-26): **Q-005** the LAB01
model, computation and link, no UI; **Q-006** the LAB01 page; **Q-007** home, catalogue,
methodology and about; **Q-008** the O-02 design directions (DEC-28). Q-005 merges only after
the Q-006 spec has passed `/spec-review`, so the page design can still change the model before
it is fixed; LAB02 starts only after Q-007 merges (DEC-26, product-owner).

## Problem

`Kmg.Lumini.Quant.LabEngine` (spec Q-003) holds engine v1's primitives - `Seed`, `StreamKey`,
`Xoshiro256StarStar`, `Uniform`, `Normal`, `LogFactorial`, `Binomial`, `Poisson`, `Estimate`,
`RunningStatistics`, `ContinuousHistogram`, `DiscreteHistogram` - but nothing a lab can run.
Q-003 deferred to the LAB01 slice exactly the parts LAB01 needs before any page can exist:

- the lab-definition and parameter model (ENG-11 classes, ranges, defaults, validity UX-14);
- the canonical link codec (ENG-40, ENG-42);
- the distribution catalogue shared by LAB01-LAB03 (`docs/Quant/spec/04-labs-probability-statistics.md`,
  *Shared distribution catalogue*): transforms, pdf/pmf, moments, bin ranges;
- LAB01 itself: from parameters, seed and progress to the histogram, the readouts and their
  theoretical values, keeping the live-parameter rules ENG-10..16;
- "New seed" from a non-deterministic source (ENG-35).

`Binomial` and `Poisson` expose only an `internal` raw-table `Cdf` (`Binomial.cs`,
`Poisson.cs`) that dereferences a missing table for a degenerate binomial and can end slightly
above 1; a page needs a safe public one and the pmf.

The product spec also leaves gaps a link codec cannot live with: ENG-40 omits `t` both at 0
and at the maximum, so the two cannot be told apart, and its example key `R` is uppercase;
ENG-52 does not say what a half-bounded support (the Exponential) does; LAB01 has no path; the
URL keys, the preset ids and the "Try this" experiments are unnamed.

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains four folders - `Parameters/`, `Links/`, `Distributions/`,
  `Labs/Lab01/` - and `Seed.New`, all behind the existing banned-API analyzer, with no new
  project and no new package.
- Given LAB01's parameters, a seed and a progress `k`, the library returns the histogram (bin
  edges, counts, below/above), the running statistics of the first `k` observations, the
  theoretical values, the last observations for the sample strip and the pdf/pmf to draw -
  the same on every platform within the tolerances of Q-003 (bit-exact for integer-derived
  values; relative 1e-12, or absolute 1e-12 near zero, through libm).
- A LAB01 link round-trips: `LabLink.Format` writes the canonical query (ENG-40 as amended)
  and `LabLink.Parse` reads it back to the same state; a bad link opens the defaults for what
  it got wrong and names those keys (ENG-42). No valid link can make the run throw.
- Live parameters hold by construction: a model change re-transforms the same base uniforms
  (ENG-12), a size change is prefix-stable (ENG-13), a structure or seed change keeps
  progress (ENG-15), and the result depends only on the current inputs (ENG-02, ENG-03).
- `docs/Quant/spec/03-lab-engine.md` (ENG-40, ENG-52) and the LAB01 section of
  `04-labs-probability-statistics.md` carry the decisions below.
- Nothing is user-visible yet: no page, no reference from Quant.Web or Quant.Bff (Q-006).

## Out of scope

- **Everything on the page** - the island, the server prerender, Canvas stage and JS module,
  panel and controls (per-parameter steps, decimals and labels, keyed by parameter id),
  readouts, playback state machine, seed chip, URL sync, notices' wording, layouts,
  accessibility, copy, formulas, number formatting, the provisional look: **Q-006** (decided by
  tech-lead; DEC-25, DEC-27). Slider values are rounded to their step's decimals there, so
  links carry `0.3`, not `0.30000000000000004`.
- **The O-02 design directions**: **Q-008** (DEC-26 as refined, DEC-28).
- **Home, catalogue, methodology, about**: **Q-007** (DEC-26).
- **The playback state machine** (ENG-04 ready/playing/paused/completed/failed, speed): it is
  not an input of `generate` (3.1) and is not engine-versioned, so it lives in Quant.Web
  (**Q-006**). This spec provides only what any progress `k` shows.
- **Performance measurement, progressive preview (ENG-14) and a compute worker**: not built
  here. The spike measured only Normal and Exponential, and a seed change at n = 100 000 takes
  about 12 ms interpreted unthrottled (about 70 ms at x6) - over one frame. **Q-006** measures,
  interpreted at x4 and x6, a Normal drag and a Binomial-p and Poisson-lambda drag at n = 5 000
  and n = 100 000, and a seed change at n = 100 000, against ENG-61/62; ENG-14 or a worker is
  specified only if those miss (decided by tech-lead).
- **Browser-vs-desktop determinism** (deferred from Q-003): **Q-006**, by the FINDINGS 4
  method (values at 1e-9 relative, counts with a small tolerance).
- **Display text** - labels, notices, reasons, tooltips: Quant.Web / Quant.Bff (**Q-006**).
  The engine returns codes and numbers only.
- **Skewness and kurtosis**: not LAB01 readouts; the lab that shows them (LAB03).
- **Other labs' definitions, slugs and keys**: their own specs.

## Contracts

No `*.Sdk`, no endpoint. The contract is the library's public surface and the LAB01 link
format. All types are in `Kmg.Lumini.Quant.LabEngine` and the sub-namespaces `.Parameters`,
`.Links`, `.Distributions` and `.Labs` (the folder `Labs/Lab01/` uses namespace `.Labs`, so
the static class `Lab01` never collides with a namespace of the same name). The argument rules
of Q-003 hold: invalid arguments throw `ArgumentException` / `ArgumentOutOfRangeException`;
an undefined value is an `Estimate.Undefined`, never `NaN`.

### Seed

`public static Seed Seed.New(Action<Span<byte>> fill)` - fills 4 bytes and reads them as a
little-endian `uint`. The caller passes `RandomNumberGenerator.Fill` (Quant.Web, Q-006); a
delegate is not a banned symbol, so the engine stays deterministic, the same seam as
`CspNonce.Create` in Quant.Bff (decided by tech-lead). `fill` null throws.

### Parameters (`Parameters/`)

| Type | Shape |
|---|---|
| `ParameterClass` (enum) | `Model`, `Size`, `Structure`, `View` (ENG-11) |
| `ParameterKind` (enum) | `Real`, `Integer`, `Choice` |
| `ParameterDefinition` (`sealed record`) | `string Id` (internal), `string Key` (URL key), `ParameterKind Kind`, `ParameterClass Class`, `double Min`, `double Max`, `double Default`, `IReadOnlyList<string> Choices` (empty unless `Choice`; lowercase URL values), `AppliesWhen? AppliesWhen` |
| `AppliesWhen` (`sealed record`) | `string ParameterId`, `IReadOnlyList<int> ChoiceIndexes` - the parameter applies only while that choice parameter has one of these values |
| `Constraint` (`sealed record`) | `string LowerId`, `string UpperId`, `double MinGap` - holds when `upper - lower >= MinGap - 1e-9`, checked only when both apply (the tolerance keeps a width typed as exactly `MinGap`, such as `a = 0.1`, `b = 0.11`, valid despite rounding) |
| `ParameterValues` (`sealed class`, immutable) | `double this[string id]` (unknown id throws); `ParameterValues With(string id, double value)`; value equality over every id |
| `ParameterCheck` (enum) | `Valid`, `OutOfRange`, `NotInteger`, `NotAChoice`, `ConstraintViolated` |
| `LabDefinition` (`sealed record`) | `string Id`, `string Slug`, `string ProgressUnit`, `string SizeParameterId`, `IReadOnlyList<ParameterDefinition> Parameters`, `IReadOnlyList<Constraint> Constraints`, `IReadOnlyList<Preset> Presets`, `IReadOnlyList<TryThis> TryThis`; `ParameterValues Defaults()`; `bool Applies(string id, ParameterValues values)`; `ParameterCheck Check(string id, double value, ParameterValues values)`; `IReadOnlyList<string> Violations(ParameterValues values)` (applying ids that fail, in definition order) |
| `Preset` (`sealed record`) | `string Id`, `IReadOnlyDictionary<string, double> Values`; `ParameterValues ApplyTo(ParameterValues current)` |
| `ProgressDirective` (enum) | `Keep`, `End` |
| `TryThis` (`sealed record`) | `string Id`, `IReadOnlyDictionary<string, double> Values`, `ProgressDirective Progress`; `ParameterValues ApplyTo(ParameterValues current)`; `int ProgressAfter(int currentProgress, int newSize)` |

Rules:

- A value is **valid** when it is finite, within `[Min, Max]`, an integer for `Integer`, a
  choice index for `Choice`, and every `Constraint` whose two ends apply holds. A parameter
  that does not apply is never checked.
- A `Choice` parameter's `Min` is 0, `Max` is `Choices.Count - 1` and `Default` is the index
  of its default choice.
- Values are not snapped to a step: steps are a control's concern (Q-006), and a link may
  carry any valid value.
- `ParameterValues` holds a value for every parameter, applying or not, so switching a choice
  back restores the other distribution's values within a session (product-owner, DEC-29).
- `ApplyTo` overwrites the listed ids and keeps every other value. A preset keeps progress
  (the page clamps it to the new size, ENG-13); a `TryThis` with `End` sets progress to the
  new size, with `Keep` keeps it clamped (`ProgressAfter`).
- **Definition invariants** (checked by a test for every lab definition): ids are unique;
  keys are unique among parameters that can apply together; `v`, `s` and `t` are never
  parameter keys; an `AppliesWhen` names an earlier `Choice` parameter that always applies;
  every `Default` is valid and the defaults satisfy every `Constraint`; every preset and
  try-this, applied to the defaults or to any other preset's result, gives valid values.

### Link (`Links/`)

| Type | Shape |
|---|---|
| `LabLink` (static) | `static LinkParseResult Parse(LabDefinition lab, string? query)`; `static string Format(LabDefinition lab, ParameterValues values, Seed seed, int progress)` |
| `LinkParseResult` (`sealed record`) | `ParameterValues Values`, `Seed Seed`, `int Progress`, `IReadOnlyList<string> RejectedKeys`, `bool EngineVersionDiffers`, `int? LinkEngineVersion` (the parsed `v` when present and valid, else null - the Q-006 notice names it) |

`Format` (ENG-40 as amended, DEC-21, DEC-29):

- Throws when `values` are not valid or `progress` is outside `0..values[SizeParameterId]`.
- Writes `v=<EngineVersion.Current>` and `s=<seed>` always, first, in that order.
- Then each parameter in definition order, only if it applies and differs from its default:
  `Real` and `Integer` as `double.ToString(CultureInfo.InvariantCulture)` (shortest
  round-trip, decimal point, no grouping, ASCII `-`; `-0` written as `0`), `Choice` as its
  lowercase choice string.
- Then `t=<progress>` if progress is not 0.
- Pairs `key=value` joined by `&`, each value escaped with `Uri.EscapeDataString`; no leading
  `?`.

`Parse` (ENG-42; the input shape decided by tech-lead):

- Takes the raw query string, with or without a leading `?`; `null` or empty is no keys.
  Splitting follows the WHATWG `application/x-www-form-urlencoded` parser: split on `&`, the
  first `=` separates key and value, `+` is a space, then `Uri.UnescapeDataString`. A pair with
  no `=` has the value `""`.
- Keys are matched case-sensitively (a key in another case is unknown); the first occurrence
  of a key wins even if its value is invalid, later duplicates are ignored.
- Order: the `Choice` parameters that always apply are read first, then the others in
  definition order, so applicability is decided by the parsed choices.
- An unknown key, or a key whose parameter does not apply under the parsed values, is ignored
  without a notice.
- `Choice` values match case-insensitively. `Real` values parse with the invariant culture and
  `NumberStyles.Float`; `Integer` values the same and must be whole. The value must be valid.
- An invalid value takes the parameter's default and its key joins `RejectedKeys`.
- A violated `Constraint` resets to their defaults only the ends that came from the query and
  rejects only their keys (the defaults satisfy every constraint).
- `s`: absent - `Seed.Default`; invalid (`Seed.TryParse` false) - `Seed.Default`, `s` rejected.
- `v`: absent - current version, no notice, `LinkEngineVersion` null; digits only
  (`NumberStyles.None`) and fitting an `int` - `LinkEngineVersion` is that number, and if it is
  not `EngineVersion.Current`, `EngineVersionDiffers = true`, values still read; anything else
  (including digits that overflow an `int`) - `v` rejected, read as current,
  `LinkEngineVersion` null.
- `t`: absent - 0; digits only (`NumberStyles.None`), fitting an `int` - kept as given (the
  caller clamps it to the size, as ENG-13 does); anything else - 0 and `t` rejected.
- `RejectedKeys` is in the order the keys appear in the query, without duplicates.
- **Round trip**: for valid values `x`, seed `s` and progress `t`, `Parse(Format(x, s, t))`
  returns `s`, `t`, no rejected key, and values equal to `x` on every applying parameter and to
  the defaults elsewhere; equivalently `Format(Parse(Format(x)))` equals `Format(x)`.

### Distributions (`Distributions/`)

| Type | Members |
|---|---|
| `ContinuousDistribution` (`abstract class`) | `double FromUniform(double u)`; `double Density(double x)`; `double Mean`; `double Variance`; `(double Lower, double Upper) BinRange`; `double BelowRangeProbability`; `double AboveRangeProbability` |
| `NormalDistribution(double mu, double sigma)` | `sigma > 0` |
| `UniformDistribution(double a, double b)` | `a < b` |
| `ExponentialDistribution(double rate)` | `rate > 0` |
| `DiscreteDistribution` (`abstract class`) | `int FromUniform(double u)`; `double Mass(int x)`; `double Cdf(int x)`; `double Mean`; `double Variance`; `(int Lower, int Upper) DisplayRange`; `double BelowRangeProbability`; `double AboveRangeProbability` |
| `BinomialDistribution(int trials, double probability)` | wraps `Binomial` |
| `PoissonDistribution(double rate)` | wraps `Poisson` |

`Binomial` and `Poisson` (Q-003) change as follows (decided by tech-lead):

- the existing `internal Cdf(int x)` raw-table accessor is renamed `TableCdf`; the existing
  tests that rely on raw table values use it;
- new public `double Mass(int x)`: `exp(logpmf(x))` from log-factorials, 0 outside the
  support; a degenerate binomial has mass exactly 1 at its one value and 0 elsewhere;
- new public `double Cdf(int x)`: 0 for `x < 0`; the table value clamped to at most 1 inside
  the table; 1 at or above the table's last value; a degenerate binomial is 0 below its one
  value and 1 at or above it (no table is read).

Every range probability is clamped to `[0, 1]`.

### LAB01 (`Labs/Lab01/`, namespace `.Labs`)

| Type | Shape |
|---|---|
| `Lab01` (static) | `const string Id = "lab01"`; `const string Slug = "distributions"`; `const string StreamName = "obs"`; `const int RecentCount = 60`; `static LabDefinition Definition`; parameter-id constants |
| `Lab01Distribution` (enum) | `Normal`, `Uniform`, `Exponential`, `Binomial`, `Poisson` (choice indexes 0-4) |
| `Lab01YAxis` (enum) | `Density`, `Frequency` |
| `Lab01Parameters` (`sealed record`) | typed view: `Distribution`, `Mu`, `Sigma`, `A`, `B`, `ExponentialRate`, `PoissonRate`, `Trials`, `Probability`, `SampleSize`, `Bins`, `YAxis`; `static Lab01Parameters From(ParameterValues values)` (throws if the applying values are not valid; non-applying values are carried, not checked); `ParameterValues ToValues()` |
| `Lab01Run` (`sealed class`, mutable, single owner) | `Lab01Run(Lab01Parameters parameters, Seed seed)`; `void Update(Lab01Parameters parameters, Seed seed)`; `Lab01Parameters Parameters`; `Seed Seed`; `int SampleSize`; `double Observation(int i)`; `Lab01Snapshot Snapshot(int progress)` |
| `Lab01Snapshot` (`sealed class`) | `int Progress`; `bool IsDiscrete`; `ContinuousHistogram? Continuous` / `DiscreteHistogram? Discrete` (exactly one set); `RunningStatistics Statistics`; `Lab01Theory Theory`; `IReadOnlyList<double> Recent` (the last `min(RecentCount, progress)` observations, oldest first) |
| `Lab01Theory` (`sealed record`) | `double Mean`; `double Variance`; `double BelowRangeProbability`; `double AboveRangeProbability`; `ContinuousDistribution? Continuous` / `DiscreteDistribution? Discrete` (for the pdf/pmf overlay) |

Ownership (decided by tech-lead): `Lab01Run` owns its buffers and reuses them across `Update`
calls, as the spike's `Lab01` does, so a drag at n = 100 000 allocates nothing per frame; it
shares no array out. Every `Snapshot` call builds fresh histogram and statistics objects that
the caller owns; the run never caches or reuses them. `Snapshot(progress)` throws for
`progress` outside `0..SampleSize`; the page clamps. The theoretical standard deviation is
`sqrt(Variance)`, computed by the page.

### LAB01 definition

Path `/labs/distributions` (DEC-18; DEC-29). Progress unit `observation`. Size parameter `n`.
Parameters, in this order (`04-labs-probability-statistics.md`, LAB01 and the shared
catalogue; keys DEC-29):

| Id | Key | Kind | Class | Range | Default | Applies when `dist` is |
|---|---|---|---|---|---|---|
| `dist` | `dist` | Choice `normal` `uniform` `exp` `binom` `pois` | Structure | 0 .. 4 | 0 (`normal`) | always |
| `mu` | `mu` | Real | Model | -10 .. 10 | 0 | normal |
| `sigma` | `sigma` | Real | Model | 0.05 .. 5 | 1 | normal |
| `a` | `a` | Real | Model | -10 .. 10 | 0 | uniform |
| `b` | `b` | Real | Model | -10 .. 10 | 1 | uniform |
| `exp-rate` | `lambda` | Real | Model | 0.1 .. 5 | 1 | exp |
| `binom-trials` | `m` | Integer | Model | 1 .. 200 | 20 | binom |
| `binom-p` | `p` | Real | Model | 0 .. 1 | 0.3 | binom |
| `pois-rate` | `lambda` | Real | Model | 0.1 .. 50 | 4 | pois |
| `n` | `n` | Integer | Size | 1 .. 100 000 | 5 000 | always |
| `bins` | `bins` | Integer | View | 10 .. 100 | 40 | normal, uniform, exp |
| `y` | `y` | Choice `density` `freq` | View | 0 .. 1 | 0 (`density`) | normal, uniform, exp |

Constraint: `a`, `b`, `MinGap = 0.01` - `b - a >= 0.01`. Without a gap, `a` and `b` one ulp
apart are "valid" and collapse the bin edges, so the histogram constructor throws; 0.01 is far
above 100 bins x ulp(10) and is the finest step any control uses (tech-lead; confirmed by
product-owner, DEC-29). `lambda` is one URL key for two parameters that never apply together,
each read against its own range: `dist=exp&lambda=20` is rejected, `dist=pois&lambda=20` kept.

`binom-trials` is a Model parameter: it enters only the inverse-CDF transform of the same
base uniform (ENG-11), as `p` does.

Presets (doc 4 names; ids DEC-29) - each sets only the listed values and keeps progress:

| Id | Values |
|---|---|
| `bell-curve` | dist normal, mu 0, sigma 1 |
| `flat` | dist uniform, a 0, b 1 |
| `waiting-times` | dist exp, exp-rate 1 |
| `coin-flips` | dist binom, binom-trials 20, binom-p 0.5 |
| `rare-events` | dist pois, pois-rate 1.5 |

Try this (ids and sets DEC-29; the sentences are Q-006 copy):

| Id | Values | Progress |
|---|---|---|
| `try-small-sample` | dist normal, mu 0, sigma 1, n 50, bins 20 | End |
| `try-large-sample` | dist normal, mu 0, sigma 1, n 100 000, bins 100 | Keep |
| `try-bins` | dist exp, exp-rate 1, n 5 000, bins 10 | End |
| `try-shift-scale` | dist normal, mu 0, sigma 1, n 5 000, bins 40, y density | End |
| `try-binomial-shape` | dist binom, binom-trials 200, binom-p 0.5, n 5 000 | End |

"Reset to defaults" is `Definition.Defaults()` with seed and progress kept (progress clamped);
the page applies it (Q-006).

## Domain

No aggregate, no persistence, no migration. The normative content is engine v1's LAB01
generation; it extends engine v1 (Q-003) without changing any existing value, so
`EngineVersion.Current` stays 1 - nothing has been shared yet, and Q-003 defined v1 as the
version the first lab ships with.

### Engine v1, LAB01 generation

1. **Base uniforms** (ENG-10, ENG-31) - observation `i` (0-based) uses one uniform:
   `U_i = new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, "lab01", "obs"), i)).NextUniform()`.
   The same `U_i` serves every distribution and every parameter value; this is the spike's
   derivation (`Lab01.Generate`).
2. **Transforms** (ENG-16, catalogue) - computed in exactly these forms:
   - Normal: `z_i = Normal.InverseCdf(U_i)`, `X_i = mu + sigma * z_i`;
   - Uniform: `X_i = a + (b - a) * U_i` (for `U` = 1 - 2^-53 this can exceed `b` by one ulp and
     count in `Above`; LAB01-1 still holds);
   - Exponential: `e_i = -Math.Log(1 - U_i)`, `X_i = e_i / rate` (the spike's naive form; its
     cached form multiplied by `1 / rate`, which gives the same bits at the default rate 1);
   - Binomial: `X_i = Binomial(m, p).InverseCdf(U_i)`;
   - Poisson: `X_i = Poisson(rate).InverseCdf(U_i)`.
   `z_i` and `e_i` are cached per seed and size, so a Normal or Exponential model change is one
   multiply-add or one division per item; the cache changes no value.
3. **Bin range** (ENG-52, DEC-22; the per-side rule DEC-29) - each end separately: the
   support's bound where the support is bounded on that side, else the 0.1 % / 99.9 % quantile.
   - Normal: with `q = -Normal.InverseCdf(0.001)`, `(mu - sigma * q, mu + sigma * q)`
     (symmetric); below and above probabilities 0.001 each.
   - Uniform: `(a, b)`; probabilities 0 and 0.
   - Exponential: `(0, -Math.Log(0.001) / rate)`; probabilities 0 and 0.001.
   - Binomial, Poisson: `DisplayRange` (Q-003 item 9); below `Cdf(Lower - 1)`, above
     `1 - Cdf(Upper)`, clamped to `[0, 1]`.
   The continuous histogram is `new ContinuousHistogram(Lower, Upper, bins)`; the discrete one
   `new DiscreteHistogram(Lower, Upper)`.
4. **Snapshot** (ENG-41, ENG-50) - for progress `k`, the observations `X_0 .. X_(k-1)` are
   added in index order to fresh histogram and `RunningStatistics` objects; `Recent` is
   `X_(k - min(60, k)) .. X_(k-1)`. A snapshot depends only on (parameters, seed, `k`).
5. **Theory** - `Mean`, `Variance` from the catalogue (`mu`, `sigma^2`; `(a+b)/2`, `(b-a)^2/12`;
   `1/rate`, `1/rate^2`; `m p`, `m p (1-p)`; `rate`, `rate`), and the range probabilities of
   item 3.
6. **Updates** (ENG-12, ENG-13, ENG-15) - `Update(parameters, seed)`:
   - seed changed: new base uniforms;
   - size grown: base uniforms for the new items appended, existing ones kept; size shrunk:
     items removed from the end; neither touches the remaining items;
   - distribution changed: the cached standardised variates rebuilt from the same uniforms;
   - model or view change: no new uniforms.
   After any sequence of updates the run gives the same snapshots as a new run with the final
   inputs. Clamping progress after a size change is the page's (ENG-13).

## Acceptance

Tolerances and fixtures as Q-003: integer-derived values bit-exact; anything through
`System.Math` at relative 1e-12, or absolute 1e-12 near zero. Every golden test first asserts
its margin - no observation within 1e-9 relative of a bin edge, no uniform within 1e-9 of a CDF
step - so its counts can be exact on every platform. Golden values come from this
implementation and are cross-checked against the spike's `Lab01` for the Normal and Exponential
defaults (seed `3f9a01c2`, n = 5 000, 40 bins). Snapshots are compared through a test helper
(`SnapshotAssert.Equal`: edges, counts, below/above, mean, variance, `Recent`), since
histograms and statistics have reference equality.

The LAB01-6 statistical test (3.8): for each catalogue default, n = 1 000, seeds 0..199; the
mean of the 200 values of x̄ lies within 4 x (sample SD of those values / sqrt(200)) of E[X],
and the same for s² against Var[X]. One check per distribution and statistic, not one per
seed. About 1 M draws in all, well under a second.

LAB01-4 holds up to rounding: each observation moves by Δμ within 4 ulp of
`max(|X|, |X'|)`, and each distance from μ scales by the σ ratio within the same bound.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

SeedTests
- New_FillBytes_ReadsLittleEndianUInt
- New_NullFill_Throws

LabDefinitionTests
- Defaults_Lab01_AreTheTableDefaults
- Applies_ParameterWithAppliesWhen_FollowsTheChoice
- Check_ValueOutsideRange_IsOutOfRange
- Check_FractionalInteger_IsNotInteger
- Check_UnknownChoiceIndex_IsNotAChoice
- Check_NonFinite_IsOutOfRange
- Check_UniformNarrowerThanMinGap_IsConstraintViolated
- Check_UniformExactlyMinGapAfterRounding_IsValid
- Violations_ConstraintViolated_NamesBothEnds
- Violations_ConstraintOnNonApplyingParameters_IsIgnored
- Lab01_DefinitionInvariants_Hold
- Lab01_PresetsAndTryThis_HaveTheDecidedIdsAndValues

ParameterValuesTests
- With_ChangesOnlyThatParameter
- Equals_SameValues_AreEqual
- Indexer_UnknownId_Throws

PresetTests
- ApplyTo_OverwritesListedAndKeepsUnlistedValues
- ApplyTo_EveryLab01PresetAndTryThis_FromAnyPresetState_IsValid
- ProgressAfter_End_IsNewSize
- ProgressAfter_Keep_IsClampedToNewSize

LabLinkFormatTests
- Format_Defaults_IsVersionAndSeedOnly
- Format_NonDefaultApplyingParameters_InDefinitionOrder
- Format_NonApplyingParameter_IsNotWritten
- Format_SharedKey_WritesTheApplyingRate
- Format_Choice_IsLowercaseString
- Format_ProgressZero_OmitsT
- Format_ProgressNonZero_WritesT
- Format_RealValue_IsInvariantShortestRoundTrip
- Format_NegativeZero_IsZero
- Format_Values_AreEscaped
- Format_InvalidValuesOrProgress_Throws

LabLinkParseTests
- Parse_FormattedLink_RoundTripsOnApplyingParametersWithNoRejectedKey
- Parse_NullOrEmptyQuery_IsDefaultsDefaultSeedProgressZero
- Parse_LeadingQuestionMark_IsAccepted
- Parse_PercentEncodedValue_IsDecoded
- Parse_KeyWithoutValue_IsRejected
- Parse_UnknownKey_IsIgnoredSilently
- Parse_KeyDifferentCase_IsIgnoredSilently
- Parse_NonApplyingKey_IsIgnoredSilently
- Parse_DuplicateKey_FirstWinsEvenIfInvalid
- Parse_ChoiceValueAnyCase_IsAccepted
- Parse_SharedKeyLambda_ReadsAgainstTheApplyingDistribution
- Parse_OutOfRangeValue_FallsBackToDefaultAndIsRejected
- Parse_NotANumber_FallsBackToDefaultAndIsRejected
- Parse_FractionalInteger_IsRejected
- Parse_ConstraintViolatedBothFromQuery_ResetsBothAndRejectsBoth
- Parse_ConstraintViolatedWithOneEndFromQuery_RejectsOnlyThatKey
- Parse_InvalidSeed_IsDefaultSeedAndRejected
- Parse_OtherEngineVersion_FlagsDifferenceAndKeepsValues
- Parse_OtherEngineVersion_ReportsTheLinkVersion
- Parse_MalformedVersion_IsRejectedAndReadAsCurrent
- Parse_ProgressWithSignOrExponentOrOverflow_IsZeroAndRejected
- Parse_ProgressAboveSampleSize_IsKeptForTheCallerToClamp
- Parse_RejectedKeys_InQueryOrderWithoutDuplicates

ContinuousDistributionTests
- Normal_FromUniform_IsMuPlusSigmaTimesInverseCdf
- Normal_DensityMeanVariance_MatchClosedForms
- Normal_BinRange_IsSymmetricPointOnePercentQuantiles
- Uniform_FromUniformDensityMeanVariance_MatchClosedForms
- Uniform_BinRange_IsTheSupportWithZeroOutsideProbability
- Exponential_FromUniform_IsMinusLogOneMinusUOverRate
- Exponential_DensityMeanVariance_MatchClosedForms
- Exponential_BinRange_StartsAtZeroWithUpperQuantile
- Constructors_InvalidArguments_Throw

DiscreteDistributionTests
- Binomial_MassAndCdf_MatchReferenceValues
- Binomial_MassOutsideSupport_IsZero
- Binomial_Degenerate_MassIsOneAtTheValue
- Binomial_DegenerateCdf_IsStepAtTheValue
- Poisson_MassAndCdf_MatchReferenceValues
- Cdf_OutsideTable_IsZeroOrOne
- Cdf_InsideTable_IsAtMostOne
- BinomialAndPoisson_MeanVariance_MatchClosedForms
- RangeProbabilities_FollowTheCdfAndAreWithinZeroAndOne
- FromUniform_IsTheEngineInverseCdf

Lab01ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidApplyingValues_Throws
- From_InvalidNonApplyingValues_AreCarriedNotChecked
- ToValues_From_RoundTrips

Lab01RunTests
- Observation_UsesTheLab01ObsStreamFirstUniform
- Snapshot_EachDistributionDefault_MatchesPinnedV1GoldenValues
- Snapshot_NormalAndExponentialDefaults_MatchTheSpike
- Snapshot_ProgressZero_HasNoObservationsAndUndefinedStatistics
- Snapshot_ProgressOutOfRange_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Snapshot_Counts_PlusBelowAndAbove_EqualProgress                      (LAB01-1)
- Snapshot_FrequenciesAndShares_SumToOne                               (LAB01-2)
- Snapshot_DensityTimesWidthsPlusShares_SumToOne                       (LAB01-2)
- Snapshot_Discrete_HasDiscreteHistogramOverDisplayRange               (LAB01-3)
- Update_MuChange_MovesEveryObservationByDeltaUpToRounding            (LAB01-4)
- Update_SigmaChange_ScalesEveryDistanceFromMuUpToRounding            (LAB01-4)
- Snapshot_DegenerateBinomial_IsExactWithZeroVariance                  (LAB01-5)
- Snapshot_EachCatalogueDefault_MeanOfEstimatesOver200SeedsWithinFourStandardErrors (LAB01-6)
- Snapshot_UniformAtMinGapWith100Bins_DoesNotThrow
- Snapshot_Recent_IsTheLastSixtyObservationsOldestFirst
- Snapshot_Theory_MatchesTheCatalogue
- Update_ModelChange_KeepsTheSameUniforms                               (ENG-12)
- Update_SizeGrownThenShrunk_RestoresIdenticalSnapshots                (ENG-13)
- Update_SizeChange_LeavesRemainingItemsUnchanged                      (ENG-13)
- Update_DistributionSwitch_ReusesTheSameUniforms                      (ENG-15)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs              (ENG-02, ENG-03)
- Snapshot_ProgressVisitedInAnyOrder_EqualsDirectSnapshot              (ENG-02, ENG-03)
```

The existing `BinomialTests` and `PoissonTests` keep passing with `TableCdf` in place of the
renamed internal accessor.

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: the library also holds the parameter model,
  the link codec, the distribution catalogue and per-lab generation (`Labs/`); display text
  stays out of it.
- `08-Testing-Strategy.md`, numeric tests: the golden-margin precondition, the LAB01
  statistical method (mean of estimates over 200 seeds, one check per statistic), and the link
  round-trip.
- Product spec (task): in `03-lab-engine.md`, ENG-40 - "progress `t` if not 0; an absent `t`
  opens the lab ready at progress 0 (ENG-04)" and the example with lowercase keys only (`r`
  for `R`); ENG-52 - the per-side support rule. In the LAB01 section of
  `04-labs-probability-statistics.md` - "Path: /labs/distributions", a *URL keys* table, the
  minimum width `b - a >= 0.01`, the preset ids and a *Try this* subsection with the
  experiments' sets.

## Plan

Inside the one library, inside out. No migration, no published SDK contract, no deployment
order: nothing outside the test project references the new code until Q-006.

1. **Distributions** - the catalogue on top of Q-003's `Binomial`/`Poisson`, which gain a safe
   public `Mass`/`Cdf` (internal accessor renamed `TableCdf`), and `Seed.New`.
2. **Parameters** - the generic lab-definition model, presets and try-this, and LAB01's
   definition and typed parameters.
3. **Link** - the codec over a lab definition.
4. **LAB01 run** - generation, snapshots and theory over the catalogue and the parameters.
5. **Product spec** - ENG-40, ENG-52 and the LAB01 section of doc 04; text only.

Parallel waves: {1, 2, 5} -> {3, 4}. Merge gate (DEC-26): the PR is completed only after the
Q-006 spec has passed `/spec-review`.

## Tasks

- [x] 1. `Distributions/` (`ContinuousDistribution`, `NormalDistribution`, `UniformDistribution`,
  `ExponentialDistribution`, `DiscreteDistribution`, `BinomialDistribution`,
  `PoissonDistribution`), public `Binomial`/`Poisson` `Mass` and `Cdf` with the internal
  accessor renamed `TableCdf` (existing tests updated to it), and `Seed.New`. Tests:
  `ContinuousDistributionTests`, `DiscreteDistributionTests`, the two `SeedTests` names.
  - Depends on: none
- [x] 2. `Parameters/` (`ParameterClass`, `ParameterKind`, `ParameterDefinition`, `AppliesWhen`,
  `Constraint`, `ParameterValues`, `ParameterCheck`, `LabDefinition`, `Preset`,
  `ProgressDirective`, `TryThis`) and, in `Labs/Lab01/` (namespace `.Labs`), `Lab01` with its
  `Definition`, `Lab01Distribution`, `Lab01YAxis`, `Lab01Parameters`. Tests:
  `LabDefinitionTests`, `ParameterValuesTests`, `PresetTests`, `Lab01ParametersTests`.
  - Depends on: none
- [x] 3. `Links/` (`LabLink`, `LinkParseResult`). Tests: `LabLinkFormatTests`,
  `LabLinkParseTests`. - Depends on: 2
- [x] 4. `Lab01Run`, `Lab01Snapshot`, `Lab01Theory` with the engine v1 LAB01 generation, plus
  the test helper `SnapshotAssert`. Tests: `Lab01RunTests` (golden values cross-checked against
  the spike's `Lab01`). - Depends on: 1, 2
- [x] 5. Product spec: ENG-40 (`t` rule, lowercase example) and ENG-52 (per-side support rule)
  in `03-lab-engine.md`; in the LAB01 section of `04-labs-probability-statistics.md` the path,
  a *URL keys* table, the Uniform minimum width (`b - a >= 0.01`, also in the catalogue row),
  the preset ids and a *Try this* subsection with the experiments' sets. No tests
  (documentation). - Depends on: none

## Open questions

Answered:

1. **Split of the first slice.** Q-005 model, computation and link (no UI), Q-006 the LAB01
   page, Q-007 shell pages, Q-008 the O-02 directions; Q-005 merges only after Q-006 passes
   review; LAB02 only after Q-007. Proposed by tech-lead, accepted with the two conditions by
   product-owner - DEC-26 (as refined for Q-008).
2. **Where the code lives.** Parameter model, link codec, catalogue and LAB01 generation in
   `Kmg.Lumini.Quant.LabEngine` (they can change generated values - ENG-44 - so they belong
   behind the banned-API analyzer, and a future worker cannot reference Quant.Web); playback,
   session, steps and labels in Quant.Web (Q-006). Decided by tech-lead.
3. **New seed.** `Seed.New(Action<Span<byte>> fill)`, called with `RandomNumberGenerator.Fill`
   in Quant.Web on a click. Decided by tech-lead (the `CspNonce` seam).
4. **Compute location.** Main thread, cached standardised variates, no worker, no ENG-14 in
   this slice; Q-006 measures the cases the spike did not. Decided by tech-lead.
5. **Slug, opening state, URL keys, presets and Try this, restore on switch-back, per-side bin
   range, minimum Uniform width.** As in *LAB01 definition* and *Engine v1*. Decided or default
   proposed by product-owner (keys on tech-lead's proposal, minimum width on tech-lead's
   numerical floor) - DEC-29.
6. **Spec review, 2026-10-15** (main agent and tech-lead), all applied: a minimum gap for
   `a < b` (a one-ulp-wide Uniform crashed the run); the round-trip stated on applying
   parameters only; a safe public `Cdf` and `Mass` for `Binomial`/`Poisson`, the internal
   accessor renamed `TableCdf`; `Parse` takes the raw query with WHATWG splitting, `Format`
   escapes (default proposed by tech-lead); Parse order and the definition invariants stated
   and tested; a violated constraint resets only the ends from the query; `Lab01Run` a mutable
   single-owner run with `Update`, snapshots fresh per call (default proposed by tech-lead);
   LAB01-4 up to rounding; the LAB01-6 method; golden values per distribution with a margin
   precondition; the performance and browser-determinism checks assigned to Q-006 with the
   unmeasured cases named; `int` progress, digits-only `v`/`t`, `Format` throwing on invalid
   input; preset and try-this `ApplyTo`; namespace `.Labs`; the symmetric Normal range; the
   Exponential form described accurately. Decided by tech-lead.
7. **Found by the Q-006 review** (tech-lead): `LinkParseResult.LinkEngineVersion`, so the page's
   version notice can name the link's version. Decided by tech-lead.

Open: none.
