# Q-040 - The LAB12 page: copy

The page copy of spec [Q-040](Q-040-lab12-page.md), kept beside it so only the task and the
reviewers that use it read it. It is normative like the spec: every string is verbatim.

## LAB12 copy

Decided by product-owner (spec question 10).

Verbatim in `Text/Lab12Text` and `Formulas.Lab12*`; typography as Q-029.

- **Title** "Carr–Madan and FFT pricing". **Description** "Price a whole strip of call options with one
  fast Fourier transform, compare it with the Black–Scholes formula and Monte Carlo, and see how the
  grid, the damping and the quadrature decide its accuracy."
- **Header question** "How can a whole strip of option prices be computed at once from a
  characteristic function, and what controls its accuracy?" (doc 05).
- **Paper note** (facts verified by product-owner; the implementer checks the issue number against the
  DOI record, since one Risk.net table of contents lists 2(2), and corrects it in a spec commit if it
  differs) "In 1999 Peter Carr and Dilip Madan showed how to price a whole strip of European options
  with one fast Fourier transform. Many price models have no closed-form option formula, but the
  characteristic function of the log price - the Fourier transform of its distribution - is known in
  closed form. A call price does not die away as the strike falls, so they first damped it by e^{ak};
  the damped price has a Fourier transform in closed form, and one FFT of length N turns it back into
  prices at N strikes at once. The method made Fourier pricing a standard tool for models such as
  Heston's stochastic volatility and the variance gamma process."
- **What you see** "The large chart prices European calls over a range of strikes three ways under the
  same model: the Black–Scholes formula (dashed), the FFT's grid of strikes (dots) and Monte Carlo at
  seven strikes (diamonds with 95 % bars). Below it, each method's error against the formula on a log
  scale, and the function the FFT integrates for one strike, with the point where the grid cuts it
  off."
- **Theory lead** "Under the risk-neutral measure Q the call price is a discounted expectation. Carr and
  Madan write it as an integral over frequencies v of the characteristic function φ, damped by a > 0 so
  that the integral exists, and evaluate that integral on an even grid of N frequencies v_j = jη. The
  FFT computes the sum for N log strikes at once, spaced λ = 2π/(Nη) apart: a finer frequency step
  spreads the strikes further apart, while a larger N both narrows their spacing and carries the
  integral further."
- **Formulas** (MathML): `φ(u) = exp(iu(ln S₀ + (r − ½σ²)T) − ½σ²u²T)`; `ψ(v) = e^{−rT} φ(v − (a + 1)i)
  / (a² + a − v² + i(2a + 1)v)`; `C(k) = (e^{−ak}/π) ∫₀^∞ Re[e^{−ivk} ψ(v)] dv`; `λη = 2π/N`;
  `E_Q[S_T^{a+1}] < ∞` (LAB12-1).
- **Theory, the moment condition** (LAB12-1) "The damping needs a > 0 and E_Q[S_T^{a+1}] < ∞: the
  damped price must stay integrable. Under geometric Brownian motion every moment is finite, so any
  a > 0 works; for models with heavy tails the condition caps a."
- **Theory, accuracy** "Four things set the error. The frequency step η: too coarse and the integrand is
  sampled too sparsely. The truncation Nη: too small and the integral is cut off before it has decayed.
  The damping a: too small and the integrand has a tall, narrow peak at v = 0 that the grid samples
  poorly; too large and the e^{−ak} factor amplifies rounding. The quadrature rule: because the
  integrand is smooth and symmetric about v = 0, the plain trapezoid rule is already very accurate
  here, and Simpson's rule is not better. Between grid strikes the price is interpolated, which adds
  its own error."
- **Theory, one method** "The FFT is a way to compute prices for a given model, not a different model:
  as its grid is refined its prices converge to the Black–Scholes formula, and Monte Carlo's prices
  converge too, with an error that falls like 1/√paths."
- **Caveats**: 1. "At most 241 grid strikes are drawn; the error readouts use every grid
  strike in the window." 2. "Errors below 10⁻¹² are shown as < 10⁻¹² and drawn on the chart's floor: at
  that size they are rounding, not method error." 3. "Monte Carlo is the only part that depends on the
  seed."
- **Presets** (Q-039 DEC-367 ids): `standard` "Standard (σ = 20 %, T = 1)", `short-dated` "Short-dated
  (T = 0.05)", `long-dated` "Long-dated (T = 3)", `high-volatility` "High volatility (σ = 60 %)".
