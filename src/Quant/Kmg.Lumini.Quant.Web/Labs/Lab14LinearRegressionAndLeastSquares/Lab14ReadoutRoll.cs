using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB14's readouts (spec Q-066 copy, *Readouts*; *The panel and readouts*): the
/// progress row, each least-squares value next to its theory, the trial line's SSE, the reverse
/// rows and the extra point's rows. An interval is two readouts, its lower and its upper end.
/// </summary>
public enum Lab14Readout
{
    /// <summary>The points drawn, k (shown as k / n points).</summary>
    Points,

    /// <summary>The trial line's sum of squares over the shown points, "SSE, your line".</summary>
    TrialSse,

    /// <summary>The least-squares sum of squares, "SSE, least squares".</summary>
    LeastSquaresSse,

    /// <summary>The least-squares intercept b̂₀.</summary>
    InterceptEstimate,

    /// <summary>The true intercept b₀.</summary>
    TrueIntercept,

    /// <summary>The standard error of b̂₀.</summary>
    InterceptStandardError,

    /// <summary>The lower end of the 95 % interval for b₀; it names the interval's row.</summary>
    InterceptLower,

    /// <summary>The upper end of the 95 % interval for b₀.</summary>
    InterceptUpper,

    /// <summary>The least-squares slope b̂₁.</summary>
    SlopeEstimate,

    /// <summary>The true slope b₁.</summary>
    TrueSlope,

    /// <summary>The standard error of b̂₁.</summary>
    SlopeStandardError,

    /// <summary>The lower end of the 95 % interval for b₁; it names the interval's row.</summary>
    SlopeLower,

    /// <summary>The upper end of the 95 % interval for b₁.</summary>
    SlopeUpper,

    /// <summary>The t statistic of b̂₁ = 0.</summary>
    SlopeT,

    /// <summary>The two-sided p-value of that t.</summary>
    SlopePValue,

    /// <summary>The sample R².</summary>
    RSquared,

    /// <summary>The theory R², 3b₁²/(3b₁² + σ²); also the product of slopes' theory (LAB14-3).</summary>
    TheoryRSquared,

    /// <summary>The sample correlation r.</summary>
    Correlation,

    /// <summary>The true correlation ρ, the theory r.</summary>
    TrueCorrelation,

    /// <summary>The residual standard error s_e.</summary>
    ResidualStandardError,

    /// <summary>The theory residual standard error, s·√(1 + 3h + 3h²).</summary>
    TheoryResidualStandardError,

    /// <summary>The slope of x on y, dx/dy; a reverse row.</summary>
    ReverseSlope,

    /// <summary>The product of the two slopes, which equals r²; a reverse row.</summary>
    SlopeProduct,

    /// <summary>The least-squares slope of the drawn points alone; an extra row.</summary>
    SlopeWithoutExtra,

    /// <summary>The leverage of the extra point; an extra row.</summary>
    ExtraLeverage,
}

/// <summary>
/// One row of LAB14's readouts (the copy's *Readouts*): the sample readout and the theory readout
/// beside it, or none, where the row draws no theory cell at all. An
/// interval's row names its lower end (<see cref="Lab14ReadoutRoll.UpperOf"/>).
/// </summary>
/// <param name="Sample">The sample readout, which names the row.</param>
/// <param name="Theory">The theory readout; null for a row with no theory.</param>
public sealed record Lab14ReadoutRow(Lab14Readout Sample, Lab14Readout? Theory);

/// <summary>
/// One entry of LAB14's phone strip (the copy's *Readouts*): its label and the readout it shows,
/// with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Points", "b̂₁ | b₁", "Your SSE".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for the points and the SSE.</param>
public sealed record Lab14StripEntry(string Label, Lab14Readout Readout, Lab14Readout? Theory);

