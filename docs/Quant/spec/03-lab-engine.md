# 3. Lab Engine

Rules shared by all Learning Lab labs. Individual labs (documents 4–5) only state what differs. This is a behavioural specification: it defines what must be true, not how the code is organised.

## 3.1 State model

A lab's visible state is a pure function of its inputs:

```
view = render( lab, params, seed, progress, theme, layout )
data = generate( lab, params, seed, progress )      // independent of theme, layout, speed
```

| Concept | Meaning |
| --- | --- |
| **Lab definition** | Fixed per lab and engine version: parameter list with types, ranges, defaults and classes; generation method; theoretical references; explanation; presets. |
| **Params** | Current values of all parameters. Always valid (UX-14). |
| **Seed** | 32-bit unsigned integer, shown as 8 hex characters. |
| **Progress** | Integer `0 … P_max` in the lab's progress unit. A lab state may have no progress (deterministic states: LAB11, LAB12, LAB10's price tab); whether it has progress follows from its values. |
| **Playback** | `playing` / `paused`, speed. Not an input of `generate`. |
| **Result** | Data, estimates and references derived from the four inputs above. Each estimate is *defined*, *undefined (with reason)* or *provisional*. |

| ID | Rule |
| --- | --- |
| ENG-01 | **Determinism.** For the same lab version, params, seed and progress, `generate` returns the same result within the tolerances of 3.6 on any supported device. |
| ENG-02 | **Speed and pauses do not matter.** Playback speed, pauses, frame rate, batch sizes and whether data were computed ahead never change the result. |
| ENG-03 | **Path independence.** The result depends only on the current inputs, not on the history of how they were reached. Dragging σ from 1 to 3 and back to 2 gives exactly the state of opening the lab with σ = 2 directly. Scrubbing back and forth gives the same state as playing to that point. |
| ENG-04 | **Lifecycle.** Playback states: `ready` (progress 0) → `playing` ⇄ `paused` → `completed` (progress = P_max). Restart sets progress to 0 and keeps params and seed. A computation error sets `failed`: the last valid view stays visible, marked as partial, with the reason. A state without progress has no playback: it is always `completed`, or `failed` after a computation error, and Play, Pause, Restart and seeking do not apply to it. |
| ENG-05 | **No stale frames.** A computation started for older inputs never updates the view after newer inputs exist. |

## 3.2 Live parameters

**Decided:** models depend on user-controlled parameters and redraw dynamically (PRD-01). The engine achieves this with *fixed base randomness*: random inputs are drawn independently of the model parameters, and parameters only enter through a deterministic transform. Changing a parameter therefore re-transforms the same random inputs, so every point, bar and path moves continuously instead of being replaced by unrelated new data.

| ID | Rule |
| --- | --- |
| ENG-10 | **Base variates.** Every stochastic lab draws base variates — independent `U(0,1)` uniforms or `N(0,1)` normals — from streams determined only by the seed and the structural layout (ENG-31). Model parameters never affect which base variates are drawn or in which order. |
| ENG-11 | **Parameter classes.** Each parameter belongs to exactly one class: **Model** — enters only the deterministic transform or analysis of base variates (for example μ, σ, p, r, a confidence level). **View** — affects rendering only (bin count, log axis); never changes results. **Size** — the number of items (observations n, replicates R, paths M, points N, horizon steps); prefix-stable (ENG-13). **Structure** — changes the layout of base variates or the numerical grid (for example choice of distribution, time-step count K, FFT grid). Seed is its own class. Each lab's parameter table states the class. |
| ENG-12 | **Model change:** keeps seed and progress; re-transforms the same base variates; the view morphs (UX-13). |
| ENG-13 | **Size change:** item *i* always uses the same base variates regardless of the total count. Increasing a size appends new items; decreasing removes items from the end. Items that remain do not change. If progress exceeds the new maximum, it is clamped. |
| ENG-14 | **Progressive preview.** If recomputing for a new parameter value would exceed the frame budget (ENG-61), the engine first renders a preview computed on a stated prefix of the items, marks dependent readouts provisional (UX-43), and replaces it with the full result as soon as it is ready. Previews never replace final results in tests or shared states. The prefix is the first `Ready` progress units of the run - the items computed so far, in index order, across every other size dimension (DEC-44..46). |
| ENG-15 | **Structure or seed change:** keeps progress (clamped to the new maximum) and regenerates; the view cross-fades. |
| ENG-16 | **Continuity by construction.** For one-dimensional distributions, sampling uses the inverse-CDF transform of the item's uniform, `X = F⁻¹(U)`, so each sample moves monotonically and (for continuous F) continuously with the parameters. Labs specify their transform. |

