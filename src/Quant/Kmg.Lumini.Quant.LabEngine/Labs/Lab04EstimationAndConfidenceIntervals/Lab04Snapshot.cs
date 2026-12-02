namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB04 shows at progress <c>p</c> (engine v1 LAB04 item 7): the coverage over the first
/// <see cref="Prefix"/> replicates with both counts, the mean interval width, the means of
/// <c>s^2_(n-1)</c> and <c>s^2_n</c>, the most recent intervals and the theory. Every object in
/// it is fresh and owned by the caller; it depends only on the parameters, the seed and the
/// prefix.
/// </summary>
public sealed class Lab04Snapshot
{
    internal Lab04Snapshot(
        int progress,
        int prefix,
        int covered,
        Estimate coverage,
        Estimate meanWidth,
        Estimate meanUnbiasedVariance,
        Estimate meanBiasedVariance,
        IReadOnlyList<Lab04Interval> recentIntervals,
        Lab04Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Covered = covered;
        Coverage = coverage;
        MeanWidth = meanWidth;
        MeanUnbiasedVariance = meanUnbiasedVariance;
        MeanBiasedVariance = meanBiasedVariance;
        RecentIntervals = recentIntervals;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>p</c>: the number of replicates.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(p, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer replicates than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The number of intervals among the first <see cref="Prefix"/> replicates that cover mu.</summary>
    public int Covered { get; }

    /// <summary>The number of completed replicates, <see cref="Prefix"/>.</summary>
    public int Completed => Prefix;

    /// <summary>The share <c>Covered / Completed</c>; undefined, needing 1 replicate, at 0.</summary>
    public Estimate Coverage { get; }

    /// <summary>The mean interval width, <c>2 q sigma mean(s0) / sqrt(n)</c>; undefined at 0.</summary>
    public Estimate MeanWidth { get; }

    /// <summary>The mean of the unbiased sample variance <c>s^2_(n-1)</c>; undefined at 0.</summary>
    public Estimate MeanUnbiasedVariance { get; }

    /// <summary>The mean of the biased sample variance <c>s^2_n</c>; undefined at 0.</summary>
    public Estimate MeanBiasedVariance { get; }

    /// <summary>
    /// The intervals of replicates <c>max(0, Prefix - 100) .. Prefix - 1</c>, in replicate order
    /// (<see cref="Lab04.IntervalStackSize"/>).
    /// </summary>
    public IReadOnlyList<Lab04Interval> RecentIntervals { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab04Theory Theory { get; }
}
