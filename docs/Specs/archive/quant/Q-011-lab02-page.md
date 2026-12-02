# Q-011 - The LAB02 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web, LabEngine: `Lab02.WorkWarningLevel`'s value and one moved test), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/law-of-large-numbers`, DEC-48), extracts lab-generic
leaf components and control algorithms from LAB01's page types, changes `FillPolicy`'s plan
(items per progress unit), adds a second chart kind and a shared header to the stage module's
layout (version 3), and sets LAB02's performance and memory acceptance, with a named ENG-61
residual above a measured boundary (DEC-53). When the tier is unclear the higher one is taken
(CLAUDE.md).

Second spec of LAB02 (DEC-47): Q-010 (model, computation and link; no UI) -> **Q-011 (this
page)**. Order: Q-009 is merged; Q-010 merges only after this spec has passed `/spec-review`
(DEC-47); this spec's code starts after Q-010 merges, on its public types, and this branch is
rebased onto `main` then. LAB02 appears in the catalogue, the Labs menu, About and the home
page's featured labs only when this spec merges (DEC-33, DEC-47).

## Problem

After Q-010 the engine computes LAB02 - `Lab02Run`, `Lab02Snapshot`, `Lab02.Definition` and its
link - but nothing shows it, so the second lab of release 1.0 is invisible.

The page side is built for one lab:

- Every interactive type is LAB01's. In `src/Quant/Kmg.Lumini.Quant.Web/Labs/Lab01/`:
  `Lab01ChartModel` (histogram geometry), `Lab01Controls` (control specs and key algorithms in
  one class), `Lab01LinkNotices`, `Lab01Preview`, `Lab01ReadoutRoll`, `Lab01Session` (owns a
  `Lab01Run`), `Lab01StageFrame`, `Lab01StageSvg`. In `src/Quant/Kmg.Lumini.Quant.Web/Labs/`:
  `Lab01Lab.razor` (the island) and the components `Lab01Panel`, `Lab01Slider`,
  `Lab01PlaybackBar`, `Lab01Readouts`, `Lab01Header`, `Lab01Notices`, `Lab01TryThis`,
  `Lab01ParameterSheet`, `Lab01Theory`, `Lab01Stage`, `Lab01StageLegend`, `Lab01WhatYouSee`.
- Some pieces are already lab-agnostic and are reused as they are: `ILabStage` and
  `LabStageRegistry`, `ReadoutCadence`, `ReadoutAnnouncer`, `UrlSyncPolicy`, `ShortcutPolicy`,
  `Playback`, `ControlSpec`, `StageEnvironment`, `StageStartFlags`, `Transition`,
  `NumberFormat`, `LabCatalogue`/`LabEntry`/`LabGroup`, `LabCopyFallback`.
- `PreviewPolicy` is lab-agnostic except `HeroLinkQuery(Lab01Session)` (`PreviewPolicy.cs`),
  which is LAB01's. It stays as it is: the hero stays LAB01 (DEC-32), and `Lab02Preview` uses
  only its lab-agnostic members.
- `FillPolicy` (Q-009) mixes units: `Plan` compares the ready progress count with an item cap
  and clamps the item cap by a progress difference (`FillPolicy.cs`, `Plan`). For LAB01 one
  progress unit is one item; for LAB02 one observation index k is M items, so the caps would be
  off by a factor of M.
- The JS bridge and interop are named for LAB01 (`Lab01StageBridge`, `Lab01StageInterop`) but
  route by stage id through the registry; `wwwroot/js/lab-stage.js` draws only histograms
  (layout table v2, `drawFrame` with bars, overlay and strip).
- `LabCatalogue.Built` holds LAB01 only; `LabPreview.razor` switches on `Lab01.Id`;
  `Pages/About.razor` names one built lab (`LabCatalogue.Get(Lab01.Id)`,
  `src/Quant/Kmg.Lumini.Quant.Bff/Components/Pages/About.razor:65`).

## Outcome

- `GET /labs/law-of-large-numbers` answers the LAB02 page, server-rendered with its island
  prerendered (DEC-09, DEC-15): title, description, the static h1, the explanation and caveats,
  and both charts as inline SVG in their ready state - the E[X] line, the band, empty paths, the
  readouts "—" with their reasons, the work-warning line when the query's `n × M` is above the
  level - so a crawler and a no-script reader see a complete page. A query string opens that
  state (Q-010 `LabLink` over `Lab02.Definition`), with its notices. Above
  `Lab02.WorkWarningLevel` the server computes no draw: both charts show their axes, the line and
  the band with no paths and the caption "Too many draws to compute in advance - this run is
  computed in your browser." (DEC-54).
- Once WebAssembly starts, the island takes over: a Canvas 2D stage with two charts always
  shown (DEC-50) - *Running means* (the primary stage: M running-mean paths, sequence 1
  highlighted, the line and the band) and under it a smaller *Error* chart on log-log axes; a
  parameter panel, presets, Try this, readouts, a playback bar (1x = 100 observations per
  second) and a seed chip, all live, with Q-009's fill, preview, hold and stage tag
  (DEC-44..46).
- Cauchy shows no theoretical line and no band, an empty Error chart, and labels E[X] and
  everything derived from it "Undefined - LLN does not apply." (LAB02-5).
- The panel shows "n × M = <total> draws" ("500 000", "2.5 M") when `n × M` exceeds
  `Lab02.WorkWarningLevel` (DEC-49).
- LAB02 is listed in the catalogue after LAB01 (with a card preview), the Labs menu, About's
  *Now* and among the featured labs; the hero stays LAB01 (DEC-26, DEC-32, DEC-52).
- LAB01 behaves exactly as before: the extraction and the layout change change no LAB01
  behaviour or URL. Every existing test passes verbatim except these, which this spec edits
  (each in the task that breaks it):
  - `Lab01ChartModelTests.Pack_ReusedBuffers_RoundTripThroughTheLayoutTable` asserts layout
    version 2; it asserts version 3.
  - `LabCatalogueTests.cs:75` asserts `InGroup(ProbabilityAndStatistics) == [Hero]`; it asserts
    `[LAB01, LAB02]` in catalogue order.
  - `LabCatalogueTests.cs:88` asserts `Prerequisites == Prerequisites.ToLowerInvariant()`, which
    "the Distributions lab helps" fails; it asserts that the prerequisites start with a
    lower-case letter.
  - `LabCatalogueTests.cs:106-110` `DefinitionOf` gains a `Lab02.Id => Lab02.Definition` arm.
  - `QuantBffHostTests.HomeLabs.cs:150` `cards.Single()` fails with two featured labs; it
    asserts the LAB01 card (by its href) carries its question, and the LAB02 card its own.
  - `QuantBffHostTests.HomeLabs.cs:272` and `:274` assert 40 bars and one `<svg>` on every card
    island; they apply to the LAB01 card, and the LAB02 card gets its own test (*Acceptance*).
  - Q-010's `LabDefinitionTests.Lab02_WorkWarningLevel_IsOneMillionDraws` breaks when the level
    is retuned; it is replaced in `Kmg.Lumini.Quant.LabEngine.UnitTests` by
    `LabDefinitionTests.WorkWarningLevel_IsOneTwoFiveValueNotBelowHundredThousand`.
  - `FillPolicyTests` pass verbatim only because `Plan` takes `int itemsPerUnit = 1` as a
    defaulted last parameter (*FillPolicy*); `Lab01ControlsTests` pass through `Lab01Controls`'
    forwards.
- LAB02's frame budgets and memory are measured and recorded here (R5, Q-010 item 8); ENG-61
  holds up to the measured boundary N* and the miss above it is a named residual until O-08 is
  decided (DEC-53).

## Out of scope

- **LAB02's engine**: Q-010 (values, link, presets, Try-this sets, `Lab02.WorkWarningLevel`'s
  first value). A gap found here goes back into Q-010 before it merges (DEC-47). This spec only
  retunes `Lab02.WorkWarningLevel` to the measured N* (DEC-53).
- **A compute worker or AOT**: out, as in Q-009. A worker would not meet 500 ms at 5 M draws
  either (5-8.5 s of interpreted compute at x6) and is reserved by O-08, which stays open with
  x6 the proxy (Owner, 2026-10-16).
- **A changed range**: LAB02 keeps n 1..100 000 and M 1..50 (DEC-53, owner).
- **WebGL2**: not needed - Canvas 2D sampling exact running means (Q4, tech-lead); it stays the
  path for LAB06/LAB08 (spike FINDINGS 2).
- **A lab-generic session (`ILabSession`), panel or chart model**: not now (Q2, tech-lead);
  LAB03 decides whether one is worth it.
- **Selecting the highlighted sequence**: always sequence 1 (DEC-48); an `hl` key is a later,
  additive change.
- **A view key**: none - both charts are always shown (DEC-50); Q-010's definition is unchanged.
- **LAB01 render-cost work**: the follow-up "LAB01 render cost" (Q-009 open question 27).
- **The Readouts overflow for a 9-character value**: its own Tier 0 fix off `main` (Q-009).

## Contracts

No `*.Sdk`, no API endpoint. The contracts are the page route, the island's parameters, the
stage module's exports and layout, and the C# types below.

### Lab-generic types extracted from LAB01's (tech-lead, Q2)

Extracted into `Labs/` with LAB01 moved onto them, no behaviour change; no `ILabSession` and no
generic `LabPanel`. Each takes plain values (`ParameterValues`, `ControlSpec`, `Playback`,
`Seed`), its strings, and plain delegates (Q-009 rule 22):

| Type | From | Shape |
|---|---|---|
| `LabControls` (static) | the algorithms of `Lab01Controls` | `NextValue`, `DragValue`, `NextChoice`, `SplitRepeat`, `KeyTakesDragPath`, `UniformStop`, `SliderPositions`, `SliderValue`, `PositionOf`, the ladder logic - over a `ControlSpec` (`Lab01Controls.cs`). `Lab01Controls` keeps its table and its public signatures as thin forwards |
| `LabSlider`, `LabSegmented` (if the segmented markup in `Lab01Panel` is self-contained; the plan checks), `LabParameterSheet`, `LabPlaybackBar`, `LabHeader`, `LabNotices`, `LabTryThis` | the `Lab01*` components of the same role | plain values, strings and delegates |
| `LabStageBridge`, `LabStageInterop`, `LabStageDraw` | `Lab01StageBridge`, `Lab01StageInterop`, the draw delegate `Lab01StageDraw` (`Lab01StageFrame.cs`) | renamed in one commit, with the module's bridge lookup and its header comments; unchanged exports; `draw` carries the layout kind |
| `StageLayout` (static, `Labs/StageLayout.cs`) | the header of `Lab01ChartModel`'s layout | the layout header shared by every kind (see *Stage module*) |

Kept per lab, LAB02's new under `Labs/Lab02/` mirroring `Labs/Lab01/`: the session
(`Lab02Session`), the per-frame step (`Lab02StageFrame`), the chart model (`Lab02ChartModel`),
the readouts model (`Lab02ReadoutRoll`), the link notices (`Lab02LinkNotices`), the control
table (`Lab02Controls`), the stage SVG (`Lab02StageSvg`), the card preview (`Lab02Preview`). In
`Labs/`, beside LAB01's: the island (`Lab02Lab.razor`), the panel (`Lab02Panel`, composing the
generic parts), `Lab02Stage`, `Lab02StageLegend`, `Lab02Readouts`, `Lab02Theory`,
`Lab02WhatYouSee`. The text is `Text.Lab02Text`.

### FillPolicy: items per progress unit (tech-lead, Q3; prerequisite)

`FillPolicy.Plan` takes an `itemsPerUnit` argument - the items one progress unit holds (LAB02:
the current M; LAB01: 1). The preview stop becomes `ready * itemsPerUnit >= previewCap`, and the
item cap is `min(cap, (target - ready) * itemsPerUnit)`. The argument is the defaulted last
parameter, `Plan(int ready, int max, int progress, FillChange change, int itemsPerUnit = 1)`, so
LAB01's calls and the existing `FillPolicyTests` stay verbatim and LAB01's behaviour is
unchanged; a value below 1 throws `ArgumentOutOfRangeException`. `FillPlan.ItemCap` stays an item
count.

### Page and island

- `src/Quant/Kmg.Lumini.Quant.Bff/Components/Pages/Labs/LawOfLargeNumbers.razor`,
  `@page "/labs/law-of-large-numbers"`, the Q-006 page shape: `<PageTitle>` "Law of large
  numbers - Quant" (DEC-35), meta description, static h1, *What you see* and *Caveats*, a
  `<noscript>` notice, the island; CSS grid with the island's top-level elements in named areas;
  `noindex` (DEC-17); no cookie, no new CSP source.
- `src/Quant/Kmg.Lumini.Quant.Web/Labs/Lab02Lab.razor`, `@rendermode InteractiveWebAssembly`
  with prerender, parameter `string? Query`, the Q-006 island lifecycle (prerender SVG until the
  first draw, `stageLive`, start-failure notice, same-page navigation through `Reopen`, disposal
  through `stop`), with the fill before live bounded (*Fill before live*, DEC-54).

### Stage module: layout v3 and the paths chart (tech-lead, Q4)

