using System.Numerics;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB12's Carr-Madan strip (spec Q-039 Domain items 2-9): the grid, the damped FFT node prices,
// the weights, the interpolation stencils, the errors against the analytic call, the integrand,
// the grid facts and the accessors; doc 05's LAB12-2 and LAB12-3 tolerances at the defaults.
public class Lab12StripTests
{
    private static readonly Lab12Parameters Defaults = Lab12Parameters.From(Lab12.Definition.Defaults());

    // A small grid for the tests that need no accuracy (spec Q-039 Acceptance, test sizes).
    private static readonly Lab12Parameters Small = Defaults with { GridExponent = 8, FrequencyStep = 0.5 };

    [Theory]
    [InlineData(100, 12, 0.25)]
    [InlineData(10, 6, 1)]
    [InlineData(300, 10, 0.01)]
    [InlineData(123.456, 7, 0.37)]
    public void LogStrikes_AreCentredAtTheMoneyWithSpacingLambda(double spot, int exponent, double eta)
    {
        var strip = Lab12Strip.For(Defaults with { Spot = spot, GridExponent = exponent, FrequencyStep = eta });
        var n = strip.Count;
        var lambda = 2 * Math.PI / (n * eta);

        strip.Lambda.ShouldBe(lambda);
        strip.LogStrike(n / 2).ShouldBe(Math.Log(spot));
        strip.Strike(n / 2).ShouldBe(spot);
        (strip.Lambda * strip.Eta).ShouldBe(2 * Math.PI / n, 1e-15);
        for (var u = 0; u < n; u++)
        {
            strip.LogStrike(u).ShouldBe(Math.Log(spot) + lambda * (u - n / 2), $"u {u}");
            strip.Strike(u).ShouldBe(spot * Math.Exp(lambda * (u - n / 2)), $"u {u}");
            if (u > 0)
            {
                (strip.LogStrike(u) - strip.LogStrike(u - 1)).ShouldBe(lambda, 1e-12, $"u {u}");
            }
        }
    }

    [Theory]
    [InlineData(Lab12Quadrature.Simpson, 100, 0.03, 0.2, 1, 0.25, 1.5)]
    [InlineData(Lab12Quadrature.Trapezoid, 100, 0.03, 0.2, 1, 0.25, 1.5)]
    [InlineData(Lab12Quadrature.Simpson, 250, -0.02, 0.6, 3, 1, 0.1)]
    [InlineData(Lab12Quadrature.Trapezoid, 10, 0.1, 0, 0.05, 0.6, 5)]
    public void NodePrices_AreDampedFftOfPsi(
        Lab12Quadrature quadrature, double spot, double rate, double volatility, double maturity, double eta, double damping)
    {
        var parameters = Defaults with
        {
            Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity,
            GridExponent = 6, FrequencyStep = eta, Damping = damping, Quadrature = quadrature,
        };
        var strip = Lab12Strip.For(parameters);
        var n = strip.Count;
        var k0 = strip.LogStrike(0);

        var x = new Complex[n];
        var scale = 0.0;
        for (var j = 0; j < n; j++)
        {
            var v = j * eta;
            var weight = quadrature == Lab12Quadrature.Simpson
                ? eta / 3 * (3 + Math.Pow(-1, j + 1) - (j == 0 ? 1 : 0))
                : j == 0 ? eta / 2 : eta;
            x[j] = Complex.Exp(new Complex(0, -v * k0)) * Psi(parameters, v) * weight;
            scale += x[j].Magnitude;
        }

        for (var u = 0; u < n; u++)
        {
            // The direct sum of item 5: sum_j x_j e^(-2 pi i j u / N), then the damping factor.
            var sum = Complex.Zero;
            for (var j = 0; j < n; j++)
            {
                sum += x[j] * Complex.Exp(new Complex(0, -2 * Math.PI * ((long)j * u % n) / n));
            }

            var factor = Math.Exp(-damping * strip.LogStrike(u)) / Math.PI;
            strip.TryNodePrice(u, out var price).ShouldBeTrue($"u {u}");
            price.ShouldBe(factor * sum.Real, 1e-12 * scale * factor, $"u {u}");
        }
    }

