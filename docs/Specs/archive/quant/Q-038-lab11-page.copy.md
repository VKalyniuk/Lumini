# Q-038 - LAB11 page copy

Page text for spec `Q-038-lab11-page.md`, verbatim in `Text/Lab11Text`, `Formulas.Lab11*`,
`Text/MethodologyText` and `AboutText`. Used by the copy and page tasks (for `/plan`) and by the spec's
*The heatmap*, *The slice chart*, *The panel and checks* and behaviour rules 4, 6 and 7, which hold the
notation and dash rules every line here follows. Product-owner's defaults (spec *Open questions* 2, 8,
10, 11).

## LAB11 copy

- **Title** "Dupire and local volatility". **Description** "Turn a whole surface of option prices back
  into a volatility that depends on time and price, as Dupire showed in 1994, and watch a little quote
  noise break the second derivative it needs."
- **Header question** "How can a whole surface of option prices be turned back into a volatility that
  depends on time and price, and why is that fragile?"
- **Paper** (`Lab11Text.Paper`): year 1994; note "In 1994 Bruno Dupire showed that if call prices are
  known for every strike and maturity, there is exactly one diffusion model whose volatility depends
  only on time and the price (the local volatility) that reproduces all of them, and he gave the
  formula that recovers it from the price surface. The same year Emanuel Derman and Iraj Kani published
  a tree version of the idea. Since the 1987 crash, options on stock indices had priced in a volatility
  smile, tilted towards low strikes, that a single Black–Scholes volatility cannot fit; local volatility
  fits it exactly."; citation `AboutText.References[3]`; URL DEC-238 *(Q-030)*.
- **What you see** "A surface is drawn as a heatmap: strike K across, maturity T up, colour for the
  value. Start from the true local volatility (the volatility when the price is at K at time T), solve
  for the call prices it implies, sample them as quotes, add noise if you like, and recover the local
  volatility with Dupire's formula. Cells where the formula cannot be trusted are hatched, never filled
  in. Below, one maturity T* as a slice: the true local volatility, the recovered one and the implied
  volatility of the quotes."
- **Theory lead** "Dupire's formula reads the local volatility off the price surface. Its numerator,
  ∂C/∂T, is how fast a call gains value with maturity; its denominator holds ∂²C/∂K², how curved the
  price is in strike, which with no interest rate is exactly the risk-neutral density of the price at
  time T, at K. Where that density is almost zero (in the wings, and away from the money at short
  maturities), the formula divides by almost nothing."
- **Formulas** (MathML, real subscripts): the family `σ_loc(t, S) = σ₀(1 + s·tanh x + c·tanh² x)(1 +
  τt)`, `x = ln(S/S₀)`; the forward equation `∂C/∂T = ½σ_loc²(T, K)K² ∂²C/∂K²`, `C(0, K) = max(S₀ − K,
  0)`; Dupire's formula `σ_loc²(T, K) = 2 ∂C/∂T / (K² ∂²C/∂K²)`; implied volatility `C_BS(σ_imp) = C`.
- **Theory, implied is flatter** "Implied volatility is roughly an average of local volatility along
  the paths that matter for one option, so its smile is flatter than the local one: near the money and
  at short maturities, about half the slope. That is why the two are drawn as different lines and never
  mixed up."
- **Theory, fragility** "The second derivative in strike amplifies noise: an error of ε in each price
  can become an error of up to 4ε/ΔK² in ∂²C/∂K², with quotes ΔK = 4.5 apart. Smoothing the quotes
  calms it, at the price of bias: it flattens the true curvature too."
