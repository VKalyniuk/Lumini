using System.Globalization;
using System.Net;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery.Commands;

namespace Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;

/// <summary>Whether a business offers discovery, or why not.</summary>
public enum SocialDiscoveryEntry
{
    Available = 0,

    /// <summary>No live result of a search owned by the active organization: history, a reference, another organization.</summary>
    ContextUnavailable = 1,

    /// <summary>The caller lacks Search Read or Search Write.</summary>
    NotPermitted = 2,

    /// <summary>The deployment does not offer discovery now.</summary>
    FeatureDisabled = 3,

    /// <summary>The live result supplies no website.</summary>
    MissingWebsite = 4,

    /// <summary>The live result's website is not an absolute HTTPS address.</summary>
    UnsafeWebsite = 5
}

/// <summary>One platform's state as the page shows it; <see cref="Pending"/> is the client's own.</summary>
public enum SocialPlatformState
{
    NotChecked = 0,
    Pending = 1,
    Found = 2,
    NotFound = 3,
    Failed = 4,

    /// <summary>The answer could not be read: an error, never an absence.</summary>
    Unavailable = 5
}

/// <summary>Where a business's discovery stands.</summary>
public enum SocialDiscoveryPhase
{
    /// <summary>No observation is held: never started, cancelled or dropped.</summary>
    NotChecked = 0,

    Pending = 1,

    /// <summary>The homepage was inspected; each platform says Found or NotFound.</summary>
    Completed = 2,

    /// <summary>The service did not inspect the homepage, for a typed reason.</summary>
    Skipped = 3,

    /// <summary>The inspection failed, for a typed reason.</summary>
    Failed = 4,

    /// <summary>The service refused the request with a definitive answer.</summary>
    Refused = 5,

    /// <summary>No answer arrived: the homepage may or may not have been checked.</summary>
    OutcomeUnknown = 6,

    /// <summary>An answer arrived that this page cannot read.</summary>
    Unavailable = 7
}

/// <summary>Everything the page knows that decides whether one business may be checked.</summary>
/// <param name="Live">The Search view's live response, or <c>null</c> on history or reference pages.</param>
/// <param name="Metadata">The stored search as the caller may read it, or <c>null</c> while it is not loaded.</param>
/// <param name="ActiveOrganizationId">The organization the caller stands in now.</param>
/// <param name="Grants">The caller's grants now.</param>
/// <param name="CanDiscover">The effective <c>CanDiscoverSocialProfiles</c> capability with live content allowed.</param>
/// <param name="Rank">The business's original rank in <paramref name="Live"/>.</param>
public sealed record SocialDiscoveryRequest(
    LiveSearchRun? Live,
    SearchDto? Metadata,
    Guid? ActiveOrganizationId,
    ProductGrants Grants,
    bool CanDiscover,
    int Rank);

/// <summary>One platform's row: its state in words, and its candidates.</summary>
/// <param name="Candidates">Each candidate as a safe link or inert unavailable text, labelled not verified.</param>
/// <param name="TruncationNote">That the list is bounded, when more links were found than shown; otherwise <c>null</c>.</param>
public sealed record SocialPlatformView(
    SocialPlatform Platform,
    string Name,
    SocialPlatformState State,
    string StatusText,
    IReadOnlyList<SearchLink> Candidates,
    string? TruncationNote);

/// <summary>A business's discovery as the panel draws it.</summary>
/// <param name="Entry">Whether a discovery may be started, or why not.</param>
/// <param name="EntryExplanation">Why discovery is not offered, or <c>null</c>.</param>
/// <param name="Phase">Where the business's discovery stands.</param>
/// <param name="Status">The status line, also announced when it changes.</param>
/// <param name="Explanation">The typed reason or problem in words, or <c>null</c>.</param>
/// <param name="Platforms">All four platforms, in LG-014's order.</param>
/// <param name="InspectedHomepage">The inspected homepage as inert text, only from a completed answer.</param>
/// <param name="CheckedAt">When the inspection completed, only from a completed answer that supplies it.</param>
/// <param name="Recovery">What the auth layer should be asked to do; never a replay.</param>
/// <param name="IsBusy">Whether this business's request is in flight.</param>
/// <param name="CanStart">Whether Discover or Retry may be activated now.</param>
/// <param name="ActionLabel">Discover before any attempt; Retry after one.</param>
public sealed record SocialDiscoveryView(
    SocialDiscoveryEntry Entry,
    string? EntryExplanation,
    SocialDiscoveryPhase Phase,
    string Status,
    string? Explanation,
    IReadOnlyList<SocialPlatformView> Platforms,
    string? InspectedHomepage,
    string? CheckedAt,
    SearchRecovery Recovery,
    bool IsBusy,
    bool CanStart,
    string ActionLabel)
{
    public bool CanCancel => IsBusy;
}

