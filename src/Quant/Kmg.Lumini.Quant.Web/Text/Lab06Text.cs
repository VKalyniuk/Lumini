using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB06's UI strings (spec Q-022, "LAB06 copy"; DEC-145, DEC-146), verbatim: the page's title and
/// description, the explanation blocks, parameter labels and symbols, presets, Try this, readouts
/// with their tooltips, the phone strip, the announcement and the summary, the accessible names,
/// the legend, axes and chart headings, the canvas words, the undefined reasons, the product-limit
/// messages, the work warning, the texts above the work-warning level (DEC-54) and the stage tag.
/// Its formulas are in <see cref="Formulas.Lab06Theory"/>; strings every lab shares are in
/// <see cref="LabText"/>; the card's strings are in <see cref="CatalogueText"/>.
/// </summary>
public class Lab06Text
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
        "Follow hundreds of coin-flip walks step by step, compare one walk with the crowd, and see how far a walk "
        + "wanders: its spread grows like the square root of the number of steps.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "K. Pearson, \"The problem of the random walk\", Nature 72(1865), 1905.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "In the summer of 1905 Karl Pearson, working on how mosquitoes might carry malaria through a forest, "
        + "needed to know how far a creature that moves at random travels. He put the question to the readers of "
        + "Nature in a short letter headed The problem of the random walk: a man walks a fixed distance, turns in a "
        + "random direction, walks the same distance again, and so on; what is the chance that after many such "
        + "steps he is within a given distance of where he began?",
        "Lord Rayleigh replied in the next issue that he had solved the same problem in 1880, for sound waves of "
        + "one pitch and random phase: after many steps the distance from the start is spread in a bell shape whose "
        + "width grows with the square root of the number of steps. Pearson drew the lesson that in open country "
        + "the most probable place to find a drunken man who can still keep on his feet is somewhere near his "
        + "starting point.",
        "The random walk became one of the central models of probability. Bachelier had used the same idea for "
        + "prices five years before, Einstein used it that same year for particles in a liquid, and in 1921 George "
        + "Pólya proved that a walker on a line or a flat grid is sure to return home, while in three dimensions it "
        + "may not. The lab moves each walk up or down one step at a time, so a single walk can be seen wandering "
        + "while the crowd of walks spreads like the square root of the steps.",
    ];

    /// <summary>
    /// LAB06's paper section: the year 1905, the essay and Pearson's 1905 letter to Nature, cited as plain
    /// text (DEC-418, DEC-421).
    /// </summary>
    public LabPaperEntry Paper => new(1905, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each path is a random walk: it starts at 0 and at every step moves up by 1 with probability p or down by 1 "
        + "otherwise. The large chart draws up to 200 walks step by step - the first 200 when there are more - with "
        + "path 1 highlighted, the dashed line of the expected position k(2p − 1) and the shaded band of two standard "
        + "deviations around it. Below, the "
        + "position chart shows where all M walks are at the current step against the exact binomial probabilities, "
        + "and the time-above-zero chart shows, for every walk, the share of its steps spent above 0. Next to the "
        + "charts, each readout sits beside its theory.";

    // Theory (formulas from Formulas.Lab06Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "A random walk adds up independent steps of +1 and −1. With up-probability p a step has mean 2p − 1 and "
        + "variance 4p(1 − p), so after k steps the position Sₖ has mean k(2p − 1) and variance 4kp(1 − p). The number "
        + "of up-steps among the first k is binomial, Bin(k, p), and Sₖ is twice that number minus k, so Sₖ always has "
        + "the parity of k.";

    /// <summary>The Theory paragraph on the spread growing like √k.</summary>
    public virtual string TheorySpread =>
        "The spread grows like √k, not like k. At p = 0.5 a walk has no drift, and after 10 000 steps the standard "
        + "deviation of its position is 100. With p ≠ 0.5 the drift k(2p − 1) grows like k and eventually outgrows the "
        + "spread: at p = 0.55 the expected position after 5 000 steps is 500, while the band reaches only about ±140 "
        + "around it, so the whole band lies well above 0.";

    /// <summary>The Theory paragraph on one walk against the crowd (LAB06-2).</summary>
    public virtual string TheoryCrowd =>
        "One walk against the crowd. A single walk is unpredictable: after many steps it can be far above or below 0, "
        + "and it may stay on one side for a long time. The crowd is predictable: the mean of M walks is typically "
        + "close to k(2p − 1), their variance close to 4kp(1 − p), and the distribution of their positions close to "
        + "the binomial probabilities. Every readout and both small charts use all M walks, not only those drawn.";

    /// <summary>The Theory paragraph on the arcsine law.</summary>
    public virtual string TheoryArcsine =>
        "At p = 0.5 a walk is above 0 as often as below on average, yet a single walk rarely splits its time evenly. "
        + "For large k the share of time above 0 follows the arcsine law, with density 1/(π√(x(1 − x))): shares near 0 "
        + "and near 1 are the most likely, and an even split the least. The curve is a large-k approximation. A step "
        + "that ends exactly at 0 counts as neither above nor below.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheorySpread, TheoryCrowd, TheoryArcsine];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Readouts average over the M walks at one step. With M = 200 at p = 0.5 the mean position wobbles around 0 by "
        + "about √(k/M) - about 1.6 at k = 500.",
        "At most 200 walks are drawn, to keep the chart readable; the readouts and both small charts count every "
        + "walk.",
        "More steps extend every walk without changing its earlier steps, and more walks add new ones at the end. "
        + "Changing p replays every walk from the same random draws: a step goes up exactly when its draw is below p.",
        "The position chart covers a stated range. Walks beyond it are counted in ◂ below and above ▸, not dropped.",
        "The binomial probabilities are exact; the arcsine curve is an approximation for many steps and is shown only "
        + "at p = 0.5.",
    ];

    // Presets (labels only, DEC-132).

    /// <summary>A preset's label, by its Q-021 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "fair" => "Fair coin (p = 0.5)",
        "slight-drift" => "Slight drift (p = 0.55)",
        "drift-down" => "Drift down (p = 0.45)",
        "strong-drift" => "Strong drift (p = 0.75)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in DEC-133's order.

    /// <summary>The title of a Try-this experiment, by its Q-021 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-one-vs-crowd" => "One walk, then a crowd",
        "try-sqrt-spread" => "Spread grows like √k",
        "try-drift-wins" => "Drift beats spread",
        "try-arcsine" => "Most walks pick a side",
        "try-certain" => "No randomness at p = 1",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-021 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-one-vs-crowd" =>
            "A single fair walk of 500 steps. It wanders with no pattern you could predict, and it can stay above or "
            + "below 0 for hundreds of steps. Now drag Paths M up to 200: each walk is just as wild, but the mean "
            + "position stays close to its theory E[Sₖ] = 0, and at any step about 95 % of the walks lie inside the band.",
        "try-sqrt-spread" =>
            "50 fair walks of 2 000 steps. The band widens fast at first and then more and more slowly: four times the "
            + "steps give only twice the spread. Watch the variance readout roughly follow 4kp(1 − p), which is k here.",
        "try-drift-wins" =>
            "At p = 0.55 each step drifts up by 0.1 on average. Early on the spread hides the drift and a walk is below 0 "
            + "almost as often as above; by step 5 000 the expected position is 500, the band reaches about ±140 around "
            + "it, and P(Sₖ > 0) is practically 1.",
        "try-arcsine" =>
            "100 fair walks of 1 000 steps. The arcsine curve is high at both ends and low in the middle, and the "
            + "time-above-zero bars follow it roughly: most walks spend most of their time on one side of 0. An even "
            + "split is the least likely outcome.",
        "try-certain" =>
            "At p = 1 every step goes up: every walk is the straight line Sₖ = k, the variance readout is 0 and the band "
            + "shrinks to the line. Now lower p to 0.9: the walks fan out and the band opens around the line k(2p − 1).",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>A parameter's panel label, by its Q-021 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "Up-probability p",
        Lab06.StepsId => "Steps K",
        Lab06.PathsId => "Paths M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Steps K" is ("Steps", "K") -
    /// so the markup can keep the symbol's case under a label whose case a token changes (spec
    /// Q-008). Every LAB06 label ends in its symbol.
    /// </summary>
    public (string Name, string Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A parameter's symbol, by its Q-021 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab06.UpProbabilityId => "p",
        Lab06.StepsId => "K",
        Lab06.PathsId => "M",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB05's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The product limit (DEC-59, DEC-144): a typed K or M that breaks K × M <= Lab06.WorkLimit.

    /// <summary>
    /// The message for a typed K above the product limit at <paramref name="paths"/> (M):
    /// "K × M must be at most 5 000 000 steps: with M = 600, K can be at most 8 333."
    /// </summary>
    public virtual string StepsLimitMessage(long paths, long max) =>
        $"K × M must be at most {NumberFormat.Prose.Integer(Lab06.WorkLimit)} steps: with M = {NumberFormat.Prose.Integer(paths)}, "
        + $"K can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The message for a typed M above the product limit at <paramref name="steps"/> (K):
    /// "K × M must be at most 5 000 000 steps: with K = 10 000, M can be at most 500."
    /// </summary>
    public virtual string PathsLimitMessage(long steps, long max) =>
        $"K × M must be at most {NumberFormat.Prose.Integer(Lab06.WorkLimit)} steps: with K = {NumberFormat.Prose.Integer(steps)}, "
        + $"M can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The product-limit message for a typed <paramref name="parameterId"/> (<c>steps</c> or
    /// <c>paths</c>), naming <paramref name="otherSize"/>, the other size's current value, and
    /// <paramref name="max"/>, the largest value the typed one may take.
    /// </summary>
    public virtual string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab06.StepsId => StepsLimitMessage(otherSize, max),
        Lab06.PathsId => PathsLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="steps"/> (K) and <paramref name="paths"/> (M):
    /// "K × M = 250 000 steps", "K × M = 5.0 M steps", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long steps, long paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        ArgumentOutOfRangeException.ThrowIfNegative(paths);
        return $"K × M = {NumberFormat.Prose.WorkTotal(steps * paths)} steps";
    }

    // Undefined readouts (DEC-145).

    /// <summary>The reason every empirical readout has no value at k = 0.</summary>
    public virtual string NeedsOneStep => "Needs at least 1 step.";

    /// <summary>The variance's reason at M = 1 (k = 0 takes precedence).</summary>
    public virtual string NeedsTwoPaths => "Needs at least 2 paths.";

    /// <summary>
    /// Why an empirical readout has no value: the engine's <c>NeedsAtLeastObservations(1)</c> (every
    /// estimate at k = 0) reads "Needs at least 1 step.", and <c>NeedsAtLeastObservations(2)</c> (the
    /// variance at M = 1) "Needs at least 2 paths." (Q-022 *Open questions* 14). The engine reports
    /// needing 1 at k = 0 for every estimate, so k = 0 wins without a page rule.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOneStep,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPaths,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (DEC-134, DEC-145).

    /// <summary>Readout "Steps".</summary>
    public virtual string Steps => "Steps";

    /// <summary>Tooltip of "Steps".</summary>
    public virtual string StepsTooltip => "Steps taken so far by every walk, out of K.";

    /// <summary>The progress readout with its unit: "120 / 500 steps", "1 / 1 step".</summary>
    public virtual string StepsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " step" : " steps");

    /// <summary>Readout "Mean position".</summary>
    public virtual string MeanPosition => "Mean position";

    /// <summary>Tooltip of "Mean position".</summary>
    public virtual string MeanPositionTooltip => "The average of Sₖ over all M paths at the current step.";

    /// <summary>The mean position's theory, "E[Sₖ]".</summary>
    public const string ExpectedPosition = "E[Sₖ]";

    /// <summary>Tooltip of "E[Sₖ]".</summary>
    public virtual string ExpectedPositionTooltip => "The expected position k(2p − 1).";

    /// <summary>Readout "Variance of positions".</summary>
    public virtual string VarianceOfPositions => "Variance of positions";

    /// <summary>Tooltip of "Variance of positions".</summary>
    public virtual string VarianceOfPositionsTooltip =>
        "The sample variance of Sₖ over all M paths, dividing by M − 1.";

    /// <summary>The variance's theory, "Var(Sₖ)".</summary>
    public const string PositionVariance = "Var(Sₖ)";

    /// <summary>Tooltip of "Var(Sₖ)".</summary>
    public virtual string PositionVarianceTooltip => "The variance of one walk's position, 4kp(1 − p).";

    /// <summary>Readout "Share above 0".</summary>
    public virtual string ShareAboveZero => "Share above 0";

    /// <summary>Tooltip of "Share above 0".</summary>
    public virtual string ShareAboveZeroTooltip =>
        "Share of the M paths whose position is above 0 at the current step.";

    /// <summary>The share's second line: "96 / 200 paths above 0", "1 / 1 path above 0".</summary>
    public virtual string PathsAboveZero(long count, long paths) =>
        PathsProgress(count, paths) + " above 0";

    // "96 / 200 paths", "0 / 1 path": the count of paths with its noun, singular at M = 1.
    private static string PathsProgress(long count, long paths) =>
        NumberFormat.Progress(count, paths) + (paths == 1 ? " path" : " paths");

    /// <summary>The share's theory, "P(Sₖ &gt; 0)".</summary>
    public const string PositiveProbability = "P(Sₖ > 0)";

    /// <summary>Tooltip of "P(Sₖ &gt; 0)".</summary>
    public virtual string PositiveProbabilityTooltip =>
        "The probability that one walk is above 0 after k steps, from the binomial distribution.";

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "500 / 500 steps. Mean
    /// position 0.3300, E[Sₖ] 0. Variance of positions 512.3, Var(Sₖ) 500.0. Share above 0
    /// 0.4800, 96 / 200 paths, P(Sₖ &gt; 0) 0.4822." The theory and the steps are at the snapshot's
    /// progress, K from its theory; an undefined value reads "—" and leaves out its counts.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab06Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        var counts = snapshot.PositiveShare.IsDefined
            ? $", {PathsProgress(snapshot.PositiveCount, snapshot.Paths)}"
            : string.Empty;

        return $"{StepsProgress(k, theory.Steps)}. "
            + $"{MeanPosition} {NumberFormat.EstimateSpoken(snapshot.Mean, Powers)}, "
            + $"{ExpectedPosition} {NumberFormat.RealSpoken(theory.MeanAt(k), Powers)}. "
            + $"{VarianceOfPositions} {NumberFormat.EstimateSpoken(snapshot.Variance, Powers)}, "
            + $"{PositionVariance} {NumberFormat.RealSpoken(theory.VarianceAt(k), Powers)}. "
            + $"{ShareAboveZero} {NumberFormat.EstimateSpoken(snapshot.PositiveShare, Powers)}{counts}, "
            + $"{PositiveProbability} {NumberFormat.RealSpoken(theory.PositiveShareAt(k), Powers)}.";
    }

    // The phone strip (under 768 px): Steps k / K, then the mean pair, then the share pair; the
    // variance and the count line stay in the full card.

    /// <summary>The strip's mean pair: "Mean | theory".</summary>
    public virtual string StripMean => "Mean | theory";

    /// <summary>The strip's share pair: "Above 0 | theory".</summary>
    public virtual string StripAboveZero => "Above 0 | theory";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's accessible name.</summary>
    public virtual string StageChartLabel =>
        "Random walks over the steps, with the expected position and a band of two standard deviations";

    /// <summary>The position chart's accessible name.</summary>
    public virtual string PositionsChartLabel =>
        "Distribution of the walks' positions at the current step against the binomial probabilities";

    /// <summary>The time-above-zero chart's accessible name.</summary>
    public virtual string TimeChartLabel => "Share of steps each walk spent above 0";

    /// <summary>The canvas's accessible name: it draws all three charts.</summary>
    public virtual string CanvasLabel => "Random walks, their positions and their time above 0";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab06-summary</c>, A11Y-04) at step <paramref name="k"/>
    /// of <paramref name="parameters"/>, with <paramref name="mean"/> the walks' mean position and
    /// <paramref name="aboveZero"/> of them above 0; {k} / {K} by <see cref="NumberFormat.Progress"/>,
    /// real values to 4 significant digits. "the first 200 drawn, " only when M &gt; 200; " against the
    /// arcsine law" only at p = 0.5 (<see cref="Lab06Theory.IsFair"/>); at k = 0 the "No steps yet"
    /// sentence. At M = 1 the noun and the words tied to it are singular ("1 random walk", "its").
    /// </summary>
    public virtual string ChartSummary(long k, Lab06Parameters parameters, Lab06Theory theory, double mean, long aboveZero)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(theory);
        var progress = NumberFormat.Prose.Progress(k, parameters.Steps);
        var m = NumberFormat.Prose.Integer(parameters.Paths);
        var p = NumberFormat.Prose.Real(parameters.UpProbability);
        var one = parameters.Paths == 1;
        var walks = one ? "random walk" : "random walks";

        if (k < 1)
        {
            return $"No steps yet: {m} {walks} of {progress} steps with up-probability p = {p}, {(one ? "at" : "all at")} 0. "
                + "The expected position k(2p − 1) and its band are drawn over the steps to come.";
        }

        var drawn = parameters.Paths > DrawnPaths ? $"the first {NumberFormat.Prose.Integer(DrawnPaths)} drawn, " : string.Empty;
        var arcsine = theory.IsFair ? " against the arcsine law" : string.Empty;
        return $"{m} {walks} of {progress} steps with up-probability p = {p}; {drawn}with the expected position "
            + $"k(2p − 1) and a band of two standard deviations. At step {NumberFormat.Prose.Integer(k)} "
            + $"{(one ? "its" : "their")} mean position is "
            + $"{NumberFormat.Prose.Real(mean)} against {NumberFormat.Prose.Real(theory.MeanAt((int)k))}, and "
            + $"{NumberFormat.Prose.Integer(aboveZero)} of {m} {(one ? "is" : "are")} above 0. Below, the distribution of "
            + $"{(one ? "its position" : "their positions")} against the binomial probabilities, and the share of steps "
            + $"{(one ? "it" : "each walk")} spent above 0{arcsine}.";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame), at any step <paramref name="k"/>, 0 included.
    /// </summary>
    public virtual string AboveLevelSummary(long k, Lab06Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var one = parameters.Paths == 1;
        return $"Too many steps to compute in advance: {NumberFormat.Prose.Integer(parameters.Paths)} "
            + $"{(one ? "walk" : "walks")} of {NumberFormat.Prose.Integer(parameters.Steps)} steps with up-probability p = "
            + $"{NumberFormat.Prose.Real(parameters.UpProbability)} {(one ? "is" : "are")} computed in your browser. Shown meanwhile: the "
            + $"expected position and its band, and the binomial probabilities at step {NumberFormat.Prose.Integer(k)}.";
    }

    // Legend (DEC-140): one, after all three charts, in three groups in chart order.

    /// <summary>The legend group of the paths chart.</summary>
    public virtual string LegendPathsGroup => "Paths";

    /// <summary>The paths chart: path 1.</summary>
    public virtual string LegendHighlight => "Path 1 (highlighted)";

    /// <summary>The paths chart: the other drawn paths.</summary>
    public virtual string LegendOtherPaths => "Other paths";

    /// <summary>The paths chart: the mean line.</summary>
    public virtual string LegendMeanLine => "Expected position k(2p − 1) (dashed)";

    /// <summary>The paths chart: the band.</summary>
    public virtual string LegendBand => "Band ± 2 standard deviations (shaded)";

    /// <summary>The legend group of the position chart.</summary>
    public virtual string LegendPositionsGroup => "Positions";

    /// <summary>The position chart: the bars.</summary>
    public virtual string LegendPositionBars => "Walks at each position (filled bars)";

    /// <summary>The position chart: the pmf markers.</summary>
    public virtual string LegendPositionMasses => "Binomial probability (outlined markers)";

    /// <summary>The legend group of the time-above-zero chart.</summary>
    public virtual string LegendTimeGroup => "Time above 0";

    /// <summary>The time-above-zero chart: the bars.</summary>
    public virtual string LegendTimeBars => "Walks by their share of steps above 0 (filled bars)";

    /// <summary>The time-above-zero chart: the arcsine curve.</summary>
    public virtual string LegendArcsine => "Arcsine law, p = 0.5 only (dashed)";

    // Axes and chart headings.

    /// <summary>The stage's x-axis label.</summary>
    public virtual string StageAxisX => "Step k";

    /// <summary>The stage's y-axis label.</summary>
    public virtual string StageAxisY => "Position S";

    /// <summary>The position chart's x-axis label.</summary>
    public virtual string PositionsAxisX => "Position Sₖ";

    /// <summary>The position chart's y-axis label.</summary>
    public virtual string PositionsAxisY => "Probability";

    /// <summary>The time-above-zero chart's x-axis label.</summary>
    public virtual string TimeAxisX => "Share of steps above 0";

    /// <summary>The time-above-zero chart's y-axis label.</summary>
    public virtual string TimeAxisY => "Density";

    /// <summary>The position chart's heading.</summary>
    public virtual string PositionsHeading => "Positions at step k";

    /// <summary>The time-above-zero chart's heading.</summary>
    public virtual string TimeHeading => "Time above 0";

    // The canvas words (as LAB05's): the module holds no copy of its own, so the stage passes these
    // as data attributes; the axis titles, headings, caption and tags are above. A template's {0}
    // and {1} are filled by the module; the C# helpers fill them the same way for the SVG.

    /// <summary>The paths chart's caption template when M &gt; 200: "Showing 200 of {0} paths".</summary>
    public virtual string ShowingPathsTemplate => "Showing 200 of {0} paths";

    /// <summary>The paths chart's caption when M &gt; 200: "Showing 200 of 500 paths".</summary>
    public virtual string ShowingPaths(long paths) => Fill(ShowingPathsTemplate, paths);

    /// <summary>The below counter template: "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) => Fill(BelowTemplate, below);

    /// <summary>The above counter template: "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) => Fill(AboveTemplate, above);

    /// <summary>The position chart's caption template: "Step {0} of {1}".</summary>
    public virtual string StepOfTemplate => "Step {0} of {1}";

    /// <summary>
    /// The position chart's caption: "Step 120 of 500", where <paramref name="k"/> is the step the
    /// bars are from (the snapshot's prefix, so a preview names the previewed step).
    /// </summary>
    public virtual string StepOf(long k, long steps) => Fill(StepOfTemplate, k, steps);

    /// <summary>The arcsine curve's label.</summary>
    public virtual string ArcsineLabel => "arcsine (large k)";

    /// <summary>The time-above-zero chart's caption off p = 0.5.</summary>
    public virtual string ArcsineOnlyAtHalf => "The arcsine curve applies only at p = 0.5.";

    /// <summary>The time-above-zero chart's caption at k = 0.</summary>
    public virtual string NoStepsYet => "No steps yet.";

    // The stage tag (DEC-44, DEC-46), with LAB06's unit: the module fills {0} with the prefix and
    // {1} with the progress, the steps shown.

    /// <summary>The preview tag at 768 px and up: "Preview: first {0} of {1} steps".</summary>
    public virtual string PreviewTagWide => "Preview: first {0} of {1} steps";

    // The number of paths the paths chart draws at most (DS-14), as the summary names it.
    private const int DrawnPaths = 200;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
