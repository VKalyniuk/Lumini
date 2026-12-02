using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab12Text's arguments (spec Q-060, R12): ids from LAB12's definition, every quadrature and
// interpolation, timings across every unit, the counts a caption has one and many of, and the
// spoken values the stage frame passes in.
internal sealed class Lab12TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab12.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab12.SpotId, Lab12.RateId, Lab12.VolatilityId, Lab12.MaturityId, Lab12.GridExponentId,
        Lab12.FrequencyStepId, Lab12.DampingId, Lab12.IntegrandStrikeId,
    ];

    private static readonly object?[] Reasons =
        [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2), new NonFiniteGridPrice()];

    private static readonly Lab12Parameters Plain = Lab12Parameters.From(Lab12.Definition.Defaults());

    private static readonly Lab12Parameters OneYear = Plain with { Maturity = 1 };

    private static readonly Lab12Parameters TwoYears = Plain with { Maturity = 2 };

    public override Type Text => typeof(Lab12Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab12.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", [.. Lab12.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("TryThisText", "id", [.. Lab12.Definition.TryThis.Select(tryThis => (object?)tryThis.Id)]),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("QuadratureLabel", "quadrature", [.. Enum.GetValues<Lab12Quadrature>().Select(value => (object?)value)]),
        new("InterpolationLabel", "interpolation", [.. Enum.GetValues<Lab12Interpolation>().Select(value => (object?)value)]),
        new("IntegrandStrikePrice", "strike", [100.0, 1.25]),
        new("WorkWarning", "paths", [200_000L, 0L]),
        new("GridWarning", "gridSize", [65_536L, 1_024L]),
        new("MaxNodeErrorStrikes", "strikes", [120L, 1L]),
        new("AtKStar", "strike", [100.0, 1.25]),
        new("MonteCarloValue", "price", ["10.45", "0"]),
        new("MonteCarloValue", "halfWidth", ["0.08", "0"]),
        new("FftWholeStrip", "gridSize", [4_096L, 64L]),
        new("TimingValue", "nanoseconds", [123.0, 0.4, 1_230.0, 456_700.0, 12_400_000.0, 1_500_000_000.0, 999_700.0]),
        new("TimingValueSpoken", "nanoseconds", [123.0, 0.4, 1_230.0, 456_700.0, 12_400_000.0, 1_500_000_000.0, 999_700.0]),
        new("ForUndefined", "reason", Reasons),
        new("StrikeRange", "low", ["50", "0.5"]),
        new("StrikeRange", "high", ["200", "2"]),
        new("SharedModelLine", "parameters", [Plain, OneYear, TwoYears]),
        new("NodeSubsetCaption", "drawn", [241L, 1L]),
        new("NodeSubsetCaption", "count", [600L, 2L]),
        new("OffChartCaption", "count", [12L, 1L]),
        new("FloorCaption", "count", [12L, 1L, 0L]),
        new("IntegrandHeading", "strike", [100.0, 1.25]),
        new("TruncationBeyond", "truncation", [4_096.0, 25.5]),
        new("Summary", "parameters", [Plain, OneYear, TwoYears]),
        new("Summary", "gridStrikes", [120L, 1L]),
        new("Summary", "drawnNodes", [120L, 1L]),
        new("Summary", "largestError", ["1.2e-4", "—"]),
        new("AboveLevelSummary", "parameters", [Plain, OneYear, TwoYears]),
        new("AboveLevelSummary", "gridStrikes", [120L, 1L]),
        new("AboveLevelSummary", "drawnNodes", [120L, 1L]),
        new("AboveLevelSummary", "largestError", ["1.2e-4", "—"]),
        new("Announcement", "largestError", ["1.2e-4", "—"]),
        new("Announcement", "strike", [100.0, 1.25]),
        new("Announcement", "fft", ["10.45", "—"]),
        new("Announcement", "formula", ["10.45", "—"]),
        new("Announcement", "monteCarlo", ["10.5", "—"]),
        new("Announcement", "halfWidth", ["0.08", "—"]),
    ];
}
