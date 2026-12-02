# Q-068 - LAB15 model: Monte Carlo paths and the check

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md

Tier 2, as Q-034: it pins engine-versioned values (the Paths tab's generation: streams, the variance
scheme, the order of draws; ENG-44), a one-way door once a link with a seed is shared.

Set plan: Q-062, *Set plan* (DEC-456). The LAB15 definition, keys and the Paths tab's empty state
are **Q-067**'s (`spec/Q-067-lab15-model-pricer-and-smile`); members marked *(Q-067)* exist only
there until it merges. This spec's code starts after Q-070 (`spec/Q-070-lab15-page-paths`) passed
review and Q-067 merged (DEC-236), behind a start gate that re-checks every *(Q-067)* member.
Decisions: DEC-546..560.

## Problem

After Q-067, `Lab15Run` on the Paths tab has `Max` 0: nothing simulates the Heston model, so the Paths
tab of doc 05 LAB15 (Q-062's copy file) has no paths of S and v, no terminal distribution, no share of
variance paths reaching 0 and no Monte Carlo check against the semi-closed form (FIN-05, LAB15-3).

## Outcome

- `Labs/Lab15HestonAndStochasticVolatility/` gains `Lab15PathsRun.cs` and `Lab15PathsSnapshot.cs`;
  `Lab15` gains `PathsWorkWarningLevel`, `DrawnPathCount = 50`, `TerminalBinCount = 40` and
  `static int StepCount(double maturity, int stepsPerYear)`; `Lab15Run`'s Paths sub-run is
  `Lab15PathsRun` and `Lab15Snapshot` gains `Lab15PathsSnapshot? Paths`. No new project, package or
  undefined reason.
- Given parameters, seed and progress `k` (paths), the library returns the first `min(50, k)` paths
  of S and v, the share of paths whose variance reached 0, the histogram of ln S_T against the normal
  density of ln S_T with the ATM implied volatility at T, and the Monte Carlo call price at
  `CheckStrike` *(Q-067)* with its standard error, beside `Theory.CheckPrice` *(Q-067)*.
- LAB15-3 holds at the defaults (Feller holds, steps 252, or the steps *Domain* 8 sets). The tab
  meets ENG-02, ENG-03, ENG-12, ENG-13 and ENG-15 by construction (*Domain* 5). Nothing is
  user-visible yet (Q-070).
- LAB01-LAB14's and the Smile tab's values do not change; `EngineVersion.Current` stays 1.

## Out of scope

- **The page** (Q-070): charts, readouts, copy, the work level's measurement.
- **Exact or QE simulation** (Broadie–Kaya, Andersen): question T1 decides the scheme; the other is
  not offered as a choice.
- **Variance reduction** (control variates, antithetics) in the engine: none, so the standard error
  is the plain one LAB07 and LAB10 teach.

### Requirements on Q-070

- **R1, work in path-steps** (tech-lead, Q-070 1). An item is one path-step (as LAB10 Hedging's
  path-step work level, DEC-316): `ItemsPerUnit` = `StepCount`, `WorkTotal` = paths x `StepCount`,
  and `Lab15.PathsWorkWarningLevel` is in path-steps, starting at 20 000 x 1 512 (the maximum, so no
  warning). It is a work level (ENG-63), not a product limit: the maxima stay (tech-lead, T5). Q-070
  measures it at x6 by Q-029's method (a `paths` flick, a seed change, a model release at the end,
  `steps` at 252 and 504, T 1 and 3), records the worst-corner fill time and sets it.
- **R2, fill plan.** A `steps` change or a model parameter other than `kstar`, `s0` and `rate`
  re-simulates every path from path 0 (sliced by `FillPolicy` in path-steps); `kstar`, `s0` and
  `rate` re-simulate nothing (*Domain* 5). A continuous model drag previews the prefix Q-070's cap
  allows (DEC-317), which needs nothing beyond `Fill`.
