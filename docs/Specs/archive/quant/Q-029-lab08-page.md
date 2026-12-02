# Q-029 - The LAB08 page

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (Quant.Bff, Quant.Web and its stage module; LabEngine: `Lab08.WorkWarningLevel`'s value and, per DEC-56, Lab08's default M), docs/Quant/spec
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/01-Solution-Structure.md, docs/Architecture/08-Testing-Strategy.md

Tier 2: it publishes a public path (`/labs/bachelier-and-brownian-motion`, DEC-206), adds a chart kind
to the stage module's layout table (version 9), adds the first Quantitative Finance lab and the paper
header every finance lab carries, and sets LAB08's performance and memory acceptance with its N\*
(Q-028 R1).

The second spec of the LAB08 pair: **Q-028** (LAB08 model, computation and link; branch
`spec/Q-028-lab08-model`, Accepted, in implementation) and **Q-029** (this page). Q-028 merges only
after this spec has passed `/spec-review`. This spec's code starts after **Q-028 has merged**, on this
branch rebased onto `main`, behind a **start gate** (task 1) that re-checks every member marked
*(Q-028)* and fixes any drift in a spec commit before code. LAB08 is listed in the catalogue, the Labs
menu and About only when this spec merges (DEC-33). Decisions of this spec are DEC-216..235. Q-028's
R1 (adaptive N\* probes) and R3 (the paths chart reads `Brownian` only, the module computing S and the
twin) were amended to match this spec at its review (Q-028 commit 711e62a1, tech-lead).

## Problem

Q-028 specifies LAB08's engine - `Lab08Run`, `Lab08Snapshot`, `Lab08Theory`, `Lab08.Definition` and
its link - and leaves five requirements on this page (*Requirements on Q-029*): **R1** measure N\*
and retune `Lab08.WorkWarningLevel` (250 000); **R2** a step costs `M` items, a model change never
refills; **R3** readouts and histograms from the snapshot over all paths, the paths chart from the
accessors; **R4** K is a Structure parameter and the progress size (cross-fade, clamp); **R5** no GBM
overlay when `GbmVolatility` is undefined, with a caption.

