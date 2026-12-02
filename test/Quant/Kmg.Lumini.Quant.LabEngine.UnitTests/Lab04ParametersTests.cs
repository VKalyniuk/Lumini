using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab04ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab04Parameters.From(Lab04.Definition.Defaults());

        parameters.ShouldBe(new Lab04Parameters(
            Mu: 0,
            Sigma: 1,
            Observations: 10,
            Confidence: 0.95,
            Lab04Method.StudentT,
            Replicates: 200));
    }

    [Fact]
    public void From_InvalidValues_Throws()
    {
        var defaults = Lab04.Definition.Defaults();

        Should.Throw<ArgumentNullException>(() => Lab04Parameters.From(null!));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.MuId, 10.5)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.SigmaId, 0.05)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.SigmaId, double.NaN)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ObservationsId, 1)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ObservationsId, 201)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ObservationsId, 10.5)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ConfidenceId, 0.4999)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ConfidenceId, 1)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.MethodId, 2)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ReplicatesId, 0)));
        Should.Throw<ArgumentException>(() => Lab04Parameters.From(defaults.With(Lab04.ReplicatesId, 2_001)));
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab04.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab04.MuId, -10)
                .With(Lab04.SigmaId, 0.1)
                .With(Lab04.ObservationsId, 2)
                .With(Lab04.ConfidenceId, 0.5)
                .With(Lab04.MethodId, (int)Lab04Method.NaiveZ)
                .With(Lab04.ReplicatesId, 1))
            .Append(definition.Defaults()
                .With(Lab04.MuId, 3.7)
                .With(Lab04.SigmaId, 5)
                .With(Lab04.ObservationsId, 200)
                .With(Lab04.ConfidenceId, 0.999)
                .With(Lab04.ReplicatesId, 2_000));

        foreach (var values in states)
        {
            var parameters = Lab04Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab04Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
