namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB01 shows at progress <c>k</c> (engine v1 LAB01 item 4): the histogram and the running
/// statistics of the observations <c>X_0 .. X_(k-1)</c>, added in index order, the theoretical
/// values and the last observations for the sample strip. Every object in it is fresh and owned
/// by the caller; it depends only on the parameters, the seed and <c>k</c>.
/// </summary>
public sealed class Lab01Snapshot
{
    // A snapshot whose readout range counts are the histogram's own: right for a final snapshot,
    // where the histogram and the statistics cover the same observations.
    internal Lab01Snapshot(
        int progress,
        int prefix,
        int statisticsPrefix,
        ContinuousHistogram? continuous,
        DiscreteHistogram? discrete,
        RunningStatistics statistics,
        Lab01Theory theory,
        IReadOnlyList<double> recent)
        : this(
            progress,
            prefix,
            statisticsPrefix,
            continuous,
            discrete,
            statistics,
            continuous is not null
                ? new Lab01RangeCounts(continuous.Below, continuous.Above, continuous.Total)
                : new Lab01RangeCounts(discrete!.Below, discrete.Above, discrete.Total),
            theory,
            recent)
    {
    }

    internal Lab01Snapshot(
        int progress,
        int prefix,
        int statisticsPrefix,
        ContinuousHistogram? continuous,
        DiscreteHistogram? discrete,
        RunningStatistics statistics,
        Lab01RangeCounts rangeCounts,
        Lab01Theory theory,
        IReadOnlyList<double> recent)
    {
        RangeCounts = rangeCounts;
        Progress = progress;
        Prefix = prefix;
        StatisticsPrefix = statisticsPrefix;
        Continuous = continuous;
        Discrete = discrete;
        Statistics = statistics;
        Theory = theory;
        Recent = recent;
    }

    /// <summary>The number of observations shown, <c>k</c>.</summary>
    public int Progress { get; }

    /// <summary>
    /// The number of observations the histogram covers - its bins, below, above and total alike;
    /// <see cref="Progress"/> in a final snapshot.
    /// </summary>
    public int Prefix { get; }

    /// <summary>
    /// The number of observations the statistics and the <see cref="RangeCounts"/> cover;
    /// <see cref="Progress"/> in a final snapshot.
    /// </summary>
    public int StatisticsPrefix { get; }

    /// <summary><c>true</c> when the histogram covers fewer observations than <see cref="Progress"/> (spec Q-009).</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary><c>true</c> for Binomial and Poisson: <see cref="Discrete"/> is set, <see cref="Continuous"/> is null.</summary>
    public bool IsDiscrete => Discrete is not null;

    /// <summary>The histogram over the bin range with the chosen bin count; null for a discrete distribution.</summary>
    public ContinuousHistogram? Continuous { get; }

    /// <summary>The histogram with one bar per value of the display range; null for a continuous distribution.</summary>
    public DiscreteHistogram? Discrete { get; }

    /// <summary>The running mean, variance and standard deviation of the first <c>k</c> observations.</summary>
    public RunningStatistics Statistics { get; }

    /// <summary>
    /// The readout range counts - below, above and total, with their shares - of the first
    /// <see cref="StatisticsPrefix"/> observations; the readouts read these, never the histogram's.
    /// In a final snapshot they equal the histogram's own.
    /// </summary>
    public Lab01RangeCounts RangeCounts { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab01Theory Theory { get; }

    /// <summary>The last <c>min(RecentCount, k)</c> observations, oldest first.</summary>
    public IReadOnlyList<double> Recent { get; }
}
