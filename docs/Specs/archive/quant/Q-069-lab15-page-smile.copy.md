# Q-069 copy - the LAB15 page, Smile tab

Verbatim text for `Text/Lab15Text`, `Formulas.Lab15*`, `CatalogueText.Lab15Title` and
`MethodologyText.StochasticVolatility` (Q-069). The page text is English only (DEC-455); the catalogue
title and the Methodology paragraph are in English, Spanish and Ukrainian (DEC-561). Typography as the other labs: the minus sign U+2212, no-break spaces per DEC-183.

## Page

- **Title**: Heston and stochastic volatility
- **Description**: Let volatility move at random and watch the implied-volatility smile appear: change
  the correlation, the vol of vol and the mean reversion and see what each does to the smile, its
  term structure and the whole surface.

## Model line

"European call prices · Heston model under Q, no dividends · S₀ = {s0} · r = {rate} % · v₀ = {v0} ·
θ = {theta} · κ = {kappa} · ξ = {xi} · ρ = {rho} · T = {T} {years}" - {years} "year" when T = 1, else
"years".

## Paper

- **Year**: 1993
- **Citation** (plain text, DEC-418; verified against RePEc and Scilit): S. L. Heston, *A closed-form
  solution for options with stochastic volatility with applications to bond and currency options*,
  The Review of Financial Studies 6(2), 327–343, 1993.
- **Essay**:
  1. By the late 1980s traders knew that Black–Scholes was missing something. Since the 1987 crash,
     options on the same stock with different strikes traded at different implied volatilities - a
     skew that a single constant volatility cannot produce. Letting volatility move at random was the
     obvious repair, but the earlier models either had no closed-form price or let volatility move
     independently of the stock, so they could not produce the skew.
  2. Steven Heston's 1993 paper gave a stochastic volatility model with a price formula. Variance
     follows a mean-reverting square-root process, and its random shocks may be correlated with
     those of the stock. He wrote the call price as in Black–Scholes - the stock times one
     probability minus the discounted strike times another - found the characteristic functions
     behind the two probabilities in closed form, and recovered each probability by one numerical
     integral. The correlation produced the skew; the volatility of variance produced
     the curvature of the smile.
  3. The paper applied the same method to bond and currency options, but its lasting effect was on
     equity derivatives: the Heston model became the standard first step beyond Black–Scholes and the
     benchmark for calibration. Its characteristic function is also why Fourier pricing caught on -
     the method Carr and Madan turned into an FFT six years later, in the last lab of this group.

## Theory (Theory block; LAB15-6)

- Under the risk-neutral measure the stock and its variance move together:
  dS = r S dt + √v S dW^S, dv = κ(θ − v) dt + ξ √v dW^v, with correlation ρ between the two shocks.
- v₀ is today's variance and θ the long-run variance it is pulled towards at speed κ; ξ, the vol of
  vol, sets how much the variance itself moves.
- **ρ sets the skew.** With ρ < 0 the variance rises when the stock falls, so low strikes are worth
  more than Black–Scholes says and the smile slopes down. With ρ > 0 it slopes up; with ρ = 0 it is
  symmetric.
- **ξ sets the curvature.** A larger vol of vol fattens both tails of the stock's distribution and
  deepens the smile; as ξ approaches 0 the variance follows a fixed path and the smile flattens in
  strike, as in Black–Scholes.
- **κ and θ set the term structure.** At-the-money volatility starts near √v₀ and moves towards √θ;
  a large κ gets there quickly, and longer maturities show smaller smiles because the variance has
  time to average out.
- **The Feller condition** 2κθ ≥ ξ² keeps the variance away from 0. Realistic parameters often break
  it; the model still prices, but simulated variance touches 0 (the Paths tab).
- **How the prices are computed.** The characteristic function of ln S_T is known in closed form;
  one numerical integral over it gives each call price, and inverting Black–Scholes gives the implied
  volatility. The same characteristic function is what Carr–Madan's FFT inverts in LAB12, for a
  whole strip of strikes at once.

## What you see

- The smile chart shows implied volatility against strike divided by spot for three maturities:
  T (solid), T/2 (dashed) and T/4 (dotted), each labelled at its right end.
- The term structure shows at-the-money volatility from today out to T, with √θ as a dashed line.
- The surface shows implied volatility over strike and maturity; a hatched cell has a price too
  small to give a volatility.

