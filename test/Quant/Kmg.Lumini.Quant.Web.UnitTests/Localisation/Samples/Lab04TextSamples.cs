using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab04Text's arguments (spec Q-060, R12): ids from LAB04's definition, every enum value, and snapshots from an engine run at the defaults.
internal sealed class Lab04TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab04.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    // ParameterSymbol answers the numeric parameters, not the choices.
    private static readonly object?[] SymbolIds =
    [
        .. Lab04.Definition.Parameters
            .Where(parameter => parameter.Id is not (Lab04.MethodId))
            .Select(parameter => (object?)parameter.Id),
    ];

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab04Run Run = new(Lab04Parameters.From(Lab04.Definition.Defaults()), Seed.Default);

    private static readonly object?[] Methods = [.. Enum.GetValues<Lab04Method>().Cast<object?>()];

    public override Type Text => typeof(Lab04Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab04.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab04.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab04.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("MethodName", "method", Methods),
        new("MethodHelper", "method", Methods),
        new("WorkWarning", "observations", [1_000L, 100_000L]),
        new("WorkWarning", "replicates", [200L, 1L]),
        new("Undefined", "reason", Reasons),
        new("ChartSummary", "r", [120L, 0L, 1L]),
        new("ChartSummary", "replicates", [200L, 1L]),
        new("ChartSummary", "observations", [30L, 2L]),
        new("ChartSummary", "confidence", [0.95, 0.9, 0.99]),
        new("ChartSummary", "method", Methods),
        new("ChartSummary", "covered", [0L, 114L]),
        new("ChartSummary", "coverage", [0.95, 0.0, 1.0]),
        new("AboveLevelSummary", "r", [120L, 0L, 1L]),
        new("AboveLevelSummary", "replicates", [200L, 1L]),
        new("AboveLevelSummary", "observations", [30L, 2L]),
        new("AboveLevelSummary", "confidence", [0.95, 0.9, 0.99]),
        new("AboveLevelSummary", "method", Methods),
        new("AboveLevelSummary", "coverage", [0.95, 0.0, 1.0]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(120), Run.Snapshot(0)]),
        new("ReadoutAnnouncement", "replicates", [200L, 1L]),
        new("ReplicatesProgress", "r", [0L, 1L, 120L]),
        new("ReplicatesProgress", "total", [200L, 1L]),
        new("CoverageCounts", "covered", [0L, 114L]),
        new("CoverageCounts", "completed", [120L, 1L]),
        new("TheoreticalCoverageTooltip", "method", Methods),
        new("SubsetNote", "completed", [101L, 1_200L]),
    ];
}
