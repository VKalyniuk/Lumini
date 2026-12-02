# LAB15 - Heston and stochastic volatility

What is implemented for LAB15, at `/labs/heston-and-stochastic-volatility`. Descriptive: the code wins. What every lab shares is in [../lab-framework.md](../lab-framework.md); the shell and hosting in [../frontend.md](../frontend.md); the map in [../README.md](../README.md). The engine is spec Q-067 ([archived](../../../Specs/archive/quant/Q-067-lab15-model-pricer-and-smile.md), `docs/Specs/archive/quant/Q-067-lab15-model-pricer-and-smile.md`; DEC-531..545 in [`docs/Quant/spec/07-decisions.md`](../../../Quant/spec/07-decisions.md)) and, for the Paths tab, spec Q-068 ([archived](../../../Specs/archive/quant/Q-068-lab15-model-paths.md), `docs/Specs/archive/quant/Q-068-lab15-model-paths.md`; DEC-546..560), each of which carries every member's shape in its *Contracts* and the measurements behind the numbers below. The page's Smile tab is spec Q-069 ([archived](../../../Specs/archive/quant/Q-069-lab15-page-smile.md), copy in its [copy file](../../../Specs/archive/quant/Q-069-lab15-page-smile.copy.md); DEC-561..566), whose *Review* carries the page's measurements; the Paths tab and the listing are spec Q-070 ([archived](../../../Specs/archive/quant/Q-070-lab15-page-paths.md), copy in its [copy file](../../../Specs/archive/quant/Q-070-lab15-page-paths.copy.md); DEC-581..588), whose *Review* carries the Paths measurements. The product rules are in `docs/Quant/spec/05-labs-quant-finance.md`, *LAB15 - Heston and Stochastic Volatility*, with the measured tolerances and reference points in its *LAB15 measured tolerances and reference points*.

## Page

- **The page** (spec Q-069). Quant.Bff's `Components/Pages/Labs/HestonAndStochasticVolatility.razor` has the literal
  route `/labs/heston-and-stochastic-volatility` (`Lab15.Slug`, DEC-448) and LAB12's page shape:
  title and description from `Lab15Text`, the static h1, the no-script notice, the island, Caveats;
  noindex, the per-request nonce, no cookie, no new CSP source. The paper header is `LabPaper` over
  `Lab15Text.Paper` (Heston 1993), plain text, no link, no language note. The page text is in en,
  es and uk (translation by recipe; `Lab15TextEs`, `Lab15TextUk`); the catalogue title, question and prerequisites (`CatalogueText.Lab15*`),
  Methodology's `StochasticVolatility` paragraph, rendered after `FourierPricing` (DEC-561), and its
  `StreamsLab15` paragraph, after `StreamsLab11` and before `StreamsLab12` (DEC-586), are in en, es
  and uk.
- **Listed** (DEC-33, DEC-449): `LabCatalogue.Built` has LAB15 after LAB11 and before LAB12 in
  `LabGroup.QuantitativeFinance`, hero query `v=1&s=3f9a01c2` (Smile); the catalogue card, the Labs
  menu and About's *Available now* name it. The card preview, `Lab15Preview` (`LabPreview`'s
  `case Lab15.Id`), draws the Smile tab's compact kind as a still, never the paths.
