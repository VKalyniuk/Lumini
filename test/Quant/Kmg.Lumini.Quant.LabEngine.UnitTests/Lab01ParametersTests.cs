using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab01ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab01Parameters.From(Lab01.Definition.Defaults());

        parameters.ShouldBe(new Lab01Parameters(
            Lab01Distribution.Normal,
            Mu: 0,
            Sigma: 1,
            A: 0,
            B: 1,
            ExponentialRate: 1,
            PoissonRate: 4,
            Trials: 20,
            Probability: 0.3,
            SampleSize: 5_000,
            Bins: 40,
            Lab01YAxis.Density));
    }

    [Fact]
    public void From_InvalidApplyingValues_Throws()
    {
        var defaults = Lab01.Definition.Defaults();

        Should.Throw<ArgumentException>(() => Lab01Parameters.From(defaults.With(Lab01.SigmaId, 0)));
        Should.Throw<ArgumentException>(() => Lab01Parameters.From(defaults.With(Lab01.SampleSizeId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab01Parameters.From(defaults.With(Lab01.DistributionId, 7)));
        Should.Throw<ArgumentException>(() => Lab01Parameters.From(
            defaults.With(Lab01.DistributionId, (int)Lab01Distribution.Uniform).With(Lab01.BId, 0.005)));
    }

    [Fact]
    public void From_InvalidNonApplyingValues_AreCarriedNotChecked()
    {
        var values = Lab01.Definition.Defaults()
            .With(Lab01.DistributionId, (int)Lab01Distribution.Poisson)
            .With(Lab01.SigmaId, 99)
            .With(Lab01.AId, 3)
            .With(Lab01.BId, -3)
            .With(Lab01.ExponentialRateId, 20)
            .With(Lab01.TrialsId, 500)
            .With(Lab01.BinsId, 3)
            .With(Lab01.YAxisId, 5);

        var parameters = Lab01Parameters.From(values);

        parameters.Distribution.ShouldBe(Lab01Distribution.Poisson);
        parameters.Sigma.ShouldBe(99);
        parameters.A.ShouldBe(3);
        parameters.B.ShouldBe(-3);
        parameters.ExponentialRate.ShouldBe(20);
        parameters.Trials.ShouldBe(500);
        parameters.Bins.ShouldBe(3);
        ((int)parameters.YAxis).ShouldBe(5);
        parameters.ToValues().ShouldBe(values);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab01.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab01.DistributionId, (int)Lab01Distribution.Uniform)
                .With(Lab01.AId, -2.5)
                .With(Lab01.BId, 7.25)
                .With(Lab01.MuId, -3.75)
                .With(Lab01.SampleSizeId, 1));

        foreach (var values in states)
        {
            var parameters = Lab01Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab01Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
