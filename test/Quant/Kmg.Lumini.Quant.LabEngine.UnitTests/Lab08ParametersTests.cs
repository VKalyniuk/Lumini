using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab08ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab08Parameters.From(Lab08.Definition.Defaults());

        parameters.ShouldBe(new Lab08Parameters(
            InitialPrice: 100,
            Volatility: 20,
            Drift: 0,
            Horizon: 1,
            Steps: 250,
            Paths: 400,
            ShowGbm: false,
            ShowIncrements: false));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab08.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab08Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.InitialPriceId, -0.1)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.InitialPriceId, 200.1)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.InitialPriceId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.VolatilityId, 0.49)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.VolatilityId, 50.1)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.DriftId, -50.1)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.DriftId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.HorizonId, 0.09)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.HorizonId, 5.01)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.StepsId, 9)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.StepsId, 1_001)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.StepsId, 25.5)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.PathsId, 0)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.PathsId, 5_001)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.PathsId, 7.5)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.GbmId, 2)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.GbmId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.IncrementsId, -1)));
        Should.Throw<ArgumentException>(() => Lab08Parameters.From(defaults.With(Lab08.IncrementsId, 0.5)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab08.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab08.InitialPriceId, 0)
                .With(Lab08.VolatilityId, 0.5)
                .With(Lab08.DriftId, -50)
                .With(Lab08.HorizonId, 0.1)
                .With(Lab08.StepsId, 10)
                .With(Lab08.PathsId, 1))
            .Append(definition.Defaults()
                .With(Lab08.InitialPriceId, 200)
                .With(Lab08.VolatilityId, 50)
                .With(Lab08.DriftId, 50)
                .With(Lab08.HorizonId, 5)
                .With(Lab08.StepsId, 1_000)
                .With(Lab08.PathsId, 5_000)
                .With(Lab08.GbmId, Lab08.On)
                .With(Lab08.IncrementsId, Lab08.On))
            .Append(definition.Defaults()
                .With(Lab08.InitialPriceId, 1e-310)
                .With(Lab08.DriftId, 12.345)
                .With(Lab08.IncrementsId, Lab08.On));

        foreach (var values in states)
        {
            var parameters = Lab08Parameters.From(values);

            parameters.ShowGbm.ShouldBe(values[Lab08.GbmId] == Lab08.On);
            parameters.ShowIncrements.ShouldBe(values[Lab08.IncrementsId] == Lab08.On);
            parameters.ToValues().ShouldBe(values);
            Lab08Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
