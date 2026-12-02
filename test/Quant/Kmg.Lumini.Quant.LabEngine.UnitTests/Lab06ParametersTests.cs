using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab06ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab06Parameters.From(Lab06.Definition.Defaults());

        parameters.ShouldBe(new Lab06Parameters(UpProbability: 0.5, Steps: 500, Paths: 200));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab06.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab06Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.UpProbabilityId, -0.1)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.UpProbabilityId, 1.1)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.UpProbabilityId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.StepsId, 0)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.StepsId, 10_001)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.StepsId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.PathsId, 0)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.PathsId, 5_001)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(defaults.With(Lab06.PathsId, 7.5)));
    }

    [Fact]
    public void From_OverTheProductLimit_Throws()
    {
        var defaults = Lab06.Definition.Defaults();

        Should.Throw<ArgumentException>(() => Lab06Parameters.From(
            defaults.With(Lab06.StepsId, 10_000).With(Lab06.PathsId, 501)));
        Should.Throw<ArgumentException>(() => Lab06Parameters.From(
            defaults.With(Lab06.StepsId, 1_001).With(Lab06.PathsId, 5_000)));

        var atTheLimit = Lab06Parameters.From(defaults.With(Lab06.StepsId, 1_000).With(Lab06.PathsId, 5_000));
        atTheLimit.Steps.ShouldBe(1_000);
        atTheLimit.Paths.ShouldBe(5_000);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab06.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab06.UpProbabilityId, 0)
                .With(Lab06.StepsId, 1)
                .With(Lab06.PathsId, 1))
            .Append(definition.Defaults()
                .With(Lab06.UpProbabilityId, 1)
                .With(Lab06.StepsId, 10_000)
                .With(Lab06.PathsId, 500))
            .Append(definition.Defaults()
                .With(Lab06.UpProbabilityId, 0.37)
                .With(Lab06.StepsId, 1_000)
                .With(Lab06.PathsId, 5_000));

        foreach (var values in states)
        {
            var parameters = Lab06Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab06Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
