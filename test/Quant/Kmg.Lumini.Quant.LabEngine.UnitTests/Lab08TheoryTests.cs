using Kmg.Lumini.Quant.LabEngine.Distributions;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values for NegativeShareAt: mpmath 1.4.1 at 60 digits, printed to 25 significant
// digits, as ncdf(-(S0 + nu t) / (sigma_abs sqrt(t))). Doubles are checked at relative 1e-12 (or
// absolute 1e-12 near zero); Normal.Cdf values at relative 1e-12 (spec Q-028 Acceptance).
public class Lab08TheoryTests
{
    private static readonly Lab08Parameters Defaults = Lab08Parameters.From(Lab08.Definition.Defaults());

    // The 99.9 % quantile of the standard normal, by the engine's own inverse CDF (ENG-52).
    private static readonly double Q = -Normal.InverseCdf(0.001);

    [Theory]
    [InlineData(1.0, 250, 0, 0.0)]
    [InlineData(1.0, 250, 250, 1.0)]
    [InlineData(1.0, 250, 125, 0.5)]
    [InlineData(5.0, 1_000, 1, 0.005)]
    [InlineData(0.1, 10, 3, 0.03)]
    [InlineData(4.0, 250, 100, 1.6)]
    public void TimeAt_IsKTimesHorizonOverSteps(double horizon, int steps, int k, double expected)
    {
        var theory = TheoryOf(horizon: horizon, steps: steps);

        Close(theory.TimeAt(k), expected);
        theory.TimeAt(k).ShouldBe(k * horizon / steps);
    }

    [Theory]
    [InlineData(100.0, 0.0, 1.0, 250, 0, 100.0)]
    [InlineData(100.0, 0.0, 1.0, 250, 250, 100.0)]
    [InlineData(100.0, 20.0, 1.0, 250, 250, 120.0)]
    [InlineData(100.0, -20.0, 1.0, 250, 125, 90.0)]
    [InlineData(10.0, 5.0, 1.0, 50, 25, 12.5)]
    [InlineData(0.0, -50.0, 5.0, 1_000, 1_000, -250.0)]
    public void PriceMeanAt_IsInitialPricePlusDriftTimesTime(
        double initialPrice, double drift, double horizon, int steps, int k, double expected)
    {
        var theory = TheoryOf(initialPrice: initialPrice, drift: drift, horizon: horizon, steps: steps);

        Close(theory.PriceMeanAt(k), expected);
    }

    [Theory]
    [InlineData(20.0, 1.0, 250, 0, 0.0)]
    [InlineData(20.0, 1.0, 250, 250, 400.0)]
    [InlineData(20.0, 1.0, 250, 125, 200.0)]
    [InlineData(0.5, 0.1, 10, 10, 0.025)]
    [InlineData(50.0, 5.0, 1_000, 1_000, 12_500.0)]
    public void PriceVarianceAt_IsSigmaSquaredTimesTime(double volatility, double horizon, int steps, int k, double expected)
    {
        var theory = TheoryOf(volatility: volatility, horizon: horizon, steps: steps);

        Close(theory.PriceVarianceAt(k), expected);
    }

    [Theory]
    [InlineData(20.0, 1.0, 250, 0, 0.0)]
    [InlineData(20.0, 1.0, 250, 250, 40.0)]
    [InlineData(20.0, 4.0, 250, 250, 80.0)]
    [InlineData(5.0, 0.25, 250, 250, 5.0)]
    [InlineData(20.0, 1.0, 250, 125, 28.28427124746190097603377)] // 40 sqrt(0.5)
    public void BandHalfWidthAt_IsTwoSigmaRootTime(double volatility, double horizon, int steps, int k, double expected)
    {
        var theory = TheoryOf(volatility: volatility, horizon: horizon, steps: steps);

        Lab08.BandZ.ShouldBe(2);
        Close(theory.BandHalfWidthAt(k), expected);
    }

