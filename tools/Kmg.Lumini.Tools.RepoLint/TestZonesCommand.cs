using System.Diagnostics;
using System.Text;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>
/// The `tests` command (spec 031): reads the zone map and the changed files from git, prints the
/// selected test projects one per line on stdout and the reason on stderr, and with --run runs
/// `dotnet test` on each. The selection itself is TestZones, a pure function.
/// </summary>
internal static class TestZonesCommand
{
    public const string Usage =
        """
          dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests <Zone> [--pr] [--run [--no-build]]
          dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- tests --changed-from <ref> [--run [--no-build]]
              Print the test projects of a zone (its full set; with --pr only those a pull request's
              changes call for), or of the zones changed since <ref>, one per line, from
              pipelines/test-zones.json. --run runs dotnet test on each.
        """;

    /// <summary>Exit code: 0 done, 1 a test run failed, 2 bad arguments or an unreadable map.</summary>
    public static int Run(string root, IReadOnlyList<string> files, IReadOnlyList<string> arguments)
    {
        string? zone = null;
        string? changedFrom = null;
        bool pullRequest = false, run = false, noBuild = false;
        for (var i = 0; i < arguments.Count; i++)
        {
            switch (arguments[i])
            {
                case "--pr": pullRequest = true; break;
                case "--run": run = true; break;
                case "--no-build": noBuild = true; break;
                case "--changed-from":
                    if (i + 1 >= arguments.Count || arguments[i + 1].StartsWith("--", StringComparison.Ordinal))
                        return Fail("--changed-from needs a git ref");
                    changedFrom = arguments[++i];
                    break;
                default:
                    if (arguments[i].StartsWith("--", StringComparison.Ordinal)) return Fail($"unknown option '{arguments[i]}'");
                    if (zone is not null) return Fail($"one zone only, got '{zone}' and '{arguments[i]}'");
                    zone = arguments[i];
                    break;
            }
        }

        if (zone is null && changedFrom is null) return Fail("tests needs a zone or --changed-from <ref>");
        if (zone is not null && changedFrom is not null) return Fail("tests takes a zone or --changed-from, not both");
        if (changedFrom is not null && pullRequest) return Fail("--pr applies to a zone, not to --changed-from");
        if (noBuild && !run) return Fail("--no-build applies to --run only");

        var mapFile = Path.Combine(root, TestZones.MapPath);
        if (!File.Exists(mapFile)) return Fail($"{TestZones.MapPath} not found");
        var parsed = TestZones.Parse(File.ReadAllText(mapFile, Encoding.UTF8));
        if (parsed.Map is null) return Fail(parsed.Error!);

        var selection = zone is not null
            ? TestZones.Select(parsed.Map, zone, pullRequest ? PullRequestChanges(root) : Changes.Unavailable("not a pull request (no --pr)"))
            : TestZones.Touched(parsed.Map, ChangedFrom(root, changedFrom!));
        if (selection.Error is not null) return Fail(selection.Error);

        Console.Error.WriteLine($"selection: {selection.Reason}");
        var projects = TestZones.Projects(files, selection.TestPaths);
        foreach (var project in projects)
        {
            Console.WriteLine(project);
        }

        if (!run) return 0;

        if (projects.Count == 0)
        {
            Console.WriteLine("tests: none selected");
            return 0;
        }

        var failed = 0;
        foreach (var project in projects)
        {
            var test = new ProcessStartInfo("dotnet") { WorkingDirectory = root, UseShellExecute = false };
            foreach (var argument in new[] { "test", project, "--no-restore" }.Concat(noBuild ? ["--no-build"] : []))
            {
                test.ArgumentList.Add(argument);
            }

            using var process = Process.Start(test) ?? throw new InvalidOperationException("dotnet could not be started");
            process.WaitForExit();
            if (process.ExitCode != 0) failed++;
        }

        if (failed > 0) Console.Error.WriteLine($"tests: {failed} of {projects.Count} project(s) failed");
        return failed == 0 ? 0 : 1;
    }

    // The build-validation merge commit: HEAD's first parent is the target branch.
    private static Changes PullRequestChanges(string root)
    {
        var parents = Git(root, "rev-list", "--parents", "-n", "1", "HEAD");
        if (parents.Error is not null) return Changes.Unavailable(parents.Error);
        if (parents.Output.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length != 3)
            return Changes.Unavailable("HEAD is not a two-parent merge commit");

        var diff = Git(root, "diff", "--name-only", "--no-renames", "-z", "HEAD^1", "HEAD");
        return diff.Error is not null ? Changes.Unavailable(diff.Error) : Changes.Of(Split(diff.Output));
    }

    // The branch since its merge base with <ref>, plus uncommitted and untracked files.
    private static Changes ChangedFrom(string root, string reference)
    {
        string[][] commands =
        [
            ["diff", "--name-only", "--no-renames", "-z", $"{reference}...HEAD"],
            ["diff", "--name-only", "--no-renames", "-z", "HEAD"],
            ["ls-files", "-z", "--others", "--exclude-standard"],
        ];
        var files = new List<string>();
        foreach (var command in commands)
        {
            var result = Git(root, command);
            if (result.Error is not null) return Changes.Unavailable(result.Error);
            files.AddRange(Split(result.Output));
        }

        return Changes.Of(files.Distinct(StringComparer.Ordinal));
    }

    private static IEnumerable<string> Split(string output) =>
        output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(path => path.Replace('\\', '/'));

    private static (string Output, string? Error) Git(string root, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(start);
            if (process is null) return (string.Empty, "git could not be started");
            var errorTask = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            // The first line only: the reason lands in the one-line "selection:" message.
            var error = errorTask.Result.Trim().Split('\n')[0].Trim();
            return process.ExitCode == 0
                ? (output, null)
                : (string.Empty, $"git {string.Join(' ', arguments)} failed: {(error.Length > 0 ? error : $"exit {process.ExitCode}")}");
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            return (string.Empty, $"git could not be started: {exception.Message}");
        }
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"repo-lint: {message}");
        return 2;
    }
}
