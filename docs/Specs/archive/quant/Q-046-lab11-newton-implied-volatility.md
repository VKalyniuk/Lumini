# Q-046 - LAB11 Newton implied volatility

- **Status:** Implemented
- **Tier:** 1 - one engine method's root search inside the Quant lab engine, plus one Methodology
  sentence; no SDK contract, persistence, auth or layer crossing.
- **Services:** Quant (`Kmg.Lumini.Quant.LabEngine`, `Kmg.Lumini.Quant.Web`)
- **Architecture docs:** docs/Architecture/quant/labs/lab11-dupire-and-local-volatility.md,
  docs/Architecture/quant/status.md

## Problem

`BlackScholes.TryImpliedVolatility` (`src/Quant/Kmg.Lumini.Quant.LabEngine/BlackScholes.cs`) bisects
on `[ImpliedVolatilityMin, ImpliedVolatilityMax]` = [1e-4, 5] until the bracket is narrower than
`ImpliedVolatilityTolerance` (1e-12): 43 halvings plus 2 bracket-check `Price` calls, 45 per item.
Its one caller, `Lab11Run.ImpliedCell`, runs it for each of the 2 550 quote cells
(`Lab11Stages.Implied`) at ~0.17 ms per item at x6, ~434 ms in all - the bulk of Q-038's release
floor of ~530 ms for any cap (Q-038, *Review*, P-2) against ENG-61's 500 ms; it adds to load and
reopen (DEC-355). `MethodologyText.LocalVolatility` says "by bisection to 1e-12".

## Outcome

- `TryImpliedVolatility` uses a safeguarded Newton iteration with the same signature, `false`
  cases and argument rules: about 18 evaluations per cell on the quote grid at sigma 0.2 and 10 at
  0.35, against 45.
- Every displayed implied value is unchanged beyond relative 1e-9; on flat cells it is
  bit-identical to today's bisection (rule 4a). `EngineVersion.Current` stays 1 (rule 11).
- Every existing `BlackScholesTests` implied-volatility test and every `Lab11RunTests` test -
  LAB11-1/-2 (DEC-341), both v1 goldens - pass unchanged; the stopping test changes its comment only.
- The load, release and reopen cases are re-measured at x6 and recorded in DEC-410 (rule 12).

## Out of scope

- The other DEC-355 residuals: drag p95 (the fixed per-update cost), island retention (its own
  framework spec), AOT or a worker (DEC-180, `quant/status.md`, *Deferred*).
- Re-cutting LAB11's work items or caps (Preview 300, Hold 250, DEC-54 stand).
- A rational-approximation inversion; other root searches (`StudentT.InverseCdf` stays).

## Contracts

