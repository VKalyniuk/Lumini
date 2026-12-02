using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The axis ticks of the SVG prerender (spec Q-006): nice multiples inside the range.
public class ChartTicksTests
{
    [Fact]
    public void For_NormalBinRange_IsWholeNiceMultiplesInside() =>
        ChartTicks.For(-3.09, 3.09, target: 8).ShouldBe([-3, -2, -1, 0, 1, 2, 3]);

    [Fact]
    public void For_FewerTicksWanted_TakesTheNextNiceStep() =>
        ChartTicks.For(-3.09, 3.09, target: 6).ShouldBe([-2, 0, 2]);

    [Fact]
    public void For_SmallRange_RoundsWithoutNoise() =>
        ChartTicks.For(0, 0.44, target: 5).ShouldBe([0, 0.1, 0.2, 0.3, 0.4]);

    [Fact]
    public void For_EndsOnTheGrid_IncludesBothEnds() =>
        ChartTicks.For(0, 1, target: 5).ShouldBe([0, 0.2, 0.4, 0.6, 0.8, 1]);

    [Fact]
    public void For_DiscreteMinStep_NeverGoesBelowIt() =>
        ChartTicks.For(-0.5, 2.5, target: 8, minStep: 1).ShouldBe([0, 1, 2]);

    [Fact]
    public void For_EmptyOrNonFiniteRange_HasNoTicks()
    {
        ChartTicks.For(1, 1).ShouldBeEmpty();
        ChartTicks.For(2, 1).ShouldBeEmpty();
        ChartTicks.For(0, double.PositiveInfinity).ShouldBeEmpty();
        ChartTicks.For(double.NaN, 1).ShouldBeEmpty();
    }

    // Thin (DEC-40): tick labels that do not fit are thinned, never shrunk.
    private static double[] Evenly(int count, double length) =>
        Enumerable.Range(0, count).Select(i => count == 1 ? 0 : i * length / (count - 1)).ToArray();

    private static double[] Same(int count, double width) => Enumerable.Repeat(width, count).ToArray();

    [Fact]
    public void Thin_AllLabelsFit_KeepsEveryTick() =>
        ChartTicks.Thin(Evenly(9, 400), Same(9, 20), 400, 8).ShouldBe([0, 1, 2, 3, 4, 5, 6, 7, 8]);

    [Fact]
    public void Thin_RoomForAll_StrideIsOne()
    {
        // Exactly the width plus the gap between centres: still room for all.
        var visible = ChartTicks.Thin([0, 30, 60, 90], Same(4, 22), 0, 8);

        visible.ShouldBe([0, 1, 2, 3]);
    }

    [Fact]
    public void Thin_Narrow_KeepsFirstAndLast()
    {
        var visible = ChartTicks.Thin(Evenly(9, 120), Same(9, 30), 120, 8);

        visible[0].ShouldBe(0);
        visible[^1].ShouldBe(8);
        visible.Count.ShouldBeLessThan(9);
    }

    [Fact]
    public void Thin_LastCollidesWithStridePick_DropsPickKeepsLast()
    {
        // Eight labels 40 apart, 30 wide, gap 8: stride 2 picks 0, 2, 4, 6, and 6 collides with
        // the last (7, its centre kept 15 inside the end), so 6 goes and 7 stays.
        var visible = ChartTicks.Thin([0, 40, 80, 120, 160, 200, 240, 280], Same(8, 30), 280, 8);

        visible.ShouldBe([0, 2, 4, 7]);
    }

    [Fact]
    public void Thin_SingleTick_KeepsIt() =>
        ChartTicks.Thin([5], [40], 10, 8).ShouldBe([0]);

    [Fact]
    public void Thin_NoTicks_KeepsNone() =>
        ChartTicks.Thin([], [], 100, 8).ShouldBeEmpty();

