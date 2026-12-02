using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB15's <see cref="ParameterValues"/>: the tab, the spot S0, the rate r, the
/// initial variance v0, the long-run variance theta, the mean reversion kappa, the vol of vol xi,
/// the correlation rho and the longest maturity T; the Paths tab's check moneyness K*/S0, number
/// of paths and steps per year. Rates and variances are fractions, as in the link; nothing is
/// converted. Every parameter always applies.
/// </summary>
public sealed record Lab15Parameters(
    Lab15Tab Tab,
    double Spot,
    double Rate,
    double InitialVariance,
    double LongRunVariance,
    double MeanReversion,
    double VolOfVol,
    double Correlation,
    double Maturity,
    double CheckMoneyness,
    int Paths,
    int StepsPerYear)
{
    /// <summary>The Paths tab's check strike K* = S0 times <see cref="CheckMoneyness"/>.</summary>
    public double CheckStrike => Spot * CheckMoneyness;

    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB15 parameter applies, so every value is
    /// checked.
    /// </summary>
    public static Lab15Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab15.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB15 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab15Parameters(
            (Lab15Tab)Whole(values, Lab15.TabId),
            values[Lab15.SpotId],
            values[Lab15.RateId],
            values[Lab15.InitialVarianceId],
            values[Lab15.LongRunVarianceId],
            values[Lab15.MeanReversionId],
            values[Lab15.VolOfVolId],
            values[Lab15.CorrelationId],
            values[Lab15.MaturityId],
            values[Lab15.CheckMoneynessId],
            Whole(values, Lab15.PathsId),
            Whole(values, Lab15.StepsId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab15.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab15.Definition.Defaults()
            .With(Lab15.TabId, (int)Tab)
            .With(Lab15.SpotId, Spot)
            .With(Lab15.RateId, Rate)
            .With(Lab15.InitialVarianceId, InitialVariance)
            .With(Lab15.LongRunVarianceId, LongRunVariance)
            .With(Lab15.MeanReversionId, MeanReversion)
            .With(Lab15.VolOfVolId, VolOfVol)
            .With(Lab15.CorrelationId, Correlation)
            .With(Lab15.MaturityId, Maturity)
            .With(Lab15.CheckMoneynessId, CheckMoneyness)
            .With(Lab15.PathsId, Paths)
            .With(Lab15.StepsId, StepsPerYear);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB15 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
