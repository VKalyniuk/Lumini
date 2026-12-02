using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Localisation;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// LAB10's Hedging chart model (spec Q-036, *Stage module: layout v12 and the hedge kind*, *The
// Hedging charts*, behaviour rule 6, Open questions 29 and 30): tab C's prefix axes from path 1's
// computed series, the parameter axes, the shown density y the session holds during a drag, the
// rows, the histogram, the spread chart, the captions, the flags, layout v12's hedge kind and the
// reused buffers.
public class Lab10HedgeChartModelTests
{
    private static readonly QuantText En = QuantText.For(QuantLanguage.En);

    private const double Tolerance = 1e-12;

    // The defaults on the Hedging tab with M = 20 and T = 0.25 (63 steps): a call, S0 100, K 100,
    // r 3 %, sigma 20 %, mu 8 %, weekly, sigma_h = sigma, no cost.
    internal static Lab10Parameters Defaults() =>
        Lab10Parameters.From(Lab10.Definition.Defaults()) with { Tab = Lab10Tab.Hedging, HedgePaths = 20, Maturity = 0.25 };

    internal static HedgeComputation Filled(Lab10Parameters parameters, int ready)
    {
        var computation = new HedgeComputation(Lab10Run.Unfilled(parameters, Seed.Default));
        computation.Run.Fill(ready, int.MaxValue);
        return computation;
    }

    [Fact]
    public void PrefixAxes_ReadyGrows_WidenOnlyAndEqualWholeRunAtSteps()
    {
        var parameters = Defaults();
        var theory = Lab10HedgeTheory.For(parameters);
        var steps = theory.Steps;
        steps.ShouldBe(63);
        var computation = Filled(parameters, 0);

        var previous = Lab10HedgeChartModel.AxesFor(parameters, theory, computation, 0);
        for (var ready = 1; ready <= steps; ready++)
        {
            computation.Run.Fill(ready, int.MaxValue);
            var axes = Lab10HedgeChartModel.AxesFor(parameters, theory, computation, ready);

            axes.PriceYMin.ShouldBeLessThanOrEqualTo(previous.PriceYMin, $"ready {ready}");
            axes.PriceYMax.ShouldBeGreaterThanOrEqualTo(previous.PriceYMax, $"ready {ready}");
            axes.ValueYMin.ShouldBeLessThanOrEqualTo(previous.ValueYMin, $"ready {ready}");
            axes.ValueYMax.ShouldBeGreaterThanOrEqualTo(previous.ValueYMax, $"ready {ready}");

            // The parameter axes do not move with the progress.
            (axes.ErrorXMin, axes.ErrorXMax, axes.SpreadYMin, axes.SpreadYMax)
                .ShouldBe((previous.ErrorXMin, previous.ErrorXMax, previous.SpreadYMin, previous.SpreadYMax));
            previous = axes;
        }

        // At Steps: the whole run's axes, from path 1's every step with S0, K and V0, padded by a
        // tenth of the span and spanning at least S0 -+ 5 % and V0 -+ 1 % of S0.
        var whole = Filled(parameters, steps);
        var prices = Enumerable.Range(0, steps + 1).Select(whole.Price).Append(parameters.Spot).Append(parameters.Strike).ToList();
        var values = Enumerable.Range(0, steps + 1)
            .SelectMany(k => new[] { whole.ModelValue(k), whole.Portfolio(parameters.Rebalancing, k) })
            .Append(theory.InitialValue)
            .ToList();
        var priceSpan = prices.Max() - prices.Min();
        var valueSpan = values.Max() - values.Min();
        var expected = Lab10HedgeChartModel.AxesFor(parameters, theory, whole, steps);
        previous.ShouldBe(expected);
        expected.PriceYMin.ShouldBe(Math.Min(prices.Min() - (0.1 * priceSpan), 95), 1e-9);
        expected.PriceYMax.ShouldBe(Math.Max(prices.Max() + (0.1 * priceSpan), 105), 1e-9);
        expected.ValueYMin.ShouldBe(Math.Min(values.Min() - (0.1 * valueSpan), theory.InitialValue - 1), 1e-9);
        expected.ValueYMax.ShouldBe(Math.Max(values.Max() + (0.1 * valueSpan), theory.InitialValue + 1), 1e-9);

        // Another seed is another path, so other axes (they depend on the values, the seed and Ready).
        var reseeded = new HedgeComputation(new Lab10Run(parameters, new Seed(0x0bad_cafeu)));
        Lab10HedgeChartModel.AxesFor(parameters, theory, reseeded, steps).ShouldNotBe(expected);
    }

