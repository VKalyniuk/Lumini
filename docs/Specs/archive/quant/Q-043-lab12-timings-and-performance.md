# Q-043 - LAB12 timings and performance

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web; LabEngine: `Lab12.WorkWarningLevel` and `Lab12.GridWarningExponent` values and the clock symbols in `src/Quant/Kmg.Lumini.Quant.LabEngine/BannedSymbols.txt`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab12-carr-madan-and-fft-pricing.md
- **Copy:** [Q-043-lab12-timings-and-performance.copy.md](Q-043-lab12-timings-and-performance.copy.md)

Tier 2: the LAB12 page becomes the first page to read a clock (the measured timings), and this spec sets
LAB12's performance and memory acceptance with its N\* (Q-039 R1).

Split out of **Q-040** (the LAB12 page) to keep each spec inside the 28 KB limit; **Q-039** is the model.
Code starts after **Q-040 has merged** (and with it Q-039), on this branch rebased onto `main`, behind a
**start gate** (main agent, before wave 1; *Plan*) that re-checks every member marked *(Q-039)* or *(Q-040)* - `Lab12Run.Unfilled`'s
exact signature among them - and fixes any drift in a spec commit before code. Q-040 merges first; this
spec merges after it.

## Problem

Q-040 shows LAB12 with Q-039's starting levels (200 000 paths, n 16), which no measurement backs (Q-039
R1), and no page has measured how long a computation takes.

## Outcome

- The LAB12 readouts show the measured timings of the formula, the FFT and Monte Carlo, taken in
  Quant.Web only.
- Measured at x6 by Q-012's method, LAB12 meets the gates in *Acceptance*; N\* is recorded and both
  levels set; memory stays under 256 MB.

## Out of scope

- **The page** (Q-040) and **the engine** (Q-039): a missing member is a finding for the main agent, an
  amendment there, not code here.