Consequence: a parameter change never "throws away" the experiment. The old rule from draft v0.3 ("changing a mathematical parameter starts a new experiment and resets progress") is replaced by ENG-12…ENG-15.

## 3.3 Randomness

| ID | Rule |
| --- | --- |
| ENG-30 | **Generator.** A seeded, counter-based or splittable pseudo-random generator with ≥ 64-bit state and period ≥ 2⁶⁴, passing BigCrush (for example PCG64, xoshiro256\*\*, or Philox). The platform's built-in unseeded random function is never used for lab data. The algorithm is fixed per engine version. |
| ENG-31 | **Streams.** Each logical stream is derived deterministically from `(seed, lab id, stream name, item index)` via a fixed hash/mixer (for example SplitMix64). Example: LAB03 replicate `r` reads its observations from stream `("lab03", "obs", r)`. This makes size changes prefix-stable (ENG-13) and allows items to be computed in any order or in parallel. |
| ENG-32 | **Uniforms** are in the open interval (0, 1): `U = (k + 0.5) / 2⁵²` for a 52-bit integer `k` (the top 52 bits of a 64-bit draw). Every value is exactly representable; the range is [2⁻⁵³, 1 − 2⁻⁵³], so `Φ⁻¹(U)` and `−ln(1 − U)` are always finite (DEC-19). |
| ENG-33 | **Normals** are `Φ⁻¹(U)` using an algorithm with relative error ≤ 1e-15 over (1e-300, 1 − 1e-16) (for example Wichura AS241). |
| ENG-34 | **Discrete inverse CDF** (binomial, Poisson). The result is the smallest integer x with F(x) ≥ u. Method, fixed per engine version: for each distribution instance, a table pmf(x) = exp(logpmf(x)) is built, with logpmf computed in log space from log-factorials. F(x) is accumulated in ascending x starting at 0, and x is found by binary search over the accumulated F. Results are exact up to floating-point ties. At a tie the summation order decides the result, so a change of method is a change of engine version (ENG-44) (DEC-24). |
| ENG-35 | **Seeds.** A new lab opens with the lab's default seed (fixed, so first impressions are reproducible). Default seed: `3f9a01c2` for every lab unless the lab's document states another (DEC-21). "New seed" draws one from a non-deterministic source. A seed is shown, copied and written in the URL as 8 lowercase hex characters, zero-padded (`0000000a`), with no prefix. Typed and linked seeds are trimmed of surrounding whitespace, case-insensitive, may carry a `0x` or `0X` prefix, and then need 1–8 hex digits (`a` is `0000000a`); anything else is refused (DEC-20). |

## 3.4 Reproducibility and URLs

| ID | Rule |
| --- | --- |
| ENG-40 | **Canonical URL.** A lab state is encoded in its URL: lab path, engine version `v`, seed `s`, non-default params by short key, and progress `t` if the state has progress and it is not 0; an absent `t` opens a state with progress `ready` at progress 0 (ENG-04) (DEC-29). A state without progress never writes `t`; a `t` in its link, whatever its value, is ignored like an unknown key (ENG-42), with no notice, and the state opens `completed`. Keys are lowercase. Example: `/labs/central-limit-theorem?v=1&s=3f9a01c2&dist=exp&lambda=1.5&n=12&reps=2000`. `v` and `s` are always present; defaults are omitted for params only (DEC-21). The URL updates as the user changes things (debounced, without adding browser history entries during a drag). |
| ENG-41 | **All items count.** Statistics are computed from all generated items up to progress, never from the subset drawn on screen (DS-14). |
| ENG-42 | **Robust links.** Unknown keys are ignored; invalid or out-of-range values fall back to defaults and the page shows a notice naming them. A link whose engine version differs from the current one opens with a notice that the realization may differ; params are kept. |
| ENG-43 | **No server state.** Nothing about a user's lab session is stored on a server. "Share" copies the canonical URL. |
| ENG-44 | **Version.** The engine version changes whenever a change could alter generated values (generator, stream derivation, transforms, numerical methods). Changes that only affect rendering keep it. |

## 3.5 Statistics semantics

Applies to every lab that reports these quantities.

