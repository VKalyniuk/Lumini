using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB07's density raster past the dots (spec Q-024, *The square*; DEC-165). Sizes follow the
// spec's test-size rule: reps 1, n <= 50 000.
public class Lab07RasterTests
{
    private const int DotLimit = Lab07ChartModel.DotLimit;
    private static readonly Seed SeedA = new(7);
    private static readonly Seed SeedB = new(11);

    [Fact]
    public void Advance_CountsHitsAndMissesPerCellFromDotLimit()
    {
        // Points below the dot limit are never read; from it on, each lands in its cell by its own
        // hit flag.
        var computation = Fake(DotLimit + 4, i => (i - DotLimit) switch
        {
            0 => new Lab07Point(0.105, 0.205, true, 0),
            1 => new Lab07Point(0.109, 0.201, true, 0),
            2 => new Lab07Point(0.105, 0.205, false, 0),
            _ => new Lab07Point(0.995, 0.995, false, 0),
        });
        var raster = new Lab07Raster();
        var budget = int.MaxValue;

        raster.Advance(computation, SeedA, DotLimit + 4, ref budget).ShouldBeTrue();

        var cell = (79 * Lab07Raster.GridSize) + 10;
        raster.Hits[cell].ShouldBe(2);
        raster.Misses[cell].ShouldBe(1);
        raster.Misses[(0 * Lab07Raster.GridSize) + 99].ShouldBe(1);
        Sum(raster.Hits).ShouldBe(2);
        Sum(raster.Misses).ShouldBe(2);
        raster.MaxCount.ShouldBe(3);
        raster.Count.ShouldBe(DotLimit + 4);
        computation.DidNotReceive().Point(Arg.Is<int>(i => i < DotLimit));
        computation.Received(4).Point(Arg.Any<int>());
    }

    [Fact]
    public void Advance_Forward_FoldsOnlyNewPoints()
    {
        var computation = Real(25_000, SeedA);
        var raster = new Lab07Raster();
        var budget = int.MaxValue;
        raster.Advance(computation, SeedA, 22_000, ref budget);

        budget = int.MaxValue;
        raster.Advance(computation, SeedA, 25_000, ref budget).ShouldBeTrue();

        (int.MaxValue - budget).ShouldBe(3_000);
        ShouldEqual(raster, Fresh(computation, SeedA, 25_000));
    }

    [Fact]
    public void Advance_Backward_RestartsFromCheckpointEqualToFresh()
    {
        // Checkpoints at 30 000 and 40 000: back to 35 000 restarts from 30 000 and reads 5 000.
        var computation = Real(45_000, SeedA);
        var raster = new Lab07Raster();
        var budget = int.MaxValue;
        raster.Advance(computation, SeedA, 45_000, ref budget);

        budget = int.MaxValue;
        raster.Advance(computation, SeedA, 35_000, ref budget).ShouldBeTrue();

        (int.MaxValue - budget).ShouldBe(5_000);
        raster.Count.ShouldBe(35_000);
        ShouldEqual(raster, Fresh(computation, SeedA, 35_000));

        // Forward again to 45 000 restarts from the still valid checkpoint at 40 000.
        budget = int.MaxValue;
        raster.Advance(computation, SeedA, 45_000, ref budget).ShouldBeTrue();
        (int.MaxValue - budget).ShouldBe(5_000);
        ShouldEqual(raster, Fresh(computation, SeedA, 45_000));
    }

    [Fact]
    public void Advance_SeedChange_RestartsFromEmptyEqualToFresh()
    {
        var computation = Real(30_000, SeedA);
        var raster = new Lab07Raster();
        var budget = int.MaxValue;
        raster.Advance(computation, SeedA, 30_000, ref budget);

        computation.Retarget(Parameters(30_000), SeedB);
        budget = int.MaxValue;
        raster.Advance(computation, SeedB, 25_000, ref budget).ShouldBeTrue();

        // The checkpoint at 30 000 belonged to the old seed: nothing is restored from it.
        (int.MaxValue - budget).ShouldBe(5_000);
        ShouldEqual(raster, Fresh(computation, SeedB, 25_000));
    }

    [Fact]
    public void Advance_PointsChange_KeepsGrids()
    {
        var computation = Real(25_000, SeedA);
        var raster = new Lab07Raster();
        var budget = int.MaxValue;
        raster.Advance(computation, SeedA, 25_000, ref budget);

        // A larger N reads nothing at the same k.
        computation.Retarget(Parameters(40_000), SeedA);
        budget = int.MaxValue;
        raster.Advance(computation, SeedA, 25_000, ref budget).ShouldBeTrue();
        budget.ShouldBe(int.MaxValue);
        ShouldEqual(raster, Fresh(computation, SeedA, 25_000));

        // A smaller N clamps k to it.
        computation.Retarget(Parameters(22_000), SeedA);
        budget = int.MaxValue;
        raster.Advance(computation, SeedA, 25_000, ref budget).ShouldBeTrue();
        raster.Count.ShouldBe(22_000);
        ShouldEqual(raster, Fresh(computation, SeedA, 22_000));
    }

