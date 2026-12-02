using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Web.Text;

/// <summary>
/// The shell's paths (DEC-18), the same in every language (spec Q-059, R4, R8): English is
/// unprefixed, and <see cref="For(QuantLanguage, string)"/> puts another language's prefix in
/// front of a path.
/// </summary>
public static class SitePaths
{
    /// <summary>The home page.</summary>
    public const string HomePath = "/";

    /// <summary>The catalogue.</summary>
    public const string LabsPath = "/labs";

    /// <summary>The methodology page.</summary>
    public const string MethodologyPath = "/methodology";

    /// <summary>The about page.</summary>
    public const string AboutPath = "/about";

    /// <summary>The roadmap section of the about page.</summary>
    public const string RoadmapPath = AboutPath + "#roadmap";

    /// <summary>
    /// <paramref name="path"/> in <paramref name="language"/>: unchanged in English, else under
    /// the language's prefix - <c>/es/labs</c>, and <c>/es</c> for the home page.
    /// </summary>
    /// <param name="language">The language of the link's target.</param>
    /// <param name="path">An absolute path, optionally with a query or fragment.</param>
    /// <exception cref="ArgumentException">The path does not start with <c>/</c>.</exception>
    public static string For(QuantLanguage language, string path)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentException.ThrowIfNullOrEmpty(path);
        if (path[0] != '/')
        {
            throw new ArgumentException($"The path '{path}' is not absolute.", nameof(path));
        }

        if (language == QuantLanguage.En)
        {
            return path;
        }

        var prefix = "/" + language.Code;

        // The home page: "/es", "/es?v=1", "/es#top".
        return path.Length == 1 || path[1] is '?' or '#' ? prefix + path[1..] : prefix + path;
    }
}