/// <summary>
/// A Search view's social link discoveries: one explicit request at a time, held in memory for
/// the live Search only (spec LG-015, R1-R3, R5-R7, R9).
/// </summary>
/// <remarks>
/// <para>
/// A discovery is sent only when the person activates Discover or Retry, for the business's
/// original rank and the live response's own website - never a typed address, never by itself,
/// never again after an auth refresh or a lost answer. At most one request is in flight across the
/// Search. Every attempt carries the Search ID, rank, captured organization, website and a
/// generation; an answer whose generation is no longer current is dropped.
/// </para>
/// <para>
/// Closing or changing the expanded row, or Cancel, cancels its unfinished attempt and returns it
/// to Not checked; a completed observation stays for this live Search only, and a new attempt
/// replaces it. Another Search, run or organization, a lost grant, a leave, a reload or a sign-out
/// drops everything. Nothing is written to a URL, storage or log, which is why this class depends
/// on nothing but the Search client, and nothing here decides whether a result may be saved.
/// </para>
/// </remarks>
public sealed class SocialDiscoveryState(ISearchApi searches)
{
    /// <summary>LG-014's platform order, which the panel always shows in full.</summary>
    public static readonly IReadOnlyList<SocialPlatform> Platforms =
        [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube];

    private static readonly HashSet<SocialDiscoveryReason> NotCheckedReasons =
    [
        SocialDiscoveryReason.MissingWebsite, SocialDiscoveryReason.FeatureDisabled, SocialDiscoveryReason.OriginNotAllowed,
        SocialDiscoveryReason.RobotsDenied, SocialDiscoveryReason.UnsupportedRobots
    ];

    private static readonly HashSet<SocialDiscoveryReason> FailedReasons =
    [
        SocialDiscoveryReason.FetchFailed, SocialDiscoveryReason.Timeout, SocialDiscoveryReason.SizeLimit,
        SocialDiscoveryReason.UnsupportedContent, SocialDiscoveryReason.ParseFailed, SocialDiscoveryReason.RedirectRefused
    ];

    private readonly Dictionary<int, Observation> rows = [];
    private (Guid SearchId, Guid OrganizationId, int LiveGeneration)? scope;
    private (int Rank, int Generation, CancellationTokenSource Cancellation)? inFlight;
    private int generation;

    /// <summary>Whether a discovery is in flight anywhere in the Search.</summary>
    public bool IsBusy => inFlight is not null;

    /// <summary>The panel's element id for <paramref name="rank"/>, stable across every state so focus stays put.</summary>
    public static string PanelId(int rank) => $"social-discovery-{rank}";

    /// <summary>The live status region's element id for <paramref name="rank"/>.</summary>
    public static string StatusId(int rank) => $"social-discovery-status-{rank}";

    /// <summary>Whether <paramref name="request"/>'s business may be checked now, or why not.</summary>
    public static SocialDiscoveryEntry EntryFor(SocialDiscoveryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Grants.SearchRead || !request.Grants.SearchWrite)
        {
            return SocialDiscoveryEntry.NotPermitted;
        }

        if (Business(request) is not { } business
            || request.Metadata is not { } stored
            || stored.Id != request.Live!.SearchId
            || stored.OrganizationId != request.ActiveOrganizationId)
        {
            return SocialDiscoveryEntry.ContextUnavailable;
        }

        if (!request.CanDiscover)
        {
            return SocialDiscoveryEntry.FeatureDisabled;
        }

        if (string.IsNullOrWhiteSpace(business.WebsiteUrl))
        {
            return SocialDiscoveryEntry.MissingWebsite;
        }

