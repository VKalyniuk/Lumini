using System.Text;

namespace Kmg.Lumini.Notifications.Domain.Templates;

/// <summary>
/// Reads the <c>{{Name}}</c> placeholders in a template's text. There is nothing else to the
/// syntax: no conditions, loops, filters or expressions, and no escaping (spec 026).
/// </summary>
internal static class PlaceholderText
{
    private const string Open = "{{";
    private const string Close = "}}";

    /// <summary>
    /// The placeholder names in <paramref name="text"/>, in order, one entry per occurrence.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The text holds an unknown name, a name with spaces, or a <c>{{</c> or <c>}}</c> without
    /// its pair.
    /// </exception>
    public static IReadOnlyList<string> NamesIn(string text, string part, string paramName)
    {
        var names = new List<string>();
        Scan(text, part, paramName, names.Add, _ => { });
        return names;
    }

    /// <summary>
    /// The text with every placeholder replaced by <paramref name="valueOf"/>'s answer, in one
    /// pass, so a value that itself looks like a placeholder is never replaced again.
    /// </summary>
    public static string Replace(string text, Func<string, string> valueOf)
    {
        var result = new StringBuilder(text.Length);
        Scan(
            text,
            "text",
            nameof(text),
            name => result.Append(valueOf(name)),
            literal => result.Append(literal));
        return result.ToString();
    }

    private static void Scan(
        string text,
        string part,
        string paramName,
        Action<string> onPlaceholder,
        Action<string> onLiteral)
    {
        var position = 0;
        while (position < text.Length)
        {
            var open = text.IndexOf(Open, position, StringComparison.Ordinal);
            var close = text.IndexOf(Close, position, StringComparison.Ordinal);

            if (close >= 0 && (open < 0 || close < open))
            {
                throw new ArgumentException($"The {part} holds a '{Close}' with no '{Open}' before it.", paramName);
            }

            if (open < 0)
            {
                onLiteral(text[position..]);
                return;
            }

            onLiteral(text[position..open]);

            var end = text.IndexOf(Close, open + Open.Length, StringComparison.Ordinal);
            if (end < 0)
            {
                throw new ArgumentException($"The {part} holds a '{Open}' with no '{Close}' after it.", paramName);
            }

            var name = text[(open + Open.Length)..end];
            if (!EmailTemplate.Placeholders.Contains(name, StringComparer.Ordinal))
            {
                throw new ArgumentException(
                    $"The {part} holds the unknown placeholder '{Open}{name}{Close}'. The placeholders are "
                    + string.Join(", ", EmailTemplate.Placeholders.Select(known => Open + known + Close))
                    + "; names are case-sensitive and take no spaces.",
                    paramName);
            }

            onPlaceholder(name);
            position = end + Close.Length;
        }
    }

    /// <summary>A placeholder as it is written in a template.</summary>
    public static string Written(string name) => Open + name + Close;
}
