using System.Numerics;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// LAB15's characteristic function, quadrature table and pricer (spec Q-067 Domains 1, 2, 4 and 5,
// Acceptance).
// Reference values: mpmath 1.4.1 at mp.dps 60, on the exact doubles of the arguments. phi printed
// to 30 significant digits, from the original little-trap form (Albrecher, Mayer, Schoutens and
// Tistaert 2007: g = (b - d) / (b + d), C = (kappa theta / xi^2) ((b - d) T - 2 log((1 - g e) / (1 - g))),
// D = ((b - d) / xi^2) (1 - e) / (1 - g e)), not the cancellation-free rewrite the engine uses, so it
// checks the rewrite independently; Log1p against mpmath's log(1 + q). A reference below 1e-300 is
// written 0.0 with mpmath's value in a comment (it underflows a double).
// Prices printed to 25 significant digits, by P1/P2 over that little-trap function (not Lewis's
// integral the engine uses): C = S0 P1 - K e^(-rT) P2, P_j = 1/2 + (1/pi) int_0^inf
// Re[e^(i u ln(F/K)) f_j(u) / (i u)] du, f_1 = phi(u - i), f_2 = phi(u), by tanh-sinh on panels
// doubling from 1/2 to a width w, then w wide, until (S0 |phi(u - i)| + K e^(-rT) |phi(u)|) / u
// < 1e-40 S0; each price at two widths (5 and 3; 120 and 70 at the capped corner) that agree to 30
// digits. Anchored on Fang and Oosterlee 2008's Heston test (S0 = K = 100, T 1, r 0, kappa 1.5768,
// xi 0.5751, theta 0.0398, v0 0.0175, rho -0.5711): their 10-digit reference 5.785155450 against
// the script's 5.785155434376189321610978, 1.6e-8 apart. Measured: the reference points within
// 1.0e-15 S0 (worst relative 4.3e-11, theta 0.0025 at K/S0 1.4) and the singular corner within
// 1e-15 S0; at the capped corner (S0 100) the absolute errors 3.0e-11, 2.9e-13 and 2.6e-13 against
// E 1.9e-7, 1.8e-10 and 2.1e-10 at K/S0 0.7, 1 and 1.4.
public class Lab15HestonTests
{
    // The capped corner at S0 100, r 0.03, v0 = theta 0.0025, kappa 0.1, xi 1.5, rho -0.95, T 3.
    internal const double CappedReference70 = 36.09389313844994995218210;
    internal const double CappedReference100 = 8.754841369000396031642246;
    internal const double CappedReference140 = 0.0001766046629273139187982067;

    // The singular corner at S0 100, r 0.03, v0 = theta 0.04, kappa 0.1, xi 1.5, rho 0.95, T 1.
    private const double SingularReference50 = 51.47908289454692262459051;
    private const double SingularReference30 = 70.88664997714041812091315;
    private const double SingularReference20 = 80.59108979850114738194534;
    private const double SingularReference10 = 90.29554466564016910860234;

    private static readonly double[] Variances = [0.0025, 0.25];
    private static readonly double[] MeanReversions = [0.1, 10.0];
    private static readonly double[] VolOfVols = [0.01, 1.5];
    private static readonly double[] Correlations = [-0.95, 0.95];
    private static readonly double[] Maturities = [0.0025, 0.1, 3.0];

    [Fact]
    public void CharacteristicFunction_AtZero_IsOne()
    {
        foreach (var (m, maturity) in Corners())
        {
            var phi = Lab15Heston.CharacteristicFunction(Complex.Zero, m, maturity);

            phi.Real.ShouldBe(1.0, 1e-15);
            phi.Imaginary.ShouldBe(0.0, 1e-15);
        }
    }

    [Fact]
    public void CharacteristicFunction_AtMinusI_IsOneWhereKappaAboveRhoXi()
    {
        var checkedCorners = 0;
        foreach (var (m, maturity) in Corners())
        {
            if (m.MeanReversion - m.Correlation * m.VolOfVol <= 0)
            {
                continue;
            }

            var phi = Lab15Heston.CharacteristicFunction(-Complex.ImaginaryOne, m, maturity);

            phi.Real.ShouldBe(1.0, 1e-13);
            phi.Imaginary.ShouldBe(0.0, 1e-13);
            checkedCorners++;
        }

        checkedCorners.ShouldBeGreaterThan(0);
    }

