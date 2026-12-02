using System.Globalization;
using System.Text;
using Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.SocialDiscovery.Parsing;

/// <summary>
/// Extracts the quoted <c>href</c> values of a homepage's anchors with one bounded, forward-only
/// pass (spec LG-014, rule 8). It never executes content, loads resources or applies
/// <c>&lt;base&gt;</c>.
/// </summary>
/// <remarks>
/// Comments and the contents of raw-text elements (<c>script</c>, <c>style</c>, <c>textarea</c>,
/// <c>title</c> and the legacy ones) are skipped. Each <c>href</c> is entity-decoded once; a
/// root-relative or protocol-relative one is resolved against the inspected origin, an absolute
/// HTTP(S) one is kept, and any other is ignored. Markup this pass cannot read with certainty - an
/// unquoted or repeated anchor <c>href</c>, an unknown or ambiguous character reference, an
/// unterminated comment, tag or raw-text element - fails the whole document, so a failure never
/// leaves partial links behind.
/// </remarks>
internal static class HomepageLinkTokenizer
{
    private static readonly string[] RawTextElements =
        ["script", "style", "textarea", "title", "xmp", "iframe", "noembed", "noframes"];

    private static readonly Dictionary<string, string> NamedReferences = new(StringComparer.Ordinal)
    {
        ["amp"] = "&",
        ["lt"] = "<",
        ["gt"] = ">",
        ["quot"] = "\"",
        ["apos"] = "'",
        ["nbsp"] = ((char)0xA0).ToString(),
    };

