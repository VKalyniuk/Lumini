using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;

/// <summary>
/// The words of social link discovery, kept in one place so the uncertainty they carry is tested
/// (spec LG-015, R1-R4, R6, R9).
/// </summary>
/// <remarks>
/// Nothing here claims a profile is absent, official or verified: a found link is a link found on
/// the website's homepage, a missing one is no link on that homepage, and the website itself is
/// not known to belong to the business. Discovery's provenance is the homepage, never the search
/// provider, so it stays apart from the provider's credit.
/// </remarks>
public static class SocialDiscoveryMessages
{
    public const string DiscoverLabel = "Discover social links";

    public const string RetryLabel = "Retry";

    public const string CancelLabel = "Cancel";

    /// <summary>What a discovery checks, said before it is started.</summary>
    public const string ScopeNote =
        "Only the website's homepage is checked. Links found there are not verified, and neither is the website's association with this business.";

    /// <summary>Where every candidate came from: the homepage, not the search provider.</summary>
    public const string ProvenanceNote =
        "Found on the business website's homepage, not supplied by Google Maps.";

    /// <summary>That the website, too, is unverified.</summary>
    public const string AssociationNote =
        "The website is not verified to belong to this business, so a link found there may not be the business's profile.";

    /// <summary>The label every candidate carries.</summary>
    public const string CandidateLabel = "Link found - not verified";

    /// <summary>A candidate whose address is not a recognized profile address: never opened.</summary>
    public const string CandidateUnavailable = "Link unavailable: the address is not a recognized profile address, so it is not shown or opened.";

    public const string InspectedHomepageLabel = "Checked homepage";

    public const string CheckedAtLabel = "Checked at";

    /// <summary>The pending indicator and its announcement.</summary>
    public const string CheckingHomepage = "Checking homepage...";

    public const string StatusNotChecked = "Not checked";

    public const string StatusChecking = "Checking";

    public const string StatusFound = CandidateLabel;

    /// <summary>No link on the checked homepage: never "no account".</summary>
    public const string StatusNotFound = "No link found on the checked homepage";

    public const string StatusFailed = "Failed";

    /// <summary>An outcome this page cannot read: not an absence.</summary>
    public const string StatusUnavailable = "Status unavailable";

    public const string CompletedAnnouncement = "Social link check finished. Links found are not verified.";

    public const string NotCheckedExplanation =
        "Not checked means no social link discovery has run for this business. It is not a failed check, and it says nothing about whether profiles exist.";

    /// <summary>A response this page could not read.</summary>
    public const string ResponseUnavailable =
        "The discovery answer could not be read, so no status is shown. It says nothing about whether profiles exist.";

    /// <summary>The attempt was cancelled before its answer arrived.</summary>
    public const string Cancelled =
        "The check was cancelled. The website may still have been contacted.";

    public const string EntryContextUnavailable =
        "Social link discovery is available only for a live result of a search in the organization you are working in.";

    public const string EntryNotPermitted =
        "Social link discovery needs permission to read and run searches. Profiles are not shown as missing.";

    public const string EntryFeatureDisabled =
        "Social link discovery is not available here now. Profiles are not shown as missing.";

    public const string EntryMissingWebsite =
        "The source supplied no website for this business, so there is no homepage to check. Profiles are not shown as missing.";

    public const string EntryUnsafeWebsite =
        "The supplied website is not a secure (HTTPS) web address, so it cannot be checked. Profiles are not shown as missing.";

    public const string Busy = "Another social link check is running. Wait for it to finish or cancel it.";

    public const string SessionEnded = "Your session has ended. Sign in again to continue.";

    /// <summary>A refused discovery, worded alike for every reason so the search is not said to exist.</summary>
    public const string Refused = "Social link discovery is not available for this result.";

    public const string Invalid = "The discovery request was not accepted.";

    public const string AdmissionLimit = "Too many social link checks are running. Try again later.";

    /// <summary>No answer arrived: the website may have been checked.</summary>
    public const string OutcomeUnknown =
        "The answer did not arrive, so it is not known whether the homepage was checked. You can retry later.";