    [Fact]
    public void SimpsonAndTrapezoidWeights_AreTheStatedRules()
    {
        foreach (var eta in new[] { 0.01, 0.25, 1 })
        {
            Lab12Grid.Weight(Lab12Quadrature.Simpson, 0, eta).ShouldBe(eta / 3);
            Lab12Grid.Weight(Lab12Quadrature.Trapezoid, 0, eta).ShouldBe(eta / 2);
            for (var j = 1; j < 64; j++)
            {
                Lab12Grid.Weight(Lab12Quadrature.Simpson, j, eta).ShouldBe(eta / 3 * (j % 2 == 1 ? 4 : 2), $"j {j}");
                Lab12Grid.Weight(Lab12Quadrature.Trapezoid, j, eta).ShouldBe(eta, $"j {j}");
            }

            // No end correction at j = N - 1 for either rule.
            Lab12Grid.Weight(Lab12Quadrature.Simpson, 4095, eta).ShouldBe(eta / 3 * 4);
            Lab12Grid.Weight(Lab12Quadrature.Trapezoid, 4095, eta).ShouldBe(eta);
        }
    }

    [Theory]
    [InlineData(Lab12Quadrature.Simpson)]
    [InlineData(Lab12Quadrature.Trapezoid)]
    public void NodePrices_Defaults_WithinOneEMinusSixOfAnalytic(Lab12Quadrature quadrature)
    {
        var strip = Lab12Strip.For(Defaults with { Quadrature = quadrature });
        var theory = Lab12Theory.For(Defaults);
        var checkedNodes = 0;
        for (var u = 0; u < strip.Count; u++)
        {
            var strike = strip.Strike(u);
            if (strike < 70 || strike > 140)
            {
                continue;
            }

            strip.TryNodePrice(u, out var price).ShouldBeTrue($"u {u}");
            Math.Abs(price - theory.CallPrice(strike)).ShouldBeLessThanOrEqualTo(1e-6, $"u {u}, K {strike}");
            checkedNodes++;
        }

        checkedNodes.ShouldBeGreaterThan(100);
        strip.MaxNodeError.Value.ShouldBeLessThanOrEqualTo(1e-6);
    }

    [Fact]
    public void PriceAt_DefaultsCubic_WithinOneEMinusFourOfAnalytic()
    {
        var strip = Lab12Strip.For(Defaults);
        var theory = Lab12Theory.For(Defaults);

        strip.Interpolation.ShouldBe(Lab12Interpolation.Cubic);
        for (var i = 0; i < Lab12.AccuracyStrikeCount; i++)
        {
            var strike = 100 * (0.7 + 0.005 * i);
            Math.Abs(strip.PriceAt(strike).Value - theory.CallPrice(strike)).ShouldBeLessThanOrEqualTo(1e-4, $"K {strike}");
        }

        strip.MaxInterpolatedError.Value.ShouldBeLessThanOrEqualTo(1e-4);
    }

    [Theory]
    [InlineData(Lab12Quadrature.Simpson)]
    [InlineData(Lab12Quadrature.Trapezoid)]
    public void NodePrices_DoublingNWithFixedEta_ChangeAtMostOneEMinusSix(Lab12Quadrature quadrature)
    {
        var coarse = Lab12Strip.For(Defaults with { Quadrature = quadrature });
        var fine = Lab12Strip.For(Defaults with { Quadrature = quadrature, GridExponent = 13 });

        fine.Count.ShouldBe(2 * coarse.Count);
        for (var u = coarse.FirstWindowNode; u <= coarse.LastWindowNode; u++)
        {
            fine.LogStrike(2 * u).ShouldBe(coarse.LogStrike(u), $"u {u}");
            coarse.TryNodePrice(u, out var before).ShouldBeTrue($"u {u}");
            fine.TryNodePrice(2 * u, out var after).ShouldBeTrue($"u {u}");
            Math.Abs(after - before).ShouldBeLessThanOrEqualTo(1e-6, $"u {u}");
        }
    }

