# Q-019 - Lab session extraction

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web: the LAB02, LAB03 and LAB04 sessions and stage frames, the per-lab controls), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it restructures the session and frame of three shipped lab pages and the controls of four,
so it crosses every lab island's lifecycle; when the tier is unclear the higher one is taken
(CLAUDE.md). It changes nothing a visitor can see or link to.

Second of DEC-100's three specs: Q-018 (LAB05 model, Accepted), **Q-019** (this spec), Q-020 (the
LAB05 page, whose spec is written after this one is accepted and which implements the per-lab
contract below). DEC-100's product requirement: no user-visible change - LAB01-LAB04 behaviour, copy
and every shared or pinned URL are unchanged. By the user's instruction of 2026-10-19 this spec is
designed now and **no code is written** until the user says so: it stops at Accepted and its tasks
wait. Decisions of this spec are DEC-110..DEC-114; they are technical (decided by tech-lead) and are
recorded here, not in `docs/Quant/spec/07-decisions.md`, which holds the product decisions.

## Problem

Quant.Web holds four per-lab copies of the same session, frame and controls code (Q-017 named the
extraction a candidate, `docs/Specs/archive/quant/Q-017-lab04-page.md`, *Out of scope*):

- **Sessions.** `Labs/Lab02/Lab02Session.cs`, `Labs/Lab03/Lab03Session.cs` and
  `Labs/Lab04/Lab04Session.cs` repeat the link, state, playback, key, failure, hold, DEC-54 and
  refresh machinery line for line; LAB04's refresh is LAB03's without the AfterMove lines, and the
  differences are the lab's own rules (affine moves, items per unit, transitions, the product stop,
  the held stack axis). Each declares its own `Lab0xFrameFill` record struct (`Lab02Session.cs:20`,
  `Lab03Session.cs:20`, `Lab04Session.cs:20`) and `Lab0xDrawState` enum (`:23` in each).
