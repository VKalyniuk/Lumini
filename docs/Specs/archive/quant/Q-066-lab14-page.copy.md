# Q-066 copy - the LAB14 page

Page text for spec Q-066, held in Quant.Web's `Text/Lab14Text` (English only, DEC-455) except
*Card* and *Methodology*, which ship in en/es/uk (DEC-455, tech-lead Q-062). Symbols render with
`Formulas` as LAB09's. Numbers follow doc 02's profile. Read by Q-066's text task and the reviewers.

## Head

- **Title:** Linear regression and least squares
- **Description (meta):** Drag a line through a cloud of points, watch its squared errors, and see
  how least squares, its standard errors, outliers and uneven noise behave. Runs in your browser.
- **Question (h1 subtitle):** Which straight line fits a cloud of points best, how sure can we be of
  its slope, and what can break it?

## Paper (book, in French; DEC-454, DEC-445)

- **Year:** 1805. **Language note:** in French. **Section:** "About the book", "Book:" (DEC-422).
- **Citation (as published, lang="fr"):** Legendre, A.-M. (1805). *Nouvelles méthodes pour la
  détermination des orbites des comètes*. Paris: Firmin Didot. Appendix, "Sur la méthode des moindres
  quarrés", pp. 72–80.
  The first edition, Firmin Didot 1805 (History of Information); Courcier 1806 is the second edition
  and is not cited (product-owner). The appendix is nine pages from p. 72.
- **Essay:**
  1. Around 1800 astronomers had more observations of a comet or a planet than unknowns in its orbit,
     and the observations disagreed slightly with each other. Every rule for combining them -
     averaging selected equations, minimising the largest error - was a craft of its own.
  2. Adrien-Marie Legendre, a Paris mathematician working on comet orbits and on the length of the
     metre, closed his 1805 book with a nine-page appendix proposing one general rule: choose the
     unknowns that make the sum of the squares of the errors as small as possible. The rule leads to
     a small set of linear equations, the normal equations, that anyone can solve, and it gives the
     ordinary mean when there is a single unknown.
  3. Four years later Carl Friedrich Gauss published the same method, said he had used it since 1795
     and justified it with the normal law of errors, which started a famous priority dispute. Later in
     the century Galton's work on heredity gave the fitted line the name it still has, regression.

## Panel

