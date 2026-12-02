using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The Methodology page's copy (spec Q-007, DEC-34): how the engine makes its numbers, in plain
/// language. The formulas between the paragraphs are in <see cref="Formulas"/>; the page lays the
/// two out. Every claim describes engine version <see cref="EngineVersion.Current"/> and is
/// checked against <c>Kmg.Lumini.Quant.LabEngine</c>.
/// </summary>
public class MethodologyText
{
    /// <summary>The page's document title.</summary>
    public virtual string Title => "Methodology - Quant";

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "How Quant generates random numbers, keeps every result reproducible from a link, computes statistics "
        + "and histograms, and how accurate the numbers are.";

    /// <summary>The page's h1.</summary>
    public virtual string Heading => "Methodology";

    /// <summary>The lead's last sentence, naming the engine version this page describes.</summary>
    public virtual string EngineVersionSentence =>
        $"The method is fixed for each version of the simulation engine; this page describes engine version {EngineVersion.Current}.";

    /// <summary>The lead paragraph.</summary>
    public virtual string Lead =>
        "Every lab in Quant computes its own random numbers and statistics, step by step, in your browser. "
        + "This page explains how, so you can judge the numbers you see. " + EngineVersionSentence;

    // Where the randomness comes from.

    /// <summary>Heading of the generator section.</summary>
    public virtual string RandomnessHeading => "Where the randomness comes from";

    /// <summary>The generator section's text.</summary>
    public virtual string Randomness =>
        "Quant does not use your browser's built-in random function. Each lab uses a pseudo-random generator called "
        + "xoshiro256** (Blackman and Vigna, 2018): a fast algorithm whose output passes the standard statistical "
        + "test batteries for randomness, including BigCrush. A pseudo-random generator is deterministic: started "
        + "from the same point, it produces the same numbers. That is what makes every picture reproducible. It is "
        + "not suitable for cryptography, and Quant never uses it for anything secret.";

    // One stream per observation.

    /// <summary>Heading of the stream section.</summary>
    public virtual string StreamsHeading => "One stream per observation";

    /// <summary>
    /// The stream section's text, with the LAB01 example: streams are numbered from 0, so the first
    /// observation comes from stream 0 and the 1 237th from stream 1 236.
    /// </summary>
    public virtual string Streams =>
        "Instead of one long sequence of numbers, every observation has its own stream. Its starting point is "
        + "computed from four things: the seed, the lab, the name of the stream, and the observation's number. "
        + "They are mixed with the SplitMix64 function (Steele, Lea and Flood, 2014). Streams are numbered from 0, "
        + $"so in Distributions the first observation always comes from the stream (\"{Lab01.Id}\", "
        + $"\"{Lab01.StreamName}\", 0), and the {NumberFormat.Prose.Integer(1237)}th from (\"{Lab01.Id}\", "
        + $"\"{Lab01.StreamName}\", {NumberFormat.Prose.Integer(1236)}).";

    /// <summary>
    /// The stream section's LAB02 layout (spec Q-011, DEC-34): one stream per sequence, numbered from
    /// 0, observation i of a sequence being that stream's (i + 1)th uniform.
    /// </summary>
    public virtual string StreamsLab02 =>
        "In Law of large numbers each sequence of draws is one stream instead: sequence j, numbered from 0, "
        + $"draws from the stream (\"{Lab02.Id}\", \"{Lab02.StreamName}\", j), and its observation i, also numbered "
        + "from 0, is the (i + 1)th uniform of that stream. The first sequence's first observation is the first "
        + $"uniform of (\"{Lab02.Id}\", \"{Lab02.StreamName}\", 0).";

    /// <summary>
    /// The stream section's LAB03 layout (spec Q-014, rule 10; DEC-34): one stream, and so one
    /// generator, per replicate, numbered from 0, observation j of a replicate being that stream's
    /// (j + 1)th uniform.
    /// </summary>
    public virtual string StreamsLab03 =>
        "In Central limit theorem each replicate is one stream, with a generator of its own: replicate r, numbered "
        + $"from 0, draws its observations from the stream (\"{Lab03.Id}\", \"{Lab03.StreamName}\", r), and its "
        + "observation j, also numbered from 0, is the (j + 1)th uniform of that stream. Growing the sample size n "
        + "continues every replicate's stream, and adding replicates adds new streams at the end.";

    /// <summary>
    /// The stream section's LAB04 layout (spec Q-017, rule 10; DEC-34, DEC-93): one stream, and so
    /// one generator, per replicate, numbered from 0, observation j of a replicate being that
    /// stream's (j + 1)th uniform.
    /// </summary>
    public virtual string StreamsLab04 =>
        "In Estimation and confidence intervals each replicate is one stream, with a generator of its own: replicate r, "
        + $"numbered from 0, draws its observations from the stream (\"{Lab04.Id}\", \"{Lab04.StreamName}\", r), and "
        + "its observation j, also numbered from 0, is the (j + 1)th uniform of that stream. Growing the sample size n "
        + "continues every replicate's stream, and adding replicates adds new streams at the end.";

    /// <summary>
    /// The stream section's LAB05 layout (spec Q-020, Methodology copy (a); DEC-123): one stream, and
    /// so one generator, per replicate, numbered from 0, observation j of a replicate being that
    /// stream's (j + 1)th uniform.
    /// </summary>
    public virtual string StreamsLab05 =>
        "In Hypothesis tests each replicate is one stream, with a generator of its own: replicate r, numbered from 0, "
        + $"draws its observations from the stream (\"{Lab05.Id}\", \"{Lab05.StreamName}\", r), and its observation j, "
        + "also numbered from 0, is the (j + 1)th uniform of that stream. Growing the sample size n continues every "
        + "replicate's stream, and adding replicates adds new streams at the end.";

