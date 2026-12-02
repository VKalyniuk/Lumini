using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab07ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab07Parameters.From(Lab07.Definition.Defaults());

        parameters.ShouldBe(new Lab07Parameters(
            Points: 20_000,
            Lab07Estimator.HitOrMiss,
            Replicates: 5));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab07.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab07Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.PointsId, 0)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.PointsId, 1_000_001)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.PointsId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.PointsId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.EstimatorId, -1)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.EstimatorId, 2)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.EstimatorId, 0.5)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.ReplicatesId, 0)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.ReplicatesId, 1_001)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(defaults.With(Lab07.ReplicatesId, 7.5)));
    }

    [Fact]
    public void From_OverTheProductLimit_Throws()
    {
        var defaults = Lab07.Definition.Defaults();

        Should.Throw<ArgumentException>(() => Lab07Parameters.From(
            defaults.With(Lab07.PointsId, 1_000_000).With(Lab07.ReplicatesId, 6)));
        Should.Throw<ArgumentException>(() => Lab07Parameters.From(
            defaults.With(Lab07.PointsId, 5_001).With(Lab07.ReplicatesId, 1_000)));

        var atTheLimit = Lab07Parameters.From(defaults.With(Lab07.PointsId, 5_000).With(Lab07.ReplicatesId, 1_000));
        atTheLimit.Points.ShouldBe(5_000);
        atTheLimit.Replicates.ShouldBe(1_000);

        var lonePointsAtTheLimit = Lab07Parameters.From(defaults.With(Lab07.PointsId, 1_000_000));
        lonePointsAtTheLimit.Points.ShouldBe(1_000_000);
        lonePointsAtTheLimit.Replicates.ShouldBe(5);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab07.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab07.PointsId, 1)
                .With(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue)
                .With(Lab07.ReplicatesId, 1))
            .Append(definition.Defaults()
                .With(Lab07.PointsId, 1_000_000)
                .With(Lab07.ReplicatesId, 5))
            .Append(definition.Defaults()
                .With(Lab07.PointsId, 5_000)
                .With(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue)
                .With(Lab07.ReplicatesId, 1_000));

        foreach (var values in states)
        {
            var parameters = Lab07Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab07Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
