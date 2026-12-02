using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Searches;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>What a search's detail page offers for saving its stored results as leads.</summary>
/// <param name="ShowsSingleSave">Whether each result links to the New lead page with it preselected.</param>
/// <param name="ShowsSelection">Whether results can be selected and saved together.</param>
public sealed record LeadSaveEntry(bool ShowsSingleSave, bool ShowsSelection)
{
    /// <summary>Nothing offered.</summary>
    public static readonly LeadSaveEntry None = new(false, false);
}

/// <summary>One stored result as the selection draws it.</summary>
/// <param name="Rank">Its rank in the stored search.</param>
/// <param name="InputId">The checkbox's element id, unique on the page.</param>
/// <param name="SelectLabel">The checkbox's label, naming the rank and the reference.</param>
/// <param name="SaveOneLabel">The single save link's accessible name.</param>
/// <param name="SaveOnePath">The New lead page with this result preselected; ids only.</param>
public sealed record LeadSelectionOption(int Rank, string InputId, string SelectLabel, string SaveOneLabel, string SaveOnePath);

/// <summary>One reference of a batch as the summary lists it.</summary>
/// <param name="Text">What became of it, in words.</param>
/// <param name="LeadPath">The lead it was saved as, for an added or already saved one.</param>
public sealed record LeadBatchLine(int Rank, string Text, string? LeadPath);

/// <summary>How a running or finished batch presents itself.</summary>
/// <param name="FocusKey">
/// Which state the batch is in; when it changes to the finished one the page moves focus to the
/// summary's heading, so a keyboard or screen reader user lands on the outcome. Every batch
/// passes through the running state, so each one's summary takes focus once.
/// </param>
/// <param name="Announcement">The progress, or the summary of what became of the batch.</param>
/// <param name="Stopped">Why the batch stopped early, or <c>null</c> when every reference was sent.</param>
/// <param name="Lines">Every reference in rank order; empty while the batch runs.</param>
public sealed record LeadBatchView(string FocusKey, SearchAnnouncement Announcement, string? Stopped, IReadOnlyList<LeadBatchLine> Lines);

/// <summary>
/// How a search's detail page presents saving its results as leads - the controls offered, the
/// selection's labels and the batch's progress and outcome - decided here so they are tested
/// (spec LG-009, R4, R6, R10-R12, R16).
/// </summary>
/// <remarks>
/// Every state is said in words, announced as a status or, for a problem, as an alert; nothing
/// rests on color. A reference is named by its rank and its Maps reference, never by anything
/// of the business. Hiding a control is a convenience: the service still decides every save.
/// </remarks>
public static class LeadPresentation
{
    /// <summary>The focus key of a running batch.</summary>
    public const string RunningFocusKey = "batch:running";

    /// <summary>The focus key of a finished batch, whose summary takes focus.</summary>
    public const string FinishedFocusKey = "batch:finished";

    /// <summary>
    /// What a caller holding <paramref name="grants"/> and standing in
    /// <paramref name="activeOrganizationId"/> is offered on a search of
    /// <paramref name="searchOrganizationId"/>: saving needs Search Read and Lead Write, and a
    /// search of the organization the caller stands in. A search elsewhere offers no save
    /// controls; the page names its owner and switches nothing.
    /// </summary>
    public static LeadSaveEntry EntryFor(ProductGrants grants, Guid searchOrganizationId, Guid? activeOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(grants);

        if (!grants.SearchRead || !grants.LeadWrite || searchOrganizationId != activeOrganizationId)
        {
            return LeadSaveEntry.None;
        }

        return new LeadSaveEntry(ShowsSingleSave: true, ShowsSelection: true);
    }

    /// <summary>The New lead page with the result at <paramref name="rank"/> of <paramref name="searchId"/> preselected.</summary>
    public static string SaveOnePath(Guid searchId, int rank) => $"{LeadNavigation.New}?searchId={searchId}&rank={rank}";

