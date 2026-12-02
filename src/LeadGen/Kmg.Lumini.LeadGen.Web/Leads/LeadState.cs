using Kmg.Lumini.LeadGen.Web.Auth;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// What a Lead request was started under: the generation of the Lead state and the organization
/// the caller stood in. Its answer is the view's only while both are still current.
/// </summary>
public readonly record struct LeadTicket(int Generation, Guid? OrganizationId);

/// <summary>
/// The lifetime every Lead view shares: which context the views stand in, the generation their
/// requests carry, and the transient outcome one view hands the next (spec LG-009, R12, R13).
/// </summary>
/// <remarks>
/// <para>
/// One per application, in memory only: it depends on nothing, so nothing of it reaches storage,
/// a URL or a log, and a reloaded page starts with none of it - a reloaded create URL proves its
/// source again and never replays a save.
/// </para>
/// <para>
/// A sign-out, a status in which the caller cannot work, or a change of the organization they
/// stand in releases it: the generation moves on, so a request started before can no longer
/// render, navigate or be replayed in the new context; what was held is dropped; and
/// <see cref="Released"/> tells the views to drop their own selection, drafts and batches.
/// </para>
/// </remarks>
public sealed class LeadState
{
    private int generation;
    private bool ready;
    private (Guid LeadId, string Message, LeadTicket Ticket)? announcement;

    /// <summary>The organization the Lead views stand in, as last observed.</summary>
    public Guid? OrganizationId { get; private set; }

    /// <summary>Raised after the state was released; a view drops what it holds.</summary>
    public event Action? Released;

    /// <summary>A ticket for a request starting now.</summary>
    public LeadTicket Begin() => new(generation, OrganizationId);

    /// <summary>Whether an answer to a request started with <paramref name="ticket"/> is still the views' to act on.</summary>
    public bool IsCurrent(LeadTicket ticket) =>
        ready && ticket.Generation == generation && ticket.OrganizationId == OrganizationId;

    /// <summary>
    /// The caller's session now stands at <paramref name="status"/> in
    /// <paramref name="activeOrganizationId"/>: a sign-out, a status in which they cannot work or
    /// another organization releases everything held; the same context again changes nothing.
    /// </summary>
    public void Observe(AuthStatus status, Guid? activeOrganizationId)
    {
        if (status != AuthStatus.Ready)
        {
            Release();
            ready = false;
            OrganizationId = null;
            return;
        }

        if (ready && activeOrganizationId == OrganizationId)
        {
            return;
        }

        Release();
        ready = true;
        OrganizationId = activeOrganizationId;
    }

    /// <summary>
    /// Keeps <paramref name="message"/> for the detail view of <paramref name="leadId"/>, which
    /// announces it once - an outcome that crosses one navigation, in the same context.
    /// </summary>
    public void Announce(Guid leadId, string message, LeadTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(message);

        announcement = IsCurrent(ticket) ? (leadId, message, ticket) : null;
    }

    /// <summary>
    /// The outcome kept for <paramref name="leadId"/>, once, when it was kept in the current
    /// context; otherwise <c>null</c>. Any other outcome held is dropped.
    /// </summary>
    public string? TakeAnnouncement(Guid leadId)
    {
        var held = announcement;
        announcement = null;

        return held is { } kept && kept.LeadId == leadId && IsCurrent(kept.Ticket) ? kept.Message : null;
    }

    /// <summary>Drops everything held and every request outstanding.</summary>
    public void Release()
    {
        generation++;
        announcement = null;
        Released?.Invoke();
    }
}
