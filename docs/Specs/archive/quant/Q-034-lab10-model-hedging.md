# Q-034 - LAB10 model: delta hedging

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/01-Solution-Structure.md, docs/Architecture/quant/labs/lab10-black-scholes-and-replication.md

Tier 2, as Q-028: it pins engine-versioned values (LAB10 tab C's paths and hedges, ENG-44), a
one-way door once a link has been shared. The link keys of tab C are already fixed by Q-033.

The second of four LAB10 specs (DEC-236 *(Q-030)*): Q-033 (definition, link, `BlackScholes`, tabs A
and B), **Q-034** (this spec, the tab C hedging run), Q-035 (page, tabs A and B), Q-036 (page, tab C).
This spec merges only after Q-036's spec has passed `/spec-review` (DEC-236). Decisions DEC-286,
DEC-287, DEC-289.

## Problem

Q-033 defines tab C's keys (`hpaths`, `rebal`, `hvol`, `sigmah`, `cost`), `Lab10.HedgeSteps` and
`Lab10.StepsBetween`, and leaves `Lab10Run` empty on tab C (`Max` 0). Doc 05's *Tab C -
Delta hedging under P* - M paths under P on `round(252 T)` steps, a self-financing replicating
portfolio rebalanced at one of four frequencies with the hedge volatility σ_h and the proportional
cost κ, the hedge error `e = V_T − payoff`, LAB10-5 and LAB10-6 - is not computed anywhere.

## Outcome

- `Labs/Lab10BlackScholesAndReplication/` gains `Lab10HedgeRun.cs`, `Lab10HedgeSnapshot.cs`,
  `Lab10HedgeTheory.cs`; `Lab10Run` on tab C delegates to `Lab10HedgeRun`, and `Lab10Snapshot` gains
  `Lab10HedgeSnapshot? Hedge`; `Lab10Run.Max`, `Ready` and `ItemsComputed` on tab C delegate to
  (add) the hedge run's, and `Lab10Run` gains a public `Lab10HedgeRun? HedgeRun` (null until tab C
  has been active), the page's route to path 1's series (Q-036). `Lab10` gains `public const int HedgeWorkWarningLevel = 126_000` (R1).
- Given LAB10's parameters on tab C, a seed and a progress `k` (steps), the library returns what
  *Contracts* lists, within Q-003's tolerances and exactly for counts.
- All four frequencies are computed together on the same paths, so a `rebal` change computes
  nothing and the histogram morphs (doc 05).
- `Lab10HedgeRun` follows the run member pattern, as `Lab08Run` (step as the progress unit, all
  paths advancing together, M items per step, `Fill` in any chunks equal to `Update`).
- The portfolio is self-financing at every rebalancing (LAB10-5); with σ_h = σ and κ = 0 the mean
  error is 0 within 4 SE and its spread falls as the frequency rises (LAB10-6).
- Without a diffusion (*Domain* 6, `HasDiffusion`: doc 05's T = 0 or σ = 0) the tab has no progress
  (`ProgressMaxOf` null) and the hedge snapshot is disabled with a reason.
- Retained memory at M 2 000 and 756 steps stays under ENG-65's 256 MB, with tab B's sub-run at its
  maximum retained beside it (about 67 MB of engine buffers in all). Nothing user-visible yet
  (Q-036); LAB01-LAB08 and tabs A and B unchanged; `EngineVersion.Current` stays 1.

## Out of scope

- **The page** (Q-036): charts, the highlighted path view, badges, copy, the tab C work warning
  display and its N\*.
- **A liquidation cost at T, a bid–ask spread, dividends, discrete-time pricing corrections**: none.
- Kamal–Derman beyond the one reference formula of doc 05.

### Requirements on Q-036

- **R1, work warning and N\*.** `Lab10.HedgeWorkWarningLevel` starts at 126 000 path-steps (the
  defaults, 500 x 252). Q-036 measures N\* at x6 by Q-029's method (an `hpaths` flick, a seed change,
  a σ_h release at t = steps) and retunes it.
