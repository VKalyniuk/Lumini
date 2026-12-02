# Q-032 - Labs without progress

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine` parameters and link; `Kmg.Lumini.Quant.Web` lab session and playback)
- **Architecture docs:** docs/Architecture/quant/lab-framework.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it changes what the public lab link means (when `t` is written and read, ENG-40) and the
base types every lab page runs on (`LabDefinition`, `LabLink`, `Playback`, `LabSession`). No lab
changes behaviour: LAB01-LAB09 keep their links and sessions.

Part of the LAB09-LAB12 set (decided by tech-lead): Q-030/Q-031 LAB09, **Q-032** (this spec),
Q-033..Q-036 LAB10, Q-037/Q-038 LAB11, Q-039/Q-040 LAB12. Q-032 merges before Q-033's code starts;
Q-033, Q-037 and Q-039 reference its members as *(Q-032)*. Decisions of this spec are DEC-266..270;
an unused number stays unused.

## Problem

Doc 02 says "Deterministic labs (LAB11, LAB12, parts of LAB10) have no playback; they are purely
live", and doc 03 says "Deterministic labs have no progress". The base types assume every lab has
progress bounded by one Integer parameter:

- `LabDefinition` (`Parameters/LabDefinition.cs:11-19`) has a required `SizeParameterId`; the
  tests' `LabDefinitionInvariants.AssertHold` requires it to name an always-applying Integer.
- `LabLink.Format` (`Links/LabLink.cs:46`) bounds progress by `values[lab.SizeParameterId]` and
  writes `t` whenever progress is not 0; `Parse` reads `t` for every lab and
  rejects a malformed one.
- `LabSession` sets `Playback.Max = SizeOf(Parameters)` on open (`OpenFrom`) and clamps
  it on every change (`ApplyValues`); progress enters the computation key, the fill plan
  and the snapshot (both `Refresh` overloads); `CanonicalQuery` writes `Playback.Progress`
  (`LabSession.cs:265`); `ApplyTryThis` moves progress.
- A lab whose progress exists only for some values (LAB10: none on its price tab, paths on its Monte
  Carlo tab, `round(252 T)` steps on its hedging tab, none there when `T = 0` or `sigma = 0`) cannot
  be expressed: the bound is one parameter, never a function of several, never "none".

The doc comment `LabSession.cs:73` still says "The session LAB02-LAB04 share"; it is LAB02-LAB09.
The doc comment at `LabSession.cs:160` says `Max` is always the lab's size; without progress it is
the work-item count.

## Outcome

- A `LabDefinition` states its progress bound per value set, which may be "none":
  `ProgressMaxOf(values)` returns the bound or `null`. A definition built as today returns
  `values[SizeParameterId]`, so LAB01-LAB09 are unchanged.
- A link of a state with no progress never carries `t`; a `t` in such a link is ignored like an
  unknown key (ENG-42), never rejected.
- A `LabSession` whose current values have no progress pins its playback at the end:
  `HasProgress` is false, the progress used for the key, the fill and the snapshot is the run's
  `Max`, `Advance` adds nothing, a Try this sets no progress, and the canonical query has no `t`.
  The run's `Max` counts work items, so `FillPolicy` still slices the fill, a continuous move still
  draws provisional frames (ENG-14), and a long recompute never blocks a frame.
- A session moves between "progress" and "no progress" when its values do (LAB10's tab), by one
  rule (*Domain*, rule 8).
- No user-visible change: every LAB01-LAB09 link, session and host test passes unchanged.

## Out of scope

- **Any lab's use of the mode**: LAB10 (Q-033..Q-036), LAB11 (Q-037/Q-038), LAB12 (Q-039/Q-040),
  including each lab's work-item unit, hiding its playback bar and per-tab progress memory.
- **Razor and `PreviewPolicy`**: no changes; hiding the bar, shortcuts and card play and showing
  the partial notice are each consumer's (C2, C5, C6); rule 9's re-pin bounds a slip to one frame.
- **ENG-04's partial mark on LAB01-LAB09**: no page renders `IsPartial` or `FailureReason` today
  (only `keepRunning` reads it) - a pre-existing gap, a follow-up spec, not this one.
- **The meaning of `ProgressUnit`**: unchanged, a descriptive string; a lab with a bound function
  documents its own units.
- **ENG-62's Step/scrubber budgets** for labs without progress: there is no Step or scrubber.

### Requirements on consumers (Q-033, Q-035, Q-036, Q-037, Q-038, Q-039, Q-040)

- **C1.** A lab without progress for some values sets `SizeParameterId` to `null` or a
  `ProgressBound`; its `SizeOf(parameters)` is a pure function of the parameters that never reads
  the computation, equal to `ProgressMaxOf(values)` when that is not null (rule 7) and otherwise to
  the `Max` the run reports after `Retarget(p, seed)` for every seed (rule 7a); with no progress
  `ItemsPerUnit` is the items one work item costs. Its session tests assert
  `SizeOf_EqualsComputationMaxAfterRetarget` over `ReachableStates`.
- **C2.** Its page renders `LabPlaybackBar` and handles the Space, ArrowRight, Home and End playback
  shortcuts only while `Session.HasProgress` is true; with no progress the no-script and prerendered
  page shows no playback bar either.
- **C3.** Its run's `Retarget` computes nothing (`ILabComputation.cs`); its `Fill` is sliceable in
  work items, so ENG-61's 500 ms full-result bound is met by slicing, not by one frame.
- **C4.** Its presets and Try this need no progress: a Try this whose state has no progress uses
  `ProgressDirective.Keep` (rule 4 ignores it either way; the invariant keeps the data honest). A lab clears any per-session
  progress memory in `OnOpened`.
- **C5.** Its card and hero preview a state without progress as the completed still (DEC-267): no
  card play on hover or focus, no `CardPreviewSlot.Shared` claim, no hero Play/Replay button, no
  `t` in the hero link.
- **C6.** Its page shows ENG-04's partial mark without a bar as an inline `LabNotice` above the
  stage (DEC-268), "Partial result: <reason>. Showing the last complete view; change a value to try
  again.", `role="status"`, not dismissible, while `IsPartial`; the lab spec writes the reasons,
  fallback "the calculation could not finish for these values".

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public members below and the link rule.
Q-003's argument rules hold: invalid arguments throw `ArgumentException` or
`ArgumentOutOfRangeException`.

| Type | Change |
|---|---|
| `LabDefinition` (LabEngine) | positional `SizeParameterId` becomes `string?`; new init property `Func<ParameterValues, int?>? ProgressBound { get; init; }` (default `null`; a static, pure lambda - the record's equality compares it by reference); new method `int? ProgressMaxOf(ParameterValues values)`; at most one of `SizeParameterId` and `ProgressBound` is set |
| `LabLink` (LabEngine) | `Format` and `Parse` read the bound through `ProgressMaxOf` (rules 2, 3); signatures unchanged |
| `Playback` (Quant.Web) | new method `void Pin(int max)` |
| `LabSession<...>` (Quant.Web) | new `public bool HasProgress { get; }`; new `protected virtual int ProgressAfterChange(ParameterValues from, ParameterValues to, int? progress) => progress ?? 0`; the progress rules below; doc comments at lines 73 (LAB02-LAB09) and 160 (`Max` is the work-item count without progress) |

## Domain

No aggregate, persistence or migration; `EngineVersion.Current` stays 1 (no generated value
changes).

### LabEngine

1. **`ProgressMaxOf(values)`**: `values` null throws `ArgumentNullException`. When `ProgressBound`
   is set it returns `ProgressBound(values)`; else, when `SizeParameterId` is not null, it returns
   `(int)values[SizeParameterId]`; else `null`. A negative bound throws
   `InvalidOperationException` (a definition defect). It validates nothing else and allocates
   nothing beyond what the bound does.
2. **`LabLink.Format(lab, values, seed, progress)`**: after the validity check, `bound =
   lab.ProgressMaxOf(values)`. With `bound` null, `progress` must be 0 (else
   `ArgumentOutOfRangeException`) and no `t` is written. Otherwise `progress` must lie in
   `0..bound` (else `ArgumentOutOfRangeException`, as today) and `t` is written when not 0.
3. **`LabLink.Parse(lab, query)`**: `t` is read as today, then, after the values are resolved, when
   `lab.ProgressMaxOf(values)` is null the result's progress is 0 and `t` is dropped from the
   rejected keys whatever its text (ignored as unknown, ENG-42); `ProgressMaxOf` is evaluated on the
   values `Parse` returns, after its own fallback for invalid values. Otherwise unchanged: progress kept
   as given, the caller clamps. `Parse(Format(x, s, t))` round-trips for every valid state, with
   or without progress.
4. **Invariants** (`LabDefinitionInvariants.AssertHold`, tests): `SizeParameterId` is null or names
   an always-applying Integer parameter (as today); `SizeParameterId` and `ProgressBound` are not
   both set (one meaning per definition; decided by tech-lead); for every reachable state (`ReachableStates`)
   `ProgressMaxOf` is null or at least 0; a Try this whose resulting state has no progress has
   `ProgressDirective.Keep` (C4) - checked as `tryThis.ApplyTo(s)` for every reachable `s`, as the
   existing loop does.

### Quant.Web

5. **`Playback.Pin(max)`**: `max` negative throws. `Max = max`, `Progress = max`, the state
   `Completed`, the failure reason cleared and timing reset - a move by the session, like `Seek`
   (`Playback.cs:30`), so a failed no-progress state leaves `Failed` on the next values change and
   fails again through `Fail()` if the new inputs fail (decided by tech-lead).
6. **`HasProgress`** is `ProgressMaxOf(Values) is not null`, held in a private field set on open and
   on every change of `Values` (not recomputed per read; `CanonicalQuery` is read on every render).
7. **Size agreement**: while `HasProgress`, `SizeOf(Parameters)` must equal `ProgressMaxOf(Values)`;
   on open and on every values change, in every build, a mismatch throws
   `InvalidOperationException` (a lab defect). It is checked before any state changes - `OpenFrom`
   and `ApplyValues` compute `ParametersFrom(next)`, `SizeOf` and `ProgressMaxOf(next)` first and
   assign only after the check, so a throw leaves the session as it was - and never inside the
   `try` blocks of either `Refresh`, where `IsComputationError` would swallow it as ENG-04
   (decided by tech-lead).
7a. **Work agreement without progress**: both `Refresh` overloads split today's `try` in two:
   `RetargetIfChanged` in the first (its catch as today); then, outside any `try`, when
   `!HasProgress` and `Computation.Max != Playback.Max`, `InvalidOperationException` naming the
   lab and both numbers (a lab defect, never ENG-04); then plan, fill and view in the second `try`
   with today's catch (decided by tech-lead).
8. **Open and change** (decided by tech-lead; the entering default by product-owner, DEC-266):
   - **open**: no progress: `Playback.Pin(SizeOf(Parameters))` (a new `Playback`, speed kept as
     today; a link's `t` was already dropped by rule 3); progress: unchanged (the link's `t` wins;
     open seeks or runs to end).
   - **every values change** calls `ProgressAfterChange(from, to, progress)`, `progress` being
     `Playback.Progress` before the change, or `null` when `from` had no progress - into, out of and
     between no-progress states, so a lab can save the outgoing state's progress and restore it
     later (LAB10's per-tab memory). Then:
     (a) `to` has no progress: `Pin(size)`, which clears `Failed` (rule 5); the hook's return is
     ignored;
     (b) otherwise `r = Math.Clamp(hook, 0, size)`; when `from` had progress and
     `r == Math.Min(progress, size)`, only `ClampTo(size)` when `Playback.Max != size` - today's
     path, so LAB02-LAB09 behave as now and a failed playback stays failed (`Playback.cs:217`);
     (c) otherwise `ClampTo(size)`, then `Seek(r)`, which clears `Failed` (a seek, `Playback.cs:30`).
   - The base hook returns `progress ?? 0`: entering progress lands on 0, `ready` - the state the
     new canonical link opens (ENG-40, DEC-29, ENG-03). A lab overrides it only to restore progress
     the learner already built in this session; a first entry is always 0 (DEC-266).
9. **Progress in the key**: with no progress `Playback.Progress == SizeOf(Parameters)` holds after
   every open and change (rules 5, 8), so the existing key, fill plan, `View`, `TakeComplete` and
   `TakeProvisional` need no branch: the target is `Max`, the frame is `Final` once the run is
   complete and `Provisional` during a continuous move (FillPolicy unchanged). An outside move (a
   preview's `Restart`/`Play`, a stray bar) is undone before the key is read: `Advance` and both
   `Refresh` overloads first call `Pin(size)` when `!HasProgress` and `Progress != Max` or the state
   is `Playing`, `size` held from the last open or change (decided by tech-lead). `Playback`
   itself gets no pinned flag.
10. **`Advance`** re-pins (rule 9) and returns 0 before calling `Playback.Advance` (which would run `ClampTo(SizeOf)`,
    `Playback.cs:107-110`) and touches no playback state when `HasProgress` is false.
11. **`ApplyTryThis`**: the values apply (rule 8); `tryThis.ProgressAfter` is evaluated, and its
    directive applied, only when `HasProgress` is true after the change (otherwise `SizeOf` is the
    work count and `End` would mean the work max).
12. **`CanonicalQuery`** passes `HasProgress ? Playback.Progress : 0` to `LabLink.Format`;
    `ShareUrl` follows.
13. **LAB01-LAB09**: `SizeParameterId` stays set, no `ProgressBound`. LAB01 runs on its own
    `Lab01Session`, not `LabSession`, so only rules 1-4 reach it; for LAB02-LAB09 `HasProgress` is
    always true, so rules 6-12 reduce to today's code paths; no existing test changes except the invariant helper.

## Acceptance

A test-only definition `ModeLab` (in each test project that needs it): a Choice `mode` (`none`,
`size`, `bound`), an Integer Size `n` 1..1 000 default 10 applying when `mode = size`, a Real Model
`x` 0..3 default 1, `SizeParameterId: null` (its `n` does not always apply), and `ProgressBound = mode none -> null, size -> n, bound -> x == 0 ? null :
(int)Math.Round(252 * x)` (LAB10 tab C's shape). In Quant.Web a `ModeSession` over a fake
`ILabComputation` whose `Max` is the work-item count (`50` with no progress) and whose `Fill` fills
at most `maxItems`, as the existing sessions' failure fakes do. Sizes small (08).

```
Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- ProgressMaxOf_SizeParameterOnly_IsItsValue                          (every LAB01-LAB09 definition at its defaults)
- ProgressMaxOf_NoSizeAndNoBound_IsNull
- Invariants_SizeParameterAndBound_BothSet_Fail
- Invariants_SizeParameterNotAlwaysApplying_Fail
- ProgressMaxOf_BoundOfSeveralValues_FollowsThem                     (ModeLab bound: x 1 -> 252, x 0 -> null)
- ProgressMaxOf_NegativeBound_Throws
- ProgressMaxOf_NullValues_Throws
- ModeLab_DefinitionInvariants_Hold
- Invariants_TryThisWithoutProgress_MustKeep                         (an End on a no-progress state fails AssertHold)

