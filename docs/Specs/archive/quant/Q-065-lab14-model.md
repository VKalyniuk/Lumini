# Q-065 - LAB14 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab14-linear-regression-and-least-squares.md (new), docs/Architecture/01-Solution-Structure.md
- **Branch:** `spec/Q-065-lab14-model`, off `main`

Tier 2, as Q-030: it fixes a public URL format (the LAB14 link keys, ENG-40) and pins engine-versioned
values (LAB14's generation and its regression readouts, ENG-44), one-way doors once a link is shared
(tech-lead, Q-062 *Set plan*, DEC-456; DEC range 496..510). The page is **Q-066**. The rules are doc
04's *LAB14 - Linear Regression and Least Squares* (DEC-450).

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB13. LAB14 exists only as product rules (Q-062): no
definition (path, keys, presets, Try this) and no engine for the heteroskedastic sample, the OLS fit
with slope inference and confidence intervals, the trial line's SSE, the extra point with its leverage
or the reverse regression. LAB09's OLS cannot be reused: it is computed inside `Lab09Run`
(`Lab09Run.cs:347-418`) from CAPM-specific running sums (`Lab09Sums`) and must not change
(tech-lead, Q-062).

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab14LinearRegressionAndLeastSquares/` (namespace `.Labs`):
  `Lab14.cs`, `Lab14Parameters.cs`, `Lab14Run.cs`, `Lab14Snapshot.cs`, `Lab14Fit.cs`, `Lab14Theory.cs`
  and the internal `Lab14Sums.cs`; no new project, package or root type, no change to `Lab09*` or to
  any root type (`StudentT.MaxDegreesOfFreedom` is already 2 000, `StudentT.cs:11`; LAB14 needs at most
  999). Placement: lab folder, no second user (tech-lead, Q-062). No LAB13 code is used.
- Given LAB14's parameters, a seed and a progress `k` (drawn points), the library returns, within
  Q-003's tolerances, every drawn point (`0..k-1`), the fit over the shown points (the drawn prefix,
  plus the extra point when on), the fit without the extra point, the trial line's SSE, `SseAt` for any
  (c0, c1), and the theory; every value is undefined with a reason wherever it is undefined.
- `Fill` in chunks of any size and `Update` give the same values, the point being the progress unit. A
  model or view change computes nothing (*Domain* 4, 9).
- A LAB14 link round-trips through `LabLink.Format` and `LabLink.Parse` over `Lab14.Definition`; a bad
  link opens the defaults for what it got wrong and names those keys (ENG-42). No valid link can make
  the run or the theory throw or yield NaN (*Domain* 9).
- Live parameters hold by construction (ENG-02, ENG-03, ENG-12, ENG-13, ENG-15).
- Nothing is user-visible yet (Q-066). LAB01-LAB13's values do not change; `EngineVersion.Current`
  stays 1.

## Out of scope

- **Everything on the page** (Q-066): the island, the scatter and its drag handles, the SSE map, the
  residual plot, "Fit OLS", the constant-noise note (LAB14-5), the explanation (LAB14-6), playback
  (1x = 2.5 points/s), catalogue, menu, About.
- **Robust (HC) standard errors** (DEC-450). **The work warning display** and its measurement: Q-066.

### Requirements on Q-066

- **R1, work warning.** `Lab14.WorkWarningLevel` starts at 1 000 points, the largest `n`; Q-066
  measures an `n` flick 3 -> 1 000 at `t = n`, a seed change at `n` 1 000 and a `yo` drag at `n`
  1 000 with the extra point on (two fits, df 999 each) at x6 (ENG-61) and lowers it only if they
  miss (Q-029's method). If the drag misses, the fallback is caching `q` per degrees of freedom in
  `Lab14Run` (it depends on `m - 2` only), not a lower level (tech-lead).
- **R2, fill plan.** A point costs 1 item (one uniform, one normal): `FillPolicy` plans with 1 item
  per progress unit. A model or view change never refills.
- **R3, scatter and residuals from the accessors.** The scatter and the residual plot read `X`, `Y`
  for the points shown (at most 1 000 O(1) reads, no allocation) and the extra point from the
  parameters; every readout comes from the snapshot.
- **R4, SSE map from `SseAt`.** Each map cell is one `Fit.SseAt` call (a `double`), O(1), no
  allocation; the map never refolds a point. `Fit.Sxx` with `Fit.Sse`, the means and the fit give
  the map's exact quadratic (its contour ellipses) without a grid.
- **R5, Fit OLS.** The page's "Fit OLS" reads `Fit.Intercept` and `Fit.Slope`; when either is
  undefined the action is unavailable; Q-066 decides what happens when the fit lies outside the
  trial sliders' ranges.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the library's public surface and the LAB14 link
format. Q-003's argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`; an undefined value is an `Estimate.Undefined`, never `NaN`.

| Type | Shape |
|---|---|
| `Lab14` (static) | `const string Id = "lab14"`; `const string Slug = "linear-regression-and-least-squares"`; `const string XStreamName = "x"`; `const string NoiseStreamName = "eps"` (not the URL key's name); `const string ProgressUnit = "point"`; `const int WorkWarningLevel = 1_000`; `const double SignificanceLevel = 0.05`; `const double ConfidenceLevel = 0.95`; `const double DesignHalfWidth = 3`; `static LabDefinition Definition`; ids (each its URL key, as `Lab09`'s) `InterceptId`, `SlopeId`, `NoiseId = "noise"`, `HeteroskedasticityId`, `PointsId`, `TrialInterceptId`, `TrialSlopeId`, `ExtraId`, `ExtraXId`, `ExtraYId`, `SquaresId`, `ReverseId`; choice indexes `Off = 0`, `On = 1` |
| `Lab14Parameters` (`sealed record`) | `Intercept` (b0), `Slope` (b1), `Noise` (s), `Heteroskedasticity` (h), `Points` (n), `TrialIntercept` (c0), `TrialSlope` (c1), `bool HasExtra`, `ExtraX` (x_o), `ExtraY` (y_o), `bool ShowSquares`, `bool ShowReverse`; `static From(ParameterValues)` as `Lab13Parameters.From`: every value carried, `xo`/`yo` with the extra point off not range-checked but finite, read by the engine only when `HasExtra` (tech-lead); `ParameterValues ToValues()` writes them back |
| `Lab14Theory` (`sealed record`) | the model values; `NoiseVariance` (`s² (1 + 3h + 3h²)`, the mean of `s²(1 + h|x|)²` over the design); `ResidualStandardError` (its root); `Estimate RSquared` (`3 b1² / (3 b1² + NoiseVariance)`, `NoSpread` when that computed denominator is 0); `Estimate Correlation` (`sign(b1) sqrt(RSquared)`); `double LineAt(double x)`; `(double Lower, double Upper) YRange`; `static For(Lab14Parameters)` (validates) and internal `Of` |
| `Lab14Fit` (`sealed class`) | `int Count`; `double Sxx` (the shown points' centred x sum of squares, 0 at `Count <= 1`); `Estimate XMean`, `YMean`, `Intercept`, `Slope`, `InterceptStandardError`, `SlopeStandardError`, `InterceptLower`, `InterceptUpper`, `SlopeLower`, `SlopeUpper`, `SlopeT`, `SlopePValue`; `bool? SlopeSignificant`; `Estimate ResidualStandardError`, `Sse`, `RSquared`, `Correlation`, `ReverseSlope`, `SlopeProduct`; `double SseAt(double intercept, double slope)` (*Domain* 7; non-allocating; `InvalidOperationException` at `Count = 0`, `ArgumentOutOfRangeException` for a non-finite argument, as `Lab09Theory.SmlMeanAt`) |
| `Lab14Run` (`sealed class`, mutable, single owner) | constructor `(Lab14Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= n); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Points`; `double DesignUniform(int point)`; `double Shock(int point)`; `double X(int point)`; `double Y(int point)`; `Snapshot`; `Provisional`; internal `ItemsComputed` |
| `Lab14Snapshot` (`sealed class`) | `Progress`; `Prefix`; `IsProvisional`; `Points`; `Lab14Fit Fit` (the shown points); `Lab14Fit? FitWithoutExtra` (null when the extra point is off); `Estimate? ExtraLeverage` (*Domain* 8; null when the extra point is off, as `FitWithoutExtra`); `Estimate TrialSse` (`Fit.SseAt(c0, c1)`; `NeedsAtLeastObservations(1)` at `m = 0`); `Lab14Theory Theory` |
| `Lab14Sums` (internal `readonly record struct`) | `K` plus 9 named doubles: `XBar`, `EBar`, `ABar`, `Sxx`, `Sxe`, `Sxa`, `See`, `Sea`, `Saa` - the aggregates at one prefix |
| `Lab14Run.Assemble` (internal static) | `Lab14Snapshot Assemble(int progress, Lab14Parameters parameters, in Lab14Sums sums)`: the one pure readout computation `Snapshot` and `Provisional` call (the test seam, as `Lab09Run.Assemble`) |

Points are 0-based in code; progress `k` is the number of drawn points shown, `0..n`. **Accessors** as
`Lab09Run`'s, per point `0..n-1`: O(1), no allocation; `Y` is the model transform (*Domain* 2) of
the stored draws. **Progress contract** as `Lab09Run` (Q-030), a point costing 1 item. A snapshot is
O(1) in k apart from one `StudentT.Cdf` and one `StudentT.InverseCdf` per fit; each is O(df) per
evaluation and `InverseCdf` iterates (up to 60 Newton steps), so with the extra point on a snapshot at
df 999 is not cheap - R1 measures it.

### LAB14 definition

Title "Linear regression and least squares", path `/labs/linear-regression-and-least-squares`
(DEC-448). Progress unit `point`; the size parameter is `n`. Parameters in this order (doc 04):

Ids, keys, kinds, ranges, defaults and *Applies when* are doc 04's LAB14 *Parameters* and *URL keys*
tables (each id is its key; `xo`, `yo` apply when `extra` is on, `AppliesWhen(ExtraId, [On])`).
Classes: `b0`, `b1`, `noise`, `h`, `extra`, `xo`, `yo` Model; `n` Size; `c0`, `c1`, `squares`,
`reverse` View.

No constraint; no product limit. `v`, `s` (seed), `t` follow DEC-29; `t` is in `0..n`. The noise key
is **`noise`**, never `s`, the seed key (`LabLink.SeedKey`), which `LabLink` would read as the seed and
silently drop the parameter (Q-062 b795f0b2). Default seed `3f9a01c2` (DEC-21). "Reset to defaults" is `Definition.Defaults()` with seed and progress kept.

**Presets**: doc 04's four (`clean`, `noisy`, `fan`, `flat`); each sets `b1`, `noise` and `h` and keeps
everything else, the seed and progress.

**Try this** (doc 04: `Values` holds every parameter id, view ids included - *Sets*' values, the defaults otherwise;
the seed kept; progress *End*), in doc 04's order and values: `try-fit`, `try-leverage`,
`try-no-leverage`, `try-fan`, `try-few`, `try-two-lines`, `try-no-slope`.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB14 generation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB14 generation

1. **Base draws.** Two stream names, one generator each: `new Xoshiro256StarStar(StreamKey.Item(
   StreamKey.Base(seed, Lab14.Id, Lab14.XStreamName), 0))` and the same with `NoiseStreamName`. Point
   `i` (0-based) takes the `(i + 1)`th `NextUniform()` of the first, `U_i` (ENG-32), and the `(i + 1)`th
   `NextNormal()` of the second, `eps_i` (ENG-33). No parameter, not `n` and not the extra point,
   enters the draws: prefix-stable in `n` (ENG-13); the extra point draws nothing. The stream names
   are part of engine v1's realisation: a change bumps `v` (ENG-44).
2. **Transform.** `x_i = -3 + 6 U_i` (`DesignHalfWidth`); `a_i = |x_i| eps_i`; `y_i = b0 + b1 x_i +
   s (eps_i + h a_i)`, which is doc 04's `s (1 + h|x_i|) eps_i`. No value is clipped.
3. **Per-prefix aggregates.** For each prefix `k` (1..n), folded in point order by a trivariate
   Welford update over `(x, eps, a)` (as `Lab09Run`'s bivariate one): the three means and the six
   co-moments `Sxx, Sxe, Sxa, See, Sea, Saa`, stored per point (9 doubles, `Lab14Sums`, shaped as
   `Lab09Sums`), so a prefix read is O(1) and an `n` change keeps them.
4. **Drawn-prefix moments** at `k` (closed transforms, so a model change is O(1)); with `Snx = Sxe +
   h Sxa` and `Snn = See + 2h Sea + h² Saa`: `XMean = XBar`; `YMean = b0 + b1 XBar + s (EBar + h
   ABar)`; `Sxy = b1 Sxx + s Snx`; with `Sxx > 0`, `Sse = s² (Snn - Snx² / Sxx)`, floored at 0 (the noise
   part only, no cancellation at small s, as Q-030's SSR), and `Syy = Sse + Sxy² / Sxx`; with `Sxx =
   0` (k <= 1, or the `Assemble` seam; `Snx` and `Sxy` are then 0), `Syy = s² Snn` and no `Sse`.
5. **The extra point**, never in the run (`extra`, `xo`, `yo` are Model class, ENG-10, ENG-12): merged
   at snapshot time into the prefix's transformed centred sums. With `extra` on, the shown sample is the drawn prefix plus `(x_o, y_o)` at
   every progress (DEC-450; `Count = k + 1`, B3 of Q-062's round 2). Merged by Chan's update: `m = k +
   1`, `dx = x_o - XMean`, `dy = y_o - YMean`; `XMean' = XMean + dx / m`, `YMean' = YMean + dy / m`;
   `Sxx' = Sxx + dx² k / m`; `Sxy' = Sxy + dx dy k / m`; and, when the prefix fit is defined (`k >= 2`,
   `Sxx > 0`), `Sse' = Sse + e² / (1 + 1/k + dx² / Sxx)` with `e = y_o - (Intercept + Slope x_o)` of
   the prefix fit (the deleted-residual identity, no cancellation); otherwise `Sse' = 0` when `m <= 2`
   and `Syy' - Sxy'² / Sxx'` floored at 0 else; `Syy' = Sse' + Sxy'² / Sxx'` when `Sxx' > 0`, else
   `Syy + dy² k / m`. At `k = 0` the shown sample is the extra point alone (`m = 1`, its own values),
   so every fit value is `NeedsAtLeastObservations(2)`; at `k = 1` (`m = 2`) `Intercept` and `Slope`
   are defined, the standard errors, intervals, t and p not; `FitWithoutExtra` (the unmerged prefix
   sums) stays undefined until `k = 2` (product-owner).
6. **Fit readouts** (`Lab14Fit`, over `Count = m` points and the moments of 4 or 5): `Slope = Sxy /
   Sxx`; `Intercept = YMean - Slope XMean`; `ResidualStandardError = sqrt(Sse / (m - 2))`;
   `SlopeStandardError = s_e / sqrt(Sxx)`; `InterceptStandardError = s_e sqrt(1/m + XMean² / Sxx)`;
   `SlopeT = Slope / SlopeStandardError`; `SlopePValue = 2 StudentT.Cdf(-|t|, m - 2)` (the small side
   directly, as Q-030); `SlopeSignificant = SlopePValue < SignificanceLevel`, null when undefined; the
   intervals `estimate -+ q se` with `q = StudentT.InverseCdf((1 + ConfidenceLevel) / 2, m - 2)`;
   `RSquared = 1 - Sse / Syy`; `Correlation = Sxy / (sqrt(Sxx) sqrt(Syy))` (the product can underflow); `ReverseSlope = Sxy / Syy` (the
   slope of x on y, dx/dy); `SlopeProduct = Slope ReverseSlope` (equals `Correlation²`, LAB14-3); `Correlation` clamped to
   [-1, 1] and `SlopeProduct` to [0, 1], as `Lab13Run`'s r (one ulp past 1 at m = 2, main agent).
7. **Trial SSE** (`SseAt`, LAB14-1): with `Sxx > 0`, `Sse + (c1 - Slope)² Sxx + m (YMean - c0 - c1
   XMean)²` (tech-lead's centred form regrouped about the fit: `Sse` keeps item 4's precision and
   `SseAt >= Sse` term by term); `Fit.Sse` is the same arithmetic at the fit. With `Sxx = 0`, `Syy +
   m (YMean - c0 - c1 XMean)²`. Defined for `m >= 1` (a `double`; `m = 0` throws, so `TrialSse` is
   `NeedsAtLeastObservations(1)` there). Any finite `(c0, c1)`, not only the sliders' ranges; a
   non-finite one throws. LAB14-1 is compared at absolute `1e-12 max(Syy, 1)`:
   at s = 0 SSE is 0 plus rounding, so a relative check fails (tech-lead).
8. **Leverage** (`ExtraLeverage`, LAB14-4): `1/m + (x_o - XMean')² / Sxx'` over the shown sample
   (`m` counts the extra point, B3).
9. **Undefined**, tested on the computed value, never on a parameter, in this order of precedence:
   `m = 0` - `XMean`, `YMean` `NeedsAtLeastObservations(1)`; `m < 2` - every other `Lab14Fit`
   `Estimate` (`Sse` included) and `ExtraLeverage` `NeedsAtLeastObservations(2)` (`SseAt`/`TrialSse`
   follow item 7); `m <= 2` - the standard errors, intervals, `ResidualStandardError`,
   `SlopeT`, `SlopePValue` `NeedsAtLeastObservations(3)`; `Sxx = 0` - `Slope`, `Intercept` and every
   value after them in item 6, `Sse` and `ExtraLeverage` `NoSpread` (`SseAt` stays defined, item 7);
   at `m = 2` with `Sxx > 0`, `Sse` is 0;
   `Syy = 0` - `RSquared`, `Correlation`, `ReverseSlope`, `SlopeProduct` `NoSpread`;
   `SlopeStandardError = 0` - `SlopeT`, `SlopePValue` `NoSpread` (intervals stay defined, of zero
   width). The theory's `RSquared` and `Correlation` are `NoSpread` when the computed `3 b1² +
   NoiseVariance` is 0 (as `Lab09Theory`; `b1 = 0` with `s = 5e-324` underflows there, tech-lead).
10. **Theory** (`Lab14Theory`): as *Contracts*; `YRange` = the min and max of `LineAt(-3)`, `LineAt(3)`, widened by `q sqrt(
    NoiseVarianceMax)` with `NoiseVarianceMax = s² (1 + 3h)²` (the widest noise in the design) and `q
    = -Normal.InverseCdf(0.001)` (ENG-52, as `Lab09Theory`), from the model values only; the extra
    point and the trial line do not enter it (the page's axes, Q-066). `For(parameters)` equals a
    snapshot's `Theory` member by member.
11. **Updates** through `Retarget`, as `Lab09Run` (Q-030 *Domain* 7): model or view - nothing; seed -
    both generators reseeded, `_valid` 0; `n` grown - nothing; `n` shrunk - `Ready = min(Ready, n)`.
    After any sequence of updates the run gives the same values as a new run with the final inputs.

**Storage:** two `double[]` draw buffers (`U`, `eps`) and nine aggregate arrays, each growing to the
largest `n` used and never shrinking - at most 1 000 x 11 x 8 B, 88 KB, within ENG-65.

## Acceptance

Tolerances as Q-030: doubles at relative 1e-12 or absolute 1e-12 near zero; `SlopeSignificant`
compared only away from the 5 % edge. The transform tests compare against a direct two-pass OLS in the
test over `X`/`Y` (plus the extra point), its SSE the sum of squared residuals, at s >= 0.3; small and
zero s by the exact identities.

- **Golden values**, seed `3f9a01c2`, at the defaults (n 50) and at `try-leverage`'s values: `DesignUniform`,
  `Shock`, `X`, `Y` at points 0, 1, n/2, n - 1; every snapshot value at progress 0, 1, 2, 3, n/2, n.
- **Statistical tests** (3.8; one `Unfilled` run `Update`d per seed, as `Lab09RunTests`): defaults
  over seeds 0..399: mean `Intercept` and `Slope` within 4 SE of 1 and 0.8, the mean reported
  `SlopeStandardError` within 15 % of the spread of `Slope` (LAB14-2); defaults over seeds 0..1 999:
  each 95 % interval covers its true value in 95 % +- 3 % of seeds (LAB14-2, the control); at
  `try-fan`'s values (h 2, n 50) over seeds 0..1 999 the 95 % t-interval for `b1` covers it in less
  than 92 % of seeds - the sandwich variance gives about 88 % (SE about 0.7 %), so the threshold is
  about 5 SE away; the derivation (Var x 3, E sigma² 19 s², E x² sigma² 94.8 s², variance ratio 1.66)
  goes in the test comment (tech-lead).
- **Test sizes** (08): every test under a second except the two 2 000-seed coverage tests (n 50,
  about 100 000 normals each); sequence, chunk and retarget tests at `n <= 100`.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

Lab14TheoryTests
- NoiseVariance_IsSSquaredTimesOnePlusThreeHPlusThreeHSquared
- RSquared_IsThreeSlopeSquaredOverThatPlusNoiseVariance
- RSquaredAndCorrelation_ZeroSlopeAndZeroNoise_AreUndefinedNoSpread
- RSquaredAndCorrelation_UnderflowingDenominator_AreUndefinedNoSpread  ((b1 0, s 5e-324), (b1 1e-200, s 0))
- Correlation_HasTheSignOfTheSlope
- YRange_IsLineOverTheDesignWidenedByWidestNoiseQuantile
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory

LabDefinitionTests, PresetTests, LabLinkFormatTests, LabLinkParseTests (Links/), Lab14ParametersTests
- as LAB09's, for Lab14; LAB14 only:
- Lab14_PresetsAndTryThis_HaveTheDecidedIdsAndValues  (four presets, seven Try this; full Values)
- Lab14_ExtraPointKeys_ApplyOnlyWhenExtraIsOn
- Lab14_ParameterIds_AvoidLinkKeys  (no id or key equals `LabLink.VersionKey`, `SeedKey`, `ProgressKey`; no general guard in `LabDefinition`)
- Lab14_NoCuratedItem_IsAboveWorkWarningLevel
- ApplyTo_EveryLab14Preset_SetsSlopeNoiseAndHeteroskedasticityOnly
- Parse_Lab14ExtraPointKeysWithExtraOff_IgnoresThem
- Parse_Lab14OutOfRange_FallsBackAndNamesKey  (b1=4, n=2, extra=on, xo=7: names b1, n, xo)
- Parse_Lab14BadExtra_FallsBackAndNamesExtraOnly  (extra=maybe, xo=7)
- Lab14Parameters_ExtraOff_CarriesExtraPointValues

Lab14RunTests
- as `Lab09RunTests`' progress, fill, retarget, update, accessor and provisional tests (Periods -> Points; Update_ParameterRangeCorners_*: 2^7 model corners incl. extra x n 3, 1 000); LAB14 only:
- Snapshot_ZeroAndTinySlopeAndNoise_AreFiniteOrUndefined  (b1 {0, 1e-200} x s {0, 5e-324, 1e-160}; c0 +-10, c1 +-5)
- Snapshot_PValueAndIntervals_AtMaxPointsWithExtra_AreDefined  (n 1 000, extra on, df 999)
- Draws_AreTheLab14XAndNoiseStreamsInOrder
- X_IsMinusThreePlusSixU
- Y_IsTheModelTransformOfTheDraws
- Accessors_DoNotAllocate
- Snapshot_FitAndStandardErrors_EqualDirectOls
- Snapshot_Intervals_AreEstimatePlusMinusStudentTQuantileTimesSe
- Snapshot_SlopeTAndPValue_AreStudentTWithMMinusTwo
- Snapshot_SlopePValue_SmallP_ComputedFromTheSmallSide
- Snapshot_RSquared_EqualsOneMinusSseOverSst
- Snapshot_SlopeProduct_EqualsCorrelationSquared  (LAB14-3)
- Snapshot_ReverseSlope_EqualsDirectOlsOfXOnY
- SseAt_AtTheFit_EqualsSse  (LAB14-1; absolute 1e-12 max(Syy, 1))
- SseAt_AnyTrial_IsAtLeastSse  (LAB14-1; 1 000 random trials)
- SseAt_EqualsDirectSumOfSquaredTrialResiduals
- SseAt_NoSpreadInX_IsStillDefined
- SseAt_NonFiniteArgument_Throws
- SseAt_EmptySample_Throws
- SseAt_DoesNotAllocate
- Snapshot_TrialSseAtProgressZeroExtraOff_IsUndefined
- Fit_Sxx_EqualsDirectCentredSumOfSquares
- TrialSse_IsSseAtTheTrialLine
- Snapshot_ExtraPoint_EqualsFitOverPointsPlusExtra  (against a direct two-pass fit, relative 1e-12; k 0, 1, 2, 3, n)
- Snapshot_ExtraPoint_CountIncludesIt  (B3)
- Snapshot_ExtraPointAtProgressZero_IsTheOnlyShownPoint
- Snapshot_ExtraPointAtProgressOne_FitDefinedStandardErrorsUndefined
- Snapshot_ExtraPointBelowTwoDrawnPoints_FitWithoutExtraUndefined
- Snapshot_ExtraPoint_FitWithoutExtraIsThePrefixFit
- Snapshot_ExtraLeverage_IsOneOverMPlusSquaredDistanceOverSxx  (LAB14-4)
- Snapshot_ExtraOff_FitWithoutExtraAndExtraLeverageAreNull
- Snapshot_ZeroNoise_SseIsZeroAndSlopeTIsNoSpread
- Snapshot_ZeroNoiseAndZeroSlope_RSquaredCorrelationAndReverseAreNoSpread
- Snapshot_UnderMinimumCounts_UndefinedWithTheStatedReasons  (m 0, 1, 2)
- Snapshot_NoSpreadInX_BlocksTheFitWithNoSpread  (`Assemble`, `Sxx = 0`: `Sse` NoSpread, `SseAt` defined)
- Assemble_NegativeRoundedSse_IsFlooredAtZero
- Snapshot_SubnormalNoise_IsFiniteOrUndefined  (s 5e-324, 1e-160)
- Snapshot_ModelOrViewChange_ComputesNothing  (ItemsComputed unchanged)
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_TryLeverage_MatchesPinnedV1GoldenValues
- Snapshot_PooledInterceptAndSlopeWithinFourStandardErrors  (LAB14-2)
- Snapshot_ReportedSlopeStandardErrorMatchesSpreadOverSeeds  (LAB14-2)
- Snapshot_IntervalsCoverTrueValuesInNinetyFivePercentOfSeeds  (LAB14-2, h 0)
- Fit_Heteroskedastic_ClassicalIntervalsUndercover  (h 2, n 50, 2 000 seeds, coverage < 92 %)
```

LAB14-5 (the note) and LAB14-6 (the explanation) are Q-066's acceptance. LAB01-LAB13's tests keep
passing.

## Architecture docs at merge

- `quant/labs/lab14-linear-regression-and-least-squares.md` (new, LAB09's file shape): *Engine
  tests* - the golden runs, the regression statistics, the coverage test; *Current state* - engine
  only; registered in `Lumini.slnx` under `/docs/Architecture/quant/labs/`. `quant/README.md`: a
  LAB14 row.
- `01-Solution-Structure.md`, *Quant lab engine*: a *LAB14's generation* entry (two streams, the
  trivariate Welford aggregates, closed transforms so a model change computes nothing, the extra
  point merged by Chan's update and the deleted-residual identity); `Labs/Lab14LinearRegressionAndLeastSquares/`
  in the lab folder list.
- Product spec (a task): doc 04's LAB14 section gains (the noise key `noise` is already there, Q-062) the
  streams, the undefined order as decided here and LAB14-1's tolerance, absolute `1e-12 max(Syy, 1)`
  (tech-lead).

## Plan

Engine only, inside out, as Q-063: the LAB14 definition, parameters and theory first, the product
spec in parallel; then the run, fit, snapshot and goldens. No `*.Sdk`, no endpoint, no migration, no
deployment order, no new project (no `Lumini.slnx` change).

- **One-way doors**: the LAB14 link keys (task 1's link tests) and engine v1 LAB14 values (task 2's
  goldens).
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs` and the `Links/` tests in task 1 only;
  doc 04 in task 3 only. Nothing of LAB01-LAB13 changes.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 3 - Wave 2: 2.

- [x] 1. LAB14 definition and inputs: `Lab14` (constants, ids, choice indexes, definition, presets,
  Try this), `Lab14Parameters` (carried extra-point values, as `Lab13Parameters`) and `Lab14Theory`
  (*Domain* 9's theory reasons, 10). Tests: every `LabDefinitionTests`, `PresetTests`,
  `LabLinkFormatTests`, `LabLinkParseTests` and `Lab14ParametersTests` entry (with
  `Lab14Parameters_ExtraOff_CarriesExtraPointValues`), and `Lab14TheoryTests` except
  `For_EqualsSnapshotTheory`. **One-way door: the LAB14 link keys.** - Depends on: none
- [x] 2. LAB14 run and goldens: `Lab14Sums`, `Lab14Run` (with `Assemble`), `Lab14Fit` (with the
  non-allocating `SseAt` and `Sxx`), `Lab14Snapshot` (*Domain* 1-9, 11, *Accessors*, progress
  contract). Tests: every `Lab14RunTests` entry and `For_EqualsSnapshotTheory`. **One-way door: engine
  v1 LAB14 values.** - Depends on: 1
- [x] 3. Product spec: doc 04's LAB14 section gains the two streams and the draw order, the undefined
  reasons' order (*Domain* 9) and LAB14-1's tolerance, absolute `1e-12 max(Syy, 1)`, as *Architecture
  docs at merge*'s product-spec item. No tests (documentation). Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default).

## Open questions

Answered by the advisors (drafting 2026-10-29, review 2026-10-30); the details are in *Domain*:

- Noise key `noise`, ids are the URL keys - tech-lead and product-owner (`s` is the seed key).
- Two streams `x`, `eps` with `Lab14Sums` co-moments, closed transforms - tech-lead (LAB09 precedent).
- Extra point shown, fitted and draggable from progress 0 (*Domain* 5) - product-owner (Q-062 B2, B3).
- Extra point merged at snapshot time by Chan's update, `Sse'` by the deleted-residual identity - tech-lead.
- `SseAt` centred, a non-allocating `double`, defined with no spread in x; LAB14-1 at absolute `1e-12 max(Syy, 1)`; `Fit.Sxx` public for the page's exact contours - tech-lead (reviews of Q-065 and Q-066).
- Heteroskedastic test, coverage < 92 % at h 2 - tech-lead.
- The note quantifies nothing - product-owner (DEC-450).
- `YRange` from the data-generating process only - tech-lead and product-owner.
- Review 2026-10-30 (tech-lead, spec-reviewer): `Syy` at `Sxx = 0`, `Fit.Sse`'s states, the m = 0 reasons, `ExtraLeverage` null when off, `From` as `Lab13Parameters`, the theory's computed-denominator test, the snapshot cost and the `yo` drag measurement.