- **Try this** (Q-039 order; title - text): `try-coarse-grid` "Too few strikes" - "With N = 64 the grid
  strikes lie about 50 apart near the money: node prices are still close, but interpolated prices
  between them are off by about 1."; `try-coarse-frequency` "Too coarse a frequency step" - "With η = 1
  the integrand is sampled too sparsely: every node price is off by about 0.3. Watch the dots on the
  integrand."; `try-weak-damping` "Too little damping" - "With a = 0.1 the damped integrand has a tall,
  narrow peak at v = 0 that the frequency grid cannot follow, and node errors grow to about 1.";
  `try-trapezoid` "The simpler rule wins here" - "Switch to the trapezoid rule: node errors fall from
  about 2 × 10⁻⁷ to below 10⁻¹². Simpson's weights mix in a sum over every second frequency, which
  samples the integrand twice as coarsely."; `try-linear` "Linear interpolation" - "Node prices do not
  change, but straight lines between them miss the curve by up to about 7 × 10⁻⁴."; `try-few-paths`
  "Few Monte Carlo paths" - "With 1 000 paths the Monte Carlo bars are about seven times wider than with
  50 000." (The numbers are Q-039's prototype; C# values replace them at implementation, the copy
  updated in a spec commit if any moves by more than a factor of 3.)
- **Panel** (definition order): "Spot S₀"; "Rate r (%)"; "Volatility σ (%)"; "Maturity T (years)";
  "Grid size N"; "Frequency step η"; "Damping a"; "Quadrature" Simpson / Trapezoid; "Interpolation"
  Cubic / Linear; "Monte Carlo paths"; "Strike for the integrand K* (× S₀)" with "= {K}" beside it; work
  warnings "{paths} Monte Carlo paths" and "N = {N} grid points".
- **Readouts** (name - tooltip), in a block headed with the Q badge: "Max error at grid strikes" with
  second line "{n} strikes in 0.7–1.4 × S₀" - "Largest |FFT − formula| over the grid strikes in the
  accuracy window."; "Max error after interpolation" - "Largest |interpolated FFT − formula| over 141
  strikes in the window."; "At K* = {K}": "Formula" / "FFT (interpolated)" / "Difference"; "Monte Carlo
  at K = S₀" "{price} ± {1.96 SE}" against "Formula" - "Mean discounted payoff over all paths, with a 95 %
  half width.". An error value below 1e-12 (node,
  interpolated, the K\* difference) displays as "< 10⁻¹²", the chart floor's rule (*The error chart*).
- **Grid facts** (`Lab12GridFacts`, a definition list): "Grid size N"; "Frequency step η"; "Strike
  spacing λ = Δk" ("in log strike"); "Strike gap at the money" (S₀(e^λ − 1)); "Strike range"
  ("{low} to {high}"); "λη = 2π/N"; "Truncation Nη"; "Grid strikes in 0.5–2 × S₀"; "Quadrature";
  "Interpolation".
- **Undefined** "Needs at least 1 path."; "Needs at least 2 paths."; "A grid price around this strike
  is not finite."
- **Phone strip**: "Max node error"; "At K*: FFT | formula"; "MC at S₀ | formula".
- **Live announcement** (final values, no timings): "Max error at grid strikes {e}. At K* = {K}, FFT
  {f} against the formula {c}. Monte Carlo at S₀ {m} ± {h}."
- **Summary** (`#lab12-summary`): "Call prices at strikes from {low} to {high} under geometric Brownian
  motion (risk-neutral, Q) with S₀ = {s0}, r = {rate} %, σ = {sigma} % and T = {T}: the Black–Scholes
  formula, {count} FFT grid strikes from a grid of N = {N}{drawn}, and Monte Carlo with {paths} paths at
  seven strikes. The
  largest FFT error at grid strikes in the accuracy window is {e}." Above the level: "... Monte Carlo
  with {paths} paths is computed in your browser; shown meanwhile: the formula and the FFT."
- **Accessible names**: stage "Call prices against strike: formula, FFT grid and Monte Carlo"; error
  "Absolute errors against the formula on a log scale"; integrand "The integrand of the Fourier
  pricing formula at the chosen strike"; canvas "Fourier pricing charts".
- **Legend**: "Prices": "Black–Scholes formula (dashed)", "FFT grid strikes (dots)", "Monte Carlo ±
  1.96 SE (diamonds)", "K* (dashed line)"; "Error": "FFT at grid strikes (dots)", "FFT interpolated
  (line)", "Monte Carlo standard error (diamonds)", "Accuracy window (shaded)"; "Integrand":
  "Re[e^{−ivk} ψ(v)] (line)", "Grid frequencies (dots)", "Truncation N·η (line)".
- **Card** (spec question 15): question as the header question; "Prerequisites: first-year calculus, basic
  probability and complex numbers; the Black–Scholes and replication lab helps · About 15 min" (the
  helper lab named by its DEC-237 title).

