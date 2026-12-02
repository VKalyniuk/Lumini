# Q-071 - LAB15 engine: frame cost of the smile, the surface and the theory

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.LabEngine, Quant.Web), `test/Quant/perf`, docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md

Tier 2 (tech-lead): it spans LabEngine and Web, changes the documented semantics of the public `Lab15Run.Fill`, and its central proof is that engine-v1 values (ENG-44) are bit-identical; precedents Q-012 and Q-043 are Tier 2.

Split (tech-lead, DEC-589): this spec is the ENG-61 follow-up only and changes no value. LAB12's Heston selector, with the move of `Lab15Heston`, `Lab15Nodes` and `Lab15Quadrature` to the LabEngine root, is the next spec, **Q-072**, which starts after this one merges: both edit `Lab15Nodes` and `Lab15Heston`. Decisions: DEC-589, DEC-590.

## Problem

Measured at x6 (Q-069 *Review*, Q-070 *Review* R1-2), the LAB15 page misses ENG-61 outside the caps:

1. A maturity item of `Lab15Smile.Builder.ComputeNext` is one indivisible node-set build, 40-75 ms p50 and 200-400 ms p95 at the corner, so no ceiling keeps a drag frame under 33 ms (Q-069 R1-2). At the defaults the 40 items cost about 164 ms.
2. The surface item (`Lab15Surface`, 20 x 29 inversions, no phi) is one call: about 108 ms at the defaults, 1.65 s at the corner (R1-3). Release to final draw is 5.7 s and 4.2 s at the corner (R1-4).
3. `Lab15Run.Assemble` builds a full `Lab15Theory.Of` on every snapshot, and `Lab15PathsRun.Theory()` a second one: `CheckPrice` (a `ForStrike` set) and `AtmVolatility` (the T grid set, up to 8 704 phi) cost 100-150 ms of a corner frame, outside any ceiling (R1-5). The defaults' Paths drag runs at p95 160-206 ms (xi) and 134 ms (s0); the Smile s0 drag is p95 41 ms with no fill.
4. Item 40's grid set at T and the theory's ATM grid set are the same computation, done twice per model change.

## Outcome