    [Fact]
    public void Advance_SharedPointBudget_DotsFirstThenRasterReportsBehind()
    {
        // One frame's point reads (6 000 in the session) are spent by the dots first; the raster
        // folds what is left and reports behind until a later frame reaches k.
        const int pointReadsPerFrame = 6_000;
        var computation = Real(30_000, SeedA);
        var raster = new Lab07Raster();

        var budget = pointReadsPerFrame - 4_000;
        raster.Advance(computation, SeedA, 30_000, ref budget).ShouldBeFalse();
        budget.ShouldBe(0);
        raster.Count.ShouldBe(DotLimit + 2_000);
        raster.IsBehind.ShouldBeTrue();

        budget = 0;
        raster.Advance(computation, SeedA, 30_000, ref budget).ShouldBeFalse();
        raster.Count.ShouldBe(DotLimit + 2_000);

        budget = pointReadsPerFrame;
        raster.Advance(computation, SeedA, 30_000, ref budget).ShouldBeFalse();
        raster.Count.ShouldBe(DotLimit + 8_000);

        budget = pointReadsPerFrame;
        raster.Advance(computation, SeedA, 30_000, ref budget).ShouldBeTrue();
        budget.ShouldBe(4_000);
        raster.IsBehind.ShouldBeFalse();
        ShouldEqual(raster, Fresh(computation, SeedA, 30_000));
    }

    [Fact]
    public void Advance_BelowDotLimit_IsEmpty()
    {
        var computation = Fake(DotLimit, _ => new Lab07Point(0.5, 0.5, true, 0));
        var raster = new Lab07Raster();

        foreach (var k in new[] { 0, 1_000, DotLimit })
        {
            var budget = 10;
            raster.Advance(computation, SeedA, k, ref budget).ShouldBeTrue();
            budget.ShouldBe(10);
            raster.IsBehind.ShouldBeFalse();
            raster.MaxCount.ShouldBe(0);
            Sum(raster.Hits).ShouldBe(0);
            Sum(raster.Misses).ShouldBe(0);
        }

        computation.DidNotReceive().Point(Arg.Any<int>());
    }

    [Fact]
    public void Cells_AreRowMajorFromTopLeft()
    {
        // (0, 1) is the top-left cell 0, (1, 1) the top-right 99, (0, 0) the bottom-left 9 900 and
        // (1, 0) the bottom-right 9 999; the edges U = 1 stay in the last cell.
        var points = new[]
        {
            new Lab07Point(0.001, 0.999, true, 0),
            new Lab07Point(0.999, 0.999, false, 0),
            new Lab07Point(0.0, 0.0, true, 0),
            new Lab07Point(1.0, 0.0, true, 0),
            new Lab07Point(0.5, 0.5, true, 0),
        };
        var computation = Fake(DotLimit + points.Length, i => points[i - DotLimit]);
        var raster = new Lab07Raster();
        var budget = int.MaxValue;

        raster.Advance(computation, SeedA, DotLimit + points.Length, ref budget);

        raster.Hits.Length.ShouldBe(Lab07Raster.CellCount);
        raster.Hits[0].ShouldBe(1);
        raster.Misses[99].ShouldBe(1);
        raster.Hits[9_900].ShouldBe(1);
        raster.Hits[9_999].ShouldBe(1);
        raster.Hits[(49 * Lab07Raster.GridSize) + 50].ShouldBe(1);
        Sum(raster.Hits).ShouldBe(4);
        Sum(raster.Misses).ShouldBe(1);
    }

    private static Lab07Parameters Parameters(int n) => new(n, Lab07Estimator.HitOrMiss, 1);

    private static Lab07RunComputation Real(int n, Seed seed)
    {
        var computation = new Lab07RunComputation();
        computation.Retarget(Parameters(n), seed);
        return computation;
    }

    private static ILab07Computation Fake(int n, Func<int, Lab07Point> point)
    {
        var computation = Substitute.For<ILab07Computation>();
        computation.Max.Returns(n);
        computation.Point(Arg.Any<int>()).Returns(call => point(call.Arg<int>()));
        return computation;
    }

    private static Lab07Raster Fresh(ILab07Computation computation, Seed seed, int k)
    {
        var raster = new Lab07Raster();
        var budget = int.MaxValue;
        raster.Advance(computation, seed, k, ref budget);
        return raster;
    }

    private static void ShouldEqual(Lab07Raster actual, Lab07Raster expected)
    {
        actual.Count.ShouldBe(expected.Count);
        actual.MaxCount.ShouldBe(expected.MaxCount);
        actual.Hits.SequenceEqual(expected.Hits).ShouldBeTrue();
        actual.Misses.SequenceEqual(expected.Misses).ShouldBeTrue();
        (Sum(actual.Hits) + Sum(actual.Misses)).ShouldBe(expected.Count - DotLimit);
    }

    private static int Sum(ReadOnlySpan<int> cells)
    {
        var sum = 0;
        foreach (var cell in cells)
        {
            sum += cell;
        }

        return sum;
    }
}
