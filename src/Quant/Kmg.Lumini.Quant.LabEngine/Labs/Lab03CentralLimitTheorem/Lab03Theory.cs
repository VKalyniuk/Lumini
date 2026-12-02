using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB03's theoretical values for the current parameters (engine v1 LAB03 item 7): the source's
/// moments from the current catalogue distribution, and those of Z, the standardised mean of
/// <c>n</c> i.i.d. draws - mean 0, standard deviation 1, skewness <c>g1 / sqrt(n)</c> and excess
/// kurtosis <c>g2 / n</c>. Exactly one of <see cref="Continuous"/> and <see cref="Discrete"/> is
/// set, for the source view.
/// </summary>
/// <param name="ZMean">The mean of Z, 0.</param>
/// <param name="ZStandardDeviation">The standard deviation of Z, 1.</param>
/// <param name="ZSkewness">The skewness of Z, <c>g1 / sqrt(n)</c>.</param>
/// <param name="ZExcessKurtosis">The excess kurtosis of Z, <c>g2 / n</c>.</param>
/// <param name="SourceMean">The source's mean, mu.</param>
/// <param name="SourceStandardDeviation">The source's standard deviation, sigma.</param>
/// <param name="SourceSkewness">The source's skewness, g1.</param>
/// <param name="SourceExcessKurtosis">The source's excess kurtosis, g2.</param>
/// <param name="MeanStandardError">The standard deviation of a raw mean, <c>sigma / sqrt(n)</c>.</param>
/// <param name="Continuous">The source distribution when it is continuous.</param>
/// <param name="Discrete">The source distribution when it is discrete.</param>
public sealed record Lab03Theory(
    double ZMean,
    double ZStandardDeviation,
    double ZSkewness,
    double ZExcessKurtosis,
    double SourceMean,
    double SourceStandardDeviation,
    double SourceSkewness,
    double SourceExcessKurtosis,
    double MeanStandardError,
    ContinuousDistribution? Continuous,
    DiscreteDistribution? Discrete)
{
    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the
    /// <see cref="Lab03Snapshot.Theory"/> of any run with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public static Lab03Theory For(Lab03Parameters parameters)
    {
        var (continuous, discrete) = Lab03Run.CreateDistribution(parameters);
        return Of(continuous, discrete, parameters.Observations);
    }

    // The theory of the current catalogue distribution, exactly one of the two set, at n
    // observations per replicate; Lab03Run builds its own here too, so both are equal by
    // construction.
    internal static Lab03Theory Of(ContinuousDistribution? continuous, DiscreteDistribution? discrete, int n)
    {
        double mean, variance, skewness, excessKurtosis;
        if (continuous is not null)
        {
            (mean, variance, skewness, excessKurtosis) =
                (continuous.Mean, continuous.Variance, continuous.Skewness, continuous.ExcessKurtosis);
        }
        else
        {
            (mean, variance, skewness, excessKurtosis) =
                (discrete!.Mean, discrete.Variance, discrete.Skewness, discrete.ExcessKurtosis);
        }

        var sigma = Math.Sqrt(variance);
        return new Lab03Theory(
            0,
            1,
            skewness / Math.Sqrt(n),
            excessKurtosis / n,
            mean,
            sigma,
            skewness,
            excessKurtosis,
            sigma / Math.Sqrt(n),
            continuous,
            discrete);
    }
}
