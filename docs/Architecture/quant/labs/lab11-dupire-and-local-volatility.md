# LAB11 - Dupire and local volatility

What is implemented for LAB11, at `/labs/dupire-and-local-volatility`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md). The engine is spec Q-037 ([archived](../../../Specs/archive/quant/Q-037-lab11-model.md)), the page spec Q-038 ([archived](../../../Specs/archive/quant/Q-038-lab11-page.md), copy in its [copy file](../../../Specs/archive/quant/Q-038-lab11-page.copy.md); DEC-352..355 in [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)); the Newton implied inversion spec Q-046 ([archived](../../../Specs/archive/quant/Q-046-lab11-newton-implied-volatility.md), copy in its [copy file](../../../Specs/archive/quant/Q-046-lab11-newton-implied-volatility.copy.md); DEC-410). The product rules are in `docs/Quant/spec/05-labs-quant-finance.md`, *LAB11 - Dupire and Local Volatility*.

## Page

- **The page** (spec Q-038). Quant.Bff's `Components/Pages/Labs/DupireAndLocalVolatility.razor` has the literal route
  `/labs/dupire-and-local-volatility` (`Lab11.Slug`, DEC-237) and LAB08's page shape: title and
  description from `Lab11Text`, the static h1, the no-script notice, the island, Caveats; noindex, the
  per-request nonce, no cookie, no new CSP source. The paper header is `LabPaper` over
  `Lab11Text.Paper` (Dupire 1994, `AboutText.References[3]`, citation, plain text, DEC-418), no language note.
- **Per lab**, in `Labs/Lab11DupireAndLocalVolatility/`: `ILab11Computation` (nothing beyond
  `ILabComputation`; every surface comes from the snapshot), `Lab11RunComputation`, `Lab11Result`,
  `Lab11Session`, `Lab11StageFrame`, `Lab11ChartModel`, `Lab11Controls`, `Lab11LinkNotices`,
  `Lab11ReadoutRoll` and the components `Lab11Lab` (the `ILabStage`), `Lab11Panel`, `Lab11Stage`,
  `Lab11StageSvg`, `Lab11StageLegend`, `Lab11Readouts`, `Lab11Checks`, `Lab11WhatYouSee`,
  `Lab11TheoryBlock` and `Lab11Preview` - the seventh lab on Q-019's contract (DEC-113), a lab without
  progress (Q-032): no playback bar and no playback shortcuts, as LAB10's Price tab. Text is
  `Text/Lab11Text` and `Formulas.Lab11*`.
- **Listed** (DEC-239): `LabCatalogue.Built` has LAB11 after LAB10 in `LabGroup.QuantitativeFinance`
  (hero query `v=1&s=3f9a01c2`; the card draws the recovered heatmap, compact), so the catalogue, the
  Labs menu and About's *Available now* list it; `Featured` and the hero are unchanged.
  `LabPreview`'s `case Lab11.Id` is `Lab11Preview`, a still. Methodology carries `StreamsLab11` and
  `LocalVolatility` (DEC-34).
- **Surface selector**: a `LabSegmented` above the stage, group label "Surface", options in
  `Lab11Surface` order "Local", "Prices", "Implied", "Recovered", "Error", wrapping at 320 px.

### The session

- **Hooks** (`Lab11Session`): `SizeOf` and `WorkTotal` are `Lab11Grid.WorkItems` (2 850, never above
  the work level, so no warning); `ItemsPerUnit` 1; `UnitsPerSecond` 1. `TransitionBetween`: the six
  model parameters morph, `surface` cross-fades, `tstar` redraws at once. The six model sliders and
  `tstar` are continuous; `ReleasesIntoAfterMove` is false, so a drag fills in provisional frames and
  the release fills the rest with the hold cap (`RefillItemsPerFrame` is unused). `noise` and `smooth`
  restart at the quotes; `tstar` and `surface` fill nothing but take a fresh snapshot; a `tstar` drag
  pauses an incomplete fill until release. Before live the whole pipeline fills at the level (DEC-54);
  the server prerender computes it synchronously.
- **Held scales** (DEC-353): `OnMoveStarting` on a model parameter holds the colour scales and the
  slice y range (`HeldScales`, as `Lab08Session.HeldAxes`); values beyond take the end colour and the
  end ticks update frame by frame; `OnMoveEnded` clears them and requests `Transition.Morph`. A `tstar`
  drag or a surface switch holds nothing.
