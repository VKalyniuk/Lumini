using System.Reflection;
using Kmg.Lumini.Quant.Web.Localisation;
using Microsoft.AspNetCore.Components;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>
/// Which languages a path's page is offered in (spec Q-059, R8): a map from every route of the
/// routable pages to its page type, built once from their <see cref="RouteAttribute"/>s, and the
/// page's <see cref="QuantText.Offered(Type, IOfferedLanguages)"/>. A link uses it to know
/// whether its target exists in the page's language.
/// </summary>
public sealed class QuantPages
{
    private readonly Dictionary<string, Type> pages = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The pages of <paramref name="assemblies"/>, each type with a <see cref="RouteAttribute"/>.</summary>
    /// <exception cref="ArgumentException">Two pages declare the same route.</exception>
    public QuantPages(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        foreach (var page in assemblies.SelectMany(assembly => assembly.GetTypes()))
        {
            foreach (var route in page.GetCustomAttributes<RouteAttribute>(inherit: false))
            {
                pages.Add(Normalise(route.Template), page);
            }
        }
    }

    /// <summary>
    /// Quant's pages: Quant.Bff's own and Quant.Web's, the assemblies the router finds them in
    /// (<c>Routes.razor</c>).
    /// </summary>
    public static QuantPages ForQuant() =>
        new([typeof(QuantPages).Assembly, typeof(Kmg.Lumini.Quant.Web._Imports).Assembly]);

    /// <summary>
    /// The page type <paramref name="path"/> routes to, query and fragment stripped and compared
    /// case-insensitively as routing does; <see langword="null"/> when no page has that route.
    /// The path is unprefixed, as <c>SitePaths</c> holds it.
    /// </summary>
    public Type? PageOf(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return pages.GetValueOrDefault(Normalise(path));
    }

    /// <summary>
    /// The languages the page at <paramref name="path"/> is offered in, in
    /// <paramref name="offered"/>'s order, read now (never cached); empty when no page has that route.
    /// </summary>
    public IReadOnlyList<QuantLanguage> Offered(string path, IOfferedLanguages offered)
    {
        ArgumentNullException.ThrowIfNull(offered);
        return PageOf(path) is { } page ? QuantText.Offered(page, offered) : [];
    }

    // "/labs/x?q=1#f" and "/labs/x/" both become "/labs/x"; the root stays "/".
    private static string Normalise(string path)
    {
        var end = path.IndexOfAny(['?', '#']);
        var bare = (end < 0 ? path : path[..end]).Trim('/');
        return "/" + bare;
    }
}
