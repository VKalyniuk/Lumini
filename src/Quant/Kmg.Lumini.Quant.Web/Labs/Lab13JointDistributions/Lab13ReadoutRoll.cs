using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB13's readouts (spec Q-064 copy, *Readouts* and *Island text*; rule 4): the
/// progress row, each sample value next to its theory, and the six entries of each column of the
/// two matrices.
/// </summary>
public enum Lab13Readout
{
    /// <summary>The points drawn, k (shown as k / n points).</summary>
    Points,

    /// <summary>The sample covariance, of the correlated pairs.</summary>
    Covariance,

    /// <summary>The true covariance, rho sigma_x sigma_y; 0 for the parabola.</summary>
    TrueCovariance,

    /// <summary>The sample correlation r, of the correlated pairs.</summary>
    Correlation,

    /// <summary>The true correlation rho; 0 for the parabola.</summary>
    TrueCorrelation,

    /// <summary>The sample variance of X.</summary>
    VarianceX,

    /// <summary>The true variance of X, sigma_x^2.</summary>
    TrueVarianceX,

    /// <summary>The sample variance of Y.</summary>
    VarianceY,

    /// <summary>The true variance of Y, sigma_y^2.</summary>
    TrueVarianceY,

    /// <summary>The points in the slice, of the shown pair; it has no theory value.</summary>
    SliceCount,

    /// <summary>The mean of Y in the slice, of the shown pair.</summary>
    SliceMean,

    /// <summary>The normal family's conditional mean at the band's centre; none for another family.</summary>
    TrueSliceMean,

    /// <summary>The standard deviation of Y in the slice, of the shown pair.</summary>
    SliceStandardDeviation,

    /// <summary>The normal family's conditional standard deviation; none for another family.</summary>
    TrueSliceStandardDeviation,

    /// <summary>The sample Sigma's entry (1, 1), the sample variance of X.</summary>
    SampleSigma11,

    /// <summary>The sample Sigma's entries (1, 2) and (2, 1), the sample covariance.</summary>
    SampleSigma12,

    /// <summary>The sample Sigma's entry (2, 2), the sample variance of Y.</summary>
    SampleSigma22,

    /// <summary>The sample L's entry (1, 1).</summary>
    SampleL11,

    /// <summary>The sample L's entry (2, 1).</summary>
    SampleL21,

    /// <summary>The sample L's entry (2, 2).</summary>
    SampleL22,

    /// <summary>The theory Sigma's entry (1, 1), sigma_x^2.</summary>
    TheorySigma11,

    /// <summary>The theory Sigma's entries (1, 2) and (2, 1), the true covariance.</summary>
    TheorySigma12,

    /// <summary>The theory Sigma's entry (2, 2), sigma_y^2.</summary>
    TheorySigma22,

    /// <summary>The theory L's entry (1, 1), sigma_x.</summary>
    TheoryL11,

    /// <summary>The theory L's entry (2, 1), rho sigma_y.</summary>
    TheoryL21,

    /// <summary>The theory L's entry (2, 2), sigma_y sqrt(1 - rho^2).</summary>
    TheoryL22,
}

/// <summary>One of LAB13's two 2 x 2 matrix readouts (spec Q-064, rule 4).</summary>
public enum Lab13Matrix
{
    /// <summary>The covariance matrix Sigma.</summary>
    Covariance,

    /// <summary>The Cholesky factor L, whose upper-right entry is a literal 0.</summary>
    Cholesky,
}

/// <summary>
/// One row of LAB13's readouts (the copy's *Readouts*): the sample readout and the theory readout
/// beside it, or none (the slice count, whose theory cell shows "—" with
/// <see cref="Lab13Text.SliceCountNoTheory"/>).
/// </summary>
/// <param name="Sample">The sample readout, which names the row.</param>
/// <param name="Theory">The theory readout; null for the slice count.</param>
public sealed record Lab13ReadoutRow(Lab13Readout Sample, Lab13Readout? Theory);

/// <summary>
/// One entry of LAB13's phone strip (spec Q-064, *Plain C# types*; the copy's *Island text*): its
/// label and the readout it shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Points", "r | ρ", "In the slice".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for the points and the slice count.</param>
public sealed record Lab13StripEntry(string Label, Lab13Readout Readout, Lab13Readout? Theory);

