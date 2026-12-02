using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>One number of LAB01's readouts (spec Q-006, Readouts; UX-40..43).</summary>
public enum Lab01Readout
{
    /// <summary>Observations drawn so far, k.</summary>
    Progress,

    /// <summary>Sample mean x̄.</summary>
    SampleMean,

    /// <summary>Mean E[X].</summary>
    Mean,

    /// <summary>x̄ − E[X].</summary>
    MeanDifference,

    /// <summary>Sample variance s².</summary>
    SampleVariance,

    /// <summary>Variance Var[X].</summary>
    Variance,

    /// <summary>s² − Var[X].</summary>
    VarianceDifference,

    /// <summary>Sample standard deviation s.</summary>
    SampleStandardDeviation,

    /// <summary>Standard deviation √Var[X].</summary>
    StandardDeviation,

    /// <summary>The count below the range.</summary>
    Below,

    /// <summary>The share below the range.</summary>
    BelowShare,

    /// <summary>P(X below range).</summary>
    BelowProbability,

    /// <summary>The count above the range.</summary>
    Above,

    /// <summary>The share above the range.</summary>
    AboveShare,

    /// <summary>P(X above range).</summary>
    AboveProbability,
}

/// <summary>
/// LAB01's readouts rolling together (spec Q-006, Readouts; UX-12): one <see cref="ReadoutTween"/>
/// per <see cref="Lab01Readout"/>, set from a snapshot. A discrete change rolls each number from
/// the value shown to its new target over <see cref="ReadoutTween.DurationMs"/>; a drag, playback,
/// reduced motion and a change between undefined and a number show the target at once (the
/// tween's rules). <see cref="Target"/> is the final value, for the text alternative and the live
/// region; <see cref="ValueAt"/> is what the readouts show at a frame. Plain C#: time comes in as
/// the frame timestamp.
/// </summary>
public sealed class Lab01ReadoutRoll
{
    private static readonly Lab01Readout[] Readouts = Enum.GetValues<Lab01Readout>();

    private readonly ReadoutTween[] _tweens;
    private readonly bool[] _provisional;

    /// <summary>Readouts showing <paramref name="snapshot"/>, not rolling.</summary>
    public Lab01ReadoutRoll(Lab01Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _tweens = Readouts.Select(readout => new ReadoutTween(TargetOf(readout, snapshot))).ToArray();
        _provisional = Readouts.Select(readout => IsProvisionalIn(readout, snapshot)).ToArray();
    }