The layout table goes to version 3, C# and module in one commit. `Labs/StageLayout.cs` holds the
header shared by every kind: `Version = 3`, `[0] Version`, `[1] Kind` (0 continuous, 1
discrete, 2 paths), `[6] Progress`, `[10] TagKind`, `[11] Prefix`; `drawTag` is shared; the
other entries per kind, each kind's model writing the shared header at `StageLayout`'s indices.
LAB01's indices 2-5 and 7-9 keep their meaning. The paths kind's entries - path count, points
per path, highlight index, x axis, n (the run's max, so the module knows the grid's identity),
has-line, has-band, the Error chart's plot area, its message
kind (none, all zero, undefined), the error-grid count, the error-grid offset and the error-y
offset - are packed as the plan sets. Its geometry header carries E[X] and σ (NaN under
Cauchy), so the Error chart's reference line σ/√k needs no band block: it is drawn with the band
off too, as a straight line on log-log axes.

Geometry of the paths kind (Q12, tech-lead): the Running means grid's k values once, then M × G
y values path-major (the running means at the grid points), then the band half-widths at the
grid points. The Error chart always uses the log grid for n - the grid `Lab02ChartModel` builds
for x = Log, depending on n only. Under x = Log both charts share one grid block and one y block
(packed once; the error-grid and error-y offsets point at them). Under x = Linear the pack adds
the log grid and an M × G_log block of running means at it (at most 1 600 points plus the
progress point). The Error values are |y − E[X]| and the reference line σ/√k, from the header.
`Lab02ChartModel` computes the Error points, the gaps (a zero error is not drawn) and the message
kind; the SVG and the tests read them from the model, and the module mirrors only the zero gap
and the mapping. "Every error is 0" is decided over the drawn points with k >= 1; at progress 0
the Error chart is empty with no message.

The module and the SVG clamp every mapped coordinate (to ±1e5 px of the plot), so a Cauchy
extreme or a degenerate range never reaches the canvas or the SVG as an unbounded value.

The module draws (DEC-51): the band as a fill in the `theory` role (alpha 0.14 dark / 0.12
light, no glow) with 1px full-colour `theory` edges; E[X] as the 2px dashed `theory` line;
sequence 1 in the `highlight` role, 2px, glow in dark only; the other sequences in `empirical`
at reduced alpha, 1px. How the fill alpha is exposed as a token is the plan's (DS-04); no new
colour role. Transitions (UX-13): morph matches points by index (the grid is shared and depends
on the x axis and n only), grow appends points as progress advances, new or removed paths fade,
cross-fade for structure and seed changes. The paths kind's `sameShape` is per transition and
compares the grid's identity (n and x, from the layout), not only the counts: Morph needs the
same grid (n and x) and the same path count; Grow needs the same grid, and the path count may
differ (so a `seqs` Grow does not fall back to a cross-fade). A changed grid never morphs or
grows. The rule is the module's (JS-only, no JS runner): manual check 1 covers it; the C# side
is tested by `Pack_PathsLayout_CarriesObservationsAndXAxisForGridIdentity`.
`draw` copies the views before returning, as today.

### C# types in Quant.Web (plain, unit-tested)