    [Theory]
    [InlineData(60)]
    [InlineData(100)]
    [InlineData(150)]
    [InlineData(220)]
    [InlineData(300)]
    [InlineData(450)]
    [InlineData(800)]
    public void Thin_AnyLength_VisibleNeighboursNeverOverlap(double length)
    {
        // Labels of mixed widths, as "0", "0.5", "1", "1.5", ... read.
        var widths = new double[] { 9, 27, 9, 27, 9, 27, 9, 27, 9, 27, 9 };
        var positions = Evenly(widths.Length, length);
        const double gap = 8;

        var visible = ChartTicks.Thin(positions, widths, length, gap);

        visible[0].ShouldBe(0);
        visible[^1].ShouldBe(widths.Length - 1);
        visible.ShouldBe(visible.Order().Distinct());
        var centres = positions
            .Select((position, i) => Math.Min(Math.Max(position, widths[i] / 2), length - (widths[i] / 2)))
            .ToArray();
        // Every neighbouring pair clears, except first and last alone, which are always kept.
        if (visible.Count > 2)
        {
            for (var k = 1; k < visible.Count; k++)
            {
                var (a, b) = (visible[k - 1], visible[k]);
                (centres[b] - centres[a]).ShouldBeGreaterThanOrEqualTo(((widths[a] + widths[b]) / 2) + gap - 1e-9, $"{a} and {b} at length {length}");
            }
        }
    }

    [Fact]
    public void Thin_MismatchedWidths_Throws() =>
        Should.Throw<ArgumentException>(() => ChartTicks.Thin([0, 1], [1], 10, 1));

    // Spread (spec Q-017, End labels apart): end labels kept minGap apart, in order, inside the length.
    [Fact]
    public void Spread_CloseLabels_SeparatesByMinGapKeepingOrder()
    {
        ChartTicks.Spread([100, 105, 300], 400, 20).ShouldBe([100, 120, 300]);

        // Returned in input order; ties keep the input order.
        ChartTicks.Spread([105, 100, 300], 400, 20).ShouldBe([120, 100, 300]);
        ChartTicks.Spread([200, 200, 200], 400, 10).ShouldBe([200, 210, 220]);
    }

    [Fact]
    public void Spread_KeepsLabelsInsideTheLength()
    {
        ChartTicks.Spread([395, 398], 400, 20).ShouldBe([380, 400]);
        ChartTicks.Spread([-30, 5], 400, 20).ShouldBe([0, 20]);
        ChartTicks.Spread([10, 20, 30], 400, 20).ShouldBe([10, 30, 50]);

        // A set that cannot fit is clamped into [0, length].
        ChartTicks.Spread([10, 20, 30], 30, 20).ShouldAllBe(value => value >= 0 && value <= 30);
    }

    [Fact]
    public void Spread_FarLabels_Unchanged()
    {
        ChartTicks.Spread([300, 50, 200], 400, 20).ShouldBe([300, 50, 200]);
        ChartTicks.Spread([], 400, 20).ShouldBeEmpty();
        ChartTicks.Spread([123.5], 400, 20).ShouldBe([123.5]);
    }

    // NiceStepFor (spec Q-027): the step For uses, extracted unchanged.
    [Theory]
    [InlineData(-3.09, 3.09, 6, 0, 2)]
    [InlineData(-3.09, 3.09, 8, 0, 1)]
    [InlineData(0, 0.44, 5, 0, 0.1)]
    [InlineData(-0.5, 2.5, 8, 1, 1)]
    public void NiceStepFor_SameRangeAsFor_IsTheStepForUses(double min, double max, int target, double minStep, double expected)
    {
        var step = ChartTicks.NiceStepFor(min, max, target, minStep);
        var ticks = ChartTicks.For(min, max, target, minStep);

        step.ShouldBe(expected, 1e-12);
        for (var i = 1; i < ticks.Count; i++)
        {
            (ticks[i] - ticks[i - 1]).ShouldBe(step, 1e-12);
        }
    }

    [Fact]
    public void NiceStepFor_EmptyOrNonFiniteRange_IsNaN()
    {
        double.IsNaN(ChartTicks.NiceStepFor(1, 1)).ShouldBeTrue();
        double.IsNaN(ChartTicks.NiceStepFor(2, 1)).ShouldBeTrue();
        double.IsNaN(ChartTicks.NiceStepFor(0, double.PositiveInfinity)).ShouldBeTrue();
        double.IsNaN(ChartTicks.NiceStepFor(double.NaN, 1)).ShouldBeTrue();
    }

