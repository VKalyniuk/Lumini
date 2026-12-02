namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// Exp(rate). Engine v1: <c>e = -Math.Log(1 - u)</c>, <c>X = e / rate</c>; the bin range is
/// <c>(0, -Math.Log(0.001) / rate)</c> - the support's bound below, the 99.9 % quantile above -
/// with 0 below and 0.001 above.
/// </summary>
public sealed class ExponentialDistribution : ContinuousDistribution
{
    private const double UpperTailProbability = 0.001;

    private readonly double _rate;

    /// <param name="rate">The rate, finite and greater than 0.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rate"/> is outside its range.</exception>
    public ExponentialDistribution(double rate)
    {
        if (!(rate > 0.0 && double.IsFinite(rate)))
        {
            throw new ArgumentOutOfRangeException(nameof(rate), rate, "Must be finite and greater than 0.");
        }

        _rate = rate;
        BinRange = (0.0, -Math.Log(UpperTailProbability) / rate);
    }

    /// <inheritdoc />
    public override double FromUniform(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        var e = -Math.Log(1.0 - u);
        return e / _rate;
    }

    /// <inheritdoc />
    public override double Density(double x)
    {
        EnsureNotNaN(x, nameof(x));
        return x < 0.0 ? 0.0 : _rate * Math.Exp(-_rate * x);
    }

    /// <inheritdoc />
    public override double Mean => 1.0 / _rate;

    /// <inheritdoc />
    public override double Variance => 1.0 / (_rate * _rate);

    /// <inheritdoc />
    public override double Skewness => 2.0;

    /// <inheritdoc />
    public override double ExcessKurtosis => 6.0;

    /// <inheritdoc />
    public override (double Lower, double Upper) BinRange { get; }

    /// <inheritdoc />
    public override double BelowRangeProbability => 0.0;

    /// <inheritdoc />
    public override double AboveRangeProbability => UpperTailProbability;
}