    /// <summary>
    /// The stream section's LAB06 layout (spec Q-022, Methodology copy (a); DEC-148): one stream, and
    /// so one generator, per walk, numbered from 0, step i of a walk (numbered from 1) being that
    /// stream's ith uniform.
    /// </summary>
    public virtual string StreamsLab06 =>
        "In Random walks each walk is one stream, with a generator of its own: walk j, numbered from 0, draws its steps "
        + $"from the stream (\"{Lab06.Id}\", \"{Lab06.StreamName}\", j), so walk 0 is path 1 on the chart, and its step i, "
        + "numbered from 1, uses the ith uniform of that stream. More steps continue every walk's stream, and more walks "
        + "add new streams at the end.";

    /// <summary>
    /// The stream section's LAB07 layout (spec Q-024, Methodology copy (a); DEC-170): the main run
    /// is replicate 1, its point i taking the first two uniforms of its own stream item, and every
    /// further replicate one generator on the replicate stream, read in pairs.
    /// </summary>
    public virtual string StreamsLab07 =>
        "In Monte Carlo the main run is replicate 1: its point i, numbered from 0, takes the first two uniforms of the "
        + $"stream (\"{Lab07.Id}\", \"{Lab07.PointStreamName}\", i) as U₁ and U₂. Each further replicate r, from 2, has a "
        + $"generator of its own on the stream (\"{Lab07.Id}\", \"{Lab07.ReplicateStreamName}\", r − 1), and its point i "
        + "is that generator's (2i + 1)th and (2i + 2)th uniforms. Growing N adds points at the end of every replicate; "
        + "adding replicates adds new streams.";

    /// <summary>
    /// The stream section's LAB08 layout (spec Q-029, Methodology copy; DEC-225): one stream per
    /// path, numbered from 0, step i of a path (numbered from 1) using that stream's ith normal.
    /// </summary>
    public virtual string StreamsLab08 =>
        "In Bachelier and Brownian motion each path is one stream: path j, numbered from 0, draws its shocks from the "
        + $"stream (\"{Lab08.Id}\", \"{Lab08.StreamName}\", j), so path 0 is path 1 on the chart, and its step i, "
        + "numbered from 1, uses the ith normal of that stream. More steps continue every path's stream, and more paths "
        + "add new streams at the end.";

    /// <summary>
    /// The stream section's LAB09 layout (spec Q-031, Methodology copy): the market's stream and one
    /// asset stream per asset, asset 0 the studied asset and assets 1 to 5 the Security Market
    /// Line's, month t (numbered from 1) using the tth normal of each stream.
    /// </summary>
    public virtual string StreamsLab09 =>
        $"In Sharpe and the CAPM the market draws its shocks from the stream (\"{Lab09.Id}\", \"{Lab09.MarketStreamName}\", 0) "
        + $"and asset a from (\"{Lab09.Id}\", \"{Lab09.AssetStreamName}\", a): asset 0 is the studied asset and assets 1 to "
        + "5 are the Security Market Line's, with betas 0.5, 0.8, 1, 1.5 and 2. Month t, numbered from 1, uses the tth "
        + "normal of each stream, so more months continue every stream.";

    /// <summary>
    /// The stream section's LAB10 layout (spec Q-035, the copy's *Drafted at the start gate*): one
    /// stream per Monte Carlo path, numbered from 0, each path's Z the first normal of its stream.
    /// </summary>
    public virtual string StreamsLab10 =>
        "In Black–Scholes and replication each Monte Carlo path is one stream: path i, numbered from 0, takes its "
        + $"standard normal Z as the first normal of the stream (\"{Lab10.Id}\", \"{Lab10.MonteCarloStreamName}\", i), so "
        + "path 0 is path 1 on the chart. No model value enters the draw: changing a model value, the option or the "
        + "measure transforms the same draws, and more paths add new streams at the end.";

    /// <summary>
    /// The stream section's LAB10 hedging layout (spec Q-036, the copy's *Drafted at the start gate*):
    /// one stream per hedged path, numbered from 0, each step's shock the next normal of its stream.
    /// </summary>
    public virtual string StreamsLab10Hedge =>
        "In the hedging tab of Black–Scholes and replication each hedged path is one stream: path j, numbered from 0, "
        + $"draws its shocks from the stream (\"{Lab10.Id}\", \"{Lab10.HedgeStreamName}\", j), so path 0 is path 1 on the "
        + "charts, and its step i, numbered from 1, uses the ith normal of that stream. No model value enters the draw: "
        + "changing a model value, the option, the hedge volatility or the cost transforms the same draws, and all four "
        + "rebalancing frequencies hedge the same paths. A longer maturity continues every path's stream, and more paths "
        + "add new streams at the end.";

    /// <summary>
    /// The stream section's LAB11 layout (spec Q-038, Methodology copy): the quote noise is the only
    /// randomness, quote cell (m, q) drawing one normal from the stream numbered m · 51 + q.
    /// </summary>
    public virtual string StreamsLab11 =>
        "In Dupire and local volatility the only randomness is the quote noise: quote m, q draws one normal from the "
        + $"stream (\"{Lab11.Id}\", \"{Lab11.StreamName}\", m · 51 + q). Without noise nothing depends on the seed.";

    /// <summary>
    /// The stream section's LAB12 layout (spec Q-040, Methodology copy): only Monte Carlo is random,
    /// path i drawing one normal from its stream; the FFT and the formula do not use the seed.
    /// </summary>
    public virtual string StreamsLab12 =>
        "In Carr–Madan and FFT pricing only Monte Carlo is random: path i, numbered from 0, draws one normal from the "
        + $"stream (\"{Lab12.Id}\", \"{Lab12.StreamName}\", i). The FFT and the formula do not use the seed. More paths "
        + "add new streams at the end.";

