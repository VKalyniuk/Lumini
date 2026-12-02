using System.Net;
using Kmg.Lumini.BuildingBlocks.Sdk.Endpoints;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads.Commands;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>What became of one reference of a batch.</summary>
public enum LeadBatchItemOutcome
{
    /// <summary>Never sent: the batch stopped before it.</summary>
    NotAttempted = 0,

    /// <summary>Saved as a new lead.</summary>
    Added = 1,

    /// <summary>The organization already had a lead for the business; nothing changed.</summary>
    AlreadySaved = 2,

    /// <summary>Refused: nothing was saved for it.</summary>
    Failed = 3,

    /// <summary>
    /// Sent, but no definitive answer arrived: it may have been saved. Not a rollback, and
    /// never sent again by itself.
    /// </summary>
    Unknown = 4
}

/// <summary>Why a batch stopped before its last reference.</summary>
public enum LeadBatchStop
{
    /// <summary>Every reference was sent.</summary>
    None = 0,

    /// <summary>The session or the organization the caller stands in changed.</summary>
    ContextChanged = 1,

    /// <summary>The page was left.</summary>
    Cancelled = 2,

    /// <summary>A 401: the session has ended.</summary>
    SessionEnded = 3,

    /// <summary>A 403: the caller may no longer save leads here.</summary>
    PermissionLost = 4,

    /// <summary>A save's answer never arrived.</summary>
    OutcomeUnknown = 5
}

/// <summary>One reference of a batch and what became of it.</summary>
/// <param name="LeadId">The lead the save answered with, for an added or already saved one.</param>
/// <param name="Problem">Why it failed, or why its outcome is unknown.</param>
public sealed record LeadBatchItem(int Rank, LeadBatchItemOutcome Outcome, Guid? LeadId, LeadProblem? Problem);

/// <summary>How many references of a batch ended in each outcome.</summary>
public sealed record LeadBatchSummary(int Added, int AlreadySaved, int Failed, int Unknown, int NotAttempted)
{
    /// <summary>The summary of <paramref name="items"/>.</summary>
    public static LeadBatchSummary Of(IReadOnlyCollection<LeadBatchItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        int Count(LeadBatchItemOutcome outcome) => items.Count(item => item.Outcome == outcome);

        return new(
            Count(LeadBatchItemOutcome.Added),
            Count(LeadBatchItemOutcome.AlreadySaved),
            Count(LeadBatchItemOutcome.Failed),
            Count(LeadBatchItemOutcome.Unknown),
            Count(LeadBatchItemOutcome.NotAttempted));
    }
}

/// <summary>A finished batch: every reference in rank order, its summary, and why it stopped.</summary>
/// <param name="Ticket">
/// What the batch was started under; once <see cref="LeadState.IsCurrent"/> no longer holds for
/// it, the result is a late completion and the view ignores it.
/// </param>
public sealed record LeadBatchResult(
    IReadOnlyList<LeadBatchItem> Items,
    LeadBatchSummary Summary,
    LeadBatchStop Stop,
    LeadTicket Ticket);

/// <summary>
/// Saves a confirmed selection as leads, one reference at a time (spec LG-009, R11, R12).
/// </summary>
/// <remarks>
/// <para>
/// Each reference is its own single-item save, sent in rank order, with at most one in flight;
/// each stands alone, so a refused one leaves the others' saves committed. There is no bulk
/// request, no all-or-nothing promise and no retry.
/// </para>
/// <para>
/// A change of session or organization, a page left, a 401, a 403 or a save whose answer never
/// arrived stops the batch: nothing more is sent, and the references after it are marked not
/// attempted. A lost answer is <see cref="LeadBatchItemOutcome.Unknown"/>, not proof that
/// nothing was saved, and is never sent again; the Leads list or an explicit later save
/// reconciles it, a duplicate answering as already saved.
/// </para>
/// </remarks>
public sealed class LeadBatchSave(ILeadApi leads, LeadState state)
{
    private LeadBatchItem[] items = [];

    /// <summary>Whether a batch is running; a second one does not start meanwhile.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>The running or last batch's references in rank order, as far as they got.</summary>
    public IReadOnlyList<LeadBatchItem> Items => items;

