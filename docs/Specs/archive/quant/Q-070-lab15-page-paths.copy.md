# Q-070 copy - the LAB15 page, Paths tab, and the catalogue card

Verbatim text for `Text/Lab15Text` (Paths), `CatalogueText`/`CatalogueTextEs`/`CatalogueTextUk`,
About and Methodology (Q-070). Page text English only (DEC-455); the card and Methodology in three
languages.

## Tabs

"Smile", "Paths".

## Card (DEC-455)

| | English | Spanish | Ukrainian |
|---|---|---|---|
| Title (`Lab15Title`, Q-069's) | Heston and stochastic volatility | Heston y la volatilidad estocástica | Гестон і стохастична волатильність |
| Question | What happens to option prices when volatility is itself random, and which parameter shapes the implied-volatility smile? | ¿Qué les pasa a los precios de las opciones cuando la propia volatilidad es aleatoria, y qué parámetro da forma a la sonrisa de volatilidad implícita? | Що відбувається з цінами опціонів, коли сама волатильність випадкова, і який параметр формує усмішку імпліцитної волатильності? |
| Prerequisites | option prices, implied volatility and Brownian motion; the Dupire and local volatility lab helps | precios de opciones, volatilidad implícita y movimiento browniano; ayuda el laboratorio Dupire y la volatilidad local | ціни опціонів, імпліцитна волатильність і броунівський рух; допоможе лабораторія «Дюпір і локальна волатильність» |

Minutes: 15 (doc 05 LAB15). The prerequisites follow the card convention - knowledge, then one lab by
its full title that helps (product-owner); doc 05's prerequisite line stays as written.

## Glossary (`09-translation-glossary.md`, a *LAB15 Heston terms* table)

| English | Spanish | Ukrainian | Note |
|---|---|---|---|
| LAB15 Heston and stochastic volatility | Heston y la volatilidad estocástica | Гестон і стохастична волатильність | title |
| stochastic volatility | volatilidad estocástica | стохастична волатильність | |
| vol of vol | volatilidad de la volatilidad | волатильність волатильності | ξ |
| mean reversion | reversión a la media | повернення до середнього | κ |
| long-run variance | varianza de largo plazo | довгострокова дисперсія | θ |
| Feller condition | condición de Feller | умова Феллера | |
| Heston | Heston | Гестон (Heston) | name |
| every 2 days | cada 2 días | кожні 2 дні | steps ladder |
| twice daily | dos veces al día | двічі на день | steps ladder |
| semi-closed form | forma semicerrada | напівзамкнений вигляд | Methodology |
| full-truncation Euler scheme | esquema de Euler con truncamiento completo | схема Ейлера з повним усіченням | Methodology |
| positive part | parte positiva | додатна частина | Methodology |

## Paths tab: What you see

- The top chart shows the first 50 simulated stock paths under the risk-neutral measure; a path
  drawn in the highlight colour had its variance reach 0 somewhere.
- The middle chart shows the same paths' variance, pulled towards θ (dashed). Variance is never drawn
  below 0: the simulation uses only its positive part. Even when the Feller condition holds a few
  paths can touch 0: the exact process would not, but a time step can overshoot. The share of paths
  that reach 0 depends on the steps per year and shrinks as they grow.
- The bottom chart compares the distribution of ln S_T over all paths with the normal curve
  Black–Scholes would give at the at-the-money implied volatility. With ρ < 0 the left tail is
  heavier; with a large ξ both are.
- The check prices one call at K\* by simulation and by the semi-closed form. The simulation's
  error shrinks like 1/√paths; the semi-closed form does not depend on the seed.

## Paths readouts

"Monte Carlo price at K", "± SE", "Semi-closed-form price at K", "Error in standard errors",
"Paths whose variance reached 0"; undefined before the first path "Needs at least 1 path.", the
standard error "Needs at least 2 paths."; the error in standard errors with no spread (`NoSpread`, standard error 0) "The discounted payoffs have no spread: every path pays the same." (`PayoffsNoSpread`, as `Lab10Text.PayoffsNoSpread`). Under "Semi-closed-form price at K", only when
`CheckTruncationBound` > 0 and nonzero at the price readout's precision, a muted line
"Quadrature error at most {E}" ({E} in the price readout's format; DEC-588).

## Paths panel

Labels as Q-069's link notices: "Tab", "Check strike K/S₀" with "K = {strike}", "Monte Carlo
paths", "Steps per year". Rung names (`Lab15Text.StepsRungName`, beside the value; an off-rung
value has none): "12 · monthly", "52 · weekly", "126 · every 2 days", "252 · daily", "504 · twice
daily". Work warning (`PathsWorkWarning(long paths, long stepCount)`): "{paths} paths × {n} steps =
{total} path-steps", n = `Lab15.StepCount(T, steps)`, the total step count, numbers by
`NumberFormat.Prose.WorkTotal`; for example "1 000 paths × 252 steps = 252 000 path-steps". Preview
tag (LAB06/LAB10): "Preview: first {N} of {paths} paths".

## Try this (Paths items)

- `try-variance-hits-zero` "Variance hits zero" (at the default paths) - Set ξ to 1 and κ to 1: the Feller condition fails
  (2κθ = 0.08 < ξ² = 1), highlighted paths show variance touching 0, and the share readout rises.

## Chart titles

y "Spot S", "Variance v"; x "Time t (years)", "ln S_T"; headings "Variance v under Q",
"ln S_T against Black–Scholes"; legends "Simulated paths (first 50)", "Variance reached 0",
"Black–Scholes at the ATM implied volatility (dashed)"; labels "θ long run", "K"; out of range "◂ K" or "K ▸" (pinned at the
nearer edge); counters LAB08's "◂ {0} below", "above {0} ▸".

## About

*Available now* gains "Heston and stochastic volatility" in catalogue order (after Dupire, before
Carr–Madan).

## Methodology

`StreamsLab15`, after `StreamsLab11` and before `StreamsLab12` (product-owner). English:

"In Heston and stochastic volatility only the simulated paths are random: path i, numbered from 0, draws from the stream ("{Lab15.Id}", "{Lab15.PathsStreamName}", i) two standard normals per time step, in order: one for the price, and one that the correlation ρ mixes with it for the variance. No model value enters a draw, so changing one transforms the same draws, and more paths add new streams at the end. The variance follows a full-truncation Euler scheme: only its positive part enters the next step, so the simulated variance can dip below 0 but never feeds a negative value back, and the chart draws that positive part. A path counts as reaching 0 when its variance is at or below 0 at one of the time steps. The exact process never reaches 0 while the Feller condition 2κθ ≥ ξ² holds, but a finite step can overshoot below 0, so a small share of paths reach 0 even then; that share falls towards 0 as the steps per year grow, and with fewer steps more paths overshoot. More steps per year also shrink the scheme's bias; more paths shrink the statistical error. The semi-closed-form prices and the smile do not use the seed."

Spanish (`MethodologyTextEs`):

"En «Heston y la volatilidad estocástica» solo las trayectorias simuladas son aleatorias: la trayectoria i, numerada desde 0, extrae del flujo ("{Lab15.Id}", "{Lab15.PathsStreamName}", i) dos números normales estándar por paso de tiempo, en este orden: uno para el precio y otro que la correlación ρ mezcla con el primero para la varianza. Ningún valor del modelo interviene en la extracción: cambiar uno transforma las mismas extracciones, y más trayectorias añaden flujos nuevos al final. La varianza sigue un esquema de Euler con truncamiento completo: solo su parte positiva entra en el paso siguiente, de modo que la varianza simulada puede bajar de 0 pero nunca arrastra un valor negativo, y el gráfico dibuja esa parte positiva. Una trayectoria cuenta como que alcanzó 0 cuando su varianza es menor o igual que 0 en alguno de los pasos de tiempo. El proceso exacto no alcanza 0 mientras se cumple la condición de Feller 2κθ ≥ ξ², pero un paso finito puede saltar por debajo de 0, así que una pequeña proporción de trayectorias alcanza 0 incluso entonces; esa proporción tiende a 0 a medida que aumentan los pasos por año, y con menos pasos más trayectorias saltan. Más pasos por año también reducen el sesgo del esquema; más trayectorias reducen el error estadístico. Los precios en forma semicerrada y la sonrisa no usan la semilla."

Ukrainian (`MethodologyTextUk`):

"У лабораторії «Гестон і стохастична волатильність» випадкові лише змодельовані траєкторії: траєкторія i, пронумерована від 0, бере з потоку ("{Lab15.Id}", "{Lab15.PathsStreamName}", i) два стандартні нормальні числа на кожен крок у часі, у такому порядку: одне для ціни, а друге кореляція ρ змішує з першим для дисперсії. Жодне значення моделі не входить у генерування: його зміна перетворює ті самі випадкові значення, а більше траєкторій додають нові потоки в кінці. Дисперсія йде за схемою Ейлера з повним усіченням: у наступний крок входить лише її додатна частина, тож змодельована дисперсія може опуститися нижче 0, але ніколи не передає від’ємне значення далі, а графік показує саме додатну частину. Траєкторія вважається такою, що досягла 0, коли її дисперсія на якомусь із кроків не перевищує 0. Точний процес не досягає 0, поки виконується умова Феллера 2κθ ≥ ξ², але скінченний крок може перескочити нижче 0, тож невелика частка траєкторій досягає 0 і тоді; ця частка прямує до 0, коли кроків на рік більшає, а з меншою кількістю кроків перескакує більше траєкторій. Більше кроків на рік також зменшують зміщення схеми; більше траєкторій зменшують статистичну похибку. Ціни в напівзамкненому вигляді та усмішка не використовують зерно."

## Island texts (start gate)

Drafted by product-owner at the start gate (d); English only (DEC-455). Members on `Lab15Text`
unless shared. Summaries and the announcement use settled values only: no preview frame and no
provisional snapshot (as Smile's `Summary`). Formats: inputs `NumberFormat.Prose.Plain`, r in
percent as its control shows it, prices `NumberFormat.Estimate` / `Prose.Real`, the
announcement's numbers spoken (`EstimateSpoken`, `RealSpoken` with `Powers`), an undefined value
reads "—" (`NumberFormat.Undefined`), counts `Prose.Integer`, progress `Prose.Progress`.

### Accessible names (canvas and SVG stand-in)

| Key | Text | Precedent |
|---|---|---|
| `PathsChartLabel` (spot chart) | "Simulated stock paths over time, the first 50, with the paths whose variance reached 0 highlighted" | `Lab08Text.StageChartLabel`, `Lab15Text.StageChartLabel` |
| `VarianceChartLabel` | "Variance of the same paths over time, with the long-run level θ" | `Lab15Text.TermChartLabel` |
| `TerminalChartLabel` | "Distribution of ln S_T over all paths against the Black–Scholes normal curve at the at-the-money implied volatility, with the check strike K" | `Lab10Text.DistributionChartLabel` |
| `PathsCanvasLabel` (canvas on Paths; `CanvasLabel` stays Smile's, `Lab15Stage` picks by tab) | "Heston stock paths, their variance and the distribution of ln S_T" | `Lab10Text.MonteCarloCanvasLabel` (one per tab) |

### Summary (`#lab15-summary`, A11Y-04)

`PathsSummary(parameters, snapshot)`, at prefix k of N = `paths`. Precedents:
`Lab08Text.ChartSummary`, `Lab10Text.MonteCarloSummary`, `Lab15Text.Summary`.

- k >= 1: "{k} / {N} simulated stock paths under the Heston model (risk-neutral, Q) with S₀ = {s0},
  r = {r} %, v₀ = {v0}, θ = {theta}, κ = {kappa}, ξ = {xi} and ρ = {rho}, over T = {T} years at
  {steps} steps per year[; the first 50 drawn]. {z} of {k} paths had their variance reach 0[, {zd}
  of the drawn ones highlighted]. Below, the variance of the drawn paths against θ = {theta} in the
  long run, and the distribution of ln S_T over all paths against the Black–Scholes normal curve at
  the at-the-money implied volatility {iv} %[; {b} paths lie below and {a} above its range]. At
  K = {K} the Monte Carlo price is {mc} with standard error {se}, against the semi-closed-form price
  {sc}."
  - "; the first 50 drawn" only when k > 50 (as LAB08's "the first 200 drawn").
  - ", {zd} of the drawn ones highlighted" only when zd > 0; the range clause only when b + a > 0.
  - {iv} = `ReferenceVolatilityFor` in percent with one decimal (as Smile's `RootPercent`); {se}
    reads "—" at k = 1; at k = 1 the nouns are singular ("1 simulated stock path", "1 path had its
    variance reach 0").
- k = 0: "No paths yet of {N}, under the Heston model (risk-neutral, Q) with {same parameter list}.
  Drawn: the long-run line θ = {theta}, the Black–Scholes normal curve and the check strike
  K = {K}; the semi-closed-form price at K is {sc}." (new, built on LAB10's "no paths yet")
- `PathsAboveLevelSummary(parameters)`, the DEC-54 state: "Too many path-steps to compute in
  advance: {N} paths of {n} steps are computed in your browser. Shown meanwhile: the long-run line
  θ = {theta}, the Black–Scholes normal curve at the at-the-money implied volatility, the check
  strike K = {K} and its semi-closed-form price {sc}." n = `Lab15.StepCount(T, steps)`.
  Precedent: `Lab08Text.AboveLevelSummary`, `Lab10Text.MonteCarloAboveLevelSummary`.

### Announcement (polite live region, A11Y-06)

`PathsAnnouncement(snapshot, parameters)`, on the Paths tab at LAB10's moments (playback pause and
end, after a fill, on switching to Paths); no tab prefix and no lead, LAB15 being always under Q. A
switch back to Smile announces Smile's `Announcement`.

"{k} / {N} paths. Monte Carlo price at K = {K} {mc}, standard error {se}. Semi-closed-form price
{sc}. Error {zse} standard errors. Variance reached 0 on {share} % of paths. {FellerLine}."

- {share} in the readout's percent format; {FellerLine} = `FellerLine(holds)`.
- ". Error {zse} standard errors" left out while z is undefined (as LAB10); the quadrature-bound
  line (DEC-588) is not announced.
- Precedents: `Lab10Text.MonteCarloAnnouncement`, `Lab15Text.Announcement` (the Feller line).

### Playback progress and tags

`PathsProgress(k, n)`: "{k} / {n} paths", for example "12 345 / 20 000 paths"; the unit is one
path (`ItemsPerUnit` = StepCount). Precedent: `Lab10Text.PathsProgress`.

Tags, canvas only, never announced:

| Canvas word | Key | Text | Precedent |
|---|---|---|---|
| `data-tag-preview-wide` | `PreviewTagWide` | "Preview: first {0} of {1} paths" ({0} N re-simulated, {1} `paths`) | `Lab10Text.PreviewTagWide` |
| `data-tag-preview-narrow` | `LabText.PreviewTagNarrow` | "Preview: {0} of {1}" | shared |
| `data-tag-updating` | `LabText.UpdatingTag` | "Updating…" | shared |

### Canvas and SVG words

From *Chart titles*: `data-paths-axis-x` "Time t (years)", `-axis-y` "Spot S",
`data-variance-heading` "Variance v under Q", `data-variance-axis-y` "Variance v",
`data-label-theta` "θ long run", `data-terminal-heading` "ln S_T against Black–Scholes",
`data-terminal-axis-x` "ln S_T", `data-label-strike` "K", `-strike-below` "◂ K", `-strike-above`
"K ▸", `data-counter-below` "◂ {0} below", `-above` "above {0} ▸" ({0} the count,
`Prose.Integer`; as `Lab10Text.BelowTemplate` / `AboveTemplate`).

### Legend (one group per chart, in chart order, no lead)

| Key | Text | Precedent |
|---|---|---|
| `LegendSpotGroup` | "Spot paths" | new (the spot chart has no heading) |
| `LegendSimulatedPaths` | "Simulated paths (first 50)" | copy |
| `LegendVarianceReachedZero` | "Variance reached 0" | copy |
| `LegendVarianceGroup` | = `VarianceHeading` "Variance v under Q" | `Lab10Text.LegendPriceGroup` |
| `LegendVariancePaths` | "Variance of the drawn paths (lines)" | new |
| `LegendTheta` | "θ long run (dashed line)" | `Lab15Text.LegendRootTheta` |
| `LegendTerminalGroup` | = `TerminalHeading` "ln S_T against Black–Scholes" | as above |
| `LegendTerminalBars` | "Paths at each ln S_T (filled bars)" | `Lab10Text.LegendTerminalBars` |
| `LegendBlackScholesDensity` | "Black–Scholes at the ATM implied volatility (dashed)" | copy |
| `LegendCheckStrike` | "Check strike K (vertical line)" | `Lab10Text.LegendStrike` |

### Readout tooltips

New for LAB15 (Smile has none); pattern `Lab12Text.MonteCarloAtMoneyTooltip`.

| Key | Text |
|---|---|
| `MonteCarloPriceTooltip` | "Mean discounted payoff of a call at K over the paths so far, ± one standard error." |
| `SemiClosedPriceTooltip` | "Heston's price of the same call, computed as one integral; it does not depend on the seed." |
| `ErrorInStandardErrorsTooltip` | "\|Monte Carlo − semi-closed form\| divided by the standard error; usually below 2." (the error is unsigned, `Lab15PathsSnapshot.CheckError`) |
| `ZeroShareTooltip` | "Share of the paths so far whose simulated variance was at or below 0 at some time step." |
