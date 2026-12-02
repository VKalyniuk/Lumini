namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

// Reference values: mpmath 1.4.1 at 60 digits, printed to 25 significant digits, at the exact double
// arguments. The CDF's small side is S = betainc(df/2, 1/2, 0, df/(df + t^2), regularized) / 2. The
// quantile for df >= 3 is the root of ln S(t) = ln tail, refined by Newton in ln t at 60 digits and
// accepted only with |ln S - ln tail| < 1e-40; for df 1 and 2 it is the closed form
// cot(pi tail) and (1 - 2 tail) / sqrt(2 tail (1 - tail)) at 60 digits.
public class StudentTTests
{
    private static readonly int[] SomeDegreesOfFreedom = [1, 2, 3, 4, 9, 10, 29, 199, 200, 999, 1_000, 1_998, 2_000];

    [Theory]
    [InlineData(0.75, 1, 1.0)]
    [InlineData(0.975, 1, 12.70620473617469331410164)]
    [InlineData(0.9995, 1, 636.6192487687897298287326)]
    [InlineData(0.75, 2, 0.816496580927726032732428)]
    [InlineData(0.975, 2, 4.302652729749461789420376)]
    [InlineData(0.9995, 2, 31.59905457644536341298157)]
    [InlineData(0.75, 3, 0.7648923284043452806575452)]
    [InlineData(0.975, 3, 3.182446305283708435883998)]
    [InlineData(0.9995, 3, 12.92397863668796432248032)]
    [InlineData(0.75, 9, 0.7027221467513263671826864)]
    [InlineData(0.975, 9, 2.262157162798204999202853)]
    [InlineData(0.9995, 9, 4.780912585931217923507543)]
    [InlineData(0.75, 29, 0.683043860821613150091996)]
    [InlineData(0.975, 29, 2.045229642132703874520504)]
    [InlineData(0.9995, 29, 3.659405019466374246802994)]
    [InlineData(0.75, 199, 0.6757245956106457237802388)]
    [InlineData(0.975, 199, 1.971956544251753448399297)]
    [InlineData(0.9995, 199, 3.340086556161463278585105)]
    [InlineData(0.75, 1000, 0.6747351646070094373841553)]
    [InlineData(0.975, 1000, 1.962339080826408103886647)]
    [InlineData(0.9995, 1000, 3.300282648423944155788838)]
    public void InverseCdf_ReferenceValues_WithinRelativeOneEMinusTen(double p, int df, double expected)
    {
        StudentT.InverseCdf(p, df).ShouldBe(expected, 1e-10 * Math.Abs(expected));
    }

