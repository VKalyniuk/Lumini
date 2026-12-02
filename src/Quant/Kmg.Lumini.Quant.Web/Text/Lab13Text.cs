using System.Globalization;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Parameters;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// LAB13's UI strings (spec Q-064, "Q-064 - LAB13 page copy": *LAB13 copy*, *Charts*, *Panel* and
/// *Readouts*), verbatim: the page's description, the paper header, the "What you see" block, the
/// Theory and its caveats, presets, Try this, the panel's labels, family options and notes, the
/// readouts with their undefined reasons and the matrix entries' spoken names, and the joint and
/// slice charts' axes, headings, captions, legend and notes. Its formulas are in
/// <see cref="Formulas.Lab13Theory"/>; strings every lab shares are in <see cref="LabText"/>; the
/// card's strings, the header question among them, are in <see cref="CatalogueText"/>; the
/// Methodology paragraphs are in <see cref="MethodologyText"/>. A template's {0} is filled by the
/// stage module from <c>data-*</c> attributes, or here by the matching method. LAB13 has no
/// constraint and no product limit, so it has no limit message.
/// </summary>
public class Lab13Text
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
        "Draw pairs of random values, watch how they move together, and see what covariance and correlation measure - "
        + "and what they miss.";

    // The paper section (DEC-454; DEC-418, DEC-419, DEC-423).

    /// <summary>
    /// The work's citation under the essay, plain text, no link (DEC-418), as published in every
    /// language (DEC-445).
    /// </summary>
    public const string PaperCitation =
        "F. Galton, \"Co-relations and their measurement, chiefly from anthropometric data\", Proceedings of the Royal "
        + "Society of London 45, 1888.";

    /// <summary>
    /// The paper section's essay (DEC-419, DEC-423), one paragraph each, with no formula, no symbol
    /// and no language note. Declared above <see cref="Paper"/>, which reads it: static
    /// initializers run in textual order.
    /// </summary>
    public virtual IReadOnlyList<string> PaperParagraphs { get; } =
    [
        "In the 1880s Francis Galton ran an anthropometric laboratory in London where visitors paid a few pence to have "
        + "their height, arm span, grip and other features measured. He had already studied how the heights of "
        + "children relate to those of their parents, and found that unusually tall parents tend to have children who "
        + "are tall, but less unusually so. He called this regression. The question that followed was more general: "
        + "how closely do two measurements of the same person go together?",
        "In a paper read to the Royal Society in December 1888 Galton gave an answer. He measured each feature in units "
        + "of its own spread, so that height and forearm length became comparable, and found that the line relating "
        + "them then had one slope that worked in both directions. That single number, between no relation and a "
        + "perfect one, he called the index of co-relation. Karl Pearson later gave it the formula used today, the "
        + "product-moment correlation.",
        "Pearson used it to study heredity, and in 1904 Charles Spearman built a theory of intelligence on correlations "
        + "between test scores. Correlation became one of the most used numbers in science, and one of the most "
        + "misread. It measures how well a straight line describes two quantities together, nothing more. The lab "
        + "draws pairs with the same correlation from very different shapes, and pairs with no correlation at all that "
        + "are still tied to each other.",
    ];

    /// <summary>
    /// LAB13's paper section: the year 1888, the essay and Galton's paper, cited as plain text
    /// (<see cref="PaperCitation"/>). The paper is in English, so the section names no language.
    /// </summary>
    public LabPaperEntry Paper => new(1888, PaperParagraphs, PaperCitation);

    // What you see.

    /// <summary>The "What you see" block.</summary>
    public virtual string WhatYouSee =>
        "Each dot is one pair (X, Y). Along the top and the right, the histograms of X and of Y alone - the marginal "
        + "distributions. For the normal family the dashed ellipses hold about 39 % and 86 % of the pairs. The shaded "
        + "band picks the pairs whose X lies near x₀; the histogram below shows their Y - the conditional distribution "
        + "of Y given X near x₀ - with, for the normal family, its theoretical density. With the independent pair "
        + "shown, each dot sits at (σₓZ₁, σᵧZ₂); turning it off moves it to its correlated position, which is the "
        + "Cholesky factor at work.";

    // Theory (formulas from Formulas.Lab13Theory between the lead and the paragraphs).

    /// <summary>
    /// The lead of the Theory block, on covariance and correlation (LAB13-6): correlation measures
    /// linear dependence only, and ρ = 0 means independence for the bivariate normal alone.
    /// </summary>
    public virtual string TheoryLead =>
        "Covariance is the average product of the two deviations from their means: positive when they tend to be large "
        + "together, negative when one is large as the other is small. Its size depends on the units; dividing by both "
        + "standard deviations gives the correlation ρ, between −1 and 1, which does not. Correlation measures linear "
        + "dependence only: two quantities can be tightly linked and still have correlation 0, as the parabola family "
        + "shows. For the bivariate normal, ρ = 0 means independence; in general it does not. Anscombe's four data sets "
        + "of 1973 make the same point: equal correlations, entirely different pictures.";

    /// <summary>The Theory paragraph on the covariance matrix and the Cholesky factor (LAB13-6).</summary>
    public virtual string TheoryMatrices =>
        "The covariance matrix Σ collects both variances and the covariance. Every covariance matrix is positive "
        + "semidefinite: no combination of the variables has negative variance. In two dimensions any ρ between −1 and "
        + "1 is allowed, but three correlations can be impossible together: 0.9 between A and B and between B and C, "
        + "yet −0.9 between A and C, describes no data at all. The Cholesky factor L is the lower-triangular matrix "
        + "with L·Lᵀ = Σ; multiplying a pair of independent standard normals by L gives a pair with covariance Σ, "
        + "which is how correlated normals are made.";

    /// <summary>The Theory block's paragraphs after the lead and the formulas.</summary>
    public virtual IReadOnlyList<string> Theory => [TheoryMatrices];

    // Caveats.

    /// <summary>The Caveats block, one paragraph each.</summary>
    public virtual IReadOnlyList<string> Caveats { get; } =
    [
        "Every family has means 0 and variances σₓ² and σᵧ², so only the shape of the dependence differs.",
        "The Student t family has heavy tails: a few pairs far out move the sample covariance a lot, the correlation "
        + "less.",
        "Changing a model value transforms the same random draws; more points add new ones at the end.",
        "Dots beyond the chart's edges are not drawn but counted under it; the readouts use every point.",
        "The slice's theory is the value at x₀, the band's centre; the band has a width, so the sample settles "
        + "slightly away from it.",
    ];

    // Presets (labels; ids and values Q-063).

    /// <summary>A preset's label, by its Q-063 id.</summary>
    public virtual string PresetLabel(string id) => id switch
    {
        "independent" => "Independent (ρ = 0)",
        "strong-positive" => "Strong positive (ρ = 0.8)",
        "negative" => "Negative (ρ = −0.6)",
        "heavy-tails" => "Heavy tails (Student t, ρ = 0.6)",
        _ => throw Unknown(nameof(id), id),
    };

    // Try this, in Q-063's order.

    /// <summary>The title of a Try-this experiment, by its Q-063 id.</summary>
    public virtual string TryThisTitle(string id) => id switch
    {
        "try-scale" => "Units change covariance",
        "try-same-r" => "Same r, different picture",
        "try-zero-not-independent" => "Zero is not independent",
        "try-small-sample" => "Correlation out of nothing",
        "try-condition" => "Knowing X narrows Y",
        "try-cholesky" => "Watch L act",
        "try-near-singular" => "Almost one dimension",
        _ => throw Unknown(nameof(id), id),
    };

    /// <summary>What to watch for in a Try-this experiment, by its Q-063 id.</summary>
    public virtual string TryThisText(string id) => id switch
    {
        "try-scale" =>
            "σₓ doubles: the covariance doubles too, while r does not move. Correlation is covariance without the units.",
        "try-same-r" =>
            "The mixture family has the same theoretical ρ = 0.6 as the default, but most pairs are independent; a small "
            + "far cluster creates the whole correlation.",
        "try-zero-not-independent" =>
            "Y is X² plus noise: knowing X tells you a lot about Y, yet r is near 0. Correlation sees straight lines only.",
        "try-small-sample" =>
            "Twenty independent pairs: r is often 0.2 or more in size, by chance. Raise Points n and watch it settle "
            + "near 0.",
        "try-condition" =>
            "With ρ = 0.8 the pairs near x₀ = 2 have Y centred near 1.6 and spread by 0.6 instead of 1.",
        "try-cholesky" =>
            "These are the independent pairs (σₓZ₁, σᵧZ₂). Turn the switch off: every dot moves to L·(Z₁, Z₂) and the "
            + "circle becomes an ellipse.",
        "try-near-singular" =>
            "At ρ = 0.99 the lower-right entry of L is about 0.14: the pairs nearly lie on a line, and Σ is close to "
            + "singular.",
        _ => throw Unknown(nameof(id), id),
    };

    // Parameters (the copy's *Panel*).

    /// <summary>
    /// A parameter's panel label, by its Q-063 id, with its unit where it has one; also the label a
    /// rejected link key names.
    /// </summary>
    public virtual string ParameterLabel(string parameterId) => parameterId switch
    {
        Lab13.FamilyId => "Family",
        Lab13.CorrelationId => "Correlation ρ",
        Lab13.ScaleXId => "Scale σₓ",
        Lab13.ScaleYId => "Scale σᵧ",
        Lab13.PointsId => "Points n",
        Lab13.SliceCentreId => "Slice centre x₀ (in units of σₓ)",
        Lab13.IndependentId => "Show the independent pair (Z₁, Z₂)",
        Lab13.EllipseId => "Covariance ellipses",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>
    /// <see cref="ParameterLabel"/> split before its symbol - "Slice centre x₀ (in units of σₓ)" is
    /// ("Slice centre", "x₀ (in units of σₓ)") - so the markup can keep the symbol's and the unit's
    /// case under a label whose case a token changes (spec Q-008). The family select and the two
    /// switches have no symbol.
    /// </summary>
    public (string Name, string? Symbol) ParameterLabelParts(string parameterId)
    {
        var label = ParameterLabel(parameterId);
        if (Lab13.Definition.Parameter(parameterId).Kind == ParameterKind.Choice)
        {
            return (label, null);
        }

        var at = label.IndexOf(" " + ParameterSymbol(parameterId), StringComparison.Ordinal);
        return (label[..at], label[(at + 1)..]);
    }

    /// <summary>A numeric parameter's symbol, by its Q-063 id, as an input message names it.</summary>
    public virtual string ParameterSymbol(string parameterId) => parameterId switch
    {
        Lab13.CorrelationId => "ρ",
        Lab13.ScaleXId => "σₓ",
        Lab13.ScaleYId => "σᵧ",
        Lab13.PointsId => "n",
        Lab13.SliceCentreId => "x₀",
        _ => throw Unknown(nameof(parameterId), parameterId),
    };

    /// <summary>The family select's option for <paramref name="family"/>.</summary>
    public virtual string FamilyLabel(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "Normal",
        Lab13Family.StudentT => "Student t (3 degrees of freedom)",
        Lab13Family.Mixture => "Mixture with an outlier cluster",
        Lab13Family.Parabola => "Parabola (Y follows X², plus noise)",
        _ => throw Unknown(nameof(family), family),
    };

    /// <summary>The note under ρ, disabled, for the parabola family (LAB13-4).</summary>
    public virtual string CorrelationParabolaNote => "Correlation is 0 for this family.";

    /// <summary>The note under each of the two switches, disabled, outside the normal family (LAB13-4).</summary>
    public virtual string NormalFamilyOnlyNote => "Shown for the normal family only.";

    /// <summary>
    /// The label of a rejected link key (ENG-42), as LAB09's: <c>s</c>, <c>t</c> and <c>v</c> are
    /// named by <see cref="LabNotice.SharedKeyLabel"/>; a parameter key names the panel label of
    /// <paramref name="parameterId"/>.
    /// </summary>
    public string RejectedKeyLabel(string key, string? parameterId) => key switch
    {
        _ when parameterId is not null => ParameterLabel(parameterId),
        _ => throw Unknown(nameof(key), key),
    };

    // The work warning (ENG-63, DEC-49).

    /// <summary>The work-warning line for <paramref name="points"/> n: "n = 10 000 points".</summary>
    public virtual string WorkWarning(long points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        return $"n = {NumberFormat.Prose.WorkTotal(points)} points";
    }

    // Undefined readouts (Q-063 *Domain*; the copy's *Readouts*).

    /// <summary>The reason of a value that needs two points: every sample value at k = 0 and k = 1.</summary>
    public virtual string NeedsTwoPoints => "Needs at least 2 points.";

    /// <summary>The reason of the slice's mean while the slice is empty.</summary>
    public virtual string NeedsOnePointInSlice => "Needs at least 1 point in the slice.";

    /// <summary>The reason of the slice's standard deviation below two points in the slice.</summary>
    public virtual string NeedsTwoPointsInSlice => "Needs at least 2 points in the slice.";

    /// <summary>The reason of the sample Cholesky factor when the sample covariance is singular.</summary>
    public virtual string SingularCovariance => "The sample covariance is singular.";

    /// <summary>The reason of the sample correlation when X or Y has no spread.</summary>
    public virtual string NoSpreadInPoints => "No spread in the points.";

    /// <summary>
    /// The slice theory's note outside the normal family (LAB13-5): the readouts' reason, the slice
    /// chart's note.
    /// </summary>
    public virtual string SliceTheoryUnavailable => "Theory not available for this family";

    /// <summary>
    /// Why an empirical value has no value. Outside the slice, the engine's
    /// <c>NeedsAtLeastObservations(1)</c> and <c>NeedsAtLeastObservations(2)</c> both read "Needs at
    /// least 2 points.", as LAB09's: every sample value LAB13 shows needs two points. In the slice
    /// (<paramref name="inSlice"/>), <c>NeedsAtLeastObservations(1)</c> reads "Needs at least 1
    /// point in the slice." (the mean) and <c>NeedsAtLeastObservations(2)</c> "Needs at least 2
    /// points in the slice." (the standard deviation). <see cref="LabEngine.SingularCovariance"/>
    /// and <see cref="NoSpread"/> read their sentences.
    /// </summary>
    public virtual string ForUndefined(UndefinedReason reason, bool inSlice = false) => reason switch
    {
        NeedsAtLeastObservations { Count: 1 } when inSlice => NeedsOnePointInSlice,
        NeedsAtLeastObservations { Count: 2 } when inSlice => NeedsTwoPointsInSlice,
        NeedsAtLeastObservations { Count: 1 or 2 } => NeedsTwoPoints,
        LabEngine.SingularCovariance => SingularCovariance,
        NoSpread => NoSpreadInPoints,
        null => throw new ArgumentNullException(nameof(reason)),
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown undefined reason."),
    };

    // Readouts (the copy's *Readouts*): rows in its order, each with a sample and a theory column,
    // after the progress row; tooltips from the copy's *Island text*.

    /// <summary>Readout "Points", the progress row, first in the readouts.</summary>
    public virtual string Points => "Points";

    /// <summary>Tooltip of "Points".</summary>
    public virtual string PointsTooltip => "Pairs drawn so far and the sample size n. Every readout uses all of them.";

    /// <summary>The Points readout: "250 / 500 points".</summary>
    public virtual string PointsProgress(long k, long n) => $"{NumberFormat.Progress(k, n)} points";

    /// <summary>The sample column's heading, and the grid a matrix entry's spoken name names.</summary>
    public virtual string SampleColumn => "Sample";

    /// <summary>The theory column's heading, and the grid a matrix entry's spoken name names.</summary>
    public virtual string TheoryColumn => "Theory";

    /// <summary>Readout "Covariance".</summary>
    public virtual string Covariance => "Covariance";

    /// <summary>Readout "Correlation r", the sample correlation.</summary>
    public virtual string Correlation => "Correlation r";

    /// <summary>The correlation readout's theory, "ρ".</summary>
    public const string TheoryCorrelation = "ρ";

    /// <summary>Readout "Variance of X".</summary>
    public virtual string VarianceX => "Variance of X";

    /// <summary>Readout "Variance of Y".</summary>
    public virtual string VarianceY => "Variance of Y";

    /// <summary>Readout "Points in the slice".</summary>
    public virtual string SliceCount => "Points in the slice";

    /// <summary>Readout "Mean of Y in the slice".</summary>
    public virtual string SliceMean => "Mean of Y in the slice";

    /// <summary>Readout "SD of Y in the slice".</summary>
    public virtual string SliceStandardDeviation => "SD of Y in the slice";

    /// <summary>Readout "Covariance matrix Σ", a 2 x 2 grid in each column.</summary>
    public virtual string CovarianceMatrix => "Covariance matrix Σ";

    /// <summary>Readout "Cholesky factor L", a 2 x 2 grid in each column.</summary>
    public virtual string CholeskyFactor => "Cholesky factor L";

    /// <summary>The covariance matrix's symbol in a matrix entry's spoken name.</summary>
    public const string CovarianceMatrixSymbol = "Σ";

    /// <summary>The Cholesky factor's symbol in a matrix entry's spoken name.</summary>
    public const string CholeskyFactorSymbol = "L";

    /// <summary>Tooltip of "Covariance".</summary>
    public virtual string CovarianceTooltip =>
        "Sample covariance of X and Y, the average product of their deviations from the means, with divisor k − 1. "
        + "Always of the correlated pairs, also when the independent pair is shown.";

    /// <summary>Tooltip of the covariance's theory.</summary>
    public virtual string TrueCovarianceTooltip => "The true covariance ρσₓσᵧ; 0 for the parabola family.";

    /// <summary>Tooltip of "Correlation r".</summary>
    public virtual string CorrelationTooltip =>
        "Sample correlation: the covariance divided by both sample standard deviations. Between −1 and 1, and the "
        + "same in any units.";

    /// <summary>Tooltip of the correlation's theory, "ρ".</summary>
    public virtual string TrueCorrelationTooltip => "The true correlation ρ; 0 for the parabola family.";

    /// <summary>Tooltip of "Variance of X".</summary>
    public virtual string VarianceXTooltip => "Sample variance of X, with divisor k − 1.";

    /// <summary>Tooltip of the variance of X's theory: a formula, the same in every language.</summary>
    public const string TrueVarianceXTooltip = "σₓ².";

    /// <summary>Tooltip of "Variance of Y".</summary>
    public virtual string VarianceYTooltip => "Sample variance of Y, with divisor k − 1.";

    /// <summary>Tooltip of the variance of Y's theory: a formula, the same in every language.</summary>
    public const string TrueVarianceYTooltip = "σᵧ².";

    /// <summary>Tooltip of "Points in the slice".</summary>
    public virtual string SliceCountTooltip => "Points whose X lies in the shaded band, within 0.25σₓ of its centre x₀σₓ.";

    /// <summary>The reason the slice count's theory cell shows "—".</summary>
    public virtual string SliceCountNoTheory => "A count has no theory value.";

    /// <summary>Tooltip of "Mean of Y in the slice".</summary>
    public virtual string SliceMeanTooltip => "Mean of Y over the points in the slice.";

    /// <summary>Tooltip of the slice mean's theory.</summary>
    public virtual string TrueSliceMeanTooltip =>
        "The normal family's conditional mean at the band's centre, ρσᵧx₀; 0 for the independent pair.";

    /// <summary>Tooltip of "SD of Y in the slice".</summary>
    public virtual string SliceSdTooltip =>
        "Standard deviation of Y over the points in the slice, with divisor (points in the slice) − 1.";

    /// <summary>Tooltip of the slice standard deviation's theory.</summary>
    public virtual string TrueSliceSdTooltip =>
        "The normal family's conditional standard deviation, σᵧ√(1 − ρ²); σᵧ for the independent pair.";

    /// <summary>Tooltip of "Covariance matrix Σ".</summary>
    public virtual string SigmaTooltip =>
        "Sample variances on the diagonal, sample covariance off it. Always of the correlated pairs.";

    /// <summary>Tooltip of the covariance matrix's theory.</summary>
    public virtual string TrueSigmaTooltip => "σₓ² and σᵧ² on the diagonal, ρσₓσᵧ off it.";

    /// <summary>Tooltip of "Cholesky factor L".</summary>
    public virtual string CholeskyTooltip => "The lower-triangular matrix L with L·Lᵀ equal to the sample Σ.";

    /// <summary>Tooltip of the Cholesky factor's theory.</summary>
    public virtual string TrueCholeskyTooltip => "σₓ and 0 in the first row, ρσᵧ and σᵧ√(1 − ρ²) in the second.";

    /// <summary>
    /// How a screen reader reads one matrix entry: "Sample Σ, row 1, column 2: 0.600", the grid's
    /// column (<see cref="TheoryColumn"/> when <paramref name="theory"/>, else
    /// <see cref="SampleColumn"/>), the matrix's symbol, the row and the column numbered from 1,
    /// and the value as the readout shows it.
    /// </summary>
    public virtual string MatrixEntryName(bool theory, string matrix, int row, int column, string value) =>
        $"{(theory ? TheoryColumn : SampleColumn)} {matrix}, row {row}, column {column}: {value}";

    // Axes, headings, captions, legend and notes (the copy's *Charts*). The y titles each have a
    // ChartTitleWidths entry.

    /// <summary>The joint scatter's x-axis label.</summary>
    public virtual string ScatterAxisX => "X";

    /// <summary>The joint scatter's y-axis label.</summary>
    public virtual string ScatterAxisY => "Y";

    /// <summary>The joint scatter's caption template when c &gt; 0 dots are beyond the axes: "{0} of {1} points beyond the chart's edges".</summary>
    public virtual string ScatterOutsideTemplate => "{0} of {1} points beyond the chart's edges";

    /// <summary>The joint scatter's caption: "3 of 500 points beyond the chart's edges".</summary>
    public virtual string ScatterOutside(long outside, long points) => Fill(ScatterOutsideTemplate, outside, points);

    /// <summary>The joint scatter's caption while the independent pair is shown, first on the caption row.</summary>
    public virtual string IndependentCaption => "Showing the independent pair (Z₁, Z₂)";

    /// <summary>What joins the joint scatter's two captions on its caption row: the site separator.</summary>
    public const string CaptionSeparator = SiteText.Separator;

    /// <summary>The slice chart's heading template: "Y for X near {0}", {0} the band's centre x₀·σₓ.</summary>
    public virtual string SliceHeadingTemplate => "Y for X near {0}";

    /// <summary>
    /// The slice chart's heading for the band's centre <paramref name="centre"/> (x₀·σₓ) at 3
    /// significant digits, trailing zeros dropped, in the plain format the canvas fills its
    /// templates with (lab-stage/kinds/joint.js jointSliceHeading): "Y for X near 1", "Y for X
    /// near 1.23". A centre that is not finite leaves the number out, as the canvas does.
    /// </summary>
    public virtual string SliceHeading(double centre)
    {
        if (!double.IsFinite(centre))
        {
            return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, string.Empty);
        }

        var rounded = double.Parse(centre.ToString("G3", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return string.Format(CultureInfo.InvariantCulture, SliceHeadingTemplate, NumberFormat.Prose.Plain(rounded == 0 ? 0 : rounded));
    }

    /// <summary>The slice chart's x-axis label.</summary>
    public virtual string SliceAxisX => "Y";

    /// <summary>The slice chart's y-axis label.</summary>
    public virtual string SliceAxisY => "Density";

    /// <summary>The slice chart's legend: the sample bars.</summary>
    public virtual string LegendSample => "Sample";

    /// <summary>The slice chart's legend: the theory density.</summary>
    public virtual string LegendTheory => "Theory (normal family)";

    /// <summary>The slice chart's text while the slice holds no point.</summary>
    public virtual string SliceEmpty => "No points near x₀ yet.";

    // The readouts' announcement (A11Y-06).

    /// <summary>
    /// The readouts' polite announcement (A11Y-06), from final values only: "{k} of {n} points.
    /// Covariance {c}, true {ct}. Correlation r {r}, true ρ {rho}. {s} points in the slice, mean of
    /// Y {m}, theory {mt}." with <paramref name="points"/> n; "1 point" in the slice when it holds
    /// one; an undefined value reads "—"; without slice theory (<see cref="Lab13Theory.HasSliceTheory"/>
    /// false) ", theory {mt}" is left out.
    /// </summary>
    public virtual string ReadoutAnnouncement(Lab13Snapshot snapshot, long points)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var sliceTheory = theory is { HasSliceTheory: true, SliceMean: { } mean }
            ? $", theory {NumberFormat.RealSpoken(mean, Powers)}"
            : string.Empty;
        var slice = snapshot.SliceCount == 1 ? "1 point" : $"{NumberFormat.Prose.Integer(snapshot.SliceCount)} points";

        return $"{NumberFormat.Prose.Integer(snapshot.Progress)} of {NumberFormat.Prose.Integer(points)} points. "
            + $"Covariance {NumberFormat.EstimateSpoken(snapshot.Covariance, Powers)}, true {NumberFormat.RealSpoken(theory.Covariance, Powers)}. "
            + $"Correlation r {NumberFormat.EstimateSpoken(snapshot.Correlation, Powers)}, true ρ {NumberFormat.RealSpoken(theory.Correlation, Powers)}. "
            + $"{slice} in the slice, mean of Y {NumberFormat.EstimateSpoken(snapshot.SliceMean, Powers)}{sliceTheory}.";
    }

    // The phone strip (under 768 px): Points, then the correlation pair, then the slice count.

    /// <summary>The strip's points.</summary>
    public virtual string StripPoints => "Points";

    /// <summary>The strip's correlation pair: "r | ρ".</summary>
    public const string StripCorrelation = "r | ρ";

    /// <summary>The strip's slice count.</summary>
    public virtual string StripSlice => "In the slice";

    // The charts' text alternatives (A11Y-05; Accessible names and Summary).

    /// <summary>The stage's (the joint chart's) accessible name.</summary>
    public virtual string StageChartLabel =>
        "Pairs (X, Y) as a scatter, with the histograms of X and of Y along its edges, the covariance ellipses and the "
        + "slice band";

    /// <summary>The slice chart's accessible name.</summary>
    public virtual string SliceChartLabel =>
        "Histogram of Y for the points with X near x₀, with the normal family's theoretical density";

    /// <summary>The canvas's accessible name: it draws both charts.</summary>
    public virtual string CanvasLabel => "Pairs with their marginal histograms, and Y in the slice";

    /// <summary>A family as the summaries name it: "the normal family".</summary>
    public virtual string FamilyInProse(Lab13Family family) => family switch
    {
        Lab13Family.Normal => "normal",
        Lab13Family.StudentT => "Student t",
        Lab13Family.Mixture => "mixture",
        Lab13Family.Parabola => "parabola",
        _ => throw Unknown(nameof(family), family),
    };

    /// <summary>
    /// The summary sentence of the stage (<c>#lab13-summary</c>, A11Y-04) at point
    /// <paramref name="k"/> of <paramref name="parameters"/>, with <paramref name="correlation"/>
    /// the sample r at that prefix (4 significant digits, "—" undefined) and
    /// <paramref name="sliceCount"/> the points in the slice; "1 pair" at k = 1, "1 point" in a
    /// slice of one, the "no points" sentence for an empty slice; at k = 0 the "No points yet"
    /// sentence. True ρ is the theory's, 0 for the parabola. Every variant ends with
    /// <see cref="EllipsesSentence"/> and <see cref="IndependentSentence"/>.
    /// </summary>
    public virtual string ChartSummary(long k, Lab13Parameters parameters, Estimate correlation, long sliceCount)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(correlation);
        var family = FamilyInProse(parameters.Family);
        var rho = NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation);
        var closing = EllipsesSentence(parameters) + IndependentSentence(parameters);

        if (k < 1)
        {
            return $"No points yet: the empty scatter of the {family} family, true ρ = {rho}, is drawn." + closing;
        }

        var pairs = k == 1 ? "1 pair" : $"{NumberFormat.Prose.Integer(k)} pairs";
        var r = correlation.IsDefined ? NumberFormat.Prose.Real(correlation.Value) : NumberFormat.Undefined;
        var centre = NumberFormat.Prose.Real(parameters.SliceCentre * parameters.ScaleX, 3);
        var below = sliceCount switch
        {
            0 => $"Below, no points with X near {centre} yet.",
            1 => $"Below, the histogram of Y for the 1 point with X near {centre}.",
            _ => $"Below, the histogram of Y for the {NumberFormat.Prose.Integer(sliceCount)} points with X near {centre}.",
        };

        return $"{pairs} (X, Y) from the {family} family, true ρ = {rho}, σₓ = {NumberFormat.Prose.Plain(parameters.ScaleX)} "
            + $"and σᵧ = {NumberFormat.Prose.Plain(parameters.ScaleY)}, with sample correlation r = {r} and the histograms "
            + $"of X and of Y along the top and the right. {below}{closing}";
    }

    /// <summary>
    /// The summary sentence of the stage in the DEC-54 state (above the work-warning level, before
    /// the first complete live frame): no point is drawn yet, so it names the points computed in
    /// the browser and the family whose axes are drawn meanwhile. It ends with
    /// <see cref="EllipsesSentence"/> and <see cref="IndependentSentence"/>.
    /// </summary>
    public virtual string AboveLevelSummary(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return $"Too many points to compute in advance: {NumberFormat.Prose.Integer(parameters.Points)} points are "
            + $"computed in your browser. Shown meanwhile: the axes for the {FamilyInProse(parameters.Family)} family, "
            + $"true ρ = {NumberFormat.Prose.Plain(Lab13Theory.For(parameters).Correlation)}."
            + EllipsesSentence(parameters) + IndependentSentence(parameters);
    }

    /// <summary>
    /// The summary's sentence while the ellipses are drawn (the normal family with the ellipses
    /// on), after a space; empty otherwise.
    /// </summary>
    public virtual string EllipsesSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters is { Family: Lab13Family.Normal, ShowsEllipses: true }
            ? " The dashed covariance ellipses hold about 39 % and 86 % of the pairs."
            : string.Empty;
    }

    /// <summary>
    /// The summary's sentence in the independent view (<see cref="Lab13Parameters.IndependentView"/>),
    /// after a space; empty otherwise.
    /// </summary>
    public virtual string IndependentSentence(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return parameters.IndependentView
            ? " The independent pair (Z₁, Z₂) is shown; covariance, r and the matrices still read the correlated pairs."
            : string.Empty;
    }

    // Legend: one, after both charts, in two groups in chart order; the slice group's sample and
    // theory entries are LegendSample and LegendTheory. No newest-point entry.

    /// <summary>The legend group of the joint scatter.</summary>
    public virtual string LegendScatterGroup => "Scatter";

    /// <summary>The scatter: the dots.</summary>
    public virtual string LegendPoints => "Pairs (dots)";

    /// <summary>The scatter: the dots in the slice.</summary>
    public virtual string LegendSlicePoints => "Pairs in the slice";

    /// <summary>The scatter: the slice band.</summary>
    public virtual string LegendBand => "Slice band (shaded)";

    /// <summary>The scatter: the marginal histograms.</summary>
    public virtual string LegendMarginals => "Histograms of X and of Y";

    /// <summary>The scatter: the covariance ellipses, only while they are drawn.</summary>
    public virtual string LegendEllipses => "Covariance ellipses, about 39 % and 86 % (dashed)";

    /// <summary>The legend group of the slice chart.</summary>
    public virtual string LegendSliceGroup => "Slice";

    // A canvas template filled as the module fills it, each number in the plain format.
    private static string Fill(string template, params long[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values.Select(v => (object)NumberFormat.Prose.Plain(v)).ToArray());

    private static ArgumentOutOfRangeException Unknown<T>(string name, T value) =>
        new(name, value, "No text for this value.");
}
