using Kmg.Lumini.BuildingBlocks.Domain.Entities;

namespace Kmg.Lumini.LeadGenSearch.Domain.Searches;

/// <summary>
/// One run of a business search for an organization, and the record kept of it: what was asked,
/// how it ended and the place ids it found, in order (spec LG-005).
/// </summary>
/// <remarks>
/// A search is started with <see cref="Start"/>, collects its results with <see cref="AddResult"/>
/// and ends once, with <see cref="Complete"/> or <see cref="Stop"/>; only then is it stored, and
/// it is never changed after. Until it ends, <see cref="Status"/> and
/// <see cref="IncompleteReason"/> mean nothing and <see cref="FinishedAt"/> is <c>null</c>.
/// </remarks>
public sealed class Search : AggregateRoot<SearchId>
{
    /// <summary>Maximum length of <see cref="Query"/> and of <see cref="Location"/>, after trimming.</summary>
    public const int InputMaxLength = 200;

    private readonly List<SearchResult> _results = [];

    /// <summary>The organization the search belongs to.</summary>
    public Guid OrganizationId { get; private set; }

    /// <summary>What to search for, trimmed.</summary>
    public string Query { get; private set; }

    /// <summary>Where to search, trimmed.</summary>
    public string Location { get; private set; }

    public SearchStatus Status { get; private set; }

    /// <summary>Why the search stopped early; <see cref="SearchIncompleteReason.None"/> when it completed.</summary>
    public SearchIncompleteReason IncompleteReason { get; private set; }

    /// <summary>How many results the search kept.</summary>
    public int ResultCount { get; private set; }

    /// <summary>How many requests the search made to its source.</summary>
    public int ProviderRequestCount { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>When the search ended; <c>null</c> while it runs.</summary>
    public DateTimeOffset? FinishedAt { get; private set; }

    /// <summary>The results, in rank order.</summary>
    public IReadOnlyCollection<SearchResult> Results => _results.AsReadOnly();

    private Search(SearchId id, Guid organizationId, string query, string location, DateTimeOffset startedAt)
        : base(id)
    {
        OrganizationId = organizationId;
        Query = query;
        Location = location;
        StartedAt = startedAt;
    }

    // Required by EF Core to materialize the aggregate before setting its state.
    private Search()
    {
        Query = null!;
        Location = null!;
    }

    /// <summary>Starts a search for <paramref name="query"/> in <paramref name="location"/>, both trimmed.</summary>
    /// <exception cref="ArgumentException">
    /// The location or the query is empty, or longer than <see cref="InputMaxLength"/>. The
    /// exception names no parameter, so its message reaches the caller as written.
    /// </exception>
    public static Search Start(Guid organizationId, string query, string location, DateTimeOffset startedAt)
    {
        var trimmedQuery = query?.Trim() ?? string.Empty;
        var trimmedLocation = location?.Trim() ?? string.Empty;

        if (trimmedLocation.Length == 0)
        {
            throw new ArgumentException("Enter a location.");
        }

        if (trimmedQuery.Length == 0)
        {
            throw new ArgumentException("Enter what to search for.");
        }

        if (trimmedLocation.Length > InputMaxLength)
        {
            throw new ArgumentException($"Location must be {InputMaxLength} characters or fewer.");
        }

        if (trimmedQuery.Length > InputMaxLength)
        {
            throw new ArgumentException($"Search text must be {InputMaxLength} characters or fewer.");
        }

        return new Search(SearchId.New(), organizationId, trimmedQuery, trimmedLocation, startedAt);
    }

    /// <summary>
    /// Keeps a found place as the next result. A place already kept is not kept again, so the
    /// ranks stay contiguous.
    /// </summary>
    /// <returns><c>true</c> when the place was kept; <c>false</c> when it already was.</returns>
    /// <exception cref="ArgumentException">The source or the place id is empty.</exception>
    /// <exception cref="InvalidOperationException">The search has ended.</exception>
    public bool AddResult(string source, string sourcePlaceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePlaceId);
        EnsureRunning();

        if (_results.Any(r => r.Source == source && r.SourcePlaceId == sourcePlaceId))
        {
            return false;
        }

        _results.Add(SearchResult.Create(Id, _results.Count + 1, source, sourcePlaceId));
        return true;
    }

    /// <summary>Every planned page was fetched: the search is <see cref="SearchStatus.Completed"/>.</summary>
    /// <exception cref="InvalidOperationException">The search has ended.</exception>
    public void Complete(int providerRequestCount, DateTimeOffset finishedAt) =>
        Finish(SearchStatus.Completed, SearchIncompleteReason.None, providerRequestCount, finishedAt);

    /// <summary>
    /// The search stopped early for <paramref name="reason"/>: it is
    /// <see cref="SearchStatus.Partial"/> with some result, <see cref="SearchStatus.Failed"/> without.
    /// </summary>
    /// <exception cref="ArgumentException">The reason is <see cref="SearchIncompleteReason.None"/>.</exception>
    /// <exception cref="InvalidOperationException">The search has ended.</exception>
    public void Stop(SearchIncompleteReason reason, int providerRequestCount, DateTimeOffset finishedAt)
    {
        if (reason == SearchIncompleteReason.None || !Enum.IsDefined(reason))
        {
            throw new ArgumentException("A search that stops early needs the reason it stopped.", nameof(reason));
        }

        Finish(
            _results.Count > 0 ? SearchStatus.Partial : SearchStatus.Failed,
            reason,
            providerRequestCount,
            finishedAt);
    }

    private void Finish(
        SearchStatus status,
        SearchIncompleteReason reason,
        int providerRequestCount,
        DateTimeOffset finishedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(providerRequestCount);
        EnsureRunning();

        Status = status;
        IncompleteReason = reason;
        ResultCount = _results.Count;
        ProviderRequestCount = providerRequestCount;
        FinishedAt = finishedAt;
    }

    private void EnsureRunning()
    {
        if (FinishedAt is not null)
        {
            throw new InvalidOperationException($"The search {Id} has ended.");
        }
    }
}