- **R3, progress.** 1x = 100 paths/s (doc 05).
- **R4, drawn paths.** The page draws at most `DrawnPathCount` paths; every readout and the histogram
  are over all `k` paths (ENG-41).
- **R5, zero share while Feller holds.** The Methodology explains why paths reach 0 at the defaults
  although Feller holds (the discretisation; *Domain* 8 measures the share; the page quotes no percentage, DEC-586).

## Contracts

No `*.Sdk`, no endpoint. Q-003's argument rules hold.

| Member | Shape |
|---|---|
| `Lab15.StepCount(T, stepsPerYear)` | `Math.Max(1, (int)Math.Round(stepsPerYear * T, MidpointRounding.AwayFromZero))`; arguments validated before the `int` cast: `ArgumentOutOfRangeException` for T <= 0, non-finite T or stepsPerYear < 1 (as `Lab10.HedgeSteps`); at most 1 512 within the ranges |
| `Lab15PathsRun` (`sealed class`, mutable, single owner) | the run member pattern with the path as progress unit and the path-step as work item; `Max` = paths; `StepCount`; `TimeStep` (T / StepCount); `double Spot(int path, int step)`, `double Variance(int path, int step)` (`v⁺`), `bool ReachedZero(int path)`; internal `ItemsComputed` (path-steps), `PathsRefolded`, `Simulated` (*Domain* 5) |
| `Lab15PathsSnapshot` (`sealed class`) | `Progress`, `Prefix` (paths folded), `IsProvisional`; `int DrawnPathCount` (= `min(50, Prefix)`); `Estimate ZeroVarianceShare`; `Estimate CheckEstimate`, `CheckStandardError`, `CheckError` (`|estimate − CheckPrice|`), `CheckErrorInStandardErrors`; `double CheckPrice` (= `Theory.CheckPrice` *(Q-067)*); `ContinuousHistogram LogTerminal` (a copy); `Estimate LogTerminalDensityAt(double x)`; `(double Lower, double Upper) LogTerminalRange`; `Estimate ReferenceVolatility` |
| `Lab15Snapshot.Paths` | non-null on the Paths tab at every progress (an empty prefix at 0), null on Smile |
| `Lab15Run.PathsRun` | `Lab15PathsRun?`, a passthrough that never throws: null before the first Paths retarget, then the Paths sub-run, the same instance across Smile updates (as `Lab10Run.HedgeRun`; the page's adapter throws on null, as `Lab10RunComputation`; tech-lead, implement) |

**Accessors** throw `ArgumentOutOfRangeException` outside their ranges. The snapshot shares no array
out; the path values are read from the run (as `Lab08Run`): `Spot`, `Variance` and `ReachedZero` are
O(1), allocation-free, valid for `path < min(50, Ready)` and `0 <= step <= StepCount`.

## Domain

No aggregate, persistence or migration.

1. **Streams.** Path `i` (0-based) uses `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed,
   Lab15.Id, Lab15.PathsStreamName), (ulong)i))` *(Q-067)*, LAB07's per-item pattern, drawing per step
   `n` first `Z1 = NextNormal()`, then `Z2 = NextNormal()` (draws `2n` and `2n + 1`); no model
   parameter enters a draw, so `paths` is prefix-stable and a path's draws are prefix-stable in
   `StepCount`. A `maturity` change (Model) re-simulates over a different count with the same draws
   (ENG-12, as `Lab10HedgeRun`); `steps` is Structure (ENG-15).
2. **Scheme: full-truncation Euler** (Lord, Koekkoek and van Dijk 2010; question T1), in log price,
   with `Δ = TimeStep`, `v⁺ = Math.Max(v, 0)`, `W = ρ Z1 + √(1 − ρ²) Z2`. The log price is pinned as
   `x_n = ln S0 + r (n Δ) + Y_n` (the same float expression in a new run and in an update, ENG-03
   bitwise), where `Y_0 = 0`, `Y_{n+1} = Y_n + (−v⁺/2) Δ + √(v⁺ Δ) Z1` and
   `v_{n+1} = v_n + κ (θ − v⁺) Δ + ξ √(v⁺ Δ) W`, `v_0 = v0`: `Y` depends only on v0, θ, κ, ξ, ρ, Δ
   and the draws, never on `s0` or `rate`. `v` may go below 0; only `v⁺` enters the next step. A
   path *reached 0* when some `v_n <= 0`, n >= 1. The variance shown is `v⁺` (product-owner, T2): a
   path that reached 0 is highlighted, and the Methodology says the raw value can dip below 0 and is
   truncated (Q-070). `Spot(path, 0)` is `S0` exactly.
3. **Stored state.** The run keeps per path `Y_T` and the zero flag (`double[]`, `bool[]`, at most
   20 000, 180 KB), and the full `Y` and `v⁺` of paths 0..49 (`50 x (StepCount + 1) x 2` doubles, at
   most 1.2 MB). Normals are not stored - every normal at the corner would take 20 000 x 1 512 x 2 x
   8 B, about 484 MB, beyond ENG-65's 256 MB (tech-lead, T3): a re-simulation redraws them from the
   stream (the same values, item 1).
4. **Check.** Payoff `D_i = e^{−rT} max(e^{ln S_T,i} − K, 0)`, `K = CheckStrike`; `CheckEstimate` the
   mean over paths `0..k−1` and `CheckStandardError` = sample SD / √k, folded in index order with
   `RunningStatistics`. `Fill` keeps the running fold (and the running histogram, item 6) for the
   ready prefix; a snapshot below `Ready` refolds the prefix from the stored `Y_T` (O(k) <= 20 000),
   as `Lab12Run` (tech-lead, T3). A fold made stale by a `kstar`, `s0` or `rate` change is refolded
   over `0..Ready` at the current inputs - by the next `Fill` before it extends, or once by a
   snapshot at `Ready`, which keeps the result as the running fold; refolded paths count in
   `PathsRefolded`, never in `ItemsComputed`.
   `CheckError` is defined whenever the estimate is (k >= 1). Undefined: k = 0 the estimate and the
   error (`NeedsAtLeastObservations(1)`); k <= 1 the standard error and the ratio
   (`NeedsAtLeastObservations(2)`); the ratio also when the standard error is 0 (`NoSpread`).
5. **Updates** through `Retarget`; after any sequence the run equals a new run with the final inputs.
   `Simulated` counts the paths whose stored `Y_T` is valid for the current seed, model and structure
   (`Ready <= Simulated`). `Fill` simulates whole paths only (`Lab08Run.Fill`'s rule): paths below
   `Simulated` are refolded at 0 items; from `s = max(Ready, Simulated)`,
   `stop = s + min(end − s, maxItems / StepCount)`, and a path that does not fit is not started.

   | Change | What it does |
   |---|---|
   | `v0`, `theta`, `kappa`, `xi`, `rho`, `maturity`, `steps` | `Ready` and `Simulated` 0; `Fill` re-simulates from path 0 |
   | `kstar`, `s0`, `rate` | a re-transform: `Ready` kept, the fold (and for `s0`, `rate` the histogram) stale, refolded in O(k) (item 4) |
   | seed | new base key; `Ready` and `Simulated` 0 |
   | `paths` grown | `Ready` kept; paths up to `Simulated` refolded, beyond simulated |
   | `paths` shrunk | `Ready = min(Ready, paths)`; fold and running histogram rebuilt from the stored `Y_T` over the new prefix (O(k)); `Simulated` kept for a regrow |
   | `tab` | nothing (the sub-run keeps its `Ready`, as `Lab10Run`) |

6. **Terminal histogram.** `ReferenceVolatility` = `Theory.AtmVolatility` *(Q-067)*, or `√v̄`
   (`AverageVariance` *(Q-067)*) when that is undefined; `LogTerminalRange` = `m ± 4 σ_ref √T`, `m = ln
   S0 + (r − σ_ref²/2) T`; 40 equal bins; values outside go to the below/above counts; the range moves
   only with model parameters, never with progress (as Q-033 *Domain* 4). In log space the range is
   strictly increasing everywhere within the ranges, so no fallback is reachable. Both are also public statics,
   `Lab15PathsRun.ReferenceVolatilityFor(Lab15Theory)` and `LogTerminalRangeFor(Lab15Parameters, Lab15Theory)`,
   so the page builds its axes before any run (Q-070, tech-lead); the snapshot returns the same values.
   `LogTerminalDensityAt(x)` is the normal density with mean `m` and SD `σ_ref √T` - the
   Black–Scholes comparison of doc 05. Below `Ready` the histogram is rebuilt from the stored `Y_T`
   over the prefix (O(k + bins)).
7. **Zero share.** `ZeroVarianceShare` = paths with the flag over `k`; undefined at k = 0.
8. **Start gate: the bias sketch** (LAB15-3; tech-lead, T4). A numpy sketch at the defaults
   (K\*/S0 1, T 1) reports the scheme's bias in the check price against Q-067's mpmath price at steps
   63, 126, 252 and 504, about 10^6 paths, with common random numbers across step counts (simulate
   504, aggregate for 252, 126, 63); it may use a control variate on S_T (it is not engine code). It
   must show |bias(252)| <= LAB15-3's SE (one default 2 000-path run's SE / √200), with its own CI
   half-width below that SE. If the bias is larger, the statistical test's steps rise (504, ...) and
   the value is recorded; the pool is never shrunk to make the bias fit. It also reports the zero
   share at the defaults. Table in *Review*. One-off, no 5M runs.

## Acceptance

Tolerances as Q-067. Every test here names `paths` explicitly, so Q-070's default-paths rule (DEC-581) changes none of them. **Statistical test** (3.8): at the defaults with `paths` 2 000 named explicitly, pooled over one fixed set, seeds
0..9 (20 000 paths), the check estimate within 4 pooled standard errors of `CheckPrice` (LAB15-3;
fewer than 200 seeds for test time, as Q-033 and Q-039). **Test sizes** (08): the pooled test is a
stated exception to the 1 M-draw cap, its time measured in task 3; sequence, chunk and retarget
tests use paths <= 200 and steps 12..52. The golden fixture first asserts its margins (no `v_n`
within 1e-9 of 0, no ln S_T within 1e-9 relative of a bin edge; 08).

```
Kmg.Lumini.Quant.LabEngine.UnitTests
Lab15PathsRunTests: Paths_UseTheLab15PathsStreamItemI_TwoNormalsPerStepInOrder, Fill_MaxItems_CountsPathSteps, Fill_MaxItemsBelowStepCount_ComputesNothing, Step_IsFullTruncationEulerInLogPrice, Variance_BelowZero_OnlyPositivePartEntersNextStep, Variance_ShowsPositivePart, ReachedZero_IsAnyVarianceAtOrBelowZero, SpotVarianceAccessors_IndexOutOfRange_Throw, StepCount_IsRoundedStepsPerYearTimesMaturity_AtLeastOne, StepCount_InvalidArguments_Throw, DrawnPaths_AreTheFirstFiftyWithStepCountPlusOnePoints, CheckEstimate_IsDiscountedPayoffMeanOverThePrefix, CheckStandardError_IsSampleSdOverRootK, CheckError_IsAbsoluteDifferenceAndRatioOverStandardError, Check_AtZeroOrOnePath_IsUndefinedWithReason, CheckErrorInStandardErrors_ZeroStandardError_IsUndefinedNoSpread, CheckPrice_EqualsTheorySemiClosedForm (FIN-05), Retarget_KstarChange_ResimulatesNothingAndMovesTheCheck, Fill_AfterKstarChange_ExtendsAFoldAtTheNewStrike, Update_S0OrRateChange_SimulatesNothingAndEqualsNewRun, Snapshot_AtReady_ReadsTheRunningFold, Retarget_ModelOrStepsChange_ResetsReadyAndResimulates, Retarget_SeedChange_ResetsReadyToZero, Retarget_PathsShrunkThenRegrown_SimulatesNothing, Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots (ENG-13), Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs (ENG-02, ENG-03), Fill_InChunksOfAnySize_EqualsUpdate, Fill_StopsAtTargetAndMaxItems_ReturnsReady, Fill_NegativeArguments_Throw, Snapshot_ProgressOutOfRangeOrBeyondReady_Throws, Snapshot_EachCall_ReturnsFreshObjects, Snapshot_PrefixBelowReady_EqualsRunStoppedThere, Unfilled_ReadyIsZeroAndComputesNothing, Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged, Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined, Snapshot_Defaults_MatchesPinnedV1GoldenValues, CheckEstimate_DefaultsPooledWithinFourStandardErrorsOfSemiClosedForm (LAB15-3; asserts `Theory.CheckTruncationBound` *(Q-067)* is 0 there), ZeroVarianceShare_TryVarianceHitsZero_ExceedsDefaults
Lab15PathsSnapshotTests: LogTerminalRange_IsMeanPlusMinusFourReferenceSds_MovesOnlyWithModel, LogTerminalRangeFor_EqualsSnapshotRange, ReferenceVolatility_IsAtmVolatility_FallsBackToRootAverageVariance, LogTerminalDensity_IsNormalDensityOfLogTerminal, Histogram_BelowReady_EqualsHistogramOfPrefix, Histogram_ParameterCorners_ConstructsWithoutFallback, ZeroVarianceShare_AtZeroPaths_IsUndefined
Lab15RunTests: PathsTab_MaxIsPaths, Snapshot_PathsTab_CarriesPathsAndTheory, Snapshot_SmileTab_PathsIsNull, TabSwitch_KeepsEachTabsReady, PathsRun_BeforePathsTab_IsNullAndAfterRetargetIsTheActiveSubRun
```

`ZeroVarianceShare_TryVarianceHitsZero_ExceedsDefaults` compares the Try this item with the defaults
at the same seed and size. `Histogram_ParameterCorners_ConstructsWithoutFallback`: `new
ContinuousHistogram(lower, upper, 40)` never throws at the corners. The Smile tab's and Q-067's tests
keep passing; `PathsTab_MaxIsZeroUntilQ068` *(Q-067)* is replaced by `PathsTab_MaxIsPaths`.

## Architecture docs at merge

- `quant/labs/lab15-heston-and-stochastic-volatility.md`: *Engine* - the Paths tab's streams, the
  full-truncation scheme and the pinned log-price form, what is stored (50 full paths, every `Y_T`
  and zero flag, no normals), the check fold and refolds, work in path-steps; the measured bias and
  zero share; *Engine tests*.
- `01-Solution-Structure.md`, *LAB15's generation*: the Paths run (two normals per step, per-path
  streams).

