using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// Lab15Text's arguments (spec Q-060, R12): ids from LAB15's definition, every Try this, the
// variances at both ends of their range, the counts a caption has none, one and many of,
// maturities whose halves and quarters have more decimals, and undefined readouts; on Paths (spec
// Q-070) both tabs, the steps on and off the ladder, the work warning's numbers below and above a
// million, and Paths snapshots at 0, 1 and more than 50 paths.
internal sealed class Lab15TextSamples : TextSamples
{
    private static readonly object?[] ParameterIds = [.. Lab15.Definition.Parameters.Select(parameter => (object?)parameter.Id)];

    private static readonly object?[] SymbolIds =
    [
        Lab15.SpotId, Lab15.RateId, Lab15.InitialVarianceId, Lab15.LongRunVarianceId, Lab15.MeanReversionId,
        Lab15.VolOfVolId, Lab15.CorrelationId, Lab15.MaturityId, Lab15.CheckMoneynessId,
    ];

    private static readonly object?[] TryThisIds = [.. Lab15.Definition.TryThis.Select(item => (object?)item.Id)];

    private static readonly Lab15Parameters Default = Lab15Parameters.From(Lab15.Definition.Defaults());

    private static readonly Lab15Parameters Short = Default with { Maturity = 0.15, Rate = -0.015, Correlation = 0.6 };

    private static readonly Lab15Parameters Paths =
        Default with { Tab = Lab15Tab.Paths, Paths = 100, StepsPerYear = 12, VolOfVol = 1, MeanReversion = 1 };

    private static readonly Lab15Run PathsRun = new(Paths, new Seed(1));

    private static readonly object?[] PathsSnapshots = [PathsRun.Snapshot(100), PathsRun.Snapshot(1), PathsRun.Snapshot(0)];

    public override Type Text => typeof(Lab15Text);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("PresetLabel", "id", [.. Lab15.Definition.Presets.Select(preset => (object?)preset.Id)]),
        new("TryThisTitle", "id", TryThisIds),
        new("TryThisText", "id", TryThisIds),
        new("ParameterLabel", "parameterId", ParameterIds),
        new("ParameterSymbol", "parameterId", SymbolIds),
        new("ApproximateVolatility", "variance", [0.04, 0.0025, 0.25, 0.02]),
        new("FellerComparison", "left", ["0.16", "0.0005"]),
        new("FellerComparison", "right", ["0.09", "2.25"]),
        new("ForUndefined", "reason", [new NoImpliedVolatility(), new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2), new NoSpread()]),
        new("SharedModelLine", "parameters", [Default, Short]),
        new("MaturityLabel", "maturity", [1.0, 0.0375, 3.0]),
        new("UndefinedCaption", "count", [12L, 1L, 0L]),
        new("Summary", "parameters", [Default, Short]),
        new("Summary", "undefinedCells", [0L, 1L, 580L]),
        new("Announcement", "maturity", [1.0, 0.15]),
        new("Announcement", "atmVolatility", ["19.6 %", null]),
        new("Announcement", "skew", ["+4.1 pp", "−0.3 pp", null]),
        new("Announcement", "fellerHolds", [true, false]),
        new("Announcement", "undefinedCells", [0L, 1L, 580L]),
        new("LegendSmiles", "maturity", [1.0, 0.15, 3.0]),
        new("TabLabel", "tab", [Lab15Tab.Smile, Lab15Tab.Paths]),
        new("CheckStrikePrice", "strike", [100.0, 137.0, 5.0, 600.0]),
        new("StepsRungName", "stepsPerYear", [252, 12, 52, 126, 504, 100]),
        new("PathsWorkWarning", "paths", [1_000L, 20_000L, 100L]),
        new("PathsWorkWarning", "stepCount", [252L, 1_512L, 1L]),
        new("PathsProgress", "k", [12_345L, 0L, 1L]),
        new("PathsProgress", "n", [20_000L, 100L]),
        new("QuadratureBound", "bound", ["0.0001", "1.2e-7"]),
        new("Below", "below", [3L, 0L, 12_345L]),
        new("Above", "above", [3L, 0L, 12_345L]),
        new("PathsSummary", "parameters", [Paths, Short]),
        new("PathsSummary", "snapshot", PathsSnapshots),
        new("PathsSummary", "drawnZeroCount", [0L, 1L, 50L]),
        new("PathsAboveLevelSummary", "parameters", [Paths, Short]),
        new("PathsAboveLevelSummary", "theory", [Lab15Theory.For(Paths), Lab15Theory.For(Short)]),
        new("PathsAnnouncement", "snapshot", PathsSnapshots),
        new("PathsAnnouncement", "parameters", [Paths, Short]),
    ];
}