## Readouts

- "At-the-money implied volatility (T)", "Skew at T: IV(0.9 S₀) − IV(1.1 S₀)", unit "pp".
- Feller: "2κθ = {a} vs ξ² = {b}"; "Feller condition holds"; "Feller condition violated: variance can
  reach 0".
- Undefined (`NoImpliedVolatility`): "No implied volatility for this price."
- NoData: "No implied volatility for these parameters."

## Panel

"Spot S₀", "Rate r", "Initial variance v₀", "Long-run variance θ", "Mean reversion κ", "Vol of vol ξ",
"Correlation ρ", "Longest maturity T"; secondary text (`LabSlider.SecondaryText`) "≈ {value} % vol",
{value} = √v · 100 with one decimal.

Link-notice labels for keys not on the Smile panel (`ParameterLabel`, DEC-564): "Tab", "Check strike
K/S₀" (parts "Check strike", "K/S₀"), "Monte Carlo paths", "Steps per year". Q-070 renders the same
strings as its panel labels.

## Caveats

1. European calls on one stock with no dividends and a constant rate; the model is stated under Q only.
2. An implied volatility needs a price with time value that the pricer can compute accurately: where
   the out-of-the-money option is worth less than 10⁻⁹ of the spot (far from the money at short
   maturities), is too small for the pricer's accuracy (very small variance with a large vol of vol),
   or no volatility reproduces its price, the readout shows — and the surface cell is hatched
   (DEC-533).
3. A violated Feller condition does not stop the pricing: the formula holds either way, and no
   parameter is clamped.
4. The prices and implied volatilities do not depend on the seed.

## Presets and Try this

