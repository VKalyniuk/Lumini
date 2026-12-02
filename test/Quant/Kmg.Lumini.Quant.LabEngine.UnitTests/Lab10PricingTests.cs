using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class Lab10PricingTests
{
    private static readonly Lab10Parameters Defaults = Lab10Parameters.From(Lab10.Definition.Defaults());

    private static Lab10Parameters With(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility) =>
        Defaults with
        {
            Type = type,
            Spot = spot,
            Strike = strike,
            Maturity = maturity,
            Rate = rate,
            Volatility = volatility,
        };

    public static TheoryData<OptionType, double, double, double, double, double> Points => new()
    {
        // type, s0, strike, maturity, rate, sigma
        { OptionType.Call, 100, 100, 1, 0.03, 0.2 },
        { OptionType.Put, 100, 100, 1, 0.03, 0.2 },
        { OptionType.Call, 120, 100, 0.5, -0.02, 0.6 },
        { OptionType.Put, 80, 160, 3, 0.1, 1 },
        { OptionType.Call, 10, 300, 0.05, 0.01, 0.05 },
        { OptionType.Put, 300, 10, 2, -0.01, 0.35 },
    };

    [Theory]
    [MemberData(nameof(Points))]
    public void For_PriceAndGreeks_AreBlackScholes(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        var pricing = Lab10Pricing.For(With(type, spot, strike, maturity, rate, volatility));

        pricing.Price.ShouldBe(BlackScholes.Price(type, spot, strike, maturity, rate, volatility));
        pricing.CallPrice.ShouldBe(BlackScholes.Price(OptionType.Call, spot, strike, maturity, rate, volatility));
        pricing.PutPrice.ShouldBe(BlackScholes.Price(OptionType.Put, spot, strike, maturity, rate, volatility));
        pricing.Delta.Value.ShouldBe(BlackScholes.Delta(type, spot, strike, maturity, rate, volatility));
        pricing.Gamma.Value.ShouldBe(BlackScholes.Gamma(type, spot, strike, maturity, rate, volatility));
        pricing.Vega.Value.ShouldBe(BlackScholes.Vega(type, spot, strike, maturity, rate, volatility));
        pricing.Theta.Value.ShouldBe(BlackScholes.Theta(type, spot, strike, maturity, rate, volatility));
    }

    [Theory]
    [InlineData(OptionType.Call, 0.0, 0.2)]
    [InlineData(OptionType.Put, 0.0, 0.2)]
    [InlineData(OptionType.Call, 1.0, 0.0)]
    [InlineData(OptionType.Put, 1.0, 0.0)]
    [InlineData(OptionType.Call, 0.0, 0.0)]
    public void For_MaturityOrVolatilityZero_GreeksUndefinedWithReason(OptionType type, double maturity, double volatility)
    {
        var pricing = Lab10Pricing.For(With(type, 120, 100, maturity, 0.03, volatility));

        pricing.Price.ShouldBe(BlackScholes.Price(type, 120, 100, maturity, 0.03, volatility));
        AssertGreeksUndefined(pricing);
    }

    [Fact]
    public void For_DiffusionUnderflow_GreeksUndefinedWithReason()
    {
        // sigma above 0 with sigma * sqrt(T) underflowing to 0: the price is the sigma = 0 limit.
        var pricing = Lab10Pricing.For(With(OptionType.Call, 100, 100, 0.04, 0, 5e-324));

        pricing.Price.ShouldBe(0.0);
        pricing.Price.ShouldBe(BlackScholes.Price(OptionType.Call, 100, 100, 0.04, 0, 5e-324));
        AssertGreeksUndefined(pricing);
    }

    [Theory]
    [InlineData(OptionType.Call, 1e-9, 1e-9)]
    [InlineData(OptionType.Put, 1e-9, 1e-9)]
    [InlineData(OptionType.Call, 1e-9, 5e-324)]
    [InlineData(OptionType.Put, 1e-9, 5e-324)]
    [InlineData(OptionType.Call, 1, 1e-320)]
    public void For_NearDegenerate_GreeksFiniteOrUndefined(OptionType type, double maturity, double volatility)
    {
        var pricing = Lab10Pricing.For(With(type, 100, 100, maturity, 0, volatility));

        double.IsFinite(pricing.Price).ShouldBeTrue();
        foreach (var greek in new[] { pricing.Delta, pricing.Gamma, pricing.Vega, pricing.Theta })
        {
            if (greek.IsDefined)
            {
                double.IsFinite(greek.Value).ShouldBeTrue();
            }
            else
            {
                greek.Reason.ShouldBeOfType<NoTimeOrVolatility>();
            }
        }

        if (volatility == 1e-320)
        {
            // phi(0) / (S0 v) overflows at a subnormal v: Gamma is undefined, never inf.
            pricing.Gamma.Reason.ShouldBeOfType<NoTimeOrVolatility>();
            pricing.Delta.Value.ShouldBe(0.5);
        }
    }

    [Fact]
    public void For_DriftChange_ChangesNothing()
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            var low = Lab10Pricing.For(With(type, 90, 100, 1.5, 0.02, 0.3) with { Drift = -0.2 });
            var high = Lab10Pricing.For(With(type, 90, 100, 1.5, 0.02, 0.3) with { Drift = 0.3 });

            high.Price.ShouldBe(low.Price);
            high.CallPrice.ShouldBe(low.CallPrice);
            high.PutPrice.ShouldBe(low.PutPrice);
            high.Delta.Value.ShouldBe(low.Delta.Value);
            high.Gamma.Value.ShouldBe(low.Gamma.Value);
            high.Vega.Value.ShouldBe(low.Vega.Value);
            high.Theta.Value.ShouldBe(low.Theta.Value);
            high.ParityDifference.ShouldBe(low.ParityDifference);
            high.SpotRange.ShouldBe(low.SpotRange);
            high.ValueAt(150).ShouldBe(low.ValueAt(150));
        }
    }

    [Theory]
    [MemberData(nameof(Points))]
    public void Parity_LeftRightAndDifference(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        var pricing = Lab10Pricing.For(With(type, spot, strike, maturity, rate, volatility));

        pricing.ParityLeft.ShouldBe(pricing.CallPrice - pricing.PutPrice);
        pricing.ParityRight.ShouldBe(spot - strike * Math.Exp(-rate * maturity));
        pricing.ParityDifference.ShouldBe(pricing.ParityLeft - pricing.ParityRight);
        Math.Abs(pricing.ParityDifference).ShouldBeLessThanOrEqualTo(1e-12 * Math.Max(spot, strike));
    }

    [Theory]
    [InlineData(OptionType.Call, 1.0, 0.2)]
    [InlineData(OptionType.Put, 1.0, 0.2)]
    [InlineData(OptionType.Call, 0.0, 0.2)]
    [InlineData(OptionType.Put, 2.0, 0.0)]
    public void ValueAt_And_PayoffAt_OverSpotRange(OptionType type, double maturity, double volatility)
    {
        const double strike = 100;
        var pricing = Lab10Pricing.For(With(type, 110, strike, maturity, 0.03, volatility));
        var (lower, upper) = pricing.SpotRange;

        pricing.ValueAt(110).ShouldBe(pricing.Price);
        for (var i = 0; i <= 20; i++)
        {
            var x = lower + (upper - lower) * i / 20;
            var payoff = type == OptionType.Call ? Math.Max(x - strike, 0) : Math.Max(strike - x, 0);

            pricing.ValueAt(x).ShouldBe(BlackScholes.Price(type, x, strike, maturity, 0.03, volatility));
            pricing.PayoffAt(x).ShouldBe(payoff);
        }

        if (maturity == 0)
        {
            pricing.ValueAt(150).ShouldBe(pricing.PayoffAt(150));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => pricing.ValueAt(0));
        Should.Throw<ArgumentOutOfRangeException>(() => pricing.PayoffAt(double.NaN));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(137.5)]
    [InlineData(300)]
    public void SpotRange_IsQuarterToTwiceStrike(double strike)
    {
        var pricing = Lab10Pricing.For(With(OptionType.Call, 100, strike, 1, 0.03, 0.2));

        pricing.SpotRange.ShouldBe((0.25 * strike, 2 * strike));
    }

    private static void AssertGreeksUndefined(Lab10Pricing pricing)
    {
        foreach (var greek in new[] { pricing.Delta, pricing.Gamma, pricing.Vega, pricing.Theta })
        {
            greek.IsDefined.ShouldBeFalse();
            greek.Reason.ShouldBeOfType<NoTimeOrVolatility>();
        }
    }
}
