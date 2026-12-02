# Q-067 - LAB15 model: definition, link, semi-closed-form pricer and smile

- **Status:** Implemented
- **Tier:** 2
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`), docs/Quant/spec
- **Architecture docs:** docs/Architecture/quant/labs/lab15-heston-and-stochastic-volatility.md (new), docs/Architecture/01-Solution-Structure.md

Tier 2, as Q-033: it fixes a public URL format (the LAB15 link, ENG-40) and engine-versioned values
(characteristic function, quadrature, grids, ENG-44), one-way doors once a link is shared.

Set plan: Q-062 (DEC-456); the product rules are doc 05 LAB15 (from Q-062, archived at
`docs/Specs/archive/quant/Q-062-labs-13-to-15-product-rules.md`). This spec carries the whole LAB15
definition and link, as Q-033 did for LAB10; **Q-068** the Paths tab's run; **Q-069** and **Q-070**
the page. This spec's code starts after Q-069 passed review (DEC-236). Decisions: DEC-531..545.
"The run member pattern" is Q-009's.

## Problem

`Kmg.Lumini.Quant.LabEngine` runs LAB01-LAB14. Doc 05 LAB15 exists only on paper: nothing defines
it or computes a Heston price, smile, term structure or surface. The engine's only characteristic
function is LAB12's GBM one, in `Lab12Grid`.

## Outcome

- `LabEngine` gains `Labs/Lab15HestonAndStochasticVolatility/` (namespace `.Labs`): `Lab15` and
  the *Types*, one file each; one new `public sealed record NoImpliedVolatility : UndefinedReason`
  (as `NonFiniteGridPrice`). No new project or package; `System.Numerics.Complex` as LAB12. Lab
  folder (tech-lead, Q-062); LAB12's Heston selector (DEC-453) moves `Lab15Heston` to the root.
- Prices meet LAB15-2 and LAB15-1 and never depend on the seed (LAB15-5, FIN-04). An undefined
  value carries a reason, never NaN.
- The Smile tab's run is a lab without progress (Q-032's mode, staged as LAB11; LAB10's Price tab
  for the tab switch); the Paths tab's sub-run is as LAB10's tab C before Q-034 (`Max` 0).
- A LAB15 link round-trips through `LabLink.Format`/`Parse` on both tabs; a bad link opens the
  defaults for what it got wrong and names those keys (ENG-42); no valid link throws or yields NaN.
- Nothing is user-visible yet (Q-069). LAB01-LAB14's values and `EngineVersion.Current` (1) do not
  change.

## Out of scope

- **The Paths tab's computation** (Q-068): this spec defines its keys and an empty Paths state.
- **The page** (Q-069, Q-070), **LAB12's model selector** (DEC-453), **calibration** (doc 05:
  synthetic only), **puts as contracts** (FIN-06; a put only inside *Domain* 5), **a new
  implied-volatility solver** (`BlackScholes.TryImpliedVolatility` as it stands, tech-lead).

### Requirements on Q-068, Q-069 and Q-070

- **R1, progress per tab.** `ProgressMaxOf` is null on `smile`, `paths` on `paths` (Q-068 fills it);
  `t` in a link is the Paths tab's progress, never written on Smile (as LAB10, DEC-269).
- **R2, fill plan, staged by maturity** (tech-lead, T4; re-cut 2026-10-30 after the gate). On Smile
  `Max` is 41 (`Lab15Run.SmileMax`): items 1..40 are the term maturities j = 1..40 in order, each
  building maturity j's node set and its strike sums (the term point; at j = 10, 20, 40 also the
  smile row); item 41 the surface (`Lab15Surface`, from the even-j sets). `Snapshot.Smile` is null
  below 40 and `Snapshot.Surface` below 41. A change of any model key other than `s0` drops `Ready`
  to 0; `s0`, `kstar`, `paths`, `steps` and `tab` never reset.
  `Fill(target, maxItems, maxCharacteristicFunctions)` also stops between items once the call has
  evaluated at least `maxCharacteristicFunctions` φ; it always completes the item it starts (never
  split; at most 512 x 17 = 8 704 φ); `Fill(target, maxItems)` has no ceiling (the session's
  complete fill). The engine holds no smile or surface: during a continuous model drag Q-069 fills
  at most the 40 maturity items per frame within its φ ceiling and keeps the previous snapshot's
  immutable `Lab15Surface` - and, where the ceiling stops the smile short, the previous
  `Lab15Smile` - held (DEC-531 and Q-069), filling to 41 on release. If x6 shows all 41
  items fit one 33 ms frame at the defaults (ENG-61), nothing is held at the defaults and Q-069
  records it.
- **R3, paths before Q-070.** As Q-033 R7, for `tab=paths` until Q-070.
- **R4, theory on both tabs.** `Lab15Snapshot.Theory` exists on both tabs at every progress,
  computed on demand, so Q-070's readouts need no smile.
- **R5, work levels.** None on Smile (constant size); Q-068 owns the Paths tab's.
- **R6, held-panel copy.** Q-069's copy carries the per-panel held tags (DEC-531).

## Contracts

No `*.Sdk`, no endpoint: the library's public surface and the LAB15 link. Q-003's argument rules
hold (undefined is `Estimate.Undefined`, never `NaN`).

### LAB15 definition

Title "Heston and stochastic volatility", path `/labs/heston-and-stochastic-volatility` (DEC-448).
`Lab15` (static): `Id = "lab15"`, `Slug = "heston-and-stochastic-volatility"`, `PathsStreamName =
"paths"` (Q-068), `ProgressUnit = "path"`, `const int SmileStrikeCount = 57`, `TermPointCount = 40`,
`SurfaceStrikeCount = 29`, `SurfaceMaturityCount = 20`, `const double MoneynessLow = 0.7`,
`MoneynessHigh = 1.4`, `ImpliedPriceFloor = 1e-9` (times S0), `TruncationFloorMultiple = 1000`
(times E, DEC-533; both *Domain* 5), the parameter ids below
(`TabId` ... `StepsId`), choice indexes `Smile = 0`, `Paths = 1`, `Definition`.

Parameters in this order, ranges and defaults as doc 05 LAB15's tables; rates and variances are
fractions in the link and in code, `Lab15Parameters.From` converts nothing:

| Id = key | Kind | Class | Tab |
|---|---|---|---|
| `tab` | Choice (`smile` default, `paths`) | View | |
| `s0`, `rate`, `v0`, `theta`, `kappa`, `xi`, `rho`, `maturity` | Real | Model | both |
| `kstar` | Real | Model | Paths |
| `paths` | Integer | Size | Paths |
| `steps` | Integer | Structure | Paths |

- No `AppliesWhen`: every parameter applies on every tab, so a tab switch loses nothing (DEC-271);
  `tab` is an always-applying Choice `LabLink` reads first, as LAB10's.
- `ProgressBound`, no `SizeParameterId`: `ProgressMaxOf(values)` as R1 (a static, pure lambda,
  Q-032). No constraint, no product limit (a Feller violation is allowed, DEC-452). `v`, `s`, `t`
  follow DEC-29; default seed `3f9a01c2` (DEC-21).
- `s0` and `rate` equal LAB10's keys, units and ranges (Q-033 R6); `maturity` is 0.1..3, not 0..3.

**Presets** and **Try this**: doc 05 LAB15's tables, ids and values verbatim; presets set `v0`,
`theta`, `kappa`, `xi`, `rho` and keep everything else; each Try this sets its values over the
defaults and keeps the seed, the tab `smile` unless it says `tab paths`; progress as DEC-532:
`ProgressDirective.End` on the Paths items, `Keep` on the Smile items (as LAB10's Price, DEC-274).
Every Try this size is at or below the default. "Reset to defaults" keeps seed and progress.

### Types

| Type | Shape |
|---|---|
| `Lab15Parameters` (`sealed record`) | `Tab`, `Spot`, `Rate`, `InitialVariance` (v0), `LongRunVariance` (θ), `MeanReversion` (κ), `VolOfVol` (ξ), `Correlation` (ρ), `Maturity` (T), `CheckMoneyness` (K\*/S0), `Paths`, `StepsPerYear`; `double CheckStrike` (= `Spot * CheckMoneyness`); `static From(ParameterValues)` with `Lab08Parameters.From`'s rules; `ToValues()` |
| `Lab15Tab` (enum, values = choice indexes) | `Smile`, `Paths` |
| `Lab15Heston` (`static`, internal) | `Complex CharacteristicFunction(Complex u, in Lab15Model m, double maturity)` (*Domain* 1); `static Complex Log1p(Complex q)`, `static double Log1p(double t)`; `(double Price, double TruncationBound) CallPrice(in Lab15Model m, double strike, double maturity)` (one `ForStrike` set); `void CallPrices(in Lab15Model m, double maturity, Lab15Nodes nodes, ReadOnlySpan<double> strikes, Span<double> prices)` |
| `Lab15Quadrature` (`static`, internal) | `const int PanelNodeCount = 16`; `static readonly double[] Nodes, Weights` on (0, 1): 16-point Gauss-Legendre, 17-digit literals (*Domain* 2); `const double OscillationWidth = 12, DecayWidth = 4, TailTolerance = 1e-14` (times S0); `const int MaxPanels = 512` (T3) |
| `Lab15Nodes` (`sealed class`, internal, immutable) | one node set: `static ForGrid(in Lab15Model m, double maturity)` (k̂ = max(abs(rT − ln 0.7), abs(rT − ln 1.4)) over moneyness, K_hi = 1.4 at unit spot); `static ForStrike(in Lab15Model m, double strike, double maturity)` (k̂ = abs(ln(F/K)), K_hi = K); `double[] Abscissas`, `double[] Weights` (panel-scaled), `Complex[] Values` (φ(u_j − i/2)), `int PanelCount`, `double TruncationBound` (E, price units, 0 when converged), `int CharacteristicFunctionCount` (nodes plus tail checks) |
| `Lab15Model` (`readonly record struct`, internal) | S0 (`Spot`), r, v0, θ, κ, ξ, ρ: the model part of `Lab15Parameters`; with `Spot` 1.0, the grid cache key |
| `Lab15Theory` (`sealed record`) | `double FellerLeft` (2κθ), `FellerRight` (ξ²), `bool FellerHolds` (left >= right); `double CheckPrice` (call at `CheckStrike`, T), `double CheckTruncationBound` (E of its set, 0 when converged; FIN-05); `Estimate AtmVolatility` (at K = S0, T); `double AverageVariance` (v̄, *Domain* 2); `double CallPrice(double strike, double maturity)` and `Estimate ImpliedVolatility(double strike, double maturity)`, both validating strike > 0 and maturity in [0.0025, 3] (0.0025 = the smallest grid maturity, T/40 at T 0.1); `static For(Lab15Parameters)` |
| `Lab15Smile` (`sealed class`, immutable) | `Moneyness` (57: `Moneyness[i] = (56 + i) / 80.0`); `SmileMaturities` (T/4, T/2, T); `Estimate Volatility(int maturity, int strike)` (3 x 57); `TermMaturities` (`TermMaturities[j-1] = T * (j / 40.0)`, j = 1..40); `Estimate TermVolatility(int j)` (the implied volatility at K = S0 and T j/40); `Estimate Skew` (IV at 0.9 S0 minus at 1.1 S0, T; undefined with `NoImpliedVolatility` when either is); `Estimate AtmVolatility`; `int UndefinedCount`; `(double Min, double Max)? VolatilityRange` (over defined values, null when none); internal the 40 maturities' `Lab15Nodes`; `static For(Lab15Parameters)` (the values of run items 1..40; the run builds it at item 40) |
| `Lab15Surface` (`sealed class`, immutable) | `SurfaceMoneyness` (29: `SurfaceMoneyness[i] = (28 + i) / 40.0`), `SurfaceMaturities` (`SurfaceMaturities[j-1] = T * (j / 20.0)`, j = 1..20, the even term maturities); `Estimate Volatility(int maturity, int strike)`; `int UndefinedCount`; `(double Min, double Max)? VolatilityRange`; `static For(Lab15Smile)` (reuses its even-j grid sets, computes no characteristic-function value) |
| `Lab15Run` (`sealed class`, mutable, single owner) | the run member pattern over the active tab: Smile `Max` 41 (`public const int SmileMaturityItemCount = 40`, `SmileMax = 41`; R2): items 1..40 the maturities in j order, 41 the surface; `int Fill(int target, int maxItems)` and `int Fill(int target, int maxItems, int maxCharacteristicFunctions)` (positive, else `ArgumentOutOfRangeException`; the first item of a call always runs; any chunking and any ceiling give the same values); Paths the Q-068 sub-run, `Max` 0 until then; `Snapshot(progress)` returns a `Lab15Snapshot`; internal `SmilesComputed`, `SurfacesComputed` |
| `Lab15Snapshot` (`sealed class`) | `Tab`, `Progress`, `Prefix`, `IsProvisional`, `Lab15Theory Theory` (R4), `Lab15Smile? Smile` (`Ready` >= 40), `Lab15Surface? Surface` (`Ready` 41); Q-068 adds `Paths` |

The grid formulas are engine-versioned (ENG-44); a grid strike is `Moneyness[i]` at unit spot (*Domain* 8), so node 24 is
exactly 1.0 (the ATM value is exactly `Lab15Theory.AtmVolatility`); 0.9 and 1.1 are nodes 16, 32. **Accessors** throw `ArgumentOutOfRangeException` outside their index ranges; O(1)
and allocation-free: every `Estimate` array is built once in `For` and accessors return the stored
instances.

## Domain

No aggregate, persistence or migration; engine v1, no existing value changes.

1. **Characteristic function** of `X = ln(S_T / F)`, `F = S0 e^{rT}`, in the "little trap" form
   (Albrecher, Mayer, Schoutens and Tistaert 2007; T1), computed cancellation-free (ENG-44): with
   `a = i u + u²`, `b = κ − ρξ i u`, `d = Complex.Sqrt(b² + ξ² a)` (principal root, `Re d >= 0`),
   `p = b + d`, `g = −ξ² a / p²`, `e = Complex.Exp(−d T)`, `q = g (1 − e) / (1 − g)`:
   `C = −κθ T a / p − (2κθ / ξ²) Log1p(q)`, `D = −a (1 − e) / (p (1 − g e))`,
   `φ(u) = Complex.Exp(C + D v0)`, for complex `u`. This is algebraically the little-trap form, with
   `b − d = −ξ² a / p`, so no difference `b − d` is ever formed and `1/ξ²` multiplies only
   `Log1p(q) = O(ξ²)`. `Log1p(q) = (0.5 log1p(x(2 + x) + y²), atan2(y, 1 + x))` for `q = x + i y`,
   with `log1p(t) = t` if `1 + t == 1`, else `Math.Log(1 + t) · t / ((1 + t) − 1)` (Goldberg 1991,
   Thm 4); not `double.LogP1`. `φ(0) = 1` at every corner; `φ(−i) = 1` within 1e-13 at every corner
   with κ − ρξ > 0. At κ − ρξ <= 0, g is singular at u = −i only (b + d = 0); the pricer never
   evaluates there (nodes `u_j − i/2`). There the martingale is checked by the price: `CallPrice`
   tends to S0 as K/S0 tends to 0, against the reference script.
2. **Price** (Lewis 2000; T2): `C(K, T) = S0 − J`, `J = (√(F K) e^{−rT} / π) ∫₀^∞ Re[e^{i u ln(F/K)}
   φ(u − i/2)] / (u² + 1/4) du`, integrated on a `Lab15Nodes` set for (model, T, k̂, K_hi):
   `s = √(v̄ T)`, `v̄ = θ + (v0 − θ)(1 − e^{−κT})/(κT)`; `h = min(12/k̂, 4/s)` (12/k̂ = +∞ at k̂ = 0);
   breakpoints `b₀ = 0`, `b₁ = 1/2`, `b_{n+1} = b_n + min(b_n, h)`. After each new breakpoint b the
   tail check `T_b = (√(F K_hi) e^{−rT} / π) |φ(b − i/2)| / b` (non-finite counts as +∞) stops the
   set when `T_b <= 1e-14 S0` (E = 0) or when it has 512 panels (E = T_b, the truncation bound:
   ∫_b^∞ of the integrand's modulus, assuming `|φ(u − i/2)|` non-increasing beyond b, which the gate
   checks as error <= E). Each panel gets the 16 Gauss-Legendre nodes. The result is clamped into
   `[max(S0 − K e^{−rT}, 0), S0]` only when it lies outside by at most `1e-10 S0`; further outside it
   is reported and the implied volatility is undefined (*Domain* 5), never silently clamped (T3).
   LAB15-2's bounds hold for every price whose set has E = 0 (DEC-533).
3. **Reuse.** One maturity's set is built once and reused by all its strikes (`CallPrices`). The
   Smile run builds 40 sets: for even j a grid set (used by the smile at j = 10, 20, 40, the surface
   and the term point), for odd j a `ForStrike` set at K = S0 (the term point only); 211 strike
   sums. Each set is one work item (R2): measured 7 973 φ over 40 items at the defaults (about 199
   each), at most 8 704 per item; at the worst capped corner 31 of 40 items capped at T 3 (325 567
   φ at r −0.02), about 212 640 at T 0.1. The surface item computes 580 strike sums and inversions and no φ
   (T4). Counts corrected at task 3.
4. **Black–Scholes limit.** As ξ → 0 with v0 = θ, `C` tends to `BlackScholes.Price(Call, S0, K, T, r,
   √v0)` *(Q-033)*; LAB15-1 is tested at ξ = 0.01, ρ = 0, v0 = θ, T = 1 within 3e-6 S0 (measured
   worst 2.39e-6 S0 at K/S0 1.0375, O(ξ²)).
5. **Implied volatility** (T5): the out-of-the-money price comes from J directly - for `K <= F` the
   put `K e^{−rT} − J` with `OptionType.Put`, else the call `S0 − J` with `OptionType.Call` (the same
   J, parity by construction, no parity subtraction) - inverted by
   `BlackScholes.TryImpliedVolatility`. Undefined with `NoImpliedVolatility` when that price is below
   max(`ImpliedPriceFloor` x S0, `TruncationFloorMultiple` x E), E being the truncation bound of the
   set that priced it (DEC-533; T6), or when `TryImpliedVolatility` returns false (outside its
   no-arbitrage interval or its bracket [1e-4, 5]).
6. **Smile, term structure, surface**: the grids of *Types*, every value by item 5; `AtmVolatility`
   and `Skew` from the smile row at T; nothing depends on the seed or a Paths or View key.
7. **Theory** (`Lab15Theory.For`): Feller as stated; `CheckPrice` =
   `Lab15Heston.CallPrice(CheckStrike, T).Price`, `CheckTruncationBound` its bound (tech-lead);
   `AtmVolatility` = item 5 at K = S0, T. O(at most 8 704) φ per call.
8. **Grid cache.** The run caches the last `Lab15Smile` and `Lab15Surface` keyed by (`Lab15Model`
   with `Spot` = 1.0, T) by exact `double` equality; every grid value, `Lab15Theory.AtmVolatility`
   and `Lab15Theory.ImpliedVolatility` (at moneyness strike / Spot) are computed at S0 = 1 with
   strike = moneyness, so they are the same doubles for every S0 and an `s0` change is a cache hit;
   prices (`CallPrice`, `CheckPrice`) stay at the actual S0; engine-versioned (ENG-44).
   `SmilesComputed` and `SurfacesComputed` count builds (T10).
9. **Updates** through `Retarget` (Q-068 adds the Paths part); after any sequence the run equals a new
   run with the final inputs: a model key other than `s0` sets Smile `Ready` 0 (cache miss); `s0`,
   `kstar`, `paths`, `steps`, `tab` or the seed change nothing on Smile (an `s0` change updates only
   `Theory`).

**Gate before `/plan`: the corner sweep** (tech-lead, T3, T6) - **passed 2026-10-30**. The reference
script prices the corners T in {0.0025, 0.1, 3}, v0 and θ in {0.0025, 0.25}, ξ in {0.01, 1.5}, ρ in
{±0.95}, κ in {0.1, 10}, K/S0 in {0.5, 0.7, 1, 1.4, 2}, S0 in {10, 300}, through single-strike, grid
and ATM sets, against references checked against 30-digit mpmath. It requires (i) every price whose
set has E = 0 within absolute 1e-12 S0, and none further than 1e-10 S0 outside the no-arbitrage
interval; (ii) every price with E > 0 within E of the reference; (iii) LAB15-2's reference points
within relative 1e-6, with E = 0; (iv) φ within absolute 1e-14 of 30-digit mpmath at the nodes of
T 3, κ 10, ξ 0.01, θ 0.25.
*Results:* (i) worst 7.9e-16 S0 (single, T 0.0025, θ 0.25, κ 10, ξ 1.5, K/S0 1.4), outside at most
3.6e-16 S0; (ii) 0 of 424 capped prices beyond E (248 single, 168 grid, 8 ATM; all at v0 0.0025,
ξ 1.5), worst error/E 2.7e-2;
(iii) worst 1.3e-11, none capped; (iv) worst 2.2e-16 (the cancelling form: 1.1e-10). Undefined per
smile row (T/4, T/2, T) at the worst capped corner (v0 = θ 0.0025, κ 0.1, ξ 1.5, ρ −0.95): T 3,
r 0.1: 17, 11, 0 of 57 (r −0.02: 17, 12, 11); T 0.1: 48, 39, 30 (36, 28, 24 by the 1e-9 floor alone).

## Acceptance

Tolerances (Q-039's): doubles at relative 1e-12 or absolute 1e-12 near zero; goldens from this
implementation at 1e-12; LAB15-2's reference at relative 1e-6. **References** (tech-lead, T7): 16
parameter sets - the defaults, the four doc 05 presets, and 11 one-key corners from the defaults (ξ
1.5; ρ −0.95, 0.95; κ 0.1, 10; T 0.1, 3; v0 0.0025, 0.25; θ 0.0025, 0.25) - at K/S0 0.7, 1, 1.4,
keeping only points whose call price is at least 1e-6 S0 (so absolute 1e-12 S0 implies relative
1e-6); dropped: T 0.1 at K/S0 1.4 (price 3.4e-14 S0). By an independent mpmath script (mp.dps 60, P1/P2 over the
little-trap function, tanh-sinh), 25 digits on the exact doubles, cited in the test header as
`BlackScholesTests`' are; anchored on Fang and Oosterlee 2008's test case, copied at implementation.
The φ references (30 digits) come from mpmath at mp.dps 60 on the original little-trap form (not
the cancellation-free rewrite, so independent of it), on the exact double arguments.
The script is not committed; the node table is code literals. **Test
sizes** (08): every test under a second.

```
Kmg.Lumini.Quant.LabEngine.UnitTests
Lab15HestonTests: CharacteristicFunction_AtZero_IsOne, CharacteristicFunction_AtMinusI_IsOneWhereKappaAboveRhoXi (martingale), CharacteristicFunction_SingularCorner_NodeValuesAreFinite (κ − ρξ <= 0), CallPrice_SingularCornerStrikeToZero_TendsToSpot (martingale by price, against the reference script), CharacteristicFunction_LongMaturityHighVolOfVol_IsContinuousInU (T 3, ξ 1.5, ρ ±0.95, against mpmath), CallPrice_ReferencePoints_WithinOneEMinusSixRelative (LAB15-2), CallPrice_Xi001Rho0EqualVariancesT1_IsBlackScholesAtRootV0 (LAB15-1, Domain 4's tolerance), CallPrice_ParameterCornersWithZeroTruncationBound_WithinNoArbitrageBounds (LAB15-2: the 2^8 corners of the model keys, plus T/40 at T 0.1, at the gate's K/S0; fails beyond 1e-10 S0 outside), CallPrice_OutsideBoundsWithinRounding_IsClamped, CallPrice_FarOutsideBounds_IsReportedAndVolatilityUndefined (both through an internal seam), CallPrice_IsDecreasingAndConvexInStrike_AtDefaults, CallPrices_MatchCallPricePerStrike_WithinOneEMinusTwelve (k̂ differ), QuadratureTable_IsGaussLegendre16 (weights sum to 1, exact for y^31), CallPrice_Defaults_MatchesPinnedV1GoldenValues, CharacteristicFunction_SmallXiLargeKappaTheta_MatchesMpmathWithinOneEMinusFourteen (T 3, κ 10, ξ 0.01, θ 0.25, v0 0.25 and 0.0025, ρ ±0.95, u in {0, 1, 10, 100, 1000} − i/2; absolute; 30-digit mpmath literals), Log1p_SmallComplexArgument_MatchesReferenceWithinOneEMinusFifteenRelative, Log1p_LargeArgument_EqualsComplexLog, Log1p_RealTiny_ReturnsArgument
Lab15NodesTests: For_Breakpoints_AreZeroHalfThenDoublingCappedAtWidth, ForStrike_KhatZero_UsesDecayWidthOnly, For_Defaults_ConvergesWithZeroTruncationBound, For_CappedCorner_StopsAtMaxPanelsWithPositiveBound, For_CappedCorner_BoundIsAtLeastTheReferenceError, ForGrid_CoversSmileAndSurfaceStrikes
Lab15TheoryTests: Feller_IsTwoKappaThetaAgainstXiSquared, FellerHolds_AtDefaults_AndFailsForEquitySkewAndTryVarianceHitsZero (LAB15-4), Feller_Violated_NoParameterClamped (LAB15-4), CheckPrice_IsCallAtKstarTimesS0, AverageVariance_IsTheStatedMean, For_InvalidParameters_Throws, CallPrice_StrikeOrMaturityOutOfRange_Throws, ImpliedVolatility_StrikeOrMaturityOutOfRange_Throws, CheckTruncationBound_Defaults_IsZero, CheckTruncationBound_CappedCorner_IsPositiveAndBoundsTheReferenceError (v0 = θ = 0.0025, κ 0.1, ξ 1.5, ρ −0.95, T 3, kstar 1), CheckPrice_CappedCorner_IsDefinedAndNotClampedBeyondRounding
Lab15SmileTests: Grids_AreTheStatedMoneynessAndMaturities, TermMaturities_ContainSmileAndSurfaceMaturities, ImpliedVolatility_BelowForward_InvertsThePut, ImpliedVolatility_AboveForward_InvertsTheCall, ImpliedVolatility_PriceBelowFloor_IsUndefinedWithReason, ImpliedVolatility_OtmPriceBelowThousandTruncationBounds_IsUndefinedWithReason, ImpliedVolatility_OutsideBracket_IsUndefinedWithReason, Smile_Xi001Rho0EqualVariancesT1_EveryDefinedVolatilityWithinOneEMinusThreeOfRootV0 (LAB15-1), Smile_Xi001Rho0EqualVariancesT1_EveryStrikeAtTIsDefined (LAB15-1 is not vacuous), Skew_NegativeRhoIsPositive_PositiveRhoIsNegative, Skew_IsVolatilityAtPointNineMinusAtOnePointOne, AtmVolatility_EqualsTheoryAtmVolatility, AtmVolatility_EqualsTheoryAtmVolatility_AtNonUnitSpot, Smile_DoesNotDependOnSpot (bit-equal grids at S0 50, 100, 237.5), VolatilityRange_IsOverDefinedValues_NullWhenNone, Accessors_OutOfRange_Throw, Surface_ReusesSmileNodeSets_ComputesNoCharacteristicFunction, Surface_EqualsDirectComputation, Smile_DoesNotDependOnSeedOrPathsTabKeys (LAB15-5, FIN-04), Smile_Defaults_MatchesPinnedV1GoldenValues, Smile_ParameterCorners_DefinedOrUndefinedWithReasonNeverNaN
LabDefinitionTests: Defaults_Lab15_AreTheTableDefaults, Lab15_DefinitionInvariants_Hold, Lab15_SlugKeysAndClasses_AreTheDecidedValues, Lab15_ProgressMaxOf_IsNullOnSmileAndPathsOnPaths, Lab15_PresetsAndTryThis_HaveTheDecidedIdsAndValues, Lab15_HasNoConstraintOrProductLimit
PresetTests: ApplyTo_EveryLab15Preset_SetsTheFiveVarianceProcessValuesOnly, ApplyTo_EveryLab15PresetAndTryThis_FromAnyPresetState_IsValid
LabLinkFormatTests (Links/): Format_Lab15Defaults_IsVersionAndSeedOnly, Format_Lab15EveryKey_WritesThem_TOnlyOnPaths
LabLinkParseTests (Links/): Parse_Lab15FormattedLink_RoundTripsWithNoRejectedKey, Parse_Lab15OutOfRange_FallsBackAndNamesKey (xi=0, rho=-1, v0=0.3, steps=600, maturity=0.05, tab=surface), Parse_Lab15SmileWithT_IgnoresIt
Lab15ParametersTests: From_Defaults_IsTheTypedDefaults, From_InvalidValues_Throws, ToValues_From_RoundTrips, CheckStrike_IsSpotTimesMoneyness
Lab15RunTests: Smile_IsFortyOneWorkItems_MaturitiesThenSurface, Fill_ToForty_ComputesNoSurface, Fill_MaturityItem_BuildsOneNodeSet, Fill_CharacteristicFunctionCeiling_StopsBetweenItemsAndCompletesTheStartedOne, Fill_AnyChunkingOrCeiling_GivesTheSameSmileAndSurface, Fill_CeilingNotPositive_Throws, Snapshot_TheoryOnEveryTabAndProgress (R4), Snapshot_SmileTab_CarriesSmileAtFortyAndSurfaceAtFortyOne, Retarget_ModelChange_ResetsSmileReady, Retarget_KstarPathsStepsTabSeed_ComputeNothingOnSmile, Retarget_SpotChange_ComputesNothingOnSmileAndUpdatesTheory (SmilesComputed and SurfacesComputed unchanged, CheckPrice changes), Snapshot_SmileAndSurfaceRebuiltOnlyWhenTheirKeyChanges, PathsTab_MaxIsZeroUntilQ068, Update_AnySequenceOfChanges_EqualsNewRunWithFinalInputs (s0 changes included), Snapshot_EachCall_ReturnsFreshObjects (a fresh Lab15Snapshot and Lab15Theory; the same cached Smile and Surface while the key is unchanged), Fill_NegativeArguments_Throw, Unfilled_ReadyIsZeroAndComputesNothing
```

LAB15-3 is Q-068's; LAB15-6 and the Q badge half of LAB15-5 are Q-069's and Q-070's. LAB01-LAB14's
tests keep passing.

## Architecture docs at merge

- `quant/labs/lab15-heston-and-stochastic-volatility.md` (new): *Engine* (*Domain* 1-9, the
  measured worst errors) and *Engine tests*.
- `01-Solution-Structure.md`, *Quant lab engine*: a *LAB15's generation* heading, the lab folder,
  `NoImpliedVolatility`.
- Doc 05 LAB15 (a task): the measured tolerances and the reference points.

## Plan

Engine only, inside out, as Q-039 and Q-065: the LAB15 definition and the characteristic function
with its quadrature table in parallel; then the node sets, pricer, inversion and theory; then the
smile, surface, run and snapshot, and doc 05. No `*.Sdk`, no endpoint, no migration, no deployment
order, no new project (no `Lumini.slnx` change).

- **Start gate**: the code starts after Q-069 passed review (DEC-236) - met, Q-069 is Accepted
  (`spec/Q-069-lab15-page-smile`). The corner sweep passed (*Domain*); no further gate.
- **Downstream**: Q-068 (Accepted, `spec/Q-068-lab15-model-paths`) builds on task 4's `Lab15Run`:
  its 41-item Smile run (`SmileMaturityItemCount`, `SmileMax`) and both `Fill` overloads, with their
  ceiling semantics (R2). Task 4 keeps exactly the shapes of *Types*, so Q-068 adds the Paths sub-run
  and `Lab15Snapshot.Paths` without changing them.
- **One-way doors**: the LAB15 link keys (task 1's link tests) and engine v1 LAB15 values (task 3's
  price goldens, task 4's smile, term and surface goldens).
- **Shared files.** `LabDefinitionTests.cs`, `PresetTests.cs` and the `Links/` tests in task 1 only;
  `UndefinedReason.cs` in task 3 only; `Lab15Heston.cs` and `Lab15HestonTests.cs` in tasks 2 and 3
  (3 after 2); doc 05 in task 5 only. `BlackScholes.cs` is read, not changed (`Price`,
  `TryImpliedVolatility` as they stand); nothing of LAB01-LAB14 changes (LAB12's selector, DEC-453,
  is out of scope).
- **Size**: task 4 is the largest (four types, two test files); the run needs the smile and the
  surface to compile, so there is no parallel seam and it stays one task.
- **Test sizes**: *Acceptance*'s size rule; a task runs `test/Quant/Kmg.Lumini.Quant.LabEngine.UnitTests`
  while working, and the solution build and tests once before its commit.

## Tasks

Waves: Wave 1: 1, 2 - Wave 2: 3 - Wave 3: 4, 5.

- [x] 1. LAB15 definition and inputs: `Lab15` (every constant of *LAB15 definition*, ids, choice
  indexes, definition with `ProgressMaxOf` null on `smile` and `paths` on `paths` (R1), presets, Try this with
  DEC-532's progress), `Lab15Tab`, `Lab15Parameters` (*LAB15 definition*, *Types*). Tests: every
  `LabDefinitionTests`, `PresetTests`, `LabLinkFormatTests`, `LabLinkParseTests` and
  `Lab15ParametersTests` entry. **One-way door: the LAB15 link keys.** - Depends on: none
- [x] 2. Characteristic function and quadrature table: `Lab15Model`, `Lab15Quadrature` (its constants
  and the table below), `Lab15Heston.CharacteristicFunction` and both `Log1p` (*Domain* 1). The table,
  16-point Gauss-Legendre on (0, 1), 17 significant digits, as code literals:
  `Nodes` = 0.0052995325041750337, 0.027712488463383712, 0.067184398806084128,
  0.12229779582249848, 0.19106187779867813, 0.27099161117138631, 0.35919822461037054,
  0.45249374508118128, 0.54750625491881872, 0.64080177538962946, 0.72900838882861369,
  0.80893812220132187, 0.87770220417750152, 0.93281560119391587, 0.97228751153661629,
  0.99470046749582497; `Weights` = 0.013576229705877047, 0.031126761969323946,
  0.047579255841246392, 0.062314485627766936, 0.074797994408288366, 0.084578259697501269,
  0.091301707522461794, 0.094725305227534248, then the same eight in reverse (sum 1).
  The 30-digit mpmath reference literals of the phi tests (and of `Log1p`'s) are generated by the
  implementer with mpmath at mp.dps 60 on the original little-trap form (not the cancellation-free
  rewrite), on the exact double arguments, as *Acceptance* says, and cited in the test header; no
  script is committed. Tests: `CharacteristicFunction_AtZero_IsOne`,
  `CharacteristicFunction_AtMinusI_IsOneWhereKappaAboveRhoXi`,
  `CharacteristicFunction_LongMaturityHighVolOfVol_IsContinuousInU`,
  `CharacteristicFunction_SmallXiLargeKappaTheta_MatchesMpmathWithinOneEMinusFourteen`,
  `QuadratureTable_IsGaussLegendre16`, `Log1p_SmallComplexArgument_MatchesReferenceWithinOneEMinusFifteenRelative`,
  `Log1p_LargeArgument_EqualsComplexLog`, `Log1p_RealTiny_ReturnsArgument`. - Depends on: none
- [x] 3. Node sets, pricer, inversion and theory: `Lab15Nodes` (`ForGrid`, `ForStrike`, breakpoints,
  tail check, 512-panel cap, truncation bound), `Lab15Heston.CallPrice` and `CallPrices` with the
  clamp and its internal seam, *Domain* 5's out-of-the-money inversion (one internal helper in the lab
  folder, shared by `Lab15Theory` and task 4; no new public type) with `public sealed record
  NoImpliedVolatility : UndefinedReason` (as `NonFiniteGridPrice`), and `Lab15Theory` (*Domain* 2,
  3's set reuse, 4, 5, 7; 8's unit-spot rule for `AtmVolatility` and `ImpliedVolatility`). The price
  references (the 16 sets, the singular and capped corners) are generated by the implementer as
  *Acceptance* says - mpmath at mp.dps 60, P1/P2 over the little-trap function, tanh-sinh, 25 digits
  on the exact doubles, anchored on Fang and Oosterlee 2008 - and cited in the test header; no script
  is committed. Tests: every other `Lab15HestonTests` entry
  (`CharacteristicFunction_SingularCorner_NodeValuesAreFinite` and every `CallPrice`/`CallPrices`
  one, 10), and every `Lab15NodesTests` and `Lab15TheoryTests` entry. **One-way door: engine v1
  LAB15 prices.** - Depends on: 1, 2
- [x] 4. Smile, surface, run and snapshot: `Lab15Smile`, `Lab15Surface`, `Lab15Run` (41 work items,
  both `Fill` overloads with the phi ceiling, `Retarget`, the grid cache keyed by (`Lab15Model` with
  `Spot` 1.0, T), `SmilesComputed` and `SurfacesComputed`, Paths `Max` 0), `Lab15Snapshot` (*Domain*
  3, 6, 8, 9, R2, R4, *Accessors*). Tests: every `Lab15SmileTests` and `Lab15RunTests` entry.
  **One-way door: engine v1 LAB15 smile, term and surface values.** - Depends on: 1, 3
- [x] 5. Product spec: doc 05 LAB15 gains the measured tolerances (*Domain* 4's worst 2.39e-6 S0,
  the corner sweep's results) and the reference points (the 16 sets' prices from task 3's test
  header), as *Architecture docs at merge*'s doc 05 item. No tests (documentation).
  Mechanical: yes. - Depends on: 3

## Review

Not reviewed: review=none (owner's default); security-reviewer not selected (the range touches only the LabEngine library and docs).

## Open questions

- T1 characteristic function? Little trap, principal-branch `Complex`, reused by LAB12's selector - decided by tech-lead; cancellation-free C and D with Log1p - decided by tech-lead (gate rerun); where κ − ρξ <= 0 the martingale is checked by the price as K → 0 - decided by tech-lead (review).
- T2 Lewis or P1/P2? Lewis's single integral - decided by tech-lead; how the page says so is Q-069's (product-owner).
- T3 quadrature? Truncated composite 16-node Gauss-Legendre per (model, T, k̂, K_hi), widths 12/k̂ and 4/s, tail 1e-14 S0, 512-panel cap with truncation bound E - default proposed by tech-lead (gate rerun); **gate**: the sweep to T 0.0025 and K/S0 0.5..2 - decided by tech-lead (review); the corner test fails beyond 1e-10 S0 outside the bounds - decided by the main agent (review).
- Truncation cap: option (a), DEC-533 - decided by product-owner (method and the 1000 E threshold by tech-lead).
- T4 drag frame? Staged; the surface held dimmed until release unless all 41 items fit 33 ms at x6 (R2) - default proposed by tech-lead, the held surface by product-owner (DEC-531); **gate**: measured in Q-069; re-cut to 40 maturity items plus the surface, with a φ ceiling per fill call, after the gate measured up to 325 527 φ per smile - decided by tech-lead (ENG-62).
- T5 inversion? The OTM option relative to the forward, its price from J directly - decided by tech-lead.
- T6 floor? `ImpliedPriceFloor` 1e-9 × S0 (premise: absolute 1e-12 S0 where E = 0, kept by the cancellation-free φ, not by a looser tolerance) and `TruncationFloorMultiple` 1000 × E where E > 0 (DEC-533) - tech-lead / product-owner. LAB15-1 checks every defined volatility and asserts all are defined - decided by product-owner; at ξ 0.01, ρ 0, v0 = θ, T 1 within the measured O(ξ²) difference - decided by tech-lead (review).
- T7 reference? mpmath P1/P2 at 60 digits, one published anchor; 16 sets, points under 1e-6 S0 dropped - decided by tech-lead.
- T8 grids and accessors? Pinned integer-ratio grids; Skew undefined when either volatility is; `Estimate`s built once - decided by tech-lead (review).
- T9 Try this progress? End on Paths items, Keep on Smile items (DEC-532) - decided by product-owner.
- T10 cache key without S0? Yes: grid and implied volatilities at S0 = 1, key (model with Spot 1.0, T) (ENG-44) - decided by tech-lead.
- Work cited: Heston, S. L. (1993), Review of Financial Studies 6(2), 327–343, doi 10.1093/rfs/6.2.327 - verified (RePEc, Scilit); verbatim in Q-069's copy file.
