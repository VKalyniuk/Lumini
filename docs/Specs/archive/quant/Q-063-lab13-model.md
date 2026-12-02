# Q-063 - LAB13 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/quant/labs/lab13-joint-distributions-covariance-and-correlation.md (new)

Tier 2, as Q-039: a public URL format (the LAB13 link keys, ENG-40) and engine-versioned values
(ENG-44), one-way doors once a link has been shared (tech-lead).

The first spec of the LAB13 pair (Q-062 *Set plan*, DEC-456): **Q-063** (this spec, branch
`spec/Q-063-lab13-model`) is LAB13's model, computation and link, no UI; **Q-064** (branch
`spec/Q-064-lab13-page`) is the page. Both are cut from `spec/Q-062-new-labs-scope` and are reviewed
only after Q-062 merges; this spec's code starts after Q-064 passed review (DEC-236). Decision numbers
DEC-461..475; an unused number stays unused.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB12. Nothing of doc 04's *LAB13 - Joint Distributions,
Covariance and Correlation* (Q-062's copy file, block LAB13) exists: no definition, no bivariate
families, no sample covariance matrix or Cholesky factor, no conditional slice. LAB09's OLS
(`Lab09Run`'s prefix sums over CAPM shocks) is not reusable: its statistics are linear folds of one
model, and LAB13's slice and families are not (tech-lead).

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab13JointDistributions/` (namespace `.Labs`): `Lab13.cs`,
  `Lab13Parameters.cs`, `Lab13Family.cs`, `Lab13Theory.cs`, `Lab13Run.cs`, `Lab13Snapshot.cs`; no new
  project or package; nothing shared with another lab, `Lab09*` untouched (tech-lead). The engine root
  gains one undefined reason, `SingularCovariance`, a `sealed record` at the end of `UndefinedReason.cs`
  (as `NonFiniteGridPrice`).
- Every value in *Contracts* and *Domain* holds within Q-003's tolerances; an undefined value carries a
  reason, never NaN. Every value depends only on the parameters, the seed and the prefix.
- `Lab13Run` follows `Lab09Run`'s run member pattern with the point as its work item and progress.
- A LAB13 link round-trips through `LabLink.Format` and `LabLink.Parse`; a bad link opens the defaults
  for what it got wrong and names those keys (ENG-42); no valid link makes the run throw or yield NaN.
- LAB13-1, LAB13-2, LAB13-3 and LAB13-4's engine half hold. Nothing is user-visible yet (Q-064);
  LAB01-LAB12's values and `EngineVersion.Current` (1) do not change.

## Out of scope

- **Everything on the page** (Q-064): stage, panel, readouts, copy, catalogue, LAB13-5, LAB13-6, the
  rho control's disabled note (LAB13-4's page half).
- **Copulas, a 3 x 3 correlation matrix, positive semidefiniteness as a control** (DEC-451): Theory only.
- **Sharing the families or the sample matrix with LAB14**: if Q-065 needs them, it moves them to the
  engine root as their second user (tech-lead).

### Requirements on Q-064

- **R1, work level.** `Lab13.WorkWarningLevel` starts at 5 000, the maximum, so no warning (as Q-039
  R1); Q-064 measures `Provisional` plus packing during a rho drag at n 500 and 5 000 (x6, 3 repeats)
  against ENG-61 and lowers it if needed.
- **R2, fill plan.** A point is one work item: `ItemsPerUnit` 1, 25 points/s at 1x. A model or view
  change refills nothing: every value is read from the stored variates (*Domain* 2).
- **R3, all points count.** Every readout and histogram comes from the snapshot over all ready points
  (ENG-41); the page may draw a stable first-by-index subset (ENG-64).
- **R4, axes.** The scatter's range is `Lab13.AxisRange` (4.5) standardised units per side, times
  sigma; Q-064 holds it during a model drag (DEC-218) and counts points outside (tech-lead).
- **R5, densities.** The slice and marginal densities are count / (k x bin width), `Below`/`Above`
  in k (ENG-51); Q-064 checks the bin counts at n 500 and 5 000, rho 0.6 and 0.99, and may change them
  (goldens regenerated, the change recorded) (tech-lead).

## Contracts

No `*.Sdk` and no endpoint: the contract is the library's public surface and the LAB13 link format.
Q-003's argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`; an undefined value is an `Estimate.Undefined`, never `NaN`.

| Type | Shape |
|---|---|
| `Lab13` (static) | `const string Id = "lab13"`; `const string Slug = "joint-distributions-covariance-and-correlation"`; `const string PointStreamName = "point"`; `const string ProgressUnit = "point"`; `const int WorkWarningLevel = 5_000`; `const int StudentDegrees = 3`; `const double MixtureWeight = 0.05`, `ParabolaNoise = 0.5`, `SliceHalfWidth = 0.25`, `AxisRange = 4.5`; `const int MarginalBinCount = 36`, `SliceBinCount = 24`; `const double SingularThreshold = 1e-12`; `static LabDefinition Definition`; ids `FamilyId`, `CorrelationId`, `ScaleXId`, `ScaleYId`, `PointsId`, `SliceCentreId`, `IndependentId`, `EllipseId`; choice indexes `Normal = 0`, `StudentT = 1`, `Mixture = 2`, `Parabola = 3`, `IndependentOff = 0`, `IndependentOn = 1`, `EllipseOn = 0`, `EllipseOff = 1` |
| `Lab13Family` (enum) | `Normal`, `StudentT`, `Mixture`, `Parabola` |
| `Lab13Parameters` (`sealed record`) | `Family`, `Correlation` (rho), `ScaleX` (sigma_x), `ScaleY` (sigma_y), `Points` (n), `SliceCentre` (x0), `bool ShowsIndependent` (z), `bool ShowsEllipses`; `bool IndependentView` (`ShowsIndependent` and `Family` normal); `static From(ParameterValues)` with `Lab02Parameters.From`'s rules: every value carried, a non-applying one unchecked but representable (DEC-29); `ParameterValues ToValues()` |
| `Lab13Theory` (`sealed record`) | `Correlation` (rho; 0 for the parabola, and *Domain* 6 uses it); `Covariance` (`Correlation` sigma_x sigma_y); `VarianceX`, `VarianceY`; `Sigma11`, `Sigma12`, `Sigma22`; `L11`, `L21`, `L22` (*Domain* 6); `MixtureDistance` (d; 0 for other families); `bool HasSliceTheory` (normal family only); `double? SliceMean`, `SliceStandardDeviation` (*Domain* 7; null when `HasSliceTheory` is false); `static For(Lab13Parameters)` (validates) and internal `Of` |
| `Lab13Run` (`sealed class`, mutable, single owner) | constructor `(Lab13Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= n); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Snapshot(int progress)`; `Provisional(int progress)`; O(1) accessors `double X(int point)`, `Y(int point)`, `IndependentX(int point)`, `IndependentY(int point)`, `bool InSlice(int point)`; internal `ItemsComputed` |
| `Lab13Snapshot` (`sealed class`) | `Progress`; `Prefix` (k); `IsProvisional`; `Estimate Covariance`, `Correlation`, `VarianceX`, `VarianceY`; `Estimate SampleL11`, `SampleL21`, `SampleL22`; `int SliceCount`; `Estimate SliceMean`, `SliceStandardDeviation`; `ContinuousHistogram MarginalX`, `MarginalY` (of the shown points), `SliceHistogram` (Y of the slice); `Lab13Theory Theory` |

**Accessors.** `X`, `Y`, `IndependentX`, `IndependentY` and `InSlice` throw
`ArgumentOutOfRangeException` outside `0..n-1` and `InvalidOperationException` at or above `Ready`
(as `Lab09Run.CheckPeriod`); O(1), no allocation. `IndependentX(i) = sigma_x Z1_i`, `IndependentY(i) =
sigma_y Z2_i` for every family. `InSlice(i)` is `|S_i - x0| <= SliceHalfWidth` (*Domain* 7).

**Work contract** - `Lab09Run`'s (`Ready = min(n, valid)`, `Fill`, `Retarget`, `Unfilled`, `Update`,
chunking, the constructor, `Snapshot`/`Provisional` and their exceptions), the work item the point; a
snapshot is O(k), depends only on the parameters, the seed and the prefix, and is fresh.

### LAB13 definition

Title "Joint distributions, covariance and correlation", path
`/labs/joint-distributions-covariance-and-correlation` (DEC-448). Size parameter `n`, progress unit
point. Parameters in this order, so the link writes Q-062's key order (tech-lead):

| Id | Key | Kind | Class | Range / choices | Default | Applies when |
|---|---|---|---|---|---|---|
| `family` | `family` | Choice | Model | `normal`, `student-t`, `mixture`, `parabola` | `normal` | always |
| `rho` | `rho` | Real | Model | -0.99 .. 0.99 | 0.6 | `family` in {0, 1, 2} |
| `sx` | `sx` | Real | Model | 0.5 .. 2 | 1 | always |
| `sy` | `sy` | Real | Model | 0.5 .. 2 | 1 | always |
| `n` | `n` | Integer | Size | 2 .. 5 000 | 500 | always |
| `x0` | `x0` | Real | View | -2.5 .. 2.5 | 1 | always |
| `z` | `z` | Choice (`off`, `on`) | View | | `off` | `family` = 0 |
| `ellipse` | `ellipse` | Choice (`on`, `off`) | View | | `on` | `family` = 0 |

- `family` has no `AppliesWhen`, so it is the gate (`LabLink.cs`, the applies check); `z` and
  `ellipse` follow LAB02's `band` and LAB01's family-gated `y` (tech-lead). No constraint, no product
  limit. `v` and `s` follow DEC-29; `t` is the progress. Default seed `3f9a01c2` (DEC-21).
- **Presets** (each sets `family` and `rho`, keeps the rest, the seed and progress): `independent`
  (normal, 0), `strong-positive` (normal, 0.8), `negative` (normal, -0.6), `heavy-tails`
  (student-t, 0.6).
- **Try this** (each sets the listed values, the defaults otherwise, keeps the seed,
  `ProgressDirective.End`), in this order: `try-scale` (sx 2), `try-same-r` (family mixture),
  `try-zero-not-independent` (family parabola; `rho` stays its default, unapplied), `try-small-sample`
  (rho 0, n 20), `try-condition` (rho 0.8, x0 2), `try-cholesky` (z on), `try-near-singular`
  (rho 0.99). What each shows is Q-064's copy.
- "Reset to defaults" is `Definition.Defaults()` with the seed kept.

## Domain

No aggregate, persistence or migration. The normative content is engine v1's LAB13 computation, added
without changing any existing value, so `EngineVersion.Current` stays 1.

### Engine v1, LAB13 computation

1. **Draws** (tech-lead): point `i` (0-based) uses `new Xoshiro256StarStar(StreamKey.Item(
   StreamKey.Base(seed, Lab13.Id, Lab13.PointStreamName), (ulong)i))` and draws, in this order, `Z1`,
   `Z2`, `G1`, `G2`, `G3` by `NextNormal()` and `M` by `NextUniform()` - six per point whatever the
   family, so a family or rho change moves the same points (UX-13) and the cloud is prefix-stable in n
   (ENG-13).
2. **Storage**: `Fill` stores four doubles per point, `Z1`, `Z2`, `W = G1^2 + G2^2 + G3^2` and `M`, in
   buffers grown in `Fill` by `Lab09Run.GrowBuffers`'s rule and never shrunk (5 000 x 4 x 8 B = 160 KB,
   ENG-65). Nothing a parameter touches is stored: a model or view change computes nothing in
   `Retarget` or `Fill`.
