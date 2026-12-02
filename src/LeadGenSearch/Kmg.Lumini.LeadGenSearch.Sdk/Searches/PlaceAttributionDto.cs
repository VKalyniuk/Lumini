namespace Kmg.Lumini.LeadGenSearch.Sdk.Searches;

/// <summary>
/// One third-party credit the provider returned with a business, as raw strings: a client
/// renders <see cref="Provider"/> as plain text and <see cref="ProviderUri"/> as a link only
/// when it is an absolute HTTP(S) URI, never as HTML (spec LG-011, rules 3 and 5).
/// </summary>
public record PlaceAttributionDto(string Provider, string? ProviderUri);
