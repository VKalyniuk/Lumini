namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// U(a, b). Engine v1: <c>X = a + (b - a) * u</c>; the bin range is the support <c>(a, b)</c>
/// with nothing below or above. For the largest engine uniform the value can exceed <c>b</c> by
/// one ulp and count above the range.
/// </summary>
public sealed class UniformDistribution : ContinuousDistribution
{
    private readonly double _a;
    private readonly double _b;

    /// <param name="a">The lower bound, finite.</param>
    /// <param name="b">The upper bound, finite and greater than <paramref name="a"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A bound is not finite.</exception>
    /// <exception cref="ArgumentException"><paramref name="b"/> is not greater than <paramref name="a"/>, or the width is not finite.</exception>
    public UniformDistribution(double a, double b)
    {
        if (!double.IsFinite(a))
        {
            throw new ArgumentOutOfRangeException(nameof(a), a, "Must be finite.");
        }

        if (!double.IsFinite(b))
        {
            throw new ArgumentOutOfRangeException(nameof(b), b, "Must be finite.");
        }

        if (!(a < b) || !double.IsFinite(b - a))
        {
            throw new ArgumentException("The upper bound must be greater than the lower bound, with a finite width.", nameof(b));
        }

        _a = a;
        _b = b;
    }

    /// <inheritdoc />
    public override double FromUniform(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        return _a + (_b - _a) * u;
    }

    /// <inheritdoc />
    public override double Density(double x)
    {
        EnsureNotNaN(x, nameof(x));
        return x < _a || x > _b ? 0.0 : 1.0 / (_b - _a);
    }

    /// <inheritdoc />
    public override double Mean => (_a + _b) / 2.0;

    /// <inheritdoc />
    public override double Variance => (_b - _a) * (_b - _a) / 12.0;

    /// <inheritdoc />
    public override double Skewness => 0.0;

    /// <inheritdoc />
    public override double ExcessKurtosis => -6.0 / 5.0;

    /// <inheritdoc />
    public override (double Lower, double Upper) BinRange => (_a, _b);

    /// <inheritdoc />
    public override double BelowRangeProbability => 0.0;

    /// <inheritdoc />
    public override double AboveRangeProbability => 0.0;
}
