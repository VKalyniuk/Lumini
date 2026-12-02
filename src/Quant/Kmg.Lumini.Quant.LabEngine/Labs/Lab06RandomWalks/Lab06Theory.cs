namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB06's theoretical values for the current parameters (spec Q-021 Domain item 6): at any step
/// <c>k</c> in <c>0..Steps</c>, the mean <c>k (2p - 1)</c>, the variance <c>4 k p (1 - p)</c>, the
/// band half width <c>BandZ sqrt(variance)</c> and the share <c>P(S_k &gt; 0) = P(Bin(k, p) &gt; k / 2)</c>;
/// and the arcsine law's CDF and bin masses for the time above zero.
/// </summary>
public sealed record Lab06Theory
{
    private Lab06Theory(Lab06Parameters parameters)
    {
        UpProbability = parameters.UpProbability;
        Steps = parameters.Steps;
    }

    /// <summary>The probability p of an up step.</summary>
    public double UpProbability { get; }

    /// <summary>The number of steps K; the theory is defined at steps <c>0..Steps</c>.</summary>
    public int Steps { get; }

    /// <summary>Whether the walk is fair: <c>UpProbability == 0.5</c> exactly.</summary>
    public bool IsFair => UpProbability == 0.5;

    /// <summary>The mean of <c>S_k</c>, <c>k (2p - 1)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double MeanAt(int k)
    {
        EnsureStep(k);
        return k * (2 * UpProbability - 1);
    }

    /// <summary>The variance of <c>S_k</c>, <c>4 k p (1 - p)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double VarianceAt(int k)
    {
        EnsureStep(k);
        return 4 * k * UpProbability * (1 - UpProbability);
    }

    /// <summary>The band half width at step <c>k</c>, <c>BandZ sqrt(VarianceAt(k))</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double BandHalfWidthAt(int k) => Lab06.BandZ * Math.Sqrt(VarianceAt(k));

    /// <summary>
    /// The share of paths above zero at step <c>k</c>, <c>P(S_k &gt; 0) = P(up-count &gt; floor(k / 2))</c>,
    /// from the masses of one <see cref="Binomial"/> of <c>k</c> trials: for <c>p &lt;= 0.5</c> the sum
    /// of the masses from <c>k</c> down to <c>floor(k / 2) + 1</c>, small terms first; for <c>p &gt; 0.5</c>
    /// one minus the sum of the masses from 0 up to <c>floor(k / 2)</c>. 0 at <c>k = 0</c>; exactly
    /// 0 or 1 at p 0 or 1. Builds its own <see cref="Binomial"/> on every call.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Steps</c>.</exception>
    public double PositiveShareAt(int k)
    {
        EnsureStep(k);
        var binomial = new Binomial(k, UpProbability);
        var half = k / 2;
        if (UpProbability <= 0.5)
        {
            // The upper tail is the small side: sum it from its smallest terms (x = k) towards the
            // middle, so a tiny tail keeps its relative accuracy.
            var tail = 0.0;
            for (var x = k; x > half; x--)
            {
                tail += binomial.Mass(x);
            }

            return tail;
        }

        // The lower part is the small side: sum it from its smallest terms (x = 0) towards the middle.
        var lower = 0.0;
        for (var x = 0; x <= half; x++)
        {
            lower += binomial.Mass(x);
        }

        return 1 - lower;
    }

    /// <summary>The arcsine law's CDF, <c>2 / pi asin(sqrt(x))</c> on [0, 1].</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is NaN or outside [0, 1].</exception>
    public static double ArcsineCdf(double x)
    {
        if (!(x >= 0.0 && x <= 1.0))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "Must be in [0, 1].");
        }

        return 2 / Math.PI * Math.Asin(Math.Sqrt(x));
    }

    /// <summary>
    /// The arcsine law's mass in time-above bin <paramref name="bin"/>,
    /// <c>ArcsineCdf((bin + 1) / 20) - ArcsineCdf(bin / 20)</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="bin"/> is outside <c>0..19</c>.</exception>
    public static double ArcsineMass(int bin)
    {
        if (bin < 0 || bin >= Lab06.TimeAboveBinCount)
        {
            throw new ArgumentOutOfRangeException(nameof(bin), bin, "Must be in 0..19.");
        }

        return ArcsineCdf((bin + 1) / (double)Lab06.TimeAboveBinCount) - ArcsineCdf(bin / (double)Lab06.TimeAboveBinCount);
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab06Theory For(Lab06Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab06.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB06 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab06Theory Of(Lab06Parameters parameters) => new(parameters);

    private void EnsureStep(int k)
    {
        if (k < 0 || k > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, $"Must be in 0..{Steps}.");
        }
    }
}
