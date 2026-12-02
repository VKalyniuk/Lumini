# Q-016 - Discrete change first frame

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Web: the LAB01, LAB02 and LAB03 islands, panels and sessions; `FillPolicy`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md

Tier 2, as Q-012 (decided by tech-lead there): it changes the islands' lifecycle on every lab page
(a warm-up after live), the panels' rendering, and possibly when a discrete change shows its result
(lever 7). When the tier is unclear the higher one is taken (CLAUDE.md).

This is the follow-up Q-012 named in its open question 17 and Q-014 joined in its open question 17:
the cold first frame of a discrete change, lever 7 (a cap on the complete refill at small n), lever
8 (warm-up) and the panel's slider swap, plus LAB03's extra input dispatch on a size drag. It runs in
parallel with Q-015 (LAB04 engine, LabEngine only); Q-017 (the LAB04 page) starts its code only after
both merge, so LAB04 is built on the result - DEC-74. This spec touches no LabEngine file and adds no
LAB04 code. Decisions of this spec are DEC-81..DEC-85.

## Problem

Every discrete case in `test/Quant/perf/measure.mjs` is read by its worst click: a "changes" case
reports the maximum over its 6 clicks (`value: longest ? max : p95`), a "hold" case the longest over
its clicks. So the **cold first click** sets the number:

- `l3-seed-default`: 128.0 ms on the first click against 68-72 ms on later clicks (Q-014 *Results*);
  LAB01 and LAB02 show "the cold first click the worst of six" (Q-012 *Results*). In `dist-5k`,
  `l2-dist-10k` and `l3-dist-default` almost every click is the first visit to its distribution.
- **What is cold is not attributed.** The island's open already ran the default fill, chart model,
  `Pack` and draw; the first click adds the retarget to a new seed, each new distribution's
  transforms, the cross-fade, the readout roll, the announcement and the URL write.
- **The fill is not the main part of the first frame on LAB02 and LAB03**: LAB03's hold fills 20 000
  items in 25-26 ms, so its 8 000-item default fill is about 10 ms of the 107 ms; LAB02's 10 000 about
  11 ms. Only on LAB01 is it material: about 23 ms of `seed-5k`'s 122.3 ms
  (`Lab01Session.HoldItemsPerFrame`, `Lab01Session.cs`).
- **The panel's slider swap** on a distribution change: 75-100 ms of style/layout (Q-012 *Results*),
  attributed only as "the panel swaps its sliders"; the same frame also switches Theory and the
  stage legend, and `.quant-lab-params` already has `contain: size` on desktop (`Styles/app.css`).
- **LAB03's size drags** spend 27-29 ms of input dispatch per rung against 19-20 ms on LAB02
  (Q-014 *Results*): `Lab03Lab.Changed` refreshes the whole panel whenever `n` or R changes, because
  its cue messages name the other size. LAB02 refreshes the whole panel whenever the work-warning
  text differs (`Lab02Lab.razor`), which above the level is most rungs of an `n` or M drag.

## Outcome

- The cold first click is attributed and named (open question 9); no warm-up ships. Its largest
  cold part is the click's own task - Blazor's first event dispatch and render, interpreted .NET -
  which no warm-up that does not render can reach.
- A distribution change's first-visit layout is a named residual: neither containment nor hidden
  sliders changed it (R9).
- A LAB03 size drag renders the work-warning line, not the panel, per rung; the panel renders on the
  release. LAB02 adopts the same component, so its `n` and M drags render the warning line, not the
  panel, when the text changes.
- `measure.mjs` reads a discrete change from the click's own task to the next click's own task, so
  the click's own task counts and the next click's never does (task 7).
- Measured at x6 against the same-session base, the LAB03 size drag meets its gate in *Acceptance*;
  the discrete cases are recorded with the corrected reading, and the misses are named residuals with
  their measured causes; DEC-68's list and O-08's note are updated.
- Nothing visible changes.

## Out of scope

- **LabEngine** (Q-015 runs in parallel and owns it) and any LAB04 code (Q-017).
- **Lever 7 on LAB02 and LAB03**: their whole default fill is 10-11 ms of a 68-128 ms frame; their
  `HoldItemsPerFrame` stays (decided by tech-lead).
