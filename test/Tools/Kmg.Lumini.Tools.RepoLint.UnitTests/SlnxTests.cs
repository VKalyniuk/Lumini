namespace Kmg.Lumini.Tools.RepoLint.UnitTests;

public sealed class SlnxTests
{
    private const string Solution =
        """
        <Solution>
          <Folder Name="/docs/Specs/">
            <File Path="docs/Specs/README.md" />
          </Folder>
          <Folder Name="/src/Access/">
            <Project Path="src/Access/Kmg.Lumini.Access.Api/Kmg.Lumini.Access.Api.csproj" />
          </Folder>
          <Folder Name="/SolutionItems/">
            <File Path="CLAUDE.md" />
          </Folder>
        </Solution>
        """;

    [Theory]
    [InlineData("src/Access/Kmg.Lumini.Access.Api/Kmg.Lumini.Access.Api.csproj", true, "/src/Access/")]
    [InlineData("tools/Kmg.Lumini.Tools.RepoLint/Kmg.Lumini.Tools.RepoLint.csproj", true, "/tools/")]
    [InlineData("docs/Specs/README.md", false, "/docs/Specs/")]
    [InlineData("CLAUDE.md", false, "/SolutionItems/")]
    public void ExpectedFolder_Path_MirrorsTheDisk(string path, bool isProject, string folder)
    {
        Slnx.ExpectedFolder(path, isProject).ShouldBe(folder);
    }

    [Fact]
    public void Parse_FoldersWithProjectsAndFiles_ReturnsEveryEntry()
    {
        var entries = Slnx.Parse(Solution);

        entries.ShouldBe(
        [
            new SlnxEntry("/docs/Specs/", "docs/Specs/README.md", false),
            new SlnxEntry("/src/Access/", "src/Access/Kmg.Lumini.Access.Api/Kmg.Lumini.Access.Api.csproj", true),
            new SlnxEntry("/SolutionItems/", "CLAUDE.md", false),
        ]);
    }

    [Fact]
    public void Check_EverythingRegisteredInPlace_Passes()
    {
        string[] files =
        [
            "CLAUDE.md", "Lumini.slnx", "docs/Specs/README.md",
            "src/Access/Kmg.Lumini.Access.Api/Kmg.Lumini.Access.Api.csproj", "src/Access/Kmg.Lumini.Access.Api/Program.cs",
        ];

        Slnx.Check(Slnx.Parse(Solution), files, _ => true).ShouldBeEmpty();
    }

    [Fact]
    public void Check_UnregisteredDocAndMissingFile_ReportsBoth()
    {
        string[] files = ["CLAUDE.md", "docs/Specs/README.md", "docs/Specs/042-new.md"];

        var violations = Slnx.Check(Slnx.Parse(Solution), files,
            path => !path.EndsWith(".csproj", StringComparison.Ordinal)).Select(v => v.ToString()).ToList();

        violations.ShouldBe(
        [
            "slnx-mirror: Lumini.slnx - src/Access/Kmg.Lumini.Access.Api/Kmg.Lumini.Access.Api.csproj is registered under /src/Access/ but does not exist on disk",
            "slnx-mirror: docs/Specs/042-new.md - not registered in Lumini.slnx; add it under /docs/Specs/",
        ]);
    }

    [Fact]
    public void Check_FileUnderTheWrongFolder_Reports()
    {
        const string misplaced =
            """
            <Solution>
              <Folder Name="/docs/">
                <File Path="docs/Specs/README.md" />
              </Folder>
            </Solution>
            """;

        var violation = Slnx.Check(Slnx.Parse(misplaced), ["docs/Specs/README.md"], _ => true).Single();

        violation.Message.ShouldBe("registered under solution folder /docs/, expected /docs/Specs/");
    }
}