Preset labels: "Equity skew", "Symmetric smile", "Near Black–Scholes", "Rising term structure".
Try this (Smile items; doc 05's *Shows* as the lead, then the instruction):

- `try-flip-skew` "Flip the skew" - Set ρ to +0.6: the smile now slopes up. ρ sets the sign of the skew.
- `try-vol-of-vol` "More vol of vol" - Raise ξ to 1.2: the smile curves more strongly, and with ρ at −0.7 the low strikes rise the most.
- `try-fast-reversion` "Fast mean reversion" - Set κ to 8: the term structure reaches √θ almost at once and the long smiles flatten.
- `try-falling-term` "Falling term structure" - Start at v₀ = 0.09: at-the-money volatility falls from about 30 % towards 20 %.
- `try-black-scholes` "Back to Black–Scholes" - Set ξ to 0.01 and ρ to 0: an almost flat smile at 20 %.

## Formulas

In this order (Q-069 rule 11):

1. dS = r S dt + √v S dW^S, dv = κ(θ − v) dt + ξ √v dW^v, dW^S dW^v = ρ dt.
2. C = S₀ P₁ − K e^{−rT} P₂ - note: "P₁, P₂: probabilities recovered from the characteristic
   function (Heston 1993)".
3. Lead "Computed here as one integral (Lewis):" then C = S₀ − (√(F K) e^{−rT} / π) ∫₀^∞
   Re[e^{i u ln(F/K)} φ(u − i/2)] / (u² + 1/4) du, F = S₀ e^{rT}.

## Chart titles

y "Implied volatility", "Maturity T (years)"; x "Strike / spot (K/S₀)", "Maturity T (years)";
headings "At-the-money volatility by maturity", "Implied volatility surface"; labels "at the money",
"√θ long run", "√v₀", "T = {value}"; caption "{n} cells without implied volatility" /
"1 cell without implied volatility"; held-panel tags (canvas only, DEC-531): surface "Surface
updates on release", smile "Smile updates on release", term structure "Term structure updates on
release"; below 768 px each panel's tag is "Updates on release".

## Island text

Drafted by the product-owner at the start gate (d). Member names are indicative; numbers use
`NumberFormat.Prose`; summary and announcement use settled, complete values only (rules 1, 2) and
never mention a canvas tag (DEC-531).

Accessible names:
- Stage: "Implied volatility against strike for three maturities"
- Term structure: "At-the-money implied volatility against maturity"
- Surface: "Heatmap of implied volatility over strike and maturity"
- Canvas: "Implied volatility smile, term structure and surface"

Summary (`#lab15-summary`, A11Y-04), one string, one sentence per panel:
"Implied volatility against strike / spot from 0.7 to 1.4 under the Heston model (risk-neutral, Q) with S₀ = {0}, r = {1} %, v₀ = {2}, θ = {3}, κ = {4}, ξ = {5} and ρ = {6}, at maturities T = {7}, {8} and {9}. Left, at-the-money volatility by maturity up to T = {7}, starting at √v₀ = {10} % and moving towards √θ = {11} % in the long run. Right, the implied volatility surface over strike and maturity; {12} of 580 cells have no implied volatility."
- {0} S₀; {1} r in percent as its control shows it; {2} v₀ and {3} θ to four decimals (rule 6);
  {4} κ; {5} ξ; {6} ρ (U+2212 when negative); {7} T, {8} T/2, {9} T/4 as the "T = {value}" labels;
  {10} √v₀·100 and {11} √θ·100 to one decimal, as `ApproximateVolatility`; {12} the surface cells
  without an implied volatility, 0 included. No above-level variant (rule 2).

Legend, one group per chart:
- "Smile": "T = {0} (solid)" ({0} = T), "T = {0} (dashed)" (T/2), "T = {0} (dotted)" (T/4),
  "At the money (dashed line)", "Skew points at 0.9 and 1.1 (dots)"
- "Term structure": "At-the-money volatility (line)", "√θ long run (dashed line)", "√v₀ (dot)"
- "Surface": "Colour scale", "No implied volatility (hatched)"

Announcement (polite, A11Y-06, no timings):
"At T = {0}, at-the-money implied volatility {1}, skew {2}. {3} {4} of 580 cells have no implied volatility."
- {0} T; {1} the ATM implied volatility at T with its unit; {2} the signed skew in "pp"; an
  undefined {1} or {2} reads as "No implied volatility for this price."; {3} the Feller readout's
  line with a full stop ("Feller condition holds." or "Feller condition violated: variance can
  reach 0."); {4} the surface cells without an implied volatility. With no value defined at all
  the announcement is "No implied volatility for these parameters."

## Methodology

`StochasticVolatility`, the paragraph body only (no bold lead). LAB15 prices European calls in the Heston model from the
characteristic function of the log price, written in the form of Albrecher and others (2007) that
stays continuous for every maturity, and one integral in Lewis's form, computed by Gauss–Legendre
quadrature after mapping the infinite range to a finite one. Implied volatilities come from the
out-of-the-money option - the put, by put–call parity, below the forward - through the same
Black–Scholes inversion LAB11 uses; a price below 10⁻⁹ of the spot gives none. The prices do not
depend on the seed.

## Catalogue title and Methodology in es/uk

`CatalogueText.Lab15Title`: en "Heston and stochastic volatility"; es "Heston y la volatilidad
estocástica"; uk "Гестон і стохастична волатильність".

`StochasticVolatility`, es: LAB15 valora opciones call europeas en el modelo de Heston a partir de la
función característica del logaritmo del precio, escrita en la forma de Albrecher y otros (2007), que se
mantiene continua para cualquier vencimiento, y de una sola integral en la forma de Lewis, calculada por
cuadratura de Gauss–Legendre tras transformar el intervalo infinito en uno finito. Las volatilidades
implícitas salen de la opción fuera del dinero - por debajo del precio forward, la put, por la paridad
put–call - mediante la misma inversión de Black–Scholes que usa LAB11; un precio inferior a 10⁻⁹ veces
el precio spot no da ninguna. Los precios no dependen de la semilla.

`StochasticVolatility`, uk: LAB15 обчислює ціни європейських опціонів кол у моделі Гестона (Heston) за
характеристичною функцією логарифма ціни, записаною у формі Альбрехера (Albrecher) та інших (2007),
яка лишається неперервною для будь-якого строку, і одним інтегралом у формі Льюїса (Lewis), обчисленим
квадратурою Гаусса–Лежандра (Gauss–Legendre) після відображення нескінченного проміжку на скінченний.
Імпліцитні волатильності отримують з опціону поза грошима - нижче форвардної ціни це пут, за паритетом
пут–кол, - тим самим оберненням формули Блека–Шоулза, що й у LAB11; ціна, менша за 10⁻⁹ спот-ціни,
волатильності не дає. Ціни не залежать від зерна.