    /// <summary>Extracts the anchor links of a complete homepage.</summary>
    /// <param name="html">The complete decoded homepage, at most <see cref="SocialDiscoveryOptions.MaxHomepageBytes"/> characters.</param>
    /// <param name="origin">The inspected HTTPS origin that relative links resolve against.</param>
    /// <param name="links">The absolute HTTP(S) links in document order; empty on failure.</param>
    /// <returns>Whether the whole document was read.</returns>
    /// <exception cref="ArgumentException"><paramref name="origin"/> is not an absolute HTTPS URI.</exception>
    public static bool TryExtract(string html, Uri origin, out IReadOnlyList<string> links)
    {
        ArgumentNullException.ThrowIfNull(origin);
        if (!origin.IsAbsoluteUri || origin.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("The inspected origin is an absolute HTTPS URI.", nameof(origin));

        links = [];
        if (html is null || html.Length > SocialDiscoveryOptions.MaxHomepageBytes || html.Contains('\0'))
            return false;

        var found = new List<string>();
        var scanner = new Scanner(html, origin.GetLeftPart(UriPartial.Authority), found);
        if (!scanner.Run())
            return false;

        links = found;
        return true;
    }

    private sealed class Scanner(string html, string origin, List<string> found)
    {
        private int _pos;

        public bool Run()
        {
            while (_pos < html.Length)
            {
                var lt = html.IndexOf('<', _pos);
                if (lt < 0)
                    return true;
                _pos = lt;

                if (At("<!--"))
                {
                    // From the comment's own dashes, so "<!-->" and "<!--->" close as in a browser.
                    var end = html.IndexOf("-->", _pos + 2, StringComparison.Ordinal);
                    if (end < 0)
                        return false;
                    _pos = end + 3;
                }
                else if (At("<!"))
                {
                    if (!At("<!doctype") || !SkipPast('>'))
                        return false;
                }
                else if (At("<?"))
                {
                    return false;
                }
                else if (At("</"))
                {
                    if (!IsAsciiLetter(_pos + 2) || !SkipPast('>'))
                        return false;
                }
                else if (IsAsciiLetter(_pos + 1))
                {
                    if (!ReadStartTag())
                        return false;
                }
                else
                {
                    // A '<' that starts no markup is text.
                    _pos++;
                }
            }

            return true;
        }

        private bool ReadStartTag()
        {
            _pos++;
            var nameStart = _pos;
            while (_pos < html.Length && !IsSpace(html[_pos]) && html[_pos] is not ('/' or '>'))
            {
                if (html[_pos] is '<' or '"' or '\'' or '=')
                    return false;
                _pos++;
            }

            var name = html[nameStart.._pos].ToLowerInvariant();
            var isAnchor = name == "a";
            string? href = null;
            var hrefSeen = false;

            while (true)
            {
                SkipSpaces();
                if (_pos >= html.Length)
                    return false;

                var c = html[_pos];
                if (c == '>')
                {
                    _pos++;
                    break;
                }

                if (c == '/')
                {
                    _pos++;
                    continue;
                }

                var attrStart = _pos;
                while (_pos < html.Length && !IsSpace(html[_pos]) && html[_pos] is not ('/' or '>' or '='))
                {
                    if (html[_pos] is '<' or '"' or '\'')
                        return false;
                    _pos++;
                }

                if (_pos == attrStart)
                    return false;

                var attrName = html[attrStart.._pos];
                string? value = null;
                var quoted = false;

                SkipSpaces();
                if (_pos < html.Length && html[_pos] == '=')
                {
                    _pos++;
                    SkipSpaces();
                    if (_pos >= html.Length)
                        return false;

                    var quote = html[_pos];
                    if (quote is '"' or '\'')
                    {
                        var end = html.IndexOf(quote, _pos + 1);
                        if (end < 0)
                            return false;
                        value = html[(_pos + 1)..end];
                        quoted = true;
                        _pos = end + 1;

                        // A quoted value runs straight into the next attribute: malformed.
                        if (_pos < html.Length && !IsSpace(html[_pos]) && html[_pos] is not ('/' or '>'))
                            return false;
                    }
                    else
                    {
                        var valueStart = _pos;
                        while (_pos < html.Length && !IsSpace(html[_pos]) && html[_pos] != '>')
                        {
                            if (html[_pos] is '"' or '\'' or '<' or '=' or '`')
                                return false;
                            _pos++;
                        }

                        value = html[valueStart.._pos];
                    }
                }

                if (isAnchor && attrName.Equals("href", StringComparison.OrdinalIgnoreCase))
                {
                    if (hrefSeen || !quoted)
                        return false;
                    hrefSeen = true;
                    href = value;
                }
            }

            if (href is not null && !AddLink(href))
                return false;

            if (name == "plaintext")
                return false;

            if (RawTextElements.Contains(name))
                return SkipRawText(name);

            return true;
        }

        /// <summary>Moves to the end tag that closes raw-text element <paramref name="name"/>.</summary>
        private bool SkipRawText(string name)
        {
            var closing = "</" + name;
            var from = _pos;
            while (true)
            {
                var at = html.IndexOf(closing, from, StringComparison.OrdinalIgnoreCase);
                if (at < 0)
                    return false;

                var after = at + closing.Length;
                if (after < html.Length && (IsSpace(html[after]) || html[after] is '/' or '>'))
                {
                    _pos = at;
                    return true;
                }

                from = after;
            }
        }

        private bool AddLink(string raw)
        {
            if (!TryDecode(raw, out var decoded))
                return false;

            var href = decoded.Trim(' ', '\t', '\n', '\f', '\r');
            if (href.StartsWith("//", StringComparison.Ordinal))
                found.Add("https:" + href);
            else if (href.StartsWith('/'))
                found.Add(origin + href);
            else if (href.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || href.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                found.Add(href);

            // Anything else - empty, a fragment, a path-relative link or another scheme - is no candidate.
            return true;
        }

        private bool At(string token) =>
            _pos + token.Length <= html.Length
            && html.AsSpan(_pos, token.Length).Equals(token, StringComparison.OrdinalIgnoreCase);

        private bool SkipPast(char c)
        {
            var end = html.IndexOf(c, _pos);
            if (end < 0)
                return false;
            _pos = end + 1;
            return true;
        }

        private void SkipSpaces()
        {
            while (_pos < html.Length && IsSpace(html[_pos]))
                _pos++;
        }

        private bool IsAsciiLetter(int index) => index < html.Length && char.IsAsciiLetter(html[index]);
    }

    private static bool IsSpace(char c) => c is ' ' or '\t' or '\n' or '\f' or '\r';

    /// <summary>
    /// Decodes the character references of an attribute value once. A bare <c>&amp;</c>, or a
    /// name followed by <c>=</c> as in a query string, stays literal; an unknown, unterminated or
    /// invalid reference fails.
    /// </summary>
    private static bool TryDecode(string raw, out string decoded)
    {
        decoded = raw;
        if (!raw.Contains('&'))
            return true;

        var sb = new StringBuilder(raw.Length);
        for (var i = 0; i < raw.Length; i++)
        {
            if (raw[i] != '&')
            {
                sb.Append(raw[i]);
                continue;
            }

            var j = i + 1;
            if (j < raw.Length && raw[j] == '#')
            {
                var k = j + 1;
                var hex = k < raw.Length && raw[k] is 'x' or 'X';
                if (hex)
                    k++;

                var digitsStart = k;
                while (k < raw.Length && (hex ? char.IsAsciiHexDigit(raw[k]) : char.IsAsciiDigit(raw[k])))
                    k++;

                if (k == digitsStart || k - digitsStart > 8 || k >= raw.Length || raw[k] != ';')
                    return false;

                var value = int.Parse(
                    raw.AsSpan(digitsStart, k - digitsStart),
                    hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None,
                    CultureInfo.InvariantCulture);
                if (!IsAllowedCodePoint(value))
                    return false;

                sb.Append(char.ConvertFromUtf32(value));
                i = k;
                continue;
            }

            var nameEnd = j;
            while (nameEnd < raw.Length && char.IsAsciiLetterOrDigit(raw[nameEnd]))
                nameEnd++;

            if (nameEnd == j)
            {
                sb.Append('&');
                continue;
            }

            if (nameEnd < raw.Length && raw[nameEnd] == ';')
            {
                if (!NamedReferences.TryGetValue(raw[j..nameEnd], out var text))
                    return false;
                sb.Append(text);
                i = nameEnd;
            }
            else if (nameEnd < raw.Length && raw[nameEnd] == '=')
            {
                sb.Append(raw, i, nameEnd - i);
                i = nameEnd - 1;
            }
            else
            {
                return false;
            }
        }

        decoded = sb.ToString();
        return true;
    }

    private static bool IsAllowedCodePoint(int value) =>
        value is > 0 and <= 0x10FFFF
        && value is not (>= 0xD800 and <= 0xDFFF)
        && value is not (>= 0x7F and <= 0x9F)
        && (value >= 0x20 || value is '\t' or '\n' or '\f' or '\r');
}