- **A compute worker or AOT** (DEC-180's parked levers; tech-lead). **Timing in the engine**: never
  (tech-lead), enforced by the banned clock symbols (*Domain*).

## Contracts

No `*.Sdk` and no endpoint. Members marked *(Q-039)* or *(Q-040)* exist only in that spec until it
merges. The timing copy is in the copy file, verbatim (*Readouts*, *Undefined*); the readouts,
`Lab12TextTests` and `Lab12ReadoutRollTests` cite it.

### Additions to Q-040's page

- `ILab12Computation` *(Q-040)* and `Lab12RunComputation` *(Q-040)* stay as Q-040 has them: no timing
  member.
- The island's set gains `Lab12Timing` and `Lab12Timings`; `Lab12StageFrame` *(Q-040)* never measures;
  `Lab12ReadoutRoll` *(Q-040)* gains the timing readouts, without the Q badge (Q-040 rule 4).

| Type | Shape |
|---|---|
| `Lab12Timing` | the three timed parts below, each over a `TimeProvider`: `Analytic`, `Fft`, `MonteCarlo` |
| `Lab12Timings` | constructor `(TimeProvider? timeProvider = null)`, default `TimeProvider.System`; `Show(Lab12Parameters, Seed)` (the shown result's); `bool Tick(double timestampMs, bool settled)` (true on the frame all three parts complete); `bool IsPending`; a `TimeSpan?` per part (formula per strike, FFT strip, FFT per strike, Monte Carlo per strike) |

### Timings (question 4)

- **Clock.** `Lab12Timing` and `Lab12Timings` in Quant.Web read the `TimeProvider` (`TimeProvider.System`
  in the island). Tests substitute it with NSubstitute (precedent:
  `test/Platform/Kmg.Lumini.Platform.Web.UnitTests/Auth/LocalStorageActiveOrganizationBroadcastTests.cs`),
  `GetTimestamp()` returning a rising sequence and `TimestampFrequency` stubbed, since an unstubbed
  frequency is 0; the `Kmg.Lumini.Quant.Web.UnitTests.csproj` comment "timestamps are arguments" is
  updated to name it. Never in the engine (*Domain*), the snapshot, the result equality, the URL, golden
  values, the summary or the announcement.
- **Batches of at least 10 ms** (the site is not cross-origin isolated, so `performance.now` is
  coarsened; 10 ms bounds the quantisation to 1-10 %). Each part runs on the shown result's parameters
  and seed, repeated until at least 10 ms (at least once). To verify at implementation: that .NET WASM's
  `TimeProvider.System.GetTimestamp` reads `performance.now`, and its coarsening (the 1-10 % depends on
  it).
- **Analytic**: `CallPrice` at the 141 accuracy strikes; per strike = elapsed / (repeats x 141).
- **FFT**: `Lab12Strip.For(parameters)` (uncached, Q-039), whose construction also prices the window
  nodes and the 141 accuracy strikes analytically (Q-039's eager error check). Strip = elapsed / repeats
  minus analyticPerStrike x (`LastWindowNode` - `FirstWindowNode` + 1 + 141), clamped at 0, analyticPerStrike
  from the frame before; per strike = strip / N.
- **Monte Carlo, per strike**: with m = min(`Paths`, `Lab12Session.PreviewItemsPerFrame`), time
  `Lab12Run.Unfilled(parameters, seed)` then `Fill(m, int.MaxValue)` - a fresh run, so the draw counts -
  repeated as above; per strike = elapsed / (repeats x m) x `Paths` / 7. `Snapshot` is never called
  inside the timed region; the per-frame re-pricing during drags and the strip are never counted. Its
  tooltip is in the copy (*Readouts*): draw the paths and average the payoffs at seven strikes.
- **Measurement frames** (tech-lead). The island ticks `Lab12Timings` once per frame, after `_frame.Step`
  and the readout cadence; settled = `step.View` is Final, the step does not keep running, no continuous
  move, the cadence not pending. A settled frame runs one part: analytic, then FFT, then Monte Carlo; an
  unsettled frame or any input discards the parts done and restarts. The island's keepRunning gains
  `|| _timings.IsPending`. When the third part completes, `Tick` returns true and the island refreshes
  the readouts once, with no announcement (no partial timing). A measurement frame emits no stage draw
  (`measure.mjs` reads the last `perf-draw`).
- **Only on changed inputs**: a measurement runs only when (the parameters other than `kstar`, the seed)
  differ from the last measured; a K\* move invalidates nothing timed.
- **Readouts**: the readout chooses the dash reason from the `TimeSpan?` (not an `Estimate`): in the
  browser, before the first measurement or while one is pending, "—" with the copy's settle reason; in
  the prerender and without script, "—" with its browser reason (copy, *Undefined*; ENG-54;
  product-owner). Doc 05's label sits once, as a note line under the four timing readouts (copy,
  *Readouts*).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab12.WorkWarningLevel` and
`Lab12.GridWarningExponent` (R1); if N\* on paths is below the default 50 000, the default paths by
product-owner (DEC-56); and `src/Quant/Kmg.Lumini.Quant.LabEngine/BannedSymbols.txt` gains, mandatory
(tech-lead): `T:System.TimeProvider`, `T:System.Diagnostics.Stopwatch`, `P:System.DateTime.Now`,
`P:System.DateTime.UtcNow`, `P:System.DateTimeOffset.Now`, `P:System.DateTimeOffset.UtcNow`,
`P:System.Environment.TickCount`, `P:System.Environment.TickCount64`. Host tests build above-level
queries as Q-040's *Domain* says.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests
Lab12StageFrameTests: Step_NeverMeasuresTimings
Lab12TimingTests (substitute TimeProvider, GetTimestamp rising, TimestampFrequency stubbed): Analytic_RepeatsUntilTenMillisecondsAndDividesPerStrike, Fft_StripTimeExcludesAnalyticChecks_PerStrikeIsStripOverN, MonteCarlo_IsFreshFillPerPathScaledToPaths_OverSeven
Lab12TimingsTests: Tick_SettledFrames_MeasuresOnePartPerFrameThenCompletes (IsPending, so keepRunning, until the third frame), Tick_UnsettledFrameOrInput_RestartsAndNoPartialShows, Show_KStarMoveOnly_MeasuresNothing, Timings_NotInSnapshotOrLink
Lab12ReadoutRollTests: Readouts_Timings_DashWithReasonUntilMeasured
Lab12TextTests: Timings_CopyIsVerbatim, Announcement_HasNoTimings, Summary_HasNoTimings

Kmg.Lumini.Quant.LabEngine.UnitTests
LabDefinitionTests: Lab12_WorkWarningLevelAndGridExponent_AreNStarValues (R1)

Kmg.Lumini.Quant.Bff.IntegrationTests
QuantBffHostTests (Lab12): Get_Lab12_TimingsAreDashWithReasonInPrerender, Get_Lab12_TimingReadoutsCarryNoQBadge, Get_Lab12_AboveLevel_PrerendersDeterministicChartsWithoutMonteCarloAndCaption (paths = Lab12.WorkWarningLevel + 1; only if the level is set below 200 000)
```

A default paths below 50 000, if decided, is covered by Q-039's `Defaults_Lab12_AreTheTableDefaults`,
updated with it. The banned symbols are checked by the build's analyzer.

**Test sizes**: as Q-040's.

**Manual verification**, recorded by the review round:

1. **Browsers** - as Q-040's, and the timings appear after the view settles and show a dash during a
   drag.
2. **Performance** (R1) - `measure.mjs` gains `PAGE12` and `l12-` cases; Q-012's measurement method
   (uninstrumented Release, Production, x6, median of 3) and Q-029's N\* method; no timing is asserted
   before it is measured (tech-lead):

   | Case | Setup | Gate |
   |---|---|---|
   | `l12-drag-sigma-n12`, `l12-drag-damping-default`, `l12-drag-kstar-default` | defaults | p95 <= 33 ms; a miss is DEC-68's residual (DEC-180) |
   | `l12-drag-sigma-n16`, `l12-drag-damping-n16` | n 16 | reported; a drag above `GridWarningExponent` rebuilds the strip each frame and has no stall mechanism; a miss is a named residual (product-owner) |
   | `l12-drag-sigma-paths-max` | sigma drag at the passing paths N\*, n 12 | reported (DEC-68/DEC-180; the per-frame repricing scales with paths) |
   | `l8-drag-sigma-default` | LAB08 defaults, same session | reported as the reference |
   | `l12-grid-change` | n 12 -> 16 | final draw reported against 500 ms |
   | `l12-timings-n16` | n 16, defaults otherwise, settle | the longest measurement frame reported against ENG-62 |
   | `l12-reopen-default` | default to default with `s=7` | <= 1 100 ms to final draw |
   | `l12-memory-max` | n 16, paths 200 000 | heap < 256 MB (ENG-65) |

   N\* (R1; question 5): two independent probe ladders, each case read from the last input, median of
   3, at x6 (the axes are separable: a seed or paths change hits the cached grid, a grid change draws
   nothing; a sigma release rebuilds the grid at the current n, and every snapshot builds a fresh strip
   with its eager error check). **Paths**, at n 12, the top of LAB10's 1-2-5 ladder: probe 200 000; on a
   fail 100 000, then 50 000 (the floor, the default; below it product-owner decides, DEC-56); each probe
   runs a `paths` flick 1 000 -> P and a sigma release (last drag input to the final draw), each
   <= 500 ms to the final draw, as cases `l12-ns-{paths,sigma}-{50000,100000,200000}` after LAB10's
   `l10b-ns-*`; no seed leg: LAB12 has no seed control (Q-040), a seed change does the flick's sliced work
   (Q-039), and the link's seed is measured by `l12-reopen-default`; no shrink case: a shrink refolds the smaller count from the stored normals
   without drawing, cheaper than the flick it follows. `WorkWarningLevel` = the largest passing paths.
   **Grid**, at the default paths: probe n 16 with an `n` change 12 -> 16 <= 500 ms to the final draw;
   on a fail 14, then 15 or 13 (at most three probes); the sigma drag reported at each probed n;
   `GridWarningExponent` = the largest passing n; if 13 fails it is a finding for product-owner (default
   n 12). **Corner** (tech-lead): at (paths = `WorkWarningLevel`, n = `GridWarningExponent`), a `paths`
   flick 1 000 -> `WorkWarningLevel` and a sigma release, each <= 500 ms; on a fail the paths level is lowered first.

## Architecture docs at merge

- `quant/labs/lab12-carr-madan-and-fft-pricing.md`: *Page* gains the timings (in Quant.Web only,
  through `TimeProvider`, with the substitute clock in tests; the engine's banned clock symbols) and
  N\*; the perf cases.
- Doc 05: the measured N\*.
- `07-decisions.md` gains one row: LAB12 sized to the measured levels (`WorkWarningLevel`,
  `GridWarningExponent`, default paths), citing Q-043, under the next free DEC number at merge
  (product-owner).
- `quant/status.md`, *Not yet implemented*: remove the item "LAB12's work levels are Q-039's
  unmeasured starting levels; timings readouts, performance gates and N\* follow in Q-043."

## Plan

Quant.Web inside out, as Q-040: the LabEngine guard and the plain types first, then the readouts, the
island and the host tests; the perf tooling beside them. No `*.Sdk`, no endpoint, no migration, no
deployment order; no published SDK contract changes. **Order**: every task assumes Q-039's LabEngine types
and Q-040's page are on `main`; no code lands before both merge.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-039 and Q-040 merge, rebase
  onto `main` (a `docs/.index/` conflict is resolved by re-running `index`); re-check every member marked
  *(Q-039)* or *(Q-040)* against the merged code: `Lab12Run.Unfilled`'s exact signature (this spec calls
  `Unfilled(parameters, seed)` then `Fill(m, int.MaxValue)` on the result), `Lab12Run.Fill`, `Snapshot`,
  `Lab12Strip.For` (uncached, its eager error check), `FirstWindowNode`, `LastWindowNode`, `Count`,
  `Lab12Theory.CallPrice`, `Lab12.AccuracyStrikeCount` (141), `Lab12.WorkWarningLevel` (200 000) and
  `GridWarningExponent` (16), `Lab12Session.PreviewItemsPerFrame`, `ILab12Computation` and
  `Lab12RunComputation` (no timing member), `Lab12StageFrame` and `_frame.Step`'s `step.View`,
  `Lab12ReadoutRoll`, `Lab12Lab.razor`'s keepRunning and readout cadence, `Lab12Readouts`, `Lab12Text`'s
  summary and announcement, and that the LabEngine (Q-039's code included) uses none of the clock symbols of
  *Domain*. Fix any drift in a spec commit before wave 1.
  *Result (2026-10-26, main 4b55f13e):* passed - `Lab12Run.Unfilled(Lab12Parameters, Seed)`, `Fill(int
  target, int maxItems)`, `Lab12.AccuracyStrikeCount` 141, `WorkWarningLevel` 200 000, `GridWarningExponent` 16,
  `Lab12Session.PreviewItemsPerFrame` 10 000, `ILab12Computation` without a timing member, `Lab12Lab.razor`'s
  `keepRunning` with the readout cadence; the LabEngine uses none of the clock symbols. No drift.
- **Review round, not a task** (rule "verification is not a task"; *Acceptance*, *Manual verification*: "recorded
  by the review round"; as Q-029, Q-031, Q-035, Q-036): the perf cases and N\* ladders of task 4 run on the
  finished branch, and they set the levels. Until then task 1's test asserts Q-039's starting values (200 000,
  16). A pass at both keeps the constants and records the measured times in `Lab12.cs`'s comment; another N\*
  lands `Lab12.WorkWarningLevel` and `GridWarningExponent`, the changed values in
  `Lab12_WorkWarningLevelAndGridExponent_AreNStarValues`, below 50 000 paths product-owner's default (DEC-56,
  with `Defaults_Lab12_AreTheTableDefaults`), and - only if the paths level drops below 200 000 -
  `Get_Lab12_AboveLevel_PrerendersDeterministicChartsWithoutMonteCarloAndCaption`, as one review-round fix
  group. That host test is conditional on the measurement, so no task carries it.
- **Shared files.** `BannedSymbols.txt` and `LabDefinitionTests.cs` in task 1 only; `Lab12Text.cs`,
  `Lab12Timing.cs`, `Lab12Timings.cs` and the Web test csproj's comment in task 2 only; `Lab12ReadoutRoll.cs`,
  `Lab12Lab.razor`, `Lab12Readouts.razor`, `Lab12StageFrameTests.cs` and `QuantBffHostTests.Lab12.cs` in task 3
  only; `test/Quant/perf/measure.mjs` and its README in task 4 only.
- **Test sizes**: as Q-040's. A task runs `Kmg.Lumini.Quant.Web.UnitTests` (and
  `Kmg.Lumini.Quant.LabEngine.UnitTests` or `Kmg.Lumini.Quant.Bff.IntegrationTests` when it touches them)
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 4 - Wave 2: 3.

- [x] 1. LabEngine guard: `BannedSymbols.txt` gains the eight clock symbols of *Domain*; `LabDefinitionTests`
  gains `Lab12_WorkWarningLevelAndGridExponent_AreNStarValues` at Q-039's starting values (200 000, 16) until
  the review round. Tests: `Lab12_WorkWarningLevelAndGridExponent_AreNStarValues`. Mechanical: yes. - Depends
  on: none
- [x] 2. Timing types and copy: `Lab12Text`'s timing copy (*Readouts* with the tooltips and the note line,
  *Undefined*'s settle and browser reasons), `Lab12Timing` (analytic, FFT net of the analytic checks, Monte
  Carlo by a fresh partial fill, 10 ms batches over a `TimeProvider`) and `Lab12Timings` (the one-part-per-
  settled-frame state machine, restart on input, measure only on changed inputs, `IsPending`, the four
  `TimeSpan?`); the Web test csproj's "timestamps are arguments" comment names the substitute `TimeProvider`.
  Tests: every `Lab12TimingTests` and `Lab12TimingsTests` name, `Timings_CopyIsVerbatim`,
  `Announcement_HasNoTimings`, `Summary_HasNoTimings`. - Depends on: none
- [x] 3. Readouts and the island: `Lab12ReadoutRoll`'s four timing readouts (dash reason from the `TimeSpan?`,
  no Q badge), `Lab12Readouts.razor`'s note line, `Lab12Lab.razor` holding `Lab12Timings` over
  `TimeProvider.System` (`Show` on the shown result, one `Tick` per frame after `_frame.Step` and the cadence,
  keepRunning `|| _timings.IsPending`, one readout refresh without announcement when `Tick` returns true, no
  stage draw on a measurement frame). Tests: `Readouts_Timings_DashWithReasonUntilMeasured`,
  `Step_NeverMeasuresTimings`, `Get_Lab12_TimingsAreDashWithReasonInPrerender`,
  `Get_Lab12_TimingReadoutsCarryNoQBadge`. - Depends on: 2
