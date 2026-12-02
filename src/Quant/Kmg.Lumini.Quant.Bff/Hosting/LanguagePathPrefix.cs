using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>The middleware that reads the language from the URL's first segment (spec Q-059, R4, R5, R7).</summary>
public static class LanguagePathPrefix
{
    /// <summary>
    /// Runs <see cref="InvokeAsync"/> for every request. It goes right after the Content
    /// Security Policy nonce and before status-code re-execution, so a re-executed request keeps
    /// the prefix's language and its path base.
    /// </summary>
    public static WebApplication UseLanguagePathPrefix(this WebApplication app)
    {
        app.Use(InvokeAsync);
        return app;
    }

    /// <summary>
    /// A first segment that is a supported non-English code, compared ordinally (lower-case
    /// only), moves into <see cref="HttpRequest.PathBase"/> for the rest of the pipeline and
    /// names the request's <see cref="IQuantLanguageFeature"/>; <c>/es</c> alone becomes the
    /// home's <c>/</c>. <c>/en</c> and <c>/en/...</c> answer 301 to the unprefixed URL with the
    /// same query. Any other path - unprefixed, upper-case or a code Quant does not support - is
    /// English and untouched, so an unsupported code answers 404. The path base and path are
    /// restored after the rest of the pipeline.
    /// </summary>
    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);
        var request = context.Request;
        var pathBase = request.PathBase;
        var path = request.Path;
        var language = LanguageOf(path, out var remaining);

        if (language == QuantLanguage.En && remaining is { } unprefixed)
        {
            // English is unprefixed (DEC-436): /en is never a second URL of the same page.
            context.Response.Redirect(pathBase.Add(unprefixed).Add(request.QueryString).ToString(), permanent: true);
            return;
        }

        context.Features.Set<IQuantLanguageFeature>(new QuantLanguageFeature(language, pathBase));
        if (remaining is not { } rest)
        {
            await next(context);
            return;
        }

        request.PathBase = pathBase.Add(new PathString('/' + language.Code));
        request.Path = rest;
        try
        {
            await next(context);
        }
        finally
        {
            request.PathBase = pathBase;
            request.Path = path;
        }
    }

    // The language the first segment names and the path after it ("/" when nothing follows), or
    // English and no remaining path when the first segment is not a supported code.
    private static QuantLanguage LanguageOf(PathString path, out PathString? remaining)
    {
        remaining = null;
        var value = path.Value;
        if (string.IsNullOrEmpty(value) || value.Length < 2)
        {
            return QuantLanguage.En;
        }

        var end = value.IndexOf('/', 1);
        var segment = end < 0 ? value[1..] : value[1..end];
        if (!QuantLanguage.TryFromCode(segment, out var language))
        {
            return QuantLanguage.En;
        }

        // A run of leading slashes or backslashes collapses to one '/', so a redirect built from
        // the remaining path is never protocol-relative ("//host") and stays on this origin.
        remaining = end < 0 ? new PathString("/") : new PathString("/" + value[end..].TrimStart('/', '\\'));
        return language;
    }
}
