using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGenSearch.Application.SocialDiscovery;

/// <summary>
/// What one homepage inspection observed (spec LG-014, rule 9): a check for every
/// <see cref="SocialPlatform"/>, in order. Built only through its factories, so a not-checked or
/// failed result has no time and no candidates, and only a completed one tells found from not
/// found.
/// </summary>
public sealed record SocialDiscoveryResult
{
    /// <summary>The most candidates one platform reports; more set its truncated flag.</summary>
    public const int MaxCandidatesPerPlatform = 8;

    private static readonly SocialPlatform[] AllPlatforms =
        [SocialPlatform.Instagram, SocialPlatform.Facebook, SocialPlatform.LinkedIn, SocialPlatform.YouTube];

    private SocialDiscoveryResult(
        SocialDiscoveryOutcome outcome,
        SocialDiscoveryReason reason,
        string? inspectedHomepage,
        DateTimeOffset? checkedAt,
        IReadOnlyList<SocialPlatformCheck> platforms)
    {
        Outcome = outcome;
        Reason = reason;
        InspectedHomepage = inspectedHomepage;
        CheckedAt = checkedAt;
        Platforms = platforms;
    }

    public SocialDiscoveryOutcome Outcome { get; }

    public SocialDiscoveryReason Reason { get; }

    /// <summary>The canonical root page inspected, or <c>null</c> when none was.</summary>
    public string? InspectedHomepage { get; }

    /// <summary>When the homepage inspection completed; set only for a completed result.</summary>
    public DateTimeOffset? CheckedAt { get; }

    /// <summary>One check per platform, in <see cref="SocialPlatform"/> order.</summary>
    public IReadOnlyList<SocialPlatformCheck> Platforms { get; }

    /// <summary>Nothing was inspected: every platform is not checked.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="reason"/> is not a not-checked reason.</exception>
    public static SocialDiscoveryResult NotChecked(SocialDiscoveryReason reason, string? inspectedHomepage = null)
    {
        if (reason is not (SocialDiscoveryReason.MissingWebsite or SocialDiscoveryReason.FeatureDisabled
            or SocialDiscoveryReason.OriginNotAllowed or SocialDiscoveryReason.RobotsDenied
            or SocialDiscoveryReason.UnsupportedRobots))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a reason to leave a website unchecked.");
        }

        return new SocialDiscoveryResult(
            SocialDiscoveryOutcome.NotChecked, reason, inspectedHomepage, null, Uniform(SocialCheckStatus.NotChecked));
    }

    /// <summary>The inspection failed: every platform failed and no partial candidate is kept.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="reason"/> is not a failure reason.</exception>
    public static SocialDiscoveryResult Failed(SocialDiscoveryReason reason, string? inspectedHomepage = null)
    {
        if (reason is not (SocialDiscoveryReason.FetchFailed or SocialDiscoveryReason.Timeout
            or SocialDiscoveryReason.SizeLimit or SocialDiscoveryReason.UnsupportedContent
            or SocialDiscoveryReason.ParseFailed or SocialDiscoveryReason.RedirectRefused))
        {
            throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a reason for a failed inspection.");
        }

        return new SocialDiscoveryResult(
            SocialDiscoveryOutcome.Failed, reason, inspectedHomepage, null, Uniform(SocialCheckStatus.Failed));
    }

    /// <summary>The whole homepage was inspected at <paramref name="checkedAt"/>.</summary>
    /// <param name="inspectedHomepage">The canonical root page inspected.</param>
    /// <param name="checkedAt">When the inspection completed.</param>
    /// <param name="platforms">A found or not-found check for every platform, in order.</param>
    /// <exception cref="ArgumentException">A platform is missing, out of order or not found/not-found.</exception>
    public static SocialDiscoveryResult Completed(
        string inspectedHomepage,
        DateTimeOffset checkedAt,
        IReadOnlyList<SocialPlatformCheck> platforms)
    {
        ArgumentException.ThrowIfNullOrEmpty(inspectedHomepage);

        if (platforms.Count != AllPlatforms.Length)
            throw new ArgumentException("A completed result checks every platform.", nameof(platforms));

        for (var i = 0; i < AllPlatforms.Length; i++)
        {
            if (platforms[i].Platform != AllPlatforms[i]
                || platforms[i].Status is not (SocialCheckStatus.Found or SocialCheckStatus.NotFound))
            {
                throw new ArgumentException("A completed result has a found or not-found check per platform, in order.", nameof(platforms));
            }
        }

        return new SocialDiscoveryResult(
            SocialDiscoveryOutcome.Completed, SocialDiscoveryReason.None, inspectedHomepage, checkedAt, platforms);
    }

    private static SocialPlatformCheck[] Uniform(SocialCheckStatus status) =>
        [.. AllPlatforms.Select(platform => new SocialPlatformCheck(platform, status, [], Truncated: false))];
}
