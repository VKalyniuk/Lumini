namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB02 shows at progress <c>k</c> (engine v1 LAB02 item 6): every sequence's running mean
/// and its distance to the theoretical mean, the standard error and the band half width at
/// <c>k</c>, the share of sequences inside the closed band, and the theory. Every object in it is
/// fresh and owned by the caller; it depends only on the parameters, the seed and <c>k</c>.
/// </summary>
public sealed class Lab02Snapshot
{
    internal Lab02Snapshot(
        int progress,
        int prefix,
        IReadOnlyList<Estimate> means,
        IReadOnlyList<Estimate> errors,
        Estimate standardError,
        Estimate bandHalfWidth,
        Estimate insideBandShare,
        Lab02Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Means = means;
        Errors = errors;
        StandardError = standardError;
        BandHalfWidth = bandHalfWidth;
        InsideBandShare = insideBandShare;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the observation index across all sequences.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one (spec Q-009, DEC-44).
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer observations than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The running mean of the first <c>k</c> observations of each sequence, in sequence order.</summary>
    public IReadOnlyList<Estimate> Means { get; }

    /// <summary>The distance <c>abs(mean - E[X])</c> of each sequence's running mean, in sequence order.</summary>
    public IReadOnlyList<Estimate> Errors { get; }

    /// <summary>The standard error of the mean, <c>sigma / sqrt(k)</c>.</summary>
    public Estimate StandardError { get; }

    /// <summary>The half width of the band around <c>E[X]</c>, <c>BandZ * StandardError</c>.</summary>
    public Estimate BandHalfWidth { get; }

    /// <summary>
    /// The share of sequences whose error is at most <see cref="BandHalfWidth"/> - the band is
    /// closed -, over all <c>M</c> sequences.
    /// </summary>
    public Estimate InsideBandShare { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab02Theory Theory { get; }
}
