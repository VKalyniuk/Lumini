using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values: mpmath 1.4.1 at 60 digits, printed to 25 significant digits, on the exact
// doubles of the arguments. Prices from doc 05's closed forms; the Greeks by mpmath's numerical
// differentiation of that price (diff in S0, twice in S0, in sigma, and minus diff in T), so they
// check the Greek formulas independently; the payoff variance and discounted mean by quadrature
// of the payoff against the lognormal density, cross-checked against spec Q-033's closed form.
// Checked at relative 1e-12, absolute 1e-12 below 1e-6 (spec Q-033 Acceptance).
public class BlackScholesTests
{
    private static readonly double[] Spots = [10.0, 100.0, 300.0];
    private static readonly double[] Strikes = [10.0, 100.0, 300.0];
    private static readonly double[] Maturities = [0.0, 0.05, 1.0, 3.0];
    private static readonly double[] Rates = [-0.02, 0.03, 0.10];
    private static readonly double[] Volatilities = [0.0, 0.01, 0.2, 1.0];

    [Theory]
    [InlineData(OptionType.Call, 100.0, 100.0, 1.0, 0.03, 0.2, 9.413403383853016238760806)]
    [InlineData(OptionType.Call, 120.0, 100.0, 1.0, 0.03, 0.2, 24.54721098367661604976956)]
    [InlineData(OptionType.Call, 80.0, 100.0, 1.0, 0.03, 0.2, 1.561679446749169117964644)]
    [InlineData(OptionType.Call, 100.0, 100.0, 2.0, -0.02, 0.35, 17.96898178423843767366632)]
    [InlineData(OptionType.Call, 300.0, 10.0, 3.0, 0.1, 0.2, 292.5918177931828213393313)]
    [InlineData(OptionType.Call, 10.0, 300.0, 0.5, 0.0, 0.15, 1.156169578984291830566752e-226)]
    [InlineData(OptionType.Call, 50.0, 100.0, 0.25, 0.05, 1.0, 1.371793238163537612719021)]
    [InlineData(OptionType.Call, 150.0, 140.0, 0.01, 0.08, 0.05, 10.1119552119442777155757)]
    [InlineData(OptionType.Put, 100.0, 100.0, 1.0, 0.03, 0.2, 6.457956738703833932013641)]
    [InlineData(OptionType.Put, 120.0, 100.0, 1.0, 0.03, 0.2, 1.591764338527433743022399)]
    [InlineData(OptionType.Put, 80.0, 100.0, 1.0, 0.03, 0.2, 18.60623280159998681121748)]
    [InlineData(OptionType.Put, 100.0, 100.0, 2.0, -0.02, 0.35, 22.0500592034772603493708)]
    [InlineData(OptionType.Put, 300.0, 10.0, 3.0, 0.1, 0.2, 8.912670531125006461458204e-27)]
    [InlineData(OptionType.Put, 10.0, 300.0, 0.5, 0.0, 0.15, 290.0)]
    [InlineData(OptionType.Put, 50.0, 100.0, 0.25, 0.05, 1.0, 50.12957328755168041944612)]
    [InlineData(OptionType.Put, 150.0, 140.0, 0.01, 0.08, 0.05, 7.16478868001710019525477e-46)]
    public void Price_ReferenceValues_MatchMpmath(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility, double expected)
    {
        Close(BlackScholes.Price(type, spot, strike, maturity, rate, volatility), expected);
    }

    [Theory]
    [InlineData(OptionType.Call, 120.0, 100.0, 20.0)]
    [InlineData(OptionType.Call, 80.0, 100.0, 0.0)]
    [InlineData(OptionType.Call, 100.0, 100.0, 0.0)]
    [InlineData(OptionType.Put, 120.0, 100.0, 0.0)]
    [InlineData(OptionType.Put, 80.0, 100.0, 20.0)]
    [InlineData(OptionType.Put, 100.0, 100.0, 0.0)]
    public void Price_MaturityZero_IsPayoff(OptionType type, double spot, double strike, double payoff)
    {
        foreach (var rate in Rates)
        {
            foreach (var volatility in Volatilities)
            {
                BlackScholes.Price(type, spot, strike, 0.0, rate, volatility).ShouldBe(payoff);
            }
        }
    }