    [Theory]
    [InlineData(1.0, 250, 0)]
    [InlineData(1.0, 250, 125)]
    [InlineData(5.0, 1_000, 999)]
    [InlineData(0.1, 10, 10)]
    public void BrownianVarianceAt_IsTime(double horizon, int steps, int k)
    {
        var theory = TheoryOf(horizon: horizon, steps: steps);

        theory.BrownianVarianceAt(k).ShouldBe(theory.TimeAt(k));
    }

    [Theory]
    [InlineData(100.0, 20.0, 0.0, 1.0, 250, 250, 2.866515718791939116737523e-7)] // defaults at K: Phi(-5)
    [InlineData(0.0, 20.0, 0.0, 1.0, 250, 250, 0.5)] // s0 0: Phi(0)
    [InlineData(0.0, 0.5, 0.0, 0.1, 10, 1, 0.5)]
    [InlineData(20.0, 20.0, 0.0, 5.0, 250, 250, 0.327360423009288514701618)] // Phi(-1 / sqrt(5))
    [InlineData(10.0, 20.0, 5.0, 1.0, 100, 100, 0.2266273523768681993270622)] // Phi(-0.75)
    [InlineData(100.0, 20.0, -20.0, 1.0, 250, 125, 9.830802207714437381395802e-11)] // Phi(-90 / (20 sqrt(0.5)))
    public void NegativeShareAt_ReferenceValues(
        double initialPrice, double volatility, double drift, double horizon, int steps, int k, double expected)
    {
        var theory = TheoryOf(initialPrice, volatility, drift, horizon, steps);

        theory.NegativeShareAt(k).ShouldBe(expected, 1e-12 * expected);
    }

