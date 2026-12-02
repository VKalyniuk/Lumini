using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Bff.IntegrationTests;

// The Theory blocks' formulas (spec Q-025, F01, Open questions 25): each block formula scrolls
// sideways in its own .quant-formula box, and no wrapper of several formulas scrolls, so no single
// focusable scroll box grows taller than the space above the phone dock.
public partial class QuantBffHostTests
{
    private static readonly Regex TheorySection = new(
        """<section aria-labelledby="lab\d{2}-theory-heading"[^>]*>(?<content>.*?)</section>""",
        RegexOptions.Singleline);

    private static readonly Regex BlockMath = new("""<math\b[^>]*\bdisplay="block"[^>]*>""");

    private static readonly Regex FormulaBoxMath = new(
        """<div class="quant-formula\b[^"]*">\s*<math\b[^>]*\bdisplay="block"[^>]*>""");

    [Theory]
    [InlineData("/labs/distributions")]
    [InlineData("/labs/law-of-large-numbers")]
    [InlineData("/labs/central-limit-theorem")]
    [InlineData("/labs/estimation-and-confidence-intervals")]
    [InlineData("/labs/hypothesis-tests")]
    [InlineData("/labs/random-walks")]
    [InlineData("/labs/monte-carlo")]
    [InlineData("/labs/bachelier-and-brownian-motion")]
    public async Task Get_LabPages_TheoryFormulasEachScrollOnTheirOwn(string path)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var sections = TheorySection.Matches(html);
        sections.ShouldNotBeEmpty("the page has no Theory section");

        foreach (Match section in sections)
        {
            var content = section.Groups["content"].Value;

            // Every block formula sits directly in its own formula box ...
            var formulas = BlockMath.Matches(content).Count;
            formulas.ShouldBeGreaterThan(0, "the Theory section has no block formula");
            FormulaBoxMath.Matches(content).Count.ShouldBe(formulas, "a block formula is not in its own .quant-formula box");

            // ... and no wrapper around them scrolls.
            content.ShouldNotContain("overflow-x-auto");
        }
    }

    private static readonly Regex BracketOperator = new("""<mo\b(?<attributes>[^>]*)>\s*[\[\]]\s*</mo>""");

    // Spec Q-027, rule 13: every [ and ] the prerendered page shows is a non-stretchy operator, so
    // E[X] and Var[X] keep text-height brackets next to a fraction.
    [Theory]
    [InlineData("/labs/distributions", true)]
    [InlineData("/labs/law-of-large-numbers", true)]
    [InlineData("/labs/central-limit-theorem", true)]
    [InlineData("/labs/estimation-and-confidence-intervals", true)]
    [InlineData("/labs/hypothesis-tests", false)]
    [InlineData("/labs/random-walks", true)]
    [InlineData("/labs/monte-carlo", true)]
    [InlineData("/labs/bachelier-and-brownian-motion", true)]
    public async Task Get_LabPages_BracketsAreNotStretchy(string path, bool hasBrackets)
    {
        using var client = CreateClient();

        var html = await GetPage(client, path);
        var brackets = BracketOperator.Matches(html);

        (brackets.Count > 0).ShouldBe(hasBrackets, $"{path}: {brackets.Count} bracket operators");
        foreach (Match bracket in brackets)
        {
            bracket.Groups["attributes"].Value.ShouldContain("stretchy=\"false\"", Case.Sensitive, bracket.Value);
        }
    }
}
