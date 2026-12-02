namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// Running mean, variance, standard deviation, skewness and excess kurtosis by the one-pass
/// M2/M3/M4 update (Pebay; Terriberry), applied in the order values are added:
/// <c>n1 = k; k += 1; d = x - mean; dn = d / k; dn2 = dn * dn; t1 = d * dn * n1; mean += dn;
/// M4 += t1 * dn2 * (k*k - 3k + 3) + 6 * dn2 * M2 - 4 * dn * M3; M3 += t1 * dn * (k - 2) - 3 * dn * M2;
/// M2 += t1</c>. The mean is bitwise <see cref="RunningStatistics.Mean"/> over the same values.
/// The skewness and excess kurtosis are the bias-adjusted sample estimators G1 and G2 (Joanes and
/// Gill 1998).
/// </summary>
public sealed class RunningMoments
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NeedsThree = Estimate.Undefined(new NeedsAtLeastObservations(3));
    private static readonly Estimate NeedsFour = Estimate.Undefined(new NeedsAtLeastObservations(4));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    private long _count;
    private double _mean;
    private double _m2;
    private double _m3;
    private double _m4;

    /// <summary>The number of observations added.</summary>
    public long Count => _count;

    /// <summary>The mean; undefined, needing 1 observation, while <see cref="Count"/> is 0.</summary>
    public Estimate Mean => _count >= 1 ? Estimate.Of(_mean) : NeedsOne;

    /// <summary>The sample variance <c>M2 / (k - 1)</c>; undefined, needing 2 observations, below 2.</summary>
    public Estimate Variance => _count >= 2 ? Estimate.Of(SampleVariance()) : NeedsTwo;

    /// <summary>
    /// The square root of the sample variance; undefined, needing 2 observations, below 2. It is 0,
    /// defined, when every value is the same.
    /// </summary>
    public Estimate StandardDeviation => _count >= 2 ? Estimate.Of(Math.Sqrt(SampleVariance())) : NeedsTwo;

    /// <summary>
    /// The adjusted sample skewness <c>G1 = sqrt(k (k - 1)) / (k - 2) * (M3 / k) / (M2 / k)^1.5</c>;
    /// undefined, needing 3 observations, below 3, and undefined with <see cref="LabEngine.NoSpread"/>
    /// when <c>M2</c> is exactly 0.
    /// </summary>
    public Estimate Skewness
    {
        get
        {
            if (_count < 3)
            {
                return NeedsThree;
            }

            if (_m2 == 0)
            {
                return NoSpread;
            }

            double k = _count;
            var g1 = Math.Sqrt(k * (k - 1)) / (k - 2) * (_m3 / k) / Math.Pow(_m2 / k, 1.5);
            return Estimate.Of(g1);
        }
    }

    /// <summary>
    /// The adjusted sample excess kurtosis
    /// <c>G2 = (k - 1) / ((k - 2)(k - 3)) * ((k + 1) * ((M4 / k) / (M2 / k)^2 - 3) + 6)</c>; undefined,
    /// needing 4 observations, below 4, and undefined with <see cref="LabEngine.NoSpread"/> when
    /// <c>M2</c> is exactly 0.
    /// </summary>
    public Estimate ExcessKurtosis
    {
        get
        {
            if (_count < 4)
            {
                return NeedsFour;
            }

            if (_m2 == 0)
            {
                return NoSpread;
            }

            double k = _count;
            var m2OverK = _m2 / k;
            var g2 = (k - 1) / ((k - 2) * (k - 3)) * ((k + 1) * ((_m4 / k) / (m2OverK * m2OverK) - 3) + 6);
            return Estimate.Of(g2);
        }
    }

    /// <summary>Adds one observation. <paramref name="x"/> must be finite: NaN or an infinity throws.</summary>
    public void Add(double x)
    {
        if (!double.IsFinite(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "An observation must be finite.");
        }

        double n1 = _count;
        _count += 1;
        double k = _count;
        var d = x - _mean;
        var dn = d / k;
        var dn2 = dn * dn;
        var t1 = d * dn * n1;
        _mean += dn;
        _m4 += t1 * dn2 * (k * k - 3 * k + 3) + 6 * dn2 * _m2 - 4 * dn * _m3;
        _m3 += t1 * dn * (k - 2) - 3 * dn * _m2;
        _m2 += t1;
    }

    /// <summary>An independent copy of the exact state; adding to one does not change the other.</summary>
    internal RunningMoments Copy() =>
        new() { _count = _count, _mean = _mean, _m2 = _m2, _m3 = _m3, _m4 = _m4 };

    private double SampleVariance() => _m2 / (_count - 1);
}
