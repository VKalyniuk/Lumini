using System.Text;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>Builds docs/.index/*: the ID definitions and the section map. Pure and deterministic.</summary>
internal static class DocsIndex
{
    public const string Directory = "docs/.index";
    public const string IdsPath = Directory + "/ids.tsv";
    public const string SectionsPath = Directory + "/sections.tsv";
    public const string ReadmePath = Directory + "/README.md";

    private static readonly Regex QuantSpecFile = new(@"^docs/Quant/spec/[^/]+\.md$", RegexOptions.CultureInvariant);
    private static readonly Regex ArchitectureFile = new(@"^docs/Architecture/.+\.md$", RegexOptions.CultureInvariant);
    private static readonly Regex QuantFile = new(@"^docs/Quant/.+\.md$", RegexOptions.CultureInvariant);
    private static readonly Regex LeadGenFile = new(@"^docs/LeadGen/.+\.md$", RegexOptions.CultureInvariant);
    private static readonly Regex SpecsTopFile = new(@"^docs/Specs/[^/]+\.md$", RegexOptions.CultureInvariant);
    private static readonly Regex NaturalChunk = new(@"\d+|\D+", RegexOptions.CultureInvariant);

    /// <summary>Files whose ID definitions go into ids.tsv (Quant's product spec and the architecture docs).</summary>
    public static bool IsIdSource(string path) => QuantSpecFile.IsMatch(path) || ArchitectureFile.IsMatch(path);

    /// <summary>Files whose headings go into sections.tsv (architecture, Quant, LeadGen, active specs and the Specs README/template).</summary>
    public static bool IsSectionSource(string path) =>
        ArchitectureFile.IsMatch(path) || QuantFile.IsMatch(path) || LeadGenFile.IsMatch(path) ||
        SpecsTopFile.IsMatch(path);

    /// <summary>The three index files, keyed by repo-relative path, with LF line endings.</summary>
    public static IReadOnlyDictionary<string, string> Build(IReadOnlyDictionary<string, string> docs)
    {
        var idRows = new List<(string Id, string Path, int Line, string Row)>();
        var sectionRows = new List<(string Path, int Line, string Row)>();

        foreach (var (path, content) in docs)
        {
            var lines = Markdown.Lines(content);
            if (IsIdSource(path))
            {
                foreach (var definition in Markdown.IdDefinitions(lines))
                {
                    idRows.Add((definition.Id, path, definition.Line,
                        $"{definition.Id}\t{path}:{definition.Line}\t{Markdown.Excerpt(definition.LineText)}"));
                }
            }

            if (IsSectionSource(path))
            {
                foreach (var section in Markdown.Sections(lines))
                {
                    var heading = section.Heading.Replace('\t', ' ');
                    sectionRows.Add((path, section.StartLine,
                        $"{path}\t{heading}\t{section.StartLine}-{section.EndLine}\t{section.Bytes}"));
                }
            }
        }

        var ids = idRows
            .OrderBy(r => r.Id, NaturalComparer.Instance)
            .ThenBy(r => r.Path, StringComparer.Ordinal)
            .ThenBy(r => r.Line)
            .Select(r => r.Row);
        var sections = sectionRows
            .OrderBy(r => r.Path, StringComparer.Ordinal)
            .ThenBy(r => r.Line)
            .Select(r => r.Row);

        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [IdsPath] = JoinLines(ids),
            [SectionsPath] = JoinLines(sections),
            [ReadmePath] = Readme,
        };
    }

    private static string JoinLines(IEnumerable<string> rows)
    {
        var builder = new StringBuilder();
        foreach (var row in rows)
        {
            builder.Append(row).Append('\n');
        }

        return builder.ToString();
    }

    /// <summary>Orders "DEC-2" before "DEC-12": digit runs compare as numbers, the rest ordinally.</summary>
    internal sealed class NaturalComparer : IComparer<string>
    {
        public static readonly NaturalComparer Instance = new();

        public int Compare(string? x, string? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            var a = NaturalChunk.Matches(x);
            var b = NaturalChunk.Matches(y);
            for (var i = 0; i < Math.Min(a.Count, b.Count); i++)
            {
                var ca = a[i].Value;
                var cb = b[i].Value;
                int result;
                if (char.IsAsciiDigit(ca[0]) && char.IsAsciiDigit(cb[0]))
                {
                    var ta = ca.TrimStart('0');
                    var tb = cb.TrimStart('0');
                    result = ta.Length != tb.Length
                        ? ta.Length.CompareTo(tb.Length)
                        : string.CompareOrdinal(ta, tb);
                    if (result == 0) result = ca.Length.CompareTo(cb.Length);
                }
                else
                {
                    result = string.CompareOrdinal(ca, cb);
                }

                if (result != 0) return result;
            }

            return a.Count != b.Count ? a.Count.CompareTo(b.Count) : string.CompareOrdinal(x, y);
        }
    }

    private static readonly string Readme =
        """
        # Docs index

        Generated by `dotnet run --project tools/Kmg.Lumini.Tools.RepoLint -- index`. Do not edit by
        hand: CI (`pipelines/repo-lint.yml`) fails a PR whose index differs from what the tool
        generates, so regenerate and commit it with any change under `docs/`.

        Use it to read a document by section instead of whole.

        ## ids.tsv

        One row per place an ID is defined (`DEC-12`, `UX-03`, `ENG-61`, `DS-16`, `A11Y-02`,
        `LAB01`, `LAB01-3`, `O-05`, `D12`, ...) in `docs/Quant/spec/*.md` and
        `docs/Architecture/**/*.md`: a table row whose first cell is the ID, a heading that starts
        with it, or a line that starts with it in bold. Mentions elsewhere are not listed.

            <ID> TAB <path>:<line> TAB <first 100 characters of the defining line>

        Find a definition, then read around it:

            grep $'^DEC-112\t' docs/.index/ids.tsv
            sed -n '<line>,<line+5>p' <path>

        In PowerShell: `Select-String '^DEC-112\t' docs/.index/ids.tsv`.

        ## sections.tsv

        One row per heading in `docs/Architecture/**`, `docs/Quant/**`, `docs/LeadGen/**` and
        `docs/Specs/*.md` (active specs, README and template; not the archive). A section runs
        from its heading to the line before the next heading of any level.

            <path> TAB <heading line> TAB <start>-<end> TAB <bytes>

        Find a section, then read only its lines:

            grep -i 'lab-framework' docs/.index/sections.tsv
            sed -n '<start>,<end>p' <path>

        """.Replace("\r\n", "\n");
}
