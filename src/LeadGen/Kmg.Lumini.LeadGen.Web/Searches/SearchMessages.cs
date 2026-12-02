using System.Globalization;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>A labelled value as a Search page shows it.</summary>
public sealed record SearchField(string Label, string Text);

/// <summary>The words the Search pages use, kept here so they are tested rather than scattered.</summary>
public static class SearchMessages
{
    public const string HistoryLoading = "Loading search history...";

    public const string HistoryLoadFailed = "Search history could not be loaded. Try again.";

    public const string HistoryEmpty = "No searches have been run in this organization yet.";

    // The history's filters (spec LG-018, R5).

    public const string HistoryNoMatches = "No searches match these filters.";

    public const string HistoryStatusFilterLabel = "Status";

    public const string HistoryAllStatuses = "All statuses";

    public const string HistoryTextFilterLabel = "Query or location";

    public const string HistoryApplyFilters = "Apply filters";

    public const string HistoryClearFilters = "Clear filters";

    /// <summary>
    /// The location is the text the person typed. The provider interprets it; LeadGen never
    /// resolves it to a geographic area, so it is never labelled as one (LG-DEC-20).
    /// </summary>
    public const string EnteredLocationLabel = "Entered location";

    public const string EnteredLocationNote =
        "The location as it was typed. The search provider interpreted this text; LeadGen did not check or resolve it to an area.";

    public const string QueryLabel = "Query";

    public const string CreatedLabel = "Run at";

    public const string StatusLabel = "Status";

    public const string ResultCountLabel = "Results";

    /// <summary>The entered location of a search, verbatim, under its label.</summary>
    public static SearchField EnteredLocation(SearchSummaryDto search)
    {
        ArgumentNullException.ThrowIfNull(search);

        return new SearchField(EnteredLocationLabel, search.Location);
    }

    /// <summary>A status in words, so it never rests on color alone.</summary>
    public static string Status(SearchStatus status) => status switch
    {
        SearchStatus.Completed => "Completed",
        SearchStatus.Partial => "Partial",
        SearchStatus.Failed => "Failed",
        _ => "Unknown"
    };

    /// <summary>The number of results the run actually received.</summary>
    public static string ResultCount(int count) => count == 1 ? "1 result" : $"{count} results";

    /// <summary>Which rows of how many the history page shows, e.g. "Showing 51-100 of 120".</summary>
    public static string HistoryRange(int skip, int shown, int totalCount) =>
        shown == 0 ? $"Showing 0 of {totalCount}" : $"Showing {skip + 1}-{skip + shown} of {totalCount}";

    // The run form (spec LG-007, R4, R18).

    public const string LocationLabel = "Location";

    /// <summary>
    /// Shown with the location field before a run: the text goes to the provider as typed,
    /// and nothing here checks or resolves it (LG-DEC-20).
    /// </summary>
    public const string LocationGuidance =
        "Include the country or region, such as Paris, France. The search provider interprets this text; LeadGen does not check or resolve it to an area.";

    public const string RunLabel = "Run search";

    public const string RunningLabel = "Running search...";

    public const string CancelLabel = "Cancel";

    public const string QueryRequired = "Enter what to search for.";

    public const string LocationRequired = "Enter a location.";

    public static string TooLong(int maxLength) => $"Use at most {maxLength} characters.";

    /// <summary>Where a run is stored: the organization the caller stands in, shown, not chosen.</summary>
    public static string RunsIn(string? organizationName) =>
        $"The search runs in {organizationName ?? "the organization you stand in"}.";

    // A run's outcome (spec LG-007, R7, R14).

    /// <summary>How a run ended, with the number of businesses it actually received.</summary>
    public static string RunOutcome(SearchStatus status, int receivedCount) => status switch
    {
        SearchStatus.Completed when receivedCount == 0 => "The search completed and found no businesses.",
        SearchStatus.Completed => $"The search completed and received {ResultCount(receivedCount)}.",
        SearchStatus.Partial => $"The search stopped early and received {ResultCount(receivedCount)}; they are kept.",
        SearchStatus.Failed => "The search stopped before it received any result.",
        _ => $"The search ended and received {ResultCount(receivedCount)}."
    };

    /// <summary>Why a run stopped early, or <c>null</c> for one that did not.</summary>
    public static string? IncompleteReasonText(IncompleteReason reason) => reason switch
    {
        IncompleteReason.None => null,
        IncompleteReason.Timeout => "The search reached its time limit.",
        IncompleteReason.SourceUnavailable => "The business source failed or could not be reached.",
        IncompleteReason.MonthlyQuotaReached => "This month's allowance of source requests is used up.",
        _ => "The search stopped early."
    };

    /// <summary>What a count of results does not say.</summary>
    public const string CountScope =
        "The number shown is what this run actually received within its limits. It is not a complete count of the businesses in the area, and an allowance is not a promise of any number of results.";

    // Refusals and failures (spec LG-007, R13, R15, R16).

    public const string SessionEnded = "Your session has ended. Sign in again to continue.";

    public const string RunForbidden = "You do not have permission to run a search here.";

