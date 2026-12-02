namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>
/// A value from a search as a page shows it: a link out of the application, or inert text.
/// </summary>
/// <param name="Text">What the page shows; Razor encodes it, so it never becomes markup.</param>
/// <param name="Href">
/// The absolute HTTP(S) address to open in a new tab, or <c>null</c> when the value is not one -
/// then the page renders <paramref name="Text"/> as plain text, with no link.
/// </param>
/// <param name="AccessibleName">The link's name for assistive technology, saying it leaves the page.</param>
public sealed record SearchLink(string Text, string? Href, string AccessibleName)
{
    /// <summary>Where an external link opens: a new tab.</summary>
    public const string Target = "_blank";

    /// <summary>A new tab gets neither a handle on this page nor its address.</summary>
    public const string Rel = "noopener noreferrer";

    public bool IsExternal => Href is not null;
}

/// <summary>
/// Which values from a search become links, decided here so the rule is tested (spec LG-007, R9).
/// </summary>
/// <remarks>
/// A website or Maps address comes from the provider, so it is untrusted: only a well-formed
/// absolute <c>http</c> or <c>https</c> address with a host becomes a link, opened in a new tab
/// with <see cref="SearchLink.Rel"/>. Anything else - <c>javascript:</c>, <c>data:</c>, a
/// relative path, a protocol-relative address, text that is no address at all - is shown as
/// inert text. No provider value is ever rendered as markup.
/// </remarks>
public static class SearchLinks
{
    /// <summary>
    /// <paramref name="value"/> as a link labelled <paramref name="label"/> when it is a safe
    /// external address; otherwise the value itself as text.
    /// </summary>
    public static SearchLink For(string? value, string label)
    {
        ArgumentNullException.ThrowIfNull(label);

        if (Safe(value) is { } address)
        {
            return new SearchLink(label, address, label + SearchMessages.OpensInNewTab);
        }

        var text = value?.Trim() ?? string.Empty;
        return new SearchLink(text, null, text);
    }

    /// <summary>The address to link to, or <c>null</c> when <paramref name="value"/> is not a safe one.</summary>
    public static string? Safe(string? value)
    {
        // An address is taken exactly as given: surrounding blanks or control characters are a
        // sign of something other than a plain address, and Uri would quietly drop them.
        if (string.IsNullOrEmpty(value) || value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)))
        {
            return null;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host)
            || !value.StartsWith(uri.Scheme + "://", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return uri.AbsoluteUri;
    }
}
