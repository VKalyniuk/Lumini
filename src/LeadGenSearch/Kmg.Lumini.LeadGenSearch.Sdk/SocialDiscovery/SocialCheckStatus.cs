namespace Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

/// <summary>How one platform's check ended.</summary>
public enum SocialCheckStatus
{
    /// <summary>The homepage was not inspected: no website, disabled, not allowed or refused by robots.</summary>
    NotChecked = 0,

    /// <summary>A check is under way; set by a client only, never by the service.</summary>
    Pending = 1,

    /// <summary>At least one supported link was observed on the homepage.</summary>
    Found = 2,

    /// <summary>
    /// The whole homepage was inspected and held no supported link. It says nothing about
    /// profiles elsewhere.
    /// </summary>
    NotFound = 3,

    /// <summary>The homepage could not be fetched or parsed.</summary>
    Failed = 4,
}
