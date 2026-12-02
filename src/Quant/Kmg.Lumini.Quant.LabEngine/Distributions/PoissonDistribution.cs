namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>Pois(rate) over the engine's <see cref="Poisson"/>.</summary>
public sealed class PoissonDistribution : DiscreteDistribution
{
    private readonly Poisson _poisson;
    private readonly double _rate;

    /// <param name="rate">The mean, in (0, 100 000], finite.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rate"/> is outside its range.</exception>
    public PoissonDistribution(double rate)
    {
        _poisson = new Poisson(rate);
        _rate = rate;
    }

    /// <inheritdoc />
    public override int FromUniform(double u) => _poisson.InverseCdf(u);

    /// <inheritdoc />
    public override double Mass(int x) => _poisson.Mass(x);

    /// <inheritdoc />
    public override double Cdf(int x) => _poisson.Cdf(x);

    /// <inheritdoc />
    public override double Mean => _rate;

    /// <inheritdoc />
    public override double Variance => _rate;

    /// <inheritdoc />
    public override double Skewness => 1.0 / Math.Sqrt(_rate);

    /// <inheritdoc />
    public override double ExcessKurtosis => 1.0 / _rate;

    /// <inheritdoc />
    public override (int Lower, int Upper) DisplayRange => _poisson.DisplayRange;
}
