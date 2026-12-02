namespace Kmg.Lumini.Tools.RepoLint.UnitTests;

public sealed class TestZonesTests
{
    private const string MapJson =
        """
        {
          "alwaysFull": ["pipelines/test-zones.json", "pipelines/steps/dotnet-test.yml"],
          "shared": {
            "BuildingBlocks":   { "sources": ["src/BuildingBlocks/"], "tests": ["test/BuildingBlocks/"] },
            "ServiceDefaults":  { "sources": ["src/Host/Kmg.Lumini.ServiceDefaults/"], "tests": ["test/Host/"] },
            "LeadGenSearchSdk": { "sources": ["src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/"],
                                  "tests": ["test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/"] }
          },
          "zones": {
            "Access":  { "sources": ["src/Access/"], "tests": ["test/Access/"],
                         "shared": ["BuildingBlocks", "ServiceDefaults"] },
            "LeadGen": { "sources": ["src/LeadGen/", "src/Access/Kmg.Lumini.Access.Sdk/"],
                         "tests": ["test/LeadGen/"],
                         "shared": ["BuildingBlocks", "ServiceDefaults", "LeadGenSearchSdk"] },
            "LeadGenSearch": { "sources": ["src/LeadGenSearch/"], "tests": ["test/LeadGenSearch/"],
                               "shared": ["BuildingBlocks", "ServiceDefaults"] },
            "Tools":   { "sources": ["tools/"], "tests": ["test/Tools/"], "shared": [] }
          }
        }
        """;

    private static readonly ZoneMap Map = TestZones.Parse(MapJson).Map!;

    private static readonly string[] LeadGenFullSet =
    [
        "test/LeadGen/", "test/BuildingBlocks/", "test/Host/",
        "test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/",
    ];

    private static Selection Select(string zone, params string[] changed) =>
        TestZones.Select(Map, zone, Changes.Of(changed));

    private static Selection Touched(params string[] changed) => TestZones.Touched(Map, Changes.Of(changed));

    [Fact]
    public void Parse_ValidMap_ReadsZonesSharedGroupsAndAlwaysFull()
    {
        var result = TestZones.Parse(MapJson);

        result.Error.ShouldBeNull();
        result.Map!.AlwaysFull.ShouldBe(["pipelines/test-zones.json", "pipelines/steps/dotnet-test.yml"]);
        result.Map.Shared.Select(g => g.Name).ShouldBe(["BuildingBlocks", "ServiceDefaults", "LeadGenSearchSdk"]);
        result.Map.Shared[1].Sources.ShouldBe(["src/Host/Kmg.Lumini.ServiceDefaults/"]);
        result.Map.Zones.Select(z => z.Name).ShouldBe(["Access", "LeadGen", "LeadGenSearch", "Tools"]);
        var leadGen = result.Map.Zones[1];
        leadGen.Sources.ShouldBe(["src/LeadGen/", "src/Access/Kmg.Lumini.Access.Sdk/"]);
        leadGen.Tests.ShouldBe(["test/LeadGen/"]);
        leadGen.Shared.ShouldBe(["BuildingBlocks", "ServiceDefaults", "LeadGenSearchSdk"]);
    }

    [Theory]
    [InlineData("{ \"alwaysFull\": [")]
    [InlineData("{ \"alwaysFull\": [], \"shared\": {} }")]
    [InlineData("{ \"alwaysFull\": [], \"shared\": {}, \"zones\": { \"Access\": { \"sources\": [1], \"tests\": [], \"shared\": [] } } }")]
    public void Parse_MalformedJson_ReportsError(string json)
    {
        var result = TestZones.Parse(json);

        result.Map.ShouldBeNull();
        result.Error!.ShouldStartWith("pipelines/test-zones.json does not parse:");
    }

    [Fact]
    public void Select_UnknownZone_ReportsError()
    {
        var selection = Select("Billing", "src/Billing/A.cs");

        selection.Error!.ShouldContain("unknown zone 'Billing'");
        selection.TestPaths.ShouldBeEmpty();
    }

