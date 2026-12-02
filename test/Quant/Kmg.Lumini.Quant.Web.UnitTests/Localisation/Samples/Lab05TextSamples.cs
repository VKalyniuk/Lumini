using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab05Text's arguments (spec Q-060, R12): ids from LAB05's definition, both hypotheses, and snapshots from an engine run.
internal sealed class Lab05TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab05.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds = ParameterIds;

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab05Parameters NullTrue = new(0, 0, 1, 20, 0.05, 200, 20);

    private static readonly Lab05Parameters Effect = new(0, 0.5, 1, 20, 0.05, 200, 20);

    private static readonly Lab05Run Run = new(NullTrue, Seed.Default);

    private static readonly Lab05Run EffectRun = new(Effect, Seed.Default);

    public override Type Text => typeof(Lab05Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab05.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab05.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab05.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("AlphaHelper", "criticalValue", [1.96, 2.576, 0.6745]),
        new("ObservationsLimitMessage", "replicates", [200L, 1L]),
        new("ObservationsLimitMessage", "max", [100_000L, 5_000L]),
        new("ReplicatesLimitMessage", "observations", [200L, 1L]),
        new("ReplicatesLimitMessage", "max", [100_000L, 5_000L]),
        new("ProductLimitMessage", "parameterId", [Lab05.ObservationsId, Lab05.ReplicatesId]),
        new("ProductLimitMessage", "otherSize", [200L, 1L]),
        new("ProductLimitMessage", "max", [100_000L, 5_000L]),
        new("WorkWarning", "observations", [1_000L, 100_000L]),
        new("WorkWarning", "replicates", [200L, 1L]),
        new("Undefined", "reason", Reasons),
        new("FamilyUndefined", "reason", [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(20)]),
        new("ReplicatesProgress", "r", [0L, 1L, 120L]),
        new("ReplicatesProgress", "total", [200L, 1L]),
        new("RejectionRateName", "isNullTrue", [true, false]),
        new("RejectionRateTooltip", "isNullTrue", [true, false]),
        new("RejectionCounts", "rejections", [0L, 10L]),
        new("RejectionCounts", "completed", [200L, 1L]),
        new("RejectionTheoryName", "isNullTrue", [true, false]),
        new("RejectionTheoryTooltip", "isNullTrue", [true, false]),
        new("FamilyRateName", "isNullTrue", [true, false]),
        new("FamilyRateTooltip", "isNullTrue", [true, false]),
        new("FamilyCounts", "familyRejections", [0L, 10L]),
        new("FamilyCounts", "completeBlocks", [10L, 1L]),
        new("FamilyTheoryName", "isNullTrue", [true, false]),
        new("FamilyTheoryTooltip", "isNullTrue", [true, false]),
        new("Decision", "rejected", [true, false]),
        new("PValue", "p", [0.5, 0.0123, 1e-120]),
        new("PValueSpoken", "p", [0.5, 0.0123, 1e-120]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(40), Run.Snapshot(0), EffectRun.Snapshot(40)]),
        new("ReadoutAnnouncement", "replicates", [200L, 1L]),
        new("ReadoutAnnouncement", "latestRejected", [null, true, false]),
        new("StripRate", "isNullTrue", [true, false]),
        new("ChartSummary", "r", [200L, 0L, 12L]),
        new("ChartSummary", "parameters", [NullTrue, Effect]),
        new("ChartSummary", "theory", [Lab05Theory.For(NullTrue), Lab05Theory.For(Effect)]),
        new("ChartSummary", "rejections", [10L, 0L, 1L]),
        new("ChartSummary", "blocks", [10L, 0L]),
        new("ChartSummary", "familyRejections", [10L, 0L]),
        new("ChartSummary", "trueLabelBeyond", [0, -1, 1]),
        new("AboveLevelSummary", "r", [100L, 0L]),
        new("AboveLevelSummary", "parameters", [NullTrue, Effect]),
        new("AboveLevelSummary", "theory", [Lab05Theory.For(NullTrue), Lab05Theory.For(Effect)]),
        new("TrueBeyondLabel", "delta", [3.2, -4.5]),
        new("RateTickLabel", "isNullTrue", [true, false]),
        new("Beyond", "beyond", [12L, 1L]),
        new("Below", "below", [12L, 1L]),
        new("Above", "above", [12L, 1L]),
        new("LastFamilies", "shown", [20L, 1L]),
        new("LastFamilies", "completeBlocks", [49L, 21L]),
        new("AllFamilies", "completeBlocks", [10L, 1L]),
        new("NoFamilyPossible", "replicates", [10L, 1L]),
        new("NoFamilyPossible", "familySize", [20L, 50L]),
        new("NoFamilyYet", "familySize", [20L, 2L]),
    ];
}