- [x] 4. Tooling: `measure.mjs` gains `PAGE12`, its done predicate, every `l12-` case of the perf table and the
  N\* probe cases (`l12-ns-{paths,sigma}-{50000,100000,200000}`, the grid probes at n 13-16 with the sigma
  drag reported at each, the corner probe), and its README rows. No unit tests (tooling). Mechanical: yes. -
  Depends on: none

## Review

review=none (owner's default): `security-reviewer` not selected (the range changes .cs/.razor in
Quant.Web, the LabEngine `BannedSymbols.txt` and test tooling; no browser JavaScript, Quant.Bff, auth or
configuration). The review round's measurements (the plan's "Review round, not a task") ran as a
measurement agent at bb28e0b7, x6, Release Production, Chromium headless, median of 3, same-session
idle rAF 32.5 ms.

| ID | Sev | Where | Problem | Disposition |
|---|---|---|---|---|
| S-1 | minor | task 4 stop, `measure.mjs` | the seed perf cases had no trigger: LAB12 has no seed control | tech-lead: dropped; the seed is covered by the paths flick and `l12-reopen-default` (question 8) |
| F-1 | minor | task 3 stop, timing readouts | no format for a measured duration | product-owner DEC-378 (per-value unit ns/µs/ms/s, 3 significant digits, no roll); the values carried as `double` nanoseconds, since `TimeSpan`'s 100 ns ticks would quantise - main agent (question 9) |
| L-1 | major | paths ladder | no rung passes the 500 ms flick gate | product-owner DEC-379: the 50 000 floor kept with a named residual; fixed 285d20e7 (levels in `Lab12.cs`, tests, the conditional above-level host test) |
| L-2 | minor | grid ladder | n 14 passes, 15 and 16 fail | `GridWarningExponent` 14 (DEC-379); fixed 285d20e7 |
| T-1 | minor | `measure.mjs` `l12-timings-n16` | measured the hydration task, not the measurement frames | fixed 285d20e7 (`until` option; the longest task after the final draw); the ENG-62 reading not yet taken |