    /// <summary>
    /// The stream section's LAB15 layout (spec Q-070, Methodology copy; DEC-586), after LAB11's and
    /// before LAB12's (DEC-449): only the paths are random, path i drawing two standard normals per
    /// time step from its stream; the full-truncation Euler scheme, and why paths reach 0 although
    /// the Feller condition holds.
    /// </summary>
    public virtual string StreamsLab15 =>
        "In Heston and stochastic volatility only the simulated paths are random: path i, numbered from 0, draws from "
        + $"the stream (\"{Lab15.Id}\", \"{Lab15.PathsStreamName}\", i) two standard normals per time step, in order: one "
        + "for the price, and one that the correlation ρ mixes with it for the variance. No model value enters a draw, "
        + "so changing one transforms the same draws, and more paths add new streams at the end. The variance follows a "
        + "full-truncation Euler scheme: only its positive part enters the next step, so the simulated variance can dip "
        + "below 0 but never feeds a negative value back, and the chart draws that positive part. A path counts as "
        + "reaching 0 when its variance is at or below 0 at one of the time steps. The exact process never reaches 0 "
        + "while the Feller condition 2κθ ≥ ξ² holds, but a finite step can overshoot below 0, so a small share of paths "
        + "reach 0 even then; that share falls towards 0 as the steps per year grow, and with fewer steps more paths "
        + "overshoot. More steps per year also shrink the scheme's bias; more paths shrink the statistical error. The "
        + "semi-closed-form prices and the smile do not use the seed.";

    /// <summary>
    /// The stream section's LAB13 layout (spec Q-064, Methodology copy): one stream item per point,
    /// numbered from 0, drawing five standard normals and one uniform in a fixed order whatever the
    /// family, so a family or ρ change moves the same points.
    /// </summary>
    public virtual string StreamsLab13 =>
        "In Joint distributions, covariance and correlation, point i, numbered from 0, draws from the stream "
        + $"(\"{Lab13.Id}\", \"{Lab13.PointStreamName}\", i): five standard normals Z₁, Z₂, G₁, G₂, G₃ and one uniform M, "
        + "in that order, whatever the family, so changing the family or ρ moves the same points.";

    /// <summary>
    /// The stream section's LAB14 layout (spec Q-066, Methodology copy; Q-065's stream tuples): point
    /// i, numbered from 0, takes the (i + 1)th uniform of the x stream and the (i + 1)th normal of the
    /// noise stream; the extra point takes no random number.
    /// </summary>
    public virtual string StreamsLab14 =>
        "In Linear regression and least squares point i, numbered from 0, takes the (i + 1)th uniform number from the "
        + $"stream (\"{Lab14.Id}\", \"{Lab14.XStreamName}\", 0) and the (i + 1)th normal number from (\"{Lab14.Id}\", "
        + $"\"{Lab14.NoiseStreamName}\", 0), so adding points never changes the earlier ones. The extra point is placed "
        + "by the user and takes no random number.";

    /// <summary>The three consequences of one stream per observation.</summary>
    public virtual IReadOnlyList<string> StreamConsequences { get; } =
    [
        "Growing the sample size adds new observations at the end; the ones you already have stay exactly as they were.",
        "Changing a parameter, say the mean, does not draw new numbers. It transforms the same draws, so the "
            + "histogram moves instead of being replaced.",
        "Scrubbing back and forth, or playing at any speed, always reaches the same state for the same position.",
    ];

    // From random bits to numbers.

    /// <summary>Heading of the transform section.</summary>
    public virtual string TransformsHeading => "From random bits to numbers";

    /// <summary>Before <see cref="Formulas.UniformFromBits"/>.</summary>
    public virtual string UniformIntro =>
        "Each observation starts from one uniform number U strictly between 0 and 1. It is taken from the top 52 "
        + "bits k of one 64-bit output:";

    /// <summary>After <see cref="Formulas.UniformFromBits"/>.</summary>
    public virtual string InverseIntro =>
        "So U is never exactly 0 or 1, and every transform below stays finite. The observation is then X = F⁻¹(U), "
        + "the inverse of the distribution's cumulative distribution function:";

    /// <summary>The label before the Normal transform.</summary>
    public virtual string NormalLabel => "Normal";

    /// <summary>After <see cref="Formulas.NormalTransform"/>.</summary>
    public virtual string NormalNote =>
        "with Φ⁻¹ computed by Wichura's algorithm AS 241 (1988), accurate to about 16 significant digits.";

    /// <summary>The label before the Uniform transform.</summary>
    public virtual string UniformLabel => "Uniform";

    /// <summary>The label before the Exponential transform.</summary>
    public virtual string ExponentialLabel => "Exponential";

    /// <summary>The label before the Cauchy transform (spec Q-011, DEC-34).</summary>
    public virtual string CauchyLabel => "Cauchy";

    /// <summary>The Cauchy transform, with location x₀ and scale γ.</summary>
    public virtual string CauchyTransform => "X = x₀ + γ·tan(π(U − ½))";

    /// <summary>After <see cref="CauchyTransform"/>.</summary>
    public virtual string CauchyNote =>
        "with location x₀ and scale γ. Because U is never exactly 0 or 1, π(U − ½) stays strictly between −π/2 "
        + "and π/2, and the tangent stays finite.";

    /// <summary>The label before the discrete inverse.</summary>
    public virtual string DiscreteLabel => "Binomial and Poisson";

    /// <summary>Before <see cref="Formulas.DiscreteInverse"/>.</summary>
    public virtual string DiscreteIntro => "X is the smallest whole number x with F(x) ≥ U,";

