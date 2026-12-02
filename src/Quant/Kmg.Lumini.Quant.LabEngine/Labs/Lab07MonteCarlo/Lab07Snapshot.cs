namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB07 shows at progress <c>p</c> (spec Q-023 Domain items 6 and 7): over the first
/// <see cref="Prefix"/> points of the main run its hit count, <c>pi-hat</c> for the selected
/// estimator and its absolute error; the theoretical standard error; over all R runs at
/// <see cref="Prefix"/> points each the mean and standard deviation of <c>pi-hat</c> and the
/// histogram of <c>pi-hat</c> in standard-error units; and the theory. Every object in it is fresh
/// and owned by the caller; it depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab07Snapshot
{
    internal Lab07Snapshot(
        int progress,
        int prefix,
        int hits,
        Estimate estimate,
        Estimate absoluteError,
        Estimate standardError,
        Estimate replicateMean,
        Estimate replicateStandardDeviation,
        double spreadScale,
        ContinuousHistogram spread,
        Lab07Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Hits = hits;
        Estimate = estimate;
        AbsoluteError = absoluteError;
        StandardError = standardError;
        ReplicateMean = replicateMean;
        ReplicateStandardDeviation = replicateStandardDeviation;
        SpreadScale = spreadScale;
        Spread = spread;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>p</c>: the number of points.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(p, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer points than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The number of main-run points the values are taken over, <see cref="Prefix"/>.</summary>
    public int Points => Prefix;

    /// <summary>The number of the first <see cref="Points"/> main-run points under the quarter circle.</summary>
    public int Hits { get; }

    /// <summary>
    /// The main run's <c>pi-hat</c> for the selected estimator, <c>4 Hits / k</c> or <c>S_k / k</c>;
    /// undefined, needing 1 point, at 0 (LAB07-1).
    /// </summary>
    public Estimate Estimate { get; }

    /// <summary><c>abs(Estimate - pi)</c>; undefined with <see cref="Estimate"/>.</summary>
    public Estimate AbsoluteError { get; }

    /// <summary>The theoretical standard error <c>sqrt(v / k)</c> at <see cref="Prefix"/>; undefined at 0.</summary>
    public Estimate StandardError { get; }

    /// <summary>The mean of <c>pi-hat</c> over all R runs, the main run included; undefined, needing 1 point, at 0.</summary>
    public Estimate ReplicateMean { get; }

    /// <summary>
    /// The sample standard deviation of <c>pi-hat</c> over all R runs; undefined, needing 1 point,
    /// at 0, and needing 2 observations when R is 1.
    /// </summary>
    public Estimate ReplicateStandardDeviation { get; }

    /// <summary>
    /// The hit-or-miss standard error <c>sqrt(HitVariance / Prefix)</c> that maps the spread's T
    /// back to <c>pi-hat</c> (<c>pi + T * SpreadScale</c>) for both estimators; 0 at <c>Prefix</c> 0.
    /// </summary>
    public double SpreadScale { get; }

    /// <summary>
    /// The histogram of <c>T_r = (pi-hat_r - pi) / SpreadScale</c> over all R runs, on
    /// <c>[-4, 4]</c> in 40 bins with Below and Above; empty at <c>Prefix</c> 0.
    /// </summary>
    public ContinuousHistogram Spread { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab07Theory Theory { get; }
}
