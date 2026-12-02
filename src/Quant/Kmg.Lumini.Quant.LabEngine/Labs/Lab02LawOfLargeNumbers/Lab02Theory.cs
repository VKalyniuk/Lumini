using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB02's theoretical values for the current parameters (engine v1 LAB02 item 5): the
/// <c>Mean</c> and <c>sqrt(Variance)</c> of the current catalogue distribution. Both are
/// undefined with <see cref="NoFiniteMean"/> for Cauchy.
/// </summary>
/// <param name="Mean">The theoretical mean <c>E[X]</c>.</param>
/// <param name="StandardDeviation">The theoretical standard deviation <c>sigma</c>.</param>
public sealed record Lab02Theory(Estimate Mean, Estimate StandardDeviation)
{
    private static readonly Estimate NoMean = Estimate.Undefined(new NoFiniteMean());

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run (spec Q-010; Q-011, DEC-54):
    /// equal to the <see cref="Lab02Snapshot.Theory"/> of any run with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public static Lab02Theory For(Lab02Parameters parameters)
    {
        var (continuous, discrete, _) = Lab02Run.CreateDistribution(parameters);
        return Of(continuous, discrete);
    }

    // The theory of the current catalogue distribution, one of the two set or neither (Cauchy);
    // Lab02Run's snapshots build theirs here too, so both are equal by construction.
    internal static Lab02Theory Of(ContinuousDistribution? continuous, DiscreteDistribution? discrete)
    {
        if (continuous is not null)
        {
            return new Lab02Theory(Estimate.Of(continuous.Mean), Estimate.Of(Math.Sqrt(continuous.Variance)));
        }

        if (discrete is not null)
        {
            return new Lab02Theory(Estimate.Of(discrete.Mean), Estimate.Of(Math.Sqrt(discrete.Variance)));
        }

        return new Lab02Theory(NoMean, NoMean);
    }
}
