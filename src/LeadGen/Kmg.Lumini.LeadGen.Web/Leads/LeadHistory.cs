using System.Net;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>What the Leads list page shows.</summary>
public enum LeadHistoryState
{
    Loading = 0,

    /// <summary>The list could not be loaded; the page offers what <see cref="LeadHistory.Problem"/> says.</summary>
    Error = 1,

    /// <summary>Loaded with no filter applied, and the organization has no lead.</summary>
    Empty = 2,

    /// <summary>Loaded under applied filters, and no lead matches them (spec LG-031, R4).</summary>
    NoMatch = 3,

    Loaded = 4
}

/// <summary>
/// One row of the Leads list: the reference, its source, the status and the times, and where the
/// row leads. A lead carries no business name or contact, so a row shows none.
/// </summary>
public sealed record LeadHistoryRow(
    Guid Id,
    string Source,
    string Reference,
    LeadStatus Status,
    string StatusText,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string DetailPath);

/// <summary>
/// The Leads list page's state: one page of the server's list at a time, in the server's order,
/// optionally only the leads in one status or with one saved reference.
/// </summary>
/// <remarks>
/// The server decides scope and order - the caller's active organization itself, not its
/// descendants - and this class keeps both: it sends no organization, never sorts or merges
/// pages, and pages by the total count the server reports (spec LG-009, R3). A refresh, applying
/// or clearing the filters, or a change of where the caller stands starts over at the first page;
/// editing the filters asks nothing. Every request carries the applied <see cref="Filters"/>, so
/// paging and a retry keep them, and a change of where the caller stands drops them. A load that
/// a newer one overtook, or one the page left, is dropped, so an older answer never replaces a
/// newer one (spec LG-031, R4, R5). The order the server cuts pages from is part of the applied
/// filters: chosen in <see cref="LeadReferenceFilterState.Sort"/>, sent only after Apply, kept by
/// paging, a refresh and a retry, and back to the default on Clear or a change of where the caller
/// stands (spec LG-032, R3, R4).
/// </remarks>
public sealed class LeadHistory(ILeadApi leads) : IDisposable
{
    public const int PageSize = 50;

    private CancellationTokenSource? pending;
    private int generation;
    private Guid? loadedFor;

    public LeadHistoryState State { get; private set; } = LeadHistoryState.Loading;

    /// <summary>The filters being edited and the ones the list was last asked for.</summary>
    public LeadReferenceFilterState Filters { get; } = new();

    public int Skip { get; private set; }

    public int TotalCount { get; private set; }

    public IReadOnlyList<LeadHistoryRow> Rows { get; private set; } = [];

    /// <summary>Why the last load failed, and what the page offers for it; <c>null</c> otherwise.</summary>
    public LeadProblem? Problem { get; private set; }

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
    /// Asks for the first page under the edited filters, which become the applied ones; a
    /// refused reference asks nothing and leaves the page where it is.
    /// </summary>
    public Task ApplyFiltersAsync()
    {
        if (!Filters.Apply())
        {
            return Task.CompletedTask;
        }

        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>Drops every filter, edited and applied, and asks for the first page of all leads.</summary>
    public Task ClearFiltersAsync()
    {
        Filters.Clear();
        Skip = 0;
        return LoadPageAsync();
    }

    /// <summary>
    /// Starts over at the first page, without filters, when the caller now stands somewhere
    /// else; otherwise leaves the page as it is.
    /// </summary>
    /// <remarks>Filters chosen for one organization are never carried to another.</remarks>
    public Task ContextChangedAsync(Guid? activeOrganizationId)
    {
        if (activeOrganizationId == loadedFor)
        {
            return Task.CompletedTask;
        }

        Filters.Reset();
        return LoadAsync(activeOrganizationId);
    }

    /// <summary>
    /// Loads the page that starts at <paramref name="skip"/> under the filters already applied,
    /// as the list address names it (spec LG-033, R3).
    /// </summary>
    public Task LoadAppliedAsync(int skip)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);

        Skip = skip;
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

        State = LeadHistoryState.Loading;
        Problem = null;

        HttpStatusCode? status;
        try
        {
            var filtered = Filters.IsApplied;
            var result = await leads.GetListAsync(Filters.QueryFor(Skip, PageSize), token);

            if (mine != generation)
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } page })
            {
                TotalCount = page.TotalCount;
                Rows = page.Items.Select(ToRow).ToList();
                State = Rows.Count > 0 || TotalCount > 0 ? LeadHistoryState.Loaded
                    : !filtered ? LeadHistoryState.Empty
                    : LeadHistoryState.NoMatch;
                return;
            }

            // The envelope decides, not the transport: a refusal carried by a 200 is a refusal.
            status = LeadErrors.Read(result).Status;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Overtaken or left: the newer load, or nothing, owns the state now.
            return;
        }
        catch (Exception exception) when (mine == generation)
        {
            // The network, or an answer without the service's envelope.
            status = LeadErrors.Read(exception).Status;
        }
        catch (Exception)
        {
            return;
        }

        Rows = [];
        Problem = LeadErrors.ForList(status);
        State = LeadHistoryState.Error;
    }

    private static LeadHistoryRow ToRow(LeadSummaryDto lead) => new(
        lead.Id,
        lead.Source,
        lead.SourcePlaceId,
        lead.Status,
        LeadMessages.Status(lead.Status),
        lead.CreatedAt,
        lead.UpdatedAt,
        LeadNavigation.Detail(lead.Id));
}