    [Fact]
    public void Select_ZoneNameDifferentCase_MatchesZone()
    {
        var selection = Select("leadgen", "src/LeadGen/A.cs");

        selection.Error.ShouldBeNull();
        selection.TestPaths.ShouldBe(["test/LeadGen/"]);
    }

    [Fact]
    public void Select_NotPullRequest_ReturnsFullZoneSet()
    {
        var selection = TestZones.Select(Map, "LeadGen", Changes.Unavailable("not a pull request (no --pr)"));

        selection.TestPaths.ShouldBe(LeadGenFullSet);
    }

    [Fact]
    public void Select_ChangedFilesUnavailable_ReturnsFullZoneSet()
    {
        var selection = TestZones.Select(Map, "LeadGen", Changes.Unavailable("HEAD is not a two-parent merge commit"));

        selection.TestPaths.ShouldBe(LeadGenFullSet);
    }

    [Fact]
    public void Select_NoChangedFiles_ReturnsFullZoneSet()
    {
        Select("LeadGen").TestPaths.ShouldBe(LeadGenFullSet);
    }

    [Fact]
    public void Select_ChangeOnlyInOwnZone_ReturnsOwnTestsOnly()
    {
        Select("LeadGen", "src/LeadGen/Kmg.Lumini.LeadGen.Web/Page.razor", "test/LeadGen/X/XTests.cs")
            .TestPaths.ShouldBe(["test/LeadGen/"]);
    }

    [Fact]
    public void Select_ChangeInSharedSources_AddsThatSharedGroupOnly()
    {
        Select("LeadGen", "src/LeadGen/A.cs", "src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Domain/Entity.cs")
            .TestPaths.ShouldBe(["test/LeadGen/", "test/BuildingBlocks/"]);
    }

    [Fact]
    public void Select_ChangeInSharedTests_AddsThatSharedGroup()
    {
        Select("LeadGen", "test/Host/Kmg.Lumini.ServiceDefaults.UnitTests/ATests.cs")
            .TestPaths.ShouldBe(["test/LeadGen/", "test/Host/"]);
    }

    [Fact]
    public void Select_ChangeInSharedGroupZoneDoesNotList_ReturnsOwnTestsOnly()
    {
        Select("Access", "src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/Client.cs")
            .TestPaths.ShouldBe(["test/Access/"]);
    }

    [Fact]
    public void Select_ChangeInOtherZoneOnly_ReturnsOwnTestsOnly()
    {
        Select("Access", "src/LeadGen/A.cs").TestPaths.ShouldBe(["test/Access/"]);
    }

    [Fact]
    public void Select_AlwaysFullFileChanged_ReturnsFullZoneSet()
    {
        var selection = Select("LeadGen", "src/LeadGen/A.cs", "pipelines/steps/dotnet-test.yml");

        selection.TestPaths.ShouldBe(LeadGenFullSet);
        selection.Reason.ShouldContain("pipelines/steps/dotnet-test.yml");
    }

    [Fact]
    public void Select_PrefixOfLongerFolder_DoesNotMatch()
    {
        // src/LeadGen/ must not match src/LeadGenSearch/, nor src/BuildingBlocks/ a sibling src/BuildingBlocksX/.
        Select("LeadGen", "src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Api/Program.cs", "src/BuildingBlocksX/A.cs")
            .TestPaths.ShouldBe(["test/LeadGen/"]);
    }

    [Fact]
    public void Select_FilePathEntry_MatchesExactFileOnly()
    {
        Select("LeadGen", "src/LeadGen/A.cs", "pipelines/test-zones.json.bak", "pipelines/test-zones")
            .TestPaths.ShouldBe(["test/LeadGen/"]);
        Select("LeadGen", "pipelines/test-zones.json").TestPaths.ShouldBe(LeadGenFullSet);
    }

