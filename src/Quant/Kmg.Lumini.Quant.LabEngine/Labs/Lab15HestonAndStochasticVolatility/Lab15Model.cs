namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The model part of LAB15's parameters (spec Q-067 Types): the spot, the rate and the five keys of
/// the variance process. With <see cref="Spot"/> 1.0 it is the grid cache key (Domain 8).
/// </summary>
/// <param name="Spot">The spot S0.</param>
/// <param name="Rate">The rate r, a fraction.</param>
/// <param name="InitialVariance">The initial variance v0.</param>
/// <param name="LongRunVariance">The long-run variance theta.</param>
/// <param name="MeanReversion">The mean-reversion speed kappa.</param>
/// <param name="VolOfVol">The volatility of variance xi.</param>
/// <param name="Correlation">The correlation rho between the spot and the variance.</param>
internal readonly record struct Lab15Model(
    double Spot,
    double Rate,
    double InitialVariance,
    double LongRunVariance,
    double MeanReversion,
    double VolOfVol,
    double Correlation)
{
    /// <summary>The model part of <paramref name="parameters"/>.</summary>
    public static Lab15Model From(Lab15Parameters parameters) =>
        new(
            parameters.Spot,
            parameters.Rate,
            parameters.InitialVariance,
            parameters.LongRunVariance,
            parameters.MeanReversion,
            parameters.VolOfVol,
            parameters.Correlation);

    /// <summary>This model at unit spot, S0 = 1: the grid cache key and the model of every grid value (Domain 8).</summary>
    public Lab15Model AtUnitSpot => this with { Spot = 1.0 };
}
