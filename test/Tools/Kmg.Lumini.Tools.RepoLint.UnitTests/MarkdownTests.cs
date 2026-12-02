namespace Kmg.Lumini.Tools.RepoLint.UnitTests;

public sealed class MarkdownTests
{
    [Fact]
    public void Lines_CrlfAndFinalNewline_SplitLikeLf()
    {
        Markdown.Lines("a\r\nb\r\n").ShouldBe(["a", "b"]);
    }

    [Fact]
    public void Sections_NestedHeadings_EachEndsBeforeTheNextHeadingOfAnyLevel()
    {
        string[] lines = ["intro", "# Title", "text", "## Part", "more", "### Detail", "last"];

        var sections = Markdown.Sections(lines);

        sections.Select(s => (s.Heading, s.StartLine, s.EndLine)).ShouldBe(
        [
            ("# Title", 2, 3),
            ("## Part", 4, 5),
            ("### Detail", 6, 7),
        ]);
    }

    [Fact]
    public void Sections_HashInsideCodeFence_IsNotAHeading()
    {
        string[] lines = ["# Title", "```bash", "# a comment", "```", "after"];

        var sections = Markdown.Sections(lines);

        sections.Count.ShouldBe(1);
        sections[0].EndLine.ShouldBe(5);
    }

    [Fact]
    public void Sections_Bytes_CountUtf8WithOneLfPerLine()
    {
        string[] lines = ["# T", "σ"];

        Markdown.Sections(lines)[0].Bytes.ShouldBe(4 + 3);
    }

    [Fact]
    public void Sections_IdTableRows_AreLeftOutOfBytesWithoutIdRows()
    {
        string[] lines = ["## Log", "| ID | Text |", "| DEC-12 | long decision |"];

        var section = Markdown.Sections(lines)[0];

        section.BytesWithoutIdRows.ShouldBe(section.Bytes - ("| DEC-12 | long decision |".Length + 1));
    }

    [Theory]
    [InlineData("| DEC-12 | text |", true)]
    [InlineData("| **LAB01** | text |", true)]
    [InlineData("| A11Y-02 | text |", true)]
    [InlineData("| UX-20a | text |", true)]
    [InlineData("| ID | Requirement |", false)]
    [InlineData("| 1.2 | text |", false)]
    [InlineData("| H0 | text |", false)]
    public void IsIdTableRow_FirstCell_IsAnIdOrNot(string line, bool expected)
    {
        Markdown.IsIdTableRow(line).ShouldBe(expected);
    }

    [Theory]
    [InlineData("| DEC-12 | 2026-10-14 | text |", "DEC-12")]
    [InlineData("| O-05 | open question |", "O-05")]
    [InlineData("| D12 | stage 2 |", "D12")]
    [InlineData("## LAB01 — Distributions", "LAB01")]
    [InlineData("## 4.1 LAB02 Law", "LAB02")]
    [InlineData("- **LAB01-3** Density is compared", "LAB01-3")]
    [InlineData("**ENG-61** text", "ENG-61")]
    public void IdDefinitions_DefinitionForms_AreFound(string line, string id)
    {
        var definitions = Markdown.IdDefinitions([line]);

        definitions.Single().Id.ShouldBe(id);
    }

    [Theory]
    [InlineData("See DEC-12 for the reason.")]
    [InlineData("# 4. Labs (LAB01–LAB07)")]
    [InlineData("**LAB07's generation** (spec Q-023)")]
    [InlineData("| Q | DEC-12 |")]
    public void IdDefinitions_Mentions_AreNotDefinitions(string line)
    {
        Markdown.IdDefinitions([line]).ShouldBeEmpty();
    }

    [Fact]
    public void IdDefinitions_InsideCodeFence_AreIgnored()
    {
        Markdown.IdDefinitions(["```", "| DEC-12 | x |", "```"]).ShouldBeEmpty();
    }

    [Fact]
    public void Excerpt_PipesAndTabs_CollapseAndCutAt100()
    {
        var excerpt = Markdown.Excerpt("| DEC-12 |\t" + new string('x', 200) + " |");

        excerpt.ShouldStartWith("DEC-12 xxx");
        excerpt.Length.ShouldBe(100);
    }
}
