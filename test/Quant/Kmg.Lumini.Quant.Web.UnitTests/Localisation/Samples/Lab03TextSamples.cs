using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab03Text's arguments (spec Q-060, R12): ids from LAB03's definition, every enum value, and snapshots from an engine run at the defaults.
internal sealed class Lab03TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab03.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    // ParameterSymbol answers the numeric parameters, not the choices.
    private static readonly object?[] SymbolIds =
    [
        .. Lab03.Definition.Parameters
            .Where(parameter => parameter.Id is not (Lab03.DistributionId or Lab03.ShowId))
            .Select(parameter => (object?)parameter.Id),
    ];

    private static readonly object?[] Reasons = [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2)];

    private static readonly Lab03Run Run = new(Lab03Parameters.From(Lab03.Definition.Defaults()), Seed.Default);

    private static readonly object?[] Shows = [.. Enum.GetValues<Lab03Show>().Cast<object?>()];

    public override Type Text => typeof(Lab03Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab03.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab03.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab03.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("DistributionName", "distribution", [.. Enum.GetValues<Lab03Distribution>().Cast<object?>()]),
        new("ShowName", "show", Shows),
        new("ObservationsLimitMessage", "replicates", [200L, 1L]),
        new("ObservationsLimitMessage", "max", [100_000L, 5_000L]),
        new("ReplicatesLimitMessage", "observations", [200L, 1L]),
        new("ReplicatesLimitMessage", "max", [100_000L, 5_000L]),
        new("ProductLimitMessage", "parameterId", [Lab03.ObservationsId, Lab03.ReplicatesId]),
        new("ProductLimitMessage", "otherSize", [200L, 1L]),
        new("ProductLimitMessage", "max", [100_000L, 5_000L]),
        new("WorkWarning", "observations", [1_000L, 100_000L]),
        new("WorkWarning", "replicates", [200L, 1L]),
        new("Undefined", "reason", [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2), new NoSpread()]),
        new("LegendBars", "show", Shows),
        new("LegendCurve", "show", Shows),
        new("LegendSource", "isDiscrete", [false, true]),
        new("HistogramChartLabel", "show", Shows),
        new("SourceChartLabel", "isDiscrete", [false, true]),
        new("ChartSummary", "distribution", [.. Enum.GetValues<Lab03Distribution>().Cast<object?>()]),
        new("ChartSummary", "r", [0L, 40L]),
        new("ChartSummary", "replicates", [200L, 1L]),
        new("ChartSummary", "n", [30L, 1L]),
        new("ChartSummary", "show", Shows),
        new("StripStandardDeviation", "show", Shows),
        new("StripSkewness", "show", Shows),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(40), Run.Snapshot(0)]),
        new("ReadoutAnnouncement", "replicates", [200L, 1L]),
        new("ReadoutAnnouncement", "show", Shows),
        new("ReplicatesProgress", "r", [0L, 1L, 120L]),
        new("ReplicatesProgress", "total", [200L, 1L]),
        new("HistogramAxisX", "show", Shows),
        new("SourceAxisY", "isDiscrete", [false, true]),
    ];
}