| ID | Rule |
| --- | --- |
| ENG-50 | Sample mean of k values is undefined for k = 0. Sample variance uses `s² = Σ(xᵢ − x̄)² / (k − 1)` and is undefined for k < 2. Running statistics use a numerically stable update (Welford). |
| ENG-51 | Histogram: *frequency* = count / k; *density* = count / (k × bin width); discrete distributions show *probability mass* per integer value. The y-axis states which. |
| ENG-52 | Histogram bins for continuous distributions span a range set per side: each end stops at the support's bound where the support is bounded on that side, else at the theoretical 0.1 % (lower) or 99.9 % (upper) quantile, e.g. Exponential from 0 to its 99.9 % quantile (DEC-29); the range is split into a lab-specific number of equal bins; they move with model parameters (morphing). Bins are half-open `[a, b)` except the last, which is closed `[a, b]`: a value on an inner edge goes to the upper bin, the lowest edge falls inside the first bin and the top edge inside the last (DEC-22). Discrete distributions show one bar per integer from `Q(0.0005)` to `Q(0.9995)`, `Q` being the inverse CDF (ENG-34): at least 99.9 % of the mass inside, at most 0.05 % in each tail; values outside go to the below/above counters (DEC-22). Observations outside the bins are counted in visible "◂ below" / "above ▸" counters and included in the denominator, so frequencies and masses including the counters sum to 1. |
| ENG-53 | Theoretical references are values of the model, not estimates. A confidence interval for a parameter is never shown as a range of possible observations, and vice versa. Quantile bands of simulated outcomes are called bands, not confidence intervals. |
| ENG-54 | Undefined or not-yet-computable quantities are shown as undefined with a reason (UX-42); never as 0, never as the last value of a previous state. |

## 3.6 Numerical accuracy

| Quantity | Tolerance (Default) |
| --- | --- |
| Closed-form arithmetic (moments, Black–Scholes price, CAPM identities) vs a high-precision reference | relative 1e-12, or absolute 1e-12 near zero |
| Special functions Φ, Φ⁻¹, log-gamma, Student-t quantile | relative 1e-12 for Φ⁻¹, 1e-10 for the t quantile |
| Same inputs on two supported devices | relative 1e-9 for any reported estimate |
| Numerical methods (Dupire recovery, FFT) | per lab, documents 5 |
| Statistical agreement with theory (tests only) | within ±4 standard errors, see 3.8 |

Numbers in the UI are formatted to a fixed number of significant digits per readout (default 4). Internal values are dimensionless decimals; percentages are a display format.

## 3.7 Performance and limits

| ID | Rule |
| --- | --- |
| ENG-60 | **Reference devices** (Default): a 2022 mid-range laptop (4-core CPU, integrated GPU) and a 2022 mid-range phone, current evergreen browsers. |
| ENG-61 | **Frame budget.** While a parameter is being dragged with default sizes, the view updates at ≥ 30 fps on the reference phone and ≥ 60 fps on the reference laptop. Above default sizes, progressive preview (ENG-14) keeps the drag at ≥ 30 fps; the full result arrives within 500 ms after the drag stops for sizes within the limits below. |
| ENG-62 | **Responsiveness.** Pause, step and scrubbing respond within 100 ms. Heavy computation never blocks input handling or rendering. |
| ENG-63 | **Limits.** Each lab states maximum sizes. The UI cannot exceed them; the parameter panel shows the total work (for example "n × R = 1.2 M draws") when it exceeds a lab-specific warning level. |
| ENG-64 | **Drawing limits.** Each lab states how many items are drawn (paths, points, intervals). Beyond that, a stable subset (the first items by index) is drawn. |
| ENG-65 | **Memory.** A single lab never needs more than 256 MB of working memory at its maximum sizes. |

## 3.8 Verification

Every lab is verified on three levels.

1. **Deterministic tests.** Known short samples (for example `[1, 2, 4]` → x̄ = 7/3, s² = 7/3), formulas at reference points, boundary parameters, counters and normalisation (frequencies + out-of-range counts sum to 1).
2. **Invariant tests.**
   - ENG-01/02: same inputs with different speeds, pause patterns and batch sizes give identical results.
   - ENG-03: reaching a state through a random sequence of parameter changes, seed changes and scrubbing equals opening it directly.
   - ENG-13: increasing then decreasing a size restores the identical result.
   - ENG-05: rapidly changing inputs never shows a result computed for stale inputs.
3. **Statistical tests.** For each estimator with a theoretical reference, run the lab at the test configuration over 200 seeds; the mean of the estimates must be within ±4 standard errors of the theoretical value, and coverage/rejection rates within ±4 binomial standard errors. Fixed-seed snapshots of a few states are stored and compared across devices (ENG-01).

Each lab lists its specific checks in its acceptance criteria.
