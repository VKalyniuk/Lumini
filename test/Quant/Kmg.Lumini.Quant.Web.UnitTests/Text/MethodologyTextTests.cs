using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Text;

// The Methodology page describes one engine version (spec Q-007): its copy names the version the
// engine actually runs, so a version bump cannot leave the page describing the old one.
public class MethodologyTextTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    [Fact]
    public void EngineVersionSentence_NamesEngineVersionCurrent()
    {
        En.Methodology.EngineVersionSentence.ShouldBe(
            "The method is fixed for each version of the simulation engine; this page describes engine version "
            + EngineVersion.Current + ".");
        En.Methodology.Lead.ShouldEndWith(En.Methodology.EngineVersionSentence);
        En.Methodology.EngineVersionText.ShouldContain("The current version is " + EngineVersion.Current + ".");
    }

    // Spec Q-017, Methodology copy (a)-(f), DEC-93: verbatim, in their places.
    [Fact]
    public void Lab04_StreamsAndMethods_AreVerbatim()
    {
        En.Methodology.StreamsLab04.ShouldBe(
            "In Estimation and confidence intervals each replicate is one stream, with a generator of its own: replicate "
            + "r, numbered from 0, draws its observations from the stream (\"lab04\", \"obs\", r), and its observation "
            + "j, also numbered from 0, is the (j + 1)th uniform of that stream. Growing the sample size n continues "
            + "every replicate's stream, and adding replicates adds new streams at the end.");
        En.Methodology.ConfidenceIntervals.ShouldBe(
            "Estimation and confidence intervals computes every replicate in standard form. Its observations are "
            + "μ + σ·e with e = Φ⁻¹(U). With m the mean and s₀ the sample standard deviation of a replicate's n "
            + "standardised values e, the half-width is h₀ = q·s₀/√n and the interval runs from μ + σ·(m − h₀) to "
            + "μ + σ·(m + h₀) - exactly x̄ ± q·s/√n. The interval covers μ when |m| ≤ h₀, edges included. That test "
            + "reads neither μ nor σ, so changing them moves and stretches every interval without changing which ones "
            + "cover μ: the procedure is pivotal. Only the quantile q depends on the confidence and the method.");
        En.Methodology.StudentTQuantile.ShouldBe(
            "Quant computes Student's t distribution itself. Its cumulative distribution function comes from the "
            + "regularised incomplete beta function, evaluated by its continued fraction (Abramowitz and Stegun 26.5.8) "
            + "with the modified Lentz method. The smaller of the two tails is computed directly, never as 1 minus the "
            + "other, so far tails keep their precision. The quantile q = t₁₋α/₂, n−1 is found by Newton's method in "
            + "ln t, kept inside a bracket that always contains the answer and falling back to bisection whenever a step "
            + "would leave it. For 1 and 2 degrees of freedom Quant uses the exact formulas instead.");
        En.Methodology.C4.ShouldBe(
            "The expected width uses c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n − 1)/2), the expected sample standard deviation "
            + "divided by σ. Quant computes the ratio of gamma functions by its recurrence, starting from "
            + "Γ(1)/Γ(½) = 1/√π and building each step from the one before, so no gamma function is evaluated and "
            + "nothing overflows.");

        // (e) after the closed-form item; (f) after Wichura.
        En.Methodology.Accuracy[1].ShouldStartWith("Formulas with a closed form");
        En.Methodology.Accuracy[2].ShouldBe(
            "The Student t quantile has no closed form; it agrees with high-precision reference values to a relative "
            + "error of 10⁻¹⁰ or better.");
        En.Methodology.References[2].ShouldStartWith("M. J. Wichura,");
        En.Methodology.References[4].ShouldBe(
            "M. Abramowitz, I. A. Stegun (eds.), \"Handbook of Mathematical Functions\", National Bureau of Standards, "
            + "1964, formula 26.5.8.");
        En.Methodology.References[5].ShouldBe(
            "W. H. Press, S. A. Teukolsky, W. T. Vetterling, B. P. Flannery, \"Numerical Recipes\", 3rd edition, "
            + "Cambridge University Press, 2007, sections 5.2 and 9.4.");
    }

    // Spec Q-020, Methodology copy (a)-(f), DEC-123: verbatim, in their places.
    [Fact]
    public void Lab05_AllSixParagraphs_AreVerbatim()
    {
        // (a)
        En.Methodology.StreamsLab05.ShouldBe(
            "In Hypothesis tests each replicate is one stream, with a generator of its own: replicate r, numbered from "
            + "0, draws its observations from the stream (\"lab05\", \"obs\", r), and its observation j, also numbered "
            + "from 0, is the (j + 1)th uniform of that stream. Growing the sample size n continues every replicate's "
            + "stream, and adding replicates adds new streams at the end.");

        // (b)
        En.Methodology.HypothesisTests.ShouldBe(
            "Hypothesis tests computes every test in standard form. A replicate's n standardised values are "
            + "e = Φ⁻¹(U); with ē their mean, W = √n·ē depends on the draws alone, and the test statistic is Z = W + Δ "
            + "with Δ = √n·(μ − μ₀)/σ - exactly √n·(x̄ − μ₀)/σ. So changing μ, μ₀ or σ moves every Z by the same Δ and "
            + "draws nothing. The histogram is built over W, in 40 bins of width 0.2 from −4 to 4; on the chart the bins "
            + "move with Δ while their counts stay. A test rejects H₀ when |Z| > z₁₋α/₂, strictly, so a statistic "
            + "exactly on the critical value does not reject. The decision is made from Z, and the p-value 2·Φ(−|Z|) "
            + "is reported beside it; the two can disagree only within rounding distance of the critical value, and "
            + "there the decision counts.");

        // (c)
        En.Methodology.Families.ShouldBe(
            "Families are consecutive blocks of tests. With family size m, the first family holds the first m tests, "
            + "the second the next m, and so on, so after r tests there are ⌊r/m⌋ complete families. The tests after "
            + "the last complete family form an incomplete one, which is left out of the family share until it is "
            + "complete. Changing m regroups the same tests and draws nothing.");

        // (d)
        En.Methodology.NormalCdf.ShouldBe(
            "Quant computes the normal cumulative distribution function Φ itself, by W. J. Cody's rational Chebyshev "
            + "approximations (1969): one rational function for |x| up to about 0.66, a second up to √32, and an "
            + "asymptotic form beyond, with exp(−x²/2) split into two factors so its rounding stays small. The smaller "
            + "tail Φ(−|x|) is computed directly, never as 1 minus the other, so tiny p-values keep their precision; "
            + "Φ(x) for x > 0 is 1 minus that tail. Beyond |x| of about 38.5 the tail is smaller than the smallest "
            + "positive 64-bit number, and Quant returns 0.");

        // (e) after the Student t item.
        En.Methodology.Accuracy[2].ShouldStartWith("The Student t quantile has no closed form");
        En.Methodology.Accuracy[3].ShouldBe(
            "The normal cumulative distribution function Φ has no closed form either; its smaller tail agrees with "
            + "high-precision reference values to a relative error of 10⁻¹³ or better down to about 10⁻³⁰⁰. Readouts "
            + "show a p-value below 10⁻⁹⁹ as \"< 1e−99\".");
        En.Methodology.Accuracy[4].ShouldBe("Readouts show 4 significant digits.");

        // (f) after Wichura; Normal.cs's source comment names neither title nor issue, so "(107)" is dropped.
        En.Methodology.References[2].ShouldStartWith("M. J. Wichura,");
        En.Methodology.References[3].ShouldBe(
            "W. J. Cody, \"Rational Chebyshev approximations for the error function\", Mathematics of Computation 23, "
            + "1969.");
    }

    // Spec Q-022, Methodology copy (a)-(b), DEC-148: verbatim.
    [Fact]
    public void Lab06_StreamsAndRandomWalks_AreVerbatim()
    {
        // (a)
        En.Methodology.StreamsLab06.ShouldBe(
            "In Random walks each walk is one stream, with a generator of its own: walk j, numbered from 0, draws its "
            + "steps from the stream (\"lab06\", \"steps\", j), so walk 0 is path 1 on the chart, and its step i, "
            + "numbered from 1, uses the ith uniform of that stream. More steps continue every walk's stream, and more "
            + "walks add new streams at the end.");

        // (b)
        En.Methodology.RandomWalks.ShouldBe(
            "A step goes up exactly when its uniform U is below p, strictly, and down otherwise, so p = 0 gives only "
            + "down-steps and p = 1 only up-steps, and raising p only ever turns down-steps into up-steps. Changing p "
            + "replays every walk from the same uniforms. The readouts are computed from whole numbers - the positions, "
            + "their sums and the count above 0 - with one division at the end, so they are exact. The position "
            + "distribution is shown over the binomial distribution's central range, from its 0.05 % to its 99.95 % "
            + "quantile, with the walks outside counted below and above. The share of time above 0 counts the steps "
            + "that end strictly above 0, in 20 equal bins; a share on a bin edge goes to the upper bin. The theory "
            + "P(Sₖ > 0) adds the binomial probabilities of the positions above 0, the smaller ones first, so a very "
            + "small probability keeps its accuracy. The arcsine curve is the closed form 1/(π√(x(1 − x))), and a "
            + "share of exactly 1 goes to the last bin.");
    }

    // Spec Q-029, Methodology copy, DEC-225: verbatim.
    [Fact]
    public void Lab08_StreamsAndBrownianMotion_AreVerbatim()
    {
        En.Methodology.StreamsLab08.ShouldBe(
            "In Bachelier and Brownian motion each path is one stream: path j, numbered from 0, draws its shocks from the "
            + "stream (\"lab08\", \"z\", j), so path 0 is path 1 on the chart, and its step i, numbered from 1, uses the "
            + "ith normal of that stream. More steps continue every path's stream, and more paths add new streams at the "
            + "end.");

        En.Methodology.BrownianMotion.ShouldBe(
            "Each shock is a standard normal Z = Φ⁻¹(U). A path keeps the running sum of its shocks, and the Brownian "
            + "motion is that sum times √(T/K), so changing the horizon T rescales the same sums and changing the number "
            + "of steps K lays the same shocks on a new time grid. The price is S₀ + νt + σWₜ, and its GBM twin "
            + "S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)Wₜ). The mean and variance of W at each step are running statistics "
            + "over all paths in path order (Welford). The price histogram covers the band of 99.8 % around the mean over "
            + "the whole horizon, in 40 equal bins; the shocks are counted in 40 bins of 0.2 from −4 to 4. P(Sₜ < 0) is "
            + "Φ of a closed form.");
    }

    // Spec Q-031, Methodology copy: verbatim, the stream names from Lab09.
    [Fact]
    public void Lab09_StreamsAndRegression_AreVerbatim()
    {
        En.Methodology.StreamsLab09.ShouldBe(
            "In Sharpe and the CAPM the market draws its shocks from the stream (\"lab09\", \"market\", 0) and asset a "
            + "from (\"lab09\", \"asset\", a): asset 0 is the studied asset and assets 1 to 5 are the Security Market "
            + "Line's, with betas 0.5, 0.8, 1, 1.5 and 2. Month t, numbered from 1, uses the tth normal of each stream, "
            + "so more months continue every stream.");

        En.Methodology.Regression.ShouldBe(
            "Each month's returns are x = mₓ + sₓ·Zₓ and y = α + β·x + s_ε·Z, with Zₓ and Z standard normals. The "
            + "estimates are ordinary least squares over the months so far, kept as running sums of the shocks "
            + "(Welford's update for means and co-moments), so changing a model value transforms the same sums. "
            + "Standard errors use s_e² = SSR/(n − 2); the p-value of α̂ is two-sided from Student's t with n − 2 "
            + "degrees of freedom.");
    }

    // Spec Q-035, the copy's *Drafted at the start gate* (product-owner): verbatim, the stream id and
    // name from Lab10.
    [Fact]
    public void Lab10_StreamsAndBlackScholesPricing_AreVerbatim()
    {
        En.Methodology.StreamsLab10.ShouldBe(
            "In Black–Scholes and replication each Monte Carlo path is one stream: path i, numbered from 0, takes its "
            + "standard normal Z as the first normal of the stream (\"lab10\", \"mc\", i), so path 0 is path 1 on the "
            + "chart. No model value enters the draw: changing a model value, the option or the measure transforms the "
            + "same draws, and more paths add new streams at the end.");

        En.Methodology.BlackScholesPricing.ShouldBe(
            "Black–Scholes and replication prices a European option on a stock without dividends by the Black–Scholes "
            + "formula, with Φ computed as below. A Monte Carlo path's price at maturity is S_T = S₀·exp((b − ½σ²)T + "
            + "σ√T·Z), with b = r under Q and b = μ under P, and its discounted payoff is e⁻ʳᵀ·max(S_T − K, 0) for a "
            + "call or e⁻ʳᵀ·max(K − S_T, 0) for a put. The estimate is the mean of the discounted payoffs over the paths "
            + "so far and its standard error is s/√n, with s their sample standard deviation; both are running "
            + "statistics in path order (Welford). At T = 0 the price is the payoff; when σ = 0 and T > 0 it is the "
            + "limit max(S₀ − Ke⁻ʳᵀ, 0) for a call and max(Ke⁻ʳᵀ − S₀, 0) for a put. In both cases the Greeks are not "
            + "defined.");
    }

    // Spec Q-036, the copy's *Drafted at the start gate* (product-owner): verbatim, the stream id and
    // name from Lab10.
    [Fact]
    public void Lab10_StreamsHedgeAndDeltaHedging_AreVerbatim()
    {
        En.Methodology.StreamsLab10Hedge.ShouldBe(
            "In the hedging tab of Black–Scholes and replication each hedged path is one stream: path j, numbered from "
            + "0, draws its shocks from the stream (\"lab10\", \"hedge\", j), so path 0 is path 1 on the charts, and its "
            + "step i, numbered from 1, uses the ith normal of that stream. No model value enters the draw: changing a "
            + "model value, the option, the hedge volatility or the cost transforms the same draws, and all four "
            + "rebalancing frequencies hedge the same paths. A longer maturity continues every path's stream, and more "
            + "paths add new streams at the end.");

        En.Methodology.DeltaHedging.ShouldBe(
            "Black–Scholes and replication hedges a sold option along M price paths under P, each on n = max(1, "
            + "round(252T)) trading days with Δt = T/n and S_i = S_(i−1)·exp((μ − ½σ²)Δt + σ√Δt·Z_i). The hedger knows "
            + "only its own model: the premium V₀, every delta Δ and the model value C_i are Black–Scholes values at the "
            + "hedge volatility σₕ and the remaining time (n − i)T/n, and at step n the model value is the payoff. The "
            + "hedger receives V₀, buys Δ₀ shares and keeps the cash B₀ = V₀ − Δ₀S₀ − κ|Δ₀|S₀, so the first purchase "
            + "pays the proportional cost κ. At each step the cash grows to B·e^{rΔt} and the price moves; on a "
            + "rebalancing date, every 1, 5, 21 or 63 trading days from step 0 and before step n, the hedge trades to "
            + "the new delta and pays for the trade from its cash: B changes by −(Δ_new − Δ_old)·S − κ·|Δ_new − "
            + "Δ_old|·S. Nothing is traded or paid at T. The hedge's value is Π_i = Δ·S_i + B_i and its error is e_i = "
            + "Π_i − C_i, against the model value before T and against the payoff at T; e₀ = −κ|Δ₀|S₀. At each step the "
            + "mean and the sample standard deviation of e over the M paths are computed in path order (Welford) and the "
            + "mean's standard error is the standard deviation over √M; the standard deviation and the standard error "
            + "need at least 2 paths. The reference spread at maturity is Kamal and Derman's approximation "
            + "e^{rT}·√(π/4)·σ·vega/√R, with vega the Black–Scholes vega per unit of σ at the true σ and R = ⌈n/d⌉ the "
            + "number of rebalancing dates, d trading days apart; it is meant for an option near the money hedged at σₕ = "
            + "σ without costs. When σ√T or σₕ√Δt is 0 the tab is disabled.");
    }

    // Spec Q-038, Methodology copy: verbatim, the stream id and name from Lab11.
    [Fact]
    public void Lab11_StreamsAndLocalVolatility_AreVerbatim()
    {
        En.Methodology.StreamsLab11.ShouldBe(
            "In Dupire and local volatility the only randomness is the quote noise: quote m, q draws one normal from "
            + "the stream (\"lab11\", \"noise\", m · 51 + q). Without noise nothing depends on the seed.");

        En.Methodology.LocalVolatility.ShouldBe(
            "Call prices come from the forward equation ∂C/∂T = ½σ²K²∂²C/∂K², with σ the local volatility, on 201 "
            + "strikes and 100 maturity steps: four implicit half steps first, to smooth the kink of the payoff "
            + "(Rannacher's start), then Crank–Nicolson steps, each solving a tridiagonal system. Implied volatility "
            + "inverts the Black–Scholes price by Newton's method, kept inside a bracket that always contains the "
            + "answer and falling back to bisection whenever a step would leave it, to 1e-12 in volatility. Dupire's "
            + "formula uses central differences on the "
            + "quote grid; a cell is invalid, by the first rule that applies, on the edge of the grid, when ∂²C/∂K² is "
            + "below 1e-6, when the price falls with maturity, or when the result is not a finite, non-negative number. "
            + "Repricing solves the forward equation again with the recovered volatility, each invalid cell taking the "
            + "nearest valid value, interpolated bilinearly between quotes.");
    }

    // Spec Q-040, Methodology copy: verbatim, the stream id and name from Lab12.
    [Fact]
    public void Lab12_StreamsAndFourierPricing_AreVerbatim()
    {
        En.Methodology.StreamsLab12.ShouldBe(
            "In Carr–Madan and FFT pricing only Monte Carlo is random: path i, numbered from 0, draws one normal from "
            + "the stream (\"lab12\", \"z\", i). The FFT and the formula do not use the seed. More paths add new streams "
            + "at the end.");

        En.Methodology.FourierPricing.ShouldBe(
            "The FFT prices calls on N log strikes k_u = ln S₀ − Nλ/2 + λu from the transform ψ of the call price damped "
            + "by e^{ak}, at the frequencies v_j = jη, with λ = 2π/(Nη). The integral is a Simpson or trapezoid sum, "
            + "computed by one radix-2 FFT in double precision; prices between grid strikes are interpolated in k, "
            + "linearly or by the cubic through the four nearest grid strikes. Errors are measured against the "
            + "Black–Scholes formula over the accuracy window 0.7–1.4 × S₀. Monte Carlo prices the seven strikes "
            + "S₀·2^{(s−3)/3}, s = 0…6, from the same paths, S_T = S₀ exp((r − ½σ²)T + σ√T Z), with the standard error "
            + "of the mean.");
    }

    // Spec Q-064, Methodology copy (rule 9): verbatim in every language, the stream id and name from
    // Lab13; the recipe cannot add them, so the overrides ship with the English.
    [Fact]
    public void Lab13_StreamsAndFamilies_AreVerbatimInEveryLanguage()
    {
        var es = QuantText.For(QuantLanguage.Es).Methodology;
        var uk = QuantText.For(QuantLanguage.Uk).Methodology;

        En.Methodology.StreamsLab13.ShouldBe(
            "In Joint distributions, covariance and correlation, point i, numbered from 0, draws from the stream "
            + "(\"lab13\", \"point\", i): five standard normals Z₁, Z₂, G₁, G₂, G₃ and one uniform M, in that order, "
            + "whatever the family, so changing the family or ρ moves the same points.");
        es.StreamsLab13.ShouldBe(
            "En «Distribuciones conjuntas, covarianza y correlación», el punto i, numerado desde 0, extrae del flujo "
            + "(\"lab13\", \"point\", i) cinco números normales estándar Z₁, Z₂, G₁, G₂, G₃ y un número uniforme M, en "
            + "ese orden, sea cual sea la familia, de modo que cambiar la familia o ρ mueve los mismos puntos.");
        uk.StreamsLab13.ShouldBe(
            "У лабораторії «Спільні розподіли, коваріація і кореляція» точка i, пронумерована від 0, бере з потоку "
            + "(\"lab13\", \"point\", i) п’ять стандартних нормальних чисел Z₁, Z₂, G₁, G₂, G₃ і одне рівномірне "
            + "число M, саме в такому порядку, хоч би яке було сімейство, тож зміна сімейства або ρ переміщує ті самі "
            + "точки.");

        En.Methodology.JointFamilies.ShouldBe(
            "The normal pair is (Z₁, ρZ₁ + √(1 − ρ²)Z₂). The Student t pair divides it by √W with W = G₁² + G₂² + G₃². "
            + "The mixture takes (Z₁, Z₂) and, with probability 5 %, shifts it along the diagonal (the rising one for "
            + "positive ρ, the falling one for negative ρ) by a distance chosen so the correlation is ρ, then rescales "
            + "to means 0 and variances 1; at ρ = 0 the distance is 0 and the mixture is the independent pair (Z₁, Z₂). "
            + "The parabola pair is (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Each is then scaled by σₓ and σᵧ. Sample moments "
            + "use the divisor n − 1.");
        es.JointFamilies.ShouldBe(
            "El par normal es (Z₁, ρZ₁ + √(1 − ρ²)Z₂). El par t de Student lo divide entre √W, con W = G₁² + G₂² + "
            + "G₃². La mezcla toma (Z₁, Z₂) y, con probabilidad 5 %, lo desplaza a lo largo de la diagonal (la "
            + "ascendente para ρ positivo, la descendente para ρ negativo) una distancia elegida para que la "
            + "correlación sea ρ, y después lo reescala a medias 0 y varianzas 1; con ρ = 0 la distancia es 0 y la "
            + "mezcla es el par independiente (Z₁, Z₂). El par de la parábola es (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). "
            + "Después cada par se escala por σₓ y σᵧ. Los momentos muestrales usan el divisor n − 1.");
        uk.JointFamilies.ShouldBe(
            "Нормальна пара - це (Z₁, ρZ₁ + √(1 − ρ²)Z₂). Пара t Стьюдента ділить її на √W, де W = G₁² + G₂² + G₃². "
            + "Суміш бере (Z₁, Z₂) і з імовірністю 5 % зсуває її вздовж діагоналі (висхідної для додатного ρ, спадної "
            + "для від’ємного ρ) на відстань, вибрану так, щоб кореляція дорівнювала ρ, а потім перемасштабовує до "
            + "середніх 0 і дисперсій 1; при ρ = 0 відстань дорівнює 0 і суміш - це незалежна пара (Z₁, Z₂). Пара "
            + "параболи - це (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Потім кожну пару масштабують множниками σₓ і σᵧ. "
            + "Вибіркові моменти обчислюють із дільником n − 1.");

        // The decimal point stays a point in every language (product-owner, at review).
        foreach (var text in new[] { En.Methodology, es, uk })
        {
            text.JointFamilies.ShouldContain("0.5Z₂)/√2.25");
        }
    }

    // Spec Q-069, *Methodology* and *Catalogue title and Methodology in es/uk* (DEC-561): the body
    // only, verbatim in every language; the recipe cannot add it, so the overrides ship with the
    // English.
    [Fact]
    public void Lab15_StochasticVolatility_IsVerbatim()
    {
        En.Methodology.StochasticVolatility.ShouldBe(
            "LAB15 prices European calls in the Heston model from the characteristic function of the log price, "
            + "written in the form of Albrecher and others (2007) that stays continuous for every maturity, and one "
            + "integral in Lewis's form, computed by Gauss–Legendre quadrature after mapping the infinite range to a "
            + "finite one. Implied volatilities come from the out-of-the-money option - the put, by put–call parity, "
            + "below the forward - through the same Black–Scholes inversion LAB11 uses; a price below 10⁻⁹ of the spot "
            + "gives none. The prices do not depend on the seed.");
        QuantText.For(QuantLanguage.Es).Methodology.StochasticVolatility.ShouldBe(
            "LAB15 valora opciones call europeas en el modelo de Heston a partir de la función característica del "
            + "logaritmo del precio, escrita en la forma de Albrecher y otros (2007), que se mantiene continua para "
            + "cualquier vencimiento, y de una sola integral en la forma de Lewis, calculada por cuadratura de "
            + "Gauss–Legendre tras transformar el intervalo infinito en uno finito. Las volatilidades implícitas salen "
            + "de la opción fuera del dinero - por debajo del precio forward, la put, por la paridad put–call - mediante "
            + "la misma inversión de Black–Scholes que usa LAB11; un precio inferior a 10⁻⁹ veces el precio spot no da "
            + "ninguna. Los precios no dependen de la semilla.");
        QuantText.For(QuantLanguage.Uk).Methodology.StochasticVolatility.ShouldBe(
            "LAB15 обчислює ціни європейських опціонів кол у моделі Гестона (Heston) за характеристичною функцією "
            + "логарифма ціни, записаною у формі Альбрехера (Albrecher) та інших (2007), яка лишається неперервною для "
            + "будь-якого строку, і одним інтегралом у формі Льюїса (Lewis), обчисленим квадратурою Гаусса–Лежандра "
            + "(Gauss–Legendre) після відображення нескінченного проміжку на скінченний. Імпліцитні волатильності "
            + "отримують з опціону поза грошима - нижче форвардної ціни це пут, за паритетом пут–кол, - тим самим "
            + "оберненням формули Блека–Шоулза, що й у LAB11; ціна, менша за 10⁻⁹ спот-ціни, волатильності не дає. "
            + "Ціни не залежать від зерна.");
    }

    // Spec Q-070, Methodology copy (DEC-586): verbatim in every language, the stream id and name from
    // Lab15; the recipe cannot add it, so the overrides ship with the English.
    [Fact]
    public void Lab15_Streams_IsVerbatim()
    {
        En.Methodology.StreamsLab15.ShouldBe(
            "In Heston and stochastic volatility only the simulated paths are random: path i, numbered from 0, draws "
            + "from the stream (\"lab15\", \"paths\", i) two standard normals per time step, in order: one for the "
            + "price, and one that the correlation ρ mixes with it for the variance. No model value enters a draw, so "
            + "changing one transforms the same draws, and more paths add new streams at the end. The variance follows "
            + "a full-truncation Euler scheme: only its positive part enters the next step, so the simulated variance "
            + "can dip below 0 but never feeds a negative value back, and the chart draws that positive part. A path "
            + "counts as reaching 0 when its variance is at or below 0 at one of the time steps. The exact process "
            + "never reaches 0 while the Feller condition 2κθ ≥ ξ² holds, but a finite step can overshoot below 0, so "
            + "a small share of paths reach 0 even then; that share falls towards 0 as the steps per year grow, and "
            + "with fewer steps more paths overshoot. More steps per year also shrink the scheme's bias; more paths "
            + "shrink the statistical error. The semi-closed-form prices and the smile do not use the seed.");
        QuantText.For(QuantLanguage.Es).Methodology.StreamsLab15.ShouldBe(
            "En «Heston y la volatilidad estocástica» solo las trayectorias simuladas son aleatorias: la trayectoria "
            + "i, numerada desde 0, extrae del flujo (\"lab15\", \"paths\", i) dos números normales estándar por paso "
            + "de tiempo, en este orden: uno para el precio y otro que la correlación ρ mezcla con el primero para la "
            + "varianza. Ningún valor del modelo interviene en la extracción: cambiar uno transforma las mismas "
            + "extracciones, y más trayectorias añaden flujos nuevos al final. La varianza sigue un esquema de Euler "
            + "con truncamiento completo: solo su parte positiva entra en el paso siguiente, de modo que la varianza "
            + "simulada puede bajar de 0 pero nunca arrastra un valor negativo, y el gráfico dibuja esa parte "
            + "positiva. Una trayectoria cuenta como que alcanzó 0 cuando su varianza es menor o igual que 0 en alguno "
            + "de los pasos de tiempo. El proceso exacto no alcanza 0 mientras se cumple la condición de Feller "
            + "2κθ ≥ ξ², pero un paso finito puede saltar por debajo de 0, así que una pequeña proporción de "
            + "trayectorias alcanza 0 incluso entonces; esa proporción tiende a 0 a medida que aumentan los pasos por "
            + "año, y con menos pasos más trayectorias saltan. Más pasos por año también reducen el sesgo del "
            + "esquema; más trayectorias reducen el error estadístico. Los precios en forma semicerrada y la sonrisa "
            + "no usan la semilla.");
        QuantText.For(QuantLanguage.Uk).Methodology.StreamsLab15.ShouldBe(
            "У лабораторії «Гестон і стохастична волатильність» випадкові лише змодельовані траєкторії: траєкторія "
            + "i, пронумерована від 0, бере з потоку (\"lab15\", \"paths\", i) два стандартні нормальні числа на "
            + "кожен крок у часі, у такому порядку: одне для ціни, а друге кореляція ρ змішує з першим для дисперсії. "
            + "Жодне значення моделі не входить у генерування: його зміна перетворює ті самі випадкові значення, а "
            + "більше траєкторій додають нові потоки в кінці. Дисперсія йде за схемою Ейлера з повним усіченням: у "
            + "наступний крок входить лише її додатна частина, тож змодельована дисперсія може опуститися нижче 0, "
            + "але ніколи не передає від’ємне значення далі, а графік показує саме додатну частину. Траєкторія "
            + "вважається такою, що досягла 0, коли її дисперсія на якомусь із кроків не перевищує 0. Точний процес "
            + "не досягає 0, поки виконується умова Феллера 2κθ ≥ ξ², але скінченний крок може перескочити нижче 0, "
            + "тож невелика частка траєкторій досягає 0 і тоді; ця частка прямує до 0, коли кроків на рік більшає, а "
            + "з меншою кількістю кроків перескакує більше траєкторій. Більше кроків на рік також зменшують зміщення "
            + "схеми; більше траєкторій зменшують статистичну похибку. Ціни в напівзамкненому вигляді та усмішка не "
            + "використовують зерно.");
    }

    // Spec Q-024, Methodology copy (a)-(b), DEC-170: verbatim.
    [Fact]
    public void Lab07_BothParagraphs_AreVerbatim()
    {
        // (a)
        En.Methodology.StreamsLab07.ShouldBe(
            "In Monte Carlo the main run is replicate 1: its point i, numbered from 0, takes the first two uniforms of "
            + "the stream (\"lab07\", \"points\", i) as U₁ and U₂. Each further replicate r, from 2, has a generator of "
            + "its own on the stream (\"lab07\", \"reps\", r − 1), and its point i is that generator's (2i + 1)th and "
            + "(2i + 2)th uniforms. Growing N adds points at the end of every replicate; adding replicates adds new "
            + "streams.");

        // (b)
        En.Methodology.MonteCarlo.ShouldBe(
            "Monte Carlo computes both estimators from the same points in one pass. A point is inside the quarter "
            + "circle when U₁·U₁ + U₂·U₂ ≤ 1, computed as two products and a sum each rounded to 64 bits, never fused, "
            + "so every device counts the same hits. The mean value is the average of 4·√(1 − U₁²). Square roots, sums "
            + "and quotients are correctly rounded, so every estimate is identical on every device. The square's "
            + "density counts the points after the first 20 000 in a 100 × 100 grid; it is drawn only and never "
            + "enters a statistic.");
    }
}
