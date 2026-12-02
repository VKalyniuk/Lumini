using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB08's <see cref="ParameterValues"/>: the initial price S0, the absolute
/// volatility sigma_abs, the absolute drift nu, the horizon T, the number of steps K, the number
/// of paths M and the two views. Every parameter always applies. <see cref="ShowGbm"/> is
/// <c>gbm == 1</c> and <see cref="ShowIncrements"/> is <c>incr == 1</c>: choice index 1 is
/// <c>on</c> (<see cref="Lab08.On"/>).
/// </summary>
public sealed record Lab08Parameters(
    double InitialPrice,
    double Volatility,
    double Drift,
    double Horizon,
    int Steps,
    int Paths,
    bool ShowGbm,
    bool ShowIncrements)
{
    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB08 parameter applies, so every value is
    /// checked, and a view value other than 0 (<c>off</c>) or 1 (<c>on</c>) throws as well.
    /// </summary>
    public static Lab08Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab08.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB08 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab08Parameters(
            values[Lab08.InitialPriceId],
            values[Lab08.VolatilityId],
            values[Lab08.DriftId],
            values[Lab08.HorizonId],
            Whole(values, Lab08.StepsId),
            Whole(values, Lab08.PathsId),
            OnOff(values, Lab08.GbmId),
            OnOff(values, Lab08.IncrementsId));
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab08.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab08.Definition.Defaults()
            .With(Lab08.InitialPriceId, InitialPrice)
            .With(Lab08.VolatilityId, Volatility)
            .With(Lab08.DriftId, Drift)
            .With(Lab08.HorizonId, Horizon)
            .With(Lab08.StepsId, Steps)
            .With(Lab08.PathsId, Paths)
            .With(Lab08.GbmId, ShowGbm ? Lab08.On : Lab08.Off)
            .With(Lab08.IncrementsId, ShowIncrements ? Lab08.On : Lab08.Off);

    private static bool OnOff(ParameterValues values, string id)
    {
        var value = Whole(values, id);
        if (value is not (Lab08.Off or Lab08.On))
        {
            throw new ArgumentException(
                $"LAB08 parameter '{id}' must be 0 (off) or 1 (on), got {value}.", nameof(values));
        }

        return value == Lab08.On;
    }

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB08 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
