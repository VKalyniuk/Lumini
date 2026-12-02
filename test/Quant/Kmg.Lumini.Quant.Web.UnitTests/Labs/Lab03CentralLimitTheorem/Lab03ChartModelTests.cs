using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB03's chart model (spec Q-014): bars, overlay, Source chart, axes and ticks, and layout v4's
// means kind.
public class Lab03ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    internal static Lab03Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab03.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab03Parameters.From(parameterValues);
    }

    internal static (string, double) Dist(Lab03Distribution distribution) => (Lab03.DistributionId, (int)distribution);

    internal static (string, double) RawMeans => (Lab03.ShowId, (int)Lab03Show.Mean);

    internal static Lab03Snapshot SnapshotOf(Lab03Parameters parameters, int progress, Seed? seed = null) =>
        new Lab03Run(parameters, seed ?? Seed.Default).Snapshot(progress);

    private static double Phi(double z) => Math.Exp(-0.5 * z * z) / Math.Sqrt(2 * Math.PI);

    [Fact]
    public void Bars_AreDensityAtTheBinEdges()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5));
        var snapshot = SnapshotOf(parameters, 4_000);
        var histogram = snapshot.Histogram;

        var model = Lab03ChartModel.From(snapshot, parameters);

        model.Bars.Count.ShouldBe(snapshot.Bins.Count);
        for (var i = 0; i < model.Bars.Count; i++)
        {
            var width = histogram.Edge(i + 1) - histogram.Edge(i);
            model.Bars[i].X0.ShouldBe(histogram.Edge(i));
            model.Bars[i].X1.ShouldBe(histogram.Edge(i + 1));
            model.Bars[i].Height.ShouldBe(histogram.Counts[i] / (histogram.Total * width), 1e-12);
        }
    }

    [Fact]
    public void Bars_RawMode_MapEdgesByToRawMean()
    {
        foreach (var parameters in new[]
        {
            ParametersOf((Lab03.ObservationsId, 5), RawMeans),
            ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.ObservationsId, 7), RawMeans),
        })
        {
            var snapshot = SnapshotOf(parameters, 2_000);
            var z = Lab03ChartModel.From(snapshot, parameters with { Show = Lab03Show.Z });

            var model = Lab03ChartModel.From(snapshot, parameters);

            var bins = snapshot.Bins;
            var standardError = snapshot.Theory.MeanStandardError;
            standardError.ShouldBe(snapshot.Theory.SourceStandardDeviation / Math.Sqrt(parameters.Observations), 1e-12);
            model.Bars.Count.ShouldBe(z.Bars.Count);
            for (var i = 0; i < model.Bars.Count; i++)
            {
                model.Bars[i].X0.ShouldBe(bins.ToRawMean(z.Bars[i].X0));
                model.Bars[i].X1.ShouldBe(bins.ToRawMean(z.Bars[i].X1));
                model.Bars[i].Height.ShouldBe(z.Bars[i].Height / standardError, 1e-9);
            }
        }
    }

    [Fact]
    public void Overlay_Z_IsStandardNormalDensity()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 3));

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 100), parameters);

        model.Overlay.Count.ShouldBe(401);
        model.Overlay[0].X.ShouldBe(model.XMin);
        model.Overlay[^1].X.ShouldBe(model.XMax);
        model.Overlay[200].X.ShouldBe(0, 1e-12);
        foreach (var point in model.Overlay)
        {
            point.Y.ShouldBe(Phi(point.X), 1e-12);
        }
    }

    [Fact]
    public void Overlay_Raw_IsNormalWithMeanMuAndSdSigmaOverRootN()
    {
        // n = 25: mu - 4 SE = 0.1 stays inside the mean's bound [0, .) (spec Q-045, L3a).
        var parameters = ParametersOf((Lab03.ObservationsId, 25), (Lab03.ExponentialRateId, 2), RawMeans);

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 100), parameters);

        var mu = 0.5;
        var standardError = 0.5 / Math.Sqrt(25);
        model.Overlay.Count.ShouldBe(401);
        model.Overlay[0].X.ShouldBe(model.XMin, 1e-12);
        model.Overlay[^1].X.ShouldBe(model.XMax, 1e-12);
        model.Overlay[200].X.ShouldBe(mu, 1e-12);
        foreach (var point in model.Overlay)
        {
            point.Y.ShouldBe(Phi((point.X - mu) / standardError) / standardError, 1e-9);
        }
    }

    [Fact]
    public void XRange_Continuous_IsMinusFourToFour()
    {
        foreach (var distribution in new[] { Lab03Distribution.Normal, Lab03Distribution.Uniform, Lab03Distribution.Exponential })
        {
            var parameters = ParametersOf(Dist(distribution), (Lab03.ObservationsId, 10));

            var model = Lab03ChartModel.From(SnapshotOf(parameters, 500), parameters);

            (model.XMin, model.XMax).ShouldBe((-4.0, 4.0));
        }
    }

    [Fact]
    public void XRange_Discrete_WidensToOuterBinEdgesNeverNarrower()
    {
        foreach (var parameters in new[]
        {
            ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 1), (Lab03.ProbabilityId, 0.01), (Lab03.ObservationsId, 30)),
            ParametersOf(Dist(Lab03Distribution.Poisson), (Lab03.PoissonRateId, 4)),
            ParametersOf(Dist(Lab03Distribution.Poisson), (Lab03.PoissonRateId, 50), (Lab03.ObservationsId, 500), (Lab03.ReplicatesId, 4_000)),
            ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.ObservationsId, 3)),
        })
        {
            var bins = Lab03Bins.For(parameters);

            var model = Lab03ChartModel.NotComputed(parameters, 0);

            model.XMin.ShouldBe(Math.Min(-4, bins.Lower));
            model.XMax.ShouldBe(Math.Max(4, bins.Upper));
            model.XMin.ShouldBeLessThanOrEqualTo(-4);
            model.XMax.ShouldBeGreaterThanOrEqualTo(4);
        }

        // The rare-events case reaches past 4: the axis takes the bins' upper edge.
        var rare = ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 1), (Lab03.ProbabilityId, 0.01), (Lab03.ObservationsId, 30));
        Lab03Bins.For(rare).Upper.ShouldBeGreaterThan(4);
        Lab03ChartModel.NotComputed(rare, 0).XMax.ShouldBe(Lab03Bins.For(rare).Upper);
    }

    [Fact]
    public void XRange_IndependentOfProgressAndData()
    {
        foreach (var parameters in new[]
        {
            ParametersOf((Lab03.ObservationsId, 2)),
            ParametersOf(Dist(Lab03Distribution.Poisson), (Lab03.ObservationsId, 3), RawMeans),
        })
        {
            var expected = Lab03ChartModel.NotComputed(parameters, 0);
            foreach (var (seed, progress) in new[] { (Seed.Default, 0), (Seed.Default, 1), (Seed.Default, 4_000), (new Seed(77u), 10) })
            {
                var model = Lab03ChartModel.From(SnapshotOf(parameters, progress, seed), parameters);

                (model.XMin, model.XMax).ShouldBe((expected.XMin, expected.XMax));
                model.XTicks().ShouldBe(expected.XTicks());
            }
        }
    }

    [Fact]
    public void XTicks_ZMode_AreEveryIntegerInsideTheAxis()
    {
        var continuous = ParametersOf();
        Lab03ChartModel.NotComputed(continuous, 0).XTicks().ShouldBe([-4.0, -3, -2, -1, 0, 1, 2, 3, 4]);

        var rare = ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 1), (Lab03.ProbabilityId, 0.01), (Lab03.ObservationsId, 30));
        var model = Lab03ChartModel.NotComputed(rare, 0);
        var expected = new List<double>();
        for (var t = (int)Math.Ceiling(model.XMin); t <= Math.Floor(model.XMax); t++)
        {
            expected.Add(t);
        }

        model.XTicks().ShouldBe(expected);
    }

    [Fact]
    public void XTicks_RawMode_AreRoundTicksOnTheRawAxis()
    {
        foreach (var parameters in new[]
        {
            ParametersOf((Lab03.ObservationsId, 50), RawMeans),
            ParametersOf(Dist(Lab03Distribution.Normal), (Lab03.MuId, 3.3), (Lab03.SigmaId, 0.7), (Lab03.ObservationsId, 7), RawMeans),
            ParametersOf(Dist(Lab03Distribution.Poisson), (Lab03.ObservationsId, 3), RawMeans),
        })
        {
            var model = Lab03ChartModel.NotComputed(parameters, 0);

            model.XTicks().ShouldBe(ChartTicks.For(model.XMin, model.XMax, target: 8));
        }

        // Not the mapped Z integers.
        var shifted = ParametersOf(Dist(Lab03Distribution.Normal), (Lab03.MuId, 3.3), (Lab03.SigmaId, 0.7), (Lab03.ObservationsId, 7), RawMeans);
        var bins = Lab03Bins.For(shifted);
        Lab03ChartModel.NotComputed(shifted, 0).XTicks().ShouldNotContain(bins.ToRawMean(1));
    }

    [Fact]
    public void YRange_IsFittedMaxOfTallestBarAndOverlayPeak()
    {
        foreach (var (parameters, progress) in new[]
        {
            (ParametersOf((Lab03.ObservationsId, 1)), 4_000),
            (ParametersOf((Lab03.ObservationsId, 50)), 4_000),
            (ParametersOf((Lab03.ObservationsId, 50), RawMeans), 4_000),
            (ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 1), (Lab03.ProbabilityId, 0.01), (Lab03.ObservationsId, 30)), 3),
            (ParametersOf(), 0),
        })
        {
            var model = Lab03ChartModel.From(SnapshotOf(parameters, progress), parameters);

            var barMax = model.Bars.Select(bar => bar.Height).DefaultIfEmpty(0).Max();
            var overlayMax = model.Overlay.Max(point => point.Y);
            model.YMin.ShouldBe(0);
            model.YMax.ShouldBe(ChartTicks.FittedMax(Math.Max(barMax, overlayMax)), 1e-12);
            model.Bars.ShouldAllBe(bar => bar.Height <= model.YMax);
        }

        // Exponential at n = 1: the tallest bar is above the normal peak, and the axis follows it.
        var skewed = ParametersOf((Lab03.ObservationsId, 1));
        var tall = Lab03ChartModel.From(SnapshotOf(skewed, 4_000), skewed);
        tall.Bars.Max(bar => bar.Height).ShouldBeGreaterThan(tall.Overlay.Max(point => point.Y));
    }

    [Fact]
    public void SourceYRange_FromPdfOrPmfOnly()
    {
        foreach (var parameters in new[]
        {
            ParametersOf(),
            ParametersOf(Dist(Lab03Distribution.Poisson), (Lab03.PoissonRateId, 1.5)),
        })
        {
            var empty = Lab03ChartModel.From(SnapshotOf(parameters, 0), parameters);
            var full = Lab03ChartModel.From(SnapshotOf(parameters, 4_000), parameters);
            var raw = Lab03ChartModel.From(SnapshotOf(parameters, 4_000), parameters with { Show = Lab03Show.Mean });

            var peak = full.SourcePoints.Max(point => point.Y);
            full.SourceYMin.ShouldBe(0);
            full.SourceYMax.ShouldBe(ChartTicks.FittedMax(peak), 1e-12);
            empty.SourceYMax.ShouldBe(full.SourceYMax);
            raw.SourceYMax.ShouldBe(full.SourceYMax);
            full.SourceYMax.ShouldNotBe(full.YMax);
        }
    }

    [Fact]
    public void Source_Continuous_IsPdfCurveWithMuMarked()
    {
        var parameters = ParametersOf(Dist(Lab03Distribution.Normal), (Lab03.MuId, 2), (Lab03.SigmaId, 3));
        var snapshot = SnapshotOf(parameters, 10);
        var distribution = snapshot.Theory.Continuous!;

        var model = Lab03ChartModel.From(snapshot, parameters);

        model.IsDiscrete.ShouldBeFalse();
        model.HasSource.ShouldBeTrue();
        model.SourcePoints.Count.ShouldBe(401);
        (model.SourceXMin, model.SourceXMax).ShouldBe(distribution.BinRange);
        model.SourcePoints[0].X.ShouldBe(distribution.BinRange.Lower);
        model.SourcePoints[^1].X.ShouldBe(distribution.BinRange.Upper);
        foreach (var point in model.SourcePoints)
        {
            point.Y.ShouldBe(distribution.Density(point.X), 1e-15);
        }

        model.SourceMean.ShouldBe(2);
        var (_, layout) = model.Pack();
        layout[StageLayout.MeansSourceKindIndex].ShouldBe(StageLayout.MeansSourcePdf);
    }

    [Fact]
    public void Source_Discrete_IsPmfMarkersOverDisplayRange()
    {
        var parameters = ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 20), (Lab03.ProbabilityId, 0.3));
        var snapshot = SnapshotOf(parameters, 10);
        var distribution = snapshot.Theory.Discrete!;
        var (lower, upper) = distribution.DisplayRange;

        var model = Lab03ChartModel.From(snapshot, parameters);

        model.IsDiscrete.ShouldBeTrue();
        model.SourcePoints.Count.ShouldBe(upper - lower + 1);
        (model.SourceXMin, model.SourceXMax).ShouldBe((lower - 0.5, upper + 0.5));
        for (var s = 0; s < model.SourcePoints.Count; s++)
        {
            model.SourcePoints[s].ShouldBe(new ChartPoint(lower + s, distribution.Mass(lower + s)));
        }

        model.SourceMean.ShouldBe(6, 1e-12);
        var (_, layout) = model.Pack();
        layout[StageLayout.MeansSourceKindIndex].ShouldBe(StageLayout.MeansSourcePmf);
    }

    [Fact]
    public void AffineModelChange_BarsUnchangedSourceAndRawAxisMove()
    {
        var parameters = ParametersOf(Dist(Lab03Distribution.Normal), (Lab03.ObservationsId, 4));
        var moved = parameters with { Mu = 2, Sigma = 1.5 };
        var run = new Lab03Run(parameters, Seed.Default);
        var before = run.Snapshot(1_000);
        run.Retarget(moved, Seed.Default);
        var after = run.Snapshot(1_000);

        var zBefore = Lab03ChartModel.From(before, parameters);
        var zAfter = Lab03ChartModel.From(after, moved);
        var rawBefore = Lab03ChartModel.From(before, parameters with { Show = Lab03Show.Mean });
        var rawAfter = Lab03ChartModel.From(after, moved with { Show = Lab03Show.Mean });

        zAfter.Bars.ShouldBe(zBefore.Bars);
        (zAfter.XMin, zAfter.XMax).ShouldBe((zBefore.XMin, zBefore.XMax));
        zAfter.SourceMean.ShouldBe(2);
        zAfter.SourcePoints.SequenceEqual(zBefore.SourcePoints).ShouldBeFalse();
        zAfter.SourceXMin.ShouldNotBe(zBefore.SourceXMin);
        rawAfter.XMin.ShouldBe(2 + (1.5 / 2 * -4), 1e-12);
        rawAfter.XMax.ShouldBe(2 + (1.5 / 2 * 4), 1e-12);
        rawAfter.XMin.ShouldNotBe(rawBefore.XMin);
        rawAfter.XTicks().SequenceEqual(rawBefore.XTicks()).ShouldBeFalse();
    }

    [Fact]
    public void ProgressZero_HasAxesOverlayAndSourceAndNoBars()
    {
        foreach (var parameters in new[] { ParametersOf(), ParametersOf(Dist(Lab03Distribution.Poisson), RawMeans) })
        {
            var model = Lab03ChartModel.From(SnapshotOf(parameters, 0), parameters);

            var bins = Lab03Bins.For(parameters);
            model.Bars.Count.ShouldBe(bins.Count);
            model.Bars.ShouldAllBe(bar => bar.Height == 0);
            model.Bars[0].X0.ShouldBe(parameters.Show == Lab03Show.Mean ? bins.ToRawMean(bins.Lower) : bins.Lower);
            model.Overlay.Count.ShouldBe(401);
            model.SourcePoints.ShouldNotBeEmpty();
            model.XMax.ShouldBeGreaterThan(model.XMin);
            model.YMax.ShouldBe(ChartTicks.FittedMax(model.Overlay.Max(point => point.Y)), 1e-12);
            model.HasCaption.ShouldBeFalse();
            model.XTicks().ShouldNotBeEmpty();
            var (_, layout) = model.Pack();
            layout[Lab01ChartModel.BarCountIndex].ShouldBe(bins.Count);
        }
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesOverlaySourceCaptionAndNoBars()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 500), (Lab03.ReplicatesId, 4_000));
        var computed = Lab03ChartModel.From(new Lab03Run(parameters with { Replicates = 1 }, Seed.Default).Snapshot(1), parameters);

        var model = Lab03ChartModel.NotComputed(parameters, 4_000);

        model.Bars.Count.ShouldBe(Lab03Bins.For(parameters).Count);
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        model.Bars.Select(bar => (bar.X0, bar.X1)).ShouldBe(computed.Bars.Select(bar => (bar.X0, bar.X1)));
        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.Progress.ShouldBe(4_000);
        model.Prefix.ShouldBe(4_000);
        model.TagKind.ShouldBe(StageTagKind.None);
        model.Overlay.ShouldBe(computed.Overlay);
        model.SourcePoints.ShouldBe(computed.SourcePoints);
        model.SourceMean.ShouldBe(computed.SourceMean);
        (model.XMin, model.XMax).ShouldBe((computed.XMin, computed.XMax));
        model.XTicks().ShouldBe(computed.XTicks());
        var (_, layout) = model.Pack();
        layout[StageLayout.MeansHasCaptionIndex].ShouldBe(1);
        layout[Lab01ChartModel.BarCountIndex].ShouldBe(computed.Bars.Count);

        Lab03ChartModel.NotComputed(parameters, 4_000, caption: false).Caption(En.Lab).ShouldBeNull();
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV4KindMeans()
    {
        var reusable = Lab03ChartModel.Reusable();
        foreach (var (parameters, progress, ready) in new[]
        {
            (ParametersOf((Lab03.ObservationsId, 5)), 4_000, (int?)null),
            (ParametersOf((Lab03.ObservationsId, 5), RawMeans), 4_000, null),
            (ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.ObservationsId, 30)), 1_000, null),
            (ParametersOf(Dist(Lab03Distribution.Poisson), RawMeans), 0, null),
            (ParametersOf(Dist(Lab03Distribution.Uniform), (Lab03.ObservationsId, 2)), 3_000, 500),
        })
        {
            var run = ready is null ? new Lab03Run(parameters, Seed.Default) : Lab03Run.Unfilled(parameters, Seed.Default);
            if (ready is { } r)
            {
                run.Fill(r, int.MaxValue);
            }

            var snapshot = ready is null ? run.Snapshot(progress) : run.Provisional(progress);
            var expected = Lab03ChartModel.From(snapshot, parameters);

            var (geometry, layout) = reusable.Update(snapshot, parameters).Pack();

            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindMeans);
            ShouldBeTheChartOf(Lab03ChartModel.Unpack(geometry, layout), expected);
            ShouldBeTheChartOf(reusable.Copy(), expected);
        }

        var notComputed = Lab03ChartModel.NotComputed(ParametersOf((Lab03.ObservationsId, 500)), 9);
        var (g, l) = notComputed.Pack();
        ShouldBeTheChartOf(Lab03ChartModel.Unpack(g, l), notComputed);
        var (cg, cl) = Lab03ChartModel.From(SnapshotOf(ParametersOf(), 100), ParametersOf(), compact: true).Pack();
        Lab03ChartModel.Unpack(cg, cl).IsCompact.ShouldBeTrue();

        var shortGeometry = g[..^1].ToArray();
        var layoutCopy = l.ToArray();
        var geometryCopy = g.ToArray();
        Should.Throw<ArgumentException>(() => Lab03ChartModel.Unpack(shortGeometry, layoutCopy));
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 6;
        Should.Throw<ArgumentException>(() => Lab03ChartModel.Unpack(geometryCopy, wrongVersion));
        var (lab01Geometry, lab01Layout) = Lab01ChartModel.From(
            new Lab01Run(Lab01Parameters.From(Lab01.Definition.Defaults()), Seed.Default).Snapshot(10), Lab01YAxis.Density).Pack();
        var lab01G = lab01Geometry.ToArray();
        var lab01L = lab01Layout.ToArray();
        Should.Throw<ArgumentException>(() => Lab03ChartModel.Unpack(lab01G, lab01L));
    }

    [Fact]
    public void Pack_GeometryHeaderIsEightLongBarsAtOffsetEight()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5));
        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        var (geometry, layout) = model.Pack();

        StageLayout.MeansGeometryHeaderLength.ShouldBe(8);
        layout[Lab01ChartModel.BarsOffsetIndex].ShouldBe(8);
        geometry[..8].ToArray().ShouldBe([model.XMin, model.XMax, 0, model.YMax, model.SourceXMin, model.SourceXMax, 0, model.SourceYMax]);
        layout[Lab01ChartModel.OverlayOffsetIndex].ShouldBe(8 + (3 * model.Bars.Count));
        layout[StageLayout.MeansSourceOffsetIndex].ShouldBe(layout[Lab01ChartModel.OverlayOffsetIndex] + (2 * 401));
        layout[Lab01ChartModel.YAxisIndex].ShouldBe((int)ChartYAxis.Density);
        layout[Lab01ChartModel.RecentCountIndex].ShouldBe(0);
        layout[Lab01ChartModel.RecentOffsetIndex].ShouldBe(0);
        layout[StageLayout.MeansSourcePlotHeightIndex].ShouldBe(Lab03ChartModel.SourceViewBoxHeight);
        layout[StageLayout.MeansObservationsIndex].ShouldBe(5);
        layout[StageLayout.MeansShowIndex].ShouldBe(StageLayout.MeansShowZ);
        layout[21..].ToArray().ShouldBe([0, 0, 0]);

        // mu one entry past the Source points.
        var sourceEnd = layout[StageLayout.MeansSourceOffsetIndex] + (2 * layout[StageLayout.MeansSourcePointCountIndex]);
        geometry[sourceEnd].ShouldBe(model.SourceMean);
    }

    [Fact]
    public void Pack_TicksAtTickOffset()
    {
        foreach (var parameters in new[] { ParametersOf(), ParametersOf((Lab03.ObservationsId, 30), RawMeans) })
        {
            var model = Lab03ChartModel.From(SnapshotOf(parameters, 200), parameters);

            var (geometry, layout) = model.Pack();

            var ticks = model.XTicks();
            layout[StageLayout.MeansTickCountIndex].ShouldBe(ticks.Count);
            layout[StageLayout.MeansTickOffsetIndex].ShouldBe(
                layout[StageLayout.MeansSourceOffsetIndex] + (2 * layout[StageLayout.MeansSourcePointCountIndex]) + 1);
            geometry.Slice(layout[StageLayout.MeansTickOffsetIndex], ticks.Count).ToArray().ShouldBe(ticks);
            geometry.Length.ShouldBe(layout[StageLayout.MeansTickOffsetIndex] + ticks.Count);
        }
    }

    [Fact]
    public void Pack_BarsCarryExplicitEdges()
    {
        var parameters = ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.ObservationsId, 3), RawMeans);
        var model = Lab03ChartModel.From(SnapshotOf(parameters, 2_000), parameters);

        var (geometry, layout) = model.Pack();

        var at = layout[Lab01ChartModel.BarsOffsetIndex];
        for (var i = 0; i < model.Bars.Count; i++)
        {
            geometry[at + (3 * i)].ShouldBe(model.Bars[i].X0);
            geometry[at + (3 * i) + 1].ShouldBe(model.Bars[i].X1);
            geometry[at + (3 * i) + 2].ShouldBe(model.Bars[i].Height);
        }

        // Lattice bins in raw means: edges at half-lattice sums, not at XMin + i * width.
        model.Bars[0].X0.ShouldBe(Lab03Bins.For(parameters).ToRawMean(Lab03Bins.For(parameters).Lower), 1e-12);
    }

    [Fact]
    public void Compact_HasNoSourceChart()
    {
        var parameters = ParametersOf();
        var snapshot = SnapshotOf(parameters, 4_000);
        var full = Lab03ChartModel.From(snapshot, parameters);

        var model = Lab03ChartModel.From(snapshot, parameters, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.HasSource.ShouldBeFalse();
        model.SourcePoints.ShouldBeEmpty();
        model.SourceXTicks().ShouldBeEmpty();
        model.SourceYTicks().ShouldBeEmpty();
        double.IsNaN(model.SourceMean).ShouldBeTrue();
        model.Bars.ShouldBe(full.Bars);
        model.Overlay.ShouldBe(full.Overlay);
        model.YMax.ShouldBe(full.YMax);
        var (_, layout) = model.Pack();
        layout[StageLayout.MeansSourcePointCountIndex].ShouldBe(0);
        layout[StageLayout.MeansSourcePlotHeightIndex].ShouldBe(0);
        Lab03ChartModel.NotComputed(parameters, 0, compact: true).HasSource.ShouldBeFalse();
    }

    [Fact]
    public void AffineModelChange_MapsWithTheShownBinsAndTheory()
    {
        // n = 25: mu - 4 SE stays inside the mean's bound [0, .) at both rates (spec Q-045, L3a).
        var parameters = ParametersOf((Lab03.ExponentialRateId, 1), (Lab03.ObservationsId, 25), RawMeans);
        var moved = parameters with { ExponentialRate = 4 };
        var run = new Lab03Run(parameters, Seed.Default);
        run.Retarget(moved, Seed.Default);
        var shown = run.Snapshot(2_000);
        var model = Lab03ChartModel.Reusable();
        model.Update(new Lab03Run(parameters, Seed.Default).Snapshot(2_000), parameters);

        model.Update(shown, moved);

        var bins = shown.Bins;
        var standardError = shown.Theory.MeanStandardError;
        standardError.ShouldBe(0.25 / 5, 1e-12);
        model.XMin.ShouldBe(bins.ToRawMean(-4), 1e-12);
        model.XMax.ShouldBe(bins.ToRawMean(4), 1e-12);
        model.Bars[0].X0.ShouldBe(bins.ToRawMean(shown.Histogram.Edge(0)));
        model.Overlay[200].X.ShouldBe(0.25, 1e-12);
        model.Overlay[200].Y.ShouldBe(Phi(0) / standardError, 1e-9);
        model.SourceMean.ShouldBe(0.25);
        model.SourcePoints.ShouldBe(Lab03ChartModel.From(shown, moved).SourcePoints);
        model.XTicks().ShouldBe(ChartTicks.For(model.XMin, model.XMax, target: 8));
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5), RawMeans);
        var run = new Lab03Run(parameters, Seed.Default);
        var snapshots = new[] { 100, 200, 300, 400, 4_000 }.Select(run.Snapshot).ToArray();
        var model = Lab03ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab03ChartModel.From(snapshots[^1], parameters).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    [Fact]
    public void XMin_MeanExponentialSmallN_IsZero()
    {
        // Spec Q-045, L3a: mu - 4 SE = 1 - 4 / sqrt(5) < 0, so the axis starts exactly at the bound 0.
        var parameters = ParametersOf((Lab03.ObservationsId, 5), RawMeans);

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        Lab03Bins.For(parameters).ToRawMean(-4).ShouldBeLessThan(0);
        model.XMin.ShouldBe(0);
        model.XMax.ShouldBe(Lab03Bins.For(parameters).ToRawMean(4), 1e-12);
    }

    [Fact]
    public void XMax_MeanUniform_StaysInsideSupport()
    {
        // n = 1: the mean of one draw of U(0, 1) lies in [0, 1], far inside mu +- 4 SE.
        var parameters = ParametersOf(Dist(Lab03Distribution.Uniform), (Lab03.AId, 0), (Lab03.BId, 1), RawMeans);

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        model.XMin.ShouldBe(0);
        model.XMax.ShouldBe(1);
        model.XLabelTicks().ShouldAllBe(tick => tick >= 0 && tick <= 1);
    }

    [Fact]
    public void XMin_MeanBinomialSmallN_HalfBinBelowZero()
    {
        // B(20, 0.1), n = 2: mu - 4 SE < 0; the bars sit on the 1 / 2 lattice, so the axis starts
        // half a bin (0.25) below the bound and the bound 0 is labelled as a support value (A4).
        var parameters = ParametersOf(
            Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 20), (Lab03.ProbabilityId, 0.1), (Lab03.ObservationsId, 2), RawMeans);

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        model.XMin.ShouldBe(-0.25);
        model.XFirst.ShouldBe(0);
        model.XLabelTicks()[0].ShouldBe(0);
        model.XTicks().ShouldAllBe(tick => tick >= 0);
    }

    [Fact]
    public void Overlay_MeanExponentialSmallN_EndsAtBound()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5), RawMeans);
        var snapshot = SnapshotOf(parameters, 1_000);
        var standardError = snapshot.Theory.MeanStandardError;

        var model = Lab03ChartModel.From(snapshot, parameters);

        // The curve starts at the bound at its height there: no drop line, not renormalised.
        model.Overlay.Count.ShouldBe(401);
        model.Overlay[0].X.ShouldBe(0);
        model.Overlay[0].Y.ShouldBe(Phi((0 - 1) / standardError) / standardError, 1e-9);
        model.Overlay.ShouldAllBe(point => point.X >= 0);
        model.Overlay[^1].X.ShouldBe(model.XMax, 1e-12);
    }

    [Fact]
    public void XLabelTicks_Mean_HasBothEnds()
    {
        var parameters = ParametersOf((Lab03.ObservationsId, 5), RawMeans);

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        var labels = model.XLabelTicks();
        var near = 0.05 * (model.XMax - model.XMin);
        labels[0].ShouldBe(model.XMin, near);
        labels[^1].ShouldBe(model.XMax, near);

        // XMax = 1 + 4 / sqrt(5) is no round tick: it is added as an end.
        model.XTicks().ShouldNotContain(labels[^1]);
        labels[^1].ShouldBe(model.XMax);
    }

    [Fact]
    public void SourceLabelTicks_Binomial_EndsAreSupportValues()
    {
        var parameters = ParametersOf(Dist(Lab03Distribution.Binomial), (Lab03.TrialsId, 20), (Lab03.ProbabilityId, 0.3));
        var snapshot = SnapshotOf(parameters, 10);
        var (lower, upper) = snapshot.Theory.Discrete!.DisplayRange;

        var model = Lab03ChartModel.From(snapshot, parameters);

        // The axis runs over the slots, half a bar beyond; the end labels are the pmf's values (A4).
        var labels = model.SourceXLabelTicks();
        labels[0].ShouldBe(lower);
        labels[^1].ShouldBe(upper);
        labels.ShouldAllBe(tick => tick == Math.Round(tick));
    }

    [Fact]
    public void YLabelTicks_Default_LabelsZero()
    {
        var parameters = ParametersOf();

        var model = Lab03ChartModel.From(SnapshotOf(parameters, 1_000), parameters);

        // The grid has no line on the x axis; the 0 is labelled as an end (spec Q-045, A2).
        model.YTicks().ShouldNotContain(0);
        model.YLabelTicks()[0].ShouldBe(0);
        model.YLabelTicks()[^1].ShouldBe(model.YMax, 0.05 * model.YMax);
        model.SourceYLabelTicks()[0].ShouldBe(0);
    }

    private static void ShouldBeTheChartOf(Lab03ChartModel actual, Lab03ChartModel expected)
    {
        actual.Show.ShouldBe(expected.Show);
        actual.Observations.ShouldBe(expected.Observations);
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.TagKind.ShouldBe(expected.TagKind);
        actual.HasCaption.ShouldBe(expected.HasCaption);
        actual.IsCompact.ShouldBe(expected.IsCompact);
        actual.IsDiscrete.ShouldBe(expected.IsDiscrete);
        (actual.XMin, actual.XMax, actual.YMin, actual.YMax).ShouldBe((expected.XMin, expected.XMax, expected.YMin, expected.YMax));
        (actual.SourceXMin, actual.SourceXMax, actual.SourceYMin, actual.SourceYMax)
            .ShouldBe((expected.SourceXMin, expected.SourceXMax, expected.SourceYMin, expected.SourceYMax));
        actual.SourceMean.ShouldBe(expected.SourceMean);
        actual.Bars.ShouldBe(expected.Bars);
        actual.Overlay.ShouldBe(expected.Overlay);
        actual.SourcePoints.ShouldBe(expected.SourcePoints);
        actual.XTicks().ShouldBe(expected.XTicks());
        actual.IsReusable.ShouldBeFalse();
    }
}
