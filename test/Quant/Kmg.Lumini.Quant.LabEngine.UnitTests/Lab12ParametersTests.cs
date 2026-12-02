using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab12ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab12Parameters.From(Lab12.Definition.Defaults());

        parameters.ShouldBe(new Lab12Parameters(
            Spot: 100,
            Rate: 0.03,
            Volatility: 0.2,
            Maturity: 1,
            GridExponent: 12,
            FrequencyStep: 0.25,
            Damping: 1.5,
            Quadrature: Lab12Quadrature.Simpson,
            Interpolation: Lab12Interpolation.Cubic,
            Paths: 50_000,
            IntegrandMoneyness: 1));
        parameters.GridSize.ShouldBe(4_096);
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab12.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab12Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.SpotId, 9.99)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.SpotId, 300.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.SpotId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.RateId, -0.021)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.RateId, 0.101)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.VolatilityId, -0.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.VolatilityId, 1.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.MaturityId, 0.049)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.MaturityId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.GridExponentId, 5)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.GridExponentId, 17)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.GridExponentId, 12.5)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.FrequencyStepId, 0.009)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.FrequencyStepId, 1.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.DampingId, 0)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.DampingId, 5.01)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.DampingId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.QuadratureId, 2)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.QuadratureId, -1)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.InterpolationId, 2)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.InterpolationId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.PathsId, 999)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.PathsId, 200_001)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.PathsId, 1_000.5)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.IntegrandStrikeId, 0.49)));
        Should.Throw<ArgumentException>(() => Lab12Parameters.From(defaults.With(Lab12.IntegrandStrikeId, 2.01)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab12.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab12.SpotId, 10)
                .With(Lab12.RateId, -0.02)
                .With(Lab12.VolatilityId, 0)
                .With(Lab12.MaturityId, 0.05)
                .With(Lab12.GridExponentId, 6)
                .With(Lab12.FrequencyStepId, 0.01)
                .With(Lab12.DampingId, 0.1)
                .With(Lab12.QuadratureId, Lab12.Trapezoid)
                .With(Lab12.InterpolationId, Lab12.Linear)
                .With(Lab12.PathsId, 1_000)
                .With(Lab12.IntegrandStrikeId, 0.5))
            .Append(definition.Defaults()
                .With(Lab12.SpotId, 300)
                .With(Lab12.RateId, 0.1)
                .With(Lab12.VolatilityId, 1)
                .With(Lab12.MaturityId, 3)
                .With(Lab12.GridExponentId, 16)
                .With(Lab12.FrequencyStepId, 1)
                .With(Lab12.DampingId, 5)
                .With(Lab12.PathsId, 200_000)
                .With(Lab12.IntegrandStrikeId, 2))
            .Append(definition.Defaults()
                .With(Lab12.SpotId, 123.456789)
                .With(Lab12.VolatilityId, 1.0 / 3)
                .With(Lab12.InterpolationId, Lab12.Linear));

        foreach (var values in states)
        {
            var parameters = Lab12Parameters.From(values);

            parameters.Quadrature.ShouldBe((Lab12Quadrature)(int)values[Lab12.QuadratureId]);
            parameters.Interpolation.ShouldBe((Lab12Interpolation)(int)values[Lab12.InterpolationId]);
            parameters.ToValues().ShouldBe(values);
            Lab12Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }

    [Fact]
    public void GridSize_IsTwoToTheExponent()
    {
        var defaults = Lab12Parameters.From(Lab12.Definition.Defaults());

        for (var n = 6; n <= 16; n++)
        {
            (defaults with { GridExponent = n }).GridSize.ShouldBe((int)Math.Pow(2, n), $"n {n}");
        }

        (defaults with { GridExponent = 6 }).GridSize.ShouldBe(64);
        (defaults with { GridExponent = 16 }).GridSize.ShouldBe(65_536);
    }
}
