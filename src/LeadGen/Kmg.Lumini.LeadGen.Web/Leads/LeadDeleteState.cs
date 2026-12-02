using System.Net;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// What an open delete confirmation is bound to: the lead, the reference it shows, the context it
/// was opened in and the detail view it was opened from. Confirming deletes this lead and no other.
/// </summary>
/// <param name="LeadId">The lead the confirmation deletes - never the route's current id.</param>
/// <param name="Reference">The lead's reference, shown in the confirmation.</param>
/// <param name="Ticket">The Lead context the confirmation was opened in.</param>
/// <param name="View">The generation of the detail view it was opened from.</param>
public sealed record LeadDeleteTarget(Guid LeadId, string Reference, LeadTicket Ticket, int View);

/// <summary>
/// A lead detail page's deletion: the confirmation's captured target, the one delete in flight and
/// what its answer may still do, decided here so it is tested; <c>LeadDetail.razor</c> draws it
/// (spec LG-035, R1-R5).
/// </summary>
/// <remarks>
/// <para>
/// One per mounted detail page. Every freshly loaded lead is a new view (<see cref="Bind"/>), and
/// every route change, sign-out, switch or loss of Lead Write ends the view the confirmation was
/// opened from: the confirmation closes and can no longer send anything. Confirm checks the
/// captured lead, context, view and the caller's Lead Write again before it sends.
/// </para>
/// <para>
/// At most one delete is in flight: while it is, nothing opens or sends another, whatever is
/// clicked, pressed or closed. Closing the confirmation before sending sends nothing; closing it
/// afterwards only hides it - the delete is not cancelled and nothing says so. Only a success
/// for the view it was sent from navigates; a late answer for an ended view changes nothing. A
/// delete whose answer never arrived may have been committed, so it is never sent again by
/// itself: a new delete needs an explicit reload of the lead and a fresh confirmation.
/// </para>
/// </remarks>
public sealed class LeadDeleteState : IDisposable
{
    private readonly ILeadApi leads;
    private readonly LeadState context;
    private int view;
    private (Guid LeadId, string Reference)? shown;

    public LeadDeleteState(ILeadApi leads, LeadState context)
    {
        this.leads = leads;
        this.context = context;
        context.Released += OnReleased;
    }

    /// <summary>What the open confirmation deletes; <c>null</c> when none is bound.</summary>
    public LeadDeleteTarget? Target { get; private set; }

    /// <summary>Whether the confirmation is shown.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Whether a sent delete has no answer yet; nothing else is sent meanwhile.</summary>
    public bool IsPending { get; private set; }

    /// <summary>
    /// Whether the last delete's outcome is unknown: only an explicit reload of the lead offers
    /// Delete again.
    /// </summary>
    public bool RequiresReload { get; private set; }

    /// <summary>Why the last delete did not delete; the lead stays shown.</summary>
    public LeadProblem? Problem { get; private set; }

    /// <summary>What the detail says while a delete is pending, also after its confirmation was closed.</summary>
    public string? Notice => IsPending ? LeadMessages.DeletionRequested : null;

    /// <summary>Whether Delete can open a confirmation now.</summary>
    public bool CanOpen => shown is not null && !IsPending && !RequiresReload;

    /// <summary>
    /// A freshly loaded lead <paramref name="leadId"/> with <paramref name="reference"/> is shown:
    /// a new view, which an open confirmation of the previous one no longer belongs to.
    /// </summary>
    public void Bind(Guid leadId, string reference)
    {
        ArgumentNullException.ThrowIfNull(reference);

        EndView();
        shown = (leadId, reference);
        Problem = null;
        RequiresReload = false;
    }

    /// <summary>
    /// The view ended - another route, mode or lead: the confirmation closes and its capture can
    /// no longer send. A delete already sent stays in flight; its answer then changes nothing.
    /// </summary>
    public void Invalidate()
    {
        EndView();
        shown = null;
    }

