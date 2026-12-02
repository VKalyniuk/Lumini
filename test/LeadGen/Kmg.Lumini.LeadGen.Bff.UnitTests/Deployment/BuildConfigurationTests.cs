using System.Text.Json;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Deployment;

// Spec LG-006, rule 15, re-based on the zone map by spec 031. The LeadGen BFF compiles against
// the Access SDK and the shared BFF persistence owner, so a change to either - or to their tests -
// must run LeadGen's gate, and still Platform's (Architecture 07, Path-scoped triggers and Merge
// gating). pipelines/test-zones.json is the source of truth: it names each zone's sources, tests
// and shared groups, both pipelines pass the zone, and the CD trigger watches the same sources.
// The Terraform path_filters are derived from the map and checked by the Terraform CI plan
// (spec 031, V2), not here.
public class BuildConfigurationTests
{
    // Files of the dependencies LG-006 adds, and of their unit tests.
    private static readonly string[] NewDependencies =
    [
        "/src/Access/Kmg.Lumini.Access.Sdk/ConfigureSdk.cs",
        "/src/Access/Kmg.Lumini.Access.Sdk/Applications/Queries/GetApplicationExistsQuery.cs",
        "/src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Sdk/HttpClient/HttpClientConfiguration.cs",
        "/src/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Bff.Infrastructure/Kmg.Lumini.BuildingBlocks.Bff.Infrastructure.csproj",
        "/test/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Sdk.UnitTests/Kmg.Lumini.BuildingBlocks.Sdk.UnitTests.csproj",
        "/test/BuildingBlocks/Kmg.Lumini.BuildingBlocks.Bff.UnitTests/Sessions/PersistenceModelTests.cs",
    ];

    [Fact]
    public void BuildConfiguration_NewDependencies_AreCoveredByLeadGenAndPlatformGates()
    {
        using var map = JsonDocument.Parse(RepositoryFile.Read("pipelines/test-zones.json"));

        foreach (var (service, zone) in new[] { ("leadgen", "LeadGen"), ("platform", "Platform") })
        {
            var coverage = Coverage(map.RootElement, zone);
            var cd = FlatYaml.Parse(RepositoryFile.Read($"pipelines/{service}.yml"));
            var ci = FlatYaml.Parse(RepositoryFile.Read($"pipelines/{service}-ci.yml"));

            // The zone, with the shared groups it lists, covers every new dependency and its tests.
            foreach (var path in NewDependencies)
            {
                var relative = path.TrimStart('/');
                coverage.Paths.ShouldContain(entry => Matches(entry, relative), $"{zone}'s zone does not cover {path}.");
            }

            // Both pipelines select their tests by the zone, not by a list of their own.
            ZoneOf(ci).ShouldBe(zone);
            ZoneOf(cd).ShouldBe(zone);

            // The CD trigger watches the zone's sources and its shared groups' sources.
            FlatYaml.Sequence(cd, "trigger.paths.include")
                .Where(path => path.StartsWith("src/", StringComparison.Ordinal))
                .ShouldBe(
                    coverage.Sources.Where(path => path.StartsWith("src/", StringComparison.Ordinal) && path.EndsWith('/'))
                        .Select(path => $"{path}**"),
                    ignoreOrder: true);

            coverage.Tests.ShouldContain($"test/{zone}/");
        }

        // LeadGen's zone still leaves LeadGenSearch and the rest of Access to their own gates.
        var leadGen = Coverage(map.RootElement, "LeadGen");
        leadGen.Paths.ShouldNotContain(entry => Matches(entry, "src/LeadGenSearch/Kmg.Lumini.LeadGenSearch.Api/Program.cs"));
        leadGen.Paths.ShouldNotContain(entry => Matches(entry, "src/Access/Kmg.Lumini.Access.Api/Program.cs"));
    }

    // A map path ending in '/' is a directory and matches everything below it; any other path is
    // one file (spec 031, M2).
    private static bool Matches(string entry, string path) =>
        entry.EndsWith('/') ? path.StartsWith(entry, StringComparison.Ordinal) : path == entry;

    // The zone's own sources and tests plus those of every shared group it lists.
    private static (IReadOnlyList<string> Sources, IReadOnlyList<string> Tests, IReadOnlyList<string> Paths) Coverage(
        JsonElement map, string zone)
    {
        map.GetProperty("zones").TryGetProperty(zone, out var entry).ShouldBeTrue($"No '{zone}' zone in the map.");

        var groups = new List<JsonElement> { entry };
        foreach (var name in Strings(entry, "shared"))
        {
            map.GetProperty("shared").TryGetProperty(name, out var group).ShouldBeTrue($"No '{name}' shared group in the map.");
            groups.Add(group);
        }

        var sources = groups.SelectMany(group => Strings(group, "sources")).ToList();
        var tests = groups.SelectMany(group => Strings(group, "tests")).ToList();

        return (sources, tests, [.. sources, .. tests]);
    }

    private static IReadOnlyList<string> Strings(JsonElement element, string property) =>
        element.GetProperty(property).EnumerateArray().Select(item => item.GetString()!).ToList();

    // The one zone the pipeline's test step passes; no test step may still list its own paths.
    private static string ZoneOf(IReadOnlyDictionary<string, string> pipeline)
    {
        pipeline.Keys.ShouldNotContain(
            key => key.Contains(".parameters.testPaths[", StringComparison.Ordinal),
            "The pipeline still lists test paths of its own.");

        var zones = pipeline.Where(entry => entry.Key.EndsWith(".parameters.zone", StringComparison.Ordinal)).ToList();
        zones.Count.ShouldBe(1, "Expected one test step.");

        return zones[0].Value;
    }
}
