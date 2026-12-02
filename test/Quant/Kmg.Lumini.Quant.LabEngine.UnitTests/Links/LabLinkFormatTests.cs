using System.Globalization;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Links;

public class LabLinkFormatTests
{
    private static readonly LabDefinition Definition = Lab01.Definition;
    private static readonly Seed AnySeed = new(0x0000abcdu);

    private static ParameterValues Defaults => Definition.Defaults();

    private static ParameterValues As(Lab01Distribution distribution) =>
        Defaults.With(Lab01.DistributionId, (int)distribution);

    [Fact]
    public void Format_Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Definition, Defaults, Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_NonDefaultApplyingParameters_InDefinitionOrder()
    {
        var values = Defaults
            .With(Lab01.YAxisId, (int)Lab01YAxis.Frequency)
            .With(Lab01.BinsId, 60)
            .With(Lab01.SampleSizeId, 200)
            .With(Lab01.SigmaId, 2)
            .With(Lab01.MuId, -1.5);

        LabLink.Format(Definition, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&mu=-1.5&sigma=2&n=200&bins=60&y=freq");
    }

    [Fact]
    public void Format_NonApplyingParameter_IsNotWritten()
    {
        var values = As(Lab01Distribution.Binomial)
            .With(Lab01.MuId, 3)
            .With(Lab01.BinsId, 60)
            .With(Lab01.ProbabilityId, 0.5);

        LabLink.Format(Definition, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&dist=binom&p=0.5");
    }

    [Fact]
    public void Format_SharedKey_WritesTheApplyingRate()
    {
        var values = Defaults
            .With(Lab01.ExponentialRateId, 2)
            .With(Lab01.PoissonRateId, 20);

        LabLink.Format(Definition, values.With(Lab01.DistributionId, (int)Lab01Distribution.Exponential), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&dist=exp&lambda=2");
        LabLink.Format(Definition, values.With(Lab01.DistributionId, (int)Lab01Distribution.Poisson), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&dist=pois&lambda=20");
    }

    [Fact]
    public void Format_Choice_IsLowercaseString()
    {
        LabLink.Format(Definition, As(Lab01Distribution.Uniform), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&dist=uniform");
        LabLink.Format(Definition, Defaults.With(Lab01.YAxisId, (int)Lab01YAxis.Frequency), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&y=freq");
    }

    [Fact]
    public void Format_ProgressZero_OmitsT()
    {
        LabLink.Format(Definition, Defaults, AnySeed, 0).ShouldNotContain("t=");
    }

    [Fact]
    public void Format_ProgressNonZero_WritesT()
    {
        LabLink.Format(Definition, Defaults.With(Lab01.SampleSizeId, 50), AnySeed, 17)
            .ShouldBe("v=1&s=0000abcd&n=50&t=17");
        LabLink.Format(Definition, Defaults, AnySeed, 5_000).ShouldBe("v=1&s=0000abcd&t=5000");
    }

    [Theory]
    [InlineData(0.1, "0.1")]
    [InlineData(0.30000000000000004, "0.30000000000000004")]
    [InlineData(1.0 / 3.0, "0.3333333333333333")]
    [InlineData(-9.75, "-9.75")]
    [InlineData(1e-5, "1E-05")]
    public void Format_RealValue_IsInvariantShortestRoundTrip(double mu, string expected)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("nl-NL");
        try
        {
            LabLink.Format(Definition, Defaults.With(Lab01.MuId, mu), AnySeed, 0)
                .ShouldBe($"v=1&s=0000abcd&mu={expected}");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Format_NegativeZero_IsZero()
    {
        var values = As(Lab01Distribution.Uniform)
            .With(Lab01.AId, -1)
            .With(Lab01.BId, -0.0);

        LabLink.Format(Definition, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&dist=uniform&a=-1&b=0");
    }

    [Fact]
    public void Format_Values_AreEscaped()
    {
        var lab = new LabDefinition(
            "test",
            "test",
            "item",
            "n",
            [
                new ParameterDefinition("mode", "mode", ParameterKind.Choice, ParameterClass.Structure, 0, 1, 0, ["plain", "a b&c=d+e"], null),
                new ParameterDefinition("n", "n", ParameterKind.Integer, ParameterClass.Size, 1, 10, 5, [], null),
            ],
            [],
            [],
            []);
        var values = lab.Defaults().With("mode", 1);

        var query = LabLink.Format(lab, values, AnySeed, 0);

        query.ShouldBe("v=1&s=0000abcd&mode=a%20b%26c%3Dd%2Be");
        LabLink.Parse(lab, query).Values.ShouldBe(values);
    }

    [Fact]
    public void Format_Lab02Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab02.Definition, Lab02.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab02Cauchy_WritesCauchyKeysAndNoBand()
    {
        var lab02 = Lab02.Definition;
        var values = lab02.Defaults()
            .With(Lab02.DistributionId, (int)Lab02Distribution.Cauchy)
            .With(Lab02.CauchyLocationId, -1.5)
            .With(Lab02.CauchyScaleId, 2)
            .With(Lab02.SequencesId, 12)
            .With(Lab02.BandId, 1)
            .With(Lab02.ExponentialRateId, 3);

        LabLink.Format(lab02, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&dist=cauchy&x0=-1.5&gamma=2&seqs=12");
        LabLink.Format(lab02, values.With(Lab02.DistributionId, (int)Lab02Distribution.Normal), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&dist=normal&seqs=12&band=off");
    }

    [Fact]
    public void Format_Lab03Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab03.Definition, Lab03.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab03ShowMean_WritesShow()
    {
        var lab03 = Lab03.Definition;
        var values = lab03.Defaults().With(Lab03.ShowId, (int)Lab03Show.Mean);

        LabLink.Format(lab03, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&show=mean");
        LabLink.Format(lab03, values.With(Lab03.ObservationsId, 12).With(Lab03.ReplicatesId, 2_000), AnySeed, 2_000)
            .ShouldBe("v=1&s=0000abcd&n=12&reps=2000&show=mean&t=2000");
    }

    [Fact]
    public void Format_Lab03OverTheProductLimit_Throws()
    {
        var lab03 = Lab03.Definition;
        var defaults = lab03.Defaults();

        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab03, defaults.With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 4_001), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab03, defaults.With(Lab03.ObservationsId, 101).With(Lab03.ReplicatesId, 20_000), AnySeed, 0));
        LabLink.Format(lab03, defaults.With(Lab03.ObservationsId, 500).With(Lab03.ReplicatesId, 4_000), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&n=500");
    }

    [Fact]
    public void Format_Lab04Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab04.Definition, Lab04.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab04NaiveZAndConfidence_WritesMethodAndConf()
    {
        var lab04 = Lab04.Definition;
        var values = lab04.Defaults()
            .With(Lab04.MethodId, (int)Lab04Method.NaiveZ)
            .With(Lab04.ConfidenceId, 0.99);

        LabLink.Format(lab04, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&conf=0.99&method=z");
        LabLink.Format(lab04, values.With(Lab04.ObservationsId, 3).With(Lab04.ReplicatesId, 2_000), AnySeed, 2_000)
            .ShouldBe("v=1&s=0000abcd&n=3&conf=0.99&method=z&reps=2000&t=2000");
        LabLink.Format(lab04, lab04.Defaults().With(Lab04.ConfidenceId, 0.5), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&conf=0.5");
        LabLink.Format(lab04, lab04.Defaults().With(Lab04.ConfidenceId, 0.999), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&conf=0.999");
    }

    [Fact]
    public void Format_Lab05Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab05.Definition, Lab05.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab05AlphaAndFamily_WritesThem()
    {
        var lab05 = Lab05.Definition;
        var values = lab05.Defaults()
            .With(Lab05.AlphaId, 0.01)
            .With(Lab05.FamilySizeId, 7);

        LabLink.Format(lab05, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&alpha=0.01&family=7");
        LabLink.Format(
                lab05,
                values.With(Lab05.Mu0Id, -1.2).With(Lab05.MuId, 0.5).With(Lab05.ObservationsId, 4).With(Lab05.ReplicatesId, 300),
                AnySeed,
                300)
            .ShouldBe("v=1&s=0000abcd&mu0=-1.2&mu=0.5&n=4&alpha=0.01&reps=300&family=7&t=300");
        LabLink.Format(lab05, lab05.Defaults().With(Lab05.AlphaId, 0.001), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&alpha=0.001");
        LabLink.Format(lab05, lab05.Defaults().With(Lab05.AlphaId, 0.5), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&alpha=0.5");
    }

    [Fact]
    public void Format_Lab05OverTheProductLimit_Throws()
    {
        var lab05 = Lab05.Definition;
        var defaults = lab05.Defaults();

        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab05, defaults.With(Lab05.ObservationsId, 500).With(Lab05.ReplicatesId, 4_001), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab05, defaults.With(Lab05.ObservationsId, 201).With(Lab05.ReplicatesId, 10_000), AnySeed, 0));
        LabLink.Format(lab05, defaults.With(Lab05.ObservationsId, 500).With(Lab05.ReplicatesId, 4_000), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&n=500&reps=4000");
    }

    [Fact]
    public void Format_Lab06Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab06.Definition, Lab06.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab06PStepsAndPaths_WritesThem()
    {
        var lab06 = Lab06.Definition;
        var values = lab06.Defaults()
            .With(Lab06.UpProbabilityId, 0.55)
            .With(Lab06.StepsId, 200)
            .With(Lab06.PathsId, 300);

        LabLink.Format(lab06, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&p=0.55&steps=200&paths=300");
        LabLink.Format(lab06, values, AnySeed, 200).ShouldBe("v=1&s=0000abcd&p=0.55&steps=200&paths=300&t=200");
        LabLink.Format(lab06, lab06.Defaults().With(Lab06.UpProbabilityId, 0), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&p=0");
        LabLink.Format(lab06, lab06.Defaults().With(Lab06.UpProbabilityId, 1), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&p=1");
    }

    [Fact]
    public void Format_Lab06OverTheProductLimit_Throws()
    {
        var lab06 = Lab06.Definition;
        var defaults = lab06.Defaults();

        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab06, defaults.With(Lab06.StepsId, 10_000).With(Lab06.PathsId, 501), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab06, defaults.With(Lab06.StepsId, 1_001).With(Lab06.PathsId, 5_000), AnySeed, 0));
        LabLink.Format(lab06, defaults.With(Lab06.StepsId, 10_000).With(Lab06.PathsId, 500), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&steps=10000&paths=500");
    }

    [Fact]
    public void Format_Lab07Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab07.Definition, Lab07.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab07EstimatorAndReps_WritesThem()
    {
        var lab07 = Lab07.Definition;
        var values = lab07.Defaults()
            .With(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue)
            .With(Lab07.ReplicatesId, 50);

        LabLink.Format(lab07, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&est=mean&reps=50");
        LabLink.Format(lab07, values.With(Lab07.PointsId, 2_000), AnySeed, 2_000)
            .ShouldBe("v=1&s=0000abcd&n=2000&est=mean&reps=50&t=2000");
        LabLink.Format(lab07, lab07.Defaults().With(Lab07.PointsId, 1_000_000), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&n=1000000");
    }

    [Fact]
    public void Format_Lab07OverTheProductLimit_Throws()
    {
        var lab07 = Lab07.Definition;
        var defaults = lab07.Defaults();

        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab07, defaults.With(Lab07.PointsId, 1_000_000).With(Lab07.ReplicatesId, 6), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(lab07, defaults.With(Lab07.PointsId, 5_001).With(Lab07.ReplicatesId, 1_000), AnySeed, 0));
        LabLink.Format(lab07, defaults.With(Lab07.PointsId, 5_000).With(Lab07.ReplicatesId, 1_000), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&n=5000&reps=1000");
    }

    [Fact]
    public void Format_Lab08Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab08.Definition, Lab08.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab08EveryKey_WritesThem()
    {
        var lab08 = Lab08.Definition;
        var values = lab08.Defaults()
            .With(Lab08.InitialPriceId, 40)
            .With(Lab08.VolatilityId, 5)
            .With(Lab08.DriftId, -20)
            .With(Lab08.HorizonId, 0.25)
            .With(Lab08.StepsId, 500)
            .With(Lab08.PathsId, 1_000)
            .With(Lab08.GbmId, Lab08.On)
            .With(Lab08.IncrementsId, Lab08.On);

        LabLink.Format(lab08, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&s0=40&sigma=5&nu=-20&horizon=0.25&steps=500&paths=1000&gbm=on&incr=on");
        LabLink.Format(lab08, values, AnySeed, 500)
            .ShouldBe("v=1&s=0000abcd&s0=40&sigma=5&nu=-20&horizon=0.25&steps=500&paths=1000&gbm=on&incr=on&t=500");
        LabLink.Format(lab08, lab08.Defaults().With(Lab08.InitialPriceId, 0), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&s0=0");
        LabLink.Format(lab08, lab08.Defaults().With(Lab08.IncrementsId, Lab08.On), AnySeed, 250)
            .ShouldBe("v=1&s=0000abcd&incr=on&t=250");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab08, lab08.Defaults(), AnySeed, 251));
    }

    [Fact]
    public void Format_Lab09Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab09.Definition, Lab09.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab09EveryKey_WritesThem()
    {
        var lab09 = Lab09.Definition;
        var values = lab09.Defaults()
            .With(Lab09.MarketMeanId, 0.01)
            .With(Lab09.MarketVolatilityId, 0.02)
            .With(Lab09.BetaId, -0.5)
            .With(Lab09.AlphaId, 0.005)
            .With(Lab09.IdiosyncraticVolatilityId, 0)
            .With(Lab09.RiskFreeId, 0.001)
            .With(Lab09.PeriodsId, 240)
            .With(Lab09.RawId, Lab09.On);

        LabLink.Format(lab09, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&mx=0.01&sx=0.02&beta=-0.5&alpha=0.005&se=0&rf=0.001&n=240&raw=on");
        LabLink.Format(lab09, values, AnySeed, 240)
            .ShouldBe("v=1&s=0000abcd&mx=0.01&sx=0.02&beta=-0.5&alpha=0.005&se=0&rf=0.001&n=240&raw=on&t=240");
        LabLink.Format(lab09, lab09.Defaults().With(Lab09.AlphaId, -0.02), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&alpha=-0.02");
        LabLink.Format(lab09, lab09.Defaults().With(Lab09.RawId, Lab09.On), AnySeed, 120)
            .ShouldBe("v=1&s=0000abcd&raw=on&t=120");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab09, lab09.Defaults(), AnySeed, 121));
    }

    [Fact]
    public void Format_Lab10Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab10.Definition, Lab10.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab10PriceTab_WritesNoProgress()
    {
        var lab10 = Lab10.Definition;
        var price = lab10.Defaults().With(Lab10.PathsId, 50);

        LabLink.Format(lab10, price, AnySeed, 0).ShouldBe("v=1&s=0000abcd&paths=50");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab10, price, AnySeed, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab10, price, AnySeed, -1));

        // The other tabs write the active tab's progress.
        var monteCarlo = price.With(Lab10.TabId, (int)Lab10Tab.MonteCarlo);
        LabLink.Format(lab10, monteCarlo, AnySeed, 50).ShouldBe("v=1&s=0000abcd&tab=monte-carlo&paths=50&t=50");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab10, monteCarlo, AnySeed, 51));
        var hedging = price.With(Lab10.TabId, (int)Lab10Tab.Hedging);
        LabLink.Format(lab10, hedging, AnySeed, 252).ShouldBe("v=1&s=0000abcd&tab=hedging&paths=50&t=252");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab10, hedging, AnySeed, 253));
    }

    [Fact]
    public void Format_Lab10EveryKey_WritesThemTabFirst()
    {
        var lab10 = Lab10.Definition;
        var values = lab10.Defaults()
            .With(Lab10.TabId, (int)Lab10Tab.Hedging)
            .With(Lab10.TypeId, (int)OptionType.Put)
            .With(Lab10.SpotId, 80)
            .With(Lab10.StrikeId, 120)
            .With(Lab10.MaturityId, 2)
            .With(Lab10.RateId, -0.01)
            .With(Lab10.VolatilityId, 0.35)
            .With(Lab10.DriftId, 0.15)
            .With(Lab10.PathsId, 50)
            .With(Lab10.MeasureId, (int)Lab10Measure.P)
            .With(Lab10.HedgePathsId, 200)
            .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Daily)
            .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
            .With(Lab10.HedgeVolatilityId, 0.3)
            .With(Lab10.CostId, 0.002);

        LabLink.Format(lab10, values, AnySeed, 504).ShouldBe(
            "v=1&s=0000abcd&tab=hedging&type=put&s0=80&strike=120&maturity=2&rate=-0.01&sigma=0.35&mu=0.15"
            + "&paths=50&measure=p&hpaths=200&rebal=daily&hvol=own&sigmah=0.3&cost=0.002&t=504");
        LabLink.Format(lab10, values.With(Lab10.TabId, (int)Lab10Tab.Price), AnySeed, 0).ShouldBe(
            "v=1&s=0000abcd&type=put&s0=80&strike=120&maturity=2&rate=-0.01&sigma=0.35&mu=0.15"
            + "&paths=50&measure=p&hpaths=200&rebal=daily&hvol=own&sigmah=0.3&cost=0.002");
        LabLink.Format(lab10, lab10.Defaults().With(Lab10.RebalancingId, (int)Lab10Rebalancing.Quarterly), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&rebal=quarterly");
        LabLink.Format(lab10, lab10.Defaults().With(Lab10.TabId, (int)Lab10Tab.MonteCarlo), AnySeed, 20_000)
            .ShouldBe("v=1&s=0000abcd&tab=monte-carlo&t=20000");
    }

    [Fact]
    public void Format_Lab10SigmahWithHvolSame_IsNotWritten()
    {
        var lab10 = Lab10.Definition;
        var values = lab10.Defaults().With(Lab10.HedgeVolatilityId, 0.45);

        LabLink.Format(lab10, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd");
        LabLink.Format(lab10, values.With(Lab10.HedgeVolatilityChoiceId, Lab10.Own), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&hvol=own&sigmah=0.45");
        LabLink.Format(lab10, lab10.Defaults().With(Lab10.HedgeVolatilityChoiceId, Lab10.Own), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&hvol=own");
    }

    [Fact]
    public void Format_Lab10FractionValues_RoundTripExactly()
    {
        // Rates, volatilities and the cost are fractions in the link (DEC-278): sigma=0.2 is 20 %.
        var lab10 = Lab10.Definition;
        var values = lab10.Defaults()
            .With(Lab10.RateId, 0.031)
            .With(Lab10.VolatilityId, 0.2)
            .With(Lab10.CostId, 0.005);

        var query = LabLink.Format(lab10, values, AnySeed, 0);
        query.ShouldBe("v=1&s=0000abcd&rate=0.031&cost=0.005");
        LabLink.Parse(lab10, query).Values.ShouldBe(values);

        var parsed = LabLink.Parse(lab10, "rate=0.031&sigma=0.2&cost=0.005").Values;
        parsed[Lab10.RateId].ShouldBe(0.031);
        parsed[Lab10.VolatilityId].ShouldBe(0.2);
        parsed[Lab10.CostId].ShouldBe(0.005);

        var other = values.With(Lab10.VolatilityId, 0.25);
        LabLink.Format(lab10, other, AnySeed, 0).ShouldBe("v=1&s=0000abcd&rate=0.031&sigma=0.25&cost=0.005");
        LabLink.Parse(lab10, LabLink.Format(lab10, other, AnySeed, 0)).Values.ShouldBe(other);
    }

    [Fact]
    public void Format_Lab11Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab11.Definition, Lab11.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
        LabLink.Format(Lab11.Definition, Lab11.Definition.Defaults(), AnySeed, 0).ShouldBe("v=1&s=0000abcd");
    }

    [Fact]
    public void Format_Lab11EveryKey_WritesThemAndNoProgress()
    {
        var lab11 = Lab11.Definition;
        var values = lab11.Defaults()
            .With(Lab11.BaseVolatilityId, 0.35)
            .With(Lab11.SkewId, 0.2)
            .With(Lab11.CurvatureId, 0.3)
            .With(Lab11.TermSlopeId, -0.2)
            .With(Lab11.NoiseId, 0.01)
            .With(Lab11.SmoothingId, 2)
            .With(Lab11.SliceMaturityId, 1.02)
            .With(Lab11.SurfaceId, (int)Lab11Surface.Error);

        // Volatilities are fractions in the link: sigma0=0.35 is 35 %.
        LabLink.Format(lab11, values, AnySeed, 0).ShouldBe(
            "v=1&s=0000abcd&sigma0=0.35&skew=0.2&curv=0.3&slope=-0.2&noise=0.01&smooth=2&tstar=1.02&surface=error");
        LabLink.Format(lab11, lab11.Defaults().With(Lab11.SurfaceId, (int)Lab11Surface.Local), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&surface=local");
        LabLink.Format(lab11, lab11.Defaults().With(Lab11.SurfaceId, (int)Lab11Surface.Price), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&surface=price");
        LabLink.Format(lab11, lab11.Defaults().With(Lab11.SurfaceId, (int)Lab11Surface.Implied), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&surface=implied");
        LabLink.Format(lab11, lab11.Defaults().With(Lab11.TermSlopeId, 0.4), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&slope=0.4");

        // No state has progress: t is never written and any other progress throws.
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab11, values, AnySeed, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab11, values, AnySeed, Lab11Grid.WorkItems));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab11, values, AnySeed, -1));
    }

    [Fact]
    public void Format_Lab12Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab12.Definition, Lab12.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
        LabLink.Format(Lab12.Definition, Lab12.Definition.Defaults(), AnySeed, 0).ShouldBe("v=1&s=0000abcd");
    }

    [Fact]
    public void Format_Lab12EveryKey_WritesThemAndNeverT()
    {
        var lab12 = Lab12.Definition;
        var values = lab12.Defaults()
            .With(Lab12.SpotId, 120)
            .With(Lab12.RateId, -0.015)
            .With(Lab12.VolatilityId, 0.35)
            .With(Lab12.MaturityId, 0.05)
            .With(Lab12.GridExponentId, 14)
            .With(Lab12.FrequencyStepId, 0.1)
            .With(Lab12.DampingId, 0.75)
            .With(Lab12.QuadratureId, Lab12.Trapezoid)
            .With(Lab12.InterpolationId, Lab12.Linear)
            .With(Lab12.PathsId, 1_000)
            .With(Lab12.IntegrandStrikeId, 1.25);

        // Rates and volatilities are fractions in the link: sigma=0.35 is 35 %.
        LabLink.Format(lab12, values, AnySeed, 0).ShouldBe(
            "v=1&s=0000abcd&s0=120&rate=-0.015&sigma=0.35&maturity=0.05&n=14&eta=0.1&damping=0.75"
            + "&quad=trapezoid&interp=linear&paths=1000&kstar=1.25");
        LabLink.Format(lab12, lab12.Defaults().With(Lab12.QuadratureId, Lab12.Trapezoid), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&quad=trapezoid");
        LabLink.Format(lab12, lab12.Defaults().With(Lab12.InterpolationId, Lab12.Linear), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&interp=linear");
        LabLink.Format(lab12, lab12.Defaults().With(Lab12.PathsId, 200_000), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&paths=200000");

        // No state has progress: t is never written and any other progress throws, paths included.
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab12, values, AnySeed, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab12, values, AnySeed, 1_000));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab12, values, AnySeed, -1));
    }

    [Fact]
    public void Format_Lab13Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab13.Definition, Lab13.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
        LabLink.Format(Lab13.Definition, Lab13.Definition.Defaults(), AnySeed, 500).ShouldBe("v=1&s=0000abcd&t=500");
    }

    [Fact]
    public void Format_Lab13EveryKey_WritesThemInTableOrder()
    {
        var lab13 = Lab13.Definition;
        var values = lab13.Defaults()
            .With(Lab13.FamilyId, Lab13.Normal)
            .With(Lab13.CorrelationId, -0.35)
            .With(Lab13.ScaleXId, 2)
            .With(Lab13.ScaleYId, 0.5)
            .With(Lab13.PointsId, 5_000)
            .With(Lab13.SliceCentreId, -1.25)
            .With(Lab13.IndependentId, Lab13.IndependentOn)
            .With(Lab13.EllipseId, Lab13.EllipseOff);

        LabLink.Format(lab13, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&rho=-0.35&sx=2&sy=0.5&n=5000&x0=-1.25&z=on&ellipse=off");
        LabLink.Format(lab13, values, AnySeed, 4_999)
            .ShouldBe("v=1&s=0000abcd&rho=-0.35&sx=2&sy=0.5&n=5000&x0=-1.25&z=on&ellipse=off&t=4999");
        LabLink.Format(lab13, values.With(Lab13.FamilyId, Lab13.StudentT), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&family=student-t&rho=-0.35&sx=2&sy=0.5&n=5000&x0=-1.25");
        LabLink.Format(lab13, lab13.Defaults().With(Lab13.FamilyId, Lab13.Mixture), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&family=mixture");
        LabLink.Format(lab13, lab13.Defaults().With(Lab13.CorrelationId, 0.99), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&rho=0.99");
        LabLink.Format(lab13, lab13.Defaults().With(Lab13.IndependentId, Lab13.IndependentOn), AnySeed, 500)
            .ShouldBe("v=1&s=0000abcd&z=on&t=500");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab13, values.With(Lab13.PointsId, 20), AnySeed, 21));
    }

    [Fact]
    public void Format_Lab13Parabola_OmitsRhoZAndEllipse()
    {
        var lab13 = Lab13.Definition;
        var values = lab13.Defaults()
            .With(Lab13.FamilyId, Lab13.Parabola)
            .With(Lab13.CorrelationId, -0.8)
            .With(Lab13.ScaleYId, 1.5)
            .With(Lab13.IndependentId, Lab13.IndependentOn)
            .With(Lab13.EllipseId, Lab13.EllipseOff);

        LabLink.Format(lab13, values, AnySeed, 0).ShouldBe("v=1&s=0000abcd&family=parabola&sy=1.5");
        LabLink.Format(lab13, lab13.Defaults().With(Lab13.FamilyId, Lab13.Parabola), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&family=parabola");

        // Under the Student t and the mixture rho is written, z and ellipse are not.
        LabLink.Format(lab13, values.With(Lab13.FamilyId, Lab13.Mixture), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&family=mixture&rho=-0.8&sy=1.5");
    }

    [Fact]
    public void Format_Lab14Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab14.Definition, Lab14.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
        LabLink.Format(Lab14.Definition, Lab14.Definition.Defaults(), AnySeed, 50).ShouldBe("v=1&s=0000abcd&t=50");
    }

    [Fact]
    public void Format_Lab14EveryKey_WritesThemInTableOrder()
    {
        var lab14 = Lab14.Definition;
        var values = lab14.Defaults()
            .With(Lab14.InterceptId, -2.5)
            .With(Lab14.SlopeId, -1.75)
            .With(Lab14.NoiseId, 0)
            .With(Lab14.HeteroskedasticityId, 2)
            .With(Lab14.PointsId, 1_000)
            .With(Lab14.TrialInterceptId, 10)
            .With(Lab14.TrialSlopeId, -5)
            .With(Lab14.ExtraId, Lab14.On)
            .With(Lab14.ExtraXId, -6)
            .With(Lab14.ExtraYId, 15)
            .With(Lab14.SquaresId, Lab14.On)
            .With(Lab14.ReverseId, Lab14.On);

        LabLink.Format(lab14, values, AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&b0=-2.5&b1=-1.75&noise=0&h=2&n=1000&c0=10&c1=-5&extra=on&xo=-6&yo=15&squares=on&reverse=on");
        LabLink.Format(lab14, values, AnySeed, 999)
            .ShouldBe("v=1&s=0000abcd&b0=-2.5&b1=-1.75&noise=0&h=2&n=1000&c0=10&c1=-5&extra=on&xo=-6&yo=15&squares=on&reverse=on&t=999");
        LabLink.Format(lab14, lab14.Defaults().With(Lab14.NoiseId, 2.5), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&noise=2.5");
        LabLink.Format(lab14, lab14.Defaults().With(Lab14.ExtraId, Lab14.On), AnySeed, 50)
            .ShouldBe("v=1&s=0000abcd&extra=on&t=50");

        // With extra off, xo and yo do not apply and are never written.
        LabLink.Format(lab14, values.With(Lab14.ExtraId, Lab14.Off), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&b0=-2.5&b1=-1.75&noise=0&h=2&n=1000&c0=10&c1=-5&squares=on&reverse=on");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab14, lab14.Defaults(), AnySeed, 51));
    }

    [Fact]
    public void Format_Lab15Defaults_IsVersionAndSeedOnly()
    {
        LabLink.Format(Lab15.Definition, Lab15.Definition.Defaults(), Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2");
    }

    [Fact]
    public void Format_Lab15EveryKey_WritesThem_TOnlyOnPaths()
    {
        var lab15 = Lab15.Definition;
        var values = lab15.Defaults()
            .With(Lab15.TabId, Lab15.Paths)
            .With(Lab15.SpotId, 80)
            .With(Lab15.RateId, -0.01)
            .With(Lab15.InitialVarianceId, 0.09)
            .With(Lab15.LongRunVarianceId, 0.0025)
            .With(Lab15.MeanReversionId, 8)
            .With(Lab15.VolOfVolId, 1.2)
            .With(Lab15.CorrelationId, 0.6)
            .With(Lab15.MaturityId, 2.5)
            .With(Lab15.CheckMoneynessId, 1.25)
            .With(Lab15.PathsId, 200)
            .With(Lab15.StepsId, 12);

        // Rates and variances are fractions in the link; tab first, then the table order.
        LabLink.Format(lab15, values, AnySeed, 200).ShouldBe(
            "v=1&s=0000abcd&tab=paths&s0=80&rate=-0.01&v0=0.09&theta=0.0025&kappa=8&xi=1.2&rho=0.6"
            + "&maturity=2.5&kstar=1.25&paths=200&steps=12&t=200");
        LabLink.Format(lab15, values, AnySeed, 0).ShouldBe(
            "v=1&s=0000abcd&tab=paths&s0=80&rate=-0.01&v0=0.09&theta=0.0025&kappa=8&xi=1.2&rho=0.6"
            + "&maturity=2.5&kstar=1.25&paths=200&steps=12");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab15, values, AnySeed, 201));

        // The Smile tab has no progress: t is never written, and any other progress throws.
        var smile = values.With(Lab15.TabId, Lab15.Smile);
        LabLink.Format(lab15, smile, AnySeed, 0).ShouldBe(
            "v=1&s=0000abcd&s0=80&rate=-0.01&v0=0.09&theta=0.0025&kappa=8&xi=1.2&rho=0.6"
            + "&maturity=2.5&kstar=1.25&paths=200&steps=12");
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab15, smile, AnySeed, 1));

        LabLink.Format(lab15, lab15.Defaults().With(Lab15.TabId, Lab15.Paths), AnySeed, Lab15.DefaultPaths)
            .ShouldBe($"v=1&s=0000abcd&tab=paths&t={Lab15.DefaultPaths}");
        LabLink.Format(lab15, lab15.Defaults().With(Lab15.CorrelationId, 0), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&rho=0");
    }

    [Fact]
    public void Format_InvalidValuesOrProgress_Throws()
    {
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(Definition, Defaults.With(Lab01.SigmaId, 0), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(Definition, As(Lab01Distribution.Uniform).With(Lab01.BId, 0.005), AnySeed, 0));
        Should.Throw<ArgumentException>(() =>
            LabLink.Format(Definition, Defaults.With(Lab01.SampleSizeId, 10.5), AnySeed, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(Definition, Defaults, AnySeed, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(Definition, Defaults, AnySeed, 5_001));
    }

    private static ParameterValues Mode(int mode) => ModeLab.Definition.Defaults().With(ModeLab.ModeId, mode);

    [Fact]
    public void Format_NoProgress_WritesNoT()
    {
        var lab = ModeLab.Definition;

        LabLink.Format(lab, Mode(ModeLab.None), AnySeed, 0).ShouldBe("v=1&s=0000abcd");
        LabLink.Format(lab, Mode(ModeLab.Bound).With(ModeLab.XId, 0), AnySeed, 0)
            .ShouldBe("v=1&s=0000abcd&mode=bound&x=0");
    }

    [Fact]
    public void Format_NoProgressWithNonZeroProgress_Throws()
    {
        var lab = ModeLab.Definition;

        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab, Mode(ModeLab.None), AnySeed, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab, Mode(ModeLab.None), AnySeed, -1));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            LabLink.Format(lab, Mode(ModeLab.Bound).With(ModeLab.XId, 0), AnySeed, 5));
    }

    [Fact]
    public void Format_Bound_ProgressAboveBound_Throws()
    {
        var lab = ModeLab.Definition;

        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab, Mode(ModeLab.Bound), AnySeed, 253));
        Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab, Mode(ModeLab.Bound), AnySeed, -1));
        Should.Throw<ArgumentOutOfRangeException>(() =>
            LabLink.Format(lab, Mode(ModeLab.Size).With(ModeLab.SizeId, 20), AnySeed, 21));
    }

    [Fact]
    public void Format_Bound_WritesTWithinBound()
    {
        var lab = ModeLab.Definition;

        LabLink.Format(lab, Mode(ModeLab.Bound), AnySeed, 252).ShouldBe("v=1&s=0000abcd&mode=bound&t=252");
        LabLink.Format(lab, Mode(ModeLab.Bound), AnySeed, 0).ShouldBe("v=1&s=0000abcd&mode=bound");
        LabLink.Format(lab, Mode(ModeLab.Size).With(ModeLab.SizeId, 20), AnySeed, 3)
            .ShouldBe("v=1&s=0000abcd&mode=size&n=20&t=3");
    }

    [Fact]
    public void Format_EveryLab01To09Defaults_Unchanged()
    {
        LabDefinition[] labs =
        [
            Lab01.Definition, Lab02.Definition, Lab03.Definition, Lab04.Definition, Lab05.Definition,
            Lab06.Definition, Lab07.Definition, Lab08.Definition, Lab09.Definition,
        ];

        foreach (var lab in labs)
        {
            var defaults = lab.Defaults();
            var size = (int)defaults[lab.SizeParameterId!];

            LabLink.Format(lab, defaults, Seed.Default, 0).ShouldBe("v=1&s=3f9a01c2", lab.Id);
            LabLink.Format(lab, defaults, AnySeed, 1).ShouldBe("v=1&s=0000abcd&t=1", lab.Id);
            LabLink.Format(lab, defaults, AnySeed, size)
                .ShouldBe("v=1&s=0000abcd&t=" + size.ToString(CultureInfo.InvariantCulture), lab.Id);
            Should.Throw<ArgumentOutOfRangeException>(() => LabLink.Format(lab, defaults, AnySeed, size + 1));
        }
    }
}