- **Per lab**, in `Labs/Lab15HestonAndStochasticVolatility/`: `ILab15Computation` (beyond
  `ILabComputation`, the drawn paths' `Spot(path, step)`, `Variance(path, step)` (v⁺) and
  `ReachedZero(path)`, read only on Paths below `Lab15Snapshot.Paths.DrawnPathCount`, as
  `ILab10Computation`'s Hedging ones), `Lab15RunComputation`, `Lab15Result`, `Lab15Session`,
  `Lab15StageFrame`, `Lab15ChartModel` (with `Lab15Axes`), `Lab15PathsChartModel` (the Paths kind and
  `Lab15Axes`' Paths group), `Lab15Controls`, `Lab15LinkNotices`, `Lab15ReadoutRoll` and the
  components `Lab15Lab` (the `ILabStage`), `Lab15ModelLine`, `Lab15Panel`, `Lab15Stage`,
  `Lab15StageSvg`, `Lab15StageLegend`, `Lab15Readouts`, `Lab15Feller`, `Lab15WhatYouSee`,
  `Lab15TheoryBlock` and `Lab15Preview`, on Q-019's contract (DEC-113). Text is `Text/Lab15Text` and
  `Formulas.Lab15*` (the SDEs, Heston's price, Lewis's integral).
- **Shared-model line** (FIN-05, FIN-03): `Lab15ModelLine`, directly above the stage as its heading,
  after the Q badge: "European call prices · Heston model under Q, no dividends · S₀ = … · r = … % ·
  v₀ = … · θ = … · κ = … · ξ = … · ρ = … · T = … year(s)", from `Session.Parameters`, so it follows a
  drag. The Q badge is also on the two small charts' headings and the readouts heading (DEC-563).
- **Tabs** (`LabTabs`, Q-035's mechanics): "Smile" then "Paths", Smile the default, the key `tab`;
  the shared model sliders above the tabs, Paths' own controls only on Paths. Smile has no progress
  (Q-032: no playback bar or shortcuts); Paths has progress, unit one path, 1x = 100 paths/s
  (`Lab15Session.PathsPerSecond`), its own `t`. A tab change cross-fades and pauses playback; Paths'
  progress is remembered across switches, 0 and ready on a first entry, never playing (DEC-266,
  DEC-304). `Lab15Session.TryThisOffered` is the active tab's items (DEC-274): Smile's five, Paths'
  `try-variance-hits-zero` (xi 1, kappa 1 at the default paths, ends at *End*); there is no
  `try-few-paths`. `Lab15Controls` labels the keys not on the panel (DEC-564).

### The session and the fill

- **Items and caps.** Smile has 41 work items: the 40 maturity items (smile and term structure),
  then the surface; `SizeOf` is 41. The caps count path-steps on both tabs (*Paths: level and
  caps*); a Smile item weighs `Lab15Session.SmileItemWeight` = `PreviewItemsPerFrame / 40` = 500
  path-steps (`ItemsPerUnit` on Smile, as LAB10's `HedgeItemWeight`), so the preview cap allows the
  40 maturity items and the hold cap 100, at least the 41. `SmileWorkWarningLevel` =
  `Lab15Run.SmileMax * SmileItemWeight` = 20 500 path-steps, below the Paths level, so Smile always
  fills completely before live. `Lab15RunComputation.Fill` passes the run `maxItems /
  SmileItemWeight` on Smile and `maxItems` on Paths.
- **The fill ceilings** (DEC-565, DEC-566, DEC-591). `Lab15RunComputation.Fill(target, maxItems)` calls the
  run's complete `Fill` when `maxItems` is `int.MaxValue`, else the ceiling overload with
  `Lab15Session.DragCharacteristicFunctionsPerFrame` = 500 phi-equivalents while
  `ILab15Computation.IsMoving` and `ReleaseCharacteristicFunctionsPerFrame` = 4 000 otherwise (tests
  inject both through the constructor). The session keeps `IsMoving` equal to `IsContinuousMove`
  through `OnMoveStarting`, `OnMoveEnded` and `OnOpened`; Paths ignores both. A frame may end inside an
  item and a frame that finishes no item is legal. A ceiling fill that finished an item does not start
  the surface, so a model drag never computes it; spec Q-071, rules 7 and 15, records the values.
- **Held panels** (DEC-531 as amended). `Lab15ChartModel` keeps the last complete smile, term
  structure and surface: `HoldsSmile` (`Ready` < 40) draws all three from the held ones, so the page
  never mixes maturities from two parameter sets; `HoldsSurface` (`Ready` < 41) draws the held
  surface. During a continuous move (`markHeld: Session.IsContinuousMove`) they are marked: the
  layout's `SmileFlagSmileHeld` and `SmileFlagSurfaceHeld` set and TagKind `None`; a discrete change
  leaves panels behind unmarked, with DEC-46's Updating tag past 1 s. `Lab15StageFrame` overrides the
  base's protected `IsBehind(model)` hook with `HoldsSurface && !MarksHeldSurface`. At the defaults
  the ceiling fills the 40 maturity items over several frames, so a model drag shows the smile and
  term structure held between refreshes.
- **Axes** (as LAB11). x is fixed at K/S₀ 0.7..1.4. The volatility axis
  (`Lab15ChartModel.AxesFor(parameters, snapshot, surface)`) is the union of the smile's and the
  drawn surface's volatility ranges with √θ and √v₀, padded by 10 % of its span at each end, rounded
  out to whole percent, never below 0, widened by 1 % at each end when it rounds to nothing,
  10..30 % with no defined value (NoData). A model drag holds the
  drag-start axes in `HeldAxes`; the release clears them and asks for a morph (DS-12). Transitions:
  the eight model parameters and a preset morph, the seed and the tab cross-fade, `kstar`, `paths`,
  `steps` and a drag ask for none; under reduced motion every change jumps.

### Paths: level and caps

- **Work** (path-steps): `WorkTotal` on Paths is `paths x StepCount` (`Lab15.StepCount(T, steps)`,
  the total), one item one path-step; `SizeOf` is `paths`, `ItemsPerUnit` `StepCount`, exact.
  `Lab15.PathsWorkWarningLevel` = 25 200 (100 x 252, measured at x6) and `Lab15.DefaultPaths` = 100,
  a constant expression over the level (DEC-581); steps 252, T 1. Above the level (DEC-54) Paths
  draws no path, the spot plot shows `LabText.AboveLevelCaption` (flag `HestonPathsFlagHasCaption`),
  the Monte Carlo price, its SE, the error in SEs and the zero share are "—" with
  `LabText.AboveLevelReason` before live and `LabText.Computing` once live; the semi-closed form and
  Feller show. `Lab15Text.PathsWorkWarning` sits under paths, muted, never blocking (DEC-587).
- **Caps** (`Lab15Session`, path-steps, both tabs): `PreviewItemsPerFrame` 20 000,
  `HoldItemsPerFrame` 50 000, `RefillItemsPerFrame` = hold (unused: a release is never AfterMove).
  `Open` and `FromLink` take the level and the preview cap (`PreviewItemCap`), which tests inject;
  the island's `FillPolicy` uses `session.PreviewItemCap`.
- **Fill** (DEC-583, DEC-46). A drag of v0, theta, kappa, xi or rho previews `PreviewPathCount` =
  `min(50, paths, floor(PreviewItemCap / StepCount))` paths per frame (`ProvisionalUnitLimit`),
  tagged "Preview: first {N} of {paths} paths", refilled on release, while N is at least
  `min(10, paths)`, else holds; N falls below 10 only above StepCount 2 000, so within the ranges
  (at most 1 512) a model drag never holds. `maturity`, `steps` and `paths` hold; `kstar`, `s0` and
  `rate` are continuous and re-simulate nothing (Q-068 R2).
- **Transitions on Paths** (DEC-582): s0, rate and the variance parameters morph, maturity, steps and
  the seed cross-fade, paths grows, `kstar` asks for none; every Paths axis is held during a
  continuous drag (`OnMoveStarting`) and morphs on release, except after a `kstar` drag; the zero
  highlight takes its new value at a morph's end.

### The stage

Layout v17's smile kind (`StageLayout.KindSmile` = 17, `lab-stage/kinds/smile.js`; see
[../lab-framework.md](../lab-framework.md), *The smile kind's table*):
- **Smile** (main plot): x K/S₀ over [0.7, 1.4], y in percent; three `theory`-role lines, T solid,
  T/2 dashed, T/4 dotted, each labelled at its curve's end (labels spread in the ends' vertical
  order); gaps where undefined; a dashed vertical at 1 labelled "at the money"; dots at 0.9 and 1.1
  on the T line, the skew readout's points.
- **Term structure** (small, left): the 40-point at-the-money line over (0, T], a labelled dashed
  horizontal at √θ, a labelled dot at (0, √v₀).
- **Surface** (small, right): the 20 x 29 cells on the heat ramp over the volatility axis with the
  colour bar, masked cells hatched, the caption counting the cells without implied volatility.
- The small pair sits side by side from 768 px, as LAB12; compact mode draws the three smiles only.
- **Held tags**: a held panel is drawn at alpha x 0.45 (`HeldSurfaceAlpha`; lines and markers, or
  cells and hatch, not axes or heading) with its own tag at its plot's top right by core's
  `drawPlotTag`, from the canvas's `data-tag-*-held-wide` attributes, `data-tag-held-narrow` below
  768 px ("Updates on release"); canvas only, never in compact mode, not in `Lab15StageSvg`, never
  announced. It clears on the frame the panel's data is complete.

### The Paths stage

Layout v18's Heston paths kind (`StageLayout.KindHestonPaths` = 18, `lab-stage/kinds/heston-paths.js`;
see [../lab-framework.md](../lab-framework.md), *The Heston paths kind's table*), packed by
`Lab15PathsChartModel`; `Lab15StageFrame`, `Lab15StageSvg`, `Lab15Readouts` and `Lab15ReadoutRoll`
branch on `Session.Tab`. No compact mode (the card is Smile's).
- **Spot paths** (main plot): x "Time t (years)" over [0, T]; y "Spot S" over `SpotMin..SpotMax`, the
  0.5 % and 99.5 % quantiles of the lognormal at `Lab15PathsRun.ReferenceVolatilityFor`, from
  parameters, paths clipped at the edges; the first 50 paths in the `empirical` role at low alpha, a
  path whose variance reached 0 in `highlight`. Each path is packed at `Lab06ChartModel.GridFor
  (StepCount)` (at most 800 points); the SVG thins it with `SvgPointIndices`, and its three charts
  share one title column.
- **Variance paths** (small, full width, Q badge): y over [0, `VarianceMax`], the larger of 4 θ,
  2 v₀ and the drawn paths' largest v⁺ (data-driven), a dashed `theory` line at θ "θ long run".
- **Terminal distribution** (small, Q badge): x ln S_T over `LogTerminalRangeFor`; the 40-bin
  histogram over all paths up to `DensityMax` = 1.1 x the larger of the tallest bar and the density
  peak (DEC-73, DEC-584), the dashed normal density at the reference volatility; LAB08's below and
  above counters; the strike line at ln K, pinned at the nearer edge as "◂ K" or "K ▸" when outside.
- **Axes** (`Lab15Axes`' Paths group, from `Lab15Theory.For` and Q-068's static ranges before a
  snapshot): only `VarianceMax` and `DensityMax` read the snapshot and may rescale during playback
  and a fill.

### Panel and readouts

- **Panel** (`Lab15Controls`, in definition order): S₀ step 1; r step 0.1 in percent (scale 100,
  DEC-396); v₀ and θ step 0.0025, typed and shown as variances (four decimals) with
  `LabSlider.SecondaryText` "≈ … % vol" (√v x 100, one decimal; one cached delegate, DEC-452); κ
  step 0.1; ξ step 0.01; ρ step 0.05; T step 0.05. On Smile the eight model sliders are continuous.
- **Paths controls** (`Lab15Panel`, only on Paths): "Check strike K/S₀" 0.50..2.00 step 0.01 with
  the strike beside it; "Monte Carlo paths" on `Lab15Controls.PathsLadder` 100 .. 20 000; "Steps per
  year" on `StepsLadder` 12, 52, 126, 252, 504 with `Lab15Text.StepsRungName` beside the value. An
  off-rung `steps` within 12..504 is kept as a bare number, the link unchanged, an arrow key moving
  to the next rung (DEC-585). `LabWorkWarning` under paths above the level.
- **Readouts** (`Lab15ReadoutRoll`, the Q badge on the heading): the at-the-money implied volatility
  at T and the skew at T, IV(0.9 S₀) − IV(1.1 S₀) in signed percentage points; an undefined value is
  "—" with `NoImpliedVolatility`'s message. Last, `Lab15Feller` (LAB15-4), with no badge of its own:
  "2κθ = … vs ξ² = …" and whether the Feller condition holds; it never clamps or warns a control.
  `PhoneStrip`: ATM, skew, Feller.
- **ATM hold** (DEC-590). While a Smile snapshot has no smile, the ATM readout holds its last value on the skew's own condition (`Lab15ReadoutRoll.Set`), shown provisional ("≈", muted); with no last value it shows "—" without "≈". It reads nothing from the theory while held, `CanBeProvisional` is true for it so the readout and the phone strip reserve the "≈" width, and at `Smile` it tweens to the final value. Paths is unchanged.
- **Paths readouts** (one Q-badged block, FIN-05): "Monte Carlo price at K" ± SE beside
  "Semi-closed-form price at K" (no error bar), "Error in standard errors" (`Lab15Text.PayoffsNoSpread`
  at SE 0), "Paths whose variance reached 0" in percent, then `Lab15Feller`. A nonzero
  `CheckTruncationBound` is a separate muted line, `Lab15Text.QuadratureBound`, hidden at 0 or below
  the price's precision (DEC-588). `PhoneStrip`: Monte Carlo ± SE, semi-closed form, zero share.

## Engine

### Files and types

- **Folder.** `src/Quant/Kmg.Lumini.Quant.LabEngine/Labs/Lab15HestonAndStochasticVolatility/`, namespace `.Labs`, one file per type: `Lab15` (ids, `Slug`, `PathsStreamName` "paths", `ProgressUnit` "path", the grid constants `SmileStrikeCount` 57, `TermPointCount` 40, `SurfaceStrikeCount` 29, `SurfaceMaturityCount` 20, `MoneynessLow` 0.7, `MoneynessHigh` 1.4, `ImpliedPriceFloor` 1e-9, `TruncationFloorMultiple` 1000, the Paths constants `DrawnPathCount` 50, `TerminalBinCount` 40, `PathsWorkWarningLevel`, `StepCount(T, stepsPerYear)`, `Definition`, presets, Try this), `Lab15Tab`, `Lab15Parameters`, `Lab15Model` (internal), `Lab15Quadrature` (internal), `Lab15Heston` (internal), `Lab15Nodes` (internal, with its stepping `Lab15Nodes.Builder`), `Lab15GridSetHolder` (internal), `Lab15ImpliedVolatility` (internal, the out-of-the-money inversion shared by theory and smile), `Lab15Theory`, `Lab15Smile` (with its stepping `Lab15Smile.Builder`), `Lab15Surface` (with `Lab15Surface.Builder`, internal), `Lab15Run`, `Lab15Snapshot`, `Lab15PathsRun`, `Lab15PathsSnapshot`. Shared at the LabEngine root: `BlackScholes.Price` and `BlackScholes.TryImpliedVolatility` (spec Q-033, unchanged) and the reason **`UndefinedReason.NoImpliedVolatility`** (in `UndefinedReason.cs`). `System.Numerics.Complex` carries phi.
- **Stepping builders** (spec Q-071, rules 1, 5, 6, 13). `Lab15Nodes.ForGrid` and `ForStrike` are `Lab15Nodes.Builder` run to completion: `Step(budget)` evaluates the tail checks one phi each, then whole 16-phi panels, writing each node at the index `p * 16 + j`, so any budget sequence builds the same set bit for bit. `Lab15Smile.Builder` runs an item's node-set steps, then (items 10, 20, 40) its 57 strike sums in chunks, then the term point; `Lab15Surface.Builder` computes surface rows in strike chunks; `Lab15Smile.ComputeNext` and `Lab15Surface.For` are those builders run to completion. `Lab15GridSetHolder` owns, per grid key, the unit-spot model, T and the T grid set (or its builder), so smile item 40 and the theory's `AtmVolatility` build it once. The test-only `Lab15V1Reference` (in the LabEngine unit tests) is a frozen copy of the unsplit node-set build and phi.
- **Model.** `Lab15Model` (S0, r, v0, theta, kappa, xi, rho) is the model part of `Lab15Parameters`; with `Spot` 1.0 it is the grid cache key. Rates and variances are fractions in code and in the link.
- **Accessors.** Every grid accessor throws `ArgumentOutOfRangeException` outside its index range, is O(1) and allocates nothing: every `Estimate` is built once in `For` and returned as stored. An undefined value is an `Estimate.Undefined` with a reason, never `NaN`.
- **Determinism.** Fixed index order in `double`, no fused multiply-add, no `Parallel`. No LAB15 Smile value depends on the seed or on a Paths or View key (LAB15-5, FIN-04). Every formula below - phi, the quadrature, the node sets, the grids - is engine v1 (ENG-44): changing one changes values and bumps the engine version.

### Characteristic function and price

- **phi** (`Lab15Heston.CharacteristicFunction`) of `X = ln(S_T / F)`, `F = S0 e^{rT}`, the "little trap" form (Albrecher, Mayer, Schoutens and Tistaert 2007) computed cancellation-free: `a = i u + u^2`, `b = kappa - rho xi i u`, `d = Complex.Sqrt(b^2 + xi^2 a)` (principal root), `p = b + d`, `g = -xi^2 a / p^2`, `e = exp(-d T)`, `q = g (1 - e) / (1 - g)`; `C = -kappa theta T a / p - (2 kappa theta / xi^2) Log1p(q)`, `D = -a (1 - e) / (p (1 - g e))`, `phi(u) = exp(C + D v0)`. The difference `b - d` is never formed (it is `-xi^2 a / p`), and `1/xi^2` multiplies only `Log1p(q) = O(xi^2)`. `Lab15Heston.Log1p` for complex `q = x + i y` is `(0.5 log1p(x(2 + x) + y^2), atan2(y, 1 + x))`, the real `log1p(t)` is `t` when `1 + t == 1`, else `Math.Log(1 + t) t / ((1 + t) - 1)` (Goldberg 1991); never `double.LogP1`. Where kappa - rho xi <= 0, g is singular only at u = -i, which the pricer never evaluates (its nodes are `u_j - i/2`).
- **Unchanged by spec Q-071** (rule 4): no per-phi change; the formulas above, `Complex.Sqrt`, `Complex.Exp`, division and `Log1p` stay as they are, and the stepping builders run the same operation sequence per phi.
- **Price** (`Lab15Heston.CallPrice`, `CallPrices`): Lewis's single integral, `C(K, T) = S0 - J`, `J = (sqrt(F K) e^{-rT} / pi) int_0^inf Re[e^{i u ln(F/K)} phi(u - i/2)] / (u^2 + 1/4) du`.
- **Node sets** (`Lab15Nodes`, immutable). One set per (model, T, k-hat, K_hi): `ForGrid` uses k-hat = max(|rT - ln 0.7|, |rT - ln 1.4|) and K_hi = 1.4 at unit spot, covering every smile and surface strike; `ForStrike` uses k-hat = |ln(F/K)| and K_hi = K. With `s = sqrt(vbar T)`, `vbar = theta + (v0 - theta)(1 - e^{-kappa T})/(kappa T)` (`Lab15Heston.AverageVariance`), the width is `h = min(12/k-hat, 4/s)` (`OscillationWidth`, `DecayWidth`; 12/k-hat is infinite at k-hat 0); breakpoints `0, 1/2`, then `b_{n+1} = b_n + min(b_n, h)`. After each breakpoint b the tail check `(sqrt(F K_hi) e^{-rT} / pi) |phi(b - i/2)| / b` (non-finite counts as infinite) stops the set at `<= 1e-14 S0` (`TailTolerance`; truncation bound E = 0) or at 512 panels (`MaxPanels`; E = the last tail check, in price units). Each panel gets the 16-point Gauss-Legendre table of `Lab15Quadrature` (17-digit literals on (0, 1)). `CharacteristicFunctionCount` is nodes plus tail checks: at most 512 x 17 = 8 704 per set.
- **Clamp** (`Lab15Heston.CallPriceOf`, the internal seam). A price outside `[max(S0 - K e^{-rT}, 0), S0]` by at most 1e-10 S0 is clamped into it; further outside it is returned as computed and its implied volatility is undefined, never silently clamped. LAB15-2's bounds hold for every price whose set has E = 0 (DEC-533).
- **Measured** (corner sweep against 30-digit mpmath references; T in {0.0025, 0.1, 3}, v0 and theta in {0.0025, 0.25}, xi in {0.01, 1.5}, rho +-0.95, kappa in {0.1, 10}, K/S0 0.5..2, S0 10 and 300): prices with E = 0 within 7.9e-16 S0, outside the no-arbitrage interval by at most 3.6e-16 S0; 0 of 424 capped prices (all at v0 0.0025, xi 1.5) beyond E, worst error/E 2.7e-2; LAB15-2's reference points within relative 1.3e-11, none capped; phi within 2.2e-16 at T 3, kappa 10, xi 0.01, theta 0.25 (the cancelling form: 1.1e-10).
- **Black-Scholes limit** (LAB15-1). At xi 0.01, rho 0, v0 = theta, T 1 the price is within 3e-6 S0 of `BlackScholes.Price(Call, S0, K, T, r, sqrt(v0))`; measured worst 2.39e-6 S0 at K/S0 1.0375 (O(xi^2)).

### Implied volatility, smile and surface

- **Inversion** (`Lab15ImpliedVolatility`). The out-of-the-money price comes from J directly: for `K <= F` the put `K e^{-rT} - J`, else the call `S0 - J` (the same J, parity by construction), inverted by `BlackScholes.TryImpliedVolatility`. Undefined with `NoImpliedVolatility` when that price is below max(1e-9 S0, 1000 E), E being the bound of the set that priced it (DEC-533), or when the inversion fails (outside its no-arbitrage interval or its bracket [1e-4, 5]).
- **Grids.** `Lab15Smile`: `Moneyness[i] = (56 + i) / 80.0` (57, node 24 exactly 1.0, nodes 16 and 32 are 0.9 and 1.1), maturities T/4, T/2, T (3 x 57 volatilities); `TermMaturities[j-1] = T j / 40` (j = 1..40) with `TermVolatility(j)` at K = S0; `Skew` = IV at 0.9 S0 minus at 1.1 S0 at T (undefined with `NoImpliedVolatility` when either is); `AtmVolatility`; `UndefinedCount`; `VolatilityRange` over defined values (null when none). `Lab15Surface`: `SurfaceMoneyness[i] = (28 + i) / 40.0` (29) at `SurfaceMaturities[j-1] = T j / 20` (the even term maturities), built from the smile's even-j grid sets with no new phi.
- **Unit spot.** Every grid value, `Lab15Theory.AtmVolatility` and `Lab15Theory.ImpliedVolatility` (at moneyness strike / Spot) are computed at S0 = 1 with strike = moneyness, so they are the same doubles for every S0 (`Smile_DoesNotDependOnSpot`); the ATM grid value equals `Lab15Theory.AtmVolatility` exactly. Prices (`CallPrice`, `CheckPrice`) stay at the actual S0.
- **Theory** (`Lab15Theory.For`, on demand on both tabs). `FellerLeft` 2 kappa theta, `FellerRight` xi^2, `FellerHolds` (left >= right; a violation is allowed, nothing is clamped, DEC-452); `CheckPrice` at `CheckStrike` = S0 x `kstar`, maturity T, with `CheckTruncationBound` its set's E; `AtmVolatility`; `AverageVariance`; `CallPrice(strike, maturity)` and `ImpliedVolatility(strike, maturity)` validate strike > 0 and maturity in [0.0025, 3]. At most 8 704 phi per call.

### Work items, cache and updates

- **Smile run** (`Lab15Run`, the run member pattern; a lab without progress, staged). `Max` 41 (`SmileMax`; `SmileMaturityItemCount` 40): items 1..40 are the term maturities in j order, each building one node set and its strike sums - for even j a grid set (also the smile rows at j = 10, 20, 40, the surface and the term point), for odd j a `ForStrike` set at K = S0 (the term point only), 211 strike sums in all; item 41 is the surface (580 sums and inversions, no phi). `Snapshot.Smile` exists from `Ready` 40, `Snapshot.Surface` at 41, all or nothing: a partial item is invisible. Item 41 is staged by surface row (`Lab15Surface.Builder`).
- **phi counts** (as the code produces them; `Lab15RunTests`). 7 973 phi over the 40 maturity items at the defaults (about 199 each), at most 8 704 per item (512 panels x 17); at the worst capped corner (v0 = theta 0.0025, kappa 0.1, xi 1.5, rho -0.95) 31 of 40 items cap at T 3 (325 567 phi at r -0.02), about 212 640 at T 0.1.
- **Steps and cost.** A step is the unit a budget stops between, counted in phi-equivalents: a node-set step is its phi, a strike sum over n nodes with its inversion costs `(n + 130) / 60` (`Lab15Run.StrikeFixedCost`, `StrikeNodesPerCharacteristicFunction`), and every step is at least one tail check, one panel or one sum.
- **Fill.** `Fill(target, maxItems)` has no ceiling and finishes whole items; `Fill(target, maxItems, maxCharacteristicFunctions)` stops between steps once the call has spent at least that many phi-equivalents, so an item may stay unfinished between calls; its first step always runs. `Ready` advances only when an item finishes and `maxItems` counts finished items. DEC-566 holds: with a ceiling, a call that finished another item does not start the surface, and a call that begins on a surface in progress continues it. A negative `target` or `maxItems`, or a ceiling that is not positive, throws `ArgumentOutOfRangeException`. Any chunking and any ceiling give the same values.
- **Theory and the T grid set.** `Lab15Theory.CheckPrice`, `CheckTruncationBound` and `AtmVolatility` are computed on first read and memoized; the Feller members and `AverageVariance` stay eager. `Lab15Run` keeps one theory per key (actual-spot model, maturity, check strike), returned by every snapshot while the key is unchanged and shared with the Paths run. One `Lab15GridSetHolder` per grid key is shared by smile item 40 and the theory (`Lab15Theory.Of(parameters, holder)`), so the T grid set is built once; an `s0`-only change evaluates no grid phi, and a key change drops the holder with the smile and surface. A partial item is discarded on a grid-key change, kept on any other update. Internal counters `GridSetsBuilt` and `TheoriesBuilt` let tests see the sharing.
- **Grid cache.** The run caches the last `Lab15Smile` and `Lab15Surface` keyed by (`Lab15Model` with `Spot` 1.0, T), compared by exact `double` equality; internal counters `SmilesComputed`, `SurfacesComputed` and `CharacteristicFunctionsComputed` count the work for tests.
- **Updates** through `Retarget`: a model key other than `s0` sets Smile `Ready` 0 (a cache miss); `s0` updates only `Theory`; `kstar`, `paths`, `steps`, `tab` and the seed change nothing on Smile. After any sequence the run equals a new run with the final inputs. The cached smile and surface, and the theory, are shared while their key is unchanged.
- **Paths tab.** Its sub-run is `Lab15PathsRun` (below); `Max` is `paths`, and the sub-run keeps its `Ready` across tab switches.

### Paths run: streams, scheme and storage

- **Type.** `Lab15PathsRun` (`sealed class`, mutable, single owner; the run member pattern, as `Lab10HedgeRun`): the path is the progress unit, the path-step the work item. `Max` = `paths`; `StepCount` = `Lab15.StepCount(T, steps)` = `Math.Max(1, (int)Math.Round(steps * T, MidpointRounding.AwayFromZero))`, arguments validated before the cast (T <= 0, non-finite T or steps < 1 throw), at most 1 512 within the ranges; `TimeStep` = T / `StepCount`. `Lab15Run.PathsRun` (`Lab15PathsRun?`) is a passthrough that never throws: null before the first Paths retarget, then the Paths sub-run, the same instance across Smile updates (as `Lab10Run.HedgeRun`); the page's adapter throws on null, as `Lab10RunComputation`. `Lab15Snapshot.Paths` is non-null on the Paths tab at every progress (an empty prefix at 0), null on Smile.
- **Streams.** Path `i` (0-based) uses `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed, Lab15.Id, Lab15.PathsStreamName), (ulong)i))` (LAB07's per-item pattern) and draws per step `n` first `Z1 = NextNormal()`, then `Z2 = NextNormal()` (draws `2n` and `2n + 1`). No model parameter enters a draw, so `paths` is prefix-stable and a path's draws are prefix-stable in `StepCount`; a `maturity` change re-simulates over a different count with the same draws (ENG-12), `steps` is Structure (ENG-15).
- **Scheme: full-truncation Euler** (Lord, Koekkoek and van Dijk 2010) in log price, with `dt = TimeStep`, `v+ = Math.Max(v, 0)`, `W = rho Z1 + sqrt(1 - rho^2) Z2`: `Y_0 = 0`, `Y_{n+1} = Y_n + (-v+/2) dt + sqrt(v+ dt) Z1`, `v_{n+1} = v_n + kappa (theta - v+) dt + xi sqrt(v+ dt) W`, `v_0 = v0`. The log price is pinned as `x_n = ln S0 + r (n dt) + Y_n`, the same float expression in a new run and in an update (ENG-03 bitwise): `Y` depends only on v0, theta, kappa, xi, rho, dt and the draws, so `s0`, `rate` and `kstar` are a re-transform of the stored `Y`, never a re-simulation. `v` may go below 0; only `v+` enters the next step. A path *reached 0* when some `v_n <= 0`, n >= 1. `Variance(path, step)` returns `v+`; `Spot(path, 0)` is `S0` exactly. The scheme and the order of draws are engine v1 (ENG-44).
- **Stored state.** Per path `Y_T` and the zero flag (`double[]`, `bool[]`, at most 20 000, 180 KB), and the full `Y` and `v+` of paths 0..`Lab15.DrawnPathCount - 1` (50 x (`StepCount` + 1) x 2 doubles, at most 1.2 MB). Normals are not stored: every normal at the corner would be about 484 MB, beyond ENG-65's 256 MB, so a re-simulation redraws them from the stream. `Spot`, `Variance` and `ReachedZero` are O(1), allocation-free, valid for `path < min(50, Ready)` and `0 <= step <= StepCount`, and throw `ArgumentOutOfRangeException` outside; the snapshot shares no array out (`DrawnPathCount` = min(50, `Prefix`)), as `Lab08Run`.
- **Work level.** `Lab15.PathsWorkWarningLevel` = 25 200 path-steps (100 x 252, measured at x6, spec Q-070) is the level above which the page shows the work notice (ENG-63), and `Lab15.DefaultPaths` = 100 sits at it (DEC-581); see *Paths: level and caps*.

### Paths run: check, histogram and updates

- **Check.** Payoff `D_i = e^{-rT} max(e^{x_T,i} - K, 0)`, `K = CheckStrike`; `CheckEstimate` the mean over paths `0..k-1` and `CheckStandardError` sample SD / sqrt(k), folded in index order with `RunningStatistics`; `CheckPrice` = `Theory.CheckPrice` (the Paths run's theory comes from `Lab15Run` through `Lab15PathsRun.Unfilled(parameters, seed, theory)` and `Retarget(parameters, seed, theory)`, so the Paths tab builds no second theory; a stand-alone `Lab15PathsRun` builds its own, and the internal `TheoriesBuilt` counts them), `CheckError` = |estimate - `CheckPrice`|, `CheckErrorInStandardErrors` their ratio. Undefined: at k = 0 the estimate and the error (`NeedsAtLeastObservations(1)`); at k <= 1 the standard error and the ratio (`NeedsAtLeastObservations(2)`); the ratio also when the standard error is 0 (`NoSpread`). `ZeroVarianceShare` = flagged paths / k, undefined at k = 0.
- **Folds and refolds.** `Fill` keeps the running fold and the running histogram for the ready prefix; a snapshot below `Ready` refolds the prefix from the stored `Y_T` (O(k)), as `Lab12Run`. A fold made stale by `kstar`, `s0` or `rate` is refolded over `0..Ready` at the current inputs, by the next `Fill` before it extends or once by a snapshot at `Ready`, which keeps it as the running fold. Refolded paths count in the internal `PathsRefolded`, never in `ItemsComputed` (path-steps).
- **Fill.** `Simulated` (internal) counts the paths whose stored `Y_T` is valid for the current seed, model and structure (`Ready <= Simulated`). `Fill(target, maxItems)` simulates whole paths only (`Lab08Run.Fill`'s rule): paths below `Simulated` are refolded at 0 items; from `s = max(Ready, Simulated)`, `stop = s + min(end - s, maxItems / StepCount)`, and a path that does not fit is not started (`maxItems < StepCount` computes nothing). Any chunking gives the same values.
- **Updates** through `Retarget`; after any sequence the run equals a new run with the final inputs. `v0`, `theta`, `kappa`, `xi`, `rho`, `maturity`, `steps` or the seed: `Ready` and `Simulated` 0, re-simulated from path 0. `kstar`, `s0`, `rate`: `Ready` kept, the fold (and for `s0`, `rate` the histogram) refolded in O(k). `paths` grown: `Ready` kept, paths up to `Simulated` refolded, beyond simulated. `paths` shrunk: `Ready = min(Ready, paths)`, fold and histogram rebuilt over the new prefix, `Simulated` kept for a regrow. `tab`: nothing.
- **Terminal histogram** (`LogTerminal`, a copy). `ReferenceVolatility` = `Theory.AtmVolatility`, or `sqrt(AverageVariance)` when that is undefined; `LogTerminalRange` = `m +- 4 sigma_ref sqrt(T)`, `m = ln S0 + (r - sigma_ref^2/2) T`, with `Lab15.TerminalBinCount` (40) equal bins, values outside in the below/above counts. The range moves only with model parameters, never with progress, and is strictly increasing within the ranges, so no fallback is reachable. Both are public statics, `Lab15PathsRun.ReferenceVolatilityFor(Lab15Theory)` and `LogTerminalRangeFor(Lab15Parameters, Lab15Theory)`, so the page builds its axes before any run; the snapshot returns the same values. `LogTerminalDensityAt(x)` is the normal density with mean `m` and SD `sigma_ref sqrt(T)`, doc 05's Black-Scholes comparison. Below `Ready` the histogram is rebuilt from the stored `Y_T` over the prefix (O(k + bins)).
- **Measured at the defaults** (K\*/S0 1, T 1; spec Q-068's *Review*: numpy, 10^6 paths, common random numbers, against the 9.242521074 semi-closed form). The check price's bias is -0.0055 at 252 steps (-0.0038 at 63, -0.0056 at 504), within LAB15-3's SE 0.0184 (payoff SD 11.608 / sqrt(2 000) / sqrt(200)); the scheme's own bias at 252 against 504 is about 1e-4. The zero share is about 1.7% at 252 steps (4.9% at 63, 1.0% at 504).

### Link, presets and Try this

Keys in order: `tab` (View choice, `smile` default, `paths`), `s0`, `rate`, `v0`, `theta`, `kappa`, `xi`, `rho`, `maturity` (Model, both tabs), `kstar` (Model, Paths), `paths` (Size), `steps` (Structure); ranges and defaults are doc 05 LAB15's tables. No `AppliesWhen`, so a tab switch loses nothing (DEC-271); `ProgressMaxOf` is null on `smile` and `paths` on `paths`, so `t` is written only on Paths. `s0` and `rate` equal LAB10's keys; `maturity` is 0.1..3. No constraint or product limit; default seed `3f9a01c2`. An out-of-range value falls back to the default and names the key (ENG-42). Presets set `v0`, `theta`, `kappa`, `xi`, `rho` only; Try this sets its values over the defaults, keeps the seed, uses tab `smile` unless it says `tab paths`, with `ProgressDirective.End` on Paths items and `Keep` on Smile items (DEC-532). Ids and values are doc 05's tables.

## Engine tests

- **Tolerances** (spec Q-067, *Acceptance*). Doubles at relative 1e-12 (absolute 1e-12 near zero); goldens from this implementation at 1e-12; LAB15-2's references at relative 1e-6. **References**: 16 parameter sets (the defaults, the four presets, 11 one-key corners) at K/S0 0.7, 1, 1.4, keeping prices of at least 1e-6 S0, from an independent mpmath script (60 digits, P1/P2 over the little-trap function, tanh-sinh) anchored on Fang and Oosterlee 2008; the phi references (30 digits) from mpmath on the original little-trap form. The script is not committed; its values are cited in the test headers.
- **Goldens** (engine v1, defaults S0 100, r 0.03, v0 = theta 0.04, kappa 2, xi 0.3, rho -0.7, T 1): `CallPrice_Defaults_MatchesPinnedV1GoldenValues` at K 70, 85, 100, 115, 140 (at the money 9.24252107395911); `Smile_Defaults_MatchesPinnedV1GoldenValues` pins smile, term and surface values (ATM at T 0.19558000760970137). A change to any of them is an engine version bump (ENG-44).
- **Files** in `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`: `Lab15HestonTests` (phi at 0 and -i, the singular corner, continuity at T 3 xi 1.5, mpmath agreement within 1e-14, `Log1p`, the reference points, LAB15-1, the 2^8 parameter corners within the no-arbitrage bounds, the clamp seam, monotone and convex in strike, the Gauss-Legendre table), `Lab15NodesTests` (breakpoints, the cap and its bound against the reference error, grid coverage), `Lab15TheoryTests` (Feller, LAB15-4, check price and bound, validation), `Lab15SmileTests` (grids, inversion and every undefined reason, LAB15-1 defined at every strike, skew sign, spot and seed independence, surface reuse), `Lab15RunTests` (41 items, phi ceiling, chunking, retarget and update sequences against a new run, cache counters; the Paths tab: `PathsTab_MaxIsPaths`, `Snapshot_PathsTab_CarriesPathsAndTheory`, `Snapshot_SmileTab_PathsIsNull`, `TabSwitch_KeepsEachTabsReady`, `PathsRun_BeforePathsTab_IsNullAndAfterRetargetIsTheActiveSubRun`), `Lab15ParametersTests`, and LAB15 entries in `LabDefinitionTests`, `PresetTests` and `Links/`. Every test runs under a second.
- **Paths run tests** (spec Q-068, *Acceptance*; tolerances as Q-067; every test names `paths` explicitly). `Lab15PathsRunTests`: streams and draw order (`Paths_UseTheLab15PathsStreamItemI_TwoNormalsPerStepInOrder`), the scheme (`Step_IsFullTruncationEulerInLogPrice`, `Variance_BelowZero_OnlyPositivePartEntersNextStep`, `Variance_ShowsPositivePart`, `ReachedZero_IsAnyVarianceAtOrBelowZero`), `StepCount` and accessors, the first 50 paths, the check and its undefined reasons, `CheckPrice_EqualsTheorySemiClosedForm` (FIN-05), every update row against a new run (`kstar`, `s0`/`rate`, model and steps, seed, paths shrunk and regrown, `Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs`), `Fill` in path-steps and chunks, snapshots below and at `Ready`, the parameter corners, `ZeroVarianceShare_TryVarianceHitsZero_ExceedsDefaults`. `Lab15PathsSnapshotTests`: the histogram range and its static, the reference volatility and its fallback, the density, the prefix histogram, the corners without fallback, the zero share at 0 paths. Sequence, chunk and retarget tests use paths <= 200 and steps 12..52.
- **Paths golden** (engine v1): `Snapshot_Defaults_MatchesPinnedV1GoldenValues` at the defaults, 252 steps, 200 paths and the default seed (check estimate 10.612867509061187), after asserting its margins (no `v_n` within 1e-9 of 0, no ln S_T within 1e-9 relative of a bin edge). A change is an engine version bump (ENG-44).
- **Pooled check** (LAB15-3): `CheckEstimate_DefaultsPooledWithinFourStandardErrorsOfSemiClosedForm` pools seeds 0..9 at 2 000 paths (20 000 paths, 252 steps) and asserts the estimate within 4 pooled standard errors of `CheckPrice`, with `Theory.CheckTruncationBound` 0 there. It is a stated exception to 08's 1 M-draw cap (about 10^7 normals), measured at 0.57 s in a Debug build.
- **Bit identity** (spec Q-071, rule 18). `Lab15V1Reference` holds a frozen copy of the unsplit node-set build and phi, and the split and shared paths equal it by `BitConverter.DoubleToInt64Bits` (not by recorded constants: `libm` differs between platforms), for any budget sequence, at the defaults and at the capped corner, on single items. The shared-set and theory-sharing tests assert `GridSetsBuilt` and `TheoriesBuilt`, the lazy theory's values and equality, and that any chunking and update sequence equals a new run.
- LAB15-6 and the badge half of LAB15-5 are specs Q-069's and Q-070's.

## Manual browser checks

- **Tests** (spec Q-069, *Acceptance*). Unit tests in `test/Quant/Kmg.Lumini.Quant.Web.UnitTests`:
  `Lab15SessionTests` (hooks, caps, the work level, held axes, the Paths link, Try this),
  `Lab15StageFrameTests` (the ceiling fill, held and marked panels, the release morph),
  `Lab15ChartModelTests` (kind 17's packing and flags, axes, compact mode),
  `Lab15RunComputationTests`, `Lab15ControlsTests`, `Lab15ReadoutRollTests`,
  `Lab15LinkNoticesTests`, `Lab15StageSvgTests`, `Lab15TextTests`, `LabSliderTests` (secondary
  text), `StageLayoutTests` (kind 17, version 17), `ChartTitleWidthsTests`, `MethodologyTextTests`.
  Host tests `QuantBffHostTests` `Get_Lab15_*` (page, paper, formulas, island, disabled controls, a
  query's state, the invalid-query notice, noscript, the Q badges, no playback bar, the three charts
  and the Feller readout prerendered, the SVG at most 512 KB, nonce, noindex, no cookie),
  `Get_Methodology_HasStochasticVolatility`. Spec Q-070 adds `Lab15PathsChartModelTests` (kind 18)
  and Paths cases to the session, frame, run computation, controls, readout, SVG, text, catalogue,
  Methodology and `StageLayoutTests` (version 18) classes, and host tests `Get_Lab15_Tab*`,
  `Get_Lab15_TabsAreSmileThenPaths`, `Get_Labs_ListsLab15BetweenLab11AndLab12`,
  `Get_Labs_Lab15CardPreview_*`, `Get_About_ListsLab15UnderAvailableNow`, the es/uk catalogue and
  menu cases and `Get_Methodology_HasLab15Streams`.
- **Browser** (spec Q-069, *Review*): ui-check `lab15` 109/109; no console error or CSP violation
  at 320-1440 px, both themes, reduced motion, no sideways scroll; every Smile Try this shows its
  claim; 134 hatched cells at ξ 1.5, T 0.1; the held surface dims, tags and morphs on release.
  Prerender and live readouts match at the defaults, `try-vol-of-vol` and ξ 1.5 ρ −0.95 T 3; the
  1e-9 implied-volatility comparison has no in-page hook. Not checked: the SVG and canvas heights
  between 400 and 767 px, and a held smile and term structure on screen (covered by
  `Lab15StageFrameTests`). The `l15-` perf cases are in `test/Quant/perf/measure.mjs`.
- **Paths browser** (spec Q-070, *Review*): ui-check `^lab15` 144 pass (a `tab=paths` case); at
  320-1440 px, both themes, reduced motion and enforced CSP: playback, a tab switch, the Paths
  Try this claim, the above-level state, and the card, menu, About and Methodology in en, es and uk.
  Browser and desktop .NET agree at the defaults and `try-variance-hits-zero` (rule 6). The `l15p-`
  perf cases are in `measure.mjs`.

## Current state

- The LAB15 engine (spec Q-067): definition, link, phi, pricer, implied volatility, theory, smile, term structure, surface and the Smile run. Engine v1's LAB15 values and the LAB15 link keys are fixed.
- The Paths tab's computation (spec Q-068): `Lab15PathsRun` and `Lab15PathsSnapshot`, the full-truncation scheme, the check, the terminal histogram and the zero share. Engine v1's Paths values are fixed.
- ✅ The page's Smile tab at `/labs/heston-and-stochastic-volatility` (spec Q-069), on layout v17's smile kind: the shared-model line, the smile, term structure and surface, the panel, the readouts and the Feller readout; English, its catalogue title and Methodology in en, es and uk.
- ✅ **The engine follow-up for ENG-61** (spec Q-071, DEC-589, DEC-591): stepping node-set, smile and surface builders, a lazy theory shared with the Paths run, one T grid set, drag and release ceilings, the held ATM readout. Smile values are unchanged (bit-identical to engine v1).
- ⏳ **LAB15 drag draw floor** (spec Q-071, *Review*, R1-3): the xi drag at the defaults has frame p95 42.7 ms against the 33 ms target; the draw, style and layout floor puts it out of reach of any fill budget.
- ⏳ **Paths per-frame theory residual** (spec Q-071, *Review*, R1-4): the Paths drag at the defaults has frame p95 100 ms (xi) and 74 ms (s0), one heavy frame per update, because the theory is read every frame; the caps are unchanged.
- ⏳ **Corner release residual** (spec Q-071, *Review*, R1-2): release to final draw at the t01 corner is 12% over `main`'s, a residual under DEC-180 with Q-069 R1-4.
- ✅ The page's Paths tab and the listing (spec Q-070), on layout v18's Heston paths kind: the spot, variance and terminal charts, the Paths controls and readouts with playback, the work level 25 200 path-steps and default paths 100 (DEC-581); listed after LAB11 in the catalogue, the Labs menu and About, its card in en, es and uk.
- ✅ **Offered in en, es and uk** (translation by recipe): `/labs/heston-and-stochastic-volatility`,
  `/es/labs/heston-and-stochastic-volatility` and `/uk/labs/heston-and-stochastic-volatility`, both tabs;
  `Lab15TextEs`/`Lab15TextUk` translate the lab, with `LabText`'s and `FormulaText`'s translations; the
  card (`CatalogueText`) and Methodology are in en, es and uk too. The uk volatility and variance y titles
  are "Імпліцитна волатильн." and "Дисп. v" to fit three lines at 320 px (DEC-443). See
  [../lab-framework.md](../lab-framework.md), *Text in every language*.
- ⏳ LAB12's Heston selector (DEC-453) would move `Lab15Heston`, `Lab15Nodes` and `Lab15Quadrature` to the LabEngine root; it is a spec of its own after Q-071 (DEC-589), not yet written or built.