Every drag frame on the Smile tab does a bounded amount of work, so Smile meets ENG-61 at the defaults and at the corner, with every value bit-identical to today's. On Paths the theory is built once per change instead of twice and the frame is measured with a breakdown; what stays above 33 ms (the Paths theory's `ForStrike` and `ForGrid` sets are read every Paths frame and an xi drag changes the grid key every frame) is named as a residual. Where Smile still cannot (the corner's release to final draw, about 325 000 phi on one thread) the number is measured and named under DEC-180. A reader can check it with the `l15-` and `l15p-` cases.

## Out of scope

- LAB12's Heston selector and the move to the LabEngine root: Q-072 (DEC-453, DEC-589).
- A compute worker (DEC-180, *Deferred*); the surface drawn row by row (a product change); changing `Max` 41, the Paths caps or `PathsWorkWarningLevel` (Q-070 R1-2: caps unchanged).
- Changing a formula, node set, quadrature or floating-point order, hence no engine version bump (ENG-44); any per-phi cut (rule 4).
- The page's own `Lab15Theory.For` calls (`Lab15Readouts.razor` `ShowPending`, `Lab15ReadoutRoll.CheckAboveLevel`): they stay and are named residuals if the Paths breakdown shows them.

## Contracts

No SDK, route or link key changes, no layout change except the phone strip's ATM entry, which reserves the "≈" width (rule 14, UX-41). Public API unchanged: `Lab15Run`'s members and signatures, `Lab15Smile`, `Lab15Surface.For`, `Lab15Theory` (members and `For`), `Lab15Snapshot`. `Lab15Run.Fill(target, maxItems, maxCharacteristicFunctions)` changes meaning (rule 7). `Lab15Snapshot.Theory`'s documented freshness changes (rule 11), as do the doc comments of `Lab15Snapshot`, `Lab15Run` and `Lab15Run.Fill`. Internal: `Lab15Nodes.Builder`, `Lab15Surface.Builder`, a stepping `Lab15Smile.Builder`, a per-key grid-set holder (rule 13), `Lab15Theory.Of` taking it, `Lab15PathsRun.Unfilled` and `Retarget` taking the run's theory (rule 12), and two engine-internal constants on `Lab15Run`, `StrikeNodesPerCharacteristicFunction` and `StrikeFixedCost` (rule 6). `Lab15Session.SmileCharacteristicFunctionsPerFrame` stays in the Web (rule 15). Web: `Lab15ReadoutRoll` (rule 14).

## Domain

Rules. "Step" is the unit a budget stops between; a budget is in phi-equivalents (rule 6). "Unsplit" means today's code path run to completion.

**Node sets**
1. `Lab15Nodes.Builder` (same file) starts from `ForGrid(in Lab15Model, double)` or `ForStrike(in Lab15Model, double, double)` and has `int Step(int budget)` (returns the phi it evaluated), `bool IsComplete` and `Lab15Nodes Build()`. `Lab15Nodes.ForGrid` and `ForStrike` are the builder run to completion: one code path.
2. Phase 1 evaluates the sequential tail checks, one phi each; phase 2 the panels' node values, whole panels per step (a panel is 16 phi), each written at the same index `k = p * 16 + j`. A step does at least one tail check or one panel, so a budget below one unit still advances.
3. The built set equals the unsplit one in abscissas, weights, values, `PanelCount`, `TruncationBound` and `CharacteristicFunctionCount`, bit for bit, for any budget sequence, at the defaults and at the capped corner (512 panels).
4. No per-phi change. Hoisting the per-(model, T) constants would save about five multiplies against two complex divisions, a complex square root, two complex exponentials, an `Atan2` and a `Log` per phi (tech-lead), and it reshapes `CharacteristicFunction`, which Q-072 moves; `Complex.Sqrt`, `Complex.Exp`, division and `Log1p` stay as they are, no `Math.SinCos` (ENG-44).

**Smile and surface items**
5. `Lab15Smile.Builder` steps. Item j runs its node-set steps (rule 1), then, for j = 10, 20, 40, its 57 strike sums in strike chunks, then the term point; `Computed` counts finished items. `ComputeNext` is the builder run through one item.
6. `Lab15Surface.Builder` (internal) computes rows j = 1..20 (29 inversions each, from the smile's `NodeSets[2j - 1]`) in strike chunks; `Lab15Surface.For` is the builder run to completion. A strike sum over n nodes, with its inversion, costs `(n + StrikeFixedCost) / StrikeNodesPerCharacteristicFunction` phi-equivalents (two engine-internal constants on `Lab15Run`, measured in the review round, rule 15); every step is at least one sum.
7. **Fill.** `Fill(target, maxItems, maxCharacteristicFunctions)` stops between steps once the call has spent at least that many phi-equivalents; its first step always runs; an item may stay unfinished between calls. `Ready` advances only when an item finishes; `Max` stays 41; `maxItems` counts finished items; `Fill(target, maxItems)` has no ceiling and finishes whole items. DEC-566 holds: with a ceiling, a call that finished another item does not start the surface; a call that begins on a surface in progress continues it. On Smile the session passes the drag ceiling while a continuous move is active (`ILab15Computation.IsMoving`, kept equal to `IsContinuousMove` by `OnMoveStarting`, `OnMoveEnded` and `OnOpened`) and the release ceiling otherwise; neither `LabSession` nor `FillPolicy` changes, and Paths ignores both.
8. A partial item is invisible: `Snapshot.Smile` exists from `Ready` 40, `Snapshot.Surface` at 41, all or nothing. `Retarget` to a new grid key discards a partial item and the cached smile and surface (as today); any other change keeps it.
9. After any budget, any chunking and any sequence of updates, the smile, surface, theory and readouts equal a new run's with the final inputs, bit for bit (as ENG-03).

**Theory**
10. `Lab15Theory.CheckPrice`, `CheckTruncationBound` and `AtmVolatility` are computed on first read and memoized in private fields (single owner, no `Lazy<T>`); `FellerLeft`, `FellerRight`, `FellerHolds` and `AverageVariance` stay eager. `Lab15Theory.For` and `Of` give the same values as before, and the lazy members never throw (the parameters are valid by construction), so no failure moves from `Snapshot` into rendering (ENG-04). The theory stores its maturity and check strike; `Equals` compares `_model`, maturity, check strike and every public member, forcing the lazy ones, with `EqualityComparer<T>.Default` (NaN equals NaN, as the synthesized record's), except `AtmVolatility`, which has no value equality as an `Estimate` and is compared by value: the same `IsDefined`, then `Value` by `EqualityComparer<double>.Default` when defined, else `Reason` by record equality (a private helper in `Lab15Theory`; `Estimate` unchanged); `GetHashCode` uses `_model`, maturity and check strike. No production code calls `Equals` or `ToString`.
11. `Lab15Run` keeps one `Lab15Theory` per key (the actual-spot `Lab15Model`, maturity, check strike); a snapshot returns that instance while the key is unchanged and a fresh one when it changes (this replaces "every snapshot is fresh").
12. `Lab15Run` creates its Paths sub-run with `Lab15PathsRun.Unfilled(parameters, seed, theory)` and retargets it with `Retarget(parameters, seed, theory)`, so the Paths tab builds no second theory, on first entry or later (the theory is set in the call that clears its memo); a stand-alone `Lab15PathsRun` still builds its own. An internal `Lab15PathsRun.TheoriesBuilt` counter lets a test see it.
13. A per-key holder (internal, owning the unit-spot model, T and the T grid set or its `Lab15Nodes.Builder`) is created with the grid key and replaced when the key changes. Smile item 40 (`maturity * (40 / 40.0)` is exactly T) and the theory's `AtmVolatility` read the same holder, through `Lab15Theory.Of(parameters, holder)`; a theory keeps the holder it was built with, so one read after any later `Retarget` gives `Lab15Theory.For`'s values. A read while item 40's builder is part-way completes that builder without a budget, and item 40 continues from the finished set, so the set is built once. An `s0`-only change evaluates no grid phi; a model change evaluates the T grid set once, whichever reads it first. A key change drops the holder with the smile. An internal counter `Lab15Run.GridSetsBuilt` counts the sets built.

**Page**
14. On the Smile tab, while `Snapshot.Smile` is null (during a drag, after its release, after a preset, Try this, typed value or link open), on the skew's own condition, the ATM-volatility readout keeps its last value, shown provisional ("≈", muted; UX-43); with no last value it shows "—" without "≈"; a held undefined value keeps its "—" and its reason, unmarked, as the skew. The rule is on `Lab15ReadoutRoll.Set` (a Smile snapshot with no smile); the page shows the "≈" where its readout cadence refreshes a provisional frame, as for the skew (during a drag), and the cadence is not changed. Its target and its reason read nothing from the theory while held, and `CanBeProvisional(AtmVolatility)` is true, so the readout and the phone strip reserve the "≈" width (UX-41). At `Smile` it tweens to the final value, unchanged. The Feller readouts stay live. Paths is unchanged (DEC-590).
15. `Lab15Session.DragCharacteristicFunctionsPerFrame` (500) and `ReleaseCharacteristicFunctionsPerFrame` (4 000), replacing `SmileCharacteristicFunctionsPerFrame` (1 000, DEC-565), and the two constants of rule 6 (60 and 130, replacing 20 and 100: measured at x6 12.0 us per phi, 0.20 us per strike-sum node, 27-30 us per inversion) are set by measurement in the review round and recorded in *Review*. The drag ceiling is the largest of 500, 400 and 250 that keeps both corners' drag frame p95 at most 33 ms. The release ceiling is the largest of 4 000 and 2 000 whose corner release frames stay at most 100 ms (ENG-62) and that meets rule 16's release gates; it is not raised above 4 000 without a measured corner release-frame p95 at most 100 ms. Any value is correct, since any chunking gives the same values (rule 9). A frame that advances no item is legal; the next frame resumes (decided by tech-lead, DEC-591).

**Performance** (x6, Release publish, Chrome, Q-029's method, median of 3, `test/Quant/perf/measure.mjs`)
16. Gated: `l15-drag-s0-default` frame p95 at most 33 ms; `l15-drag-xi-corner-t3` and `l15-drag-xi-corner-t01` frame p95 at most 33 ms at the drag ceiling; `l15-drag-xi-default` release to final draw at most 500 ms; the corners' release to final draw no worse than `main`'s in the same session, with 5% or the repeats' observed spread, whichever is larger, recorded; the corners' release-frame p95 at most 100 ms (ENG-62). Not gated, a named residual "LAB15 drag draw floor": `l15-drag-xi-default` frame p95 at most 33 ms, which the draw, style and layout floor (about 13-15 ms plus 16 ms; the s0 drag, which fills nothing, has p50 13) puts out of reach of any fill budget; it is gated as no worse than `main`'s in the same session. If the corner release still misses its gate at 4 000, the miss is a residual under DEC-180 with Q-069 R1-4, and the spec does not go back again.
17. New cases `l15p-drag-xi-default` and `l15p-drag-s0-default` (100 paths, 252 steps) target frame p95 at most 33 ms. The review round measures a per-frame breakdown (theory, preview fill, fold and snapshot, draw) on `main` and on the branch in the same session. Paths reads `AtmVolatility` and `CheckPrice` every frame and an xi drag changes the grid key every frame, so only rule 12 (one theory, not two) is expected to help; a miss that remains is recorded with the breakdown as a residual naming the theory; the caps do not change. The matrix stays under about one hour (3 repeats, x6 only).
18. Bit identity is proved in process, as `BlackScholesTests` and `Lab01RunTests` do, not by recorded constants (`libm` differs between the Windows developers and the Ubuntu CI pool): a test-only `Lab15V1Reference` holds a frozen copy of today's node-set build and phi, and every split or shared path equals it by `BitConverter.DoubleToInt64Bits`. WASM is argued by construction (the same operation sequence), not tested. Corner cases run on single items (items 1, 2 and 40, surface row 1 from item 2's set); only the defaults run whole, at the cost of 7 973 phi.

## Acceptance

```
Kmg.Lumini.Quant.LabEngine.UnitTests
- Lab15NodesTests.Builder_AnyBudget_SameAbscissasWeightsValuesAsReference        (3; defaults, grid and strike sets)
- Lab15NodesTests.Builder_CappedCorner_SameTruncationBoundAndCount               (3; one corner set)
- Lab15NodesTests.Builder_BudgetBelowOneUnit_StillAdvances                       (2)
- Lab15SmileTests.Builder_AnyBudget_SameValuesAsReference                        (5; one smile item stepped)
- Lab15SurfaceTests.Builder_AnyStepSizes_RowsBitIdenticalToReference             (6; corner row 1)
- Lab15RunTests.Fill_BudgetSplitsMaturityItem_ValuesBitIdenticalToReference      (5, 9, 18)
- Lab15RunTests.Fill_BudgetSplitsSurfaceRow_BitIdenticalToReference              (6, 9, 18; corner row 1)
- Lab15RunTests.Fill_StoppedMidItem_ReadyUnchanged                               (7)
- Lab15RunTests.Fill_NoCeiling_FinishesWholeItems                                (7)
- Lab15RunTests.Fill_CeilingAfterFinishedItem_DoesNotStartSurface                (7, DEC-566; replaces Fill_CharacteristicFunctionCeiling_StopsBetweenItemsAndCompletesTheStartedOne)
- Lab15RunTests.Fill_SurfaceInProgress_ContinuesInNextCall                       (7)
- Lab15RunTests.Fill_CeilingMidSurface_StopsAfterWeightedStrikeSums              (6, 7)
- Lab15RunTests.Fill_MaxItemsWithPartialItem_CountsFinishedItemsOnly             (7)
- Lab15RunTests.Snapshot_PartialItem_SmileAndSurfaceNull                         (8)
- Lab15RunTests.Retarget_ModelChangeMidItem_DiscardsPartialItem                  (8)
- Lab15RunTests.Retarget_NonModelChangeMidItem_KeepsPartialItem                  (8)
- Lab15RunTests.Fill_AnyChunkingAndUpdates_EqualsNewRunWithFinalInputs           (9; defaults)
- Lab15RunTests.Snapshot_SameTheoryKey_SameTheoryInstance                        (11; replaces Snapshot_EachCall_ReturnsFreshObjects)
- Lab15RunTests.Snapshot_ChangedKey_NewTheory                                    (11)
- Lab15RunTests.Snapshot_TheoryReadAfterKeyChange_SameBitsAsFor                  (10, 13)
- Lab15RunTests.Theory_ReadWhileItem40Partial_CompletesSharedSetOnce             (13, via GridSetsBuilt)
- Lab15RunTests.Retarget_ModelChange_TGridSetBuiltOnce                           (13)
- Lab15RunTests.Retarget_S0Change_BuildsNoGridSet                                (13)
- Lab15RunTests.Retarget_GridKeyChange_DropsGridSetHolder                        (13)
- Lab15PathsRunTests.FirstEntryAndRetarget_WithRunTheory_BuildNoSecondTheory     (12, via TheoriesBuilt)
- Lab15PathsRunTests.Snapshot_StandAlone_BuildsOwnTheory                         (12, via TheoriesBuilt)
- Lab15TheoryTests.CheckPrice_FirstRead_SameBitsAsEager                          (10)
- Lab15TheoryTests.AtmVolatility_FromSharedHolder_SameBitsAsFor                  (10, 13)
- Lab15TheoryTests.Equals_LazyMembersReadOrNot_Equal                             (10)
- Lab15TheoryTests.GetHashCode_EqualTheories_Equal                               (10)

Kmg.Lumini.Quant.Web.UnitTests
- Lab15ReadoutRollTests.AtmVolatility_SmileNotReady_HoldsLastValueProvisional    (14; changes the held-frame part of Readouts_AreAtmSkewAndFeller)
- Lab15ReadoutRollTests.AtmVolatility_HeldUndefined_KeepsReasonUnmarked          (14)
- Lab15ReadoutRollTests.AtmVolatility_NoLastValue_ShowsDashNotApprox             (14)
- Lab15ReadoutRollTests.AtmVolatility_SmileReady_ShowsFinalValue                 (14)
- Lab15ReadoutRollTests.AtmVolatility_HeldReadsNothingFromTheory                 (14)
- Lab15ReadoutRollTests.CanBeProvisional_AtmVolatility_True                      (14)
- Lab15ReadoutRollTests.AtmVolatility_PathsTab_Unchanged                         (14)
- Lab15ReadoutRollTests.Feller_SmileNotReady_StaysLive                           (14)
- Lab15RunComputationTests.Fill_FrameBudget_StopsMidItemAndResumes               (7, 15)
- Lab15SessionTests.Frame_StoppedMidItem_RequestsNextFrame                       (15)
```

Rules 16 and 17 and the two constants of rule 15 are measurements in the review round, not unit tests: the `l15-` and `l15p-` cases, the breakdown and the constants are recorded in *Review*. Corner checks run on single items (rule 18).

## Architecture docs at merge

- `quant/labs/lab15-heston-and-stochastic-volatility.md`: *Files and types* (the builders and the holder); *Characteristic function and price* (unchanged: no per-phi change); *Paths run: check, histogram and updates* (the theory comes from the run); *Work items, cache and updates* (steps, the new Fill wording, the lazy shared theory, the shared T grid set, item 41 staged); *The session and the fill* and *Panel and readouts* (the ATM hold, the two constants and their measured values); *Engine tests* (bit-identity and golden tests); *Current state* (close the ENG-61 item, name the corner release residual).
- `quant/status.md`: close the LAB15 engine follow-up item; add the corner release residual if it stays.
- `docs/Quant/spec/07-decisions.md`: DEC-589, DEC-590 (at /spec); DEC-565 revised with the measured ceiling, its phi-equivalent unit and the two strike constants; `docs/Quant/spec/08-open-questions.md` unchanged.

## Plan

Inside out: the node-set builder and the frozen reference first, then the smile and surface steppers on it, then the run that composes them. The lazy theory and the readout hold do not need the builder, so they run beside it. The baseline and the final numbers are the review round's, not a task's.

1. **Builder and reference.** `Lab15Nodes.Builder` (rules 1-3), `ForGrid`/`ForStrike` as its run to completion; the test-only `Lab15V1Reference` (rule 18), a frozen copy of today's node-set build and phi, in the LabEngine test project.
2. **Lazy theory.** `Lab15Theory`'s lazy members, the stored maturity and check strike, hand-written equality (rule 10). `Of(parameters)` keeps its signature.
3. **ATM hold.** `Lab15ReadoutRoll` and `Lab15Readouts.razor` (rule 14).
4. **Perf cases.** `l15p-drag-xi-default` and `l15p-drag-s0-default` in `test/Quant/perf/measure.mjs` (rule 17), by the existing `l15p-` helpers.
5. **Surface stepper.** `Lab15Surface.Builder`, `For` as its run to completion, the weight constants' declarations (rule 6).
6. **Smile stepper.** `Lab15Smile.Builder` stepping (rule 5), `ComputeNext` as one item.
7. **The run.** `Lab15Run`: the new `Fill` (rules 7-9), item 41 on the surface stepper, the theory per key, the grid-set holder and `Lab15Theory.Of(parameters, holder)` (rules 11, 13), the Paths seam (rule 12), the counters and the changed doc comments; the Web run-computation and session tests.
8. **Drag and release ceilings** (review round, DEC-591). `ILab15Computation.IsMoving`, two ceilings on `Lab15RunComputation`, `Lab15Session`'s `OnMoveStarting`, `OnMoveEnded` and a new `OnOpened`, the two constants renamed, the strike constants 60 and 130; the six tests below.

## Tasks

- [x] 1. `Lab15Nodes.Builder` and `Lab15V1Reference` - ships Lab15NodesTests.Builder_AnyBudget_SameAbscissasWeightsValuesAsReference, Builder_CappedCorner_SameTruncationBoundAndCount, Builder_BudgetBelowOneUnit_StillAdvances - Depends on: none
- [x] 2. Lazy `Lab15Theory` with equality - ships Lab15TheoryTests.CheckPrice_FirstRead_SameBitsAsEager, Equals_LazyMembersReadOrNot_Equal, GetHashCode_EqualTheories_Equal - Depends on: none
- [x] 3. ATM readout holds on the skew's condition - ships Lab15ReadoutRollTests.AtmVolatility_SmileNotReady_HoldsLastValueProvisional, AtmVolatility_HeldUndefined_KeepsReasonUnmarked, AtmVolatility_NoLastValue_ShowsDashNotApprox, AtmVolatility_SmileReady_ShowsFinalValue, AtmVolatility_HeldReadsNothingFromTheory, CanBeProvisional_AtmVolatility_True, AtmVolatility_PathsTab_Unchanged, Feller_SmileNotReady_StaysLive - Depends on: none
- [x] 4. `l15p-drag-xi-default` and `l15p-drag-s0-default` perf cases (no unit tests; a case runs and reports) - Depends on: none - Mechanical: yes
- [x] 5. `Lab15Surface.Builder` and the weight constants - ships Lab15SurfaceTests.Builder_AnyStepSizes_RowsBitIdenticalToReference - Depends on: 1
- [x] 6. `Lab15Smile.Builder` stepping - ships Lab15SmileTests.Builder_AnyBudget_SameValuesAsReference - Depends on: 1
- [x] 7. `Lab15Run` fill, shared theory and grid-set holder, Paths seam - ships every other Lab15RunTests, Lab15PathsRunTests, Lab15TheoryTests.AtmVolatility_FromSharedHolder_SameBitsAsFor, Lab15RunComputationTests and Lab15SessionTests name of *Acceptance*; replaces `Fill_CharacteristicFunctionCeiling_StopsBetweenItemsAndCompletesTheStartedOne` and `Snapshot_EachCall_ReturnsFreshObjects` - Depends on: 1, 2, 5, 6
- [x] 8. Drag and release ceilings (rules 7, 15) - ships Lab15RunComputationTests.Fill_WhileMoving_StopsAtDragCeiling, Fill_AfterRelease_StopsAtReleaseCeiling, Fill_OnPaths_IgnoresCeilings, Lab15SessionTests.OnMoveStarting_SetsComputationMoving, Release_ClearsComputationMoving, Open_ClearsComputationMoving; replaces `SmileCharacteristicFunctionsPerFrame` - Depends on: 7

Wave 1: 1, 2, 3, 4 - Wave 2: 5, 6 - Wave 3: 7 - Wave 4 (added in the review round): 8

No migration, no SDK contract change, no deployment order. Task 7 touches the most (about 9 files, under 900 lines): `Lab15Run`, `Lab15PathsRun`, `Lab15Theory` (the `Of` overload), the holder, `Lab15Snapshot`'s comment, four test files.

## Review

Not reviewed by `code-reviewer` or `security-reviewer`: review=none (owner's default); the range touches only LabEngine, Web pages and a perf script, so `security-reviewer` is not selected. Whole solution at the review round: 10 724 tests pass, RepoLint `check` passes. The spec's own review round is the measurement (rules 15-17).

**Measurement** (x6, Release publish in Production, Chrome 157 headless, `measure.mjs`, 3 invocations, median; `main` f8fbc984 against branch 4bf22377 in the same session; ms). Final: drag 500, release 4 000, strike constants 60 and 130 (12.0 us per phi, 0.20 us per strike-sum node, 27-30 us per inversion).

| Case | Frame p50 / p95 main | Frame p50 / p95 branch | Release to final main | Release to final branch | Release-frame p95 main / branch |
|---|---|---|---|---|---|
| `l15-drag-s0-default` | 15.0 / 38.2 | 14.6 / 32.7 | 432 | 480 | 39 / 47 |
| `l15-drag-xi-default` | 43.0 / 60.6 | 23.8 / 42.7 | 437 | 356 | 115 / 130 |
| `l15-drag-xi-corner-t3` | 316.5 / 362.6 | 12.1 / 31.7 | 6 107 | 6 395 | 252 / 72 |
| `l15-drag-xi-corner-t01` | 260.2 / 297.1 | 11.7 / 32.3 | 4 388 | 4 929 | 250 / 72 |
| `l15p-drag-xi-default` | 5.3 / 105.2 | 5.4 / 100.2 | 671 | 275 | 132 / 131 |
| `l15p-drag-s0-default` | 12.9 / 79.0 | 12.5 / 74.3 | 272 | 279 | 91 / 88 |

An earlier round at one ceiling of 1 000 failed the drag p95 at the corners (49 and 48) and doubled the corner release (10.7 s, 8.6 s); a release ceiling of 2 000 lowers the corner release-frame p95 to about 38 but breaks the xi-default release (548) and does not shorten the corner release, so 4 000 stays.

| Gate (rule 16, 17) | Result |
|---|---|
| s0-default drag p95 <= 33 | met, 32.7 (no headroom) |
| corner t3, t01 drag p95 <= 33 | met, 31.7 and 32.3 (one t3 repeat at 35) |
| xi-default release <= 500 | met, 356 (352-385) |
| corner release no worse than `main` (5% or the spread) | t3 met (+4.7%, spread 9%); t01 not met (+12.3% against 4.7%) |
| corner release-frame p95 <= 100 | met, 72 and 72 (longest single frame 110-113) |
| xi-default drag p95 no worse than `main` | met, 42.7 against 60.6 |
| Paths default drag (rule 17) | residual: p95 100 and 74 against 105 and 79 |

| ID | Severity | Where | Problem | Disposition |
|---|---|---|---|---|
| R1-1 | blocker | `Lab15Session` single ceiling | no one ceiling met drag p95 and release; corner release doubled | decided by tech-lead (DEC-591): drag and release ceilings, task 8; fixed |
| R1-2 | major | corner t01 release to final draw | +12.3% against `main` (4 929 against 4 388), not a chunking effect (same at 2 000) | residual under DEC-180 with Q-069 R1-4 (rule 16), no second return |
| R1-3 | major | `l15-drag-xi-default` drag frame p95 | 42.7 against 33 | residual "LAB15 drag draw floor" (rule 16): no fill budget reaches it, the s0 drag with no fill has p50 13 |
| R1-4 | major | Paths default drag | p95 100 and 74 against 33; one ~100 ms heavy frame per update | residual (rule 17): `ForStrike` and `ForGrid` read every Paths frame; no per-frame breakdown separable by the sampler; caps unchanged |
| R1-5 | minor | xi-default release-frame p95 | 130 against 115 on `main` | not gated; recorded |

Residuals go to `docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md`, *Current state*.

## Open questions

- One spec or two, and where the move to the LabEngine root goes: two; the move goes in Q-072. Decided by tech-lead (DEC-589): only the selector needs the types outside LAB15, and both edit `Lab15Nodes`/`Lab15Heston`.
- Splitting an item bit-identically: a resumable node-set builder (tail checks, then panels), no sharing of tail checks (no node equals a breakpoint), only the constants hoisted. Default proposed by tech-lead; reversible, internal.
- The surface: item 41 resumable inside the run, `Max` stays 41, the surface all or nothing, a phi-equivalent weight. Decided by tech-lead: `Max` 60 would lift `SmileWorkWarningLevel` to 30 000, above Paths' 25 200 (DEC-581).
- Lazy theory: lazy members, a theory per key, shared with the Paths run, one T grid set. Decided by tech-lead (the supplier seam proposed, reversible).
- Does the ATM readout hold: yes, on the skew's condition (Smile tab, smile not ready), after release and discrete changes too. Decided by product-owner (DEC-590 as refined): ENG-61 is a requirement, ENG-14 and UX-43 give the mechanism, the row stays consistent.
- Targets and the ceiling: rules 16-17; the ceiling is measured. Decided by tech-lead (DEC-565 method); the corner's release stays a residual (DEC-180).
- Tier: 2. Decided by tech-lead.
- Equality of an `Estimate` member (task 2 stopped on it): by value in a private helper, `Estimate` unchanged. Decided by tech-lead: `Estimate` is shared by every lab, and a reference comparison would make the test an identity check.
- Measured gates (review round 1): no single ceiling met the drag p95 and the release gate; tech-lead split it into a drag and a release ceiling and turned the xi-default frame p95 into a no-worse-than-main gate with a named residual (DEC-591, rules 7, 15, 16, task 8).
- Review (2026-11-09, spec-reviewer and tech-lead): per-key holder (stale theories), in-process bit reference (no recorded hashes), Outcome limited to Smile, both release and drag gates in the budget, `(n + c) / W` weight, equality over stored fields, rule 4 conditional, engine-internal constants. All accepted.
