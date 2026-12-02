namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class PoissonTests
{
    // LAB01's catalogue default Pois(4).
    private const double DefaultRate = 4.0;

    private const int StatisticalDraws = 100_000;

    // Engine uniforms for the statistical checks: LAB01's observation stream at the default seed.
    private static readonly ulong StreamBase = StreamKey.Base(Seed.Default, "lab01", "obs");

    [Theory]
    [InlineData(4.0)]
    [InlineData(0.1)]
    [InlineData(1.0)]
    [InlineData(7.5)]
    [InlineData(50.0)]
    public void InverseCdf_EveryU_ReturnsSmallestValueWithCdfAtLeastU(double rate)
    {
        var poisson = new Poisson(rate);
        var reference = DiscreteReference.PoissonCdf(rate, poisson.TableMax + 10);

        var checkedCount = DiscreteReference.AssertSmallestValueWithCdfAtLeastU(poisson.InverseCdf, reference);

        checkedCount.ShouldBeGreaterThan(19_000);
    }

    [Theory]
    [InlineData(4.0)]
    [InlineData(50.0)]
    public void InverseCdf_UOnCdfStep_ReturnsThatValue(double rate)
    {
        var poisson = new Poisson(rate);

        var checkedCount = DiscreteReference.AssertStepProperty(poisson.InverseCdf, poisson.TableCdf, poisson.TableMax);

        checkedCount.ShouldBeGreaterThan((int)rate);
    }

    [Theory]
    [InlineData(1e-300)]
    [InlineData(0.1)]
    [InlineData(4.0)]
    [InlineData(50.0)]
    [InlineData(1234.5)]
    [InlineData(100_000.0)]
    public void InverseCdf_LargestEngineUniform_ReturnsValueInTableWithCdfAtLeastUOrLast(double rate)
    {
        var poisson = new Poisson(rate);
        var u = Uniform.FromBits(ulong.MaxValue);

        var x = poisson.InverseCdf(u);

        x.ShouldBeInRange(0, poisson.TableMax);
        (poisson.TableCdf(x) >= u || x == poisson.TableMax).ShouldBeTrue();
        if (x > 0)
        {
            poisson.TableCdf(x - 1).ShouldBeLessThan(u);
        }

        // The table ends at the first x above the mode with pmf(x) < 2^-60.
        poisson.TableMax.ShouldBeGreaterThan((int)Math.Floor(rate));
    }

    [Theory]
    [InlineData(4.0)]
    [InlineData(0.1)]
    [InlineData(100_000.0)]
    public void InverseCdf_IncreasingU_IsNonDecreasing(double rate)
    {
        var poisson = new Poisson(rate);
        var us = EdgeAndEngineUniforms().Order().ToArray();

        var previous = poisson.InverseCdf(us[0]);
        foreach (var u in us.Skip(1))
        {
            var current = poisson.InverseCdf(u);
            current.ShouldBeGreaterThanOrEqualTo(previous, $"u = {u:R}");
            previous = current;
        }

        previous.ShouldBeLessThanOrEqualTo(poisson.TableMax);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0.0)]
    [InlineData(1.0)]
    [InlineData(-1e-300)]
    [InlineData(1.0000000000000002)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InverseCdf_UOutsideOpenIntervalOrNaN_Throws(double u)
    {
        var poisson = new Poisson(DefaultRate);

        Should.Throw<ArgumentOutOfRangeException>(() => poisson.InverseCdf(u)).ParamName.ShouldBe("u");
    }

    [Fact]
    public void InverseCdf_ManyEngineUniforms_MeanAndVarianceWithinFourStandardErrors()
    {
        AssertMoments(new Poisson(DefaultRate), DefaultRate, StreamKey.Item(StreamBase, 4));
    }

    [Fact]
    public void InverseCdf_AtEngineLimit_MeanAndVarianceWithinFourStandardErrors()
    {
        const double rate = 100_000.0;

        AssertMoments(new Poisson(rate), rate, StreamKey.Item(StreamBase, 5));
    }

    [Theory]
    [InlineData(4.0)]
    [InlineData(0.1)]
    [InlineData(1.0)]
    [InlineData(50.0)]
    public void DisplayRange_Defaults_CoversAtLeast999PerMilleOfMass(double rate)
    {
        var poisson = new Poisson(rate);
        var (lower, upper) = poisson.DisplayRange;
        var reference = DiscreteReference.PoissonCdf(rate, poisson.TableMax + 10);

        var (below, above) = DiscreteReference.Tails(reference, lower, upper);

        lower.ShouldBeLessThanOrEqualTo(upper);
        below.ShouldBeLessThanOrEqualTo(0.0005 + 1e-12);
        above.ShouldBeLessThanOrEqualTo(0.0005 + 1e-12);
        (1.0 - below - above).ShouldBeGreaterThanOrEqualTo(0.999 - 1e-12);
    }

    [Theory]
    [InlineData(1e-300)]
    [InlineData(0.1)]
    [InlineData(4.0)]
    public void DisplayRange_SmallRate_StartsAtZero(double rate)
    {
        // F(0) = exp(-rate) >= 0.0005 for every rate up to ln 2000 (about 7.6).
        new Poisson(rate).DisplayRange.Lower.ShouldBe(0);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(100_000.00000000001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_OutOfRangeArguments_Throw(double rate)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new Poisson(rate)).ParamName.ShouldBe("rate");
    }

    private static void AssertMoments(Poisson poisson, double rate, ulong itemKey)
    {
        // Pois(rate): mean and variance rate, fourth central moment rate(1 + 3 rate).
        DiscreteReference.AssertMeanAndVarianceWithinFourStandardErrors(
            poisson.InverseCdf, itemKey, StatisticalDraws, rate, rate, rate * (1.0 + 3.0 * rate));
    }

    private static IEnumerable<double> EdgeAndEngineUniforms()
    {
        yield return Uniform.FromBits(0);
        yield return Uniform.FromBits(ulong.MaxValue);
        yield return double.Epsilon;
        yield return Math.BitDecrement(1.0);
        yield return 0.0005;
        yield return 0.5;
        yield return 0.9995;

        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamBase, 6));
        for (var i = 0; i < 10_000; i++)
        {
            yield return generator.NextUniform();
        }
    }
}
