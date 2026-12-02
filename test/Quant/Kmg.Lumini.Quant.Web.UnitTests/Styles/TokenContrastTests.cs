namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// A11Y-01 over the design tokens as the stylesheets declare them (spec Q-008, sign-off criteria):
// text and muted text on bg and surface >= 4.5:1; every data role on the stage background
// (surface) >= 3:1; the focus ring (theory) and the control boundary (DEC-38) >= 3:1 on bg and
// surface; the stage tag's warning text on its surface pill >= 4.5:1 (spec Q-009, DEC-44). The
// adopted set (DEC-41) in both themes, as the script resolves them. A translucent colour is
// composited over its background before the ratio.
public class TokenContrastTests(ITestOutputHelper output)
{
    public const string ControlBoundary = "--quant-control-boundary";
    public const string FocusRing = "--quant-theory";

    private static readonly string[] Backgrounds = ["--quant-bg", "--quant-surface"];
    private const string Stage = "--quant-surface";

    private static readonly string[] TextRoles = ["--quant-text", "--quant-text-muted"];

    private static readonly string[] DataRoles =
    [
        "--quant-empirical",
        "--quant-theory",
        "--quant-highlight",
        "--quant-positive",
        "--quant-negative",
        "--quant-warning",
    ];

    // The stage tag (spec Q-009, DEC-44): warning text on a surface pill, read as text.
    public static TheoryData<string, string, string, string> TagPairs() => Pairs(_ => ["--quant-warning"], [Stage]);

    public static TheoryData<string, string, string, string> TextPairs() => Pairs(_ => TextRoles, Backgrounds);

    public static TheoryData<string, string, string, string> DataPairs() => Pairs(_ => DataRoles, [Stage]);

    // The focus ring and the control boundary (DEC-38): slider track and thumb, field outlines,
    // the selected-segment indicator, checkbox/radio/switch outlines, icon-only buttons.
    public static TheoryData<string, string, string, string> ControlPairs() =>
        Pairs(_ => [FocusRing, ControlBoundary], Backgrounds);

    [Theory]
    [MemberData(nameof(TextPairs))]
    public void TextOnBackgroundAndSurface_BothThemes_AtLeast4_5To1(
        string set, string theme, string foreground, string background) =>
        RatioOf(set, theme, foreground, background).ShouldBeGreaterThanOrEqualTo(4.5);

    [Theory]
    [MemberData(nameof(TagPairs))]
    public void WarningTextOnSurface_BothThemes_AtLeast4_5To1(
        string set, string theme, string foreground, string background) =>
        RatioOf(set, theme, foreground, background).ShouldBeGreaterThanOrEqualTo(4.5);

    [Theory]
    [MemberData(nameof(DataPairs))]
    public void DataRolesOnStage_BothThemes_AtLeast3To1(
        string set, string theme, string foreground, string background) =>
        RatioOf(set, theme, foreground, background).ShouldBeGreaterThanOrEqualTo(3.0);

    [Theory]
    [MemberData(nameof(ControlPairs))]
    public void FocusRingAndControlBoundary_BothThemes_AtLeast3To1(
        string set, string theme, string foreground, string background) =>
        RatioOf(set, theme, foreground, background).ShouldBeGreaterThanOrEqualTo(3.0);