    public const string RunInvalid = "The search was not accepted. Check the query and the location.";

    /// <summary>A 409 the service gave no words for; no retry advice and no talk of a conflicting change.</summary>
    public const string RunRefused = "The search was refused, and no search was run.";

    public const string RunOutcomeUnknown =
        "The answer to this search did not arrive. The search may still have run, been stored in the history and used part of the allowance; an interrupted request does not show that it did not. Check the search history before you start a new search.";

    /// <summary>Shown while a run is held: what leaving the page or switching costs.</summary>
    public const string DepartureWarning =
        "Live details are kept only while this page stays open. Leaving it or switching organization discards them, and a search that is still running may still complete, be stored and count against the allowance.";

    public const string ViewHistoryLabel = "View history";

    public const string NewSearchLabel = "New search";

    /// <summary>An id that is unknown or out of reach: neither is said to exist.</summary>
    public const string SearchUnavailable = "This search is not available. It may not exist, or you may not have access to it.";

    public const string LoadFailed = "The search could not be loaded. Try again.";

    // The detail page (spec LG-007, R8-R10).

    public const string SearchLoading = "Loading search...";

    public const string ResultsHeading = "Results";

    /// <summary>Why only ranks and Maps links are listed, while a live response may be held.</summary>
    public const string ProviderFieldsSuppressed =
        "Business names, addresses, contacts and ratings are not shown yet. Each result is listed by its rank with its Maps link.";

    /// <summary>The boundary between a run's live details and what is stored.</summary>
    public const string StoredOnlyNote =
        "A run's business details are never stored. This page shows the stored search: its details and its ranked results with their Maps links. Opening it again does not run the search again.";

    public const string ReferencesUnavailable =
        "The stored results could not be loaded, so they are not listed. The run's own status and count are shown above.";

    public const string NoReferences = "This search stored no results.";

    /// <summary>Appended to an external link's name: it leaves this page.</summary>
    public const string OpensInNewTab = " (opens in a new tab)";

    public static string MapsLinkLabel(int rank) => $"Result {rank} in Maps";

    // Source availability, provider credit and public notices (spec LG-011, R2, R5, R7).

    public const string CapabilitiesLoading = "Checking whether searches can run...";

    /// <summary>The check itself failed: nothing source-backed is offered until a retry answers.</summary>
    public const string CapabilitiesLoadFailed =
        "Whether searches can run here could not be checked, so running a search is unavailable. Try again.";

    /// <summary>Not allowed here now; stored searches and Leads are not affected.</summary>
    public const string RunUnavailable =
        "Running a search is not available here at the moment. Stored searches and Leads remain available.";

    /// <summary>Why a result is listed by its reference only, while live details cannot be shown.</summary>
    public const string ReferenceOnlyFallback =
        "Live business details cannot be shown for this result. It is listed by its rank with its Maps link.";

    public const string TermsOfUseLabel = "Terms of Use";

    public const string PrivacyPolicyLabel = "Privacy Policy";

    /// <summary>The name of the shell's links to the public notices.</summary>
    public const string NoticesLabel = "Legal notices";

    /// <summary>The heading over the live response's businesses, shown with their provider credit.</summary>
    public const string LiveResultsHeading = "Businesses from this run";

    /// <summary>The boundary between the live details and what is stored.</summary>
    public const string LiveResultsNote =
        "These details come from the run just completed and are shown only while this page stays open. They are never stored.";

    public const string WebsiteLabel = "Website";

    /// <summary>The name of a business's third-party credits.</summary>
    public const string OtherSourcesLabel = "Other sources";

    // Live-result filters and ordering (spec LG-012, R1-R6, R8).

    public const string FiltersLabel = "Filter and sort these businesses";

    public const string NameFilterLabel = "Name contains";

    public const string AddressFilterLabel = "Address contains";

    public const string WebsiteFilterLabel = "Website";

    public const string PhoneFilterLabel = "Phone";

    public const string MinimumRatingLabel = "Minimum rating (1.0 to 5.0)";

    public const string SortLabel = "Order";

    public const string ResetFiltersLabel = "Reset filters";

    public const string MinimumRatingInvalid =
        "Enter a rating from 1.0 to 5.0, or leave it blank. The last valid filter still applies.";

    public const string MinimumRatingUnavailable = "No business in this response has a rating.";

    /// <summary>What Available and Not supplied mean: what the response holds, not the real world.</summary>
    public const string ContactPresenceNote =
        "Available means this response supplied a value; it was not checked. Not supplied means this response did not include one, not that the business has none.";

    /// <summary>Live details are shown, but this deployment does not allow transforming them.</summary>
    public const string TransformsUnavailable =
        "Filtering and sorting are not available for these results here. They are shown in their original rank order.";

    public const string NoMatches = "No businesses with details match these filters.";

    /// <summary>An alternate ordering is the person's own view, never the provider's ranking.</summary>
    public const string AlternateOrderNote =
        "This is your chosen order. The rank numbers are the original ones from the run.";

    public const string FallbackHeading = "Listed by reference only";

    public const string FallbackNote =
        "Details cannot be shown for these results, so filters and ordering do not apply to them. They keep their original rank order.";