- **T\* snaps** (DEC-334): every `tstar` is snapped to a quote maturity
  (`LabControls.SliderValue(spec, 0.02, 1.98, Lab11Grid.QuoteMaturityIndexOf(v))`) before it is
  applied or opened - opening through the `AdjustLink` override, applying through the `Normalise`
  override (see *A lab without progress* in the framework) - so the values, field, heading, marker
  and canonical query all hold the snapped value, silently.
- **Caps**: `PreviewItemsPerFrame` 300 (a model drag's frame ends exactly at the repricing stage:
  every stage but the 2 550 implied inversions), `HoldItemsPerFrame` 250, `RefillItemsPerFrame` =
  hold. 250 was measured at x6: release to final 728.7 ms against 759.7 at 150, its frames p50 44 ms
  under ENG-62; 1 000 (632.6 ms) gives ~177 ms frames, which break ENG-62 (both with the earlier
  bisection inversion). No cap reaches ENG-61's 500 ms: release to final is 634 ms at Hold 250
  (DEC-410). Q-038 P-2's release floor of ~530 ms for any cap was set by the bisection inversion,
  ~434 ms of 45 `Price` calls per item; the Newton search (*Implied volatility*) cut that part.
- **Held surfaces and the tag**: `Lab11ChartModel` is reusable and keeps the last complete quote-grid
  array per surface, **by reference** (the snapshot's own arrays, never copied per frame). A
  provisional frame draws the true local volatility from the theory, each surface whose stage is in
  `CompleteStages` from the snapshot, the rest from the held arrays. `TagKind` is `Updating` while the
  selected heatmap's stage or the slice's implied line is held, never `Provisional`, so every model
  drag is tagged from its first frame and the tag stays after a release until the final frame.
  `Lab11ReadoutRoll.Set` skips a readout whose stage is incomplete (keeps its target, muted).
- **Per-frame cost** (review P-1, tech-lead FG-PERF): `Lab11RunComputation` returns the last snapshot
  again while the run has not moved (`Reused`), the chart model caches `tanh(ln(K/S0))` per quote and
  curve strike so the true local volatility is the cached bracket times the time factor (bit for
  bit), and `Lab11Stage.ShouldRender` re-renders only when the model reference or the canvas id
  changed.

### The stage

- **Kind 13** (layout v13; its table is in the framework, *The local volatility kind's table*), module
  `lab-stage/kinds/local-volatility.js`: the selected heatmap with its colour-scale bar to the right,
  the slice chart below at full width; compact (the card) the heatmap only, no scale, no tooltip.
- **Rows** (spec Q-050, B1, B3; *The hand-off height* in [../lab-framework.md](../lab-framework.md)):
  the heatmap's heading, its `mb-1` and a caption row across the chart width (the SVG's `col-span-5`),
  as tall as the caption shown wraps to, at least `CaptionRowRem`; with no progress only a parameter
  change resizes it. The slice chart sits under its heading and `mb-1`.
- **Scale labels** (spec Q-050, B4, B5; DEC-426): the scale's label column is as wide as the widest
  tick label with the first in its "≤ " and the last in its "≥ " form, clipped or not, in both views
  (`Lab11ChartModel.ScaleLabelColumnChars`, from the unprefixed tick texts; a single text takes only
  the "≤ " form); a prefix is drawn only when flagged. On the canvas the labels start
  `ColumnGapRem` right of the bar.
- **Heatmap**: x "Strike K" over [25, 250], ticks every 25; y "Maturity T (years)" over [0, 2],
  upward, ticks every 0.5; one cell per quote (51 x 50). Prices and Implied carry the Q badge. Prices
  shows `Quote(m, q)`, the quotes as Dupire consumes them.
- **Scales**: volatility (true, implied and recovered share it) `[floor, top]` at multiples of 5 %
  around 0.9 x / 1.1 x the true local range on the quote grid; prices fixed [0, 75]; error `[0, top]`,
  `top` the smallest 1-2-5 value at or above `max(0.01, MaxInteriorError)`. Ticks by DEC-354, the same
  rule in C# and the module: the largest 1, 2, 2.5 or 5 x 10^n step splitting the scale into 3-5 equal
  parts, else round ticks with DS-20 end labels; an end tick reads "at most" / "at least" when a drawn
  cell lies beyond (flags BelowScale, AboveScale).
- **Colour and hatch** (DEC-352 as amended): the nine `--quant-heat-*` tokens (viridis, see
  *Quant design tokens* in [../frontend.md](../frontend.md)); the canvas interpolates between stops,
  the SVG quantises to the nearest. A non-valid recovered or error cell, and an undefined implied cell,
  is hatched - `text-muted` 45° lines, 1px every 4px, over `surface` - never coloured, and counted in
  the caption; the lines are 3:1 against `surface` (3:1 against the ramp's colours is infeasible in
  dark, review H-1).
- **SVG stand-in**: `HeatRuns` merges a row's runs of one colour class or hatch into one `<rect>`;
  one `<pattern>` per SVG, id unique per island and card; budgets 512 KB stage, 128 KB card.
- **T\* marker and slice**: a 1.5px `highlight` line across the heatmap at T\*, labelled. The slice
  "Slice at T\*" (Q badge) over the strike axis: true local volatility dashed `theory` (241 points),
  recovered as `empirical` dots at the quote strikes (invalid ones a `text-muted` x-axis tick), implied
  a solid `highlight` line with gaps; its y is the true local volatility over [0, T\*] padded 10 %,
  floored at 0, span at least 4 points (DS-18, DS-19); end labels never overlap.
- **Tooltip** (WCAG 1.4.13): the module's `pointer` hook (see the framework's *The stage module*)
  hit-tests the last paint and returns an overlay pinned above-right of its cell, flipped at the edge,
  never over the cell or pointer; it prefers the tooltip, so it is hoverable; it goes on leaving both,
  `pointerleave` or Escape. A hover repaints from the shown frame, no .NET call; its words are
  `data-*` templates from `Lab11Text` (value, or the status reason for a hatched cell).

