using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab07Text's arguments (spec Q-060, R12): ids from LAB07's definition, both estimators, and snapshots from an engine run.
internal sealed class Lab07TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab07.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    // ParameterSymbol answers the numeric parameters, not the choices.
    private static readonly object?[] SymbolIds =
    [
        .. Lab07.Definition.Parameters
            .Where(parameter => parameter.Id is not (Lab07.EstimatorId))
            .Select(parameter => (object?)parameter.Id),
    ];

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab07Parameters HitOrMiss = new(20, Lab07Estimator.HitOrMiss, 3);

    private static readonly Lab07Parameters MeanValue = new(20_000, Lab07Estimator.MeanValue, 5);

    private static readonly Lab07Run Run = new(HitOrMiss, Seed.Default);

    private static readonly Lab07Run MeanRun = new(MeanValue, Seed.Default);

    public override Type Text => typeof(Lab07Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab07.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab07.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab07.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("EstimatorName", "estimator", [.. Enum.GetValues<Lab07Estimator>().Cast<object?>()]),
        new("PointsLimitMessage", "replicates", [5L, 1L]),
        new("PointsLimitMessage", "max", [100_000L, 5_000L]),
        new("ReplicatesLimitMessage", "points", [20_000L, 1L]),
        new("ReplicatesLimitMessage", "max", [100_000L, 5_000L]),
        new("ProductLimitMessage", "parameterId", [Lab07.PointsId, Lab07.ReplicatesId]),
        new("ProductLimitMessage", "otherSize", [5L, 1L]),
        new("ProductLimitMessage", "max", [100_000L, 5_000L]),
        new("WorkWarning", "points", [1_000_000L, 20L]),
        new("WorkWarning", "replicates", [5L, 1L]),
        new("Undefined", "reason", Reasons),
        new("PointsProgress", "k", [0L, 1L, 120L]),
        new("PointsProgress", "total", [20_000L, 1L]),
        new("HitsLine", "hits", [0L, 15L]),
        new("HitsLine", "points", [20L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(10), Run.Snapshot(0), MeanRun.Snapshot(10)]),
        new("ReadoutAnnouncement", "parameters", [HitOrMiss, MeanValue]),
        new("ChartSummary", "snapshot", [Run.Snapshot(10), Run.Snapshot(0), MeanRun.Snapshot(10)]),
        new("ChartSummary", "parameters", [HitOrMiss, MeanValue]),
        new("AboveLevelSummary", "k", [120L, 0L]),
        new("AboveLevelSummary", "parameters", [HitOrMiss, MeanValue]),
        new("SquareAxisY", "estimator", [.. Enum.GetValues<Lab07Estimator>().Cast<object?>()]),
        new("Below", "below", [12L, 1L]),
        new("Above", "above", [12L, 1L]),
        new("SquareCaption", "k", [25_000L, 1_000_000L]),
        new("SquareCaption", "estimator", [.. Enum.GetValues<Lab07Estimator>().Cast<object?>()]),
        new("SpreadCaption", "replicates", [5L, 1L]),
        new("SpreadCaption", "k", [20L, 1L]),
    ];
}
