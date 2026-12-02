namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// A discrete distribution of the shared catalogue (LAB01-LAB03): the engine v1 inverse-CDF
/// transform of a base uniform, the pmf and CDF, the moments and the histogram's display range
/// with the probability outside it (ENG-16, ENG-52).
/// </summary>
public abstract class DiscreteDistribution
{
    private protected DiscreteDistribution()
    {
    }

    /// <summary>The distribution's value for the base uniform <paramref name="u"/> (engine v1).</summary>
    /// <param name="u">A uniform in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is NaN or outside (0, 1).</exception>
    public abstract int FromUniform(double u);

    /// <summary><c>P(X = x)</c>; 0 outside the support.</summary>
    public abstract double Mass(int x);

    /// <summary><c>P(X &lt;= x)</c>, in [0, 1].</summary>
    public abstract double Cdf(int x);

    /// <summary>The theoretical mean.</summary>
    public abstract double Mean { get; }

    /// <summary>The theoretical variance.</summary>
    public abstract double Variance { get; }

    /// <summary>The theoretical skewness, gamma_1 (doc 04's catalogue).</summary>
    /// <exception cref="InvalidOperationException">The distribution is degenerate.</exception>
    public abstract double Skewness { get; }

    /// <summary>The theoretical excess kurtosis, gamma_2 (doc 04's catalogue).</summary>
    /// <exception cref="InvalidOperationException">The distribution is degenerate.</exception>
    public abstract double ExcessKurtosis { get; }

    /// <summary>The values the discrete histogram shows, <c>(Q(0.0005), Q(0.9995))</c> (engine v1 item 9).</summary>
    public abstract (int Lower, int Upper) DisplayRange { get; }

    /// <summary><c>Cdf(Lower - 1)</c>, clamped to [0, 1].</summary>
    public double BelowRangeProbability => Math.Clamp(Cdf(DisplayRange.Lower - 1), 0.0, 1.0);

    /// <summary><c>1 - Cdf(Upper)</c>, clamped to [0, 1].</summary>
    public double AboveRangeProbability => Math.Clamp(1.0 - Cdf(DisplayRange.Upper), 0.0, 1.0);
}
