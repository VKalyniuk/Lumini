using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab08Text's arguments (spec Q-060, R12): ids from LAB08's definition, plain, GBM and undefined-GBM
// parameters, and snapshots from an engine run.
internal sealed class Lab08TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab08.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
        [Lab08.InitialPriceId, Lab08.VolatilityId, Lab08.DriftId, Lab08.HorizonId, Lab08.StepsId, Lab08.PathsId];

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab08Parameters Plain = new(100, 20, 0, 1, 20, 50, false, false);

    private static readonly Lab08Parameters Gbm = new(40, 20, -5, 2, 20, 50, true, true);

    private static readonly Lab08Parameters GbmUndefined = new(0, 20, 0, 1, 20, 50, true, false);

    private static readonly Lab08Parameters OnePath = new(100, 20, 0, 1, 20, 1, true, false);

    private static readonly Lab08Run Run = new(new Lab08Parameters(100, 20, 0, 1, 20, 5, false, false), Seed.Default);

    public override Type Text => typeof(Lab08Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab08.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab08.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab08.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("WorkWarning", "steps", [10_000L, 500L]),
        new("WorkWarning", "paths", [50L, 1L]),
        new("ForUndefined", "reason", Reasons),
        new("TimeProgress", "t", [0.5, 0.0]),
        new("TimeProgress", "horizon", [1.0, 2.5]),
        new("StepOfSteps", "k", [125L, 0L]),
        new("StepOfSteps", "steps", [250L, 1L]),
        new("PathsBelowZero", "count", [125L, 0L]),
        new("PathsBelowZero", "paths", [400L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(3), Run.Snapshot(0)]),
        new("ChartSummary", "k", [10L, 0L, 1L]),
        new("ChartSummary", "parameters", [Plain, Gbm, GbmUndefined, OnePath]),
        new("ChartSummary", "mean", [101.5, -3.2]),
        new("ChartSummary", "belowZero", [3L, 0L]),
        new("AboveLevelSummary", "k", [10L, 0L]),
        new("AboveLevelSummary", "parameters", [Plain, Gbm, GbmUndefined, OnePath]),
        new("ShowingPaths", "paths", [250L, 1_000L]),
        new("Below", "below", [12L, 1L]),
        new("Above", "above", [12L, 1L]),
        new("DistributionCaption", "t", [0.5, 0.0]),
        new("DistributionCaption", "k", [10L, 0L]),
        new("DistributionCaption", "steps", [20L, 1L]),
        new("StepsProgress", "k", [0L, 1L, 120L]),
        new("StepsProgress", "total", [500L, 1L]),
    ];
}
