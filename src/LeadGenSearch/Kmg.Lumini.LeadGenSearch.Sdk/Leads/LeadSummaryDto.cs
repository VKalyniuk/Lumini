namespace Kmg.Lumini.LeadGenSearch.Sdk.Leads;

/// <summary>
/// A saved lead, as one row of the Leads list: references and triage only, no provider content.
/// </summary>
/// <remarks>
/// <see cref="BusinessId"/> is an opaque internal id, not a provider identifier.
/// <see cref="MapsUrl"/> is generated from <see cref="SourcePlaceId"/>, never stored.
/// </remarks>
public record LeadSummaryDto(
    Guid Id,
    Guid OrganizationId,
    Guid BusinessId,
    string Source,
    string SourcePlaceId,
    string MapsUrl,
    LeadStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
