# Q-037 - LAB11 model, computation and link

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab11-dupire-and-local-volatility.md, docs/Architecture/01-Solution-Structure.md

Tier 2, as Q-028: a public URL format (ENG-40) and engine-versioned values (ENG-44).

First of two specs for LAB11 "Dupire and local volatility" (DEC-236 *(Q-030)*): **Q-037** (this spec) -
model, computation and link, no UI; **Q-038** - the page. Q-037 merges only after Q-038 has passed
`/spec-review` (DEC-100). It builds on Q-032 (labs without progress) and Q-033 (`BlackScholes`,
`OptionType`), both merged. Decision numbers: Q-037 DEC-331..345, Q-038 DEC-346..365; an unused
number stays unused.

## Problem

LAB11 is defined in `docs/Quant/spec/05-labs-quant-finance.md` (*LAB11 - Dupire and Local
Volatility*) and none of it exists in `Kmg.Lumini.Quant.LabEngine`: no LAB11 definition, no PDE solver,
no implied volatility (`BlackScholes` does not invert), and LAB11 has no progress (Q-032).

## Outcome

- `Kmg.Lumini.Quant.LabEngine` gains `Labs/Lab11DupireAndLocalVolatility/` (namespace `.Labs`), one
  file per `Lab11*` type in *Contracts*. `BlackScholes` gains `TryImpliedVolatility` and its
  four constants; `UndefinedReason` gains `NoValidCell`. No new project or package; `EngineVersion.Current`
  stays 1.
- `Lab11Run` returns every `Lab11Snapshot` value at the quote nodes within *Acceptance*'s tolerances,
  with **no progress** (Q-032): `Max` counts work items (*Domain* item 8).
- A LAB11 link round-trips through `LabLink.Format` and `LabLink.Parse` (ENG-42); no valid link makes
  the run throw or yield NaN. Nothing is user-visible yet (Q-038); LAB01-LAB10's values do not change
  (their golden tests pass unchanged).

## Out of scope

- **Everything on the page** (Q-038), including the T\* slider and its snapping.
- **3D surfaces and picking T\* on a heatmap** (DEC-331): no `Surface display` parameter; a later 3D
  control takes a new key, never `surface`; T\* is set by its slider.