    [Theory]
    [InlineData(OptionType.Call, 120.0, 100.0, 1.0, 0.03)]
    [InlineData(OptionType.Call, 80.0, 100.0, 1.0, 0.03)]
    [InlineData(OptionType.Call, 100.0, 100.0, 2.0, -0.02)]
    [InlineData(OptionType.Call, 100.0, 100.0, 3.0, 0.1)]
    [InlineData(OptionType.Put, 120.0, 100.0, 1.0, 0.03)]
    [InlineData(OptionType.Put, 80.0, 100.0, 1.0, 0.03)]
    [InlineData(OptionType.Put, 100.0, 100.0, 2.0, -0.02)]
    [InlineData(OptionType.Put, 100.0, 100.0, 3.0, 0.1)]
    public void Price_VolatilityZero_IsDiscountedIntrinsic(
        OptionType type, double spot, double strike, double maturity, double rate)
    {
        var discountedStrike = strike * Math.Exp(-rate * maturity);
        var expected = type == OptionType.Call
            ? Math.Max(spot - discountedStrike, 0.0)
            : Math.Max(discountedStrike - spot, 0.0);

        BlackScholes.Price(type, spot, strike, maturity, rate, 0.0).ShouldBe(expected);
    }

    [Fact]
    public void Price_DiffusionUnderflowsToZero_IsDiscountedIntrinsic()
    {
        // sigma above 0, but sigma * sqrt(0.04) = 1e-324 rounds to 0: the limit, not the closed
        // form (whose d1 would be 0 / 0).
        BlackScholes.HasDiffusion(0.04, 5e-324).ShouldBeFalse();

        BlackScholes.Price(OptionType.Call, 100.0, 100.0, 0.04, 0.0, 5e-324).ShouldBe(0.0);
        BlackScholes.Price(OptionType.Put, 100.0, 100.0, 0.04, 0.0, 5e-324).ShouldBe(0.0);
        BlackScholes.Price(OptionType.Call, 110.0, 100.0, 0.04, 0.0, 5e-324).ShouldBe(10.0);
        BlackScholes.Price(OptionType.Put, 90.0, 100.0, 0.04, 0.0, 5e-324).ShouldBe(10.0);
    }

    [Fact]
    public void Price_PutCallParity_HoldsOverAGridOfTheRange()
    {
        foreach (var spot in Spots)
        {
            foreach (var strike in Strikes)
            {
                foreach (var maturity in Maturities)
                {
                    foreach (var rate in Rates)
                    {
                        foreach (var volatility in Volatilities)
                        {
                            var call = BlackScholes.Price(OptionType.Call, spot, strike, maturity, rate, volatility);
                            var put = BlackScholes.Price(OptionType.Put, spot, strike, maturity, rate, volatility);
                            var right = spot - strike * Math.Exp(-rate * maturity);

                            (call - put).ShouldBe(right, 1e-12 * Math.Max(spot, strike));
                        }
                    }
                }
            }
        }
    }