    /// <summary>After <see cref="Formulas.DiscreteInverse"/>.</summary>
    public virtual string DiscreteNote =>
        "Quant builds a table of the probabilities, computed through logarithms of factorials so that large values "
        + "do not overflow, adds them up from x = 0, and searches the table.";

    /// <summary>The transform section's closing paragraph.</summary>
    public virtual string Monotone =>
        "Because a larger U always gives a larger (or equal) X, a draw from the upper tail stays in the upper tail "
        + "when you change parameters or even switch distributions.";

    // Seeds and links.

    /// <summary>Heading of the seed section.</summary>
    public virtual string SeedsHeading => "Seeds and links";

    /// <summary>The seed section's text.</summary>
    public virtual string Seeds =>
        $"The seed is a 32-bit number shown as 8 hexadecimal characters, for example {Seed.Default}. Every lab opens "
        + "with that seed, so everyone sees the same first picture. \"New seed\" picks a fresh one from your "
        + "browser's secure random source. You can also type a seed: 1 to 8 hex characters, with or without 0x. "
        + "Whenever the lab comes to rest - you pause, a run finishes, or you let go of a control - the address bar "
        + "holds the whole state: the engine version (v), the seed (s), every parameter you changed, and the "
        + "progress (t). Copy the link, or press Share, and anyone who opens it sees the same sample. The link "
        + "itself carries everything; Quant does not save your lab sessions. If a link contains a value that is out "
        + "of range or not understood, the lab uses the default instead and tells you which one it replaced. "
        + "Progress past the end of the sample is the exception: the lab simply opens at the end.";

    // Engine version.

    /// <summary>Heading of the engine version section.</summary>
    public virtual string EngineVersionHeading => "Engine version";

    /// <summary>The engine version section's text, naming the current version.</summary>
    public virtual string EngineVersionText =>
        "The engine version changes whenever a change to Quant could alter a generated number: the generator, the "
        + "way streams are derived, a transform or a numerical method. A change that only affects drawing does not "
        + $"change it. The current version is {EngineVersion.Current}. A link made with another version still opens "
        + "with your parameters and seed, but the page warns that the sample may differ from the one the sender saw.";

    // How statistics are computed.

    /// <summary>Heading of the statistics section.</summary>
    public virtual string StatisticsHeading => "How statistics are computed";

    /// <summary>The statistics section's first paragraph.</summary>
    public virtual string AllObservationsCount =>
        "All observations count. Statistics use every observation drawn so far, never only the ones visible on screen.";

    /// <summary>After the mean and variance formulas.</summary>
    public virtual string Welford =>
        "They are updated one observation at a time with Welford's method (1962), which stays accurate over long runs.";

    /// <summary>
    /// The statistics section's paragraph on LAB02's affine running mean (spec Q-011, DEC-34; the
    /// definition is spec Q-010, Domain item 4).
    /// </summary>
    public virtual string AffineRunningMean =>
        "Running means in Law of large numbers are affine. A running mean is the mean part of Welford's update, "
        + "r ← r + (x − r)/k, over a sequence's first k values. For the Normal, Uniform, Exponential and Cauchy "
        + "distributions those values are the standardised ones - Φ⁻¹(U), U, −ln(1 − U) and tan(π(U − ½)) - and "
        + "the running mean is r mapped by the parameters: μ + σ·r, a + (b − a)·r, r/λ and x₀ + γ·r. So changing "
        + "a parameter moves every path without recomputing it, and the result equals the mean of the observations "
        + "up to rounding. For the Binomial and Poisson distributions the values are the observations themselves.";

    /// <summary>
    /// The statistics section's paragraph on LAB03's standardised mean Z (spec Q-014, rule 10;
    /// DEC-34; engine v1 LAB03 item 4).
    /// </summary>
    public virtual string StandardisedMean =>
        "Central limit theorem standardises each replicate's mean. With x̄ the mean of a replicate's n observations "
        + "and μ and σ the mean and standard deviation of the distribution, Z = √n·(x̄ − μ)/σ. For the Normal, "
        + "Uniform and Exponential distributions Quant computes x̄ as in Law of large numbers, from the running mean of "
        + "the standardised values, so Z depends on the draws alone: changing a parameter moves no Z. For the Binomial and Poisson distributions Quant adds the "
        + "whole-number observations exactly into their sum S and computes Z = (S − nμ)/(σ·√n).";

    /// <summary>
    /// The statistics section's paragraph on the skewness and excess kurtosis LAB03 reports (spec
    /// Q-014, rule 10; DEC-34): the bias-adjusted estimators G1 and G2, by the one-pass update.
    /// </summary>
    public virtual string SkewnessAndKurtosis =>
        "Skewness and excess kurtosis are the bias-adjusted sample estimators G1 and G2 (Joanes and Gill, 1998). "
        + "Over k values, with mᵢ = Mᵢ/k and the sums of powers of deviations M2, M3 and M4 updated one value at a "
        + "time (Pébay, 2008), G1 = √(k(k − 1))/(k − 2) · m3/m2^(3/2) and "
        + "G2 = (k − 1)/((k − 2)(k − 3)) · ((k + 1)(m4/m2² − 3) + 6). G1 needs at least 3 values and G2 at least "
        + "4, and both are undefined when every value is the same. Theory gives the skewness of Z as γ₁/√n and its "
        + "excess kurtosis as γ₂/n, where γ₁ and γ₂ are those of the distribution.";

