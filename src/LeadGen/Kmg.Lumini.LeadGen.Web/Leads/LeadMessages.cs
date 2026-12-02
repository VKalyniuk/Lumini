using Kmg.Lumini.LeadGenSearch.Sdk.Leads;

namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>The words the Lead pages use, kept here so they are tested rather than scattered.</summary>
/// <remarks>
/// A lead is a reference to a business, not a copy of it: nothing here names a business, its
/// contacts or any enrichment, because a lead carries none of them (LG-DEC-13, LG-DEC-14).
/// </remarks>
public static class LeadMessages
{
    // The list page (spec LG-009, R3).

    public const string ListHeading = "Leads";

    public const string ListLoading = "Loading leads...";

    public const string ListLoadFailed = "Leads could not be loaded. Try again.";

    public const string ListEmpty = "No leads have been saved in this organization yet.";

    public const string ListNoMatch = "No leads match these filters. Change them, or clear the filters.";

    public const string NewLabel = "New lead";

    public const string StatusFilterLabel = "Status";

    public const string AllStatuses = "Every status";

    // The list's filters (spec LG-031, R4).

    public const string ReferenceFilterLabel = "Reference ID";

    public const string ReferenceFilterHint = "The exact saved reference; letter case matters.";

    public const string ReferenceFilterTooLong = "A reference ID is at most 256 characters.";

    public const string ApplyFilters = "Apply filters";

    public const string ClearFilters = "Clear filters";

    // The list's order, applied with the filters (spec LG-032, R3).

    public const string SortLabel = "Sort by";

    /// <summary>An order in words, as the Sort by select offers it.</summary>
    public static string SortOrder(LeadSortOrder order) => order switch
    {
        LeadSortOrder.CreatedNewest => "Newest saved",
        LeadSortOrder.CreatedOldest => "Oldest saved",
        LeadSortOrder.UpdatedNewest => "Recently updated",
        _ => "Unknown"
    };

    /// <summary>What a lead is called, since it carries no name of the business.</summary>
    public const string SavedBusiness = "Saved business";

    public const string SourceLabel = "Source";

    public const string ReferenceLabel = "Reference";

    public const string StatusLabel = "Status";

    public const string CreatedLabel = "Saved at";

    public const string UpdatedLabel = "Updated at";

    /// <summary>Where the list stands: the organization the caller stands in, shown, not chosen.</summary>
    public static string SavedIn(string? organizationName) =>
        $"The leads saved in {organizationName ?? "the organization you stand in"}.";

    /// <summary>A status in words, so it never rests on color alone.</summary>
    public static string Status(LeadStatus status) => status switch
    {
        LeadStatus.New => "New",
        LeadStatus.Reviewing => "Reviewing",
        LeadStatus.Qualified => "Qualified",
        LeadStatus.NotInterested => "Not interested",
        _ => "Unknown"
    };

    /// <summary>Which rows of how many the list shows, e.g. "Showing 51-100 of 120".</summary>
    public static string ListRange(int skip, int shown, int totalCount) =>
        shown == 0 ? $"Showing 0 of {totalCount}" : $"Showing {skip + 1}-{skip + shown} of {totalCount}";

    // The create page and its source picker (spec LG-009, R4-R6).

    public const string NewHeading = "New lead";

    /// <summary>Where the lead will be saved: the organization the caller stands in, shown, not chosen.</summary>
    public static string SavesIn(string? organizationName) =>
        $"The lead is saved in {organizationName ?? "the organization you stand in"}.";

    public const string SourceHeading = "Saved from";

    public const string ChooseSearchHeading = "Choose a search";

    public const string ChooseSearchLabel = "Choose";

    public const string ChooseAnotherSearchLabel = "Choose another search";

    public const string ChooseResultHeading = "Choose a result";

    public const string SourceLoading = "Loading the search...";

    /// <summary>A result as the picker names it: its rank, since a lead carries no business name.</summary>
    public static string ResultLabel(int rank) => $"Result {rank}";

    /// <summary>The source of the lead about to be saved, as the confirmation states it.</summary>
    public static string SelectedResult(int rank, string sourcePlaceId) =>
        $"Result {rank} of this search, reference {sourcePlaceId}.";

    public const string NoResultSelected = "Choose the result to save.";

    public const string RankNotInSource = "That result is not in this search. Choose one of its results.";

    public const string SourceSearchHasNoResults = "This search stored no results, so there is nothing to save from it.";

