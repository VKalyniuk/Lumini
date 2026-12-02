using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Distributions;

public class CauchyDistributionTests
{
    // 2^-53 and 1 - 2^-53, the extreme uniforms of ENG-32 (DEC-19); both are exact doubles.
    private const double SmallestUniform = 1.0 / 9007199254740992.0;
    private const double LargestUniform = 1.0 - SmallestUniform;

    private static readonly double[] Uniforms =
    [
        SmallestUniform,
        0.001,
        0.025,
        0.3,
        0.5,
        0.75,
        0.999,
        LargestUniform,
    ];

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.5, 2.0)]
    [InlineData(-5.0, 0.1)]
    [InlineData(5.0, 5.0)]
    public void FromUniform_IsLocationPlusScaleTimesTanOfPiTimesUMinusHalf(double location, double scale)
    {
        var cauchy = new CauchyDistribution(location, scale);

        cauchy.Location.ShouldBe(location);
        cauchy.Scale.ShouldBe(scale);
        foreach (var u in Uniforms)
        {
            cauchy.FromUniform(u).ShouldBe(location + scale * Math.Tan(Math.PI * (u - 0.5)), $"u = {u:R}");
        }
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-5.0, 0.1)]
    [InlineData(5.0, 5.0)]
    public void FromUniform_HalfIsTheLocation(double location, double scale)
    {
        new CauchyDistribution(location, scale).FromUniform(0.5).ShouldBe(location);
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-5.0, 0.1)]
    [InlineData(5.0, 5.0)]
    [InlineData(-5.0, 5.0)]
    public void FromUniform_ExtremeUniforms_AreFiniteAndWithin1e16TimesScale(double location, double scale)
    {
        var cauchy = new CauchyDistribution(location, scale);

        var low = cauchy.FromUniform(SmallestUniform);
        var high = cauchy.FromUniform(LargestUniform);

        double.IsFinite(low).ShouldBeTrue();
        double.IsFinite(high).ShouldBeTrue();
        Math.Abs(low - location).ShouldBeLessThan(1e16 * scale);
        Math.Abs(high - location).ShouldBeLessThan(1e16 * scale);
        low.ShouldBeLessThan(location);
        high.ShouldBeGreaterThan(location);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-0.5)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(double.PositiveInfinity)]
    public void FromUniform_OutsideOpenUnit_Throws(double u)
    {
        var cauchy = new CauchyDistribution(0.0, 1.0);

        Should.Throw<ArgumentOutOfRangeException>(() => cauchy.FromUniform(u)).ParamName.ShouldBe("u");
    }

    [Fact]
    public void Constructor_InvalidArguments_Throw()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(double.NaN, 1.0)).ParamName.ShouldBe("location");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(double.PositiveInfinity, 1.0)).ParamName.ShouldBe("location");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(double.NegativeInfinity, 1.0)).ParamName.ShouldBe("location");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(0.0, 0.0)).ParamName.ShouldBe("scale");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(0.0, -1.0)).ParamName.ShouldBe("scale");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(0.0, double.NaN)).ParamName.ShouldBe("scale");
        Should.Throw<ArgumentOutOfRangeException>(() => new CauchyDistribution(0.0, double.PositiveInfinity)).ParamName.ShouldBe("scale");
    }
}