/// <summary>
/// LAB13's readouts rolling together (spec Q-064, rule 4; DEC-45, DEC-54), as
/// <see cref="Lab09ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab13Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows
/// (<see cref="Lab13Text.ForUndefined"/>, in the slice for the slice's mean and standard deviation;
/// <see cref="Lab13Text.SliceTheoryUnavailable"/> for the slice theory outside the normal family,
/// LAB13-5). The points and the theory values are taken at the snapshot's progress, the sample
/// values at its prefix, so in a provisional snapshot only the sample values carry the mark. The
/// covariance, r and both matrices always read the correlated sample; the slice rows follow the
/// shown pair (Q-063 *Domain* 7), as the snapshot gives them. Set either from the shown snapshot
/// or, above the session's work-warning level before any point is computed, in the DEC-54 state
/// (<see cref="AboveLevel"/>). Values are written at 3 significant digits. Plain C#: time comes in
/// as the frame timestamp.
/// </summary>
public sealed class Lab13ReadoutRoll
{
    /// <summary>The significant digits of a readout's real value (rule 4).</summary>
    public const int SignificantDigits = 3;

    /// <summary>What L's upper-right entry shows: a literal 0, not a readout value (rule 4).</summary>
    public const string LiteralZero = "0";

    private static readonly Lab13Readout[] Readouts = Enum.GetValues<Lab13Readout>();

