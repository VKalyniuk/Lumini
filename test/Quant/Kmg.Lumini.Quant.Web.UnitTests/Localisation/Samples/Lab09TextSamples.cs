using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab09Text's arguments (spec Q-060, R12): ids from LAB09's definition, excess and raw parameters
// with and without a true alpha, every cause of a missing spread, and snapshots from an engine run.
internal sealed class Lab09TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab09.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab09.MarketMeanId, Lab09.MarketVolatilityId, Lab09.BetaId, Lab09.AlphaId,
        Lab09.IdiosyncraticVolatilityId, Lab09.RiskFreeId, Lab09.PeriodsId,
    ];

    private static readonly object?[] Reasons =
        [new NeedsAtLeastObservations(2), new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(3), new NoSpread()];

    private static readonly Lab09Parameters Excess = new(0.006, 0.045, 1.2, 0, 0.05, 0.0025, 120, false);

    private static readonly Lab09Parameters Raw = Excess with { ShowRaw = true };

    private static readonly Lab09Parameters Alpha = Excess with { Alpha = 0.005 };

    private static readonly Lab09Run Run = new(Excess with { Periods = 12 }, Seed.Default);

    public override Type Text => typeof(Lab09Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab09.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab09.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab09.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("WorkWarning", "periods", [2_000L, 0L]),
        new("ForUndefined", "reason", Reasons),
        new("ForUndefined", "noSpread", [.. Enum.GetValues<Lab09NoSpread>().Select(cause => (object?)cause)]),
        new("PeriodsProgress", "k", [6L, 0L]),
        new("PeriodsProgress", "n", [12L, 1L]),
        new("WithStandardError", "estimate", ["1.18", "0"]),
        new("WithStandardError", "standardError", ["0.09", "0"]),
        new("AlphaTest", "t", ["0.42", "-1.3"]),
        new("AlphaTest", "p", ["0.68", "0.01"]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(12), Run.Snapshot(0), Run.Snapshot(2)]),
        new("ChartSummary", "k", [12L, 0L, 1L]),
        new("ChartSummary", "parameters", [Excess, Raw, Alpha]),
        new("ChartSummary", "fittedSlope", [Run.Snapshot(12).Beta, Run.Snapshot(0).Beta]),
        new("AboveLevelSummary", "parameters", [Excess, Raw, Alpha]),
        new("RawSentence", "parameters", [Excess, Raw]),
        new("ScatterOutside", "outside", [3L, 1L]),
        new("ScatterOutside", "points", [120L, 1L]),
        new("BarRSquared", "value", ["0.4651", "—"]),
        new("SmlOutside", "outside", [2L, 1L]),
    ];
}
