namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// Running mean, variance and standard deviation (ENG-50) by Welford's update, applied in the
/// order values are added: <c>k += 1; d = x - mean; mean += d / k; m2 += d * (x - mean)</c>.
/// The mean is defined from 1 observation; the variance <c>m2 / (k - 1)</c> and the standard
/// deviation <c>sqrt(variance)</c> from 2.
/// </summary>
public sealed class RunningStatistics
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));

    private long _count;
    private double _mean;
    private double _m2;

    /// <summary>The number of observations added.</summary>
    public long Count => _count;

    /// <summary>The mean; undefined, needing 1 observation, while <see cref="Count"/> is 0.</summary>
    public Estimate Mean => _count >= 1 ? Estimate.Of(_mean) : NeedsOne;

    /// <summary>The sample variance <c>m2 / (k - 1)</c>; undefined, needing 2 observations, below 2.</summary>
    public Estimate Variance => _count >= 2 ? Estimate.Of(SampleVariance()) : NeedsTwo;

    /// <summary>The square root of the sample variance; undefined, needing 2 observations, below 2.</summary>
    public Estimate StandardDeviation => _count >= 2 ? Estimate.Of(Math.Sqrt(SampleVariance())) : NeedsTwo;

    /// <summary>Adds one observation. <paramref name="x"/> must be finite: NaN or an infinity throws.</summary>
    public void Add(double x)
    {
        if (!double.IsFinite(x))
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "An observation must be finite.");
        }

        _count += 1;
        var d = x - _mean;
        _mean += d / _count;
        _m2 += d * (x - _mean);
    }

    /// <summary>An independent copy of the exact state; adding to one does not change the other.</summary>
    internal RunningStatistics Copy() => new() { _count = _count, _mean = _mean, _m2 = _m2 };

    private double SampleVariance() => _m2 / (_count - 1);
}