    /// <summary>A platform's name as shown.</summary>
    public static string PlatformName(SocialPlatform platform) => platform switch
    {
        SocialPlatform.Instagram => "Instagram",
        SocialPlatform.Facebook => "Facebook",
        SocialPlatform.LinkedIn => "LinkedIn",
        SocialPlatform.YouTube => "YouTube",
        _ => StatusUnavailable
    };

    /// <summary>A candidate link's accessible name: its platform, its address and that it is not verified.</summary>
    public static string CandidateAccessibleName(SocialPlatform platform, string address) =>
        $"{PlatformName(platform)} {CandidateLabel.ToLowerInvariant()}: {address}";

    /// <summary>A bounded list: how many links are shown, never a total.</summary>
    public static string Truncated(int shown) =>
        $"Showing the first {shown} links found on the homepage; more were found there. This is not a count of profiles.";

    /// <summary>Why a discovery did not check or failed, from LG-014's typed reason.</summary>
    public static string Reason(SocialDiscoveryReason reason) => reason switch
    {
        SocialDiscoveryReason.MissingWebsite => "Not checked: no website was supplied for this business.",
        SocialDiscoveryReason.FeatureDisabled => "Not checked: social link discovery is turned off.",
        SocialDiscoveryReason.OriginNotAllowed => "Not checked: this website may not be checked.",
        SocialDiscoveryReason.RobotsDenied => "Not checked: the website's robots.txt does not allow it.",
        SocialDiscoveryReason.UnsupportedRobots => "Not checked: the website's robots.txt could not be read.",
        SocialDiscoveryReason.FetchFailed => "Failed: the homepage could not be fetched.",
        SocialDiscoveryReason.Timeout => "Failed: the homepage took too long to answer.",
        SocialDiscoveryReason.SizeLimit => "Failed: the homepage is too large to check.",
        SocialDiscoveryReason.UnsupportedContent => "Failed: the homepage is not a web page that can be checked.",
        SocialDiscoveryReason.ParseFailed => "Failed: the homepage could not be read.",
        SocialDiscoveryReason.RedirectRefused => "Failed: the homepage redirected somewhere that is not checked.",
        _ => ResponseUnavailable
    };

    /// <summary>What a platform's state says, always in words.</summary>
    public static string Status(SocialPlatformState state) => state switch
    {
        SocialPlatformState.NotChecked => StatusNotChecked,
        SocialPlatformState.Pending => StatusChecking,
        SocialPlatformState.Found => StatusFound,
        SocialPlatformState.NotFound => StatusNotFound,
        SocialPlatformState.Failed => StatusFailed,
        _ => StatusUnavailable
    };

    public const string SocialFiltersLabel = "Social links";

    public const string FilterAny = "Any";

    public const string FilterLinkFound = "Link found";

    public const string SocialFiltersNote =
        "Social link filters use only the checks made on this page, which are not verified. A business not checked yet is Not checked, never No link found; an answer that could not be read counts as Failed.";

    /// <summary>A social status filter option in words.</summary>
    public static string FilterOption(SocialStatusOption option) => option switch
    {
        SocialStatusOption.LinkFound => FilterLinkFound,
        SocialStatusOption.NoLinkFound => StatusNotFound,
        SocialStatusOption.NotChecked => StatusNotChecked,
        SocialStatusOption.Checking => StatusChecking,
        SocialStatusOption.Failed => StatusFailed,
        _ => FilterAny
    };

    /// <summary>Why discovery is not offered, or <c>null</c> when it is.</summary>
    public static string? Entry(SocialDiscoveryEntry entry) => entry switch
    {
        SocialDiscoveryEntry.Available => null,
        SocialDiscoveryEntry.NotPermitted => EntryNotPermitted,
        SocialDiscoveryEntry.FeatureDisabled => EntryFeatureDisabled,
        SocialDiscoveryEntry.MissingWebsite => EntryMissingWebsite,
        SocialDiscoveryEntry.UnsafeWebsite => EntryUnsafeWebsite,
        _ => EntryContextUnavailable
    };
}
