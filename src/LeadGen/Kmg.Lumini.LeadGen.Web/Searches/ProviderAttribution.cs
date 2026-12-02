using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>Where a piece of content shown with a business came from.</summary>
public enum ContentSource
{
    /// <summary>The live provider response: Places content, credited to Google Maps.</summary>
    Provider = 0,

    /// <summary>What a person entered - a note, a status.</summary>
    User = 1,

    /// <summary>What a later discovery found on the business's website.</summary>
    Website = 2
}

/// <summary>How content may be shown with respect to its provider.</summary>
public enum ProviderCreditKind
{
    /// <summary>Not provider content: shown without any provider credit.</summary>
    NotProviderContent = 0,

    /// <summary>Provider content with checked metadata: shown with the Google Maps credit and its own credits.</summary>
    Live = 1,

    /// <summary>
    /// Provider content that cannot be credited: its provider fields are not shown, only its
    /// reference (rank and Maps link).
    /// </summary>
    ReferenceOnly = 2
}

/// <summary>The credit a container shows next to its content.</summary>
/// <param name="Kind">Whether the content is shown live, by reference only, or is not the provider's.</param>
/// <param name="Credits">
/// The business's own third-party credits, in the provider's order: plain provider text, a link
/// only for a safe address. Empty unless <paramref name="Kind"/> is <see cref="ProviderCreditKind.Live"/>.
/// </param>
public sealed record ProviderCredit(ProviderCreditKind Kind, IReadOnlyList<SearchLink> Credits)
{
    public static readonly ProviderCredit NotProviderContent = new(ProviderCreditKind.NotProviderContent, []);

    public static readonly ProviderCredit ReferenceOnly = new(ProviderCreditKind.ReferenceOnly, []);

    /// <summary>Whether the container shows the Google Maps credit: only for live provider content.</summary>
    public bool ShowsGoogleMaps => Kind == ProviderCreditKind.Live;

    /// <summary>Whether the provider's fields may be shown.</summary>
    public bool ShowsProviderContent => Kind == ProviderCreditKind.Live;
}

/// <summary>
/// Which credit a business's content carries, decided here so the rule is tested (spec LG-011,
/// R4-R6).
/// </summary>
/// <remarks>
/// <para>
/// Live provider content always carries the Google Maps credit, in its own container, and the
/// credits the provider returned with that business - never another business's. A provider name
/// is plain text; its address becomes a link only when <see cref="SearchLinks.Safe"/> accepts
/// it, and otherwise is dropped while the name stays, never repaired or rendered as markup. A
/// checked empty collection needs no third-party credit, and none is invented.
/// </para>
/// <para>
/// Metadata that cannot be checked - <c>null</c> from a producer that does not carry it, or an
/// entry without a usable provider name - suppresses that business's provider content: the
/// result is listed by its reference only. Content a person entered or a website supplied is
/// not the provider's and never claims the Google credit.
/// </para>
/// </remarks>
public static class ProviderAttribution
{
    /// <summary>The text credit, unlocalized, where the layout cannot fit the attribution asset.</summary>
    public const string GoogleMapsText = "Google Maps";

    /// <summary>The credit for live provider content about <paramref name="business"/>.</summary>
    public static ProviderCredit For(FoundBusinessDto business) => For(ContentSource.Provider, business);

    /// <summary>
    /// The credit for content from <paramref name="source"/> shown with <paramref name="business"/>.
    /// </summary>
    public static ProviderCredit For(ContentSource source, FoundBusinessDto? business)
    {
        if (source != ContentSource.Provider)
        {
            return ProviderCredit.NotProviderContent;
        }

        if (business?.Attributions is not { } attributions || attributions.Any(a => a is null || string.IsNullOrWhiteSpace(a.Provider)))
        {
            return ProviderCredit.ReferenceOnly;
        }

        return new ProviderCredit(ProviderCreditKind.Live, [.. attributions.Select(Credit)]);
    }

    private static SearchLink Credit(PlaceAttributionDto attribution)
    {
        var name = attribution.Provider;
        return SearchLinks.Safe(attribution.ProviderUri) is { } address
            ? new SearchLink(name, address, name + SearchMessages.OpensInNewTab)
            : new SearchLink(name, null, name);
    }
}
