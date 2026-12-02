using Kmg.Lumini.LeadGenSearch.Sdk;
using Kmg.Lumini.LeadGenSearch.Sdk.Searches;

namespace Kmg.Lumini.LeadGen.Web.Searches;

/// <summary>What the capabilities load stands at.</summary>
public enum SearchCapabilitiesLoad
{
    /// <summary>Not asked in this context yet.</summary>
    None = 0,

    Loading = 1,

    Loaded = 2,

    /// <summary>No usable answer: everything source-backed is unavailable until a retry answers.</summary>
    Failed = 3
}

/// <summary>
/// Which source-backed features the Search views offer, for the organization the caller stands
/// in (spec LG-011, R2, R7, R8).
/// </summary>
/// <remarks>
/// <para>
/// One per application. Anything not known to be allowed is unavailable: before an answer, after
/// a failure, a success without capabilities, a field an older service leaves out, or an answer
/// to a request this context no longer owns. Live provider content and a run also need valid
/// public notices (<see cref="ProviderNotices"/>). Only GET is ever sent from here, and only when
/// asked: a recheck is an explicit retry or a context reload.
/// </para>
/// <para>
/// A change of where the caller stands, a sign-out or a release drops every flag at once, and
/// any answer still outstanding is dropped when it arrives. Whenever live content stops being
/// allowed, <see cref="LiveContentRevoked"/> tells the holders of live cards and discovery to drop
/// them; until they do, <see cref="LiveContent{T}"/> already withholds them. A failed recheck
/// counts as a loss. The service still decides each run on its own.
/// </para>
/// </remarks>
public sealed class SearchCapabilitiesState(ISearchApi searches, ProviderNotices notices)
{
    private int generation;
    private Guid? context;
    private CancellationTokenSource? load;
    private SearchCapabilitiesDto? granted;

    /// <summary>Raised when live provider content stops being allowed: its holders drop it.</summary>
    public event Action? LiveContentRevoked;

    public SearchCapabilitiesLoad LoadState { get; private set; } = SearchCapabilitiesLoad.None;

    public ProviderNotices Notices => notices;

    /// <summary>Whether a search may be run here now.</summary>
    public bool CanRunSearch => granted is { CanRunSearch: true } && notices.IsValid;

    /// <summary>Whether a live response's provider content may be shown; otherwise results show by reference only.</summary>
    public bool CanShowLiveContent => CanRunSearch;

    /// <summary>Whether live results may be filtered, sorted or otherwise transformed here.</summary>
    public bool CanTransformLiveResults => CanShowLiveContent && granted is { CanTransformLiveResults: true };

    /// <summary>Whether a live business's homepage may be checked for social links here (spec LG-015, R1).</summary>
    public bool CanDiscoverSocialProfiles => CanShowLiveContent && granted is { CanDiscoverSocialProfiles: true };

    /// <summary>Why a run is not offered, or <c>null</c> when it is.</summary>
    public string? RunUnavailableReason => CanRunSearch
        ? null
        : LoadState switch
        {
            SearchCapabilitiesLoad.None or SearchCapabilitiesLoad.Loading => SearchMessages.CapabilitiesLoading,
            SearchCapabilitiesLoad.Failed => SearchMessages.CapabilitiesLoadFailed,
            _ => SearchMessages.RunUnavailable
        };

    /// <summary><paramref name="content"/> while live provider content is allowed; otherwise <c>null</c>.</summary>
    public T? LiveContent<T>(T? content)
        where T : class => CanShowLiveContent ? content : null;

    /// <summary>
    /// Asks the service what is allowed for <paramref name="activeOrganizationId"/>. A load that a
    /// newer one, a release or a context change overtook is cancelled and its answer dropped.
    /// </summary>
    public async Task LoadAsync(Guid? activeOrganizationId)
    {
        ContextChanged(activeOrganizationId);

        load?.Cancel();
        load?.Dispose();
        load = new CancellationTokenSource();
        var token = load.Token;
        var mine = ++generation;

        // A recheck in the same context keeps what was known until it answers.
        LoadState = SearchCapabilitiesLoad.Loading;

        SearchCapabilitiesDto? answer = null;
        try
        {
            var result = await searches.GetCapabilitiesAsync(token);
            if (mine != generation || token.IsCancellationRequested)
            {
                return;
            }

            answer = result is { IsSuccess: true, Data: { } capabilities } ? capabilities : null;
        }
        catch (Exception) when (mine == generation && !token.IsCancellationRequested)
        {
        }
        catch (Exception)
        {
            return;
        }

        Grant(answer);
        LoadState = answer is null ? SearchCapabilitiesLoad.Failed : SearchCapabilitiesLoad.Loaded;
    }

    /// <summary>
    /// The caller now stands in <paramref name="activeOrganizationId"/>, after a switch or an auth
    /// refresh: what was known for another organization is dropped.
    /// </summary>
    public void ContextChanged(Guid? activeOrganizationId)
    {
        if (activeOrganizationId != context)
        {
            Release();
            context = activeOrganizationId;
        }
    }

    /// <summary>Drops every flag and any outstanding answer: a sign-out or a change of auth context.</summary>
    public void Release()
    {
        generation++;
        load?.Cancel();
        load?.Dispose();
        load = null;

        LoadState = SearchCapabilitiesLoad.None;
        Grant(null);
    }

    private void Grant(SearchCapabilitiesDto? capabilities)
    {
        var allowed = CanShowLiveContent;
        granted = capabilities;
        if (allowed && !CanShowLiveContent)
        {
            LiveContentRevoked?.Invoke();
        }
    }
}
