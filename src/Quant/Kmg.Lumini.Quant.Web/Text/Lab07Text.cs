using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB07's UI strings (spec Q-024, "LAB07 copy"; DEC-167, DEC-168), verbatim: the page's title and
/// description, the explanation blocks, parameter labels and symbols, presets, Try this, readouts
/// with their tooltips, the phone strip, the announcement and the summary, the accessible names,
/// the legend, axes and chart headings, the canvas words, the undefined reasons, the product-limit
/// messages, the work warning, the texts above the work-warning level (DEC-54) and the stage tag.
/// Its formulas are in <see cref="Formulas.Lab07Theory"/>; strings every lab shares are in
/// <see cref="LabText"/>; the card's strings are in <see cref="CatalogueText"/>.
/// </summary>
public class Lab07Text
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
        "Estimate π from random points, watch the estimate settle, and see how a better estimator and more points "
        + "shrink its error.";

    // The paper section (spec Q-049; DEC-420, DEC-421).

    /// <summary>The work's citation under the essay, plain text, no link (DEC-418).</summary>
    public const string PaperCitation =
        "N. Metropolis, S. Ulam, \"The Monte Carlo method\", Journal of the American Statistical Association "
        + "44(247), 1949.";

    /// <summary>
    /// The paper section's essay (spec Q-049, E1; DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Sampling had been used to estimate numbers long before computers: in 1777 Buffon described dropping a "
        + "needle onto ruled floorboards, and others later used his needle to estimate π. But the idea stayed a "
        + "curiosity until the 1940s, when physicists at Los Alamos needed to know how neutrons travel through "
        + "matter, a problem with too many random steps for any formula. Each neutron scatters, is absorbed or "
        + "splits a nucleus, and the chances of each step depend on its speed and on what it meets.",
        "Stanislaw Ulam, recovering from an illness in 1946 and playing solitaire, wondered whether the chance of "
        + "winning was easier to find by playing many games than by counting. With John von Neumann he turned the "
        + "idea into a way of following thousands of simulated neutrons on the new electronic computer ENIAC, and "
        + "Nicholas Metropolis suggested the name Monte Carlo, after the casino. Their 1949 paper set out the "
        + "method in general: estimate a quantity as the average of many random trials, with an error that can "
        + "itself be estimated from the trials.",
        "Monte Carlo methods spread to physics, engineering, finance and statistics as computers grew faster, and "
        + "the Metropolis algorithm of 1953 extended them to distributions known only up to a constant. Their "
        + "strength is that the error shrinks at the same rate whatever the number of dimensions; their weakness is "
        + "that halving it takes four times the points. The lab estimates π from random points in a square, by hit "
        + "or miss and by mean value, so the error can be seen shrinking as the points grow.",
    ];

    /// <summary>
    /// LAB07's paper section: the year 1949, the essay and Metropolis and Ulam's 1949 paper, cited as plain
    /// text (DEC-418, DEC-421).
    /// </summary>
    public LabPaperEntry Paper => new(1949, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each point is a pair of uniform random numbers (U₁, U₂) in the unit square. The large chart shows the points "
        + "of the main run: under hit or miss, those inside the quarter circle in one colour and those outside in "
        + "another, and past the first 20 000 a shaded density; under mean value, each point moved onto the curve "
        + "√(1 − x²) at its own x. The convergence chart follows the main run's estimate π̂ as the points add up, on a "
        + "log scale, inside the band π ± 1.96·√(v/k), where v is the variance per point and k the points so far. The "
        + "spread chart shows the estimates of R independent replicates - the main run among them - at the same "
        + "number of points, against the normal curve they approach. Next to the charts, each readout sits beside its "
        + "theory.";

    // Theory (formulas from Formulas.Lab07Theory between the lead and the paragraphs).

    /// <summary>The lead of the Theory block.</summary>
    public virtual string TheoryLead =>
        "The quarter circle covers π/4 of the unit square. So the share of uniform points that land inside it "
        + "estimates π/4, and four times that share estimates π. A second estimator uses only U₁: the average of "
        + "4·√(1 − U₁²) is also π, because the area under √(1 − x²) from 0 to 1 is π/4. Both are averages of "
        + "independent values, so both settle on π, and their error shrinks like 1/√k.";

    /// <summary>The Theory paragraph on variance reduction.</summary>
    public virtual string TheoryVarianceReduction =>
        "Both estimators use the same points, so switching between them changes only what is averaged. Hit or miss "
        + "averages values that are either 0 or 4; mean value averages the height of the curve, which varies far "
        + "less. Its variance per point is about 0.797 against 2.697, so its error is about 1.84 times smaller at the "
        + "same k - as good as hit or miss with about 3.4 times as many points.";

    /// <summary>The Theory paragraph on one run against its replicates (LAB07-4).</summary>
    public virtual string TheoryOneRun =>
        "One run cannot show its own accuracy. The standard error √(v/k) says how far π̂ typically lands from π "
        + "across many runs; a single run can be lucky or unlucky. The spread chart repeats the experiment R times "
        + "with independent points and shows where the estimates land: the accuracy is demonstrated by these "
        + "replicates, not guaranteed for any single run.";

    /// <summary>The Theory paragraph on the 1/√k rate.</summary>
    public virtual string TheoryRate =>
        "Quadrupling the points halves the error: the standard error falls like 1/√k. A hundred times the points "
        + "gives about one more correct digit. That slow rate is the price of an estimator that works the same way in "
        + "any dimension.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryVarianceReduction, TheoryOneRun, TheoryRate];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "The band π ± 1.96·√(v/k) is where about 95 % of runs lie at k points - not a guarantee for this run. Early "
        + "on, a hit-or-miss estimate can only take values in steps of 4/k, so it jumps.",
        "The square draws the first 20 000 points as dots - under hit or miss the rest as a shaded density, under "
        + "mean value not at all; every count and estimate uses all the points.",
        "Changing N keeps the points already drawn and adds or removes points at the end; changing R adds or removes "
        + "whole replicates. The main run is replicate 1, and it is among the R replicates in the spread.",
    ];

    // Presets (labels only, DEC-156).

    /// <summary>A preset's label, by its Q-023 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "hit-or-miss" => "Hit or miss",
        "mean-value" => "Mean value",
        "few-points" => "1 000 points",
        "many-points" => "100 000 points, 1 replicate",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in DEC-157's order.

    /// <summary>The title of a Try-this experiment, by its Q-023 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-switch-estimator" => "Same points, smaller error",
        "try-four-times-n" => "Four times the points",
        "try-one-run-vs-many" => "One run can be lucky",
        "try-first-points" => "The first hundred points",
        "try-long-run" => "One long run",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-023 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-switch-estimator" =>
            "50 replicates of 2 000 points under hit or miss. Switch the estimator to mean value: every point moves "
            + "onto the curve, the band narrows, and the spread of the 50 estimates becomes about 1.84 times narrower - "
            + "with the same random numbers.",
        "try-four-times-n" =>
            "50 replicates of 500 points. Note the Spread readout, then set Points N to 2 000 and press Play: with four "
            + "times the points the spread is about half as large - watch the spread chart's axis ticks close in and "
            + "the band on the convergence chart narrow.",
        "try-one-run-vs-many" =>
            "100 replicates of 1 000 points. The main run's π̂ (the triangle) is one of the 100 estimates in the "
            + "spread; some land close to π and some far. The standard error describes the crowd, not any one run.",
        "try-first-points" =>
            "100 points in each of 200 replicates. Scrub back to the start and step through: under hit or miss π̂ "
            + "moves in steps of 4/k and can start far from π; the trace enters the band as k grows.",
        "try-long-run" =>
            "One run of 100 000 points. The trace settles towards π inside a narrowing band, the error shrinks like "
            + "1/√k, and the square fills into a density. With one replicate the spread chart has nothing to compare.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters.

    /// <summary>The estimator "Hit or miss" in the segmented control.</summary>
    public virtual string EstimatorHitOrMiss => "Hit or miss";

    /// <summary>The estimator "Mean value" in the segmented control.</summary>
    public virtual string EstimatorMeanValue => "Mean value";

    /// <summary>The name of an estimator in the segmented control.</summary>
    public virtual string EstimatorName(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => EstimatorHitOrMiss,
        Lab07Estimator.MeanValue => EstimatorMeanValue,
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <summary>A parameter's panel label, by its Q-023 id; also the label a rejected link key names.</summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab07.PointsId => "Points N",
        Lab07.EstimatorId => "Estimator",
        Lab07.ReplicatesId => "Replicates R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its trailing symbol - "Points N" is ("Points", "N") -
    /// so the markup can keep the symbol's case under a label whose case a token changes (spec
    /// Q-008); Estimator has no symbol and a null <c>Symbol</c>.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (parameterId is Lab07.EstimatorId)
        {
            return (label, null);
        }

        var symbol = ParameterSymbol(parameterId);
        return (label[..^(symbol.Length + 1)], symbol);
    }

    /// <summary>A size parameter's symbol, by its Q-023 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab07.PointsId => "N",
        Lab07.ReplicatesId => "R",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The tooltip of the Replicates R control.</summary>
    public virtual string ReplicatesParameterTooltip =>
        "Independent runs of the same experiment; the main run is replicate 1.";

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB03's: <c>s</c> "Seed", <c>t</c> "Progress",
    /// <c>v</c> "Engine version"; a parameter key names the panel label of <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The product limit (DEC-59, R5): a typed N or R that breaks N × R <= Lab07.WorkLimit; LAB03's
    // messages with LAB07's symbols.

    /// <summary>
    /// The message for a typed N above the product limit at <paramref name="replicates"/> (R):
    /// "N × R must be at most 5 000 000: with R = 1 000, N can be at most 5 000."
    /// </summary>
    public virtual string PointsLimitMessage(long replicates, long max) =>
        $"N × R must be at most {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: with R = {NumberFormat.Prose.Integer(replicates)}, "
        + $"N can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The message for a typed R above the product limit at <paramref name="points"/> (N):
    /// "N × R must be at most 5 000 000: with N = 1 000 000, R can be at most 5."
    /// </summary>
    public virtual string ReplicatesLimitMessage(long points, long max) =>
        $"N × R must be at most {NumberFormat.Prose.Integer(Lab07.WorkLimit)}: with N = {NumberFormat.Prose.Integer(points)}, "
        + $"R can be at most {NumberFormat.Prose.Integer(max)}.";

    /// <summary>
    /// The product-limit message for a typed <paramref name="parameterId"/> (<c>n</c> or
    /// <c>reps</c>), naming <paramref name="otherSize"/>, the other size's current value, and
    /// <paramref name="max"/>, the largest value the typed one may take.
    /// </summary>
    public virtual string ProductLimitMessage(string parameterId, long otherSize, long max) => parameterId switch
    {
        Lab07.PointsId => PointsLimitMessage(otherSize, max),
        Lab07.ReplicatesId => ReplicatesLimitMessage(otherSize, max),
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>
    /// The work-warning line for <paramref name="points"/> (N) and <paramref name="replicates"/> (R):
    /// "N × R = 500 000 points", "N × R = 5.0 M points", with "×" U+00D7.
    /// </summary>
    public virtual string WorkWarning(long points, long replicates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        ArgumentOutOfRangeException.ThrowIfNegative(replicates);
        return $"N × R = {NumberFormat.Prose.WorkTotal(points * replicates)} points";
    }

    // Undefined readouts (DEC-168).

    /// <summary>The reason every empirical readout has no value at k = 0.</summary>
    public virtual string NeedsOnePoint => "Needs at least 1 point.";

    /// <summary>The spread's reason at R = 1 (k = 0 takes precedence).</summary>
    public virtual string NeedsTwoReplicates => "Needs at least 2 replicates.";

    /// <summary>
    /// Why an empirical readout has no value, as <see cref="Lab05Text.Undefined"/> maps its own:
    /// the engine's <c>NeedsAtLeastObservations(1)</c> (every estimate at k = 0) reads "Needs at
    /// least 1 point.", and <c>NeedsAtLeastObservations(2)</c> (the spread at R = 1) "Needs at least
    /// 2 replicates."; never <see cref="LabText.ForUndefined"/>. The engine reports needing 1 at
    /// k = 0 for every estimate, so k = 0 wins without a page rule.
    /// </summary>
    public virtual string Undefined(UndefinedReason reason) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoReplicates,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts: names and tooltips (DEC-158, DEC-167).

    /// <summary>Readout "Points".</summary>
    public virtual string Points => "Points";

    /// <summary>Tooltip of "Points".</summary>
    public virtual string PointsTooltip =>
        "Points of the main run so far, out of N. Every count and estimate uses all of them.";

    /// <summary>The progress readout with its unit: "1 200 / 20 000 points", "1 / 1 point".</summary>
    public virtual string PointsProgress(long k, long total) =>
        NumberFormat.Progress(k, total) + (total == 1 ? " point" : " points");

    /// <summary>Readout "Hits" (hit or miss only).</summary>
    public virtual string Hits => "Hits";

    /// <summary>Tooltip of "Hits".</summary>
    public virtual string HitsTooltip => "Points of the main run inside the quarter circle.";

    /// <summary>
    /// The hits readout, one line: "943 / 1 200 inside", both numbers at the snapshot's prefix, so
    /// it agrees with π̂ = 4 Hits / Points.
    /// </summary>
    public virtual string HitsLine(long hits, long points) => NumberFormat.Progress(hits, points) + " inside";

    /// <summary>Readout "Estimate π̂".</summary>
    public virtual string Estimate => "Estimate π̂";

    /// <summary>Tooltip of "Estimate π̂".</summary>
    public virtual string EstimateTooltip => "The main run's estimate of π from its points so far.";

    /// <summary>The estimate's theory, "π".</summary>
    public const string Pi = "π";

    /// <summary>Tooltip of "π".</summary>
    public virtual string PiTooltip => "π, the number being estimated.";

    /// <summary>Readout "Error |π̂ − π|".</summary>
    public virtual string Error => "Error |π̂ − π|";

    /// <summary>Tooltip of "Error |π̂ − π|".</summary>
    public virtual string ErrorTooltip => "How far this run's estimate is from π.";

    /// <summary>The error's theory, "Standard error √(v/k)".</summary>
    public virtual string StandardError => "Standard error √(v/k)";

    /// <summary>Tooltip of "Standard error √(v/k)".</summary>
    public virtual string StandardErrorTooltip =>
        "How far estimates typically land from π at k points, across many runs.";

    /// <summary>Readout "Spread over R replicates".</summary>
    public virtual string Spread => "Spread over R replicates";

    /// <summary>Tooltip of "Spread over R replicates".</summary>
    public virtual string SpreadTooltip => "The standard deviation of the R replicates' estimates at k points.";

    /// <summary>The spread's theory, "√(v/k)".</summary>
    public const string SpreadTheory = "√(v/k)";

    /// <summary>Tooltip of "√(v/k)".</summary>
    public virtual string SpreadTheoryTooltip => "The standard error the spread should be close to.";

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "20 000 / 20 000
    /// points. 15 695 / 20 000 inside. Estimate π̂ 3.139, π 3.142. Error 0.002593, standard error
    /// 0.01161. Spread over 5 replicates 0.01234, √(v/k) 0.01161." The points and every theory value
    /// are at the snapshot's progress (the selected estimator's
    /// <see cref="Lab07Theory.StandardErrorAt"/>, never <see cref="Lab07Snapshot.StandardError"/>), N
    /// and R from <paramref name="parameters"/> (R3); the empirical values and the hits sentence at its
    /// prefix. The hits sentence is there under hit or miss only, and left out with no point; an
    /// undefined value reads "—". At R = 1 with a point the spread sentence says why it has no value:
    /// "Spread over 1 replicate: needs at least 2 replicates. √(v/k) 0.01161." (UX-1).
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab07Snapshot snapshot, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var theory = snapshot.Theory;
        var standardError = NumberFormat.EstimateSpoken(theory.StandardErrorAt(snapshot.Progress), Powers);
        var hits = parameters.Estimator == Lab07Estimator.HitOrMiss && snapshot.Points > 0
            ? $"{HitsLine(snapshot.Hits, snapshot.Points)}. "
            : string.Empty;

        var spread = parameters.Replicates == 1 && snapshot.Points > 0
            ? $"Spread over {Replicates(1)}: needs at least 2 replicates. {SpreadTheory} {standardError}."
            : $"Spread over {Replicates(parameters.Replicates, prose: false)} "
                + $"{NumberFormat.EstimateSpoken(snapshot.ReplicateStandardDeviation, Powers)}, {SpreadTheory} {standardError}.";

        return $"{PointsProgress(snapshot.Progress, parameters.Points)}. "
            + hits
            + $"{Estimate} {NumberFormat.EstimateSpoken(snapshot.Estimate, Powers)}, {Pi} {NumberFormat.RealSpoken(theory.Pi, Powers)}. "
            + $"Error {NumberFormat.EstimateSpoken(snapshot.AbsoluteError, Powers)}, standard error {standardError}. "
            + spread;
    }

    // The phone strip (under 768 px): Points k / N, then the estimate pair, then the spread pair;
    // the hits and the error stay in the full card.

    /// <summary>The strip's estimate pair: "π̂ | π".</summary>
    public const string StripEstimate = "π̂ | π";

    /// <summary>The strip's spread pair: "Spread | √(v/k)".</summary>
    public virtual string StripSpread => "Spread | √(v/k)";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's (the square's) accessible name.</summary>
    public virtual string StageChartLabel => "Points of the main run on the unit square, with the quarter circle";

    /// <summary>The convergence chart's accessible name.</summary>
    public virtual string ConvergenceChartLabel =>
        "Estimate of π after each number of points, on a log scale, with the band π ± 1.96·√(v/k)";

    /// <summary>The spread chart's accessible name.</summary>
    public virtual string SpreadChartLabel => "Estimates of π from R replicates at the current number of points";

    /// <summary>The canvas's accessible name: it draws all three charts.</summary>
    public virtual string CanvasLabel => "Points, the convergence of the estimate and the spread of runs";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab07-summary</c>, A11Y-04) for
    /// <paramref name="snapshot"/> of <paramref name="parameters"/>: k is the snapshot's prefix, the
    /// points every value is taken at; {k} / {N} by <see cref="NumberFormat.Progress"/>, real values
    /// to 4 significant digits, an undefined one "—". At k = 0 the "No points yet" sentence; at R = 1
    /// the spread sentence names the normal curve and why the spread has no value (UX-1, DEC-171).
    /// "point" is singular at k = 1 after "at"; the fraction {k} / {N} stays plural.
    /// </summary>
    public virtual string ChartSummary(Lab07Snapshot snapshot, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        var k = snapshot.Prefix;
        var progress = NumberFormat.Prose.Progress(k, parameters.Points);
        var estimator = EstimatorSummaryName(parameters.Estimator);
        var replicates = Replicates(parameters.Replicates);

        if (k < 1)
        {
            return $"No points yet: {progress} points, estimating π by {estimator} over {replicates}.";
        }

        var spread = parameters.Replicates == 1
            ? $"the normal curve of the spread at {AtPoints(k)}; one replicate: the spread needs at least 2."
            : $"the estimates of {replicates} at {AtPoints(k)} each, with standard deviation "
                + $"{NumberFormat.Estimate(snapshot.ReplicateStandardDeviation)}.";

        return $"{progress} points of the main run, estimating π by {estimator}: "
            + $"π̂ = {NumberFormat.Estimate(snapshot.Estimate)}, {NumberFormat.Estimate(snapshot.AbsoluteError)} from π, "
            + $"with standard error {NumberFormat.Estimate(snapshot.StandardError)}. The convergence of π̂ on a log scale "
            + $"inside the band π ± 1.96·√(v/k), and {spread}";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame), at any progress <paramref name="k"/>, 0 included (DEC-94).
    /// </summary>
    public virtual string AboveLevelSummary(long k, Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Too many points to compute in advance: {NumberFormat.Prose.Progress(k, parameters.Points)} points in each "
            + $"of {Replicates(parameters.Replicates)} are computed in your browser. Below: the quarter circle, the "
            + "line π with its band, and the normal curve of the spread.";
    }

    // Legend: one, after all three charts, in three groups in chart order.

    /// <summary>The legend group of the square.</summary>
    public virtual string LegendSquareGroup => "Square";

    /// <summary>The square: a point inside the quarter circle.</summary>
    public virtual string LegendInside => "Point inside the quarter circle (filled)";

    /// <summary>The square: a point outside the quarter circle.</summary>
    public virtual string LegendOutside => "Point outside the quarter circle (filled)";

    /// <summary>The square: the density raster.</summary>
    public virtual string LegendDensity => "Density of points after the first 20 000 (shaded)";

    /// <summary>The square: the quarter circle.</summary>
    public virtual string LegendQuarterCircle => "Quarter circle x² + y² = 1 (dashed)";

    /// <summary>The square: a point under mean value.</summary>
    public virtual string LegendOnCurve => "Point moved onto the curve √(1 − x²) (mean value)";

    /// <summary>The legend group of the convergence chart.</summary>
    public virtual string LegendConvergenceGroup => "Convergence";

    /// <summary>The convergence chart: the trace.</summary>
    public virtual string LegendTrace => "Estimate π̂ of the main run (line)";

    /// <summary>The convergence chart: the line π.</summary>
    public virtual string LegendPiLine => "π (dashed)";

    /// <summary>The convergence chart: the band.</summary>
    public virtual string LegendBand => "Band π ± 1.96·√(v/k) (shaded)";

    /// <summary>The legend group of the spread chart.</summary>
    public virtual string LegendSpreadGroup => "Spread";

    /// <summary>The spread chart: the bars (left out at R = 1, DEC-171).</summary>
    public virtual string LegendSpreadBars => "Estimates of R replicates (bars)";

    /// <summary>The spread chart: the normal curve.</summary>
    public virtual string LegendNormalCurve => "Normal curve N(π, v/k) (dashed)";

    /// <summary>The spread chart: the main run's marker.</summary>
    public virtual string LegendMainMarker => "The main run's estimate (triangle)";

    // Axes and chart headings.

    /// <summary>The square's x-axis label.</summary>
    public const string SquareAxisX = "U₁";

    /// <summary>The square's y-axis label under hit or miss.</summary>
    public const string SquareAxisYHitOrMiss = "U₂";

    /// <summary>The square's y-axis label under mean value.</summary>
    public virtual string SquareAxisYMeanValue => "Height √(1 − U₁²)";

    /// <summary>The square's y-axis label, following the estimator.</summary>
    public virtual string SquareAxisY(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => SquareAxisYHitOrMiss,
        Lab07Estimator.MeanValue => SquareAxisYMeanValue,
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <summary>The convergence chart's x-axis label.</summary>
    public virtual string ConvergenceAxisX => "Points k (log)";

    /// <summary>The convergence chart's y-axis label.</summary>
    public const string ConvergenceAxisY = "π̂";

    /// <summary>The spread chart's x-axis label.</summary>
    public const string SpreadAxisX = "π̂";

    /// <summary>The spread chart's y-axis label.</summary>
    public virtual string SpreadAxisY => "Density";

    /// <summary>The convergence chart's heading.</summary>
    public virtual string ConvergenceHeading => "Convergence";

    /// <summary>The spread chart's heading.</summary>
    public virtual string SpreadHeading => "Spread of replicates";

    // The canvas words (as LAB06's): the module holds no copy of its own, so the stage passes these
    // as data attributes; the axis titles, headings and tags are above. A template's {0} and {1}
    // are filled by the module; the C# helpers fill them the same way for the SVG.

    /// <summary>The label of the line π on the convergence chart.</summary>
    public const string PiLabel = "π";

    /// <summary>The below counter template: "◂ {0} below".</summary>
    public virtual string BelowTemplate => "◂ {0} below";

    /// <summary>The below counter: "◂ 3 below".</summary>
    public virtual string Below(long below) => Fill(BelowTemplate, below);

    /// <summary>The above counter template: "above {0} ▸".</summary>
    public virtual string AboveTemplate => "above {0} ▸";

    /// <summary>The above counter: "above 3 ▸".</summary>
    public virtual string Above(long above) => Fill(AboveTemplate, above);

    /// <summary>The square's caption template past the dot limit under hit or miss (DS-14).</summary>
    public virtual string SquareCaptionHitOrMissTemplate =>
        "First 20 000 of {0} points shown as dots; the rest as density.";

    /// <summary>The square's caption template past the dot limit under mean value (DS-14).</summary>
    public virtual string SquareCaptionMeanValueTemplate => "First 20 000 of {0} points shown.";

    /// <summary>
    /// The square's caption at <paramref name="k"/> points past the dot limit: "First 20 000 of
    /// 40 000 points shown as dots; the rest as density." under hit or miss, "First 20 000 of
    /// 40 000 points shown." under mean value. At or below the limit the caption row stays empty,
    /// which the chart model decides.
    /// </summary>
    public virtual string SquareCaption(long k, Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => Fill(SquareCaptionHitOrMissTemplate, k),
        Lab07Estimator.MeanValue => Fill(SquareCaptionMeanValueTemplate, k),
        _ => throw Unknown(nameof(estimator), estimator),
    };

    /// <summary>The spread chart's caption template at k &gt;= 1 and R &gt;= 2: "{0} replicates at {1} points each".</summary>
    public virtual string SpreadCaptionTemplate => "{0} replicates at {1} points each";

    /// <summary>The spread chart's caption at k = 1 and R &gt;= 2: "{0} replicates at 1 point each" (UX-1).</summary>
    public virtual string SpreadCaptionOnePointTemplate => "{0} replicates at {1} point each";

    /// <summary>
    /// The spread chart's caption: "5 replicates at 20 000 points each", "5 replicates at 1 point
    /// each" at k = 1.
    /// </summary>
    public virtual string SpreadCaption(long replicates, long k) =>
        Fill(k == 1 ? SpreadCaptionOnePointTemplate : SpreadCaptionTemplate, replicates, k);

    /// <summary>The spread chart's caption at k = 0.</summary>
    public virtual string NoPointsYet => "No points yet.";

    /// <summary>The spread chart's caption at R = 1 and k &gt;= 1 (DEC-171).</summary>
    public virtual string OneReplicate => "One replicate: the spread needs at least 2.";

    // "5 replicates", "1 replicate"; grouped by U+00A0 in a sans sentence (prose, DEC-183), by
    // U+202F in the live region's announcement.
    private static string Replicates(long replicates, bool prose = true) =>
        (prose ? NumberFormat.Prose.Integer(replicates) : NumberFormat.Integer(replicates))
        + (replicates == 1 ? " replicate" : " replicates");

    // "20 000 points", "1 point", after "at".
    private static string AtPoints(long k) => NumberFormat.Prose.Integer(k) + (k == 1 ? " point" : " points");

    // The estimator as the summary names it: "hit or miss", "mean value".
    private static string EstimatorSummaryName(Lab07Estimator estimator) => estimator switch
    {
        Lab07Estimator.HitOrMiss => "hit or miss",
        Lab07Estimator.MeanValue => "mean value",
        _ => throw Unknown(nameof(estimator), estimator),
    };

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
