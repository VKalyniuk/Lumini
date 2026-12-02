using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab02Text's arguments (spec Q-060, R12): ids from LAB02's definition, every enum value, and snapshots from an engine run at the defaults.
internal sealed class Lab02TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab02.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    // ParameterSymbol answers the numeric parameters, not the choices.
    private static readonly object?[] SymbolIds =
    [
        .. Lab02.Definition.Parameters
            .Where(parameter => parameter.Id is not (Lab02.DistributionId or Lab02.XAxisId or Lab02.BandId))
            .Select(parameter => (object?)parameter.Id),
    ];

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab02Run Run = new(Lab02Parameters.From(Lab02.Definition.Defaults()), Seed.Default);

    public override Type Text => typeof(Lab02Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab02.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab02.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab02.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("Theory", "distribution", [.. Enum.GetValues<Lab02Distribution>().Cast<object?>()]),
        new("DistributionName", "distribution", [.. Enum.GetValues<Lab02Distribution>().Cast<object?>()]),
        new("XAxisName", "axis", [.. Enum.GetValues<Lab02XAxis>().Cast<object?>()]),
        new("WorkWarning", "observations", [1_000L, 100_000L]),
        new("WorkWarning", "sequences", [50L, 1L]),
        new("ObservationsProgress", "k", [0L, 1L, 2_500L]),
        new("ObservationsProgress", "n", [5_000L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(100), Run.Snapshot(0)]),
        new("ReadoutAnnouncement", "observations", [1_000L, 1L]),
        new("ChartSummary", "distribution", [.. Enum.GetValues<Lab02Distribution>().Cast<object?>()]),
        new("ChartSummary", "k", [0L, 1L, 100L]),
        new("ChartSummary", "n", [1_000L, 1L]),
        new("ChartSummary", "sequences", [5, 1]),
        new("ChartSummary", "showBand", [true, false]),
        new("ChartSummary", "sigma", [1.0, 2.5]),
        new("ChartSummary", "errorMessage", [.. Enum.GetValues<Lab02ErrorMessage>().Cast<object?>()]),
    ];
}