Results. Paths ladder at n 12 (paths flick / sigma release, ms): 200 000 1 241.5 / 774.5; 100 000
770.0 / 501.1; 50 000 547.9 / 350.3; 20 000 404.6 / 289.9 (extra rung). Grid (`n` change from 12):
n 16 717.2, n 15 519.8, n 14 415.4. Corner (50 000, n 14): flick 531.3 / sigma 404.6; (20 000, n 14)
404.9 / 352.3. Pre-Q-043 baseline (`main` 4b55f13e): 50 000 flick 555.4, n 15 522.1, n 16 740.9 - the
misses are Q-039/Q-040's fill cost, not the timings. One-run cases: drag p95 sigma 145.3, damping 117.4,
kstar 94.4 (LAB08 sigma 96.3 in the same session); n 16 drags p95 ~500; grid change 12 -> 16 733;
reopen 1 391.1 (longest task 1 223.6). Timing readouts verified in Chromium with the enforced CSP: the
dash with its two reasons, the values after the view settles without a roll in DEC-378's format, a K\*
move re-measures nothing, the note line, no sideways scroll at 320-1920 px, no console error; example
values at the defaults, x1: formula 933 ns per strike, FFT strip 5.81 ms, FFT per strike 1.42 µs, Monte
Carlo 6.04 ms per strike (the formula noisy, ~2x run to run). Not done: medians of 3 for the one-run
cases, `l12-memory-max`, the ENG-62 reading of `l12-timings-n16`, non-Chromium browsers. Residuals
accepted for 1.0: DEC-379.

