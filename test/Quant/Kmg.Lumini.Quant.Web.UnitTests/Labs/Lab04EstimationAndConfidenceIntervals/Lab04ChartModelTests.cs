using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB04's chart model (spec Q-017, Stage module, rules 6 and 7): the interval stack, the running
// coverage with its band, the estimator bias, the axes, and layout v7's intervals kind.
public class Lab04ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    internal static Lab04Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab04.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab04Parameters.From(parameterValues);
    }

    // A small run by default: n 10, R 150.
    internal static Lab04Parameters Small(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab04.ReplicatesId, 150), .. values]);

    internal static RunComputation Filled(Lab04Parameters parameters, int? ready = null)
    {
        var computation = new RunComputation(ready is null ? new Lab04Run(parameters, Seed.Default) : Lab04Run.Unfilled(parameters, Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab04ChartModel ModelOf(Lab04Parameters parameters, int progress, (double, double)? range = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab04ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, range, compact);
    }

    [Fact]
    public void Intervals_AreRecentIntervalsNewestAtTop()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(140);

        var model = Lab04ChartModel.From(snapshot, parameters, computation);

        model.Intervals.ShouldBe(snapshot.RecentIntervals);
        model.Intervals.Count.ShouldBe(100);
        model.Intervals[0].Replicate.ShouldBe(40);
        model.Row(0).ShouldBe(99);
        model.Row(99).ShouldBe(0);
        model.Intervals[99].Replicate.ShouldBe(139);
        model.Segments().Select(segment => segment.Row).ShouldBe(Enumerable.Range(0, 100).Reverse());
    }

    [Fact]
    public void Intervals_BelowHundred_FillFromTheTop()
    {
        var model = ModelOf(Small(), 30);

        model.Intervals.Count.ShouldBe(30);
        Enumerable.Range(0, 30).Select(model.Row).ShouldBe(Enumerable.Range(0, 30).Reverse());
        model.Row(29).ShouldBe(0);
        model.SubsetNote(En.Lab04).ShouldBeNull();
    }

    [Fact]
    public void Intervals_Colour_IsLab04IntervalCoveredOnly()
    {
        var parameters = Small((Lab04.ConfidenceId, 0.5));
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(150);

        var model = Lab04ChartModel.From(snapshot, parameters, computation);
        var (geometry, layout) = model.Pack();

        snapshot.RecentIntervals.ShouldContain(interval => !interval.Covered);
        snapshot.RecentIntervals.ShouldContain(interval => interval.Covered);
        var at = layout[StageLayout.IntervalsOffsetIndex];
        for (var i = 0; i < model.Intervals.Count; i++)
        {
            geometry[at + (4 * i) + 2].ShouldBe(snapshot.RecentIntervals[i].Covered ? 1 : 0);
            model.Segments()[i].Covered.ShouldBe(snapshot.RecentIntervals[i].Covered);
        }
    }

    [Fact]
    public void XRange_IsMuPlusMinusFourSigma()
    {
        var parameters = Small((Lab04.MuId, 2), (Lab04.SigmaId, 0.5));

        var model = ModelOf(parameters, 100);

        (model.XMin, model.XMax).ShouldBe((0.0, 4.0));
        (model.YMin, model.YMax).ShouldBe((0.0, 100.0));
        model.Mu.ShouldBe(2);
    }

    [Fact]
    public void XRange_IndependentOfConfidenceMethodObservationsAndProgress()
    {
        var expected = ModelOf(Small(), 150);

        foreach (var (parameters, progress) in new[]
        {
            (Small((Lab04.ConfidenceId, 0.5)), 150),
            (Small((Lab04.MethodId, 1)), 150),
            (Small((Lab04.ObservationsId, 2)), 150),
            (Small((Lab04.ObservationsId, 20)), 0),
            (Small(), 7),
        })
        {
            var model = ModelOf(parameters, progress);
            (model.XMin, model.XMax).ShouldBe((expected.XMin, expected.XMax));
            model.XTicks().ShouldBe(expected.XTicks());
        }

        var notComputed = Lab04ChartModel.NotComputed(Small(), 20);
        (notComputed.XMin, notComputed.XMax).ShouldBe((expected.XMin, expected.XMax));
    }

    [Fact]
    public void Update_WithStackRange_PacksItAtGeometryZeroAndOne()
    {
        var parameters = Small((Lab04.MuId, 1.5));
        var computation = Filled(parameters);

        var model = Lab04ChartModel.Reusable().Update(computation.Run.Snapshot(150), parameters, computation, (-4, 4));
        var (geometry, _) = model.Pack();

        (geometry[0], geometry[1]).ShouldBe((-4.0, 4.0));
        geometry[StageLayout.IntervalsMuIndex].ShouldBe(1.5);
        model.XTicks().ShouldBe(ChartTicks.For(-4, 4, target: 8));
        Should.Throw<ArgumentException>(() =>
            Lab04ChartModel.Reusable().Update(computation.Run.Snapshot(150), parameters, computation, (1, 1)));
    }

    [Fact]
    public void StackRange_IsMuPlusMinusFourSigma()
    {
        Lab04ChartModel.StackRange(ParametersOf()).ShouldBe((-4.0, 4.0));
        Lab04ChartModel.StackRange(ParametersOf((Lab04.MuId, -3), (Lab04.SigmaId, 2))).ShouldBe((-11.0, 5.0));
        Lab04ChartModel.StackRange(ParametersOf((Lab04.ConfidenceId, 0.5), (Lab04.ObservationsId, 2), (Lab04.MethodId, 1)))
            .ShouldBe((-4.0, 4.0));
    }

    [Fact]
    public void StackRange_LargeN_StaysFourSigma()
    {
        // A decided domain (spec Q-045, L4a, DEC-402): n does not narrow it, however short the intervals.
        Lab04ChartModel.StackRange(ParametersOf((Lab04.ObservationsId, 200))).ShouldBe((-4.0, 4.0));
        Lab04ChartModel.StackRange(ParametersOf((Lab04.ObservationsId, 200), (Lab04.MuId, 1), (Lab04.SigmaId, 0.5)))
            .ShouldBe((-1.0, 3.0));

        var model = ModelOf(Small((Lab04.ObservationsId, 200)), 150);
        (model.XMin, model.XMax).ShouldBe((-4.0, 4.0));
    }

    [Fact]
    public void BiasYMax_Default_IsOneAndAQuarterVariance()
    {
        var model = ModelOf(Small(), 150);

        model.Variance.ShouldBe(1);
        model.BiasYMax.ShouldBe(1.25 * model.Variance);
        model.Pack().Geometry[StageLayout.IntervalsBiasYMaxIndex].ShouldBe(1.25);
        model.BiasYLabelTicks()[0].ShouldBe(0);
        model.BiasYLabelTicks()[^1].ShouldBe(model.BiasYMax, 0.05 * model.BiasYMax);
    }

    [Fact]
    public void BiasViewY_RunningVarianceAboveTop_MapsAbovePlot()
    {
        var model = ModelOf(Small((Lab04.SigmaId, 2)), 150);

        // Clipped without a cue (spec Q-045, L4b): a running s^2 above 1.25 sigma^2 is drawn above the plot.
        model.BiasViewY(1.3 * model.Variance).ShouldBeLessThan(0);
        model.BiasViewY(model.BiasYMax).ShouldBe(0, 1e-9);
    }

    [Fact]
    public void CoverageXLabelTicks_TwoHundredReplicates_LabelsOne()
    {
        var model = ModelOf(ParametersOf(), 200);

        // [1, R] by A1 (spec Q-045, L4d): the first replicate is labelled beside the round ticks.
        model.Replicates.ShouldBe(200);
        model.SmallPlotXTicks().ShouldNotContain(1);
        model.CoverageXLabelTicks()[0].ShouldBe(1);
        model.CoverageXLabelTicks()[^1].ShouldBe(200);
        model.BiasXLabelTicks().ShouldBe(model.CoverageXLabelTicks());
    }

    [Fact]
    public void XTicks_PackedAtTickOffset()
    {
        var model = ModelOf(Small((Lab04.MuId, 0.3), (Lab04.SigmaId, 1.7)), 150);

        var (geometry, layout) = model.Pack();

        var ticks = model.XTicks();
        ticks.ShouldBe(ChartTicks.For(model.XMin, model.XMax, target: 8));
        layout[StageLayout.IntervalsTickCountIndex].ShouldBe(ticks.Count);
        geometry.Slice(layout[StageLayout.IntervalsTickOffsetIndex], ticks.Count).ToArray().ShouldBe(ticks);
        geometry.Length.ShouldBe(layout[StageLayout.IntervalsTickOffsetIndex] + ticks.Count);
    }

    [Fact]
    public void Intervals_BeyondTheAxis_AreClampedNotDropped()
    {
        var parameters = Small((Lab04.ObservationsId, 2), (Lab04.ConfidenceId, 0.999));

        var model = ModelOf(parameters, 150);

        model.Intervals.Count.ShouldBe(100);
        var segments = model.Segments();
        segments.Count.ShouldBe(100);
        segments.ShouldContain(segment => segment.ChevronAtMin || segment.ChevronAtMax);
        for (var i = 0; i < segments.Count; i++)
        {
            var interval = model.Intervals[i];
            var segment = segments[i];
            segment.X0.ShouldBeInRange(model.XMin, model.XMax);
            segment.X1.ShouldBeInRange(model.XMin, model.XMax);
            segment.ChevronAtMin.ShouldBe(interval.Lower < model.XMin);
            segment.ChevronAtMax.ShouldBe(interval.Upper > model.XMax);
        }

        // Packed raw: the module clamps.
        var (geometry, layout) = model.Pack();
        var at = layout[StageLayout.IntervalsOffsetIndex];
        geometry[at].ShouldBe(model.Intervals[0].Lower);
        geometry[at + 1].ShouldBe(model.Intervals[0].Upper);
    }

    [Fact]
    public void Intervals_WhollyBeyondAnEdge_KeepTheirRowAndCoverFlag()
    {
        var parameters = Small((Lab04.MuId, 8));
        var computation = Filled(parameters);

        // A held range from mu = 0: every interval around 8 lies wholly right of [-4, 4].
        var model = Lab04ChartModel.Reusable().Update(computation.Run.Snapshot(50), parameters, computation, (-4, 4));

        var segments = model.Segments();
        segments.Count.ShouldBe(50);
        for (var i = 0; i < segments.Count; i++)
        {
            segments[i].WhollyBeyond.ShouldBeTrue();
            segments[i].ChevronAtMax.ShouldBeTrue();
            segments[i].ChevronAtMin.ShouldBeFalse();
            (segments[i].X0, segments[i].X1).ShouldBe((4.0, 4.0));
            segments[i].Row.ShouldBe(49 - model.Intervals[i].Replicate);
            segments[i].Covered.ShouldBe(model.Intervals[i].Covered);
        }

        var left = Lab04ChartModel.Reusable().Update(computation.Run.Snapshot(50), parameters, computation, (20, 30)).Segments();
        left.ShouldAllBe(segment => segment.WhollyBeyond && segment.ChevronAtMin && !segment.ChevronAtMax && segment.X0 == 20);
    }

    [Fact]
    public void SubsetNote_AboveHundredCompleted_SaysLastHundredOfN()
    {
        ModelOf(Small(), 100).SubsetNote(En.Lab04).ShouldBeNull();
        ModelOf(Small(), 101).SubsetNote(En.Lab04).ShouldBe(En.Lab04.SubsetNote(101));
        ModelOf(Small(), 150).SubsetNote(En.Lab04).ShouldBe("Last 100 of 150 intervals");
        Lab04ChartModel.NotComputed(Small(), 150).SubsetNote(En.Lab04).ShouldBeNull();
    }

    [Fact]
    public void Coverage_IsRunningCoverageAtEveryKUpToPrefix()
    {
        var parameters = Small();
        var computation = Filled(parameters, ready: 60);
        var snapshot = computation.Run.Provisional(120);

        var model = Lab04ChartModel.From(snapshot, parameters, computation);

        model.Prefix.ShouldBe(60);
        model.Coverage.Count.ShouldBe(60);
        for (var k = 1; k <= 60; k++)
        {
            model.Coverage[k - 1].ShouldBe(computation.Run.RunningCoverage(k));
        }

        model.Coverage[^1].ShouldBe(snapshot.Coverage.Value);
        model.Pack().Layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(60);
    }

    [Fact]
    public void Band_IsCPlusMinusOneNinetySixRootCOneMinusCOverK()
    {
        var parameters = Small((Lab04.MethodId, 1), (Lab04.ObservationsId, 5));
        var model = ModelOf(parameters, 150);

        var c = Lab04Theory.For(parameters).Coverage;
        model.TheoreticalCoverage.ShouldBe(c);
        for (var k = 1; k <= 150; k++)
        {
            model.BandHalfWidths[k - 1].ShouldBe(1.96 * Math.Sqrt(c * (1 - c) / k), 1e-15);
        }

        var (geometry, layout) = model.Pack();
        geometry[StageLayout.IntervalsTheoreticalCoverageIndex].ShouldBe(c);
        geometry[layout[StageLayout.IntervalsBandOffsetIndex]].ShouldBe(model.BandHalfWidths[0]);
    }

    [Fact]
    public void Band_SpansEveryKToR()
    {
        foreach (var progress in new[] { 0, 10, 150 })
        {
            var model = ModelOf(Small(), progress);
            model.BandHalfWidths.Count.ShouldBe(150);
            model.Pack().Layout[StageLayout.IntervalsBandCountIndex].ShouldBe(150);
        }

        Lab04ChartModel.NotComputed(Small(), 0).BandHalfWidths.Count.ShouldBe(150);
    }

    [Fact]
    public void Nominal_OnlyUnderNaiveZ()
    {
        var t = ModelOf(Small((Lab04.ConfidenceId, 0.9)), 150);
        var z = ModelOf(Small((Lab04.ConfidenceId, 0.9), (Lab04.MethodId, 1)), 150);

        t.HasNominal.ShouldBeFalse();
        t.Nominal.ShouldBeNull();
        z.HasNominal.ShouldBeTrue();
        z.Nominal.ShouldBe(0.9);
        t.Pack().Layout[StageLayout.IntervalsMethodIndex].ShouldBe(StageLayout.IntervalsMethodT);
        z.Pack().Layout[StageLayout.IntervalsMethodIndex].ShouldBe(StageLayout.IntervalsMethodZ);
    }

    [Fact]
    public void Bias_SeriesAreRunningUnbiasedAndBiasedVariance()
    {
        var parameters = Small((Lab04.SigmaId, 2));
        var computation = Filled(parameters);

        var model = Lab04ChartModel.From(computation.Run.Snapshot(80), parameters, computation);

        model.UnbiasedVariance.Count.ShouldBe(80);
        model.BiasedVariance.Count.ShouldBe(80);
        var (geometry, layout) = model.Pack();
        for (var k = 1; k <= 80; k++)
        {
            model.UnbiasedVariance[k - 1].ShouldBe(computation.Run.RunningUnbiasedVariance(k));
            model.BiasedVariance[k - 1].ShouldBe(computation.Run.RunningBiasedVariance(k));
            geometry[layout[StageLayout.IntervalsUnbiasedOffsetIndex] + k - 1].ShouldBe(model.UnbiasedVariance[k - 1]);
            geometry[layout[StageLayout.IntervalsBiasedOffsetIndex] + k - 1].ShouldBe(model.BiasedVariance[k - 1]);
            geometry[layout[StageLayout.IntervalsCoverageOffsetIndex] + k - 1].ShouldBe(model.Coverage[k - 1]);
        }
    }

    [Fact]
    public void Bias_TheoryLinesAreSigmaSquaredAndBiasedExpectation()
    {
        var parameters = Small((Lab04.SigmaId, 2), (Lab04.ObservationsId, 4));

        var model = ModelOf(parameters, 150);

        model.Variance.ShouldBe(4);
        model.ExpectedBiasedVariance.ShouldBe(3, 1e-15);
        var (geometry, _) = model.Pack();
        geometry[StageLayout.IntervalsSigmaSquaredIndex].ShouldBe(4);
        geometry[StageLayout.IntervalsBiasedTargetIndex].ShouldBe(3, 1e-15);
    }

    [Fact]
    public void CoverageAndBiasYRanges_AreZeroToOneAndZeroToOneAndAQuarterSigmaSquared()
    {
        var model = ModelOf(Small((Lab04.SigmaId, 1.5)), 150);

        (model.CoverageXMin, model.CoverageXMax, model.CoverageYMin, model.CoverageYMax).ShouldBe((1.0, 150.0, 0.0, 1.0));
        (model.BiasXMin, model.BiasXMax, model.BiasYMin, model.BiasYMax).ShouldBe((1.0, 150.0, 0.0, 2.8125));
        model.CoverageYTicks().ShouldBe([0, 0.2, 0.4, 0.6, 0.8, 1]);
        model.BiasYTicks().ShouldBe(ChartTicks.For(0, 2.8125, target: 5));
        model.SmallPlotXTicks().ShouldBe(ChartTicks.For(1, 150, target: 8, minStep: 1));
        var (geometry, _) = model.Pack();
        geometry[5..14].ToArray().ShouldBe([1, 150, 0, 1, model.TheoreticalCoverage, 1, 150, 0, 2.8125]);

        // R = 1: the x mapping widens to [1, 2], the only tick is 1.
        var single = ModelOf(ParametersOf((Lab04.ReplicatesId, 1)), 1);
        single.SmallPlotXTicks().ShouldBe([1]);
        single.SmallPlotViewX(1).ShouldBe(0);
        single.SmallPlotViewX(2).ShouldBe(800);
    }

    [Fact]
    public void ProgressZero_HasAxesTheoryAndBandAndNoIntervalsOrSeries()
    {
        var model = ModelOf(Small(), 0);

        model.Intervals.ShouldBeEmpty();
        model.Coverage.ShouldBeEmpty();
        model.UnbiasedVariance.ShouldBeEmpty();
        model.BiasedVariance.ShouldBeEmpty();
        model.BandHalfWidths.Count.ShouldBe(150);
        model.XMax.ShouldBeGreaterThan(model.XMin);
        model.XTicks().ShouldNotBeEmpty();
        model.Variance.ShouldBe(1);
        model.HasCaption.ShouldBeFalse();
        var (_, layout) = model.Pack();
        layout[StageLayout.IntervalsIntervalCountIndex].ShouldBe(0);
        layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(0);
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData()
    {
        var parameters = ParametersOf((Lab04.ObservationsId, 200), (Lab04.ReplicatesId, 2_000));
        var computed = ModelOf(Small((Lab04.ObservationsId, 200)), 0);

        var model = Lab04ChartModel.NotComputed(parameters, 2_000);

        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.Progress.ShouldBe(2_000);
        model.Prefix.ShouldBe(2_000);
        model.TagKind.ShouldBe(StageTagKind.None);
        model.Intervals.ShouldBeEmpty();
        model.Coverage.ShouldBeEmpty();
        model.BandHalfWidths.Count.ShouldBe(2_000);
        (model.XMin, model.XMax).ShouldBe((computed.XMin, computed.XMax));
        model.TheoreticalCoverage.ShouldBe(computed.TheoreticalCoverage);
        model.Variance.ShouldBe(computed.Variance);
        model.ExpectedBiasedVariance.ShouldBe(computed.ExpectedBiasedVariance);
        model.XTicks().ShouldBe(computed.XTicks());
        var (_, layout) = model.Pack();
        layout[StageLayout.IntervalsHasCaptionIndex].ShouldBe(1);
        layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(0);

        Lab04ChartModel.NotComputed(parameters, 2_000, caption: false).Caption(En.Lab).ShouldBeNull();
    }

    [Fact]
    public void Update_CopiesSeries_HeldViewNeverReadsTheRun()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(150);
        var model = Lab04ChartModel.Reusable();

        model.Update(snapshot, parameters, computation, Lab04ChartModel.StackRange(parameters));

        computation.Reads.ShouldBe(3 * 150);
        var expected = model.Coverage.ToArray();
        var reads = computation.Reads;
        computation.Fail = true;
        var (geometry, layout) = model.Pack(updating: true);
        var copy = model.Copy();
        computation.Reads.ShouldBe(reads);
        copy.Coverage.ShouldBe(expected);
        Lab04ChartModel.Unpack(geometry, layout).Coverage.ShouldBe(expected);
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV5KindIntervals()
    {
        var reusable = Lab04ChartModel.Reusable();
        foreach (var (parameters, progress, ready) in new[]
        {
            (Small(), 150, (int?)null),
            (Small((Lab04.MethodId, 1), (Lab04.ConfidenceId, 0.8)), 40, null),
            (Small((Lab04.ObservationsId, 2)), 0, null),
            (Small((Lab04.SigmaId, 3), (Lab04.MuId, -2)), 140, 70),
        })
        {
            var computation = Filled(parameters, ready);
            var snapshot = ready is null ? computation.Run.Snapshot(progress) : computation.Run.Provisional(progress);
            var expected = Lab04ChartModel.From(snapshot, parameters, computation);

            var (geometry, layout) = reusable.Update(snapshot, parameters, computation, Lab04ChartModel.StackRange(parameters)).Pack();

            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindIntervals);
            ShouldBeTheChartOf(Lab04ChartModel.Unpack(geometry, layout), expected);
            ShouldBeTheChartOf(reusable.Copy(), expected);
        }

        var notComputed = Lab04ChartModel.NotComputed(Small(), 9);
        var (g, l) = notComputed.Pack();
        ShouldBeTheChartOf(Lab04ChartModel.Unpack(g, l), notComputed);
        var compact = ModelOf(Small(), 150, compact: true);
        var (cg, cl) = compact.Pack();
        ShouldBeTheChartOf(Lab04ChartModel.Unpack(cg, cl), compact);

        var shortGeometry = g[..^1].ToArray();
        var layoutCopy = l.ToArray();
        var geometryCopy = g.ToArray();
        Should.Throw<ArgumentException>(() => Lab04ChartModel.Unpack(shortGeometry, layoutCopy));
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 6;
        Should.Throw<ArgumentException>(() => Lab04ChartModel.Unpack(geometryCopy, wrongVersion));
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindMeans;
        Should.Throw<ArgumentException>(() => Lab04ChartModel.Unpack(geometryCopy, wrongKind));
    }

    [Fact]
    public void Pack_GeometryHeaderIsSeventeenLong()
    {
        var model = ModelOf(Small((Lab04.MuId, 1), (Lab04.SigmaId, 0.5)), 20);

        var (geometry, layout) = model.Pack();

        StageLayout.IntervalsGeometryHeaderLength.ShouldBe(17);
        layout[StageLayout.IntervalsOffsetIndex].ShouldBe(17);
        geometry[..5].ToArray().ShouldBe([-1, 3, 0, 100, 1]);
        layout[StageLayout.IntervalsCoverageOffsetIndex].ShouldBe(17 + (4 * 20));
        layout[StageLayout.IntervalsUnbiasedOffsetIndex].ShouldBe(17 + (4 * 20) + 20);
        layout[StageLayout.IntervalsBiasedOffsetIndex].ShouldBe(17 + (4 * 20) + 40);
        layout[StageLayout.IntervalsBandOffsetIndex].ShouldBe(17 + (4 * 20) + 60);
        layout[StageLayout.IntervalsTickOffsetIndex].ShouldBe(17 + (4 * 20) + 60 + 150);
        layout[StageLayout.IntervalsReplicatesIndex].ShouldBe(150);
        layout[StageLayout.IntervalsObservationsIndex].ShouldBe(10);
        layout[StageLayout.IntervalsCoveragePlotHeightIndex].ShouldBe(400);
        layout[StageLayout.IntervalsBiasPlotHeightIndex].ShouldBe(400);
        layout[21..].ToArray().ShouldBe([0, 0, 0]);
    }

    [Fact]
    public void Pack_NominalConfidenceInGeometryUnderNaiveZ()
    {
        var model = ModelOf(Small((Lab04.MethodId, 1), (Lab04.ConfidenceId, 0.999)), 150);

        var (geometry, layout) = model.Pack();

        layout[StageLayout.IntervalsMethodIndex].ShouldBe(StageLayout.IntervalsMethodZ);
        geometry[StageLayout.IntervalsNominalIndex].ShouldBe(0.999);
        Lab04ChartModel.Unpack(geometry, layout).Nominal.ShouldBe(0.999);
    }

    [Fact]
    public void Pack_IntervalsCarryLowerUpperCoveredAndReplicate()
    {
        var model = ModelOf(Small(), 130);

        var (geometry, layout) = model.Pack();

        var at = layout[StageLayout.IntervalsOffsetIndex];
        layout[StageLayout.IntervalsIntervalCountIndex].ShouldBe(100);
        for (var i = 0; i < 100; i++)
        {
            var interval = model.Intervals[i];
            geometry.Slice(at + (4 * i), 4).ToArray().ShouldBe([interval.Lower, interval.Upper, interval.Covered ? 1 : 0, interval.Replicate]);
        }

        geometry[at + 3].ShouldBe(30);
    }

    [Fact]
    public void Compact_HasStackOnly()
    {
        var full = ModelOf(Small(), 150);

        var model = ModelOf(Small(), 150, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.HasSmallPlots.ShouldBeFalse();
        model.Intervals.ShouldBe(full.Intervals);
        model.Coverage.ShouldBeEmpty();
        model.UnbiasedVariance.ShouldBeEmpty();
        model.BiasedVariance.ShouldBeEmpty();
        model.BandHalfWidths.ShouldBeEmpty();
        model.HasNominal.ShouldBeFalse();
        model.CoverageYTicks().ShouldBeEmpty();
        model.BiasYTicks().ShouldBeEmpty();
        (model.XMin, model.XMax).ShouldBe((full.XMin, full.XMax));
        var (_, layout) = model.Pack();
        layout[StageLayout.IntervalsCoveragePlotHeightIndex].ShouldBe(0);
        layout[StageLayout.IntervalsBiasPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.IntervalsSeriesCountIndex].ShouldBe(0);
        layout[StageLayout.IntervalsBandCountIndex].ShouldBe(0);
        Lab04ChartModel.NotComputed(Small(), 0, compact: true).HasSmallPlots.ShouldBeFalse();
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var range = Lab04ChartModel.StackRange(parameters);
        var snapshots = new[] { 10, 50, 100, 120, 150 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab04ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, range).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, range).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, range).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab04ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    private static void ShouldBeTheChartOf(Lab04ChartModel actual, Lab04ChartModel expected)
    {
        actual.Observations.ShouldBe(expected.Observations);
        actual.Replicates.ShouldBe(expected.Replicates);
        actual.Method.ShouldBe(expected.Method);
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.TagKind.ShouldBe(expected.TagKind);
        actual.HasCaption.ShouldBe(expected.HasCaption);
        actual.IsCompact.ShouldBe(expected.IsCompact);
        (actual.XMin, actual.XMax, actual.YMin, actual.YMax).ShouldBe((expected.XMin, expected.XMax, expected.YMin, expected.YMax));
        actual.Mu.ShouldBe(expected.Mu);
        actual.TheoreticalCoverage.ShouldBe(expected.TheoreticalCoverage);
        actual.Variance.ShouldBe(expected.Variance);
        actual.ExpectedBiasedVariance.ShouldBe(expected.ExpectedBiasedVariance);
        actual.Confidence.ShouldBe(expected.Confidence);
        actual.Intervals.ShouldBe(expected.Intervals);
        actual.Coverage.ShouldBe(expected.Coverage);
        actual.UnbiasedVariance.ShouldBe(expected.UnbiasedVariance);
        actual.BiasedVariance.ShouldBe(expected.BiasedVariance);
        actual.BandHalfWidths.ShouldBe(expected.BandHalfWidths);
        actual.XTicks().ShouldBe(expected.XTicks());
        actual.SubsetNote(En.Lab04).ShouldBe(expected.SubsetNote(En.Lab04));
    }

    // A Lab04Run behind the chart model's seam, counting the running values read.
    internal sealed class RunComputation(Lab04Run run) : ILab04Computation
    {
        public Lab04Run Run { get; } = run;

        public int Reads { get; private set; }

        public bool Fail { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab04Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab04Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab04Snapshot Provisional(int progress) => Run.Provisional(progress);

        public double RunningCoverage(int k)
        {
            Count();
            return Run.RunningCoverage(k);
        }

        public double RunningUnbiasedVariance(int k)
        {
            Count();
            return Run.RunningUnbiasedVariance(k);
        }

        public double RunningBiasedVariance(int k)
        {
            Count();
            return Run.RunningBiasedVariance(k);
        }

        private void Count()
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }

            Reads++;
        }
    }
}
