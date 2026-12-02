using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab14Text's arguments (spec Q-060, R12): ids from LAB14's definition, every undefined reason and
// no-spread case, the default, the extra point with both views and the uneven noise, and snapshots
// from small engine runs: at the end, at 0 points, and at 1 point, where the fit is undefined.
internal sealed class Lab14TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab14.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab14.InterceptId, Lab14.SlopeId, Lab14.NoiseId, Lab14.HeteroskedasticityId, Lab14.PointsId,
        Lab14.TrialInterceptId, Lab14.TrialSlopeId, Lab14.ExtraXId, Lab14.ExtraYId,
    ];

    private static readonly object?[] Reasons =
        [new NeedsAtLeastObservations(2), new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(3), new NoSpread()];

    private static readonly Lab14Parameters Default = Lab14Parameters.From(Lab14.Definition.Defaults()) with { Points = 20 };

    private static readonly Lab14Parameters Extra =
        Default with { HasExtra = true, ShowSquares = true, ShowReverse = true, Heteroskedasticity = 1.5 };

    private static readonly Lab14Run Run = new(Default, Seed.Default);

    private static readonly Lab14Run ExtraRun = new(Extra, Seed.Default);

    public override Type Text => typeof(Lab14Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab14.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab14.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab14.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("WorkWarning", "points", [1_000L, 0L]),
        new("ForUndefined", "reason", Reasons),
        new("ForUndefined", "noSpread", [.. Enum.GetValues<Lab14NoSpread>().Select(noSpread => (object?)noSpread)]),
        new("PointsProgress", "k", [25L, 0L]),
        new("PointsProgress", "n", [50L, 1L]),
        new("Interval", "lower", ["0.712", "−1.05"]),
        new("Interval", "upper", ["0.934", "—"]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(20), Run.Snapshot(0), Run.Snapshot(1), ExtraRun.Snapshot(20)]),
        new("ScatterOutside", "outside", [3L, 1L]),
        new("ScatterOutside", "points", [50L, 1L]),
        new("ChartSummary", "k", [20L, 0L, 1L]),
        new("ChartSummary", "parameters", [Default, Extra]),
        new("ChartSummary", "snapshot", [Run.Snapshot(20), Run.Snapshot(0), Run.Snapshot(1), ExtraRun.Snapshot(20)]),
        new("AboveLevelSummary", "parameters", [Default, Extra]),
        new("ExtraSentence", "parameters", [Extra, Default]),
        new("ExtraSentence", "snapshot", [ExtraRun.Snapshot(20), Run.Snapshot(20), ExtraRun.Snapshot(0)]),
        new("ReverseSentence", "snapshot", [Run.Snapshot(20), Run.Snapshot(1)]),
        new("HeteroskedasticSentence", "parameters", [Extra, Default]),
    ];
}
