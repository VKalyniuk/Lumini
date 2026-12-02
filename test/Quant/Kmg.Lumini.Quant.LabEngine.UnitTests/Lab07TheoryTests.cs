using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values: pi (4 - pi) and 32 / 3 - pi^2 in 28-digit decimal arithmetic, printed to 20
// significant digits; the standard errors are sqrt(v / k) of those.
public class Lab07TheoryTests
{
    private static readonly Lab07Parameters Defaults = Lab07Parameters.From(Lab07.Definition.Defaults());

    [Fact]
    public void For_HitVariance_IsPiTimesFourMinusPi()
    {
        var theory = Lab07Theory.For(Defaults with { Estimator = Lab07Estimator.HitOrMiss });

        Lab07Theory.HitVariance.ShouldBe(2.6967662132698143350, 1e-14);
        Bits(Lab07Theory.HitVariance).ShouldBe(Bits(Math.PI * (4 - Math.PI)));
        Bits(theory.VariancePerPoint).ShouldBe(Bits(Lab07Theory.HitVariance));
        Bits(theory.Pi).ShouldBe(Bits(Math.PI));
    }

    [Fact]
    public void For_MeanValueVariance_IsThirtyTwoThirdsMinusPiSquared()
    {
        var theory = Lab07Theory.For(Defaults with { Estimator = Lab07Estimator.MeanValue });

        Lab07Theory.MeanValueVariance.ShouldBe(0.79706226557730804783, 1e-14);
        Bits(Lab07Theory.MeanValueVariance).ShouldBe(Bits(32.0 / 3 - Math.PI * Math.PI));
        Bits(theory.VariancePerPoint).ShouldBe(Bits(Lab07Theory.MeanValueVariance));
        Bits(theory.Pi).ShouldBe(Bits(Math.PI));
    }

    [Theory]
    [InlineData(Lab07Estimator.HitOrMiss, Lab07Theory.HitVariance)]
    [InlineData(Lab07Estimator.MeanValue, Lab07Theory.MeanValueVariance)]
    public void For_VariancePerPoint_FollowsEstimator(Lab07Estimator estimator, double expected)
    {
        foreach (var parameters in new[]
        {
            Defaults with { Estimator = estimator },
            new Lab07Parameters(1, estimator, 1),
            new Lab07Parameters(5_000, estimator, 1_000),
        })
        {
            var theory = Lab07Theory.For(parameters);

            theory.Estimator.ShouldBe(estimator);
            Bits(theory.VariancePerPoint).ShouldBe(Bits(expected));
            theory.ShouldBe(Lab07Theory.For(Defaults with { Estimator = estimator }));
        }

        Lab07Theory.For(Defaults with { Estimator = Lab07Estimator.HitOrMiss })
            .ShouldNotBe(Lab07Theory.For(Defaults with { Estimator = Lab07Estimator.MeanValue }));
    }

    [Theory]
    [InlineData(Lab07Estimator.HitOrMiss, 1, 1.6421833677363238765)]
    [InlineData(Lab07Estimator.HitOrMiss, 100, 0.16421833677363238765)]
    [InlineData(Lab07Estimator.HitOrMiss, 1_000_000, 0.0016421833677363238765)]
    [InlineData(Lab07Estimator.MeanValue, 1, 0.89278343710964309524)]
    [InlineData(Lab07Estimator.MeanValue, 100, 0.089278343710964309524)]
    [InlineData(Lab07Estimator.MeanValue, 1_000_000, 0.00089278343710964309524)]
    public void StandardErrorAt_IsRootVarianceOverK(Lab07Estimator estimator, int k, double expected)
    {
        var theory = Lab07Theory.For(Defaults with { Estimator = estimator });

        var standardError = theory.StandardErrorAt(k);

        standardError.IsDefined.ShouldBeTrue();
        Bits(standardError.Value).ShouldBe(Bits(Math.Sqrt(theory.VariancePerPoint / k)));
        standardError.Value.ShouldBe(expected, expected * 1e-14);
    }

    [Theory]
    [InlineData(Lab07Estimator.HitOrMiss)]
    [InlineData(Lab07Estimator.MeanValue)]
    public void StandardErrorAt_Zero_IsUndefinedNeedingOne(Lab07Estimator estimator)
    {
        var standardError = Lab07Theory.For(Defaults with { Estimator = estimator }).StandardErrorAt(0);

        standardError.IsDefined.ShouldBeFalse();
        standardError.Reason.ShouldBe(new NeedsAtLeastObservations(1));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void StandardErrorAt_Negative_Throws(int k)
    {
        var theory = Lab07Theory.For(Defaults);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.StandardErrorAt(k)).ParamName.ShouldBe("k");
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab07Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Points = 0 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Points = 1_000_001 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Estimator = (Lab07Estimator)2 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Estimator = (Lab07Estimator)(-1) }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Replicates = 0 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Replicates = 1_001 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Points = 1_000_000, Replicates = 6 }));
        Should.Throw<ArgumentException>(() => Lab07Theory.For(Defaults with { Points = 5_001, Replicates = 1_000 }));
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        foreach (var parameters in new[]
        {
            Defaults,
            new Lab07Parameters(40, Lab07Estimator.MeanValue, 3),
            new Lab07Parameters(1, Lab07Estimator.HitOrMiss, 1),
        })
        {
            var expected = Lab07Theory.For(parameters);
            var run = new Lab07Run(parameters with { Points = Math.Min(parameters.Points, 40) }, Seed.Default);
            run.Snapshot(run.Max).Theory.ShouldBe(expected);
            run.Snapshot(0).Theory.ShouldBe(expected);
            Lab07Run.Unfilled(parameters, Seed.Default).Snapshot(0).Theory.ShouldBe(expected);

            // A snapshot's standard error is the theory's at its prefix.
            var standardError = run.Snapshot(run.Max).StandardError;
            Bits(standardError.Value).ShouldBe(Bits(expected.StandardErrorAt(run.Max).Value));
        }
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);
}