    [Fact]
    public void PriceRow_ReadyBelowSteps_AxisFromComputedPrefixOnly()
    {
        var parameters = Defaults();
        var theory = Lab10HedgeTheory.For(parameters);
        var full = Filled(parameters, theory.Steps);

        foreach (var ready in new[] { 0, 1, 10, 31 })
        {
            var prefix = Filled(parameters, ready);
            var fromFull = Lab10HedgeChartModel.AxesFor(parameters, theory, full, ready);

            // The fully filled run gives what the run filled only to ready gives: nothing above ready is read.
            fromFull.ShouldBe(Lab10HedgeChartModel.AxesFor(parameters, theory, prefix, ready));
            full.HighestStep.ShouldBe(ready);
            prefix.HighestStep.ShouldBe(ready);

            // Path 1's prefix is inside the price axis; at ready 0 it is S0 and K with the minimum span.
            for (var k = 0; k <= ready; k++)
            {
                full.Price(k).ShouldBeInRange(fromFull.PriceYMin, fromFull.PriceYMax);
            }

            full.ResetHighestStep();
        }

        var start = Lab10HedgeChartModel.AxesFor(parameters, theory, full, 0);
        (start.PriceYMin, start.PriceYMax).ShouldBe((95, 105));

        // Ready above the computation's is refused, as a negative ready.
        var partial = Filled(parameters, 5);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10HedgeChartModel.AxesFor(parameters, theory, partial, 6));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10HedgeChartModel.AxesFor(parameters, theory, partial, -1));
    }

    // Open questions 30: the density y is held by the session, never computed by AxesFor.
    [Fact]
    public void AxesFor_LeavesErrorYMaxUnheld()
    {
        var parameters = Defaults();
        var theory = Lab10HedgeTheory.For(parameters);
        var computation = Filled(parameters, theory.Steps);

        var axes = Lab10HedgeChartModel.AxesFor(parameters, theory, computation, theory.Steps);

        double.IsNaN(axes.ErrorYMax).ShouldBeTrue();
        (axes.ErrorXMin, axes.ErrorXMax).ShouldBe(theory.ErrorRange);

        // The spread y covers the reference c / sqrt(n) over [1, Steps], with room on the log axis.
        var c = theory.ReferenceStandardDeviation(parameters.Rebalancing).Value * Math.Sqrt(theory.RebalancesOf(parameters.Rebalancing));
        axes.SpreadYMax.ShouldBeGreaterThan(c);
        axes.SpreadYMin.ShouldBeLessThan(c / Math.Sqrt(theory.Steps));
        axes.SpreadYMin.ShouldBeGreaterThan(0);

        // Tabs A and B's axes leave tab C's group NaN.
        var others = Lab10ChartModel.AxesFor(parameters);
        double.IsNaN(others.PriceYMin).ShouldBeTrue();
        double.IsNaN(others.ErrorYMax).ShouldBeTrue();
        double.IsNaN(others.SpreadYMax).ShouldBeTrue();
    }

    [Fact]
    public void DensityYMax_IsHeadroomTimesTallestBar()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, 40);
        var shown = computation.Snapshot(40).Hedge!;
        var histogram = shown.Errors;
        histogram.Total.ShouldBe(20);

        var tallest = Enumerable.Range(0, histogram.Counts.Length)
            .Max(b => histogram.Counts[b] / (20 * (histogram.Edge(b + 1) - histogram.Edge(b))));

        tallest.ShouldBeGreaterThan(0);
        Lab10HedgeChartModel.DensityYMax(shown).ShouldBe(1.1 * tallest, 1e-12);
        Lab10HedgeChartModel.Headroom.ShouldBe(Lab10MonteCarloChartModel.Headroom);
        Should.Throw<ArgumentNullException>(() => Lab10HedgeChartModel.DensityYMax(null!));
    }

    [Fact]
    public void DensityYMax_AllBarsZero_IsHeadroom()
    {
        // Disabled at T = 0: the histogram is empty, so every bar is 0.
        var parameters = Defaults() with { Maturity = 0 };
        var shown = new Lab10HedgeRun(parameters, Seed.Default).Snapshot(0);

        shown.IsDisabled.ShouldBeTrue();
        Lab10HedgeChartModel.DensityYMax(shown).ShouldBe(1.1);
    }

    [Fact]
    public void Rows_ShareTheTimeAxis()
    {
        var parameters = Defaults();
        var (model, _, _) = ModelAt(parameters, 40);

        (model.TimeMin, model.TimeMax).ShouldBe((0, 0.25));
        model.Steps.ShouldBe(63);
        model.PointCount.ShouldBe(41);
        model.PointSteps.ShouldBe(Lab06ChartModel.GridFor(63).Where(step => step <= 40));
        model.PointSteps[^1].ShouldBe(model.Prefix);

        // The four series are at the same points, at time step T / n.
        var times = model.PointSteps.Select(step => step * 0.25 / 63).ToList();
        model.PricePoints.Select(point => point.X).ShouldBe(times);
        model.ModelValuePoints.Select(point => point.X).ShouldBe(times);
        model.PortfolioPoints.Select(point => point.X).ShouldBe(times);
        model.DeltaPoints.Select(point => point.X).ShouldBe(times);
        model.TimeViewX(0).ShouldBe(0);
        model.TimeViewX(0.25).ShouldBe(800);

        // Packed: one grid of P step indexes shared by the series at P each, and T in the header.
        var (geometry, layout) = model.Pack();
        layout[StageLayout.HedgeGridOffsetIndex].ShouldBe(StageLayout.HedgeGeometryHeaderLength);
        layout[StageLayout.HedgePriceOffsetIndex].ShouldBe(StageLayout.HedgeGeometryHeaderLength + 41);
        layout[StageLayout.HedgeDeltaOffsetIndex].ShouldBe(StageLayout.HedgeGeometryHeaderLength + (4 * 41));
        geometry.Slice(StageLayout.HedgeGeometryHeaderLength, 41).ToArray().ShouldBe(model.PointSteps.Select(step => (double)step));
        geometry[StageLayout.HedgeMaturityIndex].ShouldBe(0.25);
    }

    [Fact]
    public void PriceRow_PathOneWithStrikeAndDateTicks()
    {
        var parameters = Defaults() with { Strike = 104 };
        var (model, computation, _) = ModelAt(parameters, 30);

        model.PricePoints.Select(point => point.Y).ShouldBe(model.PointSteps.Select(computation.Price));
        model.PricePoints[0].Y.ShouldBe(parameters.Spot);
        model.Strike.ShouldBe(104);
        model.PriceYMax.ShouldBeGreaterThan(104);

        // Weekly: the dates every 5 steps up to the prefix, the start included.
        model.DateSteps.ShouldBe([0, 5, 10, 15, 20, 25, 30]);
        var (geometry, layout) = model.Pack();
        geometry[StageLayout.HedgeStrikeIndex].ShouldBe(104);
        layout[StageLayout.HedgeDateCountIndex].ShouldBe(7);
        geometry.Slice(layout[StageLayout.HedgeDatesOffsetIndex], 7).ToArray().ShouldBe([0, 5, 10, 15, 20, 25, 30]);

        // At maturity the dates stop at the last one before n: ceil(63 / 5) = 13.
        var (end, _, _) = ModelAt(parameters, 63);
        end.DateSteps.Count.ShouldBe(13);
        end.DateSteps[^1].ShouldBe(60);
        ModelAt(parameters with { Rebalancing = Lab10Rebalancing.Quarterly }, 63).Model.DateSteps.ShouldBe([0]);
        ModelAt(parameters with { Rebalancing = Lab10Rebalancing.Daily }, 12).Model.DateSteps.ShouldBe(Enumerable.Range(0, 13));
    }

    [Fact]
    public void ValueRow_PortfolioOfSelectedFrequencyAndModelValue()
    {
        foreach (var rebalancing in Enum.GetValues<Lab10Rebalancing>())
        {
            var parameters = Defaults() with { Rebalancing = rebalancing };
            var (model, computation, _) = ModelAt(parameters, 50);

            model.Rebalancing.ShouldBe(rebalancing);
            model.PortfolioPoints.Select(point => point.Y).ShouldBe(model.PointSteps.Select(step => computation.Portfolio(rebalancing, step)));
            model.ModelValuePoints.Select(point => point.Y).ShouldBe(model.PointSteps.Select(computation.ModelValue));
            model.ModelValuePoints[0].Y.ShouldBe(Lab10HedgeTheory.For(parameters).InitialValue, Tolerance);

            // Both lines are inside the value axis, which fits the computed prefix.
            foreach (var point in model.PortfolioPoints.Concat(model.ModelValuePoints))
            {
                point.Y.ShouldBeInRange(model.ValueYMin, model.ValueYMax);
            }
        }
    }

    [Fact]
    public void DeltaRow_StepLineHoldsBetweenDates()
    {
        foreach (var rebalancing in new[] { Lab10Rebalancing.Weekly, Lab10Rebalancing.Monthly })
        {
            var parameters = Defaults() with { Rebalancing = rebalancing };
            var (model, computation, _) = ModelAt(parameters, 63);
            var between = Lab10.StepsBetween(rebalancing);
            var deltas = model.DeltaPoints;

            deltas.Select(point => point.Y).ShouldBe(model.PointSteps.Select(step => computation.Delta(rebalancing, step)));
            deltas[0].Y.ShouldBe(Lab10HedgeTheory.For(parameters).InitialDelta, Tolerance);

            // Every point holds its last rebalancing date's delta until the next date.
            for (var i = 0; i < deltas.Count; i++)
            {
                var step = model.PointSteps[i];
                var date = step / between * between;
                deltas[i].Y.ShouldBe(computation.Delta(rebalancing, date), $"step {step}");
            }

            deltas.Select(point => point.Y).Distinct().Count().ShouldBeGreaterThan(1);
        }
    }

    [Fact]
    public void DeltaRow_RangeByOptionType()
    {
        var (call, _, _) = ModelAt(Defaults(), 63);
        var (put, _, _) = ModelAt(Defaults() with { Type = OptionType.Put }, 63);

        (call.DeltaYMin, call.DeltaYMax).ShouldBe((0, 1));
        (put.DeltaYMin, put.DeltaYMax).ShouldBe((-1, 0));
        call.DeltaPoints.ShouldAllBe(point => point.Y >= 0 && point.Y <= 1);
        put.DeltaPoints.ShouldAllBe(point => point.Y >= -1 && point.Y <= 0);
        var (geometry, layout) = put.Pack();
        (geometry[StageLayout.HedgeDeltaYMinIndex], geometry[StageLayout.HedgeDeltaYMaxIndex]).ShouldBe((-1, 0));
        layout[StageLayout.HedgeTypeIndex].ShouldBe((int)OptionType.Put);
        put.DeltaViewY(-1).ShouldBe(Lab10HedgeChartModel.DeltaViewBoxHeight);
        put.DeltaViewY(0).ShouldBe(0);
    }

    [Fact]
    public void ErrorBars_DensitiesOverAllPathsAndErrorRange()
    {
        var parameters = Defaults();
        var (model, _, shown) = ModelAt(parameters, 40);
        var histogram = shown.Errors;
        var bars = model.Bars;

        bars.Count.ShouldBe(40);
        (model.ErrorXMin, model.ErrorXMax).ShouldBe(shown.Theory.ErrorRange);
        (bars[0].X0, bars[39].X1).ShouldBe(shown.Theory.ErrorRange);
        for (var b = 0; b < 40; b++)
        {
            (bars[b].X0, bars[b].X1).ShouldBe((histogram.Edge(b), histogram.Edge(b + 1)));
            bars[b].Height.ShouldBe(histogram.Counts[b] / (20.0 * (histogram.Edge(b + 1) - histogram.Edge(b))), Tolerance);
        }

        // The bars hold every path inside the axis; y by DEC-73.
        bars.Sum(bar => bar.Height * (bar.X1 - bar.X0)).ShouldBe((20.0 - histogram.Below - histogram.Above) / 20, 1e-9);
        model.ErrorYMax.ShouldBe(Lab10HedgeChartModel.DensityYMax(shown), Tolerance);
        model.HasBars.ShouldBeTrue();

        // A held density y wins.
        var held = Lab10ChartModel.AxesFor(parameters) with { ErrorYMax = 7 };
        ModelAt(parameters, 40, axes: held).Model.ErrorYMax.ShouldBe(7);
    }

    [Fact]
    public void ErrorBars_CountersFromBelowAndAbove()
    {
        var parameters = Defaults();
        var (model, _, shown) = ModelAt(parameters, 63);
        var histogram = shown.Errors;

        (model.Below, model.Above).ShouldBe(((int)histogram.Below, (int)histogram.Above));

        // A held, narrower axis counts the bars wholly beyond it too, and cuts the others.
        var (lower, upper) = shown.Theory.ErrorRange;
        var (heldMin, heldMax) = (lower + ((upper - lower) * 0.45), lower + ((upper - lower) * 0.55));
        var held = Lab10ChartModel.AxesFor(parameters) with { ErrorXMin = heldMin, ErrorXMax = heldMax };
        var narrow = ModelAt(parameters, 63, axes: held).Model;
        var below = histogram.Below + Enumerable.Range(0, 40).Where(b => histogram.Edge(b + 1) <= heldMin).Sum(b => histogram.Counts[b]);
        var above = histogram.Above + Enumerable.Range(0, 40).Where(b => histogram.Edge(b) >= heldMax).Sum(b => histogram.Counts[b]);

        (narrow.ErrorXMin, narrow.ErrorXMax).ShouldBe((heldMin, heldMax));
        (narrow.Below, narrow.Above).ShouldBe(((int)below, (int)above));
        (below + above).ShouldBeGreaterThan(0);
        narrow.BelowLabel(En.Lab10).ShouldBe(below > 0 ? En.Lab10.Below(below) : null);
        narrow.AboveLabel(En.Lab10).ShouldBe(above > 0 ? En.Lab10.Above(above) : null);
        var layout = narrow.Pack().Layout;
        (layout[StageLayout.HedgeErrorBelowIndex], layout[StageLayout.HedgeErrorAboveIndex]).ShouldBe(((int)below, (int)above));

        // NoData counts nothing.
        var notComputed = Lab10HedgeChartModel.NotComputed(parameters, 63);
        (notComputed.Below, notComputed.Above, notComputed.BelowLabel(En.Lab10)).ShouldBe((0, 0, null));
    }

    // DEC-287: before maturity the error is against the model value, at maturity against the payoff.
    [Fact]
    public void ErrorCaption_BeforeMaturityAgainstModelValue_AtMaturityAgainstPayoff()
    {
        var parameters = Defaults();
        var (before, computation, _) = ModelAt(parameters, 30);

        before.IsAtMaturity.ShouldBeFalse();
        before.ErrorCaption(En.Lab10).ShouldBe(En.Lab10.HedgeErrorCaption(atMaturity: false, 30 * 0.25 / 63));
        before.ErrorCaption(En.Lab10)!.ShouldContain("model value");
        double.IsNaN(before.Gap).ShouldBeTrue();

        var (at, _, _) = ModelAt(parameters, 63);
        at.IsAtMaturity.ShouldBeTrue();
        at.ErrorCaption(En.Lab10).ShouldBe(En.Lab10.HedgeErrorCaptionAtMaturity);
        at.ErrorCaption(En.Lab10)!.ShouldContain("payoff");

        // The gap at T is path 1's hedge error against the payoff.
        at.Gap.ShouldBe(computation.Portfolio(parameters.Rebalancing, 63) - computation.ModelValue(63), Tolerance);
        ModelAt(parameters, 0).Model.ErrorCaption(En.Lab10).ShouldBe(En.Lab10.HedgeErrorCaption(atMaturity: false, 0));
    }

    // DEC-317: a preview draws path 1, the rows and the histogram at the prefix, tagged LAB06's way.
    [Fact]
    public void Preview_TagIsFirstNOfKSteps()
    {
        var parameters = Defaults();
        var (preview, _, shown) = ModelAt(parameters, 50, ready: 20);

        shown.IsProvisional.ShouldBeTrue();
        (preview.Progress, preview.Prefix).ShouldBe((50, 20));
        preview.IsProvisional.ShouldBeTrue();
        preview.TagKind.ShouldBe(StageTagKind.Provisional);
        preview.PreviewTag(En.Lab10, En.Lab, wide: true).ShouldBe("Preview: first 20 of 50 steps");
        preview.PreviewTag(En.Lab10, En.Lab, wide: false).ShouldBe("Preview: 20 of 50");
        preview.PointSteps[^1].ShouldBe(20);
        preview.ErrorCaption(En.Lab10).ShouldBe(En.Lab10.HedgeErrorCaption(atMaturity: false, 20 * 0.25 / 63));
        var layout = preview.Pack().Layout;
        (layout[StageLayout.ProgressIndex], layout[StageLayout.PrefixIndex]).ShouldBe((50, 20));
        layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Provisional);
        preview.Pack(updating: true).Layout[StageLayout.TagKindIndex].ShouldBe((int)StageTagKind.Updating);

        var (final, _, _) = ModelAt(parameters, 20);
        final.TagKind.ShouldBe(StageTagKind.None);
        final.PreviewTag(En.Lab10, En.Lab, wide: true).ShouldBeNull();
    }

    [Fact]
    public void Spread_FourFrequenciesAtTheirRebalanceCounts()
    {
        var (model, _, shown) = ModelAt(Defaults(), 30);
        var points = model.SpreadPoints;

        points.Count.ShouldBe(4);
        points.Select(point => point.X).ShouldBe([31, 7, 2, 1]);
        for (var f = 0; f < 4; f++)
        {
            points[f].X.ShouldBe(shown.RebalancesByFrequency[f]);
            points[f].Y.ShouldBe(shown.StandardDeviationByFrequency[f].Value);
        }

        var (geometry, layout) = model.Pack();
        layout[StageLayout.HedgeRebalancingIndex].ShouldBe((int)Lab10Rebalancing.Weekly);
        var at = layout[StageLayout.HedgeSpreadOffsetIndex];
        geometry.Slice(at, 8).ToArray().ShouldBe(points.SelectMany(point => new[] { point.X, point.Y }));
        ModelAt(Defaults(), 63).Model.SpreadPoints.Select(point => point.X).ShouldBe([63, 13, 3, 1]);
    }

    [Fact]
    public void Spread_ReferenceConstant_IsTheoryReferenceTimesRootRebalances()
    {
        var parameters = Defaults();
        var (model, _, shown) = ModelAt(parameters, 30);
        var theory = shown.Theory;
        var expected = theory.ReferenceStandardDeviation(Lab10Rebalancing.Weekly).Value * Math.Sqrt(theory.RebalancesOf(Lab10Rebalancing.Weekly));

        model.ReferenceConstant.ShouldBe(expected);
        model.Pack().Geometry[StageLayout.HedgeReferenceConstantIndex].ShouldBe(expected);

        // The same constant for every frequency: the reference is c / sqrt(n) whatever is selected.
        foreach (var rebalancing in Enum.GetValues<Lab10Rebalancing>())
        {
            var c = theory.ReferenceStandardDeviation(rebalancing).Value * Math.Sqrt(theory.RebalancesOf(rebalancing));
            c.ShouldBe(expected, expected * 1e-12);
            ModelAt(parameters with { Rebalancing = rebalancing }, 30).Model.ReferenceConstant.ShouldBe(c);
        }

        // Drawn at every step, k = 0 included, and under NoData.
        ModelAt(parameters, 0).Model.ReferenceConstant.ShouldBe(expected);
        Lab10HedgeChartModel.NotComputed(parameters, 0).ReferenceConstant.ShouldBe(expected);
    }

    [Fact]
    public void Spread_ZeroOrUndefinedSpread_NotDrawn()
    {
        // At k = 0 every path has the same error, so every spread is 0.
        var (start, _, shown) = ModelAt(Defaults(), 0);
        shown.StandardDeviationByFrequency.ShouldAllBe(sd => sd.IsDefined && sd.Value == 0);
        start.SpreadPoints.ShouldAllBe(point => double.IsNaN(point.Y));

        // M = 1: the spread needs 2 paths at every step.
        var (one, _, single) = ModelAt(Defaults() with { HedgePaths = 1 }, 30);
        single.StandardDeviationByFrequency.ShouldAllBe(sd => !sd.IsDefined);
        one.SpreadPoints.ShouldAllBe(point => double.IsNaN(point.Y));
        var (geometry, layout) = Copy(one.Pack());
        var at = layout[StageLayout.HedgeSpreadOffsetIndex];
        Enumerable.Range(0, 4).ShouldAllBe(f => double.IsNaN(geometry[at + (2 * f) + 1]));

        // Not drawn means not in the range either: the y axis is the parameters' own.
        (one.SpreadYMin, one.SpreadYMax).ShouldBe((ModelAt(Defaults(), 30).Model.SpreadYMin, ModelAt(Defaults(), 30).Model.SpreadYMax));
    }

    [Fact]
    public void Spread_YAxis_ParameterFixedAcrossProgress()
    {
        var parameters = Defaults();
        var theory = Lab10HedgeTheory.For(parameters);
        var axes = Lab10HedgeChartModel.AxesFor(parameters, theory, Filled(parameters, 63), 63);
        var ranges = new[] { (0, 63), (10, 63), (40, 63), (63, 63), (10, 10), (25, 10) }
            .Select(pair => ModelAt(parameters, pair.Item1, ready: pair.Item2).Model)
            .Select(model => (model.SpreadYMin, model.SpreadYMax))
            .Append((ModelAt(parameters with { Rebalancing = Lab10Rebalancing.Daily }, 30).Model.SpreadYMin,
                ModelAt(parameters with { Rebalancing = Lab10Rebalancing.Daily }, 30).Model.SpreadYMax))
            .ToList();

        ranges.ShouldBe(Enumerable.Repeat((axes.SpreadYMin, axes.SpreadYMax), ranges.Count));

        // It holds the reference over [1, n] with room on the log axis.
        var c = ModelAt(parameters, 0).Model.ReferenceConstant;
        axes.SpreadYMax.ShouldBeGreaterThan(c);
        axes.SpreadYMin.ShouldBeLessThan(c / Math.Sqrt(63));
        Math.Log10(axes.SpreadYMax / c).ShouldBe(0.1, 1e-9);

        // A held axis wins.
        var held = Lab10ChartModel.AxesFor(parameters) with { SpreadYMin = 0.01, SpreadYMax = 100 };
        var model = ModelAt(parameters, 30, axes: held).Model;
        (model.SpreadYMin, model.SpreadYMax).ShouldBe((0.01, 100));
        var geometry = model.Pack().Geometry;
        (geometry[StageLayout.HedgeSpreadYMinIndex], geometry[StageLayout.HedgeSpreadYMaxIndex]).ShouldBe((0.01, 100));
    }

    [Fact]
    public void SpreadCaption_StepZero_SaysNoSpreadYet()
    {
        var model = ModelAt(Defaults(), 0).Model;

        model.IsStepZero.ShouldBeTrue();
        model.SpreadCaption(En.Lab10).ShouldBe(En.Lab10.SpreadCaptionStart + " " + En.Lab10.SpreadCaptionReference);
        (model.Pack().Layout[StageLayout.HedgeFlagsIndex] & StageLayout.HedgeFlagStepZero).ShouldBe(StageLayout.HedgeFlagStepZero);
    }

    [Fact]
    public void SpreadCaption_BeforeMaturity_SaysSoFar()
    {
        var model = ModelAt(Defaults(), 30).Model;

        model.SpreadCaption(En.Lab10).ShouldBe(En.Lab10.SpreadCaption(30, 63, 20, 30 * 0.25 / 63));
        model.SpreadCaption(En.Lab10)!.ShouldContain("so far");
        model.SpreadCaption(En.Lab10)!.ShouldEndWith(En.Lab10.SpreadCaptionReference);
        (model.Pack().Layout[StageLayout.HedgeFlagsIndex] & StageLayout.HedgeFlagStepZero).ShouldBe(0);
    }

    [Fact]
    public void SpreadCaption_AtMaturity_SaysAgainstRebalances()
    {
        var model = ModelAt(Defaults(), 63).Model;

        model.SpreadCaption(En.Lab10).ShouldBe(En.Lab10.SpreadCaptionAtMaturity + " " + En.Lab10.SpreadCaptionReference);
        model.SpreadCaption(En.Lab10)!.ShouldContain("against the number of rebalances");
    }

    [Fact]
    public void SpreadCaption_OnePath_NeedsTwoPaths()
    {
        var parameters = Defaults() with { HedgePaths = 1 };
        foreach (var k in new[] { 0, 30, 63 })
        {
            var model = ModelAt(parameters, k).Model;

            model.SpreadCaption(En.Lab10).ShouldBe(En.Lab10.NeedsTwoPaths + " " + En.Lab10.SpreadCaptionReference, $"k {k}");
            model.Pack().Layout[StageLayout.HedgePathsIndex].ShouldBe(1);
        }
    }

    // Spec Q-050, B7 (DEC-426): the error row's sizers are the captions it can show for these
    // parameters, the time at its final value T, at every step.
    [Fact]
    public void ReachableErrorCaptions_Enabled_HoldsBeforeAndAtMaturity()
    {
        foreach (var k in new[] { 0, 30, 63 })
        {
            var model = ModelAt(Defaults(), k).Model;

            model.ReachableErrorCaptions(En.Lab10).ShouldBe(
            [
                En.Lab10.HedgeErrorCaption(atMaturity: false, 0.25),
                En.Lab10.HedgeErrorCaptionAtMaturity,
            ], $"k {k}");
        }

        ModelAt(Defaults(), 63).Model.ReachableErrorCaptions(En.Lab10).ShouldContain(ModelAt(Defaults(), 63).Model.ErrorCaption(En.Lab10)!);
    }

    [Fact]
    public void ReachableSpreadCaptions_ManyPaths_HoldsStepZeroSoFarAndAtMaturity()
    {
        var expected = new[]
        {
            En.Lab10.SpreadCaptionStart + " " + En.Lab10.SpreadCaptionReference,
            En.Lab10.SpreadCaption(30, 63, 20, 0.25),
            En.Lab10.SpreadCaptionAtMaturity + " " + En.Lab10.SpreadCaptionReference,
        };
        foreach (var k in new[] { 0, 30, 63 })
        {
            var model = ModelAt(Defaults(), k).Model;

            model.Paths.ShouldBe(20);
            model.ReachableSpreadCaptions(En.Lab10).ShouldBe(expected, $"k {k}");
        }

        // Every caption the row shows at a step is one of its sizers, the so-far one at its final t.
        ModelAt(Defaults(), 0).Model.ReachableSpreadCaptions(En.Lab10).ShouldContain(ModelAt(Defaults(), 0).Model.SpreadCaption(En.Lab10)!);
        ModelAt(Defaults(), 63).Model.ReachableSpreadCaptions(En.Lab10).ShouldContain(ModelAt(Defaults(), 63).Model.SpreadCaption(En.Lab10)!);
    }

    [Fact]
    public void ReachableSpreadCaptions_OnePath_HoldsOnePathCaptionOnly()
    {
        var parameters = Defaults() with { HedgePaths = 1 };
        foreach (var k in new[] { 0, 30, 63 })
        {
            var model = ModelAt(parameters, k).Model;

            model.ReachableSpreadCaptions(En.Lab10).ShouldBe([En.Lab10.NeedsTwoPaths + " " + En.Lab10.SpreadCaptionReference], $"k {k}");
        }
    }

    [Fact]
    public void ReachableCaptions_Disabled_AreEmpty()
    {
        foreach (var parameters in new[] { Defaults() with { Volatility = 0 }, Defaults() with { Maturity = 0 } })
        {
            var model = ModelAt(parameters, 0).Model;

            model.IsDisabled.ShouldBeTrue();
            model.ReachableErrorCaptions(En.Lab10).ShouldBeEmpty();
            model.ReachableSpreadCaptions(En.Lab10).ShouldBeEmpty();
        }

        // A compact stage has no small pair, so no sizers either.
        var compact = ModelAt(Defaults(), 30, compact: true).Model;
        (compact.ReachableErrorCaptions(En.Lab10).Count, compact.ReachableSpreadCaptions(En.Lab10).Count).ShouldBe((0, 0));
    }

    // The stage module morphs a rebalancing switch: the same n, so the same grid (sameShape).
    [Fact]
    public void RebalancingChange_SameShapeForMorph()
    {
        var weekly = ModelAt(Defaults(), 40).Model;
        var daily = ModelAt(Defaults() with { Rebalancing = Lab10Rebalancing.Daily }, 40).Model;
        var (weeklyGeometry, weeklyLayout) = Copy(weekly.Pack());
        var (dailyGeometry, dailyLayout) = Copy(daily.Pack());

        dailyLayout[StageLayout.HedgeStepsIndex].ShouldBe(weeklyLayout[StageLayout.HedgeStepsIndex]);
        dailyLayout[StageLayout.HedgePointsPerSeriesIndex].ShouldBe(weeklyLayout[StageLayout.HedgePointsPerSeriesIndex]);
        daily.PointSteps.ShouldBe(weekly.PointSteps);
        daily.PricePoints.ShouldBe(weekly.PricePoints);
        daily.ModelValuePoints.ShouldBe(weekly.ModelValuePoints);
        daily.SpreadPoints.ShouldBe(weekly.SpreadPoints);
        (daily.PriceYMin, daily.PriceYMax, daily.SpreadYMin, daily.SpreadYMax)
            .ShouldBe((weekly.PriceYMin, weekly.PriceYMax, weekly.SpreadYMin, weekly.SpreadYMax));

        // What moves: the hedge, the delta, the dates, the selected marker.
        daily.PortfolioPoints.ShouldNotBe(weekly.PortfolioPoints);
        daily.DeltaPoints.ShouldNotBe(weekly.DeltaPoints);
        dailyLayout[StageLayout.HedgeDateCountIndex].ShouldBe(41);
        weeklyLayout[StageLayout.HedgeDateCountIndex].ShouldBe(9);
        (dailyLayout[StageLayout.HedgeRebalancingIndex], weeklyLayout[StageLayout.HedgeRebalancingIndex]).ShouldBe((0, 1));
        dailyGeometry.Length.ShouldBe(weeklyGeometry.Length + 32);
    }

    [Fact]
    public void Disabled_FlagAndNoSeries()
    {
        foreach (var parameters in new[] { Defaults() with { Volatility = 0 }, Defaults() with { Maturity = 0 } })
        {
            var (model, _, shown) = ModelAt(parameters, 0);

            shown.IsDisabled.ShouldBeTrue();
            model.IsDisabled.ShouldBeTrue();
            model.Steps.ShouldBe(0);
            model.HasSeries.ShouldBeFalse();
            model.DateSteps.ShouldBeEmpty();
            model.HasBars.ShouldBeFalse();
            model.HasMarkers.ShouldBeFalse();
            model.Bars.ShouldAllBe(bar => bar.Height == 0);
            model.SpreadPoints.ShouldAllBe(point => double.IsNaN(point.Y));
            double.IsNaN(model.ReferenceConstant).ShouldBeTrue();
            model.DisabledText(En.Lab10).ShouldBe(En.Lab10.HedgingDisabled);
            (model.Caption(En.Lab), model.ErrorCaption(En.Lab10), model.SpreadCaption(En.Lab10)).ShouldBe((null, null, null));

            var (geometry, layout) = model.Pack();
            (layout[StageLayout.HedgeFlagsIndex] & StageLayout.HedgeFlagDisabled).ShouldBe(StageLayout.HedgeFlagDisabled);
            (layout[StageLayout.HedgePointsPerSeriesIndex], layout[StageLayout.HedgeDateCountIndex]).ShouldBe((0, 0));
            Lab10HedgeChartModel.Unpack(geometry, layout).IsDisabled.ShouldBeTrue();
        }

        ModelAt(Defaults(), 10).Model.DisabledText(En.Lab10).ShouldBeNull();
    }

    [Fact]
    public void NotComputed_HasNoSeriesOrBars()
    {
        var parameters = Defaults();
        var model = Lab10HedgeChartModel.NotComputed(parameters, 30);

        model.NoData.ShouldBeTrue();
        (model.Progress, model.Prefix, model.PointCount).ShouldBe((30, 30, 0));
        model.DateSteps.ShouldBeEmpty();
        model.HasBars.ShouldBeFalse();
        model.HasMarkers.ShouldBeFalse();
        model.Bars.ShouldAllBe(bar => bar.Height == 0);
        (model.Bars[0].X0, model.Bars[39].X1).ShouldBe(Lab10HedgeTheory.For(parameters).ErrorRange);
        model.SpreadPoints.ShouldAllBe(point => double.IsNaN(point.X) && double.IsNaN(point.Y));
        double.IsNaN(model.Gap).ShouldBeTrue();

        // The axes, the strike and the reference stay; price y from S0 and K with the minimum span.
        (model.PriceYMin, model.PriceYMax).ShouldBe((95, 105));
        model.ReferenceConstant.ShouldBeGreaterThan(0);
        model.ErrorYMax.ShouldBe(Lab10HedgeChartModel.Headroom);
        model.Caption(En.Lab).ShouldBe(En.Lab.AboveLevelCaption);
        model.Pack().Layout[StageLayout.HedgeFlagsIndex].ShouldBe(StageLayout.HedgeFlagNoData | StageLayout.HedgeFlagHasCaption);
        Lab10HedgeChartModel.NotComputed(parameters, 0, caption: false).Pack().Layout[StageLayout.HedgeFlagsIndex]
            .ShouldBe(StageLayout.HedgeFlagNoData | StageLayout.HedgeFlagStepZero);

        Lab10ChartModel.NotComputed(parameters, 30).Hedge!.NoData.ShouldBeTrue();
        Lab10ChartModel.NotComputed(parameters, 30).Tab.ShouldBe(Lab10Tab.Hedging);
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10HedgeChartModel.NotComputed(parameters, 64));
        Should.Throw<ArgumentOutOfRangeException>(() => Lab10HedgeChartModel.NotComputed(parameters, -1));
    }

    [Fact]
    public void Pack_RoundTripsThroughLayoutV12KindHedge()
    {
        var parameters = Defaults() with
        {
            Type = OptionType.Put,
            Rebalancing = Lab10Rebalancing.Monthly,
            OwnHedgeVolatility = true,
            HedgeVolatility = 0.25,
            Cost = 0.002,
        };
        var (model, computation, _) = ModelAt(parameters, 45, ready: 30);
        var (geometry, layout) = Copy(model.Pack());

        layout[StageLayout.VersionIndex].ShouldBe(18);
        layout[StageLayout.KindIndex].ShouldBe(StageLayout.KindHedge);
        layout[StageLayout.HedgeStepsIndex].ShouldBe(63);
        layout[StageLayout.HedgePathsIndex].ShouldBe(20);
        layout[StageLayout.HedgeSmallPlotHeightIndex].ShouldBe(Lab10HedgeChartModel.SmallPlotViewBoxHeight);
        layout[StageLayout.HedgeFlagsIndex].ShouldBe(StageLayout.HedgeFlagCosts | StageLayout.HedgeFlagOwnVolatility);
        geometry.Length.ShouldBe(StageLayout.HedgeGeometryHeaderLength + (5 * 31) + 2 + 120 + 8);

        var back = Lab10HedgeChartModel.Unpack(geometry, layout);
        (back.Type, back.Steps, back.Paths, back.Rebalancing, back.Progress, back.Prefix)
            .ShouldBe((model.Type, model.Steps, model.Paths, model.Rebalancing, model.Progress, model.Prefix));
        (back.HasCosts, back.HasOwnVolatility, back.NoData, back.IsCompact, back.TagKind)
            .ShouldBe((true, true, false, false, StageTagKind.Provisional));
        back.PricePoints.ShouldBe(model.PricePoints);
        back.ModelValuePoints.ShouldBe(model.ModelValuePoints);
        back.PortfolioPoints.ShouldBe(model.PortfolioPoints);
        back.DeltaPoints.ShouldBe(model.DeltaPoints);
        back.DateSteps.ShouldBe(model.DateSteps);
        back.Bars.ShouldBe(model.Bars);
        back.SpreadPoints.ShouldBe(model.SpreadPoints);
        (back.PriceYMin, back.PriceYMax, back.ValueYMin, back.ValueYMax, back.ErrorXMin, back.ErrorXMax, back.ErrorYMax)
            .ShouldBe((model.PriceYMin, model.PriceYMax, model.ValueYMin, model.ValueYMax, model.ErrorXMin, model.ErrorXMax, model.ErrorYMax));
        (back.ReferenceConstant, back.SpreadYMin, back.SpreadYMax, back.Strike, back.Maturity)
            .ShouldBe((model.ReferenceConstant, model.SpreadYMin, model.SpreadYMax, model.Strike, model.Maturity));
        (back.ErrorCaption(En.Lab10), back.SpreadCaption(En.Lab10)).ShouldBe((model.ErrorCaption(En.Lab10), model.SpreadCaption(En.Lab10)));
        var (again, againLayout) = back.Pack();
        again.ToArray().ShouldBe(geometry);
        againLayout.ToArray().ShouldBe(layout);

        // Through the dispatch, and a copy packs the same.
        var dispatched = Lab10ChartModel.From(computation.Provisional(45), parameters, computation);
        dispatched.Tab.ShouldBe(Lab10Tab.Hedging);
        dispatched.TagKind.ShouldBe(StageTagKind.Provisional);
        dispatched.Pack().Geometry.ToArray().ShouldBe(geometry);
        Lab10ChartModel.Unpack(geometry, layout).Hedge!.PricePoints.ShouldBe(model.PricePoints);
        model.Copy().Pack().Geometry.ToArray().ShouldBe(geometry);

        // Anything else throws.
        var wrongVersion = (int[])layout.Clone();
        wrongVersion[StageLayout.VersionIndex] = 11;
        var wrongKind = (int[])layout.Clone();
        wrongKind[StageLayout.KindIndex] = StageLayout.KindMonteCarloPricing;
        var wrongDates = (double[])geometry.Clone();
        wrongDates[layout[StageLayout.HedgeDatesOffsetIndex] + 1] = 20;
        Should.Throw<ArgumentException>(() => Lab10HedgeChartModel.Unpack(geometry, wrongVersion));
        Should.Throw<ArgumentException>(() => Lab10HedgeChartModel.Unpack(geometry, wrongKind));
        Should.Throw<ArgumentException>(() => Lab10HedgeChartModel.Unpack(geometry[..^1], layout));
        Should.Throw<ArgumentException>(() => Lab10HedgeChartModel.Unpack(wrongDates, layout));
        Should.Throw<ArgumentException>(() => Lab10HedgeChartModel.From(
            new Lab10Run(parameters with { Tab = Lab10Tab.Price }, Seed.Default).Snapshot(1), parameters, computation));
    }

    [Fact]
    public void Compact_DrawsPriceAndValueRowsOnly()
    {
        var parameters = Defaults();
        var (model, computation, _) = ModelAt(parameters, 63, compact: true);

        model.IsCompact.ShouldBeTrue();
        model.HasSeries.ShouldBeTrue();
        model.PricePoints.Count.ShouldBe(64);
        model.HasBars.ShouldBeFalse();
        model.HasMarkers.ShouldBeFalse();
        (model.Caption(En.Lab), model.ErrorCaption(En.Lab10), model.SpreadCaption(En.Lab10), model.BelowLabel(En.Lab10), model.AboveLabel(En.Lab10)).ShouldBe((null, null, null, null, null));
        var (geometry, layout) = model.Pack();
        layout[StageLayout.HedgeSmallPlotHeightIndex].ShouldBe(0);
        Lab10HedgeChartModel.Unpack(geometry, layout).IsCompact.ShouldBeTrue();
        Lab10ChartModel.From(computation.Snapshot(63), parameters, computation, compact: true).Hedge!.IsCompact.ShouldBeTrue();
        ModelAt(parameters, 63).Model.Pack().Layout[StageLayout.HedgeSmallPlotHeightIndex].ShouldBe(Lab10HedgeChartModel.SmallPlotViewBoxHeight);
    }

    [Fact]
    public void Pack_ReusedBuffers_AllocateNothingPerFrame()
    {
        var parameters = Defaults();
        var computation = Filled(parameters, 63);
        var axes = Lab10ChartModel.AxesFor(parameters);
        var snapshots = new[] { 0, 10, 31, 50, 63 }.Select(computation.Snapshot).ToArray();
        var model = Lab10HedgeChartModel.Reusable();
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
        var (expectedGeometry, expectedLayout) = Lab10HedgeChartModel.From(snapshots[^1], parameters, computation).Pack();
        geometry.ToArray().ShouldBe(expectedGeometry.ToArray());
        layout.ToArray().ShouldBe(expectedLayout.ToArray());
        Should.Throw<InvalidOperationException>(() => Lab10HedgeChartModel.From(snapshots[0], parameters, computation)
            .Update(snapshots[0], parameters, computation, axes));
    }

    [Fact]
    public void ErrorLabelChars_ShortLabels_ReturnsMinimum()
    {
        Lab10HedgeChartModel.ErrorLabelChars(["2", "4", "5.56"]).ShouldBe(6);
    }

    [Fact]
    public void ErrorLabelChars_WiderThanMinimum_ReturnsWidest()
    {
        Lab10HedgeChartModel.ErrorLabelChars(["0", "0.005", "0.00945"]).ShouldBe(7);
    }

    [Fact]
    public void ErrorLabelChars_Empty_ReturnsMinimum()
    {
        Lab10HedgeChartModel.ErrorLabelChars([]).ShouldBe(Lab10HedgeChartModel.ErrorLabelMinChars);
    }

    [Fact]
    public void ErrorLabelMinChars_WidestEndLabelInBand_FitsMinimum()
    {
        ChartTicks.EndLabel(0.0945, false).Length.ShouldBeLessThanOrEqualTo(Lab10HedgeChartModel.ErrorLabelMinChars);
        ChartTicks.EndLabel(55555, false).Length.ShouldBeLessThanOrEqualTo(Lab10HedgeChartModel.ErrorLabelMinChars);
    }

    // The model of parameters at progress from a run filled to ready (its Steps by default): a final
    // snapshot when progress <= ready, else a provisional one.
    private static (Lab10HedgeChartModel Model, HedgeComputation Computation, Lab10HedgeSnapshot Shown) ModelAt(
        Lab10Parameters parameters, int progress, int? ready = null, Lab10Axes? axes = null, bool compact = false)
    {
        var computation = Filled(parameters, ready ?? Lab10HedgeTheory.For(parameters).Steps);
        var snapshot = progress <= computation.Ready ? computation.Snapshot(progress) : computation.Provisional(progress);
        return (Lab10HedgeChartModel.From(snapshot, parameters, computation, axes, compact), computation, snapshot.Hedge!);
    }

    private static (double[] Geometry, int[] Layout) Copy(Lab01PackedChart packed) => (packed.Geometry.ToArray(), packed.Layout.ToArray());

    // A Lab10Run behind the chart model's seam, recording the highest step path 1's accessors read.
    internal sealed class HedgeComputation(Lab10Run run) : ILab10Computation
    {
        public Lab10Run Run { get; } = run;

        public int HighestStep { get; private set; } = -1;

        public int Ready => Run.Ready;

        public int Max => Run.Max;

        public void ResetHighestStep() => HighestStep = -1;

        public void Retarget(Lab10Parameters parameters, Seed seed) => Run.Retarget(parameters, seed);

        public int Fill(int target, int maxItems) => Run.Fill(target, maxItems);

        public Lab10Snapshot Snapshot(int progress) => Run.Snapshot(progress);

        public Lab10Snapshot Provisional(int progress) => Run.Provisional(progress);

        public Estimate RunningEstimateAt(int k) => Run.MonteCarloRun!.RunningEstimateAt(k);

        public double Price(int step) => Read(step, Run.HedgeRun!.Price(step));

        public double ModelValue(int step) => Read(step, Run.HedgeRun!.ModelValue(step));

        public double Delta(Lab10Rebalancing rebalancing, int step) => Read(step, Run.HedgeRun!.Delta(rebalancing, step));

        public double Portfolio(Lab10Rebalancing rebalancing, int step) => Read(step, Run.HedgeRun!.Portfolio(rebalancing, step));

        private double Read(int step, double value)
        {
            HighestStep = Math.Max(HighestStep, step);
            return value;
        }
    }
}
