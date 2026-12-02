namespace Kmg.Lumini.LeadGenSearch.Application.Sources;

/// <summary>Where a search finds businesses: one page of a text search per call (spec LG-005, rule 14).</summary>
public interface IBusinessSource
{
    /// <summary>The one source there is, Google Places, as stored with every result and usage row.</summary>
    const string GooglePlaces = "google-places";

    /// <summary>
    /// Fetches one page: the first when <paramref name="pageToken"/> is <c>null</c>, otherwise the
    /// page that token names, with every other parameter of <paramref name="query"/> repeated.
    /// </summary>
    /// <exception cref="BusinessSourceUnavailableException">The source failed or could not be reached.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<BusinessSourcePage> SearchAsync(BusinessSourceQuery query, string? pageToken, CancellationToken cancellationToken = default);
}