    /// <summary>
    /// Moves every readout to <paramref name="snapshot"/>'s value at <paramref name="timestampMs"/>
    /// and sets its provisional mark in the same call, so a mark changes in the same render as its
    /// value (spec Q-009, rule 17; DEC-45): the first complete snapshot clears every mark.
    /// </summary>
    public void Set(Lab01Snapshot snapshot, double timestampMs, ReadoutChange change, bool reducedMotion)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        foreach (var readout in Readouts)
        {
            _tweens[(int)readout].Set(TargetOf(readout, snapshot), timestampMs, change, reducedMotion);
            _provisional[(int)readout] = IsProvisionalIn(readout, snapshot);
        }
    }

    /// <summary>The final value of <paramref name="readout"/>; null when undefined.</summary>
    public double? Target(Lab01Readout readout) => _tweens[(int)readout].Target;

    /// <summary>The value <paramref name="readout"/> shows at <paramref name="timestampMs"/>; null when undefined.</summary>
    public double? ValueAt(Lab01Readout readout, double timestampMs) => _tweens[(int)readout].ValueAt(timestampMs);

    /// <summary>
    /// Whether <paramref name="readout"/> is shown provisional ("≈", muted; spec Q-009, rule 17):
    /// set with its value by the constructor and <see cref="Set"/>; never while it is undefined.
    /// </summary>
    public bool IsProvisional(Lab01Readout readout) => _provisional[(int)readout];

    /// <summary>
    /// What <paramref name="readout"/> shows at <paramref name="timestampMs"/>: its value and its
    /// provisional mark together, both from the same <see cref="Set"/>.
    /// </summary>
    public Lab01ReadoutValue Shown(Lab01Readout readout, double timestampMs) =>
        new(ValueAt(readout, timestampMs), IsProvisional(readout));

    /// <summary>Whether any readout still rolls at <paramref name="timestampMs"/>.</summary>
    public bool IsRolling(double timestampMs) => _tweens.Any(tween => tween.IsRolling(timestampMs));

    /// <summary>
    /// The value of <paramref name="readout"/> in <paramref name="snapshot"/>; null when the
    /// sample does not define it yet (a difference is undefined with its sample statistic). The
    /// range counts and shares come from the snapshot's <see cref="Lab01Snapshot.RangeCounts"/>,
    /// never from its histogram (spec Q-009, Contracts). While the readouts are provisional
    /// (<see cref="Lab01Snapshot.StatisticsPrefix"/> below <see cref="Lab01Snapshot.Progress"/>) a
    /// range count is the prefix share times <see cref="Lab01Snapshot.Progress"/>, rounded half away
    /// from zero, and undefined with the share (spec Q-009, rule 17; DEC-45).
    /// </summary>
    public static double? TargetOf(Lab01Readout readout, Lab01Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var statistics = snapshot.Statistics;
        var theory = snapshot.Theory;
        return readout switch
        {
            Lab01Readout.Progress => snapshot.Progress,
            Lab01Readout.SampleMean => Value(statistics.Mean),
            Lab01Readout.Mean => theory.Mean,
            Lab01Readout.MeanDifference => Value(statistics.Mean) - theory.Mean,
            Lab01Readout.SampleVariance => Value(statistics.Variance),
            Lab01Readout.Variance => theory.Variance,
            Lab01Readout.VarianceDifference => Value(statistics.Variance) - theory.Variance,
            Lab01Readout.SampleStandardDeviation => Value(statistics.StandardDeviation),
            Lab01Readout.StandardDeviation => Math.Sqrt(theory.Variance),
            Lab01Readout.Below => RangeCount(snapshot.RangeCounts.Below, snapshot.RangeCounts.BelowShare, snapshot),
            Lab01Readout.BelowShare => Value(snapshot.RangeCounts.BelowShare),
            Lab01Readout.BelowProbability => theory.BelowRangeProbability,
            Lab01Readout.Above => RangeCount(snapshot.RangeCounts.Above, snapshot.RangeCounts.AboveShare, snapshot),
            Lab01Readout.AboveShare => Value(snapshot.RangeCounts.AboveShare),
            Lab01Readout.AboveProbability => theory.AboveRangeProbability,
            _ => throw new ArgumentOutOfRangeException(nameof(readout), readout, null),
        };
    }

    /// <summary>
    /// Whether <paramref name="readout"/> is provisional in <paramref name="snapshot"/> (spec Q-009,
    /// rules 9 and 17; DEC-45): an empirical value, difference, share or range count, while the
    /// snapshot's statistics cover fewer observations than its progress, and only when it is
    /// defined. Observations k / n and the theory values never are, and a bins preview - whose
    /// statistics are at the progress - marks nothing.
    /// </summary>
    public static bool IsProvisionalIn(Lab01Readout readout, Lab01Snapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return IsEmpirical(readout)
            && snapshot.StatisticsPrefix < snapshot.Progress
            && TargetOf(readout, snapshot) is { } value
            && !double.IsNaN(value);
    }

    /// <summary>
    /// Whether <paramref name="readout"/> can ever be shown provisional - an empirical value,
    /// difference, share or range count (spec Q-009, rule 17): the readouts reserve the width of
    /// its "≈" (UX-41).
    /// </summary>
    public static bool CanBeProvisional(Lab01Readout readout) => IsEmpirical(readout);

    private static bool IsEmpirical(Lab01Readout readout) => readout
        is Lab01Readout.SampleMean
        or Lab01Readout.MeanDifference
        or Lab01Readout.SampleVariance
        or Lab01Readout.VarianceDifference
        or Lab01Readout.SampleStandardDeviation
        or Lab01Readout.Below
        or Lab01Readout.BelowShare
        or Lab01Readout.Above
        or Lab01Readout.AboveShare;

    // A final snapshot's count as counted; a provisional snapshot's scaled from the prefix share to k.
    private static double? RangeCount(long count, Estimate share, Lab01Snapshot snapshot)
    {
        if (snapshot.StatisticsPrefix >= snapshot.Progress)
        {
            return count;
        }

        return share.IsDefined
            ? Math.Round(share.Value * snapshot.Progress, MidpointRounding.AwayFromZero)
            : null;
    }

    private static double? Value(Estimate estimate) => estimate.IsDefined ? estimate.Value : null;
}

/// <summary>
/// What one LAB01 readout shows (spec Q-009, rule 17): its value - null when undefined - and
/// whether it is provisional, taken together so a mark never changes in a different render from
/// its value.
/// </summary>
/// <param name="Value">The value shown; null when undefined.</param>
/// <param name="IsProvisional">Whether it is shown provisional ("≈", muted); never for an undefined value.</param>
public readonly record struct Lab01ReadoutValue(double? Value, bool IsProvisional);
