using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB06's chart model (spec Q-022, Stage module, The paths chart, The position chart, The
// time-above-zero chart): the held y range, the k grid, the drawn paths, the band, the position
// bars, masses and counters, the time densities and the arcsine flag, NoData, and layout v7's
// walks kind.
public class Lab06ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    // A small run by default: p 0.3, K 20, M 50.
    internal static Lab06Parameters Small(double p = 0.3, int steps = 20, int paths = 50) => new(p, steps, paths);

    internal static RunComputation Filled(Lab06Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab06Run(parameters, seed ?? Seed.Default)
            : Lab06Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab06ChartModel ModelOf(Lab06Parameters parameters, int progress, Lab06Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab06ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    [Fact]
    public void PathsAxis_FromPAndStepsOnly()
    {
        // K 100, p 0.5: +- 2.5 sd = +- 25 inward to the even lattice, +- 24, then half a bar out.
        Lab06ChartModel.AxesFor(Small(0.5, 100, 5)).ShouldBe(new Lab06Axes(-25, 25));
        var tilted = Lab06ChartModel.AxesFor(Small(0.6, 100, 5));
        tilted.ShouldBe(new Lab06Axes(-25, 45));
        Lab06ChartModel.AxesFor(Small(0.6, 100, 50)).ShouldBe(tilted);

        var parameters = Small();
        var computation = Filled(parameters);
        foreach (var progress in new[] { 0, 1, 7, 20 })
        {
            Lab06ChartModel.From(computation.Run.Snapshot(progress), parameters, computation).Axes
                .ShouldBe(Lab06ChartModel.AxesFor(parameters));
        }
    }

    [Fact]
    public void PathsAxis_PZeroAndOne_PadOneLatticeHalfStepBeyondZeroAndK()
    {
        Lab06ChartModel.AxesFor(Small(0, 20)).ShouldBe(new Lab06Axes(-21, 1));
        Lab06ChartModel.AxesFor(Small(1, 20)).ShouldBe(new Lab06Axes(-1, 21));
        // K 1: the start 0 is no odd lattice value, so 1 above it is inside.
        Lab06ChartModel.AxesFor(Small(0, 1)).ShouldBe(new Lab06Axes(-2, 2));
    }

    [Fact]
    public void PathsAxis_ClampedToPlusMinusKPlusOne()
    {
        // p 0.3, K 20: -8 - 2.5 sqrt(16.8) = -18.2 inward to -18 and 10.2 to 10, then half a bar out.
        Lab06ChartModel.AxesFor(Small(0.3, 20)).ShouldBe(new Lab06Axes(-19, 11));

        // p 0.5, K 4: +- (8 + 1) stops at +- 5 on both sides.
        Lab06ChartModel.AxesFor(Small(0.5, 4)).ShouldBe(new Lab06Axes(-5, 5));
    }

    [Fact]
    public void Grid_IsAtMost800PointsFromZeroToK()
    {
        foreach (var steps in new[] { 799, 800, 2_000, 10_000 })
        {
            var grid = Lab06ChartModel.GridFor(steps);

            grid.Length.ShouldBe(Math.Min(steps + 1, 800));
            grid[0].ShouldBe(0);
            grid[^1].ShouldBe(steps);
            for (var i = 1; i < grid.Length; i++)
            {
                grid[i].ShouldBeGreaterThan(grid[i - 1]);
                var exact = (decimal)i * steps / (grid.Length - 1);
                grid[i].ShouldBe((int)Math.Round(exact, MidpointRounding.AwayFromZero));
            }
        }

        // Every model's grid is GridFor(K), whatever p, M or the progress.
        ModelOf(Small(0.7, 300, 3), 17).Grid.ShouldBe(Lab06ChartModel.GridFor(300));
    }

    [Theory]
    [InlineData(0, 201)]
    [InlineData(1, 201)]
    [InlineData(51, 51)]
    [InlineData(201, 201)]
    public void SvgPointIndices_AtOrBelowMax_ReturnsEveryIndex(int count, int maxPoints) =>
        Lab06ChartModel.SvgPointIndices(count, maxPoints).ShouldBe(Enumerable.Range(0, count));

    [Theory]
    [InlineData(202, 201)]
    [InlineData(501, 51)]
    [InlineData(501, 201)]
    [InlineData(800, 201)]
    [InlineData(800, 51)]
    [InlineData(53, 51)]
    public void SvgPointIndices_AboveMax_ReturnsAtMostMaxKeepingFirstAndLast(int count, int maxPoints)
    {
        var indices = Lab06ChartModel.SvgPointIndices(count, maxPoints);

        indices.Count.ShouldBeLessThanOrEqualTo(maxPoints);
        indices[0].ShouldBe(0);
        indices[^1].ShouldBe(count - 1);
        indices.ShouldBe(indices.Order().Distinct());
    }

    [Theory]
    [InlineData(202, 201, 2)]
    [InlineData(501, 51, 10)]
    [InlineData(501, 201, 3)]
    [InlineData(800, 201, 4)]
    [InlineData(800, 51, 16)]
    public void SvgPointIndices_AboveMax_StepIsCeilOfGridOverMax(int count, int maxPoints, int step)
    {
        // s = ceil((G - 1) / (max - 1)): 0, s, 2s, ... below the last, then the last (DEC-150).
        var indices = Lab06ChartModel.SvgPointIndices(count, maxPoints);

        var expected = Enumerable.Range(0, count - 1).Where(i => i % step == 0).Append(count - 1);
        indices.ShouldBe(expected);
    }

    [Fact]
    public void Grid_EveryStepWhenKBelowGridMax()
    {
        foreach (var steps in new[] { 1, 20, 300, 799 })
        {
            Lab06ChartModel.GridFor(steps).ShouldBe(Enumerable.Range(0, steps + 1));
        }
    }

    [Fact]
    public void Paths_DrawFirst200OfM()
    {
        var parameters = Small(0.5, 10, 250);
        var computation = Filled(parameters);

        var model = Lab06ChartModel.From(computation.Run.Snapshot(10), parameters, computation);

        model.PathCount.ShouldBe(250);
        model.DrawnPathCount.ShouldBe(200);
        model.HighlightIndex.ShouldBe(0);
        for (var i = 0; i < model.PointsPerPath; i++)
        {
            model.PathY(199, i).ShouldBe(computation.Run.Position(199, model.PathK(i)));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => model.PathY(200, 0));
        var (_, layout) = model.Pack();
        layout[StageLayout.WalksDrawnPathCountIndex].ShouldBe(200);
        layout[StageLayout.WalksPathCountIndex].ShouldBe(250);
        layout[StageLayout.WalksHighlightIndexIndex].ShouldBe(0);
        ModelOf(Small(0.5, 10, 7), 10).DrawnPathCount.ShouldBe(7);
    }

    [Fact]
    public void Paths_PointsArePositionsAtGridThenPrefix()
    {
        // K 2 000: the grid skips steps, so prefix 1 000 is appended after the last grid point below it.
        var parameters = Small(0.5, 2_000, 3);
        var computation = Filled(parameters);
        var grid = Lab06ChartModel.GridFor(2_000);
        var covered = grid.Count(k => k <= 1_000);
        grid.ShouldNotContain(1_000);

        var model = Lab06ChartModel.From(computation.Run.Snapshot(1_000), parameters, computation);

        model.PointsPerPath.ShouldBe(covered + 1);
        for (var i = 0; i < covered; i++)
        {
            model.PathK(i).ShouldBe(grid[i]);
        }

        model.PathK(covered).ShouldBe(1_000);
        for (var j = 0; j < 3; j++)
        {
            var path = model.Path(j);
            for (var i = 0; i < path.Count; i++)
            {
                path[i].ShouldBe(new ChartPoint(model.PathK(i), computation.Run.Position(j, model.PathK(i))));
            }
        }

        // A prefix on the grid appends nothing; prefix 0 has no points.
        var small = Small();
        ModelOf(small, 10).PointsPerPath.ShouldBe(11);
        ModelOf(small, 0).PointsPerPath.ShouldBe(0);
    }

    [Fact]
    public void Paths_ReusableModel_ReadsOnlyNewGridPoints()
    {
        var parameters = Small(0.5, 2_000, 3);
        var computation = Filled(parameters);
        var axes = Lab06ChartModel.AxesFor(parameters);
        var grid = Lab06ChartModel.GridFor(2_000);
        int Covered(int prefix) => grid.Count(k => k <= prefix);
        var model = Lab06ChartModel.Reusable();

        model.Update(computation.Run.Snapshot(1_000), parameters, computation, axes, Seed.Default);
        computation.PositionReads.ShouldBe((Covered(1_000) + 1) * 3);

        computation.PositionReads = 0;
        model.Update(computation.Run.Snapshot(1_005), parameters, computation, axes, Seed.Default);
        computation.PositionReads.ShouldBe((Covered(1_005) - Covered(1_000) + 1) * 3);

        computation.PositionReads = 0;
        model.Update(computation.Run.Snapshot(2_000), parameters, computation, axes, Seed.Default);
        computation.PositionReads.ShouldBe((grid.Length - Covered(1_005)) * 3);

        // Back to an earlier prefix: only the appended prefix point is read.
        computation.PositionReads = 0;
        model.Update(computation.Run.Snapshot(1_000), parameters, computation, axes, Seed.Default);
        computation.PositionReads.ShouldBe(3);

        var expected = Lab06ChartModel.From(computation.Run.Snapshot(1_000), parameters, computation);
        for (var i = 0; i < expected.PointsPerPath; i++)
        {
            model.PathY(2, i).ShouldBe(expected.PathY(2, i));
        }
    }

    [Fact]
    public void StandInMaxPoints_ServerStage201_ClientStage51_Card51()
    {
        Lab06ChartModel.StandInMaxPoints(interactive: false, compact: false).ShouldBe(201);
        Lab06ChartModel.StandInMaxPoints(interactive: true, compact: false).ShouldBe(51);
        Lab06ChartModel.StandInMaxPoints(interactive: false, compact: true).ShouldBe(51);
        Lab06ChartModel.StandInMaxPoints(interactive: true, compact: true).ShouldBe(51);
    }

    [Fact]
    public void PathYs_ReturnsEachPointOfThePathInOrder()
    {
        var model = ModelOf(Small(0.3, 20, 5), 20);

        for (var j = 0; j < model.DrawnPathCount; j++)
        {
            var ys = model.PathYs(j);
            ys.Length.ShouldBe(model.PointsPerPath);
            for (var i = 0; i < ys.Length; i++)
            {
                ys[i].ShouldBe(model.PathY(j, i));
            }
        }
    }

    [Fact]
    public void PathYs_PathOutOfRange_Throws()
    {
        var model = ModelOf(Small(0.3, 20, 5), 20);

        Should.Throw<ArgumentOutOfRangeException>(() => model.PathYs(5));
        Should.Throw<ArgumentOutOfRangeException>(() => model.PathYs(-1));
    }

    [Fact]
    public void Paths_PChange_Rebuilds()
    {
        var parameters = Small(0.5, 20, 5);
        var computation = Filled(parameters);
        var axes = Lab06ChartModel.AxesFor(parameters);
        var model = Lab06ChartModel.Reusable();
        model.Update(computation.Run.Snapshot(20), parameters, computation, axes, Seed.Default);

        var moved = parameters with { UpProbability = 0.6 };
        computation.Run.Retarget(moved, Seed.Default);
        computation.Run.Fill(20, int.MaxValue);
        computation.PositionReads = 0;
        model.Update(computation.Run.Snapshot(20), moved, computation, axes, Seed.Default);

        computation.PositionReads.ShouldBe(21 * 5);
        for (var j = 0; j < 5; j++)
        {
            for (var k = 0; k <= 20; k++)
            {
                model.PathY(j, k).ShouldBe(computation.Run.Position(j, k));
            }
        }

        // A seed change rebuilds as well.
        var reseeded = new Seed(7);
        computation.Run.Retarget(moved, reseeded);
        computation.Run.Fill(20, int.MaxValue);
        computation.PositionReads = 0;
        model.Update(computation.Run.Snapshot(20), moved, computation, axes, reseeded);
        computation.PositionReads.ShouldBe(21 * 5);
        model.PathY(4, 20).ShouldBe(computation.Run.Position(4, 20));
    }

    [Fact]
    public void Band_IsTwoRootVarianceAtGridPoints()
    {
        var parameters = Small(0.3, 2_000, 3);
        var theory = Lab06Theory.For(parameters);

        var model = ModelOf(parameters, 500);

        model.MeanSlope.ShouldBe(2 * 0.3 - 1);
        model.MeanAt(100).ShouldBe(theory.MeanAt(100));
        model.MeanAtPrefix.ShouldBe(theory.MeanAt(500));
        for (var i = 0; i < model.Grid.Count; i++)
        {
            var k = model.Grid[i];
            model.BandHalfWidth(i).ShouldBe(2 * Math.Sqrt(4.0 * k * 0.3 * 0.7), 1e-12);
            model.BandHalfWidth(i).ShouldBe(theory.BandHalfWidthAt(k));
        }

        var (geometry, layout) = model.Pack();
        geometry.Slice(layout[StageLayout.WalksBandOffsetIndex], model.Grid.Count).ToArray()
            .ShouldBe(model.Grid.Select(theory.BandHalfWidthAt));
    }

    [Fact]
    public void Caption_MoreThan200Paths_SaysShowing200OfM()
    {
        ModelOf(Small(0.5, 10, 250), 10).PathsCaption(En.Lab06).ShouldBe("Showing 200 of 250 paths");
        ModelOf(Small(0.5, 10, 200), 10).PathsCaption(En.Lab06).ShouldBeNull();
        ModelOf(Small(0.5, 10, 250), 10, compact: true).PathsCaption(En.Lab06).ShouldBeNull();
        Lab06ChartModel.NotComputed(Small(0.5, 10, 250), 10).PathsCaption(En.Lab06).ShouldBeNull();
    }

    [Fact]
    public void Positions_BarsAtTwoJMinusKWithMassCountOverM()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        foreach (var prefix in new[] { 1, 15, 20 })
        {
            var snapshot = computation.Run.Snapshot(prefix);
            var lower = new Binomial(prefix, 0.3).DisplayRange.Lower;
            var counts = snapshot.Positions.Counts.ToArray();

            // On an axis over every position [-K - 1, K + 1], so every bar is inside.
            var model = Lab06ChartModel.From(snapshot, parameters, computation, new Lab06Axes(-21, 21));

            var bars = model.PositionBars;
            bars.Count.ShouldBe(counts.Length);
            for (var i = 0; i < counts.Length; i++)
            {
                var s = 2 * (lower + i) - prefix;
                bars[i].ShouldBe(new ChartBar(s - 1, s + 1, counts[i] / 50.0));
            }

            var (geometry, layout) = model.Pack();
            var at = layout[StageLayout.WalksBarsOffsetIndex];
            layout[StageLayout.WalksBarCountIndex].ShouldBe(counts.Length);
            (geometry[at], geometry[at + 1]).ShouldBe((2.0 * lower - prefix, counts[0] / 50.0));
        }
    }

    [Fact]
    public void Positions_PmfMarkersFromPositionMasses()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(15);
        var lower = new Binomial(15, 0.3).DisplayRange.Lower;

        var model = Lab06ChartModel.From(snapshot, parameters, computation);

        model.PositionMasses.Select(point => point.Y).ShouldBe(snapshot.PositionMasses);
        model.PositionMasses.Select(point => point.X).ShouldBe(Enumerable.Range(0, snapshot.PositionMasses.Count).Select(i => (double)(2 * (lower + i) - 15)));
        var (geometry, layout) = model.Pack();
        geometry.Slice(layout[StageLayout.WalksMassOffsetIndex], snapshot.PositionMasses.Count).ToArray().ShouldBe(snapshot.PositionMasses);
    }

    [Fact]
    public void Positions_AxisIsPathsYRange()
    {
        var parameters = Small();
        var held = new Lab06Axes(-6, 9);

        var model = ModelOf(parameters, 12);
        var heldModel = ModelOf(parameters, 12, held);

        (model.PositionsXMin, model.PositionsXMax).ShouldBe((model.YMin, model.YMax));
        (heldModel.PositionsXMin, heldModel.PositionsXMax).ShouldBe((-6.0, 9.0));
        var geometry = heldModel.Pack().Geometry;
        geometry[StageLayout.WalksPositionsXMinIndex].ShouldBe(geometry[StageLayout.WalksPathsYMinIndex]);
        geometry[StageLayout.WalksPositionsXMaxIndex].ShouldBe(geometry[StageLayout.WalksPathsYMaxIndex]);
    }

    [Fact]
    public void Positions_CountersAddEngineBelowAboveAndBarsOutsideAxis()
    {
        // A seed whose run has an up-count outside the engine's display range at K 20.
        var parameters = Small(0.5, 20, 50);
        RunComputation? computation = null;
        for (var value = 1u; value < 2_000 && computation is null; value++)
        {
            var candidate = Filled(parameters, seed: new Seed(value));
            var positions = candidate.Run.Snapshot(20).Positions;
            if (positions.Below + positions.Above > 0)
            {
                computation = candidate;
            }
        }

        computation.ShouldNotBeNull();
        var snapshot = computation.Run.Snapshot(20);
        var lower = new Binomial(20, 0.5).DisplayRange.Lower;
        var counts = snapshot.Positions.Counts.ToArray();
        var held = new Lab06Axes(-3, 4);
        long below = snapshot.Positions.Below, above = snapshot.Positions.Above, inside = 0;
        for (var i = 0; i < counts.Length; i++)
        {
            var s = 2 * (lower + i) - 20;
            if (s + 1 <= -3)
            {
                below += counts[i];
            }
            else if (s - 1 >= 4)
            {
                above += counts[i];
            }
            else
            {
                inside++;
            }
        }

        var model = Lab06ChartModel.From(snapshot, parameters, computation, held);

        (model.Below, model.Above).ShouldBe(((int)below, (int)above));
        model.PositionBars.Count.ShouldBe((int)inside);
        model.PositionBars.ShouldAllBe(bar => bar.X1 > -3 && bar.X0 < 4);
        model.BelowLabel(En.Lab06).ShouldBe(En.Lab06.Below(below));
        model.AboveLabel(En.Lab06).ShouldBe(En.Lab06.Above(above));
        var (_, layout) = model.Pack();
        (layout[StageLayout.WalksBelowIndex], layout[StageLayout.WalksAboveIndex]).ShouldBe(((int)below, (int)above));

        // On an axis over every position every bar is inside: only the engine's counts remain.
        var own = Lab06ChartModel.From(snapshot, parameters, computation, new Lab06Axes(-21, 21));
        (own.Below, own.Above).ShouldBe(((int)snapshot.Positions.Below, (int)snapshot.Positions.Above));
    }

    [Fact]
    public void Positions_AtStepZero_OneBarAtZero()
    {
        var model = ModelOf(Small(), 0);

        model.PositionBars.ShouldBe([new ChartBar(-1, 1, 1)]);
        model.PositionMasses.ShouldBe([new ChartPoint(0, 1)]);
        (model.Below, model.Above).ShouldBe((0, 0));
        model.PositionsCaption(En.Lab06).ShouldBe("Step 0 of 20");
    }

    [Fact]
    public void Positions_Preview_CaptionNamesPrefixStep()
    {
        var parameters = Small();
        var computation = Filled(parameters, ready: 12);

        var model = Lab06ChartModel.Reusable().Update(
            computation.Run.Provisional(20), parameters, computation, Lab06ChartModel.AxesFor(parameters), Seed.Default);

        model.IsProvisional.ShouldBeTrue();
        (model.Progress, model.Prefix).ShouldBe((20, 12));
        model.PositionsCaption(En.Lab06).ShouldBe(En.Lab06.StepOf(12, 20));
        model.PositionsCaption(En.Lab06).ShouldBe("Step 12 of 20");
        model.PathK(model.PointsPerPath - 1).ShouldBe(12);
        model.TagKind.ShouldBe(StageTagKind.Provisional);
    }

    [Fact]
    public void Positions_YMaxIsFittedOverTallestBarOrPmf()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        foreach (var prefix in new[] { 0, 3, 20 })
        {
            var model = Lab06ChartModel.From(computation.Run.Snapshot(prefix), parameters, computation);
            var tallest = Math.Max(model.PositionBars.Max(bar => bar.Height), model.PositionMasses.Max(point => point.Y));

            model.PositionsYMax.ShouldBe(ChartTicks.FittedMax(tallest));
            model.Pack().Geometry[StageLayout.WalksPositionsYMaxIndex].ShouldBe(ChartTicks.FittedMax(tallest));
        }
    }

    [Fact]
    public void Time_BarsAreDensitiesFromTimeAboveCounts()
    {
        var parameters = Small(0.5, 20, 50);
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(20);

        var model = Lab06ChartModel.From(snapshot, parameters, computation);

        var expected = snapshot.TimeAboveCounts.Select(count => count / (50 * 0.05)).ToArray();
        model.TimeDensities.ShouldBe(expected);
        model.TimeBars.Count.ShouldBe(20);
        model.TimeBars[3].ShouldBe(new ChartBar(3 * 0.05, 4 * 0.05, expected[3]));
        model.TimeYMax.ShouldBe(ChartTicks.FittedMax(Math.Max(expected.Max(), 2.0)));
        model.HasTimeBars.ShouldBeTrue();
        var (geometry, layout) = model.Pack();
        geometry.Slice(layout[StageLayout.WalksTimeOffsetIndex], 20).ToArray().ShouldBe(expected);
        geometry[StageLayout.WalksTimeYMaxIndex].ShouldBe(model.TimeYMax);
        geometry[StageLayout.WalksTimeYMinIndex].ShouldBe(0);
    }

    [Fact]
    public void Time_FairFlagFromTheoryIsFair()
    {
        var fair = ModelOf(Small(0.5), 20);
        var tilted = ModelOf(Small(0.51), 20);

        fair.IsFair.ShouldBe(Lab06Theory.For(Small(0.5)).IsFair);
        fair.IsFair.ShouldBeTrue();
        fair.HasArcsine.ShouldBeTrue();
        fair.TimeCaption(En.Lab06).ShouldBeNull();
        var curve = fair.ArcsineCurve();
        curve.Count.ShouldBe(401);
        curve[0].X.ShouldBe(0.0025);
        curve[^1].X.ShouldBe(0.9975);
        curve[200].Y.ShouldBe(1 / (Math.PI * Math.Sqrt(0.25)), 1e-12);
        (fair.Pack().Layout[StageLayout.WalksFlagsIndex] & StageLayout.WalksFlagFair).ShouldBe(StageLayout.WalksFlagFair);
        tilted.IsFair.ShouldBeFalse();
        Lab06ChartModel.NotComputed(Small(0.5), 20).IsFair.ShouldBeTrue();
    }

    [Fact]
    public void Time_NotFair_HasNoCurveAndCaption()
    {
        var model = ModelOf(Small(0.3), 20);

        model.HasArcsine.ShouldBeFalse();
        model.ArcsineCurve().ShouldBeEmpty();
        model.TimeCaption(En.Lab06).ShouldBe(En.Lab06.ArcsineOnlyAtHalf);
        (model.Pack().Layout[StageLayout.WalksFlagsIndex] & StageLayout.WalksFlagFair).ShouldBe(0);
    }

    [Fact]
    public void Time_AtStepZero_IsEmptyWithCaption()
    {
        foreach (var p in new[] { 0.5, 0.3 })
        {
            var model = ModelOf(Small(p), 0);

            model.IsTimeEmpty.ShouldBeTrue();
            model.HasTimeBars.ShouldBeFalse();
            model.TimeDensities.ShouldAllBe(density => density == 0);
            model.TimeCaption(En.Lab06).ShouldBe(En.Lab06.NoStepsYet);
            model.TimeYMax.ShouldBe(ChartTicks.FittedMax(2.0));
            (model.Pack().Layout[StageLayout.WalksFlagsIndex] & StageLayout.WalksFlagTimeEmpty).ShouldBe(StageLayout.WalksFlagTimeEmpty);
        }
    }

    [Fact]
    public void Update_WithHeldAxes_PacksThem()
    {
        var parameters = Small(0.6);
        var computation = Filled(parameters);
        var held = new Lab06Axes(-12, 7);

        var model = Lab06ChartModel.Reusable().Update(computation.Run.Snapshot(10), parameters, computation, held, Seed.Default);
        var geometry = model.Pack().Geometry;

        model.Axes.ShouldBe(held);
        model.Axes.ShouldNotBe(Lab06ChartModel.AxesFor(parameters));
        geometry[StageLayout.WalksPathsYMinIndex].ShouldBe(-12);
        geometry[StageLayout.WalksPathsYMaxIndex].ShouldBe(7);
        geometry[StageLayout.WalksPositionsXMinIndex].ShouldBe(-12);
        geometry[StageLayout.WalksPositionsXMaxIndex].ShouldBe(7);
        (geometry[StageLayout.WalksPathsXMinIndex], geometry[StageLayout.WalksPathsXMaxIndex]).ShouldBe((0.0, 20.0));
        Should.Throw<ArgumentException>(() => Lab06ChartModel.Reusable()
            .Update(computation.Run.Snapshot(10), parameters, computation, new Lab06Axes(1, 1), Seed.Default));
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData()
    {
        var parameters = Small(0.5, 2_000, 500);
        var theory = Lab06Theory.For(parameters);
        var binomial = new Binomial(2_000, 0.5);
        var (lower, upper) = binomial.DisplayRange;

        var model = Lab06ChartModel.NotComputed(parameters, 2_000);

        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.NoData.ShouldBeTrue();
        (model.Progress, model.Prefix).ShouldBe((2_000, 2_000));
        model.TagKind.ShouldBe(StageTagKind.None);
        model.Axes.ShouldBe(Lab06ChartModel.AxesFor(parameters));
        model.MeanSlope.ShouldBe(0);
        model.Grid.Count.ShouldBe(800);
        model.BandHalfWidth(799).ShouldBe(theory.BandHalfWidthAt(2_000));
        (model.DrawnPathCount, model.PointsPerPath).ShouldBe((0, 0));
        model.PositionBars.ShouldBeEmpty();
        // The markers of the display range inside the x axis.
        var inside = Enumerable.Range(lower, upper - lower + 1)
            .Where(j => (2 * j) - 2_000 + 1 > model.PositionsXMin && (2 * j) - 2_000 - 1 < model.PositionsXMax)
            .ToArray();
        model.PositionMasses.Count.ShouldBe(inside.Length);
        model.PositionMasses[0].ShouldBe(new ChartPoint(2 * inside[0] - 2_000, binomial.Mass(inside[0])));
        model.HasArcsine.ShouldBeTrue();
        model.HasTimeBars.ShouldBeFalse();
        model.HasCounters.ShouldBeFalse();
        var (_, layout) = model.Pack();
        layout[StageLayout.WalksHasCaptionIndex].ShouldBe(1);
        layout[StageLayout.WalksFlagsIndex].ShouldBe(StageLayout.WalksFlagFair | StageLayout.WalksFlagNoData);

        var live = Lab06ChartModel.NotComputed(parameters, 2_000, caption: false);
        live.Caption(En.Lab).ShouldBeNull();
        live.NoData.ShouldBeTrue();
    }

    [Fact]
    public void NotComputed_AtProgressAboveZero_HasNoPathsBarsOrCounters()
    {
        var parameters = Small(0.3, 20, 250);

        var model = Lab06ChartModel.NotComputed(parameters, 13, caption: false);

        model.Prefix.ShouldBe(13);
        (model.DrawnPathCount, model.PointsPerPath).ShouldBe((0, 0));
        model.PositionBars.ShouldBeEmpty();
        model.PositionMasses.ShouldNotBeEmpty();
        model.HasBars.ShouldBeFalse();
        model.HasCounters.ShouldBeFalse();
        model.HasTimeBars.ShouldBeFalse();
        (model.Below, model.Above, model.BelowLabel(En.Lab06), model.AboveLabel(En.Lab06)).ShouldBe((0, 0, null, null));
        model.PathsCaption(En.Lab06).ShouldBeNull();
        model.PositionsCaption(En.Lab06).ShouldBe("Step 13 of 20");
        var (geometry, layout) = model.Pack();
        layout[StageLayout.WalksDrawnPathCountIndex].ShouldBe(0);
        layout[StageLayout.WalksPointsPerPathIndex].ShouldBe(0);
        layout[StageLayout.WalksPathCountIndex].ShouldBe(250);
        (layout[StageLayout.WalksBelowIndex], layout[StageLayout.WalksAboveIndex]).ShouldBe((0, 0));
        layout[StageLayout.WalksFlagsIndex].ShouldBe(StageLayout.WalksFlagNoData);
        var unpacked = Lab06ChartModel.Unpack(geometry, layout);
        unpacked.NoData.ShouldBeTrue();
        unpacked.PositionBars.ShouldBeEmpty();
        unpacked.PositionMasses.ShouldBe(model.PositionMasses);
    }

    [Fact]
    public void Update_CopiesValues_HeldViewNeverReadsTheRun()
    {
        var parameters = Small(0.5, 20, 5);
        var computation = Filled(parameters);
        var model = Lab06ChartModel.Reusable();

        model.Update(computation.Run.Snapshot(17), parameters, computation, Lab06ChartModel.AxesFor(parameters), Seed.Default);

        computation.PositionReads.ShouldBe(18 * 5);
        var path = model.Path(3).ToArray();
        computation.Fail = true;
        var (geometry, layout) = model.Pack(updating: true);
        var copy = model.Copy();
        var unpacked = Lab06ChartModel.Unpack(geometry, layout);
        computation.PositionReads.ShouldBe(18 * 5);
        copy.Path(3).ShouldBe(path);
        unpacked.Path(3).ShouldBe(path);
        unpacked.TagKind.ShouldBe(StageTagKind.None);
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV7KindWalks()
    {
        var parameters = Small(0.5, 300, 250);
        var computation = Filled(parameters, ready: 120);
        var models = new[]
        {
            Lab06ChartModel.From(computation.Run.Snapshot(100), parameters, computation),
            Lab06ChartModel.Reusable().Update(computation.Run.Provisional(200), parameters, computation, new Lab06Axes(-30, 25), Seed.Default),
            Lab06ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab06ChartModel.From(computation.Run.Snapshot(100), parameters, computation, compact: true),
            Lab06ChartModel.NotComputed(Small(0.3, 20, 5), 9),
            Lab06ChartModel.NotComputed(Small(0.3, 20, 5), 0, caption: false, compact: true),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindWalks);
            layout[23].ShouldBe(0);

            ShouldBeTheChartOf(Lab06ChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
        }

        var (g, l) = models[0].Pack();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 6;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindTests;
        var geometry0 = g.ToArray();
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab06ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab06ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab06ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_GeometryHeaderIsTwelveLong()
    {
        var parameters = Small(0.3, 20, 5);
        var model = ModelOf(parameters, 10);

        var (geometry, layout) = model.Pack();

        StageLayout.WalksGeometryHeaderLength.ShouldBe(12);
        layout[StageLayout.WalksGridOffsetIndex].ShouldBe(12);
        geometry[..12].ToArray().ShouldBe(
        [
            0, 20, model.YMin, model.YMax,
            model.YMin, model.YMax, 0, model.PositionsYMax,
            0, model.TimeYMax,
            2 * 0.3 - 1, Lab06Theory.For(parameters).MeanAt(10),
        ]);
        geometry[12].ShouldBe(0);
        geometry[12 + 20].ShouldBe(20);
        layout[StageLayout.WalksYOffsetIndex].ShouldBe(12 + 21);
        layout[StageLayout.WalksBandOffsetIndex].ShouldBe(12 + 21 + (5 * 11));
        layout[StageLayout.WalksBarsOffsetIndex].ShouldBe(12 + 21 + (5 * 11) + 21);
        var b = layout[StageLayout.WalksBarCountIndex];
        layout[StageLayout.WalksMassOffsetIndex].ShouldBe(layout[StageLayout.WalksBarsOffsetIndex] + (2 * b));
        layout[StageLayout.WalksTimeOffsetIndex].ShouldBe(layout[StageLayout.WalksMassOffsetIndex] + b);
        geometry.Length.ShouldBe(layout[StageLayout.WalksTimeOffsetIndex] + 20);
        (layout[StageLayout.WalksStepsIndex], layout[StageLayout.WalksGridCountIndex]).ShouldBe((20, 21));
        layout[StageLayout.WalksSmallPlotHeightIndex].ShouldBe(400);
    }

    [Fact]
    public void Pack_FlagsCarryFairNoDataAndTimeEmpty()
    {
        static int FlagsOf(Lab06ChartModel model) => model.Pack().Layout[StageLayout.WalksFlagsIndex];

        FlagsOf(ModelOf(Small(0.3), 10)).ShouldBe(0);
        FlagsOf(ModelOf(Small(0.5), 10)).ShouldBe(StageLayout.WalksFlagFair);
        FlagsOf(ModelOf(Small(0.5), 0)).ShouldBe(StageLayout.WalksFlagFair | StageLayout.WalksFlagTimeEmpty);
        FlagsOf(Lab06ChartModel.NotComputed(Small(0.3), 10)).ShouldBe(StageLayout.WalksFlagNoData);
        FlagsOf(Lab06ChartModel.NotComputed(Small(0.5), 0))
            .ShouldBe(StageLayout.WalksFlagFair | StageLayout.WalksFlagNoData | StageLayout.WalksFlagTimeEmpty);
        (StageLayout.WalksFlagFair, StageLayout.WalksFlagNoData, StageLayout.WalksFlagTimeEmpty).ShouldBe((1, 2, 4));
    }

    [Fact]
    public void Compact_DrawsPathsBandAndMeanOnly()
    {
        var parameters = Small(0.5, 20, 250);
        var full = ModelOf(parameters, 20);

        var model = ModelOf(parameters, 20, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.HasSmallPlots.ShouldBeFalse();
        model.DrawnPathCount.ShouldBe(full.DrawnPathCount);
        model.Path(0).ShouldBe(full.Path(0));
        model.BandHalfWidth(20).ShouldBe(full.BandHalfWidth(20));
        model.MeanSlope.ShouldBe(full.MeanSlope);
        model.PositionBars.ShouldBeEmpty();
        model.PositionMasses.ShouldBeEmpty();
        model.HasCounters.ShouldBeFalse();
        model.HasTimeBars.ShouldBeFalse();
        model.HasArcsine.ShouldBeFalse();
        (model.PathsCaption(En.Lab06), model.PositionsCaption(En.Lab06), model.TimeCaption(En.Lab06), model.Caption(En.Lab)).ShouldBe((null, null, null, null));
        model.PositionsYTicks().ShouldBeEmpty();
        model.TimeXTicks().ShouldBeEmpty();
        var (_, layout) = model.Pack();
        layout[StageLayout.WalksSmallPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.WalksBarCountIndex].ShouldBe(0);
        (layout[StageLayout.WalksBelowIndex], layout[StageLayout.WalksAboveIndex]).ShouldBe((0, 0));
        Lab06ChartModel.NotComputed(parameters, 0, caption: false, compact: true).HasSmallPlots.ShouldBeFalse();
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Small(0.4, 300, 20);
        var computation = Filled(parameters);
        var axes = Lab06ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 50, 120, 200, 300 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab06ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes, Seed.Default).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes, Seed.Default).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes, Seed.Default).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab06ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    private static void ShouldBeTheChartOf(Lab06ChartModel actual, Lab06ChartModel expected)
    {
        (actual.PathCount, actual.Steps, actual.DrawnPathCount, actual.PointsPerPath)
            .ShouldBe((expected.PathCount, expected.Steps, expected.DrawnPathCount, expected.PointsPerPath));
        (actual.Progress, actual.Prefix, actual.TagKind).ShouldBe((expected.Progress, expected.Prefix, expected.TagKind));
        (actual.HasCaption, actual.NoData, actual.IsCompact, actual.IsFair, actual.IsTimeEmpty)
            .ShouldBe((expected.HasCaption, expected.NoData, expected.IsCompact, expected.IsFair, expected.IsTimeEmpty));
        actual.Axes.ShouldBe(expected.Axes);
        (actual.PositionsYMax, actual.TimeYMax).ShouldBe((expected.PositionsYMax, expected.TimeYMax));
        (actual.MeanSlope, actual.MeanAtPrefix).ShouldBe((expected.MeanSlope, expected.MeanAtPrefix));
        (actual.Below, actual.Above).ShouldBe((expected.Below, expected.Above));
        (actual.PathsCaption(En.Lab06), actual.PositionsCaption(En.Lab06), actual.TimeCaption(En.Lab06), actual.Caption(En.Lab))
            .ShouldBe((expected.PathsCaption(En.Lab06), expected.PositionsCaption(En.Lab06), expected.TimeCaption(En.Lab06), expected.Caption(En.Lab)));
        actual.Grid.ShouldBe(expected.Grid);
        for (var j = 0; j < expected.DrawnPathCount; j++)
        {
            actual.Path(j).ShouldBe(expected.Path(j));
        }

        for (var i = 0; i < expected.Grid.Count; i++)
        {
            actual.BandHalfWidth(i).ShouldBe(expected.BandHalfWidth(i));
        }

        actual.PositionBars.ShouldBe(expected.PositionBars);
        actual.PositionMasses.ShouldBe(expected.PositionMasses);
        actual.TimeDensities.ShouldBe(expected.TimeDensities);
    }

    // LAB06's defaults: p 0.5, K 500.
    private static Lab06Parameters Defaults() => Lab06Parameters.From(Lab06.Definition.Defaults());

    [Fact]
    public void AxesFor_SmallKInsideBand_EdgeMovesOutward()
    {
        // K 10, p 0.5: +- 2.5 sqrt(10) = +- 7.9 inward to +- 6, inside the band's ends +- 6.3, which
        // move each edge outward to +- 8.
        Lab06ChartModel.AxesFor(Small(0.5, 10)).ShouldBe(new Lab06Axes(-9, 9));
    }

    [Fact]
    public void AxesFor_Tilted_EndsOnParityLattice()
    {
        var axes = Lab06ChartModel.AxesFor(Small(0.6, 100));

        axes.ShouldBe(new Lab06Axes(-25, 45));
        ((axes.PathsYMin + 1 - 100) % 2).ShouldBe(0);
        ((axes.PathsYMax - 1 - 100) % 2).ShouldBe(0);
    }

    [Fact]
    public void AxesFor_Default_BandSpansEightyPercentOfSupport()
    {
        var parameters = Defaults();
        (parameters.UpProbability, parameters.Steps).ShouldBe((0.5, 500));

        var axes = Lab06ChartModel.AxesFor(parameters);

        // DS-18 on [first, last]: the band at K, 2 x BandZ sd wide, spans at least 80 % of it.
        var band = 2 * Lab06Theory.For(parameters).BandHalfWidthAt(500);
        (band / (axes.PathsYMax - axes.PathsYMin - 2)).ShouldBeGreaterThanOrEqualTo(0.8);
    }

    [Fact]
    public void PositionsXLabelTicks_Default_EndsAreSupportValues()
    {
        var model = Lab06ChartModel.NotComputed(Defaults(), 500);

        var ticks = model.PositionsXLabelTicks();

        ticks.ShouldBe(model.YLabelTicks());
        ticks[0].ShouldBeGreaterThanOrEqualTo(model.SupportMin);
        ticks[^1].ShouldBeLessThanOrEqualTo(model.SupportMax);
        ticks.ShouldAllBe(tick => (tick - 500) % 2 == 0);
        ticks.ShouldNotContain(model.PositionsXMin);
        ticks.ShouldNotContain(model.PositionsXMax);
    }

    [Fact]
    public void TimeYMax_ArcsinePole_DoesNotSetRange()
    {
        var model = Lab06ChartModel.NotComputed(Defaults(), 500);

        model.HasArcsine.ShouldBeTrue();
        model.ArcsineCurve().Max(point => point.Y).ShouldBeGreaterThan(model.TimeYMax);
        model.TimeYMax.ShouldBe(ChartTicks.FittedMax(Lab06ChartModel.TimeDensityFloor));
    }

    [Fact]
    public void PositionsYLabelTicks_Default_LabelsZero()
    {
        var model = Lab06ChartModel.NotComputed(Defaults(), 500);

        var ticks = model.PositionsYLabelTicks();

        ticks[0].ShouldBe(0);
        (model.PositionsYMax - ticks[^1]).ShouldBeLessThanOrEqualTo(0.05 * model.PositionsYMax);
        model.PositionsYTicks().ShouldNotContain(0);
    }

    [Fact]
    public void TimeYLabelTicks_Default_LabelsZero()
    {
        var model = Lab06ChartModel.NotComputed(Defaults(), 500);

        var ticks = model.TimeYLabelTicks();

        ticks[0].ShouldBe(0);
        (model.TimeYMax - ticks[^1]).ShouldBeLessThanOrEqualTo(0.05 * model.TimeYMax);
        model.TimeYTicks().ShouldNotContain(0);
    }

    // A Lab06Run behind the chart model's seam, counting the positions read.
    internal sealed class RunComputation(Lab06Run run) : ILab06Computation
    {
        public Lab06Run Run { get; } = run;

        public int PositionReads { get; set; }

        public bool Fail { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab06Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab06Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab06Snapshot Provisional(int progress) => Run.Provisional(progress);

        public int Position(int path, int step)
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }

            PositionReads++;
            return Run.Position(path, step);
        }
    }
}
