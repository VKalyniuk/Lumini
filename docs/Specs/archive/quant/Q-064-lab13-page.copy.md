# Q-064 - LAB13 page copy

Page copy of spec [Q-064](Q-064-lab13-page.md), verbatim. Read by the tasks that write `Text/Lab13Text`,
`Formulas.Lab13*`, `Text/MethodologyText`, `Text/CatalogueText` and its es/uk overrides, the
`Lab13Controls` labels and the chart labels. Drafted by this spec from product-owner's round 1;
reviewed by product-owner in round 2, its changes applied (Q-064 *Open questions*). English only except *Card* (DEC-455).
Typography as Q-031's copy (" - " as the prose dash; −, ×, ·, √, ≈, ±, ρ, σ, Σ, ₁, ₂, ₓ, ᵧ, ⁰).

## LAB13 copy

- **Title** "Joint distributions, covariance and correlation". **Description** "Draw pairs of random
  values, watch how they move together, and see what covariance and correlation measure - and what
  they miss."
- **Header question** (`CatalogueText.Lab13Question`): "How do two random quantities move together, what
  do covariance and correlation measure, and what do they miss?"
- **Paper** (`Lab13Text.Paper`, DEC-454): year 1888; noun "Paper"; citation (plain text, DEC-418;
  verified against the Galton.org transcription and the Wellcome Collection offprint record:
  Proceedings of the Royal Society of London 45, 135-145, read 20 December 1888): "F. Galton,
  \"Co-relations and their measurement, chiefly from anthropometric data\", Proceedings of the Royal
  Society of London 45, 1888." Essay (DEC-419, DEC-423; no formula, no symbol, no language note):
  1. "In the 1880s Francis Galton ran an anthropometric laboratory in London where visitors paid a few
     pence to have their height, arm span, grip and other features measured. He had already studied how
     the heights of children relate to those of their parents, and found that unusually tall parents
     tend to have children who are tall, but less unusually so. He called this regression. The question
     that followed was more general: how closely do two measurements of the same person go together?"
  2. "In a paper read to the Royal Society in December 1888 Galton gave an answer. He measured each
     feature in units of its own spread, so that height and forearm length became comparable, and found
     that the line relating them then had one slope that worked in both directions. That single number,
     between no relation and a perfect one, he called the index of co-relation. Karl Pearson later gave
     it the formula used today, the product-moment correlation."
  3. "Pearson used it to study heredity, and in 1904 Charles Spearman built a theory of intelligence
     on correlations between test scores. Correlation became one of the most used numbers in science,
     and one of the most misread. It
     measures how well a straight line describes two quantities together, nothing more. The lab draws
     pairs with the same correlation from very different shapes, and pairs with no correlation at all
     that are still tied to each other."

  Sources (listed, not shown; DEC-419): F. Galton, "Regression towards mediocrity in hereditary
  stature", Journal of the Anthropological Institute 15, 1886; the cited paper (Galton.org
  transcription; Wellcome Collection offprint record, pp. 135-145); K. Pearson, "Regression, heredity
  and panmixia", Philosophical Transactions A 187, 1896; C. Spearman, "General intelligence,
  objectively determined and measured", American Journal of Psychology 15, 1904; the anthropometric
  laboratory, galton.org; F. J. Anscombe, "Graphs in Statistical Analysis", The American Statistician
  27(1), 17-21, 1973 (Theory).
- **What you see** "Each dot is one pair (X, Y). Along the top and the right, the histograms of X and of
  Y alone - the marginal distributions. For the normal family the dashed ellipses hold about 39 % and
  86 % of the pairs. The shaded band picks the pairs whose X lies near x₀; the histogram below shows
  their Y - the conditional distribution of Y given X near x₀ - with, for the normal family, its
  theoretical density. With the independent pair shown, each dot sits at (σₓZ₁, σᵧZ₂); turning it off
  moves it to its correlated position, which is the Cholesky factor at work."
