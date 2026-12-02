namespace Kmg.Lumini.LeadGenSearch.Application.Leads;

/// <summary>
/// The Maps link of a lead, built from its place id alone and never stored (spec LG-008,
/// rule 14).
/// </summary>
/// <remarks>
/// A search's link queries its own words and location; a lead's caller may hold no Search
/// grant, so its link reads nothing of the source search and uses the place id as both the
/// query fallback and the place to open.
/// </remarks>
internal static class LeadMapsLink
{
    private const string MapsSearchUrl = "https://www.google.com/maps/search/?api=1";

    public static string For(string sourcePlaceId)
    {
        var placeId = Uri.EscapeDataString(sourcePlaceId);

        return $"{MapsSearchUrl}&query={placeId}&query_place_id={placeId}";
    }
}