- **A compute worker, AOT or `Parallel`** (DEC-180's parked levers; tech-lead).
- **Rates and dividends**: r = q = 0 throughout (doc 05).

### Requirements on Q-038

- **R1, work items and caps.** A model change restarts at the forward solve, a noise or smoothing
  change at the quotes (*Domain* item 8). `FillPolicy` plans in work items (`ItemsPerUnit = 1`);
  `SizeOf` is `Lab11Grid.WorkItems` (Q-032 C1). A 300-item preview cap covers Forward, Quotes,
  Recovered and Repriced exactly; Q-038 measures milliseconds per item per stage and sets the caps, and
  owns any granularity re-cut (*Domain* item 8).
- **R2, all surfaces on the quote grid.** The heatmaps and every readout read the quote-node accessors.
- **R3, the mask is shown, never filled.** Every cell whose status is not `Valid` is drawn hatched and
  counted (LAB11-5); a repricing substitution count is shown.
- **R4, T\* snaps.** `Lab11Grid.QuoteMaturityIndexOf(tStar)` gives the slice's quote maturity; the
  session snaps the committed value (the engine snaps no parameter, `ParameterDefinition`'s rule).
- **R5, LAB11-4.** Implied and local volatility are never one series; the page labels them apart.

## Contracts

No `*.Sdk` and no endpoint. Q-003's argument rules hold (an undefined value is an
`Estimate.Undefined` or a `false`, never `NaN`).

| Type | Shape |
|---|---|
| `Lab11` (static) | `const string Id = "lab11"`; `const string Slug = "dupire-and-local-volatility"`; `const string StreamName = "noise"`; `const string ProgressUnit = "item"` (no progress shown, Q-032); `const int WorkWarningLevel` (= `Lab11Grid.WorkItems`, so the warning never shows; question 7); `const double InitialPrice = 100`; `static LabDefinition Definition`; ids `BaseVolatilityId`, `SkewId`, `CurvatureId`, `TermSlopeId`, `NoiseId`, `SmoothingId`, `SliceMaturityId`, `SurfaceId` |
| `Lab11Surface` (`enum`, own file) | `Local`, `Price`, `Implied`, `Recovered`, `Error` - the choice order (as `Lab03Show`) |
| `Lab11Parameters` (`sealed record`) | `BaseVolatility` (sigma0), `Skew` (s), `Curvature` (c), `TermSlope` (tau), `Noise` (eps), `Smoothing` (h), `SliceMaturity` (T\*), `Lab11Surface Surface`; `static From(ParameterValues)` with `Lab08Parameters.From`'s rules; `ParameterValues ToValues()` |
| `Lab11Grid` (static) | `StrikeCount = 201`, `MaturityStepCount = 100` (101 maturities, `T_0 = 0`), `StrikeMin = 25`, `StrikeMax = 250`, `MaturityMax = 2`; `QuoteStrikeStride = 4` (51 quote strikes), `QuoteMaturityCount = 50` (fine steps 1, 3, .., 99: T = 0.02, 0.06, .., 1.98; DEC-334); `double Strike(int i)`; `double Maturity(int j)`; `double QuoteStrike(int q)`; `double QuoteMaturity(int m)` (= `Maturity(2m + 1)`); `int QuoteMaturityIndexOf(double tStar)` (the lowest `m` in 0..48 with `tStar <= (m + 1) * 4 / 100.0`, else 49, so a decimal midpoint ties lower; non-finite throws); `bool IsInterior(int m, int q)` (q 8..30, m 2..48: quote strikes in [60, 160], T in [0.10, 1.94]); `const int WorkItems = 2_850` |
| `Lab11Theory` (`sealed record`) | the model values; `double LocalVolatility(double t, double s)` (t in [0, 2], s > 0, both finite, else `ArgumentOutOfRangeException`); `static For(Lab11Parameters)` (validates) and internal `Of`; no run needed |
| `Lab11DupireSolver` (static, internal) | `Step(...)` one Crank-Nicolson step and `HalfStepImplicit(...)` one implicit half step over the 199 interior nodes, with `SolveTridiagonal` (Thomas, no pivoting; diagonally dominant by construction); tested through `InternalsVisibleTo` |
| `Lab11Stages` (`[Flags] enum`, own file) | `None = 0`, `Forward = 1`, `Quotes = 2`, `Recovered = 4`, `Repriced = 8`, `Implied = 16` |
| `Lab11CellStatus` (`enum : byte`) | `Valid`, `Edge`, `LowConvexity`, `NegativeCalendar`, `NotFinite`, `Negative` - the first failing rule in that order (question 12) |
| `Lab11ArbitrageChecks` (`sealed record`) | `int BoundViolations`, `int MonotonicityViolations`, `int ConvexityViolations`, `int CalendarViolations`; `bool AllPass` |
| `Lab11Run` (`sealed class`, mutable, single owner) | constructor `(Lab11Parameters, Seed)`; `static Unfilled(...)`; `Retarget`; `Update`; `int Fill(int target, int maxItems)`; `Max` (= `Lab11Grid.WorkItems`); `Ready`; `IsComplete`; `Parameters`; `Seed`; `Snapshot(int progress)`; `Provisional(int progress)` (`ILabComputation`'s signatures; `progress` must equal `Max`, else `ArgumentOutOfRangeException`; the session always passes `Max`, Q-032 rule 9); internal `ItemsComputed`; internal `static Lab11CellStatus Classify(bool edge, double ct, double ckk, double v)` |
| `Lab11Snapshot` (`sealed class`) | `IsProvisional`; `Lab11Stages CompleteStages`; `double TrueLocalVolatility(int m, int q)`; `double Price(int m, int q)`; `double Quote(int m, int q)` (the smoothed quote, *Domain* item 5); `bool TryImpliedVolatility(int m, int q, out double sigma)`; `Lab11CellStatus RecoveredStatus(int m, int q)`; `bool TryRecovered(int m, int q, out double sigma)`; `bool TryError(int m, int q, out double error)`; `bool TryRepricedPrice(int m, int q, out double price)`; `int InvalidCount`; `int SubstitutedCount`; `Estimate MaxInteriorError`; `Estimate MaxInteriorRepricingDifference`; `Lab11ArbitrageChecks Checks`; `Lab11Theory Theory` |
| `BlackScholes` *(added here to Q-033's file)* | `public static bool TryImpliedVolatility(OptionType type, double price, double spot, double strike, double maturity, double rate, out double volatility)`; public constants `ImpliedVolatilityMin = 1e-4`, `ImpliedVolatilityMax = 5`, `ImpliedVolatilityTolerance = 1e-12`, `ImpliedVolatilityMaxIterations = 100`; *Domain* item 4 |

Indexes as *Domain* item 1; the fine grid is internal. Accessors throw `ArgumentOutOfRangeException`
outside those ranges and `InvalidOperationException` for a stage not in `CompleteStages`; all are O(1)
and allocate nothing. `Snapshot(Max)` requires `IsComplete`; `Provisional(Max)` exposes only completed
stages, never a partial one (question 13). A snapshot copies its quote-grid arrays (fresh objects)
and depends only on the parameters and, when `eps > 0`, the seed.

### LAB11 definition

Title "Dupire and local volatility", path `/labs/dupire-and-local-volatility` (DEC-237 *(Q-030)*).
`SizeParameterId: null` and no `ProgressBound`, so `ProgressMaxOf` returns null *(Q-032)*. Parameters in
this order (question 7):

| Id | Key | Kind | Class | Range | Default |
|---|---|---|---|---|---|
| `sigma0` | `sigma0` | Real | Model | 0.05 .. 0.60 | 0.20 |
| `skew` | `skew` | Real | Model | -0.5 .. 0.5 | -0.3 |
| `curv` | `curv` | Real | Model | 0 .. 0.5 | 0.1 |
| `slope` | `slope` | Real | Model | -0.3 .. 0.5 | 0 |
| `noise` | `noise` | Real | Model | 0 .. 0.05 | 0 |
| `smooth` | `smooth` | Real | Model | 0 .. 10 | 0 |
| `tstar` | `tstar` | Real | View | 0.02 .. 1.98 | 0.5 |
| `surface` | `surface` | Choice (`local`, `price`, `implied`, `recovered`, `error`) | View | | `recovered` |

- Volatilities are fractions in the link (`sigma0=0.2`), shown in % by the page (FIN-02, DEC-240
  *(Q-030)*). S0 is fixed at 100 (`Lab11.InitialPrice`; question 7).
- `tstar` out of range in a link (`tstar=2`) falls back to the default and names the key (ENG-42).
- Every parameter always applies; no constraint, no product limit. `v` and `s` follow DEC-29; `t` is
  never written and is ignored on parse *(Q-032)*. Default seed `3f9a01c2` (DEC-21).

**Presets** as DEC-338.

**Try this** (DEC-339; each sets only the listed values and keeps the seed; `ProgressDirective.Keep`,
Q-032 C4), in this order:

| Id | Sets |
|---|---|
| `try-flat-control` | sigma0 0.20, skew 0, curv 0, slope 0, noise 0, smooth 0, surface recovered |
| `try-implied-flatter` | sigma0 0.20, skew -0.3, curv 0.1, slope 0, noise 0, smooth 0, tstar 0.5 |
| `try-noise` | the defaults' model values, noise 0.01, smooth 0, surface recovered |
| `try-smoothing` | the defaults' model values, noise 0.01, smooth 4, surface recovered |
| `try-term` | sigma0 0.20, skew -0.3, curv 0.1, slope 0.4, noise 0, smooth 0, surface local |

The Try this copy (Q-038) holds only if, at the built states (product-owner; checked in *Acceptance*):
(a) at `try-smoothing` the interior invalid count (cells with `IsInterior` whose `RecoveredStatus` is not
`Valid`) is below `try-noise`'s; (b) at `try-implied-flatter`, with `m = 12` and a slope
`(value(12, 18) - value(12, 16)) / 9`, both implied values defined, |implied slope| / |slope of
`TrueLocalVolatility`| is in [0.3, 0.7]; (c) at `try-noise` the interior invalid count is above the defaults'. A failure returns
to product-owner; for (a) the fix is an `h` in 2..6. "Reset to defaults" is `Definition.Defaults()` with
the seed kept.

## Domain

No aggregate, persistence or migration: engine v1's LAB11 computation, added without changing any
existing value. Every loop runs in the stated index order in `double`; no `Math.FusedMultiplyAdd`, no
`Parallel` (`BannedSymbols.txt`).

1. **Grids.** `dK = (250 - 25) / 200 = 1.125`; `K_i = 25 + i * dK`; `dT = 0.02`; `T_j = j * dT`. Quote
   strike `q` is fine `i = 4q` (51 strikes, spacing 4.5); quote maturity `m` is fine `j = 2m + 1` (50
   maturities, `T_m = 0.02 + 0.04 m`, 0.02 .. 1.98; DEC-334). The top row is an edge row, so
   no cell at T = 1.98 is ever valid. No quote strike is 100 (nearest 101.5, q = 17).
   `WorkItems = 100 + 50 + 50 + 100 + 2 550 = 2 850` (item 8).
2. **True local volatility** (doc 05 step 1): `x = Math.Log(s / 100)`, `u = Math.Tanh(x)`,
   `sigma_loc(t, s) = [sigma0 * (1 + skew * u + curv * u * u)] * (1 + slope * t)`, evaluated left to
   right; over the ranges it lies in [0.01, 2.4], bounded and strictly positive.
3. **Forward Dupire solve** (doc 05 step 2; question 11). Unknowns `C_j(K_i)`, `i = 1..199`; boundaries
   `C(T, 25) = 75`, `C(T, 250) = 0`; `C_0(K_i) = Math.Max(100 - K_i, 0)`, stored exactly. With
   `a_i(t) = 0.5 * sigma_loc(t, K_i)^2 * K_i^2 / dK^2`, `(L(t) C)_i = a_i(t) * (C_(i-1) - 2 C_i + C_(i+1))`.
   Steps `j = 1, 2` are each two implicit half steps (Rannacher: four in all)
   `(I - (dT/2) L(t_new)) C_new = C_old`, `t_new` the half step's end; steps `j = 3..100` are
   Crank-Nicolson `(I - (dT/2) L(T_j)) C_j = (I + (dT/2) L(T_(j-1))) C_(j-1)`. Each system is solved by
   `SolveTridiagonal` (implicit matrix: diagonal `1 + dT a_i`, off-diagonals `-(dT/2) a_i`, strictly
   diagonally dominant), boundary values moved to the right-hand side. Caching item 2's bracket per node
   once per model change, so a step multiplies by `(1 + slope * t)` only, is permitted: bit-identical.
4. **Implied volatility** (doc 05 step 5; question 14). `BlackScholes.TryImpliedVolatility`: spot,
   strike, maturity and rate follow Q-033's `Price` argument rules. It returns `false` (volatility 0) only for data
   it cannot invert: `maturity == 0`; a NaN or infinite price; a price not strictly inside the
   no-arbitrage interval (call `(max(S - K e^(-rT), 0), S)`, put `(max(K e^(-rT) - S, 0), K e^(-rT))`);
   or a price outside `[P(ImpliedVolatilityMin), P(ImpliedVolatilityMax)]`. Otherwise plain bisection on
   `[1e-4, 5]` until the bracket is narrower than `1e-12` (100 iterations only a guard),
   returning the midpoint. LAB11 inverts each smoothed quote `Quote(m, q)` with `OptionType.Call`,
   `rate = 0`.
5. **Quotes** (doc 05 steps 3-4; question 15). `Quote(m, q) = C_(2m+1)(K_(4q)) + eps * Z_(m, q)`,
   `Z_(m, q)` the first `NextNormal()` of `new Xoshiro256StarStar(StreamKey.Item(StreamKey.Base(seed,
   Lab11.Id, Lab11.StreamName), (ulong)(m * 51 + q)))`. With `eps = 0` no stream is read. The normals are
   drawn inside quote-row items (item 8), never in `Retarget`, into a 2 550-entry buffer reused across
   `noise` changes; each row records the seed its normals came from, so a seed change at `eps = 0`
   followed by `eps > 0` redraws them. Smoothing with `h > 0`, per maturity row: `Quote'(m, q) = sum_b
   w_qb Quote(m, b) / sum_b w_qb`, `w_qb = Math.Exp(-0.5 * ((K_q - K_b) / h)^2)` over all 51 strikes `b`
   in order (one-sided at the edges); the 51 x 51 weights are built in the first row item after an `h`
   change; `h = 0` is the identity. `Quote(m, q)` returns the smoothed `Quote'`; implied volatility,
   recovery and checks all read it.
6. **Recovered local volatility and mask** (doc 05 steps 6-7; question 12). On the smoothed quotes:
   `CT = (Q(m+1, q) - Q(m-1, q)) / 0.08`, `CKK = (Q(m, q+1) - 2 Q(m, q) + Q(m, q-1)) / 4.5^2`,
   `v = 2 * CT / (K_q^2 * CKK)`; status `Classify(edge, CT, CKK, v)`, the first failing rule: `Edge`
   (m in {0, 49} or q in {0, 50}); `LowConvexity` (`!(CKK >= 1e-6)`, doc 05's `1e-8 S0` per unit K^2 with S0 = 100, so a NaN
   `CKK` fails here); `NegativeCalendar` (`CT < 0`); `NotFinite` (`v` not finite); `Negative`
   (`v < 0`); else `Valid` with `sigma_hat = Math.Sqrt(v)`. `InvalidCount` counts
   cells not `Valid`, edges included. `TryError(m, q)` is `|sigma_hat - sigma_loc(T_m, K_q)|` on valid
   cells. `MaxInteriorError` is the maximum over valid cells with `IsInterior`, undefined with
   `NoValidCell` when there is none.
7. **Repricing** (doc 05 step 8; question 16). The recovered surface is filled to a 50 x 51 table: each
   non-valid cell takes the value of the nearest valid cell, the smallest `dm^2 + dq^2`, then the lower
   `m`, then the lower `q` (normative; any search giving the same choice is allowed; built in the first
   repricing item); `SubstitutedCount` = cells filled this way. The fine-grid volatility for the second
   solve is bilinear in `(T, K)` over the table, flat beyond its first and last rows and columns; the
   second solve is item 3 with that volatility. `MaxInteriorRepricingDifference` = max over interior
   quote cells of `|RepricedPrice - Price|`. The table builder is an internal seam (a test injects a
   table). With no valid cell the 100 repricing items complete as no-ops (`Ready` reaches `Max`),
   `MaxInteriorRepricingDifference` is undefined with `NoValidCell` and `TryRepricedPrice` is `false`.
8. **Work items, order and updates** (question 13). One item is roughly one PDE step of work, in this
   fixed order: (1) 100 forward steps (`j = 1..100`); (2) 50 quote rows (a row draws its stale normals,
   applies `eps` and smooths); (3) 50 recovered rows (51 cells each, mask included); (4) 100 repricing
   steps (the first builds the nearest-valid table); (5) 2 550 implied-volatility items, one inversion
   each, row-major `(m, q)`. A stage enters
   `CompleteStages` when its last item completes. `Ready` counts completed items; `Fill(target,
   maxItems)` completes items up to `min(target, Max)` and at most `maxItems`, any chunking giving the
   same values; a negative argument throws. `Retarget` computes nothing and is O(1) apart from parameter
   validation:

   | Change | What it does |
   |---|---|
   | `sigma0`, `skew`, `curv`, `slope` | `Ready = 0` |
   | `noise`, `smooth` | `Ready = min(Ready, 100)` (the forward solve kept) |
   | seed, `noise = 0` | nothing |
   | seed, `noise > 0` | new noise base key; `Ready = min(Ready, 100)` |
   | `tstar`, `surface` | nothing |

   A combined change applies the smallest `Ready` of its rows. After any sequence of updates the run
   gives the same values as a new run with the final inputs. Before the goldens are pinned the first
   task measures (Release `Stopwatch`) the whole run and the **largest item** per stage; if Q-038's x6
   profile finds one stage's largest item over about 4x another's, Q-038 re-cuts, values unchanged.
9. **No-arbitrage checks** (doc 05 panel; question 17) on the smoothed quotes, each with an absolute
   slack of `1e-10` (price units): bounds `max(100 - K, 0) - slack <= Q <= 100 + slack` per quote;
   monotonicity `-4.5 - slack <= Q(m, q+1) - Q(m, q) <= slack` per neighbouring pair; convexity
   `Q(m, q-1) - 2 Q(m, q) + Q(m, q+1) >= -slack` per interior triple; calendar
   `Q(m+1, q) - Q(m, q) >= -slack` per consecutive pair. Each count is the number of failing quotes,
   pairs or triples. LAB11-3 holds at `eps = 0` and `h = 0`; with `h > 0` the checks count what the
   truncated kernel does near the low-strike edge, no extra slack (DEC-340). A LAB11-3 failure at
   `eps = 0, h = 0` is a method finding for tech-lead, never a quiet widening of the slack.

## Acceptance

Tolerances (question 18): forward prices and quotes relative 1e-12, or absolute 1e-12 near zero; implied
volatility absolute 1e-10, only at golden cells whose Black-Scholes vega is at least 1 (asserted first);
recovered volatility and error relative 1e-9, only where `4.5^2 CKK >= 1e-4 Q(m, q)` (asserted first);
`MaxInteriorError` relative 1e-6; repriced prices and `MaxInteriorRepricingDifference` absolute 1e-9;
statuses and all counts exact, after a margin assert over **every one of the 2 550 cells**: no non-edge
cell with `|CKK - 1e-6| < 1e-12`, no cell passing `LowConvexity` with `|CT| < 1e-12`, and for the four
checks no checked quantity within 1e-12 of its bound. The same margin assert runs at Q-038 rule 5's
three states (defaults, `try-noise`, `try-smoothing`).

- **Golden values** from this implementation at the defaults and at (`sigma0` 0.35, `skew` 0.2, `curv`
  0.3, `slope` -0.2, `noise` 0.01, `smooth` 2, seed `3f9a01c2`): prices at 9 quote nodes, quotes,
  implied and recovered volatility at 9 quote cells, every count, both maxima.
- **LAB11-1 and LAB11-2** (O-07, owner, DEC-341; measurements in *Plan*). On the **acceptance region**,
  valid quote cells with T >= 0.5 and `|ln(K/100)| < sigma0 sqrt(T)`: implied within 1e-4 and `sigma_hat`
  within 0.002 at constant sigma (LAB11-1), `|sigma_hat - sigma_loc| <= 0.01` at the defaults (LAB11-2;
  if the measured worst exceeds 0.01, assert it rounded up on a 1-2-5 step and report it, never widen the
  region). On the interior region the worst values are a regression guard, 5e-2 each. Forward `|C - BS|`
  per T band 2e-2 / 2e-3 / 1e-3, repricing 1e-1 (tech-lead). The tests record the worst value per
  maturity row and its (T, K), and assert that at `eps = 0` the only invalid interior statuses are
  `LowConvexity`.
- **Test sizes** (08): every test well under a second; chunk and retarget tests compare at most 4 runs.

```
Kmg.Lumini.Quant.LabEngine.UnitTests
BlackScholesTests  (Q-033's file gains)
- TryImpliedVolatility_RoundTripsPriceAcrossVolatilities  (0.01, 0.2, 1, 3 at 5 strikes, 3 maturities)
- TryImpliedVolatility_PutAndCall_AgreeByParity
- TryImpliedVolatility_PriceAtOrOutsideBounds_IsFalse  (non-finite price, maturity 0, outside the interval or the bracket)
- TryImpliedVolatility_InvalidArguments_Throw  (spot or strike <= 0, maturity < 0, non-finite spot, strike, maturity or rate)
- TryImpliedVolatility_StopsWithinToleranceOrIterationCap
Lab11GridTests
- StrikesAndMaturities_AreTheStatedNodes
- QuoteGrid_IsEveryFourthStrikeAndOddMaturitySteps
- QuoteMaturityIndexOf_SnapsToNearestTiesLower  (0.04, 0.08, every quote maturity, clamps, NaN throws)
- IsInterior_IsStrike60To160AndMaturityFromPointOne
- WorkItems_Is2850
Lab11TheoryTests
- LocalVolatility_IsTheTanhFamily
- LocalVolatility_FlatParameters_IsBaseVolatility
- LocalVolatility_RangeCorners_ArePositiveAndBounded
- For_InvalidParameters_Throws
- For_EqualsSnapshotTheory
Lab11DupireSolverTests  (internal, InternalsVisibleTo)
- SolveTridiagonal_MatchesDenseSolve  (n 5, 50)
- Forward_ConstantVolatility_MatchesBlackScholesAtInteriorNodes  (the measured bound by T band, T >= 0.1, K in [60, 160])
- Forward_InitialRow_IsPayoffAndBoundariesHold
- Forward_ZeroNoise_ConvexAndNonDecreasingInMaturity  (LAB11-3's solver part)
LabDefinitionTests
- Defaults_Lab11_AreTheTableDefaults
- Lab11_DefinitionInvariants_Hold
- Lab11_SlugKeysAndClasses_AreTheDecidedValues
- Lab11_PresetsAndTryThis_HaveTheDecidedIdsAndValues
- Lab11_HasNoProgress  (Q-032: no size parameter, no bound, ProgressMaxOf null)
- Lab11_WorkWarningLevel_IsWorkItems
PresetTests
- ApplyTo_EveryLab11Preset_SetsTheFourModelValuesOnly
- ApplyTo_EveryLab11PresetAndTryThis_FromAnyPresetState_IsValid
LabLinkFormatTests  (Links/)
- Format_Lab11Defaults_IsVersionAndSeedOnly
- Format_Lab11EveryKey_WritesThemAndNoProgress
LabLinkParseTests  (Links/)
- Parse_Lab11FormattedLink_RoundTripsWithNoRejectedKey
- Parse_Lab11OutOfRange_FallsBackAndNamesKey  (sigma0=0.9, smooth=-1, tstar=2, surface=3d)
- Parse_Lab11ProgressKey_IsIgnored
Lab11ParametersTests
- From_Defaults_IsTheTypedDefaults
- From_InvalidValues_Throws
- ToValues_From_RoundTrips
Lab11RunTests
- Quotes_ZeroNoise_AreForwardPricesAtQuoteNodes
- Quotes_Noise_IsEpsTimesTheLab11NoiseStreamItem
- Quotes_NoiseChange_RescalesTheSameNormals  (ENG-12)
- Quotes_SeedChangeAtZeroNoiseThenNoise_RedrawsNormals
- Smoothing_ZeroBandwidth_IsIdentity
- Smoothing_IsNormalisedGaussianKernelPerRow
- TrueLocalVolatility_IsTheoryAtQuoteNodes
- Implied_IsBlackScholesInversionOfEachSmoothedQuote
- Recovered_IsDupireRatioOfCentralDifferences
- Status_FirstFailingRuleInOrder  (Classify with injected values: one case per status, NaN CKK, a contrived negative v)
- Status_EdgeCells_AreEdge
- InvalidCount_CountsEveryNonValidCell
- Error_IsAbsoluteDifferenceOnValidCellsOnly
- MaxInteriorError_NoValidCell_IsUndefinedWithReason
- Repricing_SubstitutesNearestValidTiesLowerMThenLowerQAndCountsThem
- Repricing_NoValidCell_CompletesAsNoOpsAndIsUndefined
- Repricing_ExactConstantTable_ReproducesForwardPrices  (injected table, relative 1e-12)
- Repricing_ConstantVolatility_WithinMeasuredBound
- Checks_ZeroNoise_AllPass  (LAB11-3 at h = 0, defaults and four preset states; worst margin per rule to the output)
- Checks_ZeroNoiseWithSmoothing_CountsEdgeViolations  (h 1 and 4: bound and convexity fail near the low-strike edge only; monotonicity and calendar hold)
- Checks_CountViolationsOfEachRule  (noise 0.05)
- TryThisStates_HoldTheCopysClaims  (DEC-339 checks (a)-(c))
- Snapshot_ZeroNoise_IsIndependentOfSeed  (LAB11-6)
- Snapshot_NonZeroNoise_DependsOnSeed
- Snapshot_ConstantVolatility_ImpliedAndRecoveredWithinDecidedTolerance  (LAB11-1, values per O-07)
- Snapshot_Defaults_RecoveredWithinDecidedTolerance  (LAB11-2, values per O-07)
- Snapshot_Defaults_MatchesPinnedV1GoldenValues
- Snapshot_NoisySmoothedRun_MatchesPinnedV1GoldenValues
- Snapshot_BeforeComplete_Throws
- Snapshot_ProgressNotMax_Throws
- Snapshot_EachCall_ReturnsFreshObjects
- Provisional_HoldsOnlyCompletedStages
- Provisional_ThreeHundredItems_CompletesAllStagesButImplied  (question 13's order)
- Accessors_OutOfRangeOrStageNotComplete_Throw
- Accessors_DoNotAllocate
- Fill_StopsAtTargetAndMaxItems_ReturnsReady
- Fill_InChunksOfAnySize_EqualsUpdate
- Fill_NegativeArguments_Throw
- Constructor_LeavesRunComplete
- Unfilled_ReadyIsZeroAndComputesNothing
- Retarget_InvalidParameters_ThrowsAndLeavesRunUnchanged
- Retarget_ModelChange_ResetsReadyToZero
- Retarget_NoiseOrSmoothingChange_KeepsForwardSolve  (ItemsComputed excludes the 100 forward items)
- Retarget_SeedChangeAtZeroNoise_ComputesNothing
- Retarget_SeedChangeAtNonZeroNoise_KeepsForwardSolve
- Retarget_ViewChange_ComputesNothing
- Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs  (ENG-02, ENG-03)
- Update_ParameterRangeCorners_DoNotThrowAndValuesAreFiniteOrUndefined
```

The corners test runs the 16 model corners
(`sigma0` 0.05 and 0.60, `skew` -0.5 and 0.5, `curv` 0 and 0.5, `slope` -0.3 and 0.5) at noise 0 and at
(noise 0.05, smooth 10): every accessor finite or `false`/undefined with a reason, never NaN, and no
`NotFinite` cell.

## Architecture docs at merge

- `quant/labs/lab11-dupire-and-local-volatility.md` (new, as LAB08's): *Engine tests* - goldens and
  margins, tolerances, LAB11-1/-2's measured worst values and the O-07 record (Q-038 adds the page).
- `01-Solution-Structure.md`, *Quant lab engine*: *LAB11's generation* as LAB08's (*Domain* items 1-9 in
  brief), the folder in *What a lab runs*, `BlackScholes.TryImpliedVolatility`.
- `quant/status.md`, *Deferred*: "LAB11 3D surface view" (DEC-331).
- Product spec (a task): doc 05's LAB11 section gains the path, the URL keys table, S0 = 100, the quote
  grid (maturities 0.02, 0.06, .., 1.98), T\* `[0.02, 1.98]` snapped to quote maturities, the mask order
  and slack, the repricing rule, presets and the five Try this; its *Surface display* row is marked
  deferred (DEC-331); LAB11-3 reads "With ε = 0 and h = 0 all no-arbitrage checks pass; with h > 0 the
  checks count what smoothing does to the quotes" (DEC-340); O-07 in doc 08 gains "measurements in Q-037".

## Plan

Engine only, inside out, as Q-033 and Q-034: `BlackScholes.TryImpliedVolatility` and the LAB11
definition, grid and theory in parallel; then the solver, run and snapshot, whose task is *Acceptance*'s
"first task" (the measurements); then, after the O-07 decision, the decided-tolerance and golden tests.
No `*.Sdk`, no endpoint, no migration, no deployment order, no new project (no `Lumini.slnx` change).

- **One-way door**: engine v1 LAB11 values and the LAB11 link keys, pinned by task 4's goldens and task
  2's link tests.
- **Gate before task 4**: task 3 records the O-07 table (LAB11-1/-2 worst errors, forward `|C - BS|`,
  `MaxInteriorRepricingDifference`) and the largest-item timings in *Acceptance*; the main agent takes the
  table to product-owner and product-owner to the owner (O-07). Task 4 starts only on that decision.
- **Order constraint**: the merge waits for Q-038's `/spec-review` (DEC-100) - passed (f6660fc2).
- **Shared files.** `BlackScholes.cs`, `UndefinedReason.cs` and `BlackScholesTests.cs` in task 1 only;
  `LabDefinitionTests.cs`, `PresetTests.cs` and `Links/` tests in task 2 only; `Lab11Run*`,
  `Lab11Snapshot*` and their tests in tasks 3 and 4 (4 after 3); doc 05 in task 5 only.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

- **O-07 measurements (task 3, d22d5831; Release, seed `3f9a01c2`).** Interior valid cells; worst
  by T band [0.1, 0.5) / [0.5, 1) / [1, 1.94] and z = |ln(K/100)| / (sigma0 sqrt T) band <0.5, 0.5-1, 1-2,
  2-3, >=3:

  | State, error | T < 0.5 | T 0.5-1 | T >= 1 |
  |---|---|---|---|
  | const 0.2, recovered | 5.9e-3, 2.1e-3, 1.1e-2, 1.5e-2, 4.7e-2 (0.10, 137.5) | 9.2e-4, 9.0e-4, 2.1e-3, 9.7e-3, 1.5e-2 | 4.7e-4, 4.8e-4, 1.1e-3, 3.2e-3, - |
  | const 0.2, implied | 8.0e-4, 1.4e-4, 1.6e-3, 8.9e-3, 3.4e-2 (0.10, 70) | 4.8e-5, 3.9e-5, 2.3e-4, 1.0e-3, 1.6e-3 | 1.7e-5, 2.1e-5, 1.1e-4, 2.4e-4, - |
  | defaults, recovered | 6.0e-3, 1.9e-3, 1.0e-2, 1.4e-2, 3.0e-2 (0.10, 133) | 9.2e-4, 8.3e-4, 1.9e-3, 7.9e-3, 1.2e-2 | 4.5e-4, 4.3e-4, 9.6e-4, 2.4e-3, - |

  Invalid interior cells at `eps = 0`: 21 (constant 0.2 and defaults), all `LowConvexity`. Forward
  `|C - BS|` at constant 0.2 (fine nodes, K 60..160): 1.06e-2 (T 0.10, K 100.375) / 1.4e-3 / 9.2e-4.
  `MaxInteriorRepricingDifference` 5.12e-2 (constant 0.2), 5.21e-2 (defaults). Timings (x64 desktop): whole
  run 14 ms; largest item Forward 0.022, Quotes 0.048, Recovered 0.002, Repriced 0.13 (the table build),
  Implied 0.044 ms. DEC-339 checks: (a) 65 < 112, (b) ratio 0.50, (c) 112 > 21. LAB11-3 at h = 0: every
  checked quantity at least 1e-10 inside its slacked bound. Tech-lead: a method limit, not a defect (the
  kink at K = 100 lies 2/3 between fine nodes, plus the short-maturity step error); forward bounds 2e-2 /
  2e-3 / 1e-3 by T band, repricing bound 1e-1; with h > 0 bound and convexity fail at the low-strike edge
  (one-sided kernel on near-linear deep in-the-money quotes), calendar holds by construction.
- **O-07 decision (2026-10-26):** the owner chose the acceptance region (product-owner's and tech-lead's recommendation over the full region at 5e-2 and a finer grid); DEC-341.

## Tasks

Waves: Wave 1: 1, 2, 5 - Wave 2: 3 - Wave 3: 4.

- [x] 1. `BlackScholes.TryImpliedVolatility` with its four constants (*Domain* item 4) and
  `UndefinedReason.NoValidCell`. Tests: every `BlackScholesTests` entry in *Acceptance*. - Depends on: none
- [x] 2. LAB11 definition and inputs: `Lab11` (definition, ids, presets, Try this), `Lab11Surface`,
  `Lab11Parameters`, `Lab11Grid`, `Lab11Theory`. Tests: every `Lab11GridTests`, `Lab11ParametersTests`,
  `LabDefinitionTests`, `PresetTests`, `LabLinkFormatTests` and `LabLinkParseTests` entry, and
  `Lab11TheoryTests` except `For_EqualsSnapshotTheory`. **One-way door: the LAB11 link keys.** -
  Depends on: none
- [x] 3. LAB11 computation: `Lab11DupireSolver`, `Lab11Stages`, `Lab11CellStatus`,
  `Lab11ArbitrageChecks`, `Lab11Run`, `Lab11Snapshot` (*Domain* items 3 and 5-9), and the measurements
  recorded in *Acceptance* (the O-07 table, forward and repricing differences, the whole run and the
  largest item per stage). Tests: `SolveTridiagonal_MatchesDenseSolve`,
  `Forward_InitialRow_IsPayoffAndBoundariesHold`, `Forward_ZeroNoise_ConvexAndNonDecreasingInMaturity`,
  `For_EqualsSnapshotTheory`, and every `Lab11RunTests` entry except the five in task 4. - Depends on: 1, 2
- [x] 4. The decided values, after the O-07 gate: `Forward_ConstantVolatility_MatchesBlackScholesAtInteriorNodes`,
  `Repricing_ConstantVolatility_WithinMeasuredBound`,
  `Snapshot_ConstantVolatility_ImpliedAndRecoveredWithinDecidedTolerance`,
  `Snapshot_Defaults_RecoveredWithinDecidedTolerance`, `Snapshot_Defaults_MatchesPinnedV1GoldenValues`,
  `Snapshot_NoisySmoothedRun_MatchesPinnedV1GoldenValues`, with the worst value per maturity row and its
  (T, K) to the output. **One-way door: engine v1 LAB11 values.** - Depends on: 3
- [x] 5. Product spec: doc 05's LAB11 section as *Architecture docs at merge*'s product-spec item
  (path, keys, S0, quote grid, T\* snapping, mask order and slack, repricing rule, presets, Try this,
  *Surface display* deferred, LAB11-3 per DEC-340) and O-07 in doc 08. No tests (documentation).
  Mechanical: yes. - Depends on: none

## Review

Not reviewed: review=none (owner's default); the range touches only `Kmg.Lumini.Quant.LabEngine`, its tests and docs, so security-reviewer is not selected.

## Open questions

Answered (each by its section):

1 split and order, tech-lead (DEC-236, DEC-100); 2 2D only, product-owner (DEC-331); 3 O-07 tolerances,
product-owner and tech-lead, O-07 open; 4 no progress, tech-lead (ENG-14, ENG-62); 5 numerics placement,
tech-lead; 6 seed, LAB11-6 and FIN-04; 7 keys, ranges, S0, `surface` default, `WorkWarningLevel`,
product-owner (default); 8 presets and Try this, product-owner (DEC-338, DEC-339); 9 T\* snapped in the
session, product-owner (DEC-334); 10 odd-step quote maturities, tech-lead (DEC-334); 11 Rannacher, tech-lead
(Giles and Carter 2006); 12 mask order, tech-lead; 13 work items, tech-lead (default); 14 implied
volatility, tech-lead; 15 noise stream (ENG-31), tech-lead; 16 repricing, tech-lead (default); 17 slack
1e-10, tech-lead (default); 18 test tolerances, tech-lead; 19 fine grid internal, tech-lead (default);
20 LAB11-3 at h = 0, product-owner, edge bias tech-lead (DEC-340); 21 review fixes 2026-10-25 (smoothed
`Quote`, `TryRepricedPrice`, `Lab11Surface`, measured bounds, index predicates, largest-item measurement),
tech-lead; `QuoteMaturityIndexOf` clamps (Q-038's reading), main agent. 22 `IsInterior` q 8..30, `QuoteMaturityIndexOf` thresholds, tech-lead.

Open: none.