## Plan

Engine only, inside out, as Q-034: the Paths run and its snapshot first, then `Lab15Run`'s delegation
and the pinned and pooled values in parallel. The tasks build on Q-067's types (the branch is rebased
on `main` once Q-067 merges). No `*.Sdk`, no endpoint, no migration, no deployment order, no new
project (no `Lumini.slnx` change); the architecture docs are the close-out's.

- **Start gate** (the orchestrator, before task 1; not a task). (a) Q-070 passed `/spec-review` and
  Q-067 merged (DEC-236); after the rebase every *(Q-067)* member named here (`Lab15.PathsStreamName`,
  `Lab15Parameters.CheckStrike`, `Lab15Theory.CheckPrice`, `AtmVolatility`, `AverageVariance`,
  `Lab15Run`'s Paths sub-run, `PathsTab_MaxIsZeroUntilQ068`) exists with the shape used here; a
  difference is a spec fix first. (b) *Domain* 8's bias sketch runs offline (numpy, no engine code)
  and its table - bias and CI half-width at steps 63..504, LAB15-3's SE, the zero share - goes in
  *Review*; if |bias(252)| exceeds the SE, the first passing step count is recorded there and task 3
  uses it.
- **One-way door**: engine v1 LAB15 Paths generation - streams, draw order, scheme (task 1), pinned by
  task 3's goldens.
- **Shared files.** `Lab15.cs`, `Lab15PathsRun.cs`, `Lab15PathsSnapshot.cs` and
  `Lab15PathsSnapshotTests.cs` in task 1 only; `Lab15Run.cs`, `Lab15Snapshot.cs` and
  `Lab15RunTests.cs` in task 2 only; `Lab15PathsRunTests.cs` created by task 1, extended by task 3.
- **Test sizes**: *Acceptance*'s size rule; task 3 measures the pooled test's time and records it in
  *Review*. A task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests` while working, and the
  solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1 - Wave 2: 2, 3.

- [x] 1. Paths run and snapshot: `Lab15`'s `PathsWorkWarningLevel`, `DrawnPathCount`,
  `TerminalBinCount` and `StepCount`; `Lab15PathsRun` (*Domain* 1-5: per-path streams, the
  full-truncation scheme in the pinned log-price form, the stored `Y_T`, flags and 50 full paths,
  the accessors, `Fill` in whole paths, `Retarget` per *Domain* 5's table, the running fold and its
  refolds, `Simulated`, `PathsRefolded`, the statics `ReferenceVolatilityFor` and
  `LogTerminalRangeFor`) and `Lab15PathsSnapshot` (*Domain* 4, 6, 7). Tests: every
  `Lab15PathsRunTests` entry except task 3's three, and every `Lab15PathsSnapshotTests` entry.
  **One-way door: engine v1 LAB15 Paths generation.** - Depends on: none
- [x] 2. `Lab15Run` on the Paths tab: the sub-run becomes `Lab15PathsRun` (`Max` = paths; a tab
  switch keeps each sub-run's `Ready`, as `Lab10Run`) and `Lab15Snapshot.Paths` (non-null on Paths at
  every progress, null on Smile) and `Lab15Run.PathsRun` (*Contracts*). Tests: every `Lab15RunTests` entry, `PathsTab_MaxIsPaths` replacing
  `PathsTab_MaxIsZeroUntilQ068`; Q-067's other `Lab15RunTests` keep passing. - Depends on: 1
- [x] 3. Pinned and pooled values in `Lab15PathsRunTests`: `Snapshot_Defaults_MatchesPinnedV1GoldenValues`
  (the fixture asserts its margins first), `CheckEstimate_DefaultsPooledWithinFourStandardErrorsOfSemiClosedForm`
  (seeds 0..9 at the defaults with `paths` 2 000, the steps the start gate set; its time in *Review*) and
  `ZeroVarianceShare_TryVarianceHitsZero_ExceedsDefaults`. A failing pooled test is reported, never
  loosened. Tests only. Mechanical: yes. - Depends on: 1

## Review

**Start gate (2026-10-31).** (a) Every *(Q-067)* member named here exists with the shape used
(`Lab15Run`'s Paths sub-run is the stub task 2 replaces); no spec fix. (b) *Domain* 8's sketch:
numpy, 10^6 paths, common random numbers (504 steps aggregated pairwise), control variate on
e^{-rT} S_T, at the defaults (s0 100, rate 0.03, v0 0.04, theta 0.04, kappa 2, xi 0.3, rho -0.7, T 1,
K\*/S0 1); reference mpmath (dps 40) CheckPrice 9.242521074.

| Steps | MC price | Bias | 95% CI half-width | Zero share |
|---|---|---|---|---|
| 63 | 9.23875 | -0.00377 | 0.01120 | 4.94% |
| 126 | 9.23744 | -0.00508 | 0.01120 | 2.89% |
| 252 | 9.23698 | -0.00554 | 0.01120 | 1.68% |
| 504 | 9.23691 | -0.00561 | 0.01120 | 0.98% |

LAB15-3's SE: payoff SD 11.608 / sqrt(2 000) / sqrt(200) = 0.0184. |bias(252)| 0.0055 <= 0.0184 and
the CI half-width 0.0112 < 0.0184: the gate passes at 252 steps, task 3 keeps them. Paired against 504
steps the scheme's own bias at 252 is about 1e-4 (+0.0001 +- 0.0008).

Pooled test's time (task 3): 0.57 s (seeds 0..9, 2 000 paths, 252 steps, Debug build); the golden 0.02 s, the zero share 0.05 s.

Not reviewed: review=none (owner's default); the range touches only `Kmg.Lumini.Quant.LabEngine` and its tests, which selects no security review.

## Open questions

- T1 scheme? Full-truncation Euler in log price - decided by tech-lead (least biased Euler fix, Lord, Koekkoek and van Dijk 2010; it is the SDE as the page shows it; QE's point mass at 0 would need more code and text).
- T2 variance drawn as? `v⁺`, paths that reached 0 highlighted, the truncation explained in Methodology - decided by product-owner (the model's variance is never negative).
- T3 check fold? A running fold in `Fill`, refolded at snapshot below `Ready` or when stale - decided by tech-lead (as `Lab12Run`); nothing but `Y_T`, zero flags and 50 paths stored (ENG-65).
- T4 bias at 252 steps? **Start gate** (*Plan*): *Domain* 8's sketch must show it within LAB15-3's SE; if not, the test's steps rise - decided by tech-lead (LAB15-3 states the bound).
- T5 cost at the corner? A work level in path-steps, no product limit; the worst-corner fill at x6 recorded in Q-070's *Review* - decided by tech-lead (as LAB10's hedging); lowering a maximum stays product-owner's call if that time is unacceptable.
- S1 the statistical test's pool and the bias bound? LAB15-3's SE, CRN sketch, steps rise never pool shrinks; one pool, seeds 0..9 at the defaults, a stated exception to the 1 M-draw cap - decided by tech-lead (SR-1, TL-1, TL-2, TL-14).
- S2 zero share at the defaults? About 2 %, not 0: the test compares Try this with the defaults; Q-070 explains it (R5) - decided by tech-lead (SR-2, TL-3).
- S3 `ItemsPerUnit`/`WorkTotal` tests here? No, they are Q-070's session members - decided by main agent (spec review) (SR-3).
- S4 partial paths in `Fill`? Whole paths only, as `Lab08Run.Fill`; R1's precedent is LAB10 Hedging - decided by tech-lead (SR-4, TL-7).
- S5 `Fill` after a `kstar` change? Refold `0..Ready` first, then extend; counted in `PathsRefolded` - decided by tech-lead (SR-5, TL-5).
- S6 `paths` shrunk then regrown? Rebuild from stored `Y_T`; a `Simulated` count, refolds cost 0 items - decided by tech-lead (TL-4).
- S7 `Lab15Snapshot.Paths` when? Non-null on Paths at every progress, null on Smile - decided by main agent (spec review) (SR-6).
- S8 path values where? Accessors on `Lab15PathsRun`, no span views on the snapshot (option a) - decided by tech-lead (TL-6).
- S9 `CheckError` at k = 1? Defined from k >= 1; the ratio from k >= 2 - decided by main agent (spec review) (SR-7).
- S10 R3 and the `ProgressMaxOf` test? R3 cut to the speed; the test is Q-067's - decided by main agent (spec review) (SR-8).
- S11 `s0` and `rate` changes? Log price pinned as `ln S0 + r n Δ + Y_n`, a re-transform without re-simulation (one-way door before v1 goldens) - decided by main agent (spec review) on tech-lead's recommendation (TL-13).
- S12 `maturity` and `steps`? Draws prefix-stable in `StepCount`; `maturity` Model (ENG-12), `steps` Structure (ENG-15) - decided by tech-lead (TL-8).
- S13 histogram fallback, golden margins, `StepCount` bound? No reachable fallback; the fixture asserts its margins; at most 1 512 within the ranges, validated before the cast - decided by tech-lead (TL-9..TL-12).
