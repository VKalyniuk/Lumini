using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB13's chart model (spec Q-064, Stage module: layout v15 and the joint kind, The joint chart,
// The slice chart): the axes, the shown pair's points with their in-slice flags, the band, the
// ellipses' factor, the marginals with their current ranges and maxima, the slice bars and theory,
// the flags, NoData, compact, and layout v15's joint kind.
public class Lab13ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-12;

    // The defaults: normal, rho 0.6, sigma_x = sigma_y = 1, n 500, x0 1, z off, ellipses on.
    internal static Lab13Parameters Defaults() => Lab13Parameters.From(Lab13.Definition.Defaults());

    internal static RunComputation Filled(Lab13Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab13Run(parameters, seed ?? Seed.Default)
            : Lab13Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab13ChartModel ModelOf(Lab13Parameters parameters, int progress, Lab13Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab13ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    private static int Flags(Lab13ChartModel model) => model.Pack().Layout[StageLayout.JointFlagsIndex];

    private static double[] Geometry(Lab13ChartModel model) => model.Pack().Geometry.ToArray();

    // ------------------------------------------------------------------------------------- axes

    [Fact]
    public void Axes_AreAxisRangeTimesSigma()
    {
        var parameters = Defaults() with { ScaleX = 1.5, ScaleY = 0.8 };

        var axes = Lab13ChartModel.AxesFor(parameters);

        axes.ShouldBe(new Lab13Axes(-4.5 * 1.5, 4.5 * 1.5, -4.5 * 0.8, 4.5 * 0.8));
        Lab13.AxisRange.ShouldBe(4.5);
        var geometry = Geometry(ModelOf(parameters, 100));
        geometry[..4].ShouldBe([axes.XMin, axes.XMax, axes.YMin, axes.YMax]);

        // From the parameters only: the progress never moves them.
        ModelOf(parameters, 3).Axes.ShouldBe(axes);
        Lab13ChartModel.NotComputed(parameters, 0).Axes.ShouldBe(axes);
    }

    // ----------------------------------------------------------------------------------- points

    [Fact]
    public void Points_ArePrefixPairsFromTheAccessors()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, ready: 50);

        var model = Lab13ChartModel.From(computation.Run.Provisional(80), parameters, computation);

        (model.Progress, model.Prefix, model.PointCount, model.SampleSize).ShouldBe((80, 50, 50, 500));
        model.TagKind.ShouldBe(StageTagKind.Provisional);
        computation.Reads.ShouldBe(3 * 50);
        computation.HighestPoint.ShouldBe(49);
        for (var t = 0; t < 50; t++)
        {
            model.PointX(t).ShouldBe(computation.Run.X(t));
            model.PointY(t).ShouldBe(computation.Run.Y(t));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => model.PointX(50));
        var (geometry, layout) = model.Pack();
        (layout[StageLayout.JointPointCountIndex], layout[StageLayout.JointSampleSizeIndex]).ShouldBe((50, 500));
        geometry[StageLayout.JointGeometryHeaderLength + (3 * 7)].ShouldBe(model.PointX(7));
        geometry[StageLayout.JointGeometryHeaderLength + (3 * 7) + 1].ShouldBe(model.PointY(7));
    }

    [Fact]
    public void Points_IndependentOn_AreSigmaTimesZ()
    {
        var parameters = Defaults() with { ScaleX = 1.5, ScaleY = 0.8, ShowsIndependent = true };
        var computation = Filled(parameters);
        var unit = Filled(Defaults());

        var model = Lab13ChartModel.From(computation.Run.Snapshot(200), parameters, computation);

        model.Independent.ShouldBeTrue();
        model.PointCount.ShouldBe(200);
        for (var t = 0; t < 200; t++)
        {
            model.PointX(t).ShouldBe(computation.Run.IndependentX(t));
            model.PointY(t).ShouldBe(computation.Run.IndependentY(t));
            model.PointX(t).ShouldBe(1.5 * unit.Run.IndependentX(t), Tolerance);
            model.PointY(t).ShouldBe(0.8 * unit.Run.IndependentY(t), Tolerance);
        }

        (Flags(model) & StageLayout.JointFlagIndependent).ShouldBe(StageLayout.JointFlagIndependent);
    }

    [Fact]
    public void Points_NonNormalWithStoredZOn_AreTheCorrelatedPair()
    {
        var parameters = Defaults() with { Family = Lab13Family.StudentT, ShowsIndependent = true };
        var computation = Filled(parameters);

        var model = Lab13ChartModel.From(computation.Run.Snapshot(200), parameters, computation);

        model.Independent.ShouldBeFalse();
        for (var t = 0; t < 200; t++)
        {
            model.PointX(t).ShouldBe(computation.Run.X(t));
            model.PointY(t).ShouldBe(computation.Run.Y(t));
        }

        (Flags(model) & StageLayout.JointFlagIndependent).ShouldBe(0);
        model.ScatterCaption(En.Lab, En.Lab13).ShouldNotBe(En.Lab13.IndependentCaption);
    }

    [Fact]
    public void Points_InSliceFlag_MatchesInSlice()
    {
        foreach (var parameters in new[] { Defaults(), Defaults() with { ShowsIndependent = true, SliceCentre = -0.5 } })
        {
            var computation = Filled(parameters);
            var snapshot = computation.Run.Snapshot(500);

            var model = Lab13ChartModel.From(snapshot, parameters, computation);

            var inSlice = Enumerable.Range(0, 500).Where(computation.Run.InSlice).ToArray();
            inSlice.Length.ShouldBeGreaterThan(0);
            Enumerable.Range(0, 500).Where(model.IsPointInSlice).ShouldBe(inSlice);
            model.SliceCount.ShouldBe(snapshot.SliceCount);
            inSlice.Length.ShouldBe(snapshot.SliceCount);
            var (geometry, layout) = model.Pack();
            layout[StageLayout.JointSliceCountIndex].ShouldBe(snapshot.SliceCount);
            for (var t = 0; t < 500; t++)
            {
                geometry[StageLayout.JointGeometryHeaderLength + (3 * t) + 2].ShouldBe(computation.Run.InSlice(t) ? 1 : 0);
            }
        }
    }

    [Fact]
    public void Points_OutsideHeldAxes_AreCountedInTheCaption()
    {
        var parameters = Defaults();
        var held = new Lab13Axes(-1, 1, -1.2, 1.2);

        var model = ModelOf(parameters, 500, held);

        var expected = Enumerable.Range(0, 500).Count(t =>
            !(model.PointX(t) >= -1 && model.PointX(t) <= 1 && model.PointY(t) >= -1.2 && model.PointY(t) <= 1.2));
        expected.ShouldBeGreaterThan(0);
        model.PointsOutside.ShouldBe(expected);
        Enumerable.Range(0, 500).Count(t => !model.IsPointInside(t)).ShouldBe(expected);
        model.ScatterCaption(En.Lab, En.Lab13).ShouldBe(En.Lab13.ScatterOutside(expected, 500));
        model.Pack().Layout[StageLayout.JointPointsOutsideIndex].ShouldBe(expected);

        // The independent view's caption comes first, the DEC-54 caption last, joined with " · ".
        var independent = ModelOf(parameters with { ShowsIndependent = true }, 500, held);
        independent.ScatterCaption(En.Lab, En.Lab13).ShouldBe(
            En.Lab13.IndependentCaption + Lab13Text.CaptionSeparator + En.Lab13.ScatterOutside(independent.PointsOutside, 500));
        Lab13ChartModel.NotComputed(parameters with { ShowsIndependent = true }, 7).ScatterCaption(En.Lab, En.Lab13).ShouldBe(
            En.Lab13.IndependentCaption + Lab13Text.CaptionSeparator + En.Lab.AboveLevelCaption);
        Lab13ChartModel.NotComputed(parameters, 7).ScatterCaption(En.Lab, En.Lab13).ShouldBe(En.Lab.AboveLevelCaption);
        var inside = ModelOf(parameters, 500, new Lab13Axes(-100, 100, -100, 100));
        (inside.PointsOutside, inside.ScatterCaption(En.Lab, En.Lab13)).ShouldBe((0, null));
    }

    // ------------------------------------------------------------------------------------- band

    [Fact]
    public void Band_EdgesAreSigmaXTimesX0PlusMinusQuarter()
    {
        var parameters = Defaults() with { ScaleX = 1.5, SliceCentre = -2 };

        var model = ModelOf(parameters, 100);

        model.BandLeft.ShouldBe(1.5 * (-2 - 0.25), Tolerance);
        model.BandRight.ShouldBe(1.5 * (-2 + 0.25), Tolerance);
        model.BandCentre.ShouldBe(-3, Tolerance);
        var geometry = Geometry(model);
        (geometry[StageLayout.JointBandLeftIndex], geometry[StageLayout.JointBandRightIndex]).ShouldBe((model.BandLeft, model.BandRight));
        Lab13ChartModel.NotComputed(parameters, 0).BandLeft.ShouldBe(model.BandLeft);
    }

    // --------------------------------------------------------------------------------- ellipses

    [Fact]
    public void Ellipses_OnlyForNormalWithEllipseOn()
    {
        var parameters = Defaults() with { ScaleX = 1.5, ScaleY = 0.8, Correlation = -0.4 };

        var normal = ModelOf(parameters, 100);

        normal.HasEllipses.ShouldBeTrue();
        (Flags(normal) & StageLayout.JointFlagEllipses).ShouldBe(StageLayout.JointFlagEllipses);
        (normal.L11, normal.L21, normal.L22).ShouldBe((1.5, -0.4 * 0.8, 0.8 * Math.Sqrt(1 - 0.16)));
        var geometry = Geometry(normal);
        geometry[StageLayout.JointL11Index..(StageLayout.JointL22Index + 1)].ShouldBe([normal.L11, normal.L21, normal.L22]);

        ModelOf(parameters with { ShowsEllipses = false }, 100).HasEllipses.ShouldBeFalse();
        foreach (var family in new[] { Lab13Family.StudentT, Lab13Family.Mixture, Lab13Family.Parabola })
        {
            var model = ModelOf(parameters with { Family = family }, 100);
            model.HasEllipses.ShouldBeFalse();
            (Flags(model) & StageLayout.JointFlagEllipses).ShouldBe(0);
        }

        Lab13ChartModel.NotComputed(parameters, 0).HasEllipses.ShouldBeTrue();
    }

    [Fact]
    public void Ellipses_IndependentOn_AreTheUnrotatedL()
    {
        var parameters = Defaults() with { ScaleX = 1.5, ScaleY = 0.8, Correlation = 0.9, ShowsIndependent = true };

        var model = ModelOf(parameters, 100);

        model.HasEllipses.ShouldBeTrue();
        (model.L11, model.L21, model.L22).ShouldBe((1.5, 0.0, 0.8));
        var geometry = Geometry(model);
        (geometry[StageLayout.JointL11Index], geometry[StageLayout.JointL21Index], geometry[StageLayout.JointL22Index])
            .ShouldBe((1.5, 0.0, 0.8));
    }

    // -------------------------------------------------------------------------------- marginals

    [Fact]
    public void Marginals_PackTheSnapshotHistograms()
    {
        var parameters = Defaults() with { ScaleX = 1.5 };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(300);

        var model = Lab13ChartModel.From(snapshot, parameters, computation);

        var (geometry, layout) = model.Pack();
        var xAt = layout[StageLayout.JointMarginalXOffsetIndex];
        var yAt = layout[StageLayout.JointMarginalYOffsetIndex];
        layout[StageLayout.JointMarginalBinCountIndex].ShouldBe(36);
        for (var b = 0; b < 36; b++)
        {
            model.MarginalXDensity(b).ShouldBe(snapshot.MarginalX.Density(b).Value);
            model.MarginalYDensity(b).ShouldBe(snapshot.MarginalY.Density(b).Value);
            geometry[xAt + b].ShouldBe(model.MarginalXDensity(b));
            geometry[yAt + b].ShouldBe(model.MarginalYDensity(b));

            // count / (k x bin width), Below and Above in k (Q-063 R5).
            var width = 2 * 4.5 * 1.5 / 36;
            model.MarginalXDensity(b).ShouldBe(snapshot.MarginalX.Counts[b] / (300 * width), Tolerance);
        }

        snapshot.MarginalX.Total.ShouldBe(300);
        (model.MarginalXHalfRange, model.MarginalYHalfRange).ShouldBe((4.5 * 1.5, 4.5));
    }

    [Fact]
    public void Marginals_DuringScaleDrag_PackCurrentBinRangeOnHeldAxes()
    {
        var start = Defaults();
        var dragged = start with { ScaleX = 1.5, ScaleY = 2 };
        var held = Lab13ChartModel.AxesFor(start);

        var model = ModelOf(dragged, 500, held);

        model.Axes.ShouldBe(held);
        var geometry = Geometry(model);
        geometry[..4].ShouldBe([-4.5, 4.5, -4.5, 4.5]);
        geometry[StageLayout.JointMarginalXHalfRangeIndex].ShouldBe(4.5 * 1.5);
        geometry[StageLayout.JointMarginalYHalfRangeIndex].ShouldBe(4.5 * 2);
        (geometry[StageLayout.JointSliceBinMinIndex], geometry[StageLayout.JointSliceBinMaxIndex]).ShouldBe((-9.0, 9.0));
    }

    [Fact]
    public void Marginals_HaveSeparateDensityMaxima()
    {
        var parameters = Defaults() with { ScaleX = 0.5, ScaleY = 2 };

        var model = ModelOf(parameters, 500);

        var xMax = Enumerable.Range(0, 36).Max(model.MarginalXDensity);
        var yMax = Enumerable.Range(0, 36).Max(model.MarginalYDensity);
        (model.MarginalXDensityMax, model.MarginalYDensityMax).ShouldBe((xMax, yMax));
        xMax.ShouldBeGreaterThan(2 * yMax);
        var geometry = Geometry(model);
        (geometry[StageLayout.JointMarginalXDensityMaxIndex], geometry[StageLayout.JointMarginalYDensityMaxIndex]).ShouldBe((xMax, yMax));
    }

    // ------------------------------------------------------------------------------------ slice

    [Fact]
    public void Slice_TheoryOnlyWithHasSliceTheory()
    {
        var normal = ModelOf(Defaults(), 500);

        normal.HasSliceTheory.ShouldBeTrue();
        (Flags(normal) & StageLayout.JointFlagSliceTheory).ShouldBe(StageLayout.JointFlagSliceTheory);
        var (geometry, layout) = normal.Pack();
        var at = layout[StageLayout.JointSliceOffsetIndex] + 24;
        geometry.Length.ShouldBe(at + 41);
        geometry[at + 20].ShouldBe(normal.SliceTheoryDensity(20));

        foreach (var family in new[] { Lab13Family.StudentT, Lab13Family.Mixture, Lab13Family.Parabola })
        {
            var model = ModelOf(Defaults() with { Family = family }, 500);
            model.HasSliceTheory.ShouldBeFalse();
            (Flags(model) & StageLayout.JointFlagSliceTheory).ShouldBe(0);
            var (g, l) = model.Pack();
            g.Length.ShouldBe(l[StageLayout.JointSliceOffsetIndex] + 24);
            Enumerable.Range(0, 41).ShouldAllBe(i => double.IsNaN(model.SliceTheoryDensity(i)));
        }
    }

    [Fact]
    public void Slice_TheoryDensity_IsNormalAtBandCentre()
    {
        var parameters = Defaults() with { Correlation = 0.6, ScaleY = 1.5, SliceCentre = 1 };
        var cases = new[]
        {
            (Parameters: parameters, Mean: 0.6 * 1.5 * 1, Sd: 1.5 * 0.8),
            (Parameters: parameters with { ShowsIndependent = true }, Mean: 0.0, Sd: 1.5),
        };

        foreach (var (p, mean, sd) in cases)
        {
            var model = ModelOf(p, 500);

            (model.SliceBinMin, model.SliceBinMax).ShouldBe((-4.5 * 1.5, 4.5 * 1.5));
            model.SliceTheoryAt(0).ShouldBe(-4.5 * 1.5, Tolerance);
            model.SliceTheoryAt(40).ShouldBe(4.5 * 1.5, Tolerance);
            for (var i = 0; i < 41; i++)
            {
                var y = -6.75 + (13.5 * i / 40);
                model.SliceTheoryAt(i).ShouldBe(y, Tolerance);
                var z = (y - mean) / sd;
                model.SliceTheoryDensity(i).ShouldBe(Math.Exp(-z * z / 2) / (sd * Math.Sqrt(2 * Math.PI)), Tolerance);
            }
        }
    }

    [Fact]
    public void Slice_EmptyFlagAndNoBars()
    {
        var parameters = Defaults() with { Points = 20, SliceCentre = 2.5 };
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(20);
        snapshot.SliceCount.ShouldBe(0);

        var model = Lab13ChartModel.From(snapshot, parameters, computation);

        model.SliceEmpty.ShouldBeTrue();
        (Flags(model) & StageLayout.JointFlagSliceEmpty).ShouldBe(StageLayout.JointFlagSliceEmpty);
        Enumerable.Range(0, 24).ShouldAllBe(j => double.IsNaN(model.SliceDensity(j)));
        Lab13StageSvg.SliceBars(model).ShouldBeEmpty();
        Enumerable.Range(0, 20).ShouldAllBe(t => !model.IsPointInSlice(t));

        // A filled slice has bars; NoData is never empty.
        var full = ModelOf(Defaults(), 500);
        full.SliceEmpty.ShouldBeFalse();
        Enumerable.Range(0, 24).ShouldContain(j => full.SliceDensity(j) > 0);
        Lab13ChartModel.NotComputed(parameters, 20).SliceEmpty.ShouldBeFalse();
    }

    [Fact]
    public void Slice_YMaxIsElevenTenthsOfLargerValue()
    {
        foreach (var parameters in new[] { Defaults(), Defaults() with { Points = 30 }, Defaults() with { Family = Lab13Family.Mixture } })
        {
            var model = ModelOf(parameters, parameters.Points);

            var bars = Enumerable.Range(0, 24).Select(model.SliceDensity).Where(double.IsFinite).DefaultIfEmpty(0).Max();
            var theory = model.HasSliceTheory ? Enumerable.Range(0, 41).Max(model.SliceTheoryDensity) : 0;
            model.SliceYMax.ShouldBe(1.1 * Math.Max(bars, theory), Tolerance);
            Geometry(model)[StageLayout.JointSliceYMaxIndex].ShouldBe(model.SliceYMax);
        }

        // NoData: the theory alone; neither: 0.
        var notComputed = Lab13ChartModel.NotComputed(Defaults(), 0);
        notComputed.SliceYMax.ShouldBe(1.1 * Enumerable.Range(0, 41).Max(notComputed.SliceTheoryDensity), Tolerance);
        Lab13ChartModel.NotComputed(Defaults() with { Family = Lab13Family.StudentT }, 0).SliceYMax.ShouldBe(0);
    }

    [Fact]
    public void SliceYLabelTicks_PositiveMax_AddsZeroAndTheUpperEndAsTheCanvas()
    {
        // As joint.js endLabels(ticks(0, SliceYMax, 5) above 0, 0, SliceYMax): 0 is an added end
        // label, drawn on the canvas, so the SVG labels it too (DS-20, review V9).
        var model = ModelOf(Defaults(), 500);

        var labels = model.SliceYLabelTicks();

        labels[0].ShouldBe(0);
        labels[^1].ShouldBe(model.SliceYMax);
        labels.Skip(1).Take(labels.Count - 2).ShouldBe(model.SliceYTicks());
        Lab13ChartModel.NotComputed(Defaults() with { Family = Lab13Family.StudentT }, 0).SliceYLabelTicks().ShouldBeEmpty();
    }

    // ------------------------------------------------------------------------------------- pack

    [Fact]
    public void Pack_OffsetsFollowTheHeaderAndPointCount()
    {
        foreach (var progress in new[] { 0, 1, 37, 500 })
        {
            var model = ModelOf(Defaults(), progress);

            var (geometry, layout) = model.Pack();

            StageLayout.JointGeometryHeaderLength.ShouldBe(16);
            layout[StageLayout.JointPointsOffsetIndex].ShouldBe(16);
            layout[StageLayout.JointMarginalXOffsetIndex].ShouldBe(16 + (3 * progress));
            layout[StageLayout.JointMarginalYOffsetIndex].ShouldBe(16 + (3 * progress) + 36);
            layout[StageLayout.JointSliceOffsetIndex].ShouldBe(16 + (3 * progress) + 72);
            geometry.Length.ShouldBe(16 + (3 * progress) + 72 + 24 + 41);
            (layout[StageLayout.JointPointCountIndex], layout[StageLayout.JointSampleSizeIndex]).ShouldBe((progress, 500));
            (layout[StageLayout.ProgressIndex], layout[StageLayout.PrefixIndex]).ShouldBe((progress, progress));
            (layout[StageLayout.JointMarginalBinCountIndex], layout[StageLayout.JointSliceBinCountIndex]).ShouldBe((36, 24));
            layout[StageLayout.JointSmallPlotHeightIndex].ShouldBe(400);
        }
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV15KindJoint()
    {
        var parameters = Defaults() with { Correlation = -0.3, ScaleX = 1.2 };
        var computation = Filled(parameters, ready: 40);
        var models = new[]
        {
            Lab13ChartModel.From(computation.Run.Snapshot(40), parameters, computation),
            Lab13ChartModel.Reusable().Update(computation.Run.Provisional(90), parameters, computation,
                Lab13ChartModel.AxesFor(parameters) with { XMin = -1, XMax = 1 }),
            Lab13ChartModel.From(computation.Run.Snapshot(0), parameters, computation),
            Lab13ChartModel.From(computation.Run.Snapshot(1), parameters, computation),
            ModelOf(parameters with { ShowsIndependent = true }, 500),
            ModelOf(parameters with { Family = Lab13Family.Parabola }, 500),
            ModelOf(parameters, 500, compact: true),
            Lab13ChartModel.NotComputed(parameters, 9),
            Lab13ChartModel.NotComputed(parameters with { Family = Lab13Family.StudentT }, 0, caption: false),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindJoint);

            ShouldBeTheChartOf(Lab13ChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            var (again, againLayout) = Lab13ChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 14;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindCapm;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab13ChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab13ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab13ChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_FlagsCarryEveryBit()
    {
        (StageLayout.JointFlagNoData, StageLayout.JointFlagIndependent, StageLayout.JointFlagEllipses,
            StageLayout.JointFlagSliceTheory, StageLayout.JointFlagHasCaption, StageLayout.JointFlagSliceEmpty)
            .ShouldBe((1, 2, 4, 8, 16, 32));
        var parameters = Defaults();
        const int Ellipses = StageLayout.JointFlagEllipses;
        const int Theory = StageLayout.JointFlagSliceTheory;

        Flags(ModelOf(parameters, 500)).ShouldBe(Ellipses | Theory);
        Flags(ModelOf(parameters, 0)).ShouldBe(Ellipses | Theory | StageLayout.JointFlagSliceEmpty);
        Flags(ModelOf(parameters with { ShowsEllipses = false }, 500)).ShouldBe(Theory);
        Flags(ModelOf(parameters with { ShowsIndependent = true }, 500)).ShouldBe(StageLayout.JointFlagIndependent | Ellipses | Theory);
        Flags(ModelOf(parameters with { Family = Lab13Family.Mixture }, 500)).ShouldBe(0);
        Flags(Lab13ChartModel.NotComputed(parameters, 5, caption: false)).ShouldBe(StageLayout.JointFlagNoData | Ellipses | Theory);
        Flags(Lab13ChartModel.NotComputed(parameters, 5)).ShouldBe(
            StageLayout.JointFlagNoData | Ellipses | Theory | StageLayout.JointFlagHasCaption);

        var (geometry, layout) = ModelOf(parameters with { ShowsIndependent = true }, 0).Pack();
        var unpacked = Lab13ChartModel.Unpack(geometry, layout);
        (unpacked.NoData, unpacked.Independent, unpacked.HasEllipses, unpacked.HasSliceTheory, unpacked.HasCaption, unpacked.SliceEmpty)
            .ShouldBe((false, true, true, true, false, true));
    }

    // ----------------------------------------------------------------------------------- NoData

    [Fact]
    public void NotComputed_HasNoPointsOrBars()
    {
        var parameters = Defaults() with { Points = 5_000 };

        var model = Lab13ChartModel.NotComputed(parameters, 5_000);

        model.NoData.ShouldBeTrue();
        model.HasCaption.ShouldBeTrue();
        (model.Progress, model.Prefix, model.PointCount, model.PointsOutside, model.SliceCount).ShouldBe((5_000, 5_000, 0, 0, 0));
        Enumerable.Range(0, 36).ShouldAllBe(b => double.IsNaN(model.MarginalXDensity(b)) && double.IsNaN(model.MarginalYDensity(b)));
        Enumerable.Range(0, 24).ShouldAllBe(j => double.IsNaN(model.SliceDensity(j)));
        (model.MarginalXDensityMax, model.MarginalYDensityMax).ShouldBe((0.0, 0.0));
        Lab13StageSvg.MarginalBars(model).ShouldBeEmpty();
        Lab13StageSvg.SliceBars(model).ShouldBeEmpty();
        Lab13StageSvg.Dots(model).Out.ShouldBeEmpty();

        // The axes, the band, the ellipses and the slice theory stay.
        model.Axes.ShouldBe(Lab13ChartModel.AxesFor(parameters));
        model.HasEllipses.ShouldBeTrue();
        model.HasSliceTheory.ShouldBeTrue();
        var (geometry, layout) = model.Pack();
        geometry.Length.ShouldBe(16 + 72 + 24 + 41);
        layout[StageLayout.JointPointCountIndex].ShouldBe(0);
        Lab13ChartModel.Unpack(geometry, layout).NoData.ShouldBeTrue();
        Lab13ChartModel.NotComputed(parameters, 7, caption: false).HasCaption.ShouldBeFalse();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab13ChartModel.NotComputed(parameters, 5_001));
    }

    [Fact]
    public void Compact_DrawsScatterMarginalsAndEllipsesOnly()
    {
        var parameters = Defaults() with { ShowsIndependent = true };
        var full = ModelOf(parameters, 500, new Lab13Axes(-1, 1, -1, 1));

        var model = ModelOf(parameters, 500, new Lab13Axes(-1, 1, -1, 1), compact: true);

        model.IsCompact.ShouldBeTrue();
        model.PointCount.ShouldBe(full.PointCount);
        model.PointY(499).ShouldBe(full.PointY(499));
        model.MarginalXDensity(17).ShouldBe(full.MarginalXDensity(17));
        model.HasEllipses.ShouldBeTrue();
        model.ScatterCaption(En.Lab, En.Lab13).ShouldBeNull();
        full.ScatterCaption(En.Lab, En.Lab13).ShouldNotBeNull();
        var (geometry, layout) = model.Pack();
        layout[StageLayout.JointSmallPlotHeightIndex].ShouldBe(0);
        full.Pack().Layout[StageLayout.JointSmallPlotHeightIndex].ShouldBe(400);
        Lab13ChartModel.Unpack(geometry, layout).IsCompact.ShouldBeTrue();
        Lab13ChartModel.NotComputed(parameters, 0, caption: false, compact: true).Pack().Layout[StageLayout.JointSmallPlotHeightIndex].ShouldBe(0);

        // The SVG: no slice highlight, the strips and the ellipses.
        Lab13StageSvg.Dots(model, compact: true).In.ShouldBeEmpty();
        Lab13StageSvg.MarginalBars(model).ShouldNotBeEmpty();
        Lab13StageSvg.EllipsePaths(model).Length.ShouldBe(2);
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Defaults();
        var computation = Filled(parameters);
        var axes = Lab13ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 150, 300, 450, 500 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab13ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            var bytes = 0L;
            foreach (var snapshot in snapshots)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                model.Update(snapshot, parameters, computation, axes);
                model.Pack();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            return bytes;
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab13ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => Lab13ChartModel.From(snapshots[0], parameters, computation)
            .Update(snapshots[0], parameters, computation, axes));
    }

    private static void ShouldBeTheChartOf(Lab13ChartModel actual, Lab13ChartModel expected)
    {
        (actual.PointCount, actual.SampleSize, actual.Progress, actual.Prefix, actual.TagKind)
            .ShouldBe((expected.PointCount, expected.SampleSize, expected.Progress, expected.Prefix, expected.TagKind));
        (actual.HasCaption, actual.NoData, actual.Independent, actual.HasEllipses, actual.HasSliceTheory, actual.SliceEmpty, actual.IsCompact)
            .ShouldBe((expected.HasCaption, expected.NoData, expected.Independent, expected.HasEllipses, expected.HasSliceTheory, expected.SliceEmpty, expected.IsCompact));
        actual.Axes.ShouldBe(expected.Axes);
        (actual.PointsOutside, actual.SliceCount).ShouldBe((expected.PointsOutside, expected.SliceCount));
        new[]
        {
            actual.BandLeft, actual.BandRight, actual.L11, actual.L21, actual.L22, actual.SliceYMax, actual.SliceBinMin,
            actual.SliceBinMax, actual.MarginalXDensityMax, actual.MarginalXHalfRange, actual.MarginalYHalfRange, actual.MarginalYDensityMax,
        }.SequenceEqual(
        [
            expected.BandLeft, expected.BandRight, expected.L11, expected.L21, expected.L22, expected.SliceYMax, expected.SliceBinMin,
            expected.SliceBinMax, expected.MarginalXDensityMax, expected.MarginalXHalfRange, expected.MarginalYHalfRange, expected.MarginalYDensityMax,
        ]).ShouldBeTrue();
        actual.ScatterCaption(En.Lab, En.Lab13).ShouldBe(expected.ScatterCaption(En.Lab, En.Lab13));
        for (var t = 0; t < expected.PointCount; t++)
        {
            (actual.PointX(t), actual.PointY(t), actual.IsPointInSlice(t)).ShouldBe((expected.PointX(t), expected.PointY(t), expected.IsPointInSlice(t)));
        }

        Enumerable.Range(0, 36).Select(actual.MarginalXDensity).SequenceEqual(Enumerable.Range(0, 36).Select(expected.MarginalXDensity)).ShouldBeTrue();
        Enumerable.Range(0, 36).Select(actual.MarginalYDensity).SequenceEqual(Enumerable.Range(0, 36).Select(expected.MarginalYDensity)).ShouldBeTrue();
        Enumerable.Range(0, 24).Select(actual.SliceDensity).SequenceEqual(Enumerable.Range(0, 24).Select(expected.SliceDensity)).ShouldBeTrue();
        Enumerable.Range(0, 41).Select(actual.SliceTheoryDensity).SequenceEqual(Enumerable.Range(0, 41).Select(expected.SliceTheoryDensity)).ShouldBeTrue();
    }

    // A Lab13Run behind the chart model's seam, counting the accessor reads and the highest point read.
    internal sealed class RunComputation(Lab13Run run) : ILab13Computation
    {
        public Lab13Run Run { get; } = run;

        public int Reads { get; set; }

        public int HighestPoint { get; private set; } = -1;

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab13Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab13Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab13Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double X(int point)
        {
            Count(point);
            return Run.X(point);
        }

        public double Y(int point)
        {
            Count(point);
            return Run.Y(point);
        }

        public double IndependentX(int point)
        {
            Count(point);
            return Run.IndependentX(point);
        }

        public double IndependentY(int point)
        {
            Count(point);
            return Run.IndependentY(point);
        }

        public bool InSlice(int point)
        {
            Count(point);
            return Run.InSlice(point);
        }

        private void Count(int point)
        {
            Reads++;
            HighestPoint = Math.Max(HighestPoint, point);
        }
    }
}
