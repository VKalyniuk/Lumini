using System.Globalization;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// The shape of the token set (spec Q-008, Acceptance), app.css with the adopted direction A
// (DEC-41): the no-script dark block is a copy of the scripted one, no type size falls below the legibility
// floor, and the light theme has no glow (DS-03), so the stage module needs no theme branch.
public partial class TokenSetTests
{
    private const double RemPx = 16.0;
    private const double MinimumTypeRem = 0.75;

    // The glow tokens the spec names (Q-008, Contracts, Phase 1).
    private static readonly string[] GlowTokens =
    [
        "--quant-glow-line-blur",
        "--quant-glow-line-alpha",
        "--quant-glow-marker-blur",
        "--quant-glow-marker-alpha",
        "--quant-glow-bar-edge",
    ];

    private static readonly string[] TypeScale =
    [
        "--quant-text-caption",
        "--quant-text-label",
        "--quant-text-body",
        "--quant-text-readout",
        "--quant-text-readout-compact",
        "--quant-text-title",
    ];

    public static TheoryData<string, string> LightGlowTokens()
    {
        var data = new TheoryData<string, string>();
        foreach (var set in QuantTokenSets.All)
        {
            var names = GlowTokens
                .Concat(set.Light.Keys.Where(name => name.StartsWith("--quant-glow-", StringComparison.Ordinal)))
                .Distinct(StringComparer.Ordinal);
            foreach (var name in names)
            {
                data.Add(set.Name, name);
            }
        }

        return data;
    }

    [Fact]
    public void DarkFallbackBlock_EqualsDarkThemeBlock()
    {
        var fallback = QuantTokenSheet.App.Block(QuantTokenSheet.DarkFallback);
        var scripted = QuantTokenSheet.App.Block(QuantTokenSheet.DarkTheme);

        scripted.ShouldNotBeEmpty();
        fallback.OrderBy(token => token.Key, StringComparer.Ordinal)
            .ShouldBe(scripted.OrderBy(token => token.Key, StringComparer.Ordinal));
    }

    [Fact]
    public void TypeScale_NoTokenBelow0_75rem()
    {
        var sheet = QuantTokenSheet.App;
        var resolved = QuantTokenSets.Named(QuantTokenSet.BaseName);
        foreach (var name in TypeScale)
        {
            resolved.Light.ShouldContainKey(name);
        }

        // Every type size in every block, so an override (a theme block) is held to it too.
        var sizes = sheet.Selectors
            .SelectMany(selector => sheet.Block(selector).Select(token => (selector, token.Key, token.Value)))
            .Where(token => TypeScale.Contains(token.Key)
                || (token.Key.StartsWith("--quant-text-", StringComparison.Ordinal) && IsLength(token.Value)))
            .ToList();

        sizes.ShouldNotBeEmpty();
        foreach (var (selector, name, value) in sizes)
        {
            ToRem(value).ShouldBeGreaterThanOrEqualTo(MinimumTypeRem, $"{name}: {value} in {selector}");
        }
    }

    // The compact readout of the full Readouts card below 768 px (DEC-43) is a step below
    // readout, in both themes of the base set; its value is a Default, so it is not pinned.
    [Fact]
    public void ReadoutCompact_BaseSet_SmallerThanReadout()
    {
        var set = QuantTokenSets.Named(QuantTokenSet.BaseName);
        foreach (var (theme, tokens) in new[] { ("light", set.Light), ("dark", set.Dark) })
        {
            tokens.ShouldContainKey("--quant-text-readout-compact");
            tokens.ShouldContainKey("--quant-text-readout");
            ToRem(tokens["--quant-text-readout-compact"]).ShouldBeLessThan(
                ToRem(tokens["--quant-text-readout"]),
                $"readout-compact {tokens["--quant-text-readout-compact"]} vs readout {tokens["--quant-text-readout"]} ({theme})");
        }
    }

    // The LAB02 band's fill alpha of the theory role (spec Q-011, DEC-51): 0.12 light, 0.14 dark.
    [Fact]
    public void BandFillAlpha_BaseSet_IsDec51PerTheme()
    {
        var set = QuantTokenSets.Named(QuantTokenSet.BaseName);

        set.Light.ShouldContainKey("--quant-band-fill-alpha");
        set.Dark.ShouldContainKey("--quant-band-fill-alpha");
        LeadingNumber(set.Light["--quant-band-fill-alpha"]).ShouldBe(0.12);
        LeadingNumber(set.Dark["--quant-band-fill-alpha"]).ShouldBe(0.14);
    }

    [Theory]
    [MemberData(nameof(LightGlowTokens))]
    public void GlowTokens_LightTheme_AreZero(string set, string name)
    {
        var light = QuantTokenSets.Named(set).Light;

        light.ShouldContainKey(name);
        LeadingNumber(light[name]).ShouldBe(0.0, $"{name}: {light[name]} ({set} set)");
    }

    private static bool IsLength(string value) => LengthPattern().IsMatch(value);

    private static double ToRem(string value)
    {
        var match = LengthPattern().Match(value);
        match.Success.ShouldBeTrue($"'{value}' is not a rem or px length");

        var number = double.Parse(match.Groups["number"].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
        return match.Groups["unit"].Value == "px" ? number / RemPx : number;
    }

    private static double LeadingNumber(string value)
    {
        var match = NumberPattern().Match(value);
        match.Success.ShouldBeTrue($"'{value}' is not a number");
        return double.Parse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"^(?<number>\d*\.?\d+)(?<unit>rem|px)$")]
    private static partial Regex LengthPattern();

    [GeneratedRegex(@"^-?\d*\.?\d+")]
    private static partial Regex NumberPattern();
}