    [Theory]
    [InlineData(-0.95, 0.25, 0.986107480952802892521041283283, 0.00154045188262700546869644898539)]
    [InlineData(-0.95, 1.0, 0.954412952236869170287657895359, 0.0183464723887052114612489094487)]
    [InlineData(-0.95, 2.5, 0.855847598108424468804232511625, 0.106704751667079166137848133020)]
    [InlineData(-0.95, 5.0, 0.671926753829456721183874970930, 0.285944179910193395100069257809)]
    [InlineData(-0.95, 7.5, 0.464851401409637160613468216367, 0.421046463225157916850514560543)]
    [InlineData(-0.95, 10.0, 0.247366868797352176449467981833, 0.483808679019732052992099915468)]
    [InlineData(-0.95, 15.0, -0.122155237577723752668305492056, 0.394519165189841106627131209545)]
    [InlineData(-0.95, 20.0, -0.283093462103014785965629306854, 0.140028050971311413044663652303)]
    [InlineData(-0.95, 30.0, -0.0629086419149048676620163252858, -0.173613832412166294565024019741)]
    [InlineData(-0.95, 40.0, 0.105075410999417804415286209529, -0.0207306305391096673798964672509)]
    [InlineData(0.95, 0.25, 0.976008140545959561318521811905, -0.00433497145223202333866887797218)]
    [InlineData(0.95, 1.0, 0.935400953235688814404123025838, -0.0395258825177028036677576908902)]
    [InlineData(0.95, 2.5, 0.830450567677822403792869190831, -0.167293041918703950140972883469)]
    [InlineData(0.95, 5.0, 0.624091282021040731470345725455, -0.377136608593438936384661599386)]
    [InlineData(0.95, 7.5, 0.380061867927054796240288800013, -0.508030798285765702815238550348)]
    [InlineData(0.95, 10.0, 0.130422435335386149726352276758, -0.538357597772448641569759428563)]
    [InlineData(0.95, 15.0, -0.239341684174350562862559672447, -0.348197640164625803914072341190)]
    [InlineData(0.95, 20.0, -0.319365403674511129130774729115, -0.0345679607273879694843655862462)]
    [InlineData(0.95, 30.0, 0.0126413995531307410801348869810, 0.183319720663391300944583356338)]
    [InlineData(0.95, 40.0, 0.100679364325206902955273139076, -0.0267147636429577459560520625221)]
    public void CharacteristicFunction_LongMaturityHighVolOfVol_IsContinuousInU(
        double correlation, double u, double expectedReal, double expectedImaginary)
    {
        // T 3, xi 1.5 at the other defaults: 2 kappa theta / xi^2 = 0.071, so a wrong branch of the
        // logarithm would jump phi by 0.44 |phi|. The values match mpmath's continuous form, and phi
        // moves at most 1.2e-4 per step of 1e-3 in u on [0, 50] (measured), so no step exceeds 1e-3.
        var m = Model(0.04, 0.04, 2.0, 1.5, correlation);

        var phi = Lab15Heston.CharacteristicFunction(new Complex(u, -0.5), m, 3.0);

        phi.Real.ShouldBe(expectedReal, 1e-14);
        phi.Imaginary.ShouldBe(expectedImaginary, 1e-14);

        var previous = Lab15Heston.CharacteristicFunction(new Complex(0, -0.5), m, 3.0);
        for (var k = 1; k <= 50_000; k++)
        {
            var current = Lab15Heston.CharacteristicFunction(new Complex(k * 1e-3, -0.5), m, 3.0);
            Complex.Abs(current - previous).ShouldBeLessThan(1e-3);
            previous = current;
        }
    }

