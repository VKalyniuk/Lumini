using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab14ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab14Parameters.From(Lab14.Definition.Defaults());

        parameters.ShouldBe(new Lab14Parameters(
            Intercept: 1,
            Slope: 0.8,
            Noise: 1,
            Heteroskedasticity: 0,
            Points: 50,
            TrialIntercept: 0,
            TrialSlope: 0,
            HasExtra: false,
            ExtraX: 5,
            ExtraY: -5,
            ShowSquares: false,
            ShowReverse: false));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab14.Definition.Defaults();
        var on = defaults.With(Lab14.ExtraId, Lab14.On);

        Should.Throw<ArgumentNullException>(() => Lab14Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.InterceptId, -5.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.InterceptId, 5.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.InterceptId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.SlopeId, -3.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.SlopeId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.NoiseId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.NoiseId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.NoiseId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.HeteroskedasticityId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.HeteroskedasticityId, 2.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.PointsId, 2)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.PointsId, 1_001)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.PointsId, 20.5)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.TrialInterceptId, -10.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.TrialInterceptId, 10.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.TrialSlopeId, -5.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.TrialSlopeId, 5.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.ExtraId, 2)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.ExtraId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(on.With(Lab14.ExtraXId, -6.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(on.With(Lab14.ExtraXId, 6.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(on.With(Lab14.ExtraYId, -15.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(on.With(Lab14.ExtraYId, 15.01)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.SquaresId, -1)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.ReverseId, 2)));

        // With the extra point off, xo and yo are not range-checked but must still be finite.
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.ExtraXId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab14Parameters.From(defaults.With(Lab14.ExtraYId, double.NegativeInfinity)));
    }

    [Fact]
    public void Lab14Parameters_ExtraOff_CarriesExtraPointValues()
    {
        // xo and yo do not apply with the extra point off: carried unchecked, so switching it back
        // on restores them (DEC-29); the engine reads them only when HasExtra.
        var off = Lab14.Definition.Defaults()
            .With(Lab14.ExtraXId, 7)
            .With(Lab14.ExtraYId, -40);

        var parameters = Lab14Parameters.From(off);

        parameters.HasExtra.ShouldBeFalse();
        parameters.ExtraX.ShouldBe(7);
        parameters.ExtraY.ShouldBe(-40);
        parameters.ToValues().ShouldBe(off);

        var inRange = Lab14.Definition.Defaults()
            .With(Lab14.ExtraXId, -2.5)
            .With(Lab14.ExtraYId, 11);

        var carried = Lab14Parameters.From(inRange);

        carried.HasExtra.ShouldBeFalse();
        (carried.ExtraX, carried.ExtraY).ShouldBe((-2.5, 11));
        Lab14Parameters.From(inRange.With(Lab14.ExtraId, Lab14.On)).ShouldBe(carried with { HasExtra = true });
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab14.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab14.InterceptId, -5)
                .With(Lab14.SlopeId, -3)
                .With(Lab14.NoiseId, 0)
                .With(Lab14.HeteroskedasticityId, 0)
                .With(Lab14.PointsId, 3)
                .With(Lab14.TrialInterceptId, -10)
                .With(Lab14.TrialSlopeId, -5)
                .With(Lab14.ExtraId, Lab14.On)
                .With(Lab14.ExtraXId, -6)
                .With(Lab14.ExtraYId, -15))
            .Append(definition.Defaults()
                .With(Lab14.InterceptId, 5)
                .With(Lab14.SlopeId, 3)
                .With(Lab14.NoiseId, 3)
                .With(Lab14.HeteroskedasticityId, 2)
                .With(Lab14.PointsId, 1_000)
                .With(Lab14.TrialInterceptId, 10)
                .With(Lab14.TrialSlopeId, 5)
                .With(Lab14.ExtraId, Lab14.On)
                .With(Lab14.ExtraXId, 6)
                .With(Lab14.ExtraYId, 15)
                .With(Lab14.SquaresId, Lab14.On)
                .With(Lab14.ReverseId, Lab14.On))
            .Append(definition.Defaults()
                .With(Lab14.NoiseId, 5e-324)
                .With(Lab14.ExtraXId, 100)
                .With(Lab14.ReverseId, Lab14.On));

        foreach (var values in states)
        {
            var parameters = Lab14Parameters.From(values);

            parameters.HasExtra.ShouldBe(values[Lab14.ExtraId] == Lab14.On);
            parameters.ShowSquares.ShouldBe(values[Lab14.SquaresId] == Lab14.On);
            parameters.ShowReverse.ShouldBe(values[Lab14.ReverseId] == Lab14.On);
            parameters.ToValues().ShouldBe(values);
            Lab14Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