### Panel, readouts and checks

- **Panel** (`Lab11Controls`): σ₀ 5-60 % (step 1 %, display scale 100), skew, curvature, term slope,
  noise, smoothing and "Maturity slice T\* (years)" 0.02-1.98 (step 0.04, snapped); static range
  labels, no work warning.
- **Readouts** (`Lab11ReadoutRoll`, DEC-45 marks, `PhoneStrip`): the at-the-money group at
  K = 101.5 (q = 17; no quote strike is 100) and says so.
- **Checks** (`Lab11Checks`, under the readouts): a heading with the Q badge and four rows - bounds,
  monotonicity, convexity, calendar - each "pass" or a violation count with a formula tooltip; when
  h > 0 one caption line saying some failures come from the smoothing (DEC-340), none at h = 0.
- **Implied caveat** (review E-1, DEC-341): at the shortest maturities and in the wings the implied
  surface can reach the top colour and the slice can kink (near K 38 at skew 0.2) where the model has
  neither - prices there hold time value <= 2.7e-5 and vega <= 1.5e-8, so a tiny price error moves the
  inversion a lot. A method limit, said in Caveats (third paragraph), not a defect; the largest-error
  tooltip and the `try-smoothing` copy say the maximum grows as wing cells return (E-2).

## Performance

