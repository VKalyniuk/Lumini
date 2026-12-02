using Kmg.Lumini.LeadGenSearch.Sdk.Searches;
using Kmg.Lumini.LeadGenSearch.Sdk.SocialDiscovery;

namespace Kmg.Lumini.LeadGen.Web.Searches.SocialDiscovery;

/// <summary>Which rows one platform's social status filter keeps.</summary>
public enum SocialStatusOption
{
    /// <summary>Every row, whatever this page holds for it.</summary>
    Any = 0,

    /// <summary>Rows whose completed check found a link on the homepage; not verified.</summary>
    LinkFound = 1,

    /// <summary>Rows whose completed check found no link on the checked homepage - never "no account".</summary>
    NoLinkFound = 2,

    /// <summary>Rows not checked: never started, cancelled, refused or not inspected for a typed reason.</summary>
    NotChecked = 3,

    /// <summary>Rows whose check is in flight now.</summary>
    Checking = 4,

    /// <summary>Rows whose inspection failed, or whose answer could not be read or did not arrive.</summary>
    Failed = 5
}

/// <summary>
/// Per-platform filters over the social link checks this page holds for a live response (spec
/// LG-015, R8).
/// </summary>
/// <remarks>
/// <para>
/// Each platform is filtered on its own, defaulting to Any, and every set platform combines with
/// LG-012's filters using AND. The state of a row is read from the transient observations of
/// <see cref="SocialDiscoveryState"/> each time the view is projected, so a check that starts,
/// finishes or is cancelled moves its row without changing any rank or the selection. A business
/// never checked, or whose website was not inspected, is Not checked - never No link found. An
/// answer that is unavailable, or that did not arrive, counts as Failed: it is an error, not an
/// absence.
/// </para>
/// <para>
/// Nothing is sent, stored or saved: no backend, history or saved-Lead filter exists for social
/// links. The filters live with LG-012's view and go wherever it goes.
/// </para>
/// </remarks>
public sealed class SocialStatusFilter
{
    /// <summary>The options offered for every platform, in the order shown.</summary>
    public static readonly IReadOnlyList<SocialStatusOption> Options =
    [
        SocialStatusOption.Any, SocialStatusOption.LinkFound, SocialStatusOption.NoLinkFound,
        SocialStatusOption.NotChecked, SocialStatusOption.Checking, SocialStatusOption.Failed
    ];

    private readonly Dictionary<SocialPlatform, SocialStatusOption> chosen = [];

    /// <summary>The option chosen for <paramref name="platform"/>; Any unless set.</summary>
    public SocialStatusOption this[SocialPlatform platform]
    {
        get => chosen.GetValueOrDefault(platform);
        set
        {
            if (value == SocialStatusOption.Any)
            {
                chosen.Remove(platform);
            }
            else
            {
                chosen[platform] = value;
            }
        }
    }

    /// <summary>Whether no platform's filter narrows the rows.</summary>
    public bool IsEmpty => chosen.Count == 0;

    /// <summary>The filter control's element id for <paramref name="platform"/>.</summary>
    public static string InputId(SocialPlatform platform) => $"live-filter-social-{platform.ToString().ToLowerInvariant()}";

    /// <summary>Sets every platform back to Any.</summary>
    public void Reset() => chosen.Clear();

    /// <summary>Whether a platform in <paramref name="state"/> passes <paramref name="option"/>.</summary>
    public static bool Passes(SocialPlatformState state, SocialStatusOption option) => option switch
    {
        SocialStatusOption.Any => true,
        SocialStatusOption.LinkFound => state == SocialPlatformState.Found,
        SocialStatusOption.NoLinkFound => state == SocialPlatformState.NotFound,
        SocialStatusOption.NotChecked => state == SocialPlatformState.NotChecked,
        SocialStatusOption.Checking => state == SocialPlatformState.Pending,
        SocialStatusOption.Failed => state is SocialPlatformState.Failed or SocialPlatformState.Unavailable,
        _ => false
    };

    /// <summary>
    /// Whether <paramref name="business"/> of <paramref name="live"/> passes every platform's
    /// filter, by what <paramref name="discovery"/> holds now; without it, every platform is Not checked.
    /// </summary>
    public bool Matches(LiveSearchRun live, FoundBusinessDto business, SocialDiscoveryState? discovery)
    {
        ArgumentNullException.ThrowIfNull(live);
        ArgumentNullException.ThrowIfNull(business);

        foreach (var (platform, option) in chosen)
        {
            var state = discovery?.StateOf(live, business.Rank, platform) ?? SocialPlatformState.NotChecked;
            if (!Passes(state, option))
            {
                return false;
            }
        }

        return true;
    }
}
