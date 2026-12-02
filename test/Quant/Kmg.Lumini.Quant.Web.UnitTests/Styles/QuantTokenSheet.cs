using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Kmg.Lumini.Quant.Web.UnitTests.Styles;

// The --quant-* declarations of a stylesheet, by the selector of the rule that declares them
// (spec Q-008, Acceptance). The stylesheet is an embedded resource of this assembly, so reading
// it touches no file system. Only what the token blocks need is parsed: comments are dropped,
// braces nest (an @media around a rule is transparent), and a declaration is recorded under its
// innermost selector. Rules with the same selector merge in source order, later wins, as the
// cascade does for equal specificity.
public sealed partial class QuantTokenSheet
{
    public const string AppCss = "Quant.Web.Styles.app.css";

    public const string Root = ":root";
    public const string LightTheme = ":root[data-theme=\"light\"]";
    public const string DarkTheme = ":root[data-theme=\"dark\"]";
    public const string DarkFallback = ":root:not([data-theme=\"light\"])";

    private readonly Dictionary<string, Dictionary<string, string>> _blocks;

    private QuantTokenSheet(Dictionary<string, Dictionary<string, string>> blocks) => _blocks = blocks;

    public static QuantTokenSheet App { get; } = Load(AppCss);

    public static QuantTokenSheet Load(string resourceName)
    {
        var assembly = typeof(QuantTokenSheet).Assembly;
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return Parse(reader.ReadToEnd());
    }

    public static QuantTokenSheet Parse(string css)
    {
        var blocks = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        var text = CommentPattern().Replace(css, " ");
        var preludes = new Stack<string>();
        var start = 0;

        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '{':
                    preludes.Push(Normalize(text[start..i]));
                    start = i + 1;
                    break;
                case '}':
                    Record(blocks, preludes, text[start..i]);
                    if (preludes.Count > 0)
                    {
                        preludes.Pop();
                    }

                    start = i + 1;
                    break;
                case ';':
                    Record(blocks, preludes, text[start..i]);
                    start = i + 1;
                    break;
            }
        }

        return new QuantTokenSheet(blocks);
    }

    // The tokens one rule (all rules with that selector) declares; empty if there is none.
    public IReadOnlyDictionary<string, string> Block(string selector) =>
        _blocks.TryGetValue(Normalize(selector), out var block)
            ? block
            : new Dictionary<string, string>(StringComparer.Ordinal);

    public bool HasBlock(string selector) => _blocks.ContainsKey(Normalize(selector));

    // Every selector that declares a --quant-* token.
    public IEnumerable<string> Selectors => _blocks.Keys;

    // The tokens in effect for a theme with full script: the base :root, then the theme's block.
    public IReadOnlyDictionary<string, string> Light => Resolve(Root, LightTheme);

    public IReadOnlyDictionary<string, string> Dark => Resolve(Root, DarkTheme);

    // Merges the named blocks in order, later wins.
    public IReadOnlyDictionary<string, string> Resolve(params string[] selectors)
    {
        var tokens = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var selector in selectors)
        {
            foreach (var (name, value) in Block(selector))
            {
                tokens[name] = value;
            }
        }

        return tokens;
    }

    private static void Record(
        Dictionary<string, Dictionary<string, string>> blocks, Stack<string> preludes, string declaration)
    {
        if (preludes.Count == 0)
        {
            return;
        }

        var colon = declaration.IndexOf(':');
        if (colon < 0)
        {
            return;
        }

        var name = declaration[..colon].Trim();
        if (!name.StartsWith("--quant-", StringComparison.Ordinal))
        {
            return;
        }

        var selector = preludes.Peek();
        if (!blocks.TryGetValue(selector, out var block))
        {
            block = new Dictionary<string, string>(StringComparer.Ordinal);
            blocks[selector] = block;
        }

        block[name] = Normalize(declaration[(colon + 1)..]);
    }

    private static string Normalize(string text) => WhitespacePattern().Replace(text, " ").Trim();

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
