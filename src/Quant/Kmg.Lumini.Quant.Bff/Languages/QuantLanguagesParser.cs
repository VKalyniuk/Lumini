using System.Text.Json;
using Kmg.Lumini.Quant.Web.Localisation;

namespace Kmg.Lumini.Quant.Bff.Languages;

/// <summary>
/// What <see cref="QuantLanguagesParser.Parse"/> read: the languages to offer, in order, and every
/// listed entry it could not use, for the log.
/// </summary>
public sealed record QuantLanguagesParse(IReadOnlyList<QuantLanguage> Offered, IReadOnlyList<string> Ignored);

/// <summary>
/// Reads the languages Quant offers from the Quant application's settings (spec Q-058, R7;
/// DEC-435): <c>{"languages":["en","es","uk"], ...}</c>.
/// </summary>
/// <remarks>
/// Access keeps the settings as opaque JSON an administrator edits by hand, so nothing here
/// refuses: a code Quant has no language for is ignored, and settings it cannot read mean English
/// only. English is always offered, first when the list leaves it out.
/// </remarks>
public static class QuantLanguagesParser
{
    /// <summary>The settings key holding the list.</summary>
    public const string LanguagesKey = "languages";

    private static readonly QuantLanguagesParse EnglishOnly = new([QuantLanguage.En], []);

    public static QuantLanguagesParse Parse(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return EnglishOnly;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(settingsJson);
        }
        catch (JsonException)
        {
            return EnglishOnly;
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty(LanguagesKey, out var languages)
                || languages.ValueKind != JsonValueKind.Array)
            {
                return EnglishOnly;
            }

            var offered = new List<QuantLanguage>();
            var ignored = new List<string>();

            foreach (var element in languages.EnumerateArray())
            {
                if (element.ValueKind != JsonValueKind.String)
                {
                    ignored.Add(element.GetRawText());
                    continue;
                }

                var code = element.GetString()!;

                // Case-insensitive here: QuantLanguage's own lookup is ordinal, and an
                // administrator typing "UK" means Ukrainian.
                var language = QuantLanguage.Supported.FirstOrDefault(
                    candidate => string.Equals(candidate.Code, code, StringComparison.OrdinalIgnoreCase));

                if (language is null)
                {
                    ignored.Add(code);
                }
                else if (!offered.Contains(language))
                {
                    offered.Add(language);
                }
            }

            if (!offered.Contains(QuantLanguage.En))
            {
                offered.Insert(0, QuantLanguage.En);
            }

            return new QuantLanguagesParse(offered, ignored);
        }
    }
}
