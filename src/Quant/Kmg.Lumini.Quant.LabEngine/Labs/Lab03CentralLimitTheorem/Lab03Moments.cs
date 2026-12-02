namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The mean, standard deviation, skewness and excess kurtosis of LAB03's standardised means, or
/// of its raw means, over the replicates so far (spec Q-013). Each is undefined with its reason:
/// needing 1, 2, 3 or 4 replicates, or <see cref="NoSpread"/> when every value is the same.
/// </summary>
/// <param name="Mean">The sample mean.</param>
/// <param name="StandardDeviation">The sample standard deviation.</param>
/// <param name="Skewness">The adjusted sample skewness G1.</param>
/// <param name="ExcessKurtosis">The adjusted sample excess kurtosis G2.</param>
public sealed record Lab03Moments(Estimate Mean, Estimate StandardDeviation, Estimate Skewness, Estimate ExcessKurtosis)
{
    // The four moments of the values added to moments.
    internal static Lab03Moments Of(RunningMoments moments) =>
        new(moments.Mean, moments.StandardDeviation, moments.Skewness, moments.ExcessKurtosis);

    // The affine image x -> mean + scale * x of these moments (scale > 0): the mean and standard
    // deviation map, the skewness and excess kurtosis are scale-free; each stays undefined with
    // the same reason.
    internal Lab03Moments Affine(double mean, double scale) =>
        new(
            Mean.IsDefined ? Estimate.Of(mean + scale * Mean.Value) : Mean,
            StandardDeviation.IsDefined ? Estimate.Of(scale * StandardDeviation.Value) : StandardDeviation,
            Skewness,
            ExcessKurtosis);
}
