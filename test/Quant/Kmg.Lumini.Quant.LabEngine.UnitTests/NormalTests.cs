using System.Globalization;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class NormalTests
{
    // Phi^-1 of the exact double p, computed with mpmath 1.4.1 at 60 digits as the root of
    // log Phi(x) = log p (for p > 0.5, as the negated root at the exact 1 - p), printed to 25
    // significant digits. The lower-tail points are the spike's (FINDINGS section 1: 0.025,
    // 0.25, 1e-3, 1e-10, 2^-53, 1e-300); the upper-tail and central points exercise the 1 - p
    // branch and the central region.
    [Theory]
    [InlineData(0.025, -1.959963984540054211779584)]
    [InlineData(0.25, -0.674489750196081743202227)]
    [InlineData(1e-3, -3.090232306167813535358005)]
    [InlineData(1e-10, -6.361340902404056199100397)]
    [InlineData(1.1102230246251565e-16, -8.209536151601386855630769)] // 2^-53
    [InlineData(1e-300, -37.04709629936119923654704)]
    [InlineData(0.3, -0.5244005127080408159694544)]
    [InlineData(0.75, 0.674489750196081743202227)]
    [InlineData(0.9, 1.281551565544600593487448)]
    [InlineData(0.975, 1.959963984540053855604431)]
    [InlineData(0.999, 3.090232306167813277758202)]
    [InlineData(0.9999999999, 6.361340889697421864155442)] // 1 - 1e-10 as a double
    [InlineData(0.99999999999999989, 8.209536151601386855630769)] // 1 - 2^-53
    [InlineData(0.50000000000000022, 5.565832849343533844467847e-16)] // 0.5 + 2^-52
    public void InverseCdf_ReferencePoints_MatchHighPrecisionValuesToRelative1e14(double p, double expected)
    {
        // Relative 1e-14; absolute 1e-14 near zero.
        var tolerance = Math.Abs(expected) >= 1e-3 ? 1e-14 * Math.Abs(expected) : 1e-14;

        Normal.InverseCdf(p).ShouldBe(expected, tolerance);
    }

    [Fact]
    public void InverseCdf_Half_IsZero()
    {
        Normal.InverseCdf(0.5).ShouldBe(0.0);
    }

    [Fact]
    public void InverseCdf_SymmetricEngineUniforms_AreNegatives()
    {
        // FromBits(~x) is exactly 1 - FromBits(x); p - 0.5 and 1 - p are exact for engine
        // uniforms, so the two results are exact negatives of each other.
        ulong[] edges = [0UL, 1UL << 12, 0x8000000000000000UL, 0x7FFFFFFFFFFFFFFFUL, 0x1999999999999999UL];
        foreach (var x in edges)
        {
            AssertNegatives(x);
        }

        var generator = new Xoshiro256StarStar(0x0123456789abcdefUL);
        for (var i = 0; i < 10_000; i++)
        {
            AssertNegatives(generator.NextUInt64());
        }
    }

    [Fact]
    public void InverseCdf_SmallestAndLargestEngineUniforms_AreFinite()
    {
        var lowest = Normal.InverseCdf(Uniform.FromBits(0));
        var highest = Normal.InverseCdf(Uniform.FromBits(ulong.MaxValue));

        double.IsFinite(lowest).ShouldBeTrue();
        double.IsFinite(highest).ShouldBeTrue();
        // Phi^-1(2^-53) from mpmath (see the reference points).
        lowest.ShouldBe(-8.209536151601386855630769, 1e-14 * 8.21);
        highest.ShouldBe(-lowest);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-1e-300)]
    [InlineData(-1.0)]
    [InlineData(1.0000000000000002)]
    [InlineData(2.0)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InverseCdf_ZeroOneNaNOrOutside_Throws(double p)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Normal.InverseCdf(p)).ParamName.ShouldBe("p");

        if (p == 0.0)
        {
            // -0.0 compares equal to 0.0, so xUnit rejects it as a duplicate InlineData; assert it here.
            Should.Throw<ArgumentOutOfRangeException>(() => Normal.InverseCdf(-0.0)).ParamName.ShouldBe("p");
        }
    }

    // Phi(x) of the exact double x, computed with mpmath 1.4.1 at 60 digits (mpmath.ncdf) and
    // printed to 25 significant digits. The points straddle Cody's branch points 0.66291 and
    // sqrt(32) (the second of each pair is the next double up); x < 0 is the small side S.
    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(-0.001, 0.499601057786088937407105)]
    [InlineData(0.001, 0.500398942213911062592895)]
    [InlineData(-0.5, 0.3085375387259868963622954)]
    [InlineData(0.5, 0.6914624612740131036377046)]
    [InlineData(-0.66291, 0.2536940983897399398332293)]
    [InlineData(0.66291, 0.7463059016102600601667707)]
    [InlineData(-0.6629100000000001, 0.2536940983897399042786935)]
    [InlineData(0.6629100000000001, 0.7463059016102600957213065)]
    [InlineData(-1.0, 0.1586552539314570514147675)]
    [InlineData(1.0, 0.8413447460685429485852325)]
    [InlineData(-1.959963984540054, 0.02500000000000001087616802)]
    [InlineData(1.959963984540054, 0.974999999999999989123832)]
    [InlineData(-3.0, 0.001349898031630094526651815)]
    [InlineData(3.0, 0.9986501019683699054733482)]
    [InlineData(-5.0, 2.866515718791939116737523e-7)]
    [InlineData(5.0, 0.9999997133484281208060883)]
    [InlineData(-5.656854249492381, 7.708628950139992065539335e-9)] // sqrt(32)
    [InlineData(5.656854249492381, 0.9999999922913710498600079)]
    [InlineData(-5.6568542494923815, 7.708628950139952190734342e-9)]
    [InlineData(5.6568542494923815, 0.9999999922913710498600478)]
    [InlineData(-10.0, 7.619853024160526065973343e-24)]
    [InlineData(10.0, 0.9999999999999999999999924)]
    [InlineData(-20.0, 2.753624118606233695075623e-89)]
    [InlineData(20.0, 1.0)]
    [InlineData(-30.0, 4.906713927148187059533809e-198)]
    [InlineData(30.0, 1.0)]
    [InlineData(-37.0, 5.725571222524576822683193e-300)]
    [InlineData(37.0, 1.0)]
    public void Cdf_ReferenceValues_WithinRelativeOneEMinusThirteen(double x, double expected)
    {
        Normal.Cdf(x).ShouldBe(expected, 1e-13 * expected);
    }

    [Theory]
    [InlineData(-38.0)]
    [InlineData(-40.0)]
    [InlineData(-1e10)]
    [InlineData(double.MinValue)]
    [InlineData(double.MaxValue)]
    public void Cdf_SmallSideBelowFloor_IsNonNegativeAndNotNaN(double x)
    {
        var value = Normal.Cdf(x);

        double.IsNaN(value).ShouldBeFalse();
        value.ShouldBeGreaterThanOrEqualTo(0.0);
        value.ShouldBeLessThanOrEqualTo(1.0);
        if (x < 0.0)
        {
            value.ShouldBeLessThan(1e-300);
        }
        else
        {
            value.ShouldBe(1.0);
        }
    }

    [Theory]
    [InlineData(1e-300)]
    [InlineData(0.001)]
    [InlineData(0.66291)]
    [InlineData(0.6629100000000001)]
    [InlineData(1.0)]
    [InlineData(2.5)]
    [InlineData(5.656854249492381)]
    [InlineData(5.6568542494923815)]
    [InlineData(10.0)]
    [InlineData(37.5)]
    [InlineData(39.0)]
    [InlineData(1e10)]
    [InlineData(double.MaxValue)]
    public void Cdf_IsSymmetric_SmallSideIdentical(double x)
    {
        Normal.Cdf(x).ShouldBe(1.0 - Normal.Cdf(-x));
    }

    [Fact]
    public void Cdf_InverseCdf_RoundTrips()
    {
        for (var k = 300; k >= 1; k--)
        {
            AssertRoundTrip(double.Parse($"1e-{k}", CultureInfo.InvariantCulture));
            AssertRoundTrip(double.Parse($"5e-{k}", CultureInfo.InvariantCulture));
        }

        AssertRoundTrip(0.5);
    }

    [Fact]
    public void Cdf_Infinity_IsOneAndZero()
    {
        Normal.Cdf(double.PositiveInfinity).ShouldBe(1.0);
        Normal.Cdf(double.NegativeInfinity).ShouldBe(0.0);
    }

    [Fact]
    public void Cdf_Zero_IsHalf()
    {
        Normal.Cdf(0.0).ShouldBe(0.5);
        Normal.Cdf(-0.0).ShouldBe(0.5);
    }

    [Fact]
    public void Cdf_NaN_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Normal.Cdf(double.NaN)).ParamName.ShouldBe("x");
    }

    [Fact]
    public void Cdf_DecadeGrid_IsNonDecreasing()
    {
        // Mantissas 1..9 over decades 1e-5 .. 10 on both sides, 0, and the doubles either side of
        // each branch point, sorted.
        var magnitudes = new List<double> { 0.66291, 5.656854249492381, 40.0 };
        for (var k = -5; k <= 1; k++)
        {
            for (var m = 1; m <= 9; m++)
            {
                magnitudes.Add(double.Parse($"{m}e{k}", CultureInfo.InvariantCulture));
            }
        }

        var points = new List<double> { 0.0 };
        foreach (var magnitude in magnitudes)
        {
            foreach (var a in new[] { Math.BitDecrement(magnitude), magnitude, Math.BitIncrement(magnitude) })
            {
                points.Add(a);
                points.Add(-a);
            }
        }

        points.Sort();
        for (var i = 1; i < points.Count; i++)
        {
            Normal.Cdf(points[i]).ShouldBeGreaterThanOrEqualTo(Normal.Cdf(points[i - 1]), $"between {points[i - 1]:R} and {points[i]:R}");
        }
    }

    private static void AssertRoundTrip(double p)
    {
        var x = Normal.InverseCdf(p);
        var tolerance = (1e-13 + 1e-14 * x * x) * p;

        Normal.Cdf(x).ShouldBe(p, tolerance, $"p = {p:R}, x = {x:R}");
    }

    private static void AssertNegatives(ulong x)
    {
        var u = Uniform.FromBits(x);
        var mirrored = Uniform.FromBits(~x);
        mirrored.ShouldBe(1.0 - u);

        Normal.InverseCdf(mirrored).ShouldBe(-Normal.InverseCdf(u));
    }
}