    /// <summary>The selection's option for one stored result.</summary>
    public static LeadSelectionOption Option(Guid searchId, int rank, string sourcePlaceId) => new(
        rank,
        $"lead-select-{rank}",
        LeadMessages.SelectLabel(rank, sourcePlaceId),
        LeadMessages.SaveOneLabel(rank),
        SaveOnePath(searchId, rank));

    /// <summary>How many results are selected, and how many of them are hidden, as a status.</summary>
    public static SearchAnnouncement SelectionStatus(int count, int hidden = 0) => new(LeadMessages.SelectedCount(count, hidden), IsAlert: false);

    /// <summary>Why "Save selected" did not open the confirmation, or <c>null</c> when it may.</summary>
    public static SearchAnnouncement? Refusal(LeadSelectionRefusal refusal) => refusal switch
    {
        LeadSelectionRefusal.None => null,
        LeadSelectionRefusal.Busy => new(LeadMessages.SelectionBusy, IsAlert: false),
        LeadSelectionRefusal.Empty => new(LeadMessages.SelectionEmpty, IsAlert: true),
        LeadSelectionRefusal.NoPermission => new(LeadMessages.SelectionNotPermitted, IsAlert: true),
        _ => new(LeadMessages.SelectionElsewhere, IsAlert: true)
    };

    /// <summary>A running batch: its progress, as far as <paramref name="items"/> got.</summary>
    public static LeadBatchView Running(IReadOnlyList<LeadBatchItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var done = items.Count(item => item.Outcome != LeadBatchItemOutcome.NotAttempted);

        return new LeadBatchView(
            RunningFocusKey,
            new SearchAnnouncement(LeadMessages.BatchProgress(done, items.Count), IsAlert: false),
            null,
            []);
    }

    /// <summary>
    /// A finished batch: its counts, why it stopped, and each reference in rank order. Anything
    /// not saved, unanswered or not attempted makes the summary an alert.
    /// </summary>
    /// <param name="showsLeads">Whether the caller may open a lead (Lead Read), so the lines link to them.</param>
    public static LeadBatchView Finished(LeadBatchResult result, bool showsLeads)
    {
        ArgumentNullException.ThrowIfNull(result);

        var summary = result.Summary;
        var text = LeadMessages.BatchSummary(summary.Added, summary.AlreadySaved, summary.Failed, summary.Unknown, summary.NotAttempted);
        var isAlert = summary.Failed > 0 || summary.Unknown > 0 || summary.NotAttempted > 0;

        return new LeadBatchView(
            FinishedFocusKey,
            new SearchAnnouncement(text, isAlert),
            Stopped(result.Stop),
            [.. result.Items.Select(item => Line(item, showsLeads))]);
    }

    private static LeadBatchLine Line(LeadBatchItem item, bool showsLeads)
    {
        var text = item.Outcome switch
        {
            LeadBatchItemOutcome.Added => LeadMessages.BatchAdded(item.Rank),
            LeadBatchItemOutcome.AlreadySaved => LeadMessages.BatchAlreadySaved(item.Rank),
            LeadBatchItemOutcome.Failed => LeadMessages.BatchFailed(item.Rank, item.Problem?.Message ?? LeadMessages.ChangeRefused),
            LeadBatchItemOutcome.Unknown => LeadMessages.BatchUnknown(item.Rank),
            _ => LeadMessages.BatchNotAttempted(item.Rank)
        };

        var path = showsLeads && item.LeadId is { } id ? LeadNavigation.Detail(id) : null;

        return new LeadBatchLine(item.Rank, text, path);
    }

    private static string? Stopped(LeadBatchStop stop) => stop switch
    {
        LeadBatchStop.None => null,
        LeadBatchStop.ContextChanged => LeadMessages.BatchStoppedContext,
        LeadBatchStop.Cancelled => LeadMessages.BatchStoppedLeft,
        LeadBatchStop.SessionEnded => LeadMessages.BatchStoppedSession,
        LeadBatchStop.PermissionLost => LeadMessages.BatchStoppedPermission,
        _ => LeadMessages.BatchStoppedUnknown
    };
}