- **R2, fill plan.** A step costs M items (path-steps); every model change re-folds from the stored
  normals; a `rebal` change computes nothing. A continuous model-slider drag previews a step prefix
  (DEC-44) and releases into the refold (Q-036, DEC-317).
- **R3, T is a Structure change on tab C.** A `maturity` change changes the step count: the session
  holds the `maturity` slider on tab C, cross-fades and clamps the step (as LAB08's K, ENG-15), the
  stored normals are reused.
- **R4, path 1.** Only path 1 (code 0) is drawn with its price, model value, delta and portfolio;
  the histogram and every readout count all M paths (ENG-41).

## Contracts

No `*.Sdk`, no endpoint, no new link key. Q-003's argument rules hold.

| Type | Shape |
|---|---|
| `Lab10HedgeTheory` (`sealed record`) | `int Steps` (`HedgeSteps(T)`), `double TimeStep` (`T / Steps`), `double InitialValue` (V0), `double InitialDelta`, `int RebalancesOf(Lab10Rebalancing f)` (`ceil(Steps / StepsBetween(f))`), `Estimate ReferenceStandardDeviation(Lab10Rebalancing f)`, `(double Lower, double Upper) ErrorRange`, `bool IsDisabled`, `UndefinedReason? DisabledReason`; `static For(Lab10Parameters)`. Disabled: `Steps` 0, `TimeStep` 0, `InitialValue` `BlackScholes.Price` (its limit), `InitialDelta` NaN, `RebalancesOf` 0, references undefined, `ErrorRange` (−1e-6·S0, 1e-6·S0) |
| `Lab10HedgeRun` (`sealed class`, mutable, single owner) | the run member pattern; `Max` = `Steps` (0 when disabled); `double Price(int step)` (path 1); `double ModelValue(int step)` (path 1); `double Delta(Lab10Rebalancing f, int step)`, `double Cash(Lab10Rebalancing f, int step)`, `double Portfolio(Lab10Rebalancing f, int step)` (path 1); `double Error(Lab10Rebalancing f, int path, int step)`; internal `ItemsComputed` |
| `Lab10HedgeSnapshot` (`sealed class`) | `Progress`, `Prefix`, `IsProvisional`, `Paths` (M), `Rebalancing` (selected), `double Time` (`k · T / n`, 0 when disabled), `int RebalancesSoFar` (selected), `Estimate MeanError`, `Estimate ErrorStandardDeviation`, `Estimate ErrorStandardError`, `ContinuousHistogram Errors` (selected, a copy), `IReadOnlyList<Estimate> StandardDeviationByFrequency` (4, enum order), `IReadOnlyList<int> RebalancesByFrequency` (so far), `bool IsDisabled`, `Lab10HedgeTheory Theory` |

Paths are 0-based (doc 05's path `j + 1`), steps 1-based with step 0 the start. Accessors throw
`ArgumentOutOfRangeException` outside `0..M-1` / `0..Steps` and `InvalidOperationException` above
`Ready`; all O(1) and allocation-free. **Progress contract**: Q-028's with LAB10's names - `Ready` is
the largest `k <= Steps` with every current path folded to step `k` for the current inputs; every step
is charged M items whether a path is drawn, re-folded or already held (Lab08's rule), and `Fill`
stops after the last step whose cost fits; `Retarget` computes nothing and
changes nothing when it throws.

## Domain

No aggregate, persistence or migration. Engine v1's LAB10 tab C generation:

1. **Normals.** Step `i` (1-based) of path `j` uses the `i`-th `NextNormal()` of
   `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, Lab10.Id, Lab10.HedgeStreamName),
   (ulong)j))`, the generator kept per path and advanced (LAB08's pattern), so the draws are prefix-stable in the step count and in M, and no
   model parameter enters them (DEC-286, decided by tech-lead).
2. **Price path under P.** `n = Steps` (`Lab10.HedgeSteps(T)`), `Δt = T / n`,
   `t_i = i * T / n`; the remaining time to maturity is `τ_i = (n − i) * T / n` (this exact
   expression, not `T − t_i`, for determinism; tech-lead); `S_0 = S0`,
   `S_i = S_(i-1) * Math.Exp((μ − 0.5 σ²) Δt + σ √Δt Z_i)`.
3. **Hedge** (DEC-287, decided by product-owner), for each frequency `f` with
   `k_f = StepsBetween(f)`, the rebalancing dates are steps `0, k_f, 2 k_f, ...` below `n`. V0, every
   delta and the marked model value use σ_h - the hedger knows only its own model:
   - start: `V0 = BlackScholes.Price(type, S0, K, T, r, σ_h)` (the hedger's model price);
     `Δ_0 = BlackScholes.Delta(type, S0, K, T, r, σ_h)`; cash `B_0 = V0 − Δ_0 S0 − κ |Δ_0| S0` (the
     first purchase pays the cost);
   - step `i` in order: cash accrues `B ← B e^{rΔt}`; the price moves to `S_i`; if `i` is a date,
     `Δ_new` = the delta at `(S_i, τ_i, σ_h)`, `B ← B − (Δ_new − Δ) S_i − κ |Δ_new − Δ| S_i`,
     `Δ ← Δ_new` (self-financing, LAB10-5);
   - portfolio `Π_i = Δ S_i + B`; model value `C_i` = the price at `(S_i, τ_i, σ_h)` for `i < n`, the
     payoff at `i = n`; error `e_i = Π_i − C_i` (at `n` it is doc 05's `V_T − payoff`; no trade and no
     cost at `T`, the shares held are not sold).
   `C_i` and `Δ_new` at one path-step come from one call of `BlackScholes.PriceAndDelta`
   (one `d1`, two `Φ` calls for a call and three for a put, whatever the number of frequencies), bit-identical to the public
   `Price` and `Delta` (tech-lead). The error at an intermediate step is the hedge's mark-to-model
   error, so the histogram fills as progress advances and ends in doc 05's `e` (product-owner).
4. **Buffers.** Per path `double[] _normals` (entry `i − 1` = `Z_i`) and `double[] _errors` of
   `4 x n` (frequency-major), its generator, two counts - `_drawn[j]` normals drawn and `_folded[j]`
   steps folded for the current inputs - and the running fold state (`S`, and per frequency `Δ` and
   `B`) so a fold resumes in any chunk; path 1 also keeps `S`, `C`, and per frequency `Δ`, `B`, `Π`
   per step. A buffer grows by doubling, capped at `Lab10.HedgeSteps(3)` = 756 steps, and never
   shrinks; worst retained 2 000 paths x 756 steps x 5 doubles = 60.5 MB, plus tab B's sub-run at
   N 200 000 (four arrays, about 6.5 MB, `Lab10Run` keeps both), about 67 MB, within ENG-65 (decided by tech-lead).
5. **Snapshot** at `k = Prefix`, selected frequency `f`: `MeanError` and `ErrorStandardDeviation`
   over `e_k` of all M paths in path order with `RunningStatistics`' update order (ENG-50);
   `ErrorStandardError = sd / √M`; the variances undefined at M = 1 (`NeedsAtLeastObservations(2)`);
   `Errors` a `new ContinuousHistogram(ErrorRange.Lower, ErrorRange.Upper, 40)` with one `Add` per
   path; `StandardDeviationByFrequency` the same statistic for each frequency; `RebalancesByFrequency[f]`
   the dates `<= k` (`floor(k / k_f) + 1`, at most `RebalancesOf(f)`; 0 when disabled). Step 0 is
   assigned exactly, not computed as `Π_0 − C_0`: `e_0 = −κ |Δ_0| S0` on every path.
6. **Theory.** Every term is valued at maturity, like `e` (factor `g = e^{rT}`; *Open questions* 10).
   `ReferenceStandardDeviation(f) = g · √(π/4) · σ · BlackScholes.Vega(type, S0, K, T, r, σ) /
   √RebalancesOf(f)` (Kamal–Derman, approximate, near the money; true σ in both places, whatever
   σ_h and κ: *Open questions* 6). `ErrorRange` (DEC-289) for the selected frequency `f`:
   - `L = max(4 · ReferenceStandardDeviation(f), 1e-6 · S0)` - the floor keeps the range strictly
     increasing where vega underflows deep out of the money (*Open questions* 6);
   - `c = g · (V(σ_h) − V(σ))`, both `BlackScholes.Price` at t = 0 (the expected drift from a wrong σ_h);
   - `C = g · κ · S0 · (|Δ_0| + √(2/π) · Γ_0 · S0 · σ · √(T · RebalancesOf(f)))`, `Δ_0` and `Γ_0` at
     σ_h (a Leland-type estimate of the expected cost), 0 when `Γ_0` is not finite (as
     `Lab10Pricing.Greek`) so the bounds stay finite;
   - `ErrorRange = [min(0, c) − 1.5·C − L, max(0, c) + L]` (costs are a one-sided loss with their own
     spread, so only the lower edge takes the extra `C/2`; tech-lead calibration, *Open questions* 14).
   It reduces to `±4` references at σ_h = σ and κ = 0, always contains 0, moves only with the model
   parameters and the frequency (never with progress) and still morphs on a `rebal` switch; values
   outside go to the below/above counts. Target: more than 99 % of final errors inside at every
   curated hedging state (product-owner); measured at seed `3f9a01c2`, M 500: weekly 99.8 %, daily
   100 %, wrong σ_h 99.6 %, costs 99.8 %, so no `|c|/2` widening.
   Disabled when `!BlackScholes.HasDiffusion(T, σ) || !BlackScholes.HasDiffusion(T / Steps, σ_h)` (the
   second term guards the smallest remaining time at a denormal σ_h; tech-lead): `IsDisabled`,
   reason `NoTimeOrVolatility`, `Max` 0, every estimate undefined with that reason, `Errors` empty.
7. **Updates** through `Retarget`:

   | Change | What it does |
   |---|---|
   | `rebal`, `tab`, `paths`, `measure`, `sigmah` under `hvol = same` | nothing; `Ready` unchanged |
   | type, s0, strike, rate, sigma, mu, hvol, sigmah, cost | normals kept; `Ready` 0, re-fold from step 1 (`Steps x M` items) |
   | maturity (T > 0 to T > 0) | new `Steps` and `Δt`; normals kept, missing steps drawn on fill; `Ready` 0 (R3) |
   | T or σ to 0 / back | disabled, `Max` 0 / enabled again with `Ready` 0 (a re-fold); normals kept; the session restores tab C's remembered progress clamped (`ProgressAfterChange`, Q-036) |
   | seed | new base key; normals and folds reset |
   | M grown / shrunk | new paths drawn (`_valid` 0) / paths at or above M kept for a regrow; `Ready = min over current paths` |

   A model, maturity or seed change resets `_folded` of every retained path, at or above M too, so a
   regrow never serves stale folds. After any sequence of updates the run gives the same values as
   a new run with the final inputs.

   **Performance.** A re-fold at the defaults (126 000 path-steps) targets ENG-61's 500 ms full
   result; larger ones fall under ENG-63's work warning. Q-036's N\* measurement (R1) verifies it;
   no engine test asserts a time.

## Acceptance

Tolerances (Q-028's): `Price`, `ModelValue`, `Delta` at relative 1e-12 or absolute 1e-12 near zero;
`Cash`, `Portfolio`, `Error` and the error statistics at absolute `1e-11 · max(S0, K)` (a cancelling
sum over up to 252 rebalances, libm 1-2 ulp across platforms; Q-033's parity precedent), each test
saying why; counts exact after a golden-margin assert (no `e_k` within 1e-9 of a histogram edge),
progress 0 exempt (`e_0` is exact and may sit on the middle edge) with its counts asserted alone.

- **Golden values**, seed `3f9a01c2`, defaults (M 500, T 1, 252 steps, weekly, every value set
  explicitly in the test, so Q-036 retuning a default cannot re-pin them) and at (put, s0 90,
  strike 100, maturity 0.5, rate −0.01, sigma 0.3, mu 0.15, hvol own, sigmah 0.25, cost 0.002, M 20): path 1's
  `Price`, `ModelValue`, `Delta`, `Cash`, `Portfolio` for every frequency at steps 0, 1, 5, n/2, n;
  `Error` for paths 0, 1, M − 1 at the same steps; every snapshot value at progress 0, 1, n/2, n.
- **Statistical tests** (3.8), LAB10-6: σ_h = σ, κ = 0, M 496, seeds 0..7 pooled at T = 1 (999 936
  path-steps, one shared xUnit class fixture for the three pooled tests): the
  pooled mean of `e_n` within 4 SE of 0 for each frequency; `sd(e_n)` strictly decreasing from
  quarterly to daily on the pool; each frequency's pooled sd within a factor [0.5, 2] of the
  reference, quarterly included (a smoke check of the approximation, labelled so; tech-lead expects
  ratios about 1.0, 1.0, 0.95, 0.9 daily to quarterly, unmeasured), the measured ratios in the
  assert message and the task commit; a ratio outside 0.75-1.25 is investigated as a bug first.
- **Test sizes**: at most 1 M path-steps per test; sequence and retarget tests at M <= 50, T <= 0.25;
  the memory test checks buffer capacities at M 2 000 x 756 and is exempt by name.

```
Kmg.Lumini.Quant.LabEngine.UnitTests

Lab10HedgeTheoryTests
- Steps_IsRoundedTwoFiftyTwoTimesMaturityAtLeastOne
- RebalancesOf_IsCeilingOfStepsOverInterval                        (1, 5, 21, 63)
- InitialValueAndDelta_AreBlackScholesAtHedgeVolatility
- ReferenceStandardDeviation_IsKamalDermanWithTrueSigmaAtMaturity
- ErrorRange_HedgeAtTrueSigmaNoCost_IsFourReferenceDeviations
- ErrorRange_ContainsZeroAndShiftsWithHedgeVolatilityAndCost      (DEC-289: c and C terms)
- ErrorRange_DeepOutOfTheMoney_IsFlooredAndStrictlyIncreasing      (s0 10, strike 300, maturity 0.01, sigma 1)
- ErrorRange_CuratedStates_HoldOver99PercentOfFinalErrors          (every curated hedging state, seed 3f9a01c2)
- NoDiffusion_IsDisabledWithReasonAndFixedRange                   (also a denormal sigmah: HasDiffusion(T/Steps, σ_h) false)
- For_EqualsSnapshotTheory

Lab10HedgeRunTests
- Normal_StepIOfPathJ_IsIthNormalOfLab10HedgeStreamItemJ
- Price_IsExactGbmStepUnderP                                        (path 1)
- Hedge_StartCashIsValueMinusDeltaSpotMinusCost
- Hedge_RebalancesOnlyOnDatesBelowSteps
- Hedge_SelfFinancing_CashChangeIsMinusShareChangeTimesSpotMinusCost (LAB10-5, every date, every frequency)
- Hedge_CashAccruesAtRateBetweenDates
- Error_AtMaturityIsPortfolioMinusPayoff
- Error_AtStepZeroIsMinusInitialCost
- ModelValue_IsBlackScholesAtHedgeVolatilityAndPayoffAtMaturity
- Hedge_RemainingTime_IsStepsLeftTimesMaturityOverSteps
- Hedge_ModelValueAndDelta_EqualPublicPriceAndDeltaBitForBit
- Snapshot_StatisticsUseAllPathsForTheSelectedFrequency
- Snapshot_StandardDeviationByFrequency_HasFourInEnumOrder
- Snapshot_RebalancesSoFar_CountDatesUpToProgress
- Snapshot_OnePath_VariancesNeedTwo
- Snapshot_Disabled_EveryEstimateUndefinedAndMaxZero
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_PutWithCostsAndOwnVolatility_MatchesPinnedV1GoldenValues
- Snapshot_ProgressOutOfRangeOrBeyondReady_Throws
- Accessors_PathOrStepOutOfRangeOrAboveReady_Throw
- Snapshot_Time_IsStepTimesMaturityOverSteps
- Provisional_AboveReady_TakesValuesAtReady
- Fill_InChunksOfAnySize_EqualsUpdate
- Fill_MaxItemsBelowOneStepCost_ComputesNothing
- Unfilled_ReadyIsZeroAndComputesNothing
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_RebalancingChange_ComputesNothing                       (R2)
- Retarget_ModelChange_KeepsNormalsAndRefolds
- Retarget_MaturityChange_KeepsNormalsAndDrawsOnlyNewSteps         (R3)
- Retarget_SeedChange_ResetsReadyToZero
- Retarget_DisabledAndBack_KeepsNormalsAndRefolds
- Update_PathsGrownThenShrunk_RestoresIdenticalSnapshots           (ENG-13)
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs          (ENG-02, ENG-03; includes shrink M, model change, regrow)
- Update_ParameterRangeCorners_ValuesFiniteOrUndefined             (s0, strike, maturity 0.01 and 3, rate, sigma 0.01 and 1, mu, sigmah, cost corners; both types)
- Accessors_DoNotAllocate
- Memory_MaxSizes_RetainsUnderSeventyMegabytes                      (ENG-65: buffer capacities with tab B at N 200 000 retained, not a heap measurement)
- Snapshot_PooledMeanErrorWithinFourStandardErrorsOfZero           (LAB10-6)
- Snapshot_PooledErrorSpreadFallsWithFrequency                     (LAB10-6)
- Snapshot_PooledSpreadWithinFactorTwoOfReference

Lab10RunTests
- HedgingTab_DelegatesToHedgeRun                                    (replaces Q-033's HedgingTab_IsEmptyUntilQ034)
- HedgingTab_Disabled_HasMaxZero
- TabSwitchAndBack_UnchangedInputs_KeepsHedgeReady
- HedgingTab_ItemsComputed_IncludesHedgeItems
- HedgingTab_HedgeRun_IsTheActiveSubRun
- HedgingTab_SnapshotAboveMax_Throws                                (existing test, now at Max + 1)

Lab10Tests
- HedgeWorkWarningLevel_IsDefaultPathsTimesDefaultSteps
```

## Architecture docs at merge

- `01-Solution-Structure.md`, *Quant lab engine*: LAB10 tab C's generation beside LAB08's - the
  per-path stream, the four frequencies computed together, the mark-to-model error, T as the step
  count.
- `quant/labs/lab10-black-scholes-and-replication.md` *Engine tests*: the
  hedging goldens, self-financing per date, the pooled LAB10-6 tests.
- Doc 05 (a task): tab C's step rule, hedge order of operations, V₀ and the model value at σ_h,
  the intermediate error, the initial cost, the reference with true σ, the error range.

## Plan

Engine only, inside out, as Q-033: the hedge theory and the work level first, then the run, its
snapshot and the composite `Lab10Run` delegation with the pinned values and statistical tests; doc 05
in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order, no new project (no
`Lumini.slnx` change).

- **One-way door**: engine v1 tab C generation (task 2), pinned by its golden tests.
- **Order constraint**: the merge waits for Q-036's `/spec-review` (DEC-236).
- **Shared files.** `Lab10.cs` changes in task 1 only; `Lab10Run.cs`, `Lab10Snapshot.cs` and
  `Lab10RunTests.cs` in task 2 only; doc 05 in task 3 only.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 3 - Wave 2: 2.

- [x] 1. `Lab10HedgeTheory` (steps, V0, Δ0, rebalances, the at-maturity reference, `ErrorRange` with
  its floor, the disabled values) and `Lab10.HedgeWorkWarningLevel`. Tests: every
  `Lab10HedgeTheoryTests` entry except `ErrorRange_CuratedStates_HoldOver99PercentOfFinalErrors` and
  `For_EqualsSnapshotTheory`, and `Lab10Tests`. - Depends on: none
- [x] 2. Tab C run: `Lab10HedgeRun` (per-path generator, drawn and folded counts, fold state, capped
  buffers, the four frequencies together), `Lab10HedgeSnapshot`, `Lab10Run` and `Lab10Snapshot`
  delegating on tab C. Tests: every `Lab10HedgeRunTests` and `Lab10RunTests` entry (pinned v1 goldens
  and pooled statistics included), `ErrorRange_CuratedStates_HoldOver99PercentOfFinalErrors` (applying
  *Domain* 6's fallback if it misses, the shares recorded) and `For_EqualsSnapshotTheory`. **One-way
  door: engine v1 tab C generation.** - Depends on: 1
- [x] 3. Product spec: doc 05's LAB10 tab C as *Architecture docs at merge*'s doc 05 item. No tests
  (documentation). Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default); the range touches only `Kmg.Lumini.Quant.LabEngine`, so
`security-reviewer` is not selected.

## Open questions

Answered:

1. Tab C in its own model spec after Q-033, filling by steps with `ItemsPerUnit` = M? Yes -
   decided by tech-lead (DEC-236 *(Q-030)*): ENG-65 holds at M 2 000 x 756.
2. T on tab C, and the stream key? T is a Structure change (R3), streams per path drawn by step
   (*Domain* 1) - flagged by tech-lead: the step count follows T.
3. V0 and the marked model value: σ or σ_h? σ_h - decided by product-owner (DEC-287): doc 05's
   "delta computed with the hedge volatility"; the mean error is then about V(σ_h) − V(σ).
4. The error during playback? Mark-to-model `Π_k − C_k`, doc 05's `e` at T - decided by
   product-owner (DEC-287): the histogram fills as progress advances; captions are Q-036's (DEC-318).
5. All four frequencies computed together? Yes - decided by tech-lead: doc 05 asks for the morph;
   60.5 MB plus tab B's 4.8 MB is within ENG-65 and `PriceAndDelta` shares `d1`.
6. Reference inputs and error range? True σ in the reference whatever σ_h and κ - decided by
   product-owner, labelled approximate near the money; the range's `c` and `C` terms - product-owner (DEC-289), as
   `±4` references around 0 left most errors outside in the wrong-σ_h and cost presets; the
   `1e-6 S0` floor on `L` - main agent, for tech-lead's underflow defect (s0 10, K 300, T 0.01);
   the >99 % target - product-owner (default).
7. Initial cost? Δ_0's purchase pays κ, nothing at T - default proposed by product-owner
   (DEC-287); Q-036 states it in a caveat.
8. Step rounding? `Lab10.HedgeSteps` *(Q-033)*, the one function `ProgressBound` and this theory
   use, and the remaining time `(n − i) T / n` pinned - decided by tech-lead: one rule, stable goldens.
9. Tab C work level? `Lab10.HedgeWorkWarningLevel` in path-steps, scaled by Q-036's session into the
   one base level (DEC-316) - decided by tech-lead: the base session has one level.

10. The reference and the range valued today or at T? At T, `e^{rT}` times doc 05's formula, one
    value in the readout, the sd chart, `L` and the LAB10-6 check, labelled "at maturity" by Q-036 -
    decided by product-owner (spec review); `c` and `C` likewise - tech-lead.
11. The disabled predicate? `HasDiffusion(T, σ)` as `ProgressBound`, plus `HasDiffusion(T/Steps, σ_h)`
    (a denormal σ_h) - tech-lead (spec review).
12. The [0.5, 2] smoke band at quarterly? Kept for all four frequencies - tech-lead (spec review).

13. How does the page reach path 1's series? A public `Lab10Run.HedgeRun` - main agent, from Q-036's
    spec review (the internal `MonteCarloRun` precedent).

14. The range missed the 99 % target at try-costs (94.2 %: costs add their own spread, sd 1.08 against
    the reference 0.40, and `c` = 0 there)? The lower edge takes `1.5·C`, no `|c|/2` widening -
    default proposed by tech-lead (task 2 measurement).

Open: none.