## Open questions

1. Split out of Q-040? Timings, the performance gates and N\* form this spec; Q-040 merges first - main agent, by the owner's 28 KB limit (2026-10-23).
2. Timings, where and how? Quant.Web only, `TimeProvider`, batches, never in the prerender - default proposed by tech-lead: the engine stays clock-free.
3. Performance stance? Q-029's N\* method at x6, the FFT unsliced, residuals under DEC-180 - tech-lead. A large-n drag missing ENG-61 is named a residual under DEC-68/DEC-180 by product-owner at measurement, or the level drops.
4. Timings, what counts? Monte Carlo = draw plus averaging the payoffs, over 7, per-frame repricing and the strip never counted, the tooltip - product-owner; mechanism (10 ms batches, a fresh partial fill scaled to paths, the `Lab12Timings` state machine, the stubbed frequency, no partial timing) - tech-lead.
5. N\*? Two separable ladders, a sigma release per paths probe, a corner probe - tech-lead (Q-040 question 17).
6. Defects found at review? Applied - tech-lead: no timing member on `ILab12Computation`; the FFT time is net of the analytic checks (if product-owner later rejects that, the tooltip says the FFT time includes the accuracy check).
7. Review fixes 2026-10-26 (timing by a fresh partial fill, timings state machine, ladders with sigma release, banned clock symbols - tech-lead; defaults: no stall mechanism above the grid level, FFT time net of analytic checks, timings only on changed inputs, corner probe - tech-lead; copy moves and tests - spec-reviewer).
8. Seed cases dropped 2026-10-26 (task 4): LAB12 has no seed control; a seed change costs the paths flick's
work, and its only path is the link (`l12-reopen-default`) - tech-lead.
9. Timing value format and no roll - product-owner (DEC-378); the four values carried as `double`
nanoseconds, not `TimeSpan` (100 ns ticks would quantise sub-microsecond per-strike times) - main agent.
10. Levels after the review-round N\* (x6): paths 50 000 floor kept with a named residual, grid 14 -
product-owner (DEC-379); measurements in *Review*.

Open: none.
