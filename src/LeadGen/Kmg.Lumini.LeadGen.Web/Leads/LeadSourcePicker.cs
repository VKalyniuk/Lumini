using System.Net;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>Where the create page's source stands.</summary>
public enum LeadSourceState
{
    /// <summary>Nothing is held: not started yet, or dropped by a change of context.</summary>
    None = 0,

    /// <summary>The caller cannot read searches, so no source can be proved and nothing is asked.</summary>
    NotPermitted = 1,

    /// <summary>The caller chooses a search from the active organization's history.</summary>
    Browsing = 2,

    /// <summary>The chosen search is being read.</summary>
    Loading = 3,

    /// <summary>The chosen search is read; its stored results can be chosen from.</summary>
    Loaded = 4,

    /// <summary>The chosen search could not be read; <see cref="LeadSourcePicker.SourceProblem"/> says why.</summary>
    Failed = 5
}

/// <summary>A save that created or found a lead: where to go, and what to announce there.</summary>
public sealed record LeadCreated(Guid LeadId, SaveLeadOutcome Outcome, string Destination, string Message);

/// <summary>
/// The create page's source: the stored search result a lead is saved from, proved by a fresh
/// read the caller is authorized for, and the save itself (spec LG-009, R4-R6, R13).
/// </summary>
/// <remarks>
/// <para>
/// A preselection - a search id and a rank from the address - is only a hint: the search is read
/// again, and only a rank among its stored results is taken. Without one, the caller pages the
/// active organization's searches and chooses a search, then one of its results; there is no
/// manual reference. Nothing of a business is ever held: the proof is the search's id, its
/// organization and its stored ranked references.
/// </para>
/// <para>
/// Save is offered only with Lead Write and Search Read, a chosen result, and a source in the
/// organization the caller stands in; a source elsewhere offers a switch instead, which saves
/// nothing. The save names no organization, so the lead goes where the caller stands, and sets
/// no status or note, so the service's defaults apply - and a lead already saved keeps its own.
/// The service still proves the source; these checks only spare a request it would refuse.
/// </para>
/// <para>
/// A sign-out or a switch drops the source, the choice and the history; an answer that arrives
/// after that, or after a newer choice, changes nothing.
/// </para>
/// </remarks>
public sealed class LeadSourcePicker : IDisposable
{
    private readonly ISearchApi searches;
    private readonly ILeadApi leads;
    private readonly LeadState context;
    private ProductGrants grants = ProductGrants.None;
    private int request;

    public LeadSourcePicker(ISearchApi searches, ILeadApi leads, LeadState context)
    {
        this.searches = searches;
        this.leads = leads;
        this.context = context;
        context.Released += Drop;
    }

    public LeadSourceState State { get; private set; }

    /// <summary>The active organization's searches, while the caller is choosing one.</summary>
    public SearchHistory? History { get; private set; }

    /// <summary>The stored search the lead would be saved from; <c>null</c> until it is read.</summary>
    public SearchDto? Source { get; private set; }

    /// <summary>The source's stored results in rank order, each only its rank and Maps link.</summary>
    public IReadOnlyList<SearchReference> References => Source is null ? [] : SearchResults.References(Source);

    /// <summary>The chosen result's rank; always one of the source's stored results.</summary>
    public int? SelectedRank { get; private set; }

    /// <summary>The chosen result's stored reference, for the confirmation.</summary>
    public SearchResultRefDto? Selected =>
        Source?.Results.FirstOrDefault(reference => reference.Rank == SelectedRank);

    /// <summary>A note about the choice - a preselected rank the search does not hold - or <c>null</c>.</summary>
    public string? Notice { get; private set; }

    /// <summary>Why the source could not be read, and what the page offers for it.</summary>
    public SearchProblem? SourceProblem { get; private set; }

    /// <summary>Why the last save failed; the choice is kept, and nothing is sent again by itself.</summary>
    public LeadProblem? SaveProblem { get; private set; }

    public bool IsSaving { get; private set; }

    /// <summary>
    /// The organization the source belongs to when it is not the one the caller stands in: the
    /// page offers a switch to it instead of Save.
    /// </summary>
    public Guid? ForeignOrganizationId =>
        Source is { } source && source.OrganizationId != context.OrganizationId ? source.OrganizationId : null;

    /// <summary>Whether Save is offered and enabled.</summary>
    public bool CanSave =>
        State == LeadSourceState.Loaded
        && grants.LeadWrite
        && grants.ShowsSearches
        && ForeignOrganizationId is null
        && Selected is not null
        && !IsSaving;

    /// <summary>
    /// Whether "New search" is offered: the history is empty, and the caller may run a search.
    /// </summary>
    public bool OffersNewSearch =>
        State == LeadSourceState.Browsing && History?.State == SearchHistoryState.Empty && grants.SearchWrite;

