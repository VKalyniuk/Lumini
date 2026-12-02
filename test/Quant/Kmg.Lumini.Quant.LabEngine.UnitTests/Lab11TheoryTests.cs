using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// sigma_loc(t, s) = [sigma0 (1 + skew u + curv u^2)] (1 + slope t), u = tanh(ln(s / 100)) (spec
// Q-037 Domain item 2). Hand values: tanh(ln 2) = 3/5 and tanh(ln(1/2)) = -3/5 exactly in real
// arithmetic, checked at relative 1e-12.
public class Lab11TheoryTests
{
    private static readonly Lab11Parameters Defaults = Lab11Parameters.From(Lab11.Definition.Defaults());

    [Theory]
    [InlineData(0.2, -0.3, 0.1, 0.0, 0.5, 200.0, 0.2 * (1 - 0.18 + 0.036))]
    [InlineData(0.2, -0.3, 0.1, 0.0, 0.5, 50.0, 0.2 * (1 + 0.18 + 0.036))]
    [InlineData(0.2, -0.3, 0.1, 0.4, 1.0, 200.0, 0.2 * (1 - 0.18 + 0.036) * 1.4)]
    [InlineData(0.35, 0.2, 0.3, -0.2, 2.0, 50.0, 0.35 * (1 - 0.12 + 0.108) * 0.6)]
    [InlineData(0.6, 0.5, 0.5, 0.5, 0.0, 100.0, 0.6)]
    [InlineData(0.6, 0.5, 0.5, 0.5, 2.0, 100.0, 1.2)]
    public void LocalVolatility_IsTheTanhFamily(
        double baseVolatility, double skew, double curvature, double termSlope, double t, double s, double expected)
    {
        var theory = TheoryOf(baseVolatility, skew, curvature, termSlope);

        theory.LocalVolatility(t, s).ShouldBe(expected, Math.Abs(expected) * 1e-12);

        // Bit for bit, the expression evaluated left to right.
        var u = Math.Tanh(Math.Log(s / 100));
        theory.LocalVolatility(t, s).ShouldBe(baseVolatility * (1 + skew * u + curvature * u * u) * (1 + termSlope * t));
    }

    [Fact]
    public void LocalVolatility_FlatParameters_IsBaseVolatility()
    {
        foreach (var baseVolatility in new[] { 0.05, 0.2, 0.37, 0.6 })
        {
            var theory = TheoryOf(baseVolatility, 0, 0, 0);

            for (var j = 0; j <= Lab11Grid.MaturityStepCount; j += 10)
            {
                for (var i = 0; i < Lab11Grid.StrikeCount; i += 7)
                {
                    theory.LocalVolatility(Lab11Grid.Maturity(j), Lab11Grid.Strike(i)).ShouldBe(baseVolatility);
                }
            }
        }
    }

    [Fact]
    public void LocalVolatility_RangeCorners_ArePositiveAndBounded()
    {
        double[] times = [0, 1, 2];
        double[] prices = [double.Epsilon, 1e-300, 25, 100, 250, 1e300, double.MaxValue];
        var lowest = double.PositiveInfinity;
        var highest = double.NegativeInfinity;

        foreach (var baseVolatility in new[] { 0.05, 0.6 })
        foreach (var skew in new[] { -0.5, 0.5 })
        foreach (var curvature in new[] { 0.0, 0.5 })
        foreach (var termSlope in new[] { -0.3, 0.5 })
        {
            var theory = TheoryOf(baseVolatility, skew, curvature, termSlope);
            foreach (var t in times)
            {
                foreach (var s in prices)
                {
                    var value = theory.LocalVolatility(t, s);
                    double.IsFinite(value).ShouldBeTrue();
                    value.ShouldBeGreaterThan(0);
                    lowest = Math.Min(lowest, value);
                    highest = Math.Max(highest, value);
                }
            }
        }

        // [0.01, 2.4]: 0.05 x 0.5 x 0.4 at the low corner, 0.6 x 2 x 2 at the high corner.
        lowest.ShouldBe(0.01, 1e-15);
        highest.ShouldBe(2.4, 1e-15);

        // Outside t in [0, 2] and s > 0, both finite, there is no value.
        var atDefaults = Lab11Theory.For(Defaults);
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(-1e-12, 100)).ParamName.ShouldBe("t");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(2.0000001, 100)).ParamName.ShouldBe("t");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(double.NaN, 100)).ParamName.ShouldBe("t");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(double.PositiveInfinity, 100)).ParamName.ShouldBe("t");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(1, 0)).ParamName.ShouldBe("s");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(1, -5)).ParamName.ShouldBe("s");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(1, double.NaN)).ParamName.ShouldBe("s");
        Should.Throw<ArgumentOutOfRangeException>(() => atDefaults.LocalVolatility(1, double.PositiveInfinity)).ParamName.ShouldBe("s");
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab11Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { BaseVolatility = 0.04 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { Skew = 0.6 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { Curvature = -0.1 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { TermSlope = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { Noise = 0.06 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { Smoothing = 11 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { SliceMaturity = 0 }));
        Should.Throw<ArgumentException>(() => Lab11Theory.For(Defaults with { Surface = (Lab11Surface)5 }));

        var theory = Lab11Theory.For(Defaults);
        (theory.BaseVolatility, theory.Skew, theory.Curvature, theory.TermSlope).ShouldBe((0.2, -0.3, 0.1, 0.0));
    }

    [Fact]
    public void For_EqualsSnapshotTheory()
    {
        foreach (var parameters in new[]
        {
            Defaults,
            Defaults with { BaseVolatility = 0.35, Skew = 0.2, Curvature = 0.3, TermSlope = -0.2, Noise = 0.01, Smoothing = 2 },
        })
        {
            var run = new Lab11Run(parameters, Seed.Default);
            var snapshot = run.Snapshot(run.Max);

            snapshot.Theory.ShouldBe(Lab11Theory.For(parameters));
            Lab11Run.Unfilled(parameters, Seed.Default).Provisional(Lab11Grid.WorkItems).Theory
                .ShouldBe(Lab11Theory.For(parameters));
        }
    }

    private static Lab11Theory TheoryOf(double baseVolatility, double skew, double curvature, double termSlope) =>
        Lab11Theory.For(Defaults with
        {
            BaseVolatility = baseVolatility,
            Skew = skew,
            Curvature = curvature,
            TermSlope = termSlope,
        });
}
