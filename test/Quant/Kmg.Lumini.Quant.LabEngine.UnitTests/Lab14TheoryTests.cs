using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Doubles are checked at relative 1e-12 (or absolute 1e-12 near zero) (spec Q-065 Acceptance).
public class Lab14TheoryTests
{
    private static readonly Lab14Parameters Defaults = Lab14Parameters.From(Lab14.Definition.Defaults());

    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double Q = -Normal.InverseCdf(0.001);

    [Theory]
    [InlineData(1.0, 0.0, 1.0)]
    [InlineData(2.0, 1.0, 28.0)]
    [InlineData(3.0, 2.0, 171.0)]
    [InlineData(0.5, 1.5, 3.0625)]
    [InlineData(0.0, 2.0, 0.0)]
    public void NoiseVariance_IsSSquaredTimesOnePlusThreeHPlusThreeHSquared(double noise, double heteroskedasticity, double expected)
    {
        var theory = TheoryOf(noise: noise, heteroskedasticity: heteroskedasticity);

        Close(theory.NoiseVariance, expected);
        Close(theory.ResidualStandardError, Math.Sqrt(expected));

        // It is the mean of s^2 (1 + h|x|)^2 over x uniform on [-3, 3]: the midpoint rule over
        // [0, 3] of a quadratic misses its mean by exactly 9 h^2 / (12 m^2), added back here.
        const int m = 1_000;
        var sum = 0.0;
        for (var i = 0; i < m; i++)
        {
            var x = 3.0 * (i + 0.5) / m;
            var spread = 1 + heteroskedasticity * x;
            sum += spread * spread;
        }

        var quadrature = noise * noise * (sum / m + heteroskedasticity * heteroskedasticity * 3.0 * 3.0 / (12.0 * m * m));
        Close(theory.NoiseVariance, quadrature);
    }

    [Theory]
    [InlineData(0.8, 1.0, 0.0, 1.92 / 2.92)]
    [InlineData(0.0, 1.0, 0.0, 0.0)]
    [InlineData(1.0, 0.0, 0.0, 1.0)]
    [InlineData(-3.0, 3.0, 2.0, 27.0 / 198.0)]
    [InlineData(0.8, 1.0, 1.5, 1.92 / (1.92 + 12.25))]
    public void RSquared_IsThreeSlopeSquaredOverThatPlusNoiseVariance(
        double slope, double noise, double heteroskedasticity, double expected)
    {
        var theory = TheoryOf(slope: slope, noise: noise, heteroskedasticity: heteroskedasticity);

        theory.RSquared.IsDefined.ShouldBeTrue();
        Close(theory.RSquared.Value, expected);
        theory.RSquared.Value.ShouldBe(3 * slope * slope / (3 * slope * slope + theory.NoiseVariance));
        theory.Correlation.IsDefined.ShouldBeTrue();
        Close(theory.Correlation.Value * theory.Correlation.Value, expected);
    }

    [Fact]
    public void RSquaredAndCorrelation_ZeroSlopeAndZeroNoise_AreUndefinedNoSpread()
    {
        foreach (var heteroskedasticity in new[] { 0.0, 2.0 })
        {
            var theory = TheoryOf(slope: 0, noise: 0, heteroskedasticity: heteroskedasticity);

            theory.NoiseVariance.ShouldBe(0);
            theory.RSquared.IsDefined.ShouldBeFalse();
            theory.RSquared.Reason.ShouldBe(new NoSpread());
            theory.Correlation.IsDefined.ShouldBeFalse();
            theory.Correlation.Reason.ShouldBe(new NoSpread());
        }
    }

    [Theory]
    [InlineData(0.0, 5e-324)]
    [InlineData(1e-200, 0.0)]
    public void RSquaredAndCorrelation_UnderflowingDenominator_AreUndefinedNoSpread(double slope, double noise)
    {
        // The test is on the computed 3 b1^2 + NoiseVariance, which underflows to 0 although a
        // parameter is not 0.
        var theory = TheoryOf(slope: slope, noise: noise);

        (3 * slope * slope + theory.NoiseVariance).ShouldBe(0);
        theory.RSquared.IsDefined.ShouldBeFalse();
        theory.RSquared.Reason.ShouldBe(new NoSpread());
        theory.Correlation.IsDefined.ShouldBeFalse();
        theory.Correlation.Reason.ShouldBe(new NoSpread());
    }

    [Theory]
    [InlineData(0.8, 1.0, 0.0)]
    [InlineData(-0.8, 1.0, 0.0)]
    [InlineData(3.0, 0.0, 0.0)]
    [InlineData(-3.0, 0.0, 0.0)]
    [InlineData(-1.5, 2.0, 1.5)]
    [InlineData(0.0, 1.0, 0.0)]
    public void Correlation_HasTheSignOfTheSlope(double slope, double noise, double heteroskedasticity)
    {
        var theory = TheoryOf(slope: slope, noise: noise, heteroskedasticity: heteroskedasticity);

        theory.Correlation.IsDefined.ShouldBeTrue();
        Math.Sign(theory.Correlation.Value).ShouldBe(Math.Sign(slope));
        theory.Correlation.Value.ShouldBe(Math.Sign(slope) * Math.Sqrt(theory.RSquared.Value));
        Math.Abs(theory.Correlation.Value).ShouldBeLessThanOrEqualTo(1);
    }

