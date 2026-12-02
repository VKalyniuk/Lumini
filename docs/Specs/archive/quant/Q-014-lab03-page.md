# Q-014 - The LAB03 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab03.WorkWarningLevel`'s value), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/central-limit-theorem`, DEC-59), adds a chart kind to
the stage module's layout table (version 4), and sets LAB03's performance and memory acceptance
with its N\* (Q-013 R1). When the tier is unclear the higher one is taken (CLAUDE.md).

Second spec of LAB03 (DEC-58): Q-013 (model, computation and link; PR 132) -> **Q-014 (this
page)**. Q-013 merges only after this spec has passed `/spec-review`. This spec's code starts
only after **both Q-012 ("Lab render cost") and Q-013 have merged**, and this branch is rebased
onto `main` then: LAB03 is built on Q-012's lighter frame - the readouts' `Flush()` and
`LabLiveRegion`, `PlaybackBarView`, the stage SVG built once per model, the
deferred URL write. LAB03 appears in the catalogue, the Labs menu, About and the home's featured
labs only when this spec merges (DEC-33, DEC-58). Decisions of this spec are DEC-70..DEC-73.

## Problem

After Q-013 the engine computes LAB03 - `Lab03Run`, `Lab03Snapshot`, `Lab03Theory`, `Lab03Bins`,
`Lab03.Definition` with its product limit and link - but nothing shows it, so the third lab of
release 1.0 is invisible. Q-013 left four requirements on this spec (*Requirements on Q-014*):

- **R1** measure N\* at x6 by the Q-011 method and retune `Lab03.WorkWarningLevel` (initially
  200 000); if 200 000 misses, product-owner lowers the curated items so none is above N\*;
- **R2** a replicate costs up to `n + 1` items, so `FillPolicy` plans with `n + 1` items per unit;
  an `n` drag holds (DEC-46);
- **R3** peak memory in three cases (steady at `n = 500, R = 4 000`; the retained case; the growth
  path `n` 1 -> 500 at `R = 4 000`) against ENG-65's 256 MB;
- **R4** the panel reads `Lab03.Definition.EffectiveMax(id, values)` so a control never offers a
  value over `n * R <= 2 000 000`.

On the page side, Quant.Web has per-lab island types for LAB01 and LAB02 only (`Labs/Lab01*`,
`Labs/Lab02*`, `Labs/Lab01/`, `Labs/Lab02/`), and the stage module draws three chart kinds
(`StageLayout.KindContinuous`, `KindDiscrete`, `KindPaths`; layout version 3): none of them is a
histogram with explicit bin edges under a second, theory-only chart.

## Outcome

- `/labs/central-limit-theorem` is a server-rendered page whose island prerenders as inline SVG
  and goes live in WebAssembly on the Canvas 2D stage: the Z (or raw means) histogram with its
  normal curve as the stage, the Source chart under it, the panel, readouts, playback, Try this,
  presets, Share and Copy - the LAB02 page's behaviour applied to replicates.
- Dragging `n` from 1 to 50 at the defaults morphs the histogram from the standardised source into
  a bell (doc 04's signature interaction), holding per DEC-46 and updating per ready value.
- A model drag on a continuous source moves no Z: the histogram stays, only the raw view's axis,
  the Source chart and the theory move, exactly, every frame.
- The panel never offers `n * R` above 2 000 000 (R4); a typed value over it is refused with
  DEC-59's message; the work warning shows above `Lab03.WorkWarningLevel`.
- LAB03 is listed after LAB02 in the catalogue, the Labs menu, About's *Available now* and the
  home's featured labs; the hero stays LAB01 (DEC-71).
- Measured at x6 by Q-012's method, LAB03 meets the gates in *Acceptance*; N\* is recorded and
  `Lab03.WorkWarningLevel` set to it; memory stays under 256 MB in the R3 cases.

## Out of scope

- **A lab-generic session, panel, chart model or readout roll** (decided by tech-lead): LAB03
  copies LAB02's per-lab set; the two shipped sessions differ in substance (affine moves, items
  per unit, release rules, transitions per parameter), and refactoring them inside a feature spec
  is out of scope (CLAUDE.md, *Working practices*). "Lab session extraction" is a candidate for its
  own later spec, judged against LAB04's shape.
- The engine (Q-013); any change to LAB01's or LAB02's pages beyond the shared catalogue, menu,
  About and home lists; Q-012's levers (inherited, not changed).
- A compute worker or AOT (O-08 open; DEC-68's residual applies to LAB03's drags too).

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the
stage module's layout version 4, and the plain C# types below.

### Page and island

- Quant.Bff `Components/Pages/Labs/CentralLimitTheorem.razor`, `@page "/labs/central-limit-theorem"`
  (`Lab03.Slug`), in the shape of `LawOfLargeNumbers.razor`: title and description from
  `Lab03Text`, the header, *What you see*, the island, Theory, caveats; noindex, the per-request
  nonce, no cookie, no new CSP source (Q-006, Q-011).
- The island `Labs/Lab03Lab.razor` and its page-level components in `Labs/`: `Lab03Panel`,
  `Lab03Stage`, `Lab03StageLegend`, `Lab03Readouts`, `Lab03TheoryBlock` (not `Lab03Theory`, which
  would hide the engine record, as on LAB02), `Lab03WhatYouSee`. Per lab, in `Labs/Lab03/`:
  `Lab03Session` with its seam `ILab03Computation` and `Lab03RunComputation`, `Lab03StageFrame`,
  `Lab03ChartModel`, `Lab03Controls`, `Lab03LinkNotices`, `Lab03ReadoutRoll`, `Lab03StageSvg`,
  `Lab03Preview`. Text in `Text/Lab03Text` (and `Formulas.Lab03Theory`). Each is a copy of its
  LAB02 counterpart's structure (decided by tech-lead), starting from `Lab02Session` (it already
  has DEC-54's `HasResult`/draw state and items per unit).
- Reused as they are: `LabSlider`, `LabSegmented`, `LabParameterSheet`, `LabPlaybackBar`,
  `LabHeader`, `LabNotices`, `LabTryThis`, `LabControls`, `FillPolicy`, `LabStageBridge`,
  `LabStageInterop`, `StageLayout` (version 4 below), `Playback`, `ReadoutCadence`,
  `ReadoutAnnouncer`, `ReadoutTween`, `UrlSyncPolicy`, `ShortcutPolicy`, `PreviewPolicy`,
  `LabCatalogue`, `NumberFormat` (DEC-55, DEC-57, `WorkTotal`), and Q-012's `Flush()`,
  `LabLiveRegion`, `PlaybackBarView`.

### Stage module: layout v4 and the means chart (default proposed by tech-lead)

- `StageLayout.Version` = 4 and a new kind `StageLayout.KindMeans = 3`, changed in C# and
  `lab-stage.js` in one commit. The shared header and the indices of kinds 0-2 are unchanged.