    // Lower side at p = tail; upper side at p = 1 - tail where that double exists (1e-100 and 1e-300
    // have none), with the reference at the exact 1 - p.
    [Theory]
    [InlineData(1e-8, 1, -3.183098861837905601581545e+7)]
    [InlineData(1e-8, 2, -7071.067705799457550112149)]
    [InlineData(1e-8, 3, -479.5250695797382809285655)]
    [InlineData(1e-8, 29, -7.641683132381439553157197)]
    [InlineData(1e-8, 199, -5.849379366028518978802387)]
    [InlineData(1e-8, 1000, -5.657912337679105205694153)]
    [InlineData(1.1102230246251565e-16, 1, -2.867080569611329322750238e+15)] // 2^-53
    [InlineData(1.1102230246251565e-16, 2, -6.71088639999999888241291e+7)]
    [InlineData(1.1102230246251565e-16, 3, -2.149529980625795287665203e+5)]
    [InlineData(1.1102230246251565e-16, 29, -16.64700323726664880713962)]
    [InlineData(1.1102230246251565e-16, 199, -8.969159959719968566028784)]
    [InlineData(1.1102230246251565e-16, 1000, -8.3519683378688546949412)]
    [InlineData(1e-100, 1, -3.183098861837906651741482e+99)]
    [InlineData(1e-100, 2, -7.071067811865475173326404e+49)]
    [InlineData(1e-100, 3, -2.225769823822442020967583e+33)]
    [InlineData(1e-100, 29, -1.381561663294281104737358e+4)]
    [InlineData(1e-100, 199, -41.764988340066930933163)]
    [InlineData(1e-100, 1000, -23.93061708782644305658222)]
    [InlineData(1e-300, 1, -3.183098861837906635612109e+299)]
    [InlineData(1e-300, 2, -7.071067811865475155411175e+149)]
    [InlineData(1e-300, 3, -1.033110836044652900926487e+100)]
    [InlineData(1e-300, 29, -1.088734611554918999745869e+11)]
    [InlineData(1e-300, 199, -445.6188725671214074070613)]
    [InlineData(1e-300, 1000, -54.29138855305174285305678)]
    [InlineData(0.99999999, 1, 3.183098845843600218237125e+7)] // 1 - p = 1.0000000050247593e-08
    [InlineData(0.99999999, 2, 7071.067688034250637478723)]
    [InlineData(0.99999999, 3, 479.5250687765638903779473)]
    [InlineData(0.99999999, 29, 7.641683130430242482519359)]
    [InlineData(0.99999999, 199, 5.849379365048722998039818)]
    [InlineData(0.99999999, 1000, 5.657912336788830888666029)]
    [InlineData(0.99999999999999989, 1, 2.867080569611329322750238e+15)] // 1 - 2^-53
    [InlineData(0.99999999999999989, 2, 6.71088639999999888241291e+7)]
    [InlineData(0.99999999999999989, 3, 2.149529980625795287665203e+5)]
    [InlineData(0.99999999999999989, 29, 16.64700323726664880713962)]
    [InlineData(0.99999999999999989, 199, 8.969159959719968566028784)]
    [InlineData(0.99999999999999989, 1000, 8.3519683378688546949412)]
    public void InverseCdf_FarTails_WithinRelativeOneEMinusTen(double p, int df, double expected)
    {
        StudentT.InverseCdf(p, df).ShouldBe(expected, 1e-10 * Math.Abs(expected));
    }

