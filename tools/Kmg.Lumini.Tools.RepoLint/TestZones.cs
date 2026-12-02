using System.Text.Json;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>A group of shared code (BuildingBlocks, ServiceDefaults, an SDK) and the tests that cover it.</summary>
internal sealed record SharedGroup(string Name, IReadOnlyList<string> Sources, IReadOnlyList<string> Tests);

/// <summary>A zone: the sources its gate watches, its own tests and the shared groups it depends on.</summary>
internal sealed record TestZone(
    string Name, IReadOnlyList<string> Sources, IReadOnlyList<string> Tests, IReadOnlyList<string> Shared);

/// <summary>pipelines/test-zones.json: which test projects belong to each zone.</summary>
internal sealed record ZoneMap(
    IReadOnlyList<string> AlwaysFull, IReadOnlyList<SharedGroup> Shared, IReadOnlyList<TestZone> Zones);

/// <summary>The parsed map, or why it could not be parsed.</summary>
internal sealed record ZoneMapResult(ZoneMap? Map, string? Error);

/// <summary>
/// The changed files a selection reads, or the reason they are unavailable (not a pull request,
/// a git command failed, ...). A path is repo-root-relative with '/' separators.
/// </summary>
internal sealed record Changes(IReadOnlyList<string>? Files, string? UnavailableReason)
{
    public static Changes Of(IEnumerable<string> files) => new(files.ToList(), null);

    public static Changes Unavailable(string reason) => new(null, reason);
}

/// <summary>The selected test paths (directories end in '/') and why; Error is set when nothing could be selected.</summary>
internal sealed record Selection(IReadOnlyList<string> TestPaths, string Reason, string? Error = null);

/// <summary>
/// The zone map and its selection rules (spec 031): a zone's full set, the PR selection with its
/// fail-safe, the zones a change touches, the test projects under the selected paths and the
/// zone-map rule. Pure; TestZonesCommand does the git and process I/O.
/// </summary>
internal static class TestZones
{
    public const string MapPath = "pipelines/test-zones.json";

    /// <summary>A directory path (ending in '/') matches by ordinal prefix, a file path by equality.</summary>
    public static bool Matches(string file, string path) =>
        path.EndsWith('/') ? file.StartsWith(path, StringComparison.Ordinal) : file == path;

    private static bool Under(string file, IEnumerable<string> paths) => paths.Any(path => Matches(file, path));

    public static ZoneMapResult Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return Invalid("the root is not an object");

            var alwaysFull = Strings(root, "alwaysFull", "the map");
            var shared = new List<SharedGroup>();
            foreach (var group in Object(root, "shared", "the map").EnumerateObject())
            {
                var where = $"shared group '{group.Name}'";
                shared.Add(new SharedGroup(group.Name, Strings(group.Value, "sources", where), Strings(group.Value, "tests", where)));
            }

            var zones = new List<TestZone>();
            foreach (var zone in Object(root, "zones", "the map").EnumerateObject())
            {
                var where = $"zone '{zone.Name}'";
                zones.Add(new TestZone(zone.Name, Strings(zone.Value, "sources", where),
                    Strings(zone.Value, "tests", where), Strings(zone.Value, "shared", where)));
            }

