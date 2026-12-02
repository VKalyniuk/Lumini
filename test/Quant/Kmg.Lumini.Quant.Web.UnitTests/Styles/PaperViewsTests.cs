using System.Text;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// The paper section's one view (spec Q-072): app.css holds no rule for a compact, wide or prose
// variant of it, and the equations lead keeps the reading measure. The stylesheet is this assembly's embedded resource (QuantTokenSheet.AppCss).
public sealed partial class PaperViewsTests
{
    [Fact]
    public void AppCss_PaperView_HasNoBreakpointRule()
    {
        var css = CommentPattern().Replace(ReadAppCss(), " ");

        Regex.IsMatch(css, @"\.quant-lab-paper-(compact|wide|prose)").ShouldBeFalse();
        Rule(css, ".quant-lab-paper-equations > p").ShouldContain("max-width: 75ch;");
    }

    // The paper's row across the frame (spec Q-048, S1) and the tab strip's row (spec Q-042, rule 5):
    // "tabs tabs ." right after "paper paper paper" in the >= 1200 px grid, ten rows of three tracks
    // with 1fr still last (spec Q-073, rule 1).
    [Fact]
    public void AppCss_DesktopGrid_HasTabsRowAfterPaper()
    {
        var grid = DesktopGrid();

        var rows = GridAreas(grid);
        rows.Count.ShouldBe(10);
        rows.ShouldAllBe(row => row.Length == 3);
        var joined = rows.Select(row => string.Join(' ', row)).ToList();
        joined.ShouldContain("paper paper paper");
        joined.IndexOf("tabs tabs .").ShouldBe(joined.IndexOf("paper paper paper") + 1);

        var sizes = Regex.Match(grid, @"grid-template-rows:(?<value>[^;]*);");
        sizes.Success.ShouldBeTrue("the grid has no grid-template-rows");
        var tracks = sizes.Groups["value"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        tracks.Length.ShouldBe(10);
        tracks[..^1].ShouldAllBe(track => track == "auto");
        tracks[^1].ShouldBe("1fr");
    }

    // The readouts under the playback bar, beside the panel (spec Q-073, rules 1 and 2): the
    // "readouts readouts panel" row follows "playback playback panel", and "panel" runs through
    // the notices, stage, playback and readouts rows and no other.
    [Fact]
    public void AppCss_DesktopGrid_ReadoutsUnderPlaybackBesidePanel()
    {
        var joined = GridAreas(DesktopGrid()).Select(row => string.Join(' ', row)).ToList();

        joined.Count(row => row.Contains("readouts")).ShouldBe(1);
        joined.Count(row => row.Contains("playback")).ShouldBe(1);
        var playback = joined.IndexOf("playback playback panel");
        playback.ShouldBeGreaterThan(0);
        joined.IndexOf("readouts readouts panel").ShouldBe(playback + 1);

        var panelRows = joined.Where(row => row.EndsWith(" panel")).ToList();
        panelRows.ShouldBe(
        [
            "notices notices panel",
            "stage stage panel",
            "playback playback panel",
            "readouts readouts panel",
        ]);
        joined.IndexOf(panelRows[0]).ShouldBe(joined.IndexOf("readouts readouts panel") - 3);
    }

    // The explanation in two halves of the frame (spec Q-073, rules 1 and 3): the last two rows put
    // "explain" in the first track and "trythis" over "caveats" in the last two, and the middle track
    // is the calc() that makes the first track and the last two (with their gap) equal.
    [Fact]
    public void AppCss_DesktopGrid_ExplanationHalvesTheFrame()
    {
        var grid = DesktopGrid();

        var rows = GridAreas(grid);
        rows[^2].ShouldBe(["explain", "trythis", "trythis"]);
        rows[^1].ShouldBe(["explain", "caveats", "caveats"]);

        grid.ShouldContain(
            "grid-template-columns: minmax(0, 1fr) calc(50% - 1.5 * var(--quant-space-6) - 360px) 360px;");
        grid.ShouldContain("column-gap: var(--quant-space-6);");
    }

    // The explanation's text from 1200 px (spec Q-073, rule 3; DS-17): the block keeps max-width:
    // none and only its paragraphs, lists, quotes and definition lists are capped at 75ch.
    [Fact]
    public void AppCss_LabProseFrom1200_CapsTextAt75ch()
    {
        var css = CommentPattern().Replace(ReadAppCss(), " ");
        var wide = MediaBlock(css, "@media (width >= 1200px)");

        Rule(wide, ".quant-lab-prose").ShouldContain("max-width: none;");
        Rule(wide, ".quant-lab-prose :is(p, ul, ol, blockquote, dl)").ShouldContain("max-width: 75ch;");
    }

    // The declarations of .quant-lab-grid in the >= 1200 px block, comments removed.
    private static string DesktopGrid()
    {
        var css = CommentPattern().Replace(ReadAppCss(), " ");
        return Rule(MediaBlock(css, "@media (width >= 1200px)"), ".quant-lab-grid");
    }

    // The grid-template-areas rows, each split into its cells.
    private static List<string[]> GridAreas(string grid)
    {
        var areas = Regex.Match(grid, @"grid-template-areas:(?<value>[^;]*);");
        areas.Success.ShouldBeTrue("the grid has no grid-template-areas");
        return Regex.Matches(areas.Groups["value"].Value, "\"(?<row>[^\"]*)\"")
            .Select(match => match.Groups["row"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .ToList();
    }

    private static string ReadAppCss()
    {
        using var stream = typeof(PaperViewsTests).Assembly.GetManifestResourceStream(QuantTokenSheet.AppCss)
            ?? throw new InvalidOperationException($"Embedded resource '{QuantTokenSheet.AppCss}' not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    // The body of the single at-rule that starts with the prelude, braces balanced.
    private static string MediaBlock(string css, string prelude)
    {
        var at = css.IndexOf(prelude + " {", StringComparison.Ordinal);
        at.ShouldBeGreaterThanOrEqualTo(0, $"'{prelude}' is not in app.css");
        css.IndexOf(prelude + " {", at + 1, StringComparison.Ordinal).ShouldBe(-1, $"'{prelude}' is in app.css more than once");

        var open = css.IndexOf('{', at);
        var depth = 0;
        for (var i = open; i < css.Length; i++)
        {
            depth += css[i] switch { '{' => 1, '}' => -1, _ => 0 };
            if (depth == 0)
            {
                return css[(open + 1)..i];
            }
        }

        throw new InvalidOperationException($"'{prelude}' has no end");
    }

    // The declarations of the rule with the selector in a block.
    private static string Rule(string block, string selector)
    {
        var rule = Regex.Match(block, Regex.Escape(selector) + @"\s*\{(?<body>[^}]*)\}");
        rule.Success.ShouldBeTrue($"'{selector}' has no rule in the block");
        return rule.Groups["body"].Value;
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();
}
