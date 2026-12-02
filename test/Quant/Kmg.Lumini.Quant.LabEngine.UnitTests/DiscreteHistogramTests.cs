namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

public class DiscreteHistogramTests
{
    // Masses and shares sum to 1 within rounding (spec Q-003, Engine v1 item 12).
    private const double Tolerance = 1e-12;

    [Fact]
    public void Add_InsideRange_CountsInItsValue()
    {
        var histogram = new DiscreteHistogram(-2, 3);

        histogram.Add(-2);
        histogram.Add(0);
        histogram.Add(0);
        histogram.Add(3);

        histogram.Counts.ToArray().ShouldBe([1L, 0L, 2L, 0L, 0L, 1L]);
        histogram.Below.ShouldBe(0);
        histogram.Above.ShouldBe(0);
        histogram.Total.ShouldBe(4);
        histogram.Mass(0).Value.ShouldBe(0.5);
    }

    [Fact]
    public void Add_OutsideRange_CountsInBelowOrAbove()
    {
        var histogram = new DiscreteHistogram(0, 5);

        histogram.Add(-1);
        histogram.Add(6);
        histogram.Add(100);

        histogram.Below.ShouldBe(1);
        histogram.Above.ShouldBe(2);
        histogram.Counts.ToArray().Sum().ShouldBe(0);
        histogram.Total.ShouldBe(3);
    }

    [Fact]
    public void Add_ExtremeIntValues_CountWithoutOverflow()
    {
        var top = new DiscreteHistogram(int.MaxValue - 2, int.MaxValue);
        top.Add(int.MaxValue);
        top.Add(int.MinValue);
        top.Add(int.MaxValue - 2);

        top.Counts.ToArray().ShouldBe([1L, 0L, 1L]);
        top.Below.ShouldBe(1);
        top.Above.ShouldBe(0);
        top.Mass(int.MaxValue).Value.ShouldBe(1.0 / 3.0);

        var bottom = new DiscreteHistogram(int.MinValue, int.MinValue + 2);
        bottom.Add(int.MinValue);
        bottom.Add(int.MaxValue);
        bottom.Add(int.MinValue + 2);

        bottom.Counts.ToArray().ShouldBe([1L, 0L, 1L]);
        bottom.Below.ShouldBe(0);
        bottom.Above.ShouldBe(1);
        bottom.Mass(int.MinValue).Value.ShouldBe(1.0 / 3.0);

        var single = new DiscreteHistogram(int.MaxValue, int.MaxValue);
        single.Add(int.MaxValue);
        single.Add(int.MinValue);

        single.Counts.ToArray().ShouldBe([1L]);
        single.Below.ShouldBe(1);
        single.Total.ShouldBe(2);
    }

    [Fact]
    public void Masses_PlusShares_SumToOneWithin1e12()
    {
        var histogram = new DiscreteHistogram(-3, 3);
        var generator = new Xoshiro256StarStar(0x5eed_0005UL);
        for (var i = 0; i < 10_000; i++)
        {
            histogram.Add((int)Math.Round(generator.NextNormal() * 2.5));
        }

        var sum = histogram.BelowShare.Value + histogram.AboveShare.Value;
        for (var value = -3; value <= 3; value++)
        {
            sum += histogram.Mass(value).Value;
        }

        histogram.Below.ShouldBeGreaterThan(0);
        histogram.Above.ShouldBeGreaterThan(0);
        Math.Abs(sum - 1).ShouldBeLessThanOrEqualTo(Tolerance);
    }

    [Fact]
    public void MassAndShares_NoObservation_AreUndefinedNeedingOne()
    {
        var histogram = new DiscreteHistogram(0, 2);
        var needsOne = new NeedsAtLeastObservations(1);

        histogram.Total.ShouldBe(0);
        for (var value = 0; value <= 2; value++)
        {
            histogram.Mass(value).IsDefined.ShouldBeFalse();
            histogram.Mass(value).Reason.ShouldBe(needsOne);
        }

        histogram.BelowShare.Reason.ShouldBe(needsOne);
        histogram.AboveShare.Reason.ShouldBe(needsOne);
    }

    [Fact]
    public void Mass_ValueOutsideRange_Throws()
    {
        var histogram = new DiscreteHistogram(0, 2);
        histogram.Add(1);

        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(3));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(int.MinValue));
        Should.Throw<ArgumentOutOfRangeException>(() => histogram.Mass(int.MaxValue));
    }

    [Fact]
    public void Constructor_InvalidOrTooWideRange_Throws()
    {
        Should.Throw<ArgumentException>(() => new DiscreteHistogram(1, 0));
        Should.Throw<ArgumentException>(() => new DiscreteHistogram(int.MaxValue, int.MinValue));
        Should.Throw<ArgumentException>(() => new DiscreteHistogram(int.MinValue, int.MaxValue));
        Should.Throw<ArgumentException>(() => new DiscreteHistogram(0, 1_000_000));
        Should.Throw<ArgumentException>(() => new DiscreteHistogram(-500_000, 500_000));

        // The widest range accepted holds exactly 1 000 000 values.
        new DiscreteHistogram(0, 999_999).Counts.Length.ShouldBe(1_000_000);
    }

    [Fact]
    public void Copy_HasSameRangeAndCountsAndIsIndependent()
    {
        var original = new DiscreteHistogram(-2, 3);
        foreach (var x in new[] { -3, -2, 0, 0, 1, 3, 4, 2, -1, 0 })
        {
            original.Add(x);
        }

        var copy = original.Copy();

        copy.Counts.ToArray().ShouldBe(original.Counts.ToArray());
        copy.Below.ShouldBe(original.Below);
        copy.Above.ShouldBe(original.Above);
        copy.Total.ShouldBe(original.Total);
        for (var value = -2; value <= 3; value++)
        {
            BitConverter.DoubleToInt64Bits(copy.Mass(value).Value)
                .ShouldBe(BitConverter.DoubleToInt64Bits(original.Mass(value).Value));
        }

        // The same range: the bounds are accepted and outside values count the same way.
        Should.Throw<ArgumentOutOfRangeException>(() => copy.Mass(-3));
        Should.Throw<ArgumentOutOfRangeException>(() => copy.Mass(4));

        // Independent: adding to the copy leaves the original unchanged.
        var counts = original.Counts.ToArray();
        var below = original.Below;
        var above = original.Above;
        var total = original.Total;
        copy.Add(-5);
        copy.Add(0);
        copy.Add(9);

        original.Counts.ToArray().ShouldBe(counts);
        original.Below.ShouldBe(below);
        original.Above.ShouldBe(above);
        original.Total.ShouldBe(total);
        copy.Below.ShouldBe(below + 1);
        copy.Above.ShouldBe(above + 1);
        copy.Counts[2].ShouldBe(counts[2] + 1);
        copy.Total.ShouldBe(total + 3);
    }
}
