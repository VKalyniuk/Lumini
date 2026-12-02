namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class BinomialTests
{
    // LAB01's catalogue default Bin(20, 0.3).
    private const int DefaultTrials = 20;
    private const double DefaultProbability = 0.3;

    private const int StatisticalDraws = 100_000;

    // Engine uniforms for the statistical checks: LAB01's observation stream at the default seed.
    private static readonly ulong StreamBase = StreamKey.Base(Seed.Default, "lab01", "obs");

    [Theory]
    [InlineData(20, 0.3)]
    [InlineData(1, 0.5)]
    [InlineData(37, 0.9)]
    [InlineData(200, 0.5)]
    [InlineData(200, 0.01)]
    [InlineData(200, 0.3)]
    public void InverseCdf_EveryU_ReturnsSmallestValueWithCdfAtLeastU(int trials, double probability)
    {
        var binomial = new Binomial(trials, probability);
        var reference = DiscreteReference.BinomialCdf(trials, probability);

        var checkedCount = DiscreteReference.AssertSmallestValueWithCdfAtLeastU(binomial.InverseCdf, reference);

        checkedCount.ShouldBeGreaterThan(19_000);
    }

    [Theory]
    [InlineData(20, 0.3)]
    [InlineData(200, 0.5)]
    public void InverseCdf_UOnCdfStep_ReturnsThatValue(int trials, double probability)
    {
        var binomial = new Binomial(trials, probability);

        var checkedCount = DiscreteReference.AssertStepProperty(binomial.InverseCdf, binomial.TableCdf, trials);

        checkedCount.ShouldBeGreaterThan(trials / 4);
    }

    [Fact]
    public void InverseCdf_ZeroTrials_AlwaysReturnsZero()
    {
        var binomial = new Binomial(0, 0.3);

        foreach (var u in EdgeAndEngineUniforms())
        {
            binomial.InverseCdf(u).ShouldBe(0);
        }
    }

    [Fact]
    public void InverseCdf_ProbabilityZero_AlwaysReturnsZero()
    {
        var binomial = new Binomial(50, 0.0);

        foreach (var u in EdgeAndEngineUniforms())
        {
            binomial.InverseCdf(u).ShouldBe(0);
        }
    }

    [Fact]
    public void InverseCdf_ProbabilityOne_AlwaysReturnsTrials()
    {
        var binomial = new Binomial(50, 1.0);

        foreach (var u in EdgeAndEngineUniforms())
        {
            binomial.InverseCdf(u).ShouldBe(50);
        }
    }

    [Theory]
    [InlineData(20, 0.3)]
    [InlineData(200, 0.01)]
    [InlineData(100_000, 0.5)]
    public void InverseCdf_IncreasingU_IsNonDecreasing(int trials, double probability)
    {
        var binomial = new Binomial(trials, probability);
        var us = EdgeAndEngineUniforms().Order().ToArray();

        var previous = binomial.InverseCdf(us[0]);
        foreach (var u in us.Skip(1))
        {
            var current = binomial.InverseCdf(u);
            current.ShouldBeGreaterThanOrEqualTo(previous, $"u = {u:R}");
            previous = current;
        }

        previous.ShouldBeLessThanOrEqualTo(trials);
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
        foreach (var binomial in new[] { new Binomial(20, 0.3), new Binomial(0, 0.3), new Binomial(20, 1.0) })
        {
            Should.Throw<ArgumentOutOfRangeException>(() => binomial.InverseCdf(u)).ParamName.ShouldBe("u");
        }
    }

    [Fact]
    public void InverseCdf_ManyEngineUniforms_MeanAndVarianceWithinFourStandardErrors()
    {
        var binomial = new Binomial(DefaultTrials, DefaultProbability);

        AssertMoments(binomial, DefaultTrials, DefaultProbability, StreamKey.Item(StreamBase, 1));
    }

    [Fact]
    public void InverseCdf_AtEngineLimit_MeanAndVarianceWithinFourStandardErrors()
    {
        const int trials = 100_000;
        const double probability = 0.5;
        var binomial = new Binomial(trials, probability);

        AssertMoments(binomial, trials, probability, StreamKey.Item(StreamBase, 2));
    }

    [Theory]
    [InlineData(20, 0.3)]
    [InlineData(1, 0.5)]
    [InlineData(200, 0.5)]
    [InlineData(200, 0.01)]
    public void DisplayRange_Defaults_CoversAtLeast999PerMilleOfMass(int trials, double probability)
    {
        var (lower, upper) = new Binomial(trials, probability).DisplayRange;
        var reference = DiscreteReference.BinomialCdf(trials, probability);

        var (below, above) = DiscreteReference.Tails(reference, lower, upper);

        lower.ShouldBeLessThanOrEqualTo(upper);
        below.ShouldBeLessThanOrEqualTo(0.0005 + 1e-12);
        above.ShouldBeLessThanOrEqualTo(0.0005 + 1e-12);
        (1.0 - below - above).ShouldBeGreaterThanOrEqualTo(0.999 - 1e-12);
    }

    [Theory]
    [InlineData(50, 0.0, 0)]
    [InlineData(50, 1.0, 50)]
    [InlineData(100_000, 1.0, 100_000)]
    public void DisplayRange_Degenerate_IsSingleValue(int trials, double probability, int value)
    {
        new Binomial(trials, probability).DisplayRange.ShouldBe((value, value));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.3)]
    [InlineData(1.0)]
    public void DisplayRange_ZeroTrials_IsZeroZero(double probability)
    {
        new Binomial(0, probability).DisplayRange.ShouldBe((0, 0));
    }

    [Theory]
    [InlineData(-1, 0.5, "trials")]
    [InlineData(int.MinValue, 0.5, "trials")]
    [InlineData(100_001, 0.5, "trials")]
    [InlineData(int.MaxValue, 0.5, "trials")]
    [InlineData(10, -1e-300, "probability")]
    [InlineData(10, 1.0000000000000002, "probability")]
    [InlineData(10, double.NaN, "probability")]
    [InlineData(10, double.PositiveInfinity, "probability")]
    [InlineData(10, double.NegativeInfinity, "probability")]
    public void Constructor_OutOfRangeArguments_Throw(int trials, double probability, string paramName)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => new Binomial(trials, probability)).ParamName.ShouldBe(paramName);
    }

    private static void AssertMoments(Binomial binomial, int trials, double probability, ulong itemKey)
    {
        // Bin(m, p): mean mp, variance mpq, fourth central moment mpq(1 + 3(m - 2)pq).
        var pq = probability * (1.0 - probability);
        var variance = trials * pq;
        var fourth = variance * (1.0 + 3.0 * (trials - 2) * pq);

        DiscreteReference.AssertMeanAndVarianceWithinFourStandardErrors(
            binomial.InverseCdf, itemKey, StatisticalDraws, trials * probability, variance, fourth);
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

        var generator = new Xoshiro256StarStar(StreamKey.Item(StreamBase, 3));
        for (var i = 0; i < 10_000; i++)
        {
            yield return generator.NextUniform();
        }
    }
}
