using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Formatting;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One number of LAB06's readouts (spec Q-022, *Readouts*; DEC-134, DEC-145): each empirical value
/// next to its theory, and the count of the share's second line ("312 / 500 paths above 0").
/// </summary>
public enum Lab06Readout
{
    /// <summary>Steps taken so far by every walk, k (shown as k / K).</summary>
    Steps,

    /// <summary>The mean of Sₖ over all M paths.</summary>
    MeanPosition,

    /// <summary>The expected position E[Sₖ] = k(2p − 1).</summary>
    ExpectedPosition,

    /// <summary>The sample variance of Sₖ over all M paths (divisor M − 1).</summary>
    VarianceOfPositions,

    /// <summary>The variance of one walk's position, Var(Sₖ) = 4kp(1 − p).</summary>
    PositionVariance,

    /// <summary>The share of the M paths above 0.</summary>
    ShareAboveZero,

    /// <summary>The number of paths above 0 (the share's second line, out of M).</summary>
    PathsAboveZero,

    /// <summary>The probability P(Sₖ &gt; 0) that one walk is above 0.</summary>
    PositiveProbability,
}

/// <summary>
/// One entry of LAB06's phone strip (spec Q-022, *Phone strip*): its label and the readout it
/// shows, with the theory readout it is set against, or none.
/// </summary>
/// <param name="Label">The strip's label: "Steps", "Mean | theory", "Above 0 | theory".</param>
/// <param name="Readout">The readout shown first.</param>
/// <param name="Theory">The theory readout after the bar; null for Steps.</param>
public sealed record Lab06StripEntry(string Label, Lab06Readout Readout, Lab06Readout? Theory);

/// <summary>
/// LAB06's readouts rolling together (spec Q-022, rule 5; DEC-134, DEC-145; UX-12), as
/// <see cref="Lab05ReadoutRoll"/>: one <see cref="ReadoutTween"/> per <see cref="Lab06Readout"/>,
/// each with its provisional mark (DEC-45) and, while undefined, the reason its "—" shows
/// (<see cref="Lab06Text.ForUndefined"/>). The theory values and Steps are taken at the snapshot's
/// progress, the empirical values and the count at its prefix, so in a provisional snapshot only
/// the empirical values carry the mark (LAB02's rule, <see cref="Lab02ReadoutRoll.TargetOf"/>).
/// Set either from the shown snapshot or, above the session's work-warning level before any step
/// is computed, in the DEC-54 state (<see cref="AboveLevel"/>). Plain C#: time comes in as the
/// frame timestamp.
/// </summary>
public sealed class Lab06ReadoutRoll
{
    private static readonly Lab06Readout[] Readouts = Enum.GetValues<Lab06Readout>();

    private static IReadOnlyList<Lab06StripEntry> StripOf(Lab06Text lab06) =>
    [
        new(lab06.Steps, Lab06Readout.Steps, null),
        new(lab06.StripMean, Lab06Readout.MeanPosition, Lab06Readout.ExpectedPosition),
        new(lab06.StripAboveZero, Lab06Readout.ShareAboveZero, Lab06Readout.PositiveProbability),
    ];

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;
    private readonly string?[] _reasons;
    private readonly Lab06Text _lab06;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab06ReadoutRoll(Lab06Snapshot snapshot, Lab06Text lab06)
    {
        _lab06 = lab06 ?? throw new ArgumentNullException(nameof(lab06));
        ArgumentNullException.ThrowIfNull(snapshot);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
        _reasons = Readouts.Select(readout => ReasonOf(readout, snapshot, _lab06)).ToArray();
        TotalSteps = snapshot.Theory.Steps;
        Paths = snapshot.Paths;
    }

