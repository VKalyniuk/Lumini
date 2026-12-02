using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab11ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab11Parameters.From(Lab11.Definition.Defaults());

        parameters.ShouldBe(new Lab11Parameters(
            BaseVolatility: 0.20,
            Skew: -0.3,
            Curvature: 0.1,
            TermSlope: 0,
            Noise: 0,
            Smoothing: 0,
            SliceMaturity: 0.5,
            Surface: Lab11Surface.Recovered));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab11.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab11Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.BaseVolatilityId, 0.049)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.BaseVolatilityId, 0.61)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.BaseVolatilityId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SkewId, -0.51)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SkewId, 0.51)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.CurvatureId, -0.01)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.CurvatureId, 0.51)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.TermSlopeId, -0.31)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.TermSlopeId, 0.51)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.NoiseId, -0.001)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.NoiseId, 0.051)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SmoothingId, -1)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SmoothingId, 10.1)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SmoothingId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SliceMaturityId, 0.01)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SliceMaturityId, 2)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SurfaceId, 5)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SurfaceId, -1)));
        Should.Throw<ArgumentException>(() => Lab11Parameters.From(defaults.With(Lab11.SurfaceId, 1.5)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab11.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab11.BaseVolatilityId, 0.05)
                .With(Lab11.SkewId, -0.5)
                .With(Lab11.CurvatureId, 0)
                .With(Lab11.TermSlopeId, -0.3)
                .With(Lab11.NoiseId, 0)
                .With(Lab11.SmoothingId, 0)
                .With(Lab11.SliceMaturityId, 0.02)
                .With(Lab11.SurfaceId, (int)Lab11Surface.Local))
            .Append(definition.Defaults()
                .With(Lab11.BaseVolatilityId, 0.6)
                .With(Lab11.SkewId, 0.5)
                .With(Lab11.CurvatureId, 0.5)
                .With(Lab11.TermSlopeId, 0.5)
                .With(Lab11.NoiseId, 0.05)
                .With(Lab11.SmoothingId, 10)
                .With(Lab11.SliceMaturityId, 1.98)
                .With(Lab11.SurfaceId, (int)Lab11Surface.Error))
            .Append(definition.Defaults()
                .With(Lab11.BaseVolatilityId, 0.123456789)
                .With(Lab11.SliceMaturityId, 0.77)
                .With(Lab11.SurfaceId, (int)Lab11Surface.Price))
            .Append(definition.Defaults().With(Lab11.SurfaceId, (int)Lab11Surface.Implied));

        foreach (var values in states)
        {
            var parameters = Lab11Parameters.From(values);

            parameters.Surface.ShouldBe((Lab11Surface)(int)values[Lab11.SurfaceId]);
            parameters.ToValues().ShouldBe(values);
            Lab11Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