No `*.Sdk`, endpoint or link-key change. The public method keeps its shape; an internal overload
reports the iteration count (every `Price` evaluation in the loop, a restart's bisection included)
and the public one discards it:

```csharp
public static bool TryImpliedVolatility(
    OptionType type, double price, double spot, double strike, double maturity, double rate, out double volatility)
internal static bool TryImpliedVolatility(
    OptionType type, double price, double spot, double strike, double maturity, double rate,
    out double volatility, out int iterations)
internal static double PriceAndVega(
    OptionType type, double spot, double strike, double maturity, double rate, double volatility, out double vega)
```

Rules - the iteration copies `StudentT.SolveTail` (`StudentT.cs`), in sigma instead of `u`:

1. **Unchanged front.** Argument checks and every `false` case keep today's order and result,
   `volatility = 0`: `maturity == 0`; non-finite price; price not strictly inside the no-arbitrage
   interval; price outside `[Price(ImpliedVolatilityMin), Price(ImpliedVolatilityMax)]`.
   `ImpliedVolatilityMin`/`Max` keep their values.
2. **Start.** `x0 = Math.Clamp(Math.Sqrt(2 * Math.Abs(Math.Log(spot / discountedStrike)) / maturity),
   ImpliedVolatilityMin, ImpliedVolatilityMax)` (Manaster-Koehler), reusing `discountedStrike`;
   calls and puts alike, no at-the-money branch.
3. **Each iteration**, bracket first: evaluate price and vega at `x` by `PriceAndVega`; price below
   `price` -> `low = x`; above -> `high = x`; equal -> return `x`.
4. **Newton step or fallback.** `dx = -(Price(x) - price) / vega`. The next iterate is the bracket
   midpoint instead when vega is not (finite and above 0), when `x + dx` is not inside
   `[low, high]`, or when `|dx|` exceeds half the step before last (rtsafe, as `SolveTail`).
   4a. **Flat restart.** When `x0`, or an iterate reached by an accepted Newton step (never a
   fallback midpoint), has vega below 1e-3 or not finite, Newton is abandoned and today's bisection
   loop runs verbatim from `[ImpliedVolatilityMin, ImpliedVolatilityMax]` (the front `Price`
   checks are not repeated); its result is returned.
5. **Stop.** After the move, stop when `|dx| <= ImpliedVolatilityTolerance` or
   `high - low < ImpliedVolatilityTolerance`; return `true` with the last iterate. No
   price-residual test. `ImpliedVolatilityTolerance` keeps its name and 1e-12.
6. **Cap.** `ImpliedVolatilityMaxIterations` stays 100 as a work bound, not a proven convergence
   bound; reaching it returns `true` with the last iterate, which lies inside the bracket. The
   acceptance grid shows the cap is never reached on LAB11's ranges.
7. **`PriceAndVega`** computes `d1` exactly as `PriceAndDelta` does (`D1`, `d2 = d1 - v`, the same
   discounted strike), so its price has `Price`'s bits and its vega `Vega`'s.
8. **Accuracy.** Within 1e-12 of the generating volatility where vega >= 1 (the goldens' vega
   threshold; their tolerance is 1e-10); within 1e-9 where vega >= 1e-3; bit-identical to Q-037's
   bisection where rule 4a restarts.
9. **Deterministic.** Same arguments, same bits, in prerender and WebAssembly alike.
10. **Docs in code.** The XML docs of `TryImpliedVolatility` and the four constants describe the
    new search (`ImpliedVolatilityMaxIterations` no longer says "the tolerance stops it first").
11. **Engine version.** `EngineVersion.Current` stays 1 (links `v=1`) provided every pinned LAB11
    golden passes unchanged, implied values differ from bisection's by less than relative 1e-9 on
    every defined cell (doc 03, section 3.6; holds by rule 4a), and no displayed digit changes in
    the Implied heatmap and its tooltip, the T\* slice and the readouts at the defaults, `try-noise`
    and `try-smoothing`. Otherwise it bumps per ENG-44 with the link notice; no re-pinning.
12. **Perf gate.** 500 ms is the target, not a merge blocker. The merge is blocked only if
    `l11-release-skew-default` is not below 728.7 ms or `l11-reopen-default` is above 1 761 ms
    (Q-038's x6 values); load recorded, release reported against 500 ms, reopen against 1 100.
13. **Methodology.** `MethodologyText.LocalVolatility`'s inversion sentence and XML summary change
    as in `Q-046-lab11-newton-implied-volatility.copy.md`; the rest stays.

## Domain

No aggregate, event or migration. Only `Lab11Run`'s implied surface can move, within rule 11; nothing
else in the engine reads it.

## Acceptance

Small, fast data only: single prices and LAB11's quote grid; no x6 runs in unit tests.

```
Kmg.Lumini.Quant.LabEngine.UnitTests (BlackScholesTests)
- TryImpliedVolatility_RoundTripsPriceAcrossVolatilities            (unchanged, rule 8)
- TryImpliedVolatility_PutAndCall_AgreeByParity                     (unchanged)
- TryImpliedVolatility_PriceAtOrOutsideBounds_IsFalse               (unchanged, rule 1)
- TryImpliedVolatility_InvalidArguments_Throw                       (unchanged, rule 1)
- TryImpliedVolatility_StopsWithinToleranceOrIterationCap           (comment only; rules 5, 6, 8)
- TryImpliedVolatility_MatchesBisectionReference_WithinTolerance    (rules 8, 11; a test-local copy
  of today's loop, a few strikes incl. one flat wing: bit-equal there, relative 1e-9 elsewhere)
- TryImpliedVolatility_FlatPriceInVolatility_MatchesBisectionBitForBit   (rule 4a; deep ITM, short T)
- TryImpliedVolatility_DeepWingShortMaturity_ConvergesInsideBracketWithinCap   (rule 4; true, price
  round-trip 1e-10, iterations < 100)
- TryImpliedVolatility_SameArguments_ReturnSameBits                 (rule 9)
- TryImpliedVolatility_LabElevenQuoteGrid_MeanIterationsBelowTwenty (rules 2-6, 4a; internal
  overload, `Lab11Grid.QuoteMaturity(m)` m 0..49 x `QuoteStrike(q)` q 0..50, call, r 0, S0 100,
  prices at sigma 0.2 and 0.35; over cells returning true: mean <= 20, each
  < `ImpliedVolatilityMaxIterations`, at the money > 0 and < 43)
- PriceAndVega_MatchPriceAndVega_BitForBit                          (rule 7)

Kmg.Lumini.Quant.LabEngine.UnitTests (Lab11RunTests, all unchanged)
- Implied_IsBlackScholesInversionOfEachSmoothedQuote
- Snapshot_ConstantVolatility_ImpliedAndRecoveredWithinDecidedTolerance   (DEC-341)
- Snapshot_Defaults_MatchesPinnedV1GoldenValues                     (rule 11)
- Snapshot_NoisySmoothedRun_MatchesPinnedV1GoldenValues             (rule 11)

Kmg.Lumini.Quant.Web.UnitTests (MethodologyTextTests)
- Lab11_StreamsAndLocalVolatility_AreVerbatim                       (expected text per rule 13)
```

By hand at review: rule 9's prerender/WebAssembly equality and rule 11's displayed digits. Perf (not
a unit test; `test/Quant/perf/measure.mjs`, Release publish, Production, median of 3 - three runs if
the script does not repeat): `--throttles 6 --cases "^l11-(load|release|reopen)-"`, compared with
Q-038's release 728.7 ms, reopen 1 761 ms, load longest task 2 558 ms; no drag, surface or memory
cases. *Review* records these numbers, the mean and max iterations per sigma and the restart count.

## Architecture docs at merge

- `docs/Quant/spec/07-decisions.md`: at close-out (no placeholder row before), DEC-410 by
  product-owner, spec Q-046 - LAB11 implied inversion by safeguarded Newton; x6 release, reopen
  and load numbers replacing DEC-355's release and reopen; engine version stays 1 (ENG-44, section
  3.6); DEC-355's release residual closed if release <= 500 ms, else still named under DEC-180.
  DEC-355 is not edited.
- `quant/labs/lab11-dupire-and-local-volatility.md`: *Caps*, *Performance* (new numbers, the
  *Problem*'s floor wording, no Newton lever), *Implied volatility* (the search, rule 4a), *Engine
  tests*, *Current state*.
- `quant/status.md`: the *LAB11 implied inversion speed* item becomes, if release <= 500 ms, the
  reopen residual pointing at island retention; else "LAB11 release over 500 ms at x6", next lever
  the fixed per-update cost, then AOT or a worker.

## Plan

1. **Engine** (`src/Quant/Kmg.Lumini.Quant.LabEngine/BlackScholes.cs`, `BlackScholesTests`): rules 1-11 -
   one chain over one file and its tests.
2. **Methodology copy** (`Text/MethodologyText.cs`, `MethodologyTextTests`): rule 13.

The review round runs the perf cases (rule 12), the by-hand checks (rules 9, 11) and records the
iteration counts. No migration, no SDK contract, no deploy order.

## Tasks

Wave 1: 1, 2

- [x] 1. `BlackScholes`: internal `PriceAndVega` (rule 7), internal `TryImpliedVolatility(..., out int
  iterations)` with the Manaster-Koehler start, bracket-then-step, rtsafe fallback, the stop, the cap
  and rule 4a's restart (rules 2-6, 4a, 8, 9), the public overload discarding the count, XML docs
  (rule 10); every `BlackScholesTests` name in *Acceptance*; `Lab11RunTests` stay green unchanged -
  Depends on: none
- [x] 2. `MethodologyText.LocalVolatility`'s inversion sentence and XML summary per the copy file
  (rule 13); test `Lab11_StreamsAndLocalVolatility_AreVerbatim` - Depends on: none - Mechanical: yes

## Review

Reviewers run: code only - no security (the range is engine and text, no attack surface), no UI/UX
(no rendered change beyond one Methodology sentence). One round; no round 2 (only a minor).

| ID | Sev | Where | Problem | Disposition |
|---|---|---|---|---|
| CR-1 | minor | `BlackScholesTests.cs:406,415` | the flat-wing reference row was not flat, so the bit-equal branch never ran | fixed (0eb36f24) |

Results.

- **Iterations** over LAB11's quote grid (task 1, the internal overload): sigma 0.2 - 2 464 cells
  true / 86 false, mean 17.92, max 57, restarts 510, max relative difference vs bisection 3.9e-11,
  max error where vega >= 1 1.8e-14; sigma 0.35 - 2 523 / 27, mean 10.37, max 56, restarts 182,
  2.3e-11, 1.6e-14. Every restarted cell bit-equal to bisection; the cap is never reached.
- **Perf x6** (Release publish, Production, Chrome 156 headless, Intel UHD 630; the machine was
  loaded by other builds during runs 1-3, so runs 4-6 alternated with `main` 1b68b319 as a
  same-session control): release to final draw (`l11-release-skew-default`) branch median 633.9 ms
  (runs 4-6: 633.9 / 634.4 / 609.3; all six 634.2) vs Q-038 728.7 and same-session `main` 949.6 -
  passes rule 12's gate, misses ENG-61's 500 ms target; reopen (`l11-reopen-default`) 1 680.8 ms
  (runs 4-6: 1 680.8 / 1 771.9 / 1 586.9; all six 1 827.0) vs 1 761 and `main` 1 979.7 - passes,
  marginally; load longest task 2 468.8 ms (`main` 2 694.0, Q-038 2 558), recorded.
- **By hand** (rules 9, 11): at the defaults, `try-noise` and `try-smoothing`, Recovered and Implied,
  434 wing/edge cells' Implied tooltips, readouts, stage and SVG text identical to `main` 1b68b319;
  prerendered numeric text identical; prerender equals live readouts. Engine version stays 1 (rule
  11's three conditions hold).

## Open questions

1. Stop rule: `SolveTail`'s, 1e-12, constant unchanged (rule 5) - tech-lead, decided.
2. Cap 100 as a work bound (rule 6) - tech-lead, decided; iteration overload - tech-lead, default.
3. Start: Manaster-Koehler, clamped (rule 2) - tech-lead, decided.
4. Engine version: no bump under rule 11, else bump; no re-pin - product-owner, default; tech-lead agreed.
5. Perf gate: rule 12 - product-owner, decided; measurement scope - tech-lead.
6. DEC-355: new DEC-410 at close-out, DEC-355 untouched - product-owner, decided.
7. Methodology wording: the copy file (rule 13) - product-owner, decided; no DEC row.
8. Flat cells: restart into today's bisection (rule 4a; vega < 1e-3, Newton-reached iterates only)
   - tech-lead default, threshold and trigger by main agent from the spec-review simulation.
9. Spec-review SR-1..SR-6 accepted (rules 4a, 6, 8, 11, acceptance, budget) - main agent.
