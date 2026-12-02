using System.Net;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>Where a run stands.</summary>
public enum SearchRunPhase
{
    /// <summary>Nothing submitted, or what was submitted is no longer this view's.</summary>
    Idle = 0,

    /// <summary>Submitted; the answer has not arrived.</summary>
    Running = 1,

    /// <summary>The service answered with a stored search; its live response is held.</summary>
    Succeeded = 2,

    /// <summary>The run was refused with a definitive answer; no search was stored.</summary>
    Refused = 3,

    /// <summary>
    /// No usable answer arrived: the run may have been stored and counted. It is never
    /// submitted again from here; the history, or an explicit new search, is offered.
    /// </summary>
    OutcomeUnknown = 4
}

/// <summary>What a stored search's metadata load stands at.</summary>
public enum SearchMetadataState
{
    None = 0,
    Loading = 1,
    Loaded = 2,
    Failed = 3
}

/// <summary>
/// One run's live response, held in memory only, with what it was asked under: the search's
/// id, the organization the caller stood in, the submitted inputs and the request generation.
/// </summary>
public sealed record LiveSearchRun(
    SearchRunDto Run,
    Guid? OrganizationId,
    string Query,
    string Location,
    int Generation)
{
    public Guid SearchId => Run.Id;

    /// <summary>The number of businesses the run actually received.</summary>
    public int ReceivedCount => Run.Results.Count;
}

/// <summary>
/// The New and detail views' run state: one submission at a time, at most one live response,
/// and the stored search's metadata (spec LG-007, R5, R7, R11-R13).
/// </summary>
/// <remarks>
/// <para>
/// One per application. A run is a paid, synchronous request: it is sent once, stays busy until
/// it settles, and is never sent again by this class - not after a lost answer, not after an
/// auth refresh. A run whose answer is lost is <see cref="SearchRunPhase.OutcomeUnknown"/> until
/// the person explicitly starts over.
/// </para>
/// <para>
/// The live response lives only here, in memory: no storage, URL, log or other adapter is given
/// any of it, which is why this class depends on nothing but the Search client. Only the
/// immediate New-to-detail transition for the same search, in the same organization, keeps it;
/// leaving the detail view, a change of where the caller stands, a sign-out or a newer run drops
/// it. Every request carries a generation, and an answer whose generation is no longer current
/// is dropped: it can neither render, navigate nor be replayed in the new context.
/// </para>
/// </remarks>
public sealed class SearchRunState(ISearchApi searches)
{
    private int generation;
    private bool submitting;
    private bool claimed;
    private Guid? context;
    private CancellationTokenSource? metadataLoad;

    public SearchRunPhase Phase { get; private set; } = SearchRunPhase.Idle;

    /// <summary>
    /// Whether a run is in flight, also one this view no longer owns: a second submission
    /// waits until it settles.
    /// </summary>
    public bool IsBusy => submitting;

    /// <summary>The run's live response, while this view holds it.</summary>
    public LiveSearchRun? Live { get; private set; }

    /// <summary>Why the last run did not complete, or <c>null</c>.</summary>
    public SearchProblem? Problem { get; private set; }

    public SearchMetadataState MetadataState { get; private set; } = SearchMetadataState.None;

    /// <summary>The stored search: metadata and ranked references, never provider content.</summary>
    public SearchDto? Metadata { get; private set; }

    public SearchProblem? MetadataProblem { get; private set; }

    /// <summary>
    /// Submits the form once, for the organization the caller stands in.
    /// </summary>
    /// <returns>
    /// The detail page to open when the run answered with a stored search that is still this
    /// view's; otherwise <c>null</c>, and <see cref="Phase"/> says why.
    /// </returns>
    public async Task<string?> RunAsync(SearchForm form, Guid? activeOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(form);

        // A run in flight, or one whose outcome is unknown, is never joined by another.
        if (submitting || Phase == SearchRunPhase.OutcomeUnknown)
        {
            return null;
        }

        var command = form.ToCommand();
        if (command is null)
        {
            return null;
        }

        Release();
        var mine = generation;
        context = activeOrganizationId;
        submitting = true;
        Phase = SearchRunPhase.Running;

        HttpStatusCode? status;
        string? message;
        try
        {
            // No cancellation: abandoning the request would not undo it, only lose its answer.
            var result = await searches.RunAsync(command);

            if (mine != generation)
            {
                return null;
            }

            if (result is { IsSuccess: true, Data: { } run })
            {
                Live = new LiveSearchRun(run, activeOrganizationId, command.Query, command.Location, mine);
                Phase = SearchRunPhase.Succeeded;
                return SearchNavigation.Detail(run.Id);
            }

            // A success without a search, or no envelope at all, is no definitive refusal.
            status = result is { IsSuccess: false } ? result.StatusCode : null;
            message = result?.ExceptionMessage;
        }
        catch (Exception exception) when (mine == generation)
        {
            (status, message) = SearchErrors.Read(exception);
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            submitting = false;
        }

        Problem = SearchErrors.ForRun(status, message);
        Phase = Problem.Recovery == SearchRecovery.CheckHistory ? SearchRunPhase.OutcomeUnknown : SearchRunPhase.Refused;
        return null;
    }