    /// <summary>
    /// The statistics section's paragraph on LAB04's intervals in standard form (spec Q-017, rule
    /// 10; DEC-93): the cover test reads neither μ nor σ, so the procedure is pivotal.
    /// </summary>
    public virtual string ConfidenceIntervals =>
        "Estimation and confidence intervals computes every replicate in standard form. Its observations are μ + σ·e "
        + "with e = Φ⁻¹(U). With m the mean and s₀ the sample standard deviation of a replicate's n standardised values "
        + "e, the half-width is h₀ = q·s₀/√n and the interval runs from μ + σ·(m − h₀) to μ + σ·(m + h₀) - exactly "
        + "x̄ ± q·s/√n. The interval covers μ when |m| ≤ h₀, edges included. That test reads neither μ nor σ, so "
        + "changing them moves and stretches every interval without changing which ones cover μ: the procedure is "
        + "pivotal. Only the quantile q depends on the confidence and the method.";

    /// <summary>
    /// The statistics section's paragraph on how Quant computes Student's t distribution and its
    /// quantile (spec Q-017, rule 10; DEC-93; engine v1, <c>StudentT</c>).
    /// </summary>
    public virtual string StudentTQuantile =>
        "Quant computes Student's t distribution itself. Its cumulative distribution function comes from the "
        + "regularised incomplete beta function, evaluated by its continued fraction (Abramowitz and Stegun 26.5.8) with "
        + "the modified Lentz method. The smaller of the two tails is computed directly, never as 1 minus the other, so "
        + "far tails keep their precision. The quantile q = t₁₋α/₂, n−1 is found by Newton's method in ln t, kept inside "
        + "a bracket that always contains the answer and falling back to bisection whenever a step would leave it. For "
        + "1 and 2 degrees of freedom Quant uses the exact formulas instead.";

    /// <summary>
    /// The statistics section's paragraph on c₄(n) and its gamma ratio (spec Q-017, rule 10; DEC-93).
    /// </summary>
    public virtual string C4 =>
        "The expected width uses c₄(n) = √(2/(n − 1))·Γ(n/2)/Γ((n − 1)/2), the expected sample standard deviation "
        + "divided by σ. Quant computes the ratio of gamma functions by its recurrence, starting from Γ(1)/Γ(½) = 1/√π "
        + "and building each step from the one before, so no gamma function is evaluated and nothing overflows.";

    /// <summary>
    /// The statistics section's paragraph on LAB05's tests in standard form (spec Q-020, Methodology
    /// copy (b); DEC-123): Z = W + Δ, the bins over W moving with Δ, the strict decision from Z.
    /// </summary>
    public virtual string HypothesisTests =>
        "Hypothesis tests computes every test in standard form. A replicate's n standardised values are e = Φ⁻¹(U); "
        + "with ē their mean, W = √n·ē depends on the draws alone, and the test statistic is Z = W + Δ with "
        + "Δ = √n·(μ − μ₀)/σ - exactly √n·(x̄ − μ₀)/σ. So changing μ, μ₀ or σ moves every Z by the same Δ and draws "
        + "nothing. The histogram is built over W, in 40 bins of width 0.2 from −4 to 4; on the chart the bins move "
        + "with Δ while their counts stay. A test rejects H₀ when |Z| > z₁₋α/₂, strictly, so a statistic exactly on "
        + "the critical value does not reject. The decision is made from Z, and the p-value 2·Φ(−|Z|) is reported "
        + "beside it; the two can disagree only within rounding distance of the critical value, and there the "
        + "decision counts.";

    /// <summary>
    /// The statistics section's paragraph on LAB05's families (spec Q-020, Methodology copy (c);
    /// DEC-123): consecutive blocks, the trailing incomplete one left out.
    /// </summary>
    public virtual string Families =>
        "Families are consecutive blocks of tests. With family size m, the first family holds the first m tests, the "
        + "second the next m, and so on, so after r tests there are ⌊r/m⌋ complete families. The tests after the last "
        + "complete family form an incomplete one, which is left out of the family share until it is complete. "
        + "Changing m regroups the same tests and draws nothing.";

    /// <summary>
    /// The statistics section's paragraph on LAB13's four families (spec Q-064, Methodology copy):
    /// how each pair is made from the point's draws, the scaling and the divisor of the sample moments.
    /// </summary>
    public virtual string JointFamilies =>
        "The normal pair is (Z₁, ρZ₁ + √(1 − ρ²)Z₂). The Student t pair divides it by √W with W = G₁² + G₂² + G₃². The "
        + "mixture takes (Z₁, Z₂) and, with probability 5 %, shifts it along the diagonal (the rising one for positive "
        + "ρ, the falling one for negative ρ) by a distance chosen so the correlation is ρ, then rescales to means 0 "
        + "and variances 1; at ρ = 0 the distance is 0 and the mixture is the independent pair (Z₁, Z₂). The parabola "
        + "pair is (Z₁, (Z₁² − 1 + 0.5Z₂)/√2.25). Each is then scaled by σₓ and σᵧ. Sample moments use the divisor "
        + "n − 1.";

    /// <summary>
    /// The statistics section's paragraph on LAB06's walks (spec Q-022, Methodology copy (b);
    /// DEC-148): the strict up-step rule, exact readouts, the positions' range, the time-above bins
    /// and the summation order of P(Sₖ &gt; 0).
    /// </summary>
    public virtual string RandomWalks =>
        "A step goes up exactly when its uniform U is below p, strictly, and down otherwise, so p = 0 gives only "
        + "down-steps and p = 1 only up-steps, and raising p only ever turns down-steps into up-steps. Changing p "
        + "replays every walk from the same uniforms. The readouts are computed from whole numbers - the positions, "
        + "their sums and the count above 0 - with one division at the end, so they are exact. The position "
        + "distribution is shown over the binomial distribution's central range, from its 0.05 % to its 99.95 % "
        + "quantile, with the walks outside counted below and above. The share of time above 0 counts the steps that "
        + "end strictly above 0, in 20 equal bins; a share on a bin edge goes to the upper bin. The theory P(Sₖ > 0) "
        + "adds the binomial probabilities of the positions above 0, the smaller ones first, so a very small "
        + "probability keeps its accuracy. The arcsine curve is the closed form 1/(π√(x(1 − x))), and a share of "
        + "exactly 1 goes to the last bin.";