- **Theory, covariance and correlation** "Covariance is the average product of the two deviations from
  their means: positive when they tend to be large together, negative when one is large as the other is
  small. Its size depends on the units; dividing by both standard deviations gives the correlation ρ,
  between −1 and 1, which does not. Correlation measures linear dependence only: two quantities can be
  tightly linked and still have correlation 0, as the parabola family shows. For the bivariate normal,
  ρ = 0 means independence; in general it does not. Anscombe's four data sets of 1973 make the same
  point: equal correlations, entirely different pictures."
- **Theory, matrices** "The covariance matrix Σ collects both variances and the covariance. Every
  covariance matrix is positive semidefinite: no combination of the variables has negative variance. In
  two dimensions any ρ between −1 and 1 is allowed, but three correlations can be impossible together:
  0.9 between A and B and between B and C, yet −0.9 between A and C, describes no data at all. The
  Cholesky factor L is the lower-triangular matrix with L·Lᵀ = Σ; multiplying a pair of independent
  standard normals by L gives a pair with covariance Σ, which is how correlated normals are made."
- **Formulas** (MathML): `Cov(X, Y) = E[(X − μₓ)(Y − μᵧ)]`; `ρ = Cov(X, Y)/(σₓσᵧ)`; `Σ = [[σₓ²,
  ρσₓσᵧ], [ρσₓσᵧ, σᵧ²]]`; `L = [[σₓ, 0], [ρσᵧ, σᵧ√(1 − ρ²)]]`; `(X, Y)ᵀ = L·(Z₁, Z₂)ᵀ`; for the normal
  family `Y | X = x ~ N(ρσᵧx/σₓ, σᵧ²(1 − ρ²))`; the sample `r = ∑ᵢ(xᵢ − x̄)(yᵢ − ȳ)/√(∑ᵢ(xᵢ − x̄)²·∑ᵢ(yᵢ − ȳ)²)`, with the n-ary
  sum sign (U+2211), never the matrix letter Σ.
- **Caveats**: (1) "Every family has means 0 and variances σₓ² and σᵧ², so only the shape of the
  dependence differs."; (2) "The Student t family has heavy tails: a few pairs far out move the sample
  covariance a lot, the correlation less."; (3) "Changing a model value transforms the same random
  draws; more points add new ones at the end."; (4) "Dots beyond the chart's edges are not drawn but
  counted under it; the readouts use every point."; (5) "The slice's theory is the value at x₀, the
  band's centre; the band has a width, so the sample settles slightly away from it."
- **Presets** (labels): `independent` "Independent (ρ = 0)", `strong-positive` "Strong positive (ρ =
  0.8)", `negative` "Negative (ρ = −0.6)", `heavy-tails` "Heavy tails (Student t, ρ = 0.6)".
- **Try this** (Q-063 order; title - text):
  - `try-scale` "Units change covariance" - "σₓ doubles: the covariance doubles too, while r does not
    move. Correlation is covariance without the units."
  - `try-same-r` "Same r, different picture" - "The mixture family has the same theoretical ρ = 0.6 as
    the default, but most pairs are independent; a small far cluster creates the whole correlation."
  - `try-zero-not-independent` "Zero is not independent" - "Y is X² plus noise: knowing X tells you a lot
    about Y, yet r is near 0. Correlation sees straight lines only."
  - `try-small-sample` "Correlation out of nothing" - "Twenty independent pairs: r is often 0.2 or more
    in size, by chance. Raise Points n and watch it settle near 0."
  - `try-condition` "Knowing X narrows Y" - "With ρ = 0.8 the pairs near x₀ = 2 have Y centred near 1.6
    and spread by 0.6 instead of 1."
  - `try-cholesky` "Watch L act" - "These are the independent pairs (σₓZ₁, σᵧZ₂). Turn the switch off:
    every dot moves to L·(Z₁, Z₂) and the circle becomes an ellipse."
  - `try-near-singular` "Almost one dimension" - "At ρ = 0.99 the lower-right entry of L is about 0.14:
    the pairs nearly lie on a line, and Σ is close to singular."

## Charts

