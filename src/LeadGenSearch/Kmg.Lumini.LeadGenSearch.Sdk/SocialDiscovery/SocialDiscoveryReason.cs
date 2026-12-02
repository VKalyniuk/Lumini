namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

/// <summary>Why a discovery was not checked or failed; <see cref="None"/> for a completed one.</summary>
public enum SocialDiscoveryReason
{
    None = 0,
    MissingWebsite = 1,
    FeatureDisabled = 2,
    OriginNotAllowed = 3,
    RobotsDenied = 4,
    UnsupportedRobots = 5,
    FetchFailed = 6,
    Timeout = 7,
    SizeLimit = 8,
    UnsupportedContent = 9,
    ParseFailed = 10,
    RedirectRefused = 11,
}