    [Theory]
    [InlineData(OptionType.Call, 100.0, 100.0, 1.0, 0.03, 0.2, 0.5987063256829237242408538, 0.01933340584014246034706129, 38.66681168028492069412258, -5.380398043561672754971995)]
    [InlineData(OptionType.Call, 120.0, 100.0, 1.0, 0.03, 0.2, 0.8773025906013396850452816, 0.00846632553615985323724939, 24.38301754414037732327824, -4.860174751068562116997751)]
    [InlineData(OptionType.Call, 100.0, 100.0, 2.0, -0.02, 0.35, 0.5661871780990082298324743, 0.007948671341833712950345922, 55.64069939283599065242146, -4.095566476359901475895255)]
    [InlineData(OptionType.Call, 50.0, 100.0, 0.25, 0.05, 1.0, 0.1332208328966880803961895, 0.008605945850912176252961433, 5.378716156820110158100896, -11.02189473397376363655631)]
    [InlineData(OptionType.Call, 150.0, 140.0, 0.01, 0.08, 0.05, 1.0, 2.519611616893385918086003e-43, 2.834563069005059157846753e-42, -11.19104358304445778275394)]
    [InlineData(OptionType.Put, 100.0, 100.0, 1.0, 0.03, 0.2, -0.4012936743170762757591462, 0.01933340584014246034706129, 38.66681168028492069412258, -2.46906144291614822417441)]
    [InlineData(OptionType.Put, 120.0, 100.0, 1.0, 0.03, 0.2, -0.1226974093986603149547184, 0.00846632553615985323724939, 24.38301754414037732327824, -1.948838150423037586200166)]
    [InlineData(OptionType.Put, 100.0, 100.0, 2.0, -0.02, 0.35, -0.4338128219009917701675257, 0.007948671341833712950345922, 55.64069939283599065242146, -6.177188024744677929409345)]
    [InlineData(OptionType.Put, 50.0, 100.0, 0.25, 0.05, 1.0, -0.8667791671033119196038105, 0.008605945850912176252961433, 5.378716156820110158100896, -6.084005731504356496219959)]
    [InlineData(OptionType.Put, 150.0, 140.0, 0.01, 0.08, 0.05, -1.34671515350419613785219e-44, 2.519611616893385918086003e-43, 2.834563069005059157846753e-42, -6.924744535782704221273059e-42)]
    public void Greeks_ReferenceValues_MatchMpmath(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility,
        double delta, double gamma, double vega, double theta)
    {
        Close(BlackScholes.Delta(type, spot, strike, maturity, rate, volatility), delta);
        Close(BlackScholes.Gamma(type, spot, strike, maturity, rate, volatility), gamma);
        Close(BlackScholes.Vega(type, spot, strike, maturity, rate, volatility), vega);
        Close(BlackScholes.Theta(type, spot, strike, maturity, rate, volatility), theta);
    }

    [Theory]
    [InlineData(0.0, 0.2)]
    [InlineData(1.0, 0.0)]
    [InlineData(0.0, 0.0)]
    [InlineData(0.04, 5e-324)]
    public void Greeks_MaturityOrVolatilityZero_Throw(double maturity, double volatility)
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Delta(type, 100.0, 100.0, maturity, 0.03, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Gamma(type, 100.0, 100.0, maturity, 0.03, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Vega(type, 100.0, 100.0, maturity, 0.03, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Theta(type, 100.0, 100.0, maturity, 0.03, volatility));
        }
    }

    [Fact]
    public void Delta_PutIsCallMinusOne()
    {
        foreach (var (spot, strike, maturity, rate, volatility) in DiffusionGrid())
        {
            var call = BlackScholes.Delta(OptionType.Call, spot, strike, maturity, rate, volatility);
            var put = BlackScholes.Delta(OptionType.Put, spot, strike, maturity, rate, volatility);

            put.ShouldBe(call - 1.0);
        }
    }

    [Fact]
    public void DiscountedExpectedPayoff_DriftEqualsRate_IsPrice()
    {
        foreach (var (spot, strike, maturity, rate, volatility) in FullGrid())
        {
            foreach (var type in new[] { OptionType.Call, OptionType.Put })
            {
                var price = BlackScholes.Price(type, spot, strike, maturity, rate, volatility);
                var expected = BlackScholes.DiscountedExpectedPayoff(type, spot, strike, maturity, rate, rate, volatility);

                BitConverter.DoubleToInt64Bits(expected).ShouldBe(BitConverter.DoubleToInt64Bits(price));
            }
        }
    }

