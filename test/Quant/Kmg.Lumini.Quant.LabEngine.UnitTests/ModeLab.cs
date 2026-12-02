using Kmg.Lumini.Quant.LabEngine.Parameters;

namespace Kmg.Lumini.Quant.LabEngine.UnitTests;

/// <summary>
/// A test-only definition whose progress follows its values (spec Q-032, Acceptance): under
/// <c>mode = none</c> a state has no progress, under <c>size</c> it is bounded by <c>n</c>, under
/// <c>bound</c> by <c>round(252 x)</c>, and none when <c>x = 0</c> (LAB10's hedging tab shape).
/// </summary>
internal static class ModeLab
{
    public const string ModeId = "mode";
    public const string SizeId = "n";
    public const string XId = "x";

    public const int None = 0;
    public const int Size = 1;
    public const int Bound = 2;

    public static readonly LabDefinition Definition = new(
        "MODE",
        "mode-lab",
        "item",
        null,
        [
            new ParameterDefinition(ModeId, "mode", ParameterKind.Choice, ParameterClass.Structure, 0, 2, None, ["none", "size", "bound"], null),
            new ParameterDefinition(SizeId, "n", ParameterKind.Integer, ParameterClass.Size, 1, 1_000, 10, [], new AppliesWhen(ModeId, [Size])),
            new ParameterDefinition(XId, "x", ParameterKind.Real, ParameterClass.Model, 0, 3, 1, [], null),
        ],
        [],
        [new Preset("preset-bound", new Dictionary<string, double> { [ModeId] = Bound, [XId] = 2 })],
        [
            new TryThis("try-size", new Dictionary<string, double> { [ModeId] = Size, [SizeId] = 20 }, ProgressDirective.End),
            new TryThis("try-none", new Dictionary<string, double> { [ModeId] = None }, ProgressDirective.Keep),
            new TryThis("try-flat", new Dictionary<string, double> { [ModeId] = Bound, [XId] = 0 }, ProgressDirective.Keep),
        ])
    {
        ProgressBound = static values => (int)values[ModeId] switch
        {
            Size => (int)values[SizeId],
            Bound => values[XId] == 0 ? null : (int)Math.Round(252 * values[XId]),
            _ => null,
        },
    };
}