- Kind 3 keeps LAB01's meaning for `[2]` YAxis (always density), `[3]` BarCount, `[4]`
  OverlayCount, `[7]` BarsOffset and `[8]` OverlayOffset, with each bar packed as explicit
  `x0, x1, height` so lattice-aligned bins fit; `[5]` is 0 (no sample strip). From `[12]`:
  SourceKind (0 pdf curve, 1 pmf markers), SourcePointCount, SourceOffset, SourcePlotHeight (in
  viewBox units, as `ErrorPlotHeightIndex`), Show (0 Z, 1 raw), HasCaption, n, TickCount,
  TickOffset (`[12..20]`; `[9]` is 0). The geometry header holds `[0..3]` the histogram's x/y ranges
  and `[4..7]` the Source chart's, so it is 8 long and the bars start at offset 8 (LAB01's is 4), and
  kind 3 has its own `Unpack` (`Lab01ChartModel.Unpack` requires 4). The x tick values are packed in
  the geometry at `TickOffset` (rule 6), so the SVG and the module draw the same ticks.
  `StageLayout`'s remark that the paths kind's further entries start at `ExtensionStart` becomes
  "every kind's".
- The histogram is the primary plot; the Source chart is a smaller plot under it with its own axes,
  through `measure()`'s second-plot arrangement (as LAB02's Error chart). Both are always shown,
  with no view key (DEC-70). `measure()` turns the second plot on for `KindMeans` too (its height
  from `[15]`), `yTickLabels` gains a `KindMeans` branch so both plots share one y-label gutter, and
  `drawFrame`'s switch gains `case KindMeans`. In compact (card) mode `measure()` has no second plot,
  so `Lab03Preview` and the compact `Lab03StageSvg` draw the histogram only, as `Lab02Preview` draws
  Running means only.
- The module factors `drawLab01Frame`'s bar painting and its curve and marker painting into
  helpers taking a plot map; kind 3 composes them with the existing grid, axes and plot-text
  helpers. `sameShape` for kind 3: the same bar count, overlay count and source point count, else
  a cross-fade. `between()` treats kind 3 as LAB01's kinds: a morph lerps every geometry entry; a
  grow lerps the y range and the bar and overlay heights, and the Source chart is not tweened in a
  grow (it does not change with R), which is intended.