Slider steps (`Lab14Controls`, step / page / decimals; product-owner): b0 0.1 / 1 / 1; b1 0.05 / 0.25 / 2;
noise 0.05 / 0.25 / 2; h 0.05 / 0.25 / 2; c0 0.05 / 0.5 / 2; c1 0.01 / 0.1 / 2; xo 0.1 / 1 / 1;
yo 0.1 / 1 / 1 (c0, c1, xo, yo are also the canvas drag's resolution); n `PointsLadder`, page 3 rungs.
Fit OLS keeps the exact estimates, off the step grid; the next key move or drag snaps as usual.

- Group "Data": "True intercept b₀", "True slope b₁", "Noise s", "Heteroskedasticity h", "Points n".
- Group "Your line": "Intercept c₀", "Slope c₁"; button **Fit OLS**; its unavailable hint is the fit's
  undefined reason, "Needs at least 2 points." or "No spread in x." (no hint while there is no
  result, DEC-54); after a clamped fit the note "The least-squares line lies outside the slider
  range; your line stops at its edge."
- Group "Extra point": switch "Extra point", "x of the point", "y of the point" (the point is also
  dragged on the scatter).
- Group "Show": switches "Residual squares", "Reverse regression (x on y)".
- `ParameterSymbol`: b0 "b₀", b1 "b₁", noise "s", h "h", n "n", c0 "c₀", c1 "c₁", xo "x of the point",
  yo "y of the point" (an input message reads "x of the point must be between −6 and 6.").
  `ParameterLabelParts`: no symbol part for xo, yo, extra, squares, reverse.
- `RejectedKeyLabel` as LAB13's (s, t, v shared; key `noise` names "Noise s").
- `WorkWarning(points)`: "n = {0} points" ({0} `NumberFormat.Prose.WorkTotal(n)`).
- Fit OLS, while enabled, its description (`FitOlsTooltip`): "Set your line to the least-squares line."
- Handles: no accessible names; the canvas handles are not focusable, and the sliders are their keyboard path (rule 4).

## Presets and Try this

- Presets: "Clean", "Noisy", "Fan", "Flat".
- Try this (doc 04's *Shows*, as button text and one-line result):
  - `try-fit` "Put your line on the true line" - "Close to the least-squares line, but its SSE is higher."
  - `try-leverage` "Add a far point" - "A point far out in x drags the slope."
  - `try-no-leverage` "Add a central outlier" - "A point in the middle lifts the line but barely turns it."
  - `try-fan` "Make the noise fan out" - "The residuals fan out; the slope's classical standard error is too small."
  - `try-few` "Fit five points" - "The confidence intervals are wide."
  - `try-two-lines` "Regress x on y too" - "Two different lines; their slopes multiply to r²."
  - `try-no-slope` "Fit a flat truth" - "The slope test usually finds nothing."

## Readouts

- Empirical, one row per coefficient as LAB09's labels (`Lab09Text`): "SSE, your line", "SSE, least
  squares", "b̂₀", "SE of b̂₀", "95 % interval for b₀", "b̂₁", "SE of b̂₁", "95 % interval for b₁",
  "t for b̂₁ = 0", "p-value", "R²", "r", "Residual SE sₑ"; with `reverse` "Slope of x on y" (dx/dy =
  r·sₓ/sᵧ), "Product of slopes" (its theory column the theory R²); with the extra point "b̂₁ without
  the point", "Leverage of the point" (its n counts the point).
- Theory: "b₀", "b₁", "R²", "ρ" (the theory r), "Residual SE".
- Constant-noise note (h > 0, LAB14-5; no number, product-owner): "The noise grows with the distance of x from 0, but these
  standard errors assume it is constant: here they are unreliable, and the slope's is too small."
- Undefined reasons as LAB09's (`LabText`); `NoSpread` reads one of three sentences in LAB09's
  wording (`Lab09Text`), `Lab14NoSpread { X, Y, Residuals }`: "No spread in x.", "No spread in y.",
  "The residuals have no spread." (which value reads which: the spec, *The panel and readouts*).
After LAB13's *Island text* conventions: reals at 3 significant digits in readouts, 4 in prose; counts
`NumberFormat.Prose.Integer`; model values `NumberFormat.Prose.Plain`; undefined "—"; spoken forms via
`RealSpoken`/`EstimateSpoken`; spoken powers as LAB13's.
- Columns "Sample", "Theory" (as LAB13). Progress row first: `Points` "Points"; `PointsTooltip` "Points
  drawn so far and the sample size n. With the extra point on, every readout uses it too.";
  `PointsProgress(k, n)` "{0} / {1} points".
- Interval value: "{0} to {1}" (lower, upper, 3 significant digits each).
- A row that never has a theory value (both SSEs, the SEs, both intervals, t, p, slope of x on y, b̂₁ without the point, leverage) draws no theory cell: no "—", underline or tooltip (DEC-512); "—" with a reason only for a theory value that exists but is undefined now.
- Undefined, added to LAB09's: `NeedsOnePoint` "Needs at least 1 point." (SSE, your line, with no point shown); `NeedsTwoPoints` "Needs at least 2 points."; `NeedsThreePoints` "Needs at least 3 points." (SEs, intervals, t, p, sₑ at m = 2).
- Tooltips:
  - "SSE, your line": "Sum of the squared vertical errors of your line c₀ + c₁x over the shown points."
  - "SSE, least squares": "The lowest SSE any straight line can reach; the least-squares line reaches it."
  - b̂₀: "Least-squares intercept, ȳ − b̂₁x̄."  b₀ (theory): "The true intercept."
  - "SE of b̂₀": "Standard error of b̂₀, sₑ·√(1/n + x̄²/∑(x − x̄)²); it assumes constant noise."
  - "95 % interval for b₀": "b̂₀ ± t·SE, t from Student's t with n − 2 degrees of freedom. With constant noise it covers b₀ in about 95 runs of 100."
  - b̂₁: "Least-squares slope, ∑(x − x̄)(y − ȳ)/∑(x − x̄)²."  b₁ (theory): "The true slope."
  - "SE of b̂₁": "Standard error of b̂₁, sₑ/√∑(x − x̄)²; it assumes constant noise."
  - "95 % interval for b₁": "b̂₁ ± t·SE, t from Student's t with n − 2 degrees of freedom. With constant noise it covers b₁ in about 95 runs of 100."
  - "t for b̂₁ = 0": "b̂₁ divided by its standard error: how many standard errors the slope lies from 0."
  - "p-value": "Two-sided p-value of that t, from Student's t with n − 2 degrees of freedom; below 0.05 the slope is significant at 5 %."
  - "R²": "Share of the variance of y the least-squares line explains, 1 − SSE/∑(y − ȳ)²." R² (theory): "3b₁²/(3b₁² + σ²), with σ² = s²(1 + 3h + 3h²) the noise variance averaged over x; x is uniform on [−3, 3], variance 3."
  - "r": "Sample correlation of x and y; r² = R²."  ρ (theory): "The true correlation of x and y, the sign of b₁ times √R²."
  - "Residual SE sₑ": "√(SSE/(n − 2)), the typical size of a residual." Residual SE (theory): "s·√(1 + 3h + 3h²), the noise's standard deviation averaged over x; s when h = 0."
  - "Slope of x on y": "Slope dx/dy of the line that predicts x from y, r·sₓ/sᵧ."
  - "Product of slopes": "b̂₁ times the slope of x on y; it always equals r²." Its theory: as the theory R².
  - "b̂₁ without the point": "The least-squares slope of the drawn points alone, the extra point left out."
  - "Leverage of the point": "1/n + (xₒ − x̄)²/∑(x − x̄)², with n and the sums counting the point: near 1/n in the middle of the data, up to 1 far out in x."
- Phone strip: `StripPoints` "Points"; `StripSlope` "b̂₁ | b₁"; `StripSse` "Your SSE".
- `ReadoutAnnouncement` (A11Y-06, final values only; after a drag ends, not during it): "{0} of {1} points. Slope estimate {2}, true {3}. Intercept estimate {4}, true {5}. Your SSE {6}, least squares {7}. R² {8}, theory {9}." ({0}, {1} counts; {2}, {4}, {6}, {7}, {8}, {9} `EstimateSpoken`; {3}, {5} `RealSpoken`.)

## Charts

- Scatter: x title "x", y title "y"; caption joins as LAB09's.
- SSE map: heading "Sum of squared errors over (c₀, c₁)"; x title "Intercept c₀", y title "Slope c₁";
  one caption line under the map, which the chart summary reads
  the same: "Contour lines at 1.25, 1.5, 2, 3, 5 and 9 times the lowest SSE."; with fewer than 2
  points the caption "Needs at least 2 points.".
- Residuals: heading "Residuals"; x title "x", y title "Residual".
- Scatter caption: "{0} of {1} points beyond the chart's edges" (c > 0; {1} = P, plain format).
- SSE map caption at Sxx = 0 (no contours, cells shown): "No spread in x: the lowest SSE lies along a line, so there are no contours." Residual plot: with fewer than 2 points the caption "Needs at least 2 points."; at Sxx = 0 "No spread in x." With MapNoData (m < 2) the empty residual plot shows the same caption as the map. The heteroskedastic flag gets no canvas text; only the summary sentence and the readout note carry it.
- Accessible names: `StageChartLabel` "Points (x, y) as a scatter, with the true line, the least-squares line and your line"; `MapChartLabel` "Sum of squared errors for every line, over intercept c₀ and slope c₁, with your line and the least-squares minimum"; `ResidualsChartLabel` "Least-squares residuals against x"; `CanvasLabel` "Points with three lines, the SSE map and the residuals".
- Legend, after all charts, in three groups in chart order:
  - `LegendScatterGroup` "Scatter": "Points (dots)"; "Newest point"; "True line (dashed)"; "Least squares"; "Your line (with handles)"; "Your line's errors" (the segments); "Squared errors" (only with squares); "Extra point (ringed)" (only with extra); "Least squares without the extra point (dashed)" (only while drawn); "Regression of x on y (dotted)" (only with reverse).
  - `LegendMapGroup` "SSE map": "Least squares (ring)"; "Your line (dot)".
  - `LegendResidualsGroup` "Residuals": "Residuals of the least-squares line"; "Extra point's residual" (only with extra).
- `ChartSummary(k, parameters, snapshot)` (`#lab14-summary`):
  - k >= 1: "{0} (x, y) with the true line of intercept {1} and slope {2} (dashed), the least-squares line of slope {3}, and your line of intercept {4} and slope {5}, whose SSE is {6} against the least-squares {7}. Below, the SSE map over (c₀, c₁) with your line's dot and the least-squares minimum, and the least-squares residuals against x." ({0} "1 point" / "{k} points"; {1}, {2}, {4}, {5} plain; {3}, {6}, {7} 4 significant digits or "—".)
  - Fit slope undefined: drop ", the least-squares line of slope {3}," and " against the least-squares {7}"; ", whose SSE is {6}" stays only if TrialSse is defined; add " There is no least-squares line. {reason}" ({reason} the readout's sentence).
  - k = 0: "No points yet: the true line of intercept {1} and slope {2} (dashed) and your line of intercept {4} and slope {5} are drawn."
  - MapNoData (m < 2), after either: " The SSE map and the residuals need at least 2 points."
  - Above the level (DEC-54): "Too many points to compute in advance: {n} points are computed in your browser. Shown meanwhile: the true line of intercept {1} and slope {2} and your line of intercept {4} and slope {5}."
  - Appended in this order when they apply: contours drawn: " Contour lines at 1.25, 1.5, 2, 3, 5 and 9 times the lowest SSE."; at Sxx = 0 the map caption above instead; extra on: " The extra point sits at ({xo}, {yo}) with leverage {lev}; without it the least-squares slope is {b̂₁w}."; squares on: " Each of your line's errors is drawn as a square; their total area is your SSE."; reverse on: " The dotted line regresses x on y; the two slopes multiply to r² = {r2}."; h > 0: " The noise grows with the distance of x from 0 (h = {h})."

## Visual metrics (product-owner, DS tokens)

- Points: the first P, 3 px empirical at reduced alpha, the newest highlighted 5 px (as LAB09); the
  extra point a 6 px dot with a ring in the highlight role.
- Lines: OLS and trial line 2 px; residual segments 1 px highlight at reduced alpha.
- Residual squares: side |e| in y-axis pixels, against the segment, extending right, mirrored left
  where they would cross the plot's right edge; fill highlight at low alpha, edge 1 px highlight.
- Handles: every drag target 24 px (WCAG 2.5.8); the trial handles 8 px filled highlight dots with a
  2 px surface-colour outline; the map's trial point 6 px; the dragged handle grows to 10 px; cursor
  `grab` on hover, `grabbing` while dragging. Map marks: the OLS minimum an empirical-role ring, the
  trial point a filled highlight dot; contours 1 px neutral at reduced alpha, unlabelled.
- Off-range: a pinned handle or an OLS ring outside the map is drawn whole with LAB07's open chevron
  pointing out (DEC-166, DEC-205), in its role colour.

## Theory block

- **Least squares.** For a line c₀ + c₁x the errors are eᵢ = yᵢ − c₀ − c₁xᵢ; least squares picks
  the line with the smallest SSE = Σeᵢ². Setting both derivatives to zero gives the normal
  equations, so b̂₁ = Σ(x − x̄)(y − ȳ) / Σ(x − x̄)² and b̂₀ = ȳ − b̂₁x̄; the SSE of any other line is the
  least-squares SSE plus a positive bowl, which is the map.
- **How sure.** With sₑ² = SSE/(n − 2), se(b̂₁) = sₑ/√Σ(x − x̄)²; (b̂₁ − b₁)/se(b̂₁) follows Student's t with
  n − 2 degrees of freedom when the noise is normal with constant variance; with b₁ = 0 this gives the
  test, and it gives the 95 % interval.
- **Correlation.** b̂₁ = r·sᵧ/sₓ. Regressing x on y gives a different line, slope r·sₓ/sᵧ; the
  two slopes multiply to r², so the two lines coincide only when r = 1 or r = −1.
- **What breaks it.** A point far from x̄ has high leverage, 1/n + (x − x̄)²/Σ(x − x̄)², and can move
  the slope alone. Noise that grows with the distance of x from 0 leaves b̂₁ unbiased but makes the classical standard
  errors wrong.
- **In finance.** "The {0} lab fits the same line to excess returns; there b̂₁ is the beta estimate and
  b̂₀ the alpha estimate." ({0} the exact title "Sharpe and the CAPM", the link text; LAB14-6).
- Formulas (`Formulas.Lab14Theory`, MathML, in this order): `y = b₀ + b₁x + ε`, `ε ~ N(0, s²(1 + h|x|)²)`;
  `SSE(c₀, c₁) = ∑ᵢ(yᵢ − c₀ − c₁xᵢ)²`; `b̂₁ = ∑ᵢ(xᵢ − x̄)(yᵢ − ȳ)/∑ᵢ(xᵢ − x̄)²`; `b̂₀ = ȳ − b̂₁x̄`;
  `SSE(c₀, c₁) = SSE(b̂₀, b̂₁) + n(b̂₀ − c₀ + (b̂₁ − c₁)x̄)² + (b̂₁ − c₁)²∑ᵢ(xᵢ − x̄)²`;
  `sₑ² = SSE/(n − 2)`; `se(b̂₁) = sₑ/√∑ᵢ(xᵢ − x̄)²`; `se(b̂₀) = sₑ·√(1/n + x̄²/∑ᵢ(xᵢ − x̄)²)`;
  `t = b̂₁/se(b̂₁)`; `leverage = 1/n + (xₒ − x̄)²/∑ᵢ(xᵢ − x̄)²` (word "leverage", never h, which is
  the heteroskedasticity); n-ary sum U+2211.
- **Caveats** (one paragraph each):
  1. "With the defaults' 50 points the slope estimate typically misses b₁ by about 0.08; four times the points halves it."
  2. "Changing a model value transforms the same random draws; more points add new ones at the end. Your line and the extra point use no random number."
  3. "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every point. Your line and its errors are cut at the edges; a handle beyond them waits on the edge with an arrow pointing out."
  4. "The intervals, t and p assume normal noise of constant spread; with h above 0 they stay unreliable however many points you add."
  5. "The map's colours follow the logarithm of SSE, so the floor of the bowl keeps its detail; with many points the lowest SSE can fall inside one cell."
  6. "The points are simulated from the model above, not measured data."

## What you see

"Each dot is one (x, y) pair. The dashed line is the truth, the solid line the least-squares fit,
and the line with two handles is yours: drag a handle, or the dot on the map, and watch your SSE.
The map shows SSE for every line; its lowest point is least squares."

## Card (en / es / uk; `CatalogueText`, `CatalogueTextEs`, `CatalogueTextUk`)

- **Title:** Linear regression and least squares / Regresión lineal y mínimos cuadrados / Лінійна
  регресія і метод найменших квадратів
- **Question:** as *Head* / ¿Qué recta se ajusta mejor a una nube de puntos, cuánta confianza merece
  su pendiente y qué puede estropearla? / Яка пряма найкраще описує хмару точок, наскільки
  можна довіряти її нахилу і що може її зіпсувати?
- **Prerequisites** (house pattern "<basics>; the <exact lab title> lab helps", LAB13's titles verbatim
  from Q-064's copy *Card*): basic statistics (mean, variance, hypothesis tests); the Joint
  distributions, covariance and correlation lab helps / estadística básica (media, varianza,
  contrastes de hipótesis); ayuda el laboratorio Distribuciones conjuntas, covarianza y correlación /
  базова статистика (середнє, дисперсія, перевірка гіпотез); допоможе лабораторія «Спільні розподіли,
  коваріація і кореляція»

## Methodology (en / es / uk; `MethodologyText.StreamsLab14` and overrides)

House shape as `StreamsLab09` (`MethodologyText.cs:146`), with Q-065's stream tuples
(`Lab14.XStreamName` "x", `Lab14.NoiseStreamName` "eps"):

- en: "In Linear regression and least squares point i, numbered from 0, takes the (i + 1)th uniform
  number from the stream ("lab14", "x", 0) and the (i + 1)th normal number from ("lab14", "eps", 0),
  so adding points never changes the earlier ones. The extra point is placed by the user and takes no
  random number."
- es: "En «Regresión lineal y mínimos cuadrados» el punto i, numerado desde 0, toma el (i + 1)-ésimo
  número uniforme del flujo ("lab14", "x", 0) y el (i + 1)-ésimo número normal de ("lab14", "eps", 0),
  de modo que añadir puntos nunca cambia los anteriores. El punto extra lo coloca el usuario y no toma
  ningún número aleatorio."
- uk: "У лабораторії «Лінійна регресія і метод найменших квадратів» точка i, нумерована від 0, бере
  (i + 1)-ше рівномірне число з потоку ("lab14", "x", 0) і (i + 1)-ше нормальне число з ("lab14",
  "eps", 0), тож нові точки ніколи не змінюють попередніх. Додаткову точку ставить користувач, і вона
  не бере жодного випадкового числа."

## Glossary (`docs/Quant/spec/09-translation-glossary.md`)

Only the new terms ("least squares", "slope", "residual" and "intercept" - "ordenada en el origen" -
already exist in the glossary): leverage (regression) - palanca (efecto palanca in running
text; never "apalancamiento", the financial sense) - важіль; heteroskedasticity - heterocedasticidad -
гетероскедастичність; normal equations - ecuaciones normales - нормальні рівняння.