    [Theory]
    [InlineData(OptionType.Call, 100.0, 100.0, 1.0, 0.03, 0.08, 0.2, 268.1814184136001305042964, 430.145526034890291794809, 12.72651199745201832536756)]
    [InlineData(OptionType.Call, 100.0, 100.0, 1.0, 0.03, 0.03, 0.2, 199.1169601633969365387116, 287.7291234305323531238491, 9.413403383853016238760806)]
    [InlineData(OptionType.Call, 80.0, 100.0, 2.0, -0.01, 0.15, 0.35, 2081.150752161156399754994, 2709.036588622982383130074, 25.05765025819112958941523)]
    [InlineData(OptionType.Call, 120.0, 100.0, 0.5, 0.05, -0.2, 0.6, 1334.463077639878156718126, 1800.493637110240042185894, 21.58774095338282229934588)]
    [InlineData(OptionType.Call, 300.0, 10.0, 3.0, 0.1, 0.3, 0.2, 38097.40090718835711245596, 328863.6522716310151895854, 539.2274579103355138019416)]
    [InlineData(OptionType.Call, 300.0, 100.0, 0.1, 0.02, 0.05, 0.01, 0.9054207595449109299284807, 40442.57854906279697137226, 201.1011514842798011283272)]
    [InlineData(OptionType.Put, 100.0, 100.0, 1.0, 0.03, 0.08, 0.2, 64.644673164654480981768, 86.21099784475328160948304, 4.643955714700432048868634)]
    [InlineData(OptionType.Put, 100.0, 100.0, 1.0, 0.03, 0.03, 0.2, 87.40807812670321235570286, 129.1132833656734711675593, 6.457956738703833932013641)]
    [InlineData(OptionType.Put, 80.0, 100.0, 2.0, -0.01, 0.15, 0.35, 441.144119337359141217611, 727.0098097909192310299829, 16.90756311399014384327945)]
    [InlineData(OptionType.Put, 120.0, 100.0, 0.5, 0.05, -0.2, 0.6, 306.5354738481261916918789, 481.2801803411671707863548, 13.21910384606464081825747)]
    [InlineData(OptionType.Put, 300.0, 10.0, 3.0, 0.1, 0.3, 0.2, 7.159559782842813205142371e-36, 7.159559782842813205142371e-36, 1.836962930538669468508684e-35)]
    [InlineData(OptionType.Put, 100.0, 150.0, 0.1, 0.02, 0.05, 0.01, 0.1006023066161012144364979, 2440.445718085822627655503, 49.39984934976225741203612)]
    public void DiscountedPayoffVariance_ReferenceValues_MatchMpmath(
        OptionType type, double spot, double strike, double maturity, double rate, double drift, double volatility,
        double variance, double discountedSecondMoment, double discountedMean)
    {
        // Deep in the money E2 - E^2 cancels, so the variance is also accepted within absolute
        // 1e-12 * e^(-2rT) E2 (spec Q-033 Acceptance).
        var actual = BlackScholes.DiscountedPayoffVariance(type, spot, strike, maturity, rate, drift, volatility);
        var tolerance = Math.Max(Tolerance(variance), 1e-12 * discountedSecondMoment);
        actual.ShouldBe(variance, tolerance);

        Close(BlackScholes.DiscountedExpectedPayoff(type, spot, strike, maturity, rate, drift, volatility), discountedMean);
    }