Every other string above (title, description, header question, formulas, the moment condition,
caveats 1 and 3, readout names and tooltips, grid facts, undefined reasons, phone strip,
announcement, accessible names, preset labels) is accepted verbatim by product-owner. Doc 05's LAB12
section gains the pointer line to this copy.

## Methodology copy

Decided by product-owner (spec question 16).

- `StreamsLab12`: "In Carr–Madan and FFT pricing only Monte Carlo is random: path i, numbered from 0,
  draws one normal from the stream (\"lab12\", \"z\", i). The FFT and the formula do not use the seed.
  More paths add new streams at the end."
- `FourierPricing`: "The FFT prices calls on N log strikes k_u = ln S₀ − Nλ/2 + λu from the transform ψ
  of the call price damped by e^{ak}, at the frequencies v_j = jη, with λ = 2π/(Nη). The integral is a
  Simpson or trapezoid sum, computed by one radix-2 FFT in double precision; prices between grid strikes
  are interpolated in k, linearly or by the cubic through the four nearest grid strikes. Errors are
  measured against the Black–Scholes formula over the accuracy window 0.7–1.4 × S₀. Monte Carlo prices
  the seven strikes S₀·2^{(s−3)/3}, s = 0…6, from the same paths, S_T = S₀ exp((r − ½σ²)T + σ√T Z),
  with the standard error of the mean."

## Values decided during implementation (product-owner, 2026-10-26; DEC-376)

These supersede the spec's *Page and island* "Paper" citation and *The price chart*'s Monte Carlo
legend where they differ.

1. **Panel steps**: eta page 0.1; damping a page 0.5; the n and paths ladders page by 3 rungs; T page
   0.25 (Q-035); K* as the spec says.
2. **Grid size**: the stored value is n (6..16); the slider, its field, range labels ("64" / "65 536")
   and `aria-valuetext` show N = 2^n grouped, never n; the link keeps n.
3. **Paper citation**: `AboutText.References[4]` itself, as LAB10 and LAB11: "P. Carr, D. B. Madan,
   "Option valuation using the fast Fourier transform", Journal of Computational Finance 2(4), 1999."
   URL unchanged (DEC-238). Doc 05's LAB12 paper line uses the same text.
4. **Summary**: {drawn} is ", {d} of them drawn" ({d} the nodes actually plotted; DEC-377) exactly
   when NodesThinned (flag bit 3) is set, else empty; the subset caption is "Showing {d} of {count} grid
   nodes" on the canvas and in the prerender alike; caveat 1's "at most 241" stays; {count} is the window's node count. Above the level: "... and Monte Carlo with {paths} paths at
   seven strikes is computed in your browser; shown meanwhile: the formula and the FFT. The largest FFT
   error at grid strikes in the accuracy window is {e}."
5. **Off-chart caption**: "1 node off the chart", "{n} nodes off the chart" for n >= 2, none at 0.
6. **Monte Carlo label**: wherever a string names the diamonds (stage, legend, in-chart label) it is
   "Monte Carlo ± 1.96 SE (diamonds)" (C3's one-string rule); only a heading that names no mark may drop
   "(diamonds)".
7. **Error axis ticks**: decades as powers of ten (10⁻¹² .. 10⁻¹), then 1, 10, 10² ...; DS-20 end labels
   apply.
8. **Caption rows**: the price chart always reserves its caption row, sized for the longest " · "-joined
   caption at the current width, wrapping; the error chart one wrapping row for the floor caption; the
   integrand none (its "N·η = {value} →" end label sits inside the plot).
9. **Colours and sizes**: the integrand line `theory`, **dashed**, 1.5 px (DS-10), legend
   "Re[e^{−ivk} ψ(v)] (dashed)"; quadrature dots `empirical` r = 2; interpolated error line `empirical`
   1 px; accuracy band `text-muted` at alpha 0.1 with its label at full `text-muted`; provisional Monte
   Carlo marks at alpha 0.45 with the stage tag; off-chart triangles at LAB05's size (core
   `TestsTriangleHalf` 4, height 7) in the nodes' `empirical` colour, clamped to the edge (DS-19).
10. **Compact mode** draws the off-chart triangles with the nodes, and no caption text (DEC-92).
11. **Try this isolation** (DEC-377): each Try this sets the four `standard` model values, resets n, eta,
    damping, quad, interp and paths to their defaults (12, 0.25, 1.5, simpson, cubic, 50 000), then
    applies its one listed value; kstar and the seed are kept. This refines Q-039 question 10 (the
    "Sets" column now means "differs from the standard state by"); the Try this texts are unchanged.
