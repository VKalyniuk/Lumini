using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values for PositiveShareAt: mpmath 1.4.1 at 60 digits, printed to 25 significant
// digits, as sum(binomial(k, x) p^x (1 - p)^(k - x) for x in floor(k / 2) + 1..k) with p the exact
// double. The closed forms are checked at relative 1e-12 (or absolute 1e-12 near zero); values from
// Binomial.Mass at relative 1e-9 (spec Q-021 Acceptance).
public class Lab06TheoryTests
{
    private static readonly Lab06Parameters Defaults = Lab06Parameters.From(Lab06.Definition.Defaults());

    [Theory]
    [InlineData(0.5, 0, 0.0)]
    [InlineData(0.5, 100, 0.0)]
    [InlineData(0.75, 100, 50.0)]
    [InlineData(0.55, 1000, 100.0)]
    [InlineData(0.25, 1, -0.5)]
    [InlineData(0.0, 500, -500.0)]
    [InlineData(1.0, 500, 500.0)]
    public void MeanAt_IsKTimesTwoPMinusOne(double p, int k, double expected)
    {
        var theory = TheoryOf(p, Math.Max(k, 1));

        Close(theory.MeanAt(k), expected, 1e-12);
    }

    [Theory]
    [InlineData(0.5, 0, 0.0)]
    [InlineData(0.5, 100, 100.0)]
    [InlineData(0.75, 100, 75.0)]
    [InlineData(0.55, 1000, 990.0)]
    [InlineData(0.0, 500, 0.0)]
    [InlineData(1.0, 500, 0.0)]
    public void VarianceAt_IsFourKPOneMinusP(double p, int k, double expected)
    {
        var theory = TheoryOf(p, Math.Max(k, 1));

        Close(theory.VarianceAt(k), expected, 1e-12);
    }

    [Theory]
    [InlineData(0.5, 0, 0.0)]
    [InlineData(0.5, 100, 20.0)]
    [InlineData(0.5, 10_000, 200.0)]
    [InlineData(0.75, 100, 17.32050807568877293527446)] // 2 sqrt(75)
    [InlineData(1.0, 500, 0.0)]
    public void BandHalfWidthAt_IsTwoRootVariance(double p, int k, double expected)
    {
        var theory = TheoryOf(p, Math.Max(k, 1));

        Close(theory.BandHalfWidthAt(k), expected, 1e-12);
    }

    [Theory]
    [InlineData(0.5, 0, 0.0)]
    [InlineData(0.3, 0, 0.0)]
    [InlineData(0.75, 0, 0.0)]
    [InlineData(0.5, 3, 0.5)] // P(X >= 2) = 4 / 8
    [InlineData(0.5, 4, 0.3125)] // P(X >= 3) = 5 / 16
    [InlineData(0.75, 4, 0.73828125)] // 4 (3/4)^3 (1/4) + (3/4)^4 = 189 / 256
    [InlineData(0.75, 3, 0.84375)] // 3 (3/4)^2 (1/4) + (3/4)^3 = 54 / 64
    [InlineData(0.3, 7, 0.1260359999999999856055144)] // mpmath, P(X >= 4) at the double 0.3
    public void PositiveShareAt_IsBinomialMassAboveHalfK(double p, int k, double expected)
    {
        var theory = TheoryOf(p, Math.Max(k, 1));

        var actual = theory.PositiveShareAt(k);

        if (expected == 0.0)
        {
            actual.ShouldBe(0.0);
        }
        else
        {
            actual.ShouldBe(expected, 1e-9 * expected);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(500)]
    public void PositiveShareAt_PZeroAndOne_AreZeroAndOne(int k)
    {
        TheoryOf(0.0, 500).PositiveShareAt(k).ShouldBe(0.0);
        TheoryOf(1.0, 500).PositiveShareAt(k).ShouldBe(1.0);
    }

    [Theory]
    [InlineData(0.5, 1, 0.5)]
    [InlineData(0.5, 2, 0.25)]
    [InlineData(0.5, 100, 0.4602053813064106192509365)]
    [InlineData(0.5, 10_000, 0.4960106769303089231197799)]
    [InlineData(0.55, 1_000, 0.9991534507833807496757595)]
    public void PositiveShareAt_ReferenceValues(double p, int k, double expected)
    {
        TheoryOf(p, k).PositiveShareAt(k).ShouldBe(expected, 1e-9 * expected);
    }

    [Theory]
    [InlineData(0.45, 10_000, 5.326582723534658727461879e-24)]
    [InlineData(0.3, 2_000, 2.534139932169014189618138e-78)]
    public void PositiveShareAt_SmallUpperTail_KeepsRelativeAccuracy(double p, int k, double expected)
    {
        TheoryOf(p, k).PositiveShareAt(k).ShouldBe(expected, 1e-9 * expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(501)]
    [InlineData(int.MaxValue)]
    public void MeanVarianceBandAndShareAt_KOutsideZeroToSteps_Throw(int k)
    {
        var theory = Lab06Theory.For(Defaults);
        theory.Steps.ShouldBe(500);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.MeanAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.VarianceAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.BandHalfWidthAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PositiveShareAt(k));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.25, 1.0 / 3.0)] // asin(1/2) = pi / 6
    [InlineData(0.5, 0.5)] // asin(sqrt(1/2)) = pi / 4
    [InlineData(0.75, 2.0 / 3.0)] // asin(sqrt(3)/2) = pi / 3
    [InlineData(1.0, 1.0)] // asin(1) = pi / 2
    public void ArcsineCdf_ReferenceValues(double x, double expected)
    {
        Close(Lab06Theory.ArcsineCdf(x), expected, 1e-12);
    }

