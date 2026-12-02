using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab10ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab10Parameters.From(Lab10.Definition.Defaults());

        parameters.ShouldBe(new Lab10Parameters(
            Tab: Lab10Tab.Price,
            Type: OptionType.Call,
            Spot: 100,
            Strike: 100,
            Maturity: 1,
            Rate: 0.03,
            Volatility: 0.2,
            Drift: 0.08,
            Paths: 20_000,
            Measure: Lab10Measure.Q,
            HedgePaths: 100,
            Rebalancing: Lab10Rebalancing.Weekly,
            OwnHedgeVolatility: false,
            HedgeVolatility: 0.2,
            Cost: 0));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab10.Definition.Defaults();
        var own = defaults.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own);

        Should.Throw<ArgumentNullException>(() => Lab10Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.TabId, 3)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.TabId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.TypeId, 2)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.SpotId, 9.99)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.SpotId, 300.01)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.StrikeId, 9.99)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.StrikeId, 300.01)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.MaturityId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.MaturityId, 3.01)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.RateId, -0.0201)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.RateId, 0.1001)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.VolatilityId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.VolatilityId, 1.01)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.VolatilityId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.DriftId, -0.2001)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.DriftId, 0.3001)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.DriftId, double.PositiveInfinity)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.PathsId, 0)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.PathsId, 200_001)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.PathsId, 10.5)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.MeasureId, 2)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.HedgePathsId, 0)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.HedgePathsId, 2_001)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.RebalancingId, 4)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.HedgeVolatilityChoiceId, 2)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(own.With(Lab10.HedgeVolatilityId, 0.0099)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(own.With(Lab10.HedgeVolatilityId, 1.01)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.CostId, -1e-9)));
        Should.Throw<ArgumentException>(() => Lab10Parameters.From(defaults.With(Lab10.CostId, 0.0101)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab10.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab10.TabId, (int)Lab10Tab.MonteCarlo)
                .With(Lab10.TypeId, (int)OptionType.Put)
                .With(Lab10.SpotId, 10)
                .With(Lab10.StrikeId, 300)
                .With(Lab10.MaturityId, 0)
                .With(Lab10.RateId, -0.02)
                .With(Lab10.VolatilityId, 0)
                .With(Lab10.DriftId, -0.2)
                .With(Lab10.PathsId, 1)
                .With(Lab10.MeasureId, (int)Lab10Measure.P)
                .With(Lab10.HedgePathsId, 1)
                .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Daily)
                .With(Lab10.CostId, 0))
            .Append(definition.Defaults()
                .With(Lab10.TabId, (int)Lab10Tab.Hedging)
                .With(Lab10.SpotId, 300)
                .With(Lab10.StrikeId, 10)
                .With(Lab10.MaturityId, 3)
                .With(Lab10.RateId, 0.1)
                .With(Lab10.VolatilityId, 1)
                .With(Lab10.DriftId, 0.3)
                .With(Lab10.PathsId, 200_000)
                .With(Lab10.HedgePathsId, 2_000)
                .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Quarterly)
                .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
                .With(Lab10.HedgeVolatilityId, 0.01)
                .With(Lab10.CostId, 0.01))
            .Append(definition.Defaults()
                .With(Lab10.VolatilityId, 5e-324)
                .With(Lab10.RateId, 0.031)
                .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
                .With(Lab10.HedgeVolatilityId, 1)
                .With(Lab10.CostId, 0.005));

        foreach (var values in states)
        {
            var parameters = Lab10Parameters.From(values);

            parameters.OwnHedgeVolatility.ShouldBe(values[Lab10.HedgeVolatilityChoiceId] == Lab10.Own);
            parameters.ToValues().ShouldBe(values);
            Lab10Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }

        // Under hvol = same a non-default sigmah does not apply: ToValues writes its default.
        var same = definition.Defaults().With(Lab10.HedgeVolatilityId, 0.5);
        var fromSame = Lab10Parameters.From(same);
        fromSame.ToValues().ShouldBe(definition.Defaults());
        Lab10Parameters.From(fromSame.ToValues()).ShouldBe(fromSame);
    }

    [Fact]
    public void From_HedgeVolatilitySame_IsSigma()
    {
        var defaults = Lab10.Definition.Defaults()
            .With(Lab10.VolatilityId, 0.35)
            .With(Lab10.HedgeVolatilityId, 0.6);

        var same = Lab10Parameters.From(defaults);
        same.OwnHedgeVolatility.ShouldBeFalse();
        same.HedgeVolatility.ShouldBe(0.35);

        // sigmah does not apply under same, so even an out-of-range value is not read.
        Lab10Parameters.From(defaults.With(Lab10.HedgeVolatilityId, 5)).HedgeVolatility.ShouldBe(0.35);

        var own = Lab10Parameters.From(defaults.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own));
        own.OwnHedgeVolatility.ShouldBeTrue();
        own.HedgeVolatility.ShouldBe(0.6);
        own.Volatility.ShouldBe(0.35);
    }
}
