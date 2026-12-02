using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB04's UI strings (spec Q-017, "LAB04 copy"; DEC-89, DEC-90), verbatim: the page's title and
/// description, the explanation blocks, parameter labels and symbols, the method helper line,
/// presets, Try this, readouts with their tooltips, the phone strip, the announcement and the
/// summary, the accessible names, the legend, axes and chart headings, the canvas words, the
/// undefined reason, the work warning, the texts above the work-warning level (DEC-54) and the
/// stage tag. Its formulas are in <see cref="Formulas.Lab04Theory"/>; strings every lab shares are
/// in <see cref="LabText"/>.
/// </summary>
public class Lab04Text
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
        "Draw sample after sample from a normal population, build a confidence interval from each, and count how often "
        + "the intervals catch the true mean - and see why the sample variance divides by n − 1.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "J. Neyman, \"Outline of a theory of statistical estimation based on the classical theory of probability\", "
        + "Philosophical Transactions of the Royal Society of London A 236, 1937.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "By the 1930s statisticians routinely reported an estimate with a margin around it, but what the margin "
        + "meant was disputed. William Gosset, writing as Student in 1908, had shown how to allow for the extra "
        + "uncertainty when the spread itself is estimated from a small sample, the Student t that the lab offers. "
        + "Ronald Fisher read such ranges as fiducial probabilities about the unknown value itself, a reading many "
        + "found hard to pin down.",
        "Jerzy Neyman, a Polish statistician then at University College London, gave the margin a meaning that "
        + "needs no belief about the unknown value. In his 1937 paper a confidence interval is a rule that builds "
        + "an interval from the data so that, over repeated samples, it covers the true value with a stated "
        + "frequency, such as 95 times in 100. The promise is about the method, not about any one interval: once "
        + "computed, a given interval either covers the true mean or it does not.",
        "Neyman moved to Berkeley in 1938 and built one of the leading statistics departments there. His "
        + "frequency reading became the standard one in textbooks and in reported results, though mistaking it for "
        + "a probability about the unknown value is still a common error. The lab builds interval after interval "
        + "from new samples, so the share that covers the true mean can be watched settling near the confidence "
        + "chosen, and the naive z intervals can be seen falling short for small samples.",
    ];

    /// <summary>
    /// LAB04's paper section: the year 1937, the essay and Neyman's 1937 paper, cited as plain
    /// text (DEC-418, DEC-421).
    /// </summary>
    public LabPaperEntry Paper => new(1937, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each replicate draws n observations from a normal population N(μ, σ²) and, from those draws alone, builds the "
        + "interval x̄ ± q·s/√n for the mean. The large chart stacks the last 100 intervals, newest on top, around a "
        + "dashed vertical line at the true μ. An interval that contains μ covers it and is green; one that does not "
        + "misses, is drawn in rose and is marked in the miss column. The first smaller chart is the running coverage: "
        + "the share of all completed intervals that cover μ, against the theoretical coverage and its band. The second "
        + "is the running average of two estimates of the variance, s²ₙ₋₁ and s²ₙ, against σ² and (n − 1)σ²/n. Next "
        + "to the charts, each readout sits beside its theory.";

    // Theory (formulas from Formulas.Lab04Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "Draw n independent observations from a normal distribution with mean μ and standard deviation σ. The sample "
        + "mean x̄ estimates μ, and the sample standard deviation s, dividing by n − 1, estimates σ. The interval "
        + "x̄ ± q·s/√n is built from the data alone: it never uses μ or σ. With q the Student t quantile t₁₋α/₂, n−1, "
        + "the procedure covers μ with probability exactly 1 − α, whatever n, μ and σ are.";

    /// <summary>The Theory paragraph on what the confidence level promises (LAB04-3).</summary>
    public virtual string TheoryProcedure =>
        "The confidence level is a promise about the procedure, not about one interval. Before the draws, an interval "
        + "built this way will contain μ with probability 1 − α. Once it is built, a completed interval either contains "
        + "μ or it does not - each one in the stack covers or misses, and none is 95 % right. 1 − α describes the "
        + "procedure across repeated samples: in the long run, about that share of the intervals cover μ, which is what "
        + "the running coverage shows.";

    /// <summary>The Theory paragraph on why t and not z.</summary>
    public virtual string TheoryTAgainstZ =>
        "Why t and not z. s is estimated from the same n draws and is often smaller than σ, so x̄ ± z·s/√n is too "
        + "narrow too often. The t quantile is larger than z by just enough to make up for it. The naive interval falls "
        + "short most at small n - at n = 3 and 0.95 its coverage is about 0.81 - and the gap fades as n grows and s "
        + "gets close to σ.";

    /// <summary>The Theory paragraph on the two variance estimators (LAB04-4).</summary>
    public virtual string TheoryVariance =>
        "Estimating the variance. The bias chart averages two estimates of σ² over the replicates. Dividing by n − 1 "
        + "gives s²ₙ₋₁, whose average approaches σ²: it is unbiased. Dividing by n gives s²ₙ, whose average approaches "
        + "(n − 1)σ²/n, a little too small, because the deviations are measured from x̄, which sits closer to the data "
        + "than μ does. These are averages of point estimates, not an interval: the lab builds no confidence interval "
        + "for σ², which would need a different procedure.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryProcedure, TheoryTAgainstZ, TheoryVariance];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Coverage is a long-run share. With r intervals it wobbles around the theory by about √(c(1 − c)/r): at r = 200 "
        + "and 0.95 that is about 0.015, so a run that ends at 0.93 or 0.97 is ordinary. The band shows how far the "
        + "wobble usually goes, and it is wide for the first few replicates.",
        "The t interval is exact here because the draws are normal. For other populations its coverage is only "
        + "approximate, best at large n; this lab draws from a normal population only.",
        "The stack shows the last 100 intervals. The coverage and every readout count all completed intervals.",
        "An interval wider than the chart runs to its edge and ends in an arrow. At n = 2 the t quantile is large - "
        + "12.71 at 0.95, 636.6 at 0.999 - so most intervals run off the chart: that is how little two draws can tell.",
        "μ and σ are known here only so the lab can judge each interval. In practice they are unknown, and one interval "
        + "from one sample is all you get.",
    ];

    // Presets.

    /// <summary>A preset's label, by its Q-015 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "conf-90" => "90 % confidence",
        "conf-95" => "95 % confidence",
        "conf-99" => "99 % confidence",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this.

    /// <summary>The title of a Try-this experiment, by its Q-015 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-drag-confidence" => "Drag the confidence",
        "try-move-mu-sigma" => "μ and σ do not matter",
        "try-naive-z" => "Naive z falls short",
        "try-large-n" => "Large samples hide the mistake",
        "try-bias-small-n" => "Why divide by n − 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-015 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-drag-confidence" =>
            "Drag Confidence 1 − α slowly down towards 0.5 and up towards 0.999. Every interval stretches or shrinks "
            + "around its own x̄, and it changes colour exactly when one of its ends passes μ. The draws never change - "
            + "only q does.",
        "try-move-mu-sigma" =>
            "Drag μ or σ. The draws and the intervals move and stretch together, and on release the chart settles back "
            + "to the same picture. The coverage does not change at all: measured from μ in units of σ, every replicate "
            + "stays the same. The procedure is pivotal.",
        "try-naive-z" =>
            "Each replicate has only 3 draws, and the interval uses z₁₋α/₂ = 1.96 as if s were σ. s is often too small, "
            + "so the intervals are too narrow and miss far more often: the theoretical coverage is about 0.81, not "
            + "0.95. Switch Method to Student t: the same draws give wider intervals, and the coverage returns towards "
            + "0.95.",
        "try-large-n" =>
            "With 100 draws per replicate s is close to σ, and the naive z interval's theoretical coverage is about "
            + "0.947 - almost 0.95. The mistake that hurt at n = 3 nearly vanishes, which is why z intervals are common "
            + "for large samples.",
        "try-bias-small-n" =>
            "With n = 2 the bias is largest. Watch the bias chart: the average of s²ₙ₋₁ settles around σ², while the "
            + "average of s²ₙ settles around half of it, (n − 1)σ²/n = σ²/2. Dividing by n − 1 makes up for measuring "
            + "the spread from x̄ instead of μ.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>The method "Student t" in the segmented control.</summary>
    public virtual string MethodStudentT => "Student t";

    /// <summary>The method "Naive z" in the segmented control.</summary>
    public virtual string MethodNaiveZ => "Naive z";

    /// <summary>The name of a method in the segmented control.</summary>
    public virtual string MethodName(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodStudentT,
        Lab04Method.NaiveZ => MethodNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <summary>The muted helper line under Method for Student t.</summary>
    public virtual string MethodHelperStudentT => "q = t₁₋α/₂, n−1 - allows for σ being estimated by s.";

    /// <summary>The muted helper line under Method for naive z.</summary>
    public virtual string MethodHelperNaiveZ => "q = z₁₋α/₂ - treats s as if it were σ.";

    /// <summary>The muted helper line under Method, following the choice (DEC-88).</summary>
    public virtual string MethodHelper(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => MethodHelperStudentT,
        Lab04Method.NaiveZ => MethodHelperNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <summary>A parameter's panel label, by its Q-015 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab04.MuId => "Mean μ",
        Lab04.SigmaId => "Std. deviation σ",
        Lab04.ObservationsId => "Observations per replicate n",
        Lab04.ConfidenceId => "Confidence 1 − α",
        Lab04.MethodId => "Method",
        Lab04.ReplicatesId => "Replicates R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Confidence 1 − α" is
    /// ("Confidence", "1 − α") - so the markup can keep the symbol's case under a label whose case
    /// a token changes (spec Q-008); Method has no symbol and a null <c>Symbol</c>.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab04.MethodId)
        {
            return (label, null);
        }

        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A numeric parameter's symbol, by its Q-015 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab04.MuId => "μ",
        Lab04.SigmaId => "σ",
        Lab04.ObservationsId => "n",
        Lab04.ConfidenceId => "1 − α",
        Lab04.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42): <c>s</c> "Seed", <c>t</c> "Progress", <c>v</c>
    /// "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="observations"/> (n) and <paramref name="replicates"/>
    /// (R): "n × R = 200 000 draws", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long observations, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(observations);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"n × R = {NumberFormat.Prose.WorkTotal(observations * replicates)} draws";
    }

    // Undefined readouts.

    /// <summary>The reason an empirical readout has no value below 1 replicate.</summary>
    public virtual string NeedsOneReplicate => "Needs at least 1 replicate.";

    /// <summary>
    /// Why an empirical readout has no value: "Needs at least 1 replicate." - the only reason LAB04
    /// reports.
    /// </summary>
    public virtual string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneReplicate,
        NeedsAtLeastObservations needs => $"Needs at least {NumberFormat.Prose.Integer(needs.Count)} replicates.",
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Legend (DEC-92): one, after all three charts, in three groups in chart order.

    /// <summary>The legend group of the stack.</summary>
    public virtual string LegendStackGroup => "Interval stack";

    /// <summary>The stack: an interval that covers μ.</summary>
    public virtual string LegendCovers => "Interval that covers μ";

    /// <summary>The stack: an interval that misses μ.</summary>
    public virtual string LegendMisses => "Interval that misses μ (marked in the miss column)";

    /// <summary>The stack: the mu line.</summary>
    public virtual string LegendMu => "True mean μ (dashed)";

    /// <summary>The stack: a chevron.</summary>
    public virtual string LegendChevron => "Interval past the edge of the chart (arrow)";

    /// <summary>The legend group of the coverage chart.</summary>
    public virtual string LegendCoverageGroup => "Running coverage";

    /// <summary>The coverage chart: the running coverage.</summary>
    public virtual string LegendRunningCoverage => "Running coverage (solid)";

    /// <summary>The coverage chart: the theoretical coverage.</summary>
    public virtual string LegendTheoreticalCoverage => "Theoretical coverage (dashed)";

    /// <summary>The coverage chart: the band.</summary>
    public virtual string LegendBand => "≈ 95 % band (normal approximation)";

    /// <summary>The coverage chart under naive z only: the nominal level.</summary>
    public virtual string LegendNominal => "Nominal 1 − α (thin line)";

    /// <summary>The legend group of the bias chart.</summary>
    public virtual string LegendBiasGroup => "Estimator bias";

    /// <summary>The bias chart: the mean of s²ₙ₋₁.</summary>
    public virtual string LegendUnbiased => "Mean s²ₙ₋₁ (thick)";

    /// <summary>The bias chart: the mean of s²ₙ.</summary>
    public virtual string LegendBiased => "Mean s²ₙ (thin)";

    /// <summary>The bias chart: σ².</summary>
    public virtual string LegendVariance => "σ² (dashed)";

    /// <summary>The bias chart: (n − 1)σ²/n.</summary>
    public virtual string LegendBiasedExpectation => "(n − 1)σ²/n (dotted)";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stack's accessible name.</summary>
    public virtual string StackChartLabel => "Confidence intervals of the latest replicates around the true mean μ";

    /// <summary>The coverage chart's accessible name.</summary>
    public virtual string CoverageChartLabel => "Running coverage of the intervals against the theoretical coverage";

    /// <summary>The bias chart's accessible name.</summary>
    public virtual string BiasChartLabel => "Running means of the two variance estimates against σ² and (n − 1)σ²/n";

    /// <summary>The canvas's accessible name: it draws all three charts.</summary>
    public virtual string CanvasLabel => "Confidence intervals, their running coverage and the variance estimates";

    /// <summary>The method's name inside the summary: "Student t" or "naive z".</summary>
    private static string SummaryMethod(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => "Student t",
        Lab04Method.NaiveZ => "naive z",
        _ => throw Unknown(nameof(method), method),
    };

    /// <summary>
    /// The summary sentence of the stage (<c>#lab04-summary</c>, A11Y-04) at
    /// <paramref name="r"/> of <paramref name="replicates"/> (R) completed, with
    /// <paramref name="covered"/> of them covering μ and <paramref name="coverage"/> the
    /// theoretical coverage; {shown} is min(r, 100), {conf} and {c} four significant digits.
    /// </summary>
    public virtual string ChartSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, long covered, double coverage)
    {
        var each = $"each from {NumberFormat.Prose.Integer(observations)} draws at confidence {NumberFormat.Prose.Real(confidence)} "
            + $"with the {SummaryMethod(method)} quantile";
        var c = NumberFormat.Prose.Real(coverage);
        if (r < 1)
        {
            return $"No intervals yet: {NumberFormat.Prose.Progress(r, replicates)} replicates, {each}. Below, the theoretical "
                + $"coverage {c} with its band, and the variance lines σ² and (n − 1)σ²/n.";
        }

        var shown = Math.Min(r, Lab04.IntervalStackSize);
        return $"The last {NumberFormat.Prose.Integer(shown)} of {NumberFormat.Prose.Progress(r, replicates)} confidence intervals, "
            + $"{each}, as horizontal lines around a dashed vertical line at μ; {NumberFormat.Prose.Integer(covered)} of "
            + $"{NumberFormat.Prose.Integer(r)} cover μ and each miss is marked in the miss column. Below, the running coverage "
            + $"against the theoretical coverage {c} with its band, and the running means of s²ₙ₋₁ and s²ₙ against σ² "
            + "and (n − 1)σ²/n.";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, no
    /// replicate computed in advance; DEC-94), at any <paramref name="r"/> of
    /// <paramref name="replicates"/> (R), 0 included: {r} / {R} as the Replicates readout shows it,
    /// {conf} and {c} four significant digits, as <see cref="ChartSummary"/>.
    /// </summary>
    public virtual string AboveLevelSummary(
        long r, long replicates, long observations, double confidence, Lab04Method method, double coverage)
    {
        return $"Too many draws to compute in advance: {NumberFormat.Prose.Progress(r, replicates)} replicates, each from "
            + $"{NumberFormat.Prose.Integer(observations)} draws at confidence {NumberFormat.Prose.Real(confidence)} with the "
            + $"{SummaryMethod(method)} quantile, are computed in your browser. Below, the theoretical coverage "
            + $"{NumberFormat.Prose.Real(coverage)} with its band, and the variance lines σ² and (n − 1)σ²/n.";
    }

    // The phone strip (under 768 px): Replicates r / R, then the coverage pair, then the width pair;
    // the variance pairs stay in the full card.

    /// <summary>The strip's coverage pair: "Coverage | theory".</summary>
    public virtual string StripCoverage => "Coverage | theory";

    /// <summary>The strip's width pair: "Width | E[width]".</summary>
    public virtual string StripWidth => "Width | E[width]";

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "120 / 200
    /// replicates. Coverage 0.9417, 113 / 120 cover μ, Theoretical coverage 0.9500. Mean width
    /// 1.392, E[width] 1.391. Mean s²ₙ₋₁ 0.9876, σ² 1.000. Mean s²ₙ 0.8888, (n − 1)σ²/n 0.9000."
    /// An undefined value reads "—"; below 1 replicate the counts are left out, as the readouts
    /// leave out the counts line.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab04Snapshot snapshot, long replicates)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var counts = snapshot.Completed >= 1 ? $", {CoverageCounts(snapshot.Covered, snapshot.Completed)}" : string.Empty;
        return $"{ReplicatesProgress(snapshot.Progress, replicates)}. "
            + $"{Coverage} {NumberFormat.EstimateSpoken(snapshot.Coverage, Powers)}{counts}, "
            + $"{TheoreticalCoverage} {NumberFormat.RealSpoken(theory.Coverage, Powers)}. "
            + $"{MeanWidth} {NumberFormat.EstimateSpoken(snapshot.MeanWidth, Powers)}, "
            + $"{ExpectedWidth} {NumberFormat.RealSpoken(theory.ExpectedWidth, Powers)}. "
            + $"{MeanUnbiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanUnbiasedVariance, Powers)}, "
            + $"{Variance} {NumberFormat.RealSpoken(theory.Variance, Powers)}. "
            + $"{MeanBiasedVariance} {NumberFormat.EstimateSpoken(snapshot.MeanBiasedVariance, Powers)}, "
            + $"{ExpectedBiasedVariance} {NumberFormat.RealSpoken(theory.ExpectedBiasedVariance, Powers)}.";
    }

    // Readouts: names and tooltips (DEC-78, DEC-89).

    /// <summary>Readout "Replicates".</summary>
    public virtual string Replicates => "Replicates";

    /// <summary>Tooltip of "Replicates".</summary>
    public virtual string ReplicatesTooltip =>
        "Replicates computed so far, out of R. Each draws n observations and builds one interval.";

    /// <summary>The progress readout with its unit: "120 / 200 replicates", "1 / 1 replicate".</summary>
    public virtual string ReplicatesProgress(long r, long total) =>
        NumberFormat.Progress(r, total) + (total == 1 ? " replicate" : " replicates");

    /// <summary>Readout "Coverage".</summary>
    public virtual string Coverage => "Coverage";

    /// <summary>Tooltip of "Coverage".</summary>
    public virtual string CoverageTooltip => "Share of the completed intervals that contain μ, edges included.";

    /// <summary>The coverage readout's second line: "189 / 200 cover μ".</summary>
    public virtual string CoverageCounts(long covered, long completed) =>
        NumberFormat.Progress(covered, completed) + " cover μ";

    /// <summary>The theory of the coverage, "Theoretical coverage".</summary>
    public virtual string TheoreticalCoverage => "Theoretical coverage";

    /// <summary>Tooltip of "Theoretical coverage" under Student t.</summary>
    public virtual string TheoreticalCoverageTooltipStudentT =>
        "With the t quantile the procedure covers μ with probability exactly 1 − α, for every n, μ and σ.";

    /// <summary>Tooltip of "Theoretical coverage" under naive z.</summary>
    public virtual string TheoreticalCoverageTooltipNaiveZ =>
        "With the z quantile and an estimated σ the procedure covers μ with probability 2·F_t,n−1(z₁₋α/₂) − 1, less "
        + "than 1 − α; the gap closes as n grows.";

    /// <summary>Tooltip of "Theoretical coverage" for <paramref name="method"/>.</summary>
    public virtual string TheoreticalCoverageTooltip(Lab04Method method) => method switch
    {
        Lab04Method.StudentT => TheoreticalCoverageTooltipStudentT,
        Lab04Method.NaiveZ => TheoreticalCoverageTooltipNaiveZ,
        _ => throw Unknown(nameof(method), method),
    };

    /// <summary>Readout "Mean width".</summary>
    public virtual string MeanWidth => "Mean width";

    /// <summary>Tooltip of "Mean width".</summary>
    public virtual string MeanWidthTooltip => "Average length of the completed intervals, upper bound minus lower.";

    /// <summary>The theory of the width, "E[width]".</summary>
    public virtual string ExpectedWidth => "E[width]";

    /// <summary>Tooltip of "E[width]".</summary>
    public virtual string ExpectedWidthTooltip =>
        "Expected length of one interval, 2·q·σ·c₄(n)/√n. c₄(n) allows for s being, on average, a little smaller than σ.";

    /// <summary>Readout "Mean s²ₙ₋₁".</summary>
    public virtual string MeanUnbiasedVariance => "Mean s²ₙ₋₁";

    /// <summary>Tooltip of "Mean s²ₙ₋₁".</summary>
    public virtual string MeanUnbiasedVarianceTooltip =>
        "Average over the replicates of the sample variance, dividing by n − 1.";

    /// <summary>The theory of the mean of s²ₙ₋₁, "σ²".</summary>
    public const string Variance = "σ²";

    /// <summary>Tooltip of "σ²".</summary>
    public virtual string VarianceTooltip =>
        "The true variance. Dividing by n − 1 makes the sample variance unbiased: its average approaches σ².";

    /// <summary>Readout "Mean s²ₙ".</summary>
    public virtual string MeanBiasedVariance => "Mean s²ₙ";

    /// <summary>Tooltip of "Mean s²ₙ".</summary>
    public virtual string MeanBiasedVarianceTooltip => "Average over the replicates of the sample variance, dividing by n.";

    /// <summary>The theory of the mean of s²ₙ, "(n − 1)σ²/n".</summary>
    public const string ExpectedBiasedVariance = "(n − 1)σ²/n";

    /// <summary>Tooltip of "(n − 1)σ²/n".</summary>
    public virtual string ExpectedBiasedVarianceTooltip =>
        "What dividing by n gives on average: too small by the factor (n − 1)/n.";

    // Axes and chart headings.

    /// <summary>The stack's x-axis label.</summary>
    public virtual string StackAxisX => "Value x";

    /// <summary>The stack's y-axis label.</summary>
    public virtual string StackAxisY => "Replicates, newest on top";

    /// <summary>The coverage chart's x-axis label.</summary>
    public virtual string CoverageAxisX => "Replicates r";

    /// <summary>The coverage chart's y-axis label.</summary>
    public virtual string CoverageAxisY => "Coverage";

    /// <summary>The bias chart's x-axis label.</summary>
    public virtual string BiasAxisX => "Replicates r";

    /// <summary>The bias chart's y-axis label.</summary>
    public virtual string BiasAxisY => "Variance";

    /// <summary>The coverage chart's heading.</summary>
    public virtual string CoverageHeading => "Running coverage";

    /// <summary>The bias chart's heading.</summary>
    public virtual string BiasHeading => "Estimator bias";

    // The canvas words (Q-014 open question 14): the module holds no copy of its own, so the stage
    // passes these as data attributes; the axis titles, headings, caption and tags are above.

    /// <summary>The label above the miss column.</summary>
    public virtual string MissLabel => "miss";

    /// <summary>The label above the mu line.</summary>
    public const string MuLabel = "μ";

    /// <summary>The label of the nominal line under naive z.</summary>
    public const string NominalLabel = "1 − α";

    /// <summary>The bias chart's end label of the mean of s²ₙ₋₁.</summary>
    public const string UnbiasedEndLabel = "s²ₙ₋₁";

    /// <summary>The bias chart's end label of the mean of s²ₙ.</summary>
    public const string BiasedEndLabel = "s²ₙ";

    /// <summary>The bias chart's end label of σ².</summary>
    public const string VarianceEndLabel = "σ²";

    /// <summary>The bias chart's end label of (n − 1)σ²/n.</summary>
    public const string BiasedExpectationEndLabel = "(n − 1)σ²/n";

    /// <summary>The stack's subset note template, above 100 completed: the module fills {0} with the completed count.</summary>
    public virtual string SubsetNoteTemplate => "Last 100 of {0} intervals";

    /// <summary>The stack's subset note for <paramref name="completed"/> intervals: "Last 100 of 1 200 intervals".</summary>
    public virtual string SubsetNote(long completed) =>
        string.Format(CultureInfo.InvariantCulture, SubsetNoteTemplate, NumberFormat.Prose.Plain(completed));

    // The stage tag (DEC-44, DEC-46), with LAB04's unit: the module fills {0} with the prefix and
    // {1} with the progress, the replicates shown.

    /// <summary>The preview tag at 768 px and up: "Preview: first {0} of {1} replicates".</summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} replicates";

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
