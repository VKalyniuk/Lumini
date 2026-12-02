using System.Net;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches.Queries;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What the history page shows.</summary>
public enum SearchHistoryState
{
    Loading = 0,

    /// <summary>The list could not be loaded; the page offers an explicit retry.</summary>
    Error = 1,

    /// <summary>Loaded with no filter applied, and the organization has no search.</summary>
    Empty = 2,

    Loaded = 3,

    /// <summary>Loaded under applied filters, and no search matches them (spec LG-018, R5).</summary>
    NoMatches = 4
}

/// <summary>
/// One row of the history: only the summary's query, entered location, time, status and
/// result count, and where the row leads. Nothing of a run's live results is ever here.
/// </summary>
public sealed record SearchHistoryRow(
    Guid Id,
    string Query,
    string EnteredLocation,
    DateTimeOffset CreatedAt,
    SearchStatus Status,
    string StatusText,
    int ResultCount,
    string DetailPath);

/// <summary>
/// The Searches list page's state: one page of the server's list at a time, newest first.
/// </summary>
/// <remarks>
/// The server decides scope and order - the caller's active organization itself, not its
/// descendants - and this class keeps both: it sends no organization, never sorts or merges
/// pages, and pages by the total count the server reports (spec LG-007, R2). A refresh or a
/// change of where the caller stands starts over at the first page. A load that a newer one
/// overtook is dropped, so an older answer - rows or a failure - can never replace a newer one.
/// Every request carries the applied <see cref="Filters"/>; applying or clearing them starts over
/// at the first page, paging keeps them, and a change of where the caller stands clears them
/// (spec LG-018, R5, R6).
/// </remarks>
public sealed class SearchHistory(ISearchApi searches) : IDisposable
{
    public const int PageSize = 50;

    private CancellationTokenSource? pending;
    private int generation;
    private Guid? loadedFor;

    public SearchHistoryState State { get; private set; } = SearchHistoryState.Loading;

    public int Skip { get; private set; }

    public int TotalCount { get; private set; }

    public IReadOnlyList<SearchHistoryRow> Rows { get; private set; } = [];

    /// <summary>The filters being edited and the ones the list was last asked for.</summary>
    public SearchHistoryFilterState Filters { get; } = new();

    /// <summary>
    /// The status of the last refused load, when it had one; a 401 or 403 there means the
    /// session or the caller's grants changed, which the page answers by refreshing them.
    /// </summary>
    public HttpStatusCode? FailureStatus { get; private set; }

    public bool HasPrevious => Skip > 0;

    public bool HasNext => Skip + PageSize < TotalCount;

    /// <summary>Loads the first page for the organization the caller stands in.</summary>
    public Task LoadAsync(Guid? activeOrganizationId)
    {
        loadedFor = activeOrganizationId;
        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>Loads the list again from the first page.</summary>
    public Task RefreshAsync()
    {
        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>
    /// Starts over at the first page when the caller now stands somewhere else; otherwise
    /// leaves the page as it is.
    /// </summary>
    /// <remarks>Filters chosen for one organization are never carried to another.</remarks>
    public Task ContextChangedAsync(Guid? activeOrganizationId)
    {
        if (activeOrganizationId == loadedFor)
        {
            return Task.CompletedTask;
        }

        Filters.Clear();
        return LoadAsync(activeOrganizationId);
    }

    /// <summary>Asks for the first page under the edited filters, which become the applied ones.</summary>
    public Task ApplyFiltersAsync()
    {
        Filters.Apply();
        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>Drops every filter, edited and applied, and asks for the first page of all searches.</summary>
    public Task ClearFiltersAsync()
    {
        Filters.Clear();
        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>Asks for the same page again after a failure.</summary>
    public Task RetryAsync() => LoadPageAsync();

    public Task NextAsync()
    {
        if (!HasNext)
        {
            return Task.CompletedTask;
        }

        Skip += PageSize;
        return LoadPageAsync();
    }

    public Task PreviousAsync()
    {
        if (!HasPrevious)
        {
            return Task.CompletedTask;
        }

        Skip = Math.Max(0, Skip - PageSize);
        return LoadPageAsync();
    }

    public void Dispose()
    {
        // A page leaving drops its outstanding load: nothing it answers is shown anywhere.
        generation++;
        pending?.Cancel();
        pending?.Dispose();
        pending = null;
    }

    private async Task LoadPageAsync()
    {
        pending?.Cancel();
        pending?.Dispose();
        pending = new CancellationTokenSource();
        var token = pending.Token;
        var mine = ++generation;

        State = SearchHistoryState.Loading;
        FailureStatus = null;

        try
        {
            var filtered = Filters.IsApplied;
            var result = await searches.GetListAsync(Filters.QueryFor(Skip, PageSize), token);

            if (mine != generation)
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } page })
            {
                TotalCount = page.TotalCount;
                Rows = page.Items.Select(ToRow).ToList();
                State = Rows.Count == 0 && TotalCount == 0
                    ? filtered ? SearchHistoryState.NoMatches : SearchHistoryState.Empty
                    : SearchHistoryState.Loaded;
                return;
            }

            FailureStatus = result?.StatusCode;
            Fail();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Overtaken or left: the newer load, or nothing, owns the state now.
        }
        catch (Exception) when (mine == generation)
        {
            // The network, or an answer without the service's envelope: nothing says what the
            // caller holds, so the page offers a retry and keeps the session as it is.
            Fail();
        }
        catch (Exception)
        {
            // A failure of a load a newer one overtook: the newer load owns the state.
        }
    }

    private void Fail()
    {
        Rows = [];
        State = SearchHistoryState.Error;
    }

    private static SearchHistoryRow ToRow(SearchSummaryDto search) => new(
        search.Id,
        search.Query,
        SearchMessages.EnteredLocation(search).Text,
        search.CreatedAt,
        search.Status,
        SearchMessages.Status(search.Status),
        search.ResultCount,
        SearchNavigation.Detail(search.Id));
}