        return SafeWebsite(business.WebsiteUrl) is null ? SocialDiscoveryEntry.UnsafeWebsite : SocialDiscoveryEntry.Available;
    }

    /// <summary>What the panel of <paramref name="request"/>'s business shows now.</summary>
    public SocialDiscoveryView View(SocialDiscoveryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Track(request);

        var entry = EntryFor(request);
        var busy = inFlight is { } current && current.Rank == request.Rank;
        var observation = busy
            ? Observation.Pending
            : rows.GetValueOrDefault(request.Rank) ?? Observation.None;

        return new SocialDiscoveryView(
            entry,
            SocialDiscoveryMessages.Entry(entry),
            observation.Phase,
            observation.Status,
            observation.Explanation,
            observation.Platforms,
            observation.Homepage,
            observation.CheckedAt,
            observation.Recovery,
            busy,
            entry == SocialDiscoveryEntry.Available && inFlight is null,
            observation.Phase == SocialDiscoveryPhase.NotChecked ? SocialDiscoveryMessages.DiscoverLabel : SocialDiscoveryMessages.RetryLabel);
    }

    /// <summary>
    /// What this page holds now for <paramref name="platform"/> of <paramref name="rank"/> in
    /// <paramref name="live"/>: Pending while its request is in flight, the held observation's
    /// state, or Not checked - for an untouched business and for any other Search, run or
    /// organization than the one the observations belong to.
    /// </summary>
    public SocialPlatformState StateOf(LiveSearchRun live, int rank, SocialPlatform platform)
    {
        ArgumentNullException.ThrowIfNull(live);

        if (scope is not { } held
            || held.SearchId != live.SearchId
            || held.OrganizationId != live.OrganizationId
            || held.LiveGeneration != live.Generation)
        {
            return SocialPlatformState.NotChecked;
        }

        if (inFlight is { } current && current.Rank == rank)
        {
            return SocialPlatformState.Pending;
        }

        return rows.GetValueOrDefault(rank)?.Platforms.FirstOrDefault(view => view.Platform == platform)?.State
            ?? SocialPlatformState.NotChecked;
    }

    /// <summary>
    /// Sends one discovery for <paramref name="request"/>'s business, on the person's explicit
    /// Discover or Retry; refused while any discovery is in flight or the entry does not hold.
    /// </summary>
    /// <returns>Whether an answer for this attempt was taken; never a page to open.</returns>
    public async Task<bool> StartAsync(SocialDiscoveryRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Track(request);

        if (inFlight is not null || EntryFor(request) != SocialDiscoveryEntry.Available)
        {
            return false;
        }

        var searchId = request.Live!.SearchId;
        var rank = request.Rank;
        var website = Business(request)!.WebsiteUrl!;

        var mine = ++generation;
        var cancellation = new CancellationTokenSource();
        inFlight = (rank, mine, cancellation);

        // A new attempt replaces what the row held.
        rows.Remove(rank);

        Observation answer;
        try
        {
            var result = await searches.DiscoverSocialProfilesAsync(
                searchId,
                rank,
                new DiscoverSocialProfilesCommand { Id = searchId, Rank = rank, WebsiteUrl = website },
                cancellation.Token);

            if (mine != generation)
            {
                return false;
            }

            answer = result switch
            {
                { IsSuccess: true, Data: { } discovery } => Read(discovery, searchId, rank),
                { IsSuccess: true } => Observation.Unreadable,
                { IsSuccess: false } failed => Problem(failed.StatusCode, failed.ExceptionMessage),

                // No envelope at all is no definitive answer.
                _ => Problem(null, null)
            };
        }
        catch (Exception exception) when (mine == generation && !cancellation.IsCancellationRequested)
        {
            var (status, message) = SearchErrors.Read(exception);
            answer = Problem(status, message);
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            if (inFlight is { } held && held.Generation == mine)
            {
                inFlight = null;
            }

            cancellation.Dispose();
        }

        rows[rank] = answer;
        return true;
    }

    /// <summary>The person cancels <paramref name="rank"/>'s attempt: it returns to Not checked.</summary>
    public void Cancel(int rank) => RowClosed(rank);

    /// <summary>
    /// The expanded row of <paramref name="rank"/> closed or changed: an unfinished attempt is
    /// cancelled and dropped, a completed observation stays for this Search.
    /// </summary>
    public void RowClosed(int rank)
    {
        if (inFlight is { } current && current.Rank == rank)
        {
            CancelInFlight();
            rows[rank] = Observation.Cancelled;
        }
    }

    /// <summary>
    /// Drops every observation and any outstanding answer: the Search view was left, a new run
    /// replaced it, the page reloaded, the caller signed out, lost a grant or switched organization.
    /// </summary>
    public void Clear()
    {
        CancelInFlight();
        rows.Clear();
        scope = null;
    }

    // The Search the observations belong to; anything else - including a lost grant - drops them.
    private void Track(SocialDiscoveryRequest request)
    {
        if (request.Live is not { } live
            || request.ActiveOrganizationId is not { } organization
            || live.OrganizationId != organization
            || !request.Grants.SearchRead
            || !request.Grants.SearchWrite)
        {
            Clear();
            return;
        }

        var key = (live.SearchId, organization, live.Generation);
        if (scope is not null && scope != key)
        {
            Clear();
        }

        scope = key;
    }

    private void CancelInFlight()
    {
        generation++;
        if (inFlight is { } current)
        {
            inFlight = null;
            current.Cancellation.Cancel();
        }
    }

    // The live business at the request's original rank, when its details may be shown.
    private static FoundBusinessDto? Business(SocialDiscoveryRequest request)
    {
        if (request.Live is not { } live || request.ActiveOrganizationId is null || live.OrganizationId != request.ActiveOrganizationId)
        {
            return null;
        }

        var business = live.Run.Results.FirstOrDefault(result => result.Rank == request.Rank);
        return BusinessResultDetailsState.Offers(business) ? business : null;
    }

    private static string? SafeWebsite(string website) =>
        website.Length <= SocialCandidateLinks.MaxLength
        && SearchLinks.Safe(website) is not null
        && website.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            ? website
            : null;

    private static Observation Problem(HttpStatusCode? status, string? message) => status switch
    {
        HttpStatusCode.Unauthorized => Observation.Refusal(SocialDiscoveryMessages.SessionEnded, SearchRecovery.RefreshSession),

        // An unknown search, rank or one out of reach: worded alike, never said to exist.
        HttpStatusCode.Forbidden => Observation.Refusal(SocialDiscoveryMessages.Refused, SearchRecovery.RefreshPermissions),
        HttpStatusCode.NotFound => Observation.Refusal(SocialDiscoveryMessages.Refused, SearchRecovery.None),
        HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity =>
            Observation.Refusal(Text(message) ?? SocialDiscoveryMessages.Invalid, SearchRecovery.None),
        HttpStatusCode.Conflict => Observation.Refusal(Text(message) ?? SocialDiscoveryMessages.AdmissionLimit, SearchRecovery.Retry),

        // No answer, a fault, a gateway timeout: the homepage may have been checked.
        _ => Observation.Unknown
    };

    // An answer is read only when every part of it is one this page knows; anything else is
    // unavailable, never an absence.
    private static Observation Read(SocialDiscoveryDto discovery, Guid searchId, int rank)
    {
        if (discovery.SearchId != searchId
            || discovery.Rank != rank
            || discovery.WebsiteAssociationVerified
            || !Enum.IsDefined(discovery.Outcome)
            || !Enum.IsDefined(discovery.Reason)
            || discovery.Platforms is null
            || discovery.Platforms.Any(check => check is null || !Enum.IsDefined(check.Platform) || !Enum.IsDefined(check.Status))
            || discovery.Platforms.GroupBy(check => check.Platform).Any(group => group.Count() > 1))
        {
            return Observation.Unreadable;
        }

        switch (discovery.Outcome)
        {
            case SocialDiscoveryOutcome.NotChecked when NotCheckedReasons.Contains(discovery.Reason):
                return new Observation(
                    SocialDiscoveryPhase.Skipped,
                    SocialDiscoveryMessages.StatusNotChecked,
                    SocialDiscoveryMessages.Reason(discovery.Reason),
                    Uniform(SocialPlatformState.NotChecked));

            case SocialDiscoveryOutcome.Failed when FailedReasons.Contains(discovery.Reason):
                return new Observation(
                    SocialDiscoveryPhase.Failed,
                    SocialDiscoveryMessages.StatusFailed,
                    SocialDiscoveryMessages.Reason(discovery.Reason),
                    Uniform(SocialPlatformState.Failed));

            case SocialDiscoveryOutcome.Completed when discovery.Reason == SocialDiscoveryReason.None:
                return new Observation(
                    SocialDiscoveryPhase.Completed,
                    SocialDiscoveryMessages.CompletedAnnouncement,
                    SocialDiscoveryMessages.AssociationNote,
                    [.. Platforms.Select(platform => Completed(platform, discovery.Platforms.FirstOrDefault(check => check.Platform == platform)))])
                {
                    Homepage = string.IsNullOrWhiteSpace(discovery.InspectedHomepage) ? null : discovery.InspectedHomepage.Trim(),
                    CheckedAt = discovery.CheckedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                };

            default:
                return Observation.Unreadable;
        }
    }

    private static SocialPlatformView Completed(SocialPlatform platform, SocialPlatformCheckDto? check)
    {
        var candidates = check?.Candidates;
        var state = check switch
        {
            { Status: SocialCheckStatus.Found } when candidates is { Count: > 0 }
                && candidates.All(candidate => candidate is not null && candidate.Confidence == SocialLinkConfidence.Unverified) => SocialPlatformState.Found,
            { Status: SocialCheckStatus.NotFound, Truncated: false } when candidates is null or { Count: 0 } => SocialPlatformState.NotFound,
            _ => SocialPlatformState.Unavailable
        };

        if (state != SocialPlatformState.Found)
        {
            return Platform(platform, state);
        }

        return new SocialPlatformView(
            platform,
            SocialDiscoveryMessages.PlatformName(platform),
            state,
            SocialDiscoveryMessages.Status(state),
            [.. candidates!.Select(candidate => SocialCandidateLinks.For(platform, candidate.Url))],
            check!.Truncated ? SocialDiscoveryMessages.Truncated(candidates!.Count) : null);
    }

    private static SocialPlatformView Platform(SocialPlatform platform, SocialPlatformState state) => new(
        platform, SocialDiscoveryMessages.PlatformName(platform), state, SocialDiscoveryMessages.Status(state), [], null);

    private static IReadOnlyList<SocialPlatformView> Uniform(SocialPlatformState state) =>
        [.. Platforms.Select(platform => Platform(platform, state))];

    private static string? Text(string? message) => string.IsNullOrWhiteSpace(message) ? null : message;

    private sealed record Observation(
        SocialDiscoveryPhase Phase,
        string Status,
        string? Explanation,
        IReadOnlyList<SocialPlatformView> Platforms)
    {
        public string? Homepage { get; init; }

        public string? CheckedAt { get; init; }

        public SearchRecovery Recovery { get; init; }

        public static readonly Observation None = new(
            SocialDiscoveryPhase.NotChecked, SocialDiscoveryMessages.StatusNotChecked, SocialDiscoveryMessages.NotCheckedExplanation, Uniform(SocialPlatformState.NotChecked));

        // Back to Not checked, without claiming the website was not contacted.
        public static readonly Observation Cancelled = None with { Explanation = SocialDiscoveryMessages.Cancelled };

        public static readonly Observation Pending = new(
            SocialDiscoveryPhase.Pending, SocialDiscoveryMessages.CheckingHomepage, SocialDiscoveryMessages.ScopeNote, Uniform(SocialPlatformState.Pending));

        public static readonly Observation Unreadable = new(
            SocialDiscoveryPhase.Unavailable, SocialDiscoveryMessages.StatusUnavailable, SocialDiscoveryMessages.ResponseUnavailable, Uniform(SocialPlatformState.Unavailable))
        {
            Recovery = SearchRecovery.Retry
        };

        public static readonly Observation Unknown = new(
            SocialDiscoveryPhase.OutcomeUnknown, SocialDiscoveryMessages.StatusUnavailable, SocialDiscoveryMessages.OutcomeUnknown, Uniform(SocialPlatformState.Unavailable))
        {
            Recovery = SearchRecovery.Retry
        };

        public static Observation Refusal(string message, SearchRecovery recovery) => new(
            SocialDiscoveryPhase.Refused, SocialDiscoveryMessages.StatusNotChecked, message, Uniform(SocialPlatformState.NotChecked))
        {
            Recovery = recovery
        };
    }
}