    /// <summary>Without Search Read no source can be proved; the leads already saved stay usable.</summary>
    public const string SourceNeedsSearchAccess =
        "A lead is saved from a search result, and you do not have access to searches here. Your saved leads remain available.";

    public const string NoSearchesYet = "No searches have been run in this organization yet, so there is no result to save.";

    /// <summary>A source in another organization: switching is offered, and switching saves nothing.</summary>
    public const string SourceElsewhere =
        "This search belongs to another organization than the one you stand in. Switch to it to save this result there. Switching saves nothing.";

    public const string SwitchToSourceLabel = "Switch to that organization";

    public const string SaveLabel = "Save lead";

    public const string SavingLabel = "Saving...";

    public const string CancelLabel = "Cancel";

    public const string Added = "Saved as a lead.";

    /// <summary>A duplicate is not an error: the lead already there is opened, its triage untouched.</summary>
    public const string AlreadySaved =
        "This business was already saved as a lead here. Its status and note are unchanged.";

    // The detail page, its edit mode and removal (spec LG-009, R7-R9).

    public const string LeadLoading = "Loading the lead...";

    public const string ProviderLabel = "Provider";

    public const string MapsLabel = "Maps";

    public const string MapsLinkLabel = "Open in Maps";

    public const string NoteLabel = "Note";

    public const string NoNote = "No note.";

    public const string SourceSearchLabel = "View the search it was saved from";

    /// <summary>What a lead holds, so nobody expects what it does not.</summary>
    public const string ReferenceOnlyNote =
        "A lead keeps a reference to the business, its status and your note. The business's details are not stored here.";

    public const string EditHeading = "Edit lead";

    public const string EditLabel = "Edit";

    public const string SaveChangesLabel = "Save";

    public const string Saved = "Lead saved.";

    public const string StatusInvalid = "Choose one of the statuses.";

    public static string NoteTooLong(int maxLength) => $"Use at most {maxLength} characters.";

    public static string NoteGuidance(int maxLength) =>
        $"Optional, at most {maxLength} characters. Leave it blank to clear the note.";

    /// <summary>The visible counter: the trimmed note's length against the limit (spec LG-034).</summary>
    public static string NoteCount(int count, int maxLength) =>
        $"{count} / {maxLength} characters";

    /// <summary>Announced once when the note goes over the limit.</summary>
    public static string NoteOverLimit(int maxLength) =>
        $"The note is longer than {maxLength} characters and cannot be saved.";

    /// <summary>Announced once when the note comes back within the limit.</summary>
    public static string NoteWithinLimit(int maxLength) =>
        $"The note is within {maxLength} characters again.";

    public const string DeleteLabel = "Delete";

    public const string DeleteTitle = "Delete this lead?";

    public const string DeleteExplanation =
        "The lead and its note are removed for good. The search it was saved from stays in the search history.";

    public const string ConfirmDeleteLabel = "Delete lead";

    public const string DeletingLabel = "Deleting...";

    /// <summary>
    /// Shown while a sent delete has no answer yet, also after its confirmation was closed: closing
    /// it only hides it, so nothing here says the delete was cancelled (spec LG-035, R3).
    /// </summary>
    public const string DeletionRequested = "Deletion requested. Waiting for the answer before anything else can be done with this lead.";

    /// <summary>Closes a confirmation whose delete was already sent; it cancels nothing, so it is not "Cancel".</summary>
    public const string CloseLabel = "Close";

    /// <summary>An explicit read of the lead again after a delete whose answer never arrived (spec LG-035, R5).</summary>
    public const string ReloadLabel = "Reload";

    // Saving from a search's detail page: one result, or a confirmed selection (spec LG-009, R4, R10-R12, R16).

    /// <summary>The link that opens the New lead page with one result preselected.</summary>
    public static string SaveOneLabel(int rank) => $"Save result {rank} as a lead";

    /// <summary>A result's checkbox, named by its rank and reference, since a lead carries no business name.</summary>
    public static string SelectLabel(int rank, string sourcePlaceId) => $"Select result {rank}, reference {sourcePlaceId}";

    public const string SaveSelectedLabel = "Save selected as leads";

    public const string ClearSelectionLabel = "Clear selection";

    /// <summary>
    /// How many results are selected, in words, and how many of them the current filters hide
    /// (spec LG-012, R7).
    /// </summary>
    public static string SelectedCount(int count, int hidden = 0) => (count switch
    {
        0 => "No results selected.",
        1 => "1 result selected.",
        _ => $"{count} results selected."
    }) + HiddenSelected(hidden);

    public const string SelectVisibleLabel = "Select all visible results";