    [Theory]
    [InlineData(0.25, -0.95, 0.0, 0.910549543942835032337203514366, 0.0)]
    [InlineData(0.25, -0.95, 1.0, 0.625918928470823637360935050746, 0.000269191118330595101139767634862)]
    [InlineData(0.25, -0.95, 10.0, 4.53045373487354478858424299820e-17, 1.62743433950609268264154739542e-17)]
    [InlineData(0.25, -0.95, 100.0, 0.0 /* 1.97e-1611 */, 0.0 /* -9.7984e-1612 */)]
    [InlineData(0.25, -0.95, 1000.0, 0.0 /* -2.4582e-94293 */, 0.0 /* 3.847e-94294 */)]
    [InlineData(0.25, 0.95, 0.0, 0.910471154690052396673392070222, 0.0)]
    [InlineData(0.25, 0.95, 1.0, 0.625649548566724019375771073945, -0.000269569331394171806143288823618)]
    [InlineData(0.25, 0.95, 10.0, 4.37576783893380329307126287598e-17, -1.57499655859133137359296798617e-17)]
    [InlineData(0.25, 0.95, 100.0, 0.0 /* 7.7406e-1613 */, 0.0 /* -1.1789e-1613 */)]
    [InlineData(0.25, 0.95, 1000.0, 0.0 /* 2.0347e-94324 */, 0.0 /* 5.0707e-94324 */)]
    [InlineData(0.0025, -0.95, 0.0, 0.913369576892847031845759705649, 0.0)]
    [InlineData(0.0025, -0.95, 1.0, 0.635671708678128707712706690322, 0.000264053019331605669270633188106)]
    [InlineData(0.0025, -0.95, 10.0, 1.57184460906062823697805984704e-16, 5.43834317482063842672760071975e-17)]
    [InlineData(0.0025, -0.95, 100.0, 0.0 /* 2.4358e-1558 */, 0.0 /* 1.4904e-1558 */)]
    [InlineData(0.0025, -0.95, 1000.0, 0.0 /* -3.2136e-91253 */, 0.0 /* -5.6948e-91253 */)]
    [InlineData(0.0025, 0.95, 0.0, 0.913293629086510479507800573752, 0.0)]
    [InlineData(0.0025, 0.95, 1.0, 0.635407468846075083623429271641, -0.000264427286859942182315207799355)]
    [InlineData(0.0025, 0.95, 10.0, 1.51999045187542910154227558782e-16, -5.26933243611978247752461224267e-17)]
    [InlineData(0.0025, 0.95, 100.0, 0.0 /* 4.7524e-1560 */, 0.0 /* -1.0346e-1559 */)]
    [InlineData(0.0025, 0.95, 1000.0, 0.0 /* 5.0536e-91283 */, 0.0 /* -1.2315e-91282 */)]
    public void CharacteristicFunction_SmallXiLargeKappaTheta_MatchesMpmathWithinOneEMinusFourteen(
        double initialVariance, double correlation, double u, double expectedReal, double expectedImaginary)
    {
        // T 3, kappa 10, xi 0.01, theta 0.25: the corner where the cancelling form b - d loses 1e-10.
        var m = Model(initialVariance, 0.25, 10.0, 0.01, correlation);

        var phi = Lab15Heston.CharacteristicFunction(new Complex(u, -0.5), m, 3.0);

        phi.Real.ShouldBe(expectedReal, 1e-14);
        phi.Imaginary.ShouldBe(expectedImaginary, 1e-14);
    }

    [Fact]
    public void QuadratureTable_IsGaussLegendre16()
    {
        Lab15Quadrature.Nodes.Length.ShouldBe(Lab15Quadrature.PanelNodeCount);
        Lab15Quadrature.Weights.Length.ShouldBe(Lab15Quadrature.PanelNodeCount);
        Lab15Quadrature.Weights.Sum().ShouldBe(1.0, 1e-15);
        for (var j = 0; j < Lab15Quadrature.PanelNodeCount; j++)
        {
            Lab15Quadrature.Nodes[j].ShouldBeInRange(0.0, 1.0);
            Lab15Quadrature.Weights[j].ShouldBeGreaterThan(0.0);
            (Lab15Quadrature.Nodes[j] + Lab15Quadrature.Nodes[^(j + 1)]).ShouldBe(1.0, 1e-15);
            Lab15Quadrature.Weights[j].ShouldBe(Lab15Quadrature.Weights[^(j + 1)]);
        }

        // Exact for every polynomial of degree up to 2n - 1 = 31: the integral of y^k on (0, 1) is 1 / (k + 1).
        for (var k = 0; k <= 31; k++)
        {
            var sum = 0.0;
            for (var j = 0; j < Lab15Quadrature.PanelNodeCount; j++)
            {
                sum += Lab15Quadrature.Weights[j] * Math.Pow(Lab15Quadrature.Nodes[j], k);
            }

            sum.ShouldBe(1.0 / (k + 1), 1e-15);
        }
    }

