using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB02's UI strings (spec Q-011, "LAB02 copy"), verbatim: the page's title and description, the
/// explanation blocks, parameter labels and symbols, presets, Try this, readouts with their
/// tooltips, axes, legend, the Error chart's messages, the work warning and the texts above the
/// work-warning level (DEC-54). Its formulas are in <see cref="Formulas"/>; strings every lab
/// shares are in <see cref="LabText"/>.
/// </summary>
public class Lab02Text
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
        "Watch running averages of random draws settle on the true mean, see how fast the error shrinks, and meet a "
        + "distribution where they never settle.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "J. Bernoulli, \"Ars conjectandi\", Thurneysen, Basel, 1713.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Games of chance gave probability its first calculations in the seventeenth century, through Pascal, "
        + "Fermat and Huygens, but in a game the chances are known in advance: a fair die shows each face equally "
        + "often. Jakob Bernoulli, professor of mathematics at Basel, asked the reverse question, which matters for "
        + "nearly everything outside games: when the chances are unknown, as for the weather or the length of a "
        + "life, can they be learned from how often something has happened before?",
        "His answer, which he said he had pondered for twenty years, appeared in Ars conjectandi, The Art of "
        + "Conjecturing, printed in 1713, eight years after his death and seen through the press by his nephew "
        + "Nicolaus. Its fourth part proves that as the number of trials grows, the share of successes comes as "
        + "close as one likes to the true chance, with a probability as near to certainty as one likes. Bernoulli "
        + "did not stop at the limit: he worked out how many trials would be enough for a given closeness and "
        + "certainty, and found the number uncomfortably large.",
        "Poisson gave the result the name law of large numbers in the 1830s, and Chebyshev, Markov and Kolmogorov "
        + "later proved it under ever weaker conditions. The law is why an average of many draws can be trusted at "
        + "all, and also why it can fail: it needs the distribution to have a mean, which the Cauchy distribution "
        + "does not. The lab plots the running means of many sequences of draws, so the band can be seen tightening "
        + "around the mean while the Cauchy averages never settle.",
    ];

    /// <summary>
    /// LAB02's paper section: the year 1713, the essay and Bernoulli's Ars conjectandi, cited as plain
    /// text (DEC-418, DEC-421), the citation in Latin (spec Q-060, R9).
    /// </summary>
    public LabPaperEntry Paper => new(1713, PaperParagraphs, PaperCitation, CitationLanguage: "la");

    /// <summary>The work's language after its citation: "{lead} {citation} (in Latin)" (W2).</summary>
    public virtual string PaperLanguage => "in Latin";

    /// <summary>The work is a book: the section reads "About the book" and "Book:" (spec Q-049, B2; DEC-422).</summary>
    public const bool PaperIsBook = true;

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each line is one sequence of independent draws from the distribution you choose. At every step k it shows the "
        + "average of the first k draws. The dashed horizontal line is the mean E[X] the distribution predicts, and the "
        + "shaded band around it shrinks like 1.96·σ/√k: for a normal source about 95 % of the averages sit inside it "
        + "at any k. The first sequence is highlighted; its numbers are on the right. The smaller chart below shows how "
        + "far each average is from E[X], on log-log axes, next to the reference line σ/√k.";

    // Theory (LAB02-2; formulas from Formulas.Lab02Theory).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "If the draws are independent and come from one distribution with a finite mean, their running average "
        + "converges to that mean as k grows - the law of large numbers. It says nothing about any single step: the "
        + "error can grow for a while before it shrinks again. When the variance is finite too, the typical error "
        + "falls like σ/√k, so four times as many draws halve it.";

    /// <summary>The Theory block's statement for Cauchy in place of its E[X] and σ formulas.</summary>
    public virtual string CauchyMomentsUndefined => "E[X] and σ are undefined.";

    /// <summary>The Theory block's Cauchy text.</summary>
    public virtual string CauchyText =>
        "The Cauchy distribution has no finite mean, so the law of large numbers does not apply: one extreme draw can "
        + "move the average at any time, however many draws came before. The average of k Cauchy draws has the same "
        + "distribution as a single draw, whatever k is.";

    /// <summary>
    /// The Theory block's paragraphs after the lead and the formulas for <paramref name="distribution"/>:
    /// none for a catalogue distribution; for Cauchy "E[X] and σ are undefined." and the Cauchy text.
    /// </summary>
    public virtual IReadOnlyList<string> Theory(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal or Lab02Distribution.Uniform or Lab02Distribution.Exponential
            or Lab02Distribution.Binomial or Lab02Distribution.Poisson => [],
        Lab02Distribution.Cauchy => [CauchyMomentsUndefined, CauchyText],
        _ => throw Unknown(nameof(distribution), distribution),
    };

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "The band is a normal approximation: for a skewed or discrete source its true coverage at a small k is not "
        + "exactly 95 %.",
        "The share inside the band varies from run to run; with 50 sequences it is usually within a few points of "
        + "95 %, not exactly 95 %.",
        "A log x-axis spreads out the early steps, where the averages move most.",
        "The band is about the averages at one k, not about whole paths: over a long run most paths leave it at some "
        + "point.",
    ];

    // Presets.

    /// <summary>A preset's label, by its Q-010 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "bell-curve" => "Bell curve",
        "waiting-times" => "Waiting times",
        "coin-flips" => "Coin flips",
        "rare-events" => "Rare events",
        "heavy-tails" => "Heavy tails",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this.

    /// <summary>The title of a Try-this experiment, by its Q-010 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-more-sequences" => "Most paths stay in the band",
        "try-long-run" => "The long run",
        "try-no-noise" => "No spread, no band",
        "try-cauchy" => "Averages that never settle",
        "try-one-sequence" => "One path wanders",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-010 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-more-sequences" =>
            "Close to 95 % of the 50 averages end inside the band. Press New seed a few times: the share moves, but "
            + "stays near 0.95.",
        "try-long-run" =>
            "On the Error chart the errors fall roughly along the σ/√k line: ten times as many draws cut them about "
            + "threefold.",
        "try-no-noise" =>
            "With p = 1 every draw is 20: the band collapses onto the line and every average equals E[X].",
        "try-cauchy" =>
            "Scrub through the run: every so often one extreme draw throws an average off, even late in the run.",
        "try-one-sequence" =>
            "Scrub through the run: the average does not get closer at every step - it can drift away for a while "
            + "before it comes back. Press New seed for another path.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>The distribution's name in the segmented control.</summary>
    public virtual string DistributionName(Lab02Distribution distribution) => distribution switch
    {
        Lab02Distribution.Normal => "Normal",
        Lab02Distribution.Uniform => "Uniform",
        Lab02Distribution.Exponential => "Exponential",
        Lab02Distribution.Binomial => "Binomial",
        Lab02Distribution.Poisson => "Poisson",
        Lab02Distribution.Cauchy => "Cauchy",
        _ => throw Unknown(nameof(distribution), distribution),
    };

    /// <summary>A parameter's panel label, by its Q-010 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab02.DistributionId => "Distribution",
        Lab02.MuId => "Mean μ",
        Lab02.SigmaId => "Std. deviation σ",
        Lab02.AId => "Lower bound a",
        Lab02.BId => "Upper bound b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "Rate λ",
        Lab02.TrialsId => "Trials m",
        Lab02.ProbabilityId => "Success probability p",
        Lab02.CauchyLocationId => "Location x₀",
        Lab02.CauchyScaleId => "Scale γ",
        Lab02.ObservationsId => "Observations n",
        Lab02.SequencesId => "Sequences M",
        Lab02.XAxisId => "Running means x-axis",
        Lab02.BandId => "Show band",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Location x₀" is ("Location",
    /// "x₀") - so the markup can keep the symbol's case under a label whose case a token changes
    /// (spec Q-008); a label with no symbol has a null <c>Symbol</c>.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab02.DistributionId or Lab02.XAxisId or Lab02.BandId)
        {
            return (label, null);
        }

        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A numeric parameter's symbol, by its Q-010 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab02.MuId => "μ",
        Lab02.SigmaId => "σ",
        Lab02.AId => "a",
        Lab02.BId => "b",
        Lab02.ExponentialRateId or Lab02.PoissonRateId => "λ",
        Lab02.TrialsId => "m",
        Lab02.ProbabilityId => "p",
        Lab02.CauchyLocationId => "x₀",
        Lab02.CauchyScaleId => "γ",
        Lab02.ObservationsId => "n",
        Lab02.SequencesId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The x-axis choice "Log".</summary>
    public virtual string XAxisLog => "Log";

    /// <summary>The x-axis choice "Linear".</summary>
    public virtual string XAxisLinear => "Linear";

    /// <summary>The name of an x-axis choice in the segmented control.</summary>
    public virtual string XAxisName(Lab02XAxis axis) => axis switch
    {
        Lab02XAxis.Log => XAxisLog,
        Lab02XAxis.Linear => XAxisLinear,
        _ => throw Unknown(nameof(axis), axis),
    };

    /// <summary>Why the band checkbox is not selectable under Cauchy (DEC-48, DEC-50).</summary>
    public virtual string BandUnavailable => "No band: Cauchy has no finite mean.";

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

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="observations"/> (n) and <paramref name="sequences"/>
    /// (M): "n × M = 500 000 draws", "n × M = 2.5 M draws", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long observations, long sequences)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(sequences);
        return $"n × M = {NumberFormat.Prose.WorkTotal(observations * sequences)} draws";
    }

    // The Error chart's messages.

    /// <summary>The Error chart's message when every drawn error is 0.</summary>
    public virtual string ErrorAllZero => "Every error is 0: nothing to show on a log scale.";

    /// <summary>The Error chart's message at n = 1, where no trend can show (spec Q-027 rule 8, DEC-203).</summary>
    public virtual string TooFewObservations => "Needs at least 2 observations to show a trend.";

    // Legend (DEC-51).

    /// <summary>The legend entry of the highlighted path.</summary>
    public virtual string LegendHighlight => "Sequence 1";

    /// <summary>The legend entry of every other path (no entry when M = 1).</summary>
    public virtual string LegendOthers => "Other sequences";

    /// <summary>The legend entry of the line E[X].</summary>
    public string LegendMean => Mean;

    /// <summary>The legend entry of the band.</summary>
    public virtual string LegendBand => "≈ 95 % band (normal approximation)";

    /// <summary>The legend entry of the Error chart's reference line.</summary>
    public virtual string LegendReference => "Typical error σ/√k";

    // Readouts: names and tooltips.

    /// <summary>Readout "Observations".</summary>
    public virtual string Observations => "Observations";

    /// <summary>Tooltip of "Observations".</summary>
    public virtual string ObservationsTooltip => "Observations drawn so far in each sequence, out of n.";

    /// <summary>Readout "Running mean x̄ₖ" (sequence 1).</summary>
    public virtual string RunningMean => "Running mean x̄ₖ";

    /// <summary>Tooltip of the running mean.</summary>
    public virtual string RunningMeanTooltip => "Average of the first k draws of sequence 1.";

    /// <summary>Readout "Mean E[X]".</summary>
    public virtual string Mean => "Mean E[X]";

    /// <summary>Tooltip of the mean.</summary>
    public virtual string MeanTooltip => "The mean the distribution predicts - the long-run average.";

    /// <summary>Readout "Error |x̄ₖ − E[X]|" (sequence 1).</summary>
    public virtual string Error => "Error |x̄ₖ − E[X]|";

    /// <summary>Tooltip of the error.</summary>
    public virtual string ErrorTooltip => "How far the running mean of sequence 1 is from E[X].";

    /// <summary>Readout "Standard error σ/√k".</summary>
    public virtual string StandardError => "Standard error σ/√k";

    /// <summary>Tooltip of the standard error.</summary>
    public virtual string StandardErrorTooltip => "The typical error of an average of k draws: σ divided by √k.";

    /// <summary>Readout "Inside the band" (share of sequences).</summary>
    public virtual string InsideBand => "Inside the band";

    /// <summary>Tooltip of the share inside the band.</summary>
    public virtual string InsideBandTooltip => "Share of sequences whose running mean is inside the band at k, edges included.";

    /// <summary>The value the share inside the band is read against.</summary>
    public const string InsideBandTarget = "≈ 0.95";

    /// <summary>The progress readout with its unit: "0 / 2 000 observations".</summary>
    public virtual string ObservationsProgress(long k, long n) =>
        NumberFormat.Progress(k, n) + (n == 1 ? " observation" : " observations");

    // The progress with its unit inside the summary sentence, grouped for the body face (DEC-183).
    private static string ObservationsProse(long k, long n) =>
        NumberFormat.Prose.Progress(k, n) + (n == 1 ? " observation" : " observations");

    /// <summary>The phone strip's running-mean pair (product-owner): sequence 1's x̄ₖ beside E[X].</summary>
    public const string StripMean = "x̄ₖ | E[X]";

    /// <summary>The phone strip's error pair (product-owner): sequence 1's |x̄ₖ − E[X]| beside σ/√k.</summary>
    public const string StripError = "|x̄ₖ − E[X]| | σ/√k";

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only, at the current k:
    /// "1 000 / 2 000 observations. Running mean x̄ₖ 0.9876, Mean E[X] 1.000. Error |x̄ₖ − E[X]|
    /// 0.01234, Standard error σ/√k 0.03162. Inside the band 0.9600." An undefined value reads "—".
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab02Snapshot snapshot, long observations)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $"{ObservationsProgress(snapshot.Progress, observations)}. "
            + $"{RunningMean} {Announced(Lab02Readout.RunningMean, snapshot)}, {Mean} {Announced(Lab02Readout.Mean, snapshot)}. "
            + $"{Error} {Announced(Lab02Readout.Error, snapshot)}, {StandardError} {Announced(Lab02Readout.StandardError, snapshot)}. "
            + $"{InsideBand} {Announced(Lab02Readout.InsideBandShare, snapshot)}.";
    }

    private string Announced(Lab02Readout readout, Lab02Snapshot snapshot) =>
        Lab02ReadoutRoll.TargetOf(readout, snapshot) is { } value ? NumberFormat.RealSpoken(value, Powers) : NumberFormat.Undefined;

    // Axes.

    /// <summary>The Running means chart's x-axis label.</summary>
    public virtual string RunningMeansAxisX => "Observations k";

    /// <summary>The Running means chart's y-axis label.</summary>
    public virtual string RunningMeansAxisY => "Running mean x̄ₖ";

    /// <summary>The Error chart's x-axis label.</summary>
    public virtual string ErrorAxisX => "Observations k";

    /// <summary>The Error chart's y-axis label.</summary>
    public virtual string ErrorAxisY => "Error |x̄ₖ − E[X]|";

    // The charts' text alternatives (A11Y-05): each chart's accessible name, and the summary
    // sentence both are described by.

    /// <summary>The accessible name of the Running means chart, true in every state.</summary>
    public virtual string RunningMeansChartLabel => "Running means of the sequences";

    /// <summary>The accessible name of the Error chart, true in every state.</summary>
    public virtual string ErrorChartLabel => "Errors of the running means on log-log axes";

    /// <summary>
    /// The accessible name of the live canvas, which draws both charts (spec Q-025, F15): "Running
    /// means of the sequences, and below, errors of the running means on log-log axes".
    /// </summary>
    public virtual string StageChartsLabel =>
        RunningMeansChartLabel + ", and below, " + char.ToLowerInvariant(ErrorChartLabel[0]) + ErrorChartLabel[1..];

    /// <summary>
    /// The summary sentence of the stage (product-owner): "Running means of 5 sequences over
    /// 0 / 2 000 observations from the Exponential distribution: sequence 1 highlighted, the mean
    /// E[X] as a dashed line inside the shaded ≈ 95 % band; below, each sequence's error on log-log
    /// axes next to the typical error σ/√k."; with the band off the band is not named, and under
    /// Cauchy there is no line, no band and no errors. At n = 1, not under Cauchy (spec Q-027
    /// rule 8, DEC-203 amended after review UX-1): with the band on and <paramref name="sigma"/>
    /// above 0 "the mean E[X] as a dashed line, crossed at k = 1 by the ≈ 95 % band drawn as a
    /// vertical bar" (the whisker), with the band off or σ = 0 (no whisker, DEC-205) "the mean E[X]
    /// as a dashed line"; and "the error chart is empty: it needs at least 2 observations to show a
    /// trend". At σ = 0 no band is drawn at any n (DEC-397), so the band clause is left out. The
    /// errors clause follows the Error chart's <paramref name="errorMessage"/>, not σ (DEC-397): when
    /// every drawn error is 0, at σ = 0 (no reference line) "the error chart is empty: every error is
    /// 0, so there is nothing to show on a log scale", and with σ &gt; 0 "every error is 0 so far,
    /// which a log scale cannot show, so only the typical error σ/√k is drawn".
    /// </summary>
    public virtual string ChartSummary(
        Lab02Distribution distribution, long k, long n, int sequences, bool showBand, double sigma, Lab02ErrorMessage errorMessage)
    {
        var paths = sequences == 1 ? "1 sequence" : $"{NumberFormat.Prose.Integer(sequences)} sequences";
        var cauchy = distribution == Lab02Distribution.Cauchy;
        var tooFew = n == 1 && !cauchy;
        var band = showBand && sigma > 0;
        var allZero = !cauchy && !tooFew && k > 0 && errorMessage == Lab02ErrorMessage.AllZero;
        var theory = cauchy
            ? "no mean line and no band, since Cauchy has no finite mean"
            : tooFew
                ? band
                    ? "the mean E[X] as a dashed line, crossed at k = 1 by the ≈ 95 % band drawn as a vertical bar"
                    : "the mean E[X] as a dashed line"
                : band
                    ? "the mean E[X] as a dashed line inside the shaded ≈ 95 % band"
                    : "the mean E[X] as a dashed line";
        var errors = cauchy
            ? "no errors, since there is no mean to measure them from"
            : tooFew
                ? "the error chart is empty: it needs at least 2 observations to show a trend"
                : allZero
                    ? sigma > 0
                        ? "every error is 0 so far, which a log scale cannot show, so only the typical error σ/√k is drawn"
                        : "the error chart is empty: every error is 0, so there is nothing to show on a log scale"
                    : "each sequence's error on log-log axes next to the typical error σ/√k";
        return $"Running means of {paths} over {ObservationsProse(k, n)} from the {DistributionName(distribution)} "
            + $"distribution: sequence 1 highlighted, {theory}; below, {errors}.";
    }

    // The stage tag: as LAB01's (one progress unit is one observation); the narrow tag and the
    // updating tag are LabText's.

    /// <summary>The preview tag at 768 px and up, a template: "Preview: first {0} of {1} observations".</summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} observations";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