- **Stage frames.** `Lab02StageFrame.cs`, `Lab03StageFrame.cs` and `Lab04StageFrame.cs` repeat the
  frame step; they differ in building the chart model (and LAB02's band re-pack while held), and each
  declares a `Lab0xStageFrameResult` (`Lab02StageFrame.cs:17`, `Lab03StageFrame.cs:17`). The draw
  delegate `LabStageDraw` lives in `Labs/Lab01/Lab01StageFrame.cs:10`.
- **Controls.** `Lab01Controls` .. `Lab04Controls` are forwards to `LabControls` over a table of
  `ControlSpec`s. The Uniform stop's constraint lookup (`Lab01Controls.cs:124-136`) is repeated four
  times - in `Lab01Controls`, `Lab02Controls`, `Lab03Controls` and again in `Lab03Session.StopAt`
  (`Lab03Session.cs:323-329`); the product stop exists once (`Lab03Controls.cs:185-189`, over
  `LabControls.ProductStop`, `LabControls.cs:249`).
- **Text.** The DEC-54 strings live in `Text/Lab02Text.cs:244-251` (`AboveLevelCaption`,
  `AboveLevelReason`, `Computing`), which LAB03 and LAB04 alias.

A fifth copy for LAB05 (Q-020) would add one more place where the labs can drift apart in playback,
hold, refresh and failure behaviour. This spec supersedes Q-014's decision (tech-lead) to keep the
sessions per lab (`05-BFF-Topology.md:648-651`): four copies are now the evidence Q-014 waited for.

## Outcome

- One base session, one base stage frame and one control table hold the shared code, with protected
  hooks for each lab's own rules; LAB02, LAB03 and LAB04 run on them; LAB01's controls use the table.
- Every existing session, frame, controls, chart model, readout, link-notice, text and host test
  passes, with test files changed only by the allowed type-token renames.
- A new lab (LAB05, Q-020) implements a stated per-lab contract instead of copying a session.
- Measured at x6 against `main` on the same machine, no gated case is worse than the threshold.
- Nothing a visitor sees, hears or links to changes (DEC-100).

## Out of scope

- **The Razor islands, panels, stages, readouts, SVGs and previews** (DEC-111): they stay per lab;
  each lab's task only renames the moved types in them.
- **LAB01's session and frame** (DEC-112): `Lab01Session` and `Lab01StageFrame` stay as they are;
  LAB01 takes part only through the control table and the `LabStageDraw` file move.
- Chart models, readout rolls, link notices, per-lab text and copy, `LabEngine`, `FillPolicy`,
  `Playback`, `ReadoutCadence`, the stage module.
- A common snapshot interface in LabEngine (none is added).

## Contracts

There is no `*.Sdk`, endpoint, engine type, link key or layout change. The contract is Quant.Web's
types below, all in `src/Quant/Kmg.Lumini.Quant.Web/Labs/`, namespace `Kmg.Lumini.Quant.Web.Labs`
(DEC-110, decided by tech-lead).

### `ILabComputation.cs`

`public interface ILabComputation<TParameters, TSnapshot>` with `int Ready`, `int Max`,
`void Retarget(TParameters parameters, Seed seed)`, `int Fill(int target, int maxItems)`,
`TSnapshot Snapshot(int progress)`, `TSnapshot Provisional(int progress)`. `ILab02Computation`,
`ILab03Computation` and `ILab04Computation` derive from it, **delete the members they inherit**
(`Ready`, `Max`, `Retarget`, `Fill`, `Snapshot`, `Provisional`; re-declaring them would hide the base
members, CS0108) and keep their own extras: LAB02's `Sequences` and `RunningMean`
(`ILab02Computation.cs:23`, `:38`), LAB04's `RunningCoverage`, `RunningUnbiasedVariance`,
`RunningBiasedVariance`. The test fakes implement every member implicitly
(`Lab02SessionTests.cs:673`, `Lab02StageFrameTests.cs:28`, `Lab03SessionTests.cs:706`,
`Lab03StageFrameTests.cs:30`, `Lab04SessionTests.cs:799-842`, `Lab02ChartModelTests.cs:921`,
`Lab04ChartModelTests.cs:602`), so they compile unchanged.

### `LabSession.cs`

- `public readonly record struct LabFrameFill(FillView View, bool ShownChanged, bool IsComplete,
  bool Failed)` replaces `Lab02FrameFill`, `Lab03FrameFill`, `Lab04FrameFill` (same fields).
- `public enum LabDrawState { Result, NotComputed, Computing }` replaces `Lab0xDrawState` (same
  members).
- `public interface ILabFrameSession<TParameters, TResult> where TParameters : class where TResult :
  class`: `IsLive`, `HasResult`, `TResult? Shown`,
  `Parameters`, `Playback`, `int Advance(double timestamp)`, `LabFrameFill Refresh(FillPolicy policy,
  double timestamp)`, `Transition TakePendingTransition()`.
- `public abstract class LabSession<TParameters, TSnapshot, TResult, TComputation> :
  ILabFrameSession<TParameters, TResult>` where `TParameters, TResult : class` and `TComputation :
  class, ILabComputation<TParameters, TSnapshot>`:
  - protected constructor `(LabDefinition definition, TComputation computation, int
    workWarningLevel, string relativePath, string labCode)`; it checks the level is not negative and
    makes **no virtual call**; the derived constructor ends with `Initialise(LinkParseResult link,
    string? appliedQuery)`, which opens, refreshes, and throws "The first {labCode} computation
    failed." when nothing was computed and the run is within the level (as today);
  - the base keeps `definition`, `relativePath` and `labCode` as private fields (`_definition`,
    `_relativePath`, `_labCode`); its private opener is named `OpenFrom(link, appliedQuery, speed)` so
    it does not overload a derived static `Open`; each derived session keeps its own `private static
    readonly LabDefinition Definition` (its static `Open`/`FromLink` and LAB03's `StopAt` read it) and
    deletes its own `ComputationErrorReason`;
  - public members moved from LAB02-LAB04 with the same names and meaning: `const string
    ComputationErrorReason = "computation-error"` (still readable as `Lab04Session.
    ComputationErrorReason`), `Values`, `Parameters`, `Seed`, `Playback`, `TComputation
    Computation`, `WorkWarningLevel`, `Notices`, `LastAppliedQuery`, `LastError`, `IsPartial`,
    `HasResult`, `LabDrawState DrawState`, `DrawPendingReason`, `Complete`, `Shown`, `Ready`,
    `IsLive`, `IsContinuousMove`, `Change` (the AfterMove formula of `Lab03Session`), `abstract long
    WorkTotal`, `ShowsWorkWarning` (`WorkTotal > WorkWarningLevel`), `CanonicalQuery`, `ShareUrl`,
    `Reopen`, `DismissNotice`, `ApplyParameter`, `ApplyTypedValue`, `ApplyPreset`, `ApplyTryThis`,
    `Reset`, `ApplySeed`, `ApplyTypedSeed`, `DragEnd`, `SliderKeyEnd`, `Advance`,
    `TakePendingTransition`, `bool Refresh()` and `LabFrameFill Refresh(FillPolicy, double)` (the
    AfterMove-clearing form of `Lab03Session`, which reduces to LAB04's with no AfterMove);
  - abstract hooks: `TParameters ParametersFrom(ParameterValues values)`, `int SizeOf(TParameters
    parameters)` (the playback maximum), `double UnitsPerSecond`, `int ItemsPerUnit`,
    `IEnumerable<LabNotice> LinkNotices(LinkParseResult link)`, `TResult ResultOf(TSnapshot snapshot,
    TParameters parameters)`, `Transition TransitionBetween(ParameterValues from, ParameterValues
    to)`, `string MessageFor(ParameterDefinition parameter, ParameterCheck check)` (an instance
    method: LAB03's message reads the parameters);
  - virtual hooks, no-op by default: `bool IsContinuous(ParameterDefinition parameter)` (default
    `Class == Model`), `void OnMoveStarting(string id)`, `void OnHeldDragStarting(string id)` (a
    held, Size-class drag starting; no current lab overrides it, LAB05's Q-020 does to hold its Z axis
    during an n drag), `bool ReleasesIntoAfterMove()` (default
    false; the base sets AfterMove and its progress mark), `void OnMoveEnded()` (LAB04's held
    axis), `void OnDiscreteChange()` (LAB02/LAB03 clear their move-began-complete), `void
    OnOpened()`;
  - LAB02 and LAB03 also override `OnMoveEnded` to clear `_moveBeganComplete` on every release, ended
    or not, as their `EndMove` does today (`Lab02Session.cs:663`, `Lab03Session.cs:694`);
  - protected helpers: `IsRunCompleteForCurrentInputs()`, `RequestTransition(Transition
    transition)` (sets the pending transition directly, as LAB04's release `Morph` does at
    `Lab04Session.cs:653-660`, not through `Pending()`), `static string NormaliseQuery(string?
    query)`.
- `DrawPendingReason` reads `LabText.AboveLevelReason` and `LabText.Computing`;
  `LabText.AboveLevelCaption` moves too. `Text/LabText.cs` gains the three constants with their
  current values, and `Lab02Text.AboveLevelCaption`, `AboveLevelReason`, `Computing` become aliases of
  them; `Lab03Text` and `Lab04Text` already alias `Lab02Text` and do not change.

### `LabStageFrame.cs`, `ILabChartModel.cs`, `LabStageDraw.cs`

- `public readonly record struct LabStageFrameResult(bool Drew, int Added, bool KeepRunning,
  FillView View = FillView.Final, bool ShownChanged = false)` replaces `Lab02/03/04StageFrameResult`.
- `public abstract class LabStageFrame<TSession, TParameters, TResult, TModel>` where `TSession :
  class, ILabFrameSession<TParameters, TResult>`, `TParameters : class`, `TResult : class`, `TModel :
  class, ILabChartModel`: protected constructor `(TSession session, FillPolicy policy)`, the derived one
  ending with `BuildHeldIfNotLive()`; public `Session`, `TModel? Model`, `LastDrawMs`,
  `IsDrawRequested`, `RequestDraw`, `LabStageFrameResult Step(double timestamp, StageEnvironment
  environment, LabStageDraw draw)` (the body of `Lab04StageFrame.Step`); abstract `TModel
  BuildModel(TResult shown)` and `TModel NotComputedModel(TParameters parameters, int progress)`;
  virtual `bool RepackHeld(TModel model)`, default false (LAB02's band while held,
  `Lab02StageFrame.cs:177-188`): the base's `DrawHeld` calls it after its `Model is null ||
  _notComputed` guard and ORs its result into the early-return test.
- `public interface ILabChartModel` with `Lab01PackedChart Pack(bool updating = false)` (an interface
  method may return the `readonly ref struct`, `Lab01ChartModel.cs:41`), implemented by the three
  migrated chart models, which already have it (`Lab02ChartModel.cs:674`, `Lab03ChartModel.cs:285`,
  `Lab04ChartModel.cs:377`). `Lab01ChartModel` (`:386`) does not implement it: LAB01's frame is not
  migrated (DEC-112).
- `LabStageDraw` moves unchanged from `Lab01StageFrame.cs:10` to its own file.

### `LabControlTable.cs`

`public sealed class LabControlTable(LabDefinition definition, IReadOnlyDictionary<string,
ControlSpec> specs)`: `Spec`, `SliderPositions`, `SliderValue`, `PositionOf`, `NextValue`,
`DragValue`, `RangeLabels` (static min and max), `UniformStop(id, current, proposed, other)` (the
constraint lookup of `Lab01Controls.UniformStop`) and `ProductStop(id, current, proposed,
ParameterValues values)` over `definition.EffectiveMax`. Each `Lab0xControls` keeps its public static
API and forwards to a private static `Table` field, declared after `Specs` and the ladders because
static initialisers run in source order (`Lab03Controls.cs:34-63`); kind, ladders, the band and
`EffectiveMax` stay per lab.

### Per lab, unchanged in kind

Each session keeps its constants (rate, caps, `RelativePath`), static `Open` and `FromLink`, the hook
overrides, `IsProvisional` and `Prefix`, `Theory`, `WorkWarning` (its text), `ItemsPerReplicate` where
it has one, and `WorkTotal`'s formula; LAB03 keeps `Bins`, `StopAt` and `EffectiveMax`, LAB04 keeps
`HeldStackRange`. Transitions, items per unit, affine rules, the product stop, the held stack axis,
readout rolls, chart models, link notices, SVGs, previews and text stay per lab.

### The per-lab contract for a new lab (DEC-113)

What Q-020 implements for LAB05 (a fifth lab may add a virtual hook to the base by naming it in its
own spec; that is an amendment there, not a reopening here):

- `ILab05Computation : ILabComputation<Lab05Parameters, Lab05Snapshot>` (plus any running accessors
  its chart model reads) and `Lab05RunComputation`;
- `public sealed record Lab05Result(Lab05Snapshot Snapshot, Lab05Parameters Parameters)`;
- `public sealed class Lab05Session : LabSession<Lab05Parameters, Lab05Snapshot, Lab05Result,
  ILab05Computation>`: constants (rate, `PreviewItemsPerFrame`, `HoldItemsPerFrame`,
  `RefillItemsPerFrame`, `RelativePath`), a private constructor calling `base(Lab05.Definition,
  computation, workWarningLevel, RelativePath, "LAB05")` then `Initialise(link, appliedQuery)`, static
  `Open(string?, ILab05Computation? = null, int workWarningLevel = Lab05.WorkWarningLevel)` and
  `FromLink` as LAB04's, the eight abstract hooks and `WorkTotal`, optional virtual hooks, and its
  per-lab members (`IsProvisional`, `Prefix`, `Theory`, `WorkWarning`, extras);
- `public sealed class Lab05StageFrame : LabStageFrame<Lab05Session, Lab05Parameters, Lab05Result,
  Lab05ChartModel>`, its constructor passing `new FillPolicy(caps)` and ending with
  `BuildHeldIfNotLive()`, overriding `BuildModel` and `NotComputedModel` (and `RepackHeld` if needed);
- `Lab05ChartModel : ILabChartModel`; static `Lab05Controls` over a private `LabControlTable`;
- per lab, copied from LAB04: the island, Panel, Stage, StageLegend, Readouts, ReadoutRoll,
  LinkNotices, StageSvg, Preview, TheoryBlock, WhatYouSee and Text.

## Domain

No aggregate, persistence or migration. Rules:

1. **Behaviour preserved.** Every public member keeps its name, meaning and timing; LAB02 and LAB03
   pass `Lab02.WorkWarningLevel` and `Lab03.WorkWarningLevel` (which they read today,
   `Lab02Session.cs:269`, `Lab03Session.cs:270`) as the base's level, so their thresholds do not
   change; their `Open`/`FromLink` gain no level parameter; they gain a public `WorkWarningLevel`
   (additive, from the base).
2. **No virtual call in a base constructor** (the `Initialise` and `BuildHeldIfNotLive` pattern):
   derived fields and hooks would otherwise run before the derived constructor.
3a. **ApplyParameter order** (the base): refuse a typed or dragged value through `MessageFor`;
   `continuous = IsContinuous(parameter)`; `if (drag && continuous && !IsContinuousMove)
   OnMoveStarting(id)` - **before** `ApplyValues`, so the hook sees the inputs before the move (LAB02
   and LAB03 record "the move began complete" and the start sizes there, `Lab02Session.cs:346-354`,
   `Lab03Session.cs:375-383`, against the pre-move retarget, `Lab02Session.cs:678-680`; LAB04 takes
   `HeldStackRange` from the pre-move parameters, `Lab04Session.cs:353-359`); `else if (drag &&
   !continuous && Change != FillChange.Held) OnHeldDragStarting(id)`, also before `ApplyValues`; then
   `ApplyValues`; then the drag and discrete branches as today.
3b. **EndMove order** (the base):
   `ended = _change == Continuous; if (ended && ReleasesIntoAfterMove()) { _change = AfterMove;
   _afterMoveProgress = Playback.Progress; } else _change = Discrete; OnMoveEnded(); return ended;` -
   the release change first, then `OnMoveEnded` (as `Lab04Session.EndMove` does today).
4. **LAB04's refresh** lacks `_change = Change` and the AfterMove clear of LAB03's; with no AfterMove
   these are no-ops, so the unified refresh changes nothing for LAB04.
5. LAB02's hooks: `ItemsPerUnit` is the sequence count M, `SizeOf` is the observations n (progress runs
   over n), `TransitionBetween` keeps its per-id rules (n or x cross-fade, band nothing, M grows), the
   band re-pack goes through `RepackHeld`.

## Risks

| Risk | Guard |
|---|---|
| DEC-65 refresh cadence (lives in `ReadoutCadence` and the islands) | `ReadoutCadence` and the islands unchanged; the base keeps `IsContinuousMove`, `HasResult`, `Playback`; `ReadoutCadenceTests` untouched; the session suites |
| Q-016's `LabWorkWarning` rule (the island compares `WorkWarning`) | `WorkWarning` stays per lab; `ShowsWorkWarning` reads the injected level; the `WorkWarning_*` and `Open_AboveLevel_*` tests unchanged |
| LAB01's AfterMove and refill cap | not migrated (DEC-112); LAB01's session and frame tests byte-identical |
| LAB03's product stop and message | `StopAt`, `EffectiveMax` stay on `Lab03Session`; `MessageFor` an instance hook; `LabControlTable.ProductStop` makes the same `LabControls.ProductStop` call; LAB03's session and controls product tests unchanged; manual check |
| LAB02's M sequences and band | Domain rule 5; `Lab02SessionTests`, `Lab02StageFrameTests` |
| Virtual dispatch cost on the WASM interpreter | the perf A/B (DEC-114) |

## Acceptance

**Safety net, unchanged.** `Lab02SessionTests`, `Lab03SessionTests`, `Lab04SessionTests`,
`Lab02StageFrameTests`, `Lab03StageFrameTests`, `Lab04StageFrameTests` change only by the type-token
renames `Lab0xFrameFill` -> `LabFrameFill`, `Lab0xDrawState` -> `LabDrawState` and
`Lab0xStageFrameResult` -> `LabStageFrameResult`; no test is renamed or removed and no assertion
changes. Fully untouched: `Lab0xControlsTests`, `LabControlsTests`, `Lab0xChartModelTests`,
`Lab0xReadoutRollTests`, `Lab0xLinkNoticesTests`, `Lab0xTextTests`, `ReadoutCadenceTests`, the
`FillPolicy` and `Playback` tests, `Lab01SessionTests`, `Lab01StageFrameTests`, and every
`QuantBffHostTests` partial in `Kmg.Lumini.Quant.Bff.IntegrationTests`. The test fakes implementing
`ILab0xComputation` compile unchanged (they implement the members implicitly).

**Review gate per task**: `git diff main -- test/` shows only the rename tokens and the new test file;
the per-class test counts from `dotnet test --list-tests` are the same before and after (listed in
the task commit); build and tests green.

```
Kmg.Lumini.Quant.Web.UnitTests

LabControlTableTests
- Spec_UnknownId_Throws
- UniformStop_OutsideEveryConstraint_ReturnsProposed
- UniformStop_InsideAConstraint_EqualsLabControlsUniformStop
- ProductStop_UsesEffectiveMax
- ProductStop_AtOrBelowEffectiveMax_ReturnsProposed
- RangeLabels_AreStaticMinAndMax
- SliderValueAndPositionOf_EqualLabControls
```

The base classes are exercised through three labs' suites; there is no fake-lab test of the base.

**Perf A/B** (DEC-114, default proposed by tech-lead): x6 only, uninstrumented Release publish,
Production, `test/Quant/perf/measure.mjs`, `main` against the branch on the same machine, **3 runs per
build in one `--cases` invocation per build, medians compared**; no N\* and no memory runs (no item
cost changes). Under 1 h (the user's rule: short perf, small data).

| Case | Reading | Pass |
|---|---|---|
| `l4-drag-conf-default` | p95 | within max(10 %, 2 ms) of `main` |
| `l4-seed-default` (`kind: 'hold'`) | `later` (median of the later clicks); `longest` recorded | within max(10 %, 2 ms) |
| `l3-drag-p-default` | p95 and release to final draw (the AfterMove refill) | within max(10 %, 2 ms) |
| `l3-seed-default` (`kind: 'hold'`) | `later`; `longest` recorded | within max(10 %, 2 ms) |
| `l3-playback-64x-default` | p95 (Advance, Refresh and Step through the base on every frame) | within max(10 %, 2 ms) |
| `l2-drag-p-10k` | p95 | within max(10 %, 2 ms) |
| `l2-seed-normal-10k` (`kind: 'hold'`) | `later`; `longest` recorded | within max(10 %, 2 ms) |

The case ids exist in `measure.mjs` (`:100`, `:108`, `:217`, `:227`, `:229`, `:290`, `:298`); a miss is
a finding for the main agent, not rerun again.

**Manual checks** (headless Chrome, CSP enforced): LAB02 a band toggle during a hold; LAB03 the
product stop at the `n x R` limit and an above-level link (prerender "—", then "Computing…"); LAB04
a mu drag holds the axis and morphs on release; each lab's Share link re-opens to the same state; no
console error or CSP violation.

**Results (task 5, 2026-10-19).** Release publishes of `main` 4ee6411 and the branch cb48ebc,
Production, CSP enforced, x6, the `measure.mjs` of cb48ebc against both; three invocations per build,
interleaved main/branch to cancel machine load (about 34 min in all). Medians, ms:

| Case | Reading | main | branch | Delta | Allowed | Verdict |
|---|---|---|---|---|---|---|
| `l4-drag-conf-default` | p95 | 99.4 | 98.9 | -0.5 | 9.9 | pass |
| `l4-seed-default` | later (longest) | 81.0 (132.7) | 65.4 (120.8) | -15.6 | 8.1 | pass |
| `l3-drag-p-default` | p95 | 103.4 | 90.8 | -12.6 | 10.3 | pass |
| `l3-drag-p-default` | release to final draw | 54.3 | 34.8 | -19.5 | 5.4 | pass |
| `l3-seed-default` | later (longest) | 78.2 (122.6) | 76.8 (132.4) | -1.4 | 7.8 | pass |
| `l3-playback-64x-default` | p95 | 55.2 | 58.8 | +3.6 | 5.5 | pass |
| `l2-drag-p-10k` | p95 | 107.8 | 91.1 | -16.7 | 10.8 | pass |
| `l2-seed-normal-10k` | later (longest) | 73.1 (116.8) | 68.4 (126.6) | -4.7 | 7.3 | pass |

Every gated reading passes; the closest is `l3-playback-64x-default` (+6.5 %). Headless idle rAF
differed between sessions (about 18 or 31-33 ms), so the release-to-final improvement is partly a
cadence artefact; the first run of each build was the noisiest. No page error in any run.

Manual checks, all pass: LAB02 a band toggle during a New-seed hold switches the band and the hold
completes; LAB03 R stops at 4 000 at n = 500 by drag, End and ArrowRight; the above-level link
prerenders "—" and "Too many draws to compute in advance.", and with `t` set
(`?dist=exp&n=500&reps=4000&t=4000`) shows "Computing…" at go-live, then values, as on `main` (a link
without `t` opens at progress 0 and computes nothing, on both builds); LAB04 a mu drag holds the axis
at -4..4 with edge arrows and morphs about mu on release; each lab's Share link reopens to the same
state; no CSP violation. The one console error, a 404 for `/favicon.ico`, is on `main` too and is
fixed as a separate Tier 0 change.

## Architecture docs at merge

- `05-BFF-Topology.md`: *Lab-generic and per-lab types* rewritten (the line "There is no ILabSession,
  generic panel or generic chart model" at `:646` becomes the base types, hooks and the per-lab
  contract; Q-014's keep-per-lab decision at `:648-651` superseded); the controls list at `:642-643`
  gains the missing `Lab04Controls`; the stage-frame list (around line 725) gains `Lab04StageFrame` and
  names the base; `Lab01StageDraw` (around line 831) corrected to `LabStageDraw`; LAB01 stays on its own
  session and frame (DEC-112).
- `01-Solution-Structure.md`, *Quant frontend: lab-generic and per-lab types*: the base types.
- `08-Testing-Strategy.md`: `LabControlTableTests` beside the listed Quant.Web test classes.

## Plan

Quant.Web only, the base first with LAB04 (every hook LAB02 and LAB03 need is defined there, so later
tasks never touch a base file), then the other labs in parallel, then the measurement and the manual
checks. No `*.Sdk`, endpoint, engine, migration, layout or deployment order; no new project, so
`Lumini.slnx` does not change. No one-way door: nothing published changes.

**Code waits: the user asked on 2026-10-19 to design these specs without code; /implement starts only
when the user says so.**

- **File ownership.** Task 1: `Labs/ILabComputation.cs`, `LabSession.cs`, `LabStageFrame.cs`,
  `ILabChartModel.cs`, `LabStageDraw.cs` (moved out of `Labs/Lab01/Lab01StageFrame.cs`),
  `LabControlTable.cs`, `Text/LabText.cs`, `Text/Lab02Text.cs` (alias lines only), all of
  `Labs/Lab04/` that changes (`Lab04Session`, `Lab04StageFrame`, `ILab04Computation`,
  `Lab04ChartModel`, `Lab04Controls`), `Labs/Lab04*.razor` renames, the Lab04 test renames and the new
  `LabControlTableTests`. Task 2: `Labs/Lab03/` (`Lab03Session`, `Lab03StageFrame`, `ILab03Computation`,
  `Lab03ChartModel`, `Lab03Controls`), `Labs/Lab03*.razor` renames, the Lab03 test renames. Task 3: the
  same set for LAB02. Task 4: `Labs/Lab01/Lab01Controls.cs` only. The three wave-2 sets are disjoint.
  A wave-2 task that finds a hook missing reports it; the fix is a task-1 amendment by spec commit, not
  an edit of a base file inside a wave-2 task.
- **Review gate, every task**: `git diff <base> -- test/` shows only the allowed type-token renames
  (and, in task 1, the new `LabControlTableTests.cs`); the per-class test counts from `dotnet test
  --list-tests` are the same before and after, listed in the task commit message; `dotnet build
  Lumini.slnx --no-restore -m:1` and `dotnet test Lumini.slnx --no-build` green.
- **Test sizes and time** (the user's rule): no new large-data test; the perf task is x6 only, 3 runs
  per build, under 1 h.
- **Waves**: {1} -> {2, 3, 4} -> {5}.

## Tasks

- [x] 1. The base types and LAB04 on them: `ILabComputation`, `LabSession` (with `LabFrameFill`,
  `LabDrawState`, `ILabFrameSession`), `LabStageFrame` (with `LabStageFrameResult`), `ILabChartModel`,
  `LabStageDraw` moved to its own file, `LabControlTable`, the three `LabText` constants with
  `Lab02Text` aliasing them; `ILab04Computation`, `Lab04Session`, `Lab04StageFrame`, `Lab04ChartModel :
  ILabChartModel` and `Lab04Controls` migrated; LAB04's Razor type renames. Tests:
  `Spec_UnknownId_Throws`, `UniformStop_OutsideEveryConstraint_ReturnsProposed`,
  `UniformStop_InsideAConstraint_EqualsLabControlsUniformStop`, `ProductStop_UsesEffectiveMax`,
  `ProductStop_AtOrBelowEffectiveMax_ReturnsProposed`, `RangeLabels_AreStaticMinAndMax`,
  `SliderValueAndPositionOf_EqualLabControls` (new `LabControlTableTests`); `Lab04SessionTests` and
  `Lab04StageFrameTests` by renames only, every other safety-net class untouched. - Depends on: none
- [x] 2. LAB03 on the base: `ILab03Computation`, `Lab03Session` (hooks: no `IsContinuous` override - the base default `Class == Model` is LAB03's rule, affine sources included; affinity only shapes the release in `ReleasesIntoAfterMove` -
  `OnMoveStarting`, `ReleasesIntoAfterMove`, `OnMoveEnded` clearing `_moveBeganComplete`,
  `OnDiscreteChange`, `OnOpened`, the instance `MessageFor` with the product-limit text; `StopAt`,
  `EffectiveMax`, `Bins` kept), `Lab03StageFrame`, `Lab03ChartModel : ILabChartModel`, `Lab03Controls`
  over the table; LAB03's Razor type renames. Tests: `Lab03SessionTests` and `Lab03StageFrameTests` by
  renames only; `Lab03ControlsTests` untouched. - Depends on: 1
- [x] 3. LAB02 on the base: `ILab02Computation` (keeping `Sequences`, `RunningMean`), `Lab02Session`
  (`ItemsPerUnit` = M, `SizeOf` = n, its per-id `TransitionBetween`, the AfterMove hooks as LAB03's),
  `Lab02StageFrame` (`RepackHeld` for the band), `Lab02ChartModel : ILabChartModel`, `Lab02Controls`
  over the table; LAB02's Razor type renames. Tests: `Lab02SessionTests` and `Lab02StageFrameTests` by
  renames only; `Lab02ControlsTests` untouched. - Depends on: 1
- [x] 4. `Lab01Controls` over the table (its public static API unchanged). Tests: `Lab01ControlsTests`
  untouched; `Lab01SessionTests` and `Lab01StageFrameTests` byte-identical. - Depends on: 1
- [x] 5. The perf A/B (the *Acceptance* table: x6, 3 runs per build, medians, under 1 h) and the manual
  checks, results recorded for the spec (a spec commit by the main agent). No unit tests (manual and
  measurement). - Depends on: 2, 3, 4

## Open questions

Answered:

1. **What is extracted** - the base session, the base stage frame, the computation and chart-model
   interfaces, the control table, the draw delegate's file; inheritance with protected hooks for the
   session and frame, a composed table for the controls. Decided by tech-lead - DEC-110 (the hook names
   default proposed by tech-lead). LAB02-LAB04 are line-for-line the same in the parts Q-017 named,
   and each difference maps onto one hook.
2. **The islands** - not extracted: they hold DEC-65's cadence wiring and Q-016's work-warning refresh
   with no unit tests, the weakest safety net against DEC-100; a lab-island extraction can be its own
   later spec. Default proposed by tech-lead - DEC-111.
3. **LAB01** - stays on its own session and frame: no work level and no DEC-54 path, non-null
   `Shown` and `Complete`, the `Lab01Compute` delegate seam, a lazily built held model; LAB05 is
   DEC-54-shaped like LAB02-LAB04, so including LAB01 buys Q-020 nothing. Default proposed by
   tech-lead - DEC-112.
4. **The per-lab contract for a new lab** - as *Contracts*. Default proposed by tech-lead - DEC-113.
5. **The perf A/B threshold** - max(10 %, 2 ms) of `main`, 3 runs per build, medians. Default
   proposed by tech-lead - DEC-114.
6. **Migration order** - the base with LAB04 first (all hooks LAB02 and LAB03 need defined there, so
   later tasks never touch a base file), then LAB03, LAB02 and LAB01's controls in parallel, then the
   perf and manual checks. Decided by tech-lead; the plan fills it in.
7. **No visible change** - DEC-100 (product-owner) is the requirement; no further product question.
8. **No code now** - the user asked on 2026-10-19 to design the next three specs without writing
   their code; this spec stops at Accepted.
9. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: the hook order is
   pinned as pseudo-code (rules 3a, 3b - `OnMoveStarting` before `ApplyValues`, else AfterMove would
   never happen; LAB02/LAB03 clear `_moveBeganComplete` in `OnMoveEnded`; `RequestTransition` sets the
   transition directly); the perf A/B uses the real case ids, adds `l3-playback-64x-default`, gates the
   hold cases on `later`, runs 3 times per build and stays under 1 h; compile notes (private base
   fields, `OpenFrom`, each derived keeps `Definition`, derived sessions drop `ComputationErrorReason`,
   the `ILab0xComputation` interfaces drop inherited members, LAB02's extras named); the generic
   constraints completed; `RepackHeld`'s place in `DrawHeld`; LAB02/LAB03's level passed with no new
   `Open` parameter; three chart models implement `ILabChartModel`, not four; static `Table` order; the
   Problem's stop counts corrected; Q-014's decision superseded; two docs-at-merge items; one optional
   test. Every line reference the spec cites was verified correct. Main agent: Q-018's range
   DEC-100..109 ends below DEC-110 (checked on its branch).

Verification note (main agent): every existing type and member this spec names was checked in the
code on `main` 4ee6411; `ILabComputation`, `ILabFrameSession`, `LabSession`, `LabStageFrame`,
`ILabChartModel`, `LabControlTable`, `LabFrameFill`, `LabDrawState`, `LabStageFrameResult` and the
three `LabText` constants are new by design. `Lab03Session` reads `Lab03.WorkWarningLevel` directly
today (no injected level); the base's injected level replaces that read with the same value.

- **`OnHeldDragStarting`** (a Q-020 requirement, found while designing the LAB05 page, before any of
  this spec's code exists): LAB05 holds its Z axis during an n drag, which is Held, so `OnMoveStarting`
  never fires for it, and making n continuous would change its fill. A no-op virtual hook called at a
  held drag's start, before `ApplyValues`; `OnMoveEnded` already runs on every release. No current lab
  overrides it, so the safety-net tests are unaffected; Q-020's session tests cover it. Decided by
  tech-lead, in task 1.

Open: none.
