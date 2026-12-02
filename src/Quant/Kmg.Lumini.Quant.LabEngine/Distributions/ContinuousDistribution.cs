namespace Kmg.Lumini.Quant.LabEngine.Distributions;

/// <summary>
/// A continuous distribution of the shared catalogue (LAB01-LAB03): the engine v1 transform of
/// a base uniform, the pdf, the moments and the histogram's bin range (ENG-16, ENG-52).
/// </summary>
public abstract class ContinuousDistribution
{
    private protected ContinuousDistribution()
    {
    }

    /// <summary>The distribution's value for the base uniform <paramref name="u"/> (engine v1).</summary>
    /// <param name="u">A uniform in the open interval (0, 1).</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is NaN or outside (0, 1).</exception>
    public abstract double FromUniform(double u);

    /// <summary>The pdf at <paramref name="x"/>; 0 outside the support.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="x"/> is NaN.</exception>
    public abstract double Density(double x);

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

    /// <summary>
    /// The histogram's range: on each side the support's bound where the support is bounded,
    /// else the 0.1 % / 99.9 % quantile (ENG-52, DEC-22, DEC-29).
    /// </summary>
    public abstract (double Lower, double Upper) BinRange { get; }

    /// <summary>The probability below <see cref="BinRange"/>, in [0, 1].</summary>
    public abstract double BelowRangeProbability { get; }

    /// <summary>The probability above <see cref="BinRange"/>, in [0, 1].</summary>
    public abstract double AboveRangeProbability { get; }

    private protected static void EnsureNotNaN(double x, string paramName)
    {
        if (double.IsNaN(x))
        {
            throw new ArgumentOutOfRangeException(paramName, x, "Must not be NaN.");
        }
    }
}
