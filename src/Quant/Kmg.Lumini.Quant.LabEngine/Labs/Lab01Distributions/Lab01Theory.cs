using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB01's theoretical values for the current parameters (engine v1 LAB01 item 5): the
/// catalogue's mean and variance, the probabilities below and above the histogram's range (item
/// 3), and the distribution for the pdf/pmf overlay - exactly one of <see cref="Continuous"/>
/// and <see cref="Discrete"/> is set. The theoretical standard deviation is
/// <c>sqrt(Variance)</c>, computed by the page.
/// </summary>
/// <param name="Mean">The theoretical mean.</param>
/// <param name="Variance">The theoretical variance.</param>
/// <param name="BelowRangeProbability">The probability below the histogram's range, in [0, 1].</param>
/// <param name="AboveRangeProbability">The probability above the histogram's range, in [0, 1].</param>
/// <param name="Continuous">The continuous distribution, or null for a discrete one.</param>
/// <param name="Discrete">The discrete distribution, or null for a continuous one.</param>
public sealed record Lab01Theory(
    double Mean,
    double Variance,
    double BelowRangeProbability,
    double AboveRangeProbability,
    ContinuousDistribution? Continuous,
    DiscreteDistribution? Discrete);