    [Theory]
    [InlineData(-1e-300)]
    [InlineData(-0.1)]
    [InlineData(1.0000000000000002)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void ArcsineCdf_OutsideUnitOrNaN_Throws(double x)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Lab06Theory.ArcsineCdf(x));
    }

    [Fact]
    public void ArcsineMass_SumsToOneAndIsSymmetric()
    {
        var sum = 0.0;
        for (var bin = 0; bin < Lab06.TimeAboveBinCount; bin++)
        {
            var mass = Lab06Theory.ArcsineMass(bin);
            mass.ShouldBeGreaterThan(0.0);
            sum += mass;
            mass.ShouldBe(Lab06Theory.ArcsineMass(Lab06.TimeAboveBinCount - 1 - bin), 1e-12 * mass);
        }

        sum.ShouldBe(1.0, 1e-12);

        // The first bin, 2 / pi asin(sqrt(1/20)), and the middle bins are the smallest (U-shaped density).
        Lab06Theory.ArcsineMass(0).ShouldBe(2 / Math.PI * Math.Asin(Math.Sqrt(0.05)), 1e-12);
        Lab06Theory.ArcsineMass(0).ShouldBeGreaterThan(Lab06Theory.ArcsineMass(9));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(20)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void ArcsineMass_OutsideBins_Throws(int bin)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Lab06Theory.ArcsineMass(bin));
    }

    [Fact]
    public void IsFair_IsExactlyHalf()
    {
        TheoryOf(0.5, 500).IsFair.ShouldBeTrue();
        TheoryOf(Math.BitIncrement(0.5), 500).IsFair.ShouldBeFalse();
        TheoryOf(Math.BitDecrement(0.5), 500).IsFair.ShouldBeFalse();
        TheoryOf(0.55, 500).IsFair.ShouldBeFalse();
        TheoryOf(0.0, 500).IsFair.ShouldBeFalse();
        TheoryOf(1.0, 500).IsFair.ShouldBeFalse();
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab06Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { UpProbability = -0.1 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { UpProbability = 1.1 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { UpProbability = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { Steps = 0 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { Steps = 10_001 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { Paths = 0 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { Paths = 5_001 }));
        Should.Throw<ArgumentException>(() => Lab06Theory.For(Defaults with { Steps = 10_000, Paths = 501 }));

        var atLimit = Lab06Theory.For(Defaults with { Steps = 10_000, Paths = 500 });
        atLimit.Steps.ShouldBe(10_000);
        atLimit.UpProbability.ShouldBe(0.5);
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        foreach (var parameters in new[]
        {
            Defaults with { Steps = 200, Paths = 30 },
            Defaults with { UpProbability = 0.55, Steps = 120, Paths = 7 },
            Defaults with { UpProbability = 0, Steps = 1, Paths = 1 },
            Defaults with { UpProbability = 1, Steps = 50, Paths = 3 },
        })
        {
            var theory = Lab06Theory.For(parameters);
            var run = new Lab06Run(parameters, Seed.Default);
            var unfilled = Lab06Run.Unfilled(parameters, Seed.Default);

            foreach (var expected in new[] { run.Snapshot(0).Theory, run.Snapshot(run.Max).Theory, unfilled.Snapshot(0).Theory, unfilled.Provisional(run.Max).Theory })
            {
                expected.ShouldBe(theory);
                expected.UpProbability.ShouldBe(parameters.UpProbability);
                expected.Steps.ShouldBe(parameters.Steps);
                foreach (var k in new[] { 0, 1, parameters.Steps })
                {
                    BitConverter.DoubleToInt64Bits(expected.MeanAt(k)).ShouldBe(BitConverter.DoubleToInt64Bits(theory.MeanAt(k)));
                    BitConverter.DoubleToInt64Bits(expected.VarianceAt(k)).ShouldBe(BitConverter.DoubleToInt64Bits(theory.VarianceAt(k)));
                    BitConverter.DoubleToInt64Bits(expected.PositiveShareAt(k)).ShouldBe(BitConverter.DoubleToInt64Bits(theory.PositiveShareAt(k)));
                }
            }
        }
    }

    private static Lab06Theory TheoryOf(double p, int steps) =>
        Lab06Theory.For(Defaults with { UpProbability = p, Steps = steps });

    // Relative tolerance, or absolute near zero (Q-003).
    private static void Close(double actual, double expected, double tolerance) =>
        actual.ShouldBe(expected, Math.Abs(expected) < 1 ? tolerance : tolerance * Math.Abs(expected));
}