- **Joint**: x "X", y "Y"; marginal histograms unlabelled, density scale not shown (their shape is the
  point); caption "{c} of {P} points beyond the chart's edges" when c > 0; with the independent pair
  shown, caption "Showing the independent pair (Z₁, Z₂)"; both on the one caption row, joined by the
  site separator, this one first.
- **Slice**: heading "Y for X near {xc}", xc = x₀·σₓ at 3 significant digits; x "Y", y "Density"; legend "Sample", "Theory (normal
  family)"; note "Theory not available for this family"; empty slice "No points near x₀ yet.".

## Panel

In definition order: "Family" (options "Normal", "Student t (3 degrees of freedom)", "Mixture with an
outlier cluster", "Parabola (Y follows X², plus noise)"); "Correlation ρ" with, for the parabola, the note
"Correlation is 0 for this family."; "Scale σₓ"; "Scale σᵧ"; "Points n"; "Slice centre x₀ (in units of
σₓ)"; the switches "Show the independent pair (Z₁, Z₂)" and "Covariance ellipses", each with, outside the
normal family, the note "Shown for the normal family only.".

## Readouts

Rows (empirical, theory): "Covariance", "Correlation r" (theory "ρ"), "Variance of X", "Variance of Y",
"Points in the slice", "Mean of Y in the slice", "SD of Y in the slice"; then "Covariance matrix Σ" and
"Cholesky factor L", each a 2 x 2 grid in sample and theory columns; screen readers read each entry as
"Sample Σ, row {i}, column {j}: {value}" and "Theory L, row {i}, column {j}: {value}" (the
grid's column and matrix named, numbered from 1). Undefined reasons: n < 2 "Needs at least 2 points."; slice "Needs at
least 1 point in the slice." / "Needs at least 2 points in the slice."; `SingularCovariance` "The sample
covariance is singular."; `NoSpread` "No spread in the points."; the slice theory outside the normal
family "Theory not available for this family".

## Island text (product-owner, round 3)

After LAB09's member set (Q-031); reals at 3 significant digits in readouts and 4 in prose, counts by
`NumberFormat.Prose.Integer`, an undefined value "—", spoken forms through `RealSpoken`/`EstimateSpoken`.

- Spoken powers: `PowerOfTenSpoken` "{0} times 10 to the power {1}"; `NegativePowerOfTenSpoken` "{0}
  times 10 to the power minus {1}".
- `WorkWarning(points)`: "n = {0} points" ({0} `NumberFormat.Prose.WorkTotal(n)`).
- Progress row, first in *Readouts*: `Points` "Points"; `PointsTooltip` "Pairs drawn so far and the
  sample size n. Every readout uses all of them."; `PointsProgress(k, n)` "{0} / {1} points".
- Tooltips: `CovarianceTooltip` "Sample covariance of X and Y, the average product of their deviations
  from the means, with divisor k − 1. Always of the correlated pairs, also when the independent pair is
  shown."; `TrueCovarianceTooltip` "The true covariance ρσₓσᵧ; 0 for the parabola family.";
  `CorrelationTooltip` "Sample correlation: the covariance divided by both sample standard deviations.
  Between −1 and 1, and the same in any units."; `TrueCorrelationTooltip` "The true correlation ρ; 0 for
  the parabola family."; `VarianceXTooltip` "Sample variance of X, with divisor k − 1.";
  `TrueVarianceXTooltip` "σₓ²."; `VarianceYTooltip` "Sample variance of Y, with divisor k − 1.";
  `TrueVarianceYTooltip` "σᵧ²."; `SliceCountTooltip` "Points whose X lies in the shaded band, within
  0.25σₓ of its centre x₀σₓ."; `SliceCountNoTheory` "A count has no theory value."; `SliceMeanTooltip`
  "Mean of Y over the points in the slice."; `TrueSliceMeanTooltip` "The normal family's conditional
  mean at the band's centre, ρσᵧx₀; 0 for the independent pair."; `SliceSdTooltip` "Standard deviation
  of Y over the points in the slice, with divisor (points in the slice) − 1."; `TrueSliceSdTooltip` "The
  normal family's conditional standard deviation, σᵧ√(1 − ρ²); σᵧ for the independent pair.";
  `SigmaTooltip` "Sample variances on the diagonal, sample covariance off it. Always of the correlated
  pairs."; `TrueSigmaTooltip` "σₓ² and σᵧ² on the diagonal, ρσₓσᵧ off it."; `CholeskyTooltip` "The
  lower-triangular matrix L with L·Lᵀ equal to the sample Σ."; `TrueCholeskyTooltip` "σₓ and 0 in the
  first row, ρσᵧ and σᵧ√(1 − ρ²) in the second."
- Phone strip: `StripPoints` "Points"; `StripCorrelation` "r | ρ"; `StripSlice` "In the slice".
- `ReadoutAnnouncement` (A11Y-06, final values): "{0} of {1} points. Covariance {2}, true {3}.
  Correlation r {4}, true ρ {5}. {6} in the slice, mean of Y {7}{8}." - {6} "1 point" or "{s} points";
  {8} ", theory {mt}" under `HasSliceTheory`, else empty.
- `ChartSummary`, k >= 1: "{0} pairs (X, Y) from the {1} family, true ρ = {2}, σₓ = {3} and σᵧ = {4},
  with sample correlation r = {5} and the histograms of X and of Y along the top and the right. Below,
  the histogram of Y for the {6} with X near {7}." ({0} "1 pair" at k = 1; {6} "1 point" or "{s}
  points"; an empty slice: "Below, no points with X near {7} yet."; {7} xc at 3 significant digits).
  k = 0: "No points yet: the empty scatter of the {0} family, true ρ = {1}, is drawn." Above the level
  (DEC-54): "Too many points to compute in advance: {0} points are computed in your browser. Shown
  meanwhile: the axes for the {1} family, true ρ = {2}." Each is followed by `EllipsesSentence` (when
  the ellipses are drawn) " The dashed covariance ellipses hold about 39 % and 86 % of the pairs." and
  `IndependentSentence` (independent view) " The independent pair (Z₁, Z₂) is shown; covariance, r and
  the matrices still read the correlated pairs."
