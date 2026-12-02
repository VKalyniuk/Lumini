using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB01's UI strings (spec Q-006, "LAB01 copy"), verbatim: the page's description, the
/// explanation blocks, parameter labels and symbols, presets, Try this, and readouts with their
/// tooltips. The page's title and question are in <see cref="CatalogueText"/>; the chart's
/// accessible name and axis titles are in <see cref="Lab01ChartText"/>. Its formulas are in
/// <see cref="Formulas"/>; strings every lab shares are in <see cref="LabText"/>. The class is
/// English; a translation is a subclass that overrides every virtual member (spec Q-059, R11;
/// spec Q-060, R1).
/// </summary>
public class Lab01Text
{
    /// <summary>
    /// How assistive technology reads a value in E notation with a positive exponent: {0} the
    /// mantissa as <see cref="NumberFormat.Real"/> writes it, {1} the exponent; no "plus" word
    /// (DEC-57, DEC-446; spec Q-061, R1).
    /// </summary>
    public virtual string PowerOfTenSpoken => "{0} times 10 to the power {1}";

    /// <summary>
    /// <see cref="PowerOfTenSpoken"/> for a negative exponent: {1} is the exponent without its
    /// sign, which the template says in words.
    /// </summary>
    public virtual string NegativePowerOfTenSpoken => "{0} times 10 to the power minus {1}";

    /// <summary>The templates <see cref="NumberFormat.RealSpoken"/> reads this lab's E notation with.</summary>
    public SpokenPowers Powers => new(PowerOfTenSpoken, NegativePowerOfTenSpoken);

