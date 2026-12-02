namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB15's Paths tab shows after a prefix of paths (spec Q-068, *Contracts*, Domain items 4, 6
/// and 7): the share of paths whose variance reached 0, the Monte Carlo check call at K* with its
/// standard error beside the semi-closed price, and the histogram of <c>ln S_T</c> against the
/// normal density of the reference volatility. The path values are read from the run
/// (<see cref="Lab15PathsRun.Spot"/>, <see cref="Lab15PathsRun.Variance"/>,
/// <see cref="Lab15PathsRun.ReachedZero"/>); the snapshot shares no array out and its histogram
/// is its own.
/// </summary>
public sealed class Lab15PathsSnapshot
{
    private readonly double _logTerminalMean;
    private readonly double _logTerminalDeviation;

    internal Lab15PathsSnapshot(
        int progress,
        int prefix,
        Estimate zeroVarianceShare,
        Estimate checkEstimate,
        Estimate checkStandardError,
        Estimate checkError,
        Estimate checkErrorInStandardErrors,
        double checkPrice,
        ContinuousHistogram logTerminal,
        (double Lower, double Upper) logTerminalRange,
        double logTerminalMean,
        double logTerminalDeviation,
        Estimate referenceVolatility)
    {
        Progress = progress;
        Prefix = prefix;
        ZeroVarianceShare = zeroVarianceShare;
        CheckEstimate = checkEstimate;
        CheckStandardError = checkStandardError;
        CheckError = checkError;
        CheckErrorInStandardErrors = checkErrorInStandardErrors;
        CheckPrice = checkPrice;
        LogTerminal = logTerminal;
        LogTerminalRange = logTerminalRange;
        _logTerminalMean = logTerminalMean;
        _logTerminalDeviation = logTerminalDeviation;
        ReferenceVolatility = referenceVolatility;
    }

    /// <summary>The progress shown, in paths.</summary>
    public int Progress { get; }

    /// <summary>
    /// The paths folded, every value is taken over: <see cref="Progress"/> in a final snapshot,
    /// <c>min(progress, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken over fewer paths than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The number of paths to draw, <c>min(50, Prefix)</c>.</summary>
    public int DrawnPathCount => Math.Min(Lab15.DrawnPathCount, Prefix);

    /// <summary>The share of the <see cref="Prefix"/> paths whose variance reached 0; undefined, needing 1 path, at 0.</summary>
    public Estimate ZeroVarianceShare { get; }

    /// <summary>
    /// The mean discounted payoff of the call at K* over the prefix; undefined, needing 1 path, at 0.
    /// </summary>
    public Estimate CheckEstimate { get; }

    /// <summary>
    /// The standard error of <see cref="CheckEstimate"/>, the sample standard deviation over
    /// <c>sqrt(k)</c>; undefined, needing 2 paths, at <c>k &lt;= 1</c>.
    /// </summary>
    public Estimate CheckStandardError { get; }

    /// <summary><c>|CheckEstimate - CheckPrice|</c>; undefined, needing 1 path, at 0.</summary>
    public Estimate CheckError { get; }

    /// <summary>
    /// <see cref="CheckError"/> over <see cref="CheckStandardError"/>; undefined, needing 2 paths,
    /// at <c>k &lt;= 1</c>, and with <see cref="LabEngine.NoSpread"/> when the standard error is 0.
    /// </summary>
    public Estimate CheckErrorInStandardErrors { get; }

    /// <summary>The semi-closed call price at K*, <see cref="Lab15Theory.CheckPrice"/>.</summary>
    public double CheckPrice { get; }

    /// <summary>The histogram of <c>ln S_T</c> over the prefix: 40 equal bins on <see cref="LogTerminalRange"/>.</summary>
    public ContinuousHistogram LogTerminal { get; }

    /// <summary>The range of <see cref="LogTerminal"/>, <see cref="Lab15PathsRun.LogTerminalRangeFor"/>.</summary>
    public (double Lower, double Upper) LogTerminalRange { get; }

    /// <summary>The reference volatility, <see cref="Lab15PathsRun.ReferenceVolatilityFor"/>.</summary>
    public Estimate ReferenceVolatility { get; }

    /// <summary>
    /// The normal density of <c>ln S_T</c> at <paramref name="x"/>, with mean
    /// <c>ln S0 + (r - sigma_ref^2 / 2) T</c> and standard deviation <c>sigma_ref sqrt(T)</c>: the
    /// Black-Scholes comparison.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is NaN.</exception>
    public Estimate LogTerminalDensityAt(double x)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Must not be NaN.");
        }

        var z = (x - _logTerminalMean) / _logTerminalDeviation;
        return Estimate.Of(Math.Exp(-0.5 * z * z) / (_logTerminalDeviation * Math.Sqrt(2.0 * Math.PI)));
    }
}