    [Theory]
    [InlineData(100.0, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(0.0, -50.0)]
    [InlineData(200.0, 50.0)]
    public void NegativeShareAt_StepZero_IsZero(double initialPrice, double drift)
    {
        TheoryOf(initialPrice: initialPrice, drift: drift).NegativeShareAt(0).ShouldBe(0.0);
    }

    [Theory]
    [InlineData(100.0, 20.0, 0.0, 1.0, 250, 250, 100.0)]
    [InlineData(100.0, 20.0, 0.0, 1.0, 250, 250, 130.0)]
    [InlineData(10.0, 20.0, 5.0, 1.0, 50, 25, -3.0)]
    [InlineData(0.0, 0.5, -50.0, 0.1, 10, 1, 7.0)]
    public void PriceDensityAt_IsNormalDensity(
        double initialPrice, double volatility, double drift, double horizon, int steps, int k, double x)
    {
        var theory = TheoryOf(initialPrice, volatility, drift, horizon, steps);
        var t = k * horizon / steps;
        var mean = initialPrice + drift * t;
        var variance = volatility * volatility * t;
        var expected = Math.Exp(-(x - mean) * (x - mean) / (2 * variance)) / Math.Sqrt(2 * Math.PI * variance);

        Close(theory.PriceDensityAt(k, x), expected);
    }

    [Fact]
    public void PriceDensityAt_StepZero_Throws()
    {
        var theory = Lab08Theory.For(Defaults);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceDensityAt(0, 100));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceDensityAt(-1, 100));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceDensityAt(251, 100));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceDensityAt(1, double.NaN));
    }

    [Theory]
    [InlineData(0.0, 0.3989422804014326779399461)]
    [InlineData(1.0, 0.2419707245191433497978302)]
    [InlineData(-1.0, 0.2419707245191433497978302)]
    [InlineData(4.0, 0.0001338302257648853517740745)]
    [InlineData(-2.5, 0.01752830049356853736215832)]
    public void IncrementDensity_IsStandardNormalDensity(double z, double expected)
    {
        Close(Lab08Theory.IncrementDensity(z), expected);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab08Theory.IncrementDensity(double.NaN));
    }

    [Theory]
    [InlineData(100.0, 20.0, 1.0)]
    [InlineData(0.0, 0.5, 0.1)]
    [InlineData(200.0, 50.0, 5.0)]
    [InlineData(20.0, 20.0, 5.0)]
    public void PriceRange_ZeroDrift_IsHorizonQuantilesAndIndependentOfSteps(
        double initialPrice, double volatility, double horizon)
    {
        var expected = new NormalDistribution(initialPrice, volatility * Math.Sqrt(horizon)).BinRange;

        var range = TheoryOf(initialPrice, volatility, 0, horizon, 250).PriceRange;

        Close(range.Lower, expected.Lower);
        Close(range.Upper, expected.Upper);
        TheoryOf(initialPrice, volatility, 0, horizon, 10).PriceRange.ShouldBe(range);
        TheoryOf(initialPrice, volatility, 0, horizon, 1_000).PriceRange.ShouldBe(range);
    }

    [Theory]
    [InlineData(100.0, 0.5, 5.0, 1.0)]
    [InlineData(0.0, 0.5, 5.0, 1.0)]
    [InlineData(100.0, 0.5, 50.0, 5.0)]
    [InlineData(0.0, 0.5, 50.0, 5.0)]
    [InlineData(200.0, 0.5, -50.0, 5.0)]
    [InlineData(100.0, 0.5, -5.0, 1.0)]
    public void PriceRange_StrongDrift_ContainsInitialPrice(
        double initialPrice, double volatility, double drift, double horizon)
    {
        var range = TheoryOf(initialPrice, volatility, drift, horizon).PriceRange;

        range.Lower.ShouldBeLessThan(initialPrice);
        range.Upper.ShouldBeGreaterThan(initialPrice);
        range.Upper.ShouldBeGreaterThanOrEqualTo(initialPrice + drift * horizon + Q * volatility * Math.Sqrt(horizon) - 1e-9);
        range.Lower.ShouldBeLessThanOrEqualTo(initialPrice + drift * horizon - Q * volatility * Math.Sqrt(horizon) + 1e-9);
    }

    [Theory]
    [InlineData(-0.5, 1.0, 5.0)] // the spec's case: t* = a^2 / 1 = 9.55 >= T, so the maximum is at T
    [InlineData(-5.0, 1.0, 5.0)] // t* = a^2 / 100 = 0.0955, an interior maximum
    [InlineData(-50.0, 50.0, 5.0)] // t* = a^2 / 4, about 2.39, an interior maximum
    public void PriceRange_InteriorExtremum_IsTheEnvelopeMaximumOrMinimum(double drift, double volatility, double horizon)
    {
        const double initialPrice = 100;
        var a = Q * volatility;

        // nu < 0: the upper end is the maximum over [0, T] of S0 + nu t + a sqrt(t).
        var upper = TheoryOf(initialPrice, volatility, drift, horizon).PriceRange.Upper;
        Close(upper, MaximumOverHorizon(t => initialPrice + drift * t + a * Math.Sqrt(t), horizon), 1e-9);

        // Mirrored, nu > 0: the lower end is the minimum over [0, T] of S0 + nu t - a sqrt(t).
        var lower = TheoryOf(initialPrice, volatility, -drift, horizon).PriceRange.Lower;
        Close(lower, -MaximumOverHorizon(t => -(initialPrice - drift * t - a * Math.Sqrt(t)), horizon), 1e-9);

        var peak = a * a / (4 * drift * drift);
        if (peak < horizon)
        {
            Close(upper, initialPrice + a * a / (4 * -drift));
            Close(lower, initialPrice - a * a / (4 * -drift));
        }
        else
        {
            Close(upper, initialPrice + drift * horizon + a * Math.Sqrt(horizon));
            Close(lower, initialPrice - drift * horizon - a * Math.Sqrt(horizon));
        }
    }

    [Theory]
    [InlineData(100.0, 20.0, 0.0, 1.0, 250)]
    [InlineData(10.0, 20.0, 5.0, 1.0, 50)]
    [InlineData(0.0, 0.5, 50.0, 5.0, 1_000)]
    [InlineData(200.0, 0.5, -50.0, 5.0, 10)]
    [InlineData(100.0, 1.0, -5.0, 5.0, 1_000)]
    [InlineData(20.0, 50.0, -50.0, 0.1, 10)]
    public void PriceRange_ContainsEveryStepsBand(
        double initialPrice, double volatility, double drift, double horizon, int steps)
    {
        var theory = TheoryOf(initialPrice, volatility, drift, horizon, steps);
        var (lower, upper) = theory.PriceRange;

        for (var k = 0; k <= steps; k++)
        {
            var mean = theory.PriceMeanAt(k);
            var half = theory.BandHalfWidthAt(k);
            (mean - half).ShouldBeGreaterThanOrEqualTo(lower, $"k = {k}");
            (mean + half).ShouldBeLessThanOrEqualTo(upper, $"k = {k}");
        }
    }

    [Theory]
    [InlineData(100.0, 20.0, 0.0, 0.2, 0.0)]
    [InlineData(100.0, 5.0, 20.0, 0.05, 0.2)]
    [InlineData(40.0, 20.0, -20.0, 0.5, -0.5)]
    [InlineData(200.0, 0.5, 50.0, 0.0025, 0.25)]
    [InlineData(1e-150, 50.0, -50.0, 5e151, -5e151)]
    public void GbmVolatilityAndDrift_AreSigmaAndNuOverInitialPrice(
        double initialPrice, double volatility, double drift, double expectedVolatility, double expectedDrift)
    {
        var theory = TheoryOf(initialPrice: initialPrice, volatility: volatility, drift: drift);

        theory.GbmVolatility.IsDefined.ShouldBeTrue();
        theory.GbmDrift.IsDefined.ShouldBeTrue();
        Close(theory.GbmVolatility.Value, expectedVolatility);
        Close(theory.GbmDrift.Value, expectedDrift);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1e-310)]
    [InlineData(1e-200)]
    [InlineData(1e-160)]
    public void GbmVolatilityAndDrift_InitialPriceZeroOrSubnormal_AreUndefinedWithReason(double initialPrice)
    {
        var theory = TheoryOf(initialPrice: initialPrice);

        theory.GbmVolatility.IsDefined.ShouldBeFalse();
        theory.GbmVolatility.Reason.ShouldBe(new NoGeometricVolatility());
        theory.GbmDrift.IsDefined.ShouldBeFalse();
        theory.GbmDrift.Reason.ShouldBe(new NoGeometricVolatility());

        // Every other value stays defined and finite.
        double.IsFinite(theory.PriceRange.Lower).ShouldBeTrue();
        double.IsFinite(theory.PriceRange.Upper).ShouldBeTrue();
        theory.NegativeShareAt(theory.Steps).ShouldBe(0.5, 1e-12);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(251)]
    [InlineData(int.MaxValue)]
    public void AtStep_KOutsideZeroToSteps_Throws(int k)
    {
        var theory = Lab08Theory.For(Defaults);
        theory.Steps.ShouldBe(250);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.TimeAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceMeanAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceVarianceAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.BandHalfWidthAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.BrownianVarianceAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.NegativeShareAt(k));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.PriceDensityAt(k, 100));
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab08Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { InitialPrice = -1 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { InitialPrice = 200.5 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Volatility = 0.4 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Volatility = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Drift = 51 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Horizon = 0 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Horizon = 5.5 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Steps = 9 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Steps = 1_001 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Paths = 0 }));
        Should.Throw<ArgumentException>(() => Lab08Theory.For(Defaults with { Paths = 5_001 }));

        var theory = Lab08Theory.For(Defaults);
        theory.InitialPrice.ShouldBe(100);
        theory.Volatility.ShouldBe(20);
        theory.Drift.ShouldBe(0);
        theory.Horizon.ShouldBe(1);
        theory.Steps.ShouldBe(250);
    }

    [Theory]
    [InlineData(100.0, 20.0, 0.0, 1.0, 250, 1_000)]
    [InlineData(10.0, 20.0, 5.0, 1.0, 50, 20)]
    [InlineData(0.0, 50.0, -50.0, 5.0, 10, 1)]
    [InlineData(1e-310, 0.5, 50.0, 0.1, 1_000, 3)]
    [InlineData(200.0, 0.5, -0.5, 5.0, 37, 7)]
    public void For_EqualsSnapshotTheory(
        double initialPrice, double volatility, double drift, double horizon, int steps, int paths)
    {
        var parameters = Defaults with
        {
            InitialPrice = initialPrice,
            Volatility = volatility,
            Drift = drift,
            Horizon = horizon,
            Steps = steps,
            Paths = paths,
        };
        var expected = Lab08Theory.For(parameters);

        // A snapshot at 0 of an unfilled run and at K of a complete one, the latter only for the
        // small sizes (the test size rule).
        var snapshots = new List<Lab08Snapshot> { Lab08Run.Unfilled(parameters, Seed.Default).Snapshot(0) };
        if ((long)steps * paths <= 20_000)
        {
            snapshots.Add(new Lab08Run(parameters, Seed.Default).Snapshot(steps));
        }

        foreach (var snapshot in snapshots)
        {
            var actual = snapshot.Theory;
            actual.ShouldNotBeSameAs(expected);
            actual.InitialPrice.ShouldBe(expected.InitialPrice);
            actual.Volatility.ShouldBe(expected.Volatility);
            actual.Drift.ShouldBe(expected.Drift);
            actual.Horizon.ShouldBe(expected.Horizon);
            actual.Steps.ShouldBe(expected.Steps);
            Bits(actual.PriceRange.Lower).ShouldBe(Bits(expected.PriceRange.Lower), "range lower");
            Bits(actual.PriceRange.Upper).ShouldBe(Bits(expected.PriceRange.Upper), "range upper");
            AssertEstimateEqual(expected.GbmVolatility, actual.GbmVolatility, "gbm volatility");
            AssertEstimateEqual(expected.GbmDrift, actual.GbmDrift, "gbm drift");
            foreach (var k in new[] { 0, 1, steps / 2, steps })
            {
                Bits(actual.TimeAt(k)).ShouldBe(Bits(expected.TimeAt(k)), $"time {k}");
                Bits(actual.PriceMeanAt(k)).ShouldBe(Bits(expected.PriceMeanAt(k)), $"mean {k}");
                Bits(actual.PriceVarianceAt(k)).ShouldBe(Bits(expected.PriceVarianceAt(k)), $"variance {k}");
                Bits(actual.BandHalfWidthAt(k)).ShouldBe(Bits(expected.BandHalfWidthAt(k)), $"band {k}");
                Bits(actual.NegativeShareAt(k)).ShouldBe(Bits(expected.NegativeShareAt(k)), $"share {k}");
            }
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

    private static Lab08Theory TheoryOf(
        double initialPrice = 100, double volatility = 20, double drift = 0, double horizon = 1, int steps = 250) =>
        Lab08Theory.For(Defaults with
        {
            InitialPrice = initialPrice,
            Volatility = volatility,
            Drift = drift,
            Horizon = horizon,
            Steps = steps,
        });

    // The maximum of f over [0, horizon] on a fine grid, refined by golden-section search around
    // the best grid point; f is concave on (0, horizon], so this finds the maximum.
    private static double MaximumOverHorizon(Func<double, double> f, double horizon)
    {
        const int n = 10_000;
        var best = 0;
        for (var i = 1; i <= n; i++)
        {
            if (f(i * horizon / n) > f(best * horizon / n))
            {
                best = i;
            }
        }

        var lo = Math.Max(0, best - 1) * horizon / n;
        var hi = Math.Min(n, best + 1) * horizon / n;
        var ratio = (Math.Sqrt(5) - 1) / 2;
        for (var i = 0; i < 200; i++)
        {
            var x1 = hi - ratio * (hi - lo);
            var x2 = lo + ratio * (hi - lo);
            if (f(x1) < f(x2))
            {
                lo = x1;
            }
            else
            {
                hi = x2;
            }
        }

        return Math.Max(f((lo + hi) / 2), Math.Max(f(0), f(horizon)));
    }

    private static void Close(double actual, double expected, double relative = 1e-12)
    {
        var tolerance = Math.Abs(expected) < 1 ? relative : relative * Math.Abs(expected);
        actual.ShouldBe(expected, tolerance);
    }
}