    // WithEnds (DS-20): an end with no tick within 5 % of the axis length gets its exact value.
    [Fact]
    public void WithEnds_TickWithinFivePercentOfBothEnds_AddsNothing() =>
        ChartTicks.WithEnds([0, 1, 2, 3], -0.1, 3.1).ShouldBe([0, 1, 2, 3]);

    [Fact]
    public void WithEnds_NoTickNearMax_AppendsExactMax() =>
        ChartTicks.WithEnds([0, 1, 2, 3], 0, 3.2).ShouldBe([0, 1, 2, 3, 3.2]);

    [Fact]
    public void WithEnds_NoTickNearMin_PrependsExactMin() =>
        ChartTicks.WithEnds([-2, -1, 0, 1, 2], -2.5, 2).ShouldBe([-2.5, -2, -1, 0, 1, 2]);

    [Fact]
    public void WithEnds_LogAxis_MeasuresDistanceInDecades()
    {
        // 1 100 is 0.04 decades past 1 000 (1.4 % of 3.04 decades), but 100 units (9 % linearly).
        ChartTicks.WithEnds([1, 10, 100, 1000], 1, 1100, log: true).ShouldBe([1, 10, 100, 1000]);
        ChartTicks.WithEnds([1, 10, 100, 1000], 1, 1100).ShouldBe([1, 10, 100, 1000, 1100]);
        ChartTicks.WithEnds([1, 10, 100, 1000], 1, 2000, log: true).ShouldBe([1, 10, 100, 1000, 2000]);
    }

    [Fact]
    public void WithEnds_EmptyOrNonFiniteRange_ReturnsTicksUnchanged()
    {
        double[] ticks = [0, 1, 2];

        ChartTicks.WithEnds(ticks, 1, 1).ShouldBe(ticks);
        ChartTicks.WithEnds(ticks, 3, 1).ShouldBe(ticks);
        ChartTicks.WithEnds(ticks, double.NaN, 1).ShouldBe(ticks);
        ChartTicks.WithEnds(ticks, 0, double.PositiveInfinity).ShouldBe(ticks);
        ChartTicks.WithEnds(ticks, 0, 5, log: true).ShouldBe(ticks);
    }

    // LogTicks (DEC-197): decades, and 2 and 5 multiples on a short axis.
    [Fact]
    public void LogTicks_TwoOrMoreDecadesInside_IsDecadesOnly()
    {
        ChartTicks.LogTicks(0.5, 2000).ShouldBe([1, 10, 100, 1000]);
        ChartTicks.LogTicks(0.0153, 1.46).ShouldBe([0.1, 1]);
    }

    [Fact]
    public void LogTicks_FewerThanTwoDecadesInside_AddsTwoAndFiveMultiples()
    {
        ChartTicks.LogTicks(0.3, 4).ShouldBe([0.5, 1, 2]);
        ChartTicks.LogTicks(0.02, 0.09).ShouldBe([0.02, 0.05]);
    }

    // ClearEnds (DS-20): an added end label pushes out the regular label it overlaps.
    [Fact]
    public void ClearEnds_AddedEndOverlapsNeighbour_DropsNeighbour()
    {
        ChartTicks.ClearEnds([0, 100, 200, 300, 310], Same(5, 30), 310, 8, addedLow: false, addedHigh: true)
            .ShouldBe([0, 1, 2, 4]);
        ChartTicks.ClearEnds([0, 5, 100, 200], Same(4, 30), 200, 8, addedLow: true, addedHigh: false)
            .ShouldBe([0, 2, 3]);
    }

    [Fact]
    public void ClearEnds_AddedEndClearOfNeighbour_KeepsAll() =>
        ChartTicks.ClearEnds([0, 100, 200, 300, 360], Same(5, 30), 360, 8, addedLow: true, addedHigh: true)
            .ShouldBe([0, 1, 2, 3, 4]);

    [Fact]
    public void ClearEnds_NoEndAdded_KeepsAll() =>
        ChartTicks.ClearEnds([0, 5, 100, 300, 310], Same(5, 30), 310, 8, addedLow: false, addedHigh: false)
            .ShouldBe([0, 1, 2, 3, 4]);

