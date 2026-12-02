# LAB12 - Carr-Madan and FFT pricing

What is implemented for LAB12, at `/labs/carr-madan-and-fft-pricing`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md). The engine is spec Q-039 ([archived](../../../Specs/archive/quant/Q-039-lab12-model.md)), the page spec Q-040 ([archived](../../../Specs/archive/quant/Q-040-lab12-page.md), copy in its [copy file](../../../Specs/archive/quant/Q-040-lab12-page.copy.md); DEC-376, DEC-377 in [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)); the timings and levels spec Q-043 ([archived](../../../Specs/archive/quant/Q-043-lab12-timings-and-performance.md), copy in its [copy file](../../../Specs/archive/quant/Q-043-lab12-timings-and-performance.copy.md); DEC-378, DEC-379). The product rules are in `docs/Quant/spec/05-labs-quant-finance.md`, *LAB12 — Carr–Madan and Fourier–FFT Pricing*.

## Page

- **The page** (spec Q-040). Quant.Bff's `Components/Pages/Labs/CarrMadanAndFftPricing.razor` has the literal route
  `/labs/carr-madan-and-fft-pricing` (`Lab12.Slug`, DEC-237) and LAB08's page shape: title and
  description from `Lab12Text`, the static h1, the no-script notice, the island, Caveats; noindex, the
  per-request nonce, no cookie, no new CSP source. The paper header is `LabPaper` over
  `Lab12Text.Paper`, which is `AboutText.References[4]` itself (Carr and Madan 1999, DEC-238, DEC-376),
  no language note, the citation plain text (DEC-418).
- **Per lab**, in `Labs/Lab12CarrMadanAndFftPricing/`: `ILab12Computation` (nothing beyond
  `ILabComputation`), `Lab12RunComputation`, `Lab12Result`, `Lab12Session`, `Lab12StageFrame`,
  `Lab12ChartModel`, `Lab12Controls`, `Lab12LinkNotices`, `Lab12ReadoutRoll` and the components
  `Lab12Lab` (the `ILabStage`), `Lab12ModelLine`, `Lab12Panel`, `Lab12Stage`, `Lab12StageSvg`,
  `Lab12StageLegend`, `Lab12Readouts`, `Lab12StrikePrice`, `Lab12GridFacts`, `Lab12WhatYouSee`,
  `Lab12TheoryBlock` and `Lab12Preview` - on Q-019's contract (DEC-113), a lab without progress
  (Q-032): no playback bar and no playback shortcuts. Text is `Text/Lab12Text` and `Formulas.Lab12*`.
- **Shared-model line** (FIN-05, FIN-03): `Lab12ModelLine`, directly above the stage as its heading,
  with the Q badge: "European call price · geometric Brownian motion, no dividends · S₀ = … · r = … % ·
  σ = … % · T = … year(s)", from `Session.Parameters`, so it follows a drag. No chart repeats the
  parameters; the method parameters are in the grid facts (`Lab12GridFacts`, no badge).
- **Listed** (DEC-239): `LabCatalogue.Built` has LAB12 after LAB11 in `LabGroup.QuantitativeFinance`
  (hero query `v=1&s=3f9a01c2&paths=1000`; the card draws the analytic curve and the nodes, compact),
  so the catalogue, the Labs menu and About's *Available now* list it; `Featured` and the hero are
  unchanged. `LabPreview`'s `case Lab12.Id` is `Lab12Preview`, a still. Methodology carries
  `StreamsLab12` and `FourierPricing` (DEC-34).

### The session

- **Hooks** (`Lab12Session`): `SizeOf` and `WorkTotal` are the paths (the work items); `ItemsPerUnit` 1;
  `UnitsPerSecond` 1 (never read). `TransitionBetween`: `n`, `eta`, `quad`, `interp`, `paths` and the
  seed cross-fade; `s0`, `rate`, `sigma`, `maturity` and `damping` morph; `kstar` redraws at once; a drag
  asks for none. The five model sliders and `kstar` are continuous, `n`, `eta` and `paths` held;
  `ReleasesIntoAfterMove` is true, as `Lab10Session`. `ControlSpecOf` returns `Lab12Controls`' spec
  (rate and sigma at scale 100, unit %), `MessageFor` the base's `OutOfRangeMessage`.