    [Fact]
    public void Select_Result_ReportsReason()
    {
        var narrowed = Select("LeadGen", "src/BuildingBlocks/A.cs");
        var full = TestZones.Select(Map, "LeadGen", Changes.Unavailable("not a pull request (no --pr)"));

        narrowed.Reason.ShouldContain("LeadGen");
        narrowed.Reason.ShouldContain("BuildingBlocks");
        full.Reason.ShouldContain("LeadGen full set");
        full.Reason.ShouldContain("not a pull request");
    }

    [Fact]
    public void Touched_ChangeInZoneSources_SelectsThatZone()
    {
        Touched("src/Access/Kmg.Lumini.Access.Domain/User.cs").TestPaths.ShouldBe(["test/Access/"]);
    }

    [Fact]
    public void Touched_UntrackedFileInZone_SelectsThatZone()
    {
        // C4 lists untracked files beside the diff, so a new file reaches the selection like any other.
        var selection = Touched("docs/notes.md", "test/Tools/Kmg.Lumini.Tools.RepoLint.UnitTests/NewTests.cs");

        selection.TestPaths.ShouldBe(["test/Tools/"]);
        selection.Reason.ShouldContain("Tools");
    }

    [Fact]
    public void Touched_ChangeInSdkListedByOtherZones_SelectsEveryDependantZone()
    {
        Touched("src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/Client.cs").TestPaths.ShouldBe(
            ["test/LeadGen/", "test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/", "test/LeadGenSearch/"]);
        Touched("src/Access/Kmg.Lumini.Access.Sdk/Dto.cs").TestPaths.ShouldBe(["test/Access/", "test/LeadGen/"]);
    }

    [Fact]
    public void Touched_ChangeInBuildingBlocks_SelectsEveryZoneWithBuildingBlocksTests()
    {
        Touched("src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Domain/Entity.cs").TestPaths.ShouldBe(
            ["test/Access/", "test/BuildingBlocks/", "test/LeadGen/", "test/LeadGenSearch/"]);
    }

    [Fact]
    public void Touched_AlwaysFullFileChanged_SelectsEveryZoneFullSet()
    {
        var selection = Touched("docs/a.md", "pipelines/test-zones.json");

        selection.TestPaths.ShouldBe(
        [
            "test/Access/", "test/BuildingBlocks/", "test/Host/", "test/LeadGen/",
            "test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/", "test/LeadGenSearch/", "test/Tools/",
        ]);
        selection.Reason.ShouldContain("every zone's full set");
    }

    [Fact]
    public void Touched_DocsOnlyChange_SelectsNothing()
    {
        Touched("docs/Architecture/README.md", "src/Host/Kmg.Lumini.AppHost/AppHost.cs").TestPaths.ShouldBeEmpty();
    }

    [Fact]
    public void Touched_NoChangedFiles_SelectsNothing()
    {
        var selection = Touched();

        selection.TestPaths.ShouldBeEmpty();
        selection.Error.ShouldBeNull();
    }

    [Fact]
    public void Touched_ChangedFilesUnavailable_SelectsEveryZoneFullSet()
    {
        var selection = TestZones.Touched(Map, Changes.Unavailable("git diff failed: unknown revision"));

        selection.TestPaths.Count.ShouldBe(7);
        selection.TestPaths.ShouldContain("test/Tools/");
        selection.Reason.ShouldContain("unknown revision");
    }

    [Fact]
    public void Touched_TwoZones_ReturnsUnionWithoutDuplicates()
    {
        var selection = Touched("src/Access/A.cs", "src/LeadGen/B.cs", "src/BuildingBlocks/C.cs");

        selection.TestPaths.ShouldBe(["test/Access/", "test/BuildingBlocks/", "test/LeadGen/", "test/LeadGenSearch/"]);
    }

