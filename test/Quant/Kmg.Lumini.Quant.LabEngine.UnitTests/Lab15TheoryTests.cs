using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's analytic side (spec Q-067 Domain items 2, 5, 7 and 8): Feller, the check price and its
// truncation bound, v-bar, and the argument rules of CallPrice and ImpliedVolatility. The capped
// corner's reference is Lab15HestonTests' (mpmath at mp.dps 60, P1/P2 over the original
// little-trap function, tanh-sinh).
public class Lab15TheoryTests
{
    private static readonly Lab15Parameters Defaults = Lab15Parameters.From(Lab15.Definition.Defaults());

    // v0 = theta = 0.0025, kappa 0.1, xi 1.5, rho -0.95, T 3, kstar 1 at S0 100, r 0.03.
    private static readonly Lab15Parameters Capped = Defaults with
    {
        InitialVariance = 0.0025,
        LongRunVariance = 0.0025,
        MeanReversion = 0.1,
        VolOfVol = 1.5,
        Correlation = -0.95,
        Maturity = 3.0,
        CheckMoneyness = 1.0,
    };

    [Theory]
    [InlineData(2.0, 0.04, 0.3, 0.16, 0.09, true)]
    [InlineData(2.0, 0.0625, 0.5, 0.25, 0.25, true)]
    [InlineData(0.1, 0.0025, 1.5, 0.0005, 2.25, false)]
    [InlineData(10.0, 0.25, 0.01, 5.0, 0.0001, true)]
    public void Feller_IsTwoKappaThetaAgainstXiSquared(
        double meanReversion, double longRunVariance, double volOfVol, double left, double right, bool holds)
    {
        var theory = Lab15Theory.For(Defaults with
        {
            MeanReversion = meanReversion, LongRunVariance = longRunVariance, VolOfVol = volOfVol,
        });

        theory.FellerLeft.ShouldBe(2 * meanReversion * longRunVariance);
        theory.FellerRight.ShouldBe(volOfVol * volOfVol);
        theory.FellerLeft.ShouldBe(left, 1e-15);
        theory.FellerRight.ShouldBe(right, 1e-15);
        theory.FellerHolds.ShouldBe(holds);
    }

    [Fact]
    public void FellerHolds_AtDefaults_AndFailsForEquitySkewAndTryVarianceHitsZero()
    {
        var defaults = Lab15.Definition.Defaults();
        var equitySkew = Lab15.Definition.Presets.Single(p => p.Id == "equity-skew").ApplyTo(defaults);
        var varianceHitsZero = Lab15.Definition.TryThis.Single(t => t.Id == "try-variance-hits-zero").ApplyTo(defaults);

        Lab15Theory.For(Lab15Parameters.From(defaults)).FellerHolds.ShouldBeTrue();
        Lab15Theory.For(Lab15Parameters.From(equitySkew)).FellerHolds.ShouldBeFalse();
        Lab15Theory.For(Lab15Parameters.From(varianceHitsZero)).FellerHolds.ShouldBeFalse();
    }

    [Fact]
    public void Feller_Violated_NoParameterClamped()
    {
        // 2 kappa theta = 5e-4 against xi^2 = 2.25: the theory uses the values as given.
        var parameters = Defaults with { MeanReversion = 0.1, LongRunVariance = 0.0025, VolOfVol = 1.5 };
        var model = new Lab15Model(100.0, 0.03, 0.04, 0.0025, 0.1, 1.5, -0.7);

        var theory = Lab15Theory.For(parameters);

        theory.FellerHolds.ShouldBeFalse();
        theory.FellerLeft.ShouldBe(2 * 0.1 * 0.0025);
        theory.FellerRight.ShouldBe(1.5 * 1.5);
        theory.AverageVariance.ShouldBe(0.0025 + (0.04 - 0.0025) * (1 - Math.Exp(-0.1)) / 0.1);
        theory.CheckPrice.ShouldBe(Lab15Heston.CallPrice(model, 100.0, 1.0).Price);
        theory.AtmVolatility.Value.ShouldBe(
            Lab15ImpliedVolatility.Of(model with { Spot = 1.0 }, 1.0, 1.0, Lab15Nodes.ForGrid(model with { Spot = 1.0 }, 1.0)).Value);
    }

    [Theory]
    [InlineData(100.0, 1.0)]
    [InlineData(100.0, 0.5)]
    [InlineData(37.5, 2.0)]
    [InlineData(300.0, 1.3)]
    public void CheckPrice_IsCallAtKstarTimesS0(double spot, double checkMoneyness)
    {
        var parameters = Defaults with { Spot = spot, CheckMoneyness = checkMoneyness };
        var model = new Lab15Model(spot, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);

        var theory = Lab15Theory.For(parameters);

        theory.CheckPrice.ShouldBe(Lab15Heston.CallPrice(model, spot * checkMoneyness, 1.0).Price);
        theory.CheckPrice.ShouldBe(theory.CallPrice(parameters.CheckStrike, parameters.Maturity));
    }

