using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>One project or file registered in Lumini.slnx, with the solution folder it sits in.</summary>
internal sealed record SlnxEntry(string Folder, string Path, bool IsProject);

/// <summary>
/// The slnx-mirror rule: solution folders mirror the disk. A project sits in the folder of its
/// zone (src/Access/X/X.csproj under /src/Access/), a file in the folder of its directory
/// (docs/Specs/README.md under /docs/Specs/), and a repo-root file under /SolutionItems/. Pure.
/// </summary>
internal static class Slnx
{
    public const string SolutionPath = "Lumini.slnx";
    public const string RootItemsFolder = "/SolutionItems/";

    private static readonly Regex RequiredProject = new(@"^(src|test|tools)/.+\.csproj$", RegexOptions.CultureInvariant);
    private static readonly Regex RequiredDoc = new(@"^docs/.+\.md$", RegexOptions.CultureInvariant);

    public static IReadOnlyList<SlnxEntry> Parse(string xml)
    {
        var document = XDocument.Parse(xml);
        var entries = new List<SlnxEntry>();
        foreach (var folder in document.Descendants("Folder"))
        {
            var name = (string?)folder.Attribute("Name") ?? string.Empty;
            foreach (var child in folder.Elements())
            {
                var path = (string?)child.Attribute("Path");
                if (path is null)
                {
                    continue;
                }

                if (child.Name.LocalName is "Project" or "File")
                {
                    entries.Add(new SlnxEntry(name, path.Replace('\\', '/'), child.Name.LocalName == "Project"));
                }
            }
        }

        // Projects outside any folder are registered at the solution root.
        foreach (var project in document.Root?.Elements("Project") ?? [])
        {
            var path = (string?)project.Attribute("Path");
            if (path is not null)
            {
                entries.Add(new SlnxEntry("/", path.Replace('\\', '/'), true));
            }
        }

        return entries;
    }

    /// <summary>The solution folder a path must sit in to mirror the disk.</summary>
    public static string ExpectedFolder(string path, bool isProject)
    {
        var directory = DirectoryOf(path);
        if (isProject)
        {
            // A project's own directory is not a solution folder: it sits in its zone's.
            directory = DirectoryOf(directory);
        }

        return directory.Length == 0 ? RootItemsFolder : "/" + directory + "/";
    }

    /// <summary>True when a repository file must be registered in the solution.</summary>
    public static bool IsRequired(string path) =>
        RequiredProject.IsMatch(path) || RequiredDoc.IsMatch(path) || (!path.Contains('/') && path != SolutionPath);

    public static IEnumerable<Violation> Check(
        IReadOnlyList<SlnxEntry> entries,
        IEnumerable<string> repoFiles,
        Func<string, bool> exists)
    {
        var registered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            registered.Add(entry.Path);
            if (!exists(entry.Path))
            {
                yield return new Violation(Rules.SlnxMirror, SolutionPath, null,
                    $"{entry.Path} is registered under {entry.Folder} but does not exist on disk");
                continue;
            }

            var expected = ExpectedFolder(entry.Path, entry.IsProject);
            if (!string.Equals(entry.Folder, expected, StringComparison.Ordinal))
            {
                yield return new Violation(Rules.SlnxMirror, entry.Path, null,
                    $"registered under solution folder {entry.Folder}, expected {expected}");
            }
        }

        foreach (var path in repoFiles.Where(IsRequired).Order(StringComparer.Ordinal))
        {
            if (!registered.Contains(path))
            {
                yield return new Violation(Rules.SlnxMirror, path, null,
                    $"not registered in {SolutionPath}; add it under {ExpectedFolder(path, path.EndsWith(".csproj", StringComparison.Ordinal))}");
            }
        }
    }

    private static string DirectoryOf(string path)
    {
        var slash = path.LastIndexOf('/');
        return slash < 0 ? string.Empty : path[..slash];
    }
}