- **Two levels** (spec Q-039 R1): `Open` and `FromLink` take `workWarningLevel` (default
  `Lab12.WorkWarningLevel`) and `gridWarningExponent` (default `Lab12.GridWarningExponent`), kept on
  reopen. Before live the run fills completely only when `paths <= WorkWarningLevel` (DEC-54); above it
  the strip, curve, errors and integrand are drawn and no Monte Carlo marks (flag NoData), the Monte
  Carlo readouts "—" with the reason. `GridWarning` is non-null above `gridWarningExponent` and drives
  only the warning line under Grid size N ("N = {N} grid points"), never fill-before-live.
- **Fill and caps**: `PreviewItemsPerFrame` 10 000, `HoldItemsPerFrame` 50 000, `RefillItemsPerFrame` =
  hold. A model drag (s0, rate, sigma, maturity) re-folds the Monte Carlo from the stored normals within
  the preview cap; above it the Monte Carlo marks are provisional (reduced alpha, the stage tag) while
  the strip, curve, errors and integrand are exact every frame; the release refills at the refill cap.
  A seed or paths change fills under the Hold view (DEC-46), then cross-fades; a damping, structure or
  view change fills nothing, so its frame is final.
- **Held axes**: `Lab12Axes(StrikeMin, StrikeMax, PriceMax, IntegrandXMax)` from `AxesFor(parameters)`:
  strikes `[0.5 S0, 2 S0]`, price `[0, 1.1 x CallPrice(0.5 S0)]`, integrand x `1.1 x min(N eta,
  DecayPoint)`. A model drag holds them (`HeldAxes`, as LAB08); strikes are always the current window,
  drawn in the held axes and clipped. On release a moved axis morphs, a structure change cross-fades,
  reduced motion jumps. The error and integrand y follow the data (DEC-73).
- **Try this** (DEC-377): each sets the four `standard` model values, resets n, eta, damping, quad,
  interp and paths to their defaults (12, 0.25, 1.5, simpson, cubic, 50 000), then applies its one
  value; kstar and the seed are kept - so each isolates one error source (`Lab12.cs`; review T-1).

### The stage

