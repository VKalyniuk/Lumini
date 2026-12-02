using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab15ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab15Parameters.From(Lab15.Definition.Defaults());

        parameters.ShouldBe(new Lab15Parameters(
            Tab: Lab15Tab.Smile,
            Spot: 100,
            Rate: 0.03,
            InitialVariance: 0.04,
            LongRunVariance: 0.04,
            MeanReversion: 2,
            VolOfVol: 0.3,
            Correlation: -0.7,
            Maturity: 1,
            CheckMoneyness: 1,
            Paths: Lab15.DefaultPaths,
            StepsPerYear: 252));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab15.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab15Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.TabId, 2)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.TabId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.SpotId, 9.99)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.SpotId, 300.01)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.RateId, -0.021)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.RateId, 0.101)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.InitialVarianceId, 0.0024)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.InitialVarianceId, 0.3)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.LongRunVarianceId, 0)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.LongRunVarianceId, 0.26)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.MeanReversionId, 0.09)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.MeanReversionId, 10.01)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.VolOfVolId, 0)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.VolOfVolId, 1.51)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.CorrelationId, -1)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.CorrelationId, 0.96)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.CorrelationId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.MaturityId, 0.05)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.MaturityId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.MaturityId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.CheckMoneynessId, 0.49)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.CheckMoneynessId, 2.01)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.PathsId, 99)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.PathsId, 20_001)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.PathsId, 150.5)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.StepsId, 11)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.StepsId, 505)));
        Should.Throw<ArgumentException>(() => Lab15Parameters.From(defaults.With(Lab15.StepsId, 100.5)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab15.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab15.TabId, Lab15.Paths)
                .With(Lab15.SpotId, 10)
                .With(Lab15.RateId, -0.02)
                .With(Lab15.InitialVarianceId, 0.0025)
                .With(Lab15.LongRunVarianceId, 0.0025)
                .With(Lab15.MeanReversionId, 0.1)
                .With(Lab15.VolOfVolId, 0.01)
                .With(Lab15.CorrelationId, -0.95)
                .With(Lab15.MaturityId, 0.1)
                .With(Lab15.CheckMoneynessId, 0.5)
                .With(Lab15.PathsId, 100)
                .With(Lab15.StepsId, 12))
            .Append(definition.Defaults()
                .With(Lab15.SpotId, 300)
                .With(Lab15.RateId, 0.10)
                .With(Lab15.InitialVarianceId, 0.25)
                .With(Lab15.LongRunVarianceId, 0.25)
                .With(Lab15.MeanReversionId, 10)
                .With(Lab15.VolOfVolId, 1.5)
                .With(Lab15.CorrelationId, 0.95)
                .With(Lab15.MaturityId, 3)
                .With(Lab15.CheckMoneynessId, 2)
                .With(Lab15.PathsId, 20_000)
                .With(Lab15.StepsId, 504))
            .Append(definition.Defaults()
                .With(Lab15.SpotId, 237.5)
                .With(Lab15.RateId, 1.0 / 3 * 0.1)
                .With(Lab15.CorrelationId, 0));

        foreach (var values in states)
        {
            var parameters = Lab15Parameters.From(values);

            parameters.Tab.ShouldBe((Lab15Tab)(int)values[Lab15.TabId]);
            parameters.ToValues().ShouldBe(values);
            Lab15Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }

    [Fact]
    public void CheckStrike_IsSpotTimesMoneyness()
    {
        var defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

        defaults.CheckStrike.ShouldBe(100);
        (defaults with { Spot = 80, CheckMoneyness = 1.25 }).CheckStrike.ShouldBe(80 * 1.25);
        (defaults with { Spot = 237.5, CheckMoneyness = 0.5 }).CheckStrike.ShouldBe(237.5 * 0.5);
        (defaults with { Spot = 300, CheckMoneyness = 2 }).CheckStrike.ShouldBe(600);
    }
}