    [Theory]
    [InlineData(0.0, 0.2)]
    [InlineData(1.0, 0.0)]
    [InlineData(0.04, 5e-324)]
    public void DiscountedPayoffVariance_NoDiffusion_IsZero(double maturity, double volatility)
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            foreach (var strike in Strikes)
            {
                BlackScholes.DiscountedPayoffVariance(type, 100.0, strike, maturity, 0.03, 0.08, volatility).ShouldBe(0.0);
            }
        }
    }

    [Theory]
    [InlineData(0.0, 100.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(-1.0, 100.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(double.NaN, 100.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(double.PositiveInfinity, 100.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(100.0, 0.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(100.0, -1.0, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(100.0, double.NaN, 1.0, 0.03, 0.2, 0.08)]
    [InlineData(100.0, 100.0, -1e-9, 0.03, 0.2, 0.08)]
    [InlineData(100.0, 100.0, double.NaN, 0.03, 0.2, 0.08)]
    [InlineData(100.0, 100.0, double.PositiveInfinity, 0.03, 0.2, 0.08)]
    [InlineData(100.0, 100.0, 1.0, double.NaN, 0.2, 0.08)]
    [InlineData(100.0, 100.0, 1.0, double.NegativeInfinity, 0.2, 0.08)]
    [InlineData(100.0, 100.0, 1.0, 0.03, -1e-9, 0.08)]
    [InlineData(100.0, 100.0, 1.0, 0.03, double.NaN, 0.08)]
    [InlineData(100.0, 100.0, 1.0, 0.03, double.PositiveInfinity, 0.08)]
    public void InvalidArguments_Throw(
        double spot, double strike, double maturity, double rate, double volatility, double drift)
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Price(type, spot, strike, maturity, rate, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Delta(type, spot, strike, maturity, rate, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Gamma(type, spot, strike, maturity, rate, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Vega(type, spot, strike, maturity, rate, volatility));
            Should.Throw<ArgumentOutOfRangeException>(() => BlackScholes.Theta(type, spot, strike, maturity, rate, volatility));
            Should.Throw<ArgumentOutOfRangeException>(
                () => BlackScholes.DiscountedExpectedPayoff(type, spot, strike, maturity, rate, drift, volatility));
            Should.Throw<ArgumentOutOfRangeException>(
                () => BlackScholes.DiscountedPayoffVariance(type, spot, strike, maturity, rate, drift, volatility));
        }

        // A drift that is not finite and an undefined option type, with every other argument valid.
        Should.Throw<ArgumentOutOfRangeException>(
            () => BlackScholes.DiscountedExpectedPayoff(OptionType.Call, 100.0, 100.0, 1.0, 0.03, double.NaN, 0.2));
        Should.Throw<ArgumentOutOfRangeException>(
            () => BlackScholes.DiscountedPayoffVariance(OptionType.Put, 100.0, 100.0, 1.0, 0.03, double.PositiveInfinity, 0.2));
        Should.Throw<ArgumentOutOfRangeException>(
            () => BlackScholes.Price((OptionType)2, 100.0, 100.0, 1.0, 0.03, 0.2));
    }

    [Fact]
    public void PriceAndDelta_EqualPriceAndDeltaBitForBit()
    {
        foreach (var (spot, strike, maturity, rate, volatility) in DiffusionGrid())
        {
            foreach (var type in new[] { OptionType.Call, OptionType.Put })
            {
                var price = BlackScholes.PriceAndDelta(type, spot, strike, maturity, rate, volatility, out var delta);

                BitConverter.DoubleToInt64Bits(price)
                    .ShouldBe(BitConverter.DoubleToInt64Bits(BlackScholes.Price(type, spot, strike, maturity, rate, volatility)));
                BitConverter.DoubleToInt64Bits(delta)
                    .ShouldBe(BitConverter.DoubleToInt64Bits(BlackScholes.Delta(type, spot, strike, maturity, rate, volatility)));
            }
        }
    }

    [Fact]
    public void TryImpliedVolatility_RoundTripsPriceAcrossVolatilities()
    {
        foreach (var volatility in new[] { 0.01, 0.2, 1.0, 3.0 })
        {
            foreach (var strike in new[] { 80.0, 90.0, 100.0, 110.0, 120.0 })
            {
                foreach (var maturity in new[] { 0.1, 1.0, 2.0 })
                {
                    foreach (var type in new[] { OptionType.Call, OptionType.Put })
                    {
                        var price = BlackScholes.Price(type, 100.0, strike, maturity, 0.03, volatility);
                        var vega = BlackScholes.Vega(type, 100.0, strike, maturity, 0.03, volatility);
                        var found = BlackScholes.TryImpliedVolatility(type, price, 100.0, strike, maturity, 0.03, out var implied);

                        if (vega >= 1e-3)
                        {
                            // Where the price moves with the volatility, the inversion recovers it.
                            found.ShouldBeTrue();
                            implied.ShouldBe(volatility, 1e-9);
                        }
                        else if (found)
                        {
                            // A price flat in the volatility round-trips the price, not the volatility.
                            BlackScholes.Price(type, 100.0, strike, maturity, 0.03, implied).ShouldBe(price, 1e-10);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void TryImpliedVolatility_PutAndCall_AgreeByParity()
    {
        foreach (var (strike, maturity, rate, volatility) in new[]
                 {
                     (100.0, 1.0, 0.03, 0.2), (80.0, 0.5, 0.0, 0.35), (120.0, 2.0, -0.02, 0.6), (95.0, 0.1, 0.1, 1.5),
                 })
        {
            var call = BlackScholes.Price(OptionType.Call, 100.0, strike, maturity, rate, volatility);
            var put = call - 100.0 + strike * Math.Exp(-rate * maturity);

            BlackScholes.TryImpliedVolatility(OptionType.Call, call, 100.0, strike, maturity, rate, out var fromCall).ShouldBeTrue();
            BlackScholes.TryImpliedVolatility(OptionType.Put, put, 100.0, strike, maturity, rate, out var fromPut).ShouldBeTrue();

            fromPut.ShouldBe(fromCall, 1e-9);
            fromCall.ShouldBe(volatility, 1e-9);
        }
    }

    [Theory]
    [InlineData(OptionType.Call, double.NaN, 1.0, 0.0)]
    [InlineData(OptionType.Call, double.PositiveInfinity, 1.0, 0.0)]
    [InlineData(OptionType.Put, double.NegativeInfinity, 1.0, 0.0)]
    [InlineData(OptionType.Call, 5.0, 0.0, 0.0)]
    [InlineData(OptionType.Call, 0.0, 1.0, 0.0)]
    [InlineData(OptionType.Call, -1.0, 1.0, 0.0)]
    [InlineData(OptionType.Call, 100.0, 1.0, 0.0)]
    [InlineData(OptionType.Call, 101.0, 1.0, 0.0)]
    [InlineData(OptionType.Put, 0.0, 1.0, 0.0)]
    [InlineData(OptionType.Put, 100.0, 1.0, 0.0)]
    [InlineData(OptionType.Call, 0.001, 1.0, 0.0)]
    [InlineData(OptionType.Call, 99.5, 1.0, 0.0)]
    [InlineData(OptionType.Put, 99.5, 1.0, 0.0)]
    [InlineData(OptionType.Call, 2.0, 1.0, 0.03)]
    public void TryImpliedVolatility_PriceAtOrOutsideBounds_IsFalse(OptionType type, double price, double maturity, double rate)
    {
        // At the money, S0 = K = 100: rows 5-10 sit at or outside the no-arbitrage interval, rows
        // 11-13 inside it but outside [Price(1e-4), Price(5)], and the last one at r = 0.03 below
        // the call's lower bound 100 (1 - e^(-0.03)) = 2.955.
        BlackScholes.TryImpliedVolatility(type, price, 100.0, 100.0, maturity, rate, out var volatility).ShouldBeFalse();
        volatility.ShouldBe(0.0);
    }

    [Theory]
    [InlineData(0.0, 100.0, 1.0, 0.03)]
    [InlineData(-1.0, 100.0, 1.0, 0.03)]
    [InlineData(double.NaN, 100.0, 1.0, 0.03)]
    [InlineData(double.PositiveInfinity, 100.0, 1.0, 0.03)]
    [InlineData(100.0, 0.0, 1.0, 0.03)]
    [InlineData(100.0, -1.0, 1.0, 0.03)]
    [InlineData(100.0, double.NaN, 1.0, 0.03)]
    [InlineData(100.0, double.PositiveInfinity, 1.0, 0.03)]
    [InlineData(100.0, 100.0, -1e-9, 0.03)]
    [InlineData(100.0, 100.0, double.NaN, 0.03)]
    [InlineData(100.0, 100.0, double.PositiveInfinity, 0.03)]
    [InlineData(100.0, 100.0, 1.0, double.NaN)]
    [InlineData(100.0, 100.0, 1.0, double.NegativeInfinity)]
    public void TryImpliedVolatility_InvalidArguments_Throw(double spot, double strike, double maturity, double rate)
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            Should.Throw<ArgumentOutOfRangeException>(
                () => BlackScholes.TryImpliedVolatility(type, 10.0, spot, strike, maturity, rate, out _));
        }

        Should.Throw<ArgumentOutOfRangeException>(
            () => BlackScholes.TryImpliedVolatility((OptionType)2, 10.0, 100.0, 100.0, 1.0, 0.03, out _));
    }

    [Fact]
    public void TryImpliedVolatility_StopsWithinToleranceOrIterationCap()
    {
        // A restarted bisection halves [1e-4, 5] below 1e-12 in 43 steps, inside the 100-step bound.
        Math.Ceiling(Math.Log2((BlackScholes.ImpliedVolatilityMax - BlackScholes.ImpliedVolatilityMin)
            / BlackScholes.ImpliedVolatilityTolerance)).ShouldBeLessThan(BlackScholes.ImpliedVolatilityMaxIterations);

        foreach (var volatility in new[] { 0.05, 0.3, 0.7, 2.5 })
        {
            foreach (var strike in new[] { 90.0, 100.0, 110.0 })
            {
                var price = BlackScholes.Price(OptionType.Call, 100.0, strike, 1.0, 0.0, volatility);

                BlackScholes.TryImpliedVolatility(OptionType.Call, price, 100.0, strike, 1.0, 0.0, out var implied).ShouldBeTrue();

                // Vega >= 1 on every cell: the Newton search stops within the tolerance of the root.
                Math.Abs(implied - volatility).ShouldBeLessThan(BlackScholes.ImpliedVolatilityTolerance);
            }
        }
    }

    [Fact]
    public void TryImpliedVolatility_MatchesBisectionReference_WithinTolerance()
    {
        // Calls at S0 = 100, r = 0.03, sigma = 0.25; the last row is a flat wing (vega below 1e-3).
        foreach (var (strike, maturity) in new[] { (70.0, 1.0), (90.0, 0.5), (100.0, 1.0), (115.0, 2.0), (150.0, 1.5), (80.0, 0.04) })
        {
            var price = BlackScholes.Price(OptionType.Call, 100.0, strike, maturity, 0.03, 0.25);
            var vega = BlackScholes.Vega(OptionType.Call, 100.0, strike, maturity, 0.03, 0.25);

            BlackScholes.TryImpliedVolatility(OptionType.Call, price, 100.0, strike, maturity, 0.03, out var implied).ShouldBeTrue();
            var reference = BisectionReference(OptionType.Call, price, 100.0, strike, maturity, 0.03);

            if (strike == 80.0)
            {
                vega.ShouldBeLessThan(1e-3);
                BitConverter.DoubleToInt64Bits(implied).ShouldBe(BitConverter.DoubleToInt64Bits(reference));
            }
            else
            {
                Math.Abs(implied - reference).ShouldBeLessThan(1e-9 * reference);
            }
        }
    }

    [Theory]
    [InlineData(OptionType.Call, 84.0, 0.04, 0.2)]
    [InlineData(OptionType.Call, 82.0, 0.04, 0.15)]
    [InlineData(OptionType.Put, 120.0, 0.04, 0.2)]
    public void TryImpliedVolatility_FlatPriceInVolatility_MatchesBisectionBitForBit(
        OptionType type, double strike, double maturity, double volatility)
    {
        // Deep in the money at a short maturity the price hardly moves with the volatility.
        BlackScholes.Vega(type, 100.0, strike, maturity, 0.0, volatility).ShouldBeLessThan(1e-3);
        var price = BlackScholes.Price(type, 100.0, strike, maturity, 0.0, volatility);

        BlackScholes.TryImpliedVolatility(type, price, 100.0, strike, maturity, 0.0, out var implied, out var iterations).ShouldBeTrue();

        BitConverter.DoubleToInt64Bits(implied)
            .ShouldBe(BitConverter.DoubleToInt64Bits(BisectionReference(type, price, 100.0, strike, maturity, 0.0)));
        // The restart's 43 halvings are counted.
        iterations.ShouldBeGreaterThanOrEqualTo(43);
    }

    [Theory]
    [InlineData(OptionType.Call, 160.0, 0.06, 0.6)]
    [InlineData(OptionType.Call, 40.0, 0.02, 1.2)]
    [InlineData(OptionType.Put, 55.0, 0.04, 0.9)]
    [InlineData(OptionType.Put, 220.0, 0.1, 0.5)]
    public void TryImpliedVolatility_DeepWingShortMaturity_ConvergesInsideBracketWithinCap(
        OptionType type, double strike, double maturity, double volatility)
    {
        var price = BlackScholes.Price(type, 100.0, strike, maturity, 0.0, volatility);

        BlackScholes.TryImpliedVolatility(type, price, 100.0, strike, maturity, 0.0, out var implied, out var iterations).ShouldBeTrue();

        implied.ShouldBeInRange(BlackScholes.ImpliedVolatilityMin, BlackScholes.ImpliedVolatilityMax);
        BlackScholes.Price(type, 100.0, strike, maturity, 0.0, implied).ShouldBe(price, 1e-10);
        iterations.ShouldBeLessThan(BlackScholes.ImpliedVolatilityMaxIterations);
    }

    [Fact]
    public void TryImpliedVolatility_SameArguments_ReturnSameBits()
    {
        foreach (var (type, strike, maturity, volatility) in new[]
                 {
                     (OptionType.Call, 100.0, 1.0, 0.2), (OptionType.Put, 70.0, 0.3, 0.45), (OptionType.Call, 84.0, 0.04, 0.2),
                 })
        {
            var price = BlackScholes.Price(type, 100.0, strike, maturity, 0.01, volatility);

            BlackScholes.TryImpliedVolatility(type, price, 100.0, strike, maturity, 0.01, out var first, out var firstIterations);
            BlackScholes.TryImpliedVolatility(type, price, 100.0, strike, maturity, 0.01, out var second, out var secondIterations);

            BitConverter.DoubleToInt64Bits(second).ShouldBe(BitConverter.DoubleToInt64Bits(first));
            secondIterations.ShouldBe(firstIterations);
        }
    }

    [Theory]
    [InlineData(0.2)]
    [InlineData(0.35)]
    public void TryImpliedVolatility_LabElevenQuoteGrid_MeanIterationsBelowTwenty(double volatility)
    {
        // The quote strike nearest S0 = 100 stands for the money in each row.
        var atTheMoney = Enumerable.Range(0, Lab11Grid.QuoteStrikeCount).MinBy(q => Math.Abs(Lab11Grid.QuoteStrike(q) - 100.0));
        var total = 0;
        var count = 0;
        for (var m = 0; m < Lab11Grid.QuoteMaturityCount; m++)
        {
            for (var q = 0; q < Lab11Grid.QuoteStrikeCount; q++)
            {
                var maturity = Lab11Grid.QuoteMaturity(m);
                var strike = Lab11Grid.QuoteStrike(q);
                var price = BlackScholes.Price(OptionType.Call, 100.0, strike, maturity, 0.0, volatility);
                if (!BlackScholes.TryImpliedVolatility(OptionType.Call, price, 100.0, strike, maturity, 0.0, out _, out var iterations))
                {
                    continue;
                }

                iterations.ShouldBeLessThan(BlackScholes.ImpliedVolatilityMaxIterations);
                if (q == atTheMoney)
                {
                    iterations.ShouldBeInRange(1, 42);
                }

                total += iterations;
                count++;
            }
        }

        count.ShouldBeGreaterThan(0);
        ((double)total / count).ShouldBeLessThanOrEqualTo(20.0);
    }

    [Fact]
    public void PriceAndVega_MatchPriceAndVega_BitForBit()
    {
        foreach (var (spot, strike, maturity, rate, volatility) in DiffusionGrid())
        {
            foreach (var type in new[] { OptionType.Call, OptionType.Put })
            {
                var price = BlackScholes.PriceAndVega(type, spot, strike, maturity, rate, volatility, out var vega);

                BitConverter.DoubleToInt64Bits(price)
                    .ShouldBe(BitConverter.DoubleToInt64Bits(BlackScholes.Price(type, spot, strike, maturity, rate, volatility)));
                BitConverter.DoubleToInt64Bits(vega)
                    .ShouldBe(BitConverter.DoubleToInt64Bits(BlackScholes.Vega(type, spot, strike, maturity, rate, volatility)));
            }
        }
    }

    // Q-037's search, a copy of its loop: bisection of [ImpliedVolatilityMin, ImpliedVolatilityMax]
    // until the bracket is narrower than the tolerance, returning its midpoint.
    private static double BisectionReference(OptionType type, double price, double spot, double strike, double maturity, double rate)
    {
        var low = BlackScholes.ImpliedVolatilityMin;
        var high = BlackScholes.ImpliedVolatilityMax;
        for (var iteration = 0;
             iteration < BlackScholes.ImpliedVolatilityMaxIterations && !(high - low < BlackScholes.ImpliedVolatilityTolerance);
             iteration++)
        {
            var middle = 0.5 * (low + high);
            if (BlackScholes.Price(type, spot, strike, maturity, rate, middle) < price)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return 0.5 * (low + high);
    }

    private static IEnumerable<(double Spot, double Strike, double Maturity, double Rate, double Volatility)> FullGrid()
    {
        foreach (var spot in Spots)
        {
            foreach (var strike in Strikes)
            {
                foreach (var maturity in Maturities)
                {
                    foreach (var rate in Rates)
                    {
                        foreach (var volatility in Volatilities)
                        {
                            yield return (spot, strike, maturity, rate, volatility);
                        }
                    }
                }
            }
        }
    }

    private static IEnumerable<(double Spot, double Strike, double Maturity, double Rate, double Volatility)> DiffusionGrid()
        => FullGrid().Where(p => BlackScholes.HasDiffusion(p.Maturity, p.Volatility));

    private static double Tolerance(double expected) => Math.Abs(expected) >= 1e-6 ? 1e-12 * Math.Abs(expected) : 1e-12;

    private static void Close(double actual, double expected) => actual.ShouldBe(expected, Tolerance(expected));
}
