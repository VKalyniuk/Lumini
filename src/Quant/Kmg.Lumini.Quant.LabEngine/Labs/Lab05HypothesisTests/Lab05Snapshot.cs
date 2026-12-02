namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB05 shows at progress <c>p</c> (spec Q-018 Domain item 9): the rejection count and rate
/// over the first <see cref="Prefix"/> replicates, the complete families of m consecutive tests and
/// those with at least one rejection, the p-value of the latest test, the histogram of
/// <c>W = Z - Delta</c> and the theory. Every object in it is fresh and owned by the caller; it
/// depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab05Snapshot
{
    internal Lab05Snapshot(
        int progress,
        int prefix,
        int rejections,
        Estimate rejectionRate,
        int familyRejections,
        int completeBlocks,
        Estimate familyRate,
        Estimate latestPValue,
        ContinuousHistogram histogram,
        Lab05Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Rejections = rejections;
        RejectionRate = rejectionRate;
        FamilyRejections = familyRejections;
        CompleteBlocks = completeBlocks;
        FamilyRate = familyRate;
        LatestPValue = latestPValue;
        Histogram = histogram;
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

    /// <summary>The number of tests among the first <see cref="Prefix"/> replicates that reject H0.</summary>
    public int Rejections { get; }

    /// <summary>The number of completed tests, <see cref="Prefix"/>.</summary>
    public int Completed => Prefix;

    /// <summary>The share <c>Rejections / Completed</c>; undefined, needing 1 replicate, at 0.</summary>
    public Estimate RejectionRate { get; }

    /// <summary>The number of complete families holding at least one rejection.</summary>
    public int FamilyRejections { get; }

    /// <summary>The number of complete families, <c>Prefix / m</c>; a trailing incomplete block is excluded (LAB05-4).</summary>
    public int CompleteBlocks { get; }

    /// <summary>The share <c>FamilyRejections / CompleteBlocks</c>; undefined, needing m replicates, while no family is complete.</summary>
    public Estimate FamilyRate { get; }

    /// <summary>The p-value of test <c>Prefix - 1</c>; undefined, needing 1 replicate, at 0.</summary>
    public Estimate LatestPValue { get; }

    /// <summary>
    /// The histogram of <c>W = Z - Delta</c> over the first <see cref="Prefix"/> replicates, on
    /// <c>[-ZRange, ZRange]</c> in <see cref="Lab05.BinCount"/> bins; edge <c>i</c> in Z is
    /// <c>Theory.Delta + Histogram.Edge(i)</c>. A copy the caller owns.
    /// </summary>
    public ContinuousHistogram Histogram { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab05Theory Theory { get; }
}
