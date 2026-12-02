using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab10MonteCarloTheoryTests
{
    private static readonly Lab10Parameters Defaults = Lab10Parameters.From(Lab10.Definition.Defaults());

    private static readonly double Quantile = -Normal.InverseCdf(0.001);

    private static Lab10Parameters UnderP(double mu) => Defaults with { Measure = Lab10Measure.P, Drift = mu };

    [Theory]
    [InlineData(OptionType.Call, 100, 100, 1, 0.03, 0.2)]
    [InlineData(OptionType.Put, 80, 100, 2, -0.01, 0.35)]
    [InlineData(OptionType.Call, 120, 160, 0.5, 0.1, 0.6)]
    public void Price_IsBlackScholesUnderEitherMeasure(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        var expected = BlackScholes.Price(type, spot, strike, maturity, rate, volatility);
        var parameters = Defaults with
        {
            Type = type, Spot = spot, Strike = strike, Maturity = maturity, Rate = rate, Volatility = volatility,
        };

        foreach (var measure in new[] { Lab10Measure.Q, Lab10Measure.P })
        {
            foreach (var mu in new[] { -0.2, 0.08, 0.3 })
            {
                Lab10MonteCarloTheory.For(parameters with { Measure = measure, Drift = mu })
                    .Price.ShouldBe(expected, $"{measure}, mu {mu}");
            }
        }
    }

    [Fact]
    public void Expected_UnderQIsPrice_UnderPMovesWithMu()
    {
        var q = Lab10MonteCarloTheory.For(Defaults with { Drift = 0.25 });
        q.Drift.ShouldBe(Defaults.Rate);
        q.Expected.ShouldBe(q.Price);

        var low = Lab10MonteCarloTheory.For(UnderP(0.08));
        var high = Lab10MonteCarloTheory.For(UnderP(0.2));
        low.Drift.ShouldBe(0.08);
        low.Expected.ShouldBe(BlackScholes.DiscountedExpectedPayoff(OptionType.Call, 100, 100, 1, 0.03, 0.08, 0.2));
        high.Expected.ShouldBe(BlackScholes.DiscountedExpectedPayoff(OptionType.Call, 100, 100, 1, 0.03, 0.2, 0.2));
        high.Expected.ShouldBeGreaterThan(low.Expected);
        low.Expected.ShouldBeGreaterThan(low.Price);
    }

    [Fact]
    public void StandardErrorAt_IsPayoffSdOverRootN()
    {
        foreach (var parameters in new[] { Defaults, UnderP(0.2) with { Type = OptionType.Put } })
        {
            var theory = Lab10MonteCarloTheory.For(parameters);
            var drift = parameters.Measure == Lab10Measure.P ? parameters.Drift : parameters.Rate;
            theory.PayoffStandardDeviation.ShouldBe(Math.Sqrt(BlackScholes.DiscountedPayoffVariance(
                parameters.Type, 100, 100, 1, 0.03, drift, 0.2)));
            foreach (var n in new[] { 1, 2, 20_000, 200_000 })
            {
                theory.StandardErrorAt(n).ShouldBe(theory.PayoffStandardDeviation / Math.Sqrt(n), $"n {n}");
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void StandardErrorAt_NonPositiveN_Throws(int n)
    {
        var theory = Lab10MonteCarloTheory.For(Defaults);
        Should.Throw<ArgumentOutOfRangeException>(() => theory.StandardErrorAt(n));
    }

    [Fact]
    public void TerminalRange_IsLognormalQuantilesAndDegenerateAtNoDiffusion()
    {
        foreach (var parameters in new[] { Defaults, UnderP(-0.2) with { Spot = 80, Maturity = 2, Volatility = 0.35 } })
        {
            var drift = parameters.Measure == Lab10Measure.P ? parameters.Drift : parameters.Rate;
            var v = parameters.Volatility * Math.Sqrt(parameters.Maturity);
            var a = Math.Log(parameters.Spot) + (drift - 0.5 * parameters.Volatility * parameters.Volatility) * parameters.Maturity;
            var range = Lab10MonteCarloTheory.For(parameters).TerminalRange;
            range.Lower.ShouldBe(Math.Exp(a - Quantile * v));
            range.Upper.ShouldBe(Math.Exp(a + Quantile * v));
        }

        // sigma 0: S_T = m = S0 e^(rT); maturity 0: S_T = S0.
        var m = 100 * Math.Exp(0.03 * 1.0);
        Lab10MonteCarloTheory.For(Defaults with { Volatility = 0 }).TerminalRange.ShouldBe((0.5 * m, 1.5 * m));
        Lab10MonteCarloTheory.For(Defaults with { Maturity = 0 }).TerminalRange.ShouldBe((50.0, 150.0));

        // sigma 5e-324 at maturity 0.04: v = sigma sqrt(T) underflows to 0 with sigma above 0.
        var underflow = 100 * Math.Exp(0.03 * 0.04);
        Lab10MonteCarloTheory.For(Defaults with { Volatility = 5e-324, Maturity = 0.04 })
            .TerminalRange.ShouldBe((0.5 * underflow, 1.5 * underflow));
    }

    [Fact]
    public void TerminalRange_CollapsedRange_UsesDegenerateRange()
    {
        // v = 1e-300 > 0, but exp(a -+ q v) are one double: the edges cannot increase over 40 bins.
        var parameters = Defaults with { Volatility = 1e-300 };
        var m = 100 * Math.Exp(0.03 * 1.0);

        var (lower, upper) = Lab10MonteCarloTheory.For(parameters).TerminalRange;

        (lower, upper).ShouldBe((0.5 * m, 1.5 * m));
        Should.NotThrow(() => new ContinuousHistogram(lower, upper, Lab10.TerminalBinCount));
        Should.NotThrow(() => new Lab10MonteCarloRun(parameters with { Paths = 10 }, Seed.Default));
    }

    [Fact]
    public void TerminalDensityAt_IsLognormalAndUndefinedAtNoDiffusionOrOverflow()
    {
        var theory = Lab10MonteCarloTheory.For(Defaults);
        var v = 0.2;
        var a = Math.Log(100) + (0.03 - 0.5 * 0.2 * 0.2);
        foreach (var x in new[] { 50.0, 90, 100, 103.5, 150, 250 })
        {
            var z = (Math.Log(x) - a) / v;
            var expected = Math.Exp(-0.5 * z * z) / (x * v * Math.Sqrt(2 * Math.PI));
            theory.TerminalDensityAt(x).Value.ShouldBe(expected, 1e-12 * expected, $"x {x}");
        }

        theory.TerminalDensityAt(0).Value.ShouldBe(0);
        theory.TerminalDensityAt(-5).Value.ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => theory.TerminalDensityAt(double.NaN));

        foreach (var parameters in new[]
                 {
                     Defaults with { Volatility = 0 },
                     Defaults with { Maturity = 0 },
                     Defaults with { Volatility = 5e-324, Maturity = 0.04 },
                 })
        {
            var density = Lab10MonteCarloTheory.For(parameters).TerminalDensityAt(100);
            density.IsDefined.ShouldBeFalse();
            density.Reason.ShouldBe(new NoTimeOrVolatility());
        }

        // v = 1e-320 > 0: at an x with ln x = a exactly the density 1 / (x v sqrt(2 pi)) overflows.
        var tiny = Defaults with { Volatility = 1e-320 };
        var location = Math.Log(100) + (0.03 - 0.5 * 1e-320 * 1e-320) * 1;
        var peak = Math.Exp(location);
        for (var step = 0; step < 64 && Math.Log(peak) != location; step++)
        {
            peak = Math.Log(peak) < location ? Math.BitIncrement(peak) : Math.BitDecrement(peak);
        }

        Math.Log(peak).ShouldBe(location);
        var overflow = Lab10MonteCarloTheory.For(tiny).TerminalDensityAt(peak);
        overflow.IsDefined.ShouldBeFalse();
        overflow.Reason.ShouldBe(new NoTimeOrVolatility());
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        foreach (var parameters in new[] { Defaults with { Paths = 50 }, UnderP(0.15) with { Paths = 50, Volatility = 0 } })
        {
            var run = new Lab10MonteCarloRun(parameters, Seed.Default);
            run.Snapshot(0).Theory.ShouldBe(Lab10MonteCarloTheory.For(parameters));
            run.Snapshot(50).Theory.ShouldBe(Lab10MonteCarloTheory.For(parameters));
        }

        Should.Throw<ArgumentNullException>(() => Lab10MonteCarloTheory.For(null!));
        Should.Throw<ArgumentException>(() => Lab10MonteCarloTheory.For(Defaults with { Volatility = 2 }));
    }
}
