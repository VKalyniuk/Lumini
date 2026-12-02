namespace Kmg.Lumini.Quant.Web.Localisation;

/// <summary>
/// The language of one request (spec Q-059, R4, R10), set by the language prefix middleware:
/// <see cref="Requested"/> is the language of the URL's prefix (English when there is none) and
/// <see cref="Language"/> the one the response renders in, which falls back to English for a
/// not-found page not offered in the requested language.
/// </summary>
public interface IQuantLanguageFeature
{
    /// <summary>The language the URL's prefix names, English for an unprefixed URL.</summary>
    QuantLanguage Requested { get; }

    /// <summary>The language the response renders in.</summary>
    QuantLanguage Language { get; }
}
