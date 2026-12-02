namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>Bin(trials, probability) over the engine's <see cref="Binomial"/>.</summary>
public sealed class BinomialDistribution : DiscreteDistribution
{
    private readonly Binomial _binomial;
    private readonly int _trials;
    private readonly double _probability;

    /// <param name="trials">The number of trials, 0..100 000.</param>
    /// <param name="probability">The success probability in [0, 1], not NaN.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range.</exception>
    public BinomialDistribution(int trials, double probability)
    {
        _binomial = new Binomial(trials, probability);
        _trials = trials;
        _probability = probability;
    }

    /// <inheritdoc />
    public override int FromUniform(double u) => _binomial.InverseCdf(u);

    /// <inheritdoc />
    public override double Mass(int x) => _binomial.Mass(x);

    /// <inheritdoc />
    public override double Cdf(int x) => _binomial.Cdf(x);

    /// <inheritdoc />
    public override double Mean => _trials * _probability;

    /// <inheritdoc />
    public override double Variance => _trials * _probability * (1.0 - _probability);

    /// <inheritdoc />
    /// <remarks><c>(1 - 2p) / sqrt(m p (1 - p))</c>; undefined, and throws, when the variance is 0.</remarks>
    public override double Skewness => (1.0 - 2.0 * _probability) / Math.Sqrt(NonDegenerateVariance());

    /// <inheritdoc />
    /// <remarks><c>(1 - 6 p (1 - p)) / (m p (1 - p))</c>; undefined, and throws, when the variance is 0.</remarks>
    public override double ExcessKurtosis => (1.0 - 6.0 * _probability * (1.0 - _probability)) / NonDegenerateVariance();

    /// <inheritdoc />
    public override (int Lower, int Upper) DisplayRange => _binomial.DisplayRange;

    // p in {0, 1} (or no trials) puts all mass at one value: no skewness or kurtosis, and no NaN.
    private double NonDegenerateVariance()
    {
        var variance = Variance;
        if (!(variance > 0.0))
        {
            throw new InvalidOperationException("Skewness and excess kurtosis are undefined for a degenerate distribution.");
        }

        return variance;
    }
}