- **Caveats**: 1. "S₀ = 100, no interest rate and no dividends." 2. "Quotes sit on every fourth strike
  and every other maturity of the price grid; derivatives are central differences on that coarser grid,
  so the recovered surface is only as fine as the quotes, and least accurate at short maturities and far from the money."
  3. "The implied volatility is found by inverting each price. At the shortest maturities and far from
  the money a price holds almost no time value, so a tiny numerical error in it moves the implied
  volatility a lot: there the implied surface can reach the top colour, and the slice can kink, where the
  model has neither." 4. "Hatched cells are not filled in; repricing replaces each with the nearest valid
  value and says how many." 5. "Without noise the surfaces do not depend on the seed." 6. "All prices are
  synthetic: they come from the model above, never from a market." (Caveat 3 added at review round 1,
  product-owner: the implied artefacts are a method limit per DEC-341, tech-lead; no hatching.)
- **Presets** `flat` "Flat volatility", `equity-skew` "Equity skew", `smile` "Smile", `rising-term`
  "Rising term structure".
- **Try this** (title, then text; their claims hold by Q-037's checks (a)-(c)):
  - `try-flat-control` "The control case" - "With s, c and τ at 0 the local volatility is flat at 20 %.
    Dupire's formula gives it back: away from the edges and the shortest maturities the recovered
    surface is close to one colour, and what is left is the error of the coarse quote grid."
  - `try-implied-flatter` "The implied smile is flatter" - "At T* = 0.5 compare the slice: near the
    money the implied line tilts less steeply than the true local one, roughly half as much."
  - `try-noise` "Noise blooms in the wings" - "Add a price noise of 0.01: hatched cells bloom in the
    wings and at short maturities, because the second derivative amplifies the noise."
  - `try-smoothing` "Smoothing heals, with bias" - "The same noise, smoothed over 4 strike units: many
    hatched cells come back, and the error map shows the bias the smoothing brings. The largest error can
    even grow: the wing cells that come back count again, and some are far off." (Last two sentences
    added at review round 1, product-owner.)
  - `try-term` "Volatility that grows with time" - "τ = 0.4 multiplies the local volatility by 1 +
    0.4·T, so by 1.8 at T = 2: watch the true local surface climb the colour scale towards the top."
- **Readouts** (name, value, second line, tooltip):
  - "Invalid cells", "{n} of 2 550", "including {e} on the grid edge" - "Cells where the recovered
    local volatility cannot be trusted; they are hatched, never filled in."
  - "Largest absolute error", "{e} %" - "The largest gap between recovered and true local volatility
    over valid cells with K from 60 to 160 and T from 0.1 to 2. Hatched cells do not count, so the number
    can grow when cells become valid again." (Second sentence added at review round 1, product-owner.)
  - Group "At T* = {t}, K = 101.5": "True local", "Implied" (Q badge), "Recovered" - "The three
    volatilities on the slice at the quote strike nearest S₀ = 100."; an invalid recovered value shows
    "Invalid: {reason}".
  - "Repricing difference" (Q badge), "{d}", "{n} cells substituted" - "The largest gap between prices
    recomputed from the recovered surface and the original ones, over K from 60 to 160 and T from 0.1
    to 2; invalid cells use the nearest valid value."
- **Undefined** "No valid cell." (`NoValidCell` *(Q-037)*); an undefined implied value "No implied
  volatility at this price."
- **Phone strip**: "Invalid" n; "Largest error"; "Checks" pass or the violation count.
- **Live announcement** (final values): "{n} of 2 550 cells invalid. Largest error {e}. At T* = {t},
  true local {l}, implied {i}, recovered {r}. {checks}", {checks} "No-arbitrage checks pass." or "{n}
  no-arbitrage violations."
- **Summary** (`#lab11-summary`, A11Y-04): "Heatmap of the {surface} over strikes 25 to 250 and
  maturities to 2 years, with base volatility {sigma0}, skew {s}, curvature {c} and term slope
  {tau}{noise}. {n} of 2 550 cells are invalid. Below, the slice at T* = {t} years." {surface} the
  lower-case heading name; {noise} ", quote noise {eps} and smoothing {h}" when either is non-zero.