- `FamilyInProse`: "normal", "Student t", "mixture", "parabola".
- Accessible names: `StageChartLabel` "Pairs (X, Y) as a scatter, with the histograms of X and of Y
  along its edges, the covariance ellipses and the slice band"; `SliceChartLabel` "Histogram of Y for
  the points with X near x₀, with the normal family's theoretical density"; `CanvasLabel` "Pairs with
  their marginal histograms, and Y in the slice".
- Legend, after both charts: `LegendScatterGroup` "Scatter"; `LegendPoints` "Pairs (dots)";
  `LegendSlicePoints` "Pairs in the slice"; `LegendBand` "Slice band (shaded)"; `LegendMarginals`
  "Histograms of X and of Y"; `LegendEllipses` "Covariance ellipses, about 39 % and 86 % (dashed)" (only
  while drawn); `LegendSliceGroup` "Slice"; sample and theory entries as *Charts*. No newest-point entry.

## Card (en / es / uk)

| Member | en | es | uk |
|---|---|---|---|
| `Lab13Title` | Joint distributions, covariance and correlation | Distribuciones conjuntas, covarianza y correlación | Спільні розподіли, коваріація і кореляція |
| `Lab13Question` | How do two random quantities move together, what do covariance and correlation measure, and what do they miss? | ¿Cómo varían juntas dos magnitudes aleatorias, qué miden la covarianza y la correlación, y qué se les escapa? | Як дві випадкові величини змінюються разом, що вимірюють коваріація і кореляція і чого вони не помічають? |
| `Lab13Prerequisites` | high-school algebra; the Distributions lab helps | álgebra de secundaria; ayuda el laboratorio Distribuciones | шкільна алгебра; допоможе лабораторія «Розподіли» |

Glossary (`09-translation-glossary.md`): *Lab titles* gains the LAB13 row; *Probability and statistics*
gains joint distribution (distribución conjunta / спільний розподіл), marginal distribution
(distribución marginal / маргінальний розподіл), conditional distribution (distribución condicional /
умовний розподіл), covariance (covarianza / коваріація), correlation (correlación / кореляція),
covariance matrix (matriz de covarianzas / коваріаційна матриця), Cholesky factor (factor de Cholesky /
множник Холецького).

