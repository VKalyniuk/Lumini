namespace Kmg.Lumini.LeadGenSearch.Application.Searches;

/// <summary>
/// Reads the usage counters behind the search limits without reserving anything (spec LG-016,
/// rule 2): the read-only counterpart of <see cref="ISearchQuota"/>.
/// </summary>
public interface ISearchAllowanceReader
{
    /// <summary>
    /// The units reserved by <paramref name="organizationId"/> on the UTC <paramref name="day"/>,
    /// and by every organization together for <paramref name="source"/> in
    /// <paramref name="month"/>, the first day of a <see cref="SourceMonth"/>. A counter with no
    /// row reads 0.
    /// </summary>
    Task<SearchAllowanceUsage> ReadAsync(Guid organizationId, DateOnly day, string source, DateOnly month, CancellationToken cancellationToken = default);
}

/// <summary>
/// The reserved units an <see cref="ISearchAllowanceReader"/> found. The source count is shared
/// by all organizations, so it never leaves the service as a number.
/// </summary>
public sealed record SearchAllowanceUsage(int DailyReserved, int SourceReserved);
