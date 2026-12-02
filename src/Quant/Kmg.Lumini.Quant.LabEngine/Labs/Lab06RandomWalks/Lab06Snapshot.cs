namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB06 shows at step <c>k</c> (spec Q-021 Domain item 5), over all <c>M</c> paths: the mean,
/// the sample variance and the share above zero of <c>S_k</c>, the histogram of the up-counts
/// <c>(S_k + k) / 2</c> over the display range of <c>Binomial(k, p)</c> with its exact masses, the
/// counts of the time-above-zero bins and the theory. Every object in it is fresh and owned by the
/// caller; it depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab06Snapshot
{
    internal Lab06Snapshot(
        int progress,
        int prefix,
        int paths,
        Estimate mean,
        Estimate variance,
        int positiveCount,
        Estimate positiveShare,
        DiscreteHistogram positions,
        IReadOnlyList<double> positionMasses,
        IReadOnlyList<int> timeAboveCounts,
        Lab06Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Paths = paths;
        Mean = mean;
        Variance = variance;
        PositiveCount = positiveCount;
        PositiveShare = positiveShare;
        Positions = positions;
        PositionMasses = positionMasses;
        TimeAboveCounts = timeAboveCounts;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the step across all paths.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer steps than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The number of paths M every value is taken over.</summary>
    public int Paths { get; }

    /// <summary>The mean of <c>S_k</c> over all paths; undefined, needing 1 step, at <c>k = 0</c>.</summary>
    public Estimate Mean { get; }

    /// <summary>
    /// The sample variance of <c>S_k</c> over all paths (divisor <c>M - 1</c>); undefined, needing 1
    /// step, at <c>k = 0</c>, and needing 2 (paths) when <c>M = 1</c>.
    /// </summary>
    public Estimate Variance { get; }

    /// <summary>The number of paths with <c>S_k &gt; 0</c>.</summary>
    public int PositiveCount { get; }

    /// <summary><c>PositiveCount / M</c>; undefined, needing 1 step, at <c>k = 0</c>.</summary>
    public Estimate PositiveShare { get; }

    /// <summary>
    /// The histogram of the up-counts <c>(S_k + k) / 2</c> over <c>Binomial(k, p).DisplayRange</c>
    /// (DEC-22), up-counts outside it in Below and Above; position <c>2 u - k</c>. A copy the caller owns.
    /// </summary>
    public DiscreteHistogram Positions { get; }

    /// <summary>The exact mass <c>Binomial(k, p).Mass(x)</c> of each up-count of <see cref="Positions"/>' range, from its lower bound.</summary>
    public IReadOnlyList<double> PositionMasses { get; }

    /// <summary>
    /// The number of paths whose fraction of steps <c>1..k</c> ending strictly above zero falls in
    /// each of the <see cref="Lab06.TimeAboveBinCount"/> bins on [0, 1]; all 0 at <c>k = 0</c>.
    /// </summary>
    public IReadOnlyList<int> TimeAboveCounts { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab06Theory Theory { get; }
}
