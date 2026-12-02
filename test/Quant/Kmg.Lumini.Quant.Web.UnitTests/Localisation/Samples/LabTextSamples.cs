using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.UnitTests.Localisation.Samples;

// LabText's arguments (spec Q-060, R12): symbols and bounds as the labs pass them, with and without
// a unit, and every undefined reason.
internal sealed class LabTextSamples : TextSamples
{
    public override Type Text => typeof(LabText);

    public override IReadOnlyList<TextSample> Samples { get; } =
    [
        new("SetUp", "title", ["Small samples are noisy"]),
        new("VersionNotice", "linkEngineVersion", [0, 1]),
        new("VersionNotice", "currentEngineVersion", [EngineVersion.Current, 12]),
        new("RejectedNotice", "labels", [new[] { "Seed" }, new[] { "Mean μ", "Seed", "Engine version" }]),
        new("RangeMessage", "symbol", ["μ", "1 − α"]),
        new("RangeMessage", "min", [-10.0, 0.001]),
        new("RangeMessage", "max", [10.0, 12_500.0]),
        new("RangeMessage", "unit", [null, "%"]),
        new("WholeNumberMessage", "symbol", ["m", "n"]),
        new("WholeNumberMessage", "min", [1.0, 2.0]),
        new("WholeNumberMessage", "max", [200.0, 50_000.0]),
        new("NumberMessage", "symbol", ["μ", "σ"]),
        new("NumberMessage", "min", [-10.0, 0.1]),
        new("NumberMessage", "max", [10.0, 5.0]),
        new("NumberMessage", "unit", [null, "%"]),
        new("GapMessage", "lowerSymbol", ["a"]),
        new("GapMessage", "upperSymbol", ["b"]),
        new("GapMessage", "minGap", [0.01, 1.5]),
        new("AllowedRange", "min", [-10.0, 0.0]),
        new("AllowedRange", "max", [10.0, 12_500.0]),
        new("AllowedRange", "unit", [null, "%"]),
        new("ForUndefined", "reason", [new NeedsAtLeastObservations(1), new NeedsAtLeastObservations(2), new NoFiniteMean()]),
    ];
}
