namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// The token set the contrast tests measure (spec Q-008), resolved per theme: app.css's base
// tokens, which carry the adopted direction A "Observatory" (DEC-41). Phase 1's direction sets
// are gone with their files.
public sealed record QuantTokenSet(
    string Name,
    IReadOnlyDictionary<string, string> Light,
    IReadOnlyDictionary<string, string> Dark)
{
    public const string BaseName = "base";

    public IReadOnlyDictionary<string, string> Theme(string theme) => theme switch
    {
        "light" => Light,
        "dark" => Dark,
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, null),
    };
}

public static class QuantTokenSets
{
    public static readonly string[] Themes = ["light", "dark"];

    public static IReadOnlyList<QuantTokenSet> All { get; } =
    [
        new(QuantTokenSet.BaseName, QuantTokenSheet.App.Light, QuantTokenSheet.App.Dark),
    ];

    public static QuantTokenSet Named(string name) => All.Single(set => set.Name == name);
}