- **Show** is a View change: no fill; the bins are mapped by `Lab03Bins.ToRawMean`, the overlay by
  `x = mu + z sigma / sqrt(n)` with density scaled by `sqrt(n) / sigma`; it morphs. The chart model
  maps with the shown snapshot's `Bins` and `Theory`, which are the current parameters' after an
  affine model change (Q-013's `Retarget` swaps both and keeps the histogram), so during an affine
  drag the raw axis and the Source chart follow every frame.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape (as its LAB02 counterpart unless stated) |
|---|---|
| `Lab03ChartModel` | from the shown `Lab03Snapshot` (or `Lab03Theory`/`Lab03Bins` alone above the level): bars from the histogram's counts as density (`count / (total * width)`) at each bin's edges, in Z or mapped to raw means by `Show`; the overlay phi(z) (or N(mu, sigma^2/n)) at 401 points over the axis; the Source chart from the engine distribution by LAB01's rule (a 401-point pdf over its `BinRange`; pmf markers over `DisplayRange`) with mu marked; the x range from parameters only and the y range by LAB01's rule (DEC-70, rule 6); `XTicks()`; `Pack` into layout v4 kind 3 with reused buffers |
| `Lab03Controls` | the control table: a ladder for `n` (1..500) and `reps` (1..20 000), arrow and page steps, range labels; `show` as a segmented control; forwards the product stop to `LabControls.ProductStop` |
| `LabControls.ProductStop(ControlSpec spec, double current, double proposed, double effectiveMax)` | new, lab-generic, returns `ControlStop` like `UniformStop`: a proposed value at or below `effectiveMax` is unchanged; above it, the result is the largest rung or grid value at or below `effectiveMax` that lies strictly between `current` and `proposed`, or `current` when there is none, with `AtLimit` true in both cases (the UX-15 cue). Home and End go through it too, since `NextValue` returns the static maximum |
| `Lab03Session` | as `Lab02Session`: link, state, playback (1x = 200 replicates/s), the fill plan with `itemsPerUnit = n + 1` (R2), caps, holds, transitions, work warning, DEC-54's bounded fill before live; owns its `ILab03Computation` |
| `Lab03StageFrame` | as `Lab02StageFrame`: one frame's step with Lab03's caps and items per unit |
| `Lab03ReadoutRoll` | the readouts from the shown snapshot (*Readouts* below) with DEC-45 marks |
| `Lab03LinkNotices` | as `Lab02LinkNotices`: rejected keys to panel labels; `lambda` follows the source |

### Behaviour rules

1. **Fill** (decided by tech-lead; R2). `policy.Plan(..., itemsPerUnit: n + 1)`; `FillPolicy` is
   unchanged. Affine sources (Normal, Uniform, Exponential): a model drag fills nothing - Z does
   not move (Q-013) - and the raw view, Source chart and theory are drawn exactly every frame
   (`IsAffine` as `Lab02Session`); the release never reaches `AfterMove`. Binomial and Poisson
   model drags preview by replicate prefix (DEC-44, the stage tag "Preview: first {0} of {1}
   replicates", wording in *LAB03 copy*); the release uses the refill cap under LAB02's conditions.
   Drags of `n` and `reps`, typed sizes, playback, Step and the scrubber hold (DEC-46); `reps`
   grows, `n` updates per ready rung.
1a. **Transitions** (`Lab03Session.TransitionBetween`, as LAB02's; decided by tech-lead's review):
   a distribution or seed change cross-fades; an `n` change morphs - for a continuous source the
   40 bins of 0.2 are fixed, for a discrete one the bin count changes, so `sameShape` fails and the
   module cross-fades by itself; a `reps` change grows; a model change morphs; a Show change
   morphs; anything during a drag asks for none. So "dragging `n` morphs" (*Outcome*) means one
   redraw per ready rung, not a tween.
2. **Caps** - constants in `Lab03Session`, set by the profile task by the Q-011 rule-7 method:
   preview at least the default work, `R (n + 1)` = 8 000 items; hold at least the 64x advance at
   `n = 30`, 640 x 31 = 19 840; refill at least hold. Starting points are LAB02's 10 000 / 20 000 /
   22 000. A cap that cannot reach its floor in the frame budget is a finding for the main agent.
3. **Before live** (DEC-54's rule): the prerender, the constructor and a re-open fill completely
   only when `n * R <= Lab03.WorkWarningLevel`; above it the page shows the DEC-54 state - axes,
   the overlay and the Source chart drawn (they are theory), no bars, the caption, empirical
   readouts "—" with the reason, Replicates r / R and every theory value shown - and the live
   island fills through the hold.
4. **Panel** (R4; decided by tech-lead). The `n` and `reps` sliders keep their static ranges
   (range labels and `aria-valuemax` static, so the `n` thumb never jumps when R changes); a drag
   or key move stops at `Lab03.Definition.EffectiveMax(id, values)` with the UX-15 cue
   (`LabControls.ProductStop`, called where LAB02 calls `UniformStop`). A typed value is checked by
   `Definition.Check`; `ConstraintViolated` on `n` or `reps` is refused with DEC-59's message from
   `Lab03Text` naming the allowed maximum, and the last valid value is kept. `Show` is a
   `LabSegmented` View control. The work warning (DEC-49) sits under the Replicates control:
   "n × R = <total> draws" (`NumberFormat.WorkTotal`) when `n * R > Lab03.WorkWarningLevel`.
5. **Readouts** (DEC-60). Replicates r / R; mean, standard deviation, skewness and excess kurtosis
   of Z against 0, 1, `g1/sqrt(n)`, `g2/n` - in raw mode of x̄ against mu and `sigma/sqrt(n)`,
   skewness and kurtosis unchanged; below and above range counts (counts only, no theory). An
   undefined value is "—" with its reason (`NeedsAtLeastObservations(1..4)` as "Needs at least N
   replicates.", `NoSpread` as "Undefined - all replicate means are equal."). DEC-45 marks, DEC-55
   and DEC-57 formatting; Q-012's one render per frame.
6. **Axes** (DEC-70, DEC-73). The x range comes from parameters only, never from data or
   progress: for a continuous source exactly [-4, 4]; for a discrete one [-4, 4] widened to the outer
   edges of `Lab03Bins` (never narrower), so a bar is never cut; raw mode maps it by
   `Lab03Bins.ToRawMean`. A replicate outside the bins counts only in below/above. Z-mode ticks are
   every integer inside the axis; raw-mode ticks are LAB01's round ticks on the raw axis, not
   aligned to the Z integers (DEC-73). The main histogram's y range is LAB01's rule (`Headroom` x
   the larger of the tallest bar and the overlay's peak, `Lab01ChartModel.cs` around lines 511-534):
   it follows the data, so a bar is never cut off, and it may rescale during playback as LAB01's
   does (DEC-73). The Source chart's y range comes from its pdf or pmf alone.
7. **Source chart** (DEC-72). Theory only, LAB01's encoding: a pdf as the dashed theory curve, a
   pmf as LAB01's outlined markers; mu marked. No filled bars (filled means sample).
8. **Catalogue and shell** (DEC-71). `LabCatalogue.Built` gains LAB03 after LAB02 with its card
   text (DEC-59: the question, "high-school algebra; the Law of large numbers lab helps", about 10
   min) and its hero query; `Featured` (already `Built.Take(MaxFeatured)` with `MaxFeatured = 3`)
   then holds three; the hero stays LAB01; the Labs menu and
   About's *Available now* list it; `LabPreview` gains `case Lab03.Id` -> `Lab03Preview`, whose
   still is the default Completed state (DEC-33).
9. **Determinism.** Browser readouts at three states equal the desktop .NET values within 1e-9
   relative (manual check 2).
10. **Methodology** (DEC-34: updated by any spec that adds a numerical method): its *Streams*
    section gains LAB03's stream `("lab03", "obs", r)`, one generator per replicate, and its methods
    section the standardised Z and the bias-adjusted skewness and kurtosis, in `MethodologyText`.

### LAB03 copy (Default, product-owner)

Held verbatim in `Text/Lab03Text` (and `Formulas.Lab03Theory`), typography as Q-011's copy (" - "
as the prose dash; −, ×, ·, √, ≈, x̄ in formulas; "95 %" spacing):

- **Title** "Central limit theorem". **Description** "Average a few draws from almost any
  distribution, again and again, and watch the averages pile up into a bell curve - faster for some
  sources than for others."
- **Header question** "Why do averages of almost anything look normal?"
- **What you see** "Each replicate draws n observations from the source you choose and averages
  them. The large histogram collects one value per replicate: its average, standardised as
  Z = √n·(x̄ − μ)/σ, so every source and every n share one scale. The dashed curve is the standard
  normal density φ(z) that the central limit theorem predicts. Choose Raw means to see the averages
  x̄ themselves against the normal curve N(μ, σ²/n): same replicates, another scale. The smaller
  chart below is the source itself, so you can compare what goes in with what comes out. On the
  right, the shape of the replicates sits next to the theory."
- **Theory lead** "Take n independent draws from one distribution with mean μ and a finite standard
  deviation σ > 0, and average them. Standardised as Z = √n·(x̄ − μ)/σ, the average has mean 0 and
  standard deviation 1 for every source and every n. The central limit theorem says more: as n
  grows, the distribution of Z approaches the standard normal N(0, 1)."
- **Formulas** Z = √n·(x̄ − μ)/σ; skewness of Z = γ₁/√n; excess kurtosis of Z = γ₂/n; then μ, σ,
  γ₁ and γ₂ for the selected source only, from the doc 04 catalogue.
- **Theory, LAB03-4** "How quickly Z looks normal depends on the source and on n. A symmetric
  source such as the Uniform looks bell-shaped after a few draws. A skewed one such as the
  Exponential, or a Poisson with a small rate, needs many more: its skewness fades only like 1/√n.
  At n = 1 nothing is averaged, and the histogram is the standardised source itself."
- **Theory, no exact promise** "The theorem describes a limit. At any finite n the normal curve is
  an approximation, never an exact fit - except for a Normal source, whose averages are normal at
  every n."
- **Caveats** (one paragraph each):
  - "Even when Z is very close to normal, the bars wobble around the curve: R replicates are a
    finite sample, and the wobble shrinks only like 1/√R."
  - "A discrete source gives a lattice of possible averages. The bars stand on that lattice and
    never become a smooth curve, although their outline approaches φ(z)."
  - "The tails are the last part to fit. Far from 0, a skewed source's averages stay lopsided long
    after the middle looks normal."
  - "The histogram covers Z from about −4 to 4. Replicates beyond it are counted in \"◂ below\" and
    \"above ▸\" and in every readout, not dropped."
  - "Z and Raw means show the same replicates. The switch changes the scale, not the data."
- **Presets** `bell-curve` "Bell curve", `flat` "Flat", `waiting-times` "Waiting times",
  `coin-flips` "Coin flips", `rare-events` "Rare events".
- **Try this** (title - text):
  - `try-drag-n` "From skewed to bell" - "Drag n slowly from 1 to 50. The lopsided Exponential
    histogram leans less and less and settles close to the curve. Every replicate keeps its draws
    and only gains new ones."
  - `try-normal-in` "Normal in, normal out" - "With a Normal source the histogram follows the curve
    already at n = 1. Drag n: the skewness and kurtosis the theory predicts stay 0, because averages
    of normal draws are normal at every n."
  - `try-uniform-fast` "Flat turns bell fast" - "Drag n up from 1. A symmetric source with no long
    tail looks bell-shaped after only a few draws per replicate, much sooner than the Exponential."
  - `try-rare-events` "n = 30 is not always enough" - "Each replicate is 30 tosses of a coin that
    lands heads 1 time in 100, so most averages are 0 or 1/30. The bars stand on a coarse lattice
    and lean hard to the right. The skewness the theory predicts, γ₁/√n, is still about 1.8 at
    n = 30 - far from the normal's 0."
  - `try-raw-means` "Averages narrow" - "Switch between Z and Raw means while n grows. The raw
    averages crowd ever closer around μ, with spread σ/√n, while Z keeps one width. Standardising is
    what makes the shapes comparable."
- **Labels** Distribution (Normal / Uniform / Exponential / Binomial / Poisson) and the catalogue
  parameter labels as LAB01; "Observations per replicate n"; "Replicates R"; the segmented control
  "Histogram shows" with "Z" / "Raw means".
- **Legend** Z view: "Standardised means Z (filled bars)", "Normal curve φ(z) (dashed)". Raw view:
  "Replicate means x̄ (filled bars)", "Normal curve N(μ, σ²/n) (dashed)". Source chart: "Source
  density (dashed)" or "Source probability (outlined markers)".
- **Readouts** (name - tooltip):
  - "Replicates", written "1 200 / 4 000 replicates" - "Replicates computed so far, out of R. Each
    is the average of n draws."
  - Z mode: "Mean of Z" - "Average of the Z values so far.", theory "E[Z]" = 0 - "Z is
    standardised, so its mean is 0 for every source and n."; "Std. deviation of Z" - "Spread of
    the Z values so far, dividing by r − 1.", theory "√Var[Z]" = 1 - "Z is standardised, so its
    standard deviation is 1."; "Skewness of Z" - "How lopsided the Z values are: 0 for a symmetric
    shape, positive when the right tail is longer.", theory "γ₁/√n" - "The source's skewness
    divided by √n: the exact skewness of Z, shrinking towards the normal's 0."; "Excess kurtosis of
    Z" - "How heavy the tails of the Z values are compared with a normal, which has 0.", theory
    "γ₂/n" - "The source's excess kurtosis divided by n: the exact value for Z, shrinking towards
    the normal's 0."
  - Raw mode: "Mean of x̄" - "Average of the replicate means x̄ so far." against "Mean E[X]"
    (LAB01's tooltip); "Std. deviation of x̄" - "Spread of the replicate means x̄ so far, dividing by
    r − 1." against "Standard error σ/√n" - "The source's σ divided by √n: the typical spread of an
    average of n draws."; "Skewness of x̄" - "How lopsided the replicate means x̄ are: 0 for a
    symmetric shape, positive when the right tail is longer. Standardising does not change the
    shape, so this equals the skewness of Z."; "Excess kurtosis of x̄" - "How heavy the tails of the
    replicate means x̄ are compared with a normal, which has 0. Standardising does not change the
    shape, so this equals the excess kurtosis of Z."; their theory values and theory tooltips are
    Z's.
  - "Below range" - "Replicates left of the first bar. They count in every readout but are not
    drawn."; "Above range" - "Replicates right of the last bar. They count in every readout but are
    not drawn."
- **Axes** Z histogram: x "Standardised mean Z", y "Density". Raw histogram: x "Replicate mean x̄",
  y "Density". Source: x "Value x", y "Density" (continuous) or "Probability mass" (discrete).
- **Undefined** "Needs at least 1 replicate.", "Needs at least 2 replicates.", "Needs at least 3
  replicates.", "Needs at least 4 replicates."; no spread: "Undefined - all replicate means are
  equal."
- **Product limit** typed n: "n × R must be at most 2 000 000: with R = <R>, n can be at most
  <max>."; typed R: "n × R must be at most 2 000 000: with n = <n>, R can be at most <max>."
- **Work warning** "n × R = <total> draws" (`NumberFormat.WorkTotal`).
- **Above the level** DEC-54's strings verbatim: "Too many draws to compute in advance - this run is
  computed in your browser." / "Too many draws to compute in advance." / "Computing…"; the caption
  is in the main histogram only.
- **Stage tag** "Preview: first {0} of {1} replicates" (wide), "Preview: {0} of {1}" (narrow),
  "Updating…"; the module fills {0} with the prefix and {1} with the progress, the replicates shown
  (DEC-44's formats with LAB03's unit; product-owner).
- **Accessible names** (product-owner, found in task 8): main chart, Z: "Histogram of the
  standardised means Z with the normal curve"; raw: "Histogram of the replicate means x̄ with the
  normal curve"; Source chart, continuous: "Density of the source distribution"; discrete:
  "Probabilities of the source distribution"; the canvas: "Histogram of the replicate means and the
  source distribution".
- **Summary** (`#lab03-summary`, A11Y-05): "Histogram of {r} / {R} replicates, each the average of
  {n} draws from the {distribution} distribution: {bars} as filled bars, {curve} as a dashed curve;
  below, the source's {source}." - {bars} "the standardised means Z" / "the replicate means x̄";
  {curve} "the standard normal density φ(z)" / "the normal density N(μ, σ²/n)"; {source} "density
  as a dashed curve" / "probabilities as outlined markers"; at n = 1 "each the average of 1 draws"
  reads "each a single draw"; {r} / {R} by `NumberFormat.Progress`.
- **Phone strip** (under 768 px): Replicates r / R, then the standard deviation pair, then the
  skewness pair - Z mode "SD Z | 1", "Skew Z | γ₁/√n"; raw mode "SD x̄ | σ/√n", "Skew x̄ | γ₁/√n";
  the mean stays in the full card.
- **Card** question "Why do averages of almost anything look normal?"; "Prerequisites: high-school
  algebra; the Law of large numbers lab helps · About 10 min".

Doc 04's LAB03 section gains the pointer line Q-011 added for LAB02 (a task).

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab03.WorkWarningLevel`'s value
(R1) and its test. If N\* comes out below a curated item's size, lowering the curated items (engine
data from Q-013) is a spec amendment decided by product-owner, as DEC-56 was. Host tests build their
above-level query from `Lab03.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

LabControlsTests
- ProductStop_ProposedAboveEffectiveMax_StopsAtItWithBoundaryCue
- ProductStop_ProposedWithin_IsUnchanged
- ProductStop_LadderWithMaxBetweenRungs_StopsAtLowerRung
- ProductStop_EndKey_StopsAtEffectiveMax
- ProductStop_NoRungBetween_StaysAtCurrent

StageLayoutTests
- Version_IsFour                                                    (renamed from Version_IsThree)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 3)

Lab01ChartModelTests / Lab02ChartModelTests
- (changed) the round-trip tests assert version 4; kinds 0-2 keep their indices

Lab03ControlsTests
- ControlSpec_EveryLab03Parameter_HasOne
- Ladder_ObservationsEndsAtOneAndFiveHundred
- Ladder_ReplicatesEndsAtOneAndTwentyThousand
- RangeLabels_AreStatic
- ShowControl_IsSegmentedZAndRawMeans

Lab03SessionTests
- FromLink_OpensParsedState
- FromLink_OverTheProductLimit_OpensDefaultRepsWithNotice           (DEC-59, through Lab03LinkNotices)
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously                          (DEC-54, ENG-62)
- Reopen_AboveLevel_DoesNotFillSynchronously
- HasResult_FalseUntilFirstCompleteFrame
- AboveLevel_FirstLiveComputationFails_SetsFailedAndKeepsPrerenderState
- ModelDrag_AffineSource_DrawsExactWithoutFill                      (Q-013: Z invariant)
- ModelDrag_AffineSource_ReleaseNeverReachesAfterMove
- ModelDrag_Binomial_IsProvisionalUntilFilled                       (DEC-44)
- ModelDrag_BinomialRelease_UsesRefillCap
- ObservationsDrag_Holds_UpdatesPerReadyRung                         (DEC-46, R2)
- ReplicatesDrag_Holds                                               (DEC-46)
- ShowChange_RedrawsWithoutFill                                      (View)
- ShowChange_Morphs
- NChange_Continuous_Morphs                                          (rule 1a)
- NChange_Discrete_AsksForMorphModuleCrossFadesByShape               (rule 1a; the module side is manual check 1)
- ReplicatesChange_Grows                                             (rule 1a)
- Drag_AsksForNoTransition                                           (rule 1a)
- StructureOrSeedChange_CrossFadesAndKeepsProgress                   (ENG-15)
- ReplicatesChange_ClampsProgress                                    (ENG-13)
- Playback_OneX_AddsTwoHundredReplicatesPerSecond
- Step_AddsOneReplicate
- Preset_AppliesSourceKeepsSizesShowSeedAndProgress
- TryThis_End_SetsProgressToNewReplicates
- TypedValue_OverTheProductLimit_IsRefusedWithMessageKeepingLastValid (DEC-59)
- EffectiveMax_FollowsTheOtherSize                                   (R4)
- WorkWarning_AboveLevel_IsShown                                     (DEC-49; reads Lab03.WorkWarningLevel)
- WorkWarning_AtOrBelowLevel_IsHidden
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteCentralLimitTheoremLink
- ComputationError_SetsFailedAndKeepsLastSnapshot                    (ENG-04)
- Caps_PreviewAtLeastDefaultWork                                     (>= 8 000 items)
- Caps_HoldAtLeastPlaybackAdvanceAtThirty                            (>= 19 840 items)
- Caps_RefillAtLeastHold

Lab03StageFrameTests
- Step_UsesLab03Caps
- Step_PassesObservationsPlusOneAsItemsPerUnit                       (R2)
- Step_ProvisionalFrame_DrawsWithoutTransitionAndTag
- Step_Hold_KeepsPendingTransition
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph               (DEC-54)

Lab03ChartModelTests
- Bars_AreDensityAtTheBinEdges
- Bars_RawMode_MapEdgesByToRawMean
- Overlay_Z_IsStandardNormalDensity
- Overlay_Raw_IsNormalWithMeanMuAndSdSigmaOverRootN
- XRange_Continuous_IsMinusFourToFour                                (DEC-70)
- XRange_Discrete_WidensToOuterBinEdgesNeverNarrower                 (DEC-70)
- XRange_IndependentOfProgressAndData
- XTicks_ZMode_AreEveryIntegerInsideTheAxis                          (DEC-73)
- XTicks_RawMode_AreRoundTicksOnTheRawAxis                           (DEC-73)
- YRange_IsHeadroomTimesMaxOfTallestBarAndOverlayPeak               (DEC-73, LAB01's rule)
- SourceYRange_FromPdfOrPmfOnly
- Source_Continuous_IsPdfCurveWithMuMarked                           (DEC-72)
- Source_Discrete_IsPmfMarkersOverDisplayRange                       (DEC-72)
- AffineModelChange_BarsUnchangedSourceAndRawAxisMove                (Q-013)
- ProgressZero_HasAxesOverlayAndSourceAndNoBars
- AboveLevel_Prerender_HasAxesOverlaySourceCaptionAndNoBars          (DEC-54)
- Pack_RoundTripsThroughLayoutV4KindMeans
- Pack_GeometryHeaderIsEightLongBarsAtOffsetEight
- Pack_TicksAtTickOffset
- Pack_BarsCarryExplicitEdges
- Compact_HasNoSourceChart                                           (card: histogram only)
- AffineModelChange_MapsWithTheShownBinsAndTheory
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab03ReadoutRollTests
- Readouts_ZMode_AreMomentsOfZAgainstZeroOneAndScaledSourceMoments
- Readouts_RawMode_AreMomentsOfMeansAgainstMuAndStandardError
- Readouts_SkewnessAndKurtosis_SameInBothModes
- Readouts_BelowThreeOrFourReplicates_AreUndefinedWithCount
- Readouts_NoSpread_SkewnessAndKurtosisUndefined
- Readouts_Provisional_MarksEmpiricalValuesOnly                      (DEC-45)
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown             (DEC-54)
- Readouts_ReplicatesAndRangeCounts

Lab03LinkNoticesTests
- ParameterIdForKey_Lambda_FollowsTheSource
- RejectedReps_NamesReplicatesLabel

Lab03TextTests
- Undefined_NeedsThreeAndFourReplicates_AreVerbatim
- Undefined_NoSpread_IsVerbatim
- ProductLimitMessage_NamesTheOtherSizeAndTheMaximum                 (DEC-59)
- WorkWarning_UsesTimesSignAndReadsDraws                             (DEC-49)
- TryThisAndPresets_PromiseNoExactOutcome
- Theory_FormulasAreForTheSelectedSourceOnly

LabCatalogueTests
- Built_HasLab01Lab02ThenLab03                                       (DEC-71)
- Lab03_HasPrerequisitesMinutesAndQuestion                           (DEC-59)
- Featured_IsThreeIncludingLab03                                     (DEC-71)
- Hero_IsStillLab01                                                  (DEC-71)

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab03_WorkWarningLevel_IsNStarOneTwoFiveValue                      (R1; replaces Q-013's initial value check)

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab03)
- Get_CentralLimitTheorem_RendersTitleExplanationAndFormulasOnTheServer
- Get_CentralLimitTheorem_PrerendersTheIslandAsWebAssemblyComponent
- Get_CentralLimitTheorem_PrerendersControlsDisabled
- Get_CentralLimitTheorem_WithQuery_PrerendersThatState
- Get_CentralLimitTheorem_InvalidQuery_PrerendersTheNotice
- Get_CentralLimitTheorem_OverTheProductLimit_PrerendersRepsNotice   (DEC-59)
- Get_CentralLimitTheorem_HasNoscriptNotice
- Get_CentralLimitTheorem_PrerendersHistogramOverlaySourceAndReadouts
- Get_CentralLimitTheorem_PrerendersShowControl
- Get_CentralLimitTheorem_AboveWarningLevel_PrerendersWorkWarning     (DEC-49)
- Get_CentralLimitTheorem_AboveWarningLevel_PrerendersNoBarsWithCaptionAndTheoryReadouts (DEC-54)
- Get_CentralLimitTheorem_DefaultQuery_HasNoWorkWarning
- Get_CentralLimitTheorem_CarriesNonceNoindexAndNoSetCookie
- Get_EveryComponentRoute_SetsOnlyAllowListedCookies                 (existing, now covers the route)
- Get_Labs_ListsLab03CardAfterLab02WithMetaLine                      (DEC-71)
- Get_Labs_Lab03CardPreview_PrerendersCompletedHistogramSvg          (DEC-33)
- Get_AnyPage_LabsMenuListsLab03                                     (DEC-71)
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                     (changed: three)
- Get_Home_FeaturesThreeLabsAndHeroStaysLab01                        (DEC-71)
- Get_Methodology_HasLab03Streams                                    (rule 10)
```

**Manual verification**, recorded in this spec by the task that does it:

1. **Browsers** - Chromium and Firefox, enforced CSP: no console error or violation; both charts,
   Z / Raw means with the morph, lattice bars for Binomial and Poisson, the widened axis, the
   Source chart's pdf and pmf, the n drag 1 -> 50 morphing into a bell (try-drag-n), the product
   stop on both sliders (and Home/End) and the typed refusal, the Show morph, the cross-fade on a
   discrete `n` change, both charts sharing one y-label gutter, the work warning, presets, Try this, playback and
   shortcuts, Share and Copy, the stage tag and "≈" marks during a Binomial p drag, the three
   layouts and 320 px reflow, reduced motion, both themes, the card preview, About, the Labs menu
   and the home's three featured labs; LAB01 and LAB02 unchanged (briefly).
2. **Determinism** - browser readouts at three states (Exp defaults at n = 5; Binomial m 1, p 0.01,
   n 30; Poisson lambda 50 at n = 500, R = 4 000) against the desktop .NET values within 1e-9
   relative.
3. **Performance** (R1; decided by tech-lead) - `measure.mjs` gains `l3-` cases mirroring the `l2-`
   ones: `l3-drag-p-default`, `l3-drag-lambda-default` (Exp, affine), `l3-drag-n-2m`,
   `l3-drag-reps-2m`, `l3-playback-64x-default`, `l3-seed-default`, `l3-dist-default`,
   `l3-show-default`, `l3-speed-default`, `l3-step-2m`, `l3-reopen-default`. N\* is the largest 1-2-5
   value of `n * R` at which every release (Binomial p and Poisson lambda model-drag releases, a
   `reps` drag release) reaches its final draw within 500 ms at x6, bisected over {100 000,
   200 000, 500 000, 1 M, 2 M} from 200 000 with at most three probes; `Lab03.WorkWarningLevel` is
   set to it. If N\* is below a curated item's size (200 000), it is a finding for the main agent and
   product-owner (DEC-56's rule), not a silent choice. Gates, Q-012's method (x6 only, 3 repeats,
   median of p95 or of the longest task):

   | Case | Gate |
   |---|---|
   | `l3-playback-64x-default` | aimed at 33 ms; the rest named as in Q-012's results |
   | drags | no worse than Q-012's recorded LAB02 drag results; the rest is DEC-68's residual |
   | `l3-seed-default`, `l3-dist-default`, `l3-show-default` | longest task no worse than Q-012's recorded `l2-seed-normal-10k` / `l2-dist-10k` |
   | `l3-speed-default` | longest task at most 100 ms (ENG-62) |
   | `l3-reopen-default` | at most 1 100 ms to final draw; longest task at most 950 ms |
   | `l3-step-2m` | reported against 100 ms (ENG-62) |

4. **Memory** (R3) - `l3-memory-default`, `l3-memory-2m` (`n = 500, R = 4 000`), the retained case
   (`R = 4 000, n = 500` then `R = 20 000, n = 100`) and `l3-memory-growth` (`n` 1 -> 500 at
   `R = 4 000`): JS heap plus .NET WebAssembly linear memory at most 256 MB (ENG-65), as Q-011
   measured.

## Results (tasks 12 and 13, 2026-10-18)

Uninstrumented Release publish of the standalone Quant.Bff, Production, system Chrome 152 headless,
GPU on; idle rAF 18 ms in every run; x6, median of 3 repeats (08-Testing-Strategy's method). The
LAB02 reference cases were measured in the same session.

| Case | Gate | Result | Verdict |
|---|---|---|---|
| `l3-playback-64x-default` | aimed at 33 ms | 48.6 (p50 9-10) | miss - named |
| `l3-drag-p-default` | <= 82.1 (Q-012's `l2-drag-p-10k`; same session 78.7) | 89.5 | miss - DEC-68 |
| `l3-drag-lambda-default` (affine) | <= 70.3 | 61.6 | pass |
| `l3-drag-n-2m` | <= 82.1 | 114.3 | miss - DEC-68 |
| `l3-drag-reps-2m` | <= 82.1 | 109.2 | miss - DEC-68 |
| `l3-seed-default`, longest task | <= 105.7 | 128.0 (later clicks 68-72) | miss - named |
| `l3-dist-default`, longest task | <= 158.3 | 142.6 | pass |
| `l3-show-default`, longest task | <= 105.7 | 78.3 | pass |
| `l3-speed-default`, longest task | <= 100 | 31.7 (the change's own task 97.6) | pass |
| `l3-reopen-default`, to final draw / longest | <= 1 100 / 950 | 778.9 / 651.4 | pass |
| `l3-step-2m` | reported against 100 | 51.7 | within ENG-62 |

- **N\*** (R1): release to final draw at x6, Binomial p / Poisson lambda drag release / `reps`
  flick: 200 000 - 230 / 264 / 60 ms (pass); 500 000 - 541 / 604 / 65 ms (miss); 1 M - 1 023 /
  1 172 / 51 ms (miss). N\* = 200 000, so `Lab03.WorkWarningLevel` stays 200 000 and no curated item
  is above it.
- **Caps** (Q-011's rule-7 budget): hold 20 000 items, hold frames p50 25-26 ms (about 1.2 us an
  item); refill 22 000, 23-26 ms; preview 10 000, a fill of 10-12 ms. All unchanged, each above
  its floor.
- **Memory** (R3, x1, JS heap plus .NET linear memory): default 51.1 MB; `n = 500, R = 4 000`
  121.6 MB; the retained case 144.8 MB; the growth path 144.7 MB - all under 256 MB (ENG-65).
- **Named residuals**, with causes: the Binomial p and the size drags - DEC-68's fixed per-input
  cost, the size drags also about 27-29 ms of input dispatch per rung (the ladder slider, the
  product stop and the panel re-rendering for the work-warning line and the cue), against 19-20 ms
  in LAB02; the New seed click - the cold first click, whose first frame spends about 107 ms of
  .NET on the 8 000-item fill, both chart models, `Pack` and the draw (later clicks 68-72 ms), the
  class Q-012 named for the follow-up "discrete change first frame"; 64x playback - a few heavy
  frames set the p95, as in Q-012.
- **Manual check 1** (headless Chrome, CSP enforced as served): every item of the list passed - no
  console error or CSP violation (only a `/favicon.ico` 404, which no page serves), both charts, the
  Show morph, lattice bars and the widened axis, the Source chart's pdf and pmf with the mu line,
  the n drag 1 -> 50 towards the bell (skewness 0.876 at n = 5, 0.282 at 50), the product stop on
  drags, Home/End, arrows and PageUp with the cue, the typed refusal, the work warning above
  200 000 only, presets (keeping n, R, Show, seed and progress) and every Try this, playback, Step,
  the scrubber, shortcuts, Share (the link reproduces the readouts) and Copy, the stage tag and
  "≈" marks during a Binomial p drag, the layouts at 1280, 900 and 375 px and 320 px reflow,
  reduced motion, both themes, the card preview, About, the Labs menu, the home's three featured
  labs with the LAB01 hero, and LAB01 and LAB02 unchanged. Firefox: not done (the local Playwright
  Firefox build does not match playwright-core; a download would be needed). Found: after a mouse
  drag past a stop the slider's thumb stays where it was released while the value is right - in
  the shared `LabSlider`, LAB01 and LAB02 too (the Uniform a past b), so it is fixed as its own
  Tier 0 change, not here.
- **Manual check 2** (determinism): the three states match a desktop .NET run of the engine - the
  readouts at the four significant digits they show, the range counts exactly, and the histogram's
  bin edges and densities bit for bit (taken from the geometry the page hands to the canvas).

## Architecture docs at merge

- `05-BFF-Topology.md`: *The LAB03 page* (path, island, both charts, Show, the product stop, the
  bounded fill before live), layout table version 4 and kind 3, the lab-session extraction
  decision (rewriting "whether a shared session is worth it is LAB03's spec's decision"), *Current
  state* with LAB03's results and residuals.
- `01-Solution-Structure.md`: Quant.Web's `Labs/Lab03/` and the lab-generic `LabControls.ProductStop`.
- `08-Testing-Strategy.md`: the `l3-` cases and the N\* method for a replicate lab.
- Product spec: doc 04's LAB03 pointer line to this spec's copy; `07-decisions.md` DEC-70..73
  (spec commit).

## Plan

Inside out: the layout table and the module's kind first (with LAB01's and LAB02's version-4 test
updates, so every lab draws through v4 from one commit), the lab-generic stop, the text, then the
per-lab plain types, the session, the frame and the components, the island and the page, the
catalogue and shell, then the measurement script, the profile that sets the caps and N\*, and the
manual checks. No `*.Sdk`, endpoint, migration or deployment order. Starts after Q-012 and Q-013
merge, on a branch rebased onto `main`; Q-012's `measure()` (observed width), readouts `Flush` and
`PlaybackBarView` are the base the LAB03 types copy.

- **Shared files.** `StageLayout.cs` and `lab-stage.js`: task 1. `LabControls.cs`: task 2.
  `Text/Lab03Text.cs` and `Formulas`: task 3. `LabCatalogue.cs`, `LabPreview.razor`, the menu, About,
  Methodology and the shell host tests: task 10. `measure.mjs`: task 11. `Lab03.cs` (the level) and
  `LabDefinitionTests.cs`: task 12.
- **Waves**: {1, 2, 3, 4} -> {5} -> {6, 7, 8} -> {9} -> {10, 11} -> {12} -> {13}.
- **One-way door**: the public path (task 9).

## Tasks

- [x] 1. Layout table version 4 and `KindMeans`: `StageLayout` (indices `[12..20]`, the 8-long
  geometry header, the `ExtensionStart` remark), `lab-stage.js` (the `KindMeans` branches of
  `measure`, `yTickLabels`, `drawFrame`, `sameShape`, the bar/curve/marker helpers factored out of
  `drawLab01Frame`), the Lab01/Lab02 chart models' version assertions. Tests: `Version_IsFour`
  (renamed), `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed Lab01/Lab02
  round-trip tests. - Depends on: none
- [x] 2. `LabControls.ProductStop`. Tests: `ProductStop_ProposedAboveEffectiveMax_StopsAtItWithBoundaryCue`,
  `ProductStop_ProposedWithin_IsUnchanged`, `ProductStop_LadderWithMaxBetweenRungs_StopsAtLowerRung`,
  `ProductStop_EndKey_StopsAtEffectiveMax`, `ProductStop_NoRungBetween_StaysAtCurrent`. - Depends on: none
- [x] 3. `Text/Lab03Text` and `Formulas.Lab03Theory` (the *LAB03 copy*, verbatim). Tests: every
  `Lab03TextTests` name. - Depends on: none
- [x] 4. `Lab03Controls`, `Lab03LinkNotices`, `Lab03ReadoutRoll`. Tests: every `Lab03ControlsTests`,
  `Lab03LinkNoticesTests` and `Lab03ReadoutRollTests` name. - Depends on: 2, 3
- [x] 5. `ILab03Computation`, `Lab03RunComputation`, `Lab03Session` (fill plan with `n + 1` items
  per unit, caps at their floors, holds, transitions, product stop and refusal, work warning,
  DEC-54 before live). Tests: every `Lab03SessionTests` name. - Depends on: 3, 4
- [x] 6. `Lab03ChartModel` (bars, overlay, Source chart, x range and ticks, LAB01's y rule, `Pack`
  into v4 kind 3). Tests: every `Lab03ChartModelTests` name. - Depends on: 1, 3
- [x] 7. `Lab03StageFrame`. Tests: every `Lab03StageFrameTests` name. - Depends on: 5, 6
- [x] 8. The components: `Lab03Stage`, `Lab03StageLegend`, `Lab03StageSvg`, `Lab03Panel`,
  `Lab03Readouts` (with `Flush` and `LabLiveRegion` as Q-012's), `Lab03TheoryBlock`,
  `Lab03WhatYouSee`. No unit tests (Razor; host tests in task 9). - Depends on: 4, 5, 6
- [x] 9. The island `Lab03Lab.razor` and the page `CentralLimitTheorem.razor`; doc 04's LAB03
  pointer line. Tests: the `QuantBffHostTests (Lab03)` names except the catalogue, menu, About, home
  and Methodology ones. **One-way door: the public path.** - Depends on: 7, 8
- [x] 10. Catalogue and shell: `LabCatalogue` (LAB03 entry and hero query), `Lab03Preview` and
  `LabPreview`'s case, the Labs menu, About, Methodology's LAB03 streams and methods. Tests:
  `Built_HasLab01Lab02ThenLab03`, `Lab03_HasPrerequisitesMinutesAndQuestion`,
  `Featured_IsThreeIncludingLab03`, `Hero_IsStillLab01`, `Get_Labs_ListsLab03CardAfterLab02WithMetaLine`,
  `Get_Labs_Lab03CardPreview_PrerendersCompletedHistogramSvg`, `Get_AnyPage_LabsMenuListsLab03`,
  `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_Home_FeaturesThreeLabsAndHeroStaysLab01`,
  `Get_Methodology_HasLab03Streams`. - Depends on: 9
- [x] 11. `measure.mjs`: the `l3-` cases and the memory cases, the README rows. No unit tests
  (manual tool). - Depends on: 9
- [x] 12. Profile and N\*: the caps measured and set, N\* bisected, `Lab03.WorkWarningLevel` set to
  it, the gates and memory measured (manual checks 3 and 4), results recorded. Tests:
  `Lab03_WorkWarningLevel_IsNStarOneTwoFiveValue`. - Depends on: 10, 11
- [x] 13. Manual checks 1 and 2 (browsers, determinism), recorded. - Depends on: 12

## Open questions

Answered:

1. **Page structure** - LAB02's per-lab set copied for LAB03; no lab-generic session, panel, chart
   model or roll; "lab session extraction" a candidate for a later spec. Decided by tech-lead.
2. **Stage** - layout v4 with kind 3 (explicit bar edges, a Source plot under the histogram), Show a
   morphing View change. Default proposed by tech-lead.
3. **Layout and axis** - histogram as the stage, Source chart under it, both always shown, no view
   key; density on y; the x axis [-4, 4] widened to the outer lattice-bin edges, never narrower, from
   parameters only; ticks at the integers. Default proposed by product-owner - DEC-70.
4. **Hero and listing** - the hero stays LAB01 (DEC-26's condition resolved: LAB03's default n = 1 is
   a skewed still); LAB03 after LAB02 in the catalogue and the Labs menu, under About's *Available
   now*, and the third featured lab. Decided by product-owner - DEC-71.
5. **Discrete encodings** - the Source chart theory only (pdf dashed, pmf outlined markers, never
   filled bars); the raw view of a discrete source shows filled bars on the lattice of spacing 1/n,
   the Z bins mapped affinely. Default proposed by product-owner - DEC-72.
6. **Fill, caps, holds, before live** - as *Behaviour rules* 1-3. Default proposed by tech-lead.
7. **Panel and the product limit** - static slider ranges with a stop at `EffectiveMax` (a moving
   maximum would jump the `n` thumb whenever R changes), a typed value refused through
   `Definition.Check`. Default proposed by tech-lead; wording by product-owner.
8. **Readouts** - as rule 5. Decided by tech-lead (structure) and product-owner (copy).
9. **Performance and memory** - the `l3-` cases, the N\* bisection, Q-012's gate method. Default
   proposed by tech-lead.
10. **Copy** - *LAB03 copy*, verbatim. Default proposed by product-owner, aligned to DEC-59/60
    (Try-this titles and sets, card prerequisites).

11. **Raw-mode ticks and the y range** - Z-mode ticks at every integer inside the axis, raw-mode
    ticks LAB01's round ticks on the raw axis; the main histogram's y range LAB01's data rule (a bar
    is never cut off), the Source chart's from its pdf/pmf. Default proposed by product-owner -
    DEC-73. Found by tech-lead's review: a y range "fixed per parameters" had no precedent (LAB01's
    follows the data) and needs the distribution of Z before the run, which the engine does not
    have; tech-lead's alternative (a closed-form peak in the engine) would have reopened Q-013.
12. **Spec review, 2026-10-17 (main agent and tech-lead), all applied.** Tech-lead: the y range
    (question 11); after an affine change the snapshot's `Bins` and `Theory` are the current
    parameters' (checked against Q-013's `Retarget`, so nothing goes back into Q-013); x ticks packed
    at `TickOffset`; the stage tag fills the progress, so its strings are DEC-44's with "replicates";
    `ProductStop`'s ladder contract and Home/End; the transition table (rule 1a); layout v4's header
    length, `Unpack`, `measure()`/`yTickLabels`/`drawFrame` branches, the grow and compact mode; the
    Domain note on lowering curated items; `MaxFeatured` was already 3; a Methodology rule for its
    test; the renamed version test and the added tests. Main agent: none beyond these.

13. **Raw-mode readout tooltips** (found in task 3): the four raw-mode name tooltips as in *LAB03
    copy*; the theory tooltips are Z's. Decided by product-owner (mean and standard deviation),
    default proposed by product-owner (skewness and kurtosis: the name must match the values shown).

14. **Layout v4 details settled in task 1** (main agent, within tech-lead's design): mu is packed one
    entry past the Source points (`geometry[SourceOffset + 2 * SourcePointCount]`) and drawn as a
    solid 1px theory-role vertical line behind the curve or markers, the SVG matching; during a
    morph the x ticks are the target's, drawn only inside the moving axis (lerped ticks would show
    non-round labels during a Show switch); the canvas's text attributes are `data-axis-x`,
    `data-axis-x-raw`, `data-axis-density`, `data-axis-mass`, `data-source-axis-x`, `data-caption`
    and the shared `data-tag-*`. `measure()`'s second plot is now named `secondPlot` for both kinds.

15. **Accessible names, summary and phone strip** (found in task 8): as in *LAB03 copy*. C1 decided
    by product-owner, C2 and C3 default proposed by product-owner (LAB02's pattern; the skewness is
    the lab's main signal, so it, not the mean, is on the strip).

16. **The live announcement** (found in task 9): `Lab03Text.ReadoutAnnouncement` in LAB02's pattern -
    "r / R replicates", then each moment with its theory, named for the mode shown. Main agent:
    LAB02's announcement is the precedent and A11Y-06 is unchanged.
17. **Residuals** (tasks 12 and 13): the misses in *Results* are named, not re-gated, as Q-012
    decided (tech-lead, Q-012 D3); the cold first click joins Q-012's follow-up "discrete change
    first frame", and the size drags' extra input dispatch is listed beside it.

Open: none.
