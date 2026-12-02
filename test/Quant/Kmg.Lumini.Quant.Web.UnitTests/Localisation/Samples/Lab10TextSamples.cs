using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab10Text's arguments (spec Q-060, R12): ids from LAB10's definition, every tab, measure, option
// type and rebalancing, Price, Monte Carlo and Hedging parameters (also expired, without volatility,
// with a cost and with one path), and pricing and snapshots from engine runs with few paths.
internal sealed class Lab10TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab10.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab10.SpotId, Lab10.StrikeId, Lab10.MaturityId, Lab10.RateId, Lab10.VolatilityId, Lab10.DriftId,
        Lab10.PathsId, Lab10.HedgePathsId, Lab10.HedgeVolatilityId, Lab10.CostId,
    ];

    private static readonly object?[] Reasons =
    [
        new NoTimeOrVolatility(), new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2), new NoSpread(),
    ];

    private static readonly object?[] Tabs = [.. Enum.GetValues<Lab10Tab>().Select(tab => (object?)tab)];

    private static readonly object?[] Measures = [Lab10Measure.Q, Lab10Measure.P];

    private static readonly Lab10Parameters Price = Lab10Parameters.From(Lab10.Definition.Defaults());

    private static readonly Lab10Parameters Expired = Price with { Maturity = 0 };

    private static readonly Lab10Parameters NoVolatility = Price with { Volatility = 0 };

    private static readonly Lab10Parameters Put = Price with { Type = OptionType.Put };

    private static readonly Lab10Parameters MonteCarloQ = Price with { Tab = Lab10Tab.MonteCarlo, Paths = 50, Measure = Lab10Measure.Q };

    private static readonly Lab10Parameters MonteCarloP = MonteCarloQ with { Measure = Lab10Measure.P };

    private static readonly Lab10Parameters Hedging = Price with { Tab = Lab10Tab.Hedging, HedgePaths = 2 };

    private static readonly Lab10Parameters HedgingCost =
        Hedging with { Cost = 0.005, Rebalancing = Lab10Rebalancing.Weekly, OwnHedgeVolatility = true, HedgeVolatility = 0.3, Type = OptionType.Put };

    private static readonly Lab10Parameters HedgingOnePath = Hedging with { HedgePaths = 1 };

    private static readonly Lab10Parameters HedgingDisabled = Hedging with { Maturity = 0 };

    private static readonly Lab10MonteCarloRun MonteCarloRun = new(MonteCarloQ, Seed.Default);

    private static readonly Lab10MonteCarloRun MonteCarloRunP = new(MonteCarloP, Seed.Default);

    private static readonly Lab10HedgeRun HedgeRun = new(Hedging, Seed.Default);

    private static readonly Lab10HedgeSnapshot HedgeEnd = HedgeRun.Snapshot(HedgeRun.Steps);

    public override Type Text => typeof(Lab10Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("TabLabel", "tab", Tabs),
        new("WhatYouSee", "tab", Tabs),
        new("PresetLabel", "id", [.. Lab10.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab10.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab10.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("RebalancingLabel", "rebalancing", [.. Enum.GetValues<Lab10Rebalancing>().Select(value => (object?)value)]),
        new("OptionLabel", "type", [OptionType.Call, OptionType.Put]),
        new("MeasureLabel", "measure", Measures),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("WorkWarning", "paths", [200_000L, 0L]),
        new("HedgeWorkWarning", "paths", [100L, 0L]),
        new("HedgeWorkWarning", "steps", [252L, 0L]),
        new("PathsProgress", "k", [120L, 0L]),
        new("PathsProgress", "n", [500L, 1L]),
        new("ForUndefined", "reason", Reasons),
        new("ThetaPerCalendarDay", "thetaPerDay", ["-0.0123", "0"]),
        new("ParityDifference", "difference", ["0", "0.0001"]),
        new("StandardErrors", "z", ["1.5", "-0.2"]),
        new("StepsProgress", "k", [0L, 1L, 120L]),
        new("StepsProgress", "total", [500L, 1L]),
        new("TimeProgress", "t", [0.5, 0.0]),
        new("TimeProgress", "maturity", [1.0, 2.5]),
        new("StepOfSteps", "k", [126L, 0L]),
        new("StepOfSteps", "steps", [252L, 1L]),
        new("Below", "below", [12L, 1L]),
        new("Above", "above", [12L, 1L]),
        new("HedgeErrorCaption", "atMaturity", [false, true]),
        new("HedgeErrorCaption", "t", [0.5, 0.0]),
        new("SpreadCaption", "k", [0, 5, 252]),
        new("SpreadCaption", "steps", [252, 1]),
        new("SpreadCaption", "paths", [50, 1]),
        new("SpreadCaption", "t", [0.5, 0.0]),
        new("ConvergenceChartLabel", "measure", Measures),
        new("DistributionChartLabel", "measure", Measures),
        new("MonteCarloCanvasLabel", "measure", Measures),
        new("MonteCarloReadoutCaption", "measure", Measures),
        new("PriceSummary", "parameters", [Price, Expired, NoVolatility, Put]),
        new("PriceSummary", "pricing", [Lab10Pricing.For(Price), Lab10Pricing.For(Expired), Lab10Pricing.For(NoVolatility)]),
        new("MonteCarloSummary", "parameters", [MonteCarloQ, MonteCarloP, MonteCarloQ with { Volatility = 0 }]),
        new("MonteCarloSummary", "snapshot", [MonteCarloRun.Snapshot(20), MonteCarloRun.Snapshot(0), MonteCarloRunP.Snapshot(20)]),
        new("MonteCarloAboveLevelSummary", "parameters", [MonteCarloQ, MonteCarloP]),
        new("PriceAnnouncement", "pricing", [Lab10Pricing.For(Price), Lab10Pricing.For(Expired)]),
        new("PriceAnnouncement", "lead", [false, true]),
        new("MonteCarloAnnouncement", "snapshot", [MonteCarloRun.Snapshot(20), MonteCarloRun.Snapshot(0)]),
        new("MonteCarloAnnouncement", "measure", Measures),
        new("MonteCarloAnnouncement", "paths", [50, 1]),
        new("MonteCarloAnnouncement", "lead", [false, true]),
        new("HedgingSummary", "parameters", [Hedging, HedgingCost, HedgingOnePath]),
        new("HedgingSummary", "snapshot", [HedgeRun.Snapshot(10), HedgeRun.Snapshot(0), HedgeEnd]),
        new("HedgingSummary", "price", [100.0, double.NaN]),
        new("HedgingSummary", "portfolio", [101.2, double.NaN]),
        new("HedgingSummary", "modelValue", [101.0, double.NaN]),
        new("HedgingAboveLevelSummary", "parameters", [Hedging, HedgingCost, HedgingOnePath, HedgingDisabled]),
        new("HedgingAnnouncement", "parameters", [Hedging, HedgingCost, HedgingOnePath]),
        new("HedgingAnnouncement", "snapshot", [HedgeRun.Snapshot(10), HedgeRun.Snapshot(0), HedgeEnd]),
        new("HedgingAnnouncement", "lead", [false, true]),
    ];
}
