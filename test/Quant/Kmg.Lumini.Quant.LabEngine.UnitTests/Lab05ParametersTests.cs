using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab05ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab05Parameters.From(Lab05.Definition.Defaults());

        parameters.ShouldBe(new Lab05Parameters(
            Mu0: 0,
            Mu: 0,
            Sigma: 1,
            Observations: 25,
            Alpha: 0.05,
            Replicates: 1_000,
            FamilySize: 20));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab05.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab05Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.Mu0Id, 5.5)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.MuId, -5.5)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.MuId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.SigmaId, 0.05)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.SigmaId, 5.5)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.ObservationsId, 0)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.ObservationsId, 501)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.ObservationsId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.AlphaId, 0)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.AlphaId, 0.0009)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.AlphaId, 0.6)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.ReplicatesId, 0)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.ReplicatesId, 10_001)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.FamilySizeId, 0)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.FamilySizeId, 101)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(defaults.With(Lab05.FamilySizeId, 7.5)));
    }

    [Fact]
    public void From_OverTheProductLimit_Throws()
    {
        var defaults = Lab05.Definition.Defaults();

        Should.Throw<ArgumentException>(() => Lab05Parameters.From(
            defaults.With(Lab05.ObservationsId, 500).With(Lab05.ReplicatesId, 4_001)));
        Should.Throw<ArgumentException>(() => Lab05Parameters.From(
            defaults.With(Lab05.ObservationsId, 201).With(Lab05.ReplicatesId, 10_000)));

        var atTheLimit = Lab05Parameters.From(defaults.With(Lab05.ObservationsId, 200).With(Lab05.ReplicatesId, 10_000));
        atTheLimit.Observations.ShouldBe(200);
        atTheLimit.Replicates.ShouldBe(10_000);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab05.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab05.Mu0Id, -5)
                .With(Lab05.MuId, 5)
                .With(Lab05.SigmaId, 0.1)
                .With(Lab05.ObservationsId, 1)
                .With(Lab05.AlphaId, 0.001)
                .With(Lab05.ReplicatesId, 1)
                .With(Lab05.FamilySizeId, 1))
            .Append(definition.Defaults()
                .With(Lab05.Mu0Id, 3.7)
                .With(Lab05.MuId, -1.2)
                .With(Lab05.SigmaId, 5)
                .With(Lab05.ObservationsId, 500)
                .With(Lab05.AlphaId, 0.5)
                .With(Lab05.ReplicatesId, 4_000)
                .With(Lab05.FamilySizeId, 100));

        foreach (var values in states)
        {
            var parameters = Lab05Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab05Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
