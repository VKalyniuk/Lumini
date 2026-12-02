using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB09's <see cref="ParameterValues"/>: the market's mean excess return m_x and
/// volatility s_x, the studied asset's beta and alpha, the idiosyncratic volatility s_eps, the
/// risk-free rate R_f, all fractions per month, the number of periods n and the raw returns view.
/// Every parameter always applies. <see cref="ShowRaw"/> is <c>raw == 1</c>: choice index 1 is
/// <c>on</c> (<see cref="Lab09.On"/>).
/// </summary>
public sealed record Lab09Parameters(
    double MarketMean,
    double MarketVolatility,
    double Beta,
    double Alpha,
    double IdiosyncraticVolatility,
    double RiskFree,
    int Periods,
    bool ShowRaw)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB09 parameter applies, so every value is
    /// checked, and a view value other than 0 (<c>off</c>) or 1 (<c>on</c>) throws as well.
    /// </summary>
    public static Lab09Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab09.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB09 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab09Parameters(
            values[Lab09.MarketMeanId],
            values[Lab09.MarketVolatilityId],
            values[Lab09.BetaId],
            values[Lab09.AlphaId],
            values[Lab09.IdiosyncraticVolatilityId],
            values[Lab09.RiskFreeId],
            Whole(values, Lab09.PeriodsId),
            OnOff(values, Lab09.RawId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab09.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab09.Definition.Defaults()
            .With(Lab09.MarketMeanId, MarketMean)
            .With(Lab09.MarketVolatilityId, MarketVolatility)
            .With(Lab09.BetaId, Beta)
            .With(Lab09.AlphaId, Alpha)
            .With(Lab09.IdiosyncraticVolatilityId, IdiosyncraticVolatility)
            .With(Lab09.RiskFreeId, RiskFree)
            .With(Lab09.PeriodsId, Periods)
            .With(Lab09.RawId, ShowRaw ? Lab09.On : Lab09.Off);

    private static bool OnOff(ParameterValues values, string id)
    {
        var value = Whole(values, id);
        if (value is not (Lab09.Off or Lab09.On))
        {
            throw new ArgumentException(
                $"LAB09 parameter '{id}' must be 0 (off) or 1 (on), got {value}.", nameof(values));
        }

        return value == Lab09.On;
    }

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB09 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