- **Kind 14** (layout v14; its table is in the framework, *The Fourier kind's table*), module
  `lab-stage/kinds/fourier.js`, no `pointer` hook (no tooltip). The price chart is the main plot under
  a caption row as tall as the " · "-joined caption shown wraps to at the chart width, at least
  `CaptionRowRem`: with no progress only a parameter change resizes it (spec Q-050, B1, B6);
  under it `measureSmallPair` puts the error chart left and the integrand right, side by side from
  768 px, each plot at least 8rem tall (its optional minimum; review D5). Compact (the card) draws the
  analytic curve and the FFT nodes with their off-chart triangles, no caption text (DEC-92, DEC-376).
- **Price chart**: x "Strike K" over `[0.5 S0, 2 S0]`, y "Call price" from `AxesFor`; the K\* marker a
  1px dashed `text-muted` line. The analytic price at 241 strikes, dashed `theory`, legend
  "Black–Scholes formula (dashed)". The FFT nodes as `empirical` dots (r 2.5): every window node when at
  most 241, else the even-stride subset through node N/2 (`stride = ceil(window nodes / 241)`), caption
  "Showing {d} of {count} grid nodes" with d the nodes actually drawn (DEC-377). A node above PriceMax or
  below -1e-3 x PriceMax is a triangle at the edge (LAB05's size), caption "1 node off the chart" /
  "{n} nodes off the chart". The seven Monte Carlo prices as `highlight` diamonds with ±1.96 SE bars,
  "Monte Carlo ± 1.96 SE (diamonds)" (DEC-376); none under NoData.
- **Error chart** (Q badge): log y "Absolute error" from the floor 1e-12 to the decade above the
  largest drawn value, decade ticks as powers of ten with DS-20 end labels; node errors as dots, the
  interpolated error a 1px `empirical` line with gaps, the Monte Carlo standard error as diamonds
  ("Monte Carlo standard error (diamonds)"); the accuracy window `[0.7 S0, 1.4 S0]` a `text-muted`
  band at alpha 0.1; under its heading's `mb-1`, one caption row as tall as the floor caption shown,
  "{n} grid errors below 10⁻¹² drawn at 10⁻¹²", wraps to at its column's width (spec Q-050, B6).
  The integrand's heading keeps its `mb-1` and an empty row's `mb-1` above its plot.
- **Integrand chart** (Q badge), "Integrand at K\* = {K}": x "Frequency v" over `[0, IntegrandXMax]`,
  `IntegrandAt` at 481 points as a dashed 1.5px `theory` line, the quadrature nodes `v_j` as
  `empirical` dots (r 2) when at most 400, the truncation point N·η a 1.5px `warning` line, or the end
  label "N·η = {value} →" inside the plot when beyond the axis. A release morph resamples the curve onto
  the target's x range (review D2), so the dots sit on it.
- **SVG stand-in** (`Lab12StageSvg`): kind 14 through the chart model's projection helper; the small
  charts' marks in a px overlay (review D6).

### Panel and readouts

- **Panel** (`Lab12Controls`, DEC-376 for the page steps): S0 step 1; rate step 0.1 and σ step 1 in
  percent, stored as fractions (DEC-366, Q-044's display scale); T step 0.05 page 0.25; Grid size N a
  ladder of n 6..16 shown as N = 2^n through `ControlSpec.DisplayLadder` (field, range labels "64" /
  "65 536" and `aria-valuetext` show N grouped; a typed N is read as N, any other value refused with
  `Lab12Text.GridSizeMessage`; the link keeps n); η step 0.01 page 0.1; damping a step 0.1 page 0.5;
  quadrature and interpolation segmented; paths a ladder 1 000 .. 200 000; K\* a multiple 0.50..2.00
  step 0.01 page 0.1 with its price beside it (`Lab12StrikePrice`). `LabWorkWarning` under paths and the
  grid warning line under Grid size N.
- **Readouts** (`Lab12ReadoutRoll`, DEC-45 marks, `PhoneStrip`, Q badge on the heading): the K\* group
  and the Monte Carlo group stack at desktop widths (reviews D1, D8).

### Timings

- **Types** (spec Q-043, in Quant.Web only). `Lab12Timing` times the three parts over a `TimeProvider`,
  each repeated in batches of at least 10 ms (`MinimumBatch`): `Analytic` (`CallPrice` at the 141
  accuracy strikes, per strike), `Fft` (`Lab12Strip.For`, uncached; the strip net of the analytic checks
  its construction makes, clamped at 0, and per strike = strip / N) and `MonteCarlo` (a fresh
  `Lab12Run.Unfilled` filled to min(paths, the preview cap), so the draw counts, scaled to the paths and
  divided by the seven strikes; no snapshot inside the timed region). Values are `double` nanoseconds,
  not `TimeSpan`, whose 100 ns ticks would quantise a sub-microsecond per-strike time.
- **State machine** (`Lab12Timings`, constructor `(TimeProvider? timeProvider = null)`, default
  `TimeProvider.System`). `Show(parameters, seed)` takes the shown result's; `Tick(timestampMs, settled)`
  runs one part per settled frame - analytic, then FFT, then Monte Carlo - and returns true on the frame
  the third completes; an unsettled frame or any input discards the parts done and restarts, so no
  partial timing shows. It measures only when the parameters other than `kstar`, or the seed, differ from
  the last measured: a K\* move re-measures nothing. `IsPending`; `FormulaPerStrike`, `FftStrip`,
  `FftPerStrike`, `MonteCarloPerStrike` are null until measured. `IsSettled`: the step's view Final, not
  running, no continuous move, the readout cadence not pending.
- **The island** (`Lab12Lab`) holds one over `TimeProvider.System`, calls `Show` on the shown result and
  `Tick` once per frame after `_frame.Step` and the readout cadence; keepRunning gains
  `|| _timings.IsPending`; when `Tick` returns true it refreshes the readouts once, without an
  announcement. A **measurement frame draws nothing** on the stage (`measure.mjs` reads the last
  `perf-draw`). `Lab12StageFrame` never measures. The timings are never in the engine (the LabEngine's
  `BannedSymbols.txt` bans `TimeProvider`, `Stopwatch`, `DateTime.Now`/`UtcNow`,
  `DateTimeOffset.Now`/`UtcNow` and `Environment.TickCount`/`TickCount64`), the snapshot, the result
  equality, the link, the summary or the announcement.
- **Readouts** (`Lab12ReadoutRoll`, no Q badge): formula per strike, FFT strip, FFT per strike, Monte
  Carlo per strike, each "—" with a reason chosen from the null value - the settle reason in the
  browser before the first measurement or while one is pending, the browser reason in the prerender and
  without script (ENG-54) - and doc 05's label once as a note line under them (`Lab12Readouts`). A value
  is formatted per DEC-378: its own unit (ns, µs, ms, s), 3 significant digits, a no-break space
  before the unit, spoken with the unit word, shown at once and never rolled. The copy is in `Lab12Text`
  (Q-043's copy file).

## Performance

Measured at x6 by Q-012's method and Q-029's N\* method (Release publish, Production, Chromium
headless, median of 3, same-session idle rAF 32.5 ms; spec Q-043, *Review*). The levels are
**`WorkWarningLevel` 50 000** (DEC-56's floor, the default paths) and **`GridWarningExponent` 14**
(DEC-379):

- **Paths** at n 12, paths flick 1 000 -> P / sigma release to the final draw: 200 000 1 241.5 /
  774.5 ms; 100 000 770.0 / 501.1; 50 000 547.9 / 350.3; 20 000 404.6 / 289.9. No rung at or above the
  floor passes the 500 ms flick gate; the floor stands with the flick as a named residual.
- **Grid**, an `n` change from 12: n 14 415.4 ms (pass), n 15 519.8, n 16 717.2. Corner (50 000, n 14):
  flick 531.3, sigma release 404.6 ms. Before Q-043 (`main` 4b55f13e) the 50 000 flick was 555.4, n 15
  522.1 and n 16 740.9: the misses are the fill's cost (Q-039, Q-040), not the timings'.
- **One run each**: drag p95 sigma 145.3, damping 117.4, kstar 94.4 ms (LAB08's sigma 96.3 in the same
  session); n 16 drags p95 ~500 ms; grid change 12 -> 16 733 ms; reopen 1 391.1 ms (longest task
  1 223.6) before spec Q-053, 812.8 ms (longest task 380.4) with the island kept (DEC-427).
- **Residuals** (DEC-379, accepted for 1.0 under DEC-180): the 50 000 flick over ENG-61's 500 ms; every
  drag p95 over 33 ms (DEC-68's kind); n 16 drags above the grid level (no stall mechanism above it).
- **Timings in a browser** (Chromium, enforced CSP): example values at the defaults, x1 - formula
  933 ns per strike (noisy, ~2x run to run), FFT strip 5.81 ms, FFT per strike 1.42 µs, Monte Carlo
  6.04 ms per strike.
- **Not yet measured**: medians of 3 for the one-run cases, `l12-memory-max` (ENG-65), the ENG-62
  reading of `l12-timings-n16` (its `until` option now reads the measurement frames), non-Chromium
  browsers.

## Engine

### Files and types

- **Folder.** `Labs/Lab12CarrMadanAndFftPricing/`, namespace `.Labs`, one file per type: `Lab12` (ids, `Slug`, `StreamName` "z", `ProgressUnit` "path", `WorkWarningLevel`, `GridWarningExponent`, `McStrikeCount` 7, the strike window 0.5..2 and accuracy window 0.7..1.4 times S0 with `AccuracyStrikeCount` 141, `Definition`, presets, Try this), `Lab12Quadrature` (`Simpson`, `Trapezoid`), `Lab12Interpolation` (`Cubic`, `Linear`), `Lab12Parameters`, `Lab12Theory`, `Lab12Fft` (internal), `Lab12Grid` (internal), `Lab12Strip`, `Lab12Run`, `Lab12Snapshot`. Shared at the LabEngine root: `BlackScholes.Price` for the analytic call (spec Q-033) and `UndefinedReason.NonFiniteGridPrice`. `System.Numerics.Complex` carries `phi` and `psi`. Every member's shape is in the spec's *Contracts*.
- **No progress** (spec Q-032). No size parameter and no `ProgressBound`, so `ProgressMaxOf` is null and a link never carries `t`. `paths` is a Size parameter but not the definition's size parameter; the run's work item is the path and `Max` is `Paths`.
- **Accessors.** `Lab12Strip.LogStrike`, `Strike` and `TryNodePrice` are O(1), allocate nothing and throw `ArgumentOutOfRangeException` outside `0..N-1`; `PriceAt` throws for a strike outside the strike window `[0.5 S0, 2 S0]` or not finite; `IntegrandAt` throws for a negative or non-finite `v` or a strike outside the window and allocates nothing. An undefined value is a `false` or an `Estimate.Undefined`, never `NaN`.
- **Determinism.** Every loop runs in a fixed index order in `double`; no fused multiply-add, no `Parallel`. The strip and the analytic prices depend only on the parameters; only the Monte Carlo reference depends on the seed (LAB12-4, FIN-04).

### Strip and computation

- **Model.** GBM under Q, no dividends. `m = ln S0 + (r - sigma^2/2) T`, `phi(u) = exp(i u m - sigma^2 u^2 T / 2)` for complex `u`; the damped transform `psi(v) = e^{-rT} phi(v - (a + 1) i) / (a^2 + a - v^2 + i (2a + 1) v)`, whose denominator is never 0 for `a > 0` (`damping`'s minimum 0.1 enforces it, LAB12-1).
- **FFT** (`Lab12Fft`, in the lab folder until a second lab needs one). In-place radix-2 on split `re`/`im` arrays: bit reversal, then butterflies; `Forward` uses `e^{-2 pi i j u / N}`, `Inverse` the `+` sign and divides by N; a length that is not a power of two or is above 2^16 throws. **One twiddle table** of 2^15 entries `(cos(2 pi j / 2^16), -sin(2 pi j / 2^16))`, each computed by `Math.Cos`/`Math.Sin` per index (never by recurrence), built once in a nested holder class's static initialiser (thread-safe, lazy, 512 KiB) and read with stride `2^16 / N`, so it is bit-identical to a per-N table.
- **Grid** (`Lab12Grid`, internal, immutable). `N = 2^n`, `v_j = j eta`, `lambda = 2 pi / (N eta)`; `LogStrike(u) = ln S0 + lambda (u - N/2)`, `Strike(u) = S0 e^{lambda (u - N/2)}`, so node `N/2` is the money exactly (strike S0, log strike `ln S0`). Weights: Simpson `(eta / 3)(3 + (-1)^(j+1) - delta_j0)`; trapezoid `eta / 2` at `j = 0`, `eta` elsewhere; neither has an end correction - the truncation at `N eta` is its own error term. The strip is `x_j = e^{-i v_j k_0} psi(v_j) w_j`, one forward FFT, and node price `C_u = e^{-a k_u} / pi * re_u`. A node whose price is not finite (far nodes overflow `e^{-a k}` at small eta) has no price: `TryNodePrice` is `false`. The grid holds the log strikes, node prices, finite flags, the analytic prices of the window nodes `FirstWindowNode..LastWindowNode` (first guessed from the formula, then moved until the computed strikes decide) and `MaxNodeError`; its arrays are shared by every strip over it and never exposed.
- **Interpolation** (`PriceAt`), local in `k`: `f = N/2 + ln(K / S0) / lambda`, `i = floor(f)`; linear over nodes `i, i+1`, cubic the 4-point Lagrange polynomial over `i-1..i+2` (O(1) per strike, exact for cubics). The stencil lies inside the grid for every window strike at the parameter corners. A stencil node without a price makes the value undefined with `NonFiniteGridPrice`.
- **Errors.** `MaxNodeError` is the largest `|C_u - CallPrice(Strike(u))|` over the nodes with strikes in `[0.7 S0, 1.4 S0]` (node `N/2` always among them). `MaxInterpolatedError` is the largest `|PriceAt(K) - CallPrice(K)|` over `K = S0 (0.7 + 0.005 i)`, `i = 0..140`, computed eagerly when the strip is built. Either is undefined with `NonFiniteGridPrice` when a value it needs has no price; valid parameters never reach that.
- **Integrand and grid facts.** `IntegrandAt(v, K) = Re[e^{-i v ln K} psi(v)]`; `TruncationPoint = N eta`; `Lab12Theory.DecayPoint = sqrt(2 ln 1e8 / (sigma^2 T))`, where `|psi|`'s Gaussian envelope falls to 1e-8 (infinite at sigma 0) - a display helper for an axis, not engine-versioned. `PriceSpacingAtMoney = S0 (e^lambda - 1)`; the strike range is `[Strike(0), Strike(N-1)]`.
- **Theory.** `Lab12Theory.CallPrice` is `BlackScholes.Price(Call, ...)`; `McStrikes[s] = S0 * Math.Pow(2.0, (s - 3) / 3.0)`, `s = 0..6`, from 0.5 to 2 S0, even in log strike.

### Monte Carlo, work items and updates

- **Paths.** Path `i` is the first `NextNormal()` of item `i` of `("lab12", "z")`; no model parameter enters the draw, so paths are prefix-stable. The run stores `Z_i` in a buffer grown by doubling in `Fill` (never in `Retarget` or `Unfilled`), capped at 200 000 and never shrunk (at most 1.6 MB). `Fill` folds each path once, as `Lab10MonteCarloRun`: `S_T = S0 exp((r - sigma^2/2) T + sigma sqrt(T) Z_i)`, reused for the seven strikes, each discounted payoff into its own `RunningStatistics` in path order. A snapshot at `Ready` reads the folds; one below `Ready` refolds its prefix from the stored normals. `McPrices[s]` is the mean, `McStandardErrors[s]` the sample standard deviation over `sqrt(k)`; at `k = 0` a price is undefined with `NeedsAtLeastObservations(1)`, at `k <= 1` an error with `NeedsAtLeastObservations(2)`; at sigma 0 the error is exactly 0.
- **Work contract.** One item per path: `Ready` is the paths folded for the current seed and model; `Fill` in chunks of any size gives the same values; `Retarget` is O(1), computes nothing and changes nothing when it throws; the constructor leaves the run complete; `Update` is `Retarget` then `Fill(Max, int.MaxValue)`. `Snapshot(k)` needs `k <= Ready`; `Provisional(k)` takes values at `min(k, Ready)`. Every snapshot is fresh (its strip, theory and lists), while the grid arrays are shared.
- **Grid cache.** The run caches one `Lab12Grid` keyed by (S0, rate, sigma, T, n, eta, damping, quadrature), compared by exact `double` equality (`Lab12Grid.HasKeyOf`); a snapshot builds a grid only when the key changed and wraps it in a fresh `Lab12Strip` with the snapshot's interpolation, so an `interp` change rebuilds nothing. `Retarget` never touches the cache; `Lab12Strip.For` builds its own uncached grid. There is no public strip member on `Lab12Run`.
- **Updates** through `Retarget`:

| Change | What it does |
|---|---|
| `s0`, `rate`, `sigma`, `maturity` | normals kept, folds reset; `Ready` 0; `Fill` refolds without drawing |
| `n`, `eta`, `damping`, `quad`, `interp`, `kstar` | nothing; `Ready` unchanged; the next snapshot rebuilds the grid if its key changed |
| seed | normals and folds dropped; `Ready` 0 |
| `paths` grown | folds kept; a regrow draws and folds only new paths |
| `paths` shrunk below the folded count | normals kept, folds reset; `Ready` 0 |

After any sequence of updates the run equals a new run with the final inputs. Internal counters for tests: `ItemsComputed`, `NormalsDrawn`, `PathsRefolded`, `StripsComputed` (grids built).

- **Two work levels** (spec Q-039, *Requirements on Q-040* R1; measured in spec Q-043, DEC-379). `Lab12.WorkWarningLevel` 50 000 is the session's level against `WorkTotal = paths`; `Lab12.GridWarningExponent` 14 drives only the page's grid warning line, never fill-before-live (*Performance*). Spec Q-039 measured `Lab12Strip.For` on a desktop Release build at a median 0.79 ms at n 12 and 9.2 ms at n 16.

### Link, presets and Try this

Keys in order: `s0`, `rate`, `sigma`, `maturity` (Model), `n`, `eta` (Structure), `damping` (Model), `quad`, `interp` (Structure choices, defaults `simpson`, `cubic`), `paths` (Size), `kstar` (View, K\*/S0); ranges and defaults are doc 05's *URL keys* table. Rates and volatilities are fractions in the link; `s0`, `rate`, `sigma` match LAB10's keys and `maturity` deviates only in its range (0.05..3). An out-of-range value falls back to the default and names the key (ENG-42). No constraint or product limit; default seed `3f9a01c2`. Presets `standard`, `short-dated`, `long-dated`, `high-volatility` set the four model values only; Try this, in order, `try-coarse-grid`, `try-coarse-frequency`, `try-weak-damping`, `try-trapezoid`, `try-linear`, `try-few-paths`, each its one value on `standard`'s model values with n, eta, damping, quad, interp and paths at their defaults, kstar and the seed kept (DEC-377, spec Q-040). The tables are in the spec's *LAB12 definition* and doc 05.

## Engine tests

- **Tolerances** (spec Q-039, *Acceptance*). Doubles at relative 1e-12 (absolute near zero); the FFT against a naive DFT at absolute 1e-12 times `sum |x_j|` for N 8..64, the strided twiddles equal to `Math.Cos`/`Math.Sin(2 pi j / N)` exactly for N 8..65 536; node prices against a direct sum of the strip at n 6.
- **Goldens** (engine v1, seed `3f9a01c2`, defaults; `Lab12StripTests` and `Lab12RunTests`): node prices at `N/2 - 3 .. N/2 + 3` (at the money 9.413403166773325), `MaxNodeError` 2.170799255907241e-7, `MaxInterpolatedError` 3.006273772143686e-7, `PriceAt` 80, 100, 125, `IntegrandAt` at `v` 0, 1, 10 for K 100, and every Monte Carlo price and error at 1 000 and 50 000 paths (at K = S0 and 50 000 paths 9.453264158579683). A change to any of them is an engine version bump (ENG-44).
- **LAB12-2 and LAB12-3** (O-07, measured in spec Q-039, *Plan*). At the defaults the worst node error over [70, 140] is 2.17e-7 (Simpson; bound 1e-6), the worst interpolated error over the 141 strikes 3.0e-7 (cubic; bound 1e-4); linear reaches 7.4e-4, the method's limit, shown by `try-linear`. Doubling N with eta fixed (node u at n 12 against node 2u at n 13 over the strike window) changes nothing: at the defaults LAB12-3 checks truncation only, since the log strikes are bit-identical.
- **Range.** `WindowNodes_HaveFinitePricesOverTheParameterCorners` builds all 64 corners of s0, rate, sigma, maturity, eta and damping at n 6, plus 8 grids at n 16 - the eta and damping corners crossed with all four model values high and all four low, the ends of the transform's scale - which hold every parameter's extreme in about 0.22 s. `TryNodePrice_FarNodeOverflow_IsFalseNotNaN` covers eta 0.01, damping 5; `NonFiniteGridPrice` is reached only through an internal seam (`Lab12Grid.WithoutPrice`).
- **Monte Carlo.** `Snapshot_DefaultsPooledMcWithinFourStandardErrorsOfAnalytic` pools seeds 0..3 (200 000 paths) and checks each of the seven prices within 4 standard errors of `CallPrice` (LAB12-4). `Lab12RunTests` also cover the stream, the refold without redrawing (`NormalsDrawn`), a snapshot at `Ready` folding nothing (`PathsRefolded`), the grid rebuilt only on a key change (`StripsComputed`), chunking, retarget and update sequences against a new run, and the range corners. Every test runs under a second (strips at n <= 12 except the doubling and range tests; runs at <= 50 000 paths except the pooled test). Measurements and reasoning are in the archived spec.

## Manual browser checks

- **Tests** (spec Q-040, *Acceptance*). Unit tests: `Lab12SessionTests` (hooks, the two levels, held
  axes, caps, the re-fold, Try this), `Lab12StageFrameTests` (the fill policy, the warm-model
  hand-over, the release morph), `Lab12ChartModelTests` (kind 14's packing and flags, subset and
  stride, off-chart nodes, floor count, the integrand under held axes, compact mode, buffer reuse),
  `Lab12ControlsTests` (the display ladder), `Lab12ReadoutRollTests`, `Lab12LinkNoticesTests`,
  `Lab12TextTests`, `StageLayoutTests` (kind 14, version 14), `ChartTitleWidthsTests`,
  `MethodologyTextTests`, `LabCatalogueTests`, `AboutTextTests`; the engine's `LabDefinitionTests`
  (Try this isolation). Host tests: `QuantBffHostTests.Lab12` (the page, paper, formulas, shared-model
  line, prerendered controls and charts, no playback bar, a query's state, the invalid-query notice,
  noscript, the Q badges, nonce, noindex and no cookie); `.HomeLabs` (listed after LAB11), `.Shell`
  and `.MethodologyAbout`. Spec Q-043 adds `Lab12TimingTests`, `Lab12TimingsTests` (substitute
  `TimeProvider`), `Step_NeverMeasuresTimings`, the timing readout and copy tests, the engine's
  `Lab12_WorkWarningLevelAndGridExponent_AreNStarValues` and the host tests
  `Get_Lab12_TimingsAreDashWithReasonInPrerender`, `Get_Lab12_TimingReadoutsCarryNoQBadge` and
  `Get_Lab12_AboveLevel_PrerendersDeterministicChartsWithoutMonteCarloAndCaption`.
- **Browser** (spec Q-040, *Review*, run by a measurement agent at round 1 and round 2): ui-check
  `lab12` passed 98/98; no sideways scroll at 320-1920 px in both themes; the integrand dots within
  0.11 px of the curve over every drag and release frame; no caption/tick overlap in 32 cases; the
  eta 1 caption identical on canvas and prerender. Determinism (rule 6) passed: prerender, WASM and
  reload string-identical at the defaults, `try-coarse-grid`, `try-few-paths` and n 16 with 200 000
  paths. No console error or CSP violation. The timing readouts (spec Q-043, *Review*): the dash with
  both reasons, the values after the view settles, a K\* move re-measures nothing, no sideways scroll at
  320-1920 px, no console error; Chromium only.
- **Found, not fixed** (review D7, pre-existing): typing an unchanged value leaves a `LabSlider` field
  ungrouped ("4096"); shared behaviour, a follow-up ([../status.md](../status.md), *Not yet implemented*).

## Current state

- ✅ The LAB12 page at `/labs/carr-madan-and-fft-pricing` (spec Q-040): server-rendered with its island prerendered as inline SVG, then live on the Canvas 2D stage through layout v14's Fourier kind - the FFT nodes against the analytic prices with the Monte Carlo reference, the error chart on a log axis, the integrand with its quadrature nodes and truncation point, the shared-model line, the panel with N shown as 2^n and rate and σ in percent, the grid facts and the readouts; listed in the catalogue, the Labs menu and About, with its card preview; Methodology (`StreamsLab12`, `FourierPricing`). Checked by host and unit tests and the spec's review round.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/carr-madan-and-fft-pricing`, `/es/labs/carr-madan-and-fft-pricing` and `/uk/labs/carr-madan-and-fft-pricing`; `Lab12TextEs`/`Lab12TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations. See [../lab-framework.md](../lab-framework.md), *Text in every language*.
- The LAB12 engine (spec Q-039): engine v1's LAB12 values and the LAB12 link keys are fixed.
- ✅ Timings and levels (spec Q-043): the four measured timing readouts (*Timings*), the `l12-` perf cases and N\*, the levels `WorkWarningLevel` 50 000 and `GridWarningExponent` 14 (DEC-379).
- ⏳ Residuals at x6 (DEC-379): the 50 000 paths flick, and the drags over their gates - see *Performance*.
- ⏳ Not yet measured: the ENG-62 reading of `l12-timings-n16`, medians of 3 for the one-run cases, `l12-memory-max`, non-Chromium browsers (*Performance*).
- Observations from the review, not defects: at the defaults the 225 drawn nodes hide the dashed analytic curve almost entirely; the error axis's decade ticks are uneven at some widths (a DS-20 end label plus a 3-decade step).
- ⏳ Follow-up: `LabSlider`'s field regroups only on a value change (review D7; [../status.md](../status.md)).