    // df 1 998 and 2 000 (spec Q-030): the references as above; p below 0.5 at the exact double p,
    // above it at the exact 1 - p.
    [Theory]
    [InlineData(0.75, 1998, 0.6746125603610779615444095)]
    [InlineData(0.975, 1998, 1.961152014836705507470663)]
    [InlineData(0.9995, 1998, 3.295403019570971800899783)]
    [InlineData(0.04, 1998, -1.751576959996575430548348)]
    [InlineData(0.05, 1998, -1.645616630057666096827667)]
    [InlineData(1e-8, 1998, -5.634899256909463079209514)]
    [InlineData(1.1102230246251565e-16, 1998, -8.280306726752150084429712)]
    [InlineData(1e-100, 1998, -22.54001518360595853972161)]
    [InlineData(1e-300, 1998, -44.42836331411400317000606)]
    [InlineData(0.99999999, 1998, 5.634899256029733749277354)]
    [InlineData(0.75, 2000, 0.6746124375310218786546866)]
    [InlineData(0.975, 2000, 1.961150826099437650029348)]
    [InlineData(0.9995, 2000, 3.295398136729770747785973)]
    [InlineData(0.04, 2000, -1.751576068655655819666591)]
    [InlineData(0.05, 2000, -1.645615866698907550573241)]
    [InlineData(1e-8, 2000, -5.634876278511888130739663)]
    [InlineData(1.1102230246251565e-16, 2000, -8.280235441586592048773966)]
    [InlineData(1e-100, 2000, -22.53868736958139967224118)]
    [InlineData(1e-300, 2000, -44.41985900686964423220858)]
    [InlineData(0.99999999, 2000, 5.634876277632169306444429)]
    public void InverseCdf_HighDegreesOfFreedom_MatchesMpmathReferences(double p, int df, double expected)
    {
        StudentT.InverseCdf(p, df).ShouldBe(expected, 1e-10 * Math.Abs(expected));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(199)]
    [InlineData(1000)]
    [InlineData(2000)]
    public void InverseCdf_DecadeGrid_IsStrictlyIncreasing(int df)
    {
        var grid = new List<double>();
        for (var k = 300; k >= 1; k--)
        {
            grid.Add(Math.Pow(10.0, -k));
        }

        grid.Add(0.5);
        for (var k = 1; k <= 16; k++)
        {
            grid.Add(1.0 - Math.Pow(10.0, -k));
        }

        var previous = double.NegativeInfinity;
        foreach (var p in grid)
        {
            var t = StudentT.InverseCdf(p, df);
            t.ShouldBeGreaterThan(previous, $"p = {p:R}");
            previous = t;
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(1000)]
    [InlineData(2000)]
    public void InverseCdf_BelowTheFloor_IsFiniteOrInfiniteWithCorrectSign(int df)
    {
        // 4.9e-324 is the smallest subnormal; only df 1's quantile exceeds double.MaxValue there.
        var t = StudentT.InverseCdf(4.9e-324, df);

        double.IsNaN(t).ShouldBeFalse();
        t.ShouldBeLessThan(0.0);
        if (df != 1)
        {
            double.IsFinite(t).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(0.500000001, 3, 2.720698969404702818851743e-9)]
    [InlineData(0.499999999, 3, -2.720699120433839035599193e-9)]
    [InlineData(0.50000000000001, 3, 2.718524451901454084603588e-14)]
    [InlineData(0.49999999999999, 3, -2.718524451901454084603588e-14)]
    [InlineData(0.500000001, 1000, 2.507254939023836737522549e-9)]
    [InlineData(0.499999999, 1000, -2.507255078204448769289402e-9)]
    [InlineData(0.50000000000001, 1000, 2.50525101657180335574213e-14)]
    [InlineData(0.49999999999999, 1000, -2.50525101657180335574213e-14)]
    public void InverseCdf_NearHalf_WithinAbsoluteOneEMinusTwelve(double p, int df, double expected)
    {
        StudentT.InverseCdf(p, df).ShouldBe(expected, 1e-12);
    }

    // S(|t|), the small side; |t| = 1e3 at df 199 and 1 000 is below the 1e-300 floor and not listed.
    [Theory]
    [InlineData(1, 1000.0, 3.18309780080558938872641e-4)]
    [InlineData(1, 40.0, 0.007956089912025813318262717)]
    [InlineData(1, 20.0, 0.01590225125617637518162969)]
    [InlineData(1, 10.0, 0.03172551743055356951497712)]
    [InlineData(1, 5.0, 0.06283295818900118381374725)]
    [InlineData(1, 3.0, 0.1024163823495667258245989)]
    [InlineData(1, 0.5, 0.3524163823495667258245989)]
    [InlineData(1, 0.001, 0.4996816902199194410545012)]
    [InlineData(2, 1000.0, 4.999992500012499978125039e-7)]
    [InlineData(2, 40.0, 3.122073360923703187477051e-4)]
    [InlineData(2, 20.0, 0.001245331946183548488588594)]
    [InlineData(2, 10.0, 0.004926228511662845423363435)]
    [InlineData(2, 5.0, 0.01887477567531186290904268)]
    [InlineData(2, 3.0, 0.0477329831333545660297819)]
    [InlineData(2, 0.5, 0.3333333333333333333333333)]
    [InlineData(2, 0.001, 0.4996464466977950407331417)]
    [InlineData(3, 1000.0, 1.102653821288296348289814e-9)]
    [InlineData(3, 40.0, 1.719034039457926414168999e-5)]
    [InlineData(3, 20.0, 1.366016251236558601171347e-4)]
    [InlineData(3, 10.0, 0.00106419952920707502870184)]
    [InlineData(3, 5.0, 0.007696219036651150493312588)]
    [InlineData(3, 3.0, 0.02883444281121865428883504)]
    [InlineData(3, 0.5, 0.3257239824240754972175356)]
    [InlineData(3, 0.001, 0.4996324474847304689998117)]
    [InlineData(9, 1000.0, 2.545803303948467402948408e-24)]
    [InlineData(9, 40.0, 9.491499224669913235157e-12)]
    [InlineData(9, 20.0, 4.539760649958272086125857e-9)]
    [InlineData(9, 10.0, 1.789118715962367893994642e-6)]
    [InlineData(9, 5.0, 3.69483954901621350569362e-4)]
    [InlineData(9, 3.0, 0.00747818195520710739979617)]
    [InlineData(9, 0.5, 0.3145356499130132398030499)]
    [InlineData(9, 0.001, 0.4996119651629866334498179)]
    [InlineData(29, 1000.0, 1.176419276376254669033663e-67)]
    [InlineData(29, 40.0, 3.173438664864673993823926e-27)]
    [InlineData(29, 20.0, 8.209118715834557341433958e-19)]
    [InlineData(29, 10.0, 3.299931288216756203976704e-11)]
    [InlineData(29, 5.0, 1.268315786771161611345637e-5)]
    [InlineData(29, 3.0, 0.002749596066951703076181757)]
    [InlineData(29, 0.5, 0.3104240420968906820097857)]
    [InlineData(29, 0.001, 0.4996044814891811191093453)]
    [InlineData(199, 40.0, 2.169729283464582055405089e-97)]
    [InlineData(199, 20.0, 8.307401242997571592527318e-50)]
    [InlineData(199, 10.0, 1.233593630259145370626146e-19)]
    [InlineData(199, 5.0, 6.273696626250440827843438e-7)]
    [InlineData(199, 3.0, 0.001522413362553086295302151)]
    [InlineData(199, 0.5, 0.3088137561676662026756668)]
    [InlineData(199, 0.001, 0.4996015586533197817221708)]
    [InlineData(1000, 40.0, 5.239426077586680469794739e-210)]
    [InlineData(1000, 20.0, 2.031144249762385656855025e-75)]
    [InlineData(1000, 10.0, 8.335351479300033154237262e-23)]
    [InlineData(1000, 5.0, 3.383628182324315190927772e-7)]
    [InlineData(1000, 3.0, 0.001383354522119096232099304)]
    [InlineData(1000, 0.5, 0.308592540416937407321167)]
    [InlineData(1000, 0.001, 0.4996011575092263651375814)]
    public void Cdf_ReferenceValues_WithinRelativeOneEMinusTwelve(int df, double absT, double expected)
    {
        // At -|t| the CDF is the small side itself. At +|t| it is 1 - S as a double, which cannot
        // carry S's relative precision, so it is checked against 1 - S and as the exact mirror.
        var lower = StudentT.Cdf(-absT, df);
        var upper = StudentT.Cdf(absT, df);

        lower.ShouldBe(expected, 1e-12 * expected);
        upper.ShouldBe(1.0 - expected, 1e-12);
        upper.ShouldBe(1.0 - lower);
        StudentT.Cdf(0.0, df).ShouldBe(0.5);
    }

    // df 1 998 and 2 000 (spec Q-030): the 1.7311 / 1.7313 pair straddles the continued fraction's
    // branch switch t^2 = 3 df / (df + 2); each row checks -|t| and +|t| as above.
    [Theory]
    [InlineData(1998, 40.0, 8.24229938409871344547736e-258)]
    [InlineData(1998, 20.0, 1.458590667334254723051811e-81)]
    [InlineData(1998, 10.0, 2.620809217759176045284996e-23)]
    [InlineData(1998, 5.0, 3.116707599383896438977902e-7)]
    [InlineData(1998, 3.0, 0.001366588626072239271351887)]
    [InlineData(1998, 1.96, 0.02506730001522613813943418)]
    [InlineData(1998, 1.7313, 0.04177631970599633680521944)]
    [InlineData(1998, 1.7311, 0.04179415359158853938386039)]
    [InlineData(1998, 0.5, 0.3085650692297943247550459)]
    [InlineData(1998, 0.001, 0.499601107700691712568789)]
    [InlineData(2000, 40.0, 7.139309266780985294234886e-258)]
    [InlineData(2000, 20.0, 1.435794844806545723150832e-81)]
    [InlineData(2000, 10.0, 2.617676686425491287017482e-23)]
    [InlineData(2000, 5.0, 3.116448917773019285754598e-7)]
    [InlineData(2000, 3.0, 0.001366571881016399696588472)]
    [InlineData(2000, 1.96, 0.02506723059710383524533466)]
    [InlineData(2000, 1.7313, 0.04177624252207863609452169)]
    [InlineData(2000, 1.7311, 0.04179407640325416285929732)]
    [InlineData(2000, 0.5, 0.3085650417014217386592351)]
    [InlineData(2000, 0.001, 0.4996011076507802335546895)]
    public void Cdf_HighDegreesOfFreedom_MatchesMpmathReferences(int df, double absT, double expected)
    {
        var lower = StudentT.Cdf(-absT, df);
        var upper = StudentT.Cdf(absT, df);

        lower.ShouldBe(expected, 1e-12 * expected);
        upper.ShouldBe(1.0 - expected, 1e-12);
        upper.ShouldBe(1.0 - lower);
    }

    [Fact]
    public void MaxDegreesOfFreedom_IsTwoThousand()
    {
        StudentT.MaxDegreesOfFreedom.ShouldBe(2_000);
    }

    [Theory]
    [InlineData(1e200, 1000)]
    [InlineData(-1e10, 1000)]
    public void Cdf_SmallSideBelowFloor_IsNonNegativeAndNotNaN(double t, int df)
    {
        var f = StudentT.Cdf(t, df);
        var small = t < 0.0 ? f : 1.0 - f;

        double.IsNaN(f).ShouldBeFalse();
        f.ShouldBeInRange(0.0, 1.0);
        small.ShouldBeGreaterThanOrEqualTo(0.0);
        small.ShouldBeLessThan(1e-300);
    }

    [Fact]
    public void Cdf_InverseCdf_RoundTrips()
    {
        double[] probabilities = [1e-10, 0.01, 0.3, 0.7, 0.99, 1.0 - 1e-6];
        foreach (var df in SomeDegreesOfFreedom)
        {
            foreach (var p in probabilities)
            {
                var f = StudentT.Cdf(StudentT.InverseCdf(p, df), df);

                // Compare the small sides: 1 - f is exact for f >= 0.5 (Sterbenz).
                if (p < 0.5)
                {
                    f.ShouldBe(p, 1e-10 * p, $"df = {df}, p = {p:R}");
                }
                else
                {
                    (1.0 - f).ShouldBe(1.0 - p, 1e-10 * (1.0 - p), $"df = {df}, p = {p:R}");
                }
            }
        }
    }

    [Fact]
    public void Cdf_DfOneAndTwo_MatchClosedForm()
    {
        double[] magnitudes = [1e-6, 1e-3, 0.5, 1.0, 1.5, 3.0, 40.0, 1e3, 1e6];
        foreach (var absT in magnitudes)
        {
            var cauchy = Math.Atan(1.0 / absT) / Math.PI;
            var root = Math.Sqrt(2.0 + absT * absT);
            var dfTwo = 1.0 / (root * (root + absT));

            StudentT.Cdf(-absT, 1).ShouldBe(cauchy, 1e-12 * cauchy, $"|t| = {absT:R}");
            StudentT.Cdf(-absT, 2).ShouldBe(dfTwo, 1e-12 * dfTwo, $"|t| = {absT:R}");
        }
    }

    [Fact]
    public void Cdf_Infinity_IsOneAndZero()
    {
        foreach (var df in SomeDegreesOfFreedom)
        {
            StudentT.Cdf(double.PositiveInfinity, df).ShouldBe(1.0);
            StudentT.Cdf(double.NegativeInfinity, df).ShouldBe(0.0);
        }
    }

    [Fact]
    public void InverseCdf_LowerHalf_IsNegatedUpperHalf()
    {
        // For p >= 0.5, 1 - p is exact, so both calls work from the same tail.
        double[] upper = [0.5000001, 0.6, 0.75, 0.9, 0.975, 0.9995, 1.0 - 1e-8, 0.99999999999999989];
        foreach (var df in SomeDegreesOfFreedom)
        {
            foreach (var p in upper)
            {
                StudentT.InverseCdf(1.0 - p, df).ShouldBe(-StudentT.InverseCdf(p, df), $"df = {df}, p = {p:R}");
            }
        }
    }

    [Fact]
    public void InverseCdf_LargeDf_ApproachesNormalInverseCdf()
    {
        var z = Normal.InverseCdf(0.975);
        var t199 = StudentT.InverseCdf(0.975, 199);
        var tMax = StudentT.InverseCdf(0.975, MaxDf);

        t199.ShouldBeGreaterThan(tMax);
        tMax.ShouldBeGreaterThan(z);
        // The leading Cornish-Fisher term (z^3 + z) / (4 df); the next one is below 4e-6 at df 1 000.
        (tMax - z).ShouldBe((z * z * z + z) / (4.0 * MaxDf), 1e-5);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-1e-300)]
    [InlineData(1.0000000000000002)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InverseCdf_OutOfRange_Throws(double p)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.InverseCdf(p, 3)).ParamName.ShouldBe("p");
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.InverseCdf(0.5, 0)).ParamName.ShouldBe("degreesOfFreedom");
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.InverseCdf(0.5, -1)).ParamName.ShouldBe("degreesOfFreedom");
    }

    [Fact]
    public void InverseCdf_Half_IsZero()
    {
        foreach (var df in SomeDegreesOfFreedom)
        {
            StudentT.InverseCdf(0.5, df).ShouldBe(0.0);
        }
    }

    [Fact]
    public void InverseCdf_DfAboveCap_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.InverseCdf(0.975, MaxDf + 1)).ParamName.ShouldBe("degreesOfFreedom");
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.InverseCdf(0.975, int.MaxValue)).ParamName.ShouldBe("degreesOfFreedom");
        double.IsFinite(StudentT.InverseCdf(0.975, MaxDf)).ShouldBeTrue();
    }

    [Fact]
    public void Cdf_HugeAndInfiniteT_IsOneAndZero()
    {
        foreach (var df in SomeDegreesOfFreedom)
        {
            StudentT.Cdf(1e200, df).ShouldBe(1.0);
            StudentT.Cdf(double.PositiveInfinity, df).ShouldBe(1.0);
            StudentT.Cdf(-1e200, df).ShouldBeInRange(0.0, 1e-200);
            StudentT.Cdf(double.NegativeInfinity, df).ShouldBe(0.0);
        }

        // atan(1e-200) / pi at 60 digits.
        StudentT.Cdf(-1e200, 1).ShouldBe(3.18309886183790681172014e-201, 1e-12 * 3.18309886183790681172014e-201);
    }

    [Fact]
    public void Cdf_InvalidArguments_Throw()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.Cdf(double.NaN, 3)).ParamName.ShouldBe("t");
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.Cdf(1.0, 0)).ParamName.ShouldBe("degreesOfFreedom");
        Should.Throw<ArgumentOutOfRangeException>(() => StudentT.Cdf(1.0, MaxDf + 1)).ParamName.ShouldBe("degreesOfFreedom");
    }

    private const int MaxDf = StudentT.MaxDegreesOfFreedom;
}
