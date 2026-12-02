namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// N(mu, sigma^2). Engine v1: <c>X = mu + sigma * Normal.InverseCdf(u)</c>; the bin range is
/// symmetric, <c>(mu - sigma * q, mu + sigma * q)</c> with <c>q = -Normal.InverseCdf(0.001)</c>,
/// with 0.001 below and 0.001 above.
/// </summary>
public sealed class NormalDistribution : ContinuousDistribution
{
    // 1 / sqrt(2 pi), as a literal so it does not depend on the platform's Math.Sqrt.
    private const double InverseSqrtTwoPi = 0.39894228040143267793994605993438;

    private const double TailProbability = 0.001;

    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF.
    private static readonly double UpperQuantile = -Normal.InverseCdf(TailProbability);

    private readonly double _mu;
    private readonly double _sigma;

    /// <param name="mu">The mean, finite.</param>
    /// <param name="sigma">The standard deviation, finite and greater than 0.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range.</exception>
    public NormalDistribution(double mu, double sigma)
    {
        if (!double.IsFinite(mu))
        {
            throw new ArgumentOutOfRangeException(nameof(mu), mu, "Must be finite.");
        }

        if (!(sigma > 0.0 && double.IsFinite(sigma)))
        {
            throw new ArgumentOutOfRangeException(nameof(sigma), sigma, "Must be finite and greater than 0.");
        }

        _mu = mu;
        _sigma = sigma;
        BinRange = (mu - sigma * UpperQuantile, mu + sigma * UpperQuantile);
    }

    /// <inheritdoc />
    public override double FromUniform(double u)
    {
        DiscreteCdf.EnsureOpenUnit(u, nameof(u));
        var z = Normal.InverseCdf(u);
        return _mu + _sigma * z;
    }

    /// <inheritdoc />
    public override double Density(double x)
    {
        EnsureNotNaN(x, nameof(x));
        var z = (x - _mu) / _sigma;
        return InverseSqrtTwoPi / _sigma * Math.Exp(-0.5 * z * z);
    }

    /// <inheritdoc />
    public override double Mean => _mu;

    /// <inheritdoc />
    public override double Variance => _sigma * _sigma;

    /// <inheritdoc />
    public override double Skewness => 0.0;

    /// <inheritdoc />
    public override double ExcessKurtosis => 0.0;

    /// <inheritdoc />
    public override (double Lower, double Upper) BinRange { get; }

    /// <inheritdoc />
    public override double BelowRangeProbability => TailProbability;

    /// <inheritdoc />
    public override double AboveRangeProbability => TailProbability;
}