    /// <summary>
    /// The statistics section's paragraph on LAB07's estimators (spec Q-024, Methodology copy (b);
    /// DEC-170): one pass for both estimators, the unfused hit test, correctly rounded arithmetic and
    /// the square's density, drawn only.
    /// </summary>
    public virtual string MonteCarlo =>
        "Monte Carlo computes both estimators from the same points in one pass. A point is inside the quarter circle "
        + "when U₁·U₁ + U₂·U₂ ≤ 1, computed as two products and a sum each rounded to 64 bits, never fused, so every "
        + "device counts the same hits. The mean value is the average of 4·√(1 − U₁²). Square roots, sums and "
        + "quotients are correctly rounded, so every estimate is identical on every device. The square's density "
        + "counts the points after the first 20 000 in a 100 × 100 grid; it is drawn only and never enters a "
        + "statistic.";

    /// <summary>
    /// The statistics section's paragraph on LAB08's Brownian motion (spec Q-029, Methodology copy;
    /// DEC-225): the shocks, the scaled running sums, the price and its GBM twin, the Welford moments,
    /// the histograms' ranges and P(Sₜ &lt; 0).
    /// </summary>
    public virtual string BrownianMotion =>
        "Each shock is a standard normal Z = Φ⁻¹(U). A path keeps the running sum of its shocks, and the Brownian "
        + "motion is that sum times √(T/K), so changing the horizon T rescales the same sums and changing the number of "
        + "steps K lays the same shocks on a new time grid. The price is S₀ + νt + σWₜ, and its GBM twin "
        + "S₀·exp((ν/S₀ − ½(σ/S₀)²)t + (σ/S₀)Wₜ). The mean and variance of W at each step are running statistics over "
        + "all paths in path order (Welford). The price histogram covers the band of 99.8 % around the mean over the "
        + "whole horizon, in 40 equal bins; the shocks are counted in 40 bins of 0.2 from −4 to 4. P(Sₜ < 0) is Φ of a "
        + "closed form.";

    /// <summary>
    /// The statistics section's paragraph on LAB11's local volatility (spec Q-038, Methodology copy):
    /// the forward solve with Rannacher's start, the implied volatility by Newton's method, Dupire's formula
    /// on the quote grid with its invalid-cell rules, and the repricing.
    /// </summary>
    public virtual string LocalVolatility =>
        "Call prices come from the forward equation ∂C/∂T = ½σ²K²∂²C/∂K², with σ the local volatility, on 201 strikes "
        + "and 100 maturity steps: four implicit half steps first, to smooth the kink of the payoff (Rannacher's start), "
        + "then Crank–Nicolson steps, each solving a tridiagonal system. Implied volatility inverts the Black–Scholes "
        + "price by Newton's method, kept inside a bracket that always contains the answer and falling back to "
        + "bisection whenever a step would leave it, to 1e-12 in volatility. Dupire's formula uses central "
        + "differences on the quote grid; a cell is invalid, "
        + "by the first rule that applies, on the edge of the grid, when ∂²C/∂K² is below 1e-6, when the price falls "
        + "with maturity, or when the result is not a finite, non-negative number. Repricing solves the forward "
        + "equation again with the recovered volatility, each invalid cell taking the nearest valid value, "
        + "interpolated bilinearly between quotes.";

    /// <summary>
    /// The statistics section's paragraph on LAB12's Fourier pricing (spec Q-040, Methodology copy):
    /// the log strike grid, the transform and its quadrature by one radix-2 FFT, the interpolation,
    /// the accuracy window and the Monte Carlo reference at seven strikes.
    /// </summary>
    public virtual string FourierPricing =>
        "The FFT prices calls on N log strikes k_u = ln S₀ − Nλ/2 + λu from the transform ψ of the call price damped by "
        + "e^{ak}, at the frequencies v_j = jη, with λ = 2π/(Nη). The integral is a Simpson or trapezoid sum, computed by "
        + "one radix-2 FFT in double precision; prices between grid strikes are interpolated in k, linearly or by the "
        + "cubic through the four nearest grid strikes. Errors are measured against the Black–Scholes formula over the "
        + "accuracy window 0.7–1.4 × S₀. Monte Carlo prices the seven strikes S₀·2^{(s−3)/3}, s = 0…6, from the same "
        + "paths, S_T = S₀ exp((r − ½σ²)T + σ√T Z), with the standard error of the mean.";

    /// <summary>
    /// The statistics section's paragraph on LAB15's Heston pricing (spec Q-069, Methodology copy;
    /// DEC-561), the body only: the characteristic function in Albrecher's form, Lewis's single
    /// integral by Gauss–Legendre quadrature, the implied volatility from the out-of-the-money option
    /// by LAB11's inversion, the price floor and the seed.
    /// </summary>
    public virtual string StochasticVolatility =>
        "LAB15 prices European calls in the Heston model from the characteristic function of the log price, written "
        + "in the form of Albrecher and others (2007) that stays continuous for every maturity, and one integral in "
        + "Lewis's form, computed by Gauss–Legendre quadrature after mapping the infinite range to a finite one. "
        + "Implied volatilities come from the out-of-the-money option - the put, by put–call parity, below the "
        + "forward - through the same Black–Scholes inversion LAB11 uses; a price below 10⁻⁹ of the spot gives none. "
        + "The prices do not depend on the seed.";

