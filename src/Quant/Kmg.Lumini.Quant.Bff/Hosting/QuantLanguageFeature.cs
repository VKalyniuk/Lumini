using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Bff.Hosting;

/// <summary>
/// The language of one request, set by <see cref="LanguagePathPrefix"/> (spec Q-059, R4):
/// <see cref="Language"/> starts as <see cref="Requested"/> and falls back to English only on a
/// re-executed request whose page is not offered in the requested language
/// (<see cref="LanguageAvailability"/>, R10).
/// </summary>
/// <param name="requested">The language the URL's prefix names.</param>
/// <param name="englishPathBase">The request's path base without the language prefix.</param>
public sealed class QuantLanguageFeature(QuantLanguage requested, PathString englishPathBase) : IQuantLanguageFeature
{
    /// <inheritdoc />
    public QuantLanguage Requested { get; } = requested;

    /// <inheritdoc />
    public QuantLanguage Language { get; set; } = requested;

    /// <summary>The request's path base without the language prefix: the base of its English URL.</summary>
    public PathString EnglishPathBase { get; } = englishPathBase;
}
