using System.Net;
using System.Text.RegularExpressions;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The Methodology and About pages (spec Q-007): static SSR text pages, everything in the
// server's HTML.
public partial class QuantBffHostTests
{
    // The English text, which every page renders while English is the only language offered.
    private static readonly QuantText English = QuantText.For(QuantLanguage.En);

    private const string MathMLBlock = """<math xmlns="http://www.w3.org/1998/Math/MathML" display="block">""";

    private async Task<string> GetPage(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path, Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadAsStringAsync(Cancellation);
    }

    // The text of every h2 on the page, decoded.
    private static IReadOnlyList<string> H2Texts(string html) =>
        Regex.Matches(html, @"<h2\b[^>]*>(?<text>.*?)</h2>", RegexOptions.Singleline)
            .Select(match => Text(match.Groups["text"].Value).Trim())
            .ToList();

    [Fact]
    public async Task Get_Methodology_RendersSectionsAndMathMLOnTheServer()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        Regex.IsMatch(html, @"<h1\b[^>]*>Methodology</h1>").ShouldBeTrue("the h1 is not in the page");
        text.ShouldContain("Every lab in Quant computes its own random numbers and statistics");
        text.ShouldContain("this page describes engine version 1.");

        // The sections as h2, in order, the references at the foot.
        H2Texts(html).ShouldBe(
        [
            "Where the randomness comes from",
            "One stream per observation",
            "From random bits to numbers",
            "Seeds and links",
            "Engine version",
            "How statistics are computed",
            "How histograms are built",
            "Numerical accuracy",
            "What we do not claim",
            "References",
        ]);

        text.ShouldContain("xoshiro256** (Blackman and Vigna, 2018)");
        text.ShouldContain("always comes from the stream (\"lab01\", \"obs\", 0), and the 1" + Nbsp
            + "237th from (\"lab01\", \"obs\", 1" + Nbsp + "236).");
        text.ShouldContain("Wichura's algorithm AS 241 (1988)");
        text.ShouldContain("for example 3f9a01c2.");
        text.ShouldContain("The current version is 1.");
        text.ShouldContain("Welford's method (1962)");
        text.ShouldContain("P. L'Ecuyer, R. Simard, \"TestU01");