    /// <summary>
    /// The statistics section's paragraph on LAB09's regression (spec Q-031, Methodology copy): the
    /// returns from the shocks, ordinary least squares kept as running sums of the shocks
    /// (Welford), the standard errors and the alpha's two-sided p-value.
    /// </summary>
    public virtual string Regression =>
        "Each month's returns are x = mₓ + sₓ·Zₓ and y = α + β·x + s_ε·Z, with Zₓ and Z standard normals. The "
        + "estimates are ordinary least squares over the months so far, kept as running sums of the shocks (Welford's "
        + "update for means and co-moments), so changing a model value transforms the same sums. Standard errors use "
        + "s_e² = SSR/(n − 2); the p-value of α̂ is two-sided from Student's t with n − 2 degrees of freedom.";

    /// <summary>
    /// The statistics section's paragraph on LAB10's pricing (spec Q-035, the copy's *Drafted at the
    /// start gate*): the Black-Scholes formula and its limits, a Monte Carlo path's price at
    /// maturity under Q or P, and the running estimate and its standard error (Welford).
    /// </summary>
    public virtual string BlackScholesPricing =>
        "Black–Scholes and replication prices a European option on a stock without dividends by the Black–Scholes "
        + "formula, with Φ computed as below. A Monte Carlo path's price at maturity is S_T = S₀·exp((b − ½σ²)T + "
        + "σ√T·Z), with b = r under Q and b = μ under P, and its discounted payoff is e⁻ʳᵀ·max(S_T − K, 0) for a call "
        + "or e⁻ʳᵀ·max(K − S_T, 0) for a put. The estimate is the mean of the discounted payoffs over the paths so far "
        + "and its standard error is s/√n, with s their sample standard deviation; both are running statistics in "
        + "path order (Welford). At T = 0 the price is the payoff; when σ = 0 and T > 0 it is the limit "
        + "max(S₀ − Ke⁻ʳᵀ, 0) for a call and max(Ke⁻ʳᵀ − S₀, 0) for a put. In both cases the Greeks are not defined.";

    /// <summary>
    /// The statistics section's paragraph on LAB10's delta hedge (spec Q-036, the copy's *Drafted at
    /// the start gate*): the paths under P, the hedger's model at the hedge volatility, the
    /// self-financing trades and their costs, the hedge error, its running statistics (Welford) and
    /// the Kamal-Derman reference spread.
    /// </summary>
    public virtual string DeltaHedging =>
        "Black–Scholes and replication hedges a sold option along M price paths under P, each on n = max(1, round(252T)) "
        + "trading days with Δt = T/n and S_i = S_(i−1)·exp((μ − ½σ²)Δt + σ√Δt·Z_i). The hedger knows only its own model: "
        + "the premium V₀, every delta Δ and the model value C_i are Black–Scholes values at the hedge volatility σₕ and "
        + "the remaining time (n − i)T/n, and at step n the model value is the payoff. The hedger receives V₀, buys Δ₀ "
        + "shares and keeps the cash B₀ = V₀ − Δ₀S₀ − κ|Δ₀|S₀, so the first purchase pays the proportional cost κ. At "
        + "each step the cash grows to B·e^{rΔt} and the price moves; on a rebalancing date, every 1, 5, 21 or 63 "
        + "trading days from step 0 and before step n, the hedge trades to the new delta and pays for the trade from its "
        + "cash: B changes by −(Δ_new − Δ_old)·S − κ·|Δ_new − Δ_old|·S. Nothing is traded or paid at T. The hedge's "
        + "value is Π_i = Δ·S_i + B_i and its error is e_i = Π_i − C_i, against the model value before T and against the "
        + "payoff at T; e₀ = −κ|Δ₀|S₀. At each step the mean and the sample standard deviation of e over the M paths are "
        + "computed in path order (Welford) and the mean's standard error is the standard deviation over √M; the "
        + "standard deviation and the standard error need at least 2 paths. The reference spread at maturity is Kamal "
        + "and Derman's approximation e^{rT}·√(π/4)·σ·vega/√R, with vega the Black–Scholes vega per unit of σ at the "
        + "true σ and R = ⌈n/d⌉ the number of rebalancing dates, d trading days apart; it is meant for an option near the "
        + "money hedged at σₕ = σ without costs. When σ√T or σₕ√Δt is 0 the tab is disabled.";

    /// <summary>
    /// The statistics section's paragraph on how Quant computes Φ (spec Q-020, Methodology copy (d);
    /// DEC-123; engine v1, <c>Normal.Cdf</c>).
    /// </summary>
    public virtual string NormalCdf =>
        "Quant computes the normal cumulative distribution function Φ itself, by W. J. Cody's rational Chebyshev "
        + "approximations (1969): one rational function for |x| up to about 0.66, a second up to √32, and an "
        + "asymptotic form beyond, with exp(−x²/2) split into two factors so its rounding stays small. The smaller "
        + "tail Φ(−|x|) is computed directly, never as 1 minus the other, so tiny p-values keep their precision; "
        + "Φ(x) for x > 0 is 1 minus that tail. Beyond |x| of about 38.5 the tail is smaller than the smallest "
        + "positive 64-bit number, and Quant returns 0.";

    /// <summary>The statistics section's paragraph on undefined values.</summary>
    public virtual string UndefinedIsNotZero =>
        "Undefined is not zero. With no observations there is no mean, and with fewer than two there is no variance. "
        + "Quant shows \"—\" and says why, never 0 and never a stale value.";