Measured at x6 by Q-012's method (Release publish, Production, median of 3). With the Newton
inversion (spec Q-046, *Review*; DEC-410): release to final 634 ms (Hold 250), reopen 1 681 ms, load
longest task 2 469 ms. From spec Q-038, *Review*, round 2 (the inversion is not in a drag's frame):
drags p95 skew 161.6, σ₀ 113.4, noise 154.2, implied-surface 147.8, T\* 91.6 ms; surface switch
339.6 ms; memory 51.5 MB. Determinism passes: prerender and WebAssembly readouts are identical at the
defaults, `try-noise` and `try-smoothing`.

- **Residuals** (DEC-355, DEC-410, under DEC-180): every drag p95 over 33 ms (DEC-68's kind), the
  release over ENG-61's 500 ms (634 ms, DEC-410). The caps and DEC-54 stand. The reopen meets its gate
  since the island is kept on a same-page navigation (spec Q-053, DEC-427): 967.3 ms, longest task 234.8.
- **Parked levers**, for the next change: the **fixed per-update cost** (~100 ms per drawn frame in
  .NET before FG-PERF; what remains is the chart model's update and pack); **AOT or a worker**
  (DEC-180; [../status.md](../status.md), *Deferred*). Q-038's profile: the repricing item 200 and quote item 100 exceed 4x their
  stage medians but fall in every preview frame alike, so the items were not re-cut (tech-lead).

## Engine

### Files and types

- **Folder.** `Labs/Lab11DupireAndLocalVolatility/`, namespace `.Labs`, one file per type: `Lab11` (ids, `Slug`, `StreamName` "noise", `InitialPrice` 100, `WorkWarningLevel`, `Definition`, presets, Try this), `Lab11Surface` (`Local`, `Price`, `Implied`, `Recovered`, `Error` - the choice order), `Lab11Parameters`, `Lab11Grid`, `Lab11Theory`, `Lab11DupireSolver` (internal), `Lab11Stages` (`[Flags]`), `Lab11CellStatus`, `Lab11ArbitrageChecks`, `Lab11Run`, `Lab11Snapshot`. Shared at the LabEngine root: `BlackScholes.TryImpliedVolatility` with its four constants, and `UndefinedReason.NoValidCell`. Every member's shape is in the spec's *Contracts*.
- **No progress** (spec Q-032). No size parameter and no `ProgressBound`, so `ProgressMaxOf` is null and a link never carries `t`. `Max` is `Lab11Grid.WorkItems` (2 850 work items); `Snapshot(progress)` and `Provisional(progress)` take only `Max` (else `ArgumentOutOfRangeException`), `Snapshot` also needs `IsComplete`, and `Provisional` exposes only completed stages (`CompleteStages`). `Lab11.WorkWarningLevel` equals `WorkItems`, so the work warning never shows.
- **Accessors.** `Lab11Snapshot`'s per-cell accessors take a quote index `(m, q)`, are O(1) and allocate nothing; they throw `ArgumentOutOfRangeException` outside the grid and `InvalidOperationException` for a stage not in `CompleteStages`. An undefined value is a `false` or an `Estimate.Undefined`, never `NaN`. A snapshot copies its quote-grid arrays.
- **Determinism.** Every loop runs in a fixed index order in `double`; no fused multiply-add, no `Parallel`. The values depend only on the parameters and, when `noise > 0`, the seed (LAB11-6).

### Grid and computation

- **Grids** (`Lab11Grid`). The fine grid is internal: 201 strikes `K_i = 25 + 1.125 i` over [25, 250], 101 maturities `T_j = 0.02 j` over [0, 2]. The quote grid is every fourth strike (`q` -> `i = 4q`, 51 strikes, spacing 4.5) and the odd maturity steps (`m` -> `j = 2m + 1`, 50 maturities 0.02 .. 1.98, DEC-334). Edge cells are `m` in {0, 49} or `q` in {0, 50}, so no cell at T = 1.98 is ever valid; no quote strike is 100 (nearest 101.5, `q = 17`). `IsInterior(m, q)` is `q` 8..30, `m` 2..48 (K in [60, 160], T in [0.10, 1.94]). `QuoteMaturityIndexOf(tStar)` snaps T\* to the lowest `m` with `tStar <= (m + 1) * 4 / 100.0`, else 49 (ties lower, clamps; a non-finite value throws).
- **True local volatility** (`Lab11Theory.LocalVolatility`): `u = tanh(ln(s / 100))`, `sigma0 (1 + skew u + curv u^2) (1 + slope t)`, evaluated left to right; always in [0.01, 2.4].
- **Forward Dupire solve** (`Lab11DupireSolver`). Payoff row `max(100 - K, 0)` exact, boundaries `C(T, 25) = 75`, `C(T, 250) = 0`; steps 1 and 2 are each two implicit half steps (Rannacher), steps 3..100 Crank-Nicolson; each system by `SolveTridiagonal` (Thomas, no pivoting, strictly diagonally dominant).
- **Quotes.** `Quote(m, q)` is the forward price at the quote node plus `noise * Z`, `Z` the first `NextNormal()` of item `m * 51 + q` of `("lab11", "noise")`; at `noise = 0` no stream is read. With `smooth = h > 0` each maturity row is smoothed by a normalised Gaussian kernel in strike over all 51 strikes (one-sided at the edges); `h = 0` is the identity. `Quote` returns the smoothed value, and implied volatility, recovery and the checks all read it.
- **Implied volatility.** `BlackScholes.TryImpliedVolatility(Call, quote, 100, K, T, 0)`: a safeguarded Newton search in sigma on the bracket `[ImpliedVolatilityMin, ImpliedVolatilityMax]` = [1e-4, 5], after `StudentT.SolveTail` (spec Q-046, *Contracts*). It starts at the Manaster-Koehler point `sqrt(2 |ln(S / (K e^(-rT)))| / T)` clamped to the bracket; each iteration evaluates price and vega at `x` (internal `PriceAndVega`, bit-equal to `Price` and `Vega`), narrows the bracket first, then takes the Newton step - or the bracket midpoint when vega is not finite and positive, the step leaves the bracket or `|dx|` exceeds half the step before last (rtsafe). It stops when `|dx| <= ImpliedVolatilityTolerance` (1e-12) or the bracket is narrower than 1e-12; `ImpliedVolatilityMaxIterations` 100 is a work bound, never reached on LAB11's grid. **Flat restart**: when the start, or an iterate reached by an accepted Newton step, has vega below 1e-3 (or not finite), the search restarts as plain bisection over the whole bracket until it is narrower than 1e-12, so flat cells are bit-identical to that bisection. LAB11's quote grid needs ~18 evaluations per cell at sigma 0.2 and ~10 at 0.35 (bisection 45); values agree with bisection within relative 1e-9 (doc 03, section 3.6), so engine v1 holds. An internal overload reports the iteration count. It returns `false` for `maturity == 0`, a non-finite price, a price not strictly inside the no-arbitrage interval or outside the bracket's prices; invalid arguments throw as `Price`'s do.
- **Recovered local volatility and mask.** `CT` by the central difference over 0.08 in T, `CKK` over 4.5 in K, `v = 2 CT / (K^2 CKK)`. `Lab11Run.Classify` gives the first failing rule in this order: `Edge`, `LowConvexity` (`!(CKK >= 1e-6)`, so a NaN fails here), `NegativeCalendar` (`CT < 0`), `NotFinite`, `Negative`, else `Valid` with `sqrt(v)`. `InvalidCount` counts every non-valid cell, edges included; `TryError` is `|sigma_hat - sigma_loc|` on valid cells; `MaxInteriorError` is over valid interior cells, undefined with `NoValidCell` when there is none.
- **Repricing.** Non-valid cells take the nearest valid cell's value (smallest `dm^2 + dq^2`, then lower `m`, then lower `q`; `SubstitutedCount`), the table is read bilinearly in (T, K), flat beyond it, and the forward solve is rerun with it. The table builder is an internal seam (`Lab11Run.BuildTable`). With no valid cell the repricing items complete as no-ops, `TryRepricedPrice` is `false` and `MaxInteriorRepricingDifference` is undefined with `NoValidCell`.
- **No-arbitrage checks** (`Lab11ArbitrageChecks`) on the smoothed quotes, each with an absolute slack of 1e-10: bounds, monotonicity in K, convexity in K, calendar in T; each count is the failing quotes, pairs or triples. All pass at `noise = 0, smooth = 0` (LAB11-3); with `smooth > 0` they count the low-strike edge bias of the truncated kernel, with no extra slack (DEC-340). A LAB11-3 failure at `noise = 0, smooth = 0` is a method finding, never a reason to widen the slack.

### Work items and updates

One item is roughly one PDE step, in this fixed order: 100 forward steps, 50 quote rows (a row draws its stale normals, applies noise and smooths; the first after an `h` change builds the 51 x 51 weights), 50 recovered rows, 100 repricing steps (the first builds the nearest-valid table), 2 550 implied-volatility inversions, row-major. A stage enters `CompleteStages` with its last item. `Fill` gives the same values under any chunking; `Retarget` computes nothing:

| Change | `Ready` |
|---|---|
| `sigma0`, `skew`, `curv`, `slope` | 0 |
| `noise`, `smooth` | `min(Ready, 100)` - the forward solve kept |
| seed at `noise = 0` | unchanged |
| seed at `noise > 0` | `min(Ready, 100)` |
| `tstar`, `surface` | unchanged |

The normals buffer is reused across `noise` changes (the same normals rescaled, ENG-12); each row records the seed its normals came from, so a seed change at `noise = 0` followed by `noise > 0` redraws them. After any sequence of updates the run equals a new run with the final inputs. Spec Q-037 measured the whole run at 14 ms on a desktop and the largest item per stage (the table-building repricing item 0.13 ms); Q-038's x6 profile found two items over 4x their stage medians but left them uncut, since they fall in every preview frame alike (see *Performance*).

### Link, presets and Try this

Keys in order: `sigma0`, `skew`, `curv`, `slope`, `noise`, `smooth` (Model), `tstar` (View, snapped to quote maturities by the page, DEC-334), `surface` (View choice, default `recovered`); ranges and defaults are doc 05's table. Volatilities are fractions in the link; S0 is fixed at 100. An out-of-range value falls back to the default and names the key (ENG-42). No constraint or product limit; default seed `3f9a01c2`. Presets `flat`, `equity-skew` (the defaults), `smile`, `rising-term` set the four model values only (DEC-338). Try this, in order, `try-flat-control`, `try-implied-flatter`, `try-noise`, `try-smoothing`, `try-term` (DEC-339); their copy holds only while the spec's checks (a)-(c) pass (`TryThisStates_HoldTheCopysClaims`), and a failure goes back to product-owner. A later 3D view takes a new key, never `surface` (DEC-331).

## Engine tests

- **Tolerances** (`Lab11RunTests`, `Lab11DupireSolverTests`). Forward prices and quotes relative 1e-12; implied volatility absolute 1e-10 only at golden cells with Black-Scholes vega at least 1; recovered volatility and error relative 1e-9 only where `4.5^2 CKK >= 1e-4 Q`; `MaxInteriorError` relative 1e-6; repriced prices and the repricing difference absolute 1e-9; statuses and counts exact after a margin assert over all 2 550 cells (no `CKK` within 1e-12 of 1e-6, no `CT` within 1e-12 of 0, no checked quantity within 1e-12 of its bound), also at the defaults, `try-noise` and `try-smoothing`.
- **Goldens** (engine v1, seed `3f9a01c2`): the defaults and (sigma0 0.35, skew 0.2, curv 0.3, slope -0.2, noise 0.01, smooth 2) - prices at 9 quote nodes, quotes, implied and recovered volatility at 9 cells, every count and both maxima. A change to any of them is an engine version bump (ENG-44).
- **LAB11-1 and LAB11-2** (O-07 for LAB11, owner, DEC-341). Asserted on the **acceptance region**, valid cells with T >= 0.5 and `|ln(K/100)| < sigma0 sqrt(T)` (361 cells): at constant 0.2 implied within 1e-4 (worst 4.8e-5) and recovered within 0.002 (worst 9.2e-4); at the defaults `|sigma_hat - sigma_loc|` within 0.01 (worst 9.1e-4); all worst at T 0.50, K 97. On the interior region (`IsInterior`) the worst values are a regression guard at 5e-2: 3.4e-2 implied and 4.7e-2 recovered at constant 0.2, 3.0e-2 at the defaults - the recovered guard is close to its bound. The short-maturity and wing error is a method limit (the strike kink at 100 off the fine nodes, the coarse steps), not a defect. At `noise = 0` the only invalid interior status is `LowConvexity`.
- **Forward and repricing bounds** (tech-lead): `|C - BS|` at constant 0.2, T >= 0.1, K in [60, 160], within 2e-2 / 2e-3 / 1e-3 for T in [0.1, 0.5) / [0.5, 1) / [1, 2] (worst 1.06e-2 at T 0.10, K 100.375); `MaxInteriorRepricingDifference` within 1e-1 (worst 5.12e-2 at T 0.10, K 101.5). The tests print the worst value per maturity row and its (T, K).
- **Other suites.** `BlackScholesTests` (implied volatility round trip, parity, bounds, argument rules, stopping; spec Q-046's `TryImpliedVolatility_MatchesBisectionReference_WithinTolerance` against a test-local bisection, `_FlatPriceInVolatility_MatchesBisectionBitForBit`, `_DeepWingShortMaturity_ConvergesInsideBracketWithinCap`, `_SameArguments_ReturnSameBits`, `_LabElevenQuoteGrid_MeanIterationsBelowTwenty` over the whole quote grid at sigma 0.2 and 0.35, and `PriceAndVega_MatchPriceAndVega_BitForBit`), `Lab11GridTests`, `Lab11TheoryTests`, `Lab11ParametersTests`, `LabDefinitionTests`, `PresetTests` and the `Links/` tests; `Lab11RunTests` also cover the noise stream, smoothing, the status order, repricing ties and the no-valid-cell case, the checks at h = 0 / h > 0 / noise 0.05, the 16 model corners (never NaN, no `NotFinite`), chunking, retarget and update sequences against a new run. Measurements and reasoning are in the archived spec, *Plan* and *Acceptance*.

## Manual browser checks

- **Tests** (spec Q-038, *Acceptance*). Unit tests: `Lab11SessionTests` (hooks, the T\* snap on open
  and apply, held scales, caps, Try this), `Lab11StageFrameTests` (the warm-model hand-over, the
  release morph), `Lab11ChartModelTests` (kind 13's packing and flags, scales and DEC-354 ticks, held
  surfaces and the tag, compact mode, no allocation per frame, literal heat classes, `HeatRuns`),
  `Lab11RunComputationTests` (snapshot reuse), `Lab11ControlsTests`, `Lab11ReadoutRollTests` (the
  at-the-money group, held readouts, the checks and the DEC-340 caption), `Lab11LinkNoticesTests`,
  `Lab11TextTests` (notation, no prose dashes, the reasons verbatim), `StageLayoutTests` (kind 13,
  version 13), `TokenContrastTests` (the heat ramp's low end and the hatch lines at 3:1 on `surface`,
  both themes), `ChartTitleWidthsTests`, `MethodologyTextTests`, `LabCatalogueTests`; the base hook in
  `LabSessionTests`. Host tests: `QuantBffHostTests.Lab11` (title, paper, formulas, the disabled
  prerendered controls, the selector in key order, no playback bar, a query's state and a snapped
  `tstar`, the invalid-query notice, noscript, the heatmap, hatch and slice, the checks, the Q badge,
  the stage SVG at most 512 KB, nonce, noindex and no cookie); `.HomeLabs` (listed after LAB10, the
  card at most 128 KB, featured three and hero unchanged); `.Shell` and `.MethodologyAbout`.
- **Browser** (spec Q-038, *Review*, run by a measurement agent): ui-check `lab11` (states
  `surface=implied` and `surface=error`, no scrubber) passed 107/107 at 320-1920 px after round 1;
  determinism at three states passed; `measure.mjs` has `PAGE11` and the `l11-` cases
  `l11-load-default`, `l11-drag-{skew,sigma0,noise,tstar}-default`, `l11-drag-implied-surface`,
  `l11-release-skew-default`, `l11-surface-switch`, `l11-reopen-default`, `l11-memory` (results in
  *Performance*).
- **Browser pass** (same agent, Chromium, enforced CSP): both themes at 320-1440 px, reduced motion,
  `/labs`, `/about` and the menu with no console error or CSP violation; the tooltip on valid and hatched
  cells and dismissed with Escape; the selector wrapping at 320/360; held scales and the "Updating…" tag
  during a drag. Not recorded: the selector's arrow keys.

## Current state

- ✅ The LAB11 page at `/labs/dupire-and-local-volatility` (spec Q-038): server-rendered with its island prerendered as inline SVG, then live on the Canvas 2D stage through layout v13's local volatility kind - five surfaces as heatmaps with colour scales and the hatched mask, the slice at T\*, the tooltip, the panel with the snapped T\*, the readouts and the no-arbitrage checks; listed in the catalogue, the Labs menu and About, with its card preview; Methodology (`StreamsLab11`, `LocalVolatility`). Checked by host and unit tests and the spec's review round.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/dupire-and-local-volatility`, `/es/labs/dupire-and-local-volatility` and `/uk/labs/dupire-and-local-volatility`; `Lab11TextEs`/`Lab11TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- The LAB11 engine (spec Q-037): engine v1's LAB11 values and the LAB11 link keys are fixed. Implied volatility by safeguarded Newton with a flat bisection restart (spec Q-046), within engine v1.
- ⏳ Residuals at x6 (DEC-355, DEC-410): drags and release (634 ms) over their gates - see *Performance*; the fixed per-update cost is a follow-up ([../status.md](../status.md), *Not yet implemented*).
- ⏳ Not yet verified: the surface selector's arrow keys in a browser (*Manual browser checks*).
- ⏳ Deferred: the 3D surface view (DEC-331; [../status.md](../status.md), *Deferred*).