    // LAB02's other sequences (spec Q-025, F14, DEC-184): the empirical role at
    // --quant-others-alpha over the stage, and over the band (the theory role at
    // --quant-band-fill-alpha on the stage), >= 3:1 in both themes.
    public static TheoryData<string, string, string> OthersBackgrounds()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var set in QuantTokenSets.All)
        {
            foreach (var theme in QuantTokenSets.Themes)
            {
                data.Add(set.Name, theme, "stage");
                data.Add(set.Name, theme, "band");
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(OthersBackgrounds))]
    public void OthersOnStageAndBand_BothThemes_AtLeast3To1(string set, string theme, string over)
    {
        var tokens = QuantTokenSets.Named(set).Theme(theme);
        var where = $"{set} set, {theme} theme";
        tokens.ShouldContainKey("--quant-others-alpha", where);
        tokens.ShouldContainKey("--quant-band-fill-alpha", where);

        var stage = CssColor.Parse(tokens[Stage]);
        var background = over == "stage"
            ? stage
            : WithAlpha(CssColor.Parse(tokens["--quant-theory"]), Alpha(tokens["--quant-band-fill-alpha"])).Over(stage);
        var others = WithAlpha(CssColor.Parse(tokens["--quant-empirical"]), Alpha(tokens["--quant-others-alpha"]));

        var ratio = CssColor.ContrastRatio(others, background);
        output.WriteLine($"{where}: others at {tokens["--quant-others-alpha"]} over the {over} = {ratio:0.00}:1");
        ratio.ShouldBeGreaterThanOrEqualTo(3.0);
    }

    // LAB08's other GBM twins (spec Q-029, DEC-218 by DEC-184's rule): the text-muted role at
    // --quant-twins-alpha over the stage, and over the band, >= 3:1 in both themes.
    [Theory]
    [MemberData(nameof(OthersBackgrounds))]
    public void TwinsOnStageAndBand_BothThemes_AtLeast3To1(string set, string theme, string over)
    {
        var tokens = QuantTokenSets.Named(set).Theme(theme);
        var where = $"{set} set, {theme} theme";
        tokens.ShouldContainKey("--quant-twins-alpha", where);
        tokens.ShouldContainKey("--quant-band-fill-alpha", where);

        var stage = CssColor.Parse(tokens[Stage]);
        var background = over == "stage"
            ? stage
            : WithAlpha(CssColor.Parse(tokens["--quant-theory"]), Alpha(tokens["--quant-band-fill-alpha"])).Over(stage);
        var twins = WithAlpha(CssColor.Parse(tokens["--quant-text-muted"]), Alpha(tokens["--quant-twins-alpha"]));

        var ratio = CssColor.ContrastRatio(twins, background);
        output.WriteLine($"{where}: twins at {tokens["--quant-twins-alpha"]} over the {over} = {ratio:0.00}:1");
        ratio.ShouldBeGreaterThanOrEqualTo(3.0);
    }

    // The measure badge's colours (spec Q-042, DEC-296): P and Q are text on the badge, so
    // >= 4.5:1 on bg and surface; CIEDE2000 >= 20 from empirical and theory, drawn beside them,
    // and >= 12 from positive, warning and negative. Both themes.
    private static readonly string[] MeasureRoles = ["--quant-measure-p", "--quant-measure-q"];

    public static TheoryData<string, string, string, string> MeasureTextPairs() => Pairs(_ => MeasureRoles, Backgrounds);

    public static TheoryData<string, string, string, string> MeasureDataPairs() =>
        Pairs(_ => MeasureRoles, ["--quant-empirical", "--quant-theory"]);

    public static TheoryData<string, string, string, string> MeasureStatusPairs() =>
        Pairs(_ => MeasureRoles, ["--quant-positive", "--quant-warning", "--quant-negative"]);

    [Theory]
    [MemberData(nameof(MeasureTextPairs))]
    public void MeasureTokens_TextContrastOnSurfaceAndBg_BothThemes(
        string set, string theme, string foreground, string background) =>
        RatioOf(set, theme, foreground, background).ShouldBeGreaterThanOrEqualTo(4.5);

    [Theory]
    [MemberData(nameof(MeasureDataPairs))]
    public void MeasureTokens_DistinctFromEmpiricalAndTheoryByTwenty_BothThemes(
        string set, string theme, string measure, string other) =>
        DifferenceOf(set, theme, measure, other).ShouldBeGreaterThanOrEqualTo(20.0);

    [Theory]
    [MemberData(nameof(MeasureStatusPairs))]
    public void MeasureTokens_DistinctFromPositiveWarningNegativeByTwelve_BothThemes(
        string set, string theme, string measure, string other) =>
        DifferenceOf(set, theme, measure, other).ShouldBeGreaterThanOrEqualTo(12.0);

    // The heatmap (spec Q-038, DEC-352 as amended): the ramp's low end, --quant-heat-1, at 3:1
    // against the stage in both themes, and the ramp's lightness rising monotonically from it; a
    // hatched cell is told apart by its pattern, its text-muted lines at 3:1 against the stage.
    public static TheoryData<string, string> SetsAndThemes()
    {
        var data = new TheoryData<string, string>();
        foreach (var set in QuantTokenSets.All)
        {
            foreach (var theme in QuantTokenSets.Themes)
            {
                data.Add(set.Name, theme);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(SetsAndThemes))]
    public void HeatRamp_LowEndMeetsThreeToOneAgainstSurfaceInBothThemes(string set, string theme)
    {
        RatioOf(set, theme, "--quant-heat-1", Stage).ShouldBeGreaterThanOrEqualTo(3.0);

        var tokens = QuantTokenSets.Named(set).Theme(theme);
        var luminances = Enumerable.Range(1, 9).Select(step =>
        {
            var name = $"--quant-heat-{step}";
            tokens.ShouldContainKey(name, $"{set} set, {theme} theme");
            var color = CssColor.Parse(tokens[name]);
            color.IsOpaque.ShouldBeTrue($"{name} ({set} set, {theme} theme) must be opaque");
            return CssColor.ContrastRatio(color, CssColor.Parse("#000000"));
        }).ToArray();
        for (var step = 1; step < luminances.Length; step++)
        {
            luminances[step].ShouldBeGreaterThan(luminances[step - 1], $"--quant-heat-{step + 1} is not lighter than --quant-heat-{step}");
        }
    }

    [Theory]
    [MemberData(nameof(SetsAndThemes))]
    public void Hatch_LinesMeetThreeToOneAgainstSurfaceInBothThemes(string set, string theme) =>
        RatioOf(set, theme, "--quant-text-muted", Stage).ShouldBeGreaterThanOrEqualTo(3.0);

    // Table 1 of Sharma, Wu and Dalal (2005), "The CIEDE2000 color-difference formula:
    // implementation notes, supplementary test data, and mathematical observations".
    public static TheoryData<int, double[], double[], double> SharmaPairs() => new()
    {
        { 1, [50.0000, 2.6772, -79.7751], [50.0000, 0.0000, -82.7485], 2.0425 },
        { 2, [50.0000, 3.1571, -77.2803], [50.0000, 0.0000, -82.7485], 2.8615 },
        { 3, [50.0000, 2.8361, -74.0200], [50.0000, 0.0000, -82.7485], 3.4412 },
        { 4, [50.0000, -1.3802, -84.2814], [50.0000, 0.0000, -82.7485], 1.0000 },
        { 5, [50.0000, -1.1848, -84.8006], [50.0000, 0.0000, -82.7485], 1.0000 },
        { 6, [50.0000, -0.9009, -85.5211], [50.0000, 0.0000, -82.7485], 1.0000 },
        { 7, [50.0000, 0.0000, 0.0000], [50.0000, -1.0000, 2.0000], 2.3669 },
        { 8, [50.0000, -1.0000, 2.0000], [50.0000, 0.0000, 0.0000], 2.3669 },
        { 9, [50.0000, 2.4900, -0.0010], [50.0000, -2.4900, 0.0009], 7.1792 },
        { 10, [50.0000, 2.4900, -0.0010], [50.0000, -2.4900, 0.0010], 7.1792 },
        { 11, [50.0000, 2.4900, -0.0010], [50.0000, -2.4900, 0.0011], 7.2195 },
        { 12, [50.0000, 2.4900, -0.0010], [50.0000, -2.4900, 0.0012], 7.2195 },
        { 13, [50.0000, -0.0010, 2.4900], [50.0000, 0.0009, -2.4900], 4.8045 },
        { 14, [50.0000, -0.0010, 2.4900], [50.0000, 0.0010, -2.4900], 4.8045 },
        { 15, [50.0000, -0.0010, 2.4900], [50.0000, 0.0011, -2.4900], 4.7461 },
        { 16, [50.0000, 2.5000, 0.0000], [50.0000, 0.0000, -2.5000], 4.3065 },
        { 17, [50.0000, 2.5000, 0.0000], [73.0000, 25.0000, -18.0000], 27.1492 },
        { 18, [50.0000, 2.5000, 0.0000], [61.0000, -5.0000, 29.0000], 22.8977 },
        { 19, [50.0000, 2.5000, 0.0000], [56.0000, -27.0000, -3.0000], 31.9030 },
        { 20, [50.0000, 2.5000, 0.0000], [58.0000, 24.0000, 15.0000], 19.4535 },
        { 21, [50.0000, 2.5000, 0.0000], [50.0000, 3.1736, 0.5854], 1.0000 },
        { 22, [50.0000, 2.5000, 0.0000], [50.0000, 3.2972, 0.0000], 1.0000 },
        { 23, [50.0000, 2.5000, 0.0000], [50.0000, 1.8634, 0.5757], 1.0000 },
        { 24, [50.0000, 2.5000, 0.0000], [50.0000, 3.2592, 0.3350], 1.0000 },
        { 25, [60.2574, -34.0099, 36.2677], [60.4626, -34.1751, 39.4387], 1.2644 },
        { 26, [63.0109, -31.0961, -5.8663], [62.8187, -29.7946, -4.0864], 1.2630 },
        { 27, [61.2901, 3.7196, -5.3901], [61.4292, 2.2480, -4.9620], 1.8731 },
        { 28, [35.0831, -44.1164, 3.7933], [35.0232, -40.0716, 1.5901], 1.8645 },
        { 29, [22.7233, 20.0904, -46.6940], [23.0331, 14.9730, -42.5619], 2.0373 },
        { 30, [36.4612, 47.8580, 18.3852], [36.2715, 50.5065, 21.2231], 1.4146 },
        { 31, [90.8027, -2.0831, 1.4410], [91.1528, -1.6435, 0.0447], 1.4441 },
        { 32, [90.9257, -0.5406, -0.9208], [88.6381, -0.8985, -0.7239], 1.5381 },
        { 33, [6.7747, -0.2908, -2.4247], [5.8714, -0.0985, -2.2286], 0.6377 },
        { 34, [2.0776, 0.0795, -1.1350], [0.9033, -0.0636, -0.5514], 0.9082 },
    };

    [Theory]
    [MemberData(nameof(SharmaPairs))]
    public void Ciede2000_SharmaReferencePairs_MatchPublishedValues(
        int pair, double[] first, double[] second, double expected)
    {
        var a = new CieLab(first[0], first[1], first[2]);
        var b = new CieLab(second[0], second[1], second[2]);

        Ciede2000.Delta(a, b).ShouldBe(expected, 1e-4, $"pair {pair}");
        Ciede2000.Delta(b, a).ShouldBe(expected, 1e-4, $"pair {pair}, reversed");
    }

    [Fact]
    public void ContrastRatio_KnownPairs_MatchWcagReference()
    {
        CssColor.ContrastRatio(CssColor.Parse("#000000"), CssColor.Parse("#FFFFFF")).ShouldBe(21.0, 1e-9);
        CssColor.ContrastRatio(CssColor.Parse("#FFFFFF"), CssColor.Parse("#FFFFFF")).ShouldBe(1.0, 1e-9);
        CssColor.ContrastRatio(CssColor.Parse("#777777"), CssColor.Parse("#FFFFFF")).ShouldBe(4.48, 0.01);
    }

    [Fact]
    public void ContrastRatio_TranslucentForeground_IsCompositedOverBackground()
    {
        // Black at 50 % over white is #808080 (127.5 per channel), not black.
        var composited = CssColor.Parse("rgba(0, 0, 0, 0.5)").Over(CssColor.Parse("#FFFFFF"));

        composited.R.ShouldBe(127.5, 1e-9);
        CssColor.ContrastRatio(CssColor.Parse("rgba(0, 0, 0, 0.5)"), CssColor.Parse("#FFFFFF"))
            .ShouldBe(CssColor.ContrastRatio(new CssColor(127.5, 127.5, 127.5, 1), CssColor.Parse("#FFFFFF")), 1e-9);
    }

    private double RatioOf(string set, string theme, string foreground, string background)
    {
        var tokens = QuantTokenSets.Named(set).Theme(theme);
        var where = $"{set} set, {theme} theme";
        tokens.ShouldContainKey(foreground, where);
        tokens.ShouldContainKey(background, where);

        var backgroundColor = CssColor.Parse(tokens[background]);
        backgroundColor.IsOpaque.ShouldBeTrue($"{background} ({where}) must be opaque to measure against");

        var ratio = CssColor.ContrastRatio(CssColor.Parse(tokens[foreground]), backgroundColor);
        output.WriteLine(
            $"{where}: {foreground} {tokens[foreground]} on {background} {tokens[background]} = {ratio:0.00}:1");
        return ratio;
    }

    private double DifferenceOf(string set, string theme, string first, string second)
    {
        var tokens = QuantTokenSets.Named(set).Theme(theme);
        var where = $"{set} set, {theme} theme";
        tokens.ShouldContainKey(first, where);
        tokens.ShouldContainKey(second, where);

        var difference = Ciede2000.Between(CssColor.Parse(tokens[first]), CssColor.Parse(tokens[second]));
        output.WriteLine($"{where}: {first} {tokens[first]} to {second} {tokens[second]} = CIEDE2000 {difference:0.0}");
        return difference;
    }

    private static double Alpha(string value) =>
        double.Parse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture);

    private static CssColor WithAlpha(CssColor color, double alpha) => color with { A = color.A * alpha };

    private static TheoryData<string, string, string, string> Pairs(
        Func<QuantTokenSet, string[]> foregrounds, string[] backgrounds)
    {
        var data = new TheoryData<string, string, string, string>();
        foreach (var set in QuantTokenSets.All)
        {
            foreach (var theme in QuantTokenSets.Themes)
            {
                foreach (var foreground in foregrounds(set))
                {
                    foreach (var background in backgrounds)
                    {
                        data.Add(set.Name, theme, foreground, background);
                    }
                }
            }
        }

        return data;
    }
}