    public const string ClearVisibleSelectionLabel = "Clear visible selection";

    private static string HiddenSelected(int hidden) => hidden switch
    {
        <= 0 => "",
        1 => " 1 of them is hidden by the current filters.",
        _ => $" {hidden} of them are hidden by the current filters."
    };

    public const string SelectionEmpty = "Select at least one result to save.";

    public const string SelectionBusy = "The selected results are being saved. Wait until it finishes.";

    public const string SelectionNotPermitted = "You do not have permission to save leads from this search.";

    public const string SelectionElsewhere =
        "This search belongs to another organization than the one you stand in, so its results cannot be saved here.";

    public const string ConfirmBatchTitle = "Save selected results as leads?";

    /// <summary>
    /// The confirmation: how many, where they are saved, and how many of them the current filters
    /// hide - every selected result is counted, shown or not (spec LG-012, R7).
    /// </summary>
    public static string ConfirmBatch(int count, string? organizationName, int hidden = 0) =>
        $"{(count == 1 ? "1 result is" : $"{count} results are")} saved as leads in {organizationName ?? "the organization you stand in"}, one at a time. "
        + (hidden switch
        {
            <= 0 => "",
            1 => "This includes 1 selected result hidden by the current filters. ",
            _ => $"This includes {hidden} selected results hidden by the current filters. "
        })
        + "Each is saved on its own: if one is not saved, the others stay saved.";

    public const string ConfirmBatchLabel = "Save leads";

    public const string BatchHeading = "Saving results as leads";

    /// <summary>The progress of a running batch.</summary>
    public static string BatchProgress(int done, int total) => $"Saving result {Math.Min(done + 1, total)} of {total}...";

    /// <summary>A finished batch's counts, in words for each outcome.</summary>
    public static string BatchSummary(int added, int alreadySaved, int failed, int unknown, int notAttempted) =>
        $"{added} saved as new leads, {alreadySaved} already saved, {failed} not saved, "
        + $"{unknown} without an answer, {notAttempted} not attempted.";

    public static string BatchAdded(int rank) => $"Result {rank}: saved as a new lead.";

    public static string BatchAlreadySaved(int rank) =>
        $"Result {rank}: already saved as a lead here. Its status and note are unchanged.";

    public static string BatchFailed(int rank, string reason) => $"Result {rank}: not saved. {reason}";

    /// <summary>A lost answer is not proof that nothing was saved, and nothing is sent again by itself.</summary>
    public static string BatchUnknown(int rank) =>
        $"Result {rank}: the answer did not arrive, so it may or may not have been saved. Check the leads before you save it again.";

    public static string BatchNotAttempted(int rank) => $"Result {rank}: not attempted.";

    public const string BatchStoppedContext = "Saving stopped because the session or the organization you stand in changed.";

    public const string BatchStoppedLeft = "Saving stopped because the page was left.";

    public const string BatchStoppedSession = "Saving stopped because your session has ended. Sign in again to continue.";

    public const string BatchStoppedPermission = "Saving stopped because you may no longer save leads here.";

    public const string BatchStoppedUnknown =
        "Saving stopped because an answer did not arrive. Nothing is sent again by itself; check the leads before you save the rest.";

    public const string ViewLeadLabel = "View lead";

    public const string ViewLeadsLabel = "View leads";

    // Refusals and failures (spec LG-009, R14).

    public const string SessionEnded = "Your session has ended. Sign in again to continue.";

    public const string ListForbidden = "You no longer have access to the leads here.";

    /// <summary>An id that is unknown or out of reach: neither is said to exist.</summary>
    public const string LeadUnavailable = "This lead is not available. It may not exist, or you may not have access to it.";

    public const string LeadLoadFailed = "The lead could not be loaded. Try again.";

    public const string ChangeForbidden = "You do not have permission to change this lead.";

    public const string ChangeInvalid = "The change was not accepted. Check the values and try again.";

    /// <summary>A 409 the service gave no words for: the usual answer to a race lost at commit.</summary>
    public const string ChangeConflict = "The lead changed at the same time. Reload it and try again.";

    /// <summary>A definitive refusal the service gave no words or known status for.</summary>
    public const string ChangeRefused = "The change was not saved.";

    /// <summary>
    /// No answer arrived: the change may have been made, and a lost answer does not show that it
    /// was not. Nothing is sent again by itself.
    /// </summary>
    public const string ChangeOutcomeUnknown =
        "The answer did not arrive. The change may or may not have been saved. Reload the lead to see where it stands before you try again.";
}
