using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab03ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab03Parameters.From(Lab03.Definition.Defaults());

        parameters.ShouldBe(new Lab03Parameters(
            Lab03Distribution.Exponential,
            Mu: 0,
            Sigma: 1,
            A: 0,
            B: 1,
            ExponentialRate: 1,
            PoissonRate: 4,
            Trials: 20,
            Probability: 0.3,
            Observations: 1,
            Replicates: 4_000,
            Lab03Show.Z));
    }

    [Fact]
    public void From_InvalidApplyingValues_Throws()
    {
        var defaults = Lab03.Definition.Defaults();
        var binomial = defaults.With(Lab03.DistributionId, (int)Lab03Distribution.Binomial);

        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ExponentialRateId, 0)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ObservationsId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ObservationsId, 0)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ObservationsId, 501)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ReplicatesId, 0)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ReplicatesId, 20_001)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.DistributionId, 5)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(defaults.With(Lab03.ShowId, 2)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(binomial.With(Lab03.ProbabilityId, 0)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(binomial.With(Lab03.ProbabilityId, 1)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(binomial.With(Lab03.TrialsId, 0)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(
            defaults.With(Lab03.DistributionId, (int)Lab03Distribution.Uniform).With(Lab03.BId, 0.005)));
    }

    [Fact]
    public void From_OverTheProductLimit_Throws()
    {
        var defaults = Lab03.Definition.Defaults();

        Should.Throw<ArgumentException>(() => Lab03Parameters.From(
            defaults.With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 4_001)));
        Should.Throw<ArgumentException>(() => Lab03Parameters.From(
            defaults.With(Lab03.ObservationsId, 101).With(Lab03.ReplicatesId, 20_000)));

        var atTheLimit = Lab03Parameters.From(defaults.With(Lab03.ObservationsId, 100).With(Lab03.ReplicatesId, 20_000));
        atTheLimit.Observations.ShouldBe(100);
        atTheLimit.Replicates.ShouldBe(20_000);
    }

    [Fact]
    public void From_InvalidNonApplyingValues_AreCarriedNotChecked()
    {
        var values = Lab03.Definition.Defaults()
            .With(Lab03.DistributionId, (int)Lab03Distribution.Poisson)
            .With(Lab03.SigmaId, 99)
            .With(Lab03.AId, 3)
            .With(Lab03.BId, -3)
            .With(Lab03.ExponentialRateId, 20)
            .With(Lab03.TrialsId, 500)
            .With(Lab03.ProbabilityId, 0);

        var parameters = Lab03Parameters.From(values);

        parameters.Distribution.ShouldBe(Lab03Distribution.Poisson);
        parameters.Sigma.ShouldBe(99);
        parameters.A.ShouldBe(3);
        parameters.B.ShouldBe(-3);
        parameters.ExponentialRate.ShouldBe(20);
        parameters.Trials.ShouldBe(500);
        parameters.Probability.ShouldBe(0);
        parameters.ToValues().ShouldBe(values);

        var normal = Lab03.Definition.Defaults()
            .With(Lab03.DistributionId, (int)Lab03Distribution.Normal)
            .With(Lab03.PoissonRateId, -1)
            .With(Lab03.ProbabilityId, 1.5);

        var carried = Lab03Parameters.From(normal);

        carried.PoissonRate.ShouldBe(-1);
        carried.Probability.ShouldBe(1.5);
        carried.ToValues().ShouldBe(normal);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab03.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab03.DistributionId, (int)Lab03Distribution.Uniform)
                .With(Lab03.AId, -2.5)
                .With(Lab03.BId, 7.25)
                .With(Lab03.MuId, -3.75)
                .With(Lab03.ObservationsId, 500)
                .With(Lab03.ReplicatesId, 4_000)
                .With(Lab03.ShowId, (int)Lab03Show.Mean))
            .Append(definition.Defaults()
                .With(Lab03.DistributionId, (int)Lab03Distribution.Binomial)
                .With(Lab03.TrialsId, 200)
                .With(Lab03.ProbabilityId, 0.99)
                .With(Lab03.ObservationsId, 100)
                .With(Lab03.ReplicatesId, 20_000));

        foreach (var values in states)
        {
            var parameters = Lab03Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab03Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