    [Theory]
    [InlineData(1.0, 0.8, 1.0, 0.0)]
    [InlineData(-5.0, -3.0, 3.0, 2.0)]
    [InlineData(5.0, 3.0, 0.0, 1.0)]
    [InlineData(0.0, 0.0, 0.5, 1.5)]
    public void YRange_IsLineOverTheDesignWidenedByWidestNoiseQuantile(
        double intercept, double slope, double noise, double heteroskedasticity)
    {
        var theory = TheoryOf(intercept: intercept, slope: slope, noise: noise, heteroskedasticity: heteroskedasticity);
        var left = intercept - 3 * slope;
        var right = intercept + 3 * slope;
        var widest = noise * (1 + 3 * heteroskedasticity);

        Close(theory.LineAt(-3), left);
        Close(theory.LineAt(3), right);
        Close(theory.LineAt(0), intercept);
        Close(theory.YRange.Lower, Math.Min(left, right) - Q * widest);
        Close(theory.YRange.Upper, Math.Max(left, right) + Q * widest);
        Should.Throw<ArgumentOutOfRangeException>(() => theory.LineAt(double.NaN));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.LineAt(double.NegativeInfinity));

        // q is the 99.9 % quantile, about 3.09.
        Q.ShouldBe(3.090232306167813, 1e-12);

        // The range moves with the model values only: neither n, the trial line, the extra point
        // nor the views enter it.
        var other = Lab14Theory.For(Defaults with
        {
            Intercept = intercept,
            Slope = slope,
            Noise = noise,
            Heteroskedasticity = heteroskedasticity,
            Points = 3,
            TrialIntercept = -10,
            TrialSlope = 5,
            HasExtra = true,
            ExtraX = 6,
            ExtraY = -15,
            ShowSquares = true,
            ShowReverse = true,
        });
        other.YRange.ShouldBe(theory.YRange);
        other.NoiseVariance.ShouldBe(theory.NoiseVariance);
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab14Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Intercept = -5.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Intercept = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Slope = 3.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Noise = -0.001 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Noise = double.PositiveInfinity }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Heteroskedasticity = 2.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Points = 2 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { Points = 1_001 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { TrialIntercept = 10.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { TrialSlope = -5.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { HasExtra = true, ExtraX = 6.1 }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { HasExtra = true, ExtraY = -15.1 }));

        // With the extra point off, xo and yo are not range-checked but must be finite.
        Lab14Theory.For(Defaults with { ExtraX = 100, ExtraY = -100 }).ShouldNotBeNull();
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { ExtraX = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab14Theory.For(Defaults with { ExtraY = double.PositiveInfinity }));
    }

    [Theory]
    [InlineData(1.0, 0.8, 1.0, 0.0, 50, false)]
    [InlineData(-5.0, -3.0, 0.0, 2.0, 3, true)]
    [InlineData(5.0, 3.0, 3.0, 2.0, 1_000, true)]
    [InlineData(0.0, 0.0, 0.0, 0.0, 20, false)]
    [InlineData(0.0, 0.0, 5e-324, 1.0, 30, true)]
    [InlineData(1.0, 0.8, 1e-160, 0.5, 57, false)]
    public void For_EqualsSnapshotTheory(
        double intercept,
        double slope,
        double noise,
        double heteroskedasticity,
        int points,
        bool hasExtra)
    {
        var parameters = Defaults with
        {
            Intercept = intercept,
            Slope = slope,
            Noise = noise,
            Heteroskedasticity = heteroskedasticity,
            Points = points,
            HasExtra = hasExtra,
        };
        var expected = Lab14Theory.For(parameters);

        // A snapshot at 0 of an unfilled run, and at n and below of a complete one.
        var complete = new Lab14Run(parameters, Seed.Default);
        var snapshots = new[]
        {
            Lab14Run.Unfilled(parameters, Seed.Default).Snapshot(0),
            complete.Snapshot(points),
            complete.Snapshot(points / 2),
            complete.Provisional(1),
        };

        foreach (var snapshot in snapshots)
        {
            var actual = snapshot.Theory;
            actual.ShouldNotBeSameAs(expected);
            Bits(actual.Intercept).ShouldBe(Bits(expected.Intercept), "b0");
            Bits(actual.Slope).ShouldBe(Bits(expected.Slope), "b1");
            Bits(actual.Noise).ShouldBe(Bits(expected.Noise), "s");
            Bits(actual.Heteroskedasticity).ShouldBe(Bits(expected.Heteroskedasticity), "h");
            Bits(actual.NoiseVariance).ShouldBe(Bits(expected.NoiseVariance), "noise variance");
            Bits(actual.ResidualStandardError).ShouldBe(Bits(expected.ResidualStandardError), "residual SE");
            AssertEstimateEqual(expected.RSquared, actual.RSquared, "R^2");
            AssertEstimateEqual(expected.Correlation, actual.Correlation, "r");
            Bits(actual.YRange.Lower).ShouldBe(Bits(expected.YRange.Lower), "y lower");
            Bits(actual.YRange.Upper).ShouldBe(Bits(expected.YRange.Upper), "y upper");
            Bits(actual.LineAt(2.5)).ShouldBe(Bits(expected.LineAt(2.5)), "line");
        }
    }

    private static void AssertEstimateEqual(Estimate expected, Estimate actual, string what)
    {
        actual.IsDefined.ShouldBe(expected.IsDefined, what);
        if (expected.IsDefined)
        {
            Bits(actual.Value).ShouldBe(Bits(expected.Value), what);
        }
        else
        {
            actual.Reason.ShouldBe(expected.Reason, what);
        }
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    private static Lab14Theory TheoryOf(
        double intercept = 1,
        double slope = 0.8,
        double noise = 1,
        double heteroskedasticity = 0) =>
        Lab14Theory.For(Defaults with
        {
            Intercept = intercept,
            Slope = slope,
            Noise = noise,
            Heteroskedasticity = heteroskedasticity,
        });

    private static void Close(double actual, double expected, double relative = 1e-12)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance);
    }
}