    /// <summary>
    /// Starts the page for a caller with <paramref name="callerGrants"/>: proves the preselected
    /// search <paramref name="searchId"/> and <paramref name="rank"/> when given, and otherwise
    /// lists the active organization's searches. Without Search Read nothing is asked.
    /// </summary>
    public Task StartAsync(ProductGrants callerGrants, Guid? searchId, int? rank)
    {
        ArgumentNullException.ThrowIfNull(callerGrants);

        Drop();
        grants = callerGrants;

        if (!grants.ShowsSearches)
        {
            State = LeadSourceState.NotPermitted;
            return Task.CompletedTask;
        }

        return searchId is { } id ? LoadSourceAsync(id, rank) : BrowseAsync();
    }

    /// <summary>Lists the active organization's searches to choose from; the source chosen before is dropped.</summary>
    public Task BrowseAsync()
    {
        if (!grants.ShowsSearches)
        {
            return Task.CompletedTask;
        }

        request++;
        Source = null;
        SelectedRank = null;
        Notice = null;
        SourceProblem = null;
        SaveProblem = null;
        State = LeadSourceState.Browsing;

        History ??= new SearchHistory(searches);
        return History.LoadAsync(context.OrganizationId);
    }

    /// <summary>Chooses search <paramref name="searchId"/> as the source, read again from the service.</summary>
    public Task ChooseSearchAsync(Guid searchId) =>
        grants.ShowsSearches ? LoadSourceAsync(searchId, null) : Task.CompletedTask;

    /// <summary>Chooses the result at <paramref name="rank"/>; a rank the source does not hold is not taken.</summary>
    public void ChooseRank(int rank)
    {
        if (IsSaving || Source is not { } source)
        {
            return;
        }

        var held = source.Results.Any(reference => reference.Rank == rank);
        SelectedRank = held ? rank : null;
        Notice = held ? null : LeadMessages.RankNotInSource;
        SaveProblem = null;
    }

    /// <summary>
    /// Saves the chosen result as a lead where the caller stands, once. Returns where to go and
    /// what to announce there, or <c>null</c> when nothing was saved: Save was not offered and
    /// nothing was sent, the save failed (<see cref="SaveProblem"/>), or the context moved on.
    /// </summary>
    public async Task<LeadCreated?> SaveAsync()
    {
        if (!CanSave || Source is not { } source || Selected is not { } selected)
        {
            return null;
        }

        IsSaving = true;
        SaveProblem = null;
        var ticket = context.Begin();

        HttpStatusCode? status;
        string? message;
        try
        {
            var command = new SaveLeadCommand { SourceSearchId = source.Id, Rank = selected.Rank, OrganizationId = null };
            var result = await leads.SaveAsync(command);

            if (!context.IsCurrent(ticket))
            {
                return null;
            }

            if (result is { IsSuccess: true, Data: { } saved })
            {
                var announcement = saved.Outcome == SaveLeadOutcome.AlreadySaved ? LeadMessages.AlreadySaved : LeadMessages.Added;
                context.Announce(saved.Id, announcement, ticket);
                return new LeadCreated(saved.Id, saved.Outcome, LeadNavigation.Detail(saved.Id), announcement);
            }

            // A success that names no lead says nothing of what was saved.
            (status, message) = result is { IsSuccess: true } ? (null, null) : LeadErrors.Read(result);
        }
        catch (Exception exception) when (context.IsCurrent(ticket))
        {
            (status, message) = LeadErrors.Read(exception);
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            IsSaving = false;
        }

        SaveProblem = LeadErrors.ForChange(status, message);
        return null;
    }

    public void Dispose()
    {
        context.Released -= Drop;
        request++;
        History?.Dispose();
        History = null;
    }

    private async Task LoadSourceAsync(Guid searchId, int? rank)
    {
        var mine = ++request;
        var ticket = context.Begin();

        Source = null;
        SelectedRank = null;
        Notice = null;
        SourceProblem = null;
        SaveProblem = null;
        State = LeadSourceState.Loading;

        HttpStatusCode? status;
        try
        {
            var result = await searches.GetByIdAsync(searchId);

            if (mine != request || !context.IsCurrent(ticket))
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } search })
            {
                Source = search;
                State = LeadSourceState.Loaded;

                if (rank is { } preselected)
                {
                    ChooseRank(preselected);
                }

                return;
            }

            // A success without a search is an unknown id; a refusal carried by a 200 is a refusal.
            status = result is { IsSuccess: true } ? HttpStatusCode.NotFound : result?.StatusCode;
        }
        catch (Exception exception) when (mine == request && context.IsCurrent(ticket))
        {
            status = SearchErrors.Read(exception).Status;
        }
        catch (Exception)
        {
            return;
        }

        SourceProblem = SearchErrors.ForLoad(status);
        State = LeadSourceState.Failed;
    }

    // A sign-out or a switch: no source, choice or history of the old context survives.
    private void Drop()
    {
        request++;
        History?.Dispose();
        History = null;
        Source = null;
        SelectedRank = null;
        Notice = null;
        SourceProblem = null;
        SaveProblem = null;
        State = LeadSourceState.None;
    }
}
