using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB10's <see cref="ParameterValues"/>: the tab, the option type, the spot S0,
/// the strike K, the maturity T, the rate r, the volatility sigma and the drift mu; tab B's number
/// of paths N and measure; tab C's number of hedged paths M, rebalancing, hedge volatility and
/// cost kappa. Rates, volatilities and the cost are fractions, as in the link (DEC-278); nothing
/// is converted. <see cref="HedgeVolatility"/> is sigma when <see cref="OwnHedgeVolatility"/> is
/// <c>false</c> (<c>hvol = same</c>) and sigma_h when it is <c>true</c> (<c>hvol = own</c>).
/// </summary>
public sealed record Lab10Parameters(
    Lab10Tab Tab,
    OptionType Type,
    double Spot,
    double Strike,
    double Maturity,
    double Rate,
    double Volatility,
    double Drift,
    int Paths,
    Lab10Measure Measure,
    int HedgePaths,
    Lab10Rebalancing Rebalancing,
    bool OwnHedgeVolatility,
    double HedgeVolatility,
    double Cost)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when an applying value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB10 parameter applies except
    /// <c>sigmah</c> under <c>hvol = same</c>, which is not read.
    /// </summary>
    public static Lab10Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab10.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB10 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        var ownHedgeVolatility = Whole(values, Lab10.HedgeVolatilityChoiceId) == Lab10.Own;
        return new Lab10Parameters(
            (Lab10Tab)Whole(values, Lab10.TabId),
            (OptionType)Whole(values, Lab10.TypeId),
            values[Lab10.SpotId],
            values[Lab10.StrikeId],
            values[Lab10.MaturityId],
            values[Lab10.RateId],
            values[Lab10.VolatilityId],
            values[Lab10.DriftId],
            Whole(values, Lab10.PathsId),
            (Lab10Measure)Whole(values, Lab10.MeasureId),
            Whole(values, Lab10.HedgePathsId),
            (Lab10Rebalancing)Whole(values, Lab10.RebalancingId),
            ownHedgeVolatility,
            ownHedgeVolatility ? values[Lab10.HedgeVolatilityId] : values[Lab10.VolatilityId],
            values[Lab10.CostId]);
    }

    /// <summary>
    /// These parameters as <see cref="ParameterValues"/> of <see cref="Lab10.Definition"/>; under
    /// <c>hvol = same</c> <c>sigmah</c> takes its default.
    /// </summary>
    public ParameterValues ToValues()
    {
        var values = Lab10.Definition.Defaults()
            .With(Lab10.TabId, (int)Tab)
            .With(Lab10.TypeId, (int)Type)
            .With(Lab10.SpotId, Spot)
            .With(Lab10.StrikeId, Strike)
            .With(Lab10.MaturityId, Maturity)
            .With(Lab10.RateId, Rate)
            .With(Lab10.VolatilityId, Volatility)
            .With(Lab10.DriftId, Drift)
            .With(Lab10.PathsId, Paths)
            .With(Lab10.MeasureId, (int)Measure)
            .With(Lab10.HedgePathsId, HedgePaths)
            .With(Lab10.RebalancingId, (int)Rebalancing)
            .With(Lab10.HedgeVolatilityChoiceId, OwnHedgeVolatility ? Lab10.Own : Lab10.Same)
            .With(Lab10.CostId, Cost);
        return OwnHedgeVolatility ? values.With(Lab10.HedgeVolatilityId, HedgeVolatility) : values;
    }

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB10 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
