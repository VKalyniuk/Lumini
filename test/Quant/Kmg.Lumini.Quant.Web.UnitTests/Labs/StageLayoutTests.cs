using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;

namespace Kmg.Lumini.Quant.Web.UnitTests.Labs;

// The layout header shared by every kind the stage module draws (spec Q-011, Stage module).
public class StageLayoutTests
{
    [Fact]
    public void Version_IsTheStartGateVersion() => StageLayout.Version.ShouldBe(18);

    // Every kind's Pack writes the shared header - version, kind, progress, tag, prefix - at
    // StageLayout's indices, so drawTag and the version check read them without the kind.
    [Fact]
    public void Pack_EveryKind_WritesSharedHeaderAtStageLayoutIndices()
    {
        var headers = new List<(int[] Layout, int Kind, int Progress, int Prefix, StageTagKind Tag)>();

        foreach (var distribution in new[] { Lab01Distribution.Normal, Lab01Distribution.Poisson })
        {
            var parameters = Lab01Parameters.From(Lab01.Definition.Defaults().With(Lab01.DistributionId, (int)distribution));
            var model = Lab01ChartModel.From(new Lab01Run(parameters, Seed.Default).Snapshot(321), parameters.YAxis);
            var kind = distribution == Lab01Distribution.Poisson ? StageLayout.KindDiscrete : StageLayout.KindContinuous;
            headers.Add((model.Pack().Layout.ToArray(), kind, 321, 321, StageTagKind.None));
            headers.Add((model.Pack(updating: true).Layout.ToArray(), kind, 321, 321, StageTagKind.Updating));
        }

        foreach (var axis in new[] { Lab02XAxis.Log, Lab02XAxis.Linear })
        {
            var parameters = Lab02ChartModelTests.ParametersOf((Lab02.XAxisId, (int)axis));
            var computation = Lab02ChartModelTests.Filled(parameters, ready: 400);
            var complete = Lab02ChartModel.From(computation.Snapshot(400), parameters, computation);
            var provisional = Lab02ChartModel.Reusable().Update(computation.Provisional(1_000), parameters, Seed.Default, computation);
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindPaths, 400, 400, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindPaths, 400, 400, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindPaths, 1_000, 400, StageTagKind.Provisional));
        }

        headers.Add((Lab02ChartModel.NotComputed(Lab02ChartModelTests.ParametersOf(), 7).Pack().Layout.ToArray(),
            StageLayout.KindPaths, 7, 7, StageTagKind.None));

        foreach (var show in new[] { Lab03Show.Z, Lab03Show.Mean })
        {
            var parameters = Lab03ChartModelTests.ParametersOf((Lab03.ShowId, (int)show));
            var complete = Lab03ChartModel.From(Lab03ChartModelTests.SnapshotOf(parameters, 400), parameters);
            var run = Lab03Run.Unfilled(parameters, Seed.Default);
            run.Fill(250, int.MaxValue);
            var provisional = Lab03ChartModel.Reusable().Update(run.Provisional(1_000), parameters);
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindMeans, 400, 400, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindMeans, 400, 400, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindMeans, 1_000, 250, StageTagKind.Provisional));
        }

        headers.Add((Lab03ChartModel.NotComputed(Lab03ChartModelTests.ParametersOf(), 7).Pack().Layout.ToArray(),
            StageLayout.KindMeans, 7, 7, StageTagKind.None));

        foreach (var method in new[] { Lab04Method.StudentT, Lab04Method.NaiveZ })
        {
            var parameters = Lab04ChartModelTests.Small((Lab04.MethodId, (int)method));
            var computation = Lab04ChartModelTests.Filled(parameters);
            var complete = Lab04ChartModel.From(computation.Run.Snapshot(150), parameters, computation);
            var partial = Lab04ChartModelTests.Filled(parameters, ready: 60);
            var provisional = Lab04ChartModel.Reusable().Update(
                partial.Run.Provisional(120), parameters, partial, Lab04ChartModel.StackRange(parameters));
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindIntervals, 150, 150, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindIntervals, 150, 150, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindIntervals, 120, 60, StageTagKind.Provisional));
        }

        headers.Add((Lab04ChartModel.NotComputed(Lab04ChartModelTests.Small(), 7).Pack().Layout.ToArray(),
            StageLayout.KindIntervals, 7, 7, StageTagKind.None));

        foreach (var mu in new[] { 0.0, 0.4 })
        {
            var parameters = Lab05ChartModelTests.Small((Lab05.MuId, mu));
            var computation = Lab05ChartModelTests.Filled(parameters);
            var complete = Lab05ChartModel.From(computation.Run.Snapshot(150), parameters, computation);
            var partial = Lab05ChartModelTests.Filled(parameters, ready: 60);
            var provisional = Lab05ChartModel.Reusable().Update(
                partial.Run.Provisional(120), parameters, partial, Lab05ChartModel.AxesFor(parameters));
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindTests, 150, 150, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindTests, 150, 150, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindTests, 120, 60, StageTagKind.Provisional));
        }

        headers.Add((Lab05ChartModel.NotComputed(Lab05ChartModelTests.Small(), 7).Pack().Layout.ToArray(),
            StageLayout.KindTests, 7, 7, StageTagKind.None));

        foreach (var p in new[] { 0.5, 0.3 })
        {
            var parameters = Lab06ChartModelTests.Small(p);
            var computation = Lab06ChartModelTests.Filled(parameters);
            var complete = Lab06ChartModel.From(computation.Run.Snapshot(20), parameters, computation);
            var partial = Lab06ChartModelTests.Filled(parameters, ready: 8);
            var provisional = Lab06ChartModel.Reusable().Update(
                partial.Run.Provisional(15), parameters, partial, Lab06ChartModel.AxesFor(parameters), Seed.Default);
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindWalks, 20, 20, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindWalks, 20, 20, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindWalks, 15, 8, StageTagKind.Provisional));
        }

        headers.Add((Lab06ChartModel.NotComputed(Lab06ChartModelTests.Small(), 7).Pack().Layout.ToArray(),
            StageLayout.KindWalks, 7, 7, StageTagKind.None));

        foreach (var estimator in new[] { Lab07Estimator.HitOrMiss, Lab07Estimator.MeanValue })
        {
            var parameters = Lab07ChartModelTests.Small(400, estimator);
            var computation = Lab07ChartModelTests.Filled(parameters);
            var complete = Lab07ChartModel.From(computation.Run.Snapshot(150), parameters, computation);
            var partial = Lab07ChartModelTests.Filled(parameters, ready: 60);
            var provisional = Lab07ChartModel.Reusable().Update(
                partial.Run.Provisional(120), parameters, partial, Lab07ChartModel.AxesFor(parameters), new Lab07Raster(), Seed.Default, int.MaxValue);
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindMonteCarlo, 150, 150, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindMonteCarlo, 150, 150, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindMonteCarlo, 120, 60, StageTagKind.Provisional));
        }

        headers.Add((Lab07ChartModel.NotComputed(Lab07ChartModelTests.Small(), 7).Pack().Layout.ToArray(),
            StageLayout.KindMonteCarlo, 7, 7, StageTagKind.None));

        foreach (var increments in new[] { false, true })
        {
            var parameters = Lab08ChartModelTests.Small(gbm: true, incr: increments);
            var computation = Lab08ChartModelTests.Filled(parameters);
            var complete = Lab08ChartModel.From(computation.Run.Snapshot(15), parameters, computation);
            var partial = Lab08ChartModelTests.Filled(parameters, ready: 8);
            var provisional = Lab08ChartModel.Reusable().Update(
                partial.Run.Provisional(12), parameters, partial, Lab08ChartModel.AxesFor(parameters), Seed.Default);
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindBrownian, 15, 15, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindBrownian, 15, 15, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindBrownian, 12, 8, StageTagKind.Provisional));
        }

        headers.Add((Lab08ChartModel.NotComputed(Lab08ChartModelTests.Small(), 7).Pack().Layout.ToArray(),
            StageLayout.KindBrownian, 7, 7, StageTagKind.None));

        foreach (var raw in new[] { false, true })
        {
            var parameters = Lab09ChartModelTests.Defaults() with { ShowRaw = raw };
            var computation = Lab09ChartModelTests.Filled(parameters);
            var complete = Lab09ChartModel.From(computation.Run.Snapshot(15), parameters, computation);
            var partial = Lab09ChartModelTests.Filled(parameters, ready: 8);
            var provisional = Lab09ChartModel.Reusable().Update(
                partial.Run.Provisional(12), parameters, partial, Lab09ChartModel.AxesFor(parameters));
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindCapm, 15, 15, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindCapm, 15, 15, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindCapm, 12, 8, StageTagKind.Provisional));
        }

        headers.Add((Lab09ChartModel.NotComputed(Lab09ChartModelTests.Defaults(), 7).Pack().Layout.ToArray(),
            StageLayout.KindCapm, 7, 7, StageTagKind.None));

        // LAB11 has no progress: Progress and Prefix are the run's work items; a frame holding the
        // last complete surfaces is tagged Updating, never Provisional (spec Q-038, question 15).
        {
            var parameters = Lab11Parameters.From(Lab11.Definition.Defaults());
            var complete = Lab11ChartModel.From(new Lab11Run(parameters, Seed.Default).Snapshot(Lab11Grid.WorkItems), parameters);
            var run = Lab11Run.Unfilled(parameters, Seed.Default);
            run.Fill(Lab11Grid.WorkItems, 300);
            var held = Lab11ChartModel.Reusable()
                .Update(new Lab11Run(parameters, Seed.Default).Snapshot(Lab11Grid.WorkItems), parameters)
                .Update(run.Provisional(Lab11Grid.WorkItems), parameters);
            const int Items = Lab11Grid.WorkItems;
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindLocalVolatility, Items, Items, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindLocalVolatility, Items, Items, StageTagKind.Updating));
            headers.Add((held.Pack().Layout.ToArray(), StageLayout.KindLocalVolatility, Items, Items, StageTagKind.Updating));
            headers.Add((Lab11ChartModel.NotComputed(parameters).Pack().Layout.ToArray(),
                StageLayout.KindLocalVolatility, Items, Items, StageTagKind.None));
        }

        // LAB12's progress is the paths (pinned) and its prefix the Monte Carlo paths used; a model
        // drag above the preview cap draws provisional marks (spec Q-040, Stage module).
        {
            var parameters = Lab12Parameters.From(Lab12.Definition.Defaults()) with { Paths = 1_000 };
            var complete = Lab12ChartModel.From(new Lab12Run(parameters, Seed.Default).Snapshot(1_000), parameters);
            var run = Lab12Run.Unfilled(parameters, Seed.Default);
            run.Fill(300, int.MaxValue);
            var provisional = Lab12ChartModel.Reusable().Update(run.Provisional(1_000), parameters, Lab12ChartModel.AxesFor(parameters));
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindFourier, 1_000, 1_000, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindFourier, 1_000, 1_000, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindFourier, 1_000, 300, StageTagKind.Provisional));
            headers.Add((Lab12ChartModel.NotComputed(parameters).Pack().Layout.ToArray(),
                StageLayout.KindFourier, 1_000, 1_000, StageTagKind.None));
        }

        // LAB13's progress is the points shown and its prefix the points ready (spec Q-064).
        foreach (var independent in new[] { false, true })
        {
            var parameters = Lab13ChartModelTests.Defaults() with { Points = 20, ShowsIndependent = independent };
            var computation = Lab13ChartModelTests.Filled(parameters);
            var complete = Lab13ChartModel.From(computation.Run.Snapshot(15), parameters, computation);
            var partial = Lab13ChartModelTests.Filled(parameters, ready: 8);
            var provisional = Lab13ChartModel.Reusable().Update(
                partial.Run.Provisional(12), parameters, partial, Lab13ChartModel.AxesFor(parameters));
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindJoint, 15, 15, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindJoint, 15, 15, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindJoint, 12, 8, StageTagKind.Provisional));
        }

        headers.Add((Lab13ChartModel.NotComputed(Lab13ChartModelTests.Defaults(), 7).Pack().Layout.ToArray(),
            StageLayout.KindJoint, 7, 7, StageTagKind.None));

        // LAB15's progress is the run's 41 items and its prefix the items ready of the drawn
        // snapshot; a panel held during a drag is marked by its own flag, never by the stage tag
        // (spec Q-069, rule 1).
        {
            var parameters = Lab15Parameters.From(Lab15.Definition.Defaults());
            var dragged = parameters with { VolOfVol = 0.6 };
            var complete = Lab15ChartModel.From(new Lab15Run(parameters, Seed.Default).Snapshot(Lab15Run.SmileMax), parameters);
            var run = Lab15Run.Unfilled(dragged, Seed.Default);
            run.Fill(Lab15Run.SmileMaturityItemCount, int.MaxValue);
            var held = Lab15ChartModel.Reusable()
                .Update(new Lab15Run(parameters, Seed.Default).Snapshot(Lab15Run.SmileMax), parameters)
                .Update(run.Provisional(Lab15Run.SmileMax), dragged, markHeld: true);
            const int Items = Lab15Run.SmileMax;
            headers.Add((complete.Pack().Layout.ToArray(), StageLayout.KindSmile, Items, Items, StageTagKind.None));
            headers.Add((complete.Pack(updating: true).Layout.ToArray(), StageLayout.KindSmile, Items, Items, StageTagKind.Updating));
            headers.Add((held.Pack(updating: true).Layout.ToArray(), StageLayout.KindSmile, Items, Lab15Run.SmileMaturityItemCount, StageTagKind.None));
            headers.Add((Lab15ChartModel.NotComputed(parameters).Pack().Layout.ToArray(), StageLayout.KindSmile, Items, Items, StageTagKind.None));
        }

        // LAB15's Paths tab, the Heston paths kind (spec Q-070): its progress the paths at the
        // playback position, its prefix the paths drawn from, N under a preview.
        {
            var parameters = Lab15Parameters.From(Lab15.Definition.Defaults()) with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 52 };
            var computation = new Lab15RunComputation();
            computation.Retarget(parameters, Seed.Default);
            computation.Fill(30, int.MaxValue);
            var provisional = Lab15ChartModel.From(computation.Provisional(100), parameters, computation: computation);
            var partial = Lab15ChartModel.From(computation.Snapshot(30), parameters, computation: computation);
            headers.Add((partial.Pack().Layout.ToArray(), StageLayout.KindHestonPaths, 30, 30, StageTagKind.None));
            headers.Add((partial.Pack(updating: true).Layout.ToArray(), StageLayout.KindHestonPaths, 30, 30, StageTagKind.Updating));
            headers.Add((provisional.Pack().Layout.ToArray(), StageLayout.KindHestonPaths, 100, 30, StageTagKind.Provisional));
            headers.Add((Lab15ChartModel.NotComputed(parameters).Pack().Layout.ToArray(), StageLayout.KindHestonPaths, 100, 100, StageTagKind.None));
        }

        foreach (var (layout, kind, progress, prefix, tag) in headers)
        {
            layout.Length.ShouldBe(StageLayout.LayoutLength);
            layout[StageLayout.VersionIndex].ShouldBe(StageLayout.Version);
            layout[StageLayout.KindIndex].ShouldBe(kind);
            layout[StageLayout.ProgressIndex].ShouldBe(progress);
            layout[StageLayout.TagKindIndex].ShouldBe((int)tag);
            layout[StageLayout.PrefixIndex].ShouldBe(prefix);
        }

        (StageLayout.VersionIndex, StageLayout.KindIndex, StageLayout.ProgressIndex, StageLayout.TagKindIndex, StageLayout.PrefixIndex)
            .ShouldBe((0, 1, 6, 10, 11));

        // Every kind's own number, LAB08's Brownian kind the ninth (spec Q-029), LAB09's CAPM kind the
        // tenth (spec Q-031), LAB10's option value and Monte Carlo pricing kinds the eleventh and
        // twelfth (spec Q-035), its hedge kind the thirteenth (spec Q-036), LAB11's local volatility
        // kind the fourteenth (spec Q-038), LAB12's Fourier kind the fifteenth (spec Q-040) and LAB13's
        // joint kind the sixteenth (spec Q-064); the Brownian flags sit at the last index, past the
        // shared header.
        new[]
        {
            StageLayout.KindContinuous, StageLayout.KindDiscrete, StageLayout.KindPaths, StageLayout.KindMeans, StageLayout.KindIntervals,
            StageLayout.KindTests, StageLayout.KindWalks, StageLayout.KindMonteCarlo, StageLayout.KindBrownian, StageLayout.KindCapm,
            StageLayout.KindOptionValue, StageLayout.KindMonteCarloPricing, StageLayout.KindHedge, StageLayout.KindLocalVolatility,
            StageLayout.KindFourier, StageLayout.KindJoint,
        }.ShouldBe(Enumerable.Range(0, 16));
        StageLayout.BrownianFlagsIndex.ShouldBe(StageLayout.LayoutLength - 1);

        // The CAPM kind's own entries avoid the shared header ([0], [1], [6], [10], [11]) and each
        // other, inside the layout (spec Q-031, Stage module).
        int[] shared = [StageLayout.VersionIndex, StageLayout.KindIndex, StageLayout.ProgressIndex, StageLayout.TagKindIndex, StageLayout.PrefixIndex];
        int[] capm =
        [
            StageLayout.CapmPointCountIndex, StageLayout.CapmPeriodsIndex, StageLayout.CapmPointsOutsideIndex, StageLayout.CapmFlagsIndex,
            StageLayout.CapmPointsOffsetIndex, StageLayout.CapmDecompositionOffsetIndex, StageLayout.CapmSmlOffsetIndex,
            StageLayout.CapmSmallPlotHeightIndex, StageLayout.CapmSmlOutsideIndex,
        ];
        capm.ShouldBe([2, 3, 4, 5, 7, 8, 9, 12, 13]);
        capm.ShouldBeUnique();
        capm.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        StageLayout.CapmGeometryHeaderLength.ShouldBe(16);

        // The CAPM geometry header ends with SmlShift and RiskFree, the scatter lines' span (spec Q-031,
        // Open questions 21).
        StageLayout.CapmSmlShiftIndex.ShouldBe(14);
        StageLayout.CapmRiskFreeIndex.ShouldBe(StageLayout.CapmGeometryHeaderLength - 1);

        // LAB10's two kinds' own entries avoid the shared header and each other, inside the layout,
        // and their geometry headers have the decided lengths (spec Q-035, Stage module).
        int[] optionValue =
        [
            StageLayout.OptionValueCurvePointCountIndex, StageLayout.OptionValueTypeIndex, StageLayout.OptionValueCurveOffsetIndex,
            StageLayout.OptionValuePayoffOffsetIndex, StageLayout.OptionValueFlagsIndex,
        ];
        optionValue.ShouldBe([2, 3, 9, 12, 13]);
        optionValue.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        StageLayout.OptionValueGeometryHeaderLength.ShouldBe(8);
        StageLayout.OptionValueDiscountedStrikeIndex.ShouldBe(StageLayout.OptionValueGeometryHeaderLength - 1);

        int[] monteCarloPricing =
        [
            StageLayout.MonteCarloPricingTracePointCountIndex, StageLayout.MonteCarloPricingBandPointCountIndex,
            StageLayout.MonteCarloPricingMeasureIndex, StageLayout.MonteCarloPricingPathsIndex, StageLayout.MonteCarloPricingTypeIndex,
            StageLayout.MonteCarloPricingTraceOffsetIndex, StageLayout.MonteCarloPricingBandOffsetIndex,
            StageLayout.MonteCarloPricingBarsOffsetIndex, StageLayout.MonteCarloPricingDensityOffsetIndex,
            StageLayout.MonteCarloPricingHistogramPlotHeightIndex, StageLayout.MonteCarloPricingTerminalBelowIndex,
            StageLayout.MonteCarloPricingTerminalAboveIndex, StageLayout.MonteCarloPricingFlagsIndex,
        ];
        monteCarloPricing.ShouldBe([2, 3, 4, 5, 7, 8, 9, 12, 13, 14, 15, 16, 17]);
        monteCarloPricing.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        StageLayout.MonteCarloPricingGeometryHeaderLength.ShouldBe(10);
        StageLayout.MonteCarloPricingDensityYMaxIndex.ShouldBe(StageLayout.MonteCarloPricingGeometryHeaderLength - 1);

        // The hedge kind's own entries avoid the shared header and each other, inside the layout,
        // [22] left free, and its geometry header ends with the spread axis (spec Q-036, Stage module).
        int[] hedge =
        [
            StageLayout.HedgeStepsIndex, StageLayout.HedgePointsPerSeriesIndex, StageLayout.HedgeRebalancingIndex,
            StageLayout.HedgePathsIndex, StageLayout.HedgeGridOffsetIndex, StageLayout.HedgePriceOffsetIndex,
            StageLayout.HedgeModelValueOffsetIndex, StageLayout.HedgePortfolioOffsetIndex, StageLayout.HedgeDeltaOffsetIndex,
            StageLayout.HedgeDatesOffsetIndex, StageLayout.HedgeDateCountIndex, StageLayout.HedgeErrorBarsOffsetIndex,
            StageLayout.HedgeSpreadOffsetIndex, StageLayout.HedgeSmallPlotHeightIndex, StageLayout.HedgeErrorBelowIndex,
            StageLayout.HedgeErrorAboveIndex, StageLayout.HedgeTypeIndex, StageLayout.HedgeFlagsIndex,
        ];
        hedge.ShouldBe([2, 3, 4, 5, 7, 8, 9, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 23]);
        hedge.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        new[]
        {
            StageLayout.HedgeFlagNoData, StageLayout.HedgeFlagStepZero, StageLayout.HedgeFlagDisabled,
            StageLayout.HedgeFlagHasCaption, StageLayout.HedgeFlagCosts, StageLayout.HedgeFlagOwnVolatility,
        }.ShouldBe([1, 2, 4, 8, 16, 32]);
        StageLayout.HedgeGeometryHeaderLength.ShouldBe(14);
        (StageLayout.HedgeReferenceConstantIndex, StageLayout.HedgeSpreadYMinIndex).ShouldBe((11, 12));
        StageLayout.HedgeSpreadYMaxIndex.ShouldBe(StageLayout.HedgeGeometryHeaderLength - 1);

        // The local volatility kind's own entries avoid the shared header and each other, inside the
        // layout, its flags at the last index; its geometry header has the decided length, the last
        // entry reserved, and the undefined implied status lies past every Lab11CellStatus (spec
        // Q-038, Stage module). Its Pack is the chart model's (task 4).
        int[] localVolatility =
        [
            StageLayout.LocalVolatilityQuoteStrikeCountIndex, StageLayout.LocalVolatilityQuoteMaturityCountIndex,
            StageLayout.LocalVolatilitySurfaceIndex, StageLayout.LocalVolatilitySliceRowIndex,
            StageLayout.LocalVolatilityInvalidCountIndex, StageLayout.LocalVolatilitySubstitutedCountIndex,
            StageLayout.LocalVolatilityCellsOffsetIndex, StageLayout.LocalVolatilityStatusOffsetIndex,
            StageLayout.LocalVolatilitySliceOffsetIndex, StageLayout.LocalVolatilitySliceCurveOffsetIndex,
            StageLayout.LocalVolatilityScaleTickCountIndex, StageLayout.LocalVolatilityScaleTickOffsetIndex,
            StageLayout.LocalVolatilitySlicePlotHeightIndex, StageLayout.LocalVolatilityFlagsIndex,
        ];
        localVolatility.ShouldBe([2, 3, 4, 5, 7, 8, 9, 12, 13, 14, 15, 16, 17, 23]);
        localVolatility.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        StageLayout.LocalVolatilityFlagsIndex.ShouldBe(StageLayout.LayoutLength - 1);
        new[]
        {
            StageLayout.LocalVolatilityFlagNoData, StageLayout.LocalVolatilityFlagMeasureQ, StageLayout.LocalVolatilityFlagHasCaption,
            StageLayout.LocalVolatilityFlagBelowScale, StageLayout.LocalVolatilityFlagAboveScale,
        }.ShouldBe([1, 2, 4, 8, 16]);
        StageLayout.LocalVolatilityGeometryHeaderLength.ShouldBe(10);
        new[]
        {
            StageLayout.LocalVolatilityStrikeMinIndex, StageLayout.LocalVolatilityStrikeMaxIndex,
            StageLayout.LocalVolatilityMaturityMinIndex, StageLayout.LocalVolatilityMaturityMaxIndex,
            StageLayout.LocalVolatilityScaleMinIndex, StageLayout.LocalVolatilityScaleMaxIndex,
            StageLayout.LocalVolatilitySliceMaturityIndex, StageLayout.LocalVolatilitySliceYMinIndex,
            StageLayout.LocalVolatilitySliceYMaxIndex,
        }.ShouldBe(Enumerable.Range(0, StageLayout.LocalVolatilityGeometryHeaderLength - 1));
        StageLayout.LocalVolatilityStatusUndefined.ShouldBe(255);
        Enum.GetValues<Lab11CellStatus>().ShouldAllBe(status => (int)status < StageLayout.LocalVolatilityStatusUndefined);

        // The joint kind's own entries avoid the shared header and each other, inside the layout; its
        // flags are the decided bits and its geometry header has the decided length and order (spec
        // Q-064, Stage module). Its Pack is the chart model's (task 4).
        int[] joint =
        [
            StageLayout.JointPointCountIndex, StageLayout.JointSampleSizeIndex, StageLayout.JointPointsOutsideIndex,
            StageLayout.JointFlagsIndex, StageLayout.JointPointsOffsetIndex, StageLayout.JointMarginalXOffsetIndex,
            StageLayout.JointMarginalYOffsetIndex, StageLayout.JointSliceOffsetIndex, StageLayout.JointSmallPlotHeightIndex,
            StageLayout.JointMarginalBinCountIndex, StageLayout.JointSliceBinCountIndex, StageLayout.JointSliceCountIndex,
        ];
        joint.ShouldBe([2, 3, 4, 5, 7, 8, 9, 12, 13, 14, 15, 16]);
        joint.ShouldAllBe(index => index >= 0 && index < StageLayout.LayoutLength && !shared.Contains(index));
        new[]
        {
            StageLayout.JointFlagNoData, StageLayout.JointFlagIndependent, StageLayout.JointFlagEllipses,
            StageLayout.JointFlagSliceTheory, StageLayout.JointFlagHasCaption, StageLayout.JointFlagSliceEmpty,
        }.ShouldBe([1, 2, 4, 8, 16, 32]);
        StageLayout.JointGeometryHeaderLength.ShouldBe(16);
        new[]
        {
            StageLayout.JointXMinIndex, StageLayout.JointXMaxIndex, StageLayout.JointYMinIndex, StageLayout.JointYMaxIndex,
            StageLayout.JointBandLeftIndex, StageLayout.JointBandRightIndex, StageLayout.JointL11Index, StageLayout.JointL21Index,
            StageLayout.JointL22Index, StageLayout.JointSliceYMaxIndex, StageLayout.JointSliceBinMinIndex,
            StageLayout.JointSliceBinMaxIndex, StageLayout.JointMarginalXDensityMaxIndex, StageLayout.JointMarginalXHalfRangeIndex,
            StageLayout.JointMarginalYHalfRangeIndex, StageLayout.JointMarginalYDensityMaxIndex,
        }.ShouldBe(Enumerable.Range(0, StageLayout.JointGeometryHeaderLength));
        (StageLayout.JointPointStride, StageLayout.JointSliceTheoryPointCount).ShouldBe((3, 41));
    }
}