3. **Families** - the standardised pair `(U, V)`, mean 0, variance 1, theory correlation rho:
   - normal: `U = Z1`, `V = rho Z1 + sqrt(1 - rho^2) Z2`;
   - Student t: the normal pair times `sqrt((StudentDegrees - 2) / W) = sqrt(1 / W)`
     (`E[1/W] = 1` for chi-squared 3); `W > 0` always, as `NextNormal` never returns 0
     (`Uniform.FromBits` never gives 0.5);
   - mixture (unit-spread cluster, product-owner: doc 04's independent normal pair at rho 0): with
     `p = MixtureWeight`, `B = p (1 - p)`, `d^2 = |rho| / (B (1 - |rho|))` and `s = sign(rho)` (+1 at
     0): the raw pair is `(Z1, Z2)` when `M >= p`, else `(d + Z1, s d + Z2)`; `U = (U' - p d) /
     sqrt(1 + B d^2)`, `V = (V' - p s d) / sqrt(1 + B d^2)`, so the theory correlation is rho exactly
     and at rho 0 the pair is the normal family's;
   - parabola: `U = Z1`, `V = (Z1^2 - 1 + tau Z2) / sqrt(2 + tau^2)`, `tau = ParabolaNoise`; theory
     correlation 0, rho does not apply.

   `X = sigma_x U`, `Y = sigma_y V`. The standardised cluster centre `(1 - p) d / sqrt(1 + B d^2)` is
   at most `sqrt((1 - p) / p)` (about 4.36; 3.38 at rho 0.6), a centre inside `AxisRange`; points
   beyond it are counted, not drawn.
4. **Fold per snapshot** (tech-lead, as `Lab07Run.Assemble`): `Assemble(progress, k)` walks points `0..k-1` once, O(k),
   computing `(U_i, V_i)` and folding Welford sums in `(U, V)`, the slice and the histograms; no prefix
   aggregates (the slice and the page's packing are O(k) anyway).
5. **Sample moments** in standardised units, then scaled (ENG-50, divisor `k - 1`): `VarianceX =
   sigma_x^2 s_UU`, `VarianceY = sigma_y^2 s_VV`, `Covariance = sigma_x sigma_y s_UV`, `Correlation =
   s_UV / sqrt(s_UU s_VV)`, so r is bit-identical under a change of sigma (LAB13-2). At `k < 2` each is
   undefined with `NeedsAtLeastObservations(2)`; with `s_UU` or `s_VV` exactly 0, `Correlation` is
   undefined with `NoSpread` (as `Lab09Run`); a defined `Correlation` is clamped to [-1, 1] (k = 2
   rounding).
6. **Cholesky**: theory `L11 = sigma_x`, `L21 = rho sigma_y`, `L22 = sigma_y sqrt(1 - rho^2)` with rho
   `Theory.Correlation`; sample `L11 = sqrt(S11)`, `L21 = S12 / L11`, `L22 = sqrt(det / S11)` with
   `det = S11 S22 - S12^2`, undefined with `SingularCovariance` when `det <= SingularThreshold x S11 S22`
   - so at `k = 2`, where rounding leaves `det` near 1e-16 relative, and at zero spread (doc 04: a
   sample Sigma not positive definite has a singular L). Precedence: `NeedsAtLeastObservations(2)`,
   then `SingularCovariance`.
7. **Slice**: the shown pair is `(Z1, Z2)` when `IndependentView`, else `(U, V)` (product-owner: the
   band, the slice and its histogram follow the points as shown); `S_i` its x - `Z1 = U` for the
   normal family, so only the y side changes with `z`. A point is in the
   slice when `|S_i - x0| <= SliceHalfWidth`. `SliceCount`; `SliceMean` and `SliceStandardDeviation` of
   `sigma_y` times the shown y, undefined with `NeedsAtLeastObservations(1)` and `(2)`. Theory, normal
   family only, at the band centre as doc 04 states it: mean `rho sigma_y x0` and SD `sigma_y sqrt(1 -
   rho^2)`, or `0` and `sigma_y` when `IndependentView`; for the other families `HasSliceTheory` is
   false and the page shows its note (LAB13-5). A flag, not an `UndefinedReason`: nothing is estimated.
8. **Histograms** (tech-lead: engine statistics, as `Lab07Run`'s spread): `MarginalX` and `MarginalY`
   are `ContinuousHistogram(-AxisRange sigma, AxisRange sigma, MarginalBinCount)` of the shown x and y;
   `SliceHistogram` is `ContinuousHistogram(-AxisRange sigma_y, AxisRange sigma_y, SliceBinCount)` of
   the slice's y. A fixed range in standardised units for every family, not ENG-52's quantiles (the
   families share no quantile; the axes use the same range; tech-lead); `Below`/`Above` feed the page's
   outside counters.
9. **Updates** through `Retarget`:

   | Change | What it does |
   |---|---|
   | `family`, `rho`, `sx`, `sy`, `x0`, `z`, `ellipse` | nothing; `Ready` unchanged |
   | seed | new base key, buffers' contents dropped; `Ready` 0 |
   | `n` grown | stored points kept; `Ready = min(valid, n)` |
   | `n` shrunk | stored points kept; `Ready = min(valid, n)` |

   After any sequence of updates the run gives the same values as a new run with the final inputs.

## Acceptance

Tolerances (tech-lead): doubles at relative 1e-12 or absolute 1e-12 near zero; LAB13-3 entrywise
`|(L L^T - Sigma)_ij| <= 1e-12 sqrt(Sigma_ii Sigma_jj)` at rho in {-0.99, 0, 0.6, 0.99}, theory and
sample; goldens from this implementation at 1e-12.

- **Statistical tests** (ENG 3.8): per family at the defaults, seeds 0..199 in one `Lazy` pool per family
  reusing one `Unfilled` run (as `Lab09RunTests`' `Pool`): the mean sample r within 4 standard errors
  (SD over seeds / sqrt(200)) of the theory r (LAB13-1); normal, mixture and parabola variances and
  covariance the same way (the pool pattern is copied, not Lab09's 400 seeds). Sample r's finite-n bias, measured once offline (seeds 0..1999, n 500, in 200-seed SEs): t -0.03,
  normal 0.49, parabola 0.24, mixture -1.33 (its cluster skews r); the deterministic pool passes the
  mixture at 2.15 SE. A family outside the window is a defect: the window is not widened, n not
  raised, no bias subtracted (tech-lead). **Exemption** (tech-lead): the Student t's variances and covariance get
  no seed-mean test - their fourth moment is infinite; they keep deterministic checks. The slice (normal
  only) is tested against the exact band moments: `SliceMean` against `rho m_b`, `SliceStandardDeviation^2`
  (unbiased) against `1 - rho^2 + rho^2 v_b`, with `m_b`, `v_b` the truncated-normal mean and variance
  of U on `[x0 - h, x0 + h]` from `Normal.Cdf` and a test-local phi - not the displayed band-centre theory.
- **Golden values**, seed `3f9a01c2`, defaults and each family: `X`, `Y` at points 0..4; every snapshot
  value at k 2, 20 and 500.
- **Test sizes** (08): every test under a second except each family's pool, measured and reported; runs
  at n <= 500 except the corner and range tests.

```
Kmg.Lumini.Quant.LabEngine.UnitTests
Lab13TheoryTests: Families_TheoryCorrelationIsRhoAndZeroForParabola, Covariance_IsRhoSigmaXSigmaY, Cholesky_LTimesLTransposeIsSigma (LAB13-3, four rho and the parabola), MixtureDistance_SolvesCorrelationRho, MixtureClusterCentre_IsInsideAxisRangeAtTheRhoCorners, Slice_IsBandCentreForNormalAndAbsentOtherwise, Slice_WithoutTheory_IsNull, Slice_ShowsIndependent_IsZeroMeanSigmaY, For_InvalidParameters_Throws, For_EqualsSnapshotTheory
Lab13RunTests: Points_UseTheLab13PointStreamItemIInTheStatedDrawOrder, Families_AreTheStatedTransformsOfTheStoredVariates, Mixture_AtRhoZero_EqualsNormalFamily, IndependentPair_IsSigmaTimesZ1AndZ2, Snapshot_IndependentOnWithOtherFamily_UsesTheCorrelatedPair, Snapshot_TwoPoints_CorrelationIsWithinMinusOneAndOne, Snapshot_ExtremeVariates_AreFiniteOrCountedOutside (seam), Mixture_StandardisedMeanAndVarianceAreZeroAndOne, Snapshot_ScaleChange_LeavesRBitIdenticalAndScalesCovariance (LAB13-2), Snapshot_SampleCholesky_LTimesLTransposeIsSampleSigma (LAB13-3), Snapshot_TwoPoints_SampleCholeskyIsSingular (several seeds), Snapshot_BelowTwoPoints_IsUndefinedWithReason, Snapshot_NoSpread_CorrelationNoSpreadAndLSingular (seam), Snapshot_Slice_IsPointsWithinHalfWidthOfX0, Snapshot_Slice_FollowsShownPair, Snapshot_SliceEmptyOrOnePoint_IsUndefinedWithReason, Snapshot_Histograms_AreShownPairAndSliceOverTheFixedRange, InSlice_MatchesSnapshotSliceCount, Snapshot_ModelOrViewChange_ComputesNoItem, Snapshot_EachCall_ReturnsFreshObjects, Snapshot_ProgressOutOfRangeOrBeyondReady_Throws, Provisional_AboveReady_TakesValuesAtReady, Fill_StopsAtTargetAndMaxItems_ReturnsReady, Fill_InChunksOfAnySize_EqualsUpdate, Fill_NegativeArguments_Throw, Constructor_LeavesRunComplete, Unfilled_ReadyIsZeroAndComputesNothing, Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged, Retarget_SeedChange_ResetsReadyToZero, Update_PointsGrownThenShrunk_RestoresIdenticalSnapshots (ENG-13), Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs (ENG-02, ENG-03), Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined, Accessors_OutsideN_ThrowArgumentOutOfRange, Accessors_AtOrAboveReady_ThrowInvalidOperation, Accessors_DoNotAllocate, Snapshot_Defaults_MatchesPinnedV1GoldenValues, Snapshot_EveryFamily_MatchesPinnedV1GoldenValues, Snapshot_PooledDefaults_SampleRWithinFourStandardErrorsOfTheory (LAB13-1, each family), Snapshot_PooledNormalMixtureAndParabola_MomentsWithinFourStandardErrors, Snapshot_PooledNormal_SliceMeanAndVarianceWithinFourStandardErrorsOfExactBandMoments
LabDefinitionTests: Defaults_Lab13_AreTheTableDefaults, Lab13_DefinitionInvariants_Hold, Lab13_SlugKeysClassesAndOrder_AreTheDecidedValues, Lab13_RhoAppliesExceptParabola (LAB13-4 engine half), Lab13_IndependentAndEllipseApplyToNormalOnly, Lab13_PresetsAndTryThis_HaveTheDecidedIdsAndValues, Lab13_HasNoProductLimit
PresetTests: ApplyTo_EveryLab13Preset_SetsFamilyAndRhoOnly, ApplyTo_EveryLab13PresetAndTryThis_FromAnyPresetState_IsValid
LabLinkFormatTests (Links/): Format_Lab13Defaults_IsVersionAndSeedOnly, Format_Lab13EveryKey_WritesThemInTableOrder, Format_Lab13Parabola_OmitsRhoZAndEllipse
LabLinkParseTests (Links/): Parse_Lab13FormattedLink_RoundTripsWithNoRejectedKey, Parse_Lab13OutOfRange_FallsBackAndNamesKey (rho=1, n=1, sx=3, family=cauchy, x0=3), Parse_Lab13NonApplyingKeys_AreIgnored (rho with parabola, z with mixture)
Lab13ParametersTests: From_Defaults_IsTheTypedDefaults, From_InvalidValues_Throws, From_NonApplyingValues_AreCarriedUnchecked, IndependentView_IsOnlyNormalWithZOn, ToValues_From_RoundTrips
```

`NoSpread` is reached through an internal seam taking stored variates (valid draws never give exactly
zero spread at `k >= 2`). LAB13-4's page half, LAB13-5 and LAB13-6 are Q-064's acceptance.
LAB01-LAB12's tests keep passing.

## Architecture docs at merge

- `quant/labs/lab13-joint-distributions-covariance-and-correlation.md` (new): *Engine* - the draws,
  the four stored values, the families and the mixture distance, fold per snapshot, the slice and
  histograms, the t exemption; *Current state*.
- `01-Solution-Structure.md`, *Quant lab engine*: `Labs/Lab13JointDistributions/` in the lab folder
  list; a *LAB13's generation* line; the undefined reason `SingularCovariance`.
- Product spec (a task): doc 04's LAB13 section gains the draw order, the mixture constants and
  formula, `SliceHalfWidth` and the histogram ranges; any range or default changed here is written
  there first (Q-062, *Contracts*).

## Plan

Engine only, inside out, as Q-039: the LAB13 definition, parameters, theory and the new undefined
reason first, the product spec in parallel; then the run, snapshot and goldens. No `*.Sdk`, no
endpoint, no migration, no deployment order, no new project (no `Lumini.slnx` change).

- **One-way doors**: the LAB13 link keys (task 1's link tests) and engine v1 LAB13 values (task 2's
  goldens).
- **Shared files.** `UndefinedReason.cs`, `LabDefinitionTests.cs`, `PresetTests.cs` and the `Links/`
  tests in task 1 only; doc 04 in task 3 only. Nothing of LAB01-LAB12 changes.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit. The bias check at more
  seeds (*Acceptance*) was a one-off run in task 2, its results in *Acceptance*, not a test.

## Tasks

Waves: Wave 1: 1, 3 - Wave 2: 2.

- [x] 1. LAB13 definition and inputs: `Lab13` (constants, ids, choice indexes, definition, presets, Try
  this), `Lab13Family`, `Lab13Parameters` (with `IndependentView`), `Lab13Theory` (*Domain* 3's d, 6,
  7's theory) and `UndefinedReason.SingularCovariance`. Tests: every `LabDefinitionTests`, `PresetTests`,
  `LabLinkFormatTests`, `LabLinkParseTests` and `Lab13ParametersTests` entry, and `Lab13TheoryTests`
  except `For_EqualsSnapshotTheory`. **One-way door: the LAB13 link keys.** - Depends on: none
- [x] 2. LAB13 run and goldens: `Lab13Run`, `Lab13Snapshot` (*Domain* 1-9, *Accessors*, *Work
  contract*) with the internal variates seam. Tests: every `Lab13RunTests` entry and
  `For_EqualsSnapshotTheory`. **One-way door: engine v1 LAB13 values.** - Depends on: 1
- [x] 3. Product spec: doc 04's LAB13 section gains the draw order and stream, the mixture constant
  and formula (unit-spread cluster, d from rho), `SliceHalfWidth`, the histogram ranges and bin counts,
  the reasons' order (*Domain* 5-6), as *Architecture docs at merge*'s product-spec item. No tests
  (documentation). Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default); the range touches only `Kmg.Lumini.Quant.LabEngine`, its tests and docs, so security-reviewer is not selected.

## Open questions

- Draws and stream? One stream `("lab13", "point")`, six draws per point in fixed order - decided by tech-lead.
- Storage? Z1, Z2, W, M per point - decided by tech-lead.
- Fold per snapshot or prefix sums? Per snapshot, O(k), as `Lab07Run` - decided by tech-lead.
- Family algebra and constants? As *Domain* 3 - decided by tech-lead.
- Mixture cluster spread? Unit spread (c = 1), so rho 0 is the independent normal pair as doc 04 states - decided by product-owner at review (tech-lead concurring; a tight 0.3 cluster contradicted doc 04).
- Non-applying values? Carried unchecked, as `Lab02Parameters` (DEC-29); `z` acts only through `IndependentView` - decided by tech-lead at review.
- Sample Cholesky and its reasons? `SingularCovariance` at 1 - r^2 <= 1e-12, also at zero spread; `Correlation` `NoSpread` and clamped - decided by tech-lead (clamp default-proposed).
- Absent slice theory? `null`, not a throw (a record's `ToString` reads every property) - default proposed by tech-lead.
- Slice theory vs test? Displayed at the band centre; tested against exact band mean and variance - decided by tech-lead.
- Statistical test size? 200 seeds per family, pooled; t variances exempt; parabola moments included; the mixture's measured 1.33 SE r bias accepted at implementation - decided by tech-lead.
- Tolerances? 1e-12, LAB13-3 scale-normalised entrywise - decided by tech-lead.
- Link and version? Order and `AppliesWhen` as the table; engine v1 unchanged - decided by tech-lead.
- Work level? 5 000, measured in Q-064 - default proposed by tech-lead (Q-039 R1).
- Histograms where? In the engine snapshot, both marginals of the shown pair - decided by tech-lead.
- Axis and histogram range? +-4.5 sigma for every family - default proposed by tech-lead.
- Bin counts? 36 and 24 (0.25 and 0.375 standardised units) - default proposed by tech-lead (near LAB03/05/07/08's 40 over +-4; bin-width rules bracket them for n 500..5 000); Q-064 checks them in the browser (R5).
- Slice follows the shown pair when z is on? Yes - default proposed by product-owner.
