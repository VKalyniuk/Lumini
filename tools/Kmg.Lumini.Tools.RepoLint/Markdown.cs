using System.Text;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Tools.RepoLint;

/// <summary>A heading and the lines it owns, up to the next heading of any level.</summary>
/// <param name="Heading">The heading line as written, e.g. "## 3.2 Randomness".</param>
/// <param name="StartLine">1-based line of the heading.</param>
/// <param name="EndLine">1-based last line before the next heading, or the file's last line.</param>
/// <param name="Bytes">UTF-8 bytes of lines StartLine..EndLine, each counted with one LF.</param>
/// <param name="BytesWithoutIdRows">Bytes, not counting table rows whose first cell is an ID.</param>
internal sealed record Section(string Heading, int StartLine, int EndLine, int Bytes, int BytesWithoutIdRows);

/// <summary>Where an ID is defined: a table row, a heading or a bold line start.</summary>
internal sealed record IdDefinition(string Id, int Line, string LineText);

/// <summary>Markdown parsing for the docs index and the section-size rule. Pure.</summary>
internal static class Markdown
{
    // An ID: letters (digits allowed inside, ending in a letter - A11Y), then either a dash
    // and a number (DEC-12, O-05, A11Y-02) or two or more digits (LAB01, D12, L03), with an
    // optional letter suffix (UX-20a) and an optional "-n" sub-number (LAB01-3). Single-digit
    // forms without a dash (H0) are not IDs.
    private const string IdPattern =
        @"[A-Z](?:[A-Z0-9]*[A-Z])?(?:-\d+|\d{2,})[a-z]?(?:-\d+)?";

    private static readonly Regex HeadingRegex = new(@"^(#{1,6})\s+\S", RegexOptions.CultureInvariant);

    private static readonly Regex FenceRegex = new(@"^\s{0,3}(```|~~~)", RegexOptions.CultureInvariant);

    // | DEC-12 | ... or | **LAB01** | ...
    private static readonly Regex IdTableRowRegex = new(
        @"^\s*\|\s*\**(?<id>" + IdPattern + @")\**\s*\|", RegexOptions.CultureInvariant);

    // ## LAB01 - Distributions, ## 4.1 LAB01 ..., ### DEC-12: ...
    private static readonly Regex IdHeadingRegex = new(
        @"^#{1,6}\s+(?:\d+(?:\.\d+)*\.?\s+)?\**(?<id>" + IdPattern + @")(?![A-Za-z0-9'’-])",
        RegexOptions.CultureInvariant);

    // **LAB01-3** text, - **LAB01-3** text, 1. **DEC-12** text
    private static readonly Regex IdBoldRegex = new(
        @"^\s*(?:[-*+]\s+|\d+\.\s+)?\*\*(?<id>" + IdPattern + @")(?=\*\*|[\s:.,;)–—])",
        RegexOptions.CultureInvariant);

    private static readonly Regex WhitespaceRunRegex = new(@"\s+", RegexOptions.CultureInvariant);

    /// <summary>Splits text into lines, treating CRLF and LF alike; a final newline adds no line.</summary>
    public static string[] Lines(string text)
    {
        var normalized = text.Replace("\r\n", "\n");
        if (normalized.EndsWith('\n'))
        {
            normalized = normalized[..^1];
        }

        return normalized.Length == 0 ? [] : normalized.Split('\n');
    }

    /// <summary>True when the line is a table row whose first cell is an ID (| DEC-12 | ...).</summary>
    public static bool IsIdTableRow(string line) => IdTableRowRegex.IsMatch(line);

    /// <summary>
    /// For each line, whether it is inside a fenced code block (the fence lines included), where
    /// a "#" is not a heading.
    /// </summary>
    public static bool[] FencedLines(IReadOnlyList<string> lines)
    {
        var fenced = new bool[lines.Count];
        string? open = null;
        for (var i = 0; i < lines.Count; i++)
        {
            var match = FenceRegex.Match(lines[i]);
            if (open is null)
            {
                if (match.Success)
                {
                    open = match.Groups[1].Value;
                    fenced[i] = true;
                }
            }
            else
            {
                fenced[i] = true;
                if (match.Success && match.Groups[1].Value == open)
                {
                    open = null;
                }
            }
        }

        return fenced;
    }

    /// <summary>
    /// Every ATX heading outside code fences, each owning its lines up to the next heading of
    /// any level. Text before the first heading belongs to no section.
    /// </summary>
    public static IReadOnlyList<Section> Sections(IReadOnlyList<string> lines)
    {
        var fenced = FencedLines(lines);
        var starts = new List<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (!fenced[i] && HeadingRegex.IsMatch(lines[i]))
            {
                starts.Add(i);
            }
        }

        var sections = new List<Section>(starts.Count);
        for (var s = 0; s < starts.Count; s++)
        {
            var start = starts[s];
            var end = s + 1 < starts.Count ? starts[s + 1] - 1 : lines.Count - 1;
            var bytes = 0;
            var withoutIdRows = 0;
            for (var i = start; i <= end; i++)
            {
                var lineBytes = Encoding.UTF8.GetByteCount(lines[i]) + 1;
                bytes += lineBytes;
                if (!IsIdTableRow(lines[i]))
                {
                    withoutIdRows += lineBytes;
                }
            }

            sections.Add(new Section(lines[start].TrimEnd(), start + 1, end + 1, bytes, withoutIdRows));
        }

        return sections;
    }

    /// <summary>
    /// The places an ID is defined, outside code fences: a table row whose first cell is the ID,
    /// a heading that starts with the ID (after an optional section number), or a line that
    /// starts with the ID in bold. A mention anywhere else is not a definition.
    /// </summary>
    public static IReadOnlyList<IdDefinition> IdDefinitions(IReadOnlyList<string> lines)
    {
        var fenced = FencedLines(lines);
        var definitions = new List<IdDefinition>();
        for (var i = 0; i < lines.Count; i++)
        {
            if (fenced[i])
            {
                continue;
            }

            var line = lines[i];
            var match = IdTableRowRegex.Match(line);
            if (!match.Success)
            {
                match = IdHeadingRegex.Match(line);
            }

            if (!match.Success)
            {
                match = IdBoldRegex.Match(line);
            }

            if (match.Success)
            {
                definitions.Add(new IdDefinition(match.Groups["id"].Value, i + 1, line));
            }
        }

        return definitions;
    }

    /// <summary>A line cut to an index excerpt: tabs and pipes become spaces, runs collapse, at most max chars.</summary>
    public static string Excerpt(string line, int max = 100)
    {
        var text = WhitespaceRunRegex.Replace(line.Replace('|', ' ').Replace('\t', ' '), " ").Trim();
        if (text.Length <= max)
        {
            return text;
        }

        var cut = max;
        if (char.IsHighSurrogate(text[cut - 1]))
        {
            cut--;
        }

        return text[..cut].TrimEnd();
    }
}
