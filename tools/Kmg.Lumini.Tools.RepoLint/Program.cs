using System.Diagnostics;
using System.Text;
using Kmg.Lumini.Tools.RepoLint;

// Composition root: the file system and git. Every rule is a pure function in Rules/Slnx/DocsIndex/TestZones;
// the tests command's I/O is TestZonesCommand.

var usage =
    $"""
    Usage:
      dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- index
          Regenerate docs/.index/ (ids.tsv, sections.tsv, README.md).
      dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- check [--only <rule>[,<rule>...]]
          Print one line per violation and exit 1 if there is any.
          Rules: index-stale, section-size, spec-budget, decision-row, slnx-mirror,
                 banned-package, test-name, zone-map, static-credential.
    {TestZonesCommand.Usage}
      Option --root <dir> sets the repository root (default: the nearest parent with Lumini.slnx).
    """;

var arguments = args.ToList();
string? root = null;
var rootIndex = arguments.IndexOf("--root");
if (rootIndex >= 0)
{
    if (rootIndex + 1 >= arguments.Count) return Fail("--root needs a directory");
    root = Path.GetFullPath(arguments[rootIndex + 1]);
    arguments.RemoveRange(rootIndex, 2);
}

root ??= FindRoot(Directory.GetCurrentDirectory());
if (root is null) return Fail($"no {Slnx.SolutionPath} found in the current directory or its parents");

if (arguments.Count == 0 || arguments[0] is "-h" or "--help" or "help")
{
    Console.WriteLine(usage);
    return arguments.Count == 0 ? 2 : 0;
}

var files = RepoFiles(root);

switch (arguments[0])
{
    case "index":
    {
        foreach (var (path, content) in GenerateIndex())
        {
            var full = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Console.WriteLine($"wrote {path}");
        }

        return 0;
    }

    case "check":
    {
        var selected = Rules.All.ToList();
        var onlyIndex = arguments.IndexOf("--only");
        if (onlyIndex >= 0)
        {
            if (onlyIndex + 1 >= arguments.Count) return Fail("--only needs a comma-separated list of rules");
            selected = arguments[onlyIndex + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            var unknown = selected.Except(Rules.All).ToList();
            if (unknown.Count > 0) return Fail($"unknown rule(s): {string.Join(", ", unknown)}; known: {string.Join(", ", Rules.All)}");
        }

        var violations = new List<Violation>();
        foreach (var rule in Rules.All.Where(selected.Contains))
        {
            violations.AddRange(Check(rule));
        }

        foreach (var violation in violations)
        {
            Console.WriteLine(violation);
        }

        Console.Error.WriteLine(violations.Count == 0
            ? $"repo-lint: {selected.Count} rule(s) passed"
            : $"repo-lint: {violations.Count} violation(s)");
        return violations.Count == 0 ? 0 : 1;
    }

    case "tests":
        return TestZonesCommand.Run(root, files, arguments.Skip(1).ToList());

    default:
        return Fail($"unknown command '{arguments[0]}'\n{usage}");
}

IEnumerable<Violation> Check(string rule) => rule switch
{
    Rules.IndexStale => CheckIndexStale(),
    Rules.SectionSize => ForFiles(Rules.IsSectionSizeFile, Rules.CheckSectionSize),
    Rules.SpecBudget => ForFiles(Rules.IsActiveSpec, Rules.CheckSpecBudget),
    Rules.DecisionRow => ForFiles(p => p == Rules.DecisionsPath, Rules.CheckDecisionRows),
    Rules.SlnxMirror => Slnx.Check(
        Slnx.Parse(Read(Slnx.SolutionPath)), files, p => File.Exists(Path.Combine(root, p))),
    Rules.BannedPackage => ForFiles(Rules.IsPackageFile, Rules.CheckBannedPackages),
    Rules.TestName => ForFiles(Rules.IsTestFile, Rules.CheckTestNames),
    Rules.ZoneMap => CheckZoneMap(),
    Rules.StaticCredential => ForFiles(Rules.IsStaticCredentialFile, Rules.CheckStaticCredentials),
    _ => throw new InvalidOperationException(rule),
};

IEnumerable<Violation> ForFiles(Func<string, bool> select, Func<string, string, IEnumerable<Violation>> check) =>
    files.Where(select).Where(Exists).SelectMany(path => check(path, Read(path)));

IEnumerable<Violation> CheckIndexStale()
{
    foreach (var (path, expected) in GenerateIndex())
    {
        var actual = Exists(path) ? Read(path).Replace("\r\n", "\n") : null;
        if (actual != expected)
        {
            yield return new Violation(Rules.IndexStale, path, null, actual is null
                ? "missing; run 'dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- index' and commit docs/.index"
                : "differs from the generated index; run 'dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- index' and commit docs/.index");
        }
    }
}

IEnumerable<Violation> CheckZoneMap()
{
    if (!Exists(TestZones.MapPath)) return [new Violation(Rules.ZoneMap, TestZones.MapPath, null, "missing")];
    var parsed = TestZones.Parse(Read(TestZones.MapPath));
    return parsed.Map is null
        ? [new Violation(Rules.ZoneMap, TestZones.MapPath, null, parsed.Error!)]
        : TestZones.CheckZoneMap(parsed.Map, files);
}

IReadOnlyDictionary<string, string> GenerateIndex()
{
    var docs = files
        .Where(p => DocsIndex.IsIdSource(p) || DocsIndex.IsSectionSource(p))
        .Where(Exists)
        .ToDictionary(p => p, Read, StringComparer.Ordinal);
    return DocsIndex.Build(docs);
}

bool Exists(string path) => File.Exists(Path.Combine(root, path));

string Read(string path) => File.ReadAllText(Path.Combine(root, path), Encoding.UTF8);

static string? FindRoot(string start)
{
    for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
    {
        if (File.Exists(Path.Combine(directory.FullName, Slnx.SolutionPath))) return directory.FullName;
    }

    return null;
}

// Tracked files plus new ones not ignored, so a file added but not yet committed is checked too.
static IReadOnlyList<string> RepoFiles(string root)
{
    var start = new ProcessStartInfo("git", "ls-files -z --cached --others --exclude-standard")
    {
        WorkingDirectory = root,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8,
        UseShellExecute = false,
    };
    using var process = Process.Start(start) ?? throw new InvalidOperationException("git could not be started");
    var output = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"git ls-files failed: {process.StandardError.ReadToEnd()}");
    }

    return output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.Ordinal)
        .Order(StringComparer.Ordinal)
        .ToList();
}

static int Fail(string message)
{
    Console.Error.WriteLine($"repo-lint: {message}");
    return 2;
}
