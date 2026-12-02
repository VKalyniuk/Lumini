namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>A line announced to assistive technology, in words, never by color alone.</summary>
/// <param name="Text">The words shown and announced.</param>
/// <param name="IsAlert">
/// Whether it is a problem, announced at once (<c>role="alert"</c>); otherwise a status the
/// reader hears when idle (<c>role="status"</c>).
/// </param>
public sealed record SearchAnnouncement(string Text, bool IsAlert)
{
    public string Role => IsAlert ? "alert" : "status";

    public string Live => IsAlert ? "assertive" : "polite";
}

/// <summary>How the New and detail page presents itself in one state.</summary>
/// <param name="Heading">The page's heading and title.</param>
/// <param name="FocusKey">
/// Which view the page is in; when it changes the page moves focus to the heading, so a
/// keyboard or screen reader user lands at the top of what changed.
/// </param>
/// <param name="Announcement">The busy, outcome or problem line, or <c>null</c> when there is none.</param>
/// <param name="IsBusy">Whether a run or a load is in flight.</param>
public sealed record SearchPresentationView(string Heading, string FocusKey, SearchAnnouncement? Announcement, bool IsBusy);

/// <summary>
/// The New and detail page's heading, focus and announcements, decided here so they are tested
/// (spec LG-007, R17).
/// </summary>
/// <remarks>
/// The router focuses the heading only when the page type changes, and New and detail are one
/// page: the move from a run to its detail would leave focus on the Run button. The focus key
/// tells the page when it moved, so it focuses the heading itself.
/// </remarks>
public static class SearchPresentation
{
    public const string NewHeading = "New search";

    public const string DetailHeading = "Search";

    /// <summary>The presentation of <paramref name="run"/> on the New page (<paramref name="searchId"/> <c>null</c>) or a detail page.</summary>
    public static SearchPresentationView For(Guid? searchId, SearchRunState run)
    {
        ArgumentNullException.ThrowIfNull(run);

        return searchId is { } id
            ? new SearchPresentationView(DetailHeading, $"detail:{id}", DetailAnnouncement(run), run.MetadataState == SearchMetadataState.Loading)
            : new SearchPresentationView(NewHeading, "new", NewAnnouncement(run), run.IsBusy);
    }

    private static SearchAnnouncement? NewAnnouncement(SearchRunState run)
    {
        if (run.IsBusy)
        {
            return new SearchAnnouncement(SearchMessages.RunningLabel, IsAlert: false);
        }

        return run.Phase is SearchRunPhase.Refused or SearchRunPhase.OutcomeUnknown && run.Problem is { } problem
            ? new SearchAnnouncement(problem.Message, IsAlert: true)
            : null;
    }

    private static SearchAnnouncement? DetailAnnouncement(SearchRunState run) => run.MetadataState switch
    {
        SearchMetadataState.Loading => new SearchAnnouncement(SearchMessages.SearchLoading, IsAlert: false),
        SearchMetadataState.Failed when run.MetadataProblem is { } problem => new SearchAnnouncement(problem.Message, IsAlert: true),
        _ when run.Live is { } live => new SearchAnnouncement(SearchMessages.RunOutcome(live.Run.Status, live.ReceivedCount), IsAlert: false),
        _ => null
    };
}
