using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab09ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab09Parameters.From(Lab09.Definition.Defaults());

        parameters.ShouldBe(new Lab09Parameters(
            MarketMean: 0.006,
            MarketVolatility: 0.045,
            Beta: 1.2,
            Alpha: 0,
            IdiosyncraticVolatility: 0.05,
            RiskFree: 0.0025,
            Periods: 120,
            ShowRaw: false));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab09.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab09Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.MarketMeanId, -0.0201)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.MarketMeanId, 0.0301)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.MarketMeanId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.MarketVolatilityId, 0.0099)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.MarketVolatilityId, 0.1001)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.BetaId, -1.01)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.BetaId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.BetaId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.AlphaId, -0.0201)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.AlphaId, 0.0201)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.IdiosyncraticVolatilityId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.IdiosyncraticVolatilityId, 0.1001)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.RiskFreeId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.RiskFreeId, 0.0101)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.PeriodsId, 2)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.PeriodsId, 2_001)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.PeriodsId, 60.5)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.RawId, 2)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.RawId, -1)));
        Should.Throw<ArgumentException>(() => Lab09Parameters.From(defaults.With(Lab09.RawId, 0.5)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab09.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab09.MarketMeanId, -0.02)
                .With(Lab09.MarketVolatilityId, 0.01)
                .With(Lab09.BetaId, -1)
                .With(Lab09.AlphaId, -0.02)
                .With(Lab09.IdiosyncraticVolatilityId, 0)
                .With(Lab09.RiskFreeId, 0)
                .With(Lab09.PeriodsId, 3))
            .Append(definition.Defaults()
                .With(Lab09.MarketMeanId, 0.03)
                .With(Lab09.MarketVolatilityId, 0.10)
                .With(Lab09.BetaId, 3)
                .With(Lab09.AlphaId, 0.02)
                .With(Lab09.IdiosyncraticVolatilityId, 0.10)
                .With(Lab09.RiskFreeId, 0.01)
                .With(Lab09.PeriodsId, 2_000)
                .With(Lab09.RawId, Lab09.On))
            .Append(definition.Defaults()
                .With(Lab09.IdiosyncraticVolatilityId, 5e-324)
                .With(Lab09.AlphaId, 0.0012345)
                .With(Lab09.RawId, Lab09.On));

        foreach (var values in states)
        {
            var parameters = Lab09Parameters.From(values);

            parameters.ShowRaw.ShouldBe(values[Lab09.RawId] == Lab09.On);
            parameters.ToValues().ShouldBe(values);
            Lab09Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
