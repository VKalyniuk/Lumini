using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab11Text's arguments (spec Q-060, R12): ids from LAB11's definition, every surface and every invalid
// cell status, parameters with and without quote noise and smoothing, and the spoken values the stage
// frame passes in.
internal sealed class Lab11TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab11.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab11.BaseVolatilityId, Lab11.SkewId, Lab11.CurvatureId, Lab11.TermSlopeId, Lab11.NoiseId,
        Lab11.SmoothingId, Lab11.SliceMaturityId,
    ];

    private static readonly object?[] Surfaces = [.. Enum.GetValues<Lab11Surface>().Select(surface => (object?)surface)];

    private static readonly object?[] InvalidStatuses =
        [.. Enum.GetValues<Lab11CellStatus>().Where(status => status != Lab11CellStatus.Valid).Select(status => (object?)status)];

    private static readonly Lab11Parameters Plain = Lab11Parameters.From(Lab11.Definition.Defaults());

    private static readonly Lab11Parameters Noisy = Plain with { Noise = 0.02, Smoothing = 3, Surface = Lab11Surface.Error };

    public override Type Text => typeof(Lab11Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab11.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab11.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab11.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("SurfaceLabel", "surface", Surfaces),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("InvalidCellsValue", "invalid", [120L, 0L, 1L]),
        new("InvalidCellsOnEdge", "edge", [40L, 1L]),
        new("LargestErrorValue", "error", ["0.42", "—"]),
        new("AtTheMoneyGroup", "sliceMaturity", [1.0, 0.25]),
        new("CellsSubstituted", "substituted", [12L, 1L]),
        new("ForUndefined", "reason", [new NoValidCell()]),
        new("Invalid", "status", InvalidStatuses),
        new("InvalidReason", "status", InvalidStatuses),
        new("SurfaceHeading", "surface", Surfaces),
        new("ScaleTitle", "surface", Surfaces),
        new("AtMost", "value", ["5", "0.25"]),
        new("AtLeast", "value", ["95", "250"]),
        new("Caption", "surface", Surfaces),
        new("Caption", "count", [12L, 1L]),
        new("Marker", "sliceMaturity", [1.0, 0.25]),
        new("TooltipValueTemplate", "surface", Surfaces),
        new("SliceHeading", "sliceMaturity", [1.0, 0.25]),
        new("Violations", "count", [0L, 1L, 5L]),
        new("Summary", "parameters", [Plain, Noisy, Plain with { Surface = Lab11Surface.Price }]),
        new("Summary", "invalidCount", [120L, 0L, 1L]),
        new("Announcement", "invalidCount", [120L, 0L, 1L]),
        new("Announcement", "largestError", ["0.42 %", "—"]),
        new("Announcement", "sliceMaturity", [1.0, 0.25]),
        new("Announcement", "trueLocal", ["20.5 %", "—"]),
        new("Announcement", "implied", ["20.1 %", "Undefined"]),
        new("Announcement", "recovered", ["20.3 %", "—"]),
        new("Announcement", "violations", [0L, 1L, 5L]),
    ];
}
