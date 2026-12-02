using System.Diagnostics.CodeAnalysis;

namespace Kmg.Lumini.Quant.Web.Localisation;

/// <summary>
/// A language Quant is written in (spec Q-059, R1; DEC-434): English, Spanish and Ukrainian, each
/// with its code - the URL prefix and the <c>lang</c> value - and its endonym, the name the
/// language switcher shows in every language. The three instances are the only ones, so two
/// languages compare by reference.
/// </summary>
public sealed class QuantLanguage
{
    private QuantLanguage(string code, string endonym)
    {
        Code = code;
        Endonym = endonym;
    }

    /// <summary>English, unprefixed in the URL.</summary>
    public static QuantLanguage En { get; } = new("en", "English");

    /// <summary>Spanish, <c>/es</c>.</summary>
    public static QuantLanguage Es { get; } = new("es", "Español");

    /// <summary>Ukrainian, <c>/uk</c>.</summary>
    public static QuantLanguage Uk { get; } = new("uk", "Українська");

    /// <summary>Every language, English first.</summary>
    public static IReadOnlyList<QuantLanguage> Supported { get; } = [En, Es, Uk];

    /// <summary>The ISO 639-1 code, lower-case: <c>en</c>, <c>es</c> or <c>uk</c>.</summary>
    public string Code { get; }

    /// <summary>The language's name in itself.</summary>
    public string Endonym { get; }

    /// <summary>The supported language whose code is <paramref name="code"/>, compared ordinally (lower-case only).</summary>
    public static bool TryFromCode(string? code, [NotNullWhen(true)] out QuantLanguage? language)
    {
        language = Supported.FirstOrDefault(candidate => string.Equals(candidate.Code, code, StringComparison.Ordinal));
        return language is not null;
    }

    /// <summary>The supported language whose code is <paramref name="code"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No supported language has that code.</exception>
    public static QuantLanguage FromCode(string code) =>
        TryFromCode(code, out var language)
            ? language
            : throw new ArgumentOutOfRangeException(nameof(code), code, "Quant does not support that language.");

    /// <inheritdoc />
    public override string ToString() => Code;
}
