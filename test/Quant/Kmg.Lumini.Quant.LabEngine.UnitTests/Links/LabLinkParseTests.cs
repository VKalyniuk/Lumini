using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.LabEngine.Links;
using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Links;

public class LabLinkParseTests
{
    private static readonly LabDefinition Definition = Lab01.Definition;

    private static ParameterValues Defaults => Definition.Defaults();

    private static LinkParseResult Parse(string? query) => LabLink.Parse(Definition, query);

    public static TheoryData<int, double, double, double, double> RoundTripCases => new()
    {
        // dist, first model value, second model value, n, progress
        { (int)Lab01Distribution.Normal, -3.25, 0.05, 100_000, 100_000 },
        { (int)Lab01Distribution.Uniform, 0.1, 0.11, 1, 1 },
        { (int)Lab01Distribution.Exponential, 4.9, 0, 50, 0 },
        { (int)Lab01Distribution.Binomial, 200, 0, 5_000, 2_500 },
        { (int)Lab01Distribution.Poisson, 50, 0, 7, 3 },
    };

    [Theory]
    [MemberData(nameof(RoundTripCases))]
    public void Parse_FormattedLink_RoundTripsOnApplyingParametersWithNoRejectedKey(
        int distribution, double first, double second, double size, double progress)
    {
        var values = Defaults
            .With(Lab01.DistributionId, distribution)
            .With(Lab01.SampleSizeId, size)
            .With(Lab01.MuId, 7) // does not apply unless Normal, which overwrites it below
            .With(Lab01.PoissonRateId, 33); // does not apply unless Poisson, which overwrites it below
        values = (Lab01Distribution)distribution switch
        {
            Lab01Distribution.Normal => values.With(Lab01.MuId, first).With(Lab01.SigmaId, second)
                .With(Lab01.BinsId, 100).With(Lab01.YAxisId, (int)Lab01YAxis.Frequency),
            Lab01Distribution.Uniform => values.With(Lab01.AId, first).With(Lab01.BId, second).With(Lab01.BinsId, 10),
            Lab01Distribution.Exponential => values.With(Lab01.ExponentialRateId, first),
            Lab01Distribution.Binomial => values.With(Lab01.TrialsId, first).With(Lab01.ProbabilityId, second),
            _ => values.With(Lab01.PoissonRateId, first),
        };
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(Definition, values, seed, (int)progress);
        var result = Parse(query);

        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        foreach (var parameter in Definition.Parameters)
        {
            var expected = Definition.Applies(parameter.Id, values) ? values[parameter.Id] : parameter.Default;
            result.Values[parameter.Id].ShouldBe(expected, parameter.Id);
        }

        LabLink.Format(Definition, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("?")]
    public void Parse_NullOrEmptyQuery_IsDefaultsDefaultSeedProgressZero(string? query)
    {
        var result = Parse(query);

        result.Values.ShouldBe(Defaults);
        result.Seed.ShouldBe(Seed.Default);
        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        result.LinkEngineVersion.ShouldBeNull();
    }

    [Fact]
    public void Parse_LeadingQuestionMark_IsAccepted()
    {
        var result = Parse("?v=1&s=0000abcd&mu=2&t=5");

        result.Seed.ShouldBe(new Seed(0x0000abcdu));
        result.Values[Lab01.MuId].ShouldBe(2);
        result.Progress.ShouldBe(5);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_PercentEncodedValue_IsDecoded()
    {
        var result = Parse("mu=%2D1%2E5&sigma=2%65-1&dist=%6Eormal&bins=+20");

        result.Values[Lab01.MuId].ShouldBe(-1.5);
        result.Values[Lab01.SigmaId].ShouldBe(0.2);
        result.Values[Lab01.BinsId].ShouldBe(20);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_KeyWithoutValue_IsRejected()
    {
        var result = Parse("mu&sigma=&s");

        result.Values.ShouldBe(Defaults);
        result.Seed.ShouldBe(Seed.Default);
        result.RejectedKeys.ShouldBe(["mu", "sigma", "s"]);
    }

    [Fact]
    public void Parse_UnknownKey_IsIgnoredSilently()
    {
        var result = Parse("utm_source=x&r=3&&=5&mu=1");

        result.Values.ShouldBe(Defaults.With(Lab01.MuId, 1));
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_KeyDifferentCase_IsIgnoredSilently()
    {
        var result = Parse("MU=2&Dist=uniform&S=00000001&T=4");

        result.Values.ShouldBe(Defaults);
        result.Seed.ShouldBe(Seed.Default);
        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_NonApplyingKey_IsIgnoredSilently()
    {
        var result = Parse("dist=binom&mu=50&bins=500&y=nonsense&a=3&m=10");

        result.Values.ShouldBe(Defaults
            .With(Lab01.DistributionId, (int)Lab01Distribution.Binomial)
            .With(Lab01.TrialsId, 10));
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_DuplicateKey_FirstWinsEvenIfInvalid()
    {
        var valid = Parse("mu=2&mu=3");
        valid.Values[Lab01.MuId].ShouldBe(2);
        valid.RejectedKeys.ShouldBeEmpty();

        var invalid = Parse("mu=x&mu=3&mu=y");
        invalid.Values[Lab01.MuId].ShouldBe(0);
        invalid.RejectedKeys.ShouldBe(["mu"]);
    }

    [Fact]
    public void Parse_ChoiceValueAnyCase_IsAccepted()
    {
        var result = Parse("dist=UniForm&y=FREQ");

        result.Values[Lab01.DistributionId].ShouldBe((int)Lab01Distribution.Uniform);
        result.Values[Lab01.YAxisId].ShouldBe((int)Lab01YAxis.Frequency);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_SharedKeyLambda_ReadsAgainstTheApplyingDistribution()
    {
        var exponential = Parse("dist=exp&lambda=20");
        exponential.Values[Lab01.ExponentialRateId].ShouldBe(1);
        exponential.Values[Lab01.PoissonRateId].ShouldBe(4);
        exponential.RejectedKeys.ShouldBe(["lambda"]);

        var poisson = Parse("lambda=20&dist=pois");
        poisson.Values[Lab01.PoissonRateId].ShouldBe(20);
        poisson.Values[Lab01.ExponentialRateId].ShouldBe(1);
        poisson.RejectedKeys.ShouldBeEmpty();

        var normal = Parse("lambda=20");
        normal.Values.ShouldBe(Defaults);
        normal.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("sigma=0.01", "sigma")]
    [InlineData("mu=10.5", "mu")]
    [InlineData("n=0", "n")]
    [InlineData("n=100001", "n")]
    [InlineData("bins=101", "bins")]
    [InlineData("mu=1e400", "mu")]
    public void Parse_OutOfRangeValue_FallsBackToDefaultAndIsRejected(string query, string key)
    {
        var result = Parse(query);

        result.Values.ShouldBe(Defaults);
        result.RejectedKeys.ShouldBe([key]);
    }

    [Theory]
    [InlineData("mu=abc")]
    [InlineData("mu=NaN")]
    [InlineData("mu=Infinity")]
    [InlineData("mu=1,5")]
    [InlineData("mu=0x10")]
    [InlineData("dist=gamma")]
    [InlineData("dist=1")]
    public void Parse_NotANumber_FallsBackToDefaultAndIsRejected(string query)
    {
        var result = Parse(query);

        result.Values.ShouldBe(Defaults);
        result.RejectedKeys.Count.ShouldBe(1);
    }

    [Fact]
    public void Parse_FractionalInteger_IsRejected()
    {
        var result = Parse("n=10.5&bins=2e1");

        result.Values[Lab01.SampleSizeId].ShouldBe(5_000);
        result.Values[Lab01.BinsId].ShouldBe(20);
        result.RejectedKeys.ShouldBe(["n"]);
    }

    [Fact]
    public void Parse_ConstraintViolatedBothFromQuery_ResetsBothAndRejectsBoth()
    {
        var result = Parse("dist=uniform&b=2&a=1.995");

        result.Values[Lab01.AId].ShouldBe(0);
        result.Values[Lab01.BId].ShouldBe(1);
        result.RejectedKeys.ShouldBe(["b", "a"]);
    }

    [Fact]
    public void Parse_ConstraintViolatedWithOneEndFromQuery_RejectsOnlyThatKey()
    {
        var upper = Parse("dist=uniform&b=-1");
        upper.Values[Lab01.AId].ShouldBe(0);
        upper.Values[Lab01.BId].ShouldBe(1);
        upper.RejectedKeys.ShouldBe(["b"]);

        var lower = Parse("dist=uniform&a=5&b=x");
        lower.Values[Lab01.AId].ShouldBe(0);
        lower.Values[Lab01.BId].ShouldBe(1);
        lower.RejectedKeys.ShouldBe(["a", "b"]);

        var exact = Parse("dist=uniform&a=0.99");
        exact.Values[Lab01.AId].ShouldBe(0.99);
        exact.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("s=xyz")]
    [InlineData("s=123456789")]
    [InlineData("s=-1")]
    [InlineData("s=")]
    public void Parse_InvalidSeed_IsDefaultSeedAndRejected(string query)
    {
        var result = Parse(query);

        result.Seed.ShouldBe(Seed.Default);
        result.RejectedKeys.ShouldBe(["s"]);
    }

    [Fact]
    public void Parse_OtherEngineVersion_FlagsDifferenceAndKeepsValues()
    {
        var result = Parse("v=2&s=00000010&mu=3&t=9");

        result.EngineVersionDiffers.ShouldBeTrue();
        result.Seed.ShouldBe(new Seed(0x10u));
        result.Values[Lab01.MuId].ShouldBe(3);
        result.Progress.ShouldBe(9);
        result.RejectedKeys.ShouldBeEmpty();

        Parse("v=1").EngineVersionDiffers.ShouldBeFalse();
        Parse("v=01").EngineVersionDiffers.ShouldBeFalse();
    }

    [Fact]
    public void Parse_OtherEngineVersion_ReportsTheLinkVersion()
    {
        Parse("v=2").LinkEngineVersion.ShouldBe(2);
        Parse("v=1").LinkEngineVersion.ShouldBe(1);
        Parse("s=00000001").LinkEngineVersion.ShouldBeNull();
        Parse("v=x").LinkEngineVersion.ShouldBeNull();
        Parse("v=99999999999").LinkEngineVersion.ShouldBeNull();
    }

    [Theory]
    [InlineData("v=x")]
    [InlineData("v=-1")]
    [InlineData("v=+2")]
    [InlineData("v=1.0")]
    [InlineData("v=%201")]
    [InlineData("v=")]
    [InlineData("v=99999999999")]
    public void Parse_MalformedVersion_IsRejectedAndReadAsCurrent(string query)
    {
        var result = Parse(query + "&mu=2");

        result.EngineVersionDiffers.ShouldBeFalse();
        result.LinkEngineVersion.ShouldBeNull();
        result.Values[Lab01.MuId].ShouldBe(2);
        result.RejectedKeys.ShouldBe(["v"]);
    }

    [Theory]
    [InlineData("t=-1")]
    [InlineData("t=+5")]
    [InlineData("t=1e3")]
    [InlineData("t=2.0")]
    [InlineData("t=2147483648")]
    [InlineData("t=abc")]
    [InlineData("t=")]
    public void Parse_ProgressWithSignOrExponentOrOverflow_IsZeroAndRejected(string query)
    {
        var result = Parse(query);

        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBe(["t"]);
    }

    [Fact]
    public void Parse_ProgressAboveSampleSize_IsKeptForTheCallerToClamp()
    {
        var result = Parse("n=50&t=2147483647");

        result.Progress.ShouldBe(int.MaxValue);
        result.Values[Lab01.SampleSizeId].ShouldBe(50);
        result.RejectedKeys.ShouldBeEmpty();
    }

    public static TheoryData<int, double, double, double, double, double> Lab02RoundTripCases => new()
    {
        // dist, first model value, second model value, n, seqs, progress
        { (int)Lab02Distribution.Normal, -3.25, 0.05, 100_000, 50, 100_000 },
        { (int)Lab02Distribution.Uniform, 9.99, 10, 1, 1, 1 },
        { (int)Lab02Distribution.Exponential, 4.9, 0, 50, 5, 0 },
        { (int)Lab02Distribution.Binomial, 200, 1, 2_000, 7, 1_000 },
        { (int)Lab02Distribution.Poisson, 50, 0, 7, 2, 3 },
        { (int)Lab02Distribution.Cauchy, -5, 0.1, 2_000, 5, 2_000 },
    };

    [Theory]
    [MemberData(nameof(Lab02RoundTripCases))]
    public void Parse_Lab02FormattedLink_RoundTripsOnApplyingParametersWithNoRejectedKey(
        int distribution, double first, double second, double size, double sequences, double progress)
    {
        var lab02 = Lab02.Definition;
        var values = lab02.Defaults()
            .With(Lab02.DistributionId, distribution)
            .With(Lab02.ObservationsId, size)
            .With(Lab02.SequencesId, sequences)
            .With(Lab02.XAxisId, (int)Lab02XAxis.Linear)
            .With(Lab02.BandId, 1)
            .With(Lab02.MuId, 7) // does not apply unless Normal, which overwrites it below
            .With(Lab02.CauchyScaleId, 4); // does not apply unless Cauchy, which overwrites it below
        values = (Lab02Distribution)distribution switch
        {
            Lab02Distribution.Normal => values.With(Lab02.MuId, first).With(Lab02.SigmaId, second),
            Lab02Distribution.Uniform => values.With(Lab02.AId, first).With(Lab02.BId, second),
            Lab02Distribution.Exponential => values.With(Lab02.ExponentialRateId, first),
            Lab02Distribution.Binomial => values.With(Lab02.TrialsId, first).With(Lab02.ProbabilityId, second),
            Lab02Distribution.Poisson => values.With(Lab02.PoissonRateId, first),
            _ => values.With(Lab02.CauchyLocationId, first).With(Lab02.CauchyScaleId, second),
        };
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab02, values, seed, (int)progress);
        var result = LabLink.Parse(lab02, query);

        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        foreach (var parameter in lab02.Parameters)
        {
            var expected = lab02.Applies(parameter.Id, values) ? values[parameter.Id] : parameter.Default;
            result.Values[parameter.Id].ShouldBe(expected, parameter.Id);
        }

        LabLink.Format(lab02, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Fact]
    public void Parse_Lab02BinomialTrialsAndSequences_AreDistinctKeys()
    {
        var lab02 = Lab02.Definition;

        var binomial = LabLink.Parse(lab02, "dist=binom&m=50&seqs=7");
        binomial.Values.ShouldBe(lab02.Defaults()
            .With(Lab02.DistributionId, (int)Lab02Distribution.Binomial)
            .With(Lab02.TrialsId, 50)
            .With(Lab02.SequencesId, 7));
        binomial.RejectedKeys.ShouldBeEmpty();

        // m is the Binomial trials, never M: it does not apply under Exponential, while seqs does.
        var exponential = LabLink.Parse(lab02, "m=50&seqs=7");
        exponential.Values.ShouldBe(lab02.Defaults().With(Lab02.SequencesId, 7));
        exponential.RejectedKeys.ShouldBeEmpty();

        var outOfRange = LabLink.Parse(lab02, "dist=binom&m=51&seqs=51");
        outOfRange.Values[Lab02.TrialsId].ShouldBe(51);
        outOfRange.Values[Lab02.SequencesId].ShouldBe(5);
        outOfRange.RejectedKeys.ShouldBe(["seqs"]);
    }

    [Fact]
    public void Parse_Lab02CauchyKeysUnderAnotherDistribution_AreIgnoredSilently()
    {
        var lab02 = Lab02.Definition;

        var normal = LabLink.Parse(lab02, "dist=normal&x0=3&gamma=2");
        normal.Values.ShouldBe(lab02.Defaults().With(Lab02.DistributionId, (int)Lab02Distribution.Normal));
        normal.RejectedKeys.ShouldBeEmpty();

        var exponential = LabLink.Parse(lab02, "x0=99&gamma=nonsense");
        exponential.Values.ShouldBe(lab02.Defaults());
        exponential.RejectedKeys.ShouldBeEmpty();

        var cauchy = LabLink.Parse(lab02, "dist=cauchy&x0=3&gamma=2");
        cauchy.Values[Lab02.CauchyLocationId].ShouldBe(3);
        cauchy.Values[Lab02.CauchyScaleId].ShouldBe(2);
        cauchy.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab02BandUnderCauchy_IsIgnoredSilently()
    {
        var lab02 = Lab02.Definition;
        var cauchy = lab02.Defaults().With(Lab02.DistributionId, (int)Lab02Distribution.Cauchy);

        var off = LabLink.Parse(lab02, "dist=cauchy&band=off");
        off.Values.ShouldBe(cauchy);
        off.RejectedKeys.ShouldBeEmpty();

        var invalid = LabLink.Parse(lab02, "band=nonsense&dist=cauchy");
        invalid.Values.ShouldBe(cauchy);
        invalid.RejectedKeys.ShouldBeEmpty();

        var normal = LabLink.Parse(lab02, "dist=normal&band=off");
        normal.Values[Lab02.BandId].ShouldBe(1);
        normal.RejectedKeys.ShouldBeEmpty();
    }

    public static TheoryData<int, double, double, double, double, double, int> Lab03RoundTripCases => new()
    {
        // dist, first model value, second model value, n, reps, progress, show
        { (int)Lab03Distribution.Normal, -10, 0.05, 500, 4_000, 4_000, 0 },
        { (int)Lab03Distribution.Uniform, 9.99, 10, 1, 1, 1, 1 },
        { (int)Lab03Distribution.Exponential, 4.9, 0, 100, 20_000, 0, 0 },
        { (int)Lab03Distribution.Binomial, 200, 0.99, 30, 4_000, 1_000, 1 },
        { (int)Lab03Distribution.Binomial, 1, 0.01, 1, 20_000, 20_000, 0 },
        { (int)Lab03Distribution.Poisson, 50, 0, 7, 2, 2, 0 },
    };

    [Theory]
    [MemberData(nameof(Lab03RoundTripCases))]
    public void Parse_Lab03FormattedLink_RoundTripsWithNoRejectedKey(
        int distribution, double first, double second, double observations, double replicates, double progress, int show)
    {
        var lab03 = Lab03.Definition;
        var values = lab03.Defaults()
            .With(Lab03.DistributionId, distribution)
            .With(Lab03.ObservationsId, observations)
            .With(Lab03.ReplicatesId, replicates)
            .With(Lab03.ShowId, show)
            .With(Lab03.MuId, 7) // does not apply unless Normal, which overwrites it below
            .With(Lab03.PoissonRateId, 33); // does not apply unless Poisson, which overwrites it below
        values = (Lab03Distribution)distribution switch
        {
            Lab03Distribution.Normal => values.With(Lab03.MuId, first).With(Lab03.SigmaId, second),
            Lab03Distribution.Uniform => values.With(Lab03.AId, first).With(Lab03.BId, second),
            Lab03Distribution.Exponential => values.With(Lab03.ExponentialRateId, first),
            Lab03Distribution.Binomial => values.With(Lab03.TrialsId, first).With(Lab03.ProbabilityId, second),
            _ => values.With(Lab03.PoissonRateId, first),
        };
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab03, values, seed, (int)progress);
        var result = LabLink.Parse(lab03, query);

        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        foreach (var parameter in lab03.Parameters)
        {
            var expected = lab03.Applies(parameter.Id, values) ? values[parameter.Id] : parameter.Default;
            result.Values[parameter.Id].ShouldBe(expected, parameter.Id);
        }

        LabLink.Format(lab03, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Fact]
    public void Parse_Lab03OverTheProductLimit_ResetsRepsAndRejectsIt()
    {
        var lab03 = Lab03.Definition;

        // 500 x 20 000 breaks the limit: reps (the second end, from the query) resets to 4 000,
        // and 500 x 4 000 = 2 000 000 holds.
        var result = LabLink.Parse(lab03, "?n=500&reps=20000");

        result.Values.ShouldBe(lab03.Defaults().With(Lab03.ObservationsId, 500));
        result.RejectedKeys.ShouldBe(["reps"]);

        var reversed = LabLink.Parse(lab03, "reps=20000&n=500");
        reversed.Values.ShouldBe(lab03.Defaults().With(Lab03.ObservationsId, 500));
        reversed.RejectedKeys.ShouldBe(["reps"]);

        // Only a link carrying both keys can break the limit.
        var onlyN = LabLink.Parse(lab03, "n=500");
        onlyN.Values[Lab03.ReplicatesId].ShouldBe(4_000);
        onlyN.RejectedKeys.ShouldBeEmpty();

        var atTheLimit = LabLink.Parse(lab03, "n=100&reps=20000");
        atTheLimit.Values[Lab03.ObservationsId].ShouldBe(100);
        atTheLimit.Values[Lab03.ReplicatesId].ShouldBe(20_000);
        atTheLimit.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab03ConstraintAndLimitBothBroken_ResetsEachAndRejectsBothKeys()
    {
        var lab03 = Lab03.Definition;

        var result = LabLink.Parse(lab03, "dist=uniform&b=-1&n=200&reps=20000");

        result.Values.ShouldBe(lab03.Defaults()
            .With(Lab03.DistributionId, (int)Lab03Distribution.Uniform)
            .With(Lab03.ObservationsId, 200));
        result.RejectedKeys.ShouldBe(["b", "reps"]);
    }

    [Theory]
    [InlineData("dist=binom&p=0")]
    [InlineData("dist=binom&p=1")]
    [InlineData("dist=binom&p=0.005")]
    [InlineData("dist=binom&p=0.995")]
    public void Parse_Lab03BinomialPOutsideItsRange_IsRejected(string query)
    {
        var lab03 = Lab03.Definition;

        var result = LabLink.Parse(lab03, query);

        result.Values.ShouldBe(lab03.Defaults().With(Lab03.DistributionId, (int)Lab03Distribution.Binomial));
        result.Values[Lab03.ProbabilityId].ShouldBe(0.3);
        result.RejectedKeys.ShouldBe(["p"]);
    }

    public static TheoryData<double, double, double, double, int, double, double> Lab04RoundTripCases => new()
    {
        // mu, sigma, n, conf, method, reps, progress
        { 0, 1, 10, 0.95, 0, 200, 0 },
        { -10, 0.1, 2, 0.5, 1, 1, 1 },
        { 10, 5, 200, 0.999, 0, 2_000, 2_000 },
        { 3.7, 2.3, 3, 0.9, 1, 2_000, 1_000 },
        { -0.25, 1, 100, 0.99, 1, 1_000, 999 },
    };

    [Theory]
    [MemberData(nameof(Lab04RoundTripCases))]
    public void Parse_Lab04FormattedLink_RoundTripsWithNoRejectedKey(
        double mu, double sigma, double observations, double confidence, int method, double replicates, double progress)
    {
        var lab04 = Lab04.Definition;
        var values = lab04.Defaults()
            .With(Lab04.MuId, mu)
            .With(Lab04.SigmaId, sigma)
            .With(Lab04.ObservationsId, observations)
            .With(Lab04.ConfidenceId, confidence)
            .With(Lab04.MethodId, method)
            .With(Lab04.ReplicatesId, replicates);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab04, values, seed, (int)progress);
        var result = LabLink.Parse(lab04, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab04, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.999)]
    public void Parse_Lab04ConfidenceCorners_RoundTripExactly(double confidence)
    {
        var lab04 = Lab04.Definition;
        var values = lab04.Defaults().With(Lab04.ConfidenceId, confidence);

        var query = LabLink.Format(lab04, values, Seed.Default, 0);
        var result = LabLink.Parse(lab04, query);

        query.ShouldBe($"v=1&s=3f9a01c2&conf={confidence.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[Lab04.ConfidenceId].ShouldBe(confidence);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab04NOne_FallsBackToDefaultAndNamesKey()
    {
        // LAB04-1: s needs n >= 2.
        var lab04 = Lab04.Definition;

        var result = LabLink.Parse(lab04, "n=1&conf=0.9");

        result.Values.ShouldBe(lab04.Defaults().With(Lab04.ConfidenceId, 0.9));
        result.Values[Lab04.ObservationsId].ShouldBe(10);
        result.RejectedKeys.ShouldBe(["n"]);
    }

    [Theory]
    [InlineData("method=normal")]
    [InlineData("method=1")]
    [InlineData("method=student")]
    public void Parse_Lab04UnknownMethod_IsRejected(string query)
    {
        var lab04 = Lab04.Definition;

        var result = LabLink.Parse(lab04, query);

        result.Values.ShouldBe(lab04.Defaults());
        result.Values[Lab04.MethodId].ShouldBe((int)Lab04Method.StudentT);
        result.RejectedKeys.ShouldBe(["method"]);
    }

    [Theory]
    [InlineData("conf=1")]
    [InlineData("conf=0.4999")]
    [InlineData("conf=NaN")]
    public void Parse_Lab04ConfidenceOutsideRange_FallsBackAndNamesKey(string query)
    {
        var lab04 = Lab04.Definition;

        var result = LabLink.Parse(lab04, query);

        result.Values.ShouldBe(lab04.Defaults());
        result.Values[Lab04.ConfidenceId].ShouldBe(0.95);
        result.RejectedKeys.ShouldBe(["conf"]);
    }

    public static TheoryData<double, double, double, double, double, double, double, double> Lab05RoundTripCases => new()
    {
        // mu0, mu, sigma, n, alpha, reps, family, progress
        { 0, 0, 1, 25, 0.05, 1_000, 20, 0 },
        { -5, 5, 0.1, 1, 0.001, 1, 1, 1 },
        { 5, -5, 5, 500, 0.5, 4_000, 100, 4_000 },
        { -1.2, 3.7, 2.3, 200, 0.01, 10_000, 7, 9_999 },
        { 0.25, 0.2, 1, 1, 0.1, 10_000, 20, 5_000 },
    };

    [Theory]
    [MemberData(nameof(Lab05RoundTripCases))]
    public void Parse_Lab05FormattedLink_RoundTripsWithNoRejectedKey(
        double mu0, double mu, double sigma, double observations, double alpha, double replicates, double family, double progress)
    {
        var lab05 = Lab05.Definition;
        var values = lab05.Defaults()
            .With(Lab05.Mu0Id, mu0)
            .With(Lab05.MuId, mu)
            .With(Lab05.SigmaId, sigma)
            .With(Lab05.ObservationsId, observations)
            .With(Lab05.AlphaId, alpha)
            .With(Lab05.ReplicatesId, replicates)
            .With(Lab05.FamilySizeId, family);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab05, values, seed, (int)progress);
        var result = LabLink.Parse(lab05, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab05, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData(0.001)]
    [InlineData(0.5)]
    public void Parse_Lab05AlphaCorners_RoundTripExactly(double alpha)
    {
        var lab05 = Lab05.Definition;
        var values = lab05.Defaults().With(Lab05.AlphaId, alpha);

        var query = LabLink.Format(lab05, values, Seed.Default, 0);
        var result = LabLink.Parse(lab05, query);

        query.ShouldBe($"v=1&s=3f9a01c2&alpha={alpha.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[Lab05.AlphaId].ShouldBe(alpha);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab05OverTheProductLimit_ResetsRepsAndRejectsIt()
    {
        var lab05 = Lab05.Definition;

        // 500 x 10 000 breaks the limit: reps (the second end, from the query) resets to 1 000,
        // and 500 x 1 000 = 500 000 holds.
        var result = LabLink.Parse(lab05, "?n=500&reps=10000");

        result.Values.ShouldBe(lab05.Defaults().With(Lab05.ObservationsId, 500));
        result.RejectedKeys.ShouldBe(["reps"]);

        var reversed = LabLink.Parse(lab05, "reps=10000&n=500");
        reversed.Values.ShouldBe(lab05.Defaults().With(Lab05.ObservationsId, 500));
        reversed.RejectedKeys.ShouldBe(["reps"]);

        var atTheLimit = LabLink.Parse(lab05, "n=200&reps=10000");
        atTheLimit.Values[Lab05.ObservationsId].ShouldBe(200);
        atTheLimit.Values[Lab05.ReplicatesId].ShouldBe(10_000);
        atTheLimit.RejectedKeys.ShouldBeEmpty();

        var justOver = LabLink.Parse(lab05, "n=201&reps=10000&alpha=0.01");
        justOver.Values.ShouldBe(lab05.Defaults().With(Lab05.ObservationsId, 201).With(Lab05.AlphaId, 0.01));
        justOver.RejectedKeys.ShouldBe(["reps"]);
    }

    [Theory]
    [InlineData("alpha=0")]
    [InlineData("alpha=0.6")]
    [InlineData("alpha=NaN")]
    public void Parse_Lab05AlphaOutsideRange_FallsBackAndNamesKey(string query)
    {
        var lab05 = Lab05.Definition;

        var result = LabLink.Parse(lab05, query);

        result.Values.ShouldBe(lab05.Defaults());
        result.Values[Lab05.AlphaId].ShouldBe(0.05);
        result.RejectedKeys.ShouldBe(["alpha"]);
    }

    public static TheoryData<double, double, double, double> Lab06RoundTripCases => new()
    {
        // p, steps, paths, progress
        { 0.5, 500, 500, 0 },
        { 0, 1, 1, 1 },
        { 1, 10_000, 500, 10_000 },
        { 0.55, 1_000, 5_000, 999 },
        { 0.123456789, 200, 300, 100 },
    };

    [Theory]
    [MemberData(nameof(Lab06RoundTripCases))]
    public void Parse_Lab06FormattedLink_RoundTripsWithNoRejectedKey(
        double p, double steps, double paths, double progress)
    {
        var lab06 = Lab06.Definition;
        var values = lab06.Defaults()
            .With(Lab06.UpProbabilityId, p)
            .With(Lab06.StepsId, steps)
            .With(Lab06.PathsId, paths);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab06, values, seed, (int)progress);
        var result = LabLink.Parse(lab06, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab06, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(0.55)]
    public void Parse_Lab06PCorners_RoundTripExactly(double p)
    {
        var lab06 = Lab06.Definition;
        var values = lab06.Defaults().With(Lab06.UpProbabilityId, p);

        var query = LabLink.Format(lab06, values, Seed.Default, 0);
        var result = LabLink.Parse(lab06, query);

        query.ShouldBe($"v=1&s=3f9a01c2&p={p.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[Lab06.UpProbabilityId].ShouldBe(p);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab06OverTheProductLimit_ResetsPathsAndRejectsIt()
    {
        var lab06 = Lab06.Definition;

        // 10 000 x 5 000 breaks the limit: paths (the second end, from the query) resets to 500,
        // and 10 000 x 500 = 5 000 000 holds.
        var result = LabLink.Parse(lab06, "?steps=10000&paths=5000");

        result.Values.ShouldBe(lab06.Defaults().With(Lab06.StepsId, 10_000));
        result.RejectedKeys.ShouldBe(["paths"]);

        var reversed = LabLink.Parse(lab06, "paths=5000&steps=10000");
        reversed.Values.ShouldBe(lab06.Defaults().With(Lab06.StepsId, 10_000));
        reversed.RejectedKeys.ShouldBe(["paths"]);

        var atTheLimit = LabLink.Parse(lab06, "steps=1000&paths=5000");
        atTheLimit.Values[Lab06.StepsId].ShouldBe(1_000);
        atTheLimit.Values[Lab06.PathsId].ShouldBe(5_000);
        atTheLimit.RejectedKeys.ShouldBeEmpty();

        var justOver = LabLink.Parse(lab06, "steps=1001&paths=5000&p=0.55");
        justOver.Values.ShouldBe(lab06.Defaults().With(Lab06.StepsId, 1_001).With(Lab06.UpProbabilityId, 0.55));
        justOver.RejectedKeys.ShouldBe(["paths"]);
    }

    [Fact]
    public void Parse_Lab06StepsAloneAtTheMaximum_IsAtTheLimitAndKept()
    {
        var lab06 = Lab06.Definition;

        // Without paths in the link, paths keeps its default 200: 10 000 x 200 = 2 000 000 is under
        // the limit (DEC-151), so no LAB06 link without paths can break it and steps is kept.
        var result = LabLink.Parse(lab06, "steps=10000");

        result.Values[Lab06.StepsId].ShouldBe(10_000);
        result.Values[Lab06.PathsId].ShouldBe(200);
        result.Values.ShouldBe(lab06.Defaults().With(Lab06.StepsId, 10_000));
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("p=-0.1")]
    [InlineData("p=1.1")]
    [InlineData("p=NaN")]
    public void Parse_Lab06POutsideRange_FallsBackAndNamesKey(string query)
    {
        var lab06 = Lab06.Definition;

        var result = LabLink.Parse(lab06, query);

        result.Values.ShouldBe(lab06.Defaults());
        result.Values[Lab06.UpProbabilityId].ShouldBe(0.5);
        result.RejectedKeys.ShouldBe(["p"]);
    }

    public static TheoryData<double, int, double, double> Lab07RoundTripCases => new()
    {
        // n, est, reps, progress
        { 20_000, (int)Lab07Estimator.HitOrMiss, 5, 0 },
        { 1, (int)Lab07Estimator.MeanValue, 1, 1 },
        { 1_000_000, (int)Lab07Estimator.HitOrMiss, 5, 1_000_000 },
        { 5_000, (int)Lab07Estimator.MeanValue, 1_000, 4_999 },
        { 2_000, (int)Lab07Estimator.HitOrMiss, 50, 1_000 },
    };

    [Theory]
    [MemberData(nameof(Lab07RoundTripCases))]
    public void Parse_Lab07FormattedLink_RoundTripsWithNoRejectedKey(
        double points, int estimator, double replicates, double progress)
    {
        var lab07 = Lab07.Definition;
        var values = lab07.Defaults()
            .With(Lab07.PointsId, points)
            .With(Lab07.EstimatorId, estimator)
            .With(Lab07.ReplicatesId, replicates);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab07, values, seed, (int)progress);
        var result = LabLink.Parse(lab07, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab07, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Fact]
    public void Parse_Lab07OverTheProductLimit_ResetsRepsAndRejectsIt()
    {
        var lab07 = Lab07.Definition;

        // 1 000 000 x 1 000 breaks the limit: reps (the second end, from the query) resets to 5,
        // and 1 000 000 x 5 = 5 000 000 holds.
        var result = LabLink.Parse(lab07, "n=1000000&reps=1000");

        result.Values.ShouldBe(lab07.Defaults().With(Lab07.PointsId, 1_000_000));
        result.RejectedKeys.ShouldBe(["reps"]);

        var reversed = LabLink.Parse(lab07, "reps=1000&n=1000000");
        reversed.Values.ShouldBe(lab07.Defaults().With(Lab07.PointsId, 1_000_000));
        reversed.RejectedKeys.ShouldBe(["reps"]);

        var atTheLimit = LabLink.Parse(lab07, "n=5000&reps=1000");
        atTheLimit.Values[Lab07.PointsId].ShouldBe(5_000);
        atTheLimit.Values[Lab07.ReplicatesId].ShouldBe(1_000);
        atTheLimit.RejectedKeys.ShouldBeEmpty();

        var justOver = LabLink.Parse(lab07, "n=5001&reps=1000&est=mean");
        justOver.Values.ShouldBe(lab07.Defaults()
            .With(Lab07.PointsId, 5_001)
            .With(Lab07.EstimatorId, (int)Lab07Estimator.MeanValue));
        justOver.RejectedKeys.ShouldBe(["reps"]);
    }

    [Fact]
    public void Parse_Lab07PointsAloneAtTheMaximum_IsAtTheLimitAndKept()
    {
        // n alone at its maximum: 1 000 000 x the default reps 5 = 5 000 000, at the limit, so
        // nothing is rejected; at the default reps 5 no LAB07 link reaches the "drop n" branch.
        var lab07 = Lab07.Definition;

        var result = LabLink.Parse(lab07, "n=1000000");

        result.Values.ShouldBe(lab07.Defaults().With(Lab07.PointsId, 1_000_000));
        result.Values[Lab07.ReplicatesId].ShouldBe(5);
        result.RejectedKeys.ShouldBeEmpty();
        lab07.Violations(result.Values).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("est=exact")]
    [InlineData("est=1")]
    [InlineData("est=")]
    public void Parse_Lab07UnknownEstimator_FallsBackAndNamesKey(string query)
    {
        var lab07 = Lab07.Definition;

        var result = LabLink.Parse(lab07, query + "&reps=50");

        result.Values.ShouldBe(lab07.Defaults().With(Lab07.ReplicatesId, 50));
        result.Values[Lab07.EstimatorId].ShouldBe((int)Lab07Estimator.HitOrMiss);
        result.RejectedKeys.ShouldBe(["est"]);
    }

    public static TheoryData<double, double, double, double, double, double, int, int, double> Lab08RoundTripCases => new()
    {
        // s0, sigma, nu, horizon, steps, paths, gbm, incr, progress
        { 100, 20, 0, 1, 250, 400, Lab08.Off, Lab08.Off, 0 },
        { 0, 0.5, -50, 0.1, 10, 1, Lab08.On, Lab08.Off, 1 },
        { 200, 50, 50, 5, 1_000, 5_000, Lab08.Off, Lab08.On, 1_000 },
        { 40, 5, -20, 0.25, 500, 400, Lab08.On, Lab08.On, 499 },
        { 12.3456789, 7.654321, 0.001, 10.0 / 3, 37, 123, Lab08.Off, Lab08.Off, 20 },
    };

    [Theory]
    [MemberData(nameof(Lab08RoundTripCases))]
    public void Parse_Lab08FormattedLink_RoundTripsWithNoRejectedKey(
        double initialPrice,
        double volatility,
        double drift,
        double horizon,
        double steps,
        double paths,
        int gbm,
        int increments,
        double progress)
    {
        var lab08 = Lab08.Definition;
        var values = lab08.Defaults()
            .With(Lab08.InitialPriceId, initialPrice)
            .With(Lab08.VolatilityId, volatility)
            .With(Lab08.DriftId, drift)
            .With(Lab08.HorizonId, horizon)
            .With(Lab08.StepsId, steps)
            .With(Lab08.PathsId, paths)
            .With(Lab08.GbmId, gbm)
            .With(Lab08.IncrementsId, increments);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab08, values, seed, (int)progress);
        var result = LabLink.Parse(lab08, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab08, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData("s0", 0.0)]
    [InlineData("s0", 200.0)]
    [InlineData("nu", -50.0)]
    [InlineData("horizon", 0.1)]
    public void Parse_Lab08RealCorners_RoundTripExactly(string id, double value)
    {
        var lab08 = Lab08.Definition;
        var values = lab08.Defaults().With(id, value);

        var query = LabLink.Format(lab08, values, Seed.Default, 0);
        var result = LabLink.Parse(lab08, query);

        query.ShouldBe($"v=1&s=3f9a01c2&{id}={value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[id].ShouldBe(value);
        result.Values.ShouldBe(values);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("s0=-1", "s0")]
    [InlineData("sigma=0.1", "sigma")]
    [InlineData("steps=5", "steps")]
    [InlineData("gbm=maybe", "gbm")]
    [InlineData("s0=200.5", "s0")]
    [InlineData("nu=NaN", "nu")]
    [InlineData("horizon=0", "horizon")]
    [InlineData("paths=5001", "paths")]
    [InlineData("incr=1", "incr")]
    public void Parse_Lab08OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab08 = Lab08.Definition;

        // The first occurrence of a key wins, so a rejected paths keeps its default 1 000.
        var result = LabLink.Parse(lab08, pair + "&paths=400");
        var expected = key == "paths"
            ? lab08.Defaults()
            : lab08.Defaults().With(Lab08.PathsId, 400);

        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab08, "s0=-1&sigma=0.1&steps=5&gbm=maybe&nu=10");
        all.Values.ShouldBe(lab08.Defaults().With(Lab08.DriftId, 10));
        all.RejectedKeys.ShouldBe(["s0", "sigma", "steps", "gbm"]);
    }

    public static TheoryData<double, double, double, double, double, double, double, int, double> Lab09RoundTripCases => new()
    {
        // mx, sx, beta, alpha, se, rf, n, raw, progress
        { 0.006, 0.045, 1.2, 0, 0.05, 0.0025, 120, Lab09.Off, 0 },
        { -0.02, 0.01, -1, -0.02, 0, 0, 3, Lab09.On, 1 },
        { 0.03, 0.10, 3, 0.02, 0.10, 0.01, 2_000, Lab09.Off, 2_000 },
        { 0.006, 0.045, 1, 0, 0, 0.0025, 240, Lab09.On, 239 },
        { 0.0012345678, 0.0345678912, 10.0 / 3 - 1, 1e-7, 1.0 / 30, 0.0033, 37, Lab09.Off, 20 },
    };

    [Theory]
    [MemberData(nameof(Lab09RoundTripCases))]
    public void Parse_Lab09FormattedLink_RoundTripsWithNoRejectedKey(
        double marketMean,
        double marketVolatility,
        double beta,
        double alpha,
        double idiosyncraticVolatility,
        double riskFree,
        double periods,
        int raw,
        double progress)
    {
        var lab09 = Lab09.Definition;
        var values = lab09.Defaults()
            .With(Lab09.MarketMeanId, marketMean)
            .With(Lab09.MarketVolatilityId, marketVolatility)
            .With(Lab09.BetaId, beta)
            .With(Lab09.AlphaId, alpha)
            .With(Lab09.IdiosyncraticVolatilityId, idiosyncraticVolatility)
            .With(Lab09.RiskFreeId, riskFree)
            .With(Lab09.PeriodsId, periods)
            .With(Lab09.RawId, raw);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab09, values, seed, (int)progress);
        var result = LabLink.Parse(lab09, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe((int)progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab09, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Theory]
    [InlineData("mx", -0.02)]
    [InlineData("sx", 0.1)]
    [InlineData("se", 0.0)]
    [InlineData("rf", 0.01)]
    public void Parse_Lab09RealCorners_RoundTripExactly(string id, double value)
    {
        var lab09 = Lab09.Definition;
        var values = lab09.Defaults().With(id, value);

        var query = LabLink.Format(lab09, values, Seed.Default, 0);
        var result = LabLink.Parse(lab09, query);

        query.ShouldBe($"v=1&s=3f9a01c2&{id}={value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[id].ShouldBe(value);
        result.Values.ShouldBe(values);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("beta=4", "beta")]
    [InlineData("n=2", "n")]
    [InlineData("raw=maybe", "raw")]
    [InlineData("mx=0.031", "mx")]
    [InlineData("sx=0", "sx")]
    [InlineData("alpha=NaN", "alpha")]
    [InlineData("se=-0.01", "se")]
    [InlineData("rf=0.02", "rf")]
    [InlineData("n=2001", "n")]
    [InlineData("n=60.5", "n")]
    [InlineData("raw=1", "raw")]
    public void Parse_Lab09OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab09 = Lab09.Definition;

        // The first occurrence of a key wins, so a rejected n keeps its default 120.
        var result = LabLink.Parse(lab09, pair + "&n=60");
        var expected = key == "n"
            ? lab09.Defaults()
            : lab09.Defaults().With(Lab09.PeriodsId, 60);

        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab09, "beta=4&n=2&raw=maybe&alpha=0.01");
        all.Values.ShouldBe(lab09.Defaults().With(Lab09.AlphaId, 0.01));
        all.RejectedKeys.ShouldBe(["beta", "n", "raw"]);
    }

    private static ParameterValues Lab10EveryKey() => Lab10.Definition.Defaults()
        .With(Lab10.TypeId, (int)OptionType.Put)
        .With(Lab10.SpotId, 80)
        .With(Lab10.StrikeId, 123.456789)
        .With(Lab10.MaturityId, 2)
        .With(Lab10.RateId, -0.01)
        .With(Lab10.VolatilityId, 0.35)
        .With(Lab10.DriftId, 0.15)
        .With(Lab10.PathsId, 50)
        .With(Lab10.MeasureId, (int)Lab10Measure.P)
        .With(Lab10.HedgePathsId, 100)
        .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Monthly)
        .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
        .With(Lab10.HedgeVolatilityId, 1.0 / 3)
        .With(Lab10.CostId, 0.005);

    public static TheoryData<int, bool, int> Lab10RoundTripCases => new()
    {
        // tab, every key (else defaults), progress
        { (int)Lab10Tab.Price, false, 0 },
        { (int)Lab10Tab.Price, true, 0 },
        { (int)Lab10Tab.MonteCarlo, false, 0 },
        { (int)Lab10Tab.MonteCarlo, false, 20_000 },
        { (int)Lab10Tab.MonteCarlo, true, 1 },
        { (int)Lab10Tab.MonteCarlo, true, 50 },
        { (int)Lab10Tab.Hedging, false, 252 },
        { (int)Lab10Tab.Hedging, true, 0 },
        { (int)Lab10Tab.Hedging, true, 504 },
    };

    [Theory]
    [MemberData(nameof(Lab10RoundTripCases))]
    public void Parse_Lab10FormattedLink_RoundTripsOnEveryTab(int tab, bool everyKey, int progress)
    {
        var lab10 = Lab10.Definition;
        var values = (everyKey ? Lab10EveryKey() : lab10.Defaults()).With(Lab10.TabId, tab);
        var seed = new Seed(0x00000001u);

        var query = LabLink.Format(lab10, values, seed, progress);
        var result = LabLink.Parse(lab10, query);

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe(progress);
        result.RejectedKeys.ShouldBeEmpty();
        result.EngineVersionDiffers.ShouldBeFalse();
        LabLink.Format(lab10, result.Values, result.Seed, result.Progress).ShouldBe(query);
    }

    [Fact]
    public void Parse_Lab10HedgingKeysOnPriceTab_AreKept()
    {
        // DEC-271: tab parameters apply on every tab, so a price link keeps them for a later switch.
        var lab10 = Lab10.Definition;

        var result = LabLink.Parse(lab10, "paths=50&measure=p&hpaths=100&rebal=daily&hvol=own&sigmah=0.3&cost=0.002&t=7");

        result.Values.ShouldBe(lab10.Defaults()
            .With(Lab10.PathsId, 50)
            .With(Lab10.MeasureId, (int)Lab10Measure.P)
            .With(Lab10.HedgePathsId, 100)
            .With(Lab10.RebalancingId, (int)Lab10Rebalancing.Daily)
            .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own)
            .With(Lab10.HedgeVolatilityId, 0.3)
            .With(Lab10.CostId, 0.002));
        result.Values[Lab10.TabId].ShouldBe((int)Lab10Tab.Price);
        result.RejectedKeys.ShouldBeEmpty();

        // The price tab has no progress: t is ignored like an unknown key.
        result.Progress.ShouldBe(0);
    }

    [Theory]
    [InlineData("sigma=1.01", "sigma")]
    [InlineData("rate=-0.03", "rate")]
    [InlineData("tab=greeks", "tab")]
    [InlineData("rebal=hourly", "rebal")]
    [InlineData("type=straddle", "type")]
    [InlineData("measure=r", "measure")]
    [InlineData("hvol=2", "hvol")]
    [InlineData("s0=9", "s0")]
    [InlineData("maturity=-1", "maturity")]
    [InlineData("mu=0.31", "mu")]
    [InlineData("paths=200001", "paths")]
    [InlineData("hpaths=0.5", "hpaths")]
    [InlineData("cost=0.02", "cost")]
    public void Parse_Lab10OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab10 = Lab10.Definition;

        var result = LabLink.Parse(lab10, pair + "&strike=120");

        result.Values.ShouldBe(lab10.Defaults().With(Lab10.StrikeId, 120));
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab10, "sigma=1.01&rate=-0.03&tab=greeks&rebal=hourly&mu=0.1&hvol=own&sigmah=0");
        all.Values.ShouldBe(lab10.Defaults()
            .With(Lab10.DriftId, 0.1)
            .With(Lab10.HedgeVolatilityChoiceId, Lab10.Own));
        all.RejectedKeys.ShouldBe(["sigma", "rate", "tab", "rebal", "sigmah"]);
    }

    [Theory]
    [InlineData("sigmah=0.5")]
    [InlineData("sigmah=5")]
    [InlineData("sigmah=x")]
    [InlineData("hvol=same&sigmah=0.5")]
    public void Parse_Lab10SigmahWithHvolSame_IsIgnored(string query)
    {
        var lab10 = Lab10.Definition;

        var result = LabLink.Parse(lab10, query);

        result.Values.ShouldBe(lab10.Defaults());
        result.RejectedKeys.ShouldBeEmpty();

        // With hvol = own, in either order, sigmah is read.
        LabLink.Parse(lab10, "sigmah=0.5&hvol=own").Values[Lab10.HedgeVolatilityId].ShouldBe(0.5);
        LabLink.Parse(lab10, "hvol=own&sigmah=0.5").Values[Lab10.HedgeVolatilityId].ShouldBe(0.5);
    }

    public static TheoryData<bool, uint> Lab11RoundTripCases => new()
    {
        // every key (else defaults), seed
        { false, 0x3f9a01c2u },
        { false, 0x00000001u },
        { true, 0x00000001u },
        { true, 0xffffffffu },
    };

    [Theory]
    [MemberData(nameof(Lab11RoundTripCases))]
    public void Parse_Lab11FormattedLink_RoundTripsWithNoRejectedKey(bool everyKey, uint seedValue)
    {
        var lab11 = Lab11.Definition;
        var states = everyKey
            ? new[]
            {
                lab11.Defaults()
                    .With(Lab11.BaseVolatilityId, 0.123456789)
                    .With(Lab11.SkewId, -0.5)
                    .With(Lab11.CurvatureId, 0.5)
                    .With(Lab11.TermSlopeId, 1.0 / 3)
                    .With(Lab11.NoiseId, 0.05)
                    .With(Lab11.SmoothingId, 10)
                    .With(Lab11.SliceMaturityId, 1.98)
                    .With(Lab11.SurfaceId, (int)Lab11Surface.Local),
                lab11.Defaults()
                    .With(Lab11.BaseVolatilityId, 0.05)
                    .With(Lab11.SkewId, 0.5)
                    .With(Lab11.CurvatureId, 0)
                    .With(Lab11.TermSlopeId, -0.3)
                    .With(Lab11.NoiseId, 0.001)
                    .With(Lab11.SmoothingId, 0.25)
                    .With(Lab11.SliceMaturityId, 0.02)
                    .With(Lab11.SurfaceId, (int)Lab11Surface.Implied),
            }
            : LabDefinitionInvariants.ReachableStates(lab11).ToArray();
        var seed = new Seed(seedValue);

        foreach (var values in states)
        {
            var query = LabLink.Format(lab11, values, seed, 0);
            var result = LabLink.Parse(lab11, query);

            result.Values.ShouldBe(values);
            result.Seed.ShouldBe(seed);
            result.Progress.ShouldBe(0);
            result.RejectedKeys.ShouldBeEmpty();
            result.EngineVersionDiffers.ShouldBeFalse();
            LabLink.Format(lab11, result.Values, result.Seed, result.Progress).ShouldBe(query);
        }
    }

    [Theory]
    [InlineData("sigma0=0.9", "sigma0")]
    [InlineData("sigma0=0.04", "sigma0")]
    [InlineData("skew=-0.6", "skew")]
    [InlineData("curv=0.6", "curv")]
    [InlineData("slope=-0.4", "slope")]
    [InlineData("noise=0.1", "noise")]
    [InlineData("smooth=-1", "smooth")]
    [InlineData("smooth=x", "smooth")]
    [InlineData("tstar=2", "tstar")]
    [InlineData("tstar=0", "tstar")]
    [InlineData("surface=3d", "surface")]
    [InlineData("surface=3", "surface")]
    public void Parse_Lab11OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab11 = Lab11.Definition;

        var result = LabLink.Parse(lab11, pair + "&skew=0.2");

        // The first occurrence of a key wins, so a rejected skew keeps its default.
        var expected = key == "skew" ? lab11.Defaults() : lab11.Defaults().With(Lab11.SkewId, 0.2);
        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab11, "sigma0=0.9&smooth=-1&tstar=2&surface=3d&curv=0.4");
        all.Values.ShouldBe(lab11.Defaults().With(Lab11.CurvatureId, 0.4));
        all.Values[Lab11.SliceMaturityId].ShouldBe(0.5);
        all.Values[Lab11.SurfaceId].ShouldBe((int)Lab11Surface.Recovered);
        all.RejectedKeys.ShouldBe(["sigma0", "smooth", "tstar", "surface"]);
    }

    [Theory]
    [InlineData("t=5")]
    [InlineData("t=2850")]
    [InlineData("t=abc")]
    [InlineData("t=-1")]
    public void Parse_Lab11ProgressKey_IsIgnored(string pair)
    {
        var lab11 = Lab11.Definition;

        var result = LabLink.Parse(lab11, "noise=0.01&" + pair + "&surface=implied");

        result.Values.ShouldBe(lab11.Defaults()
            .With(Lab11.NoiseId, 0.01)
            .With(Lab11.SurfaceId, (int)Lab11Surface.Implied));
        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBeEmpty();
    }

    public static TheoryData<bool, uint> Lab12RoundTripCases => new()
    {
        // every key (else defaults), seed
        { false, 0x3f9a01c2u },
        { false, 0x00000001u },
        { true, 0x00000001u },
        { true, 0xffffffffu },
    };

    [Theory]
    [MemberData(nameof(Lab12RoundTripCases))]
    public void Parse_Lab12FormattedLink_RoundTripsWithNoRejectedKey(bool everyKey, uint seedValue)
    {
        var lab12 = Lab12.Definition;
        var states = everyKey
            ? new[]
            {
                lab12.Defaults()
                    .With(Lab12.SpotId, 123.456789)
                    .With(Lab12.RateId, -0.02)
                    .With(Lab12.VolatilityId, 1.0 / 3)
                    .With(Lab12.MaturityId, 3)
                    .With(Lab12.GridExponentId, 16)
                    .With(Lab12.FrequencyStepId, 0.01)
                    .With(Lab12.DampingId, 5)
                    .With(Lab12.QuadratureId, Lab12.Trapezoid)
                    .With(Lab12.InterpolationId, Lab12.Linear)
                    .With(Lab12.PathsId, 200_000)
                    .With(Lab12.IntegrandStrikeId, 2),
                lab12.Defaults()
                    .With(Lab12.SpotId, 10)
                    .With(Lab12.RateId, 0.1)
                    .With(Lab12.VolatilityId, 0)
                    .With(Lab12.MaturityId, 0.05)
                    .With(Lab12.GridExponentId, 6)
                    .With(Lab12.FrequencyStepId, 1)
                    .With(Lab12.DampingId, 0.1)
                    .With(Lab12.PathsId, 1_000)
                    .With(Lab12.IntegrandStrikeId, 0.5),
            }
            : LabDefinitionInvariants.ReachableStates(lab12).ToArray();
        var seed = new Seed(seedValue);

        foreach (var values in states)
        {
            var query = LabLink.Format(lab12, values, seed, 0);
            var result = LabLink.Parse(lab12, query);

            result.Values.ShouldBe(values);
            result.Seed.ShouldBe(seed);
            result.Progress.ShouldBe(0);
            result.RejectedKeys.ShouldBeEmpty();
            result.EngineVersionDiffers.ShouldBeFalse();
            LabLink.Format(lab12, result.Values, result.Seed, result.Progress).ShouldBe(query);
        }
    }

    [Theory]
    [InlineData("damping=0", "damping")]
    [InlineData("n=17", "n")]
    [InlineData("n=5", "n")]
    [InlineData("n=12.5", "n")]
    [InlineData("quad=gauss", "quad")]
    [InlineData("interp=spline", "interp")]
    [InlineData("sigma=1.01", "sigma")]
    [InlineData("rate=-0.03", "rate")]
    [InlineData("maturity=0.01", "maturity")]
    [InlineData("maturity=0", "maturity")]
    [InlineData("eta=0", "eta")]
    [InlineData("paths=999", "paths")]
    [InlineData("kstar=2.5", "kstar")]
    [InlineData("s0=x", "s0")]
    public void Parse_Lab12OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab12 = Lab12.Definition;

        var result = LabLink.Parse(lab12, pair + "&damping=2");

        // The first occurrence of a key wins, so a rejected damping keeps its default.
        var expected = key == "damping" ? lab12.Defaults() : lab12.Defaults().With(Lab12.DampingId, 2);
        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(
            lab12, "damping=0&n=17&quad=gauss&sigma=1.01&rate=-0.03&maturity=0.01&kstar=1.5");
        all.Values.ShouldBe(lab12.Defaults().With(Lab12.IntegrandStrikeId, 1.5));
        all.Values[Lab12.DampingId].ShouldBe(1.5);
        all.Values[Lab12.GridExponentId].ShouldBe(12);
        all.Values[Lab12.QuadratureId].ShouldBe(Lab12.Simpson);
        all.RejectedKeys.ShouldBe(["damping", "n", "quad", "sigma", "rate", "maturity"]);
    }

    [Theory]
    [InlineData("t=5")]
    [InlineData("t=50000")]
    [InlineData("t=abc")]
    [InlineData("t=-1")]
    public void Parse_Lab12WithT_IgnoresIt(string pair)
    {
        var lab12 = Lab12.Definition;

        var result = LabLink.Parse(lab12, "eta=0.5&" + pair + "&interp=linear");

        result.Values.ShouldBe(lab12.Defaults()
            .With(Lab12.FrequencyStepId, 0.5)
            .With(Lab12.InterpolationId, Lab12.Linear));
        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBeEmpty();
    }

    public static TheoryData<bool, uint, int> Lab13RoundTripCases => new()
    {
        // every key (else the reachable states), seed, progress (clamped to each state's n)
        { false, 0x3f9a01c2u, 0 },
        { false, 0x00000001u, 5_000 },
        { true, 0x00000001u, 1 },
        { true, 0xffffffffu, 5_000 },
    };

    [Theory]
    [MemberData(nameof(Lab13RoundTripCases))]
    public void Parse_Lab13FormattedLink_RoundTripsWithNoRejectedKey(bool everyKey, uint seedValue, int progress)
    {
        var lab13 = Lab13.Definition;
        var states = everyKey
            ? new[]
            {
                lab13.Defaults()
                    .With(Lab13.CorrelationId, -0.99)
                    .With(Lab13.ScaleXId, 0.5)
                    .With(Lab13.ScaleYId, 2)
                    .With(Lab13.PointsId, 2)
                    .With(Lab13.SliceCentreId, -2.5)
                    .With(Lab13.IndependentId, Lab13.IndependentOn)
                    .With(Lab13.EllipseId, Lab13.EllipseOff),
                lab13.Defaults()
                    .With(Lab13.FamilyId, Lab13.StudentT)
                    .With(Lab13.CorrelationId, 1.0 / 3)
                    .With(Lab13.ScaleXId, 1.2345678901)
                    .With(Lab13.ScaleYId, 0.5)
                    .With(Lab13.PointsId, 5_000)
                    .With(Lab13.SliceCentreId, 2.5),
                lab13.Defaults()
                    .With(Lab13.FamilyId, Lab13.Mixture)
                    .With(Lab13.CorrelationId, 0.99)
                    .With(Lab13.PointsId, 37)
                    .With(Lab13.SliceCentreId, 1e-7),
                lab13.Defaults()
                    .With(Lab13.FamilyId, Lab13.Parabola)
                    .With(Lab13.ScaleXId, 2)
                    .With(Lab13.PointsId, 20),
            }
            : LabDefinitionInvariants.ReachableStates(lab13).ToArray();
        var seed = new Seed(seedValue);

        foreach (var values in states)
        {
            var at = Math.Min(progress, (int)values[Lab13.PointsId]);
            var query = LabLink.Format(lab13, values, seed, at);
            var result = LabLink.Parse(lab13, query);

            result.Values.ShouldBe(values);
            result.Seed.ShouldBe(seed);
            result.Progress.ShouldBe(at);
            result.RejectedKeys.ShouldBeEmpty();
            result.EngineVersionDiffers.ShouldBeFalse();
            LabLink.Format(lab13, result.Values, result.Seed, result.Progress).ShouldBe(query);
        }
    }

    [Theory]
    [InlineData("rho=1", "rho")]
    [InlineData("rho=-1", "rho")]
    [InlineData("n=1", "n")]
    [InlineData("n=5001", "n")]
    [InlineData("n=20.5", "n")]
    [InlineData("sx=3", "sx")]
    [InlineData("sy=0.4", "sy")]
    [InlineData("family=cauchy", "family")]
    [InlineData("family=2", "family")]
    [InlineData("x0=3", "x0")]
    [InlineData("x0=NaN", "x0")]
    [InlineData("z=yes", "z")]
    [InlineData("ellipse=1", "ellipse")]
    public void Parse_Lab13OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab13 = Lab13.Definition;

        // The first occurrence of a key wins, so a rejected n keeps its default 500.
        var result = LabLink.Parse(lab13, pair + "&n=60");
        var expected = key == "n" ? lab13.Defaults() : lab13.Defaults().With(Lab13.PointsId, 60);

        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab13, "rho=1&n=1&sx=3&family=cauchy&x0=3&sy=1.5");
        all.Values.ShouldBe(lab13.Defaults().With(Lab13.ScaleYId, 1.5));
        all.RejectedKeys.ShouldBe(["rho", "n", "sx", "family", "x0"]);
    }

    [Fact]
    public void Parse_Lab13NonApplyingKeys_AreIgnored()
    {
        var lab13 = Lab13.Definition;
        var parabola = lab13.Defaults().With(Lab13.FamilyId, Lab13.Parabola);
        var mixture = lab13.Defaults().With(Lab13.FamilyId, Lab13.Mixture);

        // rho with the parabola: ignored silently, valid or not; it keeps its default.
        var rho = LabLink.Parse(lab13, "family=parabola&rho=-0.5");
        rho.Values.ShouldBe(parabola);
        rho.RejectedKeys.ShouldBeEmpty();

        var invalidRho = LabLink.Parse(lab13, "rho=5&family=parabola");
        invalidRho.Values.ShouldBe(parabola);
        invalidRho.RejectedKeys.ShouldBeEmpty();

        // z and ellipse with the mixture: ignored silently.
        var views = LabLink.Parse(lab13, "family=mixture&z=on&ellipse=off");
        views.Values.ShouldBe(mixture);
        views.RejectedKeys.ShouldBeEmpty();

        var invalidViews = LabLink.Parse(lab13, "z=maybe&family=mixture&ellipse=2");
        invalidViews.Values.ShouldBe(mixture);
        invalidViews.RejectedKeys.ShouldBeEmpty();

        // Under the normal family they apply.
        var normal = LabLink.Parse(lab13, "rho=-0.5&z=on&ellipse=off");
        normal.Values.ShouldBe(lab13.Defaults()
            .With(Lab13.CorrelationId, -0.5)
            .With(Lab13.IndependentId, Lab13.IndependentOn)
            .With(Lab13.EllipseId, Lab13.EllipseOff));
        normal.RejectedKeys.ShouldBeEmpty();
    }

    public static TheoryData<bool, uint, int> Lab14RoundTripCases => new()
    {
        // every key (else the reachable states), seed, progress (clamped to each state's n)
        { false, 0x3f9a01c2u, 0 },
        { false, 0x00000001u, 1_000 },
        { true, 0x00000001u, 1 },
        { true, 0xffffffffu, 1_000 },
    };

    [Theory]
    [MemberData(nameof(Lab14RoundTripCases))]
    public void Parse_Lab14FormattedLink_RoundTripsWithNoRejectedKey(bool everyKey, uint seedValue, int progress)
    {
        var lab14 = Lab14.Definition;
        var states = everyKey
            ? new[]
            {
                lab14.Defaults()
                    .With(Lab14.InterceptId, -5)
                    .With(Lab14.SlopeId, -3)
                    .With(Lab14.NoiseId, 0)
                    .With(Lab14.HeteroskedasticityId, 2)
                    .With(Lab14.PointsId, 3)
                    .With(Lab14.TrialInterceptId, -10)
                    .With(Lab14.TrialSlopeId, -5)
                    .With(Lab14.ExtraId, Lab14.On)
                    .With(Lab14.ExtraXId, -6)
                    .With(Lab14.ExtraYId, -15)
                    .With(Lab14.SquaresId, Lab14.On)
                    .With(Lab14.ReverseId, Lab14.On),
                lab14.Defaults()
                    .With(Lab14.InterceptId, 5)
                    .With(Lab14.SlopeId, 3)
                    .With(Lab14.NoiseId, 3)
                    .With(Lab14.HeteroskedasticityId, 1.0 / 3)
                    .With(Lab14.PointsId, 1_000)
                    .With(Lab14.TrialInterceptId, 10)
                    .With(Lab14.TrialSlopeId, 5)
                    .With(Lab14.ExtraId, Lab14.On)
                    .With(Lab14.ExtraXId, 6)
                    .With(Lab14.ExtraYId, 15),
                lab14.Defaults()
                    .With(Lab14.InterceptId, 1e-7)
                    .With(Lab14.SlopeId, 0.123456789012)
                    .With(Lab14.NoiseId, 5e-324)
                    .With(Lab14.PointsId, 37)
                    .With(Lab14.TrialSlopeId, 1.2345678901)
                    .With(Lab14.ExtraId, Lab14.On)
                    .With(Lab14.ExtraXId, 0)
                    .With(Lab14.ExtraYId, 10),
            }
            : LabDefinitionInvariants.ReachableStates(lab14).ToArray();
        var seed = new Seed(seedValue);

        foreach (var values in states)
        {
            var at = Math.Min(progress, (int)values[Lab14.PointsId]);
            var query = LabLink.Format(lab14, values, seed, at);
            var result = LabLink.Parse(lab14, query);

            result.Values.ShouldBe(values);
            result.Seed.ShouldBe(seed);
            result.Progress.ShouldBe(at);
            result.RejectedKeys.ShouldBeEmpty();
            result.EngineVersionDiffers.ShouldBeFalse();
            LabLink.Format(lab14, result.Values, result.Seed, result.Progress).ShouldBe(query);
        }
    }

    [Theory]
    [InlineData("b0", -5.0)]
    [InlineData("b1", 3.0)]
    [InlineData("noise", 0.0)]
    [InlineData("h", 2.0)]
    [InlineData("c0", -10.0)]
    [InlineData("c1", 5.0)]
    public void Parse_Lab14RealCorners_RoundTripExactly(string id, double value)
    {
        var lab14 = Lab14.Definition;
        var values = lab14.Defaults().With(id, value);

        var query = LabLink.Format(lab14, values, Seed.Default, 0);
        var result = LabLink.Parse(lab14, query);

        query.ShouldBe($"v=1&s=3f9a01c2&{id}={value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        result.Values[id].ShouldBe(value);
        result.Values.ShouldBe(values);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("b1=4", "b1")]
    [InlineData("n=2", "n")]
    [InlineData("extra=on&xo=7", "xo")]
    [InlineData("b0=-5.01", "b0")]
    [InlineData("noise=-0.1", "noise")]
    [InlineData("noise=NaN", "noise")]
    [InlineData("h=2.5", "h")]
    [InlineData("n=1001", "n")]
    [InlineData("n=20.5", "n")]
    [InlineData("c0=11", "c0")]
    [InlineData("c1=-5.5", "c1")]
    [InlineData("extra=on&yo=-16", "yo")]
    [InlineData("squares=1", "squares")]
    [InlineData("reverse=yes", "reverse")]
    public void Parse_Lab14OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab14 = Lab14.Definition;

        // The first occurrence of a key wins, so a rejected n keeps its default 50.
        var result = LabLink.Parse(lab14, pair + "&n=60");
        var expected = key == "n" ? lab14.Defaults() : lab14.Defaults().With(Lab14.PointsId, 60);
        if (pair.StartsWith("extra=on", StringComparison.Ordinal))
        {
            expected = expected.With(Lab14.ExtraId, Lab14.On);
        }

        result.Values.ShouldBe(expected);
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab14, "b1=4&n=2&extra=on&xo=7");
        all.Values.ShouldBe(lab14.Defaults().With(Lab14.ExtraId, Lab14.On));
        all.RejectedKeys.ShouldBe(["b1", "n", "xo"]);
    }

    public static TheoryData<int, bool, int> Lab15RoundTripCases => new()
    {
        // tab, every key (else defaults), progress
        { Lab15.Smile, false, 0 },
        { Lab15.Smile, true, 0 },
        { Lab15.Paths, false, 0 },
        { Lab15.Paths, false, Lab15.DefaultPaths },
        { Lab15.Paths, true, 1 },
        { Lab15.Paths, true, 100 },
    };

    [Theory]
    [MemberData(nameof(Lab15RoundTripCases))]
    public void Parse_Lab15FormattedLink_RoundTripsWithNoRejectedKey(int tab, bool everyKey, int progress)
    {
        var lab15 = Lab15.Definition;
        var states = everyKey
            ? new[]
            {
                lab15.Defaults()
                    .With(Lab15.SpotId, 10)
                    .With(Lab15.RateId, -0.02)
                    .With(Lab15.InitialVarianceId, 0.0025)
                    .With(Lab15.LongRunVarianceId, 0.0025)
                    .With(Lab15.MeanReversionId, 0.1)
                    .With(Lab15.VolOfVolId, 0.01)
                    .With(Lab15.CorrelationId, -0.95)
                    .With(Lab15.MaturityId, 0.1)
                    .With(Lab15.CheckMoneynessId, 0.5)
                    .With(Lab15.PathsId, 100)
                    .With(Lab15.StepsId, 12),
                lab15.Defaults()
                    .With(Lab15.SpotId, 300)
                    .With(Lab15.RateId, 0.10)
                    .With(Lab15.InitialVarianceId, 0.25)
                    .With(Lab15.LongRunVarianceId, 0.25)
                    .With(Lab15.MeanReversionId, 10)
                    .With(Lab15.VolOfVolId, 1.5)
                    .With(Lab15.CorrelationId, 0.95)
                    .With(Lab15.MaturityId, 3)
                    .With(Lab15.CheckMoneynessId, 2)
                    .With(Lab15.PathsId, 20_000)
                    .With(Lab15.StepsId, 504),
                lab15.Defaults()
                    .With(Lab15.SpotId, 237.5)
                    .With(Lab15.RateId, 0.031)
                    .With(Lab15.InitialVarianceId, 0.123456789012)
                    .With(Lab15.CorrelationId, 0)
                    .With(Lab15.MaturityId, 1.0 / 3)
                    .With(Lab15.CheckMoneynessId, 1.2345678901)
                    .With(Lab15.PathsId, 1_234),
            }
            : LabDefinitionInvariants.ReachableStates(lab15).ToArray();
        var seed = new Seed(0x00000001u);

        foreach (var state in states)
        {
            var values = state.With(Lab15.TabId, tab);
            var at = tab == Lab15.Paths ? Math.Min(progress, (int)values[Lab15.PathsId]) : 0;
            var query = LabLink.Format(lab15, values, seed, at);
            var result = LabLink.Parse(lab15, query);

            result.Values.ShouldBe(values);
            result.Seed.ShouldBe(seed);
            result.Progress.ShouldBe(at);
            result.RejectedKeys.ShouldBeEmpty();
            result.EngineVersionDiffers.ShouldBeFalse();
            LabLink.Format(lab15, result.Values, result.Seed, result.Progress).ShouldBe(query);
        }
    }

    [Theory]
    [InlineData("xi=0", "xi")]
    [InlineData("rho=-1", "rho")]
    [InlineData("v0=0.3", "v0")]
    [InlineData("steps=600", "steps")]
    [InlineData("maturity=0.05", "maturity")]
    [InlineData("tab=surface", "tab")]
    public void Parse_Lab15OutOfRange_FallsBackAndNamesKey(string pair, string key)
    {
        var lab15 = Lab15.Definition;

        var result = LabLink.Parse(lab15, pair + "&kappa=3");

        result.Values.ShouldBe(lab15.Defaults().With(Lab15.MeanReversionId, 3));
        result.RejectedKeys.ShouldBe([key]);

        var all = LabLink.Parse(lab15, "tab=surface&v0=0.3&xi=0&rho=-1&maturity=0.05&steps=600&theta=0.09");
        all.Values.ShouldBe(lab15.Defaults().With(Lab15.LongRunVarianceId, 0.09));
        all.RejectedKeys.ShouldBe(["tab", "v0", "xi", "rho", "maturity", "steps"]);
    }

    [Fact]
    public void Parse_Lab15SmileWithT_IgnoresIt()
    {
        // The Smile tab has no progress: t is ignored like an unknown key, never rejected (as LAB10's price tab).
        var lab15 = Lab15.Definition;

        var result = LabLink.Parse(lab15, "v=1&s=0000abcd&xi=0.5&paths=200&t=7");

        result.Values.ShouldBe(lab15.Defaults().With(Lab15.VolOfVolId, 0.5).With(Lab15.PathsId, 200));
        result.Values[Lab15.TabId].ShouldBe(Lab15.Smile);
        result.Progress.ShouldBe(0);
        result.RejectedKeys.ShouldBeEmpty();
        LabLink.Format(lab15, result.Values, result.Seed, result.Progress).ShouldBe("v=1&s=0000abcd&xi=0.5&paths=200");

        // On the Paths tab the same t is read.
        LabLink.Parse(lab15, "tab=paths&paths=500&t=7").Progress.ShouldBe(7);
    }

    [Fact]
    public void Parse_Lab14ExtraPointKeysWithExtraOff_IgnoresThem()
    {
        var lab14 = Lab14.Definition;

        // xo and yo with extra off, or no extra key: ignored silently, valid or not; they keep their defaults.
        var valid = LabLink.Parse(lab14, "xo=-3&yo=12");
        valid.Values.ShouldBe(lab14.Defaults());
        valid.RejectedKeys.ShouldBeEmpty();

        var invalid = LabLink.Parse(lab14, "xo=7&extra=off&yo=NaN");
        invalid.Values.ShouldBe(lab14.Defaults());
        invalid.RejectedKeys.ShouldBeEmpty();

        // With extra on they apply.
        var on = LabLink.Parse(lab14, "xo=-3&yo=12&extra=on");
        on.Values.ShouldBe(lab14.Defaults()
            .With(Lab14.ExtraId, Lab14.On)
            .With(Lab14.ExtraXId, -3)
            .With(Lab14.ExtraYId, 12));
        on.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_Lab14BadExtra_FallsBackAndNamesExtraOnly()
    {
        var lab14 = Lab14.Definition;

        // A rejected extra falls back to off, where xo does not apply: only extra is named.
        var result = LabLink.Parse(lab14, "extra=maybe&xo=7");

        result.Values.ShouldBe(lab14.Defaults());
        result.RejectedKeys.ShouldBe(["extra"]);
    }

    [Fact]
    public void Parse_RejectedKeys_InQueryOrderWithoutDuplicates()
    {
        var result = Parse("t=x&dist=uniform&b=-5&mu=1&n=0&a=x&s=zz&b=7&t=y&v=q&n=1");

        // mu does not apply under uniform; b is rejected by the constraint against the default a.
        result.RejectedKeys.ShouldBe(["t", "b", "n", "a", "s", "v"]);
    }

    [Theory]
    [InlineData("t=5")]
    [InlineData("t=abc")]
    [InlineData("t=-1")]
    public void Parse_NoProgress_IgnoresTWithoutRejecting(string pair)
    {
        var lab = ModeLab.Definition;

        var none = LabLink.Parse(lab, "mode=none&" + pair);
        none.Values.ShouldBe(lab.Defaults());
        none.Progress.ShouldBe(0);
        none.RejectedKeys.ShouldBeEmpty();

        var flat = LabLink.Parse(lab, "mode=bound&x=0&" + pair + "&s=zz");
        flat.Values.ShouldBe(lab.Defaults().With(ModeLab.ModeId, ModeLab.Bound).With(ModeLab.XId, 0));
        flat.Progress.ShouldBe(0);
        flat.RejectedKeys.ShouldBe(["s"]);
    }

    [Fact]
    public void Parse_Progress_KeepsTAsToday()
    {
        var lab = ModeLab.Definition;

        var kept = LabLink.Parse(lab, "mode=bound&t=5000");
        kept.Progress.ShouldBe(5_000);
        kept.RejectedKeys.ShouldBeEmpty();

        var malformed = LabLink.Parse(lab, "mode=size&t=abc");
        malformed.Progress.ShouldBe(0);
        malformed.RejectedKeys.ShouldBe(["t"]);
    }

    public static TheoryData<int, double, double, int> ModeLabRoundTripCases => new()
    {
        // mode, n, x, progress
        { ModeLab.None, 10, 1, 0 },
        { ModeLab.None, 10, 2.5, 0 },
        { ModeLab.Size, 20, 1, 0 },
        { ModeLab.Size, 20, 1, 20 },
        { ModeLab.Size, 1_000, 0, 7 },
        { ModeLab.Bound, 10, 1, 252 },
        { ModeLab.Bound, 10, 0.5, 3 },
        { ModeLab.Bound, 10, 0, 0 },
    };

    [Theory]
    [MemberData(nameof(ModeLabRoundTripCases))]
    public void Parse_ModeLabEveryMode_RoundTripsFormat(int mode, double size, double x, int progress)
    {
        var lab = ModeLab.Definition;
        var values = lab.Defaults().With(ModeLab.ModeId, mode).With(ModeLab.XId, x);
        if (mode == ModeLab.Size)
        {
            values = values.With(ModeLab.SizeId, size);
        }

        var seed = new Seed(0x00c0ffeeu);
        var result = LabLink.Parse(lab, LabLink.Format(lab, values, seed, progress));

        result.Values.ShouldBe(values);
        result.Seed.ShouldBe(seed);
        result.Progress.ShouldBe(progress);
        result.RejectedKeys.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_ProgressDependsOnParsedValues()
    {
        var lab = ModeLab.Definition;

        LabLink.Parse(lab, "mode=none&t=3").Progress.ShouldBe(0);
        LabLink.Parse(lab, "mode=size&n=20&t=3").Progress.ShouldBe(3);

        // An invalid x falls back to its default 1, so the state has progress and t is kept.
        var fallback = LabLink.Parse(lab, "mode=bound&x=9&t=3");
        fallback.Progress.ShouldBe(3);
        fallback.RejectedKeys.ShouldBe(["x"]);

        // An invalid mode falls back to none: no progress, so t is ignored.
        var noMode = LabLink.Parse(lab, "mode=what&n=20&t=3");
        noMode.Progress.ShouldBe(0);
        noMode.RejectedKeys.ShouldBe(["mode"]);
    }
}