| Type | Responsibility |
|---|---|
| `Labs.Lab02.Lab02Controls` | the `ControlSpec` table for LAB02: catalogue rows as LAB01, `x0` -5 .. 5 and `gamma` 0.1 .. 5, `n` the 1-2-5 ladder 1 .. 100 000 (as LAB01's), `seqs` 1 .. 50 step 1 / page 5, `x` segmented, `band` a checkbox |
| `Labs.Lab02.ILab02Computation`, `Labs.Lab02.Lab02RunComputation` | the session's computation seam, matching `ILab01Computation`/`Lab01RunComputation` (`src/Quant/Kmg.Lumini.Quant.Web/Labs/Lab01/Lab01Session.cs`): `Ready`, `Max`, `Retarget`, `Fill`, `Snapshot`, `Provisional`, plus `RunningMean(sequence, k)` and `Sequences` for the chart model. The default owns one `Lab02Run` and creates it with `Lab02Run.Unfilled(Lab02Parameters, Seed)` (Q-010 task 6), never the filling constructor, so creating it at any size computes nothing (Ready = 0); the fill before live (when n × M <= N*) is then an explicit full `Fill` (*Fill before live*) |
| `Labs.Lab02.Lab02Session` | composes `ParameterValues`, `Seed`, `Playback` (1x = 100 observations per second) and one `ILab02Computation`; Q-009's fill pattern (`Refresh(FillPolicy, timestampMs)`, `Shown`/`Complete` pairs, change kinds incl. `AfterMove`); the bounded fill before live (DEC-54) and `HasResult` (false until the first complete frame); the transition per parameter class (UX-13); the canonical query and Share URL; the work-warning state; the constants `PreviewItemsPerFrame`, `HoldItemsPerFrame`, `RefillItemsPerFrame` (as `Lab01Session`) |
| `Labs.Lab02.Lab02StageFrame` | Q-009's per-frame step for LAB02, with LAB02's three caps and items per unit = current M; builds the chart model only in a frame that takes `Shown`, and re-packs the held model during a hold |
| `Labs.Lab02.Lab02ChartModel` | from a `Lab02Snapshot`, the computation's `RunningMean(j, k)` and the view parameters: the shared k-grid and the Error chart's log grid, every path's points, the line, the band, the Error chart's points, gaps and message kind, axis ranges and ticks, the legend entries, the pack for `draw` and the SVG prerender. It owns its points (reused buffers, Q-009 rule 24), so a held view never reads the run |
| `Labs.Lab02.Lab02ReadoutRoll` | the readouts and their marks (DEC-45) from the shown snapshot |
| `Labs.Lab02.Lab02LinkNotices` | the link's notices, LAB02's labels |
| `Labs.StageLayout` | the shared layout header (version 3) |
| `Text.Lab02Text`, `Text.Formulas` additions | every LAB02 string and formula; the undefined text for `NoFiniteMean` in `LabText.ForUndefined` |
| `Formatting.NumberFormat.WorkTotal` | the work-warning total (DEC-49): below 1 000 000 the exact total as a grouped integer (`NumberFormat.Integer`, "500 000", "999 999"); from 1 000 000 millions with exactly one decimal, ".0" kept, a no-break space before "M" ("1.0 M", "2.5 M", "5.0 M"), rounded half away from zero; never "k" and never "0.x M" |

### Behaviour rules

**Parameters and controls**: as LAB01 for the catalogue rows (Q-006 table, steps, range labels,
messages, Uniform stop, DEC-29 session values); `x0` slider and field -5 .. 5, `gamma` 0.1 .. 5;
`n` ladder; `seqs` (DEC-50): slider and editable field 1 .. 50, step 1, Page Up/Down 5,
Home/End to the ends, range labels "1" and "50", label "Sequences M"; `x` segmented "Log /
Linear", labelled "Running means x-axis", applying to the Running means chart only; `band` a
checkbox "Show band" - under Cauchy shown but not selectable, with "No band: Cauchy has no
finite mean." (DEC-48, DEC-50). Model sliders (catalogue model parameters, `x0`, `gamma`)
preview during a continuous move (DEC-44); a drag, a single key press or a typed value on `n`
or `seqs` holds, with no preview (DEC-46, DEC-50); existing paths never retract during a `seqs`
change (LAB02-4); `x` and `band` are View - they redraw at once without a fill.

**Release after a move** (Q-009 rule 7, tech-lead): `Lab02Session` records (n, M) at the start of
a continuous move. On release, `AfterMove` (the refill cap) applies only if neither n nor M grew
during the move; otherwise the release is `Discrete` with the hold cap. An affine model drag
(Normal, Uniform, Exponential, Cauchy) fills nothing and never reaches `AfterMove`.

**Transitions** (UX-13, tech-lead): `x` cross-fades (a session override of the View class: `x`
changes the grid); `n` cross-fades, always, with no exception - every n change changes the grid,
which covers k = 1 .. n on the x-domain [1, max(n, 2)] - with progress clamped to the new n (ENG-13); `seqs` grows (new or removed paths
fade); `band` redraws at once; structure and seed changes cross-fade.

**Fill before live** (ENG-62, tech-lead; DEC-54, product-owner): every fill that runs before the
stage is live - the server prerender, the `Lab02Session` constructor and `Reopen` - completes
synchronously only when `n × M <= Lab02.WorkWarningLevel` (N*). Above N* none of them computes a
draw: the prerender and the no-script view draw both charts' axes, the E[X] line and the band
(where they apply, never under Cauchy) with no paths, the work-warning line, and in each chart a
caption centred and styled like the Cauchy empty state: "Too many draws to compute in advance -
this run is computed in your browser."; the readouts that depend on the draws (x̄ₖ,
|x̄ₖ − E[X]|, inside the band) show "—" with the reason "Too many draws to compute in advance.",
while E[X], σ/√k at the linked k and Observations k / n show their values (Cauchy keeps
"Undefined - LLN does not apply."). Those theory readouts come from
`Lab02Theory.For(Lab02Parameters)` (Q-010 task 6), with no run. The computation is created with
`Lab02Run.Unfilled` at every size, so creating it computes nothing; at or below N* the fill
before live is an explicit full fill. The island starts live, removes the captions and fills
through the DEC-46 hold path ("Updating…" after 1 s counted from its first frame). Above N*
`Lab02Session.HasResult` is false until the first complete frame; until then the stage and the
readouts render the DEC-54 state, the draw-dependent readouts show "—" with "Computing…" (not
announced), and that frame is drawn with no morph. A computation failure in that window sets
`Failed` and keeps the DEC-54 state - there is no earlier view to keep; unlike `Lab01Session`,
which throws on its first failure, `Lab02Session` never throws there. At or below N* the
behaviour is unchanged (`HasResult` is true from the constructor's fill). Rationale: an
anonymous GET at 5 M draws would compute 5 M draws and allocate about 120 MB on the server
(Quant.Bff has no rate limiting), and the browser would block for seconds at start and on
`Reopen`.

**Charts** (DEC-50, doc 04): both always shown, no choice and no view key. *Running means* is
the primary stage - each sequence's x̄ₖ against k for k = 1 .. the progress, the line E[X], the
band E[X] ± 1.96·σ/√k labelled "≈ 95 % band (normal approximation)", sequence 1 highlighted,
every one of the M paths drawn (none subset, ENG-64/DS-14). *Error* is a smaller secondary chart
under it, with its own viewBox height and its own log x scale with its own ticks and axis
titles - |x̄ₖ − E[X]| of every path on log-log axes (always, whatever the x-axis control says)
with the reference line σ/√k, drawn whether the band is on or off. A point whose error is
exactly 0 is not drawn (a gap); if every drawn error with k >= 1 is 0 (σ = 0, "No spread, no
band") the Error chart shows "Every error is 0: nothing to show on a log scale."; at progress 0
it is empty with no message.

**Sampling** (Q4, tech-lead): one k-grid shared by all paths, depending on the x axis and n only
(not on progress), so playback appends points and morph matches by index; at most 2 points per
viewBox column of the 800-unit plot (at most 1 600 points); on a log axis every integer k where
columns are wider than one step; k = 1 always, and the current progress k appended; y =
`RunningMean(j, k)` exactly, at grid points <= progress, and during a provisional frame at grid
points <= `Prefix` (not the progress). The Error chart's grid is the log grid for n (Q12). No
min/max envelope. The full recompute happens only when the grid changes or on a model or view
change; when progress crosses grid points the model appends the newly covered grid points (M
values each) and nothing more, and between grid points only the appended progress point (M
values) changes.

**Axis ranges** (tech-lead): from parameters only, never from the data or the progress. Running
means y: for a catalogue distribution E[X] ± 3σ clipped to the support, with a non-zero span
when σ = 0; under Cauchy x₀ ± 10γ, clipped, not fitted to extremes (running means can reach
about 1e16·γ/k). Error y: from σ and n. x on a log axis: [1, max(n, 2)], so n = 1 has a
non-empty domain.

**Held view** (DEC-46, tech-lead): a held view cannot be rebuilt from the run (the snapshot holds
O(M) values at k, after `Retarget` the buffers hold the new inputs', and `RunningMean` throws
beyond `Ready`). So `Lab02ChartModel` is computed only in the frame that takes `Shown` (Final or
Provisional) while the run is at those inputs, and owns its points; a hold re-packs it without
reading the run; an `x` change during a hold waits until the hold ends; a `band` change applies
at once.

**Legend** (DEC-51): "Sequence 1" (highlight); "Other sequences" (no entry when M = 1); the line
and the band with their labels. Meaning never by colour alone: the highlighted path is thicker
and named in the legend; the band is a filled region with its label.

**Cauchy** (LAB02-5): no line, no band, the band checkbox not selectable with its reason; the
running means are drawn; the Error chart is empty with "Undefined - LLN does not apply."; every
readout depending on E[X] or σ shows "—" with that reason (`NoFiniteMean`).

**Playback** (ENG-04, UX-20..24): as LAB01 - nine speeds, Play/Pause/Step/Restart/Run to end,
scrubber, shortcuts (DEC-31) - with 1x = 100 observations per second (doc 04); Step adds one
observation to every sequence.

**Readouts** (doc 04 as amended by DEC-48, at the current k): Observations k / n; x̄ₖ of sequence
1 and E[X]; |x̄ₖ − E[X]| of sequence 1; σ/√k; the share of sequences inside the closed band
against "≈ 0.95". Four significant digits; marks per DEC-45 during a preview; "—" with reasons at
k = 0 and for Cauchy.

**Theory** (Q11, product-owner): always x̄ₖ = (X₁ + … + Xₖ)/k and the band E[X] ± 1.96·σ/√k;
then E[X] and σ for the selected distribution only - Normal μ, σ; Uniform (a+b)/2, (b−a)/√12;
Exponential 1/λ, 1/λ; Binomial mp, √(mp(1−p)); Poisson λ, √λ. Cauchy: "E[X] and σ are
undefined" and the Cauchy text, no band formula. No pdf/pmf. The block switches with the shown
result (DEC-46).

**Work warning** (ENG-63, DEC-49): under the Sequences control, muted, never blocking,
"n × M = <total> draws" - the total from `NumberFormat.WorkTotal` (a grouped integer below
1 000 000, "500 000"; millions with one decimal from 1 000 000, "2.5 M", a no-break space before
"M"), "×" U+00D7 - shown when `n × M > Lab02.WorkWarningLevel`, hidden otherwise, in the
prerender as live; not announced.

**Frame budget at LAB02's sizes** (DEC-53, owner; tech-lead facts): ENG-61's 500 ms binds only
drag releases - a Binomial/Poisson model-drag release (rebuilds `r`, O(n·M)), a `seqs`-drag release (new
sequences × n). An `n`-drag release is a cross-fade redraw at the unchanged progress (ENG-13):
the (n' − n)·M new items are not visible at release and fill in the background; once progress
passes the old n - Play, Run to end, scrub or Step - the DEC-46 hold applies under ENG-62. Affine model drags
(Normal, Uniform, Exponential, Cauchy) fill nothing (Q-010 item 4) and draw the exact result
every frame at any size. Seed, distribution, preset and Try this are discrete changes under
ENG-62, judged by the longest main-thread task, as Q-009. LAB02's per-item cost is expected at
about 1.0-1.7 us at x6 (one generator per sequence, no per-item stream seeding - LAB01's 4.1 us
was its per-item stream seeding; to be measured), so about 16-28 k items per x6 frame and about
0.25-0.4 M items in 500 ms. ENG-61 therefore applies to LAB02 up to N*: the largest 1-2-5 value
of n × M at which ENG-61 is measured to hold at x6 (default 1 000 000 if it passes, never below
100 000). `Lab02.WorkWarningLevel` is set to N* (retuned from Q-010's 1 000 000 by the
measurement). Above N* the page holds per DEC-46 ("Updating…" after 1 s, the existing hold
path; ENG-62 holds while each frame stays in budget) with the work-warning line, and the miss
is a named residual in this spec and in 05-BFF-Topology *Current state* until O-08 is decided.
If ENG-61 fails even at 100 000 (DEC-53's floor), that is an escalation to the main agent, not a
silently chosen value.

**Fill caps** (Q3, tech-lead): constants in `Lab02Session`, set by the profile task by Q-009
rule 7's method at M = 50:
- `PreviewItemsPerFrame` at least 10 000 (the default work, 2 000 × 5) and fitting one x6 frame;
- `HoldItemsPerFrame` from the costliest hold item (seed vs distribution change; Normal's
  `InverseCdf` likely the worst), never below playback's largest per-frame advance:
  64 × 100 /s × 50 ms × M = 16 000 items at M = 50;
- `RefillItemsPerFrame` from the Binomial/Poisson `r` refill, never below the hold cap.

A cap that cannot reach its floor is a finding for the main agent, not a silent choice. A
multi-second "Updating…" above N* is acceptable.

**Link** (ENG-40..43): as LAB01 - `replaceUrl` through `UrlSyncPolicy`, Share copies
`/labs/law-of-large-numbers?` + `LabLink.Format`, notices from `LinkParseResult`.

**Accessibility** (A11Y-01..06): as LAB01; the stage's text alternative is a summary sentence
and a table of the readouts; meaning never by colour alone (see *Legend*); reduced motion as
DEC-30.

**Catalogue and shell** (DEC-33..35, DEC-52): `LabCatalogue.Built` gains LAB02 after LAB01
(group Probability and statistics, the question "Why does the average of many draws settle
down, and how fast?", prerequisites "high-school algebra; the Distributions lab helps", about
10 min, default link `v=1&s=3f9a01c2`), so the card's meta line reads "Prerequisites:
high-school algebra; the Distributions lab helps · About 10 min"; `LabPreview` switches on
`Lab02.Id` to `Lab02Preview` - a still of the default Completed state, playing once at 4x on
hover or focus on devices with hover (DEC-33); the Labs menu lists LAB02; `About.razor` lists
every built lab under *Now* in lab order; LAB02 is among `LabCatalogue.Featured`; the hero stays
LAB01 (DEC-32).

**Methodology** (DEC-34, product-owner): *Transforms* gains Cauchy x₀ + γ·tan(π(U − ½));
*Statistics* gains the affine running mean; *Streams* gains LAB02's layout - one stream
`("lab02", "obs", j)` per sequence, observation i its (i+1)-th uniform.

### LAB02 copy (Default, product-owner)

Verbatim in `Text.Lab02Text` (Q10; no DEC row, Q-006 precedent):

- **Title** "Law of large numbers"; **description** "Watch running averages of random draws
  settle on the true mean, see how fast the error shrinks, and meet a distribution where they
  never settle."
- **What you see**: "Each line is one sequence of independent draws from the distribution you
  choose. At every step k it shows the average of the first k draws. The dashed horizontal line
  is the mean E[X] the distribution predicts, and the shaded band around it shrinks like
  1.96·σ/√k: for a normal source about 95 % of the averages sit inside it at any k. The first
  sequence is highlighted; its numbers are on the right. The smaller chart below shows how far
  each average is from E[X], on log-log axes, next to the reference line σ/√k."
- **Theory** lead (LAB02-2): "If the draws are independent and come from one distribution with
  a finite mean, their running average converges to that mean as k grows - the law of large
  numbers. It says nothing about any single step: the error can grow for a while before it
  shrinks again. When the variance is finite too, the typical error falls like σ/√k, so four
  times as many draws halve it."
- **Cauchy**: "The Cauchy distribution has no finite mean, so the law of large numbers does not
  apply: one extreme draw can move the average at any time, however many draws came before. The
  average of k Cauchy draws has the same distribution as a single draw, whatever k is."
- **Caveats**: "The band is a normal approximation: for a skewed or discrete source its true
  coverage at a small k is not exactly 95 %." / "The share inside the band varies from run to
  run; with 50 sequences it is usually within a few points of 95 %, not exactly 95 %." / "A log
  x-axis spreads out the early steps, where the averages move most." / "The band is about the
  averages at one k, not about whole paths: over a long run most paths leave it at some point."
- **Presets**: "Bell curve", "Waiting times", "Coin flips", "Rare events", "Heavy tails".
- **Try this** (ids Q-010):
  - "Most paths stay in the band" - "Close to 95 % of the 50 averages end inside the band. Press
    New seed a few times: the share moves, but stays near 0.95."
  - "The long run" - "On the Error chart the errors fall roughly along the σ/√k line: ten times
    as many draws cut them about threefold."
  - "No spread, no band" - "With p = 1 every draw is 20: the band collapses onto the line and
    every average equals E[X]."
  - "Averages that never settle" - "Scrub through the run: every so often one extreme draw
    throws an average off, even late in the run."
  - "One path wanders" - "Scrub through the run: the average does not get closer at every step
    - it can drift away for a while before it comes back. Press New seed for another path."
- **Labels**: Distribution (Normal / Uniform / Exponential / Binomial / Poisson / Cauchy); the
  catalogue labels as LAB01; Location x₀; Scale γ; Observations n; Sequences M; Running means
  x-axis (Log / Linear); Show band; "No band: Cauchy has no finite mean.".
- **Work warning**: "n × M = <total> draws" (DEC-49: "n × M = 500 000 draws",
  "n × M = 2.5 M draws").
- **Above the level** (DEC-54): caption "Too many draws to compute in advance - this run is
  computed in your browser."; readout reason "Too many draws to compute in advance."; until the
  first complete frame "Computing…".
- **Error chart messages**: "Every error is 0: nothing to show on a log scale."; "Undefined -
  LLN does not apply.".
- **Legend**: "Sequence 1", "Other sequences", "≈ 95 % band (normal approximation)".
- **Readouts**: Observations; Running mean x̄ₖ (sequence 1); Mean E[X]; Error |x̄ₖ − E[X]|;
  Standard error σ/√k; Inside the band (share of sequences) vs ≈ 0.95.
- **Axes**: Running means x "Observations k", y "Running mean x̄ₖ"; Error x "Observations k",
  y "Error |x̄ₖ − E[X]|".
- **Undefined**: "Undefined - LLN does not apply." (`NoFiniteMean`).

- **Chart names, summary and the phone strip** (default proposed by product-owner during tasks 14-15): the Running means chart's accessible name "Running means of the sequences"; the Error chart's "Errors of the running means on log-log axes" (names stay true in every state); the summary "Running means of {M sequences} over {k / n observations} from the {Distribution} distribution: sequence 1 highlighted, {theory}; below, {errors}." with {theory} = "the mean E[X] as a dashed line inside the shaded ≈ 95 % band" (band on) / "the mean E[X] as a dashed line" (band off) / "no mean line and no band, since Cauchy has no finite mean" (Cauchy), and {errors} = "each sequence's error on log-log axes next to the typical error σ/√k" / "no errors, since there is no mean to measure them from" (Cauchy). The phone readout strip (below 768 px, "All readouts" for the rest, as LAB01) shows Observations k / n; x̄ₖ | E[X]; |x̄ₖ − E[X]| | σ/√k - the inside-band share stays in the full card.
- **Readout tooltips and the reference legend** (default proposed by product-owner during task 7):
  Observations - "Observations drawn so far in each sequence, out of n."; Running mean x̄ₖ -
  "Average of the first k draws of sequence 1."; E[X] - LAB01's "The mean the distribution
  predicts - the long-run average."; Error - "How far the running mean of sequence 1 is from
  E[X]."; Standard error σ/√k - "The typical error of an average of k draws: σ divided by √k.";
  Inside the band - "Share of sequences whose running mean is inside the band at k, edges
  included."; the Error chart's reference line in the legend - "Typical error σ/√k". Normal's
  standard deviation in the Theory block reads "√Var[X] = σ" (not "σ = σ": it says that σ is
  itself the standard deviation).


## Domain

No aggregate, no persistence, no migration. No engine value changes (Q-010 owns them; a gap goes
back into Q-010 before it merges), except `Lab02.WorkWarningLevel`'s value, retuned to N*
(DEC-53), with its test moved to `LabDefinitionTests` in LabEngine (*Outcome*), and the two
Try this items above N* - `try-long-run` and `try-cauchy` at n = 20 000 (was 100 000), M = 5
(DEC-56): no curated item sets n × M above the level.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

FillPolicyTests (existing tests pass verbatim: itemsPerUnit defaults to 1)
- Plan_ItemsPerUnit_PreviewStopsAtCapInItems                       (Q3)
- Plan_ItemsPerUnit_ItemCapClampsToRemainingItems                  (Q3)
- Plan_ItemsPerUnitOne_IsUnchanged                                 (Q3, LAB01)
- Plan_ItemsPerUnitNotPositive_Throws                              (Q3)

LabControlsTests (new, over a ControlSpec; Lab01ControlsTests pass verbatim through the forwards)
- NextValue_OffGridValue_MovesToNextGridValueInDirection
- NextValue_OnGrid_MovesByStep
- NextValue_HomeEnd_GoToRangeEnds
- DragValue_SnapsToStep
- DragValue_LadderSnapsToRung
- NextChoice_Arrows_MoveAndWrapAroundTheGroup
- SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue
- KeyTakesDragPath_RepeatOnSlider_IsContinuous
- UniformStop_ProposedPastOther_StopsAtMinimumGap
- SliderPositions_Ladder_IsRungCount
- SliderValue_PositionOf_RoundTrip

StageLayoutTests
- Version_IsThree
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (against Lab01ChartModel's and Lab02ChartModel's Pack)

Lab01ChartModelTests
- Pack_ReusedBuffers_RoundTripThroughTheLayoutTable                (changed: asserts version 3)
- Pack_Lab01Kinds_KeepIndicesTwoToFiveAndSevenToNine

Lab02ControlsTests
- ControlSpec_EveryLab02Parameter_HasOne
- Ladder_ObservationsEndsAtOneAndHundredThousand
- Sequences_ArrowKey_MovesByOne
- Sequences_PageKey_MovesByFive
- Sequences_HomeEnd_GoToOneAndFifty
- Sequences_RangeLabels_AreOneAndFifty
- BandControl_IsCheckbox
- BandControl_UnderCauchy_IsNotSelectableWithReason                (DEC-50)

Lab02SessionTests
- FromLink_OpensParsedState
- FromLink_ProgressAboveObservations_ClampsSilentlyToCompleted
- Open_AtOrBelowLevel_FillsSynchronously                           (DEC-54: unchanged at or below N*)
- Open_AboveLevel_DoesNotFillSynchronously                         (DEC-54, ENG-62; with Q-010's Unfilled_ReadyIsZeroAndComputesNothing, covers "nothing computed")
- Reopen_AboveLevel_DoesNotFillSynchronously                       (DEC-54, ENG-62)
- AboveLevel_BeforeFirstCompleteFrame_DrawReadoutsShowComputing    (DEC-54)
- HasResult_FalseUntilFirstCompleteFrame                           (DEC-54)
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState (DEC-54, ENG-04: no throw, unlike Lab01Session)
- ModelDrag_AffineFamily_DrawsExactWithoutFill                     (Q-010 item 4)
- ModelDrag_AffineFamily_ReleaseNeverReachesAfterMove              (Q-009 rule 7)
- ModelDrag_Binomial_IsProvisionalUntilFilled                      (DEC-44)
- ModelDrag_BinomialRelease_UsesRefillCap                          (Q-009 rule 7)
- ModelDrag_SizeGrewDuringMove_ReleaseUsesHoldCap                  (Q-009 rule 7)
- SequencesDrag_Holds_NeverRetractsExistingPaths                   (LAB02-4, DEC-46)
- SequencesKeyPress_Holds                                          (DEC-50)
- SequencesTypedValue_Holds                                        (DEC-50)
- ObservationsDrag_Holds                                           (DEC-46)
- XAxisOrBandChange_RedrawsWithoutFill
- XAxisChange_CrossFades                                           (UX-13: x changes the grid)
- ObservationsChange_CrossFadesAndClampsProgress                   (ENG-13, UX-13: every n change changes the grid)
- SequencesChange_Grows                                            (UX-13: new or removed paths fade)
- StructureOrSeedChange_CrossFadesAndKeepsProgress                 (ENG-15, UX-13)
- Playback_OneX_AddsHundredObservationsPerSecond
- Step_AddsOneObservationToEverySequence
- Preset_AppliesDistributionKeepsSizesSeedAndProgress
- TryThis_End_SetsProgressToNewObservations
- ShownValues_DuringHold_KeepThePreviousResult                     (Theory switches with the shown result, DEC-46)
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteLawOfLargeNumbersLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                  (ENG-04; through ILab02Computation)
- WorkWarning_AboveLevel_IsShown                                   (DEC-49; reads Lab02.WorkWarningLevel, not a literal)
- WorkWarning_AtOrBelowLevel_IsHidden                              (DEC-49)
- Caps_PreviewAtLeastDefaultWork                                   (Q3: >= 10 000)
- Caps_HoldAtLeastPlaybackAdvanceAtFiftySequences                  (Q3: >= 16 000)
- Caps_RefillAtLeastHold                                           (Q3)

Lab02StageFrameTests
- Step_UsesLab02Caps
- Step_PassesSequenceCountAsItemsPerUnit                           (Q3)
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag
- Step_Hold_KeepsPendingTransition
- Step_Hold_RepacksHeldPathsWithoutReadingTheRun                   (held view)
- Step_XAxisChangeDuringHold_WaitsUntilHoldEnds                    (held view)
- Step_BandChangeDuringHold_AppliesAtOnce                          (held view)
- Step_ReleaseNotFilledInFrame_HoldsUntilFilledThenTransitions     (DEC-53 above N*, DEC-46)
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph             (DEC-54)

Lab02ChartModelTests
- Paths_OnePerSequence_EveryOneDrawn                               (DEC-50, ENG-64)
- Paths_HighlightIsSequenceOne                                     (DEC-48)
- Paths_PointsAreExactRunningMeansAtTheirK
- Paths_Provisional_StopAtPrefix                                   (held view, DEC-44)
- Paths_OwnTheirPoints_UnchangedAfterRunRetargets                  (held view, Q-009 rule 24)
- Grid_DependsOnXAxisAndObservationsOnly                           (Q4)
- Grid_AtMostTwoPointsPerPlotColumn                                (Q4: <= 1 600 grid points plus the progress point)
- Grid_Log_HasEveryIntegerKWhereColumnsAreWiderThanOneStep         (Q4)
- Grid_AlwaysHasKOneAndAppendsProgress                             (Q4)
- Update_ProgressBetweenGridPoints_ChangesOnlyTheProgressPoint     (Q4)
- Update_ProgressCrossesGridPoints_AppendsOnlyNewlyCoveredPoints   (Q4: no full recompute)
- Band_IsLinePlusMinusHalfWidthAtEachK
- Band_Off_IsAbsent
- Cauchy_HasNoLineAndNoBand                                        (LAB02-5)
- Cauchy_YRange_IsClippedNotFittedToExtremes                       (Q4: x0 ± 10γ)
- YRange_IndependentOfProgress                                     (axis ranges)
- YRange_Catalogue_IsMeanPlusMinusThreeSigmaClippedToSupport       (axis ranges)
- YRange_ZeroSigma_HasNonZeroSpan                                  (axis ranges)
- MappedCoordinates_AreClamped                                     (±1e5 px)
- DegenerateSource_BandCollapsesOntoTheLine                        (LAB02-3)
- XAxis_Log_TicksAreDecades
- XAxis_Log_ObservationsOne_HasNonEmptyDomain                      (axis ranges: [1, max(n, 2)])
- ErrorChart_GridIsLogForObservationsWhateverTheXAxis              (Q12, DEC-50)
- ErrorChart_XAxisToggle_LeavesErrorGeometryUnchanged              (Q12, DEC-50)
- ErrorChart_IsLogLogWithReferenceLine                             (DEC-50)
- ErrorChart_BandOff_KeepsReferenceLine                            (E[X] and σ in the header)
- ErrorChart_YRange_FromSigmaAndN                                  (axis ranges)
- ErrorChart_ZeroError_IsNotDrawn                                  (DEC-50)
- ErrorChart_AllErrorsZero_ShowsNothingToShowMessage               (DEC-50: over drawn points with k >= 1)
- ErrorChart_ProgressZero_IsEmptyWithNoMessage
- ErrorChart_Cauchy_IsEmptyWithUndefinedMessage                    (LAB02-5, DEC-50)
- Legend_SequenceOneAndOtherSequences                              (DEC-51)
- Legend_OneSequence_HasNoOtherSequencesEntry                      (DEC-51)
- ProgressZero_HasLineBandAndNoPaths
- AboveLevel_Prerender_HasAxesLineBandCaptionAndNoPaths            (DEC-54)
- AboveLevel_PrerenderCauchy_HasNoLineNoBand                       (DEC-54)
- Pack_GeometryIsGridThenPathMajorYThenBandHalfWidths              (Q4)
- Pack_HeaderCarriesMeanAndSigma                                   (Error reference line)
- Pack_XAxisLog_SharesOneGridBlock                                 (Q12)
- Pack_XAxisLinear_AddsLogGridAndErrorBlock                        (Q12)
- Pack_LayoutCarriesErrorMessageKind                               (Error points computed in C#)
- Pack_RoundTripsThroughLayoutV3
- Pack_PathsLayout_CarriesObservationsAndXAxisForGridIdentity      (sameShape's inputs; the module rule is manual check 1)

Lab02ReadoutRollTests
- Readouts_AreSequenceOneAtCurrentK
- Readouts_Cauchy_AreUndefinedWithNoFiniteMeanReason
- Readouts_ProgressZero_AreUndefinedNeedingOne
- Readouts_Provisional_MarksEmpiricalValuesOnly                    (DEC-45)
- Readouts_AboveLevelPrerender_DrawDependentDashWithReasonTheoryShown (DEC-54)
- InsideBandShare_ShownAgainstNinetyFivePercent

Lab02LinkNoticesTests
- ParameterIdForKey_Lambda_FollowsTheDistribution                  (the shared lambda key, as Lab01LinkNotices)

Lab02TextTests
- Undefined_NoFiniteMean_ReadsLlnDoesNotApply
- WorkWarning_UsesTimesSignAndReadsDraws                           (DEC-49)
- AboveLevel_CaptionAndReason_AreVerbatim                          (DEC-54)
- Theory_FormulasAreForTheSelectedDistributionOnly                 (Q11)
- Theory_Cauchy_HasUndefinedMeanAndNoBandFormula                   (Q11)
- TryThisAndPresets_PromiseNoExactOutcome                          (Q-010: in Try this and presets, no "95 %" without "close to", "near" or "within")

NumberFormatTests
- WorkTotal_BelowOneMillion_IsGroupedInteger                       (DEC-49: 999 999 -> "999 999")
- WorkTotal_OneMillion_IsOnePointZeroM                             (DEC-49: "1.0 M")
- WorkTotal_TwoAndAHalfMillion_IsTwoPointFiveM                     (DEC-49: "2.5 M")
- WorkTotal_RoundsHalfAwayFromZero                                 (DEC-49)
- WorkTotal_NoBreakSpaceBeforeM                                    (DEC-49)
- Real_ExponentOutsideFixedRange_WritesENotation                    (DEC-57: "2.972e−6", "−1.234e7", "−8.888e−18")
- Real_ExponentAfterRounding_DecidesNotation                        (DEC-57: 9 999 499 / 9 999 500, 0.000099995 / 0.00009999)
- RealSpoken_ENotation_ReadsTimesTenToThePower                      (DEC-57)
- RealSpoken_FixedOrSpecial_EqualsReal                              (DEC-57)
- EstimateSpoken_Undefined_IsDash                                   (DEC-57)

LabCatalogueTests
- Built_HasLab01ThenLab02                                          (DEC-52)
- Lab02_HasPrerequisitesMinutesAndQuestion                         (DEC-52)
- Featured_IncludesLab02                                           (DEC-52)
- Hero_IsStillLab01                                                (DEC-32)
- (changed) the group test asserts InGroup(ProbabilityAndStatistics) == [LAB01, LAB02]
- (changed) Text_EachEntryHasTitleQuestionPrerequisitesAndTime: prerequisites start with a lower-case letter
- (changed) DefinitionOf gains the Lab02.Id arm

NoticeTests
- Lab02Rejected_ListsPanelLabelsInRejectedOrder

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- WorkWarningLevel_IsOneTwoFiveValueNotBelowHundredThousand        (DEC-53; replaces Q-010's Lab02_WorkWarningLevel_IsOneMillionDraws)
- Lab02_TryThis_WorkNotAboveWorkWarningLevel                         (DEC-56; an item that sets no M counts the maximum M)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests
- Get_LawOfLargeNumbers_RendersTitleExplanationAndFormulasOnTheServer
- Get_LawOfLargeNumbers_PrerendersTheIslandAsWebAssemblyComponent
- Get_LawOfLargeNumbers_PrerendersControlsDisabled                 (LAB01 precedent)
- Get_LawOfLargeNumbers_WithQuery_PrerendersThatState              (LAB01 precedent)
- Get_LawOfLargeNumbers_InvalidQuery_PrerendersTheNotice           (LAB01 precedent)
- Get_LawOfLargeNumbers_HasNoscriptNotice                          (LAB01 precedent)
- Get_LawOfLargeNumbers_PrerendersBothChartsWithLineBandAndUndefinedReadouts
- Get_LawOfLargeNumbers_HasNoViewControl                           (DEC-50)
- Get_LawOfLargeNumbers_CauchyQuery_PrerendersNoLineNoBandAndEmptyErrorChart
- Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersWorkWarning    (DEC-49)
- Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersNoPathsWithCaptionAndTheoryReadouts (DEC-54; the HTML only: no path elements, the caption, the theory readouts)
- Get_LawOfLargeNumbers_DefaultQuery_HasNoWorkWarning              (DEC-49)
- Get_LawOfLargeNumbers_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                (existing, now covers the route)
- Get_Labs_ListsLab02CardAfterLab01WithMetaLine                    (DEC-52)
- Get_Labs_Lab02CardPreview_PrerendersCompletedPathsSvg            (DEC-33)
- Get_AnyPage_LabsMenuListsLab02                                   (DEC-52)
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                   (DEC-52)
- Get_Home_FeaturesLab02AndHeroStaysLab01                          (DEC-52, DEC-32)
- Get_Methodology_HasCauchyTransformAffineRunningMeanAndLab02Streams (DEC-34)
- (changed) QuantBffHostTests.HomeLabs.cs:150 asserts each featured card by its href instead of cards.Single()
- (changed) QuantBffHostTests.HomeLabs.cs:272/:274 (40 bars, one <svg>) apply to the LAB01 card
```

The JS drawing (colours, alpha, glow, transitions), the bridge rename, the component
extraction's wiring and the card preview's hover playback have no unit-testable decision beyond
the types above: manual check 1. No bUnit, no JS runner (08-Testing-Strategy).

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium and Firefox, enforced CSP: no console error or violation; both
   charts, log/linear x on Running means only, the band (fill and edges) and its label, the
   highlight (glow in dark only), Cauchy's display and the unselectable band checkbox, the
   all-zero Error message, the work-warning line, presets, Try this, playback and shortcuts,
   Share and Copy, the stage tag and "≈" marks during a Binomial p drag at large n × M, a `seqs`
   drag that never retracts paths, the three layouts and 320 px reflow, reduced motion, both
   themes, the card preview, About and the Labs menu; LAB01 unchanged (the Q-009 manual check 1
   items, briefly).
2. **Determinism** - browser readouts at three states (a catalogue default, Binomial, Cauchy at
   n = 100 000, M = 5) against the desktop .NET values: within 1e-9 relative, Cauchy included
   (`Math.Tan` near the pole; R from Q-010).
3. **Performance** (R5, DEC-53) - `test/Quant/perf/measure.mjs` with LAB02 cases, the profile
   first (it sets LAB02's three caps and measures chart model + `Pack` + draw at M = 50,
   n = 100 000, x6; the lever if over is G, one point per column). Then at x1/x4/x6 and
   n × M = 10 000 (default), 100 000, 1 M and 5 M: an affine model drag (every frame in budget);
   the releases ENG-61 binds - a Binomial/Poisson model drag, an `n` drag, a `seqs` drag -
   release to final against 500 ms; a seed, distribution, preset and Try-this change against
   ENG-62 (the longest main-thread task). The task records N* at x6, sets
   `Lab02.WorkWarningLevel` to it, and records each miss above N* with its cause; a miss at
   100 000 is an escalation (DEC-53's floor). Also: playback's chart cost in the worst case -
   64x, M = 50, n = 100 000, x = Linear (two y blocks, Q12), the module's per-draw `.slice()`
   included - against the frame budget; hydration and `Reopen` at 5 M draws (no synchronous fill,
   the DEC-54 captions, then the hold to the first complete frame with no morph); and Q-009's
   LAB01 `measure.mjs` cases rerun against Q-009's recorded numbers, since the extraction touches
   rule 22's render isolation.
4. **Memory** (Q-010 item 8) - peak heap at n = 100 000, M = 50, at steady state and on the
   growth path (n dragged from 1 to 100 000 at M = 50), against ENG-65's 256 MB.

**Profile (task 19, 2026-10-16)**, from f7429a1 with the caps at their floors. Release publish,
interpreted WebAssembly, Production; Chrome 152.0.7977.83 headless (ANGLE Intel UHD 630,
1280x900, idle rAF 32.8 ms - headless runs at 30 Hz, so a fill's duration is bound by its frame
count); `test/Quant/perf/measure.mjs` LAB02 cases (`l2-`, sizes n x M = 10k, 100k, 1m, 5m), p95
ms sampler off.

| Case | x1 | x4 | x6 |
|---|---|---|---|
| Drag mu (Normal), 10k / 5m | 7.8 / 24.8 | 45.5 / 112.8 | 67.2 / 176.5 |
| Drag Binomial p / Poisson lambda, 10k .. 5m | 9.9-12.2 | 46.7-59.5 | 76.8-103.2 |
| Release to final, Binomial p / Poisson lambda, 10k / 100k | 5-9 / 173-199 | 32-35 / 240-443 | 46-196 / 258-271 |
| Release to final, Binomial p / Poisson lambda, 1m / 5m (floor caps) | ~1 900-2 000 / ~9 900 | ~2 100 / ~10 100 | ~2 100 / ~10 200 |
| Drag n, drag seqs (holds), up to 5m | 10.2 / 20.1 | 63.4 / 114.7 | 73.7 / 201.9 |
| Seed change (Normal), longest task, 10k / 100k / 1m / 5m | 17.8 / 28.2 / 29.3 / 33.6 | 87-161 | 118 / 186 / 226 / 250 |
| Distribution change, longest task, 10k / 100k / 1m / 5m | 23 / 30 / 37 / 39 | 98-184 | 196 / 234 / 290 / 313 |
| Playback 64x, 5m, x = Linear / Log (per frame) | 9.6 / 9.8 | 42.3 / 47.9 | 69.8 / 82.4 |
| Scrub / Step, 5m | 11 / 38.4 | 58.3 / 80.3 | 89.5 / 116.9 |

Per-item costs at x6 (marginal, from a build with all caps at 64 000): seed change (the hold
item) Poisson 1.35 us, Binomial 1.33, Normal 0.90, Exponential 0.48 - the Binomial/Poisson
inverse CDF is the costliest, not Normal's; distribution change 0.16-1.04 us; refill
(Binomial/Poisson running-mean rebuild) Binomial 1.02, Poisson 1.11 us; model preview Binomial
1.44, Poisson 1.49 us; a hold frame's fixed part about 1.3-1.9 ms.

**Caps (rule 7: about 28 ms of fill per x6 frame):** `HoldItemsPerFrame` = 20 000 (28 / 1.35 us
= 20 770; floor 16 000 met; checked: Binomial/Poisson seed-change hold frames p50 28.3 / p95
31.5 ms at x6); `RefillItemsPerFrame` = 22 000 (28 / 1.11 us = 25 170, but 25 000 measured p95
35.2 ms for Poisson, so 22 000 - p95 25.6 / 27.9 ms - still at least the hold cap);
`PreviewItemsPerFrame` stays at its floor 10 000 - a drag frame's other work at x6 is already
about 60 ms, so no count fits one x6 frame and raising it would only lengthen frames already over
budget. No cap is below its floor.

What the profile shows (each a named residual unless task 20 changes it; chart and render cost go
to the follow-up "LAB01 render cost", which now covers LAB02's page too):
- **Drag frames at x6 are over budget at every size**, as LAB01's (render, chart model, layout).
- **Playback 64x at M = 50, n = 100 000** is 70 ms (Linear) / 82 ms (Log) per frame at x6 -
  Log, not Linear, is the worst payload (lab-stage.js 30 ms, .NET 12 ms). The lever is G.
- **The full chart rebuild when a fill completes** is one 230-340 ms task at x6 at 5m (.NET
  100-146 ms, lab-stage.js 73-105 ms) - the longest task of every seed or distribution change at
  1m-5m (ENG-62).
- **Model-drag release at 1m and 5m misses ENG-61's 500 ms by far** (about 2.1 s and 5.5-6 s with
  the caps; frame-count bound at 30 Hz); at 100k it passes (199-443 ms). N* is set in tasks 20-21.

**Results (task 20, 2026-10-16)**, from ce294b4 (measure.mjs gains the N*, full-table, load,
Reopen and memory cases). Release publish, interpreted WebAssembly, Production; Chrome
152.0.7977.83 headless, ANGLE Intel UHD 630, 1280x900. Headless idle rAF was about 18 ms in one
session and about 32 ms in another (unstable between sessions, `test/Quant/perf/README.md`); N*
was measured in both. p95 ms, sampler off; causes from one `--samples --longest` run at x6.
ENG-61 is judged release to final draw (`releaseToSettled`; decided by tech-lead); last input to
final draw is recorded for information.

3. **Performance.**

   **N\* = 100 000** (x6; last input / release to final draw, ms):

   | n × M | Binomial p / Poisson λ, M = 50 | small M | `seqs` flick |
   |---|---|---|---|
   | 100 000 | 278-571 / 196-481 (about 46 runs, 18 Hz); 294-333 / 201-235 (30 Hz) | 225-493 / 149-423 | 317-498 / 171-268 |
   | 200 000 | 408-581 / 315-494 (18 Hz); 437-472 / 350-385 (30 Hz) | 331-621 / 257-**559** | **571-627** / 310-397 |
   | 500 000 | **734-810 / 657-749** | miss | **862-919** |
   | 1 000 000 | **1 263-1 434 / 1 191-1 344** | miss | **1 552-1 767** |

   Every release at 100 000 passes, 481 ms at worst - a 19 ms margin, to re-check on a real
   device (O-08). 200 000 misses on a release (Poisson, M = 5, 559 ms), so N* = 100 000, the
   floor, and `Lab02.WorkWarningLevel` = 100 000 (task 21). Four 100 000 runs at 18 Hz exceed
   500 ms from the last input (522-571): the same ~290 ms of main-thread work as a normal run,
   the rest idle between frames (8 frames at about 65 ms) - headless frame pacing, not page work.
   A 100 000 release at x6: last input task about 60 ms, release at +90 ms, 4 refill frames of
   about 24 ms, final draw about 100 ms (.NET chart model and `Pack` for 50 paths, lab-stage.js
   about 30). The cost tracks n × M, not M (about 22 000 items per refill frame, 20 000 per hold
   frame). An `n` flick draws at once at every size up to 5 M (release to draw 87-98 ms at x6):
   progress stays where it is (ENG-13), so the new items are not visible at release and fill in
   the background - not a fill bound by ENG-61 (decided by tech-lead; the *Frame budget* text
   corrected).

   **The table** (x1 / x4 / x6):

   | Case | x1 | x4 | x6 | Budget | Result |
   |---|---|---|---|---|---|
   | Affine drags (mu, sigma, a, λ exp, x₀, γ), 10k / 100k / 1m / 5m | 7.4-25 | 40-111 | 61-90 / 94-127 / 117-160 / 135-183 | 16.7 x1, 33 x6 | x1 pass at 10k, x6 miss |
   | Affine drag release to final, every size | - | - | under 100 (outliers 156-274) | 500 | pass |
   | Binomial p / Poisson λ / trials drag, every size | 9.4-11.9 | 48-61 | 78-96 | 16.7 x1, 33 x6 | x1 pass, x6 miss |
   | Their release to final, 10k-100k / 1m / 5m | 39-361 / 0.8-1.4 s / 4.1 s | 4.2 s at 5m | 5.8-6.2 s at 5m | 500 | pass to N*, miss above |
   | n drag (M = 5, 50), `seqs` drag at n = 200 .. 100 000 | 9.6-30 | 50-214 | 80-248 | 16.7 x1, 33 x6 | x6 miss; releases 7-64 |
   | Seed / distribution / preset / Try this / Reset, longest task | 17-56 | - | 116-280 / 201-331 / 205-333 / 210-232 / 177-377 | one x6 frame | miss |
   | Same, the click's own task | 11-19 | - | 113-131 / 126-156 / 129-159 / 128-144 / 147-221 | one x6 frame | miss |
   | Discrete change, click to final: 10k-100k / 1m / 5m | 0.3-0.7 s / 1.3-2.2 s / 4.9-8.6 s | | | - | hold frames at 5m p95 22-31 at x6 |
   | Playback 64x per frame, Linear / Log, 10k / 100k / 1m / 5m | 7.2-12.4 | 27-56 | 63/50, 90/62, 95/82, 69/78 | 33 at x6 | miss |
   | Scrub | 5-11 | 23-52 | 43-84 | 100 | pass |
   | Step | 24-38 | 56-77 | 80-116 | 100 | x6 miss at 1m (107), 5m (116) |

   Causes at x6 (each a named residual, follow-up "LAB01 render cost", which covers LAB02 too):
   - drag frames: .NET chart model and `Pack` every frame for M paths (84 ms at 5m), lab-stage.js
     37, layout 11 - it grows with M, not n;
   - model-drag, trials and `seqs` releases above N*: frame count (22 000 items a refill frame at
     about 24 ms) plus the final frame;
   - discrete changes: the frame that draws the complete result (distribution 100k 158-278 ms:
     .NET 60-90, lab-stage.js 50-63, layout up to 87; seed 5m 244-299); the click task is the
     panel's render (40-165);
   - playback 64x: 1m Linear .NET 14.5, lab-stage.js 26.7, the frame callback 12.6, layout 6.4;
   - Step at 1m and 5m: .NET 32, lab-stage.js 35, the frame callback 15.
   No console error in any case.

   **Hydration and Reopen at 5 M.** The 5 M HTML has 0 `data-path`, 0 `data-error-path`, 2
   `data-caption` (DEC-54) and "n × M = 5.0 M draws"; the server answers in 16 ms with no
   compute (the 1 M page, then at the level, prerendered 50 paths in 133 ms). Load at 5 M: the
   longest task before live 216 / 1 062 / 1 951 ms (x1 / x4 / x6) - boot, as at 10k (265 / 1 334
   / 2 272) and LAB01 (224 / 1 073 / 1 748), no synchronous fill; first draw at 0.76 / 3.6 /
   6.6 s, about 250 hold frames (p95 3.4 / 16 / 26), the first complete frame at 9.4 / 12.3 /
   14.6 s, no morph. Before task 21 the 1 M load had one 6.6 s task at x6 (the synchronous fill
   at the level); the level at 100 000 removes it. Reopen 10k -> 5 M (`Blazor.navigateTo`): the
   island re-opens and fills through the hold (p95 3.8 / 16 / 25.5), navigation to final 8.0 /
   8.7 / 9.4 s; one task right after the navigation, 101 / 518 / 903 ms (x6: .NET 639, Blazor JS
   82, layout and paint 99) - the re-open's render, not a fill. Task 20b, x6, 5 samples, from the
   live default: to 5 M 807-1 040 ms (.NET 651 / Blazor JS 86 / layout and paint 112), DEC-54
   holds, hold to final 9.5-10 s; to the default size with seed 7, 1 319-1 617 ms (.NET 1 216 /
   82 / 108), the fill about 13 ms, final at 1.5-1.8 s, no hold. The re-open and re-render (about
   650 ms .NET and 200 ms JS and layout) is size-independent; at or below N* the complete
   result's model and render add to it. A named ENG-62 residual, follow-up "LAB01 render cost"
   (b) a lighter complete frame and (c) the panel re-rendering every slider; no Q-011 fix
   (decided by tech-lead).

   **LAB01 against Q-009** - no regression beyond noise (x6): drags 68-79 (Q-009 68-82), bins
   drag 61-70 (72), release to settled at 100 000 248-273 (211-283), playback 64x 41.4 (40.2),
   scrub 37 (37.5), seed 100 000 82 / 89 (95 / 98), distribution 167 (177), seed and
   distribution at 5 000 138-202 (134-204), preset, Try this, Reset 160-232 (166-228), load to
   live 1 748 (1 782), Step 62-67 (68).

4. **Memory** - pass. ENG-65 is judged on the lab's working memory, the JS heap plus the .NET
   WebAssembly linear memory (decided by tech-lead), measured at x1: 172 MB at steady state
   (n = 100 000, M = 50; JS 6.9, WebAssembly 165.6) and 205 MB on the growth path (n 1 -> 100 000
   at M = 50; WebAssembly 198.8, linear memory never shrinks), against 256 MB; the default page
   is 53 MB (WebAssembly 46.1). For reference, the renderer process's private bytes are 130 /
   257 / 287 MB at default / steady / growth, Chrome's own memory included. Q-010's lever
   (replay u from its stream key) is not needed.

**Results (task 22, 2026-10-16)**, from f72228d. Release publish, interpreted WebAssembly,
Production; Chrome 152.0.7977.83 headless (playwright-core 1.56.1, system Chrome) and Firefox
131.0 (Playwright build 1465 through playwright-core 1.48.2 in a scratch folder), 1280x900
unless stated. Checked through canvas instrumentation from an init script (`clearRect` starts a
paint; `moveTo`/`lineTo`/`stroke`/`fill`/`fillText` recorded with line width, dash, `shadowBlur`,
alpha and style; no page hook) and the DOM.

1. **Browsers** - pass in Chromium and Firefox, no Q-011 defect. Both charts paint (15 strokes
   at the default: the band edges, 4 other sequences at alpha 0.45 1px, the dashed 2px E[X]
   line, sequence 1 2px; then the Error chart's paths, the dashed σ/√k line and sequence 1); the
   band is one `rgba(109, 63, 224, 0.12)` fill (light) with its edges, labelled "≈ 95 % band
   (normal approximation)" in the legend. x = Linear: URL `x=lin`, the Running means grid goes
   from 605 to 1 000 points, the Error chart's strokes stay identical. Band off: no band fill, one
   stroke fewer, the legend drops the band, both dashed lines stay, URL `band=off`. Highlight glow:
   `shadowBlur` 8 on sequence 1's two strokes in dark (`#f472b6`), 0 in light (`#c0267a`), never
   on another sequence, at 1280 and 320 px. Cauchy: band checkbox disabled with "No band: Cauchy
   has no finite mean.", no band fill and no dashed line, the Error chart reads "Undefined - LLN
   does not apply.", the readouts depending on E[X] show "—" with that reason, x̄ₖ is drawn and
   shown. "No spread, no band" (p = 1) paints "Every error is 0: nothing to show on a log
   scale.". Work warning: none at the default; "n × M = 500 000 draws" (narrow no-break space) at
   n = 100 000, M = 5, in the server HTML with the DEC-54 caption and live, then the page fills.
   Presets (5) and Try this (5) each change the URL and the result (try-long-run and try-cauchy
   at n = 20 000, DEC-56). Playback Restart / Step / Play / Pause / Run to end and the shortcuts
   Home / ArrowRight x2 / Space / End behave (0, 1 resp. 2, advancing, 2 000 / 2 000). Share
   copies `…/labs/law-of-large-numbers?v=1&s=3f9a01c2&t=2000` and Copy copies `3f9a01c2`
   (Chromium clipboard read; Firefox shows "Link copied" / "Seed copied"). Binomial p drag at
   n = 20 000, M = 50 (1 M): the tag "Preview: first 200 of 20 000 observations" (10 000-item
   preview cap / 50) and 3 "≈" marks while moving; after the release the marks clear (1.4-1.5 s
   at x1, the 1 M refill) and the last paint has no tag. `seqs` drag 5 -> 46: 21 paints, the
   path count only grows (17 -> 95 strokes) and no existing stroke's point count drops - no path
   retracts. 1280, 800, 390 and 320 px in both themes: no horizontal scroll (scrollWidth =
   innerWidth); phones show the compact strip (Observations; x̄ₖ | E[X]; |x̄ₖ − E[X]| | σ/√k) with
   the parameter sheet docked (screenshots). Motion: a New seed paints 8-10 frames (a tween) under
   full motion and 1 under reduced motion; playback advances in both. Catalogue: the LAB02 card
   with "high-school algebra; the Distributions lab helps", its preview paints and never draws a
   tag; About lists LAB02; the Labs menu lists `/labs/law-of-large-numbers`. LAB01: live, a mu
   drag at n = 100 000 shows "Preview: first 5 000 of 100 000 observations", the final paint has
   no tag. No console error and no CSP violation (Chrome's automatic `/favicon.ico` 404 aside;
   Firefox 131 warns about the framework's import-map `integrity` key, as in Q-009, and once that
   the preloaded `dotnet.*.js` was not used within a few seconds).

2. **Determinism** - pass. Seed 3f9a01c2, Chromium and Firefox alike, against `Lab02Run` on
   desktop .NET 10 (x64, a scratch console over `Kmg.Lumini.Quant.LabEngine`, `LabLink.Parse` of
   the same query): the default (Exponential λ = 1, n = 2 000, M = 5), Binomial (m = 20, p = 0.3,
   n = 2 000, M = 5) and Cauchy at n = 100 000, M = 5 (above N* = 100 000: the page opened with
   the work notice and filled in the browser; read after the fill). Readouts equal the desktop
   values at four significant digits: default x̄ₖ 1.002 (1.0017866598757021), E[X] 1.000, error
   0.001787, σ/√k 0.02236, inside 1.000; Binomial 6.006 (6.005500000000014), 6.000, 0.005500,
   0.04583, 1.000; Cauchy 0.3665 (0.36648736109650426), every other readout "—" with "Undefined -
   LLN does not apply.". Beyond the four digits: the canvas `lineTo` y of the five paths at
   k = n is an affine image of the five running means, so (y_j − y_1)/(y_2 − y_1) must equal
   (x̄_j − x̄_1)/(x̄_2 − x̄_1) whatever the plot geometry; worst relative difference 2.1e-14 /
   9.3e-14 / 1.8e-13 (Chromium) and 6.6e-14 / 1.7e-13 / 2.2e-13 (Firefox) for the default /
   Binomial / Cauchy (`Math.Tan` near the pole included) - within 1e-9.

## Architecture docs at merge

- `05-BFF-Topology.md`, Quant frontend: the lab-generic leaf components, `LabControls`,
  `FillPolicy`'s items per unit, `LabStageBridge`/`LabStageInterop`, `StageLayout` and layout v3
  with the paths kind and its separate Error grid (Q12), the bounded fill before live (DEC-54),
  the LAB02 page; *Current state*: the ENG-61 residual above N* (its measured value and causes)
  until O-08 is decided (DEC-53).
- `01-Solution-Structure.md`: per-lab (`Labs/LabNN/`) vs lab-generic (`Labs/`) types in
  Quant.Web.
- `08-Testing-Strategy.md`: the new tests; LAB02's cases in `measure.mjs`.
- Product spec: `04-labs-probability-statistics.md` LAB02 - a Views note on the layout (Running
  means the stage, Error a smaller chart under it, both always shown; DEC-50; a task), the
  catalogue line (prerequisites, minutes; DEC-52) and the copy pointers; `07-decisions.md` -
  DEC-49..54 (spec commits; DEC-47/48 arrive with Q-010, and the row order is checked at the
  rebase onto `main`).

## Plan

Inside out, LAB01's extraction before LAB02's page: the lab-generic pieces (each with LAB01
moved onto it and LAB01's behaviour unchanged), then LAB02's plain-C# types, then the stage
module's paths kind, then the page and the island, then the catalogue and shell, then the
measurements - the profile first among them, as in Q-009, because LAB02's three caps and N* come
from it. No `*.Sdk`, no endpoint, no migration, no deployment order; nothing here changes a
published contract (the layout table is internal to Quant.Web and its module, versioned in one
commit).

- **Order constraint.** Q-011's code starts after Q-010 merges (Q-009 is merged); this branch is
  then rebased onto `main`, so Q-010's types - `Lab02`, `Lab02Parameters`, `Lab02Run` (incl.
  `Unfilled`), `Lab02Snapshot`, `Lab02Theory.For` - are present before any task starts. Q-010
  merges only after this spec has passed `/spec-review` (DEC-47) - done.
- **Caps before the profile.** Task 9 sets `Lab02Session`'s caps at their floors (preview 10 000,
  hold 16 000, refill 16 000) so the page runs; task 19 replaces them with the profiled values,
  and task 21 retunes `Lab02.WorkWarningLevel` to the measured N*.
- **Broken existing tests** are edited in the task that breaks them: task 4
  (`Lab01ChartModelTests.Pack_ReusedBuffers_RoundTripThroughTheLayoutTable`, version 3); task 16
  (`LabCatalogueTests.cs:75`, `:88`, `:106-110`; `QuantBffHostTests.HomeLabs.cs:150`, `:272`,
  `:274`); task 21 (Q-010's `Lab02_WorkWarningLevel_IsOneMillionDraws`, replaced).
- **Shared files.** `lab-stage.js` (3, 4, 13, 15), `Lab01Lab.razor` and `Lab01Preview.razor` (3,
  5), `Lab01ChartModel.cs` (4), `Lab01Panel.razor` and the `Lab01*` leaf components (5),
  `Lab02Session.cs` (9, 19), `Lab02.cs` (21), `LabCatalogue.cs`, `LabPreview.razor`,
  `About.razor`, `MainLayout.razor` (16), `MethodologyText.cs` (17) each change in dependent tasks
  only. `Lumini.slnx` needs no change (no new project).
- **Waves**: {1, 2, 3, 6, 7, 17, 18} -> {4, 5, 8, 12} -> {9} -> {10} -> {11, 13} -> {14} -> {15}
  -> {16} -> {19} -> {20} -> {21} -> {22}.

## Tasks

- [x] 1. `FillPolicy.Plan(..., int itemsPerUnit = 1)`: the preview stop and the item cap in items;
  below 1 throws. Tests: `Plan_ItemsPerUnit_PreviewStopsAtCapInItems`, `Plan_ItemsPerUnit_ItemCapClampsToRemainingItems`, `Plan_ItemsPerUnitOne_IsUnchanged`, `Plan_ItemsPerUnitNotPositive_Throws`; the existing `FillPolicyTests` pass verbatim. - Depends on: none
- [x] 2. `LabControls` (static, over a `ControlSpec`) from `Lab01Controls`' algorithms;
  `Lab01Controls` keeps its table and signatures as thin forwards. Tests: `NextValue_OffGridValue_MovesToNextGridValueInDirection`, `NextValue_OnGrid_MovesByStep`, `NextValue_HomeEnd_GoToRangeEnds`, `DragValue_SnapsToStep`, `DragValue_LadderSnapsToRung`, `NextChoice_Arrows_MoveAndWrapAroundTheGroup`, `SplitRepeat_RepeatPrefix_ReturnsKeyAndTrue`, `KeyTakesDragPath_RepeatOnSlider_IsContinuous`, `UniformStop_ProposedPastOther_StopsAtMinimumGap`, `SliderPositions_Ladder_IsRungCount`, `SliderValue_PositionOf_RoundTrip`;
  `Lab01ControlsTests` pass verbatim. - Depends on: none
- [x] 3. Rename `Lab01StageBridge` -> `LabStageBridge`, `Lab01StageInterop` -> `LabStageInterop`,
  `Lab01StageDraw` -> `LabStageDraw`, with `lab-stage.js`' bridge lookup and header comments;
  exports unchanged. No new unit tests (a rename; every existing test green). - Depends on: none
- [x] 4. `Labs/StageLayout.cs` and layout version 3 in `Lab01ChartModel` and `lab-stage.js`
  together: the shared header (`[0]` version, `[1]` kind, `[6]` progress, `[10]` tag kind, `[11]`
  prefix), LAB01's indices 2-5 and 7-9 unchanged, `drawTag` shared. Tests: `Version_IsThree`,
  `Pack_Lab01Kinds_KeepIndicesTwoToFiveAndSevenToNine`; changes
  `Pack_ReusedBuffers_RoundTripThroughTheLayoutTable` to assert version 3. - Depends on: 3
- [x] 5. Lab-generic leaf components `LabSlider`, `LabSegmented` (the radio-group markup in
  `Lab01Panel` is self-contained - extracted), `LabParameterSheet`, `LabPlaybackBar`, `LabHeader`,
  `LabNotices`, `LabTryThis`, taking plain values, strings and plain delegates (Q-009 rule 22);
  LAB01's panel, bar, header, notices and Try this moved onto them, no behaviour change. No new
  unit tests (Razor wiring; every existing test, the host tests included, stays green; manual
  checks 1 and 3 rerun LAB01). - Depends on: 2, 3
- [x] 6. `NumberFormat.WorkTotal` (DEC-49). Tests: `WorkTotal_BelowOneMillion_IsGroupedInteger`, `WorkTotal_OneMillion_IsOnePointZeroM`, `WorkTotal_TwoAndAHalfMillion_IsTwoPointFiveM`, `WorkTotal_RoundsHalfAwayFromZero`, `WorkTotal_NoBreakSpaceBeforeM`. - Depends on: none
- [x] 7. `Text.Lab02Text` (every LAB02 string; the copy section verbatim; the DEC-54 caption and
  reasons), `Text.Formulas` additions, `LabText.ForUndefined` for `NoFiniteMean`. Tests: `Undefined_NoFiniteMean_ReadsLlnDoesNotApply`, `WorkWarning_UsesTimesSignAndReadsDraws`, `AboveLevel_CaptionAndReason_AreVerbatim`, `Theory_FormulasAreForTheSelectedDistributionOnly`, `Theory_Cauchy_HasUndefinedMeanAndNoBandFormula`, `TryThisAndPresets_PromiseNoExactOutcome`.
  - Depends on: none
- [x] 8. `Labs/Lab02/Lab02Controls` (the LAB02 `ControlSpec` table over `LabControls`). Tests:
  `ControlSpec_EveryLab02Parameter_HasOne`, `Ladder_ObservationsEndsAtOneAndHundredThousand`, `Sequences_ArrowKey_MovesByOne`, `Sequences_PageKey_MovesByFive`, `Sequences_HomeEnd_GoToOneAndFifty`, `Sequences_RangeLabels_AreOneAndFifty`, `BandControl_IsCheckbox`, `BandControl_UnderCauchy_IsNotSelectableWithReason`. - Depends on: 2
- [x] 9. `Labs/Lab02/ILab02Computation`, `Lab02RunComputation` (the run created with
  `Lab02Run.Unfilled`) and `Lab02Session`: Q-009's fill pattern with `AfterMove` decided on (n, M)
  at the move's start, the bounded fill before live and `HasResult` (DEC-54), the transitions, the
  holds for `n` and `seqs`, the work-warning state, the canonical query and Share URL, the caps at
  their floors (task 19 sets them). Tests: `FromLink_OpensParsedState`, `FromLink_ProgressAboveObservations_ClampsSilentlyToCompleted`, `Open_AtOrBelowLevel_FillsSynchronously`, `Open_AboveLevel_DoesNotFillSynchronously`, `Reopen_AboveLevel_DoesNotFillSynchronously`, `AboveLevel_BeforeFirstCompleteFrame_DrawReadoutsShowComputing`, `HasResult_FalseUntilFirstCompleteFrame`, `AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState`, `ModelDrag_AffineFamily_DrawsExactWithoutFill`, `ModelDrag_AffineFamily_ReleaseNeverReachesAfterMove`, `ModelDrag_Binomial_IsProvisionalUntilFilled`, `ModelDrag_BinomialRelease_UsesRefillCap`, `ModelDrag_SizeGrewDuringMove_ReleaseUsesHoldCap`, `SequencesDrag_Holds_NeverRetractsExistingPaths`, `SequencesKeyPress_Holds`, `SequencesTypedValue_Holds`, `ObservationsDrag_Holds`, `XAxisOrBandChange_RedrawsWithoutFill`, `XAxisChange_CrossFades`, `ObservationsChange_CrossFadesAndClampsProgress`, `SequencesChange_Grows`, `StructureOrSeedChange_CrossFadesAndKeepsProgress`, `Playback_OneX_AddsHundredObservationsPerSecond`, `Step_AddsOneObservationToEverySequence`, `Preset_AppliesDistributionKeepsSizesSeedAndProgress`, `TryThis_End_SetsProgressToNewObservations`, `ShownValues_DuringHold_KeepThePreviousResult`, `CanonicalQuery_IsLabLinkFormatOfCurrentState`, `ShareUrl_IsAbsoluteLawOfLargeNumbersLink`, `ComputationError_SetsFailedAndKeepsLastSnapshot`, `WorkWarning_AboveLevel_IsShown`, `WorkWarning_AtOrBelowLevel_IsHidden`, `Caps_PreviewAtLeastDefaultWork`, `Caps_HoldAtLeastPlaybackAdvanceAtFiftySequences`, `Caps_RefillAtLeastHold`. - Depends on: 1, 8
- [x] 10. `Labs/Lab02/Lab02ChartModel`: the shared k-grid and the Error chart's log grid, paths at
  grid points <= `Prefix`, owned points, the line, the band, axis ranges, clamped coordinates, the
  Error points, gaps and message kind, the legend, the paths kind's pack (layout v3) and the SVG
  model. Tests: `Paths_OnePerSequence_EveryOneDrawn`, `Paths_HighlightIsSequenceOne`, `Paths_PointsAreExactRunningMeansAtTheirK`, `Paths_Provisional_StopAtPrefix`, `Paths_OwnTheirPoints_UnchangedAfterRunRetargets`, `Grid_DependsOnXAxisAndObservationsOnly`, `Grid_AtMostTwoPointsPerPlotColumn`, `Grid_Log_HasEveryIntegerKWhereColumnsAreWiderThanOneStep`, `Grid_AlwaysHasKOneAndAppendsProgress`, `Update_ProgressBetweenGridPoints_ChangesOnlyTheProgressPoint`, `Update_ProgressCrossesGridPoints_AppendsOnlyNewlyCoveredPoints`, `Band_IsLinePlusMinusHalfWidthAtEachK`, `Band_Off_IsAbsent`, `Cauchy_HasNoLineAndNoBand`, `Cauchy_YRange_IsClippedNotFittedToExtremes`, `YRange_IndependentOfProgress`, `YRange_Catalogue_IsMeanPlusMinusThreeSigmaClippedToSupport`, `YRange_ZeroSigma_HasNonZeroSpan`, `MappedCoordinates_AreClamped`, `DegenerateSource_BandCollapsesOntoTheLine`, `XAxis_Log_TicksAreDecades`, `XAxis_Log_ObservationsOne_HasNonEmptyDomain`, `ErrorChart_GridIsLogForObservationsWhateverTheXAxis`, `ErrorChart_XAxisToggle_LeavesErrorGeometryUnchanged`, `ErrorChart_IsLogLogWithReferenceLine`, `ErrorChart_BandOff_KeepsReferenceLine`, `ErrorChart_YRange_FromSigmaAndN`, `ErrorChart_ZeroError_IsNotDrawn`, `ErrorChart_AllErrorsZero_ShowsNothingToShowMessage`, `ErrorChart_ProgressZero_IsEmptyWithNoMessage`, `ErrorChart_Cauchy_IsEmptyWithUndefinedMessage`, `Legend_SequenceOneAndOtherSequences`, `Legend_OneSequence_HasNoOtherSequencesEntry`, `ProgressZero_HasLineBandAndNoPaths`, `AboveLevel_Prerender_HasAxesLineBandCaptionAndNoPaths`, `AboveLevel_PrerenderCauchy_HasNoLineNoBand`, `Pack_GeometryIsGridThenPathMajorYThenBandHalfWidths`, `Pack_HeaderCarriesMeanAndSigma`, `Pack_XAxisLog_SharesOneGridBlock`, `Pack_XAxisLinear_AddsLogGridAndErrorBlock`, `Pack_LayoutCarriesErrorMessageKind`, `Pack_RoundTripsThroughLayoutV3`, `Pack_PathsLayout_CarriesObservationsAndXAxisForGridIdentity`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`. - Depends on:
  4, 9
- [x] 11. `Labs/Lab02/Lab02StageFrame`: Q-009's per-frame step with LAB02's caps and items per
  unit = M; the chart model built only in a frame that takes `Shown`, re-packed during a hold.
  Tests: `Step_UsesLab02Caps`, `Step_PassesSequenceCountAsItemsPerUnit`, `Step_ProvisionalFrame_DrawsWithoutTransitionAndTag`, `Step_Hold_KeepsPendingTransition`, `Step_Hold_RepacksHeldPathsWithoutReadingTheRun`, `Step_XAxisChangeDuringHold_WaitsUntilHoldEnds`, `Step_BandChangeDuringHold_AppliesAtOnce`, `Step_ReleaseNotFilledInFrame_HoldsUntilFilledThenTransitions`, `Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph`. - Depends on: 10
- [x] 12. `Labs/Lab02/Lab02ReadoutRoll` and `Lab02LinkNotices`. Tests: `Readouts_AreSequenceOneAtCurrentK`, `Readouts_Cauchy_AreUndefinedWithNoFiniteMeanReason`, `Readouts_ProgressZero_AreUndefinedNeedingOne`, `Readouts_Provisional_MarksEmpiricalValuesOnly`, `Readouts_AboveLevelPrerender_DrawDependentDashWithReasonTheoryShown`, `InsideBandShare_ShownAgainstNinetyFivePercent`, `ParameterIdForKey_Lambda_FollowsTheDistribution`,
  `Lab02Rejected_ListsPanelLabelsInRejectedOrder`. - Depends on: 7
- [x] 13. `lab-stage.js` paths kind: the two plot areas, the band fill and edges (DEC-51; the fill
  alpha as a token read in `readTokens`), the highlight, transitions and the per-kind `sameShape`,
  the clamp, the zero-error gap, the Error messages, the shared tag. No unit tests (JS; manual
  check 1). - Depends on: 4, 10
- [x] 14. The prerendered page: `Pages/Labs/LawOfLargeNumbers.razor`, `Lab02Lab.razor` in its
  prerendered, disabled form, `Lab02StageSvg`, `Lab02Panel`, `Lab02Stage`, `Lab02StageLegend`,
  `Lab02Readouts`, `Lab02Theory`, `Lab02WhatYouSee`; the DEC-54 prerender above the level. Tests:
  `Get_LawOfLargeNumbers_RendersTitleExplanationAndFormulasOnTheServer`, `Get_LawOfLargeNumbers_PrerendersTheIslandAsWebAssemblyComponent`, `Get_LawOfLargeNumbers_PrerendersControlsDisabled`, `Get_LawOfLargeNumbers_WithQuery_PrerendersThatState`, `Get_LawOfLargeNumbers_InvalidQuery_PrerendersTheNotice`, `Get_LawOfLargeNumbers_HasNoscriptNotice`, `Get_LawOfLargeNumbers_PrerendersBothChartsWithLineBandAndUndefinedReadouts`, `Get_LawOfLargeNumbers_HasNoViewControl`, `Get_LawOfLargeNumbers_CauchyQuery_PrerendersNoLineNoBandAndEmptyErrorChart`, `Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersWorkWarning`, `Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersNoPathsWithCaptionAndTheoryReadouts`, `Get_LawOfLargeNumbers_DefaultQuery_HasNoWorkWarning`, `Get_LawOfLargeNumbers_CarriesNonceNoindexAndNoSetCookie`, `Get_EveryComponentRoute_SetsOnlyAllowListedCookies`. - Depends on: 5, 6, 11, 12
- [x] 15. The live island: the canvas taking over from the SVG through `LabStageInterop`, the live
  panel (holds, continuous moves, held keys), the playback bar, readouts with their marks and the
  cadence, the work-warning line, notices, `Reopen` and disposal, the hold above the level. No new
  unit tests (rules in tasks 9-12; manual check 1). - Depends on: 13, 14
- [x] 16. Catalogue and shell (DEC-52): `LabCatalogue.Built` and `Featured` gain LAB02,
  `LabPreview` switches to `Lab02Preview`, the Labs menu, About's *Now*, the home's featured
  labs; edits the broken tests `LabCatalogueTests.cs:75`, `:88`, `:106-110` and
  `QuantBffHostTests.HomeLabs.cs:150`, `:272`, `:274`. Tests: `Built_HasLab01ThenLab02`, `Lab02_HasPrerequisitesMinutesAndQuestion`, `Featured_IncludesLab02`, `Hero_IsStillLab01`, `Get_Labs_ListsLab02CardAfterLab01WithMetaLine`, `Get_Labs_Lab02CardPreview_PrerendersCompletedPathsSvg`, `Get_AnyPage_LabsMenuListsLab02`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_Home_FeaturesLab02AndHeroStaysLab01`. - Depends
  on: 15
- [x] 17. Methodology (DEC-34): the Cauchy transform, the affine running mean, LAB02's streams.
  Tests: `Get_Methodology_HasCauchyTransformAffineRunningMeanAndLab02Streams`. - Depends on: none
- [x] 18. Product spec: doc 04 LAB02 Views note (DEC-50) and the catalogue line (DEC-52). No tests
  (documentation). - Depends on: none
- [x] 19. Profile (manual check 3, first part): LAB02's per-item costs at x6 and chart model +
  `Pack` + draw at M = 50, n = 100 000 (Linear, 64x); sets `Lab02Session`'s three caps by Q-009
  rule 7's method (the `Caps_*` tests keep the floors). The main agent records the profile here in
  a spec commit. - Depends on: 16
- [x] 20. Manual checks 3 and 4: the cases at x1/x4/x6 and n × M = 10 000, 100 000, 1 M and 5 M;
  N* at x6 and each miss above it with its cause (a miss at 100 000 is an escalation); hydration
  and `Reopen` at 5 M; Q-009's LAB01 cases rerun; memory at steady state and on the growth path.
  The main agent records the results in a spec commit. - Depends on: 19
- [x] 20b. `l2-reopen-10k` in `measure.mjs`: a same-page Reopen at or below N*, to tell the
  re-open's cost from its size (tech-lead). - Depends on: 20
- [x] 21. Retune `Lab02.WorkWarningLevel` to N* (DEC-53); replaces Q-010's
  `Lab02_WorkWarningLevel_IsOneMillionDraws` with `WorkWarningLevel_IsOneTwoFiveValueNotBelowHundredThousand`. - Depends on: 20
- [x] 21a. `try-long-run` and `try-cauchy` at n = 20 000 (DEC-56), the Try this values test updated;
  `Lab02_TryThis_WorkNotAboveWorkWarningLevel`. - Depends on: 21
- [x] 22. Manual checks 1 and 2 (browsers; determinism incl. Cauchy at 1e-9); any defect sent back
  to its task; the main agent records the results in a spec commit. - Depends on: 21
- [x] 22a. `Lab02Readouts` follows DEC-55 (from `main` at the rebase): the readout pairs stack by
  the card's width through `app.css`'s `quant-readouts` container rules, as `Lab01Readouts`. - Depends on: 22
- [x] 22b. `NumberFormat.Real` in E notation outside 0.0001-9 999 000 (DEC-57), `RealSpoken` and
  `EstimateSpoken` for the sr-only reading and the announcements; `Real_ExponentOutsideFixedRange_WritesENotation`,
  `Real_ExponentAfterRounding_DecidesNotation`, `RealSpoken_ENotation_ReadsTimesTenToThePower`,
  `RealSpoken_FixedOrSpecial_EqualsReal`, `EstimateSpoken_Undefined_IsDash`. - Depends on: 22a

## Open questions

Found while implementing (task 11), recorded by the main agent:

- **A drag release that is not filled in its frame** - `Step_ReleaseNotFilledInFrame_HoldsUntilFilledThenTransitions`: an n-drag release that crosses from at or below N* to above it holds with the old result ("Updating…" after 1 s), then makes exactly one final draw with the session's pending transition - `Transition.None` after a drag (DEC-44, Q-009 rule 12); the frame never derives a transition. A drag release draws its final view as an instant swap; the transitions in *Transitions* apply to discrete changes. Decided by tech-lead.
- **`Lab02TheoryBlock`, not `Lab02Theory`** (task 14): a component named `Lab02Theory` in `Kmg.Lumini.Quant.Web.Labs` hides the engine record `Lab02Theory`; the Theory block component is `Lab02TheoryBlock`. Main-agent decision.
- **One more existing test changed** (task 16): `QuantBffHostTests.Shell.cs` `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs` asserted the exact menu links; it gains Law of large numbers before Methodology. And About's *Next* drops LAB02 once it is built (DEC-34: a built lab moves to *Now*). Main-agent application of DEC-34.
- **The phone readout strip** (task 14 left it out): the product spec's phone layout has a compact readout strip with an "All readouts" toggle (02 §2.3, as LAB01 - Q-006); LAB02's readouts get it in task 15. Main-agent application of 2.3.
- **How ENG-61 judges N*** (task 20) - release to final draw (`measure.mjs` `releaseToSettled`),
  as Q-006 and Q-009 measured it; last input to final is recorded for information only (a
  headless 30 Hz frame-pacing gap, the same CPU work). N* = 100 000: every release at 100 000
  passes at x6, 200 000 misses on a release. Decided by tech-lead.
- **The `n`-drag release** (task 20) - progress stays where it is when n grows (ENG-13,
  `Playback.ClampTo`), so an n release draws at once and the new items fill unseen; the *Frame
  budget* text named it an ENG-61 fill by mistake and is corrected; no code change. Decided by
  tech-lead.
- **Reopen's longest task** (task 20, 20b) - 0.8-1.6 s at x6 at every size: a named ENG-62
  residual for the follow-up "LAB01 render cost" (b)/(c), not routed through the hold at or
  below N* (that would not shrink the complete frame and would contradict DEC-54). Decided by
  tech-lead.
- **ENG-65's reading** (task 20) - the lab's working memory is the JS heap plus the .NET
  WebAssembly linear memory, not the renderer process's private bytes (Chrome's own memory
  included). Decided by tech-lead.
- **DEC-55 on LAB02** (found at the rebase onto `main`) - PR 130's rule that a readout pair
  stacks by the card's width, never by the value, is lab-generic; LAB02's three pairs follow it
  as LAB01's do (task 22a). Main-agent application of DEC-55.
- **Readout width near 0 and for Cauchy** (task 22a) - `NumberFormat.Real` had no bound on
  leading zeros or magnitude ("−0.000002972", "−12 340 000"), so DEC-55's 10-cell widest value
  did not hold. Decided by product-owner (DEC-57): fixed notation for a first-digit exponent of
  −4..6 after rounding, else E notation "2.972e−6", widest "−8.888e−18" = 10 cells, DEC-55's
  breakpoints unchanged ("× 10ⁿ" rejected: 14 cells and a new font subset). Decided by
  tech-lead: `Real` changes in place (every caller is a readout or an announcement; ticks,
  fields and range labels use `Plain`); the assistive reading reuses `Rolled`'s sr-only /
  aria-hidden pair with `RealSpoken`, and the live-region text uses `RealSpoken` /
  `EstimateSpoken` (task 22b).
- **Curated items above N*** (task 21) - `try-long-run` and `try-cauchy` (n = 100 000, M = 5,
  500 000 draws) would open in the work-notice mode; resized to n = 20 000, M = 5, same
  distribution, Progress and copy, and no curated item may set n × M above the level (DEC-56).
  Default proposed by product-owner: a guided experiment should run at once, not in the mode
  DEC-53 accepts only as an edge case.
- **The DEC-54 caption on the live stage** - the live island draws the not-computed model without the caption (DEC-54: "the live island removes the caption"); `Lab02ChartModel.NotComputed` takes whether to show it, true only for the prerender. Main-agent application of DEC-54.

Open: none.

Answered:

- **Spec review, 2026-10-16 (main agent and tech-lead), all applied**: (1) the fill before live
  is bounded - complete only when n × M <= N*, above it the prerender computes nothing and the
  island starts live through the hold path (*Fill before live*; display by product-owner,
  DEC-54); (2) a held view is not rebuilt from the run - `Lab02ChartModel` is built only in the
  frame that takes `Shown`, owns its points and is re-packed during a hold; `x` waits for the
  hold to end, `band` applies at once; paths sample grid points <= `Prefix` in a provisional
  frame (*Held view*, *Sampling*); (3) the existing tests that break are named in *Outcome*
  (`LabCatalogueTests.cs:75`, `:88`, `:106-110`, `QuantBffHostTests.HomeLabs.cs:150`, `:272`,
  `:274`, Q-010's `Lab02_WorkWarningLevel_IsOneMillionDraws` moved to LabEngine's
  `LabDefinitionTests`, LabEngine added to *Services*), `Plan` takes a defaulted
  `itemsPerUnit = 1` and `Plan_ItemsPerUnitNotPositive_Throws` is added; (4)
  `Copy_CaveatsAndTryThis_PromiseNoExactOutcome` becomes `TryThisAndPresets_PromiseNoExactOutcome`,
  scoped as Q-010's rule; (5) `AfterMove` for LAB02 applies only if neither n nor M grew during
  the move, else the release is `Discrete` with the hold cap; affine drags never reach it
  (*Release after a move*); (6) transitions per parameter, `sameShape` by grid identity
  (*Transitions*, *Stage module*); (7) axis ranges from parameters only, clamped coordinates, a
  non-empty log domain at n = 1 (*Axis ranges*, *Stage module*); (8) E[X] and σ in the geometry
  header, so the Error reference line survives band off; (9) `Lab02ChartModel` computes the
  Error points, gaps and message kind, "all zero" over drawn points with k >= 1, no message at
  k = 0; (10) the `ILab02Computation`/`Lab02RunComputation` seam; (11) crossing grid points
  appends only the newly covered points, and the Linear 64x worst case is profiled; (12) manual
  check 3 reruns Q-009's LAB01 cases; (13) `LabControls` takes `UniformStop`,
  `SliderPositions`, `SliderValue`, `PositionOf`, and `Lab01StageDraw` becomes `LabStageDraw`;
  (14) the Error chart has its own viewBox height, log x scale, ticks and titles; (15) host
  tests per the LAB01 precedent, a LAB02 card-preview test, `Get_Distributions_StillRendersAsBefore`
  dropped; (16) `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices` replaces the two header
  tests, the grid bound reads "plus the progress point"; (17) the work-warning total below
  1 000 000 (product-owner, DEC-49 rewritten) with `NumberFormat.WorkTotal`, and an ENG-61 miss
  at 100 000 is an escalation; (18) `PreviewPolicy` is not lab-agnostic (`HeroLinkQuery`), and a
  `Lab02LinkNotices` test covers the shared lambda key; (19) DEC-47/48 arrive with Q-010, and
  About's reference is `About.razor:65`.
  **Re-check, same day (tech-lead), all accepted by the main agent and applied**: (1) `Lab02RunComputation` creates its run with Q-010's `Lab02Run.Unfilled(Lab02Parameters,
  Seed)` (Q-010 task 6), never the filling constructor, so creating it computes nothing at any
  size; the fill before live at or below N* is an explicit full fill; the theory readouts above
  N* (E[X], σ/√k at the linked k) come from `Lab02Theory.For(Lab02Parameters)` with no run
  (*C# types*, *Fill before live*); (2) the "n change with an unchanged grid grows" exception is
  removed - every n change changes the grid, so it cross-fades; the test
  `SizeChange_GridUnchanged_ClampsProgressWithGrowTransition` becomes
  `ObservationsChange_CrossFadesAndClampsProgress` (and replaces
  `ObservationsChange_GridChanged_CrossFades`) (*Transitions*); (3) the paths layout adds n (the
  run's max), and `sameShape` is per transition - Morph needs the same grid (n and x) and the
  same path count, Grow the same grid with any path count, so a `seqs` Grow does not fall back to
  a cross-fade; the module rule is JS-only and is manual check 1, its C# input is tested by
  `Pack_PathsLayout_CarriesObservationsAndXAxisForGridIdentity` (*Stage module*); (4)
  `Lab02Session.HasResult` is false until the first complete frame above N*; until then the
  DEC-54 state renders with "Computing…", and a computation failure in that window sets `Failed`
  and keeps the DEC-54 state instead of throwing as `Lab01Session` does; tests
  `HasResult_FalseUntilFirstCompleteFrame` and
  `AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState` (*Fill before live*);
  (5) `ILab02Computation` matches `ILab01Computation` - `Ready`, `Max`, `Retarget`, `Fill`,
  `Snapshot`, `Provisional`, plus `RunningMean(sequence, k)` and `Sequences`; (6)
  `Get_LawOfLargeNumbers_AboveWarningLevel_PrerendersNoPathsWithCaptionAndTheoryReadouts` asserts
  the HTML only; "nothing computed" is covered by `Open_AboveLevel_DoesNotFillSynchronously` and
  Q-010's `Unfilled_ReadyIsZeroAndComputesNothing`.
12. **The Error chart's grid under a Linear x-axis** - **tech-lead**: the Error chart always uses
    the log grid for n (the grid `Lab02ChartModel` builds for x = Log, depending on n only).
    Under x = Log both charts share one grid block and one y block, packed once; under
    x = Linear the pack adds the log grid and an M × G_log block of running means at it (at most
    1 600 points plus the progress point). The Error values and the reference line come from
    E[X] and σ in the header; the paths kind's layout adds an error-grid count, an error-grid
    offset and an error-y offset. Rationale: a linear grid leaves the log axis's early decades
    nearly empty, and the extra block costs at most M × 1 600 doubles, profiled in manual check 3.
13. **The display above the level** - **product-owner**, DEC-54: the prerender and no-script
    view show both charts' axes, the line and the band with no paths, the work-warning line and
    the caption "Too many draws to compute in advance - this run is computed in your browser.";
    draw-dependent readouts "—" with "Too many draws to compute in advance.", E[X], σ/√k and
    Observations with their values; the live island removes the caption, holds per DEC-46 with
    "Computing…" until the first complete frame, then draws it with no morph. Rationale: the
    page states honestly why no paths are drawn yet and still shows everything that needs no
    draw.
14. **The work-warning total below 1 000 000** - **product-owner** (Default), DEC-49 rewritten
    (supersedes item 8's format below 1 M): the exact total as a grouped integer
    ("n × M = 500 000 draws"), from 1 000 000 millions with one decimal; no "k", no "0.x M".
    Rationale: N* may be retuned below 1 M (DEC-53), and "0.5 M" reads worse than the exact
    number.

1. **ENG-61 at LAB02's maximum** - **Owner** (escalated by product-owner), DEC-53: keep n
   1..100 000 and M 1..50; ENG-61 applies up to the measured N* (= `Lab02.WorkWarningLevel`),
   above it the page holds with the warning line and the miss is a named residual until O-08.
   Rationale: the ranges are the product; 5 M draws cannot fill in 500 ms on the main thread or
   in a worker (tech-lead), so the boundary is measured rather than assumed.
2. **The lab-generic extraction** - **tech-lead**: extract the leaf components and a static
   `LabControls` now, with no `ILabSession` and no generic `LabPanel`; panels and sessions stay
   per lab; rename the bridge and interop now in one commit. Rationale: the leaves take plain
   values and delegates, so they are shared without an interface no code needs to hold
   polymorphically.
3. **LAB02's fill caps** - **tech-lead**: constants in `Lab02Session` set by the profile at
   M = 50 with stated floors; `FillPolicy.Plan` gains items per unit first. Rationale: Q-009
   rule 7's method, with the unit mismatch fixed so the caps mean items for LAB02.
4. **Stage drawing and sampling** - **tech-lead**: Canvas 2D, exact running means at a shared
   k-grid of at most 2 points per column, no envelope, no WebGL2; layout v3 with a shared header.
   Rationale: about 80 k doubles per draw is within the spike's Canvas 2D numbers, and a shared
   grid makes playback an append and morph an index match.
5. **The band's colour** - **product-owner**, DEC-51: the `theory` role as a fill, no new colour
   role; sequence 1 in `highlight`. Rationale: the band belongs to the theory, and a new role
   would add a colour to keep distinguishable in both themes.
6. **`seqs` control** - **product-owner**, DEC-50: slider and field 1..50, step 1 / page 5;
   every seqs change holds. Rationale: same control shape as the other numeric parameters; a
   size change cannot be previewed from a prefix (DEC-46).
7. **Choosing the view** - **product-owner**, DEC-50 (overrides the draft and tech-lead's key
   proposal): no choice, both charts always shown, no `view` key. Rationale: the two views
   answer the lab's two questions (settle, how fast) and fit together as LAB01's stage and strip.
8. **Work-warning number format** - **product-owner** (Default), DEC-49: one decimal always,
   ".0" kept, from 1 000 000 (below it, item 14). Rationale: a fixed format reads steadily as n
   and M change.
9. **Catalogue entry** - **product-owner** (Default), DEC-52: "high-school algebra; the
   Distributions lab helps", about 10 min. Rationale: averages need no more than algebra, and
   LAB01 gives the distributions.
10. **Copy** - **product-owner** (Default): the *LAB02 copy* section, verbatim. Rationale: it
    keeps Try this and the presets free of an exact-outcome promise (Q-010), the caveats state
    the approximation ("not exactly 95 %"), and it points at the Error chart rather than a view.
11. **Theory formulas** - **product-owner** (Default): x̄ₖ and the band always, E[X] and σ for
    the selected distribution only, none for Cauchy, no pdf/pmf. Rationale: only what the stage
    shows, for the distribution in front of the reader.
- **Methodology and About** - **product-owner**: Methodology gains the Cauchy transform, the
  affine running mean and LAB02's streams; About's *Now* lists every built lab in lab order; the
  Labs menu and featured labs gain LAB02; the hero stays LAB01. Rationale: DEC-34 (a spec that
  adds a method updates Methodology), DEC-35, DEC-32, DEC-26.