    /// <summary>The statistics section's paragraph on theory and sample.</summary>
    public virtual string TheoryAndSample =>
        "Theory and sample are kept apart. Each sample statistic sits next to the value the model predicts, with "
        + "labels such as x̄ and E[X]. A finite sample is not expected to match theory exactly.";

    // How histograms are built.

    /// <summary>Heading of the histogram section.</summary>
    public virtual string HistogramsHeading => "How histograms are built";

    /// <summary>The histogram section's paragraphs before the y-axis formulas.</summary>
    public virtual IReadOnlyList<string> Histograms { get; } =
    [
        "Continuous distributions: the bars are equal-width bins between the distribution's 0.1 % and 99.9 % points, "
            + "or its hard edge where it has one (0 for the Exponential, a and b for the Uniform). The bins move with "
            + "the parameters.",
        "Bin edges: each bin includes its left edge and excludes its right edge, so a value exactly on an edge "
            + "between two bins goes to the upper one. The last bin includes both edges.",
        "Discrete distributions: one bar per whole number from the 0.05 % point to the 99.95 % point, which holds "
            + "at least 99.9 % of the probability.",
        "Below and above: observations outside the bars are not dropped. They are counted in ◂ below and above ▸ "
            + "and included in every share, so all bars plus both counters add up to 100 %.",
    ];

    /// <summary>Before the frequency and density formulas.</summary>
    public virtual string YAxisIntro => "The y-axis says what is shown:";

    /// <summary>After the frequency and density formulas.</summary>
    public virtual string DiscreteBars =>
        "For a discrete distribution each bar is a probability mass: the share of observations equal to that value.";

    // Numerical accuracy.

    /// <summary>Heading of the accuracy section.</summary>
    public virtual string AccuracyHeading => "Numerical accuracy";

    /// <summary>The accuracy section's paragraphs.</summary>
    public virtual IReadOnlyList<string> Accuracy { get; } =
    [
        "Arithmetic uses 64-bit floating point numbers, about 15 to 16 significant digits.",
        "Formulas with a closed form (means, variances, probabilities) agree with high-precision reference values "
            + "to a relative error of 10⁻¹² or better.",
        "The Student t quantile has no closed form; it agrees with high-precision reference values to a relative "
            + "error of 10⁻¹⁰ or better.",
        "The normal cumulative distribution function Φ has no closed form either; its smaller tail agrees with "
            + "high-precision reference values to a relative error of 10⁻¹³ or better down to about 10⁻³⁰⁰. Readouts "
            + "show a p-value below 10⁻⁹⁹ as \"< 1e−99\".",
        "Readouts show 4 significant digits.",
        "The same link on two devices: the random bits are identical everywhere. Functions such as logarithms can "
            + "differ in the last digit between devices, so a reported value may differ by up to one part in 10⁹. "
            + "Very rarely an observation lands within rounding distance of a bin edge or a step of a discrete "
            + "distribution, and a count differs by one.",
        "Quant's automated tests check the generator against its published reference outputs, the formulas against "
            + "known values, and the sample statistics against theory over many simulated runs.",
    ];

    // What we do not claim.

    /// <summary>Heading of the limits section.</summary>
    public virtual string NotClaimedHeading => "What we do not claim";

    /// <summary>The limits section's paragraphs.</summary>
    public virtual IReadOnlyList<string> NotClaimed { get; } =
    [
        "A sample is not the distribution. Differences between sample and theory are real and expected; they shrink "
            + "roughly like 1/√n but never vanish.",
        "Pseudo-random is not random. The numbers behave like independent random draws for the purposes of these "
            + "labs; they are not secret, not unpredictable, and not for cryptography or gambling.",
        "Same version, same numbers. Results are reproducible within one engine version; a new version may produce "
            + "a different sample from the same link.",
        "Models are not the world. The distributions and models in Quant are idealisations; real data rarely follow "
            + "them exactly.",
    ];

    // References.

    /// <summary>Heading of the references.</summary>
    public virtual string ReferencesHeading => "References";

    /// <summary>The references, in citation form.</summary>
    public virtual IReadOnlyList<string> References { get; } =
    [
        "D. Blackman, S. Vigna, \"Scrambled linear pseudorandom number generators\", ACM TOMS 47(4), 2021 "
            + "(preprint 2018), reference code at prng.di.unimi.it.",
        "G. L. Steele Jr., D. Lea, C. H. Flood, \"Fast splittable pseudorandom number generators\", OOPSLA 2014.",
        "M. J. Wichura, \"Algorithm AS 241: The percentage points of the normal distribution\", Applied Statistics "
            + "37(3), 1988.",
        "W. J. Cody, \"Rational Chebyshev approximations for the error function\", Mathematics of Computation 23, "
            + "1969.",
        "M. Abramowitz, I. A. Stegun (eds.), \"Handbook of Mathematical Functions\", National Bureau of Standards, "
            + "1964, formula 26.5.8.",
        "W. H. Press, S. A. Teukolsky, W. T. Vetterling, B. P. Flannery, \"Numerical Recipes\", 3rd edition, "
            + "Cambridge University Press, 2007, sections 5.2 and 9.4.",
        "B. P. Welford, \"Note on a method for calculating corrected sums of squares and products\", Technometrics "
            + "4(3), 1962.",
        "D. N. Joanes, C. A. Gill, \"Comparing measures of sample skewness and kurtosis\", Journal of the Royal "
            + "Statistical Society, Series D (The Statistician) 47(1), 1998.",
        "P. Pébay, \"Formulas for robust, one-pass parallel computation of covariances and arbitrary-order "
            + "statistical moments\", Sandia report SAND2008-6212, 2008.",
        "P. L'Ecuyer, R. Simard, \"TestU01: A C library for empirical testing of random number generators\", "
            + "ACM TOMS 33(4), 2007.",
    ];
}