    /// <summary>The page's meta description.</summary>
    public virtual string Description =>
        "Draw a sample from a distribution and watch how it approaches the distribution's shape.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>
    /// The work's citation under the essay, plain text, no link (DEC-418); kept as published in
    /// every language (DEC-445).
    /// </summary>
    public const string PaperCitation =
        "K. Pearson, \"Contributions to the mathematical theory of evolution. II. Skew variation in homogeneous "
        + "material\", Philosophical Transactions of the Royal Society of London A 186, 1895.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "In the late nineteenth century the normal curve was taken as the shape of almost every set of "
        + "measurements, from the heights of soldiers to the errors of astronomers. Biologists gathering data on "
        + "evolution, such as Walter Weldon with his measurements of crabs from the Bay of Naples, kept finding "
        + "counts that were lopsided or had two humps, which the normal curve could not describe. Karl Pearson, a "
        + "mathematician at University College London, took up the problem in a series of memoirs he called "
        + "Contributions to the Mathematical Theory of Evolution.",
        "The second memoir, of 1895, proposed a family of curves wide enough to fit skewed data as well as "
        + "symmetric. Each curve is chosen by matching a few summary numbers of the sample - its mean, its spread "
        + "and its lopsidedness - and Pearson sorted the curves into types by the shapes they take. He fitted them "
        + "to observed frequency tables, drawn as bars over intervals, and set each curve against its bars. In a "
        + "footnote he explained that he had introduced the word histogram in his lectures for exactly this kind of "
        + "chart.",
        "The Pearson curves spread quickly through biology and later economics, and the method of moments he used "
        + "to choose them stayed in use for decades, although Ronald Fisher later showed that maximum likelihood "
        + "usually picks the parameters better. The question underneath - how closely a sample's bars follow a "
        + "curve - led Pearson in 1900 to the chi-squared test of fit. In the lab, a larger sample from the chosen "
        + "distribution shows the bars of the histogram settling onto the curve drawn over them.",
    ];

    /// <summary>
    /// LAB01's paper section: the year 1895, the essay and Pearson's 1895 memoir on skew variation, cited as plain
    /// text (DEC-418, DEC-421).
    /// </summary>
    public LabPaperEntry Paper => new(1895, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "The lab draws observations one at a time from the distribution you choose, and each one drops into its bar of "
        + "the histogram. The theory is drawn over it: a dashed density curve for a continuous distribution, or outlined "
        + "markers for the probability of each value of a discrete one. With Density on the y-axis, bar areas are "
        + "comparable with the area under the curve; with Frequency, each bar is the share of observations in it. "
        + "Values beyond the drawn range are counted in \"below\" and \"above\", not dropped. The strip under the chart "
        + "shows the last 60 observations on a number line, newest highlighted. On the right, each sample statistic "
        + "sits next to the value the theory predicts.";

    // Theory.

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Each observation is drawn independently from the same distribution. The sample statistics on the right "
        + "estimate the distribution's mean and variance, and get closer to them as the sample grows.";

    /// <summary>The Theory text for <paramref name="distribution"/>; its formulas come from <see cref="Formulas.For"/>.</summary>
    public virtual string Theory(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal =>
            "The bell curve: values cluster symmetrically around the mean μ, with spread σ. It appears "
            + "whenever many small independent effects add up.",
        Lab01Distribution.Uniform => "Every value between a and b is equally likely; nothing outside can occur.",
        Lab01Distribution.Exponential =>
            "The waiting time until the next event when events happen at a constant average rate λ. Short waits "
            + "are most common, but long ones do happen, which makes the shape skewed to the right.",
        Lab01Distribution.Binomial =>
            "The number of successes in m independent trials, each succeeding with probability p - for example heads "
            + "in m coin flips.",
        Lab01Distribution.Poisson =>
            "The number of rare, independent events in a fixed interval when they occur at an average rate λ - "
            + "for example calls per minute.",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    // Try this.

    /// <summary>The title of a Try-this experiment, by its Q-005 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-small-sample" => "Small samples are noisy",
        "try-large-sample" => "More data, closer fit",
        "try-bins" => "Bins change the picture",
        "try-shift-scale" => "Same draws, new parameters",
        "try-binomial-shape" => "A count that looks Normal",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>The instruction of a Try-this experiment, by its Q-005 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-small-sample" =>
            "Press New seed a few times: the shape jumps around from sample to sample, although the distribution never changes.",
        "try-large-sample" =>
            "Play at 64x and watch the bars settle onto the curve while the gap between x̄ and E[X] shrinks.",
        "try-bins" =>
            "Drag Bins from 10 to 100: the same data look smooth, then jagged - only the drawing changed, not the sample.",
        "try-shift-scale" =>
            "Drag μ and the whole histogram slides without changing shape; drag σ and it stretches around μ "
            + "- every observation is the same draw, rescaled.",
        "try-binomial-shape" =>
            "Now drag p towards 0.02 and watch the symmetric bell become skewed and pile up near 0.",
        _ => throw Unknown(nameof(id), id),
    };

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "A finite sample never matches the curve exactly. The gaps are large for small samples and shrink roughly like "
        + "1/√n, so they never vanish completely.",
        "The picture depends on the bins: too few hide the shape, too many make noise look like structure. The data are "
        + "the same either way.",
        "The bars do not always span the whole distribution. Where the distribution has a hard edge, the bars stop at "
        + "that edge: 0 for the Exponential, a and b for the Uniform. Elsewhere they stop at the 0.1% and 99.9% points. "
        + "So the bars hold the central 99.8% of a Normal, all of a Uniform and 99.9% of an Exponential. For a discrete "
        + "distribution there is one bar per value from its 0.05% to its 99.95% point, which holds at least 99.9% of the "
        + "probability. Observations outside the bars are not dropped: they are counted in \"◂ below\" and "
        + "\"above ▸\" and still count in the totals.",
        "The numbers come from a pseudo-random generator: they behave like random draws, but the same seed always gives "
        + "the same sample, which is what makes a link reproducible.",
        "Real data rarely follow any of these five distributions exactly; they are models, not descriptions of the world.",
    ];

    // Parameters.

    /// <summary>The distribution's name in the segmented control.</summary>
    public virtual string DistributionName(Lab01Distribution distribution) => distribution switch
    {
        Lab01Distribution.Normal => "Normal",
        Lab01Distribution.Uniform => "Uniform",
        Lab01Distribution.Exponential => "Exponential",
        Lab01Distribution.Binomial => "Binomial",
        Lab01Distribution.Poisson => "Poisson",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <summary>A parameter's panel label, by its Q-005 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab01.DistributionId => "Distribution",
        Lab01.MuId => "Mean μ",
        Lab01.SigmaId => "Std. deviation σ",
        Lab01.AId => "Lower bound a",
        Lab01.BId => "Upper bound b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "Rate λ",
        Lab01.TrialsId => "Trials m",
        Lab01.ProbabilityId => "Success probability p",
        Lab01.SampleSizeId => "Sample size n",
        Lab01.BinsId => "Bins",
        Lab01.YAxisId => "Y-axis",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Mean μ" is ("Mean", "μ") - so
    /// the markup can keep the symbol's case under a label whose case a token changes (spec Q-008:
    /// an uppercased μ reads as M, σ as Σ); a label with no symbol has a null <c>Symbol</c>.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab01.DistributionId or Lab01.YAxisId or Lab01.BinsId)
        {
            return (label, null);
        }

        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A numeric parameter's symbol, by its Q-005 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab01.MuId => "μ",
        Lab01.SigmaId => "σ",
        Lab01.AId => "a",
        Lab01.BId => "b",
        Lab01.ExponentialRateId or Lab01.PoissonRateId => "λ",
        Lab01.TrialsId => "m",
        Lab01.ProbabilityId => "p",
        Lab01.SampleSizeId => "n",
        Lab01.BinsId => "Bins",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The y-axis choice "Density".</summary>
    public virtual string YAxisDensity => "Density";

    /// <summary>The y-axis choice "Frequency".</summary>
    public virtual string YAxisFrequency => "Frequency";

    /// <summary>The y-axis of a discrete distribution, shown but not selectable.</summary>
    public virtual string YAxisProbabilityMass => "Probability mass";

    // Presets.

    /// <summary>A preset's label, by its Q-005 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Bell curve",
        "flat" => "Flat",
        "waiting-times" => "Waiting times",
        "coin-flips" => "Coin flips",
        "rare-events" => "Rare events",
        _ => throw Unknown(nameof(id), id),
    };

    // Readouts: names and tooltips (UX-40..43).

    /// <summary>Readout "Observations".</summary>
    public virtual string Observations => "Observations";

    /// <summary>Tooltip of "Observations".</summary>
    public virtual string ObservationsTooltip => "Observations drawn so far, out of the sample size n.";

    /// <summary>Readout "Sample mean x̄".</summary>
    public virtual string SampleMean => "Sample mean x̄";

    /// <summary>Tooltip of the sample mean.</summary>
    public virtual string SampleMeanTooltip => "Average of the observations drawn so far.";

    /// <summary>Readout "Mean E[X]".</summary>
    public virtual string Mean => "Mean E[X]";

    /// <summary>Tooltip of the mean.</summary>
    public virtual string MeanTooltip => "The mean the distribution predicts - the long-run average.";

    /// <summary>The difference "x̄ − E[X]".</summary>
    public const string MeanDifference = "x̄ − E[X]";

    /// <summary>Readout "Sample variance s²".</summary>
    public virtual string SampleVariance => "Sample variance s²";

    /// <summary>Tooltip of the sample variance.</summary>
    public virtual string SampleVarianceTooltip => "Average squared distance from x̄, dividing by k − 1.";

    /// <summary>Readout "Variance Var[X]".</summary>
    public virtual string Variance => "Variance Var[X]";

    /// <summary>Tooltip of the variance.</summary>
    public virtual string VarianceTooltip => "The spread the distribution predicts.";

    /// <summary>The difference "s² − Var[X]".</summary>
    public const string VarianceDifference = "s² − Var[X]";

    /// <summary>The phone readout strip's mean pair "x̄ | E[X]".</summary>
    public const string StripMean = "x̄ | E[X]";

    /// <summary>The phone readout strip's variance pair "s² | Var[X]".</summary>
    public const string StripVariance = "s² | Var[X]";

    /// <summary>Readout "Sample std. deviation s".</summary>
    public virtual string SampleStandardDeviation => "Sample std. deviation s";

    /// <summary>Readout "Std. deviation √Var[X]".</summary>
    public virtual string StandardDeviation => "Std. deviation √Var[X]";

    /// <summary>Tooltip of both standard deviations.</summary>
    public virtual string StandardDeviationTooltip => "Square root of the variance, in the same units as the data.";

    /// <summary>Readout "Below range".</summary>
    public virtual string BelowRange => "Below range";

    /// <summary>Tooltip of "Below range".</summary>
    public virtual string BelowRangeTooltip =>
        "Observations smaller than the first bar. They are counted in every share but not drawn.";

    /// <summary>Readout "P(X below range)".</summary>
    public virtual string ProbabilityBelowRange => "P(X below range)";

    /// <summary>Tooltip of "P(X below range)".</summary>
    public virtual string ProbabilityBelowRangeTooltip => "Probability that a value falls below the first bar.";

    /// <summary>Readout "Above range".</summary>
    public virtual string AboveRange => "Above range";

    /// <summary>Tooltip of "Above range".</summary>
    public virtual string AboveRangeTooltip =>
        "Observations larger than the last bar. They are counted in every share but not drawn.";

    /// <summary>Readout "P(X above range)".</summary>
    public virtual string ProbabilityAboveRange => "P(X above range)";

    /// <summary>Tooltip of "P(X above range)".</summary>
    public virtual string ProbabilityAboveRangeTooltip => "Probability that a value falls above the last bar.";

    /// <summary>The progress readout with its unit: "0 / 5 000 observations".</summary>
    public virtual string ObservationsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " observation" : " observations");

    // The progress with its unit inside the summary sentence, grouped for the body face (DEC-183).
    private static string ObservationsProse(long k, long n) =>
        NumberFormat.Prose.Progress(k, n) + (n == 1 ? " observation" : " observations");

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "2 500 / 5 000
    /// observations. Sample mean x̄ 0.01234, Mean E[X] 0.000. Sample variance s² 0.9876, Variance
    /// Var[X] 1.000." An undefined sample statistic reads "—".
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab01Snapshot snapshot, long sampleSize)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var statistics = snapshot.Statistics;
        var theory = snapshot.Theory;
        return $"{ObservationsProgress(snapshot.Progress, sampleSize)}. "
            + $"{SampleMean} {NumberFormat.EstimateSpoken(statistics.Mean, Powers)}, {Mean} {NumberFormat.RealSpoken(theory.Mean, Powers)}. "
            + $"{SampleVariance} {NumberFormat.EstimateSpoken(statistics.Variance, Powers)}, {Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}.";
    }

    // The stage's text alternative (A11Y-05); the chart's accessible name and axis titles are in
    // Lab01ChartText (spec Q-059, R16).

    /// <summary>
    /// The summary sentence of the chart: "Histogram of 0 / 5 000 observations from the Normal
    /// distribution: the sample as filled bars, the theory as a dashed density curve."; a discrete
    /// distribution's theory is "outlined markers of the probability of each value".
    /// </summary>
    public virtual string ChartSummary(Lab01Distribution distribution, long k, long n)
    {
        var theory = distribution is Lab01Distribution.Binomial or Lab01Distribution.Poisson
            ? "outlined markers of the probability of each value"
            : "a dashed density curve";
        return $"Histogram of {ObservationsProse(k, n)} from the {DistributionName(distribution)} distribution: "
            + $"the sample as filled bars, the theory as {theory}.";
    }

    /// <summary>
    /// The preview tag at 768 px and up, a template the stage module fills with N ({0}) and k
    /// ({1}): "Preview: first {0} of {1} observations"; the narrow one is
    /// <see cref="LabText.PreviewTagNarrow"/> (spec Q-060, R2).
    /// </summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} observations";

    /// <summary>
    /// The label of a rejected parameter key (ENG-42): the panel label of <paramref name="parameterId"/>,
    /// the parameter that applies under the parsed values (the caller resolves a shared key such as
    /// <c>lambda</c> to it). The keys every lab shares - <c>s</c>, <c>t</c>, <c>v</c> - are labelled
    /// by the link-notice helper from <see cref="LabText"/> (spec Q-060, R2), not here.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        "s" or "t" or "v" => throw Unknown(nameof(key), key),
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
