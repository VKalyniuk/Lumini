using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB15's Smile chart model (spec Q-069, *The charts*, *Stage module: the smile kind*, rules 1 and
// 3): the axes, the three smiles, the term structure, the surface, the markers, the undefined
// count, compact mode, the held panels and their marks, and the packing into layout v17's kind 17.
// Snapshots come from real runs at the defaults and at a small-variance corner (xi 1.5, rho -0.95,
// T 0.1) whose far strikes have no implied volatility; a frame with fewer items ready comes from
// an unfilled run filled part way.
public class Lab15ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly Seed OtherSeed = new(0x5eed_0001);

    private static Lab15Parameters Defaults => Lab15Parameters.From(Lab15.Definition.Defaults());

    private static Lab15Parameters Corner => With(
        (Lab15.InitialVarianceId, 0.0025), (Lab15.LongRunVarianceId, 0.0025), (Lab15.MeanReversionId, 0.1),
        (Lab15.VolOfVolId, 1.5), (Lab15.CorrelationId, -0.95), (Lab15.MaturityId, 0.1));

    private static Lab15Parameters With(params (string Id, double Value)[] values)
    {
        var parameters = Lab15.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameters = parameters.With(id, value);
        }

        return Lab15Parameters.From(parameters);
    }

    private static Lab15Snapshot Complete(Lab15Parameters parameters, Seed? seed = null) =>
        new Lab15Run(parameters, seed ?? Seed.Default).Snapshot(Lab15Run.SmileMax);

    // A frame of parameters with the first ready items computed, drawn at the full progress.
    private static Lab15Snapshot Partial(Lab15Parameters parameters, int ready)
    {
        var run = Lab15Run.Unfilled(parameters, Seed.Default);
        run.Fill(ready, int.MaxValue);
        return run.Provisional(Lab15Run.SmileMax);
    }

    private static int Flags(Lab15ChartModel model) => model.Pack().Layout[StageLayout.SmileFlagsIndex];

    private static double ValueOf(Estimate estimate) => estimate.IsDefined ? estimate.Value : double.NaN;

    [Fact]
    public void Axes_UnionOfSmileAndSurfaceRangesWithHeadroomIncludesRootThetaAndRootV0()
    {
        foreach (var parameters in new[] { Defaults, Corner, With((Lab15.InitialVarianceId, 0.09)), With((Lab15.LongRunVarianceId, 0.16)) })
        {
            var snapshot = Complete(parameters);
            var smile = snapshot.Smile.ShouldNotBeNull().VolatilityRange.ShouldNotBeNull();
            var surface = snapshot.Surface.ShouldNotBeNull().VolatilityRange.ShouldNotBeNull();
            var min = new[] { smile.Min, surface.Min, Math.Sqrt(parameters.LongRunVariance), Math.Sqrt(parameters.InitialVariance) }.Min();
            var max = new[] { smile.Max, surface.Max, Math.Sqrt(parameters.LongRunVariance), Math.Sqrt(parameters.InitialVariance) }.Max();
            var pad = 0.1 * (max - min);

            var axes = Lab15ChartModel.AxesFor(parameters, snapshot, snapshot.Surface);

            // Rounded out to whole percent around the padded union.
            axes.VolatilityMin.ShouldBe(Math.Max(0, Math.Floor(((min - pad) * 100) + 1e-9)) / 100);
            axes.VolatilityMax.ShouldBe(Math.Ceiling(((max + pad) * 100) - 1e-9) / 100);
            axes.VolatilityMin.ShouldBeLessThanOrEqualTo(Math.Max(0, min - pad) + 1e-12);
            axes.VolatilityMax.ShouldBeGreaterThanOrEqualTo(max + pad - 1e-12);
            (axes.VolatilityMax - (max + pad)).ShouldBeLessThan(0.01);
            axes.MaturityMax.ShouldBe(parameters.Maturity);

            // The model draws on them, its colour scale the same range.
            var model = Lab15ChartModel.From(snapshot, parameters);
            model.Axes.ShouldBe(axes);
            (model.ScaleMin, model.ScaleMax).ShouldBe((axes.VolatilityMin, axes.VolatilityMax));
            (model.RootTheta, model.RootV0).ShouldBe((Math.Sqrt(parameters.LongRunVariance), Math.Sqrt(parameters.InitialVariance)));
            model.NoData.ShouldBeFalse();
        }

        // v0 0.09 puts sqrt(v0) = 30 % above the defaults' smile: the axis reaches past it.
        var high = With((Lab15.InitialVarianceId, 0.09));
        Lab15ChartModel.AxesFor(high, Complete(high), Complete(high).Surface).VolatilityMax.ShouldBeGreaterThan(0.3);

        // The surface counts: a wider held surface widens the axis.
        var corner = Complete(Corner);
        var withHeld = Lab15ChartModel.AxesFor(Defaults, Complete(Defaults), corner.Surface);
        var own = Lab15ChartModel.AxesFor(Defaults, Complete(Defaults), Complete(Defaults).Surface);
        (withHeld.VolatilityMax - withHeld.VolatilityMin).ShouldBeGreaterThan(own.VolatilityMax - own.VolatilityMin);
    }

    [Fact]
    public void Axes_NoDefinedValue_IsTenToThirtyWithNoData()
    {
        Lab15ChartModel.AxesFor(Defaults, null, null).ShouldBe(new Lab15Axes(0.1, 0.3, Defaults.Maturity));
        Lab15ChartModel.AxesFor(Corner, Partial(Corner, 20), null).ShouldBe(new Lab15Axes(0.1, 0.3, 0.1));

        var notComputed = Lab15ChartModel.NotComputed(Defaults);
        notComputed.NoData.ShouldBeTrue();
        notComputed.Axes.ShouldBe(new Lab15Axes(0.1, 0.3, Defaults.Maturity));
        (Flags(notComputed) & StageLayout.SmileFlagNoData).ShouldBe(StageLayout.SmileFlagNoData);
        (notComputed.Progress, notComputed.Prefix, notComputed.TagKind).ShouldBe((41, 41, StageTagKind.None));
        notComputed.SmileVolatility(2, 24).ShouldBe(double.NaN);
        notComputed.SurfaceVolatility(1, 0).ShouldBe(double.NaN);
        notComputed.IsMasked(1, 0).ShouldBeFalse();

        // A frame with nothing held and no smile yet draws NoData too.
        var unfilled = Lab15ChartModel.From(Partial(Defaults, 0), Defaults);
        unfilled.NoData.ShouldBeTrue();
        unfilled.Axes.ShouldBe(new Lab15Axes(0.1, 0.3, Defaults.Maturity));
        Lab15ChartModel.From(Complete(Defaults), Defaults).NoData.ShouldBeFalse();
    }

    [Fact]
    public void Smile_ThreeMaturitiesAt57Strikes_UndefinedIsAGap()
    {
        foreach (var parameters in new[] { Defaults, Corner })
        {
            var snapshot = Complete(parameters);
            var smile = snapshot.Smile.ShouldNotBeNull();
            var model = Lab15ChartModel.From(snapshot, parameters);
            var (geometry, layout) = model.Pack();
            layout[StageLayout.SmileStrikeCountIndex].ShouldBe(57);
            layout[StageLayout.SmileMaturityCountIndex].ShouldBe(3);
            var at = layout[StageLayout.SmileOffsetIndex];
            at.ShouldBe(StageLayout.SmileGeometryHeaderLength);
            for (var m = 0; m < 3; m++)
            {
                for (var i = 0; i < 57; i++)
                {
                    var expected = ValueOf(smile.Volatility(m, i));
                    geometry[at + (57 * m) + i].ShouldBe(expected);
                    model.SmileVolatility(m, i).ShouldBe(expected);
                }
            }

            // Maturity-major in the order T/4, T/2, T; strikes even over [0.7, 1.4], as smile.js spaces them.
            smile.SmileMaturities.ShouldBe(new[] { parameters.Maturity / 4, parameters.Maturity / 2, parameters.Maturity }, 1e-15);
            for (var i = 0; i < 57; i++)
            {
                Lab15ChartModel.SmileMoneyness(i).ShouldBe(smile.Moneyness[i], 1e-15);
            }
        }

        // The corner's far strikes have no implied volatility: NaN, a gap, never a number.
        var corner = Lab15ChartModel.From(Complete(Corner), Corner);
        var gaps = Enumerable.Range(0, 3).SelectMany(m => Enumerable.Range(0, 57).Select(i => corner.SmileVolatility(m, i)))
            .Count(double.IsNaN);
        gaps.ShouldBe(Complete(Corner).Smile!.UndefinedCount);
        gaps.ShouldBeGreaterThan(0);
        Should.Throw<ArgumentOutOfRangeException>(() => corner.SmileVolatility(3, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => corner.SmileVolatility(0, 57));
    }

    [Fact]
    public void Term_FortyPointsOverZeroToT()
    {
        foreach (var parameters in new[] { Defaults, Corner, With((Lab15.MaturityId, 3)) })
        {
            var smile = Complete(parameters).Smile.ShouldNotBeNull();
            var model = Lab15ChartModel.From(Complete(parameters), parameters);
            var (geometry, layout) = model.Pack();
            layout[StageLayout.SmileTermPointCountIndex].ShouldBe(40);
            var at = layout[StageLayout.SmileTermOffsetIndex];
            at.ShouldBe(StageLayout.SmileGeometryHeaderLength + (3 * 57));
            for (var j = 1; j <= 40; j++)
            {
                geometry[at + (2 * (j - 1))].ShouldBe(parameters.Maturity * (j / 40.0), 1e-15);
                geometry[at + (2 * (j - 1)) + 1].ShouldBe(ValueOf(smile.TermVolatility(j)));
                model.TermMaturity(j).ShouldBe(geometry[at + (2 * (j - 1))]);
                model.TermVolatility(j).ShouldBe(geometry[at + (2 * (j - 1)) + 1]);
            }

            // x over (0, T]: the last point at T, the axis's end.
            model.TermMaturity(40).ShouldBe(parameters.Maturity, 1e-15);
            model.MaturityMax.ShouldBe(parameters.Maturity);
            model.TermViewX(model.TermMaturity(40)).ShouldBe(Lab15ChartModel.ViewBoxWidth, 1e-9);
            model.TermViewX(0).ShouldBe(0);
            geometry[StageLayout.SmileRootThetaIndex].ShouldBe(Math.Sqrt(parameters.LongRunVariance));
            geometry[StageLayout.SmileRootV0Index].ShouldBe(Math.Sqrt(parameters.InitialVariance));
        }

        Should.Throw<ArgumentOutOfRangeException>(() => Lab15ChartModel.NotComputed(Defaults).TermVolatility(0));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab15ChartModel.NotComputed(Defaults).TermVolatility(41));
    }

    [Fact]
    public void Surface_TwentyByTwentyNine_UndefinedIsMasked()
    {
        foreach (var parameters in new[] { Defaults, Corner })
        {
            var surface = Complete(parameters).Surface.ShouldNotBeNull();
            var model = Lab15ChartModel.From(Complete(parameters), parameters);
            var (geometry, layout) = model.Pack();
            (layout[StageLayout.SmileSurfaceStrikeCountIndex], layout[StageLayout.SmileSurfaceMaturityCountIndex]).ShouldBe((29, 20));
            var at = layout[StageLayout.SmileSurfaceOffsetIndex];
            at.ShouldBe(StageLayout.SmileGeometryHeaderLength + (3 * 57) + 80);
            var masked = 0;
            for (var j = 1; j <= 20; j++)
            {
                for (var i = 0; i < 29; i++)
                {
                    var expected = ValueOf(surface.Volatility(j - 1, i));
                    geometry[at + (29 * (j - 1)) + i].ShouldBe(expected);
                    model.SurfaceVolatility(j, i).ShouldBe(expected);
                    model.IsMasked(j, i).ShouldBe(double.IsNaN(expected));
                    model.HeatStop(j, i).ShouldBe(double.IsNaN(expected)
                        ? -1
                        : Lab11ChartModel.HeatStop(expected, model.ScaleMin, model.ScaleMax));
                    masked += double.IsNaN(expected) ? 1 : 0;
                }
            }

            masked.ShouldBe(surface.UndefinedCount);
        }

        // Cell (j, i) covers K/S0 = 0.7 + 0.025 i +- 0.0125 clipped to [0.7, 1.4], T (j - 1) / 20 to T j / 20.
        var defaults = Lab15ChartModel.From(Complete(Defaults), Defaults);
        var t = Defaults.Maturity;
        foreach (var (j, i, expected) in new[]
        {
            (1, 0, new[] { 0.7, 0.7125, 0, t / 20 }),
            (20, 28, new[] { 1.3875, 1.4, t * 19 / 20, t }),
            (10, 12, new[] { 0.9875, 1.0125, t * 9 / 20, t / 2 }),
        })
        {
            var cell = defaults.SurfaceCell(j, i);
            new[] { cell.MoneynessLow, cell.MoneynessHigh, cell.MaturityLow, cell.MaturityHigh }.ShouldBe(expected, 1e-12);
        }

        Should.Throw<ArgumentOutOfRangeException>(() => defaults.SurfaceVolatility(0, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => defaults.SurfaceVolatility(21, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => defaults.SurfaceVolatility(1, 29));
        Lab15ChartModel.From(Complete(Corner), Corner).UndefinedCount.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Markers_AreAtmAndTheSkewPoints()
    {
        foreach (var parameters in new[] { Defaults, With((Lab15.CorrelationId, 0.6)), Corner })
        {
            var snapshot = Complete(parameters);
            var smile = snapshot.Smile.ShouldNotBeNull();
            var model = Lab15ChartModel.From(snapshot, parameters);
            var (geometry, layout) = model.Pack();
            var at = layout[StageLayout.SmileMarkersOffsetIndex];
            at.ShouldBe(StageLayout.SmileGeometryHeaderLength + (3 * 57) + 80 + 580);
            geometry.Length.ShouldBe(at + 3);

            // The at-the-money volatility at T, then T's smile at 0.9 and at 1.1: the skew readout's points.
            geometry[at].ShouldBe(ValueOf(smile.AtmVolatility));
            geometry[at].ShouldBe(ValueOf(snapshot.Theory.AtmVolatility));
            geometry[at + 1].ShouldBe(model.SmileVolatility(2, Lab15ChartModel.SkewLowStrike));
            geometry[at + 2].ShouldBe(model.SmileVolatility(2, Lab15ChartModel.SkewHighStrike));
            smile.Moneyness[Lab15ChartModel.SkewLowStrike].ShouldBe(0.9, 1e-15);
            smile.Moneyness[Lab15ChartModel.SkewHighStrike].ShouldBe(1.1, 1e-15);
            (model.AtmVolatility, model.SkewLowVolatility, model.SkewHighVolatility)
                .ShouldBe((geometry[at], geometry[at + 1], geometry[at + 2]));
            if (smile.Skew.IsDefined)
            {
                (geometry[at + 1] - geometry[at + 2]).ShouldBe(smile.Skew.Value);
            }
            else
            {
                (double.IsNaN(geometry[at + 1]) || double.IsNaN(geometry[at + 2])).ShouldBeTrue();
            }
        }
    }

    [Fact]
    public void UndefinedCount_IsPackedAndFlagged()
    {
        var corner = Complete(Corner);
        var model = Lab15ChartModel.From(corner, Corner);
        var layout = model.Pack().Layout;
        layout[StageLayout.SmileUndefinedCountIndex].ShouldBe(corner.Surface!.UndefinedCount);
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagHasUndefined).ShouldBe(StageLayout.SmileFlagHasUndefined);
        model.HasUndefined.ShouldBeTrue();
        model.Caption(En.Lab15).ShouldBe(En.Lab15.UndefinedCaption(corner.Surface.UndefinedCount));

        // A high variance prices every surface cell: no count, no flag, no caption.
        var high = With((Lab15.InitialVarianceId, 0.25), (Lab15.LongRunVarianceId, 0.25));
        Complete(high).Surface!.UndefinedCount.ShouldBe(0);
        var defined = Lab15ChartModel.From(Complete(high), high);
        defined.Pack().Layout[StageLayout.SmileUndefinedCountIndex].ShouldBe(0);
        (Flags(defined) & StageLayout.SmileFlagHasUndefined).ShouldBe(0);
        defined.Caption(En.Lab15).ShouldBeNull();

        // The count is the drawn surface's: the held corner surface while the defaults' is not ready.
        var reusable = Lab15ChartModel.Reusable().Update(corner, Corner).Update(Partial(Defaults, 40), Defaults);
        reusable.UndefinedCount.ShouldBe(corner.Surface.UndefinedCount);
        (Flags(reusable) & StageLayout.SmileFlagHasUndefined).ShouldBe(StageLayout.SmileFlagHasUndefined);
    }

    [Fact]
    public void Between_NaNEnd_TakesTarget()
    {
        // The model writes an undefined value as NaN, never as a number the tween could pass through.
        var corner = Lab15ChartModel.From(Complete(Corner), Corner).Pack().Geometry.ToArray();
        corner.Count(double.IsNaN).ShouldBeGreaterThan(0);
        corner.ShouldAllBe(value => double.IsNaN(value) || double.IsFinite(value));

        // The module lerps a value only when both frames hold a number, else it takes the target's;
        // the flags and the counters are the target's.
        var smile = Module("lab-stage/kinds/smile.js");
        smile.ShouldContain("g[b + i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;");
        smile.ShouldContain("g[i] = Number.isFinite(x) && Number.isFinite(y) ? x + (y - x) * e : y;");
        smile.ShouldContain("return { g, l: tl };");
        smile.ShouldContain("block(L.SmileOffsetIndex, tl[L.StrikeCountIndex] * tl[L.MaturityCountIndex]);");
        smile.ShouldContain("block(L.TermOffsetIndex, L.TermStride * tl[L.TermPointCountIndex]);");
        smile.ShouldContain("block(L.SurfaceOffsetIndex, tl[L.SurfaceStrikeCountIndex] * tl[L.SurfaceMaturityCountIndex]);");
        smile.ShouldContain("block(L.MarkersOffsetIndex, L.MarkerCount);");
    }

    [Fact]
    public void Compact_DrawsSmilesOnly()
    {
        var snapshot = Complete(Defaults);
        var compact = Lab15ChartModel.From(snapshot, Defaults, compact: true);
        var full = Lab15ChartModel.From(snapshot, Defaults);
        var (geometry, layout) = compact.Pack();

        compact.IsCompact.ShouldBeTrue();
        compact.SmallPlotHeight.ShouldBe(0);
        layout[StageLayout.SmileSmallPlotHeightIndex].ShouldBe(0);
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagCompact).ShouldBe(StageLayout.SmileFlagCompact);
        full.SmallPlotHeight.ShouldBe(Lab15ChartModel.SmallPlotViewBoxHeight);
        full.Pack().Layout[StageLayout.SmileSmallPlotHeightIndex].ShouldBe(400);
        (Flags(full) & StageLayout.SmileFlagCompact).ShouldBe(0);

        // The smiles are the same; the module draws only them (no small plots, axes or tags).
        geometry.ToArray().ShouldBe(full.Pack().Geometry.ToArray());
        var module = Module("lab-stage/kinds/smile.js");
        module.ShouldContain("if ((l[L.FlagsIndex] & SmileFlagCompact) !== 0) {");
        module.ShouldContain("return compactMetrics(width);");
    }

    [Fact]
    public void Pack_RoundTripsThroughTheNewLayoutVersion()
    {
        var models = new List<Lab15ChartModel>
        {
            Lab15ChartModel.From(Complete(Defaults), Defaults),
            Lab15ChartModel.From(Complete(Corner), Corner),
            Lab15ChartModel.From(Complete(Defaults), Defaults, compact: true),
            Lab15ChartModel.NotComputed(Corner),
            Lab15ChartModel.From(Partial(Defaults, 40), Defaults),
            Lab15ChartModel.Reusable().Update(Complete(Corner), Corner)
                .Update(Partial(Defaults, 40), Defaults, Lab15ChartModel.AxesFor(Corner, Complete(Corner), Complete(Corner).Surface), markHeld: true)
                .Copy(),
            Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults).Update(Partial(Corner, 12), Corner, markHeld: true).Copy(),
            Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults).Update(Partial(Corner, 12), Corner).Copy(),
        };

        foreach (var model in models)
        {
            foreach (var updating in new[] { false, true })
            {
                var packed = model.Pack(updating);
                var layout = packed.Layout.ToArray();
                var geometry = packed.Geometry.ToArray();
                layout[StageLayout.VersionIndex].ShouldBe(18);
                layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindSmile);
                layout[StageLayout.ProgressIndex].ShouldBe(41);
                layout[StageLayout.PrefixIndex].ShouldBe(model.Prefix);
                layout[StageLayout.SmileOffsetIndex].ShouldBe(9);
                layout[StageLayout.SmileTermOffsetIndex].ShouldBe(9 + 171);
                layout[StageLayout.SmileSurfaceOffsetIndex].ShouldBe(9 + 171 + 80);
                layout[StageLayout.SmileMarkersOffsetIndex].ShouldBe(9 + 171 + 80 + 580);
                geometry.Length.ShouldBe(9 + 171 + 80 + 580 + 3);
                new[] { 15, 17, 18, 19, 20, 21, 22 }.ShouldAllBe(index => layout[index] == 0);
                geometry[StageLayout.SmileMoneynessMinIndex].ShouldBe(0.7);
                geometry[StageLayout.SmileMoneynessMaxIndex].ShouldBe(1.4);
                geometry[StageLayout.SmileVolatilityMinIndex].ShouldBe(model.VolatilityMin);
                geometry[StageLayout.SmileVolatilityMaxIndex].ShouldBe(model.VolatilityMax);
                geometry[StageLayout.SmileMaturityMaxIndex].ShouldBe(model.MaturityMax);
                geometry[StageLayout.SmileScaleMinIndex].ShouldBe(model.VolatilityMin);
                geometry[StageLayout.SmileScaleMaxIndex].ShouldBe(model.VolatilityMax);

                var back = Lab15ChartModel.Unpack(geometry, layout);
                back.IsReusable.ShouldBeFalse();
                (back.NoData, back.IsCompact, back.Progress, back.Prefix, back.UndefinedCount, back.HoldsSmile, back.HoldsSurface)
                    .ShouldBe((model.NoData, model.IsCompact, model.Progress, model.Prefix, model.UndefinedCount, model.HoldsSmile, model.HoldsSurface));
                (back.MarksHeldSmile, back.MarksHeldSurface, back.Axes, back.RootTheta, back.RootV0)
                    .ShouldBe((model.MarksHeldSmile, model.MarksHeldSurface, model.Axes, model.RootTheta, model.RootV0));
                back.Caption(En.Lab15).ShouldBe(model.Caption(En.Lab15));
                back.Pack(updating).Geometry.ToArray().ShouldBe(geometry);
                back.Pack(updating).Layout.ToArray().ShouldBe(layout);
            }
        }

        // Anything else throws: another version or kind, a geometry of another length, flags that disagree.
        var good = models[1].Pack();
        var goodGeometry = good.Geometry.ToArray();
        var wrongVersion = good.Layout.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 16;
        Should.Throw<ArgumentException>(() => Lab15ChartModel.Unpack(goodGeometry, wrongVersion));
        var wrongKind = good.Layout.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindFourier;
        Should.Throw<ArgumentException>(() => Lab15ChartModel.Unpack(goodGeometry, wrongKind));
        var goodLayout = good.Layout.ToArray();
        Should.Throw<ArgumentException>(() => Lab15ChartModel.Unpack(goodGeometry[..^1], goodLayout));
        var wrongFlags = good.Layout.ToArray();
        wrongFlags[StageLayout.SmileFlagsIndex] ^= StageLayout.SmileFlagHasUndefined;
        Should.Throw<ArgumentException>(() => Lab15ChartModel.Unpack(goodGeometry, wrongFlags));
        var markedComplete = good.Layout.ToArray();
        markedComplete[StageLayout.SmileFlagsIndex] |= StageLayout.SmileFlagSurfaceHeld;
        Should.Throw<ArgumentException>(() => Lab15ChartModel.Unpack(goodGeometry, markedComplete));
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var frames = new (Lab15Snapshot Snapshot, Lab15Parameters Parameters)[]
        {
            (Complete(Defaults), Defaults),
            (Partial(Corner, 40), Corner),
            (Partial(Corner, 12), Corner),
            (Complete(Corner), Corner),
            (Complete(Defaults, OtherSeed), Defaults),
        };
        var held = Lab15ChartModel.AxesFor(Defaults, Complete(Defaults), Complete(Defaults).Surface);
        var model = Lab15ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(frames[0].Snapshot, Defaults).Pack();
        var firstLength = firstGeometry.Length;

        void Frames()
        {
            foreach (var (snapshot, parameters) in frames)
            {
                model.Update(snapshot, parameters).Pack();
                model.Update(snapshot, parameters, held, markHeld: true).Pack(updating: true);
                model.Update(snapshot, parameters, held, compact: true).Pack();
            }
        }

        var allocated = Allocations.Minimum(Frames);

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(frames[0].Snapshot, Defaults).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);

        // Only a reusable model is updated.
        Should.Throw<InvalidOperationException>(() => Lab15ChartModel.From(Complete(Defaults), Defaults).Update(Complete(Defaults), Defaults));
    }

    [Fact]
    public void Model_DoesNotDependOnSeed()
    {
        foreach (var parameters in new[] { Defaults, Corner })
        {
            var one = Lab15ChartModel.From(Complete(parameters), parameters).Pack();
            var oneGeometry = one.Geometry.ToArray();
            var oneLayout = one.Layout.ToArray();
            var other = Lab15ChartModel.From(Complete(parameters, OtherSeed), parameters).Pack();

            other.Geometry.ToArray().ShouldBe(oneGeometry);
            other.Layout.ToArray().ShouldBe(oneLayout);
        }

        // Nor on a Paths key: K*, paths and steps draw nothing on Smile.
        var paths = With((Lab15.CheckMoneynessId, 1.2), (Lab15.PathsId, 5_000), (Lab15.StepsId, 100));
        Lab15ChartModel.From(Complete(paths), paths).Pack().Geometry.ToArray()
            .ShouldBe(Lab15ChartModel.From(Complete(Defaults), Defaults).Pack().Geometry.ToArray());
    }

    [Fact]
    public void Update_SurfaceItemIncomplete_DrawsHeldSurface()
    {
        // A model drag from the defaults to xi 0.6: the smile is ready, the surface item is not.
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var start = Complete(Defaults);
        var frame = Partial(dragged, 40);
        frame.Smile.ShouldNotBeNull();
        frame.Surface.ShouldBeNull();

        var model = Lab15ChartModel.Reusable().Update(start, Defaults).Update(frame, dragged);

        model.HoldsSurface.ShouldBeTrue();
        model.HoldsSmile.ShouldBeFalse();
        model.Prefix.ShouldBe(40);
        model.Surface.ShouldBeSameAs(start.Surface);
        model.Smile.ShouldBeSameAs(frame.Smile);
        for (var j = 1; j <= 20; j++)
        {
            for (var i = 0; i < 29; i++)
            {
                model.SurfaceVolatility(j, i).ShouldBe(ValueOf(start.Surface!.Volatility(j - 1, i)));
            }
        }

        // The smile is the frame's own.
        model.SmileVolatility(2, 24).ShouldBe(ValueOf(frame.Smile.AtmVolatility));
        model.SmileVolatility(2, 24).ShouldNotBe(ValueOf(start.Smile!.AtmVolatility));

        // The surface item done: the frame's own surface, nothing held.
        var settled = Complete(dragged);
        model.Update(settled, dragged);
        model.HoldsSurface.ShouldBeFalse();
        model.Surface.ShouldBeSameAs(settled.Surface);
        model.SurfaceVolatility(1, 0).ShouldBe(ValueOf(settled.Surface!.Volatility(0, 0)));
    }

    [Fact]
    public void Pack_HeldSurfaceDuringDrag_SetsSurfaceHeldFlagAndNoStageTag()
    {
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var model = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 40), dragged, markHeld: true);

        model.MarksHeldSurface.ShouldBeTrue();
        model.MarksHeldSmile.ShouldBeFalse();
        var layout = model.Pack().Layout;
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSmileHeld).ShouldBe(0);
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        layout[StageLayout.PrefixIndex].ShouldBe(40);
        layout[StageLayout.ProgressIndex].ShouldBe(41);

        // A complete frame during the drag marks nothing.
        model.Update(Complete(dragged), dragged, markHeld: true);
        model.MarksHeldSurface.ShouldBeFalse();
        (Flags(model) & (StageLayout.SmileFlagSurfaceHeld | StageLayout.SmileFlagSmileHeld)).ShouldBe(0);
    }

    [Fact]
    public void Pack_HeldSurfaceAfterDiscreteChange_NoSurfaceHeldFlag()
    {
        var typed = With((Lab15.VolOfVolId, 0.6));
        var model = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults).Update(Partial(typed, 40), typed);

        model.HoldsSurface.ShouldBeTrue();
        model.MarksHeldSurface.ShouldBeFalse();
        (Flags(model) & StageLayout.SmileFlagSurfaceHeld).ShouldBe(0);
        model.Pack().Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);

        // Past one second the frame's Updating tag shows, unmarked (DEC-46).
        model.Pack(updating: true).Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);
    }

    [Fact]
    public void Pack_UpdatingWhileMarked_TagIsNone()
    {
        var dragged = With((Lab15.CorrelationId, 0.3));
        var model = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults);

        foreach (var ready in new[] { 40, 12 })
        {
            model.Update(Partial(dragged, ready), dragged, markHeld: true);
            (model.MarksHeldSmile || model.MarksHeldSurface).ShouldBeTrue();

            var layout = model.Pack(updating: true).Layout;

            layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
            (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);
        }

        // Unmarked, the same frame takes the Updating tag.
        model.Update(Complete(dragged), dragged, markHeld: true).Pack(updating: true).Layout[StageLayout.TagKindIndex]
            .ShouldBe((int)StageTagKind.Updating);
    }

    [Fact]
    public void Update_MaturityItemsIncomplete_DrawsHeldSmileTermAndSurface()
    {
        // A drag frame whose ceiling stopped the smile short: 12 of the 40 maturity items.
        var dragged = With((Lab15.VolOfVolId, 0.6), (Lab15.MaturityId, 2));
        var start = Complete(Defaults);
        var frame = Partial(dragged, 12);
        frame.Smile.ShouldBeNull();

        var model = Lab15ChartModel.Reusable().Update(start, Defaults).Update(frame, dragged);

        (model.HoldsSmile, model.HoldsSurface, model.Prefix).ShouldBe((true, true, 12));
        model.Smile.ShouldBeSameAs(start.Smile);
        model.Surface.ShouldBeSameAs(start.Surface);
        var reference = Lab15ChartModel.From(start, Defaults);
        for (var m = 0; m < 3; m++)
        {
            for (var i = 0; i < 57; i++)
            {
                model.SmileVolatility(m, i).ShouldBe(reference.SmileVolatility(m, i));
            }
        }

        // The term structure is the held one, at the held smile's maturities; never two parameter sets.
        for (var j = 1; j <= 40; j++)
        {
            model.TermMaturity(j).ShouldBe(reference.TermMaturity(j));
            model.TermVolatility(j).ShouldBe(reference.TermVolatility(j));
        }

        model.SurfaceVolatility(5, 5).ShouldBe(reference.SurfaceVolatility(5, 5));
        (model.AtmVolatility, model.SkewLowVolatility, model.SkewHighVolatility)
            .ShouldBe((reference.AtmVolatility, reference.SkewLowVolatility, reference.SkewHighVolatility));

        // sqrt(theta), sqrt(v0) and T on the axes are the shown parameters'.
        model.MaturityMax.ShouldBe(2);
    }

    [Fact]
    public void Pack_HeldSmileDuringDrag_SetsSmileHeldFlag()
    {
        var dragged = With((Lab15.VolOfVolId, 0.6));
        var model = Lab15ChartModel.Reusable().Update(Complete(Defaults), Defaults)
            .Update(Partial(dragged, 12), dragged, markHeld: true);

        (model.MarksHeldSmile, model.MarksHeldSurface).ShouldBe((true, true));
        var layout = model.Pack().Layout;
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSmileHeld).ShouldBe(StageLayout.SmileFlagSmileHeld);
        (layout[StageLayout.SmileFlagsIndex] & StageLayout.SmileFlagSurfaceHeld).ShouldBe(StageLayout.SmileFlagSurfaceHeld);
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.None);
        layout[StageLayout.PrefixIndex].ShouldBe(12);

        // Unmarked after a discrete change; the smile ready clears the smile's mark only.
        model.Update(Partial(dragged, 12), dragged);
        (Flags(model) & StageLayout.SmileFlagSmileHeld).ShouldBe(0);
        model.Update(Partial(dragged, 40), dragged, markHeld: true);
        (Flags(model) & (StageLayout.SmileFlagSmileHeld | StageLayout.SmileFlagSurfaceHeld)).ShouldBe(StageLayout.SmileFlagSurfaceHeld);
    }

    // A stage module's source, embedded in the test assembly (Quant.Web.js/...).
    private static string Module(string path)
    {
        var assembly = typeof(Lab15ChartModelTests).Assembly;
        var name = assembly.GetManifestResourceNames()
            .Single(resource => resource.Replace('\\', '/').EndsWith("js/" + path, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
