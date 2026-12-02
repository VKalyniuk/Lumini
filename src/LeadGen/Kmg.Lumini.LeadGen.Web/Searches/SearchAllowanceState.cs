using System.Net;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What the allowance read stands at.</summary>
public enum SearchAllowanceLoad
{
    /// <summary>Not read in this context, or what was read is no longer this form's.</summary>
    None = 0,

    Loading = 1,

    /// <summary>A snapshot for the organization the caller stands in is held.</summary>
    Loaded = 2,

    /// <summary>No usable snapshot: usage is unknown, no count is shown, a refresh is offered.</summary>
    Failed = 3
}

/// <summary>
/// The New search form's allowance snapshot: when it is read, which answer is kept, and what is
/// announced (spec LG-017, R1, R2, R5-R7).
/// </summary>
/// <remarks>
/// <para>
/// Only GET is ever sent from here, and only when asked: once when the form is entered, on an
/// explicit refresh, and once after a run returns to the same mounted form. No timer, poll or
/// retry; a refresh while a read is in flight joins it. Nothing here submits, waits for, or
/// replays a run, and nothing here touches the form's inputs.
/// </para>
/// <para>
/// Every read is keyed by the organization the caller stood in when it was sent and by a request
/// generation. A change of where the caller stands, a sign-out, a permission change or leaving the
/// form cancels the read, moves the generation on and drops the snapshot; an answer that arrives
/// after that, or one naming another organization, is dropped. A run's return also moves the
/// generation on before its own read, so a read sent before the run can never overwrite the
/// snapshot taken after it. The snapshot lives here, in memory only.
/// </para>
/// </remarks>
public sealed class SearchAllowanceState(ISearchApi searches)
{
    private int generation;
    private bool mounted;
    private Guid? context;
    private CancellationTokenSource? read;
    private Task? inFlight;

    public SearchAllowanceLoad LoadState { get; private set; } = SearchAllowanceLoad.None;

    /// <summary>The snapshot, while it is this form's and the read succeeded; otherwise <c>null</c>.</summary>
    public SearchAllowanceDto? Snapshot { get; private set; }

    /// <summary>Why the last read gave no snapshot, or <c>null</c>.</summary>
    public SearchProblem? Problem { get; private set; }

    /// <summary>The polite status line of the last refresh that completed, or <c>null</c>.</summary>
    public string? Announcement { get; private set; }

    /// <summary>
    /// How many refreshes have completed and been announced: the status region speaks only when
    /// this moves, never on a re-render while the person types.
    /// </summary>
    public int AnnouncementCount { get; private set; }

    /// <summary>
    /// The New search form opens on <paramref name="relativePath"/> for a caller with these grants
    /// in <paramref name="activeOrganizationId"/>. The allowance is read once, and only when
    /// <see cref="SearchAllowanceView.ShowsAllowance"/> admits it.
    /// </summary>
    public Task EnterAsync(string relativePath, ProductGrants grants, Guid? activeOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(grants);

        if (!SearchAllowanceView.ShowsAllowance(relativePath, grants))
        {
            Leave();
            return Task.CompletedTask;
        }

        Release();
        mounted = true;
        context = activeOrganizationId;
        return Start(announce: false);
    }

    /// <summary>The person asked for a refresh; a read already in flight is joined, not repeated.</summary>
    public Task RefreshAsync()
    {
        if (!mounted)
        {
            return Task.CompletedTask;
        }

        return inFlight ?? Start(announce: true);
    }

    /// <summary>
    /// A run submitted from this form in <paramref name="activeOrganizationId"/> returned, however
    /// it ended. While the same form and context are mounted, any read sent before it is dropped
    /// and one new read is sent; the run itself is never sent again.
    /// </summary>
    public Task RunReturnedAsync(Guid? activeOrganizationId)
    {
        if (!mounted || activeOrganizationId != context)
        {
            return Task.CompletedTask;
        }

        Invalidate();
        return Start(announce: true);
    }

    /// <summary>
    /// The caller now stands in <paramref name="activeOrganizationId"/>, after a switch or an auth
    /// refresh: the snapshot of another organization is dropped, and nothing is read until asked.
    /// </summary>
    public void ContextChanged(Guid? activeOrganizationId)
    {
        if (activeOrganizationId != context)
        {
            Release();
            context = activeOrganizationId;
        }
    }

    /// <summary>The form leaves: any read is cancelled and the snapshot dropped.</summary>
    public void Leave()
    {
        Release();
        mounted = false;
    }

    /// <summary>
    /// Drops the snapshot and any outstanding answer: a sign-out, a permission change or a change
    /// of auth context. The form stays mounted, so an explicit refresh may read again.
    /// </summary>
    public void Release()
    {
        Invalidate();
        LoadState = SearchAllowanceLoad.None;
        Snapshot = null;
        Problem = null;
        Announcement = null;
    }

    private void Invalidate()
    {
        generation++;
        read?.Cancel();
        read?.Dispose();
        read = null;
        inFlight = null;
    }

    private Task Start(bool announce)
    {
        read = new CancellationTokenSource();
        var mine = generation;
        var task = ReadAsync(mine, context, announce, read.Token);

        // A read that answered synchronously is not joined by a later refresh.
        if (!task.IsCompleted)
        {
            inFlight = task;
        }

        return task;
    }

    private async Task ReadAsync(int mine, Guid? capturedContext, bool announce, CancellationToken token)
    {
        LoadState = SearchAllowanceLoad.Loading;
        Snapshot = null;
        Problem = null;

        HttpStatusCode? status;
        try
        {
            var result = await searches.GetAllowanceAsync(token);
            if (mine != generation || token.IsCancellationRequested)
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } snapshot } && snapshot.OrganizationId == capturedContext)
            {
                Settle(SearchAllowanceLoad.Loaded, snapshot, null, announce ? SearchAllowanceView.Refreshed : null);
                return;
            }

            // A success without a snapshot, or one for another organization, is no usable answer.
            status = result is { IsSuccess: false } ? result.StatusCode : null;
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

        var problem = ForRead(status);
        Settle(SearchAllowanceLoad.Failed, null, problem, announce ? problem.Message : null);
    }

    private void Settle(SearchAllowanceLoad load, SearchAllowanceDto? snapshot, SearchProblem? problem, string? announcement)
    {
        inFlight = null;
        LoadState = load;
        Snapshot = snapshot;
        Problem = problem;

        if (announcement is not null)
        {
            Announcement = announcement;
            AnnouncementCount++;
        }
    }

    // LG-006's session policy: a 401 asks for the session again, a 403 for the grants; anything
    // else leaves usage unknown with an explicit refresh. Never a zero in place of a count.
    private static SearchProblem ForRead(HttpStatusCode? status) => status switch
    {
        HttpStatusCode.Unauthorized => new(SearchMessages.SessionEnded, SearchRecovery.RefreshSession),
        HttpStatusCode.Forbidden => new(SearchAllowanceView.Unavailable, SearchRecovery.RefreshPermissions),
        _ => new(SearchAllowanceView.Unavailable, SearchRecovery.Retry)
    };
}