/// <summary>
/// LAB14's readouts rolling together (spec Q-066, *The panel and readouts*; DEC-45, DEC-54), as
/// <see cref="Lab13ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab14Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows
/// (<see cref="Lab14Text.ForUndefined"/>, with the no-spread case by Q-065 *Domain* 9's
/// precedence: x's whenever the shown x have no spread, else y's for R², r and the reverse rows,
/// the residuals' for t and p; y's for the theory R² and ρ). The points and the theory values are
/// taken at the snapshot's progress, the sample values at its prefix, so in a provisional snapshot
/// only the sample values carry the mark. With the extra point on, every sample value counts it
/// but "b̂₁ without the point". The constant-noise note (LAB14-5) is set with the values. Set
/// either from the shown snapshot or, above the session's work-warning level before any point is
/// computed, in the DEC-54 state (<see cref="AboveLevel"/>). Values are written at 3 significant
/// digits. Plain C#: time comes in as the frame timestamp.
/// </summary>
public sealed class Lab14ReadoutRoll
{
    /// <summary>The significant digits of a readout's real value (the copy's *Readouts*).</summary>
    public const int SignificantDigits = 3;

    private static readonly Lab14Readout[] Readouts = Enum.GetValues<Lab14Readout>();

    private static readonly Lab14Readout[] CoreRows =
    [
        Lab14Readout.TrialSse, Lab14Readout.LeastSquaresSse,
        Lab14Readout.InterceptEstimate, Lab14Readout.InterceptStandardError, Lab14Readout.InterceptLower,
        Lab14Readout.SlopeEstimate, Lab14Readout.SlopeStandardError, Lab14Readout.SlopeLower,
        Lab14Readout.SlopeT, Lab14Readout.SlopePValue, Lab14Readout.RSquared, Lab14Readout.Correlation,
        Lab14Readout.ResidualStandardError,
    ];

    private static readonly Lab14Readout[] ReverseRows = [Lab14Readout.ReverseSlope, Lab14Readout.SlopeProduct];

    private static readonly Lab14Readout[] ExtraRows = [Lab14Readout.SlopeWithoutExtra, Lab14Readout.ExtraLeverage];