    [Theory]
    [InlineData(1e-9, 3e-9, 1.00000000400000005361492466198e-9, 2.99999999699999997404962109219e-9)]
    [InlineData(-2.5e-7, 1e-7, -2.50000026250002697020422976488e-7, 1.00000025000005912142788086928e-7)]
    [InlineData(0.001, -0.002, 0.00100149633509151385842083515078, -0.00199799933932572608122226180991)]
    [InlineData(1e-16, 1e-8, 1.49999999999999982502034755416e-16, 9.99999999999999887589227496795e-9)]
    [InlineData(-0.25, 0.125, -0.273982585357723706067648528859, 0.165148677414626838279128289644)]
    public void Log1p_SmallComplexArgument_MatchesReferenceWithinOneEMinusFifteenRelative(
        double x, double y, double expectedReal, double expectedImaginary)
    {
        var actual = Lab15Heston.Log1p(new Complex(x, y));

        actual.Real.ShouldBe(expectedReal, 1e-15 * Math.Abs(expectedReal));
        actual.Imaginary.ShouldBe(expectedImaginary, 1e-15 * Math.Abs(expectedImaginary));
    }

    [Theory]
    [InlineData(3.0, 4.0)]
    [InlineData(-0.5, -2.0)]
    [InlineData(1e6, -1e5)]
    [InlineData(-3.0, 1e-3)]
    public void Log1p_LargeArgument_EqualsComplexLog(double x, double y)
    {
        var expected = Complex.Log(1 + new Complex(x, y));

        var actual = Lab15Heston.Log1p(new Complex(x, y));

        actual.Real.ShouldBe(expected.Real, 1e-15 * Math.Abs(expected.Real));
        actual.Imaginary.ShouldBe(expected.Imaginary, 1e-15 * Math.Abs(expected.Imaginary));
    }

    [Theory]
    [InlineData(1e-17)]
    [InlineData(-1e-17)]
    [InlineData(1e-300)]
    [InlineData(0.0)]
    public void Log1p_RealTiny_ReturnsArgument(double t)
    {
        Lab15Heston.Log1p(t).ShouldBe(t);

        var complex = Lab15Heston.Log1p(new Complex(t / 2, 0));
        complex.Real.ShouldBe(t / 2);
        complex.Imaginary.ShouldBe(0.0);
    }

    [Fact]
    public void CharacteristicFunction_SingularCorner_NodeValuesAreFinite()
    {
        // kappa - rho xi <= 0 (kappa 0.1, xi 1.5, rho 0.95): g is singular at u = -i only, and no
        // node is there (the nodes are u_j - i/2).
        var checkedCorners = 0;
        foreach (var (m, maturity) in Corners())
        {
            if (m.MeanReversion - m.Correlation * m.VolOfVol > 0)
            {
                continue;
            }

            foreach (var nodes in new[] { Lab15Nodes.ForGrid(m, maturity), Lab15Nodes.ForStrike(m, m.Spot, maturity) })
            {
                foreach (var value in nodes.Values)
                {
                    double.IsFinite(value.Real).ShouldBeTrue();
                    double.IsFinite(value.Imaginary).ShouldBeTrue();
                }

                double.IsFinite(nodes.TruncationBound).ShouldBeTrue();
            }

            checkedCorners++;
        }

        checkedCorners.ShouldBe(12);
    }

    [Theory]
    [InlineData(50.0, SingularReference50)]
    [InlineData(30.0, SingularReference30)]
    [InlineData(20.0, SingularReference20)]
    [InlineData(10.0, SingularReference10)]
    public void CallPrice_SingularCornerStrikeToZero_TendsToSpot(double strike, double reference)
    {
        // kappa - rho xi = -1.325: phi(-i) is not evaluated, so the martingale is checked by the
        // price. The put K e^(-rT) - J tends to 0 with K, so the call tends to S0 - K e^(-rT) and S0.
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 0.1, 1.5, 0.95);

        var (price, truncationBound) = Lab15Heston.CallPrice(m, strike, 1.0);
        var put = price - (100.0 - strike * Math.Exp(-0.03));