    [Theory]
    [InlineData(Lab12Interpolation.Linear)]
    [InlineData(Lab12Interpolation.Cubic)]
    public void PriceAt_LinearAndCubic_AreTheStatedStencils(Lab12Interpolation interpolation)
    {
        var strip = Lab12Strip.For(Small with { Spot = 80, Interpolation = interpolation });

        strip.Interpolation.ShouldBe(interpolation);
        foreach (var strike in new[] { 40, 47.3, 63.21, 80.5, 99.99, 123.4, 159.9, 160 })
        {
            var f = strip.Count / 2 + Math.Log(strike / 80) / strip.Lambda;
            var i = (int)Math.Floor(f);
            var t = f - i;
            double expected;
            if (interpolation == Lab12Interpolation.Linear)
            {
                expected = (1 - t) * Node(strip, i) + t * Node(strip, i + 1);
            }
            else
            {
                expected = 0;
                for (var m = -1; m <= 2; m++)
                {
                    var basis = 1.0;
                    for (var o = -1; o <= 2; o++)
                    {
                        if (o != m)
                        {
                            basis *= (t - o) / (m - o);
                        }
                    }

                    expected += basis * Node(strip, i + m);
                }
            }

            Close(strip.PriceAt(strike).Value, expected, $"K {strike}");
        }
    }

    [Theory]
    [InlineData(Lab12Interpolation.Linear)]
    [InlineData(Lab12Interpolation.Cubic)]
    public void PriceAt_AtANode_IsTheNodePrice(Lab12Interpolation interpolation)
    {
        foreach (var spot in new[] { 10.0, 100, 271.3 })
        {
            var strip = Lab12Strip.For(Small with { Spot = spot, Interpolation = interpolation });
            for (var u = strip.FirstWindowNode; u <= strip.LastWindowNode; u++)
            {
                Close(strip.PriceAt(strip.Strike(u)).Value, Node(strip, u), $"S0 {spot}, u {u}");
            }
        }
    }

    [Fact]
    public void PriceAt_StencilInsideGrid_ForEveryWindowStrikeAtTheCorners()
    {
        foreach (var spot in new[] { 10.0, 300 })
        {
            foreach (var exponent in new[] { 6, 16 })
            {
                foreach (var eta in new[] { 0.01, 1 })
                {
                    var strip = Lab12Strip.For(Defaults with { Spot = spot, GridExponent = exponent, FrequencyStep = eta });
                    var n = strip.Count;
                    var name = $"S0 {spot}, n {exponent}, eta {eta}";
                    foreach (var multiple in new[] { Lab12.WindowLow, Lab12.WindowHigh })
                    {
                        var f = n / 2 + Math.Log(multiple * spot / spot) / strip.Lambda;
                        var i = (int)Math.Floor(f);
                        (i - 1).ShouldBeGreaterThanOrEqualTo(0, name);
                        (i + 2).ShouldBeLessThanOrEqualTo(n - 1, name);
                    }

                    for (var s = 0; s <= 300; s++)
                    {
                        var strike = Math.Min(spot * (Lab12.WindowLow + 0.005 * s), Lab12.WindowHigh * spot);
                        strip.PriceAt(strike).IsDefined.ShouldBeTrue($"{name}, K {strike}");
                    }

                    strip.PriceAt(Lab12.WindowLow * spot).IsDefined.ShouldBeTrue(name);
                    strip.PriceAt(Lab12.WindowHigh * spot).IsDefined.ShouldBeTrue(name);
                }
            }
        }
    }

