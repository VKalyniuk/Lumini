using System.Net;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>Where a rerun's prefill stands.</summary>
public enum SearchRerunPrefillState
{
    /// <summary>A plain New search: no source was asked for.</summary>
    None = 0,

    /// <summary>The source is being read; the form can be neither edited nor run.</summary>
    Loading = 1,

    /// <summary>The source's query and location fill the form, which is editable and runnable.</summary>
    Ready = 2,

    /// <summary>The source could not be read: nothing can be run from it.</summary>
    Failed = 3,

    /// <summary>The <c>fromSearch</c> value is not a search id: nothing was looked up or can be run.</summary>
    Invalid = 4
}

/// <summary>How the New page presents a rerun's prefill in one state.</summary>
/// <param name="SourceText">Which stored search the parameters come from, once they do; otherwise <c>null</c>.</param>
/// <param name="SourcePath">The source's detail page, once the parameters come from it.</param>
/// <param name="TargetText">Where the new run is stored: the organization the caller stands in.</param>
/// <param name="OwnerNote">Said when the source belongs to another organization, otherwise <c>null</c>.</param>
/// <param name="Announcement">The loading or problem line, or <c>null</c>.</param>
/// <param name="ShowsForm">Whether the form is drawn at all; a failed or invalid source draws none.</param>
/// <param name="InputsDisabled">Whether the inputs are read-only because the source is still loading.</param>
/// <param name="CanSubmit">Whether Run search may be pressed.</param>
/// <param name="OffersRetry">Whether an explicit "Try again" of the read is offered.</param>
/// <param name="ExitPath">The plain New search offered instead, when the source cannot be used.</param>
/// <param name="LocationGuidance">The guidance shown with the editable location, as for any New search.</param>
/// <param name="FocusKey">Which view the page is in, for its heading focus.</param>
public sealed record SearchRerunView(
    string? SourceText,
    string? SourcePath,
    string TargetText,
    string? OwnerNote,
    SearchAnnouncement? Announcement,
    bool ShowsForm,
    bool InputsDisabled,
    bool CanSubmit,
    bool OffersRetry,
    string? ExitPath,
    string LocationGuidance,
    string FocusKey);

/// <summary>
/// A rerun's prefill: the New page filled from a stored search's query and entered location,
/// read through the ordinary by-id read, and run only by the person's explicit Run search
/// (spec LG-010, R1-R8).
/// </summary>
/// <remarks>
/// <para>
/// One per page view, in memory only. It holds the source's id, the organization the caller
/// stood in when the read started and a request generation; a read that a newer one, a clear or
/// a change of context overtook is cancelled and its answer dropped, so it can neither fill the
/// form nor say where the parameters came from.
/// </para>
/// <para>
/// Only the source's query and location are taken, never its owner, results, status or times:
/// the new run is a fresh search of the organization the caller stands in, sent as LG-007's
/// <see cref="Kmg.Lumini.LeadGenSearch.Sdk.Searches.Commands.RunSearchCommand"/> with no
/// organization. Nothing here ever runs a search by itself: reading the source, a retry of the
/// read, a reload or a switch only read it again.
/// </para>
/// </remarks>
public sealed class SearchRerunPrefill(ISearchApi searches)
{
    private int generation;
    private CancellationTokenSource? load;

    public SearchRerunPrefillState State { get; private set; } = SearchRerunPrefillState.None;

    /// <summary>The source asked for, when its id is valid.</summary>
    public Guid? SourceId { get; private set; }

    /// <summary>The source's owner, once it was read.</summary>
    public Guid? SourceOrganizationId { get; private set; }

    /// <summary>The organization the caller stood in when the read started: the new run's owner.</summary>
    public Guid? TargetOrganizationId { get; private set; }

    /// <summary>Why the source could not be read, or <c>null</c>.</summary>
    public SearchProblem? Problem { get; private set; }

    /// <summary>Whether the form's inputs may be changed.</summary>
    public bool AllowsEditing => State is SearchRerunPrefillState.None or SearchRerunPrefillState.Ready;

    /// <summary>The source a <c>fromSearch</c> value names: a non-empty search id, or <c>null</c>.</summary>
    public static Guid? SourceOf(string? fromSearch) =>
        Guid.TryParse(fromSearch, out var id) && id != Guid.Empty ? id : null;

    /// <summary>
    /// The Rerun link a detail page offers for <paramref name="stored"/>, or <c>null</c>: only a
    /// loaded search, and only to a caller who may run searches where they stand (R1).
    /// </summary>
    public static string? EntryFor(SearchControls controls, SearchDto? stored)
    {
        ArgumentNullException.ThrowIfNull(controls);

        return controls.ShowsNew && stored is not null ? SearchNavigation.Rerun(stored.Id) : null;
    }

