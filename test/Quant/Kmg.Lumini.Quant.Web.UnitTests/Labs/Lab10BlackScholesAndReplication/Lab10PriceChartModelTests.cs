using Kmg.Lumini.Quant.Web.Localisation;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's Price chart model (spec Q-035, Stage module: layout v11, kinds 10 and 11, The Price
// chart): the axes, the value curve and the payoff, the flags and the caption, the header, layout
// v11's option value kind and the reused buffers.
public class Lab10PriceChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-9;

    // The defaults: a call, S0 100, K 100, T 1, r 3 %, sigma 20 %, on the Price tab.
    internal static Lab10Parameters Defaults() => Lab10Parameters.From(Lab10.Definition.Defaults());

    internal static Lab10PriceChartModel ModelOf(Lab10Parameters parameters, Lab10Axes? axes = null)
    {
        var run = new Lab10Run(parameters, Seed.Default);
        return Lab10PriceChartModel.From(run.Snapshot(1), parameters, axes);
    }

    private static int Flags(Lab10PriceChartModel model) => model.Pack().Layout[StageLayout.OptionValueFlagsIndex];

    [Fact]
    public void Axes_XIsQuarterToTwiceStrikeYCoversCurveAndPayoff()
    {
        foreach (var parameters in new[]
        {
            Defaults(),
            Defaults() with { Type = OptionType.Put, Strike = 140 },
            Defaults() with { Maturity = 0 },
        })
        {
            var pricing = Lab10Pricing.For(parameters);

            var axes = Lab10ChartModel.AxesFor(parameters);

            (axes.SpotMin, axes.SpotMax).ShouldBe((0.25 * parameters.Strike, 2 * parameters.Strike));
            var largest = Enumerable.Range(0, 241)
                .Select(j => axes.SpotMin + ((axes.SpotMax - axes.SpotMin) * j / 240))
                .Max(s => Math.Max(pricing.ValueAt(s), pricing.PayoffAt(s)));
            axes.ValueMax.ShouldBe(1.1 * largest, Tolerance);

            var model = ModelOf(parameters);
            (model.XMin, model.XMax, model.YMin, model.YMax).ShouldBe((axes.SpotMin, axes.SpotMax, 0, axes.ValueMax));
            model.Curve.Concat(model.Payoff).ShouldAllBe(v => v >= 0 && v <= model.YMax);
        }

        // The mu and the measure never move the Price axes (LAB10-2).
        var axesAtDefaults = Lab10ChartModel.AxesFor(Defaults());
        var other = Lab10ChartModel.AxesFor(Defaults() with { Drift = 0.25, Measure = Lab10Measure.P });
        (other.SpotMin, other.SpotMax, other.ValueMax).ShouldBe((axesAtDefaults.SpotMin, axesAtDefaults.SpotMax, axesAtDefaults.ValueMax));
    }

    [Fact]
    public void Curve_IsPricingValueAtOverTheSpotRange()
    {
        var parameters = Defaults() with { Spot = 110, Volatility = 0.35 };
        var pricing = Lab10Pricing.For(parameters);

        var model = ModelOf(parameters);

        model.Curve.Count.ShouldBe(241);
        model.CurveX(0).ShouldBe(25);
        model.CurveX(240).ShouldBe(200);
        model.CurveX(120).ShouldBe(25 + (175.0 * 120 / 240), Tolerance);
        for (var j = 0; j < 241; j++)
        {
            model.Curve[j].ShouldBe(pricing.ValueAt(model.CurveX(j)));
        }

        var (geometry, layout) = model.Pack();
        var offset = layout[StageLayout.OptionValueCurveOffsetIndex];
        offset.ShouldBe(StageLayout.OptionValueGeometryHeaderLength);
        geometry[offset + 77].ShouldBe(model.Curve[77]);

        // A held axis (a K drag): the curve is the new strike's, at the held axis's spots.
        var held = Lab10ChartModel.AxesFor(parameters);
        var dragged = parameters with { Strike = 130 };
        var heldModel = ModelOf(dragged, held);
        (heldModel.XMin, heldModel.XMax, heldModel.YMax).ShouldBe((held.SpotMin, held.SpotMax, held.ValueMax));
        heldModel.Curve[60].ShouldBe(Lab10Pricing.For(dragged).ValueAt(heldModel.CurveX(60)));
        heldModel.Strike.ShouldBe(130);
        Should.Throw<ArgumentOutOfRangeException>(() => model.CurveX(241));
    }

    [Fact]
    public void Payoff_IsIntrinsicAtExpiry()
    {
        foreach (var type in new[] { OptionType.Call, OptionType.Put })
        {
            var parameters = Defaults() with { Type = type, Strike = 120 };

            var model = ModelOf(parameters);

            for (var j = 0; j < 241; j++)
            {
                var s = model.CurveX(j);
                var intrinsic = type == OptionType.Call ? Math.Max(s - 120, 0) : Math.Max(120 - s, 0);
                model.Payoff[j].ShouldBe(intrinsic, Tolerance);
            }

            var (geometry, layout) = model.Pack();
            geometry[layout[StageLayout.OptionValuePayoffOffsetIndex] + 240].ShouldBe(model.Payoff[240]);
        }

        // At T = 0 the curve equals the payoff.
        var expired = ModelOf(Defaults() with { Maturity = 0 });
        for (var j = 0; j < 241; j++)
        {
            expired.Curve[j].ShouldBe(expired.Payoff[j], Tolerance);
        }
    }

    [Fact]
    public void Flags_ExpiredAndNoDiffusion()
    {
        (StageLayout.OptionValueFlagNoData, StageLayout.OptionValueFlagExpired, StageLayout.OptionValueFlagNoDiffusion, StageLayout.OptionValueFlagHasCaption)
            .ShouldBe((1, 2, 4, 8));
        var parameters = Defaults();

        Flags(ModelOf(parameters)).ShouldBe(0);
        Flags(ModelOf(parameters with { Maturity = 0 })).ShouldBe(StageLayout.OptionValueFlagExpired | StageLayout.OptionValueFlagHasCaption);
        Flags(ModelOf(parameters with { Volatility = 0 })).ShouldBe(StageLayout.OptionValueFlagNoDiffusion | StageLayout.OptionValueFlagHasCaption);
        Flags(ModelOf(parameters with { Maturity = 0, Volatility = 0 })).ShouldBe(
            StageLayout.OptionValueFlagExpired | StageLayout.OptionValueFlagNoDiffusion | StageLayout.OptionValueFlagHasCaption);

        var notComputed = Lab10PriceChartModel.NotComputed(parameters, 0);
        notComputed.NoData.ShouldBeTrue();
        notComputed.HasMarker.ShouldBeFalse();
        Flags(notComputed).ShouldBe(StageLayout.OptionValueFlagNoData);
        ModelOf(parameters).HasMarker.ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10PriceChartModel.NotComputed(parameters, 2));
    }

    [Fact]
    public void Caption_ExpiredOrNoDiffusion_ExpiredWinsWhenBoth()
    {
        var parameters = Defaults();

        ModelOf(parameters).Caption(En.Lab10).ShouldBeNull();
        ModelOf(parameters).HasCaption.ShouldBeFalse();
        ModelOf(parameters with { Maturity = 0 }).Caption(En.Lab10).ShouldBe(En.Lab10.ExpiredCaption);
        ModelOf(parameters with { Volatility = 0 }).Caption(En.Lab10).ShouldBe(En.Lab10.NoDiffusionCaption);
        ModelOf(parameters with { Maturity = 0, Volatility = 0 }).Caption(En.Lab10).ShouldBe(En.Lab10.ExpiredCaption);

        var (geometry, layout) = ModelOf(parameters with { Maturity = 0, Volatility = 0 }).Pack();
        Lab10PriceChartModel.Unpack(geometry, layout).Caption(En.Lab10).ShouldBe(En.Lab10.ExpiredCaption);
    }

    [Fact]
    public void Header_CarriesSpotValueStrikeAndDiscountedStrike()
    {
        var parameters = Defaults() with { Spot = 90, Strike = 110, Maturity = 2, Rate = 0.05 };
        var pricing = Lab10Pricing.For(parameters);
        var model = ModelOf(parameters);

        var (geometry, layout) = model.Pack();

        geometry[StageLayout.OptionValueXMinIndex].ShouldBe(27.5);
        geometry[StageLayout.OptionValueXMaxIndex].ShouldBe(220);
        geometry[StageLayout.OptionValueYMinIndex].ShouldBe(0);
        geometry[StageLayout.OptionValueYMaxIndex].ShouldBe(Lab10ChartModel.AxesFor(parameters).ValueMax);
        geometry[StageLayout.OptionValueSpotIndex].ShouldBe(90);
        geometry[StageLayout.OptionValueValueIndex].ShouldBe(pricing.Price);
        geometry[StageLayout.OptionValueStrikeIndex].ShouldBe(110);
        geometry[StageLayout.OptionValueDiscountedStrikeIndex].ShouldBe(110 * Math.Exp(-0.05 * 2), Tolerance);
        (model.Spot, model.Value, model.Strike).ShouldBe((90, pricing.Price, 110));
        layout[StageLayout.OptionValueCurvePointCountIndex].ShouldBe(241);
        geometry.Length.ShouldBe(8 + (2 * 241));
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV11KindOptionValue()
    {
        var parameters = Defaults();
        var models = new[]
        {
            ModelOf(parameters),
            ModelOf(parameters with { Type = OptionType.Put }),
            ModelOf(parameters with { Maturity = 0, Volatility = 0 }),
            ModelOf(parameters with { Strike = 150 }, Lab10ChartModel.AxesFor(parameters)),
            Lab10PriceChartModel.NotComputed(parameters, 0),
            Lab10PriceChartModel.Reusable().Update(new Lab10Run(parameters, Seed.Default).Snapshot(1), parameters, Lab10ChartModel.AxesFor(parameters)),
        };

        foreach (var model in models)
        {
            var (geometry, layout) = model.Pack();
            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindOptionValue);
            layout[StageLayout.OptionValueTypeIndex].ShouldBe((int)model.Type);

            ShouldBeTheChartOf(Lab10PriceChartModel.Unpack(geometry, layout), model);
            ShouldBeTheChartOf(model.Copy(), model);
            ShouldBeTheChartOf(Lab10ChartModel.Unpack(geometry, layout).Price!, model);
            var (again, againLayout) = Lab10PriceChartModel.Unpack(geometry, layout).Pack();
            again.SequenceEqual(geometry).ShouldBeTrue();
            againLayout.SequenceEqual(layout).ShouldBeTrue();
        }

        var put = Lab10ChartModel.From(new Lab10Run(parameters, Seed.Default).Snapshot(1), parameters with { Type = OptionType.Put }, new Lab10RunComputation());
        put.Tab.ShouldBe(Lab10Tab.Price);
        put.MonteCarlo.ShouldBeNull();
        put.Pack().Layout[StageLayout.OptionValueTypeIndex].ShouldBe(1);

        var (g, l) = models[0].Pack();
        var geometry0 = g.ToArray();
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 10;
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindCapm;
        var layout0 = l.ToArray();
        Should.Throw<ArgumentException>(() => Lab10PriceChartModel.Unpack(geometry0, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab10PriceChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab10ChartModel.Unpack(geometry0, wrongKind));
        Should.Throw<ArgumentException>(() => Lab10PriceChartModel.Unpack(geometry0[..^1], layout0));
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Defaults();
        var axes = Lab10ChartModel.AxesFor(parameters);
        var states = new[] { 1.0, 0.75, 0.5, 0.25, 0.05 }
            .Select(maturity => parameters with { Maturity = maturity })
            .Select(p => (Parameters: p, Snapshot: new Lab10Run(p, Seed.Default).Snapshot(1)))
            .ToArray();
        var model = Lab10ChartModel.Reusable();
        var computation = new Lab10RunComputation();
        var (firstGeometry, firstLayout) = model.Update(states[0].Snapshot, states[0].Parameters, computation, axes).Pack();
        var allocated = Allocations.Minimum(() =>
        {
            var bytes = 0L;
            foreach (var (p, snapshot) in states)
            {
                model.Update(snapshot, p, computation, axes);
                var before = GC.GetAllocatedBytesForCurrentThread();
                model.Pack();
                bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            }

            return bytes;
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(states[0].Snapshot, states[0].Parameters, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        var (expectedGeometry, expectedLayout) = Lab10ChartModel.From(states[0].Snapshot, states[0].Parameters, computation, axes).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
        Should.Throw<InvalidOperationException>(() => Lab10ChartModel.From(states[0].Snapshot, states[0].Parameters, computation)
            .Update(states[0].Snapshot, states[0].Parameters, computation, axes));
    }

    private static void ShouldBeTheChartOf(Lab10PriceChartModel actual, Lab10PriceChartModel expected)
    {
        (actual.Type, actual.Progress, actual.Prefix, actual.TagKind).ShouldBe((expected.Type, expected.Progress, expected.Prefix, expected.TagKind));
        (actual.NoData, actual.IsExpired, actual.HasNoDiffusion, actual.HasCaption, actual.Caption(En.Lab10))
            .ShouldBe((expected.NoData, expected.IsExpired, expected.HasNoDiffusion, expected.HasCaption, expected.Caption(En.Lab10)));
        new[] { actual.XMin, actual.XMax, actual.YMin, actual.YMax, actual.Spot, actual.Value, actual.Strike, actual.DiscountedStrike }
            .ShouldBe([expected.XMin, expected.XMax, expected.YMin, expected.YMax, expected.Spot, expected.Value, expected.Strike, expected.DiscountedStrike]);
        actual.Curve.SequenceEqual(expected.Curve).ShouldBeTrue();
        actual.Payoff.SequenceEqual(expected.Payoff).ShouldBeTrue();
    }
}
