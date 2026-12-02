# Q-039 - LAB12 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/quant/labs/lab12-carr-madan-and-fft-pricing.md

Tier 2, as Q-028: a public URL format (the LAB12 link keys, ENG-40) and engine-versioned values (ENG-44),
one-way doors once a link has been shared.

The first LAB12 spec (set plan DEC-236 *(Q-030)*, tech-lead): **Q-039** (this spec) is LAB12
"Carr–Madan and FFT pricing" - model, computation and link, no UI; **Q-040** is the LAB12 page, **Q-043** its timings and performance;
merge order per DEC-236 (Q-030 Set plan). Start gate passed 2026-10-25 (tech-lead): every member marked
*(Q-032)* or *(Q-033)* re-checked against main. Decision numbers: Q-039 DEC-366..375, Q-040 DEC-376..395; an unused number stays unused.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB10. None of doc 05's *LAB12 - Carr–Madan and Fourier–FFT
Pricing* exists: no definition, no FFT or damped call transform, so nothing prices, interpolates or
checks a strip of calls. LAB12 has no playback (doc 02 line 39): it is a lab without progress (Q-032's mode).

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab12CarrMadanAndFftPricing/` (namespace `.Labs`): `Lab12.cs`,
  `Lab12Parameters.cs`, `Lab12Fft.cs`, `Lab12Strip.cs`, `Lab12Theory.cs`, `Lab12Run.cs`,
  `Lab12Snapshot.cs` and the internal `Lab12Grid.cs`; no new project or package. The engine gains the undefined reason
  `NonFiniteGridPrice` (a `sealed record` in `UndefinedReason.cs`, as `NoGeometricVolatility`); `System.Numerics.Complex` (not
  banned) for `phi` and `psi`.
- Every value in *Contracts* and *Domain* holds within Q-003's tolerances. Cross-platform, ENG 3.6's 1e-9 relative holds for prices in the
  strike window (node, interpolated, analytic, Monte Carlo); error readouts hold to absolute 1e-9 x S0;
  values at the rounding floor (below about 1e-12 x S0) are not compared across platforms. An undefined
  value carries a reason, never NaN. The strip and the analytic prices do not depend on the seed; the Monte Carlo reference does
  (LAB12-4, FIN-04).
- `Lab12Run` follows the run member pattern with the path as its work item and **no progress** (Q-032,
  *Work contract*).
- A LAB12 link round-trips through `LabLink.Format` and `LabLink.Parse` and never carries `t`
  *(Q-032)*. A bad link opens the defaults for what it got wrong and names those keys (ENG-42). No valid
  link can make the run throw or yield NaN.
- At the defaults LAB12-2 and LAB12-3 hold (O-07, below). Nothing is user-visible yet (Q-040); LAB01-LAB10's values and `EngineVersion.Current`
  (1) do not change.

## Out of scope

- **Everything on the page** (Q-040; timings Q-043, question 7): charts, grid-facts block, Q badge (FIN-03),
  all copy (LAB12-1's statement, LAB12-5), catalogue, menu,
  About.
- **Merton jump-diffusion** (O-06 stays open; product-owner).
- **A shared FFT at the engine root**: it stays in the LAB12 folder until a second lab needs it
  (tech-lead).
- **Puts**: European calls only (Carr-Madan's damped call transform; FIN-06).

### Requirements on Q-040

- **R1, two work levels** (tech-lead). `Lab12.WorkWarningLevel` starts at 200 000 paths (the maximum,
  so no warning): the base session's level against `WorkTotal = paths`, driving DEC-54's
  fill-before-live and `ShowsWorkWarning` unchanged. `Lab12.GridWarningExponent` starts at 16: a
  LAB12-only level that drives only the grid warning line, never fill-before-live nor a Hold view.
  Q-043 measures both at x6 on two independent probe ladders (paths at n 12, a model-slider drag
  refolding in slices; n at the default paths, the per-snapshot strip) and sets them.
- **R2, fill plan.** A path is one work item: `ItemsPerUnit` = 1 under Q-032's no-progress mode. A
  change of s0, rate, sigma or maturity refolds the drawn normals in a sliced `Fill`, never redrawing
  (as LAB10); any other change never refills; the node grid is recomputed inside `Snapshot` when its
  key changed.
- **R3, all paths count.** Every Monte Carlo readout and bar comes from the snapshot over all ready
  paths (ENG-41); the page draws at most 241 grid nodes per chart (ENG-64), but every error readout is
  over every node in the window.
- **R4, seed only moves the Monte Carlo.** The page's transition on a seed change touches only the
  Monte Carlo marks (FIN-04).

## Contracts

No `*.Sdk` and no endpoint: the contract is the library's public surface and the LAB12 link format.
Q-003's argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`; an undefined value is an `Estimate.Undefined`, never `NaN`.

| Type | Shape |
|---|---|
| `Lab12` (static) | `const string Id = "lab12"`; `const string Slug = "carr-madan-and-fft-pricing"`; `const string StreamName = "z"`; `const string ProgressUnit = "path"`; `const int WorkWarningLevel = 200_000`; `const int GridWarningExponent = 16`; `const int McStrikeCount = 7`; `const double WindowLow = 0.5`, `WindowHigh = 2` (strike window, times S0); `const double AccuracyLow = 0.7`, `AccuracyHigh = 1.4`; `const int AccuracyStrikeCount = 141`; `static LabDefinition Definition`; ids `SpotId`, `RateId`, `VolatilityId`, `MaturityId`, `GridExponentId`, `FrequencyStepId`, `DampingId`, `QuadratureId`, `InterpolationId`, `PathsId`, `IntegrandStrikeId`; choice indexes `Simpson = 0`, `Trapezoid = 1`, `Cubic = 0`, `Linear = 1` |
| `Lab12Parameters` (`sealed record`) | `Spot` (S0), `Rate` (r), `Volatility` (sigma), `Maturity` (T), `GridExponent` (n), `int GridSize` (N = 2^n), `FrequencyStep` (eta), `Damping` (a), `Lab12Quadrature Quadrature`, `Lab12Interpolation Interpolation`, `Paths`, `IntegrandMoneyness` (K\*/S0); `static From(ParameterValues)` with `Lab08Parameters.From`'s rules; `ParameterValues ToValues()` |
| `Lab12Quadrature`, `Lab12Interpolation` (enums) | `Simpson`, `Trapezoid`; `Cubic`, `Linear` |
| `Lab12Fft` (`static`, internal) | `void Forward(double[] re, double[] im)`: in place, length a power of two at most 2^16 (else `ArgumentException`), bit reversal then radix-2 butterflies, sign `e^{-2 pi i j u / N}`; `Inverse` the same with sign `+` and division by `N`; twiddles from ONE immutable table, entries `j = 0..2^15-1` (radix-2 butterflies use only `j < N/2`) = `(Math.Cos(2 pi j / 2^16), -Math.Sin(2 pi j / 2^16))` built per index (never by recurrence) in a nested holder class's static initialiser (thread-safe, lazy, no mutable static cache; 2 x 2^15 doubles = 512 KiB), read with stride `2^16 / N` - bit-identical to a per-N `Math.Cos(2 pi j / N)` (tech-lead) |
| `Lab12Grid` (`sealed class`, internal, immutable) | the node grid of one key (S0, rate, sigma, T, n, eta, a, quadrature): log strikes, node prices, the finite flags and the analytic prices of nodes `FirstWindowNode..LastWindowNode` only; `MaxNodeError`; never exposed (tech-lead) |
| `Lab12Strip` (`sealed class`, immutable) | a grid plus one `Lab12Interpolation`; `static For(Lab12Parameters)`; `Count` (N); `Exponent`; `Eta`; `Lambda`; `TruncationPoint` (N eta); `Interpolation`; `double LogStrike(int u)`; `double Strike(int u)`; `bool TryNodePrice(int u, out double price)`; `Estimate PriceAt(double strike)` (by the strip's interpolation); `double IntegrandAt(double v, double strike)`; `double PriceSpacingAtMoney`; `int FirstWindowNode`, `LastWindowNode` (strike window); `Estimate MaxNodeError` (from the grid); `Estimate MaxInterpolatedError` (141 interpolations and 141 `CallPrice`, computed eagerly when the strip is constructed) |
| `Lab12Theory` (`sealed record`) | the model values; `double CallPrice(double strike)` (analytic, `BlackScholes.Price(OptionType.Call, ...)` *(Q-033)*); `IReadOnlyList<double> McStrikes` (7); `(double Low, double High) Window`, `AccuracyWindow`; `double LogForward` (m); `double DecayPoint`; `static For(Lab12Parameters)` (validates) and internal `Of` |
| `Lab12Run` (`sealed class`, mutable, single owner) | constructor `(Lab12Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= paths); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Snapshot`; `Provisional`; internal `ItemsComputed`, `StripsComputed` (grids built); no public strip member (question 15) |
| `Lab12Snapshot` (`sealed class`) | `Progress`; `Prefix` (paths used); `IsProvisional`; `Lab12Strip Strip`; `Lab12Theory Theory`; `IReadOnlyList<Estimate> McPrices` (7); `IReadOnlyList<Estimate> McStandardErrors` (7) |

**Accessors.** `LogStrike`, `Strike` and `TryNodePrice` throw `ArgumentOutOfRangeException` for `u`
outside `0..N-1`; they are O(1) and allocate nothing. `PriceAt` throws for a strike outside the strike
window `[0.5 S0, 2 S0]` or not finite. `IntegrandAt` throws for a negative or non-finite `v` and for a
strike outside the window; it allocates nothing.

**Work contract** - Q-032's no-progress mode, the work item the path: `Ready` = the paths folded for the
current seed and Monte Carlo inputs, at most `Paths`; `Fill(target, maxItems)` raises `Ready` towards `min(target, Max)`, one
item per path, and a negative argument throws. `Retarget` computes nothing, is O(1) and changes nothing
when it throws. `Unfilled` allocates no path buffer. `Update` is `Retarget` then
`Fill(Max, int.MaxValue)`, and `Fill` in chunks of any size gives the same values; the constructor leaves the run
complete. `Snapshot(k)` requires `k` in `0..Paths` and `k <= Ready`; `Provisional(k)` is the snapshot at
`min(k, Ready)` with `Progress = k`. A snapshot is O(N log N + 7) at `k = Ready`, O(N log N + 7k) below it, depends only on the parameters, the
seed and the prefix, and is fresh - the snapshot, its `Strip`, its `Theory` and both lists - while the
grid arrays are shared and never exposed.

### LAB12 definition

Title "Carr–Madan and FFT pricing", path `/labs/carr-madan-and-fft-pricing` (DEC-237 *(Q-030)*). No
progress: `SizeParameterId: null` and no `ProgressBound`, so `ProgressMaxOf` is null for every value set
*(Q-032)*; `paths` keeps class Size but is not the definition's size parameter. Rates and volatilities
are fractions per year in the link and in code (`sigma=0.2` is 20 %), as LAB10's *(Q-033)*; the page shows % (DEC-278). `s0`, `rate`,
`sigma`, `maturity` equal LAB10's (Q-033 owns the keys), except `maturity` 0.05..3 (doc 05) against
0..3 - the one deviation (tech-lead). Parameters in this order (question 8):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `s0` | `s0` | Real | Model | 10 .. 300 | 100 |
| `rate` | `rate` | Real | Model | -0.02 .. 0.10 | 0.03 |
| `sigma` | `sigma` | Real | Model | 0 .. 1 | 0.2 |
| `maturity` | `maturity` | Real | Model | 0.05 .. 3 | 1 |
| `n` | `n` | Integer | Structure | 6 .. 16 | 12 |
| `eta` | `eta` | Real | Structure | 0.01 .. 1 | 0.25 |
| `damping` | `damping` | Real | Model | 0.1 .. 5 | 1.5 |
| `quad` | `quad` | Choice (`simpson`, `trapezoid`) | Structure | | `simpson` |
| `interp` | `interp` | Choice (`cubic`, `linear`) | Structure | | `cubic` |
| `paths` | `paths` | Integer | Size | 1 000 .. 200 000 | 50 000 |
| `kstar` | `kstar` | Real | View | 0.5 .. 2 | 1 |

- The id of `rate` is `RateId`. `kstar` is the integrand's strike as a multiple of S0, so its range
  never depends on another parameter and the integrand keeps its moneyness while S0 moves (question 8).
- Every parameter always applies; no constraint; no product limit. `v` and `s` follow DEC-29; no `t`
  *(Q-032)*. Default seed `3f9a01c2` (DEC-21). LAB12-1: `damping`'s minimum 0.1 enforces `a > 0`.

**Presets** (question 10; each sets the four model values `s0`, `rate`, `sigma`, `maturity` and keeps the
grid, `damping`, the method choices, `paths`, `kstar` and the seed): `standard` (100, 0.03, 0.2, 1),
`short-dated` (100, 0.03, 0.2, 0.05), `long-dated` (100, 0.03, 0.2, 3), `high-volatility` (100, 0.03,
0.6, 1).

**Try this** (question 10; each sets only the listed values plus the four model values of `standard`,
keeps the seed; `ProgressDirective.Keep`, ignored without progress *(Q-032)*), in this order; what each
shows is Q-040's copy:

| Id | Sets (besides `standard`) |
|---|---|
| `try-coarse-grid` | n 6 |
| `try-coarse-frequency` | eta 1 |
| `try-weak-damping` | damping 0.1 |
| `try-trapezoid` | quad trapezoid |
| `try-linear` | interp linear |
| `try-few-paths` | paths 1 000 |

"Reset to defaults" is `Definition.Defaults()` with the seed kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB12 computation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB12 computation

1. **Characteristic function** (doc 05): `m = Math.Log(S0) + (r - 0.5 * sigma * sigma) * T`;
   `phi(u) = Complex.Exp(i u m - 0.5 sigma^2 u^2 T)` for complex `u`.
2. **Damped transform**: `psi(v) = e^{-rT} phi(v - (a + 1) i) / (a^2 + a - v^2 + i (2a + 1) v)`; the
   denominator is never 0 (`a^2 + a > 0` at `v = 0`, imaginary part `(2a + 1) v != 0` elsewhere).
3. **Grid**: `N = 2^n`; `v_j = j eta`, `j = 0..N-1`; `lambda = 2 pi / (N eta)`; `LogStrike(u) = Math.Log(S0) +
   lambda * (u - N/2)`, `Strike(u) = S0 * Math.Exp(lambda * (u - N/2))`, `u = 0..N-1`, so node `N/2` is
   the money (`k = ln S0`, strike S0) exactly; `k_u` is `LogStrike(u)`.
4. **Weights**: Simpson `w_j = (eta / 3) (3 + (-1)^(j+1) - delta_j0)` (doc 05); trapezoid `w_0 = eta / 2`,
   `w_j = eta` for `j = 1..N-1`, no end correction at `j = N-1`, as Simpson's has none - the truncation
   at `N eta` is its own error term (question 11).
5. **Strip**: `x_j = e^{-i v_j k_0} psi(v_j) w_j` into split `re`/`im` arrays; `Lab12Fft.Forward`;
   node price `C_u = e^{-a k_u} / pi * re_u`, computed as `Math.Exp(-a * k_u) / Math.PI * re[u]`. A node
   whose price is not finite has no price (`TryNodePrice` false); far nodes overflow `e^{-a k}` at small
   `eta`, never nodes in the strike window at the parameters' ranges (a test).
6. **Interpolation** in `k` on node prices (question 12): with `f = N/2 + Math.Log(K / S0) / lambda`,
   `i = floor(f)`: linear over nodes `i, i+1`; cubic the 4-point Lagrange polynomial over nodes
   `i-1..i+2` (local, O(1) per strike, exact for cubics). The stencil always lies inside `0..N-1` for
   every strike in the window at the parameter corners (the half range `pi / eta` is at least about
   3.1, against `ln 2 + 2 lambda`; a test). Undefined with `NonFiniteGridPrice` when a stencil node has
   no price.
7. **Errors**: `MaxNodeError` = the maximum of `|C_u - CallPrice(Strike(u))|` over every node with
   strike in `[0.7 S0, 1.4 S0]` (node `N/2` always is one; doc 05's readout); it involves no stencil and
   is undefined with `NonFiniteGridPrice` only if an accuracy-window node has no price (never at valid
   parameters; a test). `MaxInterpolatedError` = the maximum of `|PriceAt(K) - CallPrice(K)|` over the 141 strikes `K = S0 (0.7 + 0.005 i)`,
   `i = 0..140`, undefined with `NonFiniteGridPrice` when any is (question 12).
8. **Integrand**: `IntegrandAt(v, K) = Re[e^{-i v ln K} psi(v)]`, the undamped-by-`e^{-ak}` integrand
   of doc 05's `C(k)` formula; `TruncationPoint = N eta`; `Lab12Theory.DecayPoint = Math.Sqrt(2 *
   Math.Log(1e8) / (sigma * sigma * T))`, where the Gaussian envelope `exp(-sigma^2 T v^2 / 2)` of
   `|psi|` has fallen to 1e-8 (an upper bound); `double.PositiveInfinity` at `sigma = 0`. A display
   helper, not engine-versioned (question 13).
9. **Grid facts**: `Lambda`, `PriceSpacingAtMoney = S0 (e^lambda - 1)` (the strike gap above the money;
   doc 05's "≈ S0·λ"), the strike range `[Strike(0), Strike(N-1)]`, `lambda eta = 2 pi / N`,
   `TruncationPoint`, and the nodes in the strike window `FirstWindowNode..LastWindowNode`.
10. **Monte Carlo reference** (question 14): path `i` (0-based) takes the first `NextNormal()` of `new
    Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, Lab12.Id, Lab12.StreamName), (ulong)i))`; the
    run stores `Z_i` in a `double[]` grown in `Fill` by `Lab10MonteCarloRun`'s doubling `EnsureCapacity`
    capped at 200 000 (never in `Retarget` or `Unfilled`) and never shrunk (at most 200 000 x 8 B =
    1.6 MB, ENG-65). `Fill` folds each path once, as `Lab10MonteCarloRun`: `S_T = S0 exp((r - sigma^2/2) T
    + sigma sqrt(T) Z_i)`, reused for the seven strikes `McStrikes[s] = S0 * Math.Pow(2.0, (s - 3) /
    3.0)`, `s = 0..6`; the discounted payoffs `e^{-rT} max(S_T - K_s, 0)` fold into seven
    `RunningStatistics` in path order. A snapshot at `k = Ready` reads them; below `Ready` it refolds
    paths `0..k-1` from the stored normals (a no-progress session never asks, Q-032 rule 9).
    `McPrices[s]` is `Mean`, `McStandardErrors[s] = StandardDeviation / sqrt(k)`. At `k = 0` each price
    is undefined with `NeedsAtLeastObservations(1)`; at `k <= 1` each standard error with
    `NeedsAtLeastObservations(2)`. At `sigma = 0` the error is exactly 0, defined.
11. **Grid cache** (question 15): the run caches one internal `Lab12Grid` keyed by (S0, rate, sigma, T,
    n, eta, a, quadrature), compared by exact `double` equality; `Snapshot` and `Provisional` build a
    grid only when the key changed (`StripsComputed` counts) and wrap it in a fresh `Lab12Strip` with
    the snapshot's `Interpolation`, so an `interp` change rebuilds no grid but changes `PriceAt`.
    `Retarget` never touches the cache. `Lab12Strip.For` builds its own grid, uncached - what Q-043's
    timing measures.
12. **Updates** through `Retarget`:

    | Change | What it does |
    |---|---|
    | `s0`, `rate`, `sigma` or `maturity` | normals kept, the seven folds reset; `Ready` 0; `Fill` refolds without drawing |
    | any other parameter | nothing; `Ready` unchanged; the strip key may go stale |
    | seed | new base key, normals and folds dropped; `Ready` 0 |
    | `paths` grown | folds kept; `Ready = min(folded, Paths)`; a regrow draws and folds only new paths |
    | `paths` shrunk below the folded count | normals kept, folds reset; `Ready` 0; `Fill` refolds without drawing |

    After any sequence of updates the run gives the same values as a new run with the final inputs.

**O-07** (question 6): doc 05's LAB12-2 and LAB12-3 tolerances are the acceptance. Numpy at the
defaults: node error 2.2e-7 (Simpson), 5e-14 (trapezoid); interpolated 3.0e-7 (cubic), 7.4e-4 (linear);
doubling N 0. A failing tolerance goes to tech-lead (defect or method limit); a method limit to
product-owner and the owner.

## Acceptance

Tolerances (tech-lead for LAB08, reused): doubles at relative 1e-12 or absolute 1e-12 near zero; FFT
against a naive DFT at absolute 1e-12 times `sum |x_j|`; goldens from this implementation at 1e-12;
Monte Carlo counts none.

- **Golden values**, seed `3f9a01c2`, defaults: node prices at `u = N/2 - 3 .. N/2 + 3`;
  `MaxNodeError`, `MaxInterpolatedError`; `PriceAt` at 80, 100, 125; `IntegrandAt` at `v` 0, 1, 10 for
  K 100; every Monte Carlo price and error at `k` 1 000 and 50 000.
- **Statistical test** (3.8): at the defaults pooled over seeds 0..3 (200 000 paths), each of the seven
  Monte Carlo prices within 4 standard errors of `CallPrice` (LAB12-4).
- **Test sizes** (08): every test under a second; strips at n <= 12 except the doubling and range tests
  (n 13 and 16, a few strips); runs at <= 50 000 paths except the pooled test.

One line per test class.

```
Kmg.Lumini.Quant.LabEngine.UnitTests
Lab12FftTests: Forward_MatchesNaiveDft_ForNEightToSixtyFour, Inverse_OfForward_RoundTrips, Forward_LengthNotPowerOfTwoOrAboveTwoToSixteen_Throws, Twiddles_AreCosAndSinPerIndex (strided entries equal Math.Cos/Sin(2 pi j / N) exactly, N 8..65 536)
Lab12TheoryTests: CallPrice_IsBlackScholesCall ((Q-033)), McStrikes_AreSevenLogEvenMultiplesOfS0FromHalfToTwo, Windows_AreHalfToTwoAndPointSevenToOnePointFour, LogForward_IsLogS0PlusRiskNeutralDriftTimesT, DecayPoint_IsRootOfTwoLogOneE8OverSigmaSquaredT_InfiniteAtZeroSigma, For_InvalidParameters_Throws, For_EqualsSnapshotTheory
Lab12StripTests: LogStrikes_AreCentredAtTheMoneyWithSpacingLambda (node N/2 is ln S0 and strike S0 exactly; lambda eta = 2 pi / N), NodePrices_AreDampedFftOfPsi (against a direct sum of item 5 at n 6), SimpsonAndTrapezoidWeights_AreTheStatedRules, NodePrices_Defaults_WithinOneEMinusSixOfAnalytic (LAB12-2 nodes), PriceAt_DefaultsCubic_WithinOneEMinusFourOfAnalytic (LAB12-2 interpolated, 141 strikes), NodePrices_DoublingNWithFixedEta_ChangeAtMostOneEMinusSix (LAB12-3: node u at n 12 against node 2u at n 13, bit-identical log strikes, over the strike window), PriceAt_LinearAndCubic_AreTheStatedStencils, PriceAt_AtANode_IsTheNodePrice (at 1e-12: f is computed in floating point), PriceAt_StencilInsideGrid_ForEveryWindowStrikeAtTheCorners, PriceAt_OutsideStrikeWindow_Throws, TryNodePrice_FarNodeOverflow_IsFalseNotNaN (eta 0.01, damping 5), WindowNodes_HaveFinitePricesOverTheParameterCorners (all 2^7 corners of s0, r, sigma, maturity, n, eta, damping), PriceAt_NonFiniteStencil_IsUndefinedWithReason, MaxNodeError_IsOverNodesInTheAccuracyWindow, MaxInterpolatedError_IsOver141StrikesInTheAccuracyWindow, IntegrandAt_IsRealPartOfDampedTransformTimesPhase, GridFacts_AreTheStatedFormulas (lambda, price spacing, strike range, truncation, window nodes), Strip_DoesNotDependOnSeed (LAB12-4), For_EqualsSnapshotStrip (node prices, PriceAt, both errors), Accessors_OutOfRange_Throw, Accessors_DoNotAllocate (TryNodePrice, LogStrike, Strike, IntegrandAt), Strip_Defaults_MatchesPinnedV1GoldenValues
LabDefinitionTests: Defaults_Lab12_AreTheTableDefaults, Lab12_DefinitionInvariants_Hold, Lab12_SlugKeysAndClasses_AreTheDecidedValues, Lab12_HasNoProgress ((Q-032): ProgressMaxOf null for defaults and every Try this), Lab12_DampingMinimumIsPositive (LAB12-1), Lab12_PresetsAndTryThis_HaveTheDecidedIdsAndValues, Lab12_HasNoProductLimit
PresetTests: ApplyTo_EveryLab12Preset_SetsTheFourModelValuesOnly, ApplyTo_EveryLab12PresetAndTryThis_FromAnyPresetState_IsValid
LabLinkFormatTests (Links/): Format_Lab12Defaults_IsVersionAndSeedOnly, Format_Lab12EveryKey_WritesThemAndNeverT
LabLinkParseTests (Links/): Parse_Lab12FormattedLink_RoundTripsWithNoRejectedKey, Parse_Lab12OutOfRange_FallsBackAndNamesKey (damping=0, n=17, quad=gauss, sigma=1.01, rate=-0.03, maturity=0.01), Parse_Lab12WithT_IgnoresIt ((Q-032))
Lab12ParametersTests: From_Defaults_IsTheTypedDefaults, From_InvalidValues_Throws, ToValues_From_RoundTrips, GridSize_IsTwoToTheExponent
Lab12RunTests: Paths_UseTheLab12ZStreamItemIFirstNormal, McPrices_AreDiscountedPayoffMeansOverThePrefix, McStandardErrors_AreSampleSdOverRootK, Snapshot_AtZeroOrOnePath_IsUndefinedWithReason (k 0: prices NeedsAtLeastObservations(1); k <= 1: errors NeedsAtLeastObservations(2)), Snapshot_AtReady_FoldsNoPath, Snapshot_ZeroVolatility_StandardErrorIsZero, Fill_ModelChange_RefoldsWithoutRedrawingAndMovesTheMonteCarlo (ItemsComputed rises by Paths; no normal redrawn), Snapshot_SeedChange_KeepsTheStripAndAnalytic (LAB12-4, FIN-04), Snapshot_StripRebuiltOnlyWhenItsKeyChanges (StripsComputed; interp rebuilds no grid), Snapshot_EachCall_ReturnsFreshObjects, Snapshot_ProgressOutOfRangeOrBeyondReady_Throws, Provisional_AboveReady_TakesValuesAtReady, Fill_StopsAtTargetAndMaxItems_ReturnsReady, Fill_InChunksOfAnySize_EqualsUpdate, Fill_NegativeArguments_Throw, Constructor_LeavesRunComplete, Unfilled_ReadyIsZeroAndComputesNothing, Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged, Retarget_MonteCarloInputChange_KeepsNormalsAndResetsReady, Retarget_AnyOtherChange_ComputesNothingAndKeepsReady, Retarget_SeedChange_ResetsReadyToZero, Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots (ENG-13), Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs (ENG-02, ENG-03), Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined, Snapshot_Defaults_MatchesPinnedV1GoldenValues, Snapshot_DefaultsPooledMcWithinFourStandardErrorsOfAnalytic (LAB12-4)
```

`NonFiniteGridPrice` is tested through `PriceAt_NonFiniteStencil_IsUndefinedWithReason` over the seam,
an internal `Lab12Strip` constructor taking a grid with a non-finite node; valid parameters never reach
it (`WindowNodes_HaveFinitePricesOverTheParameterCorners`). LAB12-1's statement and LAB12-5 are
Q-040's acceptance. LAB01-LAB10's tests keep passing.

## Architecture docs at merge

- `quant/labs/lab12-carr-madan-and-fft-pricing.md` (new): *Engine tests* - FFT against a naive DFT, the
  LAB12-2/LAB12-3 tolerances with the measured worst cases (at the defaults LAB12-3 checks truncation
  only), the pooled Monte Carlo test; the Monte Carlo folded in `Fill` and refolded on a model change;
  *Current state*.
- `01-Solution-Structure.md`, *Quant lab engine*: a *LAB12's generation* heading (the Carr-Madan strip
  by a radix-2 FFT in the lab folder, `System.Numerics.Complex` for `phi` and `psi`, local Lagrange
  interpolation, one normal per path, the internal grid cache, a lab without progress (Q-032's mode));
  `Labs/Lab12CarrMadanAndFftPricing/` in the lab folder list; the undefined reason `NonFiniteGridPrice`.
- Product spec (a task): doc 05's LAB12 section gains the path, a *URL keys* table (fractions), the
  trapezoid rule, the interpolation stencils, the Monte Carlo strikes `S₀·2^{(s−3)/3}` and stream, the
  preset and Try this tables, and the measured O-07 values; O-07's row gains "measurements in Q-039".

## Plan

Engine only, inside out, as Q-033 and Q-037: the LAB12 definition, parameters and theory and the FFT
in parallel; then the grid and strip, whose task measures O-07 at the defaults; then, after the O-07
gate, the run, snapshot and goldens, and doc 05. No `*.Sdk`, no endpoint, no migration, no deployment
order, no new project (no `Lumini.slnx` change).

- **One-way door**: the LAB12 link keys (task 1's link tests) and engine v1 LAB12 values (task 4's
  goldens).
- **Gate before tasks 4 and 5 (O-07)**: task 3 records below, at the defaults, the worst node error
  (Simpson, trapezoid), the worst interpolated error over the 141 strikes (cubic, linear), the largest
  node change on doubling N (n 12 to 13, fixed eta). When each meets doc 05's LAB12-2/LAB12-3
  tolerance, tasks 4 and 5 start. A failing one stops
  task 3 uncommitted: the main agent takes it to tech-lead (defect or method limit), a method limit to
  product-owner and the owner (*Domain*, O-07).
- **O-07 measurements** (task 3, 29246136, defaults): worst node error over [70, 140] Simpson 2.17e-7
  (u 1996, K 72.68; LAB12-2 1e-6, pass), trapezoid 5.0e-14; worst interpolated error over the 141
  strikes cubic 3.0e-7 (K 77.5; 1e-4, pass), linear 7.4e-4 (K 110; not the default, shown by
  `try-linear`); doubling N (n 12 node u vs n 13 node 2u over the strike window) exactly 0 (LAB12-3
  1e-6, pass; truncation only at the defaults). All match the numpy prototype. Gate passed: tasks 4
  and 5 start. Desktop Release `Lab12Strip.For`: n 12 median 0.79 ms, n 16 9.2 ms (for Q-043).
- **Shared files.** `UndefinedReason.cs` in task 3 only; `LabDefinitionTests.cs`, `PresetTests.cs` and
  `Links/` tests in task 1 only; `Lab12StripTests.cs` in tasks 3 and 4 (4 after 3); doc 05 and doc 08 in
  task 5 only. Q-037 (LAB11) also adds an undefined reason (`NoValidCell`) and LAB11 entries to the
  shared test files: at the rebase onto it, LAB12's entries go after LAB11's, and nothing of Q-037 is
  changed. `BlackScholes.cs` is read, not changed.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2 - Wave 2: 3 - Wave 3: 4, 5.

- [x] 1. LAB12 definition and inputs: `Lab12` (constants, ids, choice indexes, definition, presets, Try
  this), `Lab12Quadrature`, `Lab12Interpolation`, `Lab12Parameters`, `Lab12Theory` (*LAB12 definition*,
  *Domain* items 1 and 8's `DecayPoint`). Tests: every `LabDefinitionTests`, `PresetTests`,
  `LabLinkFormatTests`, `LabLinkParseTests` and `Lab12ParametersTests` entry, and `Lab12TheoryTests`
  except `For_EqualsSnapshotTheory`. **One-way door: the LAB12 link keys.** - Depends on: none
- [x] 2. `Lab12Fft`: forward and inverse radix-2 FFT with the one twiddle table (*Contracts*). Tests:
  every `Lab12FftTests` entry. - Depends on: none
- [x] 3. LAB12 strip: `Lab12Grid`, `Lab12Strip` and `UndefinedReason.NonFiniteGridPrice` (*Domain* items
  2-9), and the O-07 measurements recorded in *Plan*. Tests: every `Lab12StripTests` entry except
  `For_EqualsSnapshotStrip`, `Strip_DoesNotDependOnSeed` and `Strip_Defaults_MatchesPinnedV1GoldenValues`.
  Gate: a failing LAB12-2/LAB12-3 tolerance stops the task (*Plan*). - Depends on: 1, 2
- [x] 4. LAB12 run and goldens, after the O-07 gate: `Lab12Run`, `Lab12Snapshot` (*Domain* items 10-12,
  *Work contract*). Tests: every `Lab12RunTests` entry, `For_EqualsSnapshotTheory`,
  `For_EqualsSnapshotStrip`, `Strip_DoesNotDependOnSeed` and `Strip_Defaults_MatchesPinnedV1GoldenValues`.
  **One-way door: engine v1 LAB12 values.** - Depends on: 1, 3
- [x] 5. Product spec, after the O-07 gate: doc 05's LAB12 section as *Architecture docs at merge*'s
  product-spec item (path, *URL keys* table in fractions, trapezoid rule, interpolation stencils, Monte
  Carlo strikes and stream, presets, Try this, the measured O-07 values from *Plan*) and O-07's row in
  doc 08 gains "measurements in Q-039". No tests (documentation). Mechanical: yes. - Depends on: 3

## Review

Not reviewed: review=none (owner's default); the range touches only `Kmg.Lumini.Quant.LabEngine`, its tests and docs, so security-reviewer is not selected.

Integrator notes: `Lab12StripTests.WindowNodes_HaveFinitePricesOverTheParameterCorners` was cut to 8 n-16 grids that hold every parameter extreme (the eta and damping corners crossed with all four model values high and all four low), from about 1 s to about 0.22 s, for the size rule; the run gained internal test counters `NormalsDrawn` and `PathsRefolded`; `Lab12Grid.HasKeyOf` compares the grid cache's key.

## Open questions

1. Split, numbering, merge order? As the header; Q-039's code is independent of LAB11 (Q-037, Q-038); Q-040 merges only after Q-038 - tech-lead (DEC-236 *(Q-030)*).
2. Title and path? "Carr–Madan and FFT pricing", `/labs/carr-madan-and-fft-pricing` - product-owner: DEC-237 *(Q-030)*, DEC-48's slug rule.
3. Progress? None, Q-032's mode - tech-lead: no playback (doc 02).
4. FFT placement and numerics? As `Lab12Fft`, in the lab folder - tech-lead: no second user yet.
5. O-06 (Merton)? GBM under Q only; LAB12-1's condition stated, always true for GBM; O-06 stays open - product-owner.
6. O-07? Doc 05's tolerances are the acceptance, this implementation the prototype - product-owner.
7. Timings? Q-043, in Quant.Web, never in the engine - tech-lead.
8. Keys, classes, storage, `kstar`? The definition table, fractions per year (DEC-278), `kstar` as K\*/S0 - product-owner, spec-local.
9. Shared keys with LAB10? As the definition: key `rate`, not `r`; `maturity` 0.05..3 the one deviation (doc 05) - tech-lead.
10. Presets and Try this? As tabled, each isolating one error source - product-owner, spec-local.
11. Trapezoid rule? As item 4 - tech-lead, product-owner.
12. Cubic interpolation and the error points? As items 6 and 7 - tech-lead: local, no global spline over non-finite far nodes.
13. Integrand axis helper? `DecayPoint` (item 8) - tech-lead: an upper bound is enough for an axis.
14. Monte Carlo stream, storage and strikes? As item 10 - tech-lead (`Lab10MonteCarloRun` precedent); strikes `S0 * Math.Pow(2.0, (s - 3) / 3.0)` - product-owner: doc 05's seven strikes, even in log strike like the FFT grid.
15. Grid cache? As item 11, no public `Lab12Run.Strip` - tech-lead.
16. One work level or two (R1)? Two - tech-lead: paths cost a sliced fold in `Fill` (Q-032 C3, as `Lab10MonteCarloRun`), n an unsliceable per-snapshot strip; folding per snapshot was rejected at review.
17. Defects found at review? Applied in the body - tech-lead; 16 review fixes 2026-10-25 (MC fold in Fill, exact money node, k<=1 SE reason, `Math.Pow` strikes, cross-platform split, budget cut, ...) - tech-lead / spec-reviewer.

Open: none.