        truncationBound.ShouldBe(0.0);
        price.ShouldBe(reference, 1e-12 * 100.0);
        put.ShouldBeInRange(-1e-12 * 100.0, 1e-3 * strike);
        (100.0 - price).ShouldBeLessThanOrEqualTo(strike);
    }

    [Theory]
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 70.0, 32.55214505808217830805018)] // defaults
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 100.0, 9.242521073959058943139337)] // defaults
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 140.0, 0.1479906813189541125759939)] // defaults
    [InlineData(0.04, 0.04, 2.0, 0.5, -0.7, 1.0, 0.03, 70.0, 32.73682609505709948461141)] // equity-skew
    [InlineData(0.04, 0.04, 2.0, 0.5, -0.7, 1.0, 0.03, 100.0, 8.92941045360214708111402)] // equity-skew
    [InlineData(0.04, 0.04, 2.0, 0.5, -0.7, 1.0, 0.03, 140.0, 0.0768623014476887742772973)] // equity-skew
    [InlineData(0.04, 0.04, 2.0, 0.8, 0.0, 1.0, 0.03, 70.0, 32.47795700146203839329265)] // symmetric-smile
    [InlineData(0.04, 0.04, 2.0, 0.8, 0.0, 1.0, 0.03, 100.0, 8.469842861116961572045906)] // symmetric-smile
    [InlineData(0.04, 0.04, 2.0, 0.8, 0.0, 1.0, 0.03, 140.0, 0.9537965509287602985925309)] // symmetric-smile
    [InlineData(0.04, 0.04, 2.0, 0.01, 0.0, 1.0, 0.03, 70.0, 32.23525746036043286131368)] // near-black-scholes
    [InlineData(0.04, 0.04, 2.0, 0.01, 0.0, 1.0, 0.03, 100.0, 9.413176236263013420924669)] // near-black-scholes
    [InlineData(0.04, 0.04, 2.0, 0.01, 0.0, 1.0, 0.03, 140.0, 0.6321656764896651399511539)] // near-black-scholes
    [InlineData(0.02, 0.06, 1.5, 0.4, -0.5, 1.0, 0.03, 70.0, 32.55726525124835264385937)] // rising-term
    [InlineData(0.02, 0.06, 1.5, 0.4, -0.5, 1.0, 0.03, 100.0, 9.016211220844538367270613)] // rising-term
    [InlineData(0.02, 0.06, 1.5, 0.4, -0.5, 1.0, 0.03, 140.0, 0.2544457322206069235649573)] // rising-term
    [InlineData(0.04, 0.04, 2.0, 1.5, -0.7, 1.0, 0.03, 70.0, 33.00610545726016522104572)] // xi 1.5
    [InlineData(0.04, 0.04, 2.0, 1.5, -0.7, 1.0, 0.03, 100.0, 7.26020964183232997106573)] // xi 1.5
    [InlineData(0.04, 0.04, 2.0, 1.5, -0.7, 1.0, 0.03, 140.0, 0.0841117882078257870909033)] // xi 1.5
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.95, 1.0, 0.03, 70.0, 32.64287346044455338049721)] // rho -0.95
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.95, 1.0, 0.03, 100.0, 9.231351121561445337637009)] // rho -0.95
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.95, 1.0, 0.03, 140.0, 0.0139494118960123939991763)] // rho -0.95
    [InlineData(0.04, 0.04, 2.0, 0.3, 0.95, 1.0, 0.03, 70.0, 32.06887973952557602372373)] // rho 0.95
    [InlineData(0.04, 0.04, 2.0, 0.3, 0.95, 1.0, 0.03, 100.0, 9.05922846951073901843079)] // rho 0.95
    [InlineData(0.04, 0.04, 2.0, 0.3, 0.95, 1.0, 0.03, 140.0, 1.55318607246166802615461)] // rho 0.95
    [InlineData(0.04, 0.04, 0.1, 0.3, -0.7, 1.0, 0.03, 70.0, 32.76854259192451871591854)] // kappa 0.1
    [InlineData(0.04, 0.04, 0.1, 0.3, -0.7, 1.0, 0.03, 100.0, 8.907851704916517762545305)] // kappa 0.1
    [InlineData(0.04, 0.04, 0.1, 0.3, -0.7, 1.0, 0.03, 140.0, 0.0982523149674791036644793)] // kappa 0.1
    [InlineData(0.04, 0.04, 10.0, 0.3, -0.7, 1.0, 0.03, 70.0, 32.33091715988299863314967)] // kappa 10
    [InlineData(0.04, 0.04, 10.0, 0.3, -0.7, 1.0, 0.03, 100.0, 9.405293814490820535992371)] // kappa 10
    [InlineData(0.04, 0.04, 10.0, 0.3, -0.7, 1.0, 0.03, 140.0, 0.427381583286131067253899)] // kappa 10
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 0.1, 0.03, 70.0, 30.2097082449301684897195)] // T 0.1
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 0.1, 0.03, 100.0, 2.65616374184806146117124)] // T 0.1
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 3.0, 0.03, 70.0, 37.86765729471219907974189)] // T 3
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 3.0, 0.03, 100.0, 17.75181901379831688709257)] // T 3
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 3.0, 0.03, 140.0, 3.982922260068007417692283)] // T 3
    [InlineData(0.0025, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 70.0, 32.25318819321124052991484)] // v0 0.0025
    [InlineData(0.0025, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 100.0, 7.540634953375474540842093)] // v0 0.0025
    [InlineData(0.0025, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 140.0, 0.0135535496090720447443627)] // v0 0.0025
    [InlineData(0.25, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 70.0, 34.69920761869013012969049)] // v0 0.25
    [InlineData(0.25, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 100.0, 15.38293534100611968041225)] // v0 0.25
    [InlineData(0.25, 0.04, 2.0, 0.3, -0.7, 1.0, 0.03, 140.0, 3.408820375466217115203785)] // v0 0.25
    [InlineData(0.04, 0.0025, 2.0, 0.3, -0.7, 1.0, 0.03, 70.0, 32.24979501850860458240796)] // theta 0.0025
    [InlineData(0.04, 0.0025, 2.0, 0.3, -0.7, 1.0, 0.03, 100.0, 6.770637463616144086092729)] // theta 0.0025
    [InlineData(0.04, 0.0025, 2.0, 0.3, -0.7, 1.0, 0.03, 140.0, 0.0023348034172984489871805)] // theta 0.0025
    [InlineData(0.04, 0.25, 2.0, 0.3, -0.7, 1.0, 0.03, 70.0, 35.29542133700880872599058)] // theta 0.25
    [InlineData(0.04, 0.25, 2.0, 0.3, -0.7, 1.0, 0.03, 100.0, 16.88270719242046223000955)] // theta 0.25
    [InlineData(0.04, 0.25, 2.0, 0.3, -0.7, 1.0, 0.03, 140.0, 4.927905972511140906936047)] // theta 0.25
    [InlineData(0.0175, 0.0398, 1.5768, 0.5751, -0.5711, 1.0, 0.0, 100.0, 5.785155434376189321610978)] // Fang and Oosterlee 2008
    public void CallPrice_ReferencePoints_WithinOneEMinusSixRelative(
        double v0, double theta, double kappa, double xi, double rho, double maturity, double rate, double strike, double expected)
    {
        var m = new Lab15Model(100.0, rate, v0, theta, kappa, xi, rho);

        var (price, truncationBound) = Lab15Heston.CallPrice(m, strike, maturity);

        truncationBound.ShouldBe(0.0);
        price.ShouldBe(expected, 1e-6 * expected);
    }

    [Fact]
    public void CallPrice_Xi001Rho0EqualVariancesT1_IsBlackScholesAtRootV0()
    {
        // LAB15-1 (Domain 4): at xi 0.01, rho 0, v0 = theta = 0.04, T 1 the price is Black-Scholes at
        // sqrt(v0) = 0.2 within 3e-6 S0 over the smile's strikes (measured worst 2.39e-6 S0 at K/S0
        // 1.0375, O(xi^2)).
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 2.0, 0.01, 0.0);
        var worst = 0.0;
        for (var i = 0; i < Lab15.SmileStrikeCount; i++)
        {
            var strike = 100.0 * ((56 + i) / 80.0);
            var error = Math.Abs(
                Lab15Heston.CallPrice(m, strike, 1.0).Price - BlackScholes.Price(OptionType.Call, 100.0, strike, 1.0, 0.03, Math.Sqrt(0.04)));
            error.ShouldBeLessThanOrEqualTo(3e-6 * 100.0);
            worst = Math.Max(worst, error);
        }

        // Not vacuous: the difference is the O(xi^2) model effect, not rounding.
        worst.ShouldBeGreaterThan(1e-6 * 100.0);
    }

    [Fact]
    public void CallPrice_ParameterCornersWithZeroTruncationBound_WithinNoArbitrageBounds()
    {
        // LAB15-2 (DEC-533): every price whose set has E = 0 is inside [max(S0 - K e^(-rT), 0), S0]
        // (a value within 1e-10 S0 outside is clamped, one further outside is returned as is and
        // fails here). The 2^8 corners of S0, r, v0, theta, kappa, xi, rho and T, plus T / 40 at
        // T 0.1, at K/S0 0.5, 0.7, 1, 1.4, 2.
        // The corners run in parallel to keep the test under a second; each price is independent.
        var cases = (
            from spot in new[] { 10.0, 300.0 }
            from rate in new[] { -0.02, 0.1 }
            from v0 in Variances
            from theta in Variances
            from kappa in MeanReversions
            from xi in VolOfVols
            from rho in Correlations
            from maturity in new[] { 0.0025, 0.1, 3.0 }
            from moneyness in new[] { 0.5, 0.7, 1.0, 1.4, 2.0 }
            select (Model: new Lab15Model(spot, rate, v0, theta, kappa, xi, rho), Maturity: maturity, Strike: moneyness * spot))
            .ToArray();
        var converged = 0;
        var outside = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.ForEach(cases, c =>
        {
            var (m, maturity, strike) = c;
            var (price, truncationBound) = Lab15Heston.CallPrice(m, strike, maturity);
            if (truncationBound > 0)
            {
                return;
            }

            Interlocked.Increment(ref converged);
            if (!(price >= Math.Max(m.Spot - strike * Math.Exp(-m.Rate * maturity), 0.0) && price <= m.Spot))
            {
                outside.Add($"{m} T {maturity} K {strike}: {price}");
            }
        });

        outside.ShouldBeEmpty();
        // 1920 prices, 248 of them capped (all at v0 0.0025, xi 1.5).
        converged.ShouldBe(1920 - 248);
    }

    [Fact]
    public void CallPrice_OutsideBoundsWithinRounding_IsClamped()
    {
        // Through the seam CallPriceOf, with J chosen to put S0 - J just outside the interval.
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);
        foreach (var strike in new[] { 50.0, 100.0, 200.0 })
        {
            var lower = Math.Max(100.0 - strike * Math.Exp(-0.03), 0.0);

            Lab15Heston.CallPriceOf(m, strike, 1.0, -0.5e-10 * 100.0).ShouldBe(100.0);
            Lab15Heston.CallPriceOf(m, strike, 1.0, -1e-10 * 100.0).ShouldBe(100.0);
            Lab15Heston.CallPriceOf(m, strike, 1.0, 100.0 - (lower - 0.5e-10 * 100.0)).ShouldBe(lower);
            Lab15Heston.CallPriceOf(m, strike, 1.0, 100.0 - (lower - 0.9e-10 * 100.0)).ShouldBe(lower);

            // Inside the interval the price is S0 - J unchanged.
            var inside = 0.5 * (lower + 100.0);
            Lab15Heston.CallPriceOf(m, strike, 1.0, 100.0 - inside).ShouldBe(100.0 - (100.0 - inside));
        }
    }

    [Fact]
    public void CallPrice_FarOutsideBounds_IsReportedAndVolatilityUndefined()
    {
        // Through the seams CallPriceOf and Lab15ImpliedVolatility.FromIntegral: a price more than
        // 1e-10 S0 outside is returned as computed, and its implied volatility is undefined.
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);
        foreach (var strike in new[] { 50.0, 100.0, 140.0 })
        {
            var lower = Math.Max(100.0 - strike * Math.Exp(-0.03), 0.0);
            foreach (var price in new[] { 100.0 + 2e-10 * 100.0, 100.0 + 1e-6 * 100.0, lower - 2e-10 * 100.0, lower - 1e-6 * 100.0 })
            {
                var integral = 100.0 - price;

                Lab15Heston.CallPriceOf(m, strike, 1.0, integral).ShouldBe(100.0 - integral);
                var volatility = Lab15ImpliedVolatility.FromIntegral(m, strike, 1.0, integral, 0.0);
                volatility.IsDefined.ShouldBeFalse();
                volatility.Reason.ShouldBe(new NoImpliedVolatility());
            }
        }
    }

    [Fact]
    public void CallPrice_IsDecreasingAndConvexInStrike_AtDefaults()
    {
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);
        var prices = new double[151];
        for (var i = 0; i < prices.Length; i++)
        {
            prices[i] = Lab15Heston.CallPrice(m, 50.0 + i, 1.0).Price;
        }

        for (var i = 1; i < prices.Length; i++)
        {
            prices[i].ShouldBeLessThan(prices[i - 1]);
        }

        for (var i = 1; i < prices.Length - 1; i++)
        {
            (prices[i - 1] - 2 * prices[i] + prices[i + 1]).ShouldBeGreaterThan(0.0);
        }
    }

    [Theory]
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 0.1)]
    [InlineData(0.04, 0.04, 2.0, 0.3, -0.7, 0.025)]
    [InlineData(0.0025, 0.0025, 2.0, 0.3, -0.7, 1.0)]
    [InlineData(0.04, 0.04, 0.1, 1.5, 0.95, 3.0)]
    public void CallPrices_MatchCallPricePerStrike_WithinOneEMinusTwelve(
        double v0, double theta, double kappa, double xi, double rho, double maturity)
    {
        // The grid set (k-hat over the whole window, K_hi = 1.4 S0) against each strike's own set:
        // most sets differ (other widths or other lengths; the strike 0.7 S0 has the grid's k-hat),
        // the prices agree.
        var m = new Lab15Model(100.0, 0.03, v0, theta, kappa, xi, rho);
        var grid = Lab15Nodes.ForGrid(m, maturity);
        var strikes = new double[Lab15.SmileStrikeCount];
        for (var i = 0; i < strikes.Length; i++)
        {
            strikes[i] = 100.0 * ((56 + i) / 80.0);
        }

        var prices = new double[strikes.Length];
        Lab15Heston.CallPrices(m, maturity, grid, strikes, prices);

        var differentSets = 0;
        for (var i = 0; i < strikes.Length; i++)
        {
            var single = Lab15Nodes.ForStrike(m, strikes[i], maturity);
            single.TruncationBound.ShouldBe(0.0);
            if (single.PanelCount != grid.PanelCount || !single.Abscissas.SequenceEqual(grid.Abscissas))
            {
                differentSets++;
            }

            var expected = Lab15Heston.CallPrice(m, strikes[i], maturity).Price;
            prices[i].ShouldBe(expected, Math.Max(1e-12 * Math.Abs(expected), 1e-12 * 100.0));
        }

        grid.TruncationBound.ShouldBe(0.0);
        differentSets.ShouldBeGreaterThan(strikes.Length / 2);
        Should.Throw<ArgumentException>(() => Lab15Heston.CallPrices(m, maturity, grid, strikes, new double[1]));
    }

    [Fact]
    public void CallPrice_Defaults_MatchesPinnedV1GoldenValues()
    {
        // Engine v1 values of this implementation at the defaults (S0 100, r 0.03, v0 = theta 0.04,
        // kappa 2, xi 0.3, rho -0.7, T 1), each strike on its own set; a change is an engine version
        // change (ENG-44).
        var m = new Lab15Model(100.0, 0.03, 0.04, 0.04, 2.0, 0.3, -0.7);
        (double Strike, double Price)[] golden =
        [
            (70.0, 32.55214505808226),
            (85.0, 19.573568419852407),
            (100.0, 9.24252107395911),
            (115.0, 2.9878190176372215),
            (140.0, 0.14799068131893023),
        ];

        foreach (var (strike, expected) in golden)
        {
            var (price, truncationBound) = Lab15Heston.CallPrice(m, strike, 1.0);

            truncationBound.ShouldBe(0.0);
            price.ShouldBe(expected, 1e-12 * expected);
        }

        golden.Length.ShouldBe(5);
    }

    private static IEnumerable<(Lab15Model Model, double Maturity)> Corners()
    {
        foreach (var v0 in Variances)
        {
            foreach (var theta in Variances)
            {
                foreach (var kappa in MeanReversions)
                {
                    foreach (var xi in VolOfVols)
                    {
                        foreach (var rho in Correlations)
                        {
                            foreach (var maturity in Maturities)
                            {
                                yield return (Model(v0, theta, kappa, xi, rho), maturity);
                            }
                        }
                    }
                }
            }
        }
    }

    private static Lab15Model Model(double v0, double theta, double kappa, double xi, double rho) =>
        new(100.0, 0.03, v0, theta, kappa, xi, rho);
}
