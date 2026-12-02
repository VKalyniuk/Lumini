using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's Paths snapshot (spec Q-068 Domain items 6 and 7): the histogram of ln S_T on a range
// that moves with the model only, the reference volatility and its fallback, the normal density
// beside it and the zero share. Sizes follow the spec's rule: paths <= 200 and steps 12..52.
public class Lab15PathsSnapshotTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    private static readonly Lab15Parameters Small = Defaults with { Paths = 120, StepsPerYear = 24 };

    // A corner whose at-the-money implied volatility at T is undefined: the forward is far above
    // S0 and the out-of-the-money put at S0 is below the price floor.
    private static readonly Lab15Parameters NoAtmVolatility = Small with
    {
        Rate = 0.1, InitialVariance = 0.0025, LongRunVariance = 0.0025, MeanReversion = 0.1, VolOfVol = 0.01,
        Correlation = 0.95, Maturity = 3,
    };

    [Fact]
    public void LogTerminalRange_IsMeanPlusMinusFourReferenceSds_MovesOnlyWithModel()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        var theory = Lab15Theory.For(Small);
        var volatility = theory.AtmVolatility.Value;
        var mean = Math.Log(Small.Spot) + (Small.Rate - 0.5 * volatility * volatility) * Small.Maturity;
        var half = 4 * volatility * Math.Sqrt(Small.Maturity);

        var range = run.Snapshot(Small.Paths).LogTerminalRange;
        Close(range.Lower, mean - half, "lower");
        Close(range.Upper, mean + half, "upper");
        run.Snapshot(Small.Paths).LogTerminal.Edge(0).ShouldBe(range.Lower);
        run.Snapshot(Small.Paths).LogTerminal.Edge(Lab15.TerminalBinCount).ShouldBe(range.Upper);
        run.Snapshot(Small.Paths).LogTerminal.Counts.Length.ShouldBe(40);

        // Not with progress, the seed, the paths, the steps or K*.
        foreach (var k in new[] { 0, 1, 60 })
        {
            run.Snapshot(k).LogTerminalRange.ShouldBe(range, $"k {k}");
        }

        foreach (var (parameters, seed) in new[]
                 {
                     (Small, new Seed(7)),
                     (Small with { Paths = 150 }, Seed.Default),
                     (Small with { StepsPerYear = 52 }, Seed.Default),
                     (Small with { CheckMoneyness = 1.4 }, Seed.Default),
                 })
        {
            run.Update(parameters, seed);
            run.Snapshot(run.Ready).LogTerminalRange.ShouldBe(range, parameters.ToString());
        }

        // With the model.
        foreach (var parameters in new[]
                 {
                     Small with { Spot = 150 }, Small with { Rate = 0.08 }, Small with { InitialVariance = 0.09 },
                     Small with { Maturity = 2 }, Small with { VolOfVol = 1 },
                 })
        {
            run.Update(parameters, Seed.Default);
            run.Snapshot(run.Ready).LogTerminalRange.ShouldNotBe(range, parameters.ToString());
        }
    }

    [Fact]
    public void LogTerminalRangeFor_EqualsSnapshotRange()
    {
        foreach (var parameters in new[] { Small, Small with { Spot = 37, Rate = -0.01, Maturity = 0.4 }, NoAtmVolatility })
        {
            var expected = Lab15PathsRun.LogTerminalRangeFor(parameters, Lab15Theory.For(parameters));
            var run = Lab15PathsRun.Unfilled(parameters, Seed.Default);
            run.Snapshot(0).LogTerminalRange.ShouldBe(expected, parameters.ToString());
            run.Fill(run.Max, int.MaxValue);
            run.Snapshot(run.Max).LogTerminalRange.ShouldBe(expected, parameters.ToString());
        }

        Should.Throw<ArgumentNullException>(() => Lab15PathsRun.LogTerminalRangeFor(null!, Lab15Theory.For(Small)));
        Should.Throw<ArgumentNullException>(() => Lab15PathsRun.LogTerminalRangeFor(Small, null!));
    }

    [Fact]
    public void ReferenceVolatility_IsAtmVolatility_FallsBackToRootAverageVariance()
    {
        var theory = Lab15Theory.For(Small);
        theory.AtmVolatility.IsDefined.ShouldBeTrue();
        Lab15PathsRun.ReferenceVolatilityFor(theory).Value.ShouldBe(theory.AtmVolatility.Value);
        new Lab15PathsRun(Small, Seed.Default).Snapshot(0).ReferenceVolatility.Value.ShouldBe(theory.AtmVolatility.Value);

        var fallback = Lab15Theory.For(NoAtmVolatility);
        fallback.AtmVolatility.IsDefined.ShouldBeFalse();
        var root = Math.Sqrt(fallback.AverageVariance);
        Lab15PathsRun.ReferenceVolatilityFor(fallback).Value.ShouldBe(root);
        new Lab15PathsRun(NoAtmVolatility, Seed.Default).Snapshot(0).ReferenceVolatility.Value.ShouldBe(root);

        Should.Throw<ArgumentNullException>(() => Lab15PathsRun.ReferenceVolatilityFor(null!));
    }

    [Fact]
    public void LogTerminalDensity_IsNormalDensityOfLogTerminal()
    {
        foreach (var parameters in new[] { Small, NoAtmVolatility })
        {
            var snapshot = new Lab15PathsRun(parameters, Seed.Default).Snapshot(parameters.Paths);
            var volatility = snapshot.ReferenceVolatility.Value;
            var mean = Math.Log(parameters.Spot) + (parameters.Rate - 0.5 * volatility * volatility) * parameters.Maturity;
            var deviation = volatility * Math.Sqrt(parameters.Maturity);

            foreach (var z in new[] { -4.0, -1.5, 0, 0.3, 2, 4 })
            {
                var x = mean + z * deviation;
                var expected = Math.Exp(-0.5 * z * z) / (deviation * Math.Sqrt(2 * Math.PI));
                Close(snapshot.LogTerminalDensityAt(x).Value, expected, $"{parameters}, z {z}");
            }

            snapshot.LogTerminalDensityAt(double.PositiveInfinity).Value.ShouldBe(0.0);
            snapshot.LogTerminalDensityAt(double.NegativeInfinity).Value.ShouldBe(0.0);
            Should.Throw<ArgumentOutOfRangeException>(() => snapshot.LogTerminalDensityAt(double.NaN)).ParamName.ShouldBe("x");
        }
    }

    [Fact]
    public void Histogram_BelowReady_EqualsHistogramOfPrefix()
    {
        var run = new Lab15PathsRun(Small, Seed.Default);
        var (lower, upper) = run.Snapshot(0).LogTerminalRange;

        foreach (var k in new[] { 0, 1, 37, 119, 120 })
        {
            var expected = new ContinuousHistogram(lower, upper, Lab15.TerminalBinCount);
            for (var i = 0; i < k; i++)
            {
                expected.Add(Lab15PathsRunTests.ReferenceLogTerminal(Small, Seed.Default, i));
            }

            var actual = run.Snapshot(k).LogTerminal;
            actual.Counts.ToArray().ShouldBe(expected.Counts.ToArray(), $"k {k}");
            actual.Below.ShouldBe(expected.Below, $"k {k}");
            actual.Above.ShouldBe(expected.Above, $"k {k}");
            actual.Total.ShouldBe(k);
        }
    }

    [Fact]
    public void Histogram_ParameterCorners_ConstructsWithoutFallback()
    {
        var corners =
            from spot in new[] { 10.0, 300 }
            from rate in new[] { -0.02, 0.1 }
            from v0 in new[] { 0.0025, 0.25 }
            from theta in new[] { 0.0025, 0.25 }
            from kappa in new[] { 0.1, 10.0 }
            from xi in new[] { 0.01, 1.5 }
            from rho in new[] { -0.95, 0.95 }
            from maturity in new[] { 0.1, 3.0 }
            select Defaults with
            {
                Spot = spot, Rate = rate, InitialVariance = v0, LongRunVariance = theta, MeanReversion = kappa,
                VolOfVol = xi, Correlation = rho, Maturity = maturity,
            };

        var count = 0;
        foreach (var parameters in corners)
        {
            var (lower, upper) = Lab15PathsRun.LogTerminalRangeFor(parameters, Lab15Theory.For(parameters));
            Should.NotThrow(() => new ContinuousHistogram(lower, upper, Lab15.TerminalBinCount), parameters.ToString());
            count += 1;
        }

        count.ShouldBe(256);
    }

    [Fact]
    public void ZeroVarianceShare_AtZeroPaths_IsUndefined()
    {
        var unfilled = Lab15PathsRun.Unfilled(Small, Seed.Default).Snapshot(0);
        unfilled.ZeroVarianceShare.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        unfilled.DrawnPathCount.ShouldBe(0);
        unfilled.LogTerminal.Total.ShouldBe(0);

        var run = new Lab15PathsRun(Small, Seed.Default);
        run.Snapshot(0).ZeroVarianceShare.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        run.Snapshot(1).ZeroVarianceShare.IsDefined.ShouldBeTrue();
    }

    // Relative 1e-12, or absolute 1e-12 near zero.
    private static void Close(double actual, double expected, string what) =>
        actual.ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), what);
}
