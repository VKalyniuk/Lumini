namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class ContinuousHistogramTests
{
    // Frequencies, densities and shares sum to 1 within rounding (spec Q-003, Engine v1 item 11).
    private const double Tolerance = 1e-12;

    public static TheoryData<double, double, int> AwkwardRanges => new()
    {
        { 0.0, 1.0, 10 },
        { 0.1, 0.7, 7 },
        { -3.0, 3.0, 30 },
        { -0.3, 0.9, 13 },
        { 1e-3, 2.7e-3, 17 },
        { -1e6, 1e6, 9_999 },
    };

    [Theory]
    [MemberData(nameof(AwkwardRanges))]
    public void Edge_FirstAndLast_AreLowerAndUpperExactly(double lower, double upper, int binCount)
    {
        var histogram = new ContinuousHistogram(lower, upper, binCount);

        histogram.Edge(0).ShouldBe(lower);
        histogram.Edge(binCount).ShouldBe(upper);
        for (var i = 0; i < binCount; i++)
        {
            histogram.Edge(i + 1).ShouldBeGreaterThan(histogram.Edge(i));
        }
    }

    [Theory]
    [MemberData(nameof(AwkwardRanges))]
    public void Add_ValueOnInnerEdge_GoesToUpperBin(double lower, double upper, int binCount)
    {
        var histogram = new ContinuousHistogram(lower, upper, binCount);

        for (var i = 1; i < binCount; i++)
        {
            histogram.Add(histogram.Edge(i));
            histogram.Counts[i].ShouldBe(1, $"edge {i}");
            histogram.Counts[i - 1].ShouldBe(i == 1 ? 0 : 1, $"edge {i}");
        }

        histogram.Total.ShouldBe(binCount - 1);
    }

    [Fact]
    public void Add_ValueOnLowestEdge_GoesToFirstBin()
    {
        var histogram = new ContinuousHistogram(0.1, 0.7, 7);

        histogram.Add(0.1);

        histogram.Counts[0].ShouldBe(1);
        histogram.Below.ShouldBe(0);
        histogram.Total.ShouldBe(1);
    }

    [Fact]
    public void Add_ValueEqualToUpperOnAwkwardRange_GoesToLastBin()
    {
        var histogram = new ContinuousHistogram(0.1, 0.7, 7);

        histogram.Add(0.7);

        histogram.Counts[6].ShouldBe(1);
        histogram.Above.ShouldBe(0);
        histogram.Total.ShouldBe(1);
    }

    [Fact]
    public void Add_BelowOrAboveRange_CountsInBelowOrAbove()
    {
        var histogram = new ContinuousHistogram(0.1, 0.7, 7);

        histogram.Add(Math.BitDecrement(0.1));
        histogram.Add(-5);
        histogram.Add(Math.BitIncrement(0.7));

        histogram.Below.ShouldBe(2);
        histogram.Above.ShouldBe(1);
        histogram.Counts.ToArray().Sum().ShouldBe(0);
        histogram.Total.ShouldBe(3);
    }

    [Fact]
    public void Add_Infinity_CountsInBelowOrAbove()
    {
        var histogram = new ContinuousHistogram(-1, 1, 4);

        histogram.Add(double.NegativeInfinity);
        histogram.Add(double.PositiveInfinity);
        histogram.Add(double.PositiveInfinity);

        histogram.Below.ShouldBe(1);
        histogram.Above.ShouldBe(2);
        histogram.Total.ShouldBe(3);
    }

    [Fact]
    public void Add_NaN_Throws()
    {
        var histogram = new ContinuousHistogram(-1, 1, 4);

        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Add(double.NaN));
        histogram.Total.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(AwkwardRanges))]
    public void IndexOf_EdgesAndOutside_MatchAdd(double lower, double upper, int binCount)
    {
        var histogram = new ContinuousHistogram(lower, upper, binCount);
        var values = new List<double>
        {
            double.NegativeInfinity, Math.BitDecrement(lower), lower, upper, Math.BitIncrement(upper),
            double.PositiveInfinity, Math.BitDecrement(upper),
        };
        for (var i = 1; i < binCount; i++)
        {
            values.Add(histogram.Edge(i));
            values.Add(Math.BitDecrement(histogram.Edge(i)));
        }

        foreach (var x in values)
        {
            var index = histogram.IndexOf(x);
            var counts = histogram.Counts.ToArray();
            var below = histogram.Below;
            var above = histogram.Above;

            histogram.Add(x);

            // IndexOf names the cell Add counted in: -1 below, a bin, binCount above.
            if (index == -1)
            {
                histogram.Below.ShouldBe(below + 1, $"x {x:R}");
            }
            else if (index == binCount)
            {
                histogram.Above.ShouldBe(above + 1, $"x {x:R}");
            }
            else
            {
                index.ShouldBeInRange(0, binCount - 1, $"x {x:R}");
                histogram.Counts[index].ShouldBe(counts[index] + 1, $"x {x:R}");
            }
        }

        // The stated cells: an inner edge to the upper bin, upper to the last bin, outside to -1 or n.
        histogram.IndexOf(Math.BitDecrement(lower)).ShouldBe(-1);
        histogram.IndexOf(double.NegativeInfinity).ShouldBe(-1);
        histogram.IndexOf(lower).ShouldBe(0);
        for (var i = 1; i < binCount; i++)
        {
            histogram.IndexOf(histogram.Edge(i)).ShouldBe(i, $"edge {i}");
        }

        histogram.IndexOf(upper).ShouldBe(binCount - 1);
        histogram.IndexOf(Math.BitIncrement(upper)).ShouldBe(binCount);
        histogram.IndexOf(double.PositiveInfinity).ShouldBe(binCount);

        // IndexOf counts nothing.
        var total = histogram.Total;
        histogram.IndexOf(lower);
        histogram.Total.ShouldBe(total);
    }

    [Fact]
    public void IndexOf_NaN_Throws()
    {
        var histogram = new ContinuousHistogram(-4, 4, 40);

        Should.Throw<ArgumentOutOfRangeException>(() => histogram.IndexOf(double.NaN)).ParamName.ShouldBe("x");
        histogram.Total.ShouldBe(0);
    }

    [Fact]
    public void Total_EqualsBinsPlusBelowPlusAbove()
    {
        // Values far from every edge (0.5 apart, edges at whole numbers), so the counts are exact.
        var histogram = new ContinuousHistogram(-2, 2, 4);
        double[] values = [-3.5, -1.5, -0.5, -0.5, 0.5, 1.5, 1.5, 1.5, 2.5, 7.5];
        foreach (var x in values)
        {
            histogram.Add(x);
        }

        histogram.Counts.ToArray().ShouldBe([1L, 2L, 1L, 3L]);
        histogram.Below.ShouldBe(1);
        histogram.Above.ShouldBe(2);
        histogram.Total.ShouldBe(histogram.Counts.ToArray().Sum() + histogram.Below + histogram.Above);
        histogram.Total.ShouldBe(values.Length);
    }

    [Fact]
    public void Frequencies_PlusShares_SumToOneWithin1e12()
    {
        var histogram = FilledWithNormals(new ContinuousHistogram(-2, 2.5, 37), 10_000);

        var sum = histogram.BelowShare.Value + histogram.AboveShare.Value;
        for (var i = 0; i < histogram.Counts.Length; i++)
        {
            sum += histogram.Frequency(i).Value;
        }

        histogram.Below.ShouldBeGreaterThan(0);
        histogram.Above.ShouldBeGreaterThan(0);
        Math.Abs(sum - 1).ShouldBeLessThanOrEqualTo(Tolerance);
    }

    [Fact]
    public void Densities_TimesWidths_PlusShares_SumToOneWithin1e12()
    {
        var histogram = FilledWithNormals(new ContinuousHistogram(-2, 2.5, 37), 10_000);

        var sum = histogram.BelowShare.Value + histogram.AboveShare.Value;
        for (var i = 0; i < histogram.Counts.Length; i++)
        {
            sum += histogram.Density(i).Value * (histogram.Edge(i + 1) - histogram.Edge(i));
        }

        Math.Abs(sum - 1).ShouldBeLessThanOrEqualTo(Tolerance);
    }

    [Fact]
    public void FrequencyDensityAndShares_NoObservation_AreUndefinedNeedingOne()
    {
        var histogram = new ContinuousHistogram(0, 1, 3);
        var needsOne = new NeedsAtLeastObservations(1);

        histogram.Total.ShouldBe(0);
        for (var i = 0; i < 3; i++)
        {
            histogram.Frequency(i).IsDefined.ShouldBeFalse();
            histogram.Frequency(i).Reason.ShouldBe(needsOne);
            histogram.Density(i).IsDefined.ShouldBeFalse();
            histogram.Density(i).Reason.ShouldBe(needsOne);
        }

        histogram.BelowShare.Reason.ShouldBe(needsOne);
        histogram.AboveShare.Reason.ShouldBe(needsOne);
    }

    [Fact]
    public void EdgeFrequencyOrDensity_IndexOutOfRange_Throws()
    {
        var histogram = new ContinuousHistogram(0, 1, 3);
        histogram.Add(0.5);

        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Edge(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Edge(4));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Frequency(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Frequency(3));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Density(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Density(3));
        histogram.Edge(3).ShouldBe(1);
        histogram.Frequency(2).Value.ShouldBe(0);
    }

    [Theory]
    [InlineData(1.0, 1.0, 5)]
    [InlineData(2.0, 1.0, 5)]
    [InlineData(double.NaN, 1.0, 5)]
    [InlineData(0.0, double.NaN, 5)]
    [InlineData(double.NegativeInfinity, 1.0, 5)]
    [InlineData(0.0, double.PositiveInfinity, 5)]
    [InlineData(0.0, 1.0, 0)]
    [InlineData(0.0, 1.0, -1)]
    [InlineData(0.0, 1.0, 10_001)]
    public void Constructor_InvalidRangeOrBinCount_Throws(double lower, double upper, int binCount)
    {
        Should.Throw<ArgumentException>(() => new ContinuousHistogram(lower, upper, binCount));
    }

    [Fact]
    public void Constructor_EdgesNotStrictlyIncreasingOrWidthOverflow_Throws()
    {
        // At 1e16 the spacing of doubles is 2, so 1e16..1e16+2 holds no inner edge.
        Should.Throw<ArgumentException>(() => new ContinuousHistogram(1e16, 1e16 + 2, 1_000));
        Should.Throw<ArgumentException>(() => new ContinuousHistogram(1e16, 1e16 + 2, 2));
        Should.Throw<ArgumentException>(() => new ContinuousHistogram(-1e308, 1e308, 10));

        // The limits themselves are accepted.
        Should.NotThrow(() => new ContinuousHistogram(1e16, 1e16 + 2, 1));
        Should.NotThrow(() => new ContinuousHistogram(0, 1, 10_000));
    }

    [Fact]
    public void Copy_HasSameRangeEdgesAndCountsAndIsIndependent()
    {
        const int binCount = 13;
        var original = FilledWithNormals(new ContinuousHistogram(-0.3, 0.9, binCount), 1_000);

        var copy = original.Copy();

        for (var i = 0; i <= binCount; i++)
        {
            BitConverter.DoubleToInt64Bits(copy.Edge(i)).ShouldBe(BitConverter.DoubleToInt64Bits(original.Edge(i)));
        }

        copy.Counts.ToArray().ShouldBe(original.Counts.ToArray());
        copy.Below.ShouldBe(original.Below);
        copy.Above.ShouldBe(original.Above);
        copy.Total.ShouldBe(original.Total);

        // The same range and bin width: every value lands where it lands in the original.
        foreach (var x in new[] { -0.3, 0.0, 0.9, -5.0, 5.0, double.NegativeInfinity, double.PositiveInfinity, 0.6 })
        {
            original.Add(x);
            copy.Add(x);
        }

        copy.Counts.ToArray().ShouldBe(original.Counts.ToArray());
        copy.Below.ShouldBe(original.Below);
        copy.Above.ShouldBe(original.Above);
        copy.Total.ShouldBe(original.Total);

        // Independent: adding to the copy leaves the original unchanged.
        var counts = original.Counts.ToArray();
        var below = original.Below;
        var above = original.Above;
        var total = original.Total;
        copy.Add(0.0);
        copy.Add(-1.0);
        copy.Add(1.0);

        original.Counts.ToArray().ShouldBe(counts);
        original.Below.ShouldBe(below);
        original.Above.ShouldBe(above);
        original.Total.ShouldBe(total);
        copy.Total.ShouldBe(total + 3);
    }

    private static ContinuousHistogram FilledWithNormals(ContinuousHistogram histogram, int count)
    {
        var generator = new Xoshiro256StarStar(0x5eed_0005UL);
        for (var i = 0; i < count; i++)
        {
            histogram.Add(generator.NextNormal());
        }

        return histogram;
    }
}
