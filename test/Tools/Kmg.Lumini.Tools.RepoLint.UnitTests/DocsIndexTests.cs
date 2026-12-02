namespace Kmg.Lumini.Tools.RepoLint.UnitTests;

public sealed class DocsIndexTests
{
    [Fact]
    public void Build_IdsAndSections_AreSortedNaturallyWithLfEndings()
    {
        var docs = new Dictionary<string, string>
        {
            ["docs/Quant/spec/07-decisions.md"] = "# Log\r\n| DEC-12 | b |\r\n| DEC-2 | a |\r\n",
            ["docs/Architecture/README.md"] = "# Arch\n## Part\ntext\n",
            ["docs/Specs/archive/quant/Q-001-x.md"] = "# Archived\n| DEC-1 | x |\n",
        };

        var index = DocsIndex.Build(docs);

        index[DocsIndex.IdsPath].ShouldBe(
            "DEC-2\tdocs/Quant/spec/07-decisions.md:3\tDEC-2 a\n" +
            "DEC-12\tdocs/Quant/spec/07-decisions.md:2\tDEC-12 b\n");
        index[DocsIndex.SectionsPath].ShouldBe(
            "docs/Architecture/README.md\t# Arch\t1-1\t7\n" +
            "docs/Architecture/README.md\t## Part\t2-3\t13\n" +
            "docs/Quant/spec/07-decisions.md\t# Log\t1-3\t35\n");
        index[DocsIndex.ReadmePath].ShouldNotContain("\r");
    }

    [Theory]
    [InlineData("docs/Quant/spec/07-decisions.md", true, true)]
    [InlineData("docs/Quant/General.md", false, true)]
    [InlineData("docs/Architecture/quant/labs/lab01-distributions.md", true, true)]
    [InlineData("docs/Specs/Q-042-x.md", false, true)]
    [InlineData("docs/Specs/archive/quant/Q-001-x.md", false, false)]
    [InlineData("docs/Selfhosted/README.md", false, false)]
    [InlineData("docs/LeadGen/01_MVP_Scope.md", false, true)]
    public void Sources_Path_IsIndexedAsExpected(string path, bool ids, bool sections)
    {
        DocsIndex.IsIdSource(path).ShouldBe(ids);
        DocsIndex.IsSectionSource(path).ShouldBe(sections);
    }

    [Fact]
    public void Build_LeadGenHeading_IsInSectionsAndItsLgDecIdIsNotInIds()
    {
        var docs = new Dictionary<string, string>
        {
            ["docs/LeadGen/06_Decisions.md"] = "# Decisions\n| LG-DEC-01 | a |\n",
        };

        var index = DocsIndex.Build(docs);

        index[DocsIndex.SectionsPath].ShouldBe("docs/LeadGen/06_Decisions.md\t# Decisions\t1-2\t30\n");
        index[DocsIndex.IdsPath].ShouldBeEmpty();
    }

    [Fact]
    public void NaturalComparer_NumbersInIds_CompareAsNumbers()
    {
        string[] ids = ["DEC-12", "LAB01-3", "DEC-2", "A11Y-02", "LAB01"];

        ids.Order(DocsIndex.NaturalComparer.Instance).ShouldBe(["A11Y-02", "DEC-2", "DEC-12", "LAB01", "LAB01-3"]);
    }
}
