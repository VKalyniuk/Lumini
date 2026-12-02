namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// One business a run found, from the live provider response. A field the provider did not
/// return is <c>null</c>. Nothing here but <see cref="SourcePlaceId"/> is stored.
/// </summary>
public record FoundBusinessDto(
    int Rank,
    string SourcePlaceId,
    string Name,
    string? Category,
    string? Address,
    string? Phone,
    string? WebsiteUrl,
    string? MapsUrl,
    double? Rating,
    int? ReviewCount,
    string? BusinessStatus)
{
    /// <summary>
    /// The third-party credits the provider returned with this business, in its order (spec
    /// LG-011, rule 3). The source always sets it, empty when the provider returned none;
    /// <c>null</c> means a producer that does not carry attribution, so a client cannot tell
    /// whether credit is owed and shows the business by reference only.
    /// </summary>
    public IReadOnlyList<PlaceAttributionDto>? Attributions { get; init; }
}
