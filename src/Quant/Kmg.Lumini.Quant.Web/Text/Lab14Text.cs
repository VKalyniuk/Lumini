using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// Which spread is missing when a LAB14 value is <see cref="NoSpread"/> (spec Q-066, *The panel and
/// readouts*; Q-065 *Domain* 9): the engine reports one reason for three causes, and the readout
/// that shows the value knows which one it is, by Q-065's precedence.
/// </summary>
public enum Lab14NoSpread
{
    /// <summary>
    /// Every shown x is equal (<c>Sxx = 0</c>): b̂₀, b̂₁, their standard errors, intervals, t and p,
    /// R², r, the residual SE, the least-squares SSE, the leverage, b̂₁ without the point on its own
    /// Sxx, the reverse rows and the Fit OLS hint.
    /// </summary>
    X,

    /// <summary>
    /// Every shown y is equal (<c>Syy = 0</c>): R², r, the slope of x on y and the product of
    /// slopes; also the theory's R² and ρ.
    /// </summary>
    Y,

    /// <summary>The residuals have no spread (the slope's standard error is 0): t and p.</summary>
    Residuals,
}

/// <summary>
/// LAB14's UI strings (spec Q-066, "Q-066 copy - the LAB14 page": *Head*, *Paper*, *Panel*,
/// *Presets and Try this*, *Readouts*, *Charts*, *Theory block* and *What you see*), verbatim: the
/// page's description, the paper header, the "What you see" block, the Theory and its caveats,
/// presets, Try this, the panel's labels, groups, Fit OLS and its note, the readouts with their
/// tooltips and undefined reasons, the constant-noise note, the phone strip, the announcement and
/// the summary, the accessible names, the legend, and the scatter's, the SSE map's and the residual
/// plot's axes, headings and captions. Its formulas are in <see cref="Formulas.Lab14Theory"/>;
/// strings every lab shares are in <see cref="LabText"/>; the card's strings, the header title and
/// question among them, are in <see cref="CatalogueText"/>; the Methodology paragraph is in
/// <see cref="MethodologyText"/>. A template's {0} is filled by the stage module from <c>data-*</c>
/// attributes (lab-stage/kinds/regression.js), or here by the matching method. LAB14 has no
/// constraint and no product limit, so it has no limit message. The Spanish and Ukrainian
/// subclasses, <see cref="Lab14TextEs"/> and <see cref="Lab14TextUk"/>, came by the translation recipe.
/// </summary>
public class Lab14Text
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
        "Drag a line through a cloud of points, watch its squared errors, and see how least squares, its standard "
        + "errors, outliers and uneven noise behave. Runs in your browser.";

    // The paper section: a book, in French (DEC-454, DEC-445, DEC-422).

    /// <summary>
    /// The work's citation under the essay, plain text, no link (DEC-418), as published in every
    /// language (DEC-445): the first edition, Firmin Didot 1805, and its nine-page appendix.
    /// </summary>
    public const string PaperCitation =
        "Legendre, A.-M. (1805). Nouvelles méthodes pour la détermination des orbites des comètes. Paris: Firmin "
        + "Didot. Appendix, \"Sur la méthode des moindres quarrés\", pp. 72–80.";

    /// <summary>
    /// The paper section's essay (DEC-419, DEC-423), one paragraph each. Declared above
    /// <see cref="Paper"/>, which reads it: static initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "Around 1800 astronomers had more observations of a comet or a planet than unknowns in its orbit, and the "
        + "observations disagreed slightly with each other. Every rule for combining them - averaging selected "
        + "equations, minimising the largest error - was a craft of its own.",
        "Adrien-Marie Legendre, a Paris mathematician working on comet orbits and on the length of the metre, closed "
        + "his 1805 book with a nine-page appendix proposing one general rule: choose the unknowns that make the sum "
        + "of the squares of the errors as small as possible. The rule leads to a small set of linear equations, the "
        + "normal equations, that anyone can solve, and it gives the ordinary mean when there is a single unknown.",
        "Four years later Carl Friedrich Gauss published the same method, said he had used it since 1795 and "
        + "justified it with the normal law of errors, which started a famous priority dispute. Later in the century "
        + "Galton's work on heredity gave the fitted line the name it still has, regression.",
    ];

    /// <summary>
    /// LAB14's paper section: the year 1805, the essay and Legendre's book, cited as plain text
    /// (<see cref="PaperCitation"/>), the citation in French (spec Q-060, R9).
    /// </summary>
    public LabPaperEntry Paper => new(1805, PaperParagraphs, PaperCitation, CitationLanguage: "fr");

    /// <summary>The work's language after its citation: "{lead} {citation} (in French)".</summary>
    public virtual string PaperLanguage => "in French";

    /// <summary>The work is a book: the section reads "About the book" and "Book:" (DEC-422).</summary>
    public const bool PaperIsBook = true;

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each dot is one (x, y) pair. The dashed line is the truth, the solid line the least-squares fit, and the line "
        + "with two handles is yours: drag a handle, or the dot on the map, and watch your SSE. The map shows SSE for "
        + "every line; its lowest point is least squares.";

    // Theory: five paragraphs, each after its bold title (LAB14-6); the formulas are
    // Formulas.Lab14Theory.

    /// <summary>The title of the Theory paragraph on least squares.</summary>
    public virtual string TheoryLeastSquaresTitle => "Least squares.";

    /// <summary>The Theory paragraph on least squares: the errors, SSE, the normal equations and the bowl.</summary>
    public virtual string TheoryLeastSquares =>
        "For a line c₀ + c₁x the errors are eᵢ = yᵢ − c₀ − c₁xᵢ; least squares picks the line with the smallest "
        + "SSE = Σeᵢ². Setting both derivatives to zero gives the normal equations, so b̂₁ = Σ(x − x̄)(y − ȳ) / "
        + "Σ(x − x̄)² and b̂₀ = ȳ − b̂₁x̄; the SSE of any other line is the least-squares SSE plus a positive bowl, "
        + "which is the map.";

    /// <summary>The title of the Theory paragraph on the standard errors.</summary>
    public virtual string TheoryHowSureTitle => "How sure.";

    /// <summary>The Theory paragraph on the standard errors, the t test and the interval.</summary>
    public virtual string TheoryHowSure =>
        "With sₑ² = SSE/(n − 2), se(b̂₁) = sₑ/√Σ(x − x̄)²; (b̂₁ − b₁)/se(b̂₁) follows Student's t with n − 2 degrees "
        + "of freedom when the noise is normal with constant variance; with b₁ = 0 this gives the test, and it gives "
        + "the 95 % interval.";

    /// <summary>The title of the Theory paragraph on correlation.</summary>
    public virtual string TheoryCorrelationTitle => "Correlation.";

    /// <summary>The Theory paragraph on correlation and the regression of x on y.</summary>
    public virtual string TheoryCorrelation =>
        "b̂₁ = r·sᵧ/sₓ. Regressing x on y gives a different line, slope r·sₓ/sᵧ; the two slopes multiply to r², "
        + "so the two lines coincide only when r = 1 or r = −1.";

    /// <summary>The title of the Theory paragraph on what breaks least squares.</summary>
    public virtual string TheoryWhatBreaksItTitle => "What breaks it.";

    /// <summary>The Theory paragraph on leverage and uneven noise.</summary>
    public virtual string TheoryWhatBreaksIt =>
        "A point far from x̄ has high leverage, 1/n + (x − x̄)²/Σ(x − x̄)², and can move the slope alone. Noise that "
        + "grows with the distance of x from 0 leaves b̂₁ unbiased but makes the classical standard errors wrong.";

    /// <summary>The title of the Theory paragraph on finance.</summary>
    public virtual string TheoryInFinanceTitle => "In finance.";

    /// <summary>
    /// The Theory paragraph on finance (LAB14-6), a template: {0} is the link to LAB09, whose text is
    /// LAB09's exact title (<see cref="CatalogueText.Lab09Title"/>).
    /// </summary>
    public virtual string TheoryInFinanceTemplate =>
        "The {0} lab fits the same line to excess returns; there b̂₁ is the beta estimate and b̂₀ the alpha estimate.";

    /// <summary>
    /// <see cref="TheoryInFinanceTemplate"/> split at its {0}: the text before the link to LAB09 and
    /// the text after it.
    /// </summary>
    public (string Before, string After) TheoryInFinanceParts
    {
        get
        {
            var template = TheoryInFinanceTemplate;
            var at = template.IndexOf("{0}", StringComparison.Ordinal);
            return (template[..at], template[(at + 3)..]);
        }
    }

    /// <summary>
    /// The Theory block's first four paragraphs, each with its title, in the copy's order; the
    /// fifth, with the link, is <see cref="TheoryInFinanceTitle"/> and <see cref="TheoryInFinanceParts"/>.
    /// </summary>
    public IReadOnlyList<(string Title, string Text)> Theory =>
    [
        (TheoryLeastSquaresTitle, TheoryLeastSquares),
        (TheoryHowSureTitle, TheoryHowSure),
        (TheoryCorrelationTitle, TheoryCorrelation),
        (TheoryWhatBreaksItTitle, TheoryWhatBreaksIt),
    ];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "With the defaults' 50 points the slope estimate typically misses b₁ by about 0.08; four times the points "
        + "halves it.",
        "Changing a model value transforms the same random draws; more points add new ones at the end. Your line and "
        + "the extra point use no random number.",
        "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every point. Your line "
        + "and its errors are cut at the edges; a handle beyond them waits on the edge with an arrow pointing out.",
        "The intervals, t and p assume normal noise of constant spread; with h above 0 they stay unreliable however "
        + "many points you add.",
        "The map's colours follow the logarithm of SSE, so the floor of the bowl keeps its detail; with many points "
        + "the lowest SSE can fall inside one cell.",
        "The points are simulated from the model above, not measured data.",
    ];

    // Presets (labels; ids and values Q-065).

    /// <summary>A preset's label, by its Q-065 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "clean" => "Clean",
        "noisy" => "Noisy",
        "fan" => "Fan",
        "flat" => "Flat",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in Q-065's order (doc 04's *Shows*).

    /// <summary>The title of a Try-this experiment, by its Q-065 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-fit" => "Put your line on the true line",
        "try-leverage" => "Add a far point",
        "try-no-leverage" => "Add a central outlier",
        "try-fan" => "Make the noise fan out",
        "try-few" => "Fit five points",
        "try-two-lines" => "Regress x on y too",
        "try-no-slope" => "Fit a flat truth",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-065 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-fit" => "Close to the least-squares line, but its SSE is higher.",
        "try-leverage" => "A point far out in x drags the slope.",
        "try-no-leverage" => "A point in the middle lifts the line but barely turns it.",
        "try-fan" => "The residuals fan out; the slope's classical standard error is too small.",
        "try-few" => "The confidence intervals are wide.",
        "try-two-lines" => "Two different lines; their slopes multiply to r².",
        "try-no-slope" => "The slope test usually finds nothing.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters (the copy's *Panel*).

    /// <summary>The panel group of the model and the sample: b0, b1, s, h and n.</summary>
    public virtual string DataGroup => "Data";

    /// <summary>The panel group of the trial line: c0, c1 and Fit OLS.</summary>
    public virtual string TrialLineGroup => "Your line";

    /// <summary>The panel group of the extra point: its switch and, while it is on, x_o and y_o.</summary>
    public virtual string ExtraPointGroup => "Extra point";

    /// <summary>The panel group of the two views.</summary>
    public virtual string ShowGroup => "Show";

    /// <summary>
    /// A parameter's panel label, by its Q-065 id; also the label a rejected link key names
    /// (<c>noise</c> names "Noise s").
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "True intercept b₀",
        Lab14.SlopeId => "True slope b₁",
        Lab14.NoiseId => "Noise s",
        Lab14.HeteroskedasticityId => "Heteroskedasticity h",
        Lab14.PointsId => "Points n",
        Lab14.TrialInterceptId => "Intercept c₀",
        Lab14.TrialSlopeId => "Slope c₁",
        Lab14.ExtraId => "Extra point",
        Lab14.ExtraXId => "x of the point",
        Lab14.ExtraYId => "y of the point",
        Lab14.SquaresId => "Residual squares",
        Lab14.ReverseId => "Reverse regression (x on y)",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "True intercept b₀" is ("True
    /// intercept", "b₀") - so the markup can keep the symbol's case under a label whose case a token
    /// changes (spec Q-008). The extra point's x_o and y_o, whose symbol is the whole label, and the
    /// three switches have no symbol part.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab14.Definition.Parameter(parameterId).Kind == ParameterKind.Choice
            || parameterId is Lab14.ExtraXId or Lab14.ExtraYId)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>
    /// A numeric parameter's symbol, by its Q-065 id, as an input message names it: "x of the point
    /// must be between −6 and 6.".
    /// </summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab14.InterceptId => "b₀",
        Lab14.SlopeId => "b₁",
        Lab14.NoiseId => "s",
        Lab14.HeteroskedasticityId => "h",
        Lab14.PointsId => "n",
        Lab14.TrialInterceptId => "c₀",
        Lab14.TrialSlopeId => "c₁",
        Lab14.ExtraXId => "x of the point",
        Lab14.ExtraYId => "y of the point",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB13's: <c>s</c>, <c>t</c> and <c>v</c> are
    /// named by <see cref="LabNotice.SharedKeyLabel"/>; a parameter key names the panel label of
    /// <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    /// <summary>The button that sets the trial line to the least-squares line (Q-065 R5).</summary>
    public virtual string FitOls => "Fit OLS";

    /// <summary>
    /// Fit OLS's description while it is enabled; while the shown fit is undefined its hint is the
    /// fit's undefined reason (<see cref="ForUndefined"/> with <see cref="Lab14NoSpread.X"/>), and
    /// while there is no result it has none (DEC-54).
    /// </summary>
    public virtual string FitOlsTooltip => "Set your line to the least-squares line.";

    /// <summary>The note under Fit OLS after a fit clamped to the sliders' ranges.</summary>
    public virtual string FitOlsClampNote =>
        "The least-squares line lies outside the slider range; your line stops at its edge.";

    // The work warning (ENG-63, DEC-49).

    /// <summary>The work-warning line for <paramref name="points"/> n: "n = 1 000 points".</summary>
    public virtual string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} points";
    }

    // Undefined readouts (Q-065 *Domain*; the copy's *Readouts*).

    /// <summary>The reason of "SSE, your line" with no point shown.</summary>
    public virtual string NeedsOnePoint => "Needs at least 1 point.";

    /// <summary>
    /// The reason of a value that needs two points; also the SSE map's and the residual plot's
    /// caption under fewer than 2 points (<c>data-needs-points</c>).
    /// </summary>
    public virtual string NeedsTwoPoints => "Needs at least 2 points.";

    /// <summary>The reason of the standard errors, the intervals, t, p and sₑ at two points.</summary>
    public virtual string NeedsThreePoints => "Needs at least 3 points.";

    /// <summary>
    /// The reason of a value every shown x being equal leaves undefined (<see cref="Lab14NoSpread.X"/>);
    /// also the residual plot's caption at <c>Sxx = 0</c> (<c>data-residuals-no-spread</c>).
    /// </summary>
    public virtual string XNoSpread => "No spread in x.";

    /// <summary>The reason of a value every shown y being equal leaves undefined (<see cref="Lab14NoSpread.Y"/>).</summary>
    public virtual string YNoSpread => "No spread in y.";

    /// <summary>The reason of t and p when the residuals have no spread (<see cref="Lab14NoSpread.Residuals"/>).</summary>
    public virtual string ResidualsNoSpread => "The residuals have no spread.";

    /// <summary>
    /// Why an empirical or theory value has no value. The engine's
    /// <c>NeedsAtLeastObservations(1)</c>, <c>(2)</c> and <c>(3)</c> read "Needs at least 1 point.",
    /// "Needs at least 2 points." and "Needs at least 3 points."; <see cref="NoSpread"/> reads the
    /// sentence of <paramref name="noSpread"/>, the cause the caller knows from the value it shows
    /// (<see cref="Lab14NoSpread"/>, Q-065 *Domain* 9's precedence); x's by default.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason, Lab14NoSpread noSpread = Lab14NoSpread.X) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } => NeedsOnePoint,
        NeedsAtLeastObservations { Count: 2 } => NeedsTwoPoints,
        NeedsAtLeastObservations { Count: 3 } => NeedsThreePoints,
        NoSpread => noSpread switch
        {
            Lab14NoSpread.X => XNoSpread,
            Lab14NoSpread.Y => YNoSpread,
            Lab14NoSpread.Residuals => ResidualsNoSpread,
            _ => throw new ArgumentOutOfRangeException(nameof(noSpread), noSpread, "Unknown no-spread case."),
        },
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts (the copy's *Readouts*): the progress row first, then one row per value with a
    // sample and a theory column; the reverse rows only with the reverse view, the extra rows only
    // with the extra point.

    /// <summary>Readout "Points", the progress row, first in the readouts.</summary>
    public virtual string Points => "Points";

    /// <summary>Tooltip of "Points".</summary>
    public virtual string PointsTooltip =>
        "Points drawn so far and the sample size n. With the extra point on, every readout uses it too.";

    /// <summary>The Points readout: "25 / 50 points".</summary>
    public virtual string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} points";

    /// <summary>The sample column's heading.</summary>
    public virtual string SampleColumn => "Sample";

    /// <summary>The theory column's heading.</summary>
    public virtual string TheoryColumn => "Theory";

    /// <summary>An interval readout: "0.712 to 0.934", the lower and upper ends already formatted.</summary>
    public virtual string Interval(string lower, string upper) => $"{lower} to {upper}";

    /// <summary>Readout "SSE, your line", the trial line's sum of squares.</summary>
    public virtual string TrialSse => "SSE, your line";

    /// <summary>Tooltip of "SSE, your line".</summary>
    public virtual string TrialSseTooltip =>
        "Sum of the squared vertical errors of your line c₀ + c₁x over the shown points.";

    /// <summary>Readout "SSE, least squares".</summary>
    public virtual string LeastSquaresSse => "SSE, least squares";

    /// <summary>Tooltip of "SSE, least squares".</summary>
    public virtual string LeastSquaresSseTooltip =>
        "The lowest SSE any straight line can reach; the least-squares line reaches it.";

    /// <summary>Readout "b̂₀", the intercept estimate.</summary>
    public const string InterceptEstimate = "b̂₀";

    /// <summary>Tooltip of "b̂₀".</summary>
    public virtual string InterceptEstimateTooltip => "Least-squares intercept, ȳ − b̂₁x̄.";

    /// <summary>The intercept estimate's theory, "b₀".</summary>
    public const string TrueIntercept = "b₀";

    /// <summary>Tooltip of "b₀".</summary>
    public virtual string TrueInterceptTooltip => "The true intercept.";

    /// <summary>Readout "SE of b̂₀".</summary>
    public virtual string InterceptStandardError => "SE of b̂₀";

    /// <summary>Tooltip of "SE of b̂₀".</summary>
    public virtual string InterceptStandardErrorTooltip =>
        "Standard error of b̂₀, sₑ·√(1/n + x̄²/∑(x − x̄)²); it assumes constant noise.";

    /// <summary>Readout "95 % interval for b₀".</summary>
    public virtual string InterceptInterval => "95 % interval for b₀";

    /// <summary>Tooltip of "95 % interval for b₀".</summary>
    public virtual string InterceptIntervalTooltip =>
        "b̂₀ ± t·SE, t from Student's t with n − 2 degrees of freedom. With constant noise it covers b₀ in about 95 "
        + "runs of 100.";

    /// <summary>Readout "b̂₁", the slope estimate.</summary>
    public const string SlopeEstimate = "b̂₁";

    /// <summary>Tooltip of "b̂₁".</summary>
    public virtual string SlopeEstimateTooltip => "Least-squares slope, ∑(x − x̄)(y − ȳ)/∑(x − x̄)².";

    /// <summary>The slope estimate's theory, "b₁".</summary>
    public const string TrueSlope = "b₁";

    /// <summary>Tooltip of "b₁".</summary>
    public virtual string TrueSlopeTooltip => "The true slope.";

    /// <summary>Readout "SE of b̂₁".</summary>
    public virtual string SlopeStandardError => "SE of b̂₁";

    /// <summary>Tooltip of "SE of b̂₁".</summary>
    public virtual string SlopeStandardErrorTooltip =>
        "Standard error of b̂₁, sₑ/√∑(x − x̄)²; it assumes constant noise.";

    /// <summary>Readout "95 % interval for b₁".</summary>
    public virtual string SlopeInterval => "95 % interval for b₁";

    /// <summary>Tooltip of "95 % interval for b₁".</summary>
    public virtual string SlopeIntervalTooltip =>
        "b̂₁ ± t·SE, t from Student's t with n − 2 degrees of freedom. With constant noise it covers b₁ in about 95 "
        + "runs of 100.";

    /// <summary>Readout "t for b̂₁ = 0".</summary>
    public virtual string SlopeT => "t for b̂₁ = 0";

    /// <summary>Tooltip of "t for b̂₁ = 0".</summary>
    public virtual string SlopeTTooltip =>
        "b̂₁ divided by its standard error: how many standard errors the slope lies from 0.";

    /// <summary>Readout "p-value".</summary>
    public virtual string SlopePValue => "p-value";

    /// <summary>Tooltip of "p-value".</summary>
    public virtual string SlopePValueTooltip =>
        "Two-sided p-value of that t, from Student's t with n − 2 degrees of freedom; below 0.05 the slope is "
        + "significant at 5 %.";

    /// <summary>Readout "R²"; also its theory's label.</summary>
    public const string RSquared = "R²";

    /// <summary>Tooltip of "R²".</summary>
    public virtual string RSquaredTooltip =>
        "Share of the variance of y the least-squares line explains, 1 − SSE/∑(y − ȳ)².";

    /// <summary>Tooltip of the theory R²; also of the product of slopes' theory.</summary>
    public virtual string TheoryRSquaredTooltip =>
        "3b₁²/(3b₁² + σ²), with σ² = s²(1 + 3h + 3h²) the noise variance averaged over x; x is uniform on [−3, 3], "
        + "variance 3.";

    /// <summary>Readout "r", the sample correlation.</summary>
    public const string Correlation = "r";

    /// <summary>Tooltip of "r".</summary>
    public virtual string CorrelationTooltip => "Sample correlation of x and y; r² = R².";

    /// <summary>The correlation's theory, "ρ" (the theory r).</summary>
    public const string TrueCorrelation = "ρ";

    /// <summary>Tooltip of "ρ".</summary>
    public virtual string TrueCorrelationTooltip => "The true correlation of x and y, the sign of b₁ times √R².";

    /// <summary>Readout "Residual SE sₑ".</summary>
    public virtual string ResidualStandardError => "Residual SE sₑ";

    /// <summary>Tooltip of "Residual SE sₑ".</summary>
    public virtual string ResidualStandardErrorTooltip => "√(SSE/(n − 2)), the typical size of a residual.";

    /// <summary>The residual standard error's theory, "Residual SE".</summary>
    public virtual string TheoryResidualStandardError => "Residual SE";

    /// <summary>Tooltip of the theory "Residual SE".</summary>
    public virtual string TheoryResidualStandardErrorTooltip =>
        "s·√(1 + 3h + 3h²), the noise's standard deviation averaged over x; s when h = 0.";

    /// <summary>Readout "Slope of x on y" (dx/dy = r·sₓ/sᵧ), only with the reverse view.</summary>
    public virtual string ReverseSlope => "Slope of x on y";

    /// <summary>Tooltip of "Slope of x on y".</summary>
    public virtual string ReverseSlopeTooltip => "Slope dx/dy of the line that predicts x from y, r·sₓ/sᵧ.";

    /// <summary>Readout "Product of slopes", only with the reverse view; its theory is the theory R² (LAB14-3).</summary>
    public virtual string SlopeProduct => "Product of slopes";

    /// <summary>Tooltip of "Product of slopes".</summary>
    public virtual string SlopeProductTooltip => "b̂₁ times the slope of x on y; it always equals r².";

    /// <summary>Readout "b̂₁ without the point", only with the extra point.</summary>
    public virtual string SlopeWithoutExtra => "b̂₁ without the point";

    /// <summary>Tooltip of "b̂₁ without the point".</summary>
    public virtual string SlopeWithoutExtraTooltip =>
        "The least-squares slope of the drawn points alone, the extra point left out.";

    /// <summary>Readout "Leverage of the point", only with the extra point.</summary>
    public virtual string ExtraLeverage => "Leverage of the point";

    /// <summary>Tooltip of "Leverage of the point".</summary>
    public virtual string ExtraLeverageTooltip =>
        "1/n + (xₒ − x̄)²/∑(x − x̄)², with n and the sums counting the point: near 1/n in the middle of the data, up "
        + "to 1 far out in x.";

    /// <summary>The note under the readouts exactly when h &gt; 0 (LAB14-5); no number.</summary>
    public virtual string ConstantNoiseNote =>
        "The noise grows with the distance of x from 0, but these standard errors assume it is constant: here they are unreliable, and the "
        + "slope's is too small.";

    // The readouts' announcement (A11Y-06).

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only, after a drag ends and
    /// never during it: "{k} of {n} points. Slope estimate {b̂₁}, true {b₁}. Intercept estimate {b̂₀},
    /// true {b₀}. Your SSE {sse}, least squares {sse*}. R² {r2}, theory {r2t}." The estimates read
    /// through <see cref="NumberFormat.EstimateSpoken"/>, an undefined one "—"; the true values
    /// through <see cref="NumberFormat.RealSpoken"/>.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var theory = snapshot.Theory;
        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} of {NumberFormat.Prose.Integer(snapshot.Points)} points. "
            + $"Slope estimate {NumberFormat.EstimateSpoken(fit.Slope, Powers)}, true {NumberFormat.RealSpoken(theory.Slope, Powers)}. "
            + $"Intercept estimate {NumberFormat.EstimateSpoken(fit.Intercept, Powers)}, true {NumberFormat.RealSpoken(theory.Intercept, Powers)}. "
            + $"Your SSE {NumberFormat.EstimateSpoken(snapshot.TrialSse, Powers)}, least squares {NumberFormat.EstimateSpoken(fit.Sse, Powers)}. "
            + $"R² {NumberFormat.EstimateSpoken(fit.RSquared, Powers)}, theory {NumberFormat.EstimateSpoken(theory.RSquared, Powers)}.";
    }

    // The phone strip (under 768 px): Points, then the slope pair, then the trial line's SSE.

    /// <summary>The strip's points.</summary>
    public virtual string StripPoints => "Points";

    /// <summary>The strip's slope pair: "b̂₁ | b₁".</summary>
    public const string StripSlope = "b̂₁ | b₁";

    /// <summary>The strip's trial-line SSE.</summary>
    public virtual string StripSse => "Your SSE";

    // Axes, headings and captions (the copy's *Charts*), the canvas's data-* attributes. The y
    // titles each have a ChartTitleWidths entry.

    /// <summary>The scatter's x-axis label (<c>data-axis-x</c>).</summary>
    public virtual string ScatterAxisX => "x";

    /// <summary>The scatter's y-axis label (<c>data-axis-y</c>).</summary>
    public virtual string ScatterAxisY => "y";

    /// <summary>
    /// The scatter's caption template when c &gt; 0 dots are beyond the axes (<c>data-outside</c>):
    /// "{0} of {1} points beyond the chart's edges", {1} the drawn points P.
    /// </summary>
    public virtual string ScatterOutsideTemplate => "{0} of {1} points beyond the chart's edges";

    /// <summary>The scatter's caption: "3 of 50 points beyond the chart's edges".</summary>
    public virtual string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <summary>What joins the scatter's captions on its caption row: the site separator, as LAB09's.</summary>
    public const string CaptionSeparator = SiteText.Separator;

    /// <summary>The SSE map's heading (<c>data-map-heading</c>).</summary>
    public virtual string MapHeading => "Sum of squared errors over (c₀, c₁)";

    /// <summary>The SSE map's x-axis label (<c>data-map-axis-x</c>).</summary>
    public virtual string MapAxisX => "Intercept c₀";

    /// <summary>The SSE map's y-axis label (<c>data-map-axis-y</c>).</summary>
    public virtual string MapAxisY => "Slope c₁";

    /// <summary>
    /// The SSE map's caption while its contours are drawn (<c>data-map-contours</c>); the chart
    /// summary reads the same sentence.
    /// </summary>
    public virtual string MapContours => "Contour lines at 1.25, 1.5, 2, 3, 5 and 9 times the lowest SSE.";

    /// <summary>
    /// The SSE map's caption at <c>Sxx = 0</c>, cells shown and no contours
    /// (<c>data-map-no-spread</c>); the chart summary reads the same sentence.
    /// </summary>
    public virtual string MapNoSpread => "No spread in x: the lowest SSE lies along a line, so there are no contours.";

    /// <summary>The residual plot's heading (<c>data-residuals-heading</c>).</summary>
    public virtual string ResidualsHeading => "Residuals";

    /// <summary>The residual plot's x-axis label (<c>data-residuals-axis-x</c>).</summary>
    public virtual string ResidualsAxisX => "x";

    /// <summary>The residual plot's y-axis label (<c>data-residuals-axis-y</c>).</summary>
    public virtual string ResidualsAxisY => "Residual";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's (the scatter's) accessible name.</summary>
    public virtual string StageChartLabel =>
        "Points (x, y) as a scatter, with the true line, the least-squares line and your line";

    /// <summary>The SSE map's accessible name.</summary>
    public virtual string MapChartLabel =>
        "Sum of squared errors for every line, over intercept c₀ and slope c₁, with your line and the least-squares "
        + "minimum";

    /// <summary>The residual plot's accessible name.</summary>
    public virtual string ResidualsChartLabel => "Least-squares residuals against x";

    /// <summary>The canvas's accessible name: it draws every chart.</summary>
    public virtual string CanvasLabel => "Points with three lines, the SSE map and the residuals";

    /// <summary>
    /// The summary sentence of the stage (<c>#lab14-summary</c>, A11Y-04) at point
    /// <paramref name="k"/> of <paramref name="parameters"/>, from <paramref name="snapshot"/>: the
    /// true line and the trial line in the plain format; the least-squares slope, the trial line's
    /// SSE and the least-squares SSE at 4 significant digits or "—"; "1 point" at k = 1; without a
    /// least-squares slope, the "There is no least-squares line" sentence with the fit's reason; at
    /// k = 0 the "No points yet" sentence. Then, in this order where they apply,
    /// <see cref="MapNoDataSentence"/> (fewer than 2 shown points), the map's caption
    /// (<see cref="MapContours"/> while the contours are drawn, <see cref="MapNoSpread"/> at
    /// <c>Sxx = 0</c>), <see cref="ExtraSentence"/>, <see cref="SquaresSentence"/>,
    /// <see cref="ReverseSentence"/> and <see cref="HeteroskedasticSentence"/>.
    /// </summary>
    public virtual string ChartSummary(long k, Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var fit = snapshot.Fit;
        var trueLine = $"the true line of intercept {NumberFormat.Prose.Plain(parameters.Intercept)} and slope "
            + $"{NumberFormat.Prose.Plain(parameters.Slope)} (dashed)";
        var trialLine = $"your line of intercept {NumberFormat.Prose.Plain(parameters.TrialIntercept)} and slope "
            + $"{NumberFormat.Prose.Plain(parameters.TrialSlope)}";

        string lead;
        if (k < 1)
        {
            lead = $"No points yet: {trueLine} and {trialLine} are drawn.";
        }
        else
        {
            var points = k == 1 ? "1 point" : $"{NumberFormat.Prose.Integer(k)} points";
            const string below =
                " Below, the SSE map over (c₀, c₁) with your line's dot and the least-squares minimum, and the "
                + "least-squares residuals against x.";
            if (fit.Slope.IsDefined)
            {
                lead = $"{points} (x, y) with {trueLine}, the least-squares line of slope {ProseReal(fit.Slope)}, and "
                    + $"{trialLine}, whose SSE is {ProseReal(snapshot.TrialSse)} against the least-squares "
                    + $"{ProseReal(fit.Sse)}.{below}";
            }
            else
            {
                var sse = snapshot.TrialSse.IsDefined ? $", whose SSE is {ProseReal(snapshot.TrialSse)}" : string.Empty;
                lead = $"{points} (x, y) with {trueLine} and {trialLine}{sse}. There is no least-squares line. "
                    + $"{ForUndefined(fit.Slope.Reason!)}{below}";
            }
        }

        var map = fit.Count < 2
            ? MapNoDataSentence
            : fit.Intercept.IsDefined
                ? " " + MapContours
                : fit.Sxx == 0 ? " " + MapNoSpread : string.Empty;

        return lead + map
            + (parameters.HasExtra ? ExtraSentence(parameters, snapshot) : string.Empty)
            + (parameters.ShowSquares ? SquaresSentence : string.Empty)
            + (parameters.ShowReverse ? ReverseSentence(snapshot) : string.Empty)
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame): no point is drawn yet, so it names the points computed in the
    /// browser and the true and trial lines drawn meanwhile; with h &gt; 0 it ends with
    /// <see cref="HeteroskedasticSentence"/>.
    /// </summary>
    public virtual string AboveLevelSummary(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Too many points to compute in advance: {NumberFormat.Prose.Integer(parameters.Points)} points are "
            + "computed in your browser. Shown meanwhile: the true line of intercept "
            + $"{NumberFormat.Prose.Plain(parameters.Intercept)} and slope {NumberFormat.Prose.Plain(parameters.Slope)} "
            + $"and your line of intercept {NumberFormat.Prose.Plain(parameters.TrialIntercept)} and slope "
            + $"{NumberFormat.Prose.Plain(parameters.TrialSlope)}."
            + (parameters.Heteroskedasticity > 0 ? HeteroskedasticSentence(parameters) : string.Empty);
    }

    /// <summary>The summary's sentence while fewer than 2 points are shown, after a space.</summary>
    public virtual string MapNoDataSentence => " The SSE map and the residuals need at least 2 points.";

    /// <summary>
    /// The summary's sentence while the extra point is on, after a space: its place in the plain
    /// format, its leverage and the least-squares slope without it at 4 significant digits, "—"
    /// when undefined.
    /// </summary>
    public virtual string ExtraSentence(Lab14Parameters parameters, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(snapshot);
        var leverage = snapshot.ExtraLeverage is { } value ? ProseReal(value) : NumberFormat.Undefined;
        var without = snapshot.FitWithoutExtra is { } fit ? ProseReal(fit.Slope) : NumberFormat.Undefined;
        return $" The extra point sits at ({NumberFormat.Prose.Plain(parameters.ExtraX)}, "
            + $"{NumberFormat.Prose.Plain(parameters.ExtraY)}) with leverage {leverage}; without it the least-squares "
            + $"slope is {without}.";
    }

    /// <summary>The summary's sentence while the residual squares are drawn, after a space.</summary>
    public virtual string SquaresSentence => " Each of your line's errors is drawn as a square; their total area is your SSE.";

    /// <summary>
    /// The summary's sentence while the reverse regression is drawn, after a space: the sample R² at
    /// 4 significant digits, "—" when undefined.
    /// </summary>
    public virtual string ReverseSentence(Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return $" The dotted line regresses x on y; the two slopes multiply to r² = {ProseReal(snapshot.Fit.RSquared)}.";
    }

    /// <summary>The summary's sentence while h &gt; 0, after a space, h in the plain format.</summary>
    public virtual string HeteroskedasticSentence(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $" The noise grows with the distance of x from 0 (h = {NumberFormat.Prose.Plain(parameters.Heteroskedasticity)}).";
    }

    // Legend: one, after every chart, in three groups in chart order.

    /// <summary>The legend group of the scatter.</summary>
    public virtual string LegendScatterGroup => "Scatter";

    /// <summary>The scatter: the dots.</summary>
    public virtual string LegendPoints => "Points (dots)";

    /// <summary>The scatter: the newest dot.</summary>
    public virtual string LegendNewestPoint => "Newest point";

    /// <summary>The scatter: the true line.</summary>
    public virtual string LegendTrueLine => "True line (dashed)";

    /// <summary>The scatter: the least-squares line.</summary>
    public virtual string LegendLeastSquares => "Least squares";

    /// <summary>The scatter: the trial line.</summary>
    public virtual string LegendTrialLine => "Your line (with handles)";

    /// <summary>The scatter: the trial line's error segments.</summary>
    public virtual string LegendTrialErrors => "Your line's errors";

    /// <summary>The scatter: the residual squares, only with the squares view.</summary>
    public virtual string LegendSquares => "Squared errors";

    /// <summary>The scatter: the extra point, only with the extra point on.</summary>
    public virtual string LegendExtraPoint => "Extra point (ringed)";

    /// <summary>The scatter: the least-squares line without the extra point, only while it is drawn.</summary>
    public virtual string LegendWithoutExtra => "Least squares without the extra point (dashed)";

    /// <summary>The scatter: the regression of x on y, only with the reverse view.</summary>
    public virtual string LegendReverse => "Regression of x on y (dotted)";

    /// <summary>The legend group of the SSE map.</summary>
    public virtual string LegendMapGroup => "SSE map";

    /// <summary>The SSE map: the least-squares minimum.</summary>
    public virtual string LegendMapLeastSquares => "Least squares (ring)";

    /// <summary>The SSE map: the trial line's point.</summary>
    public virtual string LegendMapTrial => "Your line (dot)";

    /// <summary>The legend group of the residual plot.</summary>
    public virtual string LegendResidualsGroup => "Residuals";

    /// <summary>The residual plot: the least-squares residuals.</summary>
    public virtual string LegendResiduals => "Residuals of the least-squares line";

    /// <summary>The residual plot: the extra point's residual, only with the extra point on.</summary>
    public virtual string LegendExtraResidual => "Extra point's residual";

    // An estimate in prose at 4 significant digits, "—" when undefined.
    private static string ProseReal(Estimate estimate) =>
        estimate.IsDefined ? NumberFormat.Prose.Real(estimate.Value) : NumberFormat.Undefined;

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
