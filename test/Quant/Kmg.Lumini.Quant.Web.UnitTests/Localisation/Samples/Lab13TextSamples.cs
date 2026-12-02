using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab13Text's arguments (spec Q-060, R12): ids from LAB13's definition, every family, every
// undefined reason in and outside the slice, both matrices in both columns, slice centres, normal,
// independent and parabola parameters, and snapshots from an engine run.
internal sealed class Lab13TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab13.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab13.CorrelationId, Lab13.ScaleXId, Lab13.ScaleYId, Lab13.PointsId, Lab13.SliceCentreId,
    ];

    private static readonly object?[] Reasons =
        [new NeedsAtLeastObservations(2), new NeedsAtLeastObservations(1), new SingularCovariance(), new NoSpread()];

    private static readonly Lab13Parameters Normal = new(Lab13Family.Normal, 0.6, 1, 1, 20, 1, false, true);

    private static readonly Lab13Parameters Independent = Normal with { ShowsIndependent = true, ShowsEllipses = false };

    private static readonly Lab13Parameters Parabola = Normal with { Family = Lab13Family.Parabola, ScaleX = 2 };

    private static readonly Lab13Run Run = new(Normal, Seed.Default);

    private static readonly Lab13Run ParabolaRun = new(Parabola, Seed.Default);

    public override Type Text => typeof(Lab13Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab13.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab13.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab13.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("FamilyLabel", "family", [.. Enum.GetValues<Lab13Family>().Select(family => (object?)family)]),
        new("ForUndefined", "reason", Reasons),
        new("ForUndefined", "inSlice", [false, true]),
        new("MatrixEntryName", "theory", [false, true]),
        new("MatrixEntryName", "matrix", [Lab13Text.CovarianceMatrixSymbol, Lab13Text.CholeskyFactorSymbol]),
        new("MatrixEntryName", "row", [1, 2]),
        new("MatrixEntryName", "column", [2, 1]),
        new("MatrixEntryName", "value", ["0.600", "—"]),
        new("ScatterOutside", "outside", [3L, 1L]),
        new("ScatterOutside", "points", [500L, 1L]),
        new("SliceHeading", "centre", [1.0, -2.5, 0.0]),
        new("WorkWarning", "points", [10_000L, 0L]),
        new("PointsProgress", "k", [250L, 0L]),
        new("PointsProgress", "n", [500L, 1L]),
        new("ReadoutAnnouncement", "snapshot", [Run.Snapshot(20), Run.Snapshot(0), ParabolaRun.Snapshot(20)]),
        new("ReadoutAnnouncement", "points", [20L, 1L]),
        new("FamilyInProse", "family", [.. Enum.GetValues<Lab13Family>().Select(family => (object?)family)]),
        new("ChartSummary", "k", [20L, 0L, 1L]),
        new("ChartSummary", "parameters", [Normal, Independent, Parabola]),
        new("ChartSummary", "correlation", [Run.Snapshot(20).Correlation, Run.Snapshot(0).Correlation]),
        new("ChartSummary", "sliceCount", [5L, 0L, 1L]),
        new("AboveLevelSummary", "parameters", [Normal, Independent, Parabola]),
        new("EllipsesSentence", "parameters", [Normal, Independent]),
        new("IndependentSentence", "parameters", [Independent, Normal]),
    ];
}