    /// <summary>
    /// Reads the source <paramref name="fromSearch"/> names, for the caller standing in
    /// <paramref name="activeOrganizationId"/>; what was held before is dropped first.
    /// </summary>
    /// <returns>
    /// The form filled with the source's query and location when the read answered and is still
    /// current; otherwise <c>null</c>, and <see cref="State"/> says why. A <c>null</c>
    /// <paramref name="fromSearch"/> is a plain New search.
    /// </returns>
    public async Task<SearchForm?> LoadAsync(string? fromSearch, Guid? activeOrganizationId)
    {
        Clear();

        if (fromSearch is null)
        {
            return null;
        }

        TargetOrganizationId = activeOrganizationId;

        if (SourceOf(fromSearch) is not { } id)
        {
            State = SearchRerunPrefillState.Invalid;
            return null;
        }

        load = new CancellationTokenSource();
        var token = load.Token;
        var mine = generation;
        SourceId = id;
        State = SearchRerunPrefillState.Loading;

        HttpStatusCode? status;
        try
        {
            var result = await searches.GetByIdAsync(id, token);

            if (mine != generation || token.IsCancellationRequested)
            {
                return null;
            }

            if (result is { IsSuccess: true, Data: { } source } && source.Id == id)
            {
                SourceOrganizationId = source.OrganizationId;
                State = SearchRerunPrefillState.Ready;
                return SearchForm.Prefilled(source);
            }

            // A success without the search is the same as an id that is not there.
            status = result is { IsSuccess: true } ? HttpStatusCode.NotFound : result?.StatusCode;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception exception) when (mine == generation)
        {
            status = SearchErrors.Read(exception).Status;
        }
        catch (Exception)
        {
            return null;
        }

        Problem = SearchErrors.ForLoad(status);
        State = SearchRerunPrefillState.Failed;
        return null;
    }

    /// <summary>Whether Run search may be sent now, for the caller standing in <paramref name="activeOrganizationId"/>.</summary>
    public bool CanSubmit(Guid? activeOrganizationId) => State switch
    {
        SearchRerunPrefillState.None => true,
        SearchRerunPrefillState.Ready => activeOrganizationId == TargetOrganizationId,
        _ => false
    };

    /// <summary>
    /// The person's explicit Run search: the form as it now stands goes through LG-007's run,
    /// with no organization and nothing of the source but what the form holds (R5, R7).
    /// </summary>
    /// <returns>The detail page to open, or <c>null</c> when nothing was run or the run did not answer with a search.</returns>
    public Task<string?> RunAsync(SearchRunState run, SearchForm form, Guid? activeOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(form);

        return CanSubmit(activeOrganizationId) ? run.RunAsync(form, activeOrganizationId) : Task.FromResult<string?>(null);
    }

    /// <summary>
    /// The caller now stands in <paramref name="activeOrganizationId"/>: a prefill held for
    /// another organization is dropped.
    /// </summary>
    /// <returns>Whether one was dropped, so the page clears its form and reads the source again.</returns>
    public bool ContextChanged(Guid? activeOrganizationId)
    {
        if (State == SearchRerunPrefillState.None || activeOrganizationId == TargetOrganizationId)
        {
            return false;
        }

        Clear();
        return true;
    }

    /// <summary>Drops the source, its provenance and any outstanding read: a navigation, a sign-out or a leave.</summary>
    public void Clear()
    {
        generation++;
        load?.Cancel();
        load?.Dispose();
        load = null;

        State = SearchRerunPrefillState.None;
        SourceId = null;
        SourceOrganizationId = null;
        TargetOrganizationId = null;
        Problem = null;
    }

    /// <summary>The prefill as the New page presents it, for the caller standing in the named organization.</summary>
    public SearchRerunView View(Guid? activeOrganizationId, string? activeOrganizationName)
    {
        var ready = State == SearchRerunPrefillState.Ready && SourceId is not null;
        var unusable = State is SearchRerunPrefillState.Failed or SearchRerunPrefillState.Invalid;

        return new SearchRerunView(
            SourceText: ready ? SearchMessages.RerunSource(SourceId!.Value) : null,
            SourcePath: ready ? SearchNavigation.Detail(SourceId!.Value) : null,
            TargetText: SearchMessages.RunsIn(activeOrganizationName),
            OwnerNote: ready && SourceOrganizationId is { } owner && owner != activeOrganizationId
                ? SearchMessages.RerunSourceElsewhere(owner)
                : null,
            Announcement: State switch
            {
                SearchRerunPrefillState.Loading => new SearchAnnouncement(SearchMessages.RerunLoading, IsAlert: false),
                SearchRerunPrefillState.Failed when Problem is { } problem => new SearchAnnouncement(problem.Message, IsAlert: true),
                SearchRerunPrefillState.Invalid => new SearchAnnouncement(SearchMessages.RerunSourceInvalid, IsAlert: true),
                _ => null
            },
            ShowsForm: !unusable,
            InputsDisabled: State == SearchRerunPrefillState.Loading,
            CanSubmit: CanSubmit(activeOrganizationId),
            OffersRetry: State == SearchRerunPrefillState.Failed && Problem?.Recovery == SearchRecovery.Retry,
            ExitPath: unusable ? SearchNavigation.New : null,
            LocationGuidance: SearchMessages.LocationGuidance,
            FocusKey: State == SearchRerunPrefillState.None ? "new" : $"rerun:{SourceId?.ToString() ?? "invalid"}");
    }
}
