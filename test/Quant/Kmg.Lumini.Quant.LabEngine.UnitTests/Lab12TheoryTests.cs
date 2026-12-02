using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB12's analytic side (spec Q-039 Domain items 1, 8 and 10): the Black-Scholes call (Q-033),
// the seven Monte Carlo strikes, the windows, m and the decay point.
public class Lab12TheoryTests
{
    private static readonly Lab12Parameters Defaults = Lab12Parameters.From(Lab12.Definition.Defaults());

    [Theory]
    [InlineData(100, 0.03, 0.2, 1, 100)]
    [InlineData(100, 0.03, 0.2, 1, 80)]
    [InlineData(250, -0.02, 0.6, 3, 400)]
    [InlineData(10, 0.1, 0, 0.05, 9)]
    [InlineData(10, 0.1, 0, 0.05, 11)]
    public void CallPrice_IsBlackScholesCall(double spot, double rate, double volatility, double maturity, double strike)
    {
        var theory = Lab12Theory.For(Defaults with { Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity });

        theory.CallPrice(strike).ShouldBe(BlackScholes.Price(OptionType.Call, spot, strike, maturity, rate, volatility));
        (theory.Spot, theory.Rate, theory.Volatility, theory.Maturity).ShouldBe((spot, rate, volatility, maturity));

        Should.Throw<ArgumentOutOfRangeException>(() => theory.CallPrice(0));
        Should.Throw<ArgumentOutOfRangeException>(() => theory.CallPrice(double.NaN));
    }

    [Fact]
    public void McStrikes_AreSevenLogEvenMultiplesOfS0FromHalfToTwo()
    {
        foreach (var spot in new[] { 10.0, 100, 123.456, 300 })
        {
            var strikes = Lab12Theory.For(Defaults with { Spot = spot }).McStrikes;

            strikes.Count.ShouldBe(Lab12.McStrikeCount);
            for (var s = 0; s < strikes.Count; s++)
            {
                strikes[s].ShouldBe(spot * Math.Pow(2.0, (s - 3) / 3.0), $"s {s}");
            }

            strikes[0].ShouldBe(spot / 2, spot * 1e-15);
            strikes[3].ShouldBe(spot);
            strikes[6].ShouldBe(spot * 2, spot * 1e-15);
            for (var s = 1; s < strikes.Count; s++)
            {
                Math.Log(strikes[s] / strikes[s - 1]).ShouldBe(Math.Log(2) / 3, 1e-12);
            }
        }

        // A fresh list on every read.
        var theory = Lab12Theory.For(Defaults);
        theory.McStrikes.ShouldNotBeSameAs(theory.McStrikes);
    }

    [Fact]
    public void Windows_AreHalfToTwoAndPointSevenToOnePointFour()
    {
        foreach (var spot in new[] { 10.0, 100, 123.456, 300 })
        {
            var theory = Lab12Theory.For(Defaults with { Spot = spot });

            theory.Window.ShouldBe((0.5 * spot, 2 * spot));
            theory.AccuracyWindow.ShouldBe((0.7 * spot, 1.4 * spot));
        }
    }

    [Theory]
    [InlineData(100, 0.03, 0.2, 1)]
    [InlineData(10, -0.02, 1, 3)]
    [InlineData(300, 0.1, 0, 0.05)]
    public void LogForward_IsLogS0PlusRiskNeutralDriftTimesT(double spot, double rate, double volatility, double maturity)
    {
        var theory = Lab12Theory.For(Defaults with { Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity });

        theory.LogForward.ShouldBe(Math.Log(spot) + (rate - 0.5 * volatility * volatility) * maturity);
    }

    [Fact]
    public void DecayPoint_IsRootOfTwoLogOneE8OverSigmaSquaredT_InfiniteAtZeroSigma()
    {
        // At the defaults sqrt(2 ln 1e8 / 0.04) = sqrt(921.03...) = 30.3485...
        Lab12Theory.For(Defaults).DecayPoint.ShouldBe(Math.Sqrt(2 * Math.Log(1e8) / 0.04), 1e-12);
        Lab12Theory.For(Defaults).DecayPoint.ShouldBe(30.3485, 1e-4);

        foreach (var (volatility, maturity) in new[] { (0.2, 1.0), (1.0, 3.0), (0.01, 0.05), (0.6, 0.5) })
        {
            var theory = Lab12Theory.For(Defaults with { Volatility = volatility, Maturity = maturity });
            var expected = Math.Sqrt(2 * Math.Log(1e8) / (volatility * volatility * maturity));

            theory.DecayPoint.ShouldBe(expected, expected * 1e-12);

            // The Gaussian envelope exp(-sigma^2 T v^2 / 2) is 1e-8 there.
            var v = theory.DecayPoint;
            Math.Exp(-volatility * volatility * maturity * v * v / 2).ShouldBe(1e-8, 1e-8 * 1e-9);
        }

        Lab12Theory.For(Defaults with { Volatility = 0 }).DecayPoint.ShouldBe(double.PositiveInfinity);
    }

    [Theory]
    [InlineData(100, 0.03, 0.2, 1)]
    [InlineData(250, -0.02, 0.6, 3)]
    [InlineData(10, 0.1, 0, 0.05)]
    public void For_EqualsSnapshotTheory(double spot, double rate, double volatility, double maturity)
    {
        var parameters = Defaults with
        {
            Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity, GridExponent = 6, Paths = 1_000,
        };
        var run = new Lab12Run(parameters, Seed.Default);

        var theory = Lab12Theory.For(parameters);
        foreach (var snapshot in new[] { run.Snapshot(0), run.Snapshot(1_000), run.Provisional(500) })
        {
            snapshot.Theory.ShouldNotBeSameAs(theory);
            snapshot.Theory.ShouldBe(theory);
            snapshot.Theory.McStrikes.ShouldBe(theory.McStrikes);
            snapshot.Theory.CallPrice(spot).ShouldBe(theory.CallPrice(spot));
        }
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab12Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Spot = 9 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Rate = 0.2 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Volatility = -0.1 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Volatility = double.NaN }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Maturity = 0 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { GridExponent = 17 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { FrequencyStep = 0 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Damping = 0 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Quadrature = (Lab12Quadrature)2 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Interpolation = (Lab12Interpolation)2 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { Paths = 999 }));
        Should.Throw<ArgumentException>(() => Lab12Theory.For(Defaults with { IntegrandMoneyness = 3 }));

        var theory = Lab12Theory.For(Defaults);
        (theory.Spot, theory.Rate, theory.Volatility, theory.Maturity).ShouldBe((100.0, 0.03, 0.2, 1.0));

        // The theory depends on the model values only.
        Lab12Theory.For(Defaults with
        {
            GridExponent = 6,
            FrequencyStep = 1,
            Damping = 0.1,
            Quadrature = Lab12Quadrature.Trapezoid,
            Interpolation = Lab12Interpolation.Linear,
            Paths = 1_000,
            IntegrandMoneyness = 2,
        }).ShouldBe(theory);
    }
}
