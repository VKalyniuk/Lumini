namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// The usage counters behind the search limits (spec LG-005, rules 7 to 9). Each call reserves
/// one unit at once, outside the command's commit, so a reservation counts once it is made,
/// whatever happens to the search after it.
/// </summary>
public interface ISearchQuota
{
    /// <summary>Reserves one search of <paramref name="organizationId"/> on the UTC <paramref name="day"/>.</summary>
    /// <returns>
    /// <c>false</c> when <paramref name="limit"/> searches are already reserved, or the limit is 0 or less.
    /// </returns>
    Task<bool> TryReserveSearchAsync(Guid organizationId, DateOnly day, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reserves one request to <paramref name="source"/> in <paramref name="month"/>, the first day of
    /// a <see cref="SourceMonth"/>.
    /// </summary>
    /// <returns>
    /// <c>false</c> when <paramref name="limit"/> requests are already reserved, or the limit is 0 or less.
    /// </returns>
    Task<bool> TryReserveSourceRequestAsync(string source, DateOnly month, int limit, CancellationToken cancellationToken = default);
}
