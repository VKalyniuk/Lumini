namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class RunningStatisticsTests
{
    // Relative 1e-12, or absolute 1e-12 near zero (spec Q-003, Acceptance).
    private const double Tolerance = 1e-12;

    [Fact]
    public void Mean_NoObservation_IsUndefinedNeedingOne()
    {
        var statistics = new RunningStatistics();

        statistics.Count.ShouldBe(0);
        statistics.Mean.IsDefined.ShouldBeFalse();
        statistics.Mean.Reason.ShouldBe(new NeedsAtLeastObservations(1));
        statistics.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
        statistics.StandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void Variance_OneObservation_IsUndefinedNeedingTwo()
    {
        var statistics = new RunningStatistics();
        statistics.Add(3.5);

        statistics.Count.ShouldBe(1);
        statistics.Mean.Value.ShouldBe(3.5);
        statistics.Variance.IsDefined.ShouldBeFalse();
        statistics.Variance.Reason.ShouldBe(new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void StandardDeviation_OneObservation_IsUndefinedNeedingTwo()
    {
        var statistics = new RunningStatistics();
        statistics.Add(3.5);

        statistics.StandardDeviation.IsDefined.ShouldBeFalse();
        statistics.StandardDeviation.Reason.ShouldBe(new NeedsAtLeastObservations(2));
    }

    [Fact]
    public void MeanAndVariance_OneTwoFour_AreSevenThirdsToRelative1e12()
    {
        var statistics = new RunningStatistics();
        statistics.Add(1);
        statistics.Add(2);
        statistics.Add(4);

        statistics.Count.ShouldBe(3);
        ShouldBeClose(statistics.Mean.Value, 7.0 / 3.0);
        ShouldBeClose(statistics.Variance.Value, 7.0 / 3.0);
        ShouldBeClose(statistics.StandardDeviation.Value, Math.Sqrt(7.0 / 3.0));
    }

    [Fact]
    public void Variance_ConstantValues_IsZero()
    {
        var statistics = new RunningStatistics();
        for (var i = 0; i < 5; i++)
        {
            statistics.Add(0.1);
        }

        ShouldBeClose(statistics.Mean.Value, 0.1);
        ShouldBeClose(statistics.Variance.Value, 0.0);
        ShouldBeClose(statistics.StandardDeviation.Value, 0.0);
    }

    [Fact]
    public void Variance_LargeOffset_MatchesTwoPassResultToRelative1e12()
    {
        double[] values = [1e9 + 4, 1e9 + 7, 1e9 + 13, 1e9 + 16];
        var statistics = new RunningStatistics();
        foreach (var x in values)
        {
            statistics.Add(x);
        }

        var mean = 0.0;
        foreach (var x in values)
        {
            mean += x;
        }

        mean /= values.Length;
        var sumOfSquares = 0.0;
        foreach (var x in values)
        {
            sumOfSquares += (x - mean) * (x - mean);
        }

        var twoPassVariance = sumOfSquares / (values.Length - 1);

        twoPassVariance.ShouldBe(30.0);
        ShouldBeClose(statistics.Mean.Value, mean);
        ShouldBeClose(statistics.Variance.Value, twoPassVariance);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Add_NaNOrInfinity_Throws(double x)
    {
        var statistics = new RunningStatistics();
        statistics.Add(1);

        Should.Throw<ArgumentOutOfRangeException>(() => statistics.Add(x));

        statistics.Count.ShouldBe(1);
        statistics.Mean.Value.ShouldBe(1);
    }

    [Fact]
    public void Copy_ContinuesBitIdenticalToOriginal()
    {
        var original = new RunningStatistics();
        foreach (var x in new[] { 0.1, 2.7, -3.3, 1e-9, 42.0 })
        {
            original.Add(x);
        }

        var copy = original.Copy();
        foreach (var x in new[] { 5.5, -0.7, 3.14159 })
        {
            original.Add(x);
            copy.Add(x);
        }

        copy.Count.ShouldBe(original.Count);
        Bits(copy.Mean.Value).ShouldBe(Bits(original.Mean.Value));
        Bits(copy.Variance.Value).ShouldBe(Bits(original.Variance.Value));
        Bits(copy.StandardDeviation.Value).ShouldBe(Bits(original.StandardDeviation.Value));

        // Independent: adding to the copy leaves the original unchanged.
        var meanBefore = Bits(original.Mean.Value);
        copy.Add(1000);
        original.Count.ShouldBe(8);
        Bits(original.Mean.Value).ShouldBe(meanBefore);
    }

    private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

    private static void ShouldBeClose(double actual, double expected) =>
        Math.Abs(actual - expected).ShouldBeLessThanOrEqualTo(Math.Max(Tolerance * Math.Abs(expected), Tolerance));
}