    private static readonly Lab13ReadoutRow[] RowList =
    [
        new(Lab13Readout.Covariance, Lab13Readout.TrueCovariance),
        new(Lab13Readout.Correlation, Lab13Readout.TrueCorrelation),
        new(Lab13Readout.VarianceX, Lab13Readout.TrueVarianceX),
        new(Lab13Readout.VarianceY, Lab13Readout.TrueVarianceY),
        new(Lab13Readout.SliceCount, null),
        new(Lab13Readout.SliceMean, Lab13Readout.TrueSliceMean),
        new(Lab13Readout.SliceStandardDeviation, Lab13Readout.TrueSliceStandardDeviation),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab13Text _lab13;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab13ReadoutRoll(Lab13Snapshot snapshot, int points, Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _lab13 = lab13 ?? throw new ArgumentNullException(nameof(lab13));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab13)).ToArray();
        TotalPoints = points;
    }

    private Lab13ReadoutRoll(Lab13Parameters parameters, int progress, bool computing, LabText text, Lab13Text lab13)
    {
        _lab13 = lab13 ?? throw new ArgumentNullException(nameof(lab13));
        var theory = Lab13Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, theory, progress, computing, text, _lab13)).ToArray();
        TotalPoints = parameters.Points;
    }

    /// <summary>
    /// The rows after the progress row, in the copy's order: covariance, correlation, the two
    /// variances, then the slice's count, mean and standard deviation; the matrices follow
    /// (<see cref="EntryOf"/>).
    /// </summary>
    public static IReadOnlyList<Lab13ReadoutRow> Rows => RowList;

    /// <summary>The number of points n of the shown state, the Points readout's total.</summary>
    public int TotalPoints { get; private set; }

    /// <summary>
    /// The phone strip under 768 px, in order: Points k / n, then "r | ρ", then the slice count;
    /// everything else stays in the full card.
    /// </summary>
    public static IReadOnlyList<Lab13StripEntry> PhoneStrip(Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(lab13);
        return
        [
            new(lab13.StripPoints, Lab13Readout.Points, null),
            new(Lab13Text.StripCorrelation, Lab13Readout.Correlation, Lab13Readout.TrueCorrelation),
            new(lab13.StripSlice, Lab13Readout.SliceCount, null),
        ];
    }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no point computed, not rolling: the points and every theory value show
    /// their values (the slice theory outside the normal family its note); the sample values show
    /// "—" with "Too many draws to compute in advance.", or "Computing…" when
    /// <paramref name="computing"/>, unless fewer than 2 points are asked for, where every sample
    /// value outside the slice shows "Needs at least 2 points." (LAB02's rule). Nothing is marked
    /// provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public static Lab13ReadoutRoll AboveLevel(Lab13Parameters parameters, int progress, LabText text, Lab13Text lab13, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab13ReadoutRoll(parameters, progress, computing, text, lab13);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (DEC-45): the first complete snapshot clears every mark.
    /// <paramref name="points"/> is n.
    /// </summary>
    public void Set(Lab13Snapshot snapshot, int points, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab13);
        }

        TotalPoints = points;
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public void SetAboveLevel(
        Lab13Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab13Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, theory, progress, computing, text, _lab13);
        }

        TotalPoints = parameters.Points;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab13Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab13Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for the points or a theory value.
    /// </summary>
    public bool IsProvisional(Lab13Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab13Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab13ReadoutValue Shown(Lab13Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>
    /// What the entry at <paramref name="row"/>, <paramref name="column"/> (from 1) of
    /// <paramref name="matrix"/> in the sample or theory column shows at
    /// <paramref name="timestampMs"/>: its readout's (<see cref="EntryOf"/>), or a defined 0 for
    /// L's upper-right entry, written <see cref="LiteralZero"/>.
    /// </summary>
    public Lab13ReadoutValue MatrixShown(Lab13Matrix matrix, bool theory, int row, int column, double timestampMs) =>
        EntryOf(matrix, theory, row, column) is { } readout ? Shown(readout, timestampMs) : new(0, false, null);

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The Points readout at <paramref name="timestampMs"/>: "250 / 500 points".</summary>
    public string PointsLine(double timestampMs) =>
        _lab13.PointsProgress((long)Math.Round(ValueAt(Lab13Readout.Points, timestampMs) ?? 0), TotalPoints);

    /// <summary>
    /// The readout of the entry at <paramref name="row"/>, <paramref name="column"/> (from 1) of
    /// <paramref name="matrix"/>, in the theory column when <paramref name="theory"/>: Sigma's (1, 2)
    /// and (2, 1) are the same readout; null for L's upper-right entry, a literal 0
    /// (<see cref="LiteralZero"/>).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="row"/> or <paramref name="column"/> is outside 1..2.</exception>
    public static Lab13Readout? EntryOf(Lab13Matrix matrix, bool theory, int row, int column)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(row, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(row, 2);
        ArgumentOutOfRangeException.ThrowIfLessThan(column, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(column, 2);
        return (matrix, row, column) switch
        {
            (Lab13Matrix.Covariance, 1, 1) => theory ? Lab13Readout.TheorySigma11 : Lab13Readout.SampleSigma11,
            (Lab13Matrix.Covariance, 2, 2) => theory ? Lab13Readout.TheorySigma22 : Lab13Readout.SampleSigma22,
            (Lab13Matrix.Covariance, _, _) => theory ? Lab13Readout.TheorySigma12 : Lab13Readout.SampleSigma12,
            (Lab13Matrix.Cholesky, 1, 1) => theory ? Lab13Readout.TheoryL11 : Lab13Readout.SampleL11,
            (Lab13Matrix.Cholesky, 2, 1) => theory ? Lab13Readout.TheoryL21 : Lab13Readout.SampleL21,
            (Lab13Matrix.Cholesky, 2, 2) => theory ? Lab13Readout.TheoryL22 : Lab13Readout.SampleL22,
            (Lab13Matrix.Cholesky, _, _) => null,
            _ => throw new ArgumentOutOfRangeException(nameof(matrix), matrix, "Unknown LAB13 matrix."),
        };
    }

    /// <summary>The name of <paramref name="matrix"/>: "Covariance matrix Σ", "Cholesky factor L".</summary>
    public static string MatrixName(Lab13Matrix matrix, Lab13Text lab13) => matrix switch
    {
        Lab13Matrix.Covariance => lab13.CovarianceMatrix,
        Lab13Matrix.Cholesky => lab13.CholeskyFactor,
        _ => throw new ArgumentOutOfRangeException(nameof(matrix), matrix, "Unknown LAB13 matrix."),
    };

    /// <summary>The symbol of <paramref name="matrix"/>: "Σ", "L".</summary>
    public static string MatrixSymbol(Lab13Matrix matrix) => matrix switch
    {
        Lab13Matrix.Covariance => Lab13Text.CovarianceMatrixSymbol,
        Lab13Matrix.Cholesky => Lab13Text.CholeskyFactorSymbol,
        _ => throw new ArgumentOutOfRangeException(nameof(matrix), matrix, "Unknown LAB13 matrix."),
    };

    /// <summary>The tooltip of <paramref name="matrix"/>'s sample column, or of its theory column when <paramref name="theory"/>.</summary>
    public static string MatrixTooltip(Lab13Matrix matrix, bool theory, Lab13Text lab13) => matrix switch
    {
        Lab13Matrix.Covariance => theory ? lab13.TrueSigmaTooltip : lab13.SigmaTooltip,
        Lab13Matrix.Cholesky => theory ? lab13.TrueCholeskyTooltip : lab13.CholeskyTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(matrix), matrix, "Unknown LAB13 matrix."),
    };

    /// <summary>
    /// How a screen reader reads the entry at <paramref name="row"/>, <paramref name="column"/> of
    /// <paramref name="matrix"/> showing <paramref name="value"/> (as the readout writes it):
    /// "Sample Σ, row 1, column 2: 0.600" (<see cref="Lab13Text.MatrixEntryName"/>).
    /// </summary>
    public static string MatrixEntryName(Lab13Matrix matrix, bool theory, int row, int column, string value, Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(lab13);
        EntryOf(matrix, theory, row, column);
        return lab13.MatrixEntryName(theory, MatrixSymbol(matrix), row, column, value);
    }

    /// <summary>The name of <paramref name="readout"/>: its row's name, "ρ" for the true correlation.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a matrix entry, which has no name of its own.</exception>
    public static string Name(Lab13Readout readout, Lab13Text lab13) => readout switch
    {
        Lab13Readout.Points => lab13.Points,
        Lab13Readout.Covariance or Lab13Readout.TrueCovariance => lab13.Covariance,
        Lab13Readout.Correlation => lab13.Correlation,
        Lab13Readout.TrueCorrelation => Lab13Text.TheoryCorrelation,
        Lab13Readout.VarianceX or Lab13Readout.TrueVarianceX => lab13.VarianceX,
        Lab13Readout.VarianceY or Lab13Readout.TrueVarianceY => lab13.VarianceY,
        Lab13Readout.SliceCount => lab13.SliceCount,
        Lab13Readout.SliceMean or Lab13Readout.TrueSliceMean => lab13.SliceMean,
        Lab13Readout.SliceStandardDeviation or Lab13Readout.TrueSliceStandardDeviation => lab13.SliceStandardDeviation,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A matrix entry has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/> (the copy's *Island text*).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is a matrix entry, whose matrix has the tooltip (<see cref="MatrixTooltip"/>).</exception>
    public static string Tooltip(Lab13Readout readout, Lab13Text lab13) => readout switch
    {
        Lab13Readout.Points => lab13.PointsTooltip,
        Lab13Readout.Covariance => lab13.CovarianceTooltip,
        Lab13Readout.TrueCovariance => lab13.TrueCovarianceTooltip,
        Lab13Readout.Correlation => lab13.CorrelationTooltip,
        Lab13Readout.TrueCorrelation => lab13.TrueCorrelationTooltip,
        Lab13Readout.VarianceX => lab13.VarianceXTooltip,
        Lab13Readout.TrueVarianceX => Lab13Text.TrueVarianceXTooltip,
        Lab13Readout.VarianceY => lab13.VarianceYTooltip,
        Lab13Readout.TrueVarianceY => Lab13Text.TrueVarianceYTooltip,
        Lab13Readout.SliceCount => lab13.SliceCountTooltip,
        Lab13Readout.SliceMean => lab13.SliceMeanTooltip,
        Lab13Readout.TrueSliceMean => lab13.TrueSliceMeanTooltip,
        Lab13Readout.SliceStandardDeviation => lab13.SliceSdTooltip,
        Lab13Readout.TrueSliceStandardDeviation => lab13.TrueSliceSdTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A matrix entry has no tooltip of its own."),
    };

    /// <summary>
    /// Why the theory cell of the row of <paramref name="sample"/> shows "—" for want of a theory
    /// readout: <see cref="Lab13Text.SliceCountNoTheory"/> for the slice count; null for every row
    /// with a theory readout.
    /// </summary>
    public static string? NoTheoryReason(Lab13Readout sample, Lab13Text lab13) =>
        sample == Lab13Readout.SliceCount ? lab13.SliceCountNoTheory : null;

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the points and the slice count, else <see cref="SignificantDigits"/> significant digits.
    /// </summary>
    public static string Format(Lab13Readout readout, double value) =>
        IsCount(readout) ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.Real(value, SignificantDigits);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab13Readout readout, double value, Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(lab13);
        return IsCount(readout)
            ? NumberFormat.Integer((long)Math.Round(value))
            : NumberFormat.RealSpoken(value, lab13.Powers, SignificantDigits);
    }

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// The points and the theory values are taken at the snapshot's progress; the sample values are
    /// the snapshot's own, taken at its prefix.
    /// </summary>
    public static double? TargetOf(Lab13Readout readout, Lab13Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab13Readout.Points => snapshot.Progress,
            Lab13Readout.SliceCount => snapshot.SliceCount,
            _ when IsTheory(readout) => TheoryOf(readout, snapshot.Theory),
            _ => Value(EstimateOf(readout, snapshot)!),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (the copy's *Readouts*): <see cref="Lab13Text.ForUndefined"/> of the estimate's
    /// reason - in the slice for the slice's mean and standard deviation - and
    /// <see cref="Lab13Text.SliceTheoryUnavailable"/> for the slice theory outside the normal
    /// family. Null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab13Readout readout, Lab13Snapshot snapshot, Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(lab13);
        if (IsTheory(readout))
        {
            return TheoryOf(readout, snapshot.Theory) is null ? lab13.SliceTheoryUnavailable : null;
        }

        return EstimateOf(readout, snapshot)?.Reason is { } reason
            ? lab13.ForUndefined(reason, inSlice: IsSliceEstimate(readout))
            : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): a
    /// sample value while the snapshot's values are taken at fewer points than its progress, and
    /// only when it is defined. The points and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab13Readout readout, Lab13Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab13Readout readout) => IsEmpirical(readout);

    private static bool IsCount(Lab13Readout readout) => readout is Lab13Readout.Points or Lab13Readout.SliceCount;

    private static bool IsEmpirical(Lab13Readout readout) => readout != Lab13Readout.Points && !IsTheory(readout);

    private static bool IsSliceEstimate(Lab13Readout readout) =>
        readout is Lab13Readout.SliceMean or Lab13Readout.SliceStandardDeviation;

    private static bool IsTheory(Lab13Readout readout) => readout is Lab13Readout.TrueCovariance
        or Lab13Readout.TrueCorrelation or Lab13Readout.TrueVarianceX or Lab13Readout.TrueVarianceY
        or Lab13Readout.TrueSliceMean or Lab13Readout.TrueSliceStandardDeviation
        or Lab13Readout.TheorySigma11 or Lab13Readout.TheorySigma12 or Lab13Readout.TheorySigma22
        or Lab13Readout.TheoryL11 or Lab13Readout.TheoryL21 or Lab13Readout.TheoryL22;

    private static double? TheoryOf(Lab13Readout readout, Lab13Theory theory) => readout switch
    {
        Lab13Readout.TrueCovariance => theory.Covariance,
        Lab13Readout.TrueCorrelation => theory.Correlation,
        Lab13Readout.TrueVarianceX => theory.VarianceX,
        Lab13Readout.TrueVarianceY => theory.VarianceY,
        Lab13Readout.TrueSliceMean => theory.SliceMean,
        Lab13Readout.TrueSliceStandardDeviation => theory.SliceStandardDeviation,
        Lab13Readout.TheorySigma11 => theory.Sigma11,
        Lab13Readout.TheorySigma12 => theory.Sigma12,
        Lab13Readout.TheorySigma22 => theory.Sigma22,
        Lab13Readout.TheoryL11 => theory.L11,
        Lab13Readout.TheoryL21 => theory.L21,
        Lab13Readout.TheoryL22 => theory.L22,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "Not a theory readout."),
    };

    private static Estimate? EstimateOf(Lab13Readout readout, Lab13Snapshot snapshot) => readout switch
    {
        Lab13Readout.Covariance or Lab13Readout.SampleSigma12 => snapshot.Covariance,
        Lab13Readout.Correlation => snapshot.Correlation,
        Lab13Readout.VarianceX or Lab13Readout.SampleSigma11 => snapshot.VarianceX,
        Lab13Readout.VarianceY or Lab13Readout.SampleSigma22 => snapshot.VarianceY,
        Lab13Readout.SliceMean => snapshot.SliceMean,
        Lab13Readout.SliceStandardDeviation => snapshot.SliceStandardDeviation,
        Lab13Readout.SampleL11 => snapshot.SampleL11,
        Lab13Readout.SampleL21 => snapshot.SampleL21,
        Lab13Readout.SampleL22 => snapshot.SampleL22,
        _ => null,
    };

    private static double? AboveLevelTargetOf(Lab13Readout readout, Lab13Theory theory, int progress) => readout switch
    {
        Lab13Readout.Points => progress,
        _ when IsTheory(readout) => TheoryOf(readout, theory),
        _ => null,
    };

    // A readout's reason above the level: the slice theory's note when it has none; for a sample
    // value outside the slice, "Needs at least 2 points." below k = 2, which holds whatever the
    // draws, before DEC-54's shared reason. The slice's values depend on where the points fall, so
    // they always show the shared reason.
    private static string? AboveLevelReasonOf(
        Lab13Readout readout, Lab13Theory theory, int progress, bool computing, LabText text, Lab13Text lab13)
    {
        if (IsTheory(readout))
        {
            return TheoryOf(readout, theory) is null ? lab13.SliceTheoryUnavailable : null;
        }

        if (!IsEmpirical(readout))
        {
            return null;
        }

        if (progress < 2 && EstimateOutsideSlice(readout))
        {
            return lab13.NeedsTwoPoints;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static bool EstimateOutsideSlice(Lab13Readout readout) =>
        readout is not (Lab13Readout.SliceCount or Lab13Readout.SliceMean or Lab13Readout.SliceStandardDeviation);

    private static void CheckAboveLevel(Lab13Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Points)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Points.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB13 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab13ReadoutValue(double? Value, bool IsProvisional, string? Reason);