    private Lab06ReadoutRoll(Lab06Parameters parameters, int progress, bool computing, LabText text, Lab06Text lab06)
    {
        _lab06 = lab06 ?? throw new ArgumentNullException(nameof(lab06));
        var theory = Lab06Theory.For(parameters);
        _tweens = Readouts.Select(readout => new ReadoutTween(AboveLevelTargetOf(readout, theory, progress))).ToArray();
        _provisional = new bool[Readouts.Length];
        _reasons = Readouts.Select(readout => AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab06)).ToArray();
        TotalSteps = parameters.Steps;
        Paths = parameters.Paths;
    }

    /// <summary>
    /// The phone strip under 768 px, in order: Steps k / K, then "Mean | theory", then "Above 0 |
    /// theory"; the variance and the count line stay in the full card.
    /// </summary>
    public static IReadOnlyList<Lab06StripEntry> PhoneStrip(Lab06Text lab06) => StripOf(lab06);

    /// <summary>The number of steps K of the shown state, the Steps readout's total.</summary>
    public int TotalSteps { get; private set; }

    /// <summary>The number of paths M of the shown state, the share's second line's total.</summary>
    public int Paths { get; private set; }

    /// <summary>
    /// Readouts in the DEC-54 state for <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run and no step computed, not rolling: Steps k / K and the three theory values at k
    /// show their values; the empirical values and the count show "—" with "Too many draws to
    /// compute in advance.", or "Computing…" when <paramref name="computing"/> (the live island
    /// before its first complete frame). A reason that holds whatever the draws - no step at
    /// k = 0, a single path for the variance - is shown in its place (LAB02's rule). Nothing is
    /// marked provisional.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Steps</c>.</exception>
    public static Lab06ReadoutRoll AboveLevel(Lab06Parameters parameters, int progress, LabText text, Lab06Text lab06, bool computing = false)
    {
        CheckAboveLevel(parameters, progress);
        return new Lab06ReadoutRoll(parameters, progress, computing, text, lab06);
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark and its reason in the same call, so a mark changes in the same
    /// render as its value (DEC-45): the first complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab06Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
            _reasons[(int)readout] = ReasonOf(readout, snapshot, _lab06);
        }

        TotalSteps = snapshot.Theory.Steps;
        Paths = snapshot.Paths;
    }

    /// <summary>
    /// Moves every readout to the DEC-54 state of <see cref="AboveLevel"/> for
    /// <paramref name="parameters"/> at <paramref name="progress"/>, at <paramref name="timestampMs"/>;
    /// every mark clears.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..parameters.Steps</c>.</exception>
    public void SetAboveLevel(
        Lab06Parameters parameters, int progress, bool computing, LabText text, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        CheckAboveLevel(parameters, progress);
        var theory = Lab06Theory.For(parameters);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(AboveLevelTargetOf(readout, theory, progress), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = false;
            _reasons[(int)readout] = AboveLevelReasonOf(readout, parameters, progress, computing, text, _lab06);
        }

        TotalSteps = parameters.Steps;
        Paths = parameters.Paths;
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab06Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab06Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; DEC-45): set with its
    /// value; never while it is undefined, never for Steps or a theory value.
    /// </summary>
    public bool IsProvisional(Lab06Readout readout) => _provisional[(int)readout];

    /// <summary>Why <paramref name="readout"/> shows "—", as its tooltip reads; null while it has a value.</summary>
    public string? Reason(Lab06Readout readout) => _reasons[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value, its
    /// provisional mark and its reason together, all from the same set.
    /// </summary>
    public Lab06ReadoutValue Shown(Lab06Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout), Reason(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The share's second line, "312 / 500 paths above 0", from the count's value at
    /// <paramref name="timestampMs"/>; null while the count is undefined (not shown at k = 0). It
    /// carries the count's provisional mark.
    /// </summary>
    public string? SecondLine(double timestampMs) =>
        ValueAt(Lab06Readout.PathsAboveZero, timestampMs) is { } count
            ? _lab06.PathsAboveZero((long)Math.Round(count), Paths)
            : null;

    /// <summary>The name of <paramref name="readout"/> (DEC-145).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the count, which has no name of its own.</exception>
    public static string Name(Lab06Readout readout, Lab06Text lab06) => readout switch
    {
        Lab06Readout.Steps => lab06.Steps,
        Lab06Readout.MeanPosition => lab06.MeanPosition,
        Lab06Readout.ExpectedPosition => Lab06Text.ExpectedPosition,
        Lab06Readout.VarianceOfPositions => lab06.VarianceOfPositions,
        Lab06Readout.PositionVariance => Lab06Text.PositionVariance,
        Lab06Readout.ShareAboveZero => lab06.ShareAboveZero,
        Lab06Readout.PositiveProbability => Lab06Text.PositiveProbability,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no name of its own."),
    };

    /// <summary>The tooltip of <paramref name="readout"/> (DEC-145).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="readout"/> is the count, which has no tooltip of its own.</exception>
    public static string Tooltip(Lab06Readout readout, Lab06Text lab06) => readout switch
    {
        Lab06Readout.Steps => lab06.StepsTooltip,
        Lab06Readout.MeanPosition => lab06.MeanPositionTooltip,
        Lab06Readout.ExpectedPosition => lab06.ExpectedPositionTooltip,
        Lab06Readout.VarianceOfPositions => lab06.VarianceOfPositionsTooltip,
        Lab06Readout.PositionVariance => lab06.PositionVarianceTooltip,
        Lab06Readout.ShareAboveZero => lab06.ShareAboveZeroTooltip,
        Lab06Readout.PositiveProbability => lab06.PositiveProbabilityTooltip,
        _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, "A count has no tooltip of its own."),
    };

    /// <summary>
    /// <paramref name="value"/> of <paramref name="readout"/> as the card writes it: a whole number
    /// for Steps and the count, else 4 significant digits.
    /// </summary>
    public static string Format(Lab06Readout readout, double value) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.Real(value);

    /// <summary><see cref="Format"/> as assistive technology reads it (DEC-57: never an "e").</summary>
    public static string FormatSpoken(Lab06Readout readout, double value, Lab06Text lab06) =>
        IsWhole(readout) ? NumberFormat.Integer((long)Math.Round(value)) : NumberFormat.RealSpoken(value, lab06.Powers);

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when undefined.
    /// Steps and the theory values E[Sₖ], Var(Sₖ) and P(Sₖ &gt; 0) are taken at the snapshot's
    /// progress; the mean position, the variance of positions, the share above 0 and its count are
    /// the snapshot's own, taken at its prefix (the count undefined with the share, at k = 0).
    /// </summary>
    public static double? TargetOf(Lab06Readout readout, Lab06Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var theory = snapshot.Theory;
        var k = snapshot.Progress;
        return readout switch
        {
            Lab06Readout.Steps => k,
            Lab06Readout.MeanPosition => Value(snapshot.Mean),
            Lab06Readout.ExpectedPosition => theory.MeanAt(k),
            Lab06Readout.VarianceOfPositions => Value(snapshot.Variance),
            Lab06Readout.PositionVariance => theory.VarianceAt(k),
            Lab06Readout.ShareAboveZero => Value(snapshot.PositiveShare),
            Lab06Readout.PathsAboveZero => snapshot.PositiveShare.IsDefined ? snapshot.PositiveCount : null,
            Lab06Readout.PositiveProbability => theory.PositiveShareAt(k),
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Why <paramref name="readout"/> is undefined in <paramref name="snapshot"/>, as its tooltip
    /// reads (<see cref="Lab06Text.ForUndefined"/>): "Needs at least 1 step." for every empirical
    /// value and the count at k = 0, "Needs at least 2 paths." for the variance at M = 1 (k = 0
    /// takes precedence, as the engine reports it); null when it has a value.
    /// </summary>
    public static string? ReasonOf(Lab06Readout readout, Lab06Snapshot snapshot, Lab06Text lab06)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var estimate = readout switch
        {
            Lab06Readout.MeanPosition => snapshot.Mean,
            Lab06Readout.VarianceOfPositions => snapshot.Variance,
            Lab06Readout.ShareAboveZero or Lab06Readout.PathsAboveZero => snapshot.PositiveShare,
            _ => (Estimate?)null,
        };

        return estimate?.Reason is { } reason ? lab06.ForUndefined(reason) : null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (DEC-45): an
    /// empirical value or the count while the snapshot's values are taken at fewer steps than its
    /// progress, and only when it is defined. Steps and the theory values never are.
    /// </summary>
    public static bool IsProvisionalIn(Lab06Readout readout, Lab06Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout) && snapshot.IsProvisional && TargetOf(readout, snapshot) is not null;
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional (DEC-45): the readouts
    /// reserve the width of its "≈" (UX-41). These are also the readouts that depend on the draws
    /// (DEC-54).
    /// </summary>
    public static bool CanBeProvisional(Lab06Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab06Readout readout) => readout
        is Lab06Readout.MeanPosition
        or Lab06Readout.VarianceOfPositions
        or Lab06Readout.ShareAboveZero
        or Lab06Readout.PathsAboveZero;

    private static bool IsWhole(Lab06Readout readout) =>
        readout is Lab06Readout.Steps or Lab06Readout.PathsAboveZero;

    private static double? AboveLevelTargetOf(Lab06Readout readout, Lab06Theory theory, int progress) => readout switch
    {
        Lab06Readout.Steps => progress,
        Lab06Readout.ExpectedPosition => theory.MeanAt(progress),
        Lab06Readout.PositionVariance => theory.VarianceAt(progress),
        Lab06Readout.PositiveProbability => theory.PositiveShareAt(progress),
        _ => null,
    };

    // An empirical readout's reason above the level: one that holds whatever the draws (no step at
    // k = 0, then a single path for the variance) before DEC-54's shared reason.
    private static string? AboveLevelReasonOf(Lab06Readout readout, Lab06Parameters parameters, int progress, bool computing, LabText text, Lab06Text lab06)
    {
        if (!IsEmpirical(readout))
        {
            return null;
        }

        if (progress == 0)
        {
            return lab06.NeedsOneStep;
        }

        if (readout is Lab06Readout.VarianceOfPositions && parameters.Paths < 2)
        {
            return lab06.NeedsTwoPaths;
        }

        return computing ? text.Computing : text.AboveLevelReason;
    }

    private static void CheckAboveLevel(Lab06Parameters parameters, int progress)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (progress < 0 || progress > parameters.Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Steps.");
        }
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB06 readout shows: its value - null when undefined -, whether it is provisional and,
/// while undefined, why, taken together so a mark or a reason never changes in a different render
/// from its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
/// <param name="Reason">Why it shows "—"; null while it has a value.</param>
public readonly record struct Lab06ReadoutValue(double? Value, bool IsProvisional, string? Reason);