- **Slider input outside Blazor, AOT, a compute worker**: stay out (Q-012; O-08 open).
- **`preset-5k`, `reset-5k`, `l3-drag-reps-2m`**: the same paths as seed, distribution and the `n`
  drag; not re-gated, Q-012's and Q-014's numbers stand.
- **The product stop and the ladder slider's own render** on a LAB03 size drag: stay; the remaining
  gap to LAB02 is named if the gate misses.
- **Lab session extraction**: Q-017's decision (DEC-74).

## Contracts

There is no `*.Sdk`, endpoint, engine type, link key or layout-table change. The contract is
Quant.Web's component behaviour (the work-warning line) and the measurement script's reading.
`FillPolicy` is unchanged (lever 7 not built).

### Profile first (task 1; decided by tech-lead)

A bounded profile (at most about 1 h; x6, 1 repeat; a Release publish of the branch base; temporary
instrumentation - `performance.mark`/`measure` spans or `Stopwatch` to the console - never committed)
over `seed-5k`, `dist-5k`, `l2-seed-normal-10k`, `l3-seed-default`, `l3-dist-default` with
`--longest`, and `l3-drag-n-2m` for its breakdown. For click 1 against click 2 it splits the longest
task into: the click task (panel render); retarget and fill; chart model(s); `Pack`; stage draw (JS);
readouts `Flush`; Theory and legend render; style/layout (and which subtree, from the trace); GC.
Throwaway A/B patches, 2 repeats each (decided by tech-lead's review):

- **Warm-up**: the shipped `Steps()` at the shipped size (about 200 items), run synchronously right
  after live, on `seed-5k`, `l2-seed-normal-10k` and `l3-seed-default`. If R8 fails at that size, it
  is rerun once at the default size before lever 8 is declared out, and the size that wins is
  recorded. (The interpreter's first-call transform is per method; its optimisation and jiterpreter
  trace compiles are triggered by call and loop counts, so a small warm-up may leave the second kind
  cold.)
- **Lever 9** on `dist-5k`: option (a) and option (b), each also with the warm-up applied, so
  `dist-5k` is A/B'd under lever 8 too; under (b) the cost of the whole-panel render diffing every
  slider is read as well (`dist-5k` and the LAB03 release frame).
- The profile also reports the longest warm-up step task at x6 from its trace; a step longer than
  about 50 ms at x6 is split into one distribution per step.

Decision rules, fixed now:

- **R7**: LAB01's fill share of the warm first frame, for lever 7's trigger (b).
- **R8**: lever 8 is in if the warm-up brings click 1 within 15 ms of the later clicks on at least 2
  of the 3 labs (both repeats); otherwise it is out and the cold click is named. The JS share of the
  cold delta (the first cross-fade in `lab-stage.js`, the "stage draw (JS)" bucket) is a named
  residual, not a lever: a JS warm-up would draw, which *Domain* rule 1 forbids.
- **R9**: the lever 9 option that cuts `dist-5k`'s style/layout by at least 30 %; with none, a named
  residual.

The results go in *Open questions* (a spec commit by the main agent from the task's report); the
instrumentation and hacks are reverted. Time budget: at most about 1 h; small sizes only (the
user's rule that perf work stays short and off large data).

### Lever 8 - warm-up after live (not built: R8 failed)

**Not built** (task 3 struck; decided by tech-lead, open question 9). R8 failed at both sizes. At the
default size the warm-up removes the cold fill (LAB01 55 -> 21-24 ms, LAB03 52 -> 19 ms) but not the
click's own task (101-144 ms on click 1 with the warm-up, against 23-36 ms warm), which sets the
corrected reading; and its open step alone takes 64-124 ms at x6. A warm-up that renders would reach
the click's task, and *Domain* rule 1 forbids it. The shape designed for it (one completed scratch
session per `Steps(LabStageDraw)` call, bounded steps, idle check, OOM-filtered catch, a static
`_warmed` set at start) is kept in the git history of this spec, not in the code.

### Lever 9 - the panel's slider swap (not built: R9 failed)

**Not built** (task 4 struck; decided by tech-lead, open question 9). R9: neither option changed the
layout - the dirty/total layout object counts were 173/582 in every build - and option (b) raised
`l3-drag-n-2m`'s input dispatch from 18.6 to 52.8 ms per update (before task 2). The 90-113 ms Q-012
attributed to "the panel swaps its sliders" is a distribution's **first-visit layout** (about 10 ms
on a repeat visit), a named residual. `LabSlider`, the panels' slider loops and `Styles/app.css` are
unchanged.

### LAB03 size-drag dispatch (decided by tech-lead)

- New lab-generic `Labs/LabWorkWarning.razor`: `[Parameter, EditorRequired] Func<string?> Text`,
  read at render as `LabSlider` reads its values; it renders exactly today's
  `<p data-work-warning class="-mt-3 text-caption text-text-muted">` when the text is not null and
  nothing otherwise; `public void Refresh() => _ = InvokeAsync(StateHasChanged);`.
- `Lab03Panel.razor` renders `<LabWorkWarning @ref=... Text="..." />` for `Session.WorkWarning` and
  exposes `RefreshWorkWarning()`. `Lab03Lab.Changed`: on every change, `_panel?.RefreshWorkWarning()`
  when the warning text differs from the last shown; `_panel?.Refresh()` only when the change is not
  `UrlChange.Dragging` and the sizes differ from `_panelSizes` (the release - `DragEnded`, which
  `SliderKeyEnd` also sends -, a typed value, a key press, a preset, Reset), updating `_panelSizes`
  only there.
- Safe because during an `n` drag R is fixed, so `n`'s own cue message stays right; R's cue names
  `n` and is stale only until the release refreshes the panel, and R cannot be moved during the `n`
  drag; the same the other way round.
- LAB02 adopts the component (`Lab02Panel.razor`, `Lab02Lab.razor`): today it refreshes the whole
  panel whenever the warning text differs; it then refreshes the warning only. Safe: `Lab02Panel` has
  no size-dependent cue (no product limit or `EffectiveMax`). One markup form serves both labs.
  LAB02's drags are not gated (same component as LAB03); manual check 1 covers them.

### Lever 7 - a two-frame refill at small n (not built)

**Not built** (task 5 struck; decided by tech-lead, open question 9). Trigger (a) would hold, but the
corrected reading's maximum on `seed-5k` is click 1's own task (93-180 ms cold), which a two-frame
fill does not touch; on warm clicks it would save about 10 ms, half of the about 21 ms fill (R7), the
size of the run-to-run noise. `FillPolicy` and the `FillChange.Held` doc comment stay unchanged.
DEC-81 stays as an unused permission (product-owner, open question 10).

### `measure.mjs` reading of a discrete change (task 7; decided by tech-lead)

The reading had two defects (open question 9): it counted only tasks starting at or after the click's
dispatch, so the click's own task - the cold part - was invisible; and it ended a click's window at
the next dispatch, so the next click's own task could fall into it and set its maximum. In both
`clicks()` and `hold()`:

- each click's window starts at the start of its own task (the top-level task holding its dispatch;
  the lookup already exists), falling back to the dispatch timestamp;