    [Theory]
    [InlineData(0.04, 0.04, 2.0, 1.0)]
    [InlineData(0.02, 0.06, 1.5, 1.0)]
    [InlineData(0.25, 0.0025, 0.1, 0.1)]
    [InlineData(0.0025, 0.25, 10.0, 3.0)]
    public void AverageVariance_IsTheStatedMean(double v0, double theta, double kappa, double maturity)
    {
        var theory = Lab15Theory.For(Defaults with
        {
            InitialVariance = v0, LongRunVariance = theta, MeanReversion = kappa, Maturity = maturity,
        });

        // (1 / T) int_0^T E[v_t] dt, E[v_t] = theta + (v0 - theta) e^(-kappa t), by the midpoint rule.
        const int steps = 100_000;
        var sum = 0.0;
        for (var i = 0; i < steps; i++)
        {
            sum += theta + (v0 - theta) * Math.Exp(-kappa * (i + 0.5) * maturity / steps);
        }

        theory.AverageVariance.ShouldBe(sum / steps, 1e-10);
        theory.AverageVariance.ShouldBe(
            theta + (v0 - theta) * (1 - Math.Exp(-kappa * maturity)) / (kappa * maturity), 1e-15);
    }

    [Fact]
    public void For_InvalidParameters_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Lab15Theory.For(null!));
        Should.Throw<ArgumentException>(() => Lab15Theory.For(Defaults with { VolOfVol = 0.0 }));
        Should.Throw<ArgumentException>(() => Lab15Theory.For(Defaults with { Correlation = -1.0 }));
        Should.Throw<ArgumentException>(() => Lab15Theory.For(Defaults with { Maturity = 0.05 }));
        Should.Throw<ArgumentException>(() => Lab15Theory.For(Defaults with { InitialVariance = double.NaN }));
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-1.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(double.PositiveInfinity, 1.0)]
    [InlineData(100.0, 0.0)]
    [InlineData(100.0, 0.0024)]
    [InlineData(100.0, 3.0001)]
    [InlineData(100.0, double.NaN)]
    public void CallPrice_StrikeOrMaturityOutOfRange_Throws(double strike, double maturity)
    {
        var theory = Lab15Theory.For(Defaults);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.CallPrice(strike, maturity));
        double.IsFinite(theory.CallPrice(100.0, 0.0025)).ShouldBeTrue();
        double.IsFinite(theory.CallPrice(100.0, 3.0)).ShouldBeTrue();
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-1.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(double.PositiveInfinity, 1.0)]
    [InlineData(100.0, 0.0)]
    [InlineData(100.0, 0.0024)]
    [InlineData(100.0, 3.0001)]
    [InlineData(100.0, double.NaN)]
    public void ImpliedVolatility_StrikeOrMaturityOutOfRange_Throws(double strike, double maturity)
    {
        var theory = Lab15Theory.For(Defaults);

        Should.Throw<ArgumentOutOfRangeException>(() => theory.ImpliedVolatility(strike, maturity));
        theory.ImpliedVolatility(100.0, 0.0025).IsDefined.ShouldBeTrue();
        theory.ImpliedVolatility(100.0, 3.0).IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void CheckTruncationBound_Defaults_IsZero()
    {
        foreach (var checkMoneyness in new[] { 0.5, 1.0, 2.0 })
        {
            Lab15Theory.For(Defaults with { CheckMoneyness = checkMoneyness }).CheckTruncationBound.ShouldBe(0.0);
        }
    }

    [Fact]
    public void CheckTruncationBound_CappedCorner_IsPositiveAndBoundsTheReferenceError()
    {
        var theory = Lab15Theory.For(Capped);

        theory.CheckTruncationBound.ShouldBeGreaterThan(0.0);
        Math.Abs(theory.CheckPrice - Lab15HestonTests.CappedReference100).ShouldBeLessThanOrEqualTo(theory.CheckTruncationBound);
    }

    [Fact]
    public void CheckPrice_CappedCorner_IsDefinedAndNotClampedBeyondRounding()
    {
        var theory = Lab15Theory.For(Capped);
        var model = new Lab15Model(100.0, 0.03, 0.0025, 0.0025, 0.1, 1.5, -0.95);
        var lower = Math.Max(100.0 - 100.0 * Math.Exp(-0.03 * 3.0), 0.0);

        // The price as computed, before the clamp, is inside its no-arbitrage interval within 1e-10 S0.
        var raw = 100.0 - Lab15Heston.Integral(model, 3.0, Lab15Nodes.ForStrike(model, 100.0, 3.0), 100.0);

        double.IsFinite(theory.CheckPrice).ShouldBeTrue();
        theory.CheckPrice.ShouldBeInRange(lower, 100.0);
        raw.ShouldBeInRange(lower - 1e-10 * 100.0, 100.0 + 1e-10 * 100.0);
        theory.CheckPrice.ShouldBe(Math.Clamp(raw, lower, 100.0));
    }

    // Spec Q-071 Domain 10: the lazy check price and bound are the eager computation's doubles.
    [Fact]
    public void CheckPrice_FirstRead_SameBitsAsEager()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { Spot = 37.5, CheckMoneyness = 1.3 }, Capped })
        {
            var eager = Lab15Heston.CallPrice(Lab15Model.From(parameters), parameters.CheckStrike, parameters.Maturity);
            var bound = Lab15Theory.For(parameters);
            var price = Lab15Theory.For(parameters);

            // Either lazy member may be read first; both come from the one call.
            BitConverter.DoubleToInt64Bits(bound.CheckTruncationBound).ShouldBe(BitConverter.DoubleToInt64Bits(eager.TruncationBound));
            BitConverter.DoubleToInt64Bits(bound.CheckPrice).ShouldBe(BitConverter.DoubleToInt64Bits(eager.Price));
            BitConverter.DoubleToInt64Bits(price.CheckPrice).ShouldBe(BitConverter.DoubleToInt64Bits(eager.Price));
            BitConverter.DoubleToInt64Bits(price.CheckTruncationBound).ShouldBe(BitConverter.DoubleToInt64Bits(eager.TruncationBound));
        }
    }

    // Spec Q-071 Domain 10 and 13: the at-the-money volatility read from a shared grid-set holder,
    // whether the holder is untouched, part-way or built, is For's, and the set is built once.
    [Fact]
    public void AtmVolatility_FromSharedHolder_SameBitsAsFor()
    {
        foreach (var parameters in new[] { Defaults, Defaults with { VolOfVol = 0.5, Maturity = 0.1 }, Capped })
        {
            var unit = Lab15Model.From(parameters).AtUnitSpot;
            var built = 0;
            var holder = new Lab15GridSetHolder(unit, parameters.Maturity, () => built++);
            var expected = Bits(Lab15Theory.For(parameters).AtmVolatility);

            // Part-way: one step of the builder item 40 would step, then the theory completes it.
            holder.Builder.Step(1).ShouldBeGreaterThan(0);
            Bits(Lab15Theory.Of(parameters, holder).AtmVolatility).ShouldBe(expected);
            built.ShouldBe(1);

            // Another spot shares the unit-spot set: no second build, For's value at that spot.
            var moved = parameters with { Spot = 237.5 };
            Bits(Lab15Theory.Of(moved, holder).AtmVolatility).ShouldBe(Bits(Lab15Theory.For(moved).AtmVolatility));
            built.ShouldBe(1);

            // An untouched holder too.
            var fresh = new Lab15GridSetHolder(unit, parameters.Maturity);
            Bits(Lab15Theory.Of(parameters, fresh).AtmVolatility).ShouldBe(expected);
            fresh.IsBuilt.ShouldBeTrue();
        }

        // A holder of another key is refused.
        var other = new Lab15GridSetHolder(Lab15Model.From(Capped).AtUnitSpot, Capped.Maturity);
        Should.Throw<ArgumentException>(() => Lab15Theory.Of(Defaults, other));
    }

    // An undefined estimate is NaN.
    private static long Bits(Estimate estimate) =>
        BitConverter.DoubleToInt64Bits(estimate.IsDefined ? estimate.Value : double.NaN);

    [Fact]
    public void Equals_LazyMembersReadOrNot_Equal()
    {
        var read = Lab15Theory.For(Defaults);
        var unread = Lab15Theory.For(Defaults);
        _ = read.CheckPrice;
        _ = read.CheckTruncationBound;
        _ = read.AtmVolatility;

        read.Equals(unread).ShouldBeTrue();
        unread.Equals(read).ShouldBeTrue();
        (read == Lab15Theory.For(Defaults)).ShouldBeTrue();

        // A different check strike or maturity is a different theory.
        read.Equals(Lab15Theory.For(Defaults with { CheckMoneyness = 1.3 })).ShouldBeFalse();
        read.Equals(Lab15Theory.For(Defaults with { Maturity = 2.0 })).ShouldBeFalse();
        read.Equals(null).ShouldBeFalse();
    }

    [Fact]
    public void GetHashCode_EqualTheories_Equal()
    {
        var read = Lab15Theory.For(Capped);
        var unread = Lab15Theory.For(Capped);
        _ = read.AtmVolatility;

        read.Equals(unread).ShouldBeTrue();
        read.GetHashCode().ShouldBe(unread.GetHashCode());
        Lab15Theory.For(Defaults).GetHashCode().ShouldBe(Lab15Theory.For(Defaults).GetHashCode());
    }
}