- **Accessible names**: stage "Heatmap of the selected surface over strike and maturity"; slice "True
  local, recovered and implied volatility at one maturity"; canvas "Volatility surfaces and a slice".
- **Legend**: "Heatmap": "Colour scale", "Invalid (hatched)", "T* (line)"; "Slice": "True local
  volatility (dashed)", "Recovered local volatility (dots)", "Implied volatility (line)".
- **Card**: question as the header question; "Prerequisites: partial derivatives and implied
  volatility; the Black–Scholes and replication lab helps · About 15 min".

## Heatmap, slice and checks

- **Headings**: "True local volatility", "Call prices" (Q badge), "Implied volatility" (Q badge),
  "Recovered local volatility", "Error of the recovered local volatility".
- **Scale titles** "Volatility (%)", "Call price", "Absolute error (%)"; end ticks "≤ {floor}" or
  "≥ {top}".
- **Caption row**: Recovered and Error "{n} of 2 550 cells invalid (hatched)"; Implied "{n} of 2 550
  cells undefined (hatched)"; Local and Prices: the reserved row stays empty.
- **T\* marker** label "T* = {t}" at its right.
- **Tooltip**: "T = {t} years · K = {k}" (t to 2 decimals, k to 1), then "{surface name} {value}":
  on the volatility surfaces {value} in percent to 2 decimals ("Recovered local volatility 19.87 %"),
  on Error in percentage points to 2 decimals ("Error of the recovered local volatility 0.13 %"), on
  Prices "Quote C {value}" to 4 decimals ("Quote C 7.9656"); {surface name} is the heading. A hatched
  cell shows "Invalid: {reason}" with the reasons "on the edge of the grid", "too little convexity",
  "price falls with maturity", "not a number", "negative variance"; on Error the recovered cell's
  reason; on Implied an undefined cell "Undefined: no implied volatility at this price".
- **Slice** heading "Slice at T* = {t} years" (t to 2 decimals); end labels "true local", "recovered",
  "implied".
- **Checks** heading "No-arbitrage checks on the quotes"; rows "pass" or "{n} violations" ("1
  violation"), with a formula tooltip: "Within bounds" `max(S₀ − K, 0) ≤ C ≤ S₀`; "Falls with strike"
  `−1 ≤ ∂C/∂K ≤ 0`; "Convex in strike" `∂²C/∂K² ≥ 0`; "Rises with maturity" `∂C/∂T ≥ 0`. When h > 0,
  one line under the rows (DEC-340): "Smoothing averages each quote with its neighbours across strikes,
  which bends quotes near the edges of the strike range, so some failures here come from the smoothing
  itself." At h = 0 no line.

## About

*Next* becomes "more of quantitative finance, built on the papers that shaped the field: Carr–Madan
option pricing with the fast Fourier transform." (DEC-239 *(Q-030)*'s frame with Dupire removed; if
LAB12 has merged first, the *Next* LAB12's spec states applies instead.)

## Methodology copy

In `Text/MethodologyText`: `StreamsLab11` "In Dupire and local volatility the only randomness is the
quote noise: quote m, q draws one normal from the stream (\"lab11\", \"noise\", m · 51 + q). Without
noise nothing depends on the seed." and `LocalVolatility`, after `BrownianMotion`: "Call prices come
from the forward equation ∂C/∂T = ½σ²K²∂²C/∂K², with σ the local volatility, on 201 strikes and 100
maturity steps: four implicit half steps first, to smooth the kink of the payoff (Rannacher's start),
then Crank–Nicolson steps, each solving a tridiagonal system. Implied volatility inverts the
Black–Scholes price by bisection to 1e-12. Dupire's formula uses central differences on the quote grid;
a cell is invalid, by the first rule that applies, on the edge of the grid, when ∂²C/∂K² is below 1e-6,
when the price falls with maturity, or when the result is not a finite, non-negative number. Repricing
solves the forward equation again with the recovered volatility, each invalid cell taking the nearest
valid value, interpolated bilinearly between quotes."