    /// <summary>
    /// The caller's grants changed: without <paramref name="mayDelete"/> (Lead Read and Lead Write)
    /// the open confirmation closes and can no longer send.
    /// </summary>
    public void Revalidate(bool mayDelete)
    {
        if (!mayDelete)
        {
            EndView();
        }
    }

    /// <summary>
    /// Opens the confirmation for the shown lead when it is still <paramref name="currentId"/> and
    /// the caller <paramref name="mayDelete"/>; nothing is sent yet.
    /// </summary>
    /// <returns>Whether the confirmation opened.</returns>
    public bool Open(Guid? currentId, bool mayDelete)
    {
        if (!CanOpen || shown is not { } lead || lead.LeadId != currentId || !mayDelete)
        {
            return false;
        }

        var ticket = context.Begin();
        if (!context.IsCurrent(ticket))
        {
            return false;
        }

        Target = new LeadDeleteTarget(lead.LeadId, lead.Reference, ticket, view);
        IsOpen = true;
        Problem = null;
        return true;
    }

    /// <summary>
    /// Closes the confirmation. Before a delete is sent, nothing is sent; while one is pending,
    /// the confirmation is only hidden - the delete goes on and is not called back.
    /// </summary>
    public void Close()
    {
        IsOpen = false;

        if (!IsPending)
        {
            Target = null;
        }
    }

    /// <summary>
    /// Deletes the captured lead, once, when the confirmation is still for
    /// <paramref name="currentId"/> in the view and context it was opened in and the caller still
    /// <paramref name="mayDelete"/>.
    /// </summary>
    /// <returns>
    /// The list to go to after a delete of the still current view; otherwise <c>null</c> - nothing
    /// was sent, the answer belongs to an ended view, or the delete failed and the lead stays shown
    /// with <see cref="Problem"/>.
    /// </returns>
    public async Task<string?> ConfirmAsync(Guid? currentId, bool mayDelete)
    {
        if (IsPending || !IsOpen || Target is not { } target)
        {
            return null;
        }

        if (target.LeadId != currentId || target.View != view || !context.IsCurrent(target.Ticket) || !mayDelete)
        {
            EndView();
            return null;
        }

        IsPending = true;

        HttpStatusCode? status;
        string? message;
        try
        {
            var result = await leads.DeleteAsync(target.LeadId);

            if (!IsCurrent(target))
            {
                return null;
            }

            if (result is { IsSuccess: true })
            {
                IsOpen = false;
                Target = null;
                shown = null;
                return LeadNavigation.List;
            }

            (status, message) = LeadErrors.Read(result);
        }
        catch (Exception exception) when (IsCurrent(target))
        {
            (status, message) = LeadErrors.Read(exception);
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            IsPending = false;
        }

        IsOpen = false;
        Target = null;
        Problem = ForDelete(status, message);
        RequiresReload = Problem.Recovery == LeadRecovery.Reload;
        return null;
    }

    public void Dispose()
    {
        context.Released -= OnReleased;
        Invalidate();
    }

    // A delete by id that is refused as forbidden or unknown says the lead is not available, as a
    // read does, and never that it was deleted (spec LG-009, R14).
    private static LeadProblem ForDelete(HttpStatusCode? status, string? message) => status switch
    {
        HttpStatusCode.Forbidden => new(LeadMessages.LeadUnavailable, LeadRecovery.RefreshPermissions),
        _ => LeadErrors.ForChange(status, message)
    };

    private bool IsCurrent(LeadDeleteTarget target) => target.View == view && context.IsCurrent(target.Ticket);

    private void EndView()
    {
        view++;
        IsOpen = false;
        Target = null;
    }

    // A sign-out or a switch: nothing of the old context's lead, confirmation or outcome survives.
    private void OnReleased()
    {
        Invalidate();
        Problem = null;
        RequiresReload = false;
    }
}