    // The four row lists, indexed by reverse + 2 extra.
    private static readonly Lab14ReadoutRow[][] RowLists =
    [
        RowsOf(reverse: false, extra: false),
        RowsOf(reverse: true, extra: false),
        RowsOf(reverse: false, extra: true),
        RowsOf(reverse: true, extra: true),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab14Text _lab14;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab14ReadoutRoll(Lab14Snapshot snapshot, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _lab14 = lab14 ?? throw new ArgumentNullException(nameof(lab14));
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab14)).ToArray();
        TotalPoints = snapshot.Points;
        ConstantNoiseNote = NoteOf(snapshot.Theory.Heteroskedasticity, _lab14);
    }

    private Lab14ReadoutRoll(Lab14Parameters parameters, int progress, bool computing, LabText text, Lab14Text lab14)
    {
        _lab14 = lab14 ?? throw new ArgumentNullException(nameof(lab14));
        var theory = Lab14Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, theory, progress, computing, text, _lab14)).ToArray();
        TotalPoints = parameters.Points;
        ConstantNoiseNote = NoteOf(parameters.Heteroskedasticity, _lab14);
    }

    /// <summary>The number of drawn points n of the shown state, the Points readout's total.</summary>
    public int TotalPoints { get; private set; }

    /// <summary>
    /// The note under the readouts that the standard errors assume constant noise
    /// (<see cref="Lab14Text.ConstantNoiseNote"/>), exactly when h &gt; 0 (LAB14-5); null otherwise.
    /// Set with the values, so it changes in the same render as they do.
    /// </summary>
    public string? ConstantNoiseNote { get; private set; }

    /// <summary>
    /// The rows after the progress row, in the copy's order: both SSEs, b̂₀ with its standard error
    /// and interval, b̂₁ with its standard error and interval, t, p, R², r and s_e; then, only with
    /// <see cref="Lab14Parameters.ShowReverse"/>, the slope of x on y and the product of slopes;
    /// then, only with <see cref="Lab14Parameters.HasExtra"/>, b̂₁ without the point and its
    /// leverage.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    public static IReadOnlyList<Lab14ReadoutRow> Rows(Lab14Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return RowLists[(parameters.ShowReverse ? 1 : 0) + (parameters.HasExtra ? 2 : 0)];
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Points k / n, then "b̂₁ | b₁", then the trial line's
    /// SSE; everything else stays in the full card.
    /// </summary>
    public static IReadOnlyList<Lab14StripEntry> PhoneStrip(Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return
        [
            new(lab14.StripPoints, Lab14Readout.Points, null),
            new(Lab14Text.StripSlope, Lab14Readout.SlopeEstimate, Lab14Readout.TrueSlope),
            new(lab14.StripSse, Lab14Readout.TrialSse, null),
        ];
    }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no point computed, not rolling: the points and every theory value show their
    /// values; the sample values show "—" with "Too many draws to compute in advance.", or
    /// "Computing…" when <paramref name="computing"/>, unless a reason holds whatever the draws
    /// (LAB02's rule): too few shown points, counting the extra point; the residuals' no spread for
    /// t and p at s = 0, and y's for R², r and the reverse rows at s = 0 and b₁ = 0, both without the
    /// extra point. Nothing is marked provisional; the constant-noise note follows h.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public static Lab14ReadoutRoll AboveLevel(Lab14Parameters parameters, int progress, LabText text, Lab14Text lab14, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab14ReadoutRoll(parameters, progress, computing, text, lab14);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark, its reason and the constant-noise note in the same call, so a
    /// mark changes in the same render as its value (DEC-45): the first complete snapshot clears
    /// every mark.
    /// </summary>
    public void Set(Lab14Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab14);
        }

        TotalPoints = snapshot.Points;
        ConstantNoiseNote = NoteOf(snapshot.Theory.Heteroskedasticity, _lab14);
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Points</c>.</exception>
    public void SetAboveLevel(
        Lab14Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab14Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, theory, progress, computing, text, _lab14);
        }

        TotalPoints = parameters.Points;
        ConstantNoiseNote = NoteOf(parameters.Heteroskedasticity, _lab14);
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab14Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab14Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for the points or a theory value.
    /// </summary>
    public bool IsProvisional(Lab14Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab14Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab14ReadoutValue Shown(Lab14Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>The Points readout at <paramref name="timestampMs"/>: "25 / 50 points".</summary>
    public string PointsLine(double timestampMs) =>
        _lab14.PointsProgress((long)Math.Round(ValueAt(Lab14Readout.Points, timestampMs) ?? 0), TotalPoints);

    /// <summary>
    /// The interval whose lower end is <paramref name="lower"/> at <paramref name="timestampMs"/>:
    /// "0.712 to 0.934" (<see cref="Lab14Text.Interval"/>); null while either end is undefined,
    /// where the lower end's reason shows.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lower"/> is not an interval's lower end.</exception>
    public string? IntervalLine(Lab14Readout lower, double timestampMs)
    {
        var upper = UpperOf(lower)
            ?? throw new ArgumentOutOfRangeException(nameof(lower), lower, "Not an interval's lower end.");
        return ValueAt(lower, timestampMs) is { } low && ValueAt(upper, timestampMs) is { } high
            ? _lab14.Interval(Format(lower, low), Format(upper, high))
            : null;
    }

    /// <summary>
    /// The upper end of the interval whose lower end is <paramref name="readout"/>; null for every
    /// readout that is not an interval's lower end.
    /// </summary>
    public static Lab14Readout? UpperOf(Lab14Readout readout) => readout switch
    {
        Lab14Readout.InterceptLower => Lab14Readout.InterceptUpper,
        Lab14Readout.SlopeLower => Lab14Readout.SlopeUpper,
        _ => null,
    };

    /// <summary>
    /// The name of <paramref name="readout"/>: its row's name, the interval's for its lower end; the
    /// theory column's "b₀", "b₁", "R²", "ρ", "Residual SE".
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is an interval's upper end, which has no name of its own.</exception>
    public static string Name(Lab14Readout readout, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return readout switch
        {
            Lab14Readout.Points => lab14.Points,
            Lab14Readout.TrialSse => lab14.TrialSse,
            Lab14Readout.LeastSquaresSse => lab14.LeastSquaresSse,
            Lab14Readout.InterceptEstimate => Lab14Text.InterceptEstimate,
            Lab14Readout.TrueIntercept => Lab14Text.TrueIntercept,
            Lab14Readout.InterceptStandardError => lab14.InterceptStandardError,
            Lab14Readout.InterceptLower => lab14.InterceptInterval,
            Lab14Readout.SlopeEstimate => Lab14Text.SlopeEstimate,
            Lab14Readout.TrueSlope => Lab14Text.TrueSlope,
            Lab14Readout.SlopeStandardError => lab14.SlopeStandardError,
            Lab14Readout.SlopeLower => lab14.SlopeInterval,
            Lab14Readout.SlopeT => lab14.SlopeT,
            Lab14Readout.SlopePValue => lab14.SlopePValue,
            Lab14Readout.RSquared or Lab14Readout.TheoryRSquared => Lab14Text.RSquared,
            Lab14Readout.Correlation => Lab14Text.Correlation,
            Lab14Readout.TrueCorrelation => Lab14Text.TrueCorrelation,
            Lab14Readout.ResidualStandardError => lab14.ResidualStandardError,
            Lab14Readout.TheoryResidualStandardError => lab14.TheoryResidualStandardError,
            Lab14Readout.ReverseSlope => lab14.ReverseSlope,
            Lab14Readout.SlopeProduct => lab14.SlopeProduct,
            Lab14Readout.SlopeWithoutExtra => lab14.SlopeWithoutExtra,
            Lab14Readout.ExtraLeverage => lab14.ExtraLeverage,
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "An interval's upper end has no name of its own."),
        };
    }

    /// <summary>The tooltip of <paramref name="readout"/> (the copy's *Readouts*).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is an interval's upper end, which has no tooltip of its own.</exception>
    public static string Tooltip(Lab14Readout readout, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return readout switch
        {
            Lab14Readout.Points => lab14.PointsTooltip,
            Lab14Readout.TrialSse => lab14.TrialSseTooltip,
            Lab14Readout.LeastSquaresSse => lab14.LeastSquaresSseTooltip,
            Lab14Readout.InterceptEstimate => lab14.InterceptEstimateTooltip,
            Lab14Readout.TrueIntercept => lab14.TrueInterceptTooltip,
            Lab14Readout.InterceptStandardError => lab14.InterceptStandardErrorTooltip,
            Lab14Readout.InterceptLower => lab14.InterceptIntervalTooltip,
            Lab14Readout.SlopeEstimate => lab14.SlopeEstimateTooltip,
            Lab14Readout.TrueSlope => lab14.TrueSlopeTooltip,
            Lab14Readout.SlopeStandardError => lab14.SlopeStandardErrorTooltip,
            Lab14Readout.SlopeLower => lab14.SlopeIntervalTooltip,
            Lab14Readout.SlopeT => lab14.SlopeTTooltip,
            Lab14Readout.SlopePValue => lab14.SlopePValueTooltip,
            Lab14Readout.RSquared => lab14.RSquaredTooltip,
            Lab14Readout.TheoryRSquared => lab14.TheoryRSquaredTooltip,
            Lab14Readout.Correlation => lab14.CorrelationTooltip,
            Lab14Readout.TrueCorrelation => lab14.TrueCorrelationTooltip,
            Lab14Readout.ResidualStandardError => lab14.ResidualStandardErrorTooltip,
            Lab14Readout.TheoryResidualStandardError => lab14.TheoryResidualStandardErrorTooltip,
            Lab14Readout.ReverseSlope => lab14.ReverseSlopeTooltip,
            Lab14Readout.SlopeProduct => lab14.SlopeProductTooltip,
            Lab14Readout.SlopeWithoutExtra => lab14.SlopeWithoutExtraTooltip,
            Lab14Readout.ExtraLeverage => lab14.ExtraLeverageTooltip,
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "An interval's upper end has no tooltip of its own."),
        };
    }

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for the points, else <see cref="SignificantDigits"/> significant digits.
    /// </summary>
    public static string Format(Lab14Readout readout, double value) =>
        readout == Lab14Readout.Points ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.Real(value, SignificantDigits);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab14Readout readout, double value, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(lab14);
        return readout == Lab14Readout.Points
            ? NumberFormat.Integer((long)Math.Round(value))
            : NumberFormat.RealSpoken(value, lab14.Powers, SignificantDigits);
    }

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined,
    /// and for an extra row with the extra point off. The points and the theory values are taken at
    /// the snapshot's progress; the sample values are the snapshot's own, taken at its prefix.
    /// </summary>
    public static double? TargetOf(Lab14Readout readout, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return readout switch
        {
            Lab14Readout.Points => snapshot.Progress,
            _ when IsTheory(readout) => TheoryOf(readout, snapshot.Theory),
            _ => EstimateOf(readout, snapshot) is { } estimate ? Value(estimate) : null,
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab14Text.ForUndefined"/>): a no-spread value names its cause by Q-065
    /// *Domain* 9's precedence - x's for every value of the fit when the shown x have no spread,
    /// else y's for R², r, the slope of x on y and the product of slopes, the residuals' for t and
    /// p; x's for b̂₁ without the point (its own x) and the leverage; y's for the theory R² and ρ.
    /// Null when it has a value, and for an extra row with the extra point off.
    /// </summary>
    public static string? ReasonOf(Lab14Readout readout, Lab14Snapshot snapshot, Lab14Text lab14)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(lab14);
        if (readout is Lab14Readout.TheoryRSquared or Lab14Readout.TrueCorrelation)
        {
            var theory = readout == Lab14Readout.TheoryRSquared ? snapshot.Theory.RSquared : snapshot.Theory.Correlation;
            return theory.Reason is { } theoryReason ? lab14.ForUndefined(theoryReason, Lab14NoSpread.Y) : null;
        }

        if (EstimateOf(readout, snapshot)?.Reason is not { } reason)
        {
            return null;
        }

        var noSpread = readout switch
        {
            Lab14Readout.SlopeWithoutExtra or Lab14Readout.ExtraLeverage => Lab14NoSpread.X,
            _ when snapshot.Fit.Sxx == 0 => Lab14NoSpread.X,
            _ when NeedsSpreadInY(readout) => Lab14NoSpread.Y,
            Lab14Readout.SlopeT or Lab14Readout.SlopePValue => Lab14NoSpread.Residuals,
            _ => Lab14NoSpread.X,
        };

        return lab14.ForUndefined(reason, noSpread);
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): a
    /// sample value while the snapshot's values are taken at fewer points than its progress, and
    /// only when it is defined. The points and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab14Readout readout, Lab14Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab14Readout readout) => IsEmpirical(readout);

    private static Lab14ReadoutRow[] RowsOf(bool reverse, bool extra) =>
        CoreRows
            .Concat(reverse ? ReverseRows : [])
            .Concat(extra ? ExtraRows : [])
            .Select(sample => new Lab14ReadoutRow(sample, TheoryOfRow(sample)))
            .ToArray();

    // The theory readout beside a row's sample readout; the product of slopes' is the theory R²
    // (LAB14-3).
    private static Lab14Readout? TheoryOfRow(Lab14Readout sample) => sample switch
    {
        Lab14Readout.InterceptEstimate => Lab14Readout.TrueIntercept,
        Lab14Readout.SlopeEstimate => Lab14Readout.TrueSlope,
        Lab14Readout.RSquared or Lab14Readout.SlopeProduct => Lab14Readout.TheoryRSquared,
        Lab14Readout.Correlation => Lab14Readout.TrueCorrelation,
        Lab14Readout.ResidualStandardError => Lab14Readout.TheoryResidualStandardError,
        _ => null,
    };

    private static string? NoteOf(double heteroskedasticity, Lab14Text lab14) =>
        heteroskedasticity > 0 ? lab14.ConstantNoiseNote : null;

    private static bool IsEmpirical(Lab14Readout readout) => readout != Lab14Readout.Points && !IsTheory(readout);

    private static bool IsTheory(Lab14Readout readout) => readout is Lab14Readout.TrueIntercept
        or Lab14Readout.TrueSlope or Lab14Readout.TheoryRSquared or Lab14Readout.TrueCorrelation
        or Lab14Readout.TheoryResidualStandardError;

    private static bool IsExtra(Lab14Readout readout) =>
        readout is Lab14Readout.SlopeWithoutExtra or Lab14Readout.ExtraLeverage;

    private static bool NeedsSpreadInY(Lab14Readout readout) => readout is Lab14Readout.RSquared
        or Lab14Readout.Correlation or Lab14Readout.ReverseSlope or Lab14Readout.SlopeProduct;

    private static bool NeedsThree(Lab14Readout readout) => readout is Lab14Readout.InterceptStandardError
        or Lab14Readout.InterceptLower or Lab14Readout.InterceptUpper or Lab14Readout.SlopeStandardError
        or Lab14Readout.SlopeLower or Lab14Readout.SlopeUpper or Lab14Readout.SlopeT or Lab14Readout.SlopePValue
        or Lab14Readout.ResidualStandardError;

    private static double? TheoryOf(Lab14Readout readout, Lab14Theory theory) => readout switch
    {
        Lab14Readout.TrueIntercept => theory.Intercept,
        Lab14Readout.TrueSlope => theory.Slope,
        Lab14Readout.TheoryRSquared => Value(theory.RSquared),
        Lab14Readout.TrueCorrelation => Value(theory.Correlation),
        Lab14Readout.TheoryResidualStandardError => theory.ResidualStandardError,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "Not a theory readout."),
    };

    private static Estimate? EstimateOf(Lab14Readout readout, Lab14Snapshot snapshot)
    {
        var fit = snapshot.Fit;
        return readout switch
        {
            Lab14Readout.TrialSse => snapshot.TrialSse,
            Lab14Readout.LeastSquaresSse => fit.Sse,
            Lab14Readout.InterceptEstimate => fit.Intercept,
            Lab14Readout.InterceptStandardError => fit.InterceptStandardError,
            Lab14Readout.InterceptLower => fit.InterceptLower,
            Lab14Readout.InterceptUpper => fit.InterceptUpper,
            Lab14Readout.SlopeEstimate => fit.Slope,
            Lab14Readout.SlopeStandardError => fit.SlopeStandardError,
            Lab14Readout.SlopeLower => fit.SlopeLower,
            Lab14Readout.SlopeUpper => fit.SlopeUpper,
            Lab14Readout.SlopeT => fit.SlopeT,
            Lab14Readout.SlopePValue => fit.SlopePValue,
            Lab14Readout.RSquared => fit.RSquared,
            Lab14Readout.Correlation => fit.Correlation,
            Lab14Readout.ResidualStandardError => fit.ResidualStandardError,
            Lab14Readout.ReverseSlope => fit.ReverseSlope,
            Lab14Readout.SlopeProduct => fit.SlopeProduct,
            Lab14Readout.SlopeWithoutExtra => snapshot.FitWithoutExtra?.Slope,
            Lab14Readout.ExtraLeverage => snapshot.ExtraLeverage,
            _ => null,
        };
    }

    private static double? AboveLevelTargetOf(Lab14Readout readout, Lab14Theory theory, int progress) => readout switch
    {
        Lab14Readout.Points => progress,
        _ when IsTheory(readout) => TheoryOf(readout, theory),
        _ => null,
    };

    // A readout's reason above the level: the theory's own (y's no spread) when it has none; for a
    // sample value, one that holds whatever the draws before DEC-54's shared reason - too few shown
    // points (the extra point counts, but not for b̂₁ without it), then, with the extra point off,
    // no residual spread at s = 0 for t and p and no spread in y at s = 0 and b₁ = 0 for R², r and
    // the reverse rows. An extra row with the extra point off has no reason, as from a snapshot.
    private static string? AboveLevelReasonOf(
        Lab14Readout readout, Lab14Parameters parameters, Lab14Theory theory, int progress, bool computing, LabText text, Lab14Text lab14)
    {
        if (readout is Lab14Readout.TheoryRSquared or Lab14Readout.TrueCorrelation)
        {
            var value = readout == Lab14Readout.TheoryRSquared ? theory.RSquared : theory.Correlation;
            return value.Reason is { } theoryReason ? lab14.ForUndefined(theoryReason, Lab14NoSpread.Y) : null;
        }

        if (!IsEmpirical(readout) || (IsExtra(readout) && !parameters.HasExtra))
        {
            return null;
        }

        var shown = progress + (parameters.HasExtra ? 1 : 0);
        if (readout == Lab14Readout.TrialSse)
        {
            return shown == 0 ? lab14.NeedsOnePoint : Shared();
        }

        if (readout == Lab14Readout.SlopeWithoutExtra)
        {
            return progress < 2 ? lab14.NeedsTwoPoints : Shared();
        }

        if (shown < 2)
        {
            return lab14.NeedsTwoPoints;
        }

        if (NeedsThree(readout) && shown < 3)
        {
            return lab14.NeedsThreePoints;
        }

        var exact = parameters.Noise == 0 && !parameters.HasExtra;
        if (exact && readout is Lab14Readout.SlopeT or Lab14Readout.SlopePValue)
        {
            return lab14.ResidualsNoSpread;
        }

        if (exact && parameters.Slope == 0 && NeedsSpreadInY(readout))
        {
            return lab14.YNoSpread;
        }

        return Shared();

        string Shared() => computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab14Parameters parameters, int progress)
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
/// What one LAB14 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab14ReadoutValue(double? Value, bool IsProvisional, string? Reason);