    /// <summary>A contact filter's choice in words.</summary>
    public static string ContactFilterOption(ContactFilter filter) => filter switch
    {
        ContactFilter.Available => "Available",
        ContactFilter.NotSupplied => "Not supplied",
        _ => "Any"
    };

    /// <summary>How many businesses the filters leave visible, of how many received.</summary>
    public static string VisibleCount(int visible, int displayable, int received, int fallback) => fallback == 0
        ? $"Showing {visible} of {received} businesses received."
        : $"Showing {visible} of {displayable} businesses with details. {received} received; {fallback} listed by reference only.";

    /// <summary>A business's rating with its review count, or <c>null</c> when the provider returned none.</summary>
    public static string? Rating(double? rating, int? reviewCount) => rating switch
    {
        null => null,
        { } value when reviewCount is { } count => string.Create(
            CultureInfo.InvariantCulture,
            $"Rated {value:0.0} ({(count == 1 ? "1 review" : $"{count} reviews")})"),
        { } value => string.Create(CultureInfo.InvariantCulture, $"Rated {value:0.0}")
    };

    /// <summary>A business that is not operating, or <c>null</c> for one that is or whose state is unknown.</summary>
    public static string? BusinessStatus(string? status) => status switch
    {
        "CLOSED_TEMPORARILY" => "Temporarily closed",
        "CLOSED_PERMANENTLY" => "Permanently closed",
        _ => null
    };

    // A rerun from a stored search (spec LG-010, R1-R4, R8).

    public const string RerunLabel = "Rerun";

    public const string RerunLoading = "Loading the search to reuse...";

    public const string RerunSourceLinkLabel = "View the copied search";

    /// <summary>A <c>fromSearch</c> value that is not a search id: nothing is looked up.</summary>
    public const string RerunSourceInvalid = "This link does not name a search to reuse. Start a new search instead.";

    /// <summary>The source whose query and location fill the form; it is a search of its own, not the new one.</summary>
    public static string RerunSource(Guid sourceId) =>
        $"The query and location are copied from search {sourceId}. Running it starts a new search; that search stays as it is.";

    /// <summary>A source owned elsewhere: the new run is still stored where the caller stands.</summary>
    public static string RerunSourceElsewhere(Guid organizationId) =>
        $"The copied search belongs to organization {organizationId}. Running this search does not switch your organization.";

    /// <summary>A search reached in an organization other than the one the caller stands in.</summary>
    public static string OwnedElsewhere(Guid organizationId) =>
        $"This search belongs to organization {organizationId}, not the one you stand in. Viewing it does not switch your organization.";

    // A live business's inline details (spec LG-013, R1-R8).

    public const string ViewBusinessLabel = "View business";

    public const string HideBusinessLabel = "Hide business";

    public const string CloseBusinessLabel = "Close";

    /// <summary>The name of the details list, for assistive technology.</summary>
    public const string BusinessDetailsLabel = "Business details";

    public const string BusinessNameLabel = "Name";

    public const string CategoryLabel = "Category";

    public const string AddressLabel = "Address";

    public const string PhoneLabel = "Phone";

    public const string MapsLabel = "Google Maps";

    public const string RatingLabel = "Rating";

    public const string ReviewCountLabel = "Reviews";

    public const string BusinessStatusLabel = "Business status";

    /// <summary>A field the provider left out or blank: absent from the response, not a fact about the business.</summary>
    public const string NotSupplied = "Not supplied by source";

    /// <summary>A supplied address that is not a safe web address: shown as text, never opened.</summary>
    public const string LinkUnavailable = "This value is not a web address that can be opened safely, so it is shown as text only.";

    public const string ProviderLabel = "Source";

    public const string RunCompletedLabel = "Run completed";

    /// <summary>The run completion time, when the stored search's metadata could not be read.</summary>
    public const string RunCompletedUnavailable = "Not available";

    /// <summary>What the run completion time is, and what it is not.</summary>
    public const string RunCompletedNote =
        "This is when the search run finished. It is not when each detail was checked, and the details may have changed since.";

    public const string SocialDiscoveryLabel = "Social links";

    /// <summary>No discovery result is held for the business.</summary>
    public const string NotChecked = "Not checked";

    public const string NotCheckedNote =
        "Not checked means no social link discovery has run for this business. It is not a failed check, and a field the source did not supply is not one either.";

    /// <summary>Saving opens the New lead page, which ends this live view.</summary>
    public const string LeadPageDepartureNote =
        "Saving opens the New lead page with this result's rank only. Leaving this page discards the live details shown here.";

    /// <summary>A stored search's results as history shows them: references, never company content.</summary>
    public const string ReferenceHistoryNote =
        "The stored search keeps a reference for each result: its rank and Maps link. Business details from the run are not stored and are not fetched again.";

    /// <summary>A business status in words: the provider's value as received, never inferred.</summary>
    public static string BusinessStatusText(string status) => status switch
    {
        "OPERATIONAL" => "Operational",
        _ => BusinessStatus(status) ?? status.Trim()
    };
}
