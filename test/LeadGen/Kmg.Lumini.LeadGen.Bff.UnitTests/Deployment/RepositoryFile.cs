using System.Reflection;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.LeadGen.Bff.UnitTests.Deployment;

/// <summary>
/// A repository file this test project embeds (see its .csproj), read from assembly memory by
/// its path from the repository root.
/// </summary>
internal static class RepositoryFile
{
    public static string Read(string path)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(path)
            ?? throw new InvalidOperationException($"'{path}' is not embedded in the test assembly.");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd().ReplaceLineEndings("\n");
    }

    /// <summary>
    /// The C# statement that starts with <paramref name="start"/>, up to its semicolon - enough
    /// for the fluent resource declarations of the AppHost, whose arguments hold no semicolon.
    /// </summary>
    public static string Statement(string source, string start)
    {
        var from = source.IndexOf(start, StringComparison.Ordinal);
        from.ShouldBeGreaterThanOrEqualTo(0, $"'{start}' is not in the file.");

        return source[from..(source.IndexOf(';', from) + 1)];
    }
}

/// <summary>
/// The subset of YAML the deploy values and pipelines use - block mappings, block sequences of
/// scalars or mappings, quoted or plain scalars, comments and block scalars - flattened to
/// <c>a.b[0].c</c> paths. Enough to read what the files declare without a YAML dependency.
/// </summary>
internal static class FlatYaml
{
    private static readonly Regex KeyLine = new(@"^(?<key>[^\s:#""'-][^:]*?):(?:\s+(?<value>.*))?$");

    public static IReadOnlyDictionary<string, string> Parse(string yaml)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var counters = new Dictionary<string, int>(StringComparer.Ordinal);
        var stack = new List<(int Indent, string Path)> { (-1, string.Empty) };
        int? blockScalarIndent = null;

        foreach (var raw in yaml.Split('\n'))
        {
            var indent = raw.Length - raw.TrimStart(' ').Length;
            var content = StripComment(raw.Trim());

            if (blockScalarIndent is { } block)
            {
                if (content.Length == 0 || indent > block)
                {
                    continue;
                }

                blockScalarIndent = null;
            }

            if (content.Length == 0)
            {
                continue;
            }

            var isItem = content == "-" || content.StartsWith("- ", StringComparison.Ordinal);
            // A key closes everything opened at its indent or deeper; an item keeps the key that
            // opened its sequence at the same indent (YAML's compact form) but closes the
            // previous item.
            while (stack[^1].Indent > indent || (stack[^1].Indent == indent && (!isItem || stack[^1].Path.EndsWith(']'))))
            {
                stack.RemoveAt(stack.Count - 1);
            }

            var parent = stack[^1].Path;

            if (isItem)
            {
                counters.TryGetValue(parent, out var index);
                counters[parent] = index + 1;
                var item = $"{parent}[{index}]";
                var rest = content[1..].Trim();

                if (KeyLine.IsMatch(rest))
                {
                    stack.Add((indent, item));
                    indent += 2;
                    parent = item;
                    content = rest;
                }
                else
                {
                    result[item] = Unquote(rest);
                    continue;
                }
            }

            var match = KeyLine.Match(content);
            if (!match.Success)
            {
                continue;
            }

            var path = parent.Length == 0 ? match.Groups["key"].Value : $"{parent}.{match.Groups["key"].Value}";
            var value = match.Groups["value"].Value.Trim();

            if (value.Length == 0)
            {
                stack.Add((indent, path));
            }
            else if (value[0] is '|' or '>')
            {
                blockScalarIndent = indent;
            }
            else
            {
                result[path] = Unquote(value);
            }
        }

        return result;
    }

    /// <summary>The scalar items of the sequence at <paramref name="path"/>, in order.</summary>
    public static IReadOnlyList<string> Sequence(IReadOnlyDictionary<string, string> yaml, string path) =>
        yaml.Where(entry => Regex.IsMatch(entry.Key, $@"^{Regex.Escape(path)}\[\d+\]$"))
            .OrderBy(entry => int.Parse(entry.Key[(path.Length + 1)..^1], System.Globalization.CultureInfo.InvariantCulture))
            .Select(entry => entry.Value)
            .ToList();

    private static string StripComment(string line)
    {
        if (line.StartsWith('#'))
        {
            return string.Empty;
        }

        var quote = '\0';
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quote != '\0')
            {
                quote = c == quote ? '\0' : quote;
            }
            else if (c is '"' or '\'')
            {
                quote = c;
            }
            else if (c == '#' && line[i - 1] == ' ')
            {
                return line[..i].TrimEnd();
            }
        }

        return line;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && value[0] is '"' or '\'' && value[^1] == value[0] ? value[1..^1] : value;
}