    [Fact]
    public void PriceAt_OutsideStrikeWindow_Throws()
    {
        var strip = Lab12Strip.For(Small);

        foreach (var strike in new[] { 49.999, 200.001, 0, -1, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => strip.PriceAt(strike), $"K {strike}");
        }

        strip.PriceAt(50).IsDefined.ShouldBeTrue();
        strip.PriceAt(200).IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void TryNodePrice_FarNodeOverflow_IsFalseNotNaN()
    {
        var strip = Lab12Strip.For(Defaults with { FrequencyStep = 0.01, Damping = 5 });

        // k_0 = ln S0 - pi / eta is about -310, so e^(-a k_0) = e^1550 overflows.
        strip.TryNodePrice(0, out var price).ShouldBeFalse();
        double.IsNaN(price).ShouldBeFalse();
        for (var u = strip.FirstWindowNode; u <= strip.LastWindowNode; u++)
        {
            strip.TryNodePrice(u, out var windowPrice).ShouldBeTrue($"u {u}");
            double.IsFinite(windowPrice).ShouldBeTrue($"u {u}");
        }

        strip.MaxNodeError.IsDefined.ShouldBeTrue();
        strip.MaxInterpolatedError.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void WindowNodes_HaveFinitePricesOverTheParameterCorners()
    {
        // Every corner of s0, r, sigma, maturity, eta and damping at n 6. An n 16 grid costs about
        // as much as all 64 of those, so n 16 takes the eta and damping corners crossed with the two
        // model corners at the ends of the transform's scale e^((a + 1) m + sigma^2 T (a + 1)^2 / 2):
        // all four model values high and all four low - 8 grids, which hold every extreme of
        // every parameter.
        var models = new[]
        {
            (Spot: 300.0, Rate: 0.1, Volatility: 1.0, Maturity: 3.0),
            (Spot: 10.0, Rate: -0.02, Volatility: 0.0, Maturity: 0.05),
        };
        var corners =
            (from spot in new[] { 10.0, 300 }
             from rate in new[] { -0.02, 0.1 }
             from volatility in new[] { 0.0, 1 }
             from maturity in new[] { 0.05, 3 }
             from eta in new[] { 0.01, 1 }
             from damping in new[] { 0.1, 5 }
             select (spot, rate, volatility, maturity, Exponent: 6, eta, damping))
            .Concat(
                from model in models
                from eta in new[] { 0.01, 1 }
                from damping in new[] { 0.1, 5 }
                select (model.Spot, model.Rate, model.Volatility, model.Maturity, Exponent: 16, eta, damping));

        var count = 0;
        foreach (var (spot, rate, volatility, maturity, exponent, eta, damping) in corners)
        {
            var parameters = Defaults with
            {
                Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity,
                GridExponent = exponent, FrequencyStep = eta, Damping = damping,
            };
            var grid = Lab12Grid.Build(parameters);
            var name = $"{parameters}";
            for (var u = grid.FirstWindowNode; u <= grid.LastWindowNode; u++)
            {
                grid.TryNodePrice(u, out var price).ShouldBeTrue($"{name}, u {u}");
                double.IsFinite(price).ShouldBeTrue($"{name}, u {u}");
            }

            grid.MaxNodeError.IsDefined.ShouldBeTrue(name);
            count++;
        }

        count.ShouldBe(64 + 8);
    }

    [Theory]
    [InlineData(Lab12Interpolation.Linear)]
    [InlineData(Lab12Interpolation.Cubic)]
    public void PriceAt_NonFiniteStencil_IsUndefinedWithReason(Lab12Interpolation interpolation)
    {
        var grid = Lab12Grid.Build(Small);
        var middle = grid.Count / 2;
        var strip = new Lab12Strip(grid.WithoutPrice(middle), interpolation);

        strip.TryNodePrice(middle, out _).ShouldBeFalse();
        var atMoney = strip.PriceAt(100);
        atMoney.IsDefined.ShouldBeFalse();
        atMoney.Reason.ShouldBeOfType<NonFiniteGridPrice>();

        // A strike whose stencil leaves out the node is defined.
        strip.PriceAt(strip.Strike(middle + 3)).IsDefined.ShouldBeTrue();
        strip.PriceAt(strip.Strike(middle - 3)).IsDefined.ShouldBeTrue();

        // Node N/2 is in the accuracy window, so both errors are undefined too.
        strip.MaxNodeError.Reason.ShouldBeOfType<NonFiniteGridPrice>();
        strip.MaxInterpolatedError.Reason.ShouldBeOfType<NonFiniteGridPrice>();

        // A node outside the accuracy window leaves the node error defined.
        var outside = new Lab12Strip(grid.WithoutPrice(grid.FirstWindowNode), interpolation);
        outside.MaxNodeError.IsDefined.ShouldBeTrue();
        outside.MaxNodeError.Value.ShouldBe(new Lab12Strip(grid, interpolation).MaxNodeError.Value);
    }

    [Theory]
    [InlineData(100, 12, 0.25)]
    [InlineData(37.5, 9, 0.6)]
    [InlineData(300, 6, 1)]
    public void MaxNodeError_IsOverNodesInTheAccuracyWindow(double spot, int exponent, double eta)
    {
        var parameters = Defaults with { Spot = spot, GridExponent = exponent, FrequencyStep = eta };
        var strip = Lab12Strip.For(parameters);
        var theory = Lab12Theory.For(parameters);

        var expected = 0.0;
        var nodes = 0;
        for (var u = 0; u < strip.Count; u++)
        {
            var strike = strip.Strike(u);
            if (strike >= 0.7 * spot && strike <= 1.4 * spot)
            {
                expected = Math.Max(expected, Math.Abs(Node(strip, u) - theory.CallPrice(strike)));
                nodes++;
            }
        }

        nodes.ShouldBeGreaterThan(0);
        strip.MaxNodeError.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(Lab12Interpolation.Linear, 100, 12)]
    [InlineData(Lab12Interpolation.Cubic, 100, 12)]
    [InlineData(Lab12Interpolation.Linear, 37.5, 8)]
    [InlineData(Lab12Interpolation.Cubic, 300, 6)]
    public void MaxInterpolatedError_IsOver141StrikesInTheAccuracyWindow(Lab12Interpolation interpolation, double spot, int exponent)
    {
        var parameters = Defaults with { Spot = spot, GridExponent = exponent, Interpolation = interpolation };
        var strip = Lab12Strip.For(parameters);
        var theory = Lab12Theory.For(parameters);

        var expected = 0.0;
        for (var i = 0; i <= 140; i++)
        {
            var strike = spot * (0.7 + 0.005 * i);
            expected = Math.Max(expected, Math.Abs(strip.PriceAt(strike).Value - theory.CallPrice(strike)));
        }

        strip.MaxInterpolatedError.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(100, 0.03, 0.2, 1, 1.5, 0, 100)]
    [InlineData(100, 0.03, 0.2, 1, 1.5, 1, 100)]
    [InlineData(100, 0.03, 0.2, 1, 1.5, 10, 80)]
    [InlineData(250, -0.02, 0.6, 3, 0.1, 2.5, 499)]
    [InlineData(10, 0.1, 0, 0.05, 5, 7.25, 5)]
    public void IntegrandAt_IsRealPartOfDampedTransformTimesPhase(
        double spot, double rate, double volatility, double maturity, double damping, double v, double strike)
    {
        var parameters = Defaults with
        {
            Spot = spot, Rate = rate, Volatility = volatility, Maturity = maturity, Damping = damping, GridExponent = 6,
        };
        var strip = Lab12Strip.For(parameters);

        var expected = (Complex.Exp(new Complex(0, -v * Math.Log(strike))) * Psi(parameters, v)).Real;
        Close(strip.IntegrandAt(v, strike), expected, $"v {v}, K {strike}");

        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(-1e-9, strike));
        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(double.NaN, strike));
        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(double.PositiveInfinity, strike));
        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(v, spot * 0.49));
        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(v, spot * 2.01));
        Should.Throw<ArgumentOutOfRangeException>(() => strip.IntegrandAt(v, double.NaN));
    }

    [Theory]
    [InlineData(100, 12, 0.25)]
    [InlineData(10, 6, 1)]
    [InlineData(300, 11, 0.01)]
    public void GridFacts_AreTheStatedFormulas(double spot, int exponent, double eta)
    {
        var strip = Lab12Strip.For(Defaults with { Spot = spot, GridExponent = exponent, FrequencyStep = eta });
        var n = 1 << exponent;
        var lambda = 2 * Math.PI / (n * eta);

        (strip.Count, strip.Exponent, strip.Eta).ShouldBe((n, exponent, eta));
        strip.Lambda.ShouldBe(lambda);
        strip.PriceSpacingAtMoney.ShouldBe(spot * (Math.Exp(lambda) - 1));
        Close(strip.PriceSpacingAtMoney, strip.Strike(n / 2 + 1) - spot, "spacing");
        strip.Strike(0).ShouldBe(spot * Math.Exp(-lambda * n / 2));
        strip.Strike(n - 1).ShouldBe(spot * Math.Exp(lambda * (n / 2 - 1)));
        (strip.Lambda * strip.Eta).ShouldBe(2 * Math.PI / n, 1e-15);
        strip.TruncationPoint.ShouldBe(n * eta);

        strip.Strike(strip.FirstWindowNode).ShouldBeGreaterThanOrEqualTo(0.5 * spot);
        strip.Strike(strip.FirstWindowNode - 1).ShouldBeLessThan(0.5 * spot);
        strip.Strike(strip.LastWindowNode).ShouldBeLessThanOrEqualTo(2 * spot);
        strip.Strike(strip.LastWindowNode + 1).ShouldBeGreaterThan(2 * spot);
    }

    [Theory]
    [InlineData(100, 12, 0.25, Lab12Quadrature.Simpson, Lab12Interpolation.Cubic)]
    [InlineData(37.5, 8, 0.5, Lab12Quadrature.Trapezoid, Lab12Interpolation.Linear)]
    [InlineData(300, 6, 1, Lab12Quadrature.Simpson, Lab12Interpolation.Linear)]
    public void For_EqualsSnapshotStrip(double spot, int exponent, double eta, Lab12Quadrature quadrature, Lab12Interpolation interpolation)
    {
        var parameters = Defaults with
        {
            Spot = spot, GridExponent = exponent, FrequencyStep = eta, Quadrature = quadrature,
            Interpolation = interpolation, Paths = 1_000,
        };
        var run = new Lab12Run(parameters, Seed.Default);

        var strip = Lab12Strip.For(parameters);
        foreach (var snapshot in new[] { run.Snapshot(0), run.Snapshot(1_000), run.Provisional(500) })
        {
            snapshot.Strip.ShouldNotBeSameAs(strip);
            AssertStripsEqual(strip, snapshot.Strip);
        }
    }

    [Fact]
    public void Strip_DoesNotDependOnSeed()
    {
        var parameters = Small with { Paths = 1_000 };
        var expected = new Lab12Run(parameters, Seed.Default).Snapshot(0).Strip;

        foreach (var seed in new[] { new Seed(0), new Seed(0x5eed_0001), new Seed(uint.MaxValue) })
        {
            AssertStripsEqual(expected, new Lab12Run(parameters, seed).Snapshot(1_000).Strip);
        }

        // Nor on the paths or the integrand's moneyness, which the strip does not read.
        var run = new Lab12Run(parameters, new Seed(7));
        run.Update(parameters with { Paths = 1_500, IntegrandMoneyness = 1.8 }, new Seed(8));
        AssertStripsEqual(expected, run.Snapshot(1_500).Strip);
        AssertStripsEqual(expected, Lab12Strip.For(parameters with { Paths = 200_000, IntegrandMoneyness = 0.5 }));
    }

    [Fact]
    public void Accessors_OutOfRange_Throw()
    {
        var strip = Lab12Strip.For(Small);
        var n = strip.Count;

        foreach (var u in new[] { -1, n, int.MinValue, int.MaxValue })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => strip.LogStrike(u), $"u {u}");
            Should.Throw<ArgumentOutOfRangeException>(() => strip.Strike(u), $"u {u}");
            Should.Throw<ArgumentOutOfRangeException>(() => strip.TryNodePrice(u, out _), $"u {u}");
        }

        strip.LogStrike(0).ShouldBe(Math.Log(100) - Math.PI / Small.FrequencyStep, 1e-12);
        strip.Strike(n - 1).ShouldBeGreaterThan(0);
        Should.Throw<ArgumentNullException>(() => Lab12Strip.For(null!));
        Should.Throw<ArgumentException>(() => Lab12Strip.For(Small with { GridExponent = 17 }));
        Should.Throw<ArgumentException>(() => Lab12Strip.For(Small with { Damping = 0 }));
    }

    [Fact]
    public void Accessors_DoNotAllocate()
    {
        var strip = Lab12Strip.For(Small);

        var sum = 0.0;
        Allocations.Minimum(() => sum += Read(strip)).ShouldBe(0L);
        double.IsFinite(sum).ShouldBeTrue();

        static double Read(Lab12Strip strip)
        {
            var sum = 0.0;
            for (var u = strip.FirstWindowNode; u <= strip.LastWindowNode; u++)
            {
                sum += strip.LogStrike(u) + strip.Strike(u);
                if (strip.TryNodePrice(u, out var price))
                {
                    sum += price;
                }

                sum += strip.IntegrandAt(u * 0.01, strip.Strike(u));
            }

            return sum;
        }
    }

    // Engine v1, defaults, generated once by this implementation and pinned (spec Q-039
    // Acceptance): node prices at N/2 - 3..N/2 + 3, both errors, PriceAt at 80, 100 and 125 and
    // IntegrandAt at v 0, 1 and 10 for K 100.
    [Fact]
    public void Strip_Defaults_MatchesPinnedV1GoldenValues()
    {
        var strip = Lab12Strip.For(Defaults);
        var middle = strip.Count / 2;

        for (var d = -3; d <= 3; d++)
        {
            Close(Node(strip, middle + d), GoldenNodePrices[d + 3], $"node N/2 + {d}");
        }

        Close(strip.MaxNodeError.Value, GoldenMaxNodeError, "max node error");
        Close(strip.MaxInterpolatedError.Value, GoldenMaxInterpolatedError, "max interpolated error");
        Close(strip.PriceAt(80).Value, GoldenPriceAt[0], "PriceAt 80");
        Close(strip.PriceAt(100).Value, GoldenPriceAt[1], "PriceAt 100");
        Close(strip.PriceAt(125).Value, GoldenPriceAt[2], "PriceAt 125");
        Close(strip.IntegrandAt(0, 100), GoldenIntegrandAt[0], "IntegrandAt 0");
        Close(strip.IntegrandAt(1, 100), GoldenIntegrandAt[1], "IntegrandAt 1");
        Close(strip.IntegrandAt(10, 100), GoldenIntegrandAt[2], "IntegrandAt 10");
    }

    // Every value two strips show, bitwise: the grid facts, every node, both errors, PriceAt
    // across the strike window and the integrand.
    internal static void AssertStripsEqual(Lab12Strip expected, Lab12Strip actual)
    {
        (actual.Count, actual.Exponent, actual.Interpolation).ShouldBe((expected.Count, expected.Exponent, expected.Interpolation));
        (actual.FirstWindowNode, actual.LastWindowNode).ShouldBe((expected.FirstWindowNode, expected.LastWindowNode));
        Bits(actual.Eta).ShouldBe(Bits(expected.Eta), "eta");
        Bits(actual.Lambda).ShouldBe(Bits(expected.Lambda), "lambda");
        Bits(actual.TruncationPoint).ShouldBe(Bits(expected.TruncationPoint), "truncation");
        Bits(actual.PriceSpacingAtMoney).ShouldBe(Bits(expected.PriceSpacingAtMoney), "spacing");
        AssertEstimateEqual(expected.MaxNodeError, actual.MaxNodeError, "max node error");
        AssertEstimateEqual(expected.MaxInterpolatedError, actual.MaxInterpolatedError, "max interpolated error");
        for (var u = 0; u < expected.Count; u++)
        {
            Bits(actual.LogStrike(u)).ShouldBe(Bits(expected.LogStrike(u)), $"log strike {u}");
            Bits(actual.Strike(u)).ShouldBe(Bits(expected.Strike(u)), $"strike {u}");
            var finite = expected.TryNodePrice(u, out var price);
            actual.TryNodePrice(u, out var actualPrice).ShouldBe(finite, $"finite {u}");
            Bits(actualPrice).ShouldBe(Bits(price), $"node {u}");
        }

        var spot = expected.Strike(expected.Count / 2);
        foreach (var moneyness in new[] { 0.5, 0.7731, 1, 1.25, 2 })
        {
            var strike = moneyness * spot;
            AssertEstimateEqual(expected.PriceAt(strike), actual.PriceAt(strike), $"PriceAt {moneyness}");
            foreach (var v in new[] { 0, 1.5, 10 })
            {
                Bits(actual.IntegrandAt(v, strike)).ShouldBe(Bits(expected.IntegrandAt(v, strike)), $"integrand {v}, {moneyness}");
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

    private static double Node(Lab12Strip strip, int u)
    {
        strip.TryNodePrice(u, out var price).ShouldBeTrue($"u {u}");
        return price;
    }

    // psi(v) = e^(-rT) phi(v - (a + 1) i) / (a^2 + a - v^2 + i (2a + 1) v), phi(u) = exp(i u m - sigma^2 u^2 T / 2).
    private static Complex Psi(Lab12Parameters p, double v)
    {
        var m = Math.Log(p.Spot) + (p.Rate - 0.5 * p.Volatility * p.Volatility) * p.Maturity;
        var u = new Complex(v, -(p.Damping + 1));
        var phi = Complex.Exp(Complex.ImaginaryOne * u * m - 0.5 * p.Volatility * p.Volatility * u * u * p.Maturity);
        var a = p.Damping;
        return Math.Exp(-p.Rate * p.Maturity) * phi / new Complex(a * a + a - v * v, (2 * a + 1) * v);
    }

    // Relative 1e-12, or absolute 1e-12 near zero (spec Q-039 Acceptance).
    private static void Close(double actual, double expected, string message) =>
        actual.ShouldBe(expected, 1e-12 * Math.Max(1, Math.Abs(expected)), message);

    private static readonly double[] GoldenNodePrices =
    [
        10.36599563202009, 10.043242711985233, 9.725679422649351, 9.413403166773325,
        9.106505669856277, 8.805072782094213, 8.509184296105776,
    ];

    private const double GoldenMaxNodeError = 2.170799255907241E-07;

    private const double GoldenMaxInterpolatedError = 3.006273772143686E-07;

    private static readonly double[] GoldenPriceAt = [23.223991006455584, 9.413403166773325, 1.952099131526846];

    private static readonly double[] GoldenIntegrandAt = [30066.582708783368, 14880.197002332825, -11.250832278243507];
}
