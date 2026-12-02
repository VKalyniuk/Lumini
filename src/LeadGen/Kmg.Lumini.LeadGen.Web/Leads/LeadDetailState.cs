using System.Globalization;
using System.Net;
using Kmg.Lumini.LeadGen.Web.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>Where the detail page's lead stands.</summary>
public enum LeadDetailLoad
{
    /// <summary>Nothing is held: not asked for yet, or dropped by a change of context.</summary>
    None = 0,

    Loading = 1,

    Loaded = 2,

    /// <summary>The lead could not be loaded; the page offers what <see cref="LeadDetailState.Problem"/> says.</summary>
    Failed = 3
}

/// <summary>One labelled value of a lead, as the detail page lists it.</summary>
public sealed record LeadField(string Label, string Text);

/// <summary>What the read-only detail page shows of a lead.</summary>
/// <param name="Fields">The reference, its provider, the status, the note and the times - nothing of the business.</param>
/// <param name="Maps">The lead's Maps link, or inert text when the address is not a safe one.</param>
/// <param name="SourceSearchPath">The source search's page, or <c>null</c> without Search Read.</param>
/// <param name="ShowsEdit">Whether "Edit" is offered (Lead Write).</param>
/// <param name="ShowsDelete">Whether "Delete" is offered (Lead Write).</param>
/// <param name="ShowsProviderFields">Whether provider business fields are shown; never, before LG-011.</param>
public sealed record LeadDetailView(
    Guid Id,
    IReadOnlyList<LeadField> Fields,
    SearchLink Maps,
    string? SourceSearchPath,
    bool ShowsEdit,
    bool ShowsDelete,
    bool ShowsProviderFields);

/// <summary>
/// One lead's detail page: the lead read and its edit mode's draft, decided here so it is tested;
/// <c>LeadDetail.razor</c> draws it (spec LG-009, R7, R8, R13, R14). Its removal is
/// <see cref="LeadDeleteState"/>'s (spec LG-035).
/// </summary>
/// <remarks>
/// <para>
/// It reads only the lead: no search and no provider is asked, so a member granted only Leads
/// works here, and nothing a lead does not carry is shown - the reference-only baseline
/// (LG-DEC-13, LG-DEC-14). Triage stays offered whether or not provider content can be shown.
/// </para>
/// <para>
/// Edit sends one update and returns to the detail; Cancel discards the draft without asking.
/// A failed change keeps the draft and is never sent again by itself. Every answer is acted on
/// only in the context it was asked in: a sign-out or a switch drops the lead and the draft, and
/// a late answer then changes nothing.
/// </para>
/// </remarks>
public sealed class LeadDetailState : IDisposable
{
    private readonly ILeadApi leads;
    private readonly LeadState context;
    private int request;

    public LeadDetailState(ILeadApi leads, LeadState context)
    {
        this.leads = leads;
        this.context = context;
        context.Released += Drop;
    }

    public LeadDetailLoad Load { get; private set; }

    /// <summary>The lead as last read; <c>null</c> unless <see cref="Load"/> is <see cref="LeadDetailLoad.Loaded"/>.</summary>
    public LeadDto? Lead { get; private set; }

    /// <summary>Why the last load failed, and what the page offers for it.</summary>
    public LeadProblem? Problem { get; private set; }

    /// <summary>The edit mode's draft; <c>null</c> outside edit mode.</summary>
    public LeadForm? Draft { get; private set; }

    /// <summary>Why the last save of the draft failed; the draft is kept.</summary>
    public LeadProblem? EditProblem { get; private set; }