        // The formulas are MathML in the server's HTML: the uniform, four transforms, the mean
        // and variance, and the two y-axes.
        Regex.Matches(html, Regex.Escape(MathMLBlock)).Count.ShouldBe(9);
        html.ShouldContain("<msup><mn>2</mn><mn>52</mn></msup>");
        html.ShouldContain("<mi mathvariant=\"normal\">Φ</mi>");
        html.ShouldContain("<mtext>bin width</mtext>");
        html.IndexOf("<math", StringComparison.Ordinal)
            .ShouldBeLessThan(html.IndexOf("References</h2>", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Get_Methodology_HasCauchyTransformAffineRunningMeanAndLab02Streams()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // DEC-34: a spec that adds a method updates Methodology. Transforms gains Cauchy.
        Regex.IsMatch(html, @"<dt\b[^>]*>Cauchy</dt>").ShouldBeTrue("the transforms do not list Cauchy");
        text.ShouldContain("X = x₀ + γ·tan(π(U − ½))");

        // Statistics gains the affine running mean: standardised values, mapped by the parameters.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        statistics.ShouldContain("Running means in Law of large numbers are affine.");
        statistics.ShouldContain("r ← r + (x − r)/k");
        statistics.ShouldContain("μ + σ·r, a + (b − a)·r, r/λ and x₀ + γ·r");
        statistics.ShouldContain("For the Binomial and Poisson distributions the values are the observations themselves.");

        // Streams gains LAB02's layout: one stream per sequence, observation i its (i + 1)th uniform.
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("draws from the stream (\"lab02\", \"obs\", j)");
        streams.ShouldContain("its observation i, also numbered from 0, is the (i + 1)th uniform of that stream.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab03Streams()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB03's layout (rule 10): one stream, one generator, per replicate.
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Central limit theorem each replicate is one stream, with a generator of its own");
        streams.ShouldContain("draws its observations from the stream (\"lab03\", \"obs\", r)");
        streams.ShouldContain("its observation j, also numbered from 0, is the (j + 1)th uniform of that stream.");

        // Statistics gains the standardised mean Z and the bias-adjusted G1 and G2.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        statistics.ShouldContain("Z = √n·(x̄ − μ)/σ");
        statistics.ShouldContain("Z = (S − nμ)/(σ·√n)");
        statistics.ShouldContain("bias-adjusted sample estimators G1 and G2 (Joanes and Gill, 1998)");
        statistics.ShouldContain("G1 = √(k(k − 1))/(k − 2) · m3/m2^(3/2)");
        statistics.ShouldContain("G2 = (k − 1)/((k − 2)(k − 3)) · ((k + 1)(m4/m2² − 3) + 6)");
        text.ShouldContain("D. N. Joanes, C. A. Gill, \"Comparing measures of sample skewness and kurtosis\"");
    }

    [Fact]
    public async Task Get_Methodology_HasLab04StreamsAndStudentT()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB04's layout after LAB03's (rule 10, DEC-93).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Estimation and confidence intervals each replicate is one stream, with a generator of its own");
        streams.ShouldContain("draws its observations from the stream (\"lab04\", \"obs\", r)");
        streams.IndexOf("In Estimation and confidence intervals", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Central limit theorem", StringComparison.Ordinal));

        // Statistics gains the three method paragraphs after skewness and kurtosis.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var skewness = statistics.IndexOf("bias-adjusted sample estimators G1 and G2", StringComparison.Ordinal);
        var intervals = statistics.IndexOf("Estimation and confidence intervals computes every replicate in standard form.", StringComparison.Ordinal);
        var studentT = statistics.IndexOf("Quant computes Student's t distribution itself.", StringComparison.Ordinal);
        var c4 = statistics.IndexOf("The expected width uses c₄(n)", StringComparison.Ordinal);
        skewness.ShouldBeGreaterThanOrEqualTo(0);
        intervals.ShouldBeGreaterThan(skewness);
        studentT.ShouldBeGreaterThan(intervals);
        c4.ShouldBeGreaterThan(studentT);
        statistics.ShouldContain("the procedure is pivotal");
        statistics.ShouldContain("(Abramowitz and Stegun 26.5.8) with the modified Lentz method");

        // Accuracy and References.
        text.ShouldContain("The Student t quantile has no closed form; it agrees with high-precision reference values");
        text.ShouldContain("M. Abramowitz, I. A. Stegun (eds.), \"Handbook of Mathematical Functions\"");
        text.ShouldContain("W. H. Press, S. A. Teukolsky, W. T. Vetterling, B. P. Flannery, \"Numerical Recipes\"");
    }

    [Fact]
    public async Task Get_Methodology_HasLab05StreamsAndNormalCdf()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB05's layout after LAB04's (rule 10, DEC-123 (a)).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Hypothesis tests each replicate is one stream, with a generator of its own");
        streams.ShouldContain("draws its observations from the stream (\"lab05\", \"obs\", r)");
        streams.IndexOf("In Hypothesis tests", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Estimation and confidence intervals", StringComparison.Ordinal));

        // Statistics gains the three paragraphs after c4, in order ((b)-(d)).
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var c4 = statistics.IndexOf("The expected width uses c₄(n)", StringComparison.Ordinal);
        var tests = statistics.IndexOf("Hypothesis tests computes every test in standard form.", StringComparison.Ordinal);
        var families = statistics.IndexOf("Families are consecutive blocks of tests.", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        c4.ShouldBeGreaterThanOrEqualTo(0);
        tests.ShouldBeGreaterThan(c4);
        families.ShouldBeGreaterThan(tests);
        normalCdf.ShouldBeGreaterThan(families);
        statistics.ShouldContain("A test rejects H₀ when |Z| > z₁₋α/₂, strictly");
        statistics.ShouldContain("Beyond |x| of about 38.5 the tail is smaller than the smallest positive 64-bit number");

        // Accuracy, after the Student t item, and References, after Wichura ((e), (f)).
        var studentT = text.IndexOf("The Student t quantile has no closed form", StringComparison.Ordinal);
        var phi = text.IndexOf("The normal cumulative distribution function Φ has no closed form either", StringComparison.Ordinal);
        studentT.ShouldBeGreaterThanOrEqualTo(0);
        phi.ShouldBeGreaterThan(studentT);
        text.ShouldContain("Readouts show a p-value below 10⁻⁹⁹ as \"< 1e−99\".");
        var wichura = text.IndexOf("M. J. Wichura, \"Algorithm AS 241", StringComparison.Ordinal);
        var cody = text.IndexOf("W. J. Cody, \"Rational Chebyshev approximations for the error function\"", StringComparison.Ordinal);
        wichura.ShouldBeGreaterThanOrEqualTo(0);
        cody.ShouldBeGreaterThan(wichura);
    }

    [Fact]
    public async Task Get_Methodology_HasLab06StreamsAndRandomWalks()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB06's layout after LAB05's (rule 10, DEC-148 (a)).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Random walks each walk is one stream, with a generator of its own");
        streams.ShouldContain("draws its steps from the stream (\"lab06\", \"steps\", j), so walk 0 is path 1 on the chart");
        streams.IndexOf("In Random walks", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Hypothesis tests", StringComparison.Ordinal));

        // Statistics gains the random-walk paragraph after Families, before the normal cdf ((b)).
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var families = statistics.IndexOf("Families are consecutive blocks of tests.", StringComparison.Ordinal);
        var walks = statistics.IndexOf("A step goes up exactly when its uniform U is below p, strictly", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        families.ShouldBeGreaterThanOrEqualTo(0);
        walks.ShouldBeGreaterThan(families);
        normalCdf.ShouldBeGreaterThan(walks);
        statistics.ShouldContain("The theory P(Sₖ > 0) adds the binomial probabilities of the positions above 0");
        statistics.ShouldContain("The arcsine curve is the closed form 1/(π√(x(1 − x))), and a share of exactly 1 goes to the last bin.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab07StreamsAndHitTest()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB07's layout after LAB06's (rule 10, DEC-170 (a)).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Monte Carlo the main run is replicate 1: its point i, numbered from 0, takes the first two uniforms of the stream (\"lab07\", \"points\", i) as U₁ and U₂.");
        streams.ShouldContain("has a generator of its own on the stream (\"lab07\", \"reps\", r − 1), and its point i is that generator's (2i + 1)th and (2i + 2)th uniforms.");
        streams.IndexOf("In Monte Carlo", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Random walks", StringComparison.Ordinal));

        // Statistics gains the Monte Carlo paragraph after the random-walk one, before the normal cdf ((b)).
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var walks = statistics.IndexOf("A step goes up exactly when its uniform U is below p, strictly", StringComparison.Ordinal);
        var monteCarlo = statistics.IndexOf("Monte Carlo computes both estimators from the same points in one pass.", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        walks.ShouldBeGreaterThanOrEqualTo(0);
        monteCarlo.ShouldBeGreaterThan(walks);
        normalCdf.ShouldBeGreaterThan(monteCarlo);
        statistics.ShouldContain("A point is inside the quarter circle when U₁·U₁ + U₂·U₂ ≤ 1, computed as two products and a sum each rounded to 64 bits, never fused, so every device counts the same hits.");
        statistics.ShouldContain("The square's density counts the points after the first 20 000 in a 100 × 100 grid; it is drawn only and never enters a statistic.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab08StreamsAndBrownianMotion()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB08's layout after LAB07's (DEC-225).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Bachelier and Brownian motion each path is one stream: path j, numbered from 0, draws its shocks from the stream (\"lab08\", \"z\", j), so path 0 is path 1 on the chart, and its step i, numbered from 1, uses the ith normal of that stream.");
        streams.ShouldContain("More steps continue every path's stream, and more paths add new streams at the end.");
        streams.IndexOf("In Bachelier and Brownian motion", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Monte Carlo", StringComparison.Ordinal));

        // Statistics gains the Brownian motion paragraph after the Monte Carlo one, before the normal cdf.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var monteCarlo = statistics.IndexOf("Monte Carlo computes both estimators from the same points in one pass.", StringComparison.Ordinal);
        var brownian = statistics.IndexOf("Each shock is a standard normal Z = Φ⁻¹(U).", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        monteCarlo.ShouldBeGreaterThanOrEqualTo(0);
        brownian.ShouldBeGreaterThan(monteCarlo);
        normalCdf.ShouldBeGreaterThan(brownian);
        statistics.ShouldContain("The price is S₀ + νt + σWₜ, and its GBM twin S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)Wₜ).");
        statistics.ShouldContain("the shocks are counted in 40 bins of 0.2 from −4 to 4. P(Sₜ < 0) is Φ of a closed form.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab09StreamsAndRegression()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB09's layout after LAB08's (spec Q-031, rule 8).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Sharpe and the CAPM the market draws its shocks from the stream (\"lab09\", \"market\", 0) and asset a from (\"lab09\", \"asset\", a): asset 0 is the studied asset and assets 1 to 5 are the Security Market Line's, with betas 0.5, 0.8, 1, 1.5 and 2.");
        streams.ShouldContain("Month t, numbered from 1, uses the tth normal of each stream, so more months continue every stream.");
        streams.IndexOf("In Sharpe and the CAPM", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Bachelier and Brownian motion", StringComparison.Ordinal));

        // Statistics gains the regression paragraph after the Brownian motion one, before the normal cdf.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var brownian = statistics.IndexOf("Each shock is a standard normal Z = Φ⁻¹(U).", StringComparison.Ordinal);
        var regression = statistics.IndexOf("Each month's returns are x = mₓ + sₓ·Zₓ and y = α + β·x + s_ε·Z", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        brownian.ShouldBeGreaterThanOrEqualTo(0);
        regression.ShouldBeGreaterThan(brownian);
        normalCdf.ShouldBeGreaterThan(regression);
        statistics.ShouldContain("Standard errors use s_e² = SSR/(n − 2); the p-value of α̂ is two-sided from Student's t with n − 2 degrees of freedom.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab10StreamsAndBlackScholesPricing()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB10's layout after LAB09's (spec Q-035, rule 7).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Black–Scholes and replication each Monte Carlo path is one stream: path i, numbered from 0, takes its standard normal Z as the first normal of the stream (\"lab10\", \"mc\", i), so path 0 is path 1 on the chart.");
        streams.ShouldContain("No model value enters the draw: changing a model value, the option or the measure transforms the same draws, and more paths add new streams at the end.");
        streams.IndexOf("In Black–Scholes and replication", StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf("In Sharpe and the CAPM", StringComparison.Ordinal));

        // Statistics gains the Black-Scholes paragraph after the regression one, before the normal cdf.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var regression = statistics.IndexOf("Each month's returns are x = mₓ + sₓ·Zₓ and y = α + β·x + s_ε·Z", StringComparison.Ordinal);
        var blackScholes = statistics.IndexOf("Black–Scholes and replication prices a European option on a stock without dividends by the Black–Scholes formula, with Φ computed as below.", StringComparison.Ordinal);
        var normalCdf = statistics.IndexOf("Quant computes the normal cumulative distribution function Φ itself", StringComparison.Ordinal);
        regression.ShouldBeGreaterThanOrEqualTo(0);
        blackScholes.ShouldBeGreaterThan(regression);
        normalCdf.ShouldBeGreaterThan(blackScholes);
        statistics.ShouldContain("A Monte Carlo path's price at maturity is S_T = S₀·exp((b − ½σ²)T + σ√T·Z), with b = r under Q and b = μ under P");
        statistics.ShouldContain("In both cases the Greeks are not defined.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab11StreamsAndLocalVolatility()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB11's layout after LAB10's hedging one (spec Q-038, Methodology copy).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Dupire and local volatility the only randomness is the quote noise: quote m, q draws one normal from the stream (\"lab11\", \"noise\", m · 51 + q). Without noise nothing depends on the seed.");
        streams.IndexOf(En.Methodology.StreamsLab11, StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf(En.Methodology.StreamsLab10Hedge, StringComparison.Ordinal));

        // Statistics gains the local volatility paragraph right after the Brownian motion one.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var brownian = statistics.IndexOf(En.Methodology.BrownianMotion, StringComparison.Ordinal);
        var localVolatility = statistics.IndexOf(En.Methodology.LocalVolatility, StringComparison.Ordinal);
        var regression = statistics.IndexOf(En.Methodology.Regression, StringComparison.Ordinal);
        brownian.ShouldBeGreaterThanOrEqualTo(0);
        localVolatility.ShouldBeGreaterThan(brownian);
        regression.ShouldBeGreaterThan(localVolatility);
        statistics.ShouldContain("Call prices come from the forward equation ∂C/∂T = ½σ²K²∂²C/∂K², with σ the local volatility, on 201 strikes and 100 maturity steps");
        statistics.ShouldContain("each invalid cell taking the nearest valid value, interpolated bilinearly between quotes.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab12StreamsAndFourierPricing()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB12's layout after LAB11's (spec Q-040, Methodology copy).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        streams.ShouldContain("In Carr–Madan and FFT pricing only Monte Carlo is random: path i, numbered from 0, draws one normal from the stream (\"lab12\", \"z\", i). The FFT and the formula do not use the seed.");
        streams.IndexOf(En.Methodology.StreamsLab12, StringComparison.Ordinal)
            .ShouldBeGreaterThan(streams.IndexOf(En.Methodology.StreamsLab11, StringComparison.Ordinal));

        // Statistics gains the Fourier pricing paragraph right after the local volatility one.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var localVolatility = statistics.IndexOf(En.Methodology.LocalVolatility, StringComparison.Ordinal);
        var fourier = statistics.IndexOf(En.Methodology.FourierPricing, StringComparison.Ordinal);
        var regression = statistics.IndexOf(En.Methodology.Regression, StringComparison.Ordinal);
        localVolatility.ShouldBeGreaterThanOrEqualTo(0);
        fourier.ShouldBeGreaterThan(localVolatility);
        regression.ShouldBeGreaterThan(fourier);
        statistics.ShouldContain("The integral is a Simpson or trapezoid sum, computed by one radix-2 FFT in double precision");
        statistics.ShouldContain("with the standard error of the mean.");
    }

    [Fact]
    public async Task Get_Methodology_HasLab13StreamsAndFamilies()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains LAB13's layout between LAB05's and LAB06's (spec Q-064, rule 9; DEC-34),
        // naming the engine's lab id and point stream.
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        var lab05 = streams.IndexOf(En.Methodology.StreamsLab05, StringComparison.Ordinal);
        var lab13 = streams.IndexOf(En.Methodology.StreamsLab13, StringComparison.Ordinal);
        var lab06 = streams.IndexOf(En.Methodology.StreamsLab06, StringComparison.Ordinal);
        lab05.ShouldBeGreaterThanOrEqualTo(0);
        lab13.ShouldBeGreaterThan(lab05);
        lab06.ShouldBeGreaterThan(lab13);
        streams.ShouldContain($"(\"{Lab13.Id}\", \"{Lab13.PointStreamName}\", i)");

        // Statistics gains the joint families paragraph directly after Families.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var paragraphs = Regex.Matches(statistics, @"<p\b[^>]*>(?<content>.*?)</p>", RegexOptions.Singleline)
            .Select(match => match.Groups["content"].Value)
            .ToList();
        var families = paragraphs.IndexOf(En.Methodology.Families);
        families.ShouldBeGreaterThanOrEqualTo(0);
        paragraphs[families + 1].ShouldBe(En.Methodology.JointFamilies);
    }

    [Fact]
    public async Task Get_About_RendersRoadmapAnchorAndCredits()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/about");
        var text = Text(html);

        Regex.IsMatch(html, @"<h1\b[^>]*>About Quant</h1>").ShouldBeTrue("the h1 is not in the page");
        text.ShouldContain("Quant is a place to learn the mathematics behind chance and markets by playing with it.");
        H2Texts(html).ShouldBe(["What Quant is", "Roadmap", "Credits and references"]);

        // The roadmap is the target of /about#roadmap: Now (linked to the lab) and Next - no release
        // numbers or dates; every probability lab is built, so Later is gone (DEC-169), and with
        // Carr-Madan built After that is gone too (spec Q-040, rule 5).
        var roadmapStart = Regex.Match(html, """<section\b[^>]*\bid="roadmap"[^>]*>""");
        roadmapStart.Success.ShouldBeTrue("no element with id=\"roadmap\"");
        var roadmap = html[roadmapStart.Index..html.IndexOf("</section>", roadmapStart.Index, StringComparison.Ordinal)];
        Regex.IsMatch(roadmap, """<a\b[^>]*\bhref="/labs/distributions"[^>]*>Distributions</a>""")
            .ShouldBeTrue("the roadmap does not link the built lab");
        var roadmapText = Text(roadmap);
        foreach (var label in new[] { "Available now", "Next" })
        {
            roadmapText.ShouldContain(label);
        }

        Regex.Matches(roadmap, @"<dt\b[^>]*>(?<label>.*?)</dt>", RegexOptions.Singleline)
            .Select(match => Text(match.Groups["label"].Value).Trim())
            .ShouldBe(["Available now", "Next"]);
        roadmapText.ShouldNotContain("Later");
        roadmapText.ShouldNotContain("After that");

        roadmapText.ShouldContain("Law of large numbers");
        roadmapText.ShouldContain("Carr–Madan and FFT pricing");
        roadmapText.ShouldContain("a Portfolio Lab for exploring long-term portfolios.");
        Regex.IsMatch(roadmapText, @"\b(v?\d+\.\d+|20\d\d)\b").ShouldBeFalse("the roadmap names a release or a date");

        // The credits: the video as a plain link, never an embed; the papers; the way to Methodology.
        Regex.IsMatch(html, """<a\b[^>]*\bhref="https://www\.youtube\.com/watch\?v=ZwS1gMGegrM"[^>]*>The 5 papers that built modern quant finance</a>""")
            .ShouldBeTrue("the video is not a plain link");
        Tags(html, "iframe").ShouldBeEmpty();
        Tags(html, "embed").ShouldBeEmpty();
        Tags(html, "script").ShouldAllBe(tag => !tag.Contains("youtube", StringComparison.OrdinalIgnoreCase));
        text.ShouldContain("L. Bachelier, \"Théorie de la spéculation\"");
        text.ShouldContain("Journal of Computational Finance 2(4), 1999.");
        Regex.IsMatch(html, """<a\b[^>]*\bhref="/methodology"[^>]*>Methodology</a>""")
            .ShouldBeTrue("the credits do not link Methodology");
    }

    [Fact]
    public async Task Get_About_ListsEveryBuiltLabUnderNowInCatalogueOrder()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/about");

        // Available now: every built lab, linked by its catalogue title, in catalogue order - LAB13
        // after LAB05 (DEC-449).
        var now = Regex.Match(html, """<dt\b[^>]*>\s*Available now\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        now.Success.ShouldBeTrue("the roadmap has no 'Available now'");
        var content = now.Groups["content"].Value;
        Links(content).Select(link => (link.Href, link.Text))
            .ShouldBe(LabCatalogue.Built.Select(entry => (entry.Path, English.Catalogue.Title(entry.Id))));
        Links(content).Select(link => link.Href)
            .ShouldBe(["/labs/distributions", "/labs/law-of-large-numbers", "/labs/central-limit-theorem", "/labs/estimation-and-confidence-intervals", "/labs/hypothesis-tests", "/labs/joint-distributions-covariance-and-correlation", "/labs/linear-regression-and-least-squares", "/labs/random-walks", "/labs/monte-carlo", "/labs/bachelier-and-brownian-motion", "/labs/sharpe-and-the-capm", "/labs/black-scholes-and-replication", "/labs/dupire-and-local-volatility", "/labs/heston-and-stochastic-volatility", "/labs/carr-madan-and-fft-pricing"]);
        Regex.Replace(Text(Regex.Replace(content, "<[^>]+>", string.Empty)), @"\s+", " ").Trim()
            .ShouldBe("Distributions, Law of large numbers, Central limit theorem, Estimation and confidence intervals, Hypothesis tests, Joint distributions, covariance and correlation, Linear regression and least squares, Random walks, Monte Carlo, Bachelier and Brownian motion, Sharpe and the CAPM, Black–Scholes and replication, Dupire and local volatility, Heston and stochastic volatility, Carr–Madan and FFT pricing.");

        // Next names no built lab: a built lab moves from Next to Now (DEC-34).
        var next = Regex.Match(html, """<dt\b[^>]*>\s*Next\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        next.Success.ShouldBeTrue("the roadmap has no 'Next'");
        var nextText = Text(next.Groups["content"].Value);
        LabCatalogue.Built.ShouldAllBe(entry => !nextText.Contains(English.Catalogue.Title(entry.Id), StringComparison.OrdinalIgnoreCase));
        // Next is the Portfolio Lab (spec Q-040, rule 5; DEC-239): Carr-Madan leaves it, and no
        // stage follows it.
        nextText.ShouldBe(English.About.Next);
        nextText.ShouldBe("a Portfolio Lab for exploring long-term portfolios.");
        nextText.ShouldNotContain("Carr");
        Regex.IsMatch(html, """<dt\b[^>]*>\s*After that\s*</dt>""").ShouldBeFalse("the roadmap still has 'After that'");
    }

    [Fact]
    public async Task Get_About_ListsLab10UnderNowAndNextWithoutBlackScholes()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/about");

        // Available now lists LAB10, linked by its catalogue title, after LAB09 (DEC-239), then LAB11
        // (spec Q-038), LAB15 (spec Q-070) and LAB12 (spec Q-040).
        var now = Regex.Match(html, """<dt\b[^>]*>\s*Available now\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        now.Success.ShouldBeTrue("the roadmap has no 'Available now'");
        var links = Links(now.Groups["content"].Value);
        (links[^4].Href, links[^4].Text).ShouldBe(("/labs/black-scholes-and-replication", "Black–Scholes and replication"));
        links[^5].Href.ShouldBe("/labs/sharpe-and-the-capm");
        links[^3].Href.ShouldBe("/labs/dupire-and-local-volatility");
        links[^2].Href.ShouldBe("/labs/heston-and-stochastic-volatility");
        (links[^1].Href, links[^1].Text).ShouldBe(("/labs/carr-madan-and-fft-pricing", "Carr–Madan and FFT pricing"));

        // Next names neither Black-Scholes nor Dupire, verbatim from the copy.
        var next = Regex.Match(html, """<dt\b[^>]*>\s*Next\s*</dt>\s*<dd\b[^>]*>(?<content>.*?)</dd>""", RegexOptions.Singleline);
        next.Success.ShouldBeTrue("the roadmap has no 'Next'");
        var nextText = Text(next.Groups["content"].Value);
        nextText.ShouldBe(English.About.Next);
        nextText.ShouldNotContain("Black–Scholes");
    }

    [Fact]
    public async Task Get_Methodology_HasLab10HedgeStreamsAndDeltaHedging()
    {
        using var client = CreateClient();

        var html = await GetPage(client, "/methodology");
        var text = Text(html);

        // Streams gains the hedging tab's layout right after LAB10's Monte Carlo one (spec Q-036).
        var streams = text[text.IndexOf("One stream per observation</h2>", StringComparison.Ordinal)..
            text.IndexOf("From random bits to numbers</h2>", StringComparison.Ordinal)];
        var monteCarlo = streams.IndexOf(En.Methodology.StreamsLab10, StringComparison.Ordinal);
        var hedge = streams.IndexOf(En.Methodology.StreamsLab10Hedge, StringComparison.Ordinal);
        monteCarlo.ShouldBeGreaterThanOrEqualTo(0);
        hedge.ShouldBeGreaterThan(monteCarlo);
        streams.ShouldContain("path j, numbered from 0, draws its shocks from the stream (\"lab10\", \"hedge\", j)");

        // Statistics gains the delta hedging paragraph right after the Black-Scholes one.
        var statistics = text[text.IndexOf("How statistics are computed</h2>", StringComparison.Ordinal)..
            text.IndexOf("How histograms are built</h2>", StringComparison.Ordinal)];
        var pricing = statistics.IndexOf(En.Methodology.BlackScholesPricing, StringComparison.Ordinal);
        var hedging = statistics.IndexOf(En.Methodology.DeltaHedging, StringComparison.Ordinal);
        pricing.ShouldBeGreaterThanOrEqualTo(0);
        hedging.ShouldBeGreaterThan(pricing);
        statistics.ShouldContain("When σ√T or σₕ√Δt is 0 the tab is disabled.");
    }
}