    /// <summary>
    /// The live response for the detail view of <paramref name="searchId"/>, when it is the
    /// run just submitted from New in the same organization; any other held run is dropped.
    /// </summary>
    public LiveSearchRun? Claim(Guid searchId, Guid? activeOrganizationId)
    {
        // The detail view stands here from now on; a later change of context releases it.
        context = activeOrganizationId;

        if (Live is { } live && live.SearchId == searchId && live.OrganizationId == activeOrganizationId && live.Generation == generation)
        {
            claimed = true;
            return live;
        }

        ReleaseLive();
        return null;
    }

    /// <summary>
    /// Loads the stored search's metadata. A load that a newer one, a release or a context
    /// change overtook is cancelled and its answer dropped. The live response is never touched.
    /// </summary>
    public async Task LoadMetadataAsync(Guid searchId)
    {
        metadataLoad?.Cancel();
        metadataLoad?.Dispose();
        metadataLoad = new CancellationTokenSource();
        var token = metadataLoad.Token;
        var mine = generation;

        Metadata = null;
        MetadataProblem = null;
        MetadataState = SearchMetadataState.Loading;

        HttpStatusCode? status;
        try
        {
            var result = await searches.GetByIdAsync(searchId, token);

            if (mine != generation || token.IsCancellationRequested)
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } search })
            {
                Metadata = search;
                MetadataState = SearchMetadataState.Loaded;
                return;
            }

            // A success without a search is the same as an id that is not there.
            status = result is { IsSuccess: true } ? HttpStatusCode.NotFound : result?.StatusCode;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception) when (mine == generation)
        {
            status = SearchErrors.Read(exception).Status;
        }
        catch (Exception)
        {
            return;
        }

        MetadataProblem = SearchErrors.ForLoad(status);
        MetadataState = SearchMetadataState.Failed;
    }

    /// <summary>
    /// The caller now stands in <paramref name="activeOrganizationId"/>, after a switch or an
    /// auth refresh: everything held for another organization is dropped.
    /// </summary>
    public void ContextChanged(Guid? activeOrganizationId)
    {
        if (activeOrganizationId != context)
        {
            Release();
            context = activeOrganizationId;
        }
    }

    /// <summary>
    /// A Search view leaves. Only a completed run not yet claimed survives it: that is the
    /// New view handing its run to the matching detail view.
    /// </summary>
    public void LeaveView()
    {
        if (Phase == SearchRunPhase.Succeeded && Live is not null && !claimed)
        {
            return;
        }

        Release();
    }

    /// <summary>
    /// The person explicitly starts a new search, after a refusal or a lost answer; nothing
    /// is resubmitted.
    /// </summary>
    public void StartOver() => Release();

    /// <summary>
    /// Drops the live response, the metadata and any outstanding answer: a sign-out, a change
    /// of auth context, or a leave.
    /// </summary>
    public void Release()
    {
        generation++;
        metadataLoad?.Cancel();
        metadataLoad?.Dispose();
        metadataLoad = null;

        ReleaseLive();
        Problem = null;
        Phase = SearchRunPhase.Idle;
        Metadata = null;
        MetadataProblem = null;
        MetadataState = SearchMetadataState.None;
    }

    private void ReleaseLive()
    {
        Live = null;
        claimed = false;
        if (Phase == SearchRunPhase.Succeeded)
        {
            Phase = SearchRunPhase.Idle;
        }
    }
}