- it ends at the start of the next click's own task (fallback: the next dispatch, then the existing
  end);
- the longest task is taken over that window, so the click's own task counts and the next click's
  never does; `longestTask` is unchanged, only its window;
- each case reports `value` (the maximum over clicks, its meaning unchanged), `click1` (click 1's
  longest), `later` (the median of the other clicks' longest) and `clickTask` as today; the
  `--longest` per-click lines print the window start they used;
- `test/Quant/perf/README.md` re-defines the reading; discrete tables from before Q-016 are not
  comparable with it.

## Domain

No aggregate, persistence, migration, engine or layout change. Rules:

1. ~~The warm-up never draws to the stage, renders, writes the URL, posts to the live region or
   changes the shown session.~~ No warm-up is built (R8).
2. No visible change from the work-warning component: the same markup, values, cues and
   announcements, at the same moments.
3. DEC-46, DEC-65, DEC-66 and DEC-67 are unchanged; DEC-81 is applied by no code (lever 7 not
   built).

## Acceptance

```
Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (LAB02, LAB03)
- existing data-work-warning tests stay green unchanged
```

The warm-up, lever 9 and lever 7 tests left *Acceptance* with their tasks (R8, R9, open question 9).
`measure.mjs` is a manual tool with no unit tests (as Q-012 task 7).

**Coverage map** (every rule a test or a named check):

- *Domain* rule 2: the work-warning host tests, and manual check 1 for the LAB02 and LAB03 warning
  on every rung and the LAB03 cue messages after the release.
- *Domain* rule 3: no code applies DEC-81; review.
- The LAB03 release refresh: manual check 1's "cue messages right after the release", plus the
  `l3-drag-n-2m` gate.
- The reading fix: the gate task prints each click's window start (`--longest`), checked against the
  trace by the task.

**Gate** (decided by tech-lead after the profile; the recorded method, `08-Testing-Strategy.md`): an
uninstrumented Release publish, x6 only, the base `main` at the branch point measured in the same
session, interleaved, the idle rAF recorded per run, no reruns (a noisy run is reported). Only task
2's change is gated; the discrete cases are recorded with the corrected reading for the named
residuals. No 100k, 1M or 5M sizes.

| Case | Reading | Gate | Runs |
|---|---|---|---|
| `l3-drag-n-2m` | the breakdown's `input dispatch`, mean per update | <= same-session base - 5 ms (profile base 18.6); p95 no worse than 1.05 x base (profile base 128.1); release to final draw reported (profile base 38) | 2 builds x 3 |
| `seed-5k`, `dist-5k`, `l2-seed-normal-10k`, `l2-dist-10k`, `l3-seed-default`, `l3-dist-default` | corrected longest task: `value`, `click1`, `later` | recorded, not gated: the named residuals' numbers | branch only, 1 repeat each |

Time: 6 drag runs (about 5 min), 6 discrete runs (about 6-7 min) and 2 publishes (about 8 min), about
20 min (tech-lead's estimate from the script's waits).

**Manual check 1** (headless Chrome, CSP enforced): on all three labs, a distribution change, New
seed, a preset and Reset look and announce as before; the LAB03 work warning appears and disappears
during an `n` drag across the level and the cue messages are right after the release; on LAB02 the
warning still updates on every rung of an `n` and an M drag; no console error or CSP violation.

## Results (task 6, 2026-10-19)

Base `acad593` (the merge-base with `main`, built from a `git archive` export) against the branch
`26c2277`; uninstrumented Release standalone publishes of Quant.Bff, Production, system Chrome 155
headless, x6, `--longest`, no reruns. Idle rAF 31.3 ms in the first run and 32.4-32.8 ms in every
other, so only these same-session numbers compare (Q-012 and Q-014 measured at 18 ms).

**Gate: `l3-drag-n-2m`**, base and branch interleaved, 3 repeats each:

| Build | Input dispatch, mean ms per update (r1 / r2 / r3, median) | p95 ms (median) | Release to final draw ms (median) |
|---|---|---|---|
| base | 20.0 / 18.5 / 19.0, **19.0** | 138.3 / 121.4 / 127.5, **127.5** | 33.1 / 52.3 / 41.8, **41.8** |
| branch | 10.0 / 11.2 / 11.3, **11.2** | 112.6 / 127.5 / 109.0, **112.6** | 33.3 / 39.2 / 47.1, **39.2** |

- Input dispatch: 11.2 against the limit 14.0 (base 19.0 − 5) - **pass**; every branch repeat is
  below every base repeat.
- p95: 112.6 against the limit 133.9 (1.05 × 127.5) - **pass**.
- Release to final draw (reported): 41.8 -> 39.2, the same within noise. The other breakdown parts
  stayed the same (animation frame 39.4 / 39.1, style/layout 11.1 / 11.5 ms per update); only the
  input dispatch moved.

**The six discrete cases** (branch only, 1 repeat each, the corrected reading of task 7; every
click's window started at its own task, 0.4-19.8 ms before the dispatch):

| Case | value (max over clicks) | click 1 | later (median) | click's own task (worst) |
|---|---|---|---|---|
| `seed-5k` | 139.8 | 139.8 | 83.5 | 139.8 |
| `dist-5k` | 208.7 | 208.7 | 91.3 | 127.7 |
| `l2-seed-normal-10k` | 145.4 | 145.4 | 82.0 | 145.4 |
| `l2-dist-10k` | 204.1 | 204.1 | 79.6 | 176.2 |
| `l3-seed-default` | 135.5 | 132.2 | 118.6 | 130.8 |
| `l3-dist-default` | 197.0 | 182.6 | 96.0 | 163.3 |

- **Named residual 1, the cold first click's own task** (Blazor's first event dispatch and render,
  interpreted .NET) sets a seed change's first click: `seed-5k` 139.8 ms with 124.6 ms of input,
  `l2-seed-normal-10k` 145.4 ms with 129.4 ms of input.
- **Named residual 2, a distribution's first-visit render and layout** sets the distribution cases:
  `dist-5k` click 1 208.7 ms with 109.4 ms of render (click 3, another first visit, 175.7);
  `l2-dist-10k` 204.1 ms (render 55.6, frame callback 139.3); `l3-dist-default` click 3 (to
  Binomial) 197.0 ms with 93.6 ms of render.
- `l3-seed-default` was noisy (later clicks 101.7 and 135.5, above the warm range the profile
  found); reported as is.
- These six are recorded, not gated (*Acceptance*); with levers 7-9 not built they are the named
  residuals' numbers (open question 11).

**Manual check 1** (x1, headless Chrome, CSP enforced, one script against base and branch, the two
transcripts diffed) - **pass**: on all three labs a distribution change, New seed, a preset and
Reset matched the base in page text, screenshots, URL and announcements (after New seed only the
random seed's values differ); the LAB03 work warning during an `n` drag at R = 4 000 across the
level appeared and disappeared on the right rungs (118 reads, 0 mismatches, the rung trace
identical to the base), and after the release End on the R slider gave the right cue ("n × R must
be at most 2 000 000: with n = 200, R can be at most 10 000."); LAB02's warning followed every rung
of an `n` drag at M = 50 and an M drag at n = 20 000 (0 mismatches, identical to the base); no CSP
violation on either build; the only console error, on both, is the `/favicon.ico` 404 that no page
serves.

Raw files: `C:\Users\1\AppData\Local\Temp\claude\C--KMG-Lumini\0da3e288-5444-4add-8ca2-4faa01ed2025\scratchpad\q0166\`
(`gate.log`, `j-*.json`, `runs.sh`, `manual.cjs`, `man-base.json`, `man-branch.json`).

## Architecture docs at merge

- `05-BFF-Topology.md`: the LAB03 panel renders on a size release, not per rung, and the
  work-warning line is its own component (LAB02 and LAB03); no warm-up paragraph; *Current state*
  rewrites the three residuals with the gate task's numbers - (1) the cold first click on each lab
  page: the click's own task, Blazor's first event dispatch and render with interpreted .NET, 93-180
  ms at x6 against 23-46 ms warm, plus the frame's cold buckets (the fill on LAB01 and LAB03, 52-57
  against 20-27 ms; `Pack` and draw on LAB02; the URL write, readouts flush and V8 GC, +5-10 ms
  each); (2) a distribution's first-visit layout, about 90-113 ms against about 10 ms on a repeat
  visit, correcting Q-012's "slider swap" attribution; (3) the LAB03 size drags after task 2 - and
  says that Q-012's and Q-014's discrete numbers were read without the click's own task; "not yet
  written" for this follow-up removed.
- `08-Testing-Strategy.md`: a discrete change's longest task is taken from the click's own task to
  the next click's own task, its own task included; click 1 and the later clicks are reported apart;
  discrete tables before Q-016 were read without the click's own task.
- `docs/Quant/spec/07-decisions.md`: DEC-68 appended (tech-lead's text, open question 11, with the
  gate's numbers); O-08's note appended (product-owner's text, open question 10).

## Plan

Quant.Web and the measurement script only. The bounded profile and the work-warning component ran
first; the profile's report decided, by R8 and R9, that neither the warm-up nor a lever 9 option is
built, and tech-lead decided lever 7 is not built either (open question 9). What remains is the
reading fix in `measure.mjs` (task 7) and the gate with manual check 1 (task 6). No `*.Sdk`,
endpoint, engine, migration, layout-table version or deployment order. No LabEngine file and no
LAB04 code (DEC-74).

- **Conditional tasks.** Tasks 3, 4 and 5 did not run: struck through with the reason and ticked, as
  Q-012 did; their tests left *Acceptance* with them.
- **Shared files.** `test/Quant/perf/measure.mjs` and its README: task 7.
- **Perf tasks** (1, 6): each at most about 1 h, x6 only, the stated repeats, small sizes only (no
  100k, 1M or 5M) - the user's rule that perf work stays short and off large data.
- **Waves**: {1, 2} (done) -> {7} -> {6}.
- **One-way doors**: none (no public contract changes; every change is reversible).

## Tasks

- [x] 1. Profile (manual, temporary instrumentation never committed): the cases and splits of
  *Profile first*, the warm-up A/B at the shipped size (default size once on a miss) on `seed-5k`,
  `l2-seed-normal-10k` and `l3-seed-default`, the lever 9 (a)/(b) A/B on `dist-5k` with the warm-up
  applied, 2 repeats each, the longest warm-up step, LAB01's fill share; reports the numbers and the
  R7/R8/R9 verdicts for the main agent's spec commit. Time budget about 1 h. No unit tests (manual
  tool). Results: open question 9. - Depends on: none
- [x] 2. `Labs/LabWorkWarning.razor`; `Lab03Panel` renders it with `RefreshWorkWarning()` and
  `Lab03Lab.Changed` refreshes the warning per change and the panel only on a non-drag size change
  (`_panelSizes`); `Lab02Panel`/`Lab02Lab` adopt it (warning, not panel). Tests: the existing
  data-work-warning host tests stay green unchanged. - Depends on: none
- [x] 3. ~~(if R8) Lever 8: `Lab01WarmUp`, `Lab02WarmUp`, `Lab03WarmUp` and `WarmUpAsync` in the
  three islands.~~ Not built: R8 failed at both sizes. At the default size the warm-up removes the cold
  fill (LAB01 55 -> 21-24 ms, LAB03 52 -> 19 ms) but not the click's own task (101-144 ms on click 1
  with the warm-up, against 23-36 ms warm), which sets the corrected reading. - Depends on: 1, 2
- [x] 4. ~~(by R9) Lever 9, the one option R9 names: (a) containment or (b) `LabSlider.Hidden`.~~ Not
  built: R9 - neither option changed layout (dirty/total 173/582 in every build); (b) raised
  `l3-drag-n-2m` dispatch 18.6 -> 52.8 ms/update. - Depends on: 1, 2
- [x] 5. ~~(if lever 7's trigger holds) Lever 7 on LAB01: `FillPolicy`'s `discreteItemsPerFrame`.~~
  Not built: the corrected reading's maximum on `seed-5k` is click 1's own task (93-180 ms cold),
  which a two-frame fill does not touch; on warm clicks it would save about 10 ms, half of the about
  21 ms fill (R7). - Depends on: 3, 4
- [x] 6. Gate and manual check 1: the *Acceptance* gate table (uninstrumented Release, x6, the
  same-session interleaved base for `l3-drag-n-2m` at 3 repeats, the six discrete cases on the branch
  at 1 repeat with the corrected reading, idle rAF recorded, no reruns; about 20 min), manual check 1,
  and the results with the named residuals reported for the spec's *Results* and the DEC-68 and O-08
  appends. No unit tests (manual tool). - Depends on: 2, 7
- [x] 7. `measure.mjs` reading fix: in `clicks()` and `hold()` each click's window runs from its own
  task's start to the next click's own task's start (fallbacks as in *Contracts*); `click1` and
  `later` reported beside `value`; `--longest` prints each window start; the README re-defines the
  reading and marks earlier discrete tables as not comparable. No unit tests (manual tool, as Q-012
  task 7). - Depends on: none

## Open questions

Answered:

1. **Scope and levers** - the profile first (levers 8 and 9 decided by R8 and R9), the LAB03
   work-warning component regardless, lever 7 conditional on LAB01 only, the rest out. Decided by
   tech-lead (Q-012's profile-first precedent; Q-012 reverted two unattributed levers).
2. **Lever 8 shape** - scratch session and frame per step, after a 500 ms delay, one step per task,
   stopped by a change, once per lab type. Default proposed by tech-lead. The card previews'
   scratch-session pattern.
3. **Lever 9 options** - containment or keep-all-hidden by the A/B, never both. Default proposed by
   tech-lead.
4. **LAB03 size-drag dispatch** - `LabWorkWarning`, the panel refreshed on release. Decided by
   tech-lead. LAB02's existing rule and Q-012's `LabLiveRegion` precedent.
5. **Gate** - the table above. Default proposed by tech-lead; under 1 h by the user's rule that perf
   work stays short.

6. **P1, lever 7's product question** - yes: a discrete change follows DEC-46's hold at every size;
   the changed control shows its new value at once, the last full view, readouts and Theory stay,
   unmarked, until the frame that draws the result, then switch together; the hold is allowed, not
   required, and covers about one frame at the default sizes - a longer delay is a performance miss,
   not a hold. Decided by product-owner - DEC-81 (refines DEC-46, reads PRD-01).
7. **No product change in levers 8, 9 and the work-warning component** - under these conditions: the
   warm-up changes no stage, readout, URL or live region and announces nothing, and input stays
   responsive; a hidden slider is truly hidden (`hidden`: not focusable, not in the accessibility
   tree, no layout space) and the visible panel is unchanged; the work-warning line keeps DEC-49's
   wording, style, rule and prerender, is not announced, and still updates every rung. Decided by
   product-owner.

8. **Spec review, 2026-10-19 (main agent and tech-lead), all applied.** Tech-lead: lever 7's guard
   and cap from the whole run (half the remainder halves every frame), with
   `Plan_DiscreteSecondFrame_FillsTheRest`, and small-n playback and seeks named as taking it; the
   warm-up opens its scratch session completed (`RunToEnd`), loops while not Final and still running
   with a cap of 64 and synthetic timestamps, catches and stops (the islands' OOM filter), sets the
   static `_warmed` at start, waits for an idle stage (20 tries), stops on a change, a reopen and
   dispose, and reports its longest step; `Steps(LabStageDraw)` with one scratch session per call and
   the renamed and added tests; the profile A/Bs the shipped size (the default size once on a miss),
   adds `l2-seed-normal-10k`, runs `dist-5k` under the warm-up, 2 repeats, and names the JS share of
   the cold delta; lever 9 (b) as a `Hidden` parameter on `LabSlider`'s root that clears the draft
   and cue, with the three slider-list host tests changed and the renamed test over all three labs;
   `l3-reopen-default` dropped from the gate, no reruns, the 2-click median and the dispatch field
   named; the LAB02 wording corrected and LAB02 added to manual check 1; the drawer and sheet check;
   the `FillChange.Held` comment fixed only with lever 7; the coverage map. Main agent: none beyond
   these.

9. **Profile results (task 1, 2026-10-19).** Standalone Release publishes, system Chrome 155
   headless, x6, `--longest`, about 33 min of measurement, 29 runs, no reruns; **idle rAF about 31 ms
   in every run** (Q-012 and Q-014 measured at 18 ms, so only same-session numbers compare). Raw logs
   and the parser: `C:\Users\1\AppData\Local\Temp\claude\C--KMG-Lumini\0da3e288-5444-4add-8ca2-4faa01ed2025\scratchpad\q016\`
   (`p1.log`, `ab.log`, `def.log`, `summ.py`). Decided by tech-lead:
   - **The dominant cold cost is the click's own task** - Blazor's first event dispatch and render,
     interpreted .NET - 93-180 ms on first clicks against 23-46 ms warm, on every lab; the warm-up
     does not touch it (101-144 ms on click 1 with the default-size warm-up).
   - **The frame's cold buckets**: LAB01 and LAB03 mainly the fill (.NET 52-57 ms cold against
     20-27 warm), then the URL write and the stage draw (JS, +4-7 ms each), the readouts flush
     (+5-10), render (+8) and V8 GC (+5-7, first click only); LAB02's fill is not cold - `Pack`
     (+18-21), draw (+10-25) and the URL write (+5-15) are. .NET GC was 0 on every click frame.
   - **R8 failed.** At the shipped size (about 200 items) the fill stayed cold on all three labs
     (52-69 ms on LAB01 and LAB03). Rerun once at the default size (5 000; 2 000 x 5; 1 x 4 000): click
     1 within 15 ms of the later clicks on LAB02 in both repeats (+3.2, +11.5), on LAB03 in one of two
     (+5.4, +22.9), on LAB01 in neither (+50.4, +30.5); it removes the cold fill (LAB01 55 -> 21-24 ms,
     click 1 157/173 -> 125/99; LAB03 52 -> 19 ms, click 1 137/128 -> 87/111), but its open step alone
     is 64-124 ms at x6. The JS share of the cold delta is LAB01 about 10-14 ms, LAB03 4-9, LAB02 15-40.
   - **R9 failed.** `dist-5k` click 1 holds a cold Layout of about 90-113 ms with 173/582 objects
     dirty, the same counts in every build - the base, the warm-up, containment (a) and hidden sliders
     (b); the same layout costs 9.5-12 ms on a repeat visit, so it is a distribution's first visit,
     not the slider swap. (b) raised `l3-drag-n-2m`'s input dispatch from 18.6 to 52.8 ms per update
     and its p95 from 128.1 to 275.7 (before task 2's change).
   - **R7**: LAB01's fill on warm first frames is 18.5-34 ms, median about 21 ms, 28-30 % of a warm
     longest task of about 69-75 ms - trigger (b) holds marginally; lever 7 is not built (task 5).
   - **The reading's two flaws**: it counted only tasks starting at or after the click's dispatch,
     so the click's own task was invisible; and it ended a click's window at the next dispatch, so the
     next click's own task could set its maximum (`seed-5k` click 2 = 131.4; `dist-5k` clicks 3 and 4
     = 157, 179). Fixed by task 7.
   - `l3-drag-n-2m` base: p95 128.1, input dispatch 18.6 ms per update, release to final draw 38.
10. **DEC-81 kept as an unused permission** (product-owner): it says the hold is allowed, not
    required, so shipping no hold complies; it settles what the user sees while a discrete change is
    pending, which comes back with O-08's AOT question. Its row gains a note. O-08's note is appended
    at close-out with product-owner's text: "Measured in spec Q-016: a discrete change's cold first
    click on every lab page costs the click's own task (Blazor's first dispatch and render,
    interpreted .NET), 93-180 ms at x6 against 23-46 ms warm, and the first layout of each
    distribution about 90-113 ms against about 10 ms on a repeat visit. No warm-up without rendering
    reaches either, so the cold cost goes with the parked AOT question. Like DEC-68's drags, it does
    not meet release criterion 4 (1.5); before release 1.0 either a measurement on a real ENG-60
    phone closes it or the owner accepts it." Decided by product-owner.
11. **Named residuals and DEC-68** (decided by tech-lead): (1) the cold first click on each lab page
    (open question 9); (2) a distribution's first-visit layout; (3) the LAB03 size drags above
    LAB02's dispatch after task 2 (the ladder slider and the product stop), with the gate's numbers.
    DEC-68 gains, at close-out with task 6's numbers: "Spec Q-016: LAB03's size drags no longer
    re-render the panel per rung - `l3-drag-n-2m` p95 <X> ms, input dispatch <Y> ms per update (base
    <B>)." DEC-68's terms are unchanged.

Open: none.
