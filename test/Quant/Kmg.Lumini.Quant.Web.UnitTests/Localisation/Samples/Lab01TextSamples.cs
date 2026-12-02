using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab01Text's arguments (spec Q-060, R12): ids from LAB01's definition, every distribution, and
// snapshots from an engine run at the defaults.
internal sealed class Lab01TextSamples : TextSamples
{
    private static readonly object?[] Distributions = [.. Enum.GetValues<Lab01Distribution>().Cast<object?>()];

    private static readonly object?[] ParameterIds = [.. Lab01.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    // ParameterSymbol answers the numeric parameters: not the distribution or the y-axis choice.
    private static readonly object?[] SymbolIds =
    [
        .. Lab01.Definition.Parameters
            .Where(parameter => parameter.Id is not (Lab01.DistributionId or Lab01.YAxisId))
            .Select(parameter => (object?)parameter.Id),
    ];

    private static readonly Lab01Run Run = new(Lab01Parameters.From(Lab01.Definition.Defaults()), Seed.Default);

    public override Type Text => typeof(Lab01Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("Theory", "distribution", Distributions),
        new("TryThisTitle", "id", [.. Lab01.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab01.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("DistributionName", "distribution", Distributions),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("PresetLabel", "id", [.. Lab01.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("ObservationsProgress", "k", [0L, 1L, 2_500L]),
        new("ObservationsProgress", "n", [5_000L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(2_500), Run.Snapshot(0)]),
        new("ReadoutAnnouncement", "sampleSize", [5_000L, 1L]),
        new("ChartSummary", "distribution", Distributions),
        new("ChartSummary", "k", [0L, 1L, 2_500L]),
        new("ChartSummary", "n", [5_000L, 1L]),
    ];
}
