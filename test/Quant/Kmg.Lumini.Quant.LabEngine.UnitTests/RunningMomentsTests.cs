namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class RunningMomentsTests
{
    // Relative 1e-12, or absolute 1e-12 near zero (spec Q-003, Acceptance).
    private const double Tolerance = 1e-12;

    private static readonly double[] Sample = [0.1, 2.7, -3.3, 1e-9, 42.0, 5.5, -0.7, 3.14159, 17.25, -11.0];

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Add_NonFinite_Throws(double x)
    {
        var moments = new RunningMoments();
        moments.Add(1);

        Should.Throw<ArgumentOutOfRangeException>(() => moments.Add(x));

        moments.Count.ShouldBe(1);
        moments.Mean.Value.ShouldBe(1);
    }

    [Fact]
    public void Mean_IsBitwiseRunningStatisticsMean()
    {
        var moments = new RunningMoments();
        var statistics = new RunningStatistics();
        foreach (var x in Sample)
        {
            moments.Add(x);
            statistics.Add(x);

            Bits(moments.Mean.Value).ShouldBe(Bits(statistics.Mean.Value));
        }

        moments.Count.ShouldBe(statistics.Count);
    }

    [Fact]
    public void Variance_EqualsRunningStatisticsWithinTolerance()
    {
        var moments = new RunningMoments();
        var statistics = new RunningStatistics();
        foreach (var x in Sample)
        {
            moments.Add(x);
            statistics.Add(x);
        }

        ShouldBeClose(moments.Variance.Value, statistics.Variance.Value);
        ShouldBeClose(moments.StandardDeviation.Value, statistics.StandardDeviation.Value);
    }

    [Fact]
    public void Skewness_KnownSample_IsAdjustedFisherPearsonG1()
    {
        var moments = Of(Sample);

        // Two-pass reference: g1 = m3 / m2^1.5 with population central moments, then
        // G1 = g1 * sqrt(n (n - 1)) / (n - 2).
        var (n, m2, m3, _) = TwoPassCentralMoments(Sample);
        var g1 = m3 / Math.Pow(m2, 1.5);
        var expected = g1 * Math.Sqrt(n * (n - 1)) / (n - 2);

        ShouldBeClose(moments.Skewness.Value, expected);
    }

    [Fact]
    public void ExcessKurtosis_KnownSample_IsAdjustedG2()
    {
        var moments = Of(Sample);

        // Two-pass reference: g2 = m4 / m2^2 - 3 with population central moments, then
        // G2 = (n - 1) / ((n - 2)(n - 3)) * ((n + 1) g2 + 6).
        var (n, m2, _, m4) = TwoPassCentralMoments(Sample);
        var g2 = m4 / (m2 * m2) - 3;
        var expected = (n - 1) / ((n - 2) * (n - 3)) * ((n + 1) * g2 + 6);

        ShouldBeClose(moments.ExcessKurtosis.Value, expected);
    }

    [Fact]
    public void Estimates_BelowTheirCounts_AreUndefinedNeedingOneTwoThreeFour()
    {
        var moments = new RunningMoments();

        moments.Count.ShouldBe(0);
        moments.Mean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        moments.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        moments.StandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        moments.Skewness.Reason.ShouldBe(new NeedsAtLeastObservations(3));
        moments.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));

        moments.Add(1);
        moments.Mean.IsDefined.ShouldBeTrue();
        moments.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        moments.StandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        moments.Skewness.Reason.ShouldBe(new NeedsAtLeastObservations(3));
        moments.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));

        moments.Add(2);
        moments.Variance.IsDefined.ShouldBeTrue();
        moments.StandardDeviation.IsDefined.ShouldBeTrue();
        moments.Skewness.Reason.ShouldBe(new NeedsAtLeastObservations(3));
        moments.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));

        moments.Add(4);
        moments.Skewness.IsDefined.ShouldBeTrue();
        moments.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));

        moments.Add(8);
        moments.ExcessKurtosis.IsDefined.ShouldBeTrue();
    }

    [Fact]
    public void SkewnessAndKurtosis_AllValuesEqual_AreUndefinedNoSpread()
    {
        var moments = Of([0.1, 0.1, 0.1, 0.1, 0.1]);

        moments.Skewness.IsDefined.ShouldBeFalse();
        moments.Skewness.Reason.ShouldBe(new NoSpread());
        moments.ExcessKurtosis.IsDefined.ShouldBeFalse();
        moments.ExcessKurtosis.Reason.ShouldBe(new NoSpread());

        // The standard deviation is then 0, defined.
        moments.Variance.Value.ShouldBe(0.0);
        moments.StandardDeviation.Value.ShouldBe(0.0);
    }

    [Fact]
    public void SkewnessAndKurtosis_BelowCountAndNoSpread_CountReasonWins()
    {
        var two = Of([2.5, 2.5]);
        two.Skewness.Reason.ShouldBe(new NeedsAtLeastObservations(3));
        two.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));

        var three = Of([2.5, 2.5, 2.5]);
        three.Skewness.Reason.ShouldBe(new NoSpread());
        three.ExcessKurtosis.Reason.ShouldBe(new NeedsAtLeastObservations(4));
    }

    [Fact]
    public void Copy_IsIndependent()
    {
        var original = Of([0.1, 2.7, -3.3, 1e-9, 42.0]);

        var copy = original.Copy();
        foreach (var x in new[] { 5.5, -0.7, 3.14159 })
        {
            original.Add(x);
            copy.Add(x);
        }

        copy.Count.ShouldBe(original.Count);
        Bits(copy.Mean.Value).ShouldBe(Bits(original.Mean.Value));
        Bits(copy.Variance.Value).ShouldBe(Bits(original.Variance.Value));
        Bits(copy.Skewness.Value).ShouldBe(Bits(original.Skewness.Value));
        Bits(copy.ExcessKurtosis.Value).ShouldBe(Bits(original.ExcessKurtosis.Value));

        // Independent: adding to the copy leaves the original unchanged.
        var meanBefore = Bits(original.Mean.Value);
        var skewnessBefore = Bits(original.Skewness.Value);
        var kurtosisBefore = Bits(original.ExcessKurtosis.Value);
        copy.Add(1000);
        original.Count.ShouldBe(8);
        Bits(original.Mean.Value).ShouldBe(meanBefore);
        Bits(original.Skewness.Value).ShouldBe(skewnessBefore);
        Bits(original.ExcessKurtosis.Value).ShouldBe(kurtosisBefore);
    }

    private static RunningMoments Of(double[] values)
    {
        var moments = new RunningMoments();
        foreach (var x in values)
        {
            moments.Add(x);
        }

        return moments;
    }

    // Population central moments m_p = sum((x - mean)^p) / n, by two passes.
    private static (double N, double M2, double M3, double M4) TwoPassCentralMoments(double[] values)
    {
        double n = values.Length;
        var mean = values.Sum() / n;
        double s2 = 0, s3 = 0, s4 = 0;
        foreach (var x in values)
        {
            var d = x - mean;
            s2 += d * d;
            s3 += d * d * d;
            s4 += d * d * d * d;
        }

        return (n, s2 / n, s3 / n, s4 / n);
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private static void ShouldBeClose(double actual, double expected) =>
        Math.Abs(actual - expected).ShouldBeLessThanOrEqualTo(Math.Max(Tolerance * Math.Abs(expected), Tolerance));
}