    /// <summary>Raised after a reference's outcome is known, for the view to show progress.</summary>
    public event Action? Changed;

    /// <summary>Saves the references of <paramref name="request"/>, one at a time, in rank order.</summary>
    /// <param name="cancellationToken">Cancelled when the page is left.</param>
    /// <returns>The finished batch, or <c>null</c> when one was already running and none started.</returns>
    public async Task<LeadBatchResult?> RunAsync(LeadBatchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (IsRunning)
        {
            return null;
        }

        IsRunning = true;
        var ticket = state.Begin();
        var ranks = request.Ranks.Distinct().Order().ToArray();
        items = [.. ranks.Select(rank => new LeadBatchItem(rank, LeadBatchItemOutcome.NotAttempted, null, null))];
        var stop = LeadBatchStop.None;

        try
        {
            for (var index = 0; index < ranks.Length && stop == LeadBatchStop.None; index++)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    stop = LeadBatchStop.Cancelled;
                    break;
                }

                if (!state.IsCurrent(ticket) || state.OrganizationId != request.OrganizationId)
                {
                    stop = LeadBatchStop.ContextChanged;
                    break;
                }

                (items[index], stop) = await SaveAsync(request.SourceSearchId, ranks[index], cancellationToken);

                // An answer that arrives after a switch or a sign-out stops the rest, and the
                // view, seeing the ticket no longer current, ignores the result.
                if (stop == LeadBatchStop.None && !state.IsCurrent(ticket))
                {
                    stop = LeadBatchStop.ContextChanged;
                }

                Changed?.Invoke();
            }
        }
        finally
        {
            IsRunning = false;
        }

        return new LeadBatchResult(items, LeadBatchSummary.Of(items), stop, ticket);
    }

    private async Task<(LeadBatchItem Item, LeadBatchStop Stop)> SaveAsync(Guid sourceSearchId, int rank, CancellationToken cancellationToken)
    {
        // The organization is left out: the lead is saved in the one the caller stands in.
        var command = new SaveLeadCommand { SourceSearchId = sourceSearchId, Rank = rank, OrganizationId = null };
        Result<SaveLeadResultDto> result;

        try
        {
            result = await leads.SaveAsync(command, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page was left while the save was in flight: it may have reached the service.
            return (Unknown(rank), LeadBatchStop.Cancelled);
        }
        catch (Exception exception)
        {
            var (status, message) = LeadErrors.Read(exception);
            return Refused(rank, status, message);
        }

        if (result is { IsSuccess: true, Data: { } saved })
        {
            var outcome = saved.Outcome == SaveLeadOutcome.AlreadySaved
                ? LeadBatchItemOutcome.AlreadySaved
                : LeadBatchItemOutcome.Added;

            return (new LeadBatchItem(rank, outcome, saved.Id, null), LeadBatchStop.None);
        }

        if (result is null or { IsSuccess: true })
        {
            // A success that names no lead does not say what was saved.
            return (Unknown(rank), LeadBatchStop.OutcomeUnknown);
        }

        var (envelopeStatus, envelopeMessage) = LeadErrors.Read(result);
        return Refused(rank, envelopeStatus, envelopeMessage);
    }

    private static (LeadBatchItem Item, LeadBatchStop Stop) Refused(int rank, HttpStatusCode? status, string? message)
    {
        var problem = LeadErrors.ForChange(status, message);

        return problem.Recovery switch
        {
            LeadRecovery.RefreshSession => (Failed(rank, problem), LeadBatchStop.SessionEnded),
            LeadRecovery.RefreshPermissions => (Failed(rank, problem), LeadBatchStop.PermissionLost),
            LeadRecovery.Reload => (new LeadBatchItem(rank, LeadBatchItemOutcome.Unknown, null, problem), LeadBatchStop.OutcomeUnknown),
            _ => (Failed(rank, problem), LeadBatchStop.None)
        };
    }

    private static LeadBatchItem Failed(int rank, LeadProblem problem) =>
        new(rank, LeadBatchItemOutcome.Failed, null, problem);

    private static LeadBatchItem Unknown(int rank) =>
        new(rank, LeadBatchItemOutcome.Unknown, null, LeadErrors.ForChange(null, null));
}
