namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB03 shows at progress <c>p</c> (engine v1 LAB03 item 8): the histogram of
/// <c>Z_1 .. Z_Prefix</c> over the bins, the moments of Z and of the raw means over the same
/// replicates, and the theory. Every object in it is fresh and owned by the caller; it depends
/// only on the parameters, the seed and the prefix, whatever <c>show</c> is.
/// </summary>
public sealed class Lab03Snapshot
{
    internal Lab03Snapshot(
        int progress,
        int prefix,
        Lab03Bins bins,
        ContinuousHistogram histogram,
        Lab03Moments z,
        Lab03Moments rawMeans,
        Lab03Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Bins = bins;
        Histogram = histogram;
        Z = z;
        RawMeans = rawMeans;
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

    /// <summary>The bins of <see cref="Histogram"/>, with their mapping to raw means.</summary>
    public Lab03Bins Bins { get; }

    /// <summary>
    /// The histogram of <c>Z_1 .. Z_Prefix</c> over <see cref="Bins"/>: counts, below, above and
    /// total. A copy the caller owns.
    /// </summary>
    public ContinuousHistogram Histogram { get; }

    /// <summary>The moments of <c>Z_1 .. Z_Prefix</c>.</summary>
    public Lab03Moments Z { get; }

    /// <summary>
    /// The moments of the raw means over the same replicates: the affine image of
    /// <see cref="Z"/>, mean <c>mu + MeanStandardError * mean(Z)</c> and standard deviation
    /// <c>MeanStandardError * sd(Z)</c>, skewness and excess kurtosis equal to Z's.
    /// </summary>
    public Lab03Moments RawMeans { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab03Theory Theory { get; }
}