            return new ZoneMapResult(new ZoneMap(alwaysFull, shared, zones), null);
        }
        catch (JsonException exception)
        {
            return Invalid(exception.Message);
        }
        catch (FormatException exception)
        {
            return Invalid(exception.Message);
        }

        static ZoneMapResult Invalid(string why) => new(null, $"{MapPath} does not parse: {why}");
    }

    private static JsonElement Object(JsonElement element, string name, string where)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException($"{where} has no object '{name}'");
        }

        return value;
    }

    private static IReadOnlyList<string> Strings(JsonElement element, string name, string where)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException($"{where} has no array '{name}'");
        }

        return value.EnumerateArray()
            .Select(item => item.ValueKind == JsonValueKind.String
                ? item.GetString()!
                : throw new FormatException($"{where}: '{name}' holds a value that is not a string"))
            .ToList();
    }

    /// <summary>The zone with this name, matched case-insensitively, or null.</summary>
    public static TestZone? Find(ZoneMap map, string name) =>
        map.Zones.FirstOrDefault(zone => string.Equals(zone.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>A zone's full set: its own tests and the tests of every shared group it lists.</summary>
    public static IReadOnlyList<string> FullSet(ZoneMap map, TestZone zone) =>
        zone.Tests.Concat(GroupsOf(map, zone).SelectMany(group => group.Tests)).Distinct(StringComparer.Ordinal).ToList();

    private static IEnumerable<SharedGroup> GroupsOf(ZoneMap map, TestZone zone) =>
        zone.Shared.Select(name => map.Shared.FirstOrDefault(group => group.Name == name)).OfType<SharedGroup>();

    /// <summary>
    /// The PR selection for one zone (S1): its own tests, plus a shared group it lists when a changed
    /// file is under that group's sources or tests. The fail-safe (S2) returns the full set when the
    /// changes are unavailable, empty, or touch an alwaysFull path.
    /// </summary>
    public static Selection Select(ZoneMap map, string zoneName, Changes changes)
    {
        var zone = Find(map, zoneName);
        if (zone is null)
        {
            return new Selection([], string.Empty,
                $"unknown zone '{zoneName}'; known: {string.Join(", ", map.Zones.Select(z => z.Name))}");
        }

        var fullSetReason = FullSetReason(map, changes);
        if (fullSetReason is not null)
        {
            return new Selection(FullSet(map, zone), $"{zone.Name} full set ({Describe(zone.Shared)}) - {fullSetReason}");
        }

        return ForChanges(map, zone, changes.Files!);
    }

    private static Selection ForChanges(ZoneMap map, TestZone zone, IReadOnlyList<string> files)
    {
        var groups = GroupsOf(map, zone)
            .Where(group => files.Any(file => Under(file, group.Sources) || Under(file, group.Tests)))
            .ToList();
        var paths = zone.Tests.Concat(groups.SelectMany(group => group.Tests)).Distinct(StringComparer.Ordinal).ToList();
        var reason = groups.Count == 0
            ? $"{zone.Name} own tests - no change under a shared group it lists"
            : $"{zone.Name} own tests + {string.Join(", ", groups.Select(g => g.Name))} - changed files under those groups";
        return new Selection(paths, reason);
    }

    /// <summary>Why the changes call for a full set, or null when they can be selected from.</summary>
    private static string? FullSetReason(ZoneMap map, Changes changes)
    {
        if (changes.Files is null) return $"changes unavailable: {changes.UnavailableReason}";
        if (changes.Files.Count == 0) return "no changed files";
        var always = changes.Files.FirstOrDefault(file => Under(file, map.AlwaysFull));
        return always is null ? null : $"{always} is in alwaysFull";
    }

    private static string Describe(IReadOnlyList<string> shared) =>
        shared.Count == 0 ? "own tests" : $"own tests + {string.Join(", ", shared)}";

    /// <summary>
    /// The touched zones of a change (S3, S3a): a zone is touched when a changed file is under its
    /// sources or tests or those of a shared group it lists; the result is the union of the PR
    /// selection of every touched zone. Unavailable changes or an alwaysFull file select every
    /// zone's full set; no change, or a change no zone covers, selects nothing.
    /// </summary>
    public static Selection Touched(ZoneMap map, Changes changes)
    {
        if (changes.Files is { Count: 0 }) return new Selection([], "nothing - no changed files");

        var fullSetReason = FullSetReason(map, changes);
        if (fullSetReason is not null)
        {
            var all = map.Zones.SelectMany(zone => FullSet(map, zone)).Distinct(StringComparer.Ordinal).ToList();
            return new Selection(all, $"every zone's full set - {fullSetReason}");
        }

        var files = changes.Files!;
        var touched = map.Zones
            .Where(zone => files.Any(file => Under(file, zone.Sources) || Under(file, zone.Tests)
                || GroupsOf(map, zone).Any(group => Under(file, group.Sources) || Under(file, group.Tests))))
            .ToList();
        if (touched.Count == 0) return new Selection([], "nothing - no zone covers the changed files");

        var selections = touched.Select(zone => ForChanges(map, zone, files)).ToList();
        return new Selection(
            selections.SelectMany(s => s.TestPaths).Distinct(StringComparer.Ordinal).ToList(),
            $"touched {string.Join(", ", touched.Select(z => z.Name))}: {string.Join("; ", selections.Select(s => s.Reason))}");
    }

    /// <summary>Every *.UnitTests.csproj or *.IntegrationTests.csproj under the test paths, sorted, without duplicates.</summary>
    public static IReadOnlyList<string> Projects(IEnumerable<string> files, IReadOnlyList<string> testPaths) =>
        files
            .Where(IsTestProject)
            .Where(file => Under(file, testPaths))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

    private static bool IsTestProject(string file) =>
        file.EndsWith(".UnitTests.csproj", StringComparison.Ordinal)
        || file.EndsWith(".IntegrationTests.csproj", StringComparison.Ordinal);

    /// <summary>
    /// The zone-map rule (S4): a test project under test/ no tests path covers, a mapped path that is
    /// not in the repository files, a zone naming an unknown shared group, a directory path without
    /// its trailing '/'.
    /// </summary>
    public static IEnumerable<Violation> CheckZoneMap(ZoneMap map, IReadOnlyList<string> files)
    {
        var testPaths = map.Zones.SelectMany(zone => zone.Tests).Concat(map.Shared.SelectMany(group => group.Tests)).ToList();
        foreach (var project in files.Where(file => file.StartsWith("test/", StringComparison.Ordinal) && IsTestProject(file)))
        {
            if (!Under(project, testPaths))
            {
                yield return Violation($"{project} is under no zone's or shared group's tests; add it to the map");
            }
        }

        var mapped = map.AlwaysFull.Select(path => ("alwaysFull", path))
            .Concat(map.Shared.SelectMany(group => group.Sources.Concat(group.Tests).Select(path => ($"shared group {group.Name}", path))))
            .Concat(map.Zones.SelectMany(zone => zone.Sources.Concat(zone.Tests).Select(path => ($"zone {zone.Name}", path))));
        foreach (var (owner, path) in mapped)
        {
            if (files.Any(file => Matches(file, path))) continue;

            yield return !path.EndsWith('/') && files.Any(file => file.StartsWith(path + "/", StringComparison.Ordinal))
                ? Violation($"{owner}: {path} is a directory; end it with '/'")
                : Violation($"{owner}: {path} does not exist in the repository");
        }

        foreach (var zone in map.Zones)
        {
            foreach (var name in zone.Shared.Where(name => map.Shared.All(group => group.Name != name)))
            {
                yield return Violation($"zone {zone.Name} lists unknown shared group '{name}'");
            }
        }

        static Violation Violation(string message) => new(Rules.ZoneMap, MapPath, null, message);
    }
}
