namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB08 shows at step <c>k</c> (spec Q-028 Domain item 6), over all <c>M</c> paths: the
/// time, the mean and sample variance of <c>W_k</c> and of <c>S_k</c>, the count and share of paths
/// strictly below zero, the histogram of <c>S_k</c> over the price range, the counts of every
/// increment <c>Z_1..Z_k</c> in the increment bins and the theory. Every object in it is fresh and
/// owned by the caller; it depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab08Snapshot
{
    internal Lab08Snapshot(
        int progress,
        int prefix,
        int paths,
        double time,
        Estimate brownianMean,
        Estimate brownianVariance,
        Estimate priceMean,
        Estimate priceVariance,
        int negativeCount,
        Estimate negativeShare,
        ContinuousHistogram prices,
        IReadOnlyList<long> incrementCounts,
        long incrementsBelow,
        long incrementsAbove,
        Lab08Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Paths = paths;
        Time = time;
        BrownianMean = brownianMean;
        BrownianVariance = brownianVariance;
        PriceMean = priceMean;
        PriceVariance = priceVariance;
        NegativeCount = negativeCount;
        NegativeShare = negativeShare;
        Prices = prices;
        IncrementCounts = incrementCounts;
        IncrementsBelow = incrementsBelow;
        IncrementsAbove = incrementsAbove;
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

    /// <summary>The time <c>t = Prefix T / K</c> every value is taken at; 0 at step 0.</summary>
    public double Time { get; }

    /// <summary>The mean of <c>W_k</c> over all paths; undefined, needing 1 step, at <c>k = 0</c>.</summary>
    public Estimate BrownianMean { get; }

    /// <summary>
    /// The sample variance of <c>W_k</c> over all paths (divisor <c>M - 1</c>); undefined, needing 1
    /// step, at <c>k = 0</c>, and needing 2 (paths) when <c>M = 1</c>.
    /// </summary>
    public Estimate BrownianVariance { get; }

    /// <summary>
    /// The mean of <c>S_k</c>, <c>S0 + nu t + sigma_abs BrownianMean</c>; undefined, needing 1 step,
    /// at <c>k = 0</c>.
    /// </summary>
    public Estimate PriceMean { get; }

    /// <summary>
    /// The sample variance of <c>S_k</c>, <c>sigma_abs^2 BrownianVariance</c>; undefined as
    /// <see cref="BrownianVariance"/> is.
    /// </summary>
    public Estimate PriceVariance { get; }

    /// <summary>The number of paths with <c>S_k &lt; 0</c>, strictly.</summary>
    public int NegativeCount { get; }

    /// <summary><c>NegativeCount / M</c>; undefined, needing 1 step, at <c>k = 0</c>.</summary>
    public Estimate NegativeShare { get; }

    /// <summary>
    /// The histogram of <c>S_k</c>, one value per path, in <see cref="Lab08.PriceBinCount"/> bins over
    /// <see cref="Lab08Theory.PriceRange"/> (DEC-210); prices outside it in Below and Above. A copy the
    /// caller owns.
    /// </summary>
    public ContinuousHistogram Prices { get; }

    /// <summary>
    /// The number of increments <c>Z_i</c>, <c>i</c> in <c>1..k</c> over all paths, in each of the
    /// <see cref="Lab08.IncrementBinCount"/> bins on <c>[-4, 4]</c> (DEC-22's edge rule); all 0 at
    /// <c>k = 0</c>. With <see cref="IncrementsBelow"/> and <see cref="IncrementsAbove"/> they total
    /// <c>k M</c>.
    /// </summary>
    public IReadOnlyList<long> IncrementCounts { get; }

    /// <summary>The number of increments <c>Z_1..Z_k</c> over all paths below -4.</summary>
    public long IncrementsBelow { get; }

    /// <summary>The number of increments <c>Z_1..Z_k</c> over all paths above 4.</summary>
    public long IncrementsAbove { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab08Theory Theory { get; }
}