    // EndLabel (DEC-202): count axes exact, real axes 3 significant digits.
    [Theory]
    [InlineData(0.015312, "0.0153")]
    [InlineData(1.4567, "1.46")]
    [InlineData(3.2, "3.2")]
    [InlineData(2.0, "2")]
    [InlineData(-2.2, "−2.2")]
    [InlineData(12345.6, "12 300")]
    public void EndLabel_RealValue_RoundsToThreeSignificantDigits(double value, string expected) =>
        ChartTicks.EndLabel(value, count: false).ShouldBe(expected);

    [Theory]
    [InlineData(8.9123e-5, "8.91e−5")]
    [InlineData(-1.0e-5, "−1e−5")]
    [InlineData(2.5e-7, "2.5e−7")]
    public void EndLabel_BelowOneTenThousandth_UsesENotation(double value, string expected) =>
        ChartTicks.EndLabel(value, count: false).ShouldBe(expected);

    [Theory]
    [InlineData(12345, "12 345")]
    [InlineData(2000, "2 000")]
    [InlineData(1, "1")]
    public void EndLabel_CountAxis_IsExactGroupedInteger(double value, string expected) =>
        ChartTicks.EndLabel(value, count: true).ShouldBe(expected);

    // FittedMax and HeldMax (spec Q-045, A3 and A3b, DEC-399): a data-fitted y top, held during a run.
    [Fact]
    public void FittedMax_TopSpansEightyPercent_RoundsToNextTick() =>
        ChartTicks.FittedMax(0.9).ShouldBe(1.0);

    [Fact]
    public void FittedMax_NextTickTooFar_RoundsToTenthOfStep() =>
        ChartTicks.FittedMax(0.37).ShouldBe(0.41);

    [Fact]
    public void FittedMax_CountAxis_RoundsToInteger()
    {
        ChartTicks.FittedMax(3.7).ShouldBe(4.1);
        ChartTicks.FittedMax(3.7, count: true).ShouldBe(5);
        ChartTicks.FittedMax(37, count: true).ShouldBe(41);
    }

    [Fact]
    public void FittedMax_NonPositive_ReturnsOne()
    {
        ChartTicks.FittedMax(0).ShouldBe(1);
        ChartTicks.FittedMax(-2).ShouldBe(1);
        ChartTicks.FittedMax(double.NaN).ShouldBe(1);
    }

    [Fact]
    public void HeldMax_NoHeld_ReturnsFittedMax()
    {
        ChartTicks.HeldMax(double.NaN, 0.37).ShouldBe(0.41);
        ChartTicks.HeldMax(0, 0.37).ShouldBe(0.41);
    }

    [Fact]
    public void HeldMax_ContentInsideBand_KeepsHeld()
    {
        ChartTicks.HeldMax(1.0, 0.85).ShouldBe(1.0);
        ChartTicks.HeldMax(1.0, 0.8).ShouldBe(1.0);
        ChartTicks.HeldMax(1.1, 1.0).ShouldBe(1.1);
    }

    [Fact]
    public void HeldMax_ContentAboveBand_Refits() =>
        ChartTicks.HeldMax(1.0, 0.95).ShouldBe(1.05);

    [Fact]
    public void HeldMax_ContentBelowEightyPercent_Refits() =>
        ChartTicks.HeldMax(1.0, 0.5).ShouldBe(0.6);

    [Theory]
    [InlineData(0.37)]
    [InlineData(0.9)]
    [InlineData(0.95)]
    [InlineData(0.3989)]
    [InlineData(2.0)]
    [InlineData(123.4)]
    public void HeldMax_FreshFittedMax_IsInsideBand(double content)
    {
        var fitted = ChartTicks.FittedMax(content);

        content.ShouldBeGreaterThanOrEqualTo(0.8 * fitted);
        content.ShouldBeLessThanOrEqualTo(fitted / 1.1 * (1 + 1e-9));
        ChartTicks.HeldMax(fitted, content).ShouldBe(fitted);
    }
}
