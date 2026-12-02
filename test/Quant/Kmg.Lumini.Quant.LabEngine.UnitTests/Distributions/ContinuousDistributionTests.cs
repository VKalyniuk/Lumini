using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests.Distributions;

public class ContinuousDistributionTests
{
    // Reference values from mpmath 1.4.1 at 60 digits, with every argument the exact double,
    // printed to 25 significant digits:
    //   -sqrt(2) * erfinv(2 * 0.001 - 1)  = 3.090232306167813535358005
    //   npdf(1.3, mu = 0.5, sigma = 2)    = 0.1841350701516616522366169
    //   2.5 * exp(-2.5 * 0.7)             = 0.4344348586261128649337514
    //   -log(0.001)                       = 6.907755278982137031237293
    private const double NormalUpperQuantile = 3.090232306167813535358005;
    private const double NormalDensityAt13 = 0.1841350701516616522366169;
    private const double ExponentialDensityAt07 = 0.4344348586261128649337514;
    private const double MinusLogOneInAThousand = 6.907755278982137031237293;

    private static readonly double[] Uniforms =
    [
        Uniform.FromBits(0),
        0.001,
        0.025,
        0.3,
        0.5,
        0.75,
        0.999,
        Uniform.FromBits(ulong.MaxValue),
    ];

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.5, 2.0)]
    [InlineData(-10.0, 0.05)]
    [InlineData(10.0, 5.0)]
    public void Normal_FromUniform_IsMuPlusSigmaTimesInverseCdf(double mu, double sigma)
    {
        var normal = new NormalDistribution(mu, sigma);

        foreach (var u in Uniforms)
        {
            var z = Normal.InverseCdf(u);
            normal.FromUniform(u).ShouldBe(mu + sigma * z, $"u = {u:R}");
        }

        Should.Throw<ArgumentOutOfRangeException>(() => normal.FromUniform(0.0)).ParamName.ShouldBe("u");
        Should.Throw<ArgumentOutOfRangeException>(() => normal.FromUniform(1.0)).ParamName.ShouldBe("u");
        Should.Throw<ArgumentOutOfRangeException>(() => normal.FromUniform(double.NaN)).ParamName.ShouldBe("u");
    }

    [Fact]
    public void Normal_DensityMeanVariance_MatchClosedForms()
    {
        var normal = new NormalDistribution(0.5, 2.0);

        normal.Density(1.3).ShouldBe(NormalDensityAt13, Relative(NormalDensityAt13));
        normal.Density(0.5).ShouldBe(1.0 / (2.0 * Math.Sqrt(2.0 * Math.PI)), 1e-15);
        normal.Density(0.5 + 0.8).ShouldBe(normal.Density(0.5 - 0.8), 1e-15);
        normal.Mean.ShouldBe(0.5);
        normal.Variance.ShouldBe(4.0);
        Should.Throw<ArgumentOutOfRangeException>(() => normal.Density(double.NaN)).ParamName.ShouldBe("x");
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(0.5, 2.0)]
    [InlineData(-10.0, 0.05)]
    public void Normal_BinRange_IsSymmetricPointOnePercentQuantiles(double mu, double sigma)
    {
        var normal = new NormalDistribution(mu, sigma);
        var q = -Normal.InverseCdf(0.001);

        q.ShouldBe(NormalUpperQuantile, Relative(NormalUpperQuantile));
        normal.BinRange.ShouldBe((mu - sigma * q, mu + sigma * q));
        normal.BelowRangeProbability.ShouldBe(0.001);
        normal.AboveRangeProbability.ShouldBe(0.001);
    }

    [Fact]
    public void Uniform_FromUniformDensityMeanVariance_MatchClosedForms()
    {
        const double a = -2.0;
        const double b = 3.0;
        var uniform = new UniformDistribution(a, b);

        foreach (var u in Uniforms)
        {
            uniform.FromUniform(u).ShouldBe(a + (b - a) * u, $"u = {u:R}");
        }

        uniform.Density(0.0).ShouldBe(0.2);
        uniform.Density(a).ShouldBe(0.2);
        uniform.Density(b).ShouldBe(0.2);
        uniform.Density(Math.BitDecrement(a)).ShouldBe(0.0);
        uniform.Density(Math.BitIncrement(b)).ShouldBe(0.0);
        uniform.Mean.ShouldBe(0.5);
        uniform.Variance.ShouldBe(25.0 / 12.0, 1e-15);
        Should.Throw<ArgumentOutOfRangeException>(() => uniform.FromUniform(0.0)).ParamName.ShouldBe("u");
        Should.Throw<ArgumentOutOfRangeException>(() => uniform.Density(double.NaN)).ParamName.ShouldBe("x");
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-10.0, 10.0)]
    [InlineData(0.1, 0.11)]
    public void Uniform_BinRange_IsTheSupportWithZeroOutsideProbability(double a, double b)
    {
        var uniform = new UniformDistribution(a, b);

        uniform.BinRange.ShouldBe((a, b));
        uniform.BelowRangeProbability.ShouldBe(0.0);
        uniform.AboveRangeProbability.ShouldBe(0.0);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.1)]
    [InlineData(2.5)]
    [InlineData(5.0)]
    public void Exponential_FromUniform_IsMinusLogOneMinusUOverRate(double rate)
    {
        var exponential = new ExponentialDistribution(rate);

        foreach (var u in Uniforms)
        {
            var e = -Math.Log(1.0 - u);
            exponential.FromUniform(u).ShouldBe(e / rate, $"u = {u:R}");
        }

        // ln 2 / rate at the median.
        exponential.FromUniform(0.5).ShouldBe(0.69314718055994530942 / rate, Relative(0.69314718055994530942 / rate));
        Should.Throw<ArgumentOutOfRangeException>(() => exponential.FromUniform(1.0)).ParamName.ShouldBe("u");
    }

    [Fact]
    public void Exponential_DensityMeanVariance_MatchClosedForms()
    {
        var exponential = new ExponentialDistribution(2.5);

        exponential.Density(0.7).ShouldBe(ExponentialDensityAt07, Relative(ExponentialDensityAt07));
        exponential.Density(0.0).ShouldBe(2.5);
        exponential.Density(-1e-300).ShouldBe(0.0);
        exponential.Density(-1.0).ShouldBe(0.0);
        exponential.Mean.ShouldBe(0.4);
        exponential.Variance.ShouldBe(0.16, 1e-15);
        Should.Throw<ArgumentOutOfRangeException>(() => exponential.Density(double.NaN)).ParamName.ShouldBe("x");
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.1)]
    [InlineData(2.5)]
    public void Exponential_BinRange_StartsAtZeroWithUpperQuantile(double rate)
    {
        var exponential = new ExponentialDistribution(rate);
        var expectedUpper = MinusLogOneInAThousand / rate;

        exponential.BinRange.Lower.ShouldBe(0.0);
        exponential.BinRange.Upper.ShouldBe(expectedUpper, Relative(expectedUpper));
        exponential.BinRange.Upper.ShouldBe(-Math.Log(0.001) / rate);
        exponential.BelowRangeProbability.ShouldBe(0.0);
        exponential.AboveRangeProbability.ShouldBe(0.001);
    }

    [Fact]
    public void Constructors_InvalidArguments_Throw()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(double.NaN, 1.0)).ParamName.ShouldBe("mu");
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(double.PositiveInfinity, 1.0)).ParamName.ShouldBe("mu");
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(0.0, 0.0)).ParamName.ShouldBe("sigma");
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(0.0, -1.0)).ParamName.ShouldBe("sigma");
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(0.0, double.NaN)).ParamName.ShouldBe("sigma");
        Should.Throw<ArgumentOutOfRangeException>(() => new NormalDistribution(0.0, double.PositiveInfinity)).ParamName.ShouldBe("sigma");

        Should.Throw<ArgumentOutOfRangeException>(() => new UniformDistribution(double.NaN, 1.0)).ParamName.ShouldBe("a");
        Should.Throw<ArgumentOutOfRangeException>(() => new UniformDistribution(double.NegativeInfinity, 1.0)).ParamName.ShouldBe("a");
        Should.Throw<ArgumentOutOfRangeException>(() => new UniformDistribution(0.0, double.NaN)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentOutOfRangeException>(() => new UniformDistribution(0.0, double.PositiveInfinity)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentException>(() => new UniformDistribution(1.0, 1.0)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentException>(() => new UniformDistribution(1.0, 0.0)).ParamName.ShouldBe("b");
        Should.Throw<ArgumentException>(() => new UniformDistribution(-double.MaxValue, double.MaxValue)).ParamName.ShouldBe("b");

        Should.Throw<ArgumentOutOfRangeException>(() => new ExponentialDistribution(0.0)).ParamName.ShouldBe("rate");
        Should.Throw<ArgumentOutOfRangeException>(() => new ExponentialDistribution(-1.0)).ParamName.ShouldBe("rate");
        Should.Throw<ArgumentOutOfRangeException>(() => new ExponentialDistribution(double.NaN)).ParamName.ShouldBe("rate");
        Should.Throw<ArgumentOutOfRangeException>(() => new ExponentialDistribution(double.PositiveInfinity)).ParamName.ShouldBe("rate");
    }

    // Relative 1e-12, absolute 1e-12 near zero (Q-003 tolerances).
    private static double Relative(double expected) => Math.Abs(expected) >= 1e-3 ? 1e-12 * Math.Abs(expected) : 1e-12;
}
