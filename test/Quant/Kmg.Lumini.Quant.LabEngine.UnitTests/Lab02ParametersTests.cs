using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab02ParametersTests
{
    [Fact]
    public void From_Defaults_IsTheTypedDefaults()
    {
        var parameters = Lab02Parameters.From(Lab02.Definition.Defaults());

        parameters.ShouldBe(new Lab02Parameters(
            Lab02Distribution.Exponential,
            Mu: 0,
            Sigma: 1,
            A: 0,
            B: 1,
            ExponentialRate: 1,
            PoissonRate: 4,
            Trials: 20,
            Probability: 0.3,
            CauchyLocation: 0,
            CauchyScale: 1,
            Observations: 2_000,
            Sequences: 5,
            Lab02XAxis.Log,
            ShowBand: true));
    }

    [Fact]
    public void From_InvalidApplyingValues_Throws()
    {
        var defaults = Lab02.Definition.Defaults();
        var cauchy = defaults.With(Lab02.DistributionId, (int)Lab02Distribution.Cauchy);

        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.ExponentialRateId, 0)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.ObservationsId, 2.5)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.SequencesId, 51)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.SequencesId, 0)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.DistributionId, 6)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.XAxisId, 2)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(defaults.With(Lab02.BandId, 2)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(cauchy.With(Lab02.CauchyScaleId, 0.05)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(cauchy.With(Lab02.CauchyLocationId, 5.5)));
        Should.Throw<ArgumentException>(() => Lab02Parameters.From(
            defaults.With(Lab02.DistributionId, (int)Lab02Distribution.Uniform).With(Lab02.BId, 0.005)));
    }

    [Fact]
    public void From_InvalidNonApplyingValues_AreCarriedNotChecked()
    {
        var values = Lab02.Definition.Defaults()
            .With(Lab02.DistributionId, (int)Lab02Distribution.Cauchy)
            .With(Lab02.SigmaId, 99)
            .With(Lab02.AId, 3)
            .With(Lab02.BId, -3)
            .With(Lab02.ExponentialRateId, 20)
            .With(Lab02.TrialsId, 500)
            .With(Lab02.PoissonRateId, -1)
            .With(Lab02.BandId, 1);

        var parameters = Lab02Parameters.From(values);

        parameters.Distribution.ShouldBe(Lab02Distribution.Cauchy);
        parameters.Sigma.ShouldBe(99);
        parameters.A.ShouldBe(3);
        parameters.B.ShouldBe(-3);
        parameters.ExponentialRate.ShouldBe(20);
        parameters.Trials.ShouldBe(500);
        parameters.PoissonRate.ShouldBe(-1);
        parameters.ShowBand.ShouldBeFalse();
        parameters.ToValues().ShouldBe(values);

        var normal = Lab02.Definition.Defaults()
            .With(Lab02.DistributionId, (int)Lab02Distribution.Normal)
            .With(Lab02.CauchyLocationId, 40)
            .With(Lab02.CauchyScaleId, -2);

        var carried = Lab02Parameters.From(normal);

        carried.CauchyLocation.ShouldBe(40);
        carried.CauchyScale.ShouldBe(-2);
        carried.ToValues().ShouldBe(normal);
    }

    [Fact]
    public void ToValues_From_RoundTrips()
    {
        var definition = Lab02.Definition;
        var states = LabDefinitionInvariants.ReachableStates(definition)
            .Append(definition.Defaults()
                .With(Lab02.DistributionId, (int)Lab02Distribution.Uniform)
                .With(Lab02.AId, -2.5)
                .With(Lab02.BId, 7.25)
                .With(Lab02.MuId, -3.75)
                .With(Lab02.ObservationsId, 1)
                .With(Lab02.SequencesId, 50)
                .With(Lab02.XAxisId, (int)Lab02XAxis.Linear)
                .With(Lab02.BandId, 1))
            .Append(definition.Defaults()
                .With(Lab02.DistributionId, (int)Lab02Distribution.Cauchy)
                .With(Lab02.CauchyLocationId, -4.5)
                .With(Lab02.CauchyScaleId, 0.25)
                .With(Lab02.BandId, 1));

        foreach (var values in states)
        {
            var parameters = Lab02Parameters.From(values);

            parameters.ToValues().ShouldBe(values);
            Lab02Parameters.From(parameters.ToValues()).ShouldBe(parameters);
        }
    }
}