Nothing shows LAB08. Quant.Web has per-lab sets for LAB01-LAB07 and eight chart kinds (layout version
8): none draws continuous price paths over time in years with an overlay, a moving histogram of a
continuous price against its normal density, or a running-moments line chart. The page header has no
place for the year, note and paper link that doc 05 asks of every finance lab ("Each lab page shows
the year, a one-paragraph historical note, and a link to the paper"), and the catalogue has never
shown its Quantitative Finance group (`LabCatalogue.Groups` lists only groups with a built lab).

## Outcome

- `/labs/bachelier-and-brownian-motion` is a server-rendered page whose island prerenders as inline
  SVG and goes live in WebAssembly on the Canvas 2D stage, in `MonteCarlo.razor`'s shape: the paths
  chart as the stage, the distribution of S_t under it, the increments row when `incr` is on, the
  panel, readouts, playback, Try this, presets, Share and Copy - on Q-019's base types.
- Under the title, a **paper header** names the year, a one-paragraph note and a link to Bachelier's
  1900 thesis; it is a shared static component the island renders after Share, prerendered on the
  server, that LAB09-LAB12 reuse.
- Playback advances every path together at 12.5 steps/s (1x); the paths grow to the right in time,
  the distribution and the increments follow the current step.
- Dragging S0, sigma, nu or T over a complete run draws nothing new from the engine (R2): every frame
  re-transforms the same packed sums in the stage module over held axes and the axes morph on release (LAB08-4: a T change rescales the same
  paths); a K change cross-fades and clamps the step (R4).
- With `gbm` on and S0 > 0 every drawn path has its GBM twin; at S0 = 0 the caption explains why
  there is none (R5, DEC-209).
- LAB08 opens a "Quantitative Finance" group after LAB07 in the catalogue and the Labs menu, and
  About's *Available now*; the featured labs stay LAB01-LAB03 and the hero stays LAB01.
- Measured at x6 by Q-012's method, LAB08 meets the gates in *Acceptance*; N\* is recorded and
  `Lab08.WorkWarningLevel` set to it; memory stays under 256 MB.

## Out of scope

- **The engine** (Q-028) and the base types (Q-019): a missing member is a finding for the main agent,
  an amendment there, not code here.
- **A generic island, panel, readouts or chart model** (Q-019 DEC-111): LAB08 copies LAB07's Razor set.
- **FIN-03's measure badge**: doc 02 sets the `measure-p` / `measure-q` tokens "when LAB10 is
  specified"; LAB08 shows no badge (*Open questions* 4).
- **Per-path tooltips**, a choice of highlighted path, a log axis: none (DEC-86's rule).
- **A compute worker or AOT** (Q-028 *Out of scope*).
- Any change to LAB01-LAB07's pages beyond the catalogue, menu, About, the layout version bump and the
  paper-header grid area.

## Contracts

There is no `*.Sdk` and no endpoint. The contract is the public path, the page and island, the stage
module's layout version 9, and the plain C# types below. Members marked *(Q-028)* exist only in that
spec until it merges.

### Page, island and paper header

- Quant.Bff `Components/Pages/Labs/BachelierAndBrownianMotion.razor`, `@page
  "/labs/bachelier-and-brownian-motion"` (`Lab08.Slug` *(Q-028)*), in `MonteCarlo.razor`'s shape: title
  and description from `Lab08Text`, the static h1, the no-script notice, the island (whose second root
  is the paper header), Caveats; noindex, the per-request nonce, no cookie, no new CSP source. **One-way door: the
  public path.**
- **Paper header** (DEC-216): `Labs/LabPaper.razor` in Quant.Web, a static component with no handlers,
  taking a `LabPaperEntry(int Year, string Note, string Citation, string Url)` (`Labs/LabPaperEntry.cs`,
  beside `LabEntry.cs`). The island renders it as its second root, right after `LabHeader` (Share), so
  it is prerendered on the server and shown without script, and DOM order, reading order and both
  layouts stay right (WCAG 1.3.2): the desktop paper row follows the noscript row, as the page's
  `<noscript>` precedes the island in the DOM. It renders the year label "1900", the note as one paragraph at a
  reading measure of at most 75 ch from the frame's left edge (DS-16, DS-17), and the line "Paper:
  {citation link} (in French)": an ordinary outbound link exactly like About's video link (no `target`,
  no `rel`, `About.razor:52`), no embed, no third-party script. LAB08's entry is `Lab08Text.Paper`; its
  root carries `[grid-area:paper]`. `.quant-lab-grid` in `Styles/app.css`, desktop block (`width >=
  1200px`) only: the row `"paper paper ."` right after `"noscript noscript noscript"` (not after the
  title row: the DOM has the notice first; with script on the noscript row is zero height) and one more `auto` in
  `grid-template-rows` (seven `auto`, then `1fr`); below 1200 px nothing changes (`.quant-lab-grid > *`
  already makes it a full-width flex item). An absent item leaves a zero-height `auto` row, as the
  empty `noscript` row does today, so LAB01-LAB07 are unchanged.
- The island `Labs/Lab08BachelierAndBrownianMotion/Lab08Lab.razor` and its set, copies of LAB07's:
  `Lab08Panel`, `Lab08Stage`, `Lab08StageLegend`, `Lab08Readouts`, `Lab08TheoryBlock`,
  `Lab08WhatYouSee`, `Lab08StageSvg`, `Lab08Preview`; and `ILab08Computation`,
  `Lab08RunComputation`, `Lab08Result`, `Lab08Session`, `Lab08StageFrame`, `Lab08ChartModel`,
  `Lab08Controls`, `Lab08LinkNotices`, `Lab08ReadoutRoll`; `Labs/LabPaper.razor`, `Labs/LabPaperEntry.cs`.
  Text in `Text/Lab08Text` and `Formulas.Lab08*`; `Lab08Text` holds the y-title constants of the
  paths, distribution, increments and moments charts, each with a `ChartTitleWidths` entry (estimated
  as Q-026 did, then measured by ui-check, whose `PAGES` gains `{ id: 'lab08', path:
  '/labs/bachelier-and-brownian-motion', ... }`) (SR-1).
- Quant.Bff `Components/Pages/Methodology.razor` renders `StreamsLab08` after `StreamsLab07` in the
  streams section and `BrownianMotion` after `MonteCarlo` in the statistics section (SR-5).

### The per-lab contract (Q-019 DEC-113)

- `ILab08Computation : ILabComputation<Lab08Parameters, Lab08Snapshot>` plus `double Brownian(int path,
  int step)`, `Estimate BrownianMeanAt(int step)`, `Estimate BrownianVarianceAt(int step)` *(Q-028)*
  and nothing else: the paths come from these accessors, everything else from the snapshot (R3), and
  the GBM twin is computed from the packed sums (DEC-217), so `Price` and `TryGbmPrice` are not on it; `Lab08RunComputation`
  over one `Lab08Run`, created with `Unfilled` on the first `Retarget`.
- `public sealed record Lab08Result(Lab08Snapshot Snapshot, Lab08Parameters Parameters)`.
- `public sealed class Lab08Session : LabSession<Lab08Parameters, Lab08Snapshot, Lab08Result,
  ILab08Computation>`: consts `StepsPerSecond = 12.5`, `PreviewItemsPerFrame`, `HoldItemsPerFrame`,
  `RefillItemsPerFrame`, `RelativePath`; `Open`, `FromLink`, `IsProvisional`, `Prefix`, `Theory`, `WorkWarning`, `HeldAxes`, as
  `Lab06Session`. No product stop (Q-028: no product limit).
- Hooks:

  | Hook | LAB08 |
  |---|---|
  | `ParametersFrom` | `Lab08Parameters.From` |
  | `SizeOf` | K |
  | `UnitsPerSecond` | 12.5 |
  | `ItemsPerUnit` | M (R2) |
  | `WorkTotal` | `(long)K * M` |
  | `LinkNotices` | `Lab08LinkNotices.For` |
  | `ResultOf` | `new Lab08Result(snapshot, parameters)` |
  | `TransitionBetween` | `steps` cross-fades (R4: the time grid changes; the seed cross-fades in the base, `ApplySeed`); `s0`, `sigma`, `nu`, `horizon` morph; `paths` grows; `gbm` and `incr` redraw at once (LAB02's `band`); a drag asks for none |
  | `MessageFor` | the range or whole-number message; `ConstraintViolated` and `NotAChoice` throw (no constraint, no product limit) |
  | `IsContinuous` | default: the four model sliders continuous; `steps` and `paths` held |
  | `OnMoveStarting(id)` | a model id: `HeldAxes = Lab08ChartModel.AxesFor(Parameters)` before `ApplyValues` (Q-019 rule 3a) |
  | `ReleasesIntoAfterMove()` | true: a model move never refills (R2) |
  | `OnMoveEnded()` | clears `HeldAxes`; `RequestTransition(Transition.Morph)` when the held axes differ from `AxesFor(Parameters)` |
  | `OnOpened()` | clears `HeldAxes` |
  | `Symbol` | `Lab08Text.ParameterSymbol` (as `Lab06Session`) |

  `public readonly record struct Lab08Axes(double Horizon, double PriceMin, double PriceMax)`: the
  paths chart's x range `[0, Horizon]` and y range, which is also the distribution chart's x range.
- `Lab08StageFrame : LabStageFrame<Lab08Session, Lab08Parameters, Lab08Result, Lab08ChartModel>` with
  `new FillPolicy(PreviewItemsPerFrame, HoldItemsPerFrame, RefillItemsPerFrame)`; `BuildModel(shown)` uses `Session.HeldAxes ?? AxesFor(shown.Parameters)`.

### Stage module: layout v9 and the Brownian kind

- `StageLayout.Version` = 9 and `StageLayout.KindBrownian = 8`, in C# and `lab-stage.js` in one
  commit; the shared header and kinds 0-7 unchanged; the version literals in the LAB01-LAB07
  chart-model tests move to 9. Renumbering clause as Q-022's: if version 9 or kind 8 is taken when the
  start gate runs, this spec takes the next free pair in a spec amendment.
- **The page sends the sums B, not S or W** (DEC-217; *Open questions* 9). For each drawn point the
  model stores `B = computation.Brownian(j, k) / Math.Sqrt(T / K)`, read only on a seed, M or K change
  or when new grid points appear; the grid is packed as integer steps `k_i`, as the walks kind does.
  The module computes `scale = sqrt(T / K)`, `t_i = k_i * T / K`, `W = scale * B`, `S = S0 + nu t +
  sigma_abs W` and, with flag Gbm, `S0 * exp((mu - 0.5 sigma_g^2) t + sigma_g W)`, skipping points that
  are not finite, from the model values and the model T in the geometry header. The moments of W are
  read and cached with B whatever `incr` is - on a seed, M or K change or new grid points; only packing
  them depends on `incr` (MomentsOffset 0 when off) (D1) - and stored divided by `scale` (mean) and
  `scale^2` (variance); the
  module multiplies them back; an undefined moment is packed as NaN and drawn as a gap. The appended
  prefix point (the end slot, when the prefix is no grid point, K >= 800) is cached keyed by Prefix as
  well and re-read only when Prefix, seed, K or M changes (D4). A model drag
  therefore re-reads and transforms no path point in C#: `Pack` still copies the packed block each
  frame (a copy, not a re-read). The SVG prerender computes the same values in C# from the same arrays
  through one helper on `Lab08ChartModel`; canvas and SVG may differ in the last bits, which no test
  compares.
- Kind 8's Int32 entries (`StageLayout.LayoutLength` is 24, so the last index is [23]; every real
  value is in the geometry; decided by tech-lead):

  | Index | Entry |
  |---|---|
  | [2] | DrawnPathCount D = min(M, 200) (0 under NoData) |
  | [3] | PointsPerPath P (0 at Prefix 0 or under NoData) |
  | [4] | HighlightIndex, always 0 (path 1) |
  | [5] | M |
  | [7] | K |
  | [8] | GridCount G |
  | [9] | GridOffset (= 12; the grid as integer steps `k_i`) |
  | [12] | SumsOffset (B, path-major, D x P) |
  | [13] | BandOffset (G half widths) |
  | [14] | PriceBarsOffset (40 x 3: x0, x1, density; always 40 in bin order, a bar wholly outside the x axis packed with density 0 and its own edges) |
  | [15] | PriceCurveOffset (241 densities, evenly spaced over [YMin, YMax]) |
  | [16] | IncrementBarsOffset (40 densities on [-4, 4]; 0 when `incr` is off) |
  | [17] | MomentsOffset (P x 2: mean B, variance B; NaN = gap; 0 when `incr` is off) |
  | [18] | SmallPlotHeight (400, or 0 when `incr` is off) |
  | [19] | PriceBelow |
  | [20] | PriceAbove |
  | [21] | IncrementBelow |
  | [22] | IncrementAbove |
  | [23] | Flags: bit 0 NoData, bit 1 StepZero, bit 2 Gbm (on and `Theory.GbmVolatility` defined), bit 3 GbmUndefined (on and `Theory.GbmVolatility` undefined: S0 = 0, or S0 so small that (σ/S0)² overflows), bit 4 Increments, bit 5 ZeroInRange, bit 6 HasCaption (DEC-54; not NoData, which the live stage draws above the level without the caption) |

- Geometry header (Float64, `BrownianGeometryHeaderLength = 12`, 14 since review round 1 - item 19): [0] XMin 0; [1] XMax, the axis
  horizon (held during a drag); [2] YMin, [3] YMax (the paths' y range; since item 19 the
  distribution's x range is [12]/[13], DEC-229); [4] S0, [5] nu, [6] sigma_abs, [7] sigma_g, [8] mu (the defined values whenever
  `Theory.GbmVolatility` is defined, whatever the toggle; both 0 when undefined, never NaN; twins drawn
  only under the target frame's flag bit 2, canvas and SVG; decided by tech-lead); [9] T, the model
  horizon (the module computes the prefix time from Prefix, T and K); [10] PriceYMax, [11]
  IncrementYMax. `BrownianCurvePointCount = 241` is a constant in both StageLayout and the module. Then
  the grid steps (G), B, band, bars and curves at the offsets above. The moments chart's axes come from
  the held horizon XMax.
- `measure()` gains a kind-8 branch: a lines main plot the `KindPaths` way with one always-reserved
  caption row; the distribution chart below at full width; with `incr` on, a small pair from
  `measureSmallPair` *(Q-020)* below it (increments left, moments right), side by side from 768 px.
- **Compact (card) mode** draws the paths, the band and the mean line only (as DEC-147).
- **Tweens** (same commit): `sameShape` gains a `KindBrownian` branch - same K, G and D for a morph; a
  grow needs the same K and G - and `betweenBrownian` lerps the geometry header (so a T or sigma morph
  rescales the same sums), B where both frames hold it, the band, the bars (x0, x1, density) and the
  curve; flags, counters and the increments are the target's, so twins are drawn only when the target
  frame's flag bit 2 is set (from defined to undefined they vanish at the tween's start; from undefined
  to defined S0, sigma_g and mu lerp up from 0).

### The paths chart (DEC-218)

- x "Time t (years)" over `[0, T]`, round ticks; y "Price S" over `Lab08Theory.PriceRange`
  *(Q-028)*, the envelope of the run's 99.8 % band (DEC-210), so the band, the mean line and S0 are never
  clipped (DS-19). The zero line is a 1.5px `text-muted` line labelled "0", drawn only when 0 is in the
  y range (flag bit 5); it is never added to the range (DS-18: at the defaults the range is about
  [38, 162]). Paths beyond the range are clipped at the edge (empirical data).
- **Grid**: `Lab06ChartModel.GridFor(K)` called directly (public, static and pure; no shared helper is
  extracted, as `Lab07ChartModel` calls `Lab02ChartModel.GridFor`), with `GridMaxPoints = 800` (K <=
  1 000, so every step up to K 799), packed as integer steps; grid time `t_i = k_i T / K`. A path's
  points are its sums B at the grid points up to the prefix, then the prefix, appended when it is no grid
  point (LAB02's rule).
- **Drawn paths**: the first `D = min(M, 200)` (DS-14); path 1 the highlight role, 2px, legend "Path 1";
  the others empirical at reduced alpha, 1px (DEC-51's colours).
- **GBM twins** (flag bit 2; DEC-218): every drawn path's twin from the same W, as a dashed line drawn
  under the Bachelier paths, path 1's twin last: path 1's twin 1.5px dashed in `highlight`; every other
  twin 1px dashed in `text-muted`, at full colour in the light theme and, in the dark theme, at the
  lowest alpha among 0.5, 0.55, 0.6 and 0.7 that the token test shows at 3:1 or more over the stage
  and over the band fill (DEC-184's rule), full alpha if none passes; no new colour token. Points that
  are not finite are skipped. SVG and canvas match.
- **Held axes** (DEC-218): while a continuous S0, sigma, nu or T drag is held the axes stay at the
  drag start and the paths, the band and the mean may run past them and are clipped at the plot edge;
  DS-18 and DS-19 apply to settled frames, the held state is DS-12's transition and ends in the release
  morph.
- **Theory**: the mean line `S0 + nu t` dashed theory; the band `+- 2 sigma_abs sqrt(t)` a theory fill
  with 1px edges, at the grid points.
- **Caption row**: "Showing 200 of {M} paths" when M > 200; "The GBM overlay needs S₀ > 0." under flag
  bit 3 (DEC-209); the DEC-54 caption under flag bit 6; several captions join with " · ".
- **SVG stand-in** (DEC-227; budget by tech-lead): every path, twin, band edge and band polygon point
  in whole viewBox units, projected in C# through `Lab08ChartModel`'s view helpers, clamped to +-1e5,
  rounded and written as `((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture)` (no "-0", no
  `matrix()`); the mean line keeps two decimals. Thinning by `Lab06ChartModel.SvgPointIndices` with
  `Lab08ChartModel.StandInMaxPoints(interactive, compact, gbm)`: 51 (`CompactSvgMaxPoints`) for the
  browser render and the card, 101 (`GbmSvgMaxPoints`) for the stage prerender with gbm, else 201
  (`SvgMaxPoints`); a twin uses its path's indices, the band the same cap; the card never draws twins.
  Gates: 512 KB stage at the defaults, 512 KB stage at `try-gbm-diverges`, 128 KB card at the hero
  query. If the card gate fails, the shared polyline attributes (fill, stroke-width, stroke-linejoin,
  stroke and opacity classes) move to the enclosing `<g>`; paths and points are not reduced.

### The distribution chart (DEC-219)

- Heading "Distribution of Sₜ"; x "Price S" over the paths chart's y range (`Lab08Axes`), so it reads
  as a cross-section of the paths at the current time; y "Density" from 0 to `1.1 x max(tallest bar,
  curve peak)` (DEC-73).
- 40 bars from `Prices` *(Q-028)*, binned on the current `PriceRange`, each packed with its own edges
  (x0, x1) and density `count / (M x binWidth)`, so bars stay right while the x axis is held; a bar
  wholly outside the held axis is packed with density 0 and its own edges, not drawn, its count joins
  the counters and the y maximum ignores it (D3); the part of a
  bar below 0 and the plot region below 0 tinted `negative` at low opacity; counters "◂ {Below} below" /
  "above {Above} ▸".
- The theory curve `PriceDensityAt(k, x)` dashed, `CurvePointCount = 241` points over the axis, for
  k >= 1; at k = 0 no curve (DEC-207).
- Caption "At t = {t} years, step {k} of {K}", k the snapshot's `Prefix`.

### The increments row (`incr` on, DEC-220)

- **Increments**: x "Shock Z" over [-4, 4], ticks -4..4; y "Density" by DEC-73; 40 bars from
  `IncrementCounts` (density `count / (k M x 0.2)`), counters from `IncrementsBelow`/`Above`; the
  standard normal density dashed theory, labelled "N(0, 1)"; at k = 0 no bars and the caption "No
  steps yet.".
- **Moments of W**: x "Time t (years)" over [0, XMax]; y "Mean (√yr) and variance (yr) of Wₜ" over
  `[-0.1 XMax, 1.1 XMax]`, fixed by the held horizon (DS-18's 80 %, DEC-73's headroom); the variance of W at the grid points up to the prefix as an empirical line against the theory line `t`
  (dashed), and the mean of W as a second empirical line (thinner, `text-muted`) against the theory
  line 0 (dashed); values outside the axis clipped; labels "Var(Wₜ)" and "t", "mean of Wₜ" and "0" at
  the right end without overlap. From `BrownianMeanAt`/`BrownianVarianceAt` *(Q-028)*; undefined points
  (k = 0, M = 1 for the variance) are gaps.

### The panel (DEC-221)

In definition order, with units (LAB08-3, FIN-02): "Initial price S₀" slider 0..200 step 1 page 10;
"Volatility σ (price/√yr)" 0.5..50 step 0.5 page 5; "Drift ν (price/yr)" -50..50 step 1 page 10;
"Horizon T (years)" 0.1..5 step 0.1 page 0.5; "Steps K" ladder 10, 20, 25, 40, 50, 75, 100, 125, 150,
200, 250, 300, 400, 500, 600, 750, 800, 1 000 (page 3 rungs); "Paths M" LAB06's ladder (1 .. 5 000);
two checkboxes "GBM overlay" (`gbm`) and "Show increments" (`incr`), as LAB02's band checkbox;
fields take any value in range; static range labels; `LabWorkWarning` under Paths M.

### Plain C# types in Quant.Web (unit-tested)

| Type | Shape |
|---|---|
| `Lab08ChartModel` | reuses its packed buffers, so `Pack` allocates nothing per frame once sized; `AxesFor(parameters)`, `From`/`Reusable`/`Copy`/`Update(snapshot, parameters, ILab08Computation, Lab08Axes, Seed seed, bool compact = false)`: the grid (`Lab06ChartModel.GridFor`) and the drawn paths' sums B and the moments (read and cached on a seed, M or K change or new grid points, whatever `incr`; the end slot keyed by Prefix), the header's model values and model T, band, mean, price bars and curve, increments and moments, flags, `NotComputed` (NoData), `Pack`/`Unpack` into v9 kind 8 |
| `Lab08Controls` | the control table (DEC-221) over `LabControlTable` |
| `Lab08Session`, `Lab08StageFrame` | per the contract above |
| `Lab08ReadoutRoll` | the readouts (DEC-207) with DEC-45 marks; `PhoneStrip` |
| `Lab08LinkNotices` | as `Lab07LinkNotices` |

### Behaviour rules

1. **Fill** (R2). `policy.Plan(..., itemsPerUnit: M)`, `FillPolicy` unchanged. Seed and size changes
   fill; a model drag over a complete run fills nothing and every frame is final; a model drag that
   starts while the run is still filling (after a seed or M change) is continuous and behind, so it
   gets provisional frames (`FillPolicy`'s provisional path); since a model retarget keeps Ready,
   `FillPolicy` stops filling such a move once `ready x M` reaches the preview cap and the run refills
   with the refill cap on release - intended, `FillPolicy` unchanged (D5c); playback, Step and the scrubber read
   stored steps. `steps` and `paths` drags, typed sizes and a seed change hold (DEC-46).
2. **Caps** (decided by tech-lead, LAB06's values): `PreviewItemsPerFrame = 10_000` (`FillPolicy`
   rejects a zero cap), `HoldItemsPerFrame = 40_000` (one step at M 5 000 fits), `RefillItemsPerFrame =
   HoldItemsPerFrame`; the profile task confirms or retunes them by measurement and records
   milliseconds per hold frame.
3. **Before live** (DEC-54): fill completely only when `K x M <= WorkWarningLevel`; above it both axes,
   the mean line and the band, no paths; the distribution chart's axes and curve at the shown step, no
   bars; increments axes and theory only; `LabText.AboveLevelCaption`; empirical readouts "—" with the
   reason, theory shown.
4. **Axes** (DEC-218..220): the x axes and the paths' y axis come from parameters only; the density y
   maxima follow the data (DEC-73). A model drag holds `AxesFor`'s ranges; on release
   a moved axis morphs; a K change cross-fades; an M change grows; under reduced motion every change
   jumps.
5. **Progress** (R4): a K change clamps the step to the new K (the base's `ClampTo`); `t` stays a step.
6. **Catalogue and shell** (DEC-222): `LabCatalogue.Built` gains LAB08 after LAB07 in
   `LabGroup.QuantitativeFinance`, hero query `v=1&s=3f9a01c2&paths=200` (the card draws only the
   first 200 paths, the band and the mean, and the first 200 paths are the same at any M, ENG-13, so it
   looks identical at a fifth of the work; LAB07's `&reps=1` precedent; default proposed by tech-lead);
   so `Groups` and the Labs menu show the group; `Featured` and the hero unchanged; About's *Next*
   becomes "more of quantitative finance, built on the papers that shaped the field: Sharpe's CAPM,
   Black–Scholes option pricing, Dupire's local volatility, and Carr–Madan option pricing with the fast
   Fourier transform." with "Bachelier and Brownian motion" now under *Available now*; `LabPreview` gains `case Lab08.Id`.
7. **Determinism**: browser readouts at three states equal desktop .NET within 1e-9 relative (Q-028:
   normals through `Normal.InverseCdf`, not bit-exact across platforms).
8. **Methodology** (DEC-34): the paragraphs in *Methodology copy*.

### LAB08 copy (DEC-223, DEC-224)

Verbatim in `Text/Lab08Text` and `Formulas.Lab08*`; typography as Q-022 (" - " as the prose dash; −,
×, ·, √, ≈, ±, σ, ν, ₀, ₜ); in plain strings Sₜ, Wₜ and S_T, as LAB06's Sₖ (DEC-223):

- **Title** "Bachelier and Brownian motion". **Description** "Watch prices follow Brownian motion as
  Bachelier modelled them in 1900: see the spread grow like the square root of time, prices fall below
  zero, and a geometric model part ways with the arithmetic one."
- **Header question** "What is Brownian motion, and what does a price model built on it look like?"
- **Paper** (`Lab08Text.Paper`, DEC-216): year 1900; note "In 1900 Louis Bachelier defended a thesis,
  supervised by Henri Poincaré, on prices at the Paris stock exchange. He modelled a price as the sum
  of many small, independent shocks, so that it follows what is now called Brownian motion - five years
  before Einstein used the same mathematics for the jitter of particles in a liquid. His model is
  arithmetic: prices move by amounts, not percentages, so they can fall below zero. Mathematicians such
  as Kolmogorov built on the thesis, but economists overlooked it for half a century, until Leonard
  Savage drew Paul Samuelson's attention to Bachelier's work in the 1950s."; citation
  `AboutText.References[0]`, unchanged; URL "https://doi.org/10.24033/asens.476" (resolves to Numdam
  ASENS_1900_3_17__21_0, the fallback URL; verified by product-owner).
- **What you see** "Each path is one simulated price. It starts at S₀ and, over K equal time steps up
  to the horizon T, adds a drift ν per year and a normal shock scaled by σ. The large chart draws up to
  200 paths - the first 200 when there are more - with path 1 highlighted, the dashed mean S₀ + νt and
  the shaded band of two standard deviations, ±2σ√t. Below, the distribution of all M prices at the
  current time against the normal density. With the GBM overlay on, each drawn path has a dashed
  geometric twin driven by the same shocks. With increments shown, a third row compares the shocks
  with the standard normal, and the mean and variance of the Brownian motion W with 0 and t."
- **Theory lead** "Brownian motion W starts at 0 and adds independent normal increments: over a time
  step Δt the change is normal with mean 0 and variance Δt. So Wₜ has mean 0 and variance t, and its
  spread grows like √t. Bachelier's price adds a drift and scales the shocks: Sₜ = S₀ + νt + σWₜ, a
  normal price with mean S₀ + νt and variance σ²t."
- **Formulas** (MathML): `W(t_k) = √(T/K)·(Z₁ + … + Z_k)`, `Z_i ~ N(0, 1)`; `S_t = S₀ + νt + σW_t`;
  `E[S_t] = S₀ + νt`; `Var(S_t) = σ²t`; band `E[S_t] ± 2σ√t`; `P(S_t < 0) = Φ(−(S₀ + νt)/(σ√t))`; GBM
  `S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)W_t)`.
- **Theory, negative prices** (LAB08-1) "The Bachelier model allows negative prices. Nothing stops a
  normal shock from carrying Sₜ below 0, and the model never floors a path at zero: when S₀ is small
  against σ√T, a visible share of the paths ends below zero, matching P(Sₜ < 0). Real share prices
  cannot go negative, which is one reason the geometric model replaced Bachelier's for stocks; some
  prices, such as interest rates and a few commodities, have gone negative, and the arithmetic model is
  still used for them."
- **Theory, scaling** "Time and spread are tied: four times the horizon gives twice the spread, since
  the standard deviation is σ√t. Changing T rescales the same paths rather than drawing new ones, and
  changing the number of steps K redraws the paths on a new time grid from the same shocks."
- **Theory, GBM** "The geometric twin uses the same shocks with the volatility σ/S₀ and drift ν/S₀, so
  both models start with the same drift and spread. Over a short horizon with small σ the two paths
  stay close; over a long horizon the geometric one stays above 0 and grows a long right tail, while
  the arithmetic one stays symmetric and can go negative."
- **Caveats**:
  1. "Readouts average over the M paths at one time. With M = 400 at the defaults the mean price
     wobbles around S₀ + νt by about σ√t/√M - about 1 at t = 1." (DEC-232)
  2. "At most 200 paths are drawn, to keep the chart readable; the readouts and the histograms count
     every path."
  3. "Changing S₀, σ, ν or T transforms the same random shocks; more paths add new ones at the end, and
     a new number of steps lays the same shocks on a new time grid."
  4. "The paths chart shows the band with a little room around it; the few paths that leave it are cut
     at the edge. The distribution covers where 99.8 % of prices are expected over the whole horizon,
     and prices beyond it are counted in ◂ below and above ▸, not dropped." (DEC-229)
  5. "The GBM overlay is drawn only for S₀ > 0: its volatility σ/S₀ is undefined at a zero price."
- **Presets** (DEC-223 labels; ids and values DEC-211): `standard` "Standard (S₀ = 100, σ = 20)", `drift-up` "Upward drift (ν
  = 20)", `drift-down` "Downward drift (ν = −20)", `near-zero` "Near zero (S₀ = 20)".
- **Try this** (DEC-212 order; title - text):
  - `try-one-path` "One path is not a distribution" - "A single price path over a year. Its variance
    readouts say 'Needs at least 2 paths.': one path shows a history, not a spread. Now drag Paths M up
    to 400: the paths fan out inside the band, and the readouts start to follow their theory."
  - `try-scaling` "Four times the time, twice the spread" - "400 paths over four years. The band ends at
    ±80 around S₀, twice the ±40 of one year. Drag T between 1 and 4: the same paths stretch and the
    band widens like √T."
  - `try-negative-prices` "Prices can go negative" - "S₀ = 20 with σ = 20 over five years. About a third
    of the paths end below 0, close to P(S_T < 0) ≈ 0.33. Bachelier's model has no floor at zero."
  - `try-gbm-agrees` "Short and calm: the models agree" - "With σ = 5 over three months each geometric
    twin almost covers its path: over a short horizon with small volatility the two models are nearly
    the same."
  - `try-gbm-diverges` "Long and wild: the models part" - "S₀ = 40 with σ = 20 over five years. About
    one path in five ends below 0 under Bachelier, P(S_T < 0) ≈ 0.19, while every geometric twin stays
    above 0 and the highest run off the top of the chart."
  - `try-increments` "The building blocks" - "The shocks Z behind every path, against the standard
    normal, and the mean and variance of W over time against 0 and t: Brownian motion is built from
    independent normal steps whose variance adds up to t."
- **Labels** as the panel; rejected-key labels as LAB07's.
- **Readouts** (name - tooltip), every theory value and the time at the snapshot's `Progress`, every
  empirical value at its `Prefix` (LAB02's rule):
  - "Time", t and T in one number format ("0.500 / 1.000 years"), with the second line "step 125 of
    250" - "Time elapsed and the horizon T."
  - "Mean price" - "The average of Sₜ over all M paths." against "E[Sₜ]" - "S₀ + νt."
  - "Variance of prices" (price²) - "The sample variance of Sₜ over all M paths, dividing by M − 1."
    against "Var(Sₜ)" - "σ²t."
  - "Mean of W" - "The average of the Brownian motion Wₜ over all M paths." against "E[Wₜ]" - "0."
  - "Variance of W" (years) - "The sample variance of Wₜ over all M paths." against "Var(Wₜ)" - "t."
  - "Share below 0" with the second line "{n} / {M} paths below 0" - "Share of the M paths whose price
    is below 0 now." against "P(Sₜ < 0)" - "Φ(−(S₀ + νt)/(σ√t)), 0 at t = 0."
- **Undefined** "Needs at least 1 step."; "Needs at least 2 paths." (`Lab08Text.ForUndefined`, as
  `Lab06Text`'s).
- **Work warning** "K × M = <total> steps". **Phone strip**: "Time" t / T; "Mean | theory"; "Below 0 |
  theory".
- **Live announcement** (final values): "{t} / {T} years. Mean price {m}, E[Sₜ] {e}. Variance of
  prices {v}, Var(Sₜ) {vt}. Share below 0 {s}, {n} / {M} paths, P(Sₜ < 0) {p}."
- **Summary** (`#lab08-summary`, A11Y-04): k >= 1 "{M} simulated price paths from S₀ = {s0}, {t} of
  {T} years in, with volatility σ = {sigma} and drift ν = {nu}; {drawn}with the mean S₀ + νt and a band of
  two standard deviations{gbm}. At t = {t} their mean is {mean} against {theory}, and {n} of {M} are
  below 0. Below, the distribution of their prices against the normal density{incr}."; {drawn} "the
  first 200 drawn, " only when M > 200; {gbm} ", each with its geometric twin" when flag bit 2;
  {incr} ", and the shocks and the moments of W" when `incr` is on. k = 0: "No time has passed: {M}
  price paths, all at S₀ = {s0}. The mean and the band are drawn over the horizon of {T} years."
  Above the level: "Too many steps to compute in advance: {M} paths of {K} steps are computed in your
  browser. Shown meanwhile: the mean and the band, and the normal density at t = {t}." Singular forms
  at M = 1 as Q-022's UX-1.
- **Accessible names** stage "Simulated price paths over time, with the mean and a band of two
  standard deviations"; distribution "Distribution of the prices at the current time against the normal
  density"; increments "Histogram of the shocks against the standard normal"; moments "Mean and
  variance of the Brownian motion over time against 0 and t"; canvas "Price paths, their distribution
  and their shocks".
- **Legend**: "Paths": "Path 1 (highlighted)", "Other paths", "GBM twins (dashed)" (when on), "Mean S₀ +
  νt (dashed)", "Band ± 2σ√t (shaded)"; "Distribution": "Paths at each price (filled bars)", "Normal
  density (dashed)", "Below 0 (tinted)"; "Increments": "Shocks (filled bars)", "N(0, 1) (dashed)",
  "Var(Wₜ) and mean of Wₜ (lines)", "t and 0 (dashed)".
- **Card**: in the existing group label "Quantitative Finance" (`CatalogueText`); question as the header question; "Prerequisites: first-year calculus and basic
  probability; the Random walks lab helps · About 10 min" (DEC-206).

Doc 05's LAB08 section gains the pointer line to this copy and has its preset labels, its first
readout row and its zero-line wording replaced per DEC-223, DEC-224 and DEC-218 (a task; SR-3).

### Methodology copy (DEC-225)

In `Text/MethodologyText`, constants from `Lab08.Id` and `Lab08.StreamName` *(Q-028)*:

- `StreamsLab08`, after `StreamsLab07`: "In Bachelier and Brownian motion each path is one stream:
  path j, numbered from 0, draws its shocks from the stream (\"lab08\", \"z\", j), so path 0 is path 1 on
  the chart, and its step i, numbered from 1, uses the ith normal of that stream. More steps continue
  every path's stream, and more paths add new streams at the end."
- `BrownianMotion`, after `MonteCarlo`: "Each shock is a standard normal Z = Φ⁻¹(U). A path keeps the
  running sum of its shocks, and the Brownian motion is that sum times √(T/K), so changing the horizon
  T rescales the same sums and changing the number of steps K lays the same shocks on a new time grid.
  The price is S₀ + νt + σWₜ, and its GBM twin S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)Wₜ). The mean and
  variance of W at each step are running statistics over all paths in path order (Welford). The price
  histogram covers the band of 99.8 % around the mean over the whole horizon, in 40 equal bins; the
  shocks are counted in 40 bins of 0.2 from −4 to 4. P(Sₜ < 0) is Φ of a closed form."

## Domain

No aggregate, persistence or migration. LabEngine changes only `Lab08.WorkWarningLevel`'s value (R1)
and, if N\* is below the defaults, Lab08's default M by product-owner (DEC-56; curated items are
already at or below 100 000, DEC-206); Q-028's `Snapshot_Defaults_MatchesPinnedV1GoldenValues` is
pinned at explicit (K 250, M 1 000) and is not re-pinned. Host tests build an above-level query from
`Lab08.WorkWarningLevel`, never from a literal.

## Acceptance

```
Kmg.Lumini.Quant.Web.UnitTests

StageLayoutTests
- Version_IsNine                                                    (renamed from Version_IsEight)
- Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices            (changed: covers kind 8)

Lab01ChartModelTests .. Lab07ChartModelTests
- (changed) the round-trip tests assert version 9

Lab08ControlsTests
- ControlSpec_EveryLab08Parameter_HasOne
- Sliders_HaveTheDecidedStepsPagesAndUnits                          (LAB08-3)
- Ladder_StepsHoldsDefaultAndCuratedValues                          (10, 250, 1 000)
- Ladder_PathsHoldsDefaultAndCuratedValues                          (1, 400, 1 000, 5 000)
- RangeLabels_AreStatic

Lab08SessionTests
- FromLink_OpensParsedState
- FromLink_InvalidKey_OpensDefaultWithNotice
- Open_AtOrBelowLevel_FillsSynchronously                            (DEC-54)
- Open_AboveLevel_DoesNotFillSynchronously                          (injected level)
- HasResult_FalseUntilFirstCompleteFrame
- ModelDrag_IsContinuousFillsNothingAndHoldsTheDragStartAxes        (R2, DEC-218)
- ModelDragEnd_IsAfterMoveAndAsksForMorphWhenAxisMoved
- HorizonChange_Morphs                                              (LAB08-4)
- StepsChange_CrossFadesAndClampsProgress                           (R4, LAB08-4)
- PathsChange_Grows
- GbmAndIncrementsToggle_RedrawWithoutTransition
- SeedChange_CrossFadesAndKeepsProgress                             (ENG-15)
- Reopen_ClearsHeldAxes
- StepsAndPathsDrag_Hold                                            (DEC-46)
- Playback_OneX_AddsTwelveAndAHalfStepsPerSecond
- Preset_SetsTheFourModelValuesKeepsSizesSeedAndProgress            (DEC-211)
- TryThis_End_SetsProgressToNewSteps                                (DEC-212)
- TypedValue_OutOfRange_IsRefusedKeepingLastValid
- WorkWarning_AboveLevel_IsShown
- CanonicalQuery_IsLabLinkFormatOfCurrentState
- ShareUrl_IsAbsoluteLab08Link
- ComputationError_SetsFailedAndKeepsLastSnapshot                   (ENG-04)
- ItemsPerUnit_IsPaths                                              (R2)
- Caps_AreTheDecidedValuesAndHoldOneStepOfMaxPaths                 (preview 10 000, hold and refill 40 000)
- ModelDrag_WhileFilling_GetsProvisionalFrames                     (and the fill stalls at the preview cap until release; D5c)

Lab08StageFrameTests
- Step_PassesPathsAsItemsPerUnit
- Step_ModelDrag_BuildsWithTheHeldAxesAndRereadsNoSums              (DEC-217; K <= 100)
- Step_ModelDragRelease_DrawsWithMorph
- Step_AboveLevel_FirstCompleteFrame_DrawsWithoutMorph              (DEC-54)

Lab08ChartModelTests
- PathsAxes_XIsHorizonYIsPriceRange                                  (DEC-218)
- ZeroLine_OnlyWhenZeroInRange
- Grid_IsLab06GridRuleOverTime
- Paths_DrawFirst200OfMAsSums                                        (DS-14, R3: B = W / sqrt(T/K))
- Paths_ModelChange_KeepsSumsAndChangesHeaderOnly                    (DEC-217)
- Paths_HorizonChange_KeepsSums                                      (DEC-217, LAB08-4)
- Paths_SeedOrStepsOrPathsChange_RereadsSums
- Paths_GridIsIntegerSteps
- Moments_PackedScaledBackToBAndNaNForUndefined
- Gbm_FlagOnlyWhenOnAndDefined                                       (R5)
- Gbm_UndefinedGbmVolatility_SetsCaptionFlag                         (DEC-209: s0 0, 1e-200, 1e-310)
- Svg_TransformsSumsAsTheModule                                      (one C# helper)
- Band_IsTwoSigmaRootTimeAtGridPoints
- Caption_MoreThan200Paths_SaysShowing200OfM
- Distribution_BarsAreDensitiesFromPricesWithOwnEdges                (R3)
- Distribution_BarWhollyOutsideHeldAxis_JoinsCounters                (packed with density 0; D3)
- Distribution_Caption_NamesTimeAndStep                              (SR-6)
- Distribution_CurveFromPriceDensityAndNoneAtStepZero                (DEC-207)
- Distribution_AxisIsPathsYRange
- Distribution_CountersFromBelowAndAbove
- Increments_OffWritesNoIncrementData
- Increments_BarsAreDensitiesOverKTimesM
- Moments_AreBrownianMeanAndVarianceAtGridUpToPrefix
- Moments_UndefinedPointsAreGaps
- Moments_YRangeIsMinusTenthToElevenTenthsOfHeldHorizon             (DEC-220)
- Moments_IncrementsToggledOn_PacksCachedMomentsWithoutRereading    (D1)
- Paths_ModelChange_OffGridPrefix_KeepsEndPoint                      (D4: K 1 000, M 1)
- Pack_GbmUndefined_HeaderSigmaGAndMuAreZeroAndGbmFlagOff
- Pack_GbmOffButDefined_HeaderCarriesSigmaGAndMu
- Caption_GbmUndefinedAndMoreThan200_JoinWithMiddleDot               (SR-6)
- Increments_AtStepZero_NoBarsAndNoStepsCaption                      (SR-6)
- StandInMaxPoints_Are51CompactOrInteractive101Gbm201Otherwise       (DEC-227)
- NotComputed_HasNoPathsBarsOrCounters                               (NoData)
- Pack_RoundTripsThroughLayoutV9KindBrownian
- Pack_FlagsCarryEveryBit                                            (bits 0-6, HasCaption included)
- Pack_LastIndexIsTwentyThree
- Compact_DrawsPathsBandAndMeanOnly
- Pack_ReusedBuffers_AllocateNothingPerFrame

Lab08ReadoutRollTests
- Readouts_ArePriceAndBrownianMomentsAndShareAgainstTheory          (DEC-207)
- Readouts_AtZeroSteps_UndefinedNeedingOneStep
- Readouts_OnePath_VariancesNeedTwoPaths
- Readouts_TimeShowsYearsAndStep
- Readouts_ShareSecondLineCountsPathsBelowZero
- Readouts_AboveLevelPrerender_DashWithReasonTheoryShown
- PhoneStrip_IsTimeMeanShare

Lab08LinkNoticesTests
- RejectedKeys_NameTheirLabels

Lab08TextTests
- Undefined_NeedsOneStepAndTwoPaths_AreVerbatim
- Units_OnVolatilityAndDriftLabels                                   (LAB08-3, FIN-02)
- Explanation_StatesNegativePricesAllowed                            (LAB08-1)
- TryThisAndPresets_PromiseNoExactOutcome
- Summary_StepZeroGbmAndIncrementVariants
- Summary_AboveLevel_NamesSizesAndComputedInBrowser
- Announcement_NamesEveryPairWithItsTheory
- Paper_IsYearNoteCitationAndUrl

MethodologyTextTests
- Lab08_StreamsAndBrownianMotion_AreVerbatim

ChartTitleWidthsTests                                                  (SR-1)
- (changed) the y-title lists carry the LAB08 titles, the moments title in the small-plot 320 px three-line fit

LabCatalogueTests
- Built_HasLab01ToLab08InOrder
- Lab08_IsQuantitativeFinanceWithPrerequisitesMinutesAndQuestion
- Groups_ListsQuantitativeFinanceAfterProbability
- Featured_IsStillLab01ToLab03                                       (existing)
- Groups_OnlyThoseWithBuiltLabs_InEnumOrder                          (changed: both groups; SR-2)
- (changed) `Built_HasLab01ToLab07InOrder` becomes `Built_HasLab01ToLab08InOrder`; `BuiltIds`/`DefinitionOf` gain LAB08

Kmg.Lumini.Quant.LabEngine.UnitTests

LabDefinitionTests
- Lab08_WorkWarningLevel_IsNStarValue                                (R1)
- (changed, SR-2) Q-028's `Defaults_Lab08_AreTheTableDefaults` (`WorkWarningLevel.ShouldBe(250_000)`)
  and `Lab08_NoCuratedItem_IsAboveOneHundredThousand` (defaults K x M == level) assert the measured N\*
  and "defaults <= level", retuned with N\*

Kmg.Lumini.Quant.Bff.IntegrationTests

QuantBffHostTests (Lab08)
- Get_Lab08_RendersTitlePaperExplanationAndFormulasOnTheServer
- Get_Lab08_PaperLinkLeavesTheSiteWithoutScript                     (no target="_blank", no script; DOI URL)
- Get_Lab08_PaperHeaderFollowsShareInTheIsland
- Get_Lab08_Defaults_PathsSvgIsAtMost512KB                          (DEC-227; points per polyline <= 201)
- Get_Lab08_GbmDiverges_PathsSvgIsAtMost512KB                       (DEC-227; points per polyline <= 101)
- Get_Labs_Lab08CardPreview_SvgIsAtMost128KB                        (DEC-227)
- Get_Lab08_PaperRootCarriesGridAreaPaper                           (SR-6)
- Get_Lab08_PrerendersTheIslandAsWebAssemblyComponent
- Get_Lab08_PrerendersControlsDisabled
- Get_Lab08_WithQuery_PrerendersThatState
- Get_Lab08_InvalidQuery_PrerendersTheNotice
- Get_Lab08_HasNoscriptNotice
- Get_Lab08_PrerendersPathsAndDistribution
- Get_Lab08_IncrementsOn_PrerendersIncrementsAndMoments
- Get_Lab08_GbmOnAtZeroInitialPrice_PrerendersCaption               (DEC-209)
- Get_Lab08_PrerendersAtMost200PathsWithCaption
- Get_Lab08_DefaultQuery_HasNoWorkWarning
- Get_Lab08_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts
- Get_Lab08_CarriesNonceNoindexAndNoSetCookie
- Get_Labs_ListsQuantitativeFinanceGroupWithLab08Card
- Get_Labs_Lab08CardPreview_PrerendersCompletedPathsSvg              (hero query paths=200)
- Get_AnyPage_LabsMenuListsLab08UnderQuantitativeFinance
- Get_About_ListsEveryBuiltLabUnderNowInLabOrder                     (changed: eight; Next is DEC-222's sentence)
- Get_Home_FeaturesThreeLabsWithoutLab08AndHeroStaysLab01
- Get_Methodology_HasLab08StreamsAndBrownianMotion
- Get_OtherLabPages_HaveNoPaperHeader
- Get_Labs_HidesEmptyGroupsAndLinksTheRoadmap                       (changed: Quantitative Finance now shown; SR-2)
- Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs              (changed: the menu ends at LAB08 under Quantitative Finance; SR-2)
```

**Test sizes** (08): defaults or small sizes (`K <= 100`, `M <= 50`) except the DS-14 tests at M 250
with K <= 20.

**Manual verification**, recorded in this spec by the review round:

1. **Browsers** - Chromium, enforced CSP: no console error; paths, band, mean, zero line when in range;
   the GBM twins and the S0 = 0 caption; the increments row on and off; the small pair side by side and
   stacked at 320, 375, 767, 768, 1200 and 1440 px; model drags over held axes and the release morph,
   the K cross-fade; presets, Try this, playback, Share; both themes, reduced motion; the paper header
   and its link; the card, About, the menu with the new group; DEC-21's first look at seed `3f9a01c2`.
2. **Determinism** - browser readouts at the defaults, `try-negative-prices` and (K 1 000, M 5 000)
   against desktop .NET: within 1e-9 relative.
3. **Performance** (R1) - `measure.mjs` gains `PAGE08`, `l8done(K, M)` = `steps=K&paths=M&t=K` and
   `l8-` cases; uninstrumented Release, Production, x6, median of 3:

   | Case | Setup | Gate |
   |---|---|---|
   | `l8-drag-sigma-default` | `l8done(250, 1000)` | p95 <= 33 ms; a miss is DEC-68's residual (accepted, DEC-180); the canvas draw share of a frame recorded |
   | `l8-drag-horizon-default` | `l8done(250, 1000)` | p95 <= 33 ms; as above |
   | `l8-drag-sigma-gbm-default` | the same with `gbm=on` | reported (draw share recorded) |
   | `l6-drag-p-default` | LAB06 defaults, same session | reported as the reference |
   | `l8-playback-64x-default` | `l8done(250, 1000)` at t = 0, 64x | reported |
   | `l8-seed-default` | `kind: 'hold'` | final draw <= 500 ms (ENG-61) |
   | `l8-step-max` | K 1 000, M 5 000, t 500 | reported against 100 ms (ENG-62) |
   | `l8-reopen-default` | default to default with `s=7` (as `l4-reopen-default`) | <= 1 100 ms to final draw, <= 950 ms longest task |
   | `l8-memory-max` | K 1 000, M 5 000, t = K | heap < 256 MB (ENG-65) |

   N\* (R1; decided by tech-lead): each probe runs three cases at t = K, read from the last input,
   median of 3, passing at <= 500 ms to the final draw, the worst case deciding: a `paths` flick 1 -> M,
   a seed change, and a `paths` shrink M -> M/2 (it re-folds). Probe 250 000 (K 250, M 1 000); on a
   pass probe 500 000 (K 500, M 1 000), on a fail 100 000 (K 250, M 400) - at most two probes, all
   rungs of the ladders. `Lab08.WorkWarningLevel` = the largest passing size, 100 000 if both fail
   (DEC-53's floor, a finding); below 250 000 product-owner lowers the default M (DEC-56).

## Architecture docs at merge

- `05-BFF-Topology.md`: the LAB08 page and island, layout v9 kind 8, the module computing S and the GBM
  twin from packed sums B (DEC-217), the paper header (the island's second root) and its grid area, the Quantitative Finance group.
- `01-Solution-Structure.md`: `Labs/Lab08BachelierAndBrownianMotion/` in Quant.Web; `LabPaper`.
- `08-Testing-Strategy.md`: the LAB08 host and perf cases, N\*.
- Doc 05: the pointer line, the preset labels, the first readout row and the zero-line wording (SR-3),
  and the measured N\*.

## Plan

Quant.Web inside out, as Q-022: the stage layout and the plain types first, then the session and the
chart model, then the island, the page and the shell. No `*.Sdk`, no endpoint, no migration, no
deployment order.

- **Start gate (main agent, before wave 1; not an implementer task).** After Q-028 merges, rebase this
  branch onto `main` (07-decisions.md: keep both sides' rows in number order, DEC-206..212 before
  DEC-216..227; `Lumini.slnx`: keep both spec entries); re-check every member marked *(Q-028)* and every
  type named here against `main` (`Lab08Run.Brownian`, `BrownianMeanAt`, `BrownianVarianceAt`,
  `Unfilled`, `Lab08Snapshot.Prices`, `IncrementCounts`, `Lab08Theory.PriceRange`, `PriceDensityAt`,
  `GbmVolatility`, `GbmDrift`, `Lab08.WorkWarningLevel`) and that layout version 9 and kind 8 are free;
  record any drift and the gate's result in a spec commit before wave 1.
- **One-way door**: the public path `/labs/bachelier-and-brownian-motion` (task 5).
- **Review round, not a task**: the N\* probes, the drag gates and the profile (`measure.mjs` cases from
  task 7), then the retune - `Lab08.WorkWarningLevel` = N\*, the caps if measured otherwise, and per
  DEC-56 the default M by product-owner - land as a review-round fix group carrying
  `Lab08_WorkWarningLevel_IsNStarValue` and Q-028's two changed level assertions (SR-2), with the
  measured values recorded in the spec and `Lab08.cs`'s comment.
- **Shared files.** `lab-stage.js` and `StageLayout.cs` change in task 1 only; `Formulas.cs`,
  `ChartTitleWidths.cs`, `CatalogueText.cs`, `MethodologyText.cs` in task 2 only; `Styles/app.css` in
  task 5 only; `QuantBffHostTests` partials: task 5 adds `QuantBffHostTests.Lab08.cs`, task 6 changes
  `.HomeLabs`, `.Shell` and `.MethodologyAbout`; `test/Quant/perf/measure.mjs`, `ui-check/check.mjs` and
  doc 05 in task 7 only. Tasks 5 and 6 run in parallel and touch disjoint files; task 5 lands first, so
  the catalogue never links to a missing page.
- **Test sizes**: *Acceptance*'s rule; a task runs `Kmg.Lumini.Quant.Web.UnitTests` and, when it
  touches the BFF, `Kmg.Lumini.Quant.Bff.IntegrationTests` while working, and the solution build and
  tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2, 7 - Wave 2: 3, 4 - Wave 3: 5, 6.

- [x] 1. Layout v9 and `KindBrownian = 8`: `StageLayout` (version, kind, indices, `BrownianGeometryHeaderLength`, `BrownianCurvePointCount`) and `lab-stage.js` in one commit - its tables, `measure()`'s kind-8 branch, the kind-8 frame drawing (paths from packed B with the header transform, twins under flag bit 2, band, mean, zero line, distribution bars and curve with the below-0 tint, increments and moments, caption row, compact mode), `sameShape` and `betweenBrownian`; the version literals in the LAB01-LAB07 chart-model tests move to 9. Tests: `Version_IsNine`, `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices`, the changed Lab01-Lab07ChartModelTests round trips. - Depends on: none
- [x] 2. Text and plain types: `Lab08Text` (all *LAB08 copy*, the y-title constants, `Paper`, `ForUndefined`, `ParameterSymbol`), `Formulas.Lab08*`, `CatalogueText.Lab08*`, `MethodologyText.StreamsLab08`/`BrownianMotion`, `ChartTitleWidths` entries, `LabPaperEntry`, `Lab08Controls`, `Lab08LinkNotices`, `ILab08Computation`, `Lab08RunComputation`, `Lab08Result`. Tests: every `Lab08ControlsTests`, `Lab08LinkNoticesTests` and `Lab08TextTests` name, `Lab08_StreamsAndBrownianMotion_AreVerbatim`, the changed `ChartTitleWidthsTests`. - Depends on: none
- [x] 3. `Lab08Session` (hooks, caps, held axes, transitions, fill rule 1, the level seam) and `Lab08ReadoutRoll` (readouts, undefined reasons, phone strip). Tests: every `Lab08SessionTests` and `Lab08ReadoutRollTests` name. - Depends on: 2
- [x] 4. `Lab08ChartModel` (axes, grid via `Lab06ChartModel.GridFor`, cached sums, moments and end slot, header, band, mean, price bars and curve, increments, flags, `NotComputed`, `Pack`/`Unpack` into v9 kind 8, `StandInMaxPoints`) with `Lab08StageSvg.razor` and `Lab08StageLegend.razor` (the DEC-227 stand-in). Tests: every `Lab08ChartModelTests` name. - Depends on: 1, 2
- [x] 5. The island and the page: `Lab08StageFrame`, `Lab08Lab` with `Lab08Panel`, `Lab08Stage`, `Lab08Readouts`, `Lab08TheoryBlock`, `Lab08WhatYouSee`; `Labs/LabPaper.razor`; the `paper` grid area in `Styles/app.css`; Quant.Bff `BachelierAndBrownianMotion.razor`. Tests: every `Lab08StageFrameTests` name; `Get_Lab08_RendersTitlePaperExplanationAndFormulasOnTheServer`, `Get_Lab08_PaperLinkLeavesTheSiteWithoutScript`, `Get_Lab08_PaperHeaderFollowsShareInTheIsland`, `Get_Lab08_Defaults_PathsSvgIsAtMost512KB`, `Get_Lab08_GbmDiverges_PathsSvgIsAtMost512KB`, `Get_Lab08_PaperRootCarriesGridAreaPaper`, `Get_Lab08_PrerendersTheIslandAsWebAssemblyComponent`, `Get_Lab08_PrerendersControlsDisabled`, `Get_Lab08_WithQuery_PrerendersThatState`, `Get_Lab08_InvalidQuery_PrerendersTheNotice`, `Get_Lab08_HasNoscriptNotice`, `Get_Lab08_PrerendersPathsAndDistribution`, `Get_Lab08_IncrementsOn_PrerendersIncrementsAndMoments`, `Get_Lab08_GbmOnAtZeroInitialPrice_PrerendersCaption`, `Get_Lab08_PrerendersAtMost200PathsWithCaption`, `Get_Lab08_DefaultQuery_HasNoWorkWarning`, `Get_Lab08_AboveWarningLevel_PrerendersNoDataWithCaptionAndTheoryReadouts`, `Get_Lab08_CarriesNonceNoindexAndNoSetCookie`, `Get_OtherLabPages_HaveNoPaperHeader`. **One-way door: the public path.** - Depends on: 3, 4
- [x] 6. Catalogue and shell: `LabCatalogue.Built` gains LAB08 in `QuantitativeFinance` with hero query `v=1&s=3f9a01c2&paths=200`; `Lab08Preview` and `LabPreview`'s case; the Labs menu group; About (*Available now*, *Next*); Quant.Bff `Methodology.razor`. Tests: every `LabCatalogueTests` name (changed ones included), `Get_Labs_ListsQuantitativeFinanceGroupWithLab08Card`, `Get_Labs_Lab08CardPreview_PrerendersCompletedPathsSvg`, `Get_Labs_Lab08CardPreview_SvgIsAtMost128KB`, `Get_AnyPage_LabsMenuListsLab08UnderQuantitativeFinance`, `Get_About_ListsEveryBuiltLabUnderNowInLabOrder`, `Get_Home_FeaturesThreeLabsWithoutLab08AndHeroStaysLab01`, `Get_Methodology_HasLab08StreamsAndBrownianMotion`, `Get_Labs_HidesEmptyGroupsAndLinksTheRoadmap`, `Get_Page_TopBarHasAllLabsMethodologyAndCatalogueLabs`. - Depends on: 3, 4
- [x] 7. Tooling and product spec: `measure.mjs` gains `PAGE08`, `l8done(K, M)` and every `l8-` case of *Acceptance*'s table plus the N\* probe cases, and its README rows; `ui-check/check.mjs` `PAGES` gains lab08; doc 05's LAB08 section gains the pointer line and has its preset labels, first readout row and zero-line wording replaced per DEC-223, DEC-224, DEC-218. No unit tests (tooling and documentation). Mechanical: yes. - Depends on: none

## Review

Round 1, 2026-10-20, range `40f69983..b782391e`: `code-reviewer`, `security-reviewer` (BFF page and
browser JavaScript changed), `ui-reviewer`, `ux-reviewer`, app under Aspire at `http://localhost:5098`.
Security PASS, no findings.

| ID | Reviewer | Severity | Place | Problem | Disposition |
|---|---|---|---|---|---|
| CR-1 | code | minor | `ChartTitleWidthsTests.cs:154` | distribution y title checked at 0.5 height per width; the chart is 800 x 200 (0.25) | fixed, `review round 1, CR-1 UI-1` (9cc8a455) |
| UI-1 | ui | major | `Formulas.cs:544` | `Lab08Gbm` 414.5 px wide overflows the 380 px Theory column at 1200 px (DEC-196) | fixed, two lines via `BlockTwoLines` (9cc8a455) |
| UI-2 | ui | major | `Lab08ChartModel`, `lab-stage.js` | LAB08 axes lack DS-20's end labels; density axes drop their 0 tick | fixed, `WithEnds`/`endLabels` on every LAB08 value axis (cdd40b3d) |
| UI-3 | ui | major | paths y axis | the ±2σ band spans ~65 % of the 99.8 % envelope, under DS-18's 80 % | decided by product-owner (DEC-229; mechanism tech-lead): paths axis the 2.5σ envelope, the distribution keeps DEC-210's range, header 14 entries; fixed (cdd40b3d) |
| UI-4 | ui | minor | `lab-stage.js`, `Lab08StageSvg` | label backings of counters and "N(0, 1)" cover data on short plots | fixed, N(0, 1) in the top-right corner, no backing under 4 caption lines (cdd40b3d) |
| UX-1 | ux | major | `LabPaper.razor` | below 1200 px the paper note pushes the stage below the dock (doc 02 2.3) | decided by product-owner (DEC-230; mechanism tech-lead): a closed `<details>` below 1200 px, two views per breakpoint; fixed (883c03d9) |
| UX-2 | ux | minor | summary, GBM checkbox | at S0 = 0 the GBM reason exists only on the canvas | decided by product-owner (DEC-231): in the summary and as the checkbox's description; fixed (883c03d9) |

**Performance** (Open questions item 20): the first measurement at x6 missed; tech-lead and
product-owner decided N\* = 100 000, default M 400 (DEC-232), `HoldItemsPerFrame` 50 000 and the
warm-model reopen hand-over; fixed in de661168.

**Results.** First measurement (Release publish, x6, 3 repeats, medians, idle rAF 31.3 ms): N\*
probes 250 000 - paths flick 1 055, seed 880, shrink 390 ms; 100 000 - flick 567, seed 644, shrink
504 ms (gate 500); drags `l8-drag-sigma-default` 151 and `l8-drag-horizon-default` 167 ms p95 (same
session `l6-drag-p-default` 99); `l8-step-max` 118 ms; `l8-playback-64x-default` 121 ms;
`l8-reopen-default` 1 551 ms, longest task 1 377 ms (control `l4-reopen-default` 904 / 757). **The
re-measurement after the levers was not run**, by the user's instruction of 2026-10-20 ("commit and
approve the PR without these measurements; optimisation later"): the levers' effect is unmeasured,
ENG-61 at DEC-53's floor of 100 000 is unverified, and every LAB08 x6 miss is a named residual tracked
by the "LAB08's x6 misses and performance optimisation" backlog marker in
`docs/Architecture/05-BFF-Topology.md`.

Round 2 (`ui`, `ux`, narrow, range `b782391e..de661168`): ux PASS (UX-1 and UX-2 closed); ui closed
UI-1, UI-3 and UI-4 and found **UI-5** (major, trivial): the paths and moments time axes lacked the DS-20
end label at a non-round T (UI-2 had left them plain) - fixed in `fix(web): review round 2, UI-5`,
verified from its diff and `TimeAxes_NonRoundHorizon_LabelTheEnd`; there is no third round.

## Open questions

Answered (advisor answers of 2026-10-20, applied):

**Product-owner**

1. **Paper header** - decided by product-owner (DEC-216): a shared static `LabPaper`, year, note at
   reading measure, "Paper: {citation} (in French)" as a plain outbound link; doc 05 asks it of every
   finance lab, and a static render shows without script. Placement amended by tech-lead (item 12).
2. **Paper URL and note** - decided by product-owner (DEC-216): the DOI
   https://doi.org/10.24033/asens.476 (verified; Numdam is the fallback); the note corrected (Poincaré
   supervised; Kolmogorov knew the work; Savage drew Samuelson's attention to Bachelier's work in the
   1950s).
3. **Zero line** - decided by product-owner (DEC-218): only when 0 is in `PriceRange`, never widening
   it; widening breaks DS-18 at S0 200.
4. **FIN-03 badge** - decided by product-owner (DEC-226): none; LAB08 has one measure, and doc 02 sets
   the tokens with LAB10.
5. **Held axes** - decided by product-owner (DEC-218): hold and morph on release (DEC-87, DEC-141);
   mid-drag clipping is DS-12's transition, DS-18/19 apply to settled frames; a live-following axis would
   hide the Brownian-scaling lesson.
6. **Increments row** - decided by product-owner (DEC-220): one moments chart beside the Z histogram, y
   [-0.1T, 1.1T] and the label "Mean (√yr) and variance (yr) of Wₜ".
7. **GBM twins** - default proposed by product-owner (DEC-218): no `theory-alt` token exists; path 1's
   twin `highlight`, the others `text-muted` at DEC-184's alpha rule, dashed, under the paths; no new hue
   (DEC-41).
8. **Copy** - decided by product-owner (DEC-222, DEC-223, DEC-224): approved with ten corrections
   (subscripts, What you see, negative-price sentence, caveats 4 and 5, `try-gbm-diverges`, readout
   theory names, time format, summary opening, About *Next*, group label); the Try-this numbers checked.

**Tech-lead**

9. **Pack B, transform in the module** - decided by tech-lead (DEC-217): pack the unscaled sums B, the
   model T in the header and integer grid steps, so a T drag repacks no point either (packing W does
   not survive a T drag); LAB06's per-frame re-read measured 98 ms p95 at x6.
10. **Layout v9 kind 8** - decided by tech-lead: the drafted table used index [24], beyond
    `LayoutLength` 24; replaced, with HasCaption as flag bit 6, bars with their own edges, the held axis
    horizon separate from the model T; `Lab06ChartModel.GridFor` reused directly.
11. **Caps and N\*** - decided by tech-lead: `PreviewItemsPerFrame` 10 000 is required (`FillPolicy`
    rejects 0), hold and refill 40 000; two probes, three cases each; the `l8-drag-*` gates with
    `l6-drag-p-default` as the same-session reference.
12. **Paper grid area** - decided by tech-lead: the desktop row `"paper paper ."` under the title row;
    `LabPaper` is the island's second root, after Share (a page element would break the title row below
    1200 px). DEC-216's placement amended accordingly.
13. **Tech-lead defects, applied**: no `LabPaperTests` (no bUnit; the host tests cover it); About's link
    has no `rel` or `target`, so neither has the paper link; `Symbol` added to the hooks; flag bit 3
    keyed to `Theory.GbmVolatility`; `ILab08Computation` cut to the three accessors read; rule 4
    narrowed; the card's hero query `paths=200` (default proposed by tech-lead); the gbm-on SVG size
    reported; the version-9 literal tests listed for the start gate.
14. **Moments y range** - the product-owner's [-0.1 XMax, 1.1 XMax] over the held horizon, not the
    tech-lead's [-0.25, 1.25]: DS-18's 80 % rule decides (0 and t span T: 67 % of the wider axis, 83 % of
    this one). Main agent.

15. **SVG stand-in and header [7]/[8]** (spec review questions) - decided by tech-lead: whole viewBox
    units, thinning 201 / 101 with gbm / 51, three gates (DEC-227, default proposed); sigma_g and mu
    packed whenever defined, 0 when undefined, twins only under the target's flag bit 2 (decided).
16. **Spec review, 2026-10-20 (spec-reviewer, tech-lead), applied.**
    - D1 moments cached with B whatever `incr`; test added. Fixed.
    - D2 / SR-4 paper row after the noscript row; DEC-216 and the WCAG claim corrected. Fixed.
    - D3 fixed 40 price bars, an outside bar density 0 into the counters. Fixed.
    - D4 the end slot cached keyed by Prefix; tests added. Fixed.
    - D5a Q-028 R1/R3 amended in Q-028 (711e62a1); named in the preamble. Fixed.
    - D5b flag bit 3 wording and test renamed. Fixed.
    - D5c the FillPolicy stall stated in rule 1 and asserted. Fixed.
    - D5d `MessageFor` throws on `ConstraintViolated` too. Fixed.
    - D5e the Q-028 golden at explicit sizes, stated in Domain. Fixed.
    - D5f / review question 1: the gbm-on stand-in gated (DEC-227). Fixed.
    - D5g rule 7 wording; D5h perf setups filled; D5i the seed's cross-fade from the base. Fixed.
    - SR-1 y-title constants, `ChartTitleWidths` entries, ui-check page. Fixed.
    - SR-2 changed existing tests listed. Fixed.
    - SR-3 preset labels credited to DEC-223; doc 05 task widened. Fixed.
    - SR-5 `Methodology.razor` named. Fixed.
    - SR-6 four tests added; Pack's no-allocation rule stated. Fixed.
    - Review question 2: header [7]/[8] rule and two tests. Fixed.

17. **Start gate, 2026-10-20 (main agent).** Run against the head of `spec/Q-028-lab08-model`
    (`4a29a348`, the content PR 156 merges) so wave 1 can start while PR 156's checks run; the
    branch is rebased onto `main` again once PR 156 merges, before wave 2. Rebase: `07-decisions.md`
    rows kept in number order (DEC-206..212 before DEC-216..227), no other conflict. Every member
    marked *(Q-028)* and every Q-028 type named here exists with the stated shape (`Lab08Run.Brownian`,
    `BrownianMeanAt`, `BrownianVarianceAt`, `TryGbmPrice`, `Unfilled`, `Lab08Snapshot.Prices`,
    `IncrementCounts`, `IncrementsBelow`/`Above`, `Lab08Theory.PriceRange`, `PriceDensityAt`,
    `GbmVolatility`, `GbmDrift`, `Lab08.WorkWarningLevel` = 250 000). Layout version 9 and kind 8 are
    free (`StageLayout.Version` 8, `KindMonteCarlo` 7). No drift.

18. **Wave 1 findings, 2026-10-20 (main agent; headings by product-owner).**
    - Headings of the Increments row: "Shocks Z" (its only caption DEC-220's "No steps yet." at
      k = 0) and "Moments of Wₜ" (no caption), as `Lab08Text.IncrementsHeading` and
      `Lab08Text.MomentsHeading` beside `DistributionHeading` - decided by product-owner (DEC-228).
      Added in task 4 (the SVG renders them) and emitted as data attributes in task 5.
    - Dark-theme alpha of the non-highlighted GBM twins (DEC-218's DEC-184 rule): computed against
      the current tokens, `text-muted` at 0.6 fails over the band (2.72:1) and 0.7 passes (3.65 over
      the surface, 3.20 over the band). A new token `--quant-twins-alpha`: 1 in light, 0.7 in dark, in
      `app.css` (task 5, with a `TokenContrastTests` case); the module (task 1) reads it, falling back
      to 1; the SVG (task 4) uses the same token.
    - Drawing constants fixed by task 1 in `lab-stage.js`, which the SVG stand-in (task 4) mirrors:
      distribution plot height 200 viewBox units; below-0 tints at alpha 0.08 (plot region) and 0.3
      (the part of a bar below 0), `negative` role; twins dashed `[6, 4]`; zero line 1.5px labelled
      "0" at its right end; mean-of-W line 1px; t in the distribution caption with three decimals
      (`Lab08Text.Years`); the "N(0, 1)" label above the curve's peak.
    - The `data-*` attributes the canvas reads (the list above `measureBrownian` in `lab-stage.js`)
      are emitted by `Lab08Stage.razor` exactly (task 5).
    - `Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices` gains kind 8's rows (complete,
      updating, provisional, NotComputed) in task 4, which builds `Lab08ChartModel`.

19. **Review round 1 decisions, 2026-10-20.** UI-3: the paths y axis is its own 2.5σ envelope, the
    distribution keeps DEC-210's range (DEC-229, product-owner; mechanism tech-lead: the range in
    `Lab08ChartModel.AxesFor` with `RangeSigmas = 2.5`, `Lab08Axes(Horizon, PriceMin, PriceMax,
    DistributionMin, DistributionMax)` all held together, geometry header 14 entries with
    `BrownianDistributionXMinIndex = 12`/`XMaxIndex = 13`, layout version stays 9; tests
    `PathsAxes_XIsHorizonYIsTwoAndAHalfSigmaEnvelope`, `PathsAxes_BandEnvelopeCoversAtLeast80PercentOfYRange`,
    `Distribution_AxisIsEnginePriceRangeAndHeldIndependently`, `PriceCurve_SpansDistributionRange`).
    UX-1: the paper note collapses below 1200 px (DEC-230, product-owner; mechanism tech-lead: two
    views, `display: none` per breakpoint; tests `Get_Lab08_PaperCompactViewIsClosedDetailsWithYearSummary`,
    `Get_Lab08_PaperWideViewHasYearNoteAndLinkWithoutDisclosure`, `Get_Lab08_PaperNoteAppearsOncePerView`,
    `PaperViewsTests.AppCss_HidesCompactFromAndWideBelow1200`; manual check at 1199/1200 px). UX-2: the
    S0 = 0 reason in the summary and under the GBM checkbox (DEC-231, product-owner). Caveat 4 becomes
    "The paths chart shows the band with a little room around it; the few paths that leave it are cut
    at the edge. The distribution covers where 99.8 % of prices are expected over the whole horizon,
    and prices beyond it are counted in ◂ below and above ▸, not dropped." (product-owner).

20. **Performance, first measurement, 2026-10-20 (Release publish, x6, 3 repeats, medians; idle rAF
    31.3 ms this session, so readings are against same-session controls).** N\* probes failed at
    250 000 (paths flick 1055, seed 880, shrink 390 ms) and at 100 000 (flick 567, seed 644, shrink
    504 ms); drags sigma 151 / horizon 167 ms p95 (l6-drag-p-default 99); step-max 118; 64x 121;
    reopen 1551 / longest task 1377 ms (control l4-reopen-default 904 / 757). Decided by tech-lead:
    N\* = 100 000 and default M 400 (DEC-232, product-owner); the LAB07 warm-model hand-over on
    reopen (Q-024 task 12) with `Lab08StageFrame(session, model, compact)`; `HoldItemsPerFrame`
    50 000 (refill equal, preview 10 000; revert to 40 000 if the re-measure shows no gain); the
    horizon release cost is DEC-218's morph, not a refill. Re-measure at 100 000 only with
    same-session controls (`l6-ns-paths-100k`, `l4-reopen-default`); the seed case is read on the warm
    clicks 2-3, click 1 is DEC-180's cold-first-click residual. Named x6 residuals under DEC-180: the
    drags (DEC-68), the cold first click, 64x playback, `l8-step-max`, hold frames, everything above
    N\*. If a 100 000 case still misses 500 ms after the levers and control scaling, it goes to the
    owner (tech-lead's conditional ESCALATE). Caveat 1 becomes "Readouts average over the M paths at
    one time. With M = 400 at the defaults the mean price wobbles around S₀ + νt by about σ√t/√M -
    about 1 at t = 1." (product-owner); caveat 4 in *LAB08 copy* is item 19's wording, as in the code.

Open: none.