## Methodology copy

In `Text/MethodologyText` with overrides in `MethodologyTextEs` and `MethodologyTextUk` (rule 9),
the ids built from `Lab13.Id` and `Lab13.PointStreamName` as `StreamsLab12`; the decimal point stays a
point in every language (product-owner, at review):

- `StreamsLab13`
  - en: "In Joint distributions, covariance and correlation, point i, numbered from 0, draws from the
    stream (\"lab13\", \"point\", i): five standard normals Z₁, Z₂, G₁, G₂, G₃ and one uniform M, in that
    order, whatever the family, so changing the family or ρ moves the same points."
  - es: "En «Distribuciones conjuntas, covarianza y correlación», el punto i, numerado desde 0, extrae
    del flujo (\"lab13\", \"point\", i) cinco números normales estándar Z₁, Z₂, G₁, G₂, G₃ y un número
    uniforme M, en ese orden, sea cual sea la familia, de modo que cambiar la familia o ρ mueve los
    mismos puntos."
  - uk: "У лабораторії «Спільні розподіли, коваріація і кореляція» точка i, пронумерована від 0, бере з
    потоку (\"lab13\", \"point\", i) п’ять стандартних нормальних чисел Z₁, Z₂, G₁, G₂, G₃ і одне
    рівномірне число M, саме в такому порядку, хоч би яке було сімейство, тож зміна сімейства або ρ
    переміщує ті самі точки."
- `JointFamilies`
  - en: "The normal pair is (Z₁, ρZ₁ + √(1 − ρ²)Z₂). The Student t pair divides it by √W with W = G₁² +
    G₂² + G₃². The mixture takes (Z₁, Z₂) and, with probability 5 %, shifts it along the diagonal (the
    rising one for positive ρ, the falling one for negative ρ) by a distance chosen so the correlation is
    ρ, then rescales to means 0 and variances 1; at ρ = 0 the distance is 0 and the mixture is the
    independent pair (Z₁, Z₂). The parabola pair is (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Each is then scaled by
    σₓ and σᵧ. Sample moments use the divisor n − 1."
  - es: "El par normal es (Z₁, ρZ₁ + √(1 − ρ²)Z₂). El par t de Student lo divide entre √W, con W = G₁² +
    G₂² + G₃². La mezcla toma (Z₁, Z₂) y, con probabilidad 5 %, lo desplaza a lo largo de la diagonal (la
    ascendente para ρ positivo, la descendente para ρ negativo) una distancia elegida para que la
    correlación sea ρ, y después lo reescala a medias 0 y varianzas 1; con ρ = 0 la distancia es 0 y la
    mezcla es el par independiente (Z₁, Z₂). El par de la parábola es (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25).
    Después cada par se escala por σₓ y σᵧ. Los momentos muestrales usan el divisor n − 1."
  - uk: "Нормальна пара - це (Z₁, ρZ₁ + √(1 − ρ²)Z₂). Пара t Стьюдента ділить її на √W, де W = G₁² + G₂²
    + G₃². Суміш бере (Z₁, Z₂) і з імовірністю 5 % зсуває її вздовж діагоналі (висхідної для додатного ρ,
    спадної для від’ємного ρ) на відстань, вибрану так, щоб кореляція дорівнювала ρ, а потім
    перемасштабовує до середніх 0 і дисперсій 1; при ρ = 0 відстань дорівнює 0 і суміш - це незалежна
    пара (Z₁, Z₂). Пара параболи - це (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Потім кожну пару масштабують
    множниками σₓ і σᵧ. Вибіркові моменти обчислюють із дільником n − 1."

Glossary additions (*Probability and statistics*): family of distributions (familia / сімейство; not
LAB05's family of tests, сім’я), mixture (mezcla / суміш), sample moments (momentos muestrales /
вибіркові моменти), divisor (divisor / дільник), rising / falling diagonal (diagonal ascendente /
descendente; висхідна / спадна діагональ), parabola (parábola / парабола).
