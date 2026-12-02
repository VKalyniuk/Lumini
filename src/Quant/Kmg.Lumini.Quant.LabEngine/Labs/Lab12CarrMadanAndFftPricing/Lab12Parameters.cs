using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A typed view of LAB12's <see cref="ParameterValues"/>: the spot S0, the rate r, the volatility
/// sigma, the maturity T, the grid exponent n, the frequency step eta, the damping a, the
/// quadrature and interpolation choices, the number of Monte Carlo paths and the integrand's
/// moneyness K*/S0. Rates and volatilities are fractions, as in the link (DEC-278); nothing is
/// converted. Every parameter always applies.
/// </summary>
public sealed record Lab12Parameters(
    double Spot,
    double Rate,
    double Volatility,
    double Maturity,
    int GridExponent,
    double FrequencyStep,
    double Damping,
    Lab12Quadrature Quadrature,
    Lab12Interpolation Interpolation,
    int Paths,
    double IntegrandMoneyness)
{
    /// <summary>The number of grid nodes, <c>N = 2^n</c>.</summary>
    public int GridSize => 1 << GridExponent;

    /// <summary>
    /// The typed view of <paramref name="values"/>. Throws when a value is not valid
    /// (<see cref="LabDefinition.Violations"/>); every LAB12 parameter applies, so every value is
    /// checked.
    /// </summary>
    public static Lab12Parameters From(ParameterValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var violations = Lab12.Definition.Violations(values);
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB12 parameter values are not valid: {string.Join(", ", violations)}.", nameof(values));
        }

        return new Lab12Parameters(
            values[Lab12.SpotId],
            values[Lab12.RateId],
            values[Lab12.VolatilityId],
            values[Lab12.MaturityId],
            Whole(values, Lab12.GridExponentId),
            values[Lab12.FrequencyStepId],
            values[Lab12.DampingId],
            (Lab12Quadrature)Whole(values, Lab12.QuadratureId),
            (Lab12Interpolation)Whole(values, Lab12.InterpolationId),
            Whole(values, Lab12.PathsId),
            values[Lab12.IntegrandStrikeId]);
    }

    /// <summary>These parameters as <see cref="ParameterValues"/> of <see cref="Lab12.Definition"/>.</summary>
    public ParameterValues ToValues() =>
        Lab12.Definition.Defaults()
            .With(Lab12.SpotId, Spot)
            .With(Lab12.RateId, Rate)
            .With(Lab12.VolatilityId, Volatility)
            .With(Lab12.MaturityId, Maturity)
            .With(Lab12.GridExponentId, GridExponent)
            .With(Lab12.FrequencyStepId, FrequencyStep)
            .With(Lab12.DampingId, Damping)
            .With(Lab12.QuadratureId, (int)Quadrature)
            .With(Lab12.InterpolationId, (int)Interpolation)
            .With(Lab12.PathsId, Paths)
            .With(Lab12.IntegrandStrikeId, IntegrandMoneyness);

    private static int Whole(ParameterValues values, string id)
    {
        var value = values[id];
        if (!double.IsFinite(value) || Math.Floor(value) != value || value < int.MinValue || value > int.MaxValue)
        {
            throw new ArgumentException(
                $"LAB12 parameter '{id}' must be a whole number within the int range, got {value}.", nameof(values));
        }

        return (int)value;
    }
}