LabLinkFormatTests                                                     (Links/)
- Format_NoProgress_WritesNoT
- Format_NoProgressWithNonZeroProgress_Throws
- Format_Bound_ProgressAboveBound_Throws
- Format_Bound_WritesTWithinBound
- Format_EveryLab01To09Defaults_Unchanged                            (golden queries as today)

LabLinkParseTests                                                      (Links/)
- Parse_NoProgress_IgnoresTWithoutRejecting                          (t=5, t=abc, t=-1)
- Parse_Progress_KeepsTAsToday
- Parse_ModeLabEveryMode_RoundTripsFormat
- Parse_ProgressDependsOnParsedValues                                 (mode=none&t=3 -> 0; mode=size&n=20&t=3 -> 3)

Kmg.Lumini.Quant.Web.UnitTests

PlaybackTests
- Pin_SetsMaxAndProgressAndCompletes
- Pin_Failed_ClearsFailed
- Pin_ResetsTiming
- Pin_Negative_Throws

LabSessionProgressModeTests                                            (Labs/; ModeSession)
- HasProgress_FollowsProgressMaxOf
- Open_NoProgress_PinsPlaybackAtWorkMax
- Open_NoProgressLinkWithT_IgnoresTWithoutNotice
- CanonicalQuery_NoProgress_HasNoT
- Advance_NoProgress_AddsNothing
- Refresh_NoProgress_FillsToWorkMaxAndShowsFinal
- Refresh_NoProgressContinuousMove_ShowsProvisionalWhileFilling      (ENG-14)
- Refresh_NoProgressDiscreteChange_HoldsUntilComplete                 (FillPolicy hold cap slices the fill)
- Change_NoProgressSizeChange_StaysPinnedAtNewMax
- Change_EnteringProgress_SeeksToHookValueClamped                    (base 0; override 7; override above size)
- Change_ProgressToProgress_HookReturnsOther_Seeks
- Change_LeavingProgress_HookSeesProgressBefore
- Change_LeavingProgress_PinsAtWorkMax
- Change_ProgressToProgress_BaseHook_ClampsAsToday
- TryThis_NoProgress_IgnoresProgressDirective
- TryThis_EnteringProgressWithEnd_RunsToEnd
- SizeOf_DisagreesWithProgressMaxOf_Throws                           (open and change)
- SizeOf_DisagreesWithProgressMaxOf_LeavesSessionUnchanged
- Failure_NoProgress_KeepsLastResultAndPinnedProgress                 (ENG-04)
- Change_NoProgressToNoProgress_HookGetsNullProgress
- Reopen_NoProgress_KeepsSpeedAndPins
- Change_LeavingProgressWhileFailed_PinsAndClearsFailed
- Change_EnteringProgressWhileFailed_SeeksAndClearsFailed
- Change_ProgressToProgressWhileFailed_BaseHook_StaysFailed
- Advance_NoProgressAfterRestartAndPlay_RepinsAtWorkMax
- Refresh_NoProgressAfterSeek_RepinsBeforeKey
- PreviewCard_NoProgress_StopsAfterOneFrame                          (PreviewPolicy Card)
- Refresh_NoProgress_ComputationMaxDisagreesWithSize_Throws           (both overloads)
- Refresh_NoProgress_ComputationMaxDisagreesWithSize_DoesNotFail
- Refresh_RetargetThrows_StillFailsAsToday
- SizeOf_EqualsComputationMaxAfterRetarget                           (ReachableStates)
```

Every existing test in `Kmg.Lumini.Quant.LabEngine.UnitTests`, `Kmg.Lumini.Quant.Web.UnitTests`
and `Kmg.Lumini.Quant.Bff.IntegrationTests` passes unchanged; only `LabDefinitionInvariants` (a
helper) changes (rule 4).

## Architecture docs at merge

- `quant/lab-framework.md`, a new subsection *A lab without progress* under *Lab-generic and
  per-lab types* (that section is 6.6 KB): `HasProgress`, the pinned playback and re-pin,
  `ProgressAfterChange`, the size and work agreements, consumers' C1-C6; "LAB02-LAB09".
- `01-Solution-Structure.md`, *What a lab runs* (`Parameters/`, `Links/`): `ProgressBound`,
  `ProgressMaxOf`, at most one of `SizeParameterId` / `ProgressBound`, no `t` without progress;
  *Quant frontend: lab-generic and per-lab types*: `HasProgress`, `Playback.Pin`.
- `08-Testing-Strategy.md`: the `ModeLab`/`ModeSession` fixtures.
- Doc 03 (a task; DEC-269, product-owner's wording, DEC-29 unchanged): the *Progress* row "A lab
  state may have no progress (deterministic states: LAB11, LAB12, LAB10's price tab); whether it
  has progress follows from its values."; ENG-04 ends "A state without progress has no playback:
  it is always `completed`, or `failed` after a computation error, and Play, Pause, Restart and
  seeking do not apply to it."; ENG-40's first sentence reads "... and progress `t` if the state
  has progress and it is not 0; an absent `t` opens a state with progress `ready` at progress 0
  (ENG-04) (DEC-29). A state without progress never writes `t`; a `t` in its link, whatever its
  value, is ignored like an unknown key (ENG-42), with no notice, and the state opens
  `completed`."

## Plan

Inside out: the LabEngine definition and link first, then the Quant.Web playback and session on top;
the product spec text in parallel. No `*.Sdk`, no endpoint, no migration, no deployment order, no new
project (no `Lumini.slnx` change; `LabSessionProgressModeTests.cs` is a new file in an existing test
project).

- **One-way door**: the link rule - a no-progress state never writes `t` (task 1). No existing lab
  has such a state, so no published link changes.
- **Order constraint**: Q-032 merges before Q-033's code starts (question 4).
- **Shared files.** `LabDefinition.cs`, `LabLink.cs`, `LabDefinitionInvariants.cs` and the LabEngine
  test files change in task 1 only; `Playback.cs`, `LabSession.cs`, `PlaybackTests.cs` and the new
  `LabSessionProgressModeTests.cs` in task 2 only; doc 03 in task 3 only. `ModeLab` is written once
  per test project (task 1 in LabEngine.UnitTests, task 2 in Web.UnitTests, copied from task 1's).
- **Test sizes**: *Acceptance*'s size rule; a task runs its own test project while working, and the
  solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 3 - Wave 2: 2.

- [x] 1. LabEngine: `LabDefinition` with nullable `SizeParameterId`, `ProgressBound` and
  `ProgressMaxOf` (rule 1); `LabLink.Format`/`Parse` through `ProgressMaxOf` (rules 2, 3); the
  `LabDefinitionInvariants` checks (rule 4); `ModeLab`. Tests: every `LabDefinitionTests`,
  `LabLinkFormatTests` and `LabLinkParseTests` entry in *Acceptance*. **One-way door: the link
  rule.** - Depends on: none
- [x] 2. Quant.Web: `Playback.Pin` (rule 5); `LabSession`'s `HasProgress`, size check, work check
  with the split `Refresh` tries, open/change with `ProgressAfterChange`, re-pin, `Advance`,
  `ApplyTryThis` and `CanonicalQuery` (rules 6-12, 7a); the doc comments at lines 73 and 160;
  `ModeLab`/`ModeSession`. Tests: every `PlaybackTests` and `LabSessionProgressModeTests` entry in
  *Acceptance*; every existing Web and Bff test unchanged. - Depends on: 1
- [x] 3. Doc 03: the *Progress* row, ENG-04 and ENG-40 as worded under *Architecture docs at merge*
  (DEC-269); `docs/.index` regenerated. Mechanical: yes - Depends on: none

## Review

Not reviewed: review=none (owner's default). The range touches only `Kmg.Lumini.Quant.LabEngine`
and `Kmg.Lumini.Quant.Web` C#, which selects no `security-reviewer`.

## Open questions

1. Mode in the existing base or a new base type? The existing `LabSession`, run `Max` in work items - tech-lead: a new base duplicates ~800 lines, `Max = 1` would write `t=1`.
2. How is the bound expressed? `int? ProgressMaxOf(ParameterValues)`, `null` is "none" - tech-lead: LAB10's bound depends on tab, T and sigma.
3. `t` without progress: rejected or ignored? Ignored - tech-lead: ENG-42's unknown-key rule.
4. Split, numbering, merge order? Q-032 alone, DEC-266..270, merged before Q-033's code - tech-lead: one base change for four consumers.
5. `Playback.Pin` or `RunToEnd`? `Pin` - main agent: `RunToEnd` leaves a failed playback (`Playback.cs:30`) and breaks `Progress == Max` (rule 9).
6. Shape of the definition change? Nullable `SizeParameterId` plus optional `ProgressBound` - main agent: existing constructions compile, LAB11/LAB12 need no function.
7. Progress on entering progress? 0, `ready` (rule 8, DEC-266) - product-owner: the state the canonical link opens; End skips the lesson.
8. Hook shape? General `ProgressAfterChange(from, to, progress)` - tech-lead: an entering-only hook cannot save the outgoing tab's progress (precedent `OnMoveStarting`, called before the values change); consumers test every `ReachableStates` state.
9. Size-agreement check? Throw in every build, before state changes, outside the `Refresh` tries (rule 7) - tech-lead: one check per change, WASM ships Release.
10. Review of the drafted shape? Accepted with fixes now in rules 4, 6, 10, 11, 3 and the contracts - tech-lead.
11. Preview of a state without progress? The completed still, nothing plays (C5, DEC-267) - product-owner: doc 02's "no playback"; DEC-33 plays only where there is progress.
12. ENG-04's mark without a bar? One generic inline notice (C6, DEC-268) - product-owner: the existing notices area, one rule for LAB10-LAB12.
13. ENG-40/ENG-04 wording? Amended as under *Architecture docs at merge* (DEC-269) - product-owner: doc 02:39 and doc 03:19 already say "no progress".
14. Enforce the pin against outside moves? The session re-pins before the key (rule 9), plus C5 - tech-lead: `Playback` is public and every preview mutates it.
15. `Failed` across rule 8? Session moves (`Pin`, `Seek`) clear it, a plain clamp keeps it (rules 5, 8) - tech-lead: else a no-progress failure never clears.
16. Work agreement without progress? A runtime check outside the tries (rule 7a) plus C1's test - tech-lead: else `FillPolicy`'s throw is swallowed as ENG-04.

Open: none.
