using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB03's UI strings (spec Q-014, "LAB03 copy"), verbatim: the page's title and description, the
/// explanation blocks, parameter labels and symbols, presets, Try this, readouts with their
/// tooltips for Z and raw means, axes, legend, the undefined reasons, the product-limit messages,
/// the work warning, the texts above the work-warning level (DEC-54) and the stage tag. Its
/// formulas are in <see cref="Formulas.Lab03Theory"/>; strings every lab shares are in
/// <see cref="LabText"/>.
/// </summary>
public class Lab03Text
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
        "Average a few draws from almost any distribution, again and again, and watch the averages pile up into a bell "
        + "curve - faster for some sources than for others.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "A. de Moivre, \"Approximatio ad summam terminorum binomii (a+b)ⁿ in seriem expansi\", privately printed, "
        + "London, 1733.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Abraham de Moivre, a French Protestant who had settled in London after leaving France, earned his living "
        + "by tutoring mathematics and solving problems for gamblers and insurers, and wrote The Doctrine of "
        + "Chances, the standard English book on probability. One problem resisted him: the chance that a few "
        + "thousand coin flips land heads within some range around half requires adding thousands of enormous "
        + "binomial terms, far beyond calculation by hand. He worked on it, on and off, for more than a decade.",
        "In 1733 he printed a short Latin paper, Approximatio ad summam terminorum binomii, An Approximation to "
        + "the Sum of the Terms of the Binomial, and gave it to friends. It showed that for many trials the "
        + "binomial probabilities follow a smooth bell-shaped curve, the one now called normal, whose width grows "
        + "with the square root of the number of trials, so that a sum of many terms becomes an area under the "
        + "curve. He added the result in English to the 1738 edition of his book.",
        "Laplace extended the result around 1810 from coin flips to sums of almost any independent quantities; "
        + "Lyapunov in 1901 and Lindeberg in 1922 proved it under general conditions, and Pólya named it the "
        + "central limit theorem in 1920. It is why averages of very different sources look normal once there are "
        + "enough draws. The lab averages draws from the source chosen, so a skewed or flat source can be watched "
        + "turning into a bell as the number of observations per replicate grows.",
    ];

    /// <summary>
    /// LAB03's paper section: the year 1733, the essay and de Moivre's 1733 paper, cited as plain
    /// text (DEC-418, DEC-421), the citation in Latin (spec Q-060, R9).
    /// </summary>
    public LabPaperEntry Paper => new(1733, PaperParagraphs, PaperCitation, CitationLanguage: "la");

    /// <summary>The work's language after its citation: "{lead} {citation} (in Latin)" (W2).</summary>
    public virtual string PaperLanguage => "in Latin";

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each replicate draws n observations from the source you choose and averages them. The large histogram collects "
        + "one value per replicate: its average, standardised as Z = √n·(x̄ − μ)/σ, so every source and every n share "
        + "one scale. The dashed curve is the standard normal density φ(z) that the central limit theorem predicts. "
        + "Choose Raw means to see the averages x̄ themselves against the normal curve N(μ, σ²/n): same replicates, "
        + "another scale. The smaller chart below is the source itself, so you can compare what goes in with what comes "
        + "out. On the right, the shape of the replicates sits next to the theory.";

    // Theory (formulas from Formulas.Lab03Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Take n independent draws from one distribution with mean μ and a finite standard deviation σ > 0, and average "
        + "them. Standardised as Z = √n·(x̄ − μ)/σ, the average has mean 0 and standard deviation 1 for every source "
        + "and every n. The central limit theorem says more: as n grows, the distribution of Z approaches the standard "
        + "normal N(0, 1).";

    /// <summary>The Theory paragraph on how fast Z looks normal (LAB03-4).</summary>
    public virtual string TheorySpeed =>
        "How quickly Z looks normal depends on the source and on n. A symmetric source such as the Uniform looks "
        + "bell-shaped after a few draws. A skewed one such as the Exponential, or a Poisson with a small rate, needs "
        + "many more: its skewness fades only like 1/√n. At n = 1 nothing is averaged, and the histogram is the "
        + "standardised source itself.";

    /// <summary>The Theory paragraph that the normal curve is a limit, not an exact fit.</summary>
    public virtual string TheoryNoExactPromise =>
        "The theorem describes a limit. At any finite n the normal curve is an approximation, never an exact fit - "
        + "except for a Normal source, whose averages are normal at every n.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas, the same for every source.</summary>
    public virtual IReadOnlyList<string> Theory => [TheorySpeed, TheoryNoExactPromise];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Even when Z is very close to normal, the bars wobble around the curve: R replicates are a finite sample, and "
        + "the wobble shrinks only like 1/√R.",
        "A discrete source gives a lattice of possible averages. The bars stand on that lattice and never become a "
        + "smooth curve, although their outline approaches φ(z).",
        "The tails are the last part to fit. Far from 0, a skewed source's averages stay lopsided long after the middle "
        + "looks normal.",
        "The histogram covers Z from about −4 to 4. Replicates beyond it are counted in \"◂ below\" and \"above ▸\" and "
        + "in every readout, not dropped.",
        "Z and Raw means show the same replicates. The switch changes the scale, not the data.",
    ];

    // Presets.

    /// <summary>A preset's label, by its Q-013 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Bell curve",
        "flat" => "Flat",
        "waiting-times" => "Waiting times",
        "coin-flips" => "Coin flips",
        "rare-events" => "Rare events",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this.

    /// <summary>The title of a Try-this experiment, by its Q-013 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-drag-n" => "From skewed to bell",
        "try-normal-in" => "Normal in, normal out",
        "try-uniform-fast" => "Flat turns bell fast",
        "try-rare-events" => "n = 30 is not always enough",
        "try-raw-means" => "Averages narrow",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-013 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-drag-n" =>
            "Drag n slowly from 1 to 50. The lopsided Exponential histogram leans less and less and settles close to "
            + "the curve. Every replicate keeps its draws and only gains new ones.",
        "try-normal-in" =>
            "With a Normal source the histogram follows the curve already at n = 1. Drag n: the skewness and kurtosis "
            + "the theory predicts stay 0, because averages of normal draws are normal at every n.",
        "try-uniform-fast" =>
            "Drag n up from 1. A symmetric source with no long tail looks bell-shaped after only a few draws per "
            + "replicate, much sooner than the Exponential.",
        "try-rare-events" =>
            "Each replicate is 30 tosses of a coin that lands heads 1 time in 100, so most averages are 0 or 1/30. The "
            + "bars stand on a coarse lattice and lean hard to the right. The skewness the theory predicts, γ₁/√n, is "
            + "still about 1.8 at n = 30 - far from the normal's 0.",
        "try-raw-means" =>
            "Switch between Z and Raw means while n grows. The raw averages crowd ever closer around μ, with spread "
            + "σ/√n, while Z keeps one width. Standardising is what makes the shapes comparable.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>The source distribution's name in the segmented control.</summary>
    public virtual string DistributionName(Lab03Distribution distribution) => distribution switch
    {
        Lab03Distribution.Normal => "Normal",
        Lab03Distribution.Uniform => "Uniform",
        Lab03Distribution.Exponential => "Exponential",
        Lab03Distribution.Binomial => "Binomial",
        Lab03Distribution.Poisson => "Poisson",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <summary>A parameter's panel label, by its Q-013 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab03.DistributionId => "Distribution",
        Lab03.MuId => "Mean μ",
        Lab03.SigmaId => "Std. deviation σ",
        Lab03.AId => "Lower bound a",
        Lab03.BId => "Upper bound b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "Rate λ",
        Lab03.TrialsId => "Trials m",
        Lab03.ProbabilityId => "Success probability p",
        Lab03.ObservationsId => "Observations per replicate n",
        Lab03.ReplicatesId => "Replicates R",
        Lab03.ShowId => "Histogram shows",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Replicates R" is
    /// ("Replicates", "R") - so the markup can keep the symbol's case under a label whose case a
    /// token changes (spec Q-008); a label with no symbol has a null <c>Symbol</c>.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab03.DistributionId or Lab03.ShowId)
        {
            return (label, null);
        }

        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A numeric parameter's symbol, by its Q-013 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab03.MuId => "μ",
        Lab03.SigmaId => "σ",
        Lab03.AId => "a",
        Lab03.BId => "b",
        Lab03.ExponentialRateId or Lab03.PoissonRateId => "λ",
        Lab03.TrialsId => "m",
        Lab03.ProbabilityId => "p",
        Lab03.ObservationsId => "n",
        Lab03.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The show choice "Z".</summary>
    public const string ShowZ = "Z";

    /// <summary>The show choice "Raw means".</summary>
    public virtual string ShowMean => "Raw means";

    /// <summary>The name of a show choice in the segmented control.</summary>
    public virtual string ShowName(Lab03Show show) => show switch
    {
        Lab03Show.Z => ShowZ,
        Lab03Show.Mean => ShowMean,
        _ => throw Unknown(nameof(show), show),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42): <c>s</c> "Seed", <c>t</c> "Progress", <c>v</c>
    /// "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>,
    /// the parameter that applies under the parsed values (the caller resolves a shared key such
    /// as <c>lambda</c> to it).
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The product limit (DEC-59): a typed n or R that breaks n × R <= Lab03.WorkLimit.

    /// <summary>
    /// The message for a typed n above the product limit at <paramref name="replicates"/> (R):
    /// "n × R must be at most 2 000 000: with R = 4 000, n can be at most 500."
    /// </summary>
    public virtual string ObservationsLimitMessage(long replicates, long max) =>
        $"n × R must be at most {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: with R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"n can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The message for a typed R above the product limit at <paramref name="observations"/> (n):
    /// "n × R must be at most 2 000 000: with n = 500, R can be at most 4 000."
    /// </summary>
    public virtual string ReplicatesLimitMessage(long observations, long max) =>
        $"n × R must be at most {NumberFormat.Prose.Integer(Lab03.WorkLimit)}: with n = {NumberFormat.Prose.Integer(observations)}, "
        + $"R can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The product-limit message for a typed <paramref name="parameterId"/> (<c>n</c> or
    /// <c>reps</c>), naming <paramref name="otherSize"/>, the other size's current value, and
    /// <paramref name="max"/>, the largest value the typed one may take.
    /// </summary>
    public virtual string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab03.ObservationsId => ObservationsLimitMessage(otherSize, max),
        Lab03.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="observations"/> (n) and <paramref name="replicates"/>
    /// (R): "n × R = 500 000 draws", "n × R = 2.0 M draws", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"n × R = {NumberFormat.Prose.WorkTotal(observations * replicates)} draws";
    }

    // Undefined readouts (DEC-60).

    /// <summary>The reason when every replicate mean is equal.</summary>
    public virtual string NoSpreadReason => "Undefined - all replicate means are equal.";

    /// <summary>
    /// Why an empirical readout has no value: "Needs at least 1 replicate.", "Needs at least 3
    /// replicates.", and for <see cref="NoSpread"/> "Undefined - all replicate means are equal.".
    /// </summary>
    public virtual string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => "Needs at least 1 replicate.",
        NeedsAtLeastObservations needs => $"Needs at least {NumberFormat.Prose.Integer(needs.Count)} replicates.",
        NoSpread => NoSpreadReason,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Legend.

    /// <summary>Z view: the bars.</summary>
    public virtual string LegendZBars => "Standardised means Z (filled bars)";

    /// <summary>Z view: the curve.</summary>
    public virtual string LegendZCurve => "Normal curve φ(z) (dashed)";

    /// <summary>Raw view: the bars.</summary>
    public virtual string LegendRawBars => "Replicate means x̄ (filled bars)";

    /// <summary>Raw view: the curve.</summary>
    public virtual string LegendRawCurve => "Normal curve N(μ, σ²/n) (dashed)";

    /// <summary>The Source chart for a continuous source.</summary>
    public virtual string LegendSourceDensity => "Source density (dashed)";

    /// <summary>The Source chart for a discrete source.</summary>
    public virtual string LegendSourceMass => "Source probability (outlined markers)";

    /// <summary>The histogram bars' legend entry for <paramref name="show"/>.</summary>
    public virtual string LegendBars(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZBars,
        Lab03Show.Mean => LegendRawBars,
        _ => throw Unknown(nameof(show), show),
    };

    /// <summary>The normal curve's legend entry for <paramref name="show"/>.</summary>
    public virtual string LegendCurve(Lab03Show show) => show switch
    {
        Lab03Show.Z => LegendZCurve,
        Lab03Show.Mean => LegendRawCurve,
        _ => throw Unknown(nameof(show), show),
    };

    /// <summary>The Source chart's legend entry: outlined markers when discrete, else dashed.</summary>
    public virtual string LegendSource(bool isDiscrete) => isDiscrete ? LegendSourceMass : LegendSourceDensity;

    // The charts' text alternatives (A11Y-05; spec Q-014, Accessible names and Summary).

    /// <summary>The main chart's accessible name under Z.</summary>
    public virtual string ZChartLabel => "Histogram of the standardised means Z with the normal curve";

    /// <summary>The main chart's accessible name under raw means.</summary>
    public virtual string RawChartLabel => "Histogram of the replicate means x̄ with the normal curve";

    /// <summary>The Source chart's accessible name for a continuous source.</summary>
    public virtual string SourceDensityChartLabel => "Density of the source distribution";

    /// <summary>The Source chart's accessible name for a discrete source.</summary>
    public virtual string SourceMassChartLabel => "Probabilities of the source distribution";

    /// <summary>The canvas's accessible name: it draws both charts, in either view.</summary>
    public virtual string CanvasLabel => "Histogram of the replicate means and the source distribution";

    /// <summary>The main chart's accessible name for <paramref name="show"/>.</summary>
    public virtual string HistogramChartLabel(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZChartLabel,
        Lab03Show.Mean => RawChartLabel,
        _ => throw Unknown(nameof(show), show),
    };

    /// <summary>The Source chart's accessible name: probabilities when discrete, else density.</summary>
    public virtual string SourceChartLabel(bool isDiscrete) => isDiscrete ? SourceMassChartLabel : SourceDensityChartLabel;

    /// <summary>
    /// The summary sentence of the stage (<c>#lab03-summary</c>): "Histogram of 0 / 4 000
    /// replicates, each the average of 5 draws from the Exponential distribution: the standardised
    /// means Z as filled bars, the standard normal density φ(z) as a dashed curve; below, the
    /// source's density as a dashed curve."; at n = 1 "each a single draw".
    /// </summary>
    public virtual string ChartSummary(Lab03Distribution distribution, long r, long replicates, long n, Lab03Show show)
    {
        var draws = n == 1 ? "each a single draw" : $"each the average of {NumberFormat.Prose.Integer(n)} draws";
        var bars = show == Lab03Show.Mean ? "the replicate means x̄" : "the standardised means Z";
        var curve = show == Lab03Show.Mean ? "the normal density N(μ, σ²/n)" : "the standard normal density φ(z)";
        var source = IsDiscrete(distribution) ? "probabilities as outlined markers" : "density as a dashed curve";
        return $"Histogram of {NumberFormat.Prose.Progress(r, replicates)} replicates, {draws} from the "
            + $"{DistributionName(distribution)} distribution: {bars} as filled bars, {curve} as a dashed curve; "
            + $"below, the source's {source}.";
    }

    // The phone strip (under 768 px): Replicates r / R, then the standard deviation pair, then the
    // skewness pair; the mean stays in the full card.

    /// <summary>The strip's standard-deviation pair under Z: "SD Z | 1".</summary>
    public virtual string StripZStandardDeviation => "SD Z | 1";

    /// <summary>The strip's skewness pair under Z: "Skew Z | γ₁/√n".</summary>
    public virtual string StripZSkewness => "Skew Z | γ₁/√n";

    /// <summary>The strip's standard-deviation pair under raw means: "SD x̄ | σ/√n".</summary>
    public virtual string StripRawStandardDeviation => "SD x̄ | σ/√n";

    /// <summary>The strip's skewness pair under raw means: "Skew x̄ | γ₁/√n".</summary>
    public virtual string StripRawSkewness => "Skew x̄ | γ₁/√n";

    /// <summary>The strip's standard-deviation pair label for <paramref name="show"/>.</summary>
    public virtual string StripStandardDeviation(Lab03Show show) =>
        show == Lab03Show.Mean ? StripRawStandardDeviation : StripZStandardDeviation;

    /// <summary>The strip's skewness pair label for <paramref name="show"/>.</summary>
    public virtual string StripSkewness(Lab03Show show) => show == Lab03Show.Mean ? StripRawSkewness : StripZSkewness;

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only, in
    /// <paramref name="show"/>'s names: "4 000 / 4 000 replicates. Mean of Z 0.01234, E[Z] 0.
    /// Std. deviation of Z 0.9876, √Var[Z] 1.000. Skewness of Z 1.987, γ₁/√n 2.000. Excess
    /// kurtosis of Z 5.876, γ₂/n 6.000." An undefined value reads "—".
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab03Snapshot snapshot, long replicates, Lab03Show show)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var raw = show == Lab03Show.Mean;
        string Spoken(Lab03Readout readout) =>
            Lab03ReadoutRoll.TargetOf(readout, snapshot, show) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{(raw ? RawMean : ZMean)} {Spoken(Lab03Readout.Mean)}, "
            + $"{(raw ? RawMeanTheory : ZMeanTheory)} {Spoken(Lab03Readout.MeanTheory)}. "
            + $"{(raw ? RawStandardDeviation : ZStandardDeviation)} {Spoken(Lab03Readout.StandardDeviation)}, "
            + $"{(raw ? RawStandardDeviationTheory : ZStandardDeviationTheory)} {Spoken(Lab03Readout.StandardDeviationTheory)}. "
            + $"{(raw ? RawSkewness : ZSkewness)} {Spoken(Lab03Readout.Skewness)}, {SkewnessTheory} {Spoken(Lab03Readout.SkewnessTheory)}. "
            + $"{(raw ? RawExcessKurtosis : ZExcessKurtosis)} {Spoken(Lab03Readout.ExcessKurtosis)}, "
            + $"{ExcessKurtosisTheory} {Spoken(Lab03Readout.ExcessKurtosisTheory)}.";
    }

    private static bool IsDiscrete(Lab03Distribution distribution) =>
        distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson;

    // Readouts: names and tooltips (DEC-60).

    /// <summary>Readout "Replicates".</summary>
    public virtual string Replicates => "Replicates";

    /// <summary>Tooltip of "Replicates".</summary>
    public virtual string ReplicatesTooltip => "Replicates computed so far, out of R. Each is the average of n draws.";

    /// <summary>The progress readout with its unit: "1 200 / 4 000 replicates".</summary>
    public virtual string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + (total == 1 ? " replicate" : " replicates");

    /// <summary>Z mode: readout "Mean of Z".</summary>
    public virtual string ZMean => "Mean of Z";

    /// <summary>Tooltip of "Mean of Z".</summary>
    public virtual string ZMeanTooltip => "Average of the Z values so far.";

    /// <summary>Z mode: the theory of the mean, "E[Z]" (= 0).</summary>
    public const string ZMeanTheory = "E[Z]";

    /// <summary>Tooltip of "E[Z]".</summary>
    public virtual string ZMeanTheoryTooltip => "Z is standardised, so its mean is 0 for every source and n.";

    /// <summary>Z mode: readout "Std. deviation of Z".</summary>
    public virtual string ZStandardDeviation => "Std. deviation of Z";

    /// <summary>Tooltip of "Std. deviation of Z".</summary>
    public virtual string ZStandardDeviationTooltip => "Spread of the Z values so far, dividing by r − 1.";

    /// <summary>Z mode: the theory of the standard deviation, "√Var[Z]" (= 1).</summary>
    public const string ZStandardDeviationTheory = "√Var[Z]";

    /// <summary>Tooltip of "√Var[Z]".</summary>
    public virtual string ZStandardDeviationTheoryTooltip => "Z is standardised, so its standard deviation is 1.";

    /// <summary>Z mode: readout "Skewness of Z".</summary>
    public virtual string ZSkewness => "Skewness of Z";

    /// <summary>Tooltip of "Skewness of Z".</summary>
    public virtual string ZSkewnessTooltip =>
        "How lopsided the Z values are: 0 for a symmetric shape, positive when the right tail is longer.";

    /// <summary>Z mode: readout "Excess kurtosis of Z".</summary>
    public virtual string ZExcessKurtosis => "Excess kurtosis of Z";

    /// <summary>Tooltip of "Excess kurtosis of Z".</summary>
    public virtual string ZExcessKurtosisTooltip =>
        "How heavy the tails of the Z values are compared with a normal, which has 0.";

    /// <summary>The theory of the skewness in both modes, "γ₁/√n".</summary>
    public const string SkewnessTheory = "γ₁/√n";

    /// <summary>Tooltip of "γ₁/√n".</summary>
    public virtual string SkewnessTheoryTooltip =>
        "The source's skewness divided by √n: the exact skewness of Z, shrinking towards the normal's 0.";

    /// <summary>The theory of the excess kurtosis in both modes, "γ₂/n".</summary>
    public const string ExcessKurtosisTheory = "γ₂/n";

    /// <summary>Tooltip of "γ₂/n".</summary>
    public virtual string ExcessKurtosisTheoryTooltip =>
        "The source's excess kurtosis divided by n: the exact value for Z, shrinking towards the normal's 0.";

    /// <summary>Raw mode: readout "Mean of x̄".</summary>
    public virtual string RawMean => "Mean of x̄";

    /// <summary>Tooltip of "Mean of x̄".</summary>
    public virtual string RawMeanTooltip => "Average of the replicate means x̄ so far.";

    /// <summary>Raw mode: the theory of the mean, "Mean E[X]" (as LAB01's).</summary>
    public virtual string RawMeanTheory => "Mean E[X]";

    /// <summary>Tooltip of "Mean E[X]" (as LAB01's).</summary>
    public virtual string RawMeanTheoryTooltip => "The mean the distribution predicts - the long-run average.";

    /// <summary>Raw mode: readout "Std. deviation of x̄".</summary>
    public virtual string RawStandardDeviation => "Std. deviation of x̄";

    /// <summary>Tooltip of "Std. deviation of x̄".</summary>
    public virtual string RawStandardDeviationTooltip => "Spread of the replicate means x̄ so far, dividing by r − 1.";

    /// <summary>Raw mode: the theory of the standard deviation, "Standard error σ/√n".</summary>
    public virtual string RawStandardDeviationTheory => "Standard error σ/√n";

    /// <summary>Tooltip of "Standard error σ/√n".</summary>
    public virtual string RawStandardDeviationTheoryTooltip =>
        "The source's σ divided by √n: the typical spread of an average of n draws.";

    /// <summary>Raw mode: readout "Skewness of x̄".</summary>
    public virtual string RawSkewness => "Skewness of x̄";

    /// <summary>Tooltip of "Skewness of x̄".</summary>
    public virtual string RawSkewnessTooltip =>
        "How lopsided the replicate means x̄ are: 0 for a symmetric shape, positive when the right tail is longer. "
        + "Standardising does not change the shape, so this equals the skewness of Z.";

    /// <summary>Raw mode: readout "Excess kurtosis of x̄".</summary>
    public virtual string RawExcessKurtosis => "Excess kurtosis of x̄";

    /// <summary>Tooltip of "Excess kurtosis of x̄".</summary>
    public virtual string RawExcessKurtosisTooltip =>
        "How heavy the tails of the replicate means x̄ are compared with a normal, which has 0. "
        + "Standardising does not change the shape, so this equals the excess kurtosis of Z.";

    /// <summary>Readout "Below range".</summary>
    public virtual string BelowRange => "Below range";

    /// <summary>Tooltip of "Below range".</summary>
    public virtual string BelowRangeTooltip =>
        "Replicates left of the first bar. They count in every readout but are not drawn.";

    /// <summary>Readout "Above range".</summary>
    public virtual string AboveRange => "Above range";

    /// <summary>Tooltip of "Above range".</summary>
    public virtual string AboveRangeTooltip =>
        "Replicates right of the last bar. They count in every readout but are not drawn.";

    // Axes.

    /// <summary>The Z histogram's x-axis label.</summary>
    public virtual string ZAxisX => "Standardised mean Z";

    /// <summary>The raw histogram's x-axis label.</summary>
    public virtual string RawAxisX => "Replicate mean x̄";

    /// <summary>The histogram's y-axis label in both modes.</summary>
    public virtual string HistogramAxisY => "Density";

    /// <summary>The Source chart's x-axis label.</summary>
    public virtual string SourceAxisX => "Value x";

    /// <summary>The Source chart's y-axis label for a continuous source.</summary>
    public virtual string SourceAxisYDensity => "Density";

    /// <summary>The Source chart's y-axis label for a discrete source.</summary>
    public virtual string SourceAxisYProbabilityMass => "Probability mass";

    /// <summary>The histogram's x-axis label for <paramref name="show"/>.</summary>
    public virtual string HistogramAxisX(Lab03Show show) => show switch
    {
        Lab03Show.Z => ZAxisX,
        Lab03Show.Mean => RawAxisX,
        _ => throw Unknown(nameof(show), show),
    };

    /// <summary>The Source chart's y-axis label: probability mass when discrete, else density.</summary>
    public virtual string SourceAxisY(bool isDiscrete) => isDiscrete ? SourceAxisYProbabilityMass : SourceAxisYDensity;

    // The stage tag (DEC-44, DEC-46), with LAB03's unit: the module fills {0} with the prefix and
    // {1} with the progress, the replicates shown.

    /// <summary>The preview tag at 768 px and up: "Preview: first {0} of {1} replicates".</summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} replicates";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
