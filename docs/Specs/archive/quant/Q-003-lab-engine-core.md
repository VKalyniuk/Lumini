# Q-003 - Lab engine core

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (new project `Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it adds a project to the Quant zone, and it freezes engine version 1 - the exact
derivation of every random value a lab will show and every shared link will reproduce
(ENG-01, ENG-44). Once a link is shared, that derivation cannot change without a version
bump, so it is reviewed before any code (decided by tech-lead).

## Problem

Quant's labs compute in the browser (DEC-08), and every lab shares one set of rules for
randomness, reproducibility and statistics: `docs/Quant/spec/03-lab-engine.md` (ENG-30..35,
ENG-44, ENG-50..52). None of it exists in the repository. `src/Quant/` holds only the host
`Kmg.Lumini.Quant.Bff` and the WebAssembly client `Kmg.Lumini.Quant.Web`, which serve the
placeholder page of spec Q-002; there is no project a lab could compute with.

The lab-engine spike (branch `spike/quant-lab-engine`, `spikes/quant-lab-engine/FINDINGS.md`
and `src/LabEngine/Random.cs`, `Normal.cs`) prototyped the generator, the stream derivation
and Phi^-1, measured them bit-identical across interpreted and AOT WebAssembly and across
Chromium and Firefox, and found a defect in the product spec: ENG-32's
`(k + 0.5) / 2^53` for a 53-bit `k` is not representable for `k >= 2^52` and returns exactly
1.0 for `k = 2^53 - 1`, which makes `Phi^-1(U)` and `-ln(1 - U)` infinite (FINDINGS 4.3).

The product spec also leaves gaps the engine has to fill before the first lab: the default
seed (ENG-35 says "fixed" but gives no value), the seed's text format, which bin takes a value
on a bin edge (ENG-52), the range of a discrete histogram, and a discrete inverse-CDF method
that fixes the summation order (ENG-34 names a search from the mode, which leaves the order,
and so the result at a floating-point tie, open).

## Outcome

- `src/Quant/Kmg.Lumini.Quant.LabEngine` exists: a plain `net10.0` class library with no
  runtime package or framework references, registered in `Lumini.slnx` under `/src/Quant/`,
  AOT- and trim-compatible (`IsAotCompatible`), so the WebAssembly client, the server
  prerender and a future worker can all reference it.
- `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` exists, registered under `/test/Quant/`,
  and Quant CI runs it without any pipeline change (the test step finds every
  `*.UnitTests.csproj` under `test/Quant`).
- The library implements engine version 1 exactly as in *Engine v1* below: the seed type,
  stream keys, xoshiro256**, uniforms, normals, the binomial and Poisson inverse CDF, running
  statistics and histograms. Given the same inputs it returns the same values on every
  platform: bit-exact for values derived by integer arithmetic and exact scaling (stream keys,
  raw outputs, uniforms), and within relative 1e-12, or absolute 1e-12 near zero (3.6), for
  anything that goes through `System.Math`. Discrete draws are integers but are decided
  through `Math.Log`/`Math.Exp`, so a uniform within rounding of a CDF step may land on a
  different value on another platform; they are not promised bit-exact.
- A use of any banned symbol (see *Project*) in the library fails the build.
- `docs/Quant/spec/03-lab-engine.md` states the corrected ENG-32 and ENG-34, the default
  seed, the seed's text, the seed's presence in the canonical URL, and the histogram edge and
  discrete-range rules (DEC-19..DEC-22, DEC-24).
- Nothing in Quant.Bff or Quant.Web changes; no page shows anything new.

## Out of scope

- **The lab-definition and parameter model** (ENG-11, UX-14), **the canonical URL codec**
  (ENG-40, ENG-42) and its notices, **the distribution catalogue** as a lab-facing type
  (Normal, Uniform, Exponential transforms, pdf/pmf, moments, continuous bin ranges), **"New
  seed"** from a non-deterministic source (ENG-35), playback and lifecycle (ENG-04, ENG-05),
  progressive preview and provisional values (ENG-14, UX-43), the worker, rendering, and the
  reference from Quant.Web / Quant.Bff to this library: the LAB01 vertical-slice spec. They
  are shaped against a real lab, and the URL is a public format decided where it becomes
  visible (decided by tech-lead).
- **Phi** (Cody erfc): the first lab that needs it (LAB05's power curve). LAB01's out-of-range
  probabilities are known by construction (bins span the 0.1 %-99.9 % quantiles).
- **Log-gamma for real arguments and the Student-t quantile**: the first lab that needs them
  (LAB04). The binomial and Poisson pmf need only log-factorials of integers.
- **Philox4x32-10**: the first lab that needs random access by counter. Adding a function
  changes no existing value, so none of these bumps the engine version.
- **Cross-device determinism** (browser vs desktop .NET): needs a browser; the LAB01 slice.
- **Statistical lab checks** over 200 seeds (3.8): each lab's spec.
- **Quant's backend (QuantCompute, stage 2) using this library**: decided in that spec. A
  backend zone referencing a frontend-zone project has no precedent today.

## Contracts

No `*.Sdk`, no endpoint, no route. The contract this change publishes is the library's public
surface, consumed later by Quant.Web and Quant.Bff, and the values it generates (engine v1).
All types are in namespace `Kmg.Lumini.Quant.LabEngine`.

### Project

`src/Quant/Kmg.Lumini.Quant.LabEngine/Kmg.Lumini.Quant.LabEngine.csproj`:

- `Microsoft.NET.Sdk`, `net10.0`, `Nullable` and `ImplicitUsings` enabled,
  `<IsAotCompatible>true</IsAotCompatible>`,
  `<InternalsVisibleTo Include="Kmg.Lumini.Quant.LabEngine.UnitTests" />`.
- One build-time-only package, `Microsoft.CodeAnalysis.BannedApiAnalyzers`, with
  `PrivateAssets="all"` and an explicit version - the latest stable at implementation time,
  pinned inline as `test/Directory.Build.props` pins its packages (there is no central package
  management).
- `<AdditionalFiles Include="BannedSymbols.txt" />` (the analyzer reads the list only as an
  additional file) and `<WarningsAsErrors>$(WarningsAsErrors);RS0030</WarningsAsErrors>`.

`BannedSymbols.txt`, beside the csproj:

```
T:System.Random
M:System.String.GetHashCode
M:System.String.GetHashCode(System.StringComparison)
M:System.String.GetHashCode(System.ReadOnlySpan{System.Char})
M:System.String.GetHashCode(System.ReadOnlySpan{System.Char},System.StringComparison)
T:System.HashCode
M:System.Guid.NewGuid
T:System.Security.Cryptography.RandomNumberGenerator
M:System.Math.FusedMultiplyAdd(System.Double,System.Double,System.Double)
M:System.MathF.FusedMultiplyAdd(System.Single,System.Single,System.Single)
M:System.Double.FusedMultiplyAdd(System.Double,System.Double,System.Double)
M:System.Single.FusedMultiplyAdd(System.Single,System.Single,System.Single)
T:System.Numerics.Vector
T:System.Numerics.Vector`1
T:System.Runtime.Intrinsics.Vector128
T:System.Runtime.Intrinsics.Vector128`1
T:System.Runtime.Intrinsics.Vector256
T:System.Runtime.Intrinsics.Vector256`1
T:System.Runtime.Intrinsics.Vector512
T:System.Runtime.Intrinsics.Vector512`1
T:System.Runtime.Intrinsics.X86.Fma
T:System.Threading.Tasks.Parallel
T:System.Linq.ParallelEnumerable
```

The engine has no legitimate use of threading, so parallel loops are banned outright; a later
worker parallelises across items outside this library. Each documentation id must resolve
when the project builds (an unresolved id bans nothing); the implementation checks that a
deliberate use of each fails the build with RS0030, then removes it.

`test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests/Kmg.Lumini.Quant.LabEngine.UnitTests.csproj`:
the shape of `test/Quant/Kmg.Lumini.Quant.Bff.UnitTests` - toolchain from
`test/Directory.Build.props`, one `ProjectReference`.

### Public surface

| Type | Members |
|---|---|
| `EngineVersion` (static) | `const int Current = 1` |
| `Seed` (`readonly record struct`, wraps `uint Value`) | `static Seed Default` (= `0x3f9a01c2`); `ToString()` - 8 lowercase hex digits, zero-padded, invariant; `static bool TryParse(string? text, out Seed seed)` - see *Seed text* |
| `StreamKey` (static) | `static ulong Base(Seed seed, string labId, string streamName)`; `static ulong Item(ulong baseKey, ulong index)` |
| `Xoshiro256StarStar` (mutable `struct`) | `Xoshiro256StarStar(ulong itemKey)`; `ulong NextUInt64()`; `double NextUniform()`; `double NextNormal()`; internal `Xoshiro256StarStar(ulong s0, ulong s1, ulong s2, ulong s3)` for known-answer tests. Its doc comment says to pass it by `ref`: a copy replays the same stream. |
| `Uniform` (static) | `static double FromBits(ulong x)` |
| `Normal` (static) | `static double InverseCdf(double p)` - AS241 |
| `LogFactorial` (static) | `static double Of(int n)` |
| `Binomial` (`sealed class`) | `Binomial(int trials, double probability)`; `int InverseCdf(double u)`; `(int Lower, int Upper) DisplayRange` |
| `Poisson` (`sealed class`) | `Poisson(double rate)`; `int InverseCdf(double u)`; `(int Lower, int Upper) DisplayRange` |
| `Estimate` (`sealed class`) | `static Estimate Of(double value)`; `static Estimate Undefined(UndefinedReason reason)`; `bool IsDefined`; `double Value` (throws `InvalidOperationException` when undefined); `UndefinedReason? Reason` (non-null exactly when undefined) |
| `UndefinedReason` (`abstract record`) | derived `sealed record NeedsAtLeastObservations(int Count) : UndefinedReason` |
| `RunningStatistics` (`sealed class`) | `void Add(double x)`; `long Count`; `Estimate Mean`; `Estimate Variance`; `Estimate StandardDeviation` |
| `ContinuousHistogram` (`sealed class`) | `ContinuousHistogram(double lower, double upper, int binCount)`; `void Add(double x)`; `ReadOnlySpan<long> Counts`; `long Below`; `long Above`; `long Total`; `double Edge(int i)`; `Estimate Frequency(int bin)`, `Estimate Density(int bin)`, `Estimate BelowShare`, `Estimate AboveShare` |
| `DiscreteHistogram` (`sealed class`) | `DiscreteHistogram(int lower, int upper)`; `void Add(int x)`; `ReadOnlySpan<long> Counts` (index 0 is `lower`); `long Below`; `long Above`; `long Total`; `Estimate Mass(int value)`, `Estimate BelowShare`, `Estimate AboveShare` |

Internal, reached by tests through `InternalsVisibleTo`: `static class SplitMix64`
(`const ulong Gamma`, `static ulong Mix(ulong z)`) and `static class Fnv1a`
(`static ulong Hash(string s)`).

`Estimate` is a class so that no `default` value can be "undefined without a reason"
(UX-42, ENG-54); allocation at readout rate is negligible (decided by tech-lead).

Argument rules (each throws `ArgumentException` or `ArgumentOutOfRangeException`):

- `labId` and `streamName`: non-empty, ASCII `[a-z0-9_-]` only. With that set, the UTF-8 bytes
  of the string equal its UTF-16 code units, so the hash is the spike's.
- `Normal.InverseCdf`: `p` in the open interval (0, 1); NaN, 0, 1 and anything outside throw.
- `Binomial`: `trials` 0..100 000; `probability` in [0, 1], not NaN.
- `Poisson`: `rate` in (0, 100 000], finite.
- `InverseCdf(u)` of either: `u` in (0, 1); NaN and anything outside throw.
- `LogFactorial.Of`: `n >= 0`.
- `Estimate.Of`: `value` not NaN (an undefined value is never NaN, ENG-54);
  `Estimate.Undefined`: `reason` not null.
- `RunningStatistics.Add`: `x` finite; NaN or an infinity throws (it would poison the mean).
- `ContinuousHistogram`: `lower`, `upper` and `upper - lower` finite, `lower < upper`;
  `binCount` 1..10 000; every edge strictly greater than the one before (see *Engine v1*
  item 11), else the constructor throws. `Add` throws on NaN; an infinity counts as below or
  above. `Edge(i)`: `i` in 0..`binCount`; `Frequency(bin)`, `Density(bin)`: `bin` in
  0..`binCount - 1`.
- `DiscreteHistogram`: `lower <= upper`, width `(long)upper - lower + 1` at most 1 000 000,
  computed in `long`, as is the index `(long)x - lower`, so no `int` range wraps.
  `Mass(value)`: `value` in [`lower`, `upper`].

The engine limits (10^5 trials and rate, 10^4 bins, 10^6 discrete values) bound the tables
and keep the discrete inverse CDF within its numerical accuracy: at 10^5 the log-pmf is a
difference of terms near 10^6, so its absolute error stays near 1e-10. Every lab's own limit
is far below (LAB01: 200 trials, rate 50). The accuracy claim of ENG-34 is verified at the
LAB01 defaults and exercised once at the limit (decided by tech-lead).

### Seed text (DEC-20)

- `ToString()`: always 8 lowercase hex characters, zero-padded (`0000000a`). The URL `s`
  and Copy use exactly this text, with no prefix.
- `TryParse`: trims surrounding whitespace, ignores letter case, accepts an optional `0x` or
  `0X` prefix, then requires 1 to 8 characters from `0-9a-f`; `a` is `0000000a`. Refused:
  `null`, empty or whitespace-only text, `0x` alone, more than 8 hex digits, any other
  character (inner spaces, `-`, `#`, `+`). On refusal it returns `false` and `default`.
- The UI's refusal message ("Seed must be 1 to 8 hex characters (0-9, a-f).") is the LAB01
  slice's copy; the engine holds no text.

### Undefined reasons (UX-42, ENG-50, ENG-54)

The engine returns a reason code, never text: `NeedsAtLeastObservations(1)` for a mean with no
observation, `NeedsAtLeastObservations(2)` for a variance or standard deviation with fewer
than two, and `NeedsAtLeastObservations(1)` for every histogram frequency, density, mass and
share while `Total == 0`. The UI owns the wording - "needs at least 1 observation", "needs at
least 2 observations" - so it can be localised (O-01). An undefined value is never `0` and
never `NaN` (decided by product-owner).

## Domain

No aggregate, no persistence, no migration. The "domain" is engine version 1, normative here
and in `03-lab-engine.md`.

### Engine v1

`Mix` is the SplitMix64 finaliser: `z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9;
z = (z ^ (z >> 27)) * 0x94D049BB133111EB; return z ^ (z >> 31)`, all arithmetic on `ulong`,
wrapping. `Gamma = 0x9E3779B97F4A7C15`. `Fnv(s)` is FNV-1a 64 (offset basis
`0xCBF29CE484222325`, prime `0x100000001B3`) over the bytes of `s` in order.

1. **Seed** - a 32-bit `uint`, zero-extended to `ulong`. Default `0x3f9a01c2` for every lab
   unless a lab's document states another (DEC-21).
2. **Stream base** (ENG-31) -
   `Base = Mix(Mix(Mix(seed ^ 0x5155414E54) ^ Fnv(labId)) ^ Fnv(streamName))`. The constant
   is ASCII "QUANT", a domain separator.
3. **Item key** - `Item = Mix(Base ^ Mix(index + Gamma))`, `index` a `ulong`. LAB01's
   observation `i` reads the stream `("lab01", "obs", i)`.
4. **Generator** (ENG-30) - xoshiro256** (Blackman and Vigna 2018), state words
   `s_j = Mix(Item + (j + 1) * Gamma)` for `j = 0..3`. Output
   `rotl(s1 * 5, 7) * 9`, then the reference state update. No all-zero guard: `Mix` is a
   bijection, and its four inputs differ because `Gamma` is odd, so at most one state word
   can be 0.
5. **Uniform** (ENG-32, DEC-19) - one output `x` per uniform,
   `U = ((x >> 12) + 0.5) * 2^-52`. Exact for every `x`, in `[2^-53, 1 - 2^-53]`.
6. **Normal** (ENG-33) - `Phi^-1(U)` of one uniform, Wichura AS241 (PPND16) with the
   coefficients of the published algorithm; the upper half is computed from `1 - p`, which is
   exact for every double `p >= 0.5` (Sterbenz). ENG-33's 1e-15 accuracy is accepted on
   AS241's published accuracy and checked locally at relative 1e-14 against the spike's
   high-precision points.
7. **Log-factorial** - `Of(0) = Of(1) = 0` exactly; for `2 <= n <= 255`, a table built once by
   summing `Math.Log(i)` for `i = 2..n` in ascending order; for `n >= 256`, Stirling's series
   for `ln Gamma(n + 1)`: with `z = n + 1`,
   `(z - 0.5) ln z - z + 0.5 ln(2 pi) + 1/(12z) - 1/(360z^3) + 1/(1260z^5) - 1/(1680z^7)`.
8. **Discrete inverse CDF** (ENG-34 as amended, DEC-24) - the result is the smallest `x` in the
   support with `F(x) >= u`. Per distribution instance a table is built once:
   `pmf(x) = exp(logpmf(x))`, `logpmf` computed in log space from log-factorials (binomial:
   `lf(m) - lf(x) - lf(m - x) + x ln p + (m - x) ln(1 - p)`; Poisson:
   `x ln(rate) - rate - lf(x)`), and `F(x)` accumulated in ascending `x` from `x = 0`. The
   binomial table spans `0..m`; the Poisson table spans `0..xmax`, where the mode is
   `floor(rate)` and `xmax` is the first `x` above the mode with `pmf(x) < 2^-60`. The lookup
   is a binary search for the smallest `x` with `F(x) >= u`; if no entry reaches `u` (rounding
   in `F`), the result is the last `x` of the table. Because `F` is summed in doubles it
   reaches its plateau a few values before `xmax`, so the largest uniform usually maps to
   that plateau start, not to `xmax`. Degenerate binomials are exact: `m = 0` or `p = 0`
   always gives 0, `p = 1` always gives `m`. The summation order is part of v1.
9. **Discrete display range** (ENG-52, DEC-22) - `DisplayRange = (Q(0.0005), Q(0.9995))`,
   `Q` being the inverse CDF of item 8: at least 99.9 % of the mass inside, at most 0.05 % in
   each tail. A degenerate binomial gives one value.
10. **Running statistics** (ENG-50) - Welford's update in the order values are added:
    `k += 1; d = x - mean; mean += d / k; m2 += d * (x - mean)`. Mean is defined for
    `k >= 1`; variance `m2 / (k - 1)` and standard deviation `sqrt(variance)` for `k >= 2`.
11. **Continuous histogram** (ENG-51, ENG-52, DEC-22) - edges `e_0 = lower` and
    `e_n = upper` exactly (`n = binCount`); inner edges
    `e_i = lower + (upper - lower) * i / n` for `i = 1..n-1`, computed in that form. The
    constructor throws unless every `e_(i+1) > e_i`. Bins are `[e_i, e_(i+1))` except the last,
    which is `[e_(n-1), e_n]`. `Add` first checks the range: a value below `e_0` (including
    -infinity) counts in `Below`, above `e_n` (including +infinity) in `Above`. Inside, the bin
    is estimated as `floor((x - lower) / w)` with `w = (upper - lower) / n`, clamped to
    `0..n-1`, then corrected against the stored edges, so a value on an inner edge goes to the
    upper bin and `upper` itself to the last bin, exactly. `Frequency = count / Total`;
    `Density = count / (Total * (e_(i+1) - e_i))`; shares `Below / Total`, `Above / Total`.
    Frequencies plus both shares sum to 1 within rounding.
12. **Discrete histogram** (ENG-51) - one bar per integer in `[lower, upper]`;
    `Mass = count / Total`; values outside count in `Below` / `Above`, shares as above.
13. **Version** (ENG-44) - `EngineVersion.Current = 1`. Any change to items 1-12 that can
    alter a generated value bumps it; adding a function does not.

### Product spec amendments

Made in `docs/Quant/spec/03-lab-engine.md` by this change:

- **ENG-32** becomes: "**Uniforms** are in the open interval (0, 1):
  `U = (k + 0.5) / 2^52` for a 52-bit integer `k` (the top 52 bits of a 64-bit draw). Every
  value is exactly representable; the range is [2^-53, 1 - 2^-53], so Phi^-1(U) and
  -ln(1 - U) are always finite." (DEC-19)
- **ENG-34** becomes: "**Discrete inverse CDF** (binomial, Poisson). The result is the
  smallest integer x with F(x) >= u. Method, fixed per engine version: for each distribution
  instance, a table pmf(x) = exp(logpmf(x)) is built, with logpmf computed in log space from
  log-factorials. F(x) is accumulated in ascending x starting at 0, and x is found by binary
  search over the accumulated F. Results are exact up to floating-point ties. At a tie the
  summation order decides the result, so a change of method is a change of engine version
  (ENG-44)." (DEC-24)
- **ENG-35** gains: "Default seed: `3f9a01c2` for every lab unless the lab's document states
  another." and the seed text rules of *Seed text*. (DEC-20, DEC-21)
- **ENG-40** gains: "`v` and `s` are always present; defaults are omitted for params only."
  (DEC-21)
- **ENG-52** gains the edge rule and the discrete range of *Engine v1* items 9 and 11; LAB01's
  *Views* in `04-labs-probability-statistics.md` refers to ENG-52 instead of restating the
  discrete range. (DEC-22)

## Acceptance

Literal known-answer values come from the published reference implementations
(`splitmix64.c`, `xoshiro256starstar.c` at https://prng.di.unimi.it/, the FNV test vectors)
and from offline high-precision references (the spike's mpmath values for AS241,
high-precision log-factorials). The golden v1 vectors are produced once by the implementation
and cross-checked against the spike's `Random.cs` and `Normal.cs` for the same inputs.

Tolerances: stream keys, raw outputs and uniforms bit-exact; anything through `System.Math`
at relative 1e-12, or absolute 1e-12 near zero (3.6), because CI runs on Linux and libm
differs by 1-2 ulp between platforms (FINDINGS 4); discrete draws in golden fixtures are
chosen with every uniform far from a CDF step, and histogram fixtures with every value far
from a bin edge, so their counts are exact. Statistical checks use a fixed seed, so they are
deterministic, and each runs well under a second.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

EngineVersionTests
- Current_IsOne

SeedTests
- Default_IsThe3f9a01c2Constant
- ToString_SmallValue_IsEightLowercaseZeroPaddedHexDigits
- ToString_MaxValue_IsFfffffff
- TryParse_OneToEightHexDigits_ParsesValue
- TryParse_UppercaseDigits_ParsesCaseInsensitively
- TryParse_SurroundingWhitespace_IsTrimmed
- TryParse_ZeroXPrefixEitherCase_IsAccepted
- TryParse_FormattedSeed_RoundTrips
- TryParse_NullEmptyOrWhitespace_ReturnsFalse
- TryParse_ZeroXAlone_ReturnsFalse
- TryParse_NineHexDigits_ReturnsFalse
- TryParse_NonHexOrInnerSpaceOrSignOrHash_ReturnsFalse

SplitMix64Tests
- Mix_ReferenceSequence_MatchesPublishedSplitMix64Outputs

Fnv1aTests
- Hash_PublishedTestVectors_MatchExpectedValues

StreamKeyTests
- Base_GoldenInputs_MatchesPinnedV1Value
- Item_GoldenInputs_MatchesPinnedV1Values
- Base_DifferentLabOrStreamOrSeed_GivesDifferentKeys
- Base_LabIdOutsideAllowedCharacters_Throws
- Base_StreamNameOutsideAllowedCharacters_Throws
- Base_EmptyLabIdOrStreamName_Throws

Xoshiro256StarStarTests
- NextUInt64_ReferenceState1234_MatchesPublishedOutputs
- Constructor_ItemKey_SeedsStateFromSplitMix64Outputs
- NextUInt64_GoldenItemKey_MatchesPinnedV1Sequence
- NextUniform_GoldenItemKey_MatchesPinnedV1Sequence
- NextNormal_GoldenItemKey_MatchesPinnedV1SequenceWithinTolerance
- NextUniform_ManyDraws_MeanAndVarianceWithinFourStandardErrors
- NextNormal_ManyDraws_MeanAndVarianceWithinFourStandardErrors

UniformTests
- FromBits_ZeroBits_IsTwoToMinus53
- FromBits_AllOnes_IsOneMinusTwoToMinus53
- FromBits_AnyInput_IsExactlyRepresentableAndInsideOpenInterval

NormalTests
- InverseCdf_ReferencePoints_MatchHighPrecisionValuesToRelative1e14
- InverseCdf_Half_IsZero
- InverseCdf_SymmetricEngineUniforms_AreNegatives
- InverseCdf_SmallestAndLargestEngineUniforms_AreFinite
- InverseCdf_ZeroOneNaNOrOutside_Throws

LogFactorialTests
- Of_ZeroAndOne_AreExactlyZero
- Of_SmallIntegers_MatchHighPrecisionValuesToRelative1e12
- Of_TableToSeriesBoundary_AgreesToRelative1e12
- Of_LargeIntegers_MatchHighPrecisionValuesToRelative1e12
- Of_Negative_Throws

BinomialTests
- InverseCdf_EveryU_ReturnsSmallestValueWithCdfAtLeastU
- InverseCdf_UOnCdfStep_ReturnsThatValue
- InverseCdf_ZeroTrials_AlwaysReturnsZero
- InverseCdf_ProbabilityZero_AlwaysReturnsZero
- InverseCdf_ProbabilityOne_AlwaysReturnsTrials
- InverseCdf_IncreasingU_IsNonDecreasing
- InverseCdf_UOutsideOpenIntervalOrNaN_Throws
- InverseCdf_ManyEngineUniforms_MeanAndVarianceWithinFourStandardErrors
- InverseCdf_AtEngineLimit_MeanAndVarianceWithinFourStandardErrors
- DisplayRange_Defaults_CoversAtLeast999PerMilleOfMass
- DisplayRange_Degenerate_IsSingleValue
- DisplayRange_ZeroTrials_IsZeroZero
- Constructor_OutOfRangeArguments_Throw

PoissonTests
- InverseCdf_EveryU_ReturnsSmallestValueWithCdfAtLeastU
- InverseCdf_UOnCdfStep_ReturnsThatValue
- InverseCdf_LargestEngineUniform_ReturnsValueInTableWithCdfAtLeastUOrLast
- InverseCdf_IncreasingU_IsNonDecreasing
- InverseCdf_UOutsideOpenIntervalOrNaN_Throws
- InverseCdf_ManyEngineUniforms_MeanAndVarianceWithinFourStandardErrors
- InverseCdf_AtEngineLimit_MeanAndVarianceWithinFourStandardErrors
- DisplayRange_Defaults_CoversAtLeast999PerMilleOfMass
- DisplayRange_SmallRate_StartsAtZero
- Constructor_OutOfRangeArguments_Throw

EstimateTests
- Value_Defined_ReturnsValue
- Value_Undefined_Throws
- Undefined_CarriesReason
- Of_NaN_Throws
- Undefined_NullReason_Throws

RunningStatisticsTests
- Mean_NoObservation_IsUndefinedNeedingOne
- Variance_OneObservation_IsUndefinedNeedingTwo
- StandardDeviation_OneObservation_IsUndefinedNeedingTwo
- MeanAndVariance_OneTwoFour_AreSevenThirdsToRelative1e12
- Variance_ConstantValues_IsZero
- Variance_LargeOffset_MatchesTwoPassResultToRelative1e12
- Add_NaNOrInfinity_Throws

ContinuousHistogramTests
- Edge_FirstAndLast_AreLowerAndUpperExactly
- Add_ValueOnInnerEdge_GoesToUpperBin
- Add_ValueOnLowestEdge_GoesToFirstBin
- Add_ValueEqualToUpperOnAwkwardRange_GoesToLastBin
- Add_BelowOrAboveRange_CountsInBelowOrAbove
- Add_Infinity_CountsInBelowOrAbove
- Add_NaN_Throws
- Total_EqualsBinsPlusBelowPlusAbove
- Frequencies_PlusShares_SumToOneWithin1e12
- Densities_TimesWidths_PlusShares_SumToOneWithin1e12
- FrequencyDensityAndShares_NoObservation_AreUndefinedNeedingOne
- EdgeFrequencyOrDensity_IndexOutOfRange_Throws
- Constructor_InvalidRangeOrBinCount_Throws
- Constructor_EdgesNotStrictlyIncreasingOrWidthOverflow_Throws

DiscreteHistogramTests
- Add_InsideRange_CountsInItsValue
- Add_OutsideRange_CountsInBelowOrAbove
- Add_ExtremeIntValues_CountWithoutOverflow
- Masses_PlusShares_SumToOneWithin1e12
- MassAndShares_NoObservation_AreUndefinedNeedingOne
- Mass_ValueOutsideRange_Throws
- Constructor_InvalidOrTooWideRange_Throws
```

Build-time rule, checked once by the implementation and recorded in the task: a use of each
banned symbol in `Kmg.Lumini.Quant.LabEngine` fails the build with RS0030.

## Architecture docs at merge

- `01-Solution-Structure.md` - the `Quant/` bullet names the engine library; the
  frontend-zone sentence states explicitly that a frontend zone may also hold a
  non-deployable library compiled into its one deployable (the naming rule
  `<Zone>.<Part>[.<Layer>]` already allows the part); the naming examples gain
  `Kmg.Lumini.Quant.LabEngine`; a short paragraph on the engine's determinism rule (the banned
  symbols, enforced at build) and engine versioning.
- `08-Testing-Strategy.md` - `test/Quant/` holds the engine's tests too (text and layout
  tree), and one paragraph on numeric tests: known-answer and golden-vector tests, the
  tolerance policy (bit-exact for integer-derived values; relative 1e-12, or absolute 1e-12
  near zero, through libm; discrete draws not bit-exact across platforms), and seeded
  statistical checks as deterministic unit tests.
- `07-CICD-Pipelines.md` - no change in how CI works; the Quant CI bullet notes that the
  engine is built through its test project.

## Plan

Inside out, each slice building and green on its own. No migration, no published SDK
contract, no deployment order: the library is referenced by nothing outside its test project
until the LAB01 slice.

1. **Scaffold and keys.** The project with its analyzer and banned list, the test project,
   both in `Lumini.slnx`; the seed, the version, the internal hashes and the stream keys -
   everything a stream needs before a draw.
2. **Draws.** The generator, uniforms and normals on top of the keys.
3. **Statistics.** `Estimate` and running statistics - independent of the draws.
4. **Discrete distributions.** Log-factorials, binomial and Poisson; their statistical tests
   draw engine uniforms, so they follow 2.
5. **Histograms.** Continuous and discrete, on `Estimate`.
6. **Product spec.** The amendments to `03-lab-engine.md` and `04-labs-probability-statistics.md`
   - text only, independent of the code.

Parallel waves: {1, 6} -> {2, 3} -> {4, 5}.

## Tasks

- [x] 1. `Kmg.Lumini.Quant.LabEngine` and its UnitTests project (csproj, `IsAotCompatible`,
  `InternalsVisibleTo`, pinned `BannedApiAnalyzers` with `BannedSymbols.txt` as an additional
  file and RS0030 appended to `WarningsAsErrors`, both projects in `Lumini.slnx`), with
  `EngineVersion`, `Seed`, internal `SplitMix64` and `Fnv1a`, and `StreamKey`; the task
  records that a deliberate use of each banned symbol failed the build with RS0030. Tests:
  `EngineVersionTests`, `SeedTests`, `SplitMix64Tests`, `Fnv1aTests`, `StreamKeyTests` (all
  names under *Acceptance*). Golden key values cross-checked against the spike's `Random.cs`.
  - Depends on: none
- [x] 2. `Xoshiro256StarStar`, `Uniform`, `Normal` (AS241). Tests: `Xoshiro256StarStarTests`,
  `UniformTests`, `NormalTests`. Golden sequences cross-checked against the spike's
  `Random.cs` and `Normal.cs`. - Depends on: 1
- [x] 3. `Estimate`, `UndefinedReason`, `NeedsAtLeastObservations`, `RunningStatistics`. Tests:
  `EstimateTests`, `RunningStatisticsTests`. - Depends on: 1
- [x] 4. `LogFactorial`, `Binomial`, `Poisson` (table, binary search, display range). Tests:
  `LogFactorialTests`, `BinomialTests`, `PoissonTests`. - Depends on: 2
- [x] 5. `ContinuousHistogram`, `DiscreteHistogram`. Tests: `ContinuousHistogramTests`,
  `DiscreteHistogramTests`. - Depends on: 3
- [x] 6. Product spec amendments: ENG-32, ENG-34, ENG-35, ENG-40, ENG-52 in
  `docs/Quant/spec/03-lab-engine.md`, and LAB01 *Views* in
  `docs/Quant/spec/04-labs-probability-statistics.md` referring to ENG-52, as in *Product spec
  amendments*. No tests (documentation). - Depends on: none

## Open questions

Answered:

1. **Where the library lives and its name.** `src/Quant/Kmg.Lumini.Quant.LabEngine`, tests in
   `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`; no `CLAUDE.md` change - the rule's
   intent is "never a backend service", and a non-deployable library part compiled into the
   zone's one deployable is not one; 01-Solution-Structure says so explicitly at merge.
   Decided by tech-lead (Lumini precedent: `Platform.Bff.Infrastructure`).
2. **Scope.** Primitives that determine generated values or statistics semantics and that
   LAB01 needs; the parameter model, URL codec, catalogue and seed generation go to the LAB01
   slice; Phi, real log-gamma, the t quantile and Philox to the first lab needing them.
   Decided by tech-lead (CLAUDE.md: keep changes scoped).
3. **Engine v1 derivation.** The spike's code, frozen as written in *Engine v1* items 1-5,
   including the "QUANT" separator and the extra mix on the item index; names restricted to
   ASCII so UTF-8 and the spike's UTF-16 hashing agree. Decided by tech-lead (measured
   bit-identical across runtimes and browsers in the spike; re-checked against `Random.cs`
   and `Normal.cs` in the review).
4. **Testing.** Known-answer, golden-vector and seeded statistical unit tests in one project;
   tolerances as in *Acceptance*; browser determinism left to the LAB01 slice. Decided by
   tech-lead (08-Testing-Strategy, 3.6, FINDINGS 4).
5. **No Quant.Web reference yet; banned APIs by analyzer.** The LAB01 slice adds the
   reference; `BannedApiAnalyzers` (as an additional file, RS0030 appended to
   `WarningsAsErrors`, version pinned) enforces the rule, including the parallel APIs.
   Decided by tech-lead (reference), default proposed by tech-lead (analyzer: free,
   build-time only, no Lumini precedent).
6. **Tier.** Tier 2 - a new project and a frozen value contract (ENG-44). Decided by
   tech-lead.
7. **ENG-32 defect.** Amend to the 52-bit form and log it, since the formula fixes every
   shared realization. Decided by product-owner - DEC-19.
8. **Seed text format.** 8 lowercase hex digits; input trimmed, case-insensitive, optional
   `0x`, 1-8 hex digits. Default proposed by product-owner - DEC-20.
9. **Default seed.** One engine-wide default `3f9a01c2` (the spec's own example and the
   spike's snapshot seed); a lab may override it in its own document; `s` always in the URL.
   Default proposed by product-owner - DEC-21.
10. **Histogram edges and discrete range.** Half-open bins, last bin closed, inner edge to the
    upper bin (the NumPy / d3 convention); discrete range `Q(0.0005)..Q(0.9995)`, owned by the
    engine. Decided (edges) and default proposed (discrete range) by product-owner - DEC-22.
11. **Undefined wording.** Reason codes in the engine, text in the UI: "needs at least 1
    observation", "needs at least 2 observations". Decided by product-owner (UX-42).
12. **Log-factorial instead of log-gamma; table and binary search for ENG-34.** The pmf needs
    log-factorials of integers only; the inverse CDF uses a per-instance CDF table summed
    upward from 0 and a binary search. The review (tech-lead) found that this froze a method
    other than ENG-34's "search from the mode"; product-owner amended ENG-34 to state the
    result and this method - DEC-24 (a refinement of a Default, logged like DEC-19).
13. **Review findings, spec-review 2026-10-15** (main agent and tech-lead), all applied:
    exact outer bin edges and strictly increasing edges (a computed top edge could miss
    `upper`); the absolute 1e-12 floor near zero and discrete draws not bit-exact; analyzer
    wiring (`AdditionalFiles`, appended `WarningsAsErrors`, pinned version) and a wider banned
    list; `Estimate` a class so no default lacks a reason; `long` arithmetic in
    `DiscreteHistogram`; argument rules for NaN, indexes and out-of-range values; engine
    limits lowered from 10^6 to 10^5 trials and rate to stay within the numerics, with a test
    at the limit; the internal `SplitMix64` and `Fnv1a` named; the Poisson largest-uniform
    test corrected to the plateau behaviour; the invented 64-character name limit dropped.
    Decided by tech-lead.

Open: none.