    /// <summary>Whether an update is in flight; nothing else is sent meanwhile.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Reads lead <paramref name="id"/>; an older read still in flight no longer counts.</summary>
    public async Task LoadAsync(Guid id)
    {
        var mine = ++request;
        var ticket = context.Begin();

        Load = LeadDetailLoad.Loading;
        Lead = null;
        Problem = null;
        Draft = null;
        EditProblem = null;

        HttpStatusCode? status;
        try
        {
            var result = await leads.GetByIdAsync(id);

            if (mine != request || !context.IsCurrent(ticket))
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } lead })
            {
                Lead = lead;
                Load = LeadDetailLoad.Loaded;
                return;
            }

            // A success without a lead is an unknown id; a refusal carried by a 200 is a refusal.
            status = result is { IsSuccess: true } ? HttpStatusCode.NotFound : LeadErrors.Read(result).Status;
        }
        catch (Exception exception) when (mine == request && context.IsCurrent(ticket))
        {
            status = LeadErrors.Read(exception).Status;
        }
        catch (Exception)
        {
            return;
        }

        Problem = LeadErrors.ForLead(status);
        Load = LeadDetailLoad.Failed;
    }

    /// <summary>
    /// What the read-only page shows to a caller offered <paramref name="controls"/>; <c>null</c>
    /// until the lead is loaded.
    /// </summary>
    public LeadDetailView? View(LeadControls controls)
    {
        ArgumentNullException.ThrowIfNull(controls);

        if (Lead is not { } lead)
        {
            return null;
        }

        return new LeadDetailView(
            lead.Id,
            [
                new(LeadMessages.ProviderLabel, lead.Source),
                new(LeadMessages.ReferenceLabel, lead.SourcePlaceId),
                new(LeadMessages.StatusLabel, LeadMessages.Status(lead.Status)),
                new(LeadMessages.NoteLabel, lead.Note ?? LeadMessages.NoNote),
                new(LeadMessages.CreatedLabel, Time(lead.CreatedAt)),
                new(LeadMessages.UpdatedLabel, Time(lead.UpdatedAt))
            ],
            SearchLinks.For(lead.MapsUrl, LeadMessages.MapsLinkLabel),
            controls.ShowsSourceSearch ? SearchNavigation.Detail(lead.SourceSearchId) : null,
            controls.ShowsEdit,
            controls.ShowsDelete,
            SearchResults.ProviderFieldsEnabled);
    }

    /// <summary>Opens edit mode with a draft of the lead's current triage.</summary>
    public void BeginEdit()
    {
        if (Lead is { } lead && Draft is null)
        {
            Draft = LeadForm.From(lead);
            EditProblem = null;
        }
    }

    /// <summary>
    /// Sends the draft once. Returns the detail page to go to after a save, or <c>null</c> when
    /// nothing was saved: the input was not valid and nothing was sent, or the save failed and
    /// the draft is kept with <see cref="EditProblem"/>.
    /// </summary>
    public async Task<string?> SaveEditAsync()
    {
        if (IsBusy || Lead is not { } lead || Draft is not { } draft || draft.ToCommand(lead.Id) is not { } command)
        {
            return null;
        }

        IsBusy = true;
        EditProblem = null;
        var ticket = context.Begin();

        // A load of another lead meanwhile makes this answer late: it touches no other draft (spec LG-034, R4).
        var mine = request;

        HttpStatusCode? status;
        string? message;
        try
        {
            var result = await leads.UpdateAsync(lead.Id, command);

            if (mine != request || !context.IsCurrent(ticket))
            {
                return null;
            }

            if (result is { IsSuccess: true })
            {
                context.Announce(lead.Id, LeadMessages.Saved, ticket);
                Draft = null;
                return LeadNavigation.Detail(lead.Id);
            }

            (status, message) = LeadErrors.Read(result);
        }
        catch (Exception exception) when (mine == request && context.IsCurrent(ticket))
        {
            (status, message) = LeadErrors.Read(exception);
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            IsBusy = false;
        }

        EditProblem = LeadErrors.ForChange(status, message);
        return null;
    }

    /// <summary>Discards the draft without asking; returns the detail page to go back to.</summary>
    public string CancelEdit(Guid id)
    {
        Draft = null;
        EditProblem = null;
        return LeadNavigation.Detail(id);
    }

    public void Dispose()
    {
        context.Released -= Drop;
        request++;
    }

    // A sign-out or a switch: nothing read or drafted for the old context survives into the new.
    private void Drop()
    {
        request++;
        Load = LeadDetailLoad.None;
        Lead = null;
        Problem = null;
        Draft = null;
        EditProblem = null;
    }

    private static string Time(DateTimeOffset value) =>
        value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
