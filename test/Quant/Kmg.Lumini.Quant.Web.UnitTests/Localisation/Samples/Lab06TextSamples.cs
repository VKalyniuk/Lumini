using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab06Text's arguments (spec Q-060, R12): ids from LAB06's definition, fair and drifting walks, and snapshots from an engine run.
internal sealed class Lab06TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab06.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds = ParameterIds;

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab06Parameters Fair = new(0.5, 500, 50);

    private static readonly Lab06Parameters Drift = new(0.6, 500, 50);

    private static readonly Lab06Run Run = new(new Lab06Parameters(0.5, 20, 5), Seed.Default);

    public override Type Text => typeof(Lab06Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab06.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab06.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab06.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("StepsLimitMessage", "paths", [50L, 1L]),
        new("StepsLimitMessage", "max", [100_000L, 5_000L]),
        new("PathsLimitMessage", "steps", [500L, 1L]),
        new("PathsLimitMessage", "max", [100_000L, 5_000L]),
        new("ProductLimitMessage", "parameterId", [Lab06.StepsId, Lab06.PathsId]),
        new("ProductLimitMessage", "otherSize", [50L, 1L]),
        new("ProductLimitMessage", "max", [100_000L, 5_000L]),
        new("WorkWarning", "steps", [10_000L, 500L]),
        new("WorkWarning", "paths", [50L, 1L]),
        new("ForUndefined", "reason", Reasons),
        new("StepsProgress", "k", [0L, 1L, 120L]),
        new("StepsProgress", "total", [500L, 1L]),
        new("PathsAboveZero", "count", [0L, 12L]),
        new("PathsAboveZero", "paths", [50L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(10), Run.Snapshot(0)]),
        new("ChartSummary", "k", [120L, 0L, 1L]),
        new("ChartSummary", "parameters", [Fair, Drift]),
        new("ChartSummary", "theory", [Lab06Theory.For(Fair), Lab06Theory.For(Drift)]),
        new("ChartSummary", "mean", [0.324, -1.5]),
        new("ChartSummary", "aboveZero", [1L, 0L]),
        new("AboveLevelSummary", "k", [120L, 0L]),
        new("AboveLevelSummary", "parameters", [Fair, Drift]),
        new("ShowingPaths", "paths", [250L, 1_000L]),
        new("Below", "below", [12L, 1L]),
        new("Above", "above", [12L, 1L]),
        new("StepOf", "k", [120L, 0L]),
        new("StepOf", "steps", [500L, 1L]),
    ];
}