    [Fact]
    public void Projects_TestPaths_ReturnsUnitAndIntegrationProjectsSorted()
    {
        string[] files =
        [
            "test/Quant/B.UnitTests/B.UnitTests.csproj",
            "test/Quant/A.IntegrationTests/A.IntegrationTests.csproj",
            "test/Quant/A.IntegrationTests/ATests.cs",
            "test/Access/C.UnitTests/C.UnitTests.csproj",
            "test/Quant/B.UnitTests/B.UnitTests.csproj",
        ];

        TestZones.Projects(files, ["test/Quant/"]).ShouldBe(
            ["test/Quant/A.IntegrationTests/A.IntegrationTests.csproj", "test/Quant/B.UnitTests/B.UnitTests.csproj"]);
    }

    [Fact]
    public void Projects_NonProjectFolder_IsIgnored()
    {
        string[] files =
        [
            "test/LeadGen/ui-check/package.json",
            "test/LeadGen/ui-check/run.mjs",
            "test/LeadGen/Helper/Helper.csproj",
        ];

        TestZones.Projects(files, ["test/LeadGen/"]).ShouldBeEmpty();
    }

    private static readonly string[] RepoFiles =
    [
        "pipelines/test-zones.json", "pipelines/steps/dotnet-test.yml",
        "src/Access/A.cs", "src/LeadGen/A.cs", "src/Access/Kmg.Lumini.Access.Sdk/A.cs", "src/LeadGenSearch/A.cs",
        "src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk/A.cs", "src/BuildingBlocks/A.cs",
        "src/Host/Kmg.Lumini.ServiceDefaults/A.cs", "tools/A.cs",
        "test/Access/A.UnitTests/A.UnitTests.csproj", "test/LeadGen/B.UnitTests/B.UnitTests.csproj",
        "test/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests/Kmg.Lumini.LeadGenSearch.Sdk.UnitTests.csproj",
        "test/BuildingBlocks/C.UnitTests/C.UnitTests.csproj", "test/Host/D.UnitTests/D.UnitTests.csproj",
        "test/Tools/E.UnitTests/E.UnitTests.csproj",
    ];

    [Fact]
    public void CheckZoneMap_EveryTestProjectCovered_ReportsNothing()
    {
        TestZones.CheckZoneMap(Map, RepoFiles).ShouldBeEmpty();
    }

    [Fact]
    public void CheckZoneMap_UnmappedTestProject_ReportsViolation()
    {
        string[] files = [.. RepoFiles, "test/Billing/F.IntegrationTests/F.IntegrationTests.csproj"];

        TestZones.CheckZoneMap(Map, files).Single().ToString().ShouldBe(
            "zone-map: pipelines/test-zones.json - test/Billing/F.IntegrationTests/F.IntegrationTests.csproj " +
            "is under no zone's or shared group's tests; add it to the map");
    }

    [Fact]
    public void CheckZoneMap_MissingPath_ReportsViolation()
    {
        var files = RepoFiles.Where(f => !f.StartsWith("src/LeadGen/", StringComparison.Ordinal)).ToList();

        TestZones.CheckZoneMap(Map, files).Single().Message.ShouldBe(
            "zone LeadGen: src/LeadGen/ does not exist in the repository");
    }

    [Fact]
    public void CheckZoneMap_UnknownSharedGroup_ReportsViolation()
    {
        var map = Map with { Zones = [.. Map.Zones, new TestZone("Quant", ["tools/"], ["test/Tools/"], ["Billing"])] };

        TestZones.CheckZoneMap(map, RepoFiles).Single().Message.ShouldBe("zone Quant lists unknown shared group 'Billing'");
    }

    [Fact]
    public void CheckZoneMap_DirectoryWithoutTrailingSlash_ReportsViolation()
    {
        var map = Map with { Zones = [.. Map.Zones, new TestZone("Quant", ["src/Access"], ["test/Tools/"], [])] };

        TestZones.CheckZoneMap(map, RepoFiles).Single().Message.ShouldBe(
            "zone Quant: src/Access is a directory; end it with '/'");
    }
}
