namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB12 shows after the first <c>k</c> Monte Carlo paths (spec Q-039 Domain items 10-11): the
/// Carr-Madan strip, the theory and, at the seven reference strikes, the Monte Carlo price and its
/// standard error. The snapshot, its strip, its theory and both lists are fresh and owned by the
/// caller; it depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab12Snapshot
{
    internal Lab12Snapshot(
        int progress,
        int prefix,
        Lab12Strip strip,
        Lab12Theory theory,
        Estimate[] mcPrices,
        Estimate[] mcStandardErrors)
    {
        Progress = progress;
        Prefix = prefix;
        Strip = strip;
        Theory = theory;
        McPrices = mcPrices;
        McStandardErrors = mcStandardErrors;
    }

    /// <summary>The progress shown, <c>k</c>: the paths.</summary>
    public int Progress { get; }

    /// <summary>
    /// The paths folded into the Monte Carlo values: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken over fewer paths than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The Carr-Madan strip of the parameters, read through their interpolation; independent of the seed and the paths.</summary>
    public Lab12Strip Strip { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab12Theory Theory { get; }

    /// <summary>
    /// The Monte Carlo price at each of <see cref="Lab12Theory.McStrikes"/>: the mean discounted
    /// payoff over the paths; undefined, needing 1 path, at 0 paths.
    /// </summary>
    public IReadOnlyList<Estimate> McPrices { get; }

    /// <summary>
    /// The standard error of each Monte Carlo price, the sample standard deviation of the discounted
    /// payoffs over the square root of the paths; undefined, needing 2 paths, below 2.
    /// </summary>
    public IReadOnlyList<Estimate> McStandardErrors { get; }
}
