using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB01's chart model (spec Q-006): bars, overlay, axis ranges and the packed draw arrays.
public class Lab01ChartModelTests
{
    private static Lab01Snapshot SnapshotOf(int progress, params (string Id, double Value)[] values)
    {
        var parameterValues = Lab01.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return new Lab01Run(Lab01Parameters.From(parameterValues), Seed.Default).Snapshot(progress);
    }

    [Fact]
    public void Continuous_DensityHeights_AreCountOverTotalTimesWidth()
    {
        var snapshot = SnapshotOf(1_000);
        var histogram = snapshot.Continuous!;

        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Density);

        model.YAxis.ShouldBe(ChartYAxis.Density);
        model.Bars.Count.ShouldBe(40);
        for (var i = 0; i < model.Bars.Count; i++)
        {
            var width = histogram.Edge(i + 1) - histogram.Edge(i);
            model.Bars[i].X0.ShouldBe(histogram.Edge(i));
            model.Bars[i].X1.ShouldBe(histogram.Edge(i + 1));
            model.Bars[i].Height.ShouldBe(histogram.Counts[i] / (1_000 * width), 1e-12);
        }

        model.XMin.ShouldBe(histogram.Edge(0));
        model.XMax.ShouldBe(histogram.Edge(40));
    }

    [Fact]
    public void Continuous_FrequencyHeights_AreCountOverTotal()
    {
        var snapshot = SnapshotOf(1_000, (Lab01.YAxisId, (int)Lab01YAxis.Frequency));
        var histogram = snapshot.Continuous!;

        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Frequency);

        model.YAxis.ShouldBe(ChartYAxis.Frequency);
        for (var i = 0; i < model.Bars.Count; i++)
        {
            model.Bars[i].Height.ShouldBe(histogram.Counts[i] / 1_000.0, 1e-15);
        }

        model.Bars.Sum(b => b.Height).ShouldBe((1_000.0 - histogram.Below - histogram.Above) / 1_000, 1e-12);
    }

    [Fact]
    public void Discrete_Heights_AreMassPerValue()
    {
        var snapshot = SnapshotOf(500, (Lab01.DistributionId, (int)Lab01Distribution.Binomial));
        var histogram = snapshot.Discrete!;
        var (lower, upper) = snapshot.Theory.Discrete!.DisplayRange;

        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Density);

        model.IsDiscrete.ShouldBeTrue();
        model.YAxis.ShouldBe(ChartYAxis.ProbabilityMass);
        model.Bars.Count.ShouldBe(upper - lower + 1);
        for (var i = 0; i < model.Bars.Count; i++)
        {
            var value = lower + i;
            model.Bars[i].Height.ShouldBe(histogram.Mass(value).Value);
            ((model.Bars[i].X0 + model.Bars[i].X1) / 2).ShouldBe(value, 1e-12);
        }

        model.XMin.ShouldBe(lower - 0.5);
        model.XMax.ShouldBe(upper + 0.5);
    }

    [Fact]
    public void ProgressZero_HasEmptyBarsAndTheOverlay()
    {
        var model = Lab01ChartModel.From(SnapshotOf(0), Lab01YAxis.Density);

        model.Progress.ShouldBe(0);
        model.Bars.Count.ShouldBe(40);
        model.Bars.ShouldAllBe(b => b.Height == 0);
        model.Overlay.Count.ShouldBe(Lab01ChartModel.ContinuousOverlayPointCount);
        model.Overlay.Max(p => p.Y).ShouldBeGreaterThan(0);
        model.YMax.ShouldBe(ChartTicks.FittedMax(model.Overlay.Max(p => p.Y)));
        model.Recent.ShouldBeEmpty();
    }

    [Fact]
    public void Overlay_Continuous_SamplesThePdfEveryTwoUnits()
    {
        var snapshot = SnapshotOf(100, (Lab01.DistributionId, (int)Lab01Distribution.Exponential));
        var pdf = snapshot.Theory.Continuous!;

        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Density);

        model.Overlay.Count.ShouldBe(401);
        model.Overlay[0].X.ShouldBe(model.XMin);
        model.Overlay[^1].X.ShouldBe(model.XMax);
        for (var j = 0; j < model.Overlay.Count; j++)
        {
            model.ViewX(model.Overlay[j].X).ShouldBe(2.0 * j, 1e-9);
            model.Overlay[j].Y.ShouldBe(pdf.Density(model.Overlay[j].X));
        }
    }

    [Fact]
    public void Overlay_Discrete_HasOneMarkerPerValue()
    {
        var snapshot = SnapshotOf(100, (Lab01.DistributionId, (int)Lab01Distribution.Poisson));
        var pmf = snapshot.Theory.Discrete!;
        var (lower, upper) = pmf.DisplayRange;

        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Density);

        model.Overlay.Count.ShouldBe(upper - lower + 1);
        for (var i = 0; i < model.Overlay.Count; i++)
        {
            model.Overlay[i].ShouldBe(new ChartPoint(lower + i, pmf.Mass(lower + i)));
        }
    }

    [Fact]
    public void Pack_RoundTripsThroughTheLayoutTable()
    {
        var model = Lab01ChartModel.From(
            SnapshotOf(250, (Lab01.DistributionId, (int)Lab01Distribution.Uniform), (Lab01.BinsId, 25)),
            Lab01YAxis.Frequency);

        var (geometryView, layoutView) = model.Pack();
        var geometry = geometryView.ToArray();
        var layout = layoutView.ToArray();
        var unpacked = Lab01ChartModel.Unpack(geometry, layout);

        layout.Length.ShouldBe(StageLayout.LayoutLength);
        layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
        layout[Lab01ChartModel.BarCountIndex].ShouldBe(25);
        layout[Lab01ChartModel.RecentCountIndex].ShouldBe(Lab01.RecentCount);
        layout[Lab01ChartModel.OverlayOffsetIndex].ShouldBe(4 + (3 * 25));
        geometry.Length.ShouldBe(4 + (3 * 25) + (2 * 401) + Lab01.RecentCount);
        geometry[layout[Lab01ChartModel.RecentOffsetIndex] + Lab01.RecentCount - 1].ShouldBe(model.Recent[^1]);

        unpacked.IsDiscrete.ShouldBe(model.IsDiscrete);
        unpacked.YAxis.ShouldBe(model.YAxis);
        unpacked.XMin.ShouldBe(model.XMin);
        unpacked.XMax.ShouldBe(model.XMax);
        unpacked.YMax.ShouldBe(model.YMax);
        unpacked.Progress.ShouldBe(250);
        unpacked.Bars.ShouldBe(model.Bars);
        unpacked.Overlay.ShouldBe(model.Overlay);
        unpacked.Recent.ShouldBe(model.Recent);
        Should.Throw<ArgumentException>(() => Lab01ChartModel.Unpack(geometry.AsSpan(1), layout));
    }

    // Spec Q-009, rule 24: the reusable model, its overlay cache and its pack buffers.

    private static Lab01Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab01.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab01Parameters.From(parameterValues);
    }

    private static Lab01Snapshot SnapshotOf(Lab01Parameters parameters, int progress) =>
        new Lab01Run(parameters, Seed.Default).Snapshot(progress);

    // A provisional snapshot: the run retargeted to a new mu and filled to 1 000 of 3 000.
    private static Lab01Snapshot ProvisionalSnapshot()
    {
        var run = new Lab01Run(ParametersOf(), Seed.Default);
        run.Retarget(ParametersOf((Lab01.MuId, 1)), Seed.Default);
        run.Fill(1_000, 1_000);
        return run.Provisional(3_000);
    }

    private static void ShouldBeTheChartOf(Lab01ChartModel actual, Lab01ChartModel expected)
    {
        actual.IsDiscrete.ShouldBe(expected.IsDiscrete);
        actual.YAxis.ShouldBe(expected.YAxis);
        actual.XMin.ShouldBe(expected.XMin);
        actual.XMax.ShouldBe(expected.XMax);
        actual.YMax.ShouldBe(expected.YMax);
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.Bars.ShouldBe(expected.Bars);
        actual.Overlay.ShouldBe(expected.Overlay);
        actual.Recent.ShouldBe(expected.Recent);
    }

    [Fact]
    public void Overlay_SameParametersYAxisAndBins_IsReused()
    {
        var parameters = ParametersOf();
        var model = Lab01ChartModel.Reusable();
        model.Update(SnapshotOf(parameters, 100), parameters);
        var overlay = model.Overlay;

        // Another progress, or another sample size: the overlay is kept.
        model.Update(SnapshotOf(parameters, 900), parameters);
        model.Overlay.ShouldBeSameAs(overlay);
        var larger = parameters with { SampleSize = 20_000 };
        model.Update(SnapshotOf(larger, 15_000), larger);
        model.Overlay.ShouldBeSameAs(overlay);
        ShouldBeTheChartOf(model, Lab01ChartModel.From(SnapshotOf(larger, 15_000), larger.YAxis));

        // Another model parameter, y-axis or bin count: recomputed, and right.
        foreach (var changed in new[]
        {
            parameters with { Mu = 1 },
            parameters with { YAxis = Lab01YAxis.Frequency },
            parameters with { Bins = 20 },
        })
        {
            var before = model.Overlay;
            var snapshot = SnapshotOf(changed, 500);

            model.Update(snapshot, changed);

            model.Overlay.ShouldNotBeSameAs(before);
            ShouldBeTheChartOf(model, Lab01ChartModel.From(snapshot, changed.YAxis));
        }
    }

    [Fact]
    public void Pack_RepeatedFrames_ReusesBuffers()
    {
        var parameters = ParametersOf();
        var model = Lab01ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(SnapshotOf(parameters, 300), parameters).Pack();

        var later = SnapshotOf(parameters with { Mu = 1 }, 700);
        var (geometry, layout) = model.Update(later, parameters with { Mu = 1 }).Pack();

        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        var (expectedGeometry, expectedLayout) = Lab01ChartModel.From(later, Lab01YAxis.Density).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    [Fact]
    public void Pack_HandsExactLengthViews()
    {
        var model = Lab01ChartModel.Reusable();
        foreach (var (parameters, progress) in new[]
        {
            (ParametersOf((Lab01.BinsId, 60)), 2_000),
            (ParametersOf((Lab01.BinsId, 10)), 2_000),
            (ParametersOf((Lab01.BinsId, 10)), 0),
            (ParametersOf((Lab01.DistributionId, (int)Lab01Distribution.Binomial)), 30),
        })
        {
            var (geometry, layout) = model.Update(SnapshotOf(parameters, progress), parameters).Pack();

            layout.Length.ShouldBe(StageLayout.LayoutLength);
            geometry.Length.ShouldBe(layout[Lab01ChartModel.RecentOffsetIndex] + layout[Lab01ChartModel.RecentCountIndex]);
            layout[Lab01ChartModel.RecentCountIndex].ShouldBe(Math.Min(progress, Lab01.RecentCount));
        }
    }

    [Fact]
    public void Pack_ReusedBuffers_RoundTripThroughTheLayoutTable()
    {
        var model = Lab01ChartModel.Reusable();
        foreach (var (parameters, progress) in new[]
        {
            (ParametersOf((Lab01.BinsId, 60)), 4_000),
            (ParametersOf((Lab01.DistributionId, (int)Lab01Distribution.Poisson)), 250),
            (ParametersOf((Lab01.DistributionId, (int)Lab01Distribution.Uniform), (Lab01.YAxisId, (int)Lab01YAxis.Frequency)), 10),
            (ParametersOf((Lab01.BinsId, 12)), 1_000),
        })
        {
            var snapshot = SnapshotOf(parameters, progress);

            var (geometry, layout) = model.Update(snapshot, parameters).Pack();

            layout[StageLayout.VersionIndex].ShouldBe(18);
            ShouldBeTheChartOf(Lab01ChartModel.Unpack(geometry, layout), Lab01ChartModel.From(snapshot, parameters.YAxis));
        }
    }

    // Spec Q-011, Stage module: layout v3 moves the shared header onto StageLayout, and LAB01's
    // own entries keep the indices they had in layout v2.
    [Fact]
    public void Pack_Lab01Kinds_KeepIndicesTwoToFiveAndSevenToNine()
    {
        Lab01ChartModel.YAxisIndex.ShouldBe(2);
        Lab01ChartModel.BarCountIndex.ShouldBe(3);
        Lab01ChartModel.OverlayCountIndex.ShouldBe(4);
        Lab01ChartModel.RecentCountIndex.ShouldBe(5);
        Lab01ChartModel.BarsOffsetIndex.ShouldBe(7);
        Lab01ChartModel.OverlayOffsetIndex.ShouldBe(8);
        Lab01ChartModel.RecentOffsetIndex.ShouldBe(9);

        foreach (var (snapshot, yAxis, kind) in new[]
        {
            (SnapshotOf(300, (Lab01.BinsId, 20)), Lab01YAxis.Frequency, StageLayout.KindContinuous),
            (SnapshotOf(150, (Lab01.DistributionId, (int)Lab01Distribution.Binomial)), Lab01YAxis.Density, StageLayout.KindDiscrete),
        })
        {
            var model = Lab01ChartModel.From(snapshot, yAxis);

            var (geometry, layout) = model.Pack();

            layout.Length.ShouldBe(StageLayout.LayoutLength);
            layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
            layout[StageLayout.KindIndex].ShouldBe(kind);
            layout[StageLayout.ProgressIndex].ShouldBe(model.Progress);
            layout[StageLayout.TagKindIndex].ShouldBe((int)model.TagKind);
            layout[StageLayout.PrefixIndex].ShouldBe(model.Prefix);
            layout[2].ShouldBe((int)model.YAxis);
            layout[3].ShouldBe(model.Bars.Count);
            layout[4].ShouldBe(model.Overlay.Count);
            layout[5].ShouldBe(model.Recent.Count);
            layout[7].ShouldBe(Lab01ChartModel.GeometryHeaderLength);
            layout[8].ShouldBe(layout[7] + (Lab01ChartModel.BarStride * model.Bars.Count));
            layout[9].ShouldBe(layout[8] + (Lab01ChartModel.PointStride * model.Overlay.Count));
            geometry.Length.ShouldBe(layout[9] + model.Recent.Count);
            layout[StageLayout.ExtensionStart..].ToArray().ShouldAllBe(entry => entry == 0);
        }
    }

    [Fact]
    public void Model_HandedToComponents_IsUnaffectedByLaterFrames()
    {
        var parameters = ParametersOf();
        var shown = SnapshotOf(parameters, 1_200);
        var frameModel = Lab01ChartModel.Reusable().Update(shown, parameters);

        var handed = frameModel.Copy();
        var later = parameters with { Mu = -2, Bins = 15 };
        frameModel.Update(SnapshotOf(later, 4_000), later).Pack();

        handed.IsReusable.ShouldBeFalse();
        ShouldBeTheChartOf(handed, Lab01ChartModel.From(shown, parameters.YAxis));
        Should.Throw<InvalidOperationException>(() => handed.Update(shown, parameters));
        Should.Throw<InvalidOperationException>(() => Lab01ChartModel.From(shown, parameters.YAxis).Update(shown, parameters));
    }

    [Fact]
    public void Pack_ProvisionalFrame_WritesTagKindAndPrefix()
    {
        var snapshot = ProvisionalSnapshot();
        snapshot.IsProvisional.ShouldBeTrue();

        var model = Lab01ChartModel.Reusable().Update(snapshot, ParametersOf((Lab01.MuId, 1)));
        var (_, layout) = model.Pack();

        model.TagKind.ShouldBe(StageTagKind.Provisional);
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Provisional);
        layout[StageLayout.PrefixIndex].ShouldBe(1_000);
        layout[StageLayout.ProgressIndex].ShouldBe(3_000);
    }

    [Fact]
    public void Pack_FinalFrame_WritesNoTag()
    {
        var model = Lab01ChartModel.From(SnapshotOf(2_500), Lab01YAxis.Density);

        var (_, layout) = model.Pack();

        model.TagKind.ShouldBe(StageTagKind.None);
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        layout[StageLayout.PrefixIndex].ShouldBe(2_500);
        layout[StageLayout.ProgressIndex].ShouldBe(2_500);
    }

    [Fact]
    public void Pack_Updating_WritesUpdatingTagKind()
    {
        var parameters = ParametersOf();
        var model = Lab01ChartModel.Reusable().Update(SnapshotOf(parameters, 800), parameters);
        var (finalGeometry, _) = model.Pack();
        var expected = finalGeometry.ToArray();

        // The held model re-packed, not recomputed: the same geometry, the Updating tag.
        var (geometry, layout) = model.Pack(updating: true);

        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);
        layout[StageLayout.PrefixIndex].ShouldBe(800);
        geometry.ToArray().ShouldBe(expected);
        model.Pack().Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
    }

    [Fact]
    public void PlotInsetRem_FourCharacterLabels_IsTitleLineLabelsAndTwoGaps() =>
        // 1.225 title line + 0.5 gap + 4 characters * 0.45rem + 0.5 gap.
        Lab01ChartModel.PlotInsetRem(4).ShouldBe(4.025, 1e-9);

    [Fact]
    public void PlotWidthRem_ContainerNarrowerThanTheInset_IsZero()
    {
        Lab01ChartModel.PlotWidthRem(20, 4).ShouldBe(15.975, 1e-9);
        Lab01ChartModel.PlotWidthRem(2, 4).ShouldBe(0);
    }

    [Fact]
    public void XLabelTicks_Exponential_HasBothEnds()
    {
        var model = Lab01ChartModel.From(
            SnapshotOf(1_000, (Lab01.DistributionId, (int)Lab01Distribution.Exponential)), Lab01YAxis.Density);

        var ticks = model.XLabelTicks();

        ticks[0].ShouldBe(model.XMin);
        ticks[^1].ShouldBe(model.XMax);
    }

    [Fact]
    public void XLabelTicks_PoissonAtZero_EndsAreSupportValues()
    {
        var snapshot = SnapshotOf(1_000, (Lab01.DistributionId, (int)Lab01Distribution.Poisson));
        var (lower, upper) = snapshot.Theory.Discrete!.DisplayRange;
        var model = Lab01ChartModel.From(snapshot, Lab01YAxis.Density);

        var ticks = model.XLabelTicks();

        lower.ShouldBe(0);
        model.XMin.ShouldBe(-0.5);
        ticks[0].ShouldBe(0);
        ticks[^1].ShouldBe(upper);
    }

    [Fact]
    public void YLabelTicks_Normal_StartsAtZeroAndEndsAtYMax()
    {
        var model = Lab01ChartModel.From(SnapshotOf(1_000), Lab01YAxis.Density);

        var ticks = model.YLabelTicks();

        ticks[0].ShouldBe(0);
        ticks[^1].ShouldBe(model.YMax);
        model.YTicks().ShouldNotContain(0);
    }

    [Fact]
    public void YMax_NormalDensity_IsFittedMax()
    {
        var model = Lab01ChartModel.From(SnapshotOf(1_000), Lab01YAxis.Density);

        var contentMax = Math.Max(model.Bars.Max(bar => bar.Height), model.Overlay.Max(point => point.Y));
        model.YMax.ShouldBe(ChartTicks.FittedMax(contentMax));
    }

    [Fact]
    public void YLabelTicks_Default_LabelsZero()
    {
        var model = Lab01ChartModel.From(SnapshotOf(5_000), Lab01YAxis.Density);

        model.YLabelTicks()[0].ShouldBe(0);
    }
}
