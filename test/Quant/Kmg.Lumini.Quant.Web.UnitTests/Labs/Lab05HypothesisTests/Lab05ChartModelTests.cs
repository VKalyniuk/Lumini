using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB05's chart model (spec Q-020, Stage module, The stage drawing, The power curve, The families
// chart): the bars, counters, curves, critical values, latest test, power curve, families grid,
// share bar, NoData, and layout v7's tests kind.
public class Lab05ChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private static readonly double InverseRootTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    internal static Lab05Parameters ParametersOf(params (string Id, double Value)[] values)
    {
        var parameterValues = Lab05.Definition.Defaults();
        foreach (var (id, value) in values)
        {
            parameterValues = parameterValues.With(id, value);
        }

        return Lab05Parameters.From(parameterValues);
    }

    // A small run by default: n 10, R 200, m 20.
    internal static Lab05Parameters Small(params (string Id, double Value)[] values) =>
        ParametersOf([(Lab05.ObservationsId, 10), (Lab05.ReplicatesId, 200), .. values]);

    internal static RunComputation Filled(Lab05Parameters parameters, int? ready = null, Seed? seed = null)
    {
        var computation = new RunComputation(ready is null
            ? new Lab05Run(parameters, seed ?? Seed.Default)
            : Lab05Run.Unfilled(parameters, seed ?? Seed.Default));
        if (ready is { } r)
        {
            computation.Run.Fill(r, int.MaxValue);
        }

        return computation;
    }

    internal static Lab05ChartModel ModelOf(Lab05Parameters parameters, int progress, Lab05Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters);
        return Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation, axes, compact);
    }

    // A seed whose run at n 1 holds a W beyond [-4, 4], so the histogram has a below or above count.
    private static RunComputation WithTestsBeyondTheBins(Lab05Parameters parameters)
    {
        for (var value = 1u; value < 5_000; value++)
        {
            var computation = Filled(parameters, seed: new Seed(value));
            var histogram = computation.Run.Snapshot(parameters.Replicates).Histogram;
            if (histogram.Below + histogram.Above > 0)
            {
                return computation;
            }
        }

        throw new InvalidOperationException("No seed with a test beyond the bins.");
    }

    [Fact]
    public void ZAxis_FromParametersOnly()
    {
        Lab05ChartModel.AxesFor(Small()).ShouldBe(new Lab05Axes(-4, 4, -2, 2));
        Lab05ChartModel.AxesFor(Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5))).ShouldBe(new Lab05Axes(-4, 6, -2, 2));
        Lab05ChartModel.AxesFor(Small((Lab05.ObservationsId, 16), (Lab05.MuId, -0.5))).ShouldBe(new Lab05Axes(-6, 4, -2, 2));

        var parameters = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5));
        var computation = Filled(parameters);
        foreach (var progress in new[] { 0, 1, 37, 200 })
        {
            var model = Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation);
            (model.ZMin, model.ZMax).ShouldBe((-4.0, 6.0));
        }

        foreach (var other in new[] { parameters with { Alpha = 0.01 }, parameters with { FamilySize = 3 }, parameters with { Replicates = 50 } })
        {
            var axes = Lab05ChartModel.AxesFor(other);
            (axes.ZMin, axes.ZMax).ShouldBe((-4.0, 6.0));
        }
    }

    [Fact]
    public void ZAxis_ClampsDeltaAtEight()
    {
        // Delta = sqrt(10) * 5 = 15.8 and -15.8: the axis stops at 8 + 4.
        var right = Lab05ChartModel.AxesFor(Small((Lab05.MuId, 5)));
        var left = Lab05ChartModel.AxesFor(Small((Lab05.MuId, -5)));
        var edge = Lab05ChartModel.AxesFor(ParametersOf((Lab05.ObservationsId, 64), (Lab05.MuId, 1)));

        (right.ZMin, right.ZMax).ShouldBe((-4.0, 12.0));
        (left.ZMin, left.ZMax).ShouldBe((-12.0, 4.0));
        (edge.ZMin, edge.ZMax).ShouldBe((-4.0, 12.0));
        Lab05ChartModel.NotComputed(Small((Lab05.MuId, 5)), 0).Delta.ShouldBeGreaterThan(15);
    }

    [Fact]
    public void XTicks_AreRoundTicksOverTheZAxis()
    {
        var model = ModelOf(Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5)), 100);

        var (geometry, layout) = model.Pack();

        model.XTicks().ShouldBe(ChartTicks.For(-4, 6, target: 8));
        layout[StageLayout.TestsTickCountIndex].ShouldBe(model.XTicks().Count);
        geometry.Slice(layout[StageLayout.TestsTickOffsetIndex], model.XTicks().Count).ToArray().ShouldBe(model.XTicks());
        Lab05ChartModel.NotComputed(Small((Lab05.MuId, 5)), 0).XTicks().ShouldBe(ChartTicks.For(-4, 12, target: 8));
    }

    [Fact]
    public void Bars_AreWEdgesShiftedByDelta()
    {
        var parameters = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5));
        var snapshot = Filled(parameters).Run.Snapshot(200);

        var model = ModelOf(parameters, 200);

        model.Delta.ShouldBe(snapshot.Theory.Delta);
        model.Bars.Count.ShouldBe(40);
        for (var i = 0; i < 40; i++)
        {
            model.Bars[i].X0.ShouldBe(snapshot.Theory.Delta + snapshot.Histogram.Edge(i));
            model.Bars[i].X1.ShouldBe(snapshot.Theory.Delta + snapshot.Histogram.Edge(i + 1));
        }

        model.Bars[0].X0.ShouldBe(-2);
        model.Bars[^1].X1.ShouldBe(6);
    }

    [Fact]
    public void Bars_CountsUnchangedByModelChange()
    {
        var parameters = Small();
        var computation = Filled(parameters);
        var before = Lab05ChartModel.From(computation.Run.Snapshot(200), parameters, computation);

        var moved = parameters with { Mu = 0.3, Mu0 = -0.1, Sigma = 2 };
        computation.Run.Retarget(moved, Seed.Default);
        var after = Lab05ChartModel.From(computation.Run.Snapshot(200), moved, computation);

        after.Delta.ShouldNotBe(before.Delta);
        for (var i = 0; i < 40; i++)
        {
            after.Bars[i].Height.ShouldBe(before.Bars[i].Height);
            after.Bars[i].X0.ShouldBe(before.Bars[i].X0 - before.Delta + after.Delta, 1e-12);
        }
    }

    [Fact]
    public void Bars_DensityIncludesBelowAndAboveInTotal()
    {
        var parameters = ParametersOf((Lab05.ObservationsId, 1), (Lab05.ReplicatesId, 300));
        var computation = WithTestsBeyondTheBins(parameters);
        var snapshot = computation.Run.Snapshot(300);
        var histogram = snapshot.Histogram;

        var model = Lab05ChartModel.From(snapshot, parameters, computation);

        histogram.Total.ShouldBe(300);
        (histogram.Below + histogram.Above).ShouldBeGreaterThan(0);
        var area = 0.0;
        for (var i = 0; i < 40; i++)
        {
            var width = histogram.Edge(i + 1) - histogram.Edge(i);
            model.Bars[i].Height.ShouldBe(histogram.Counts[i] / (300.0 * width));
            area += model.Bars[i].Height * width;
        }

        area.ShouldBe((300.0 - histogram.Below - histogram.Above) / 300.0, 1e-12);
    }

    [Fact]
    public void Counters_CountWBelowAboveAndBinsWhollyOutsideTheAxis()
    {
        // n 1, mu 2: Delta 2, the bars on [-2, 6]; held on the drag-start axis [-4, 4], the bins
        // whose Z lower edge is at or above 4 (W >= 2) are counted above, the one across 4 is not.
        var parameters = ParametersOf((Lab05.ObservationsId, 1), (Lab05.ReplicatesId, 300), (Lab05.MuId, 2));
        var computation = WithTestsBeyondTheBins(parameters);
        var snapshot = computation.Run.Snapshot(300);
        var histogram = snapshot.Histogram;
        var held = new Lab05Axes(-4, 4, -2, 2);

        var model = Lab05ChartModel.From(snapshot, parameters, computation, held);

        long wholly = 0;
        for (var i = 0; i < 40; i++)
        {
            if (2 + histogram.Edge(i) >= 4)
            {
                wholly += histogram.Counts[i];
            }
        }

        wholly.ShouldBeGreaterThan(0);
        model.Below.ShouldBe((int)histogram.Below);
        model.Above.ShouldBe((int)(histogram.Above + wholly));
        model.Beyond.ShouldBe(model.Below + model.Above);
        model.HasCounters.ShouldBeTrue();
        model.BeyondCaption(En.Lab05).ShouldBe(En.Lab05.Beyond(model.Beyond));
        var (_, layout) = model.Pack();
        layout[StageLayout.TestsBelowIndex].ShouldBe(model.Below);
        layout[StageLayout.TestsAboveIndex].ShouldBe(model.Above);

        var inside = Lab05ChartModel.From(snapshot, parameters, computation);
        inside.Above.ShouldBe((int)histogram.Above);
        Lab05ChartModel.From(computation.Run.Snapshot(0), parameters, computation).BeyondCaption(En.Lab05).ShouldBeNull();
    }

    [Fact]
    public void YMax_IsFittedMaxOverTallestBarOrPdfPeak()
    {
        var few = ModelOf(Small((Lab05.ReplicatesId, 5)), 5);
        var many = ModelOf(Small(), 200);

        // Spec Q-045, A3: the headroom top rounded by FittedMax.
        few.YMax.ShouldBe(ChartTicks.FittedMax(Math.Max(few.Bars.Max(bar => bar.Height), InverseRootTwoPi)));
        few.YMax.ShouldBeGreaterThan(1.1 * InverseRootTwoPi);
        many.YMax.ShouldBe(ChartTicks.FittedMax(Math.Max(many.Bars.Max(bar => bar.Height), InverseRootTwoPi)));
        Lab05ChartModel.NotComputed(Small(), 50).YMax.ShouldBe(ChartTicks.FittedMax(InverseRootTwoPi));

        // A mu drag moves the bars, never the y scale.
        var parameters = Small();
        var computation = Filled(parameters);
        var before = Lab05ChartModel.From(computation.Run.Snapshot(200), parameters, computation);
        var moved = parameters with { Mu = 0.4 };
        computation.Run.Retarget(moved, Seed.Default);
        Lab05ChartModel.From(computation.Run.Snapshot(200), moved, computation).YMax.ShouldBe(before.YMax);
    }

    [Fact]
    public void Bars_AtPrefixZero_AreZeroHeight()
    {
        var parameters = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5));
        var snapshot = Filled(parameters).Run.Snapshot(0);

        var model = ModelOf(parameters, 0);

        model.Bars.Count.ShouldBe(40);
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        for (var i = 0; i < 40; i++)
        {
            model.Bars[i].X0.ShouldBe(2 + snapshot.Histogram.Edge(i));
            model.Bars[i].X1.ShouldBe(2 + snapshot.Histogram.Edge(i + 1));
        }

        model.YMax.ShouldBe(ChartTicks.FittedMax(InverseRootTwoPi));
        (model.Below, model.Above).ShouldBe((0, 0));
    }

    [Fact]
    public void Pdfs_H0AtZeroTrueAtDelta()
    {
        var model = ModelOf(Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5)), 20);

        model.NullCurve.Count.ShouldBe(401);
        model.TrueCurve.Count.ShouldBe(401);
        model.NullCurve[0].X.ShouldBe(-4);
        model.NullCurve[^1].X.ShouldBe(6);
        for (var j = 0; j < 401; j++)
        {
            var z = model.NullCurve[j].X;
            model.TrueCurve[j].X.ShouldBe(z);
            model.NullCurve[j].Y.ShouldBe(InverseRootTwoPi * Math.Exp(-0.5 * z * z), 1e-15);
            model.TrueCurve[j].Y.ShouldBe(InverseRootTwoPi * Math.Exp(-0.5 * (z - 2) * (z - 2)), 1e-15);
        }

        model.NullCurve.MaxBy(point => point.Y).X.ShouldBe(0, 1e-9);
        model.TrueCurve.MaxBy(point => point.Y).X.ShouldBe(2, 1e-9);
    }

    [Fact]
    public void Curves_NullTrue_DrawsH0OnlyFlagged()
    {
        var nullTrue = ModelOf(Small(), 50);
        var nullFalse = ModelOf(Small((Lab05.MuId, 0.2)), 50);

        nullTrue.IsNullTrue.ShouldBeTrue();
        nullTrue.HasTrueCurve.ShouldBeFalse();
        nullTrue.NullLabel(En.Lab05).ShouldBe(En.Lab05.NullTrueLabel);
        (nullTrue.Pack().Layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagNullTrue).ShouldBe(StageLayout.TestsFlagNullTrue);
        nullFalse.IsNullTrue.ShouldBeFalse();
        nullFalse.HasTrueCurve.ShouldBeTrue();
        nullFalse.NullLabel(En.Lab05).ShouldBe(Lab05Text.NullLabel);
        (nullFalse.Pack().Layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagNullTrue).ShouldBe(0);
    }

    [Fact]
    public void CurveLabels_SpreadApart()
    {
        // Delta = 0.1: the two peaks are about 10 view units apart, closer than the labels.
        var model = ModelOf(Small((Lab05.ObservationsId, 1), (Lab05.MuId, 0.1)), 20);

        var labels = model.CurveLabelViewX(60);

        labels.Count.ShouldBe(2);
        (labels[1] - labels[0]).ShouldBeGreaterThanOrEqualTo(60 - 1e-9);
        labels.ShouldBe(ChartTicks.Spread([model.ViewX(0), model.ViewX(model.TrueLabelX)], 800, 60));
        (model.ViewX(model.TrueLabelX) - model.ViewX(0)).ShouldBeLessThan(60);
        ModelOf(Small(), 20).CurveLabelViewX(60).ShouldBe([400]);
    }

    [Fact]
    public void TrueMuLabel_DeltaBeyondAxis_ClampedToNearerEdgeWithChevron()
    {
        // A held n drag from 25 to 200 at mu 0.8 keeps the axis [-4, 8] while Delta reaches 11.3.
        var held = Lab05ChartModel.AxesFor(ParametersOf((Lab05.MuId, 0.8)));
        var drag = Lab05ChartModel.NotComputed(ParametersOf((Lab05.MuId, 0.8), (Lab05.ObservationsId, 200)), 0, axes: held);
        var right = ModelOf(Small((Lab05.MuId, 5)), 20);
        var left = ModelOf(Small((Lab05.MuId, -5)), 20);
        var inside = ModelOf(Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5)), 20);

        (held.ZMin, held.ZMax).ShouldBe((-4.0, 8.0));
        (drag.TrueLabelX, drag.TrueLabelBeyond).ShouldBe((8.0, 1));
        drag.HasTrueCurve.ShouldBeTrue();
        (right.TrueLabelX, right.TrueLabelBeyond).ShouldBe((12.0, 1));
        (left.TrueLabelX, left.TrueLabelBeyond).ShouldBe((-12.0, -1));
        (inside.TrueLabelX, inside.TrueLabelBeyond).ShouldBe((2.0, 0));
    }

    // Spec Q-045, L5a(a): Delta past the clamp but inside the axis - the true curve and its bars
    // are cut at the edge, the label as today.
    [Fact]
    public void TrueLabel_DeltaTen_CurveCutLabelAsToday()
    {
        // n 25, mu 2: Delta 10 on the axis [-4, 12].
        var model = ModelOf(ParametersOf((Lab05.MuId, 2), (Lab05.ReplicatesId, 200)), 200);

        model.Delta.ShouldBe(10, 1e-12);
        (model.ZMin, model.ZMax).ShouldBe((-4.0, 12.0));
        model.TrueLabelBeyond.ShouldBe(0);
        model.TrueLabelX.ShouldBe(model.Delta);
        model.TrueLabel(En.Lab05).ShouldBe(En.Lab05.TrueMuLabel);
        model.TrueCurve[^1].X.ShouldBe(model.ZMax);
        model.Bars[^1].X1.ShouldBeGreaterThan(model.ZMax);
    }

    // Spec Q-045, L5a(b): Delta beyond the axis - the label at the edge with its chevron, reading
    // "true: Δ = {Δ}".
    [Fact]
    public void TrueLabel_DeltaThirteen_EdgeLabelWithChevron()
    {
        // n 25, mu 2.6: Delta 13, right of the axis [-4, 12].
        var model = ModelOf(ParametersOf((Lab05.MuId, 2.6), (Lab05.ReplicatesId, 200)), 200);

        model.Delta.ShouldBe(13, 1e-12);
        model.TrueLabelBeyond.ShouldBe(1);
        model.TrueLabelX.ShouldBe(model.ZMax);
        model.TrueLabel(En.Lab05).ShouldBe(En.Lab05.TrueBeyondLabel(model.Delta));
        model.TrueLabel(En.Lab05).ShouldBe("true: Δ = 13.00");
    }

    // Spec Q-045, A1: the Z axis labels both its ends.
    [Fact]
    public void XLabelTicks_SmallEffect_HasBothEnds()
    {
        // n 10, mu 0.2: Delta 0.632, the axis [-4, 4.632] ends off the round ticks.
        var model = ModelOf(Small((Lab05.MuId, 0.2)), 200);
        var labels = model.XLabelTicks();

        model.XTicks()[^1].ShouldBeLessThan(model.ZMax);
        labels[0].ShouldBe(model.ZMin);
        labels[^1].ShouldBe(model.ZMax);
        labels.ShouldBe(ChartTicks.WithEnds(model.XTicks(), model.ZMin, model.ZMax));
    }

    // Spec Q-045, A1: the power x labels both its ends.
    [Fact]
    public void PowerXLabelTicks_SmallSigma_HasBothEnds()
    {
        // sigma 0.13: the power axis [-0.26, 0.26] ends off the round ticks.
        var model = ModelOf(Small((Lab05.SigmaId, 0.13)), 200);
        var labels = model.PowerXLabelTicks();

        model.PowerXTicks()[0].ShouldBeGreaterThan(model.MuMin);
        labels[0].ShouldBe(model.MuMin);
        labels[^1].ShouldBe(model.MuMax);
        model.PowerYTicks().ShouldBe([0, 0.2, 0.4, 0.6, 0.8, 1]);
    }

    // Spec Q-045, A2: the y axis labels its 0 and its top, its grid stays above 0.
    [Fact]
    public void YLabelTicks_Default_LabelsZero()
    {
        var model = ModelOf(Small(), 200);
        var labels = model.YLabelTicks();

        labels[0].ShouldBe(0);
        labels[^1].ShouldBe(model.YMax);
        model.YTicks().ShouldAllBe(tick => tick > 0);
    }

    [Fact]
    public void CriticalValues_ArePlusMinusTheoryCriticalValue()
    {
        var parameters = Small((Lab05.AlphaId, 0.01));
        var model = ModelOf(parameters, 100);
        var c = Lab05Theory.For(parameters).CriticalValue;

        model.CriticalValue.ShouldBe(c);
        c.ShouldBe(2.5758, 1e-4);
        model.CriticalValues.ShouldBe((-c, c));
        model.LowerRegion.ShouldBe((-4.0, -c));
        model.UpperRegion.ShouldBe((c, 4.0));
        model.Pack().Geometry[StageLayout.TestsCriticalValueIndex].ShouldBe(c);

        // c beyond the held axis: that region is empty.
        var shifted = ModelOf(Small((Lab05.AlphaId, 0.01), (Lab05.MuId, 5)), 10);
        shifted.LowerRegion.ShouldBe((-4.0, -c));
        Lab05ChartModel.NotComputed(parameters, 0, axes: new Lab05Axes(3, 6, -2, 2)).LowerRegion.ShouldBe((3.0, 3.0));
    }

    [Fact]
    public void Latest_IsTestAtPrefixMinusOne()
    {
        var parameters = Small((Lab05.MuId, 0.3));
        var computation = Filled(parameters);
        var partial = Filled(parameters, ready: 120);

        var complete = Lab05ChartModel.From(computation.Run.Snapshot(150), parameters, computation);
        var provisional = Lab05ChartModel.From(partial.Run.Provisional(200), parameters, partial);

        complete.HasLatest.ShouldBeTrue();
        complete.LatestZ.ShouldBe(computation.Run.Test(149).Z);
        complete.Pack().Geometry[StageLayout.TestsLatestZIndex].ShouldBe(computation.Run.Test(149).Z);
        provisional.Prefix.ShouldBe(120);
        provisional.LatestZ.ShouldBe(partial.Run.Test(119).Z);
        partial.TestReads.ShouldBe(1);
    }

    [Fact]
    public void Latest_RejectedFromTestRejected()
    {
        var parameters = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5));
        var computation = Filled(parameters);
        var seen = new HashSet<bool>();
        for (var progress = 1; progress <= 40; progress++)
        {
            var rejected = computation.Run.Test(progress - 1).Rejected;
            var model = Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation);
            model.LatestRejected.ShouldBe(rejected);
            (model.Pack().Layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagLatestRejected)
                .ShouldBe(rejected ? StageLayout.TestsFlagLatestRejected : 0);
            seen.Add(rejected);
        }

        seen.Count.ShouldBe(2);

        // R3: the flag alone decides, never the p-value against alpha.
        computation.FlipRejected = true;
        var flipped = Lab05ChartModel.From(computation.Run.Snapshot(10), parameters, computation);
        flipped.LatestRejected.ShouldBe(!computation.Run.Test(9).Rejected);
    }

    [Fact]
    public void Latest_AtPrefixZero_IsAbsent()
    {
        var parameters = Small((Lab05.MuId, 0.3));
        var computation = Filled(parameters);

        var model = Lab05ChartModel.From(computation.Run.Snapshot(0), parameters, computation);

        model.HasLatest.ShouldBeFalse();
        model.LatestZ.ShouldBe(0);
        model.LatestRejected.ShouldBeFalse();
        computation.TestReads.ShouldBe(0);
        var (geometry, layout) = model.Pack();
        geometry[StageLayout.TestsLatestZIndex].ShouldBe(0);
        (layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagLatestRejected).ShouldBe(0);
    }

    [Fact]
    public void Power_IsPowerAtOverTheRange()
    {
        var parameters = Small((Lab05.MuId, 0.3), (Lab05.Mu0Id, 0.1), (Lab05.SigmaId, 0.8));
        var theory = Lab05Theory.For(parameters);

        var model = ModelOf(parameters, 50);

        model.PowerCurve.Count.ShouldBe(401);
        model.PowerCurve[0].X.ShouldBe(model.MuMin);
        model.PowerCurve[^1].X.ShouldBe(model.MuMax);
        foreach (var point in model.PowerCurve)
        {
            point.Y.ShouldBe(theory.PowerAt(point.X));
        }

        (model.PowerYMin, model.PowerYMax).ShouldBe((0.0, 1.0));
        model.PowerCurve.MinBy(point => point.Y).X.ShouldBe(0.1, 0.01);
    }

    [Fact]
    public void PowerRange_IsMu0PlusMinusTwoSigma()
    {
        var model = ModelOf(Small((Lab05.Mu0Id, 1), (Lab05.SigmaId, 0.5), (Lab05.MuId, 1.2)), 20);

        (model.MuMin, model.MuMax).ShouldBe((0.0, 2.0));
        var axes = Lab05ChartModel.AxesFor(Small((Lab05.Mu0Id, -1), (Lab05.SigmaId, 2)));
        (axes.MuMin, axes.MuMax).ShouldBe((-5.0, 3.0));
    }

    [Fact]
    public void PowerRange_IndependentOfMuNAndAlpha()
    {
        var reference = Lab05ChartModel.AxesFor(Small((Lab05.Mu0Id, 0.5), (Lab05.SigmaId, 1.5)));

        foreach (var parameters in new[]
        {
            Small((Lab05.Mu0Id, 0.5), (Lab05.SigmaId, 1.5), (Lab05.MuId, 3)),
            Small((Lab05.Mu0Id, 0.5), (Lab05.SigmaId, 1.5), (Lab05.ObservationsId, 1)),
            Small((Lab05.Mu0Id, 0.5), (Lab05.SigmaId, 1.5), (Lab05.AlphaId, 0.3)),
        })
        {
            var axes = Lab05ChartModel.AxesFor(parameters);
            (axes.MuMin, axes.MuMax).ShouldBe((reference.MuMin, reference.MuMax));
        }
    }

    [Fact]
    public void Power_ObservationsOrAlphaChange_RecomputesTheCachedCurve()
    {
        var first = Small((Lab05.MuId, 0.3));
        var axes = Lab05ChartModel.AxesFor(first);
        var model = Lab05ChartModel.Reusable();
        var firstComputation = Filled(first);
        model.Update(firstComputation.Run.Snapshot(50), first, firstComputation, axes);
        var firstCurve = model.PowerCurve.ToArray();

        foreach (var next in new[] { first with { Observations = 20 }, first with { Alpha = 0.01 } })
        {
            var computation = Filled(next);
            model.Update(computation.Run.Snapshot(50), next, computation, axes);

            model.PowerCurve.ShouldNotBe(firstCurve);
            model.PowerCurve.ShouldBe(Lab05ChartModel.From(computation.Run.Snapshot(50), next, computation, axes).PowerCurve);
            (model.MuMin, model.MuMax).ShouldBe((axes.MuMin, axes.MuMax));
        }
    }

    [Fact]
    public void PowerRing_IsTheoryPower()
    {
        var parameters = Small((Lab05.MuId, 0.4));
        var theory = Lab05Theory.For(parameters);

        var model = ModelOf(parameters, 20);

        model.Power.ShouldBe(theory.Power);
        model.PowerMarkerX.ShouldBe(0.4);
        model.PowerMarkerBeyond.ShouldBe(0);
        model.Pack().Geometry[StageLayout.TestsPowerIndex].ShouldBe(theory.Power);
        Lab05ChartModel.NotComputed(parameters, 0).Power.ShouldBe(theory.Power);
    }

    [Fact]
    public void EmpiricalDot_OnlyFromOneReplicate()
    {
        var parameters = Small((Lab05.MuId, 0.4));
        var computation = Filled(parameters);

        var none = Lab05ChartModel.From(computation.Run.Snapshot(0), parameters, computation);
        var one = Lab05ChartModel.From(computation.Run.Snapshot(1), parameters, computation);
        var many = Lab05ChartModel.From(computation.Run.Snapshot(150), parameters, computation);

        none.HasEmpiricalDot.ShouldBeFalse();
        none.RejectionRate.ShouldBe(0);
        one.HasEmpiricalDot.ShouldBeTrue();
        one.RejectionRate.ShouldBe(computation.Run.Snapshot(1).RejectionRate.Value);
        many.RejectionRate.ShouldBe(computation.Run.Snapshot(150).RejectionRate.Value);
        many.Pack().Geometry[StageLayout.TestsRejectionRateIndex].ShouldBe(many.RejectionRate);
    }

    [Fact]
    public void PowerMarkers_MuOutsideAxis_ClampToNearerEdgeWithChevron()
    {
        // mu0 0, sigma 0.5: the power axis is [-1, 1].
        var right = ModelOf(Small((Lab05.SigmaId, 0.5), (Lab05.MuId, 2)), 10);
        var left = Lab05ChartModel.NotComputed(Small((Lab05.SigmaId, 0.5), (Lab05.MuId, -2)), 0);
        var inside = ModelOf(Small((Lab05.SigmaId, 0.5), (Lab05.MuId, 0.5)), 10);

        (right.PowerMarkerX, right.PowerMarkerBeyond).ShouldBe((1.0, 1));
        (left.PowerMarkerX, left.PowerMarkerBeyond).ShouldBe((-1.0, -1));
        (inside.PowerMarkerX, inside.PowerMarkerBeyond).ShouldBe((0.5, 0));
        right.Mu.ShouldBe(2);
    }

    [Fact]
    public void Tiles_AreLastHundredCompleteFamiliesOldestFirst()
    {
        var parameters = Small((Lab05.ReplicatesId, 250), (Lab05.FamilySizeId, 1), (Lab05.AlphaId, 0.3));
        var computation = Filled(parameters);

        var model = Lab05ChartModel.From(computation.Run.Snapshot(250), parameters, computation);
        var fewer = Lab05ChartModel.From(computation.Run.Snapshot(60), parameters, computation);

        model.CompleteBlocks.ShouldBe(250);
        model.Tiles.Count.ShouldBe(100);
        model.Tiles.ShouldBe(Enumerable.Range(150, 100).Select(computation.Run.FamilyHasRejection));
        fewer.Tiles.ShouldBe(Enumerable.Range(0, 60).Select(computation.Run.FamilyHasRejection));
    }

    [Fact]
    public void Tiles_FlagIsFamilyHasRejection()
    {
        var parameters = Small((Lab05.FamilySizeId, 2), (Lab05.AlphaId, 0.2));
        var computation = Filled(parameters);

        var model = Lab05ChartModel.From(computation.Run.Snapshot(200), parameters, computation);
        var (geometry, layout) = model.Pack();

        model.Tiles.Count.ShouldBe(100);
        model.Tiles.Distinct().Count().ShouldBe(2);
        var at = layout[StageLayout.TestsTilesOffsetIndex];
        layout[StageLayout.TestsTileCountIndex].ShouldBe(100);
        for (var b = 0; b < 100; b++)
        {
            var expected = computation.Run.FamilyHasRejection(b);
            var tests = Enumerable.Range(2 * b, 2).Any(r => computation.Run.Test(r).Rejected);
            model.Tiles[b].ShouldBe(expected);
            expected.ShouldBe(tests);
            geometry[at + b].ShouldBe(expected ? 1 : 0);
        }
    }

    [Fact]
    public void Tiles_TrailingIncompleteFamily_IsMarkedAndUnfilled()
    {
        var parameters = Small();
        var computation = Filled(parameters);

        var trailing = Lab05ChartModel.From(computation.Run.Snapshot(50), parameters, computation);
        var whole = Lab05ChartModel.From(computation.Run.Snapshot(40), parameters, computation);

        trailing.CompleteBlocks.ShouldBe(2);
        trailing.HasTrailingFamily.ShouldBeTrue();
        trailing.Tiles.Count.ShouldBe(2);
        trailing.Pack().Layout[StageLayout.TestsTileCountIndex].ShouldBe(2);
        computation.FamilyReads.ShouldBe(2 + 2);
        whole.HasTrailingFamily.ShouldBeFalse();
        whole.Tiles.Count.ShouldBe(2);
    }

    [Fact]
    public void Tiles_NeverMoreThanHundredSlots()
    {
        // m 2: k 99 with one in progress, k 100 with none and with one.
        var pairs = Small((Lab05.ObservationsId, 1), (Lab05.ReplicatesId, 300), (Lab05.FamilySizeId, 2));
        var pairsRun = Filled(pairs);

        // m 2, n 1, R 600 (cheap at n 1): k 250 with none and with one in progress.
        var many = Small((Lab05.ObservationsId, 1), (Lab05.ReplicatesId, 600), (Lab05.FamilySizeId, 2));
        var manyRun = Filled(many);

        foreach (var (computation, parameters, progress, k, shown, trailing) in new[]
        {
            (pairsRun, pairs, 199, 99, 99, true),
            (pairsRun, pairs, 200, 100, 100, false),
            (pairsRun, pairs, 201, 100, 99, true),
            (manyRun, many, 500, 250, 100, false),
            (manyRun, many, 501, 250, 99, true),
        })
        {
            var model = Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation);

            model.CompleteBlocks.ShouldBe(k);
            model.Tiles.Count.ShouldBe(shown);
            model.HasTrailingFamily.ShouldBe(trailing);
            (model.Tiles.Count + (model.HasTrailingFamily ? 1 : 0)).ShouldBeLessThanOrEqualTo(100);
            model.Tiles.ShouldBe(Enumerable.Range(k - shown, shown).Select(computation.Run.FamilyHasRejection));
        }
    }

    [Fact]
    public void FamilyNote_AllShown_SaysKFamilies()
    {
        var model = ModelOf(Small((Lab05.FamilySizeId, 2)), 100);

        model.FamilyNote(En.Lab05).ShouldBe(En.Lab05.AllFamilies(50));
        model.FamilyNote(En.Lab05).ShouldBe("50 families");
        ModelOf(Small((Lab05.FamilySizeId, 2)), 101).FamilyNote(En.Lab05).ShouldBe("50 families");
    }

    [Fact]
    public void FamilyNote_AboveHundred_SaysLastHundredOfK()
    {
        var model = ModelOf(Small((Lab05.ReplicatesId, 250), (Lab05.FamilySizeId, 1)), 250);

        model.FamilyNote(En.Lab05).ShouldBe(En.Lab05.LastFamilies(100, 250));
        model.FamilyNote(En.Lab05).ShouldBe("Last 100 of 250 families");
    }

    [Fact]
    public void FamilyNote_AboveHundredWithOneInProgress_SaysLastNinetyNineOfK()
    {
        var parameters = Small((Lab05.ObservationsId, 1), (Lab05.ReplicatesId, 600), (Lab05.FamilySizeId, 2));
        var computation = Filled(parameters);

        var model = Lab05ChartModel.From(computation.Run.Snapshot(501), parameters, computation);
        var atHundred = Lab05ChartModel.From(computation.Run.Snapshot(201), parameters, computation);

        model.FamilyNote(En.Lab05).ShouldBe("Last 99 of 250 families");
        atHundred.FamilyNote(En.Lab05).ShouldBe("Last 99 of 100 families");
    }

    [Fact]
    public void FamilyNote_NoneCompleteYet_NamesReplicateM()
    {
        var parameters = Small();
        var computation = Filled(parameters);

        foreach (var progress in new[] { 0, 10, 19 })
        {
            Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation)
                .FamilyNote(En.Lab05).ShouldBe(En.Lab05.NoFamilyYet(20));
        }

        Lab05ChartModel.From(computation.Run.Snapshot(19), parameters, computation).HasTrailingFamily.ShouldBeTrue();
    }

    [Fact]
    public void FamilyNote_RepsBelowFamilySize_NamesRAndM()
    {
        var parameters = Small((Lab05.ReplicatesId, 10));
        var computation = Filled(parameters);

        foreach (var progress in new[] { 5, 10 })
        {
            var model = Lab05ChartModel.From(computation.Run.Snapshot(progress), parameters, computation);
            model.FamilyNote(En.Lab05).ShouldBe(En.Lab05.NoFamilyPossible(10, 20));
            model.HasTrailingFamily.ShouldBeTrue();
            model.Tiles.ShouldBeEmpty();
        }
    }

    [Fact]
    public void FamilyNote_RepsBelowFamilySizeAtZero_NamesRAndM()
    {
        var model = ModelOf(Small((Lab05.ReplicatesId, 10)), 0);

        model.FamilyNote(En.Lab05).ShouldBe(En.Lab05.NoFamilyPossible(10, 20));
        model.FamilyNote(En.Lab05).ShouldBe("No complete family: R = 10 replicates are fewer than the family size m = 20.");
        model.HasTrailingFamily.ShouldBeFalse();
    }

    [Fact]
    public void ShareBar_FillIsSnapshotFamilyRateTicksAreExpectedFamilyRateAndP()
    {
        foreach (var parameters in new[] { Small((Lab05.FamilySizeId, 5)), Small((Lab05.FamilySizeId, 5), (Lab05.MuId, 0.3)) })
        {
            var computation = Filled(parameters);
            var snapshot = computation.Run.Snapshot(200);

            var model = Lab05ChartModel.From(snapshot, parameters, computation);
            var geometry = model.Pack().Geometry;

            model.HasFamilyFill.ShouldBeTrue();
            model.FamilyRate.ShouldBe(snapshot.FamilyRate.Value);
            model.ExpectedFamilyRate.ShouldBe(snapshot.Theory.ExpectedFamilyRate);
            model.ExpectedRejectionRate.ShouldBe(snapshot.Theory.ExpectedRejectionRate);
            model.Alpha.ShouldBe(0.05);
            model.RateTickLabel(En.Lab05).ShouldBe(parameters.Mu == parameters.Mu0 ? Lab05Text.AlphaLabel : En.Lab05.PowerLabel);
            geometry[StageLayout.TestsFamilyRateIndex].ShouldBe(model.FamilyRate);
            geometry[StageLayout.TestsExpectedFamilyRateIndex].ShouldBe(model.ExpectedFamilyRate);
            geometry[StageLayout.TestsExpectedRejectionRateIndex].ShouldBe(model.ExpectedRejectionRate);
            geometry[StageLayout.TestsAlphaIndex].ShouldBe(0.05);
        }
    }

    [Fact]
    public void ShareBar_NoCompleteFamily_HasNoFill()
    {
        var parameters = Small();
        var model = ModelOf(parameters, 19);

        model.CompleteBlocks.ShouldBe(0);
        model.HasFamilyFill.ShouldBeFalse();
        model.FamilyRate.ShouldBe(0);
        model.ExpectedFamilyRate.ShouldBe(Lab05Theory.For(parameters).ExpectedFamilyRate);
        model.Pack().Geometry[StageLayout.TestsFamilyRateIndex].ShouldBe(0);
    }

    [Fact]
    public void Update_WithHeldAxes_PacksThem()
    {
        var parameters = Small((Lab05.MuId, 0.6));
        var computation = Filled(parameters);
        var held = new Lab05Axes(-5, 5, -3, 3);

        var model = Lab05ChartModel.Reusable().Update(computation.Run.Snapshot(100), parameters, computation, held);
        var geometry = model.Pack().Geometry;

        model.Axes.ShouldBe(held);
        geometry[StageLayout.TestsZMinIndex].ShouldBe(-5);
        geometry[StageLayout.TestsZMaxIndex].ShouldBe(5);
        geometry[StageLayout.TestsPowerXMinIndex].ShouldBe(-3);
        geometry[StageLayout.TestsPowerXMaxIndex].ShouldBe(3);
        model.NullCurve[0].X.ShouldBe(-5);
        model.PowerCurve[^1].X.ShouldBe(3);
        model.Axes.ShouldNotBe(Lab05ChartModel.AxesFor(parameters));
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Reusable()
            .Update(computation.Run.Snapshot(100), parameters, computation, new Lab05Axes(1, 1, -3, 3)));
    }

    [Fact]
    public void AboveLevel_Prerender_HasAxesTheoryCaptionAndNoData()
    {
        var parameters = ParametersOf((Lab05.ObservationsId, 200), (Lab05.ReplicatesId, 5_000), (Lab05.MuId, 0.3));
        var theory = Lab05Theory.For(parameters);

        var model = Lab05ChartModel.NotComputed(parameters, 5_000);

        model.HasCaption.ShouldBeTrue();
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.NoData.ShouldBeTrue();
        model.Progress.ShouldBe(5_000);
        model.Prefix.ShouldBe(5_000);
        model.TagKind.ShouldBe(StageTagKind.None);
        model.Axes.ShouldBe(Lab05ChartModel.AxesFor(parameters));
        model.CriticalValue.ShouldBe(theory.CriticalValue);
        model.Delta.ShouldBe(theory.Delta);
        model.Power.ShouldBe(theory.Power);
        model.ExpectedFamilyRate.ShouldBe(theory.ExpectedFamilyRate);
        model.Bars.Count.ShouldBe(40);
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        model.Bars[0].X0.ShouldBe(theory.Delta - 4);
        model.NullCurve.Count.ShouldBe(401);
        model.HasTrueCurve.ShouldBeTrue();
        model.PowerCurve.Count.ShouldBe(401);
        model.Tiles.ShouldBeEmpty();
        model.CompleteBlocks.ShouldBe(0);
        var (_, layout) = model.Pack();
        layout[StageLayout.TestsHasCaptionIndex].ShouldBe(1);
        (layout[StageLayout.TestsFlagsIndex] & StageLayout.TestsFlagNoData).ShouldBe(StageLayout.TestsFlagNoData);

        var live = Lab05ChartModel.NotComputed(parameters, 5_000, caption: false);
        live.Caption(En.Lab).ShouldBeNull();
        live.NoData.ShouldBeTrue();
    }

    [Fact]
    public void NotComputed_AtProgressAboveZero_HasNoLatestDotTrailingTileOrFamilyCaption()
    {
        // |Delta| > 8, so the counters and the beyond caption would show with data.
        var parameters = Small((Lab05.MuId, 5));

        var model = Lab05ChartModel.NotComputed(parameters, 37, caption: false);

        model.Prefix.ShouldBe(37);
        model.HasLatest.ShouldBeFalse();
        model.HasEmpiricalDot.ShouldBeFalse();
        model.HasTrailingFamily.ShouldBeFalse();
        model.HasFamilyFill.ShouldBeFalse();
        model.FamilyNote(En.Lab05).ShouldBeNull();
        model.HasCounters.ShouldBeFalse();
        model.BeyondCaption(En.Lab05).ShouldBeNull();
        (model.LatestZ, model.RejectionRate, model.FamilyRate).ShouldBe((0.0, 0.0, 0.0));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.PrefixIndex].ShouldBe(37);
        layout[StageLayout.TestsTileCountIndex].ShouldBe(0);
        layout[StageLayout.TestsCompleteBlocksIndex].ShouldBe(0);
        layout[StageLayout.TestsBelowIndex].ShouldBe(0);
        layout[StageLayout.TestsAboveIndex].ShouldBe(0);
        layout[StageLayout.TestsFlagsIndex].ShouldBe(StageLayout.TestsFlagNoData);
        var unpacked = Lab05ChartModel.Unpack(geometry, layout);
        unpacked.NoData.ShouldBeTrue();
        unpacked.HasLatest.ShouldBeFalse();
        unpacked.FamilyNote(En.Lab05).ShouldBeNull();
    }

    [Fact]
    public void Update_CopiesValues_HeldViewNeverReadsTheRun()
    {
        var parameters = Small((Lab05.FamilySizeId, 2));
        var computation = Filled(parameters);
        var snapshot = computation.Run.Snapshot(150);
        var model = Lab05ChartModel.Reusable();

        model.Update(snapshot, parameters, computation, Lab05ChartModel.AxesFor(parameters));

        computation.TestReads.ShouldBe(1);
        computation.FamilyReads.ShouldBe(75);
        var tiles = model.Tiles.ToArray();
        var latest = model.LatestZ;
        computation.Fail = true;
        var (geometry, layout) = model.Pack(updating: true);
        var copy = model.Copy();
        (computation.TestReads, computation.FamilyReads).ShouldBe((1, 75));
        copy.Tiles.ShouldBe(tiles);
        copy.LatestZ.ShouldBe(latest);
        var unpacked = Lab05ChartModel.Unpack(geometry, layout);
        unpacked.Tiles.ShouldBe(tiles);
        unpacked.LatestZ.ShouldBe(latest);
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV6KindTests()
    {
        var reusable = Lab05ChartModel.Reusable();
        foreach (var (parameters, progress, ready) in new[]
        {
            (Small(), 200, (int?)null),
            (Small((Lab05.MuId, 0.5), (Lab05.FamilySizeId, 3)), 47, null),
            (Small((Lab05.MuId, 5), (Lab05.AlphaId, 0.2)), 0, null),
            (Small((Lab05.SigmaId, 3), (Lab05.Mu0Id, -2), (Lab05.FamilySizeId, 7)), 180, 90),
            (Small((Lab05.ReplicatesId, 10)), 6, null),
        })
        {
            var computation = Filled(parameters, ready);
            var snapshot = ready is null ? computation.Run.Snapshot(progress) : computation.Run.Provisional(progress);
            var expected = Lab05ChartModel.From(snapshot, parameters, computation);

            var (geometry, layout) = reusable.Update(snapshot, parameters, computation, Lab05ChartModel.AxesFor(parameters)).Pack();

            layout[StageLayout.VersionIndex].ShouldBe(18);
            layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindTests);
            ShouldBeTheChartOf(Lab05ChartModel.Unpack(geometry, layout), expected);
            ShouldBeTheChartOf(reusable.Copy(), expected);
        }

        var notComputed = Lab05ChartModel.NotComputed(Small((Lab05.MuId, 0.2)), 9);
        var (g, l) = notComputed.Pack();
        ShouldBeTheChartOf(Lab05ChartModel.Unpack(g, l), notComputed);
        var compact = ModelOf(Small((Lab05.MuId, 0.2)), 150, compact: true);
        var (cg, cl) = compact.Pack();
        ShouldBeTheChartOf(Lab05ChartModel.Unpack(cg, cl), compact);

        var shortGeometry = g[..^1].ToArray();
        var layoutCopy = l.ToArray();
        var geometryCopy = g.ToArray();
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Unpack(shortGeometry, layoutCopy));
        var wrongVersion = l.ToArray();
        wrongVersion[StageLayout.VersionIndex] = 6;
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Unpack(geometryCopy, wrongVersion));
        var wrongKind = l.ToArray();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindIntervals;
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Unpack(geometryCopy, wrongKind));
        var wrongFlags = l.ToArray();
        wrongFlags[StageLayout.TestsFlagsIndex] = 8;
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Unpack(geometryCopy, wrongFlags));
        var noDataWithBlocks = l.ToArray();
        noDataWithBlocks[StageLayout.TestsCompleteBlocksIndex] = 1;
        Should.Throw<ArgumentException>(() => Lab05ChartModel.Unpack(geometryCopy, noDataWithBlocks));
    }

    [Fact]
    public void Pack_GeometryHeaderIsNineteenLong()
    {
        var parameters = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 0.5), (Lab05.FamilySizeId, 4));
        var model = ModelOf(parameters, 50);
        var theory = Lab05Theory.For(parameters);

        var (geometry, layout) = model.Pack();

        StageLayout.TestsGeometryHeaderLength.ShouldBe(19);
        layout[StageLayout.TestsBarsOffsetIndex].ShouldBe(19);
        layout[StageLayout.TestsCurvesOffsetIndex].ShouldBe(19 + (3 * 40));
        layout[StageLayout.TestsPowerOffsetIndex].ShouldBe(19 + (3 * 40) + (4 * 401));
        layout[StageLayout.TestsTilesOffsetIndex].ShouldBe(19 + (3 * 40) + (4 * 401) + (2 * 401));
        layout[StageLayout.TestsTickOffsetIndex].ShouldBe(19 + (3 * 40) + (4 * 401) + (2 * 401) + 12);
        layout[StageLayout.TestsBarCountIndex].ShouldBe(40);
        layout[StageLayout.TestsTileCountIndex].ShouldBe(12);
        layout[StageLayout.TestsCompleteBlocksIndex].ShouldBe(12);
        layout[StageLayout.TestsReplicatesIndex].ShouldBe(200);
        layout[StageLayout.TestsCurvePointCountIndex].ShouldBe(401);
        layout[StageLayout.TestsPowerPointCountIndex].ShouldBe(401);
        layout[StageLayout.TestsFamilySizeIndex].ShouldBe(4);
        layout[StageLayout.TestsPowerPlotHeightIndex].ShouldBe(400);
        layout[StageLayout.TestsFamiliesPlotHeightIndex].ShouldBe(400);
        layout[StageLayout.TestsHasCaptionIndex].ShouldBe(0);
        geometry[..19].ToArray().ShouldBe(
        [
            -4, 6, 0, model.YMax, theory.CriticalValue, 2, model.LatestZ,
            -2, 2, 0, 1, 0, 0.5, theory.Power, model.RejectionRate,
            0.05, model.FamilyRate, theory.ExpectedFamilyRate, theory.ExpectedRejectionRate,
        ]);
        geometry[19..22].ToArray().ShouldBe([model.Bars[0].X0, model.Bars[0].X1, model.Bars[0].Height]);
    }

    [Fact]
    public void Pack_FlagsCarryNullTrueLatestRejectedAndNoData()
    {
        static int FlagsOf(Lab05ChartModel model) => model.Pack().Layout[StageLayout.TestsFlagsIndex];

        var nullTrue = Small();
        var nullFalse = Small((Lab05.ObservationsId, 16), (Lab05.MuId, 1));
        var computation = Filled(nullFalse);
        var rejectedAt = Enumerable.Range(1, 200).First(p => computation.Run.Test(p - 1).Rejected);

        FlagsOf(ModelOf(nullTrue, 0)).ShouldBe(StageLayout.TestsFlagNullTrue);
        FlagsOf(Lab05ChartModel.From(computation.Run.Snapshot(rejectedAt), nullFalse, computation))
            .ShouldBe(StageLayout.TestsFlagLatestRejected);
        FlagsOf(Lab05ChartModel.NotComputed(nullFalse, 10)).ShouldBe(StageLayout.TestsFlagNoData);
        FlagsOf(Lab05ChartModel.NotComputed(nullTrue, 10)).ShouldBe(StageLayout.TestsFlagNullTrue | StageLayout.TestsFlagNoData);
        (StageLayout.TestsFlagNullTrue, StageLayout.TestsFlagLatestRejected, StageLayout.TestsFlagNoData).ShouldBe((1, 2, 4));
    }

    [Fact]
    public void Compact_DrawsBarsH0RegionsAndCriticalLinesOnly()
    {
        var parameters = Small((Lab05.MuId, 0.3), (Lab05.FamilySizeId, 2));
        var full = ModelOf(parameters, 200, axes: null);

        var model = ModelOf(parameters, 200, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.HasSmallPlots.ShouldBeFalse();
        model.Bars.ShouldBe(full.Bars);
        model.NullCurve.ShouldBe(full.NullCurve);
        (model.CriticalValues, model.LowerRegion, model.UpperRegion).ShouldBe((full.CriticalValues, full.LowerRegion, full.UpperRegion));
        model.HasTrueCurve.ShouldBeFalse();
        model.XTicks().ShouldBeEmpty();
        model.PowerCurve.ShouldBeEmpty();
        model.Tiles.ShouldBeEmpty();
        model.HasLatest.ShouldBeFalse();
        model.HasEmpiricalDot.ShouldBeFalse();
        model.HasCounters.ShouldBeFalse();
        model.HasTrailingFamily.ShouldBeFalse();
        model.HasFamilyFill.ShouldBeFalse();
        model.FamilyNote(En.Lab05).ShouldBeNull();
        model.BeyondCaption(En.Lab05).ShouldBeNull();
        model.PowerXTicks().ShouldBeEmpty();
        var (_, layout) = model.Pack();
        layout[StageLayout.TestsPowerPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.TestsFamiliesPlotHeightIndex].ShouldBe(0);
        layout[StageLayout.TestsPowerPointCountIndex].ShouldBe(0);
        layout[StageLayout.TestsTileCountIndex].ShouldBe(0);
        layout[StageLayout.TestsTickCountIndex].ShouldBe(0);
        Lab05ChartModel.NotComputed(parameters, 0, compact: true).HasSmallPlots.ShouldBeFalse();
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Small((Lab05.MuId, 0.3), (Lab05.FamilySizeId, 2));
        var computation = Filled(parameters);
        computation.CacheTests = true;
        var axes = Lab05ChartModel.AxesFor(parameters);
        var snapshots = new[] { 10, 50, 100, 150, 200 }.Select(computation.Run.Snapshot).ToArray();
        var model = Lab05ChartModel.Reusable();
        var (firstGeometry, firstLayout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        var firstLength = firstGeometry.Length;
        var allocated = Allocations.Minimum(() =>
        {
            foreach (var snapshot in snapshots)
            {
                model.Update(snapshot, parameters, computation, axes).Pack();
            }
        });

        allocated.ShouldBe(0L);
        var (geometry, layout) = model.Update(snapshots[^1], parameters, computation, axes).Pack();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(layout), ref MemoryMarshal.GetReference(firstLayout)).ShouldBeTrue();
        Unsafe.AreSame(ref MemoryMarshal.GetReference(geometry), ref MemoryMarshal.GetReference(firstGeometry)).ShouldBeTrue();
        geometry.Length.ShouldBe(firstLength);
        var (expectedGeometry, expectedLayout) = Lab05ChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.SequenceEqual(expectedGeometry).ShouldBeTrue();
        layout.SequenceEqual(expectedLayout).ShouldBeTrue();
    }

    private static void ShouldBeTheChartOf(Lab05ChartModel actual, Lab05ChartModel expected)
    {
        actual.Replicates.ShouldBe(expected.Replicates);
        actual.FamilySize.ShouldBe(expected.FamilySize);
        actual.Progress.ShouldBe(expected.Progress);
        actual.Prefix.ShouldBe(expected.Prefix);
        actual.TagKind.ShouldBe(expected.TagKind);
        actual.HasCaption.ShouldBe(expected.HasCaption);
        actual.NoData.ShouldBe(expected.NoData);
        actual.IsCompact.ShouldBe(expected.IsCompact);
        actual.IsNullTrue.ShouldBe(expected.IsNullTrue);
        actual.Axes.ShouldBe(expected.Axes);
        (actual.YMin, actual.YMax).ShouldBe((expected.YMin, expected.YMax));
        actual.CriticalValue.ShouldBe(expected.CriticalValue);
        actual.Delta.ShouldBe(expected.Delta);
        (actual.LatestZ, actual.LatestRejected, actual.HasLatest).ShouldBe((expected.LatestZ, expected.LatestRejected, expected.HasLatest));
        (actual.Mu0, actual.Mu, actual.Power, actual.RejectionRate).ShouldBe((expected.Mu0, expected.Mu, expected.Power, expected.RejectionRate));
        (actual.PowerMarkerX, actual.PowerMarkerBeyond, actual.HasEmpiricalDot).ShouldBe((expected.PowerMarkerX, expected.PowerMarkerBeyond, expected.HasEmpiricalDot));
        (actual.Alpha, actual.FamilyRate, actual.HasFamilyFill).ShouldBe((expected.Alpha, expected.FamilyRate, expected.HasFamilyFill));
        (actual.ExpectedFamilyRate, actual.ExpectedRejectionRate).ShouldBe((expected.ExpectedFamilyRate, expected.ExpectedRejectionRate));
        actual.CompleteBlocks.ShouldBe(expected.CompleteBlocks);
        actual.Tiles.ShouldBe(expected.Tiles);
        actual.HasTrailingFamily.ShouldBe(expected.HasTrailingFamily);
        actual.FamilyNote(En.Lab05).ShouldBe(expected.FamilyNote(En.Lab05));
        (actual.Below, actual.Above, actual.BeyondCaption(En.Lab05)).ShouldBe((expected.Below, expected.Above, expected.BeyondCaption(En.Lab05)));
        actual.Bars.ShouldBe(expected.Bars);
        actual.NullCurve.ShouldBe(expected.NullCurve);
        actual.TrueCurve.ShouldBe(expected.TrueCurve);
        (actual.TrueLabelX, actual.TrueLabelBeyond).ShouldBe((expected.TrueLabelX, expected.TrueLabelBeyond));
        actual.PowerCurve.ShouldBe(expected.PowerCurve);
        actual.XTicks().ShouldBe(expected.XTicks());
    }

    // A Lab05Run behind the chart model's seam, counting the tests and families read.
    internal sealed class RunComputation(Lab05Run run) : ILab05Computation
    {
        private readonly Dictionary<int, Lab05Test> _tests = [];

        public Lab05Run Run { get; } = run;

        public int TestReads { get; private set; }

        public int FamilyReads { get; private set; }

        public bool Fail { get; set; }

        // Hands each test's Rejected flag inverted, to show the model reads the flag only.
        public bool FlipRejected { get; set; }

        // Hands the same test object for a replicate each time, so an allocation test sees the
        // model's own allocations only (the run allocates one test per call).
        public bool CacheTests { get; set; }

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void Retarget(Lab05Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab05Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab05Snapshot Provisional(int progress) => Run.Provisional(progress);

        public bool FamilyHasRejection(int b)
        {
            Count();
            FamilyReads++;
            return Run.FamilyHasRejection(b);
        }

        public Lab05Test Test(int replicate)
        {
            Count();
            TestReads++;
            if (CacheTests)
            {
                if (!_tests.TryGetValue(replicate, out var cached))
                {
                    cached = Run.Test(replicate);
                    _tests[replicate] = cached;
                }

                return cached;
            }

            var test = Run.Test(replicate);
            return FlipRejected ? test with { Rejected = !test.Rejected } : test;
        }

        private void Count()
        {
            if (Fail)
            {
                throw new InvalidOperationException("The held view read the run.");
            }
        }
    }
}
