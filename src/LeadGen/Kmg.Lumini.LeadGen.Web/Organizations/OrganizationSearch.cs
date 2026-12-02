using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.Access.Sdk.Users.Queries;

namespace Kmg.Lumini.LeadGen.Web.Organizations;

/// <summary>
/// The switcher's search over the caller's whole reach, and the rules that do not need a timer:
/// when a term is worth sending, which answer counts, and whether there are more hits than shown.
/// </summary>
/// <remarks>
/// Answers can arrive out of order - typing "ac", then "acm", can see "ac" answered last. Every
/// search is numbered, and only the latest one's answer is kept, so a slow answer to an old term
/// never replaces the hits for the term on screen. The pause before a term is sent belongs to the
/// component, which has the timer; <see cref="Hold"/> drops the old hits while it runs. A cancelled
/// search is no failure: it ends quietly, and only while it is still the latest one.
/// </remarks>
public sealed class OrganizationSearch(IUserApi users)
{
    /// <summary>The fewest characters, after trimming, that are sent.</summary>
    public const int MinimumLength = 2;

    private int _generation;

    // The index of the hit holding the cursor, or null while the cursor is in the field.
    private int? _focused;

    /// <summary>The term in the field, trimmed.</summary>
    public string Term { get; private set; } = string.Empty;

    /// <summary>Whether the field holds a term, in which case the hits are shown instead of the tree.</summary>
    public bool IsSearching => Term.Length > 0;

    public IReadOnlyList<OrganizationSearchHitDto> Hits { get; private set; } = [];

    /// <summary>Whether more hits exist than the page shown, which asks for a narrower term.</summary>
    public bool HasMore { get; private set; }

    public bool IsLoading { get; private set; }

    /// <summary>Why the last search failed, or <c>null</c>.</summary>
    public Exception? Error { get; private set; }

    /// <summary>The hit holding the keyboard cursor, or <c>null</c> while the cursor is in the field.</summary>
    public OrganizationSearchHitDto? FocusedHit => _focused is { } index ? Hits[index] : null;

    /// <summary>Whether the cursor belongs in the search field rather than on a hit.</summary>
    public bool FocusField => _focused is null;

    /// <summary>Raised whenever anything shown changed, so a view can render again.</summary>
    public event Action? Changed;

    /// <summary>Raised when the focused hit is chosen with Enter.</summary>
    public event Action<OrganizationSearchHitDto>? Chosen;

    public async Task SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        var generation = ++_generation;
        Term = term?.Trim() ?? string.Empty;
        Reset();

        if (Term.Length < MinimumLength)
        {
            Notify();
            return;
        }

        IsLoading = true;
        Notify();

        try
        {
            // A client that ignores the token is not waited for: the await ends when the token does.
            var result = await users.SearchReachableOrganizationsAsync(
                new SearchReachableOrganizationsQuery { Search = Term },
                cancellationToken).WaitAsync(cancellationToken);

            if (generation != _generation)
            {
                return;
            }

            if (result is { IsSuccess: true, Data: { } page })
            {
                Hits = page.Items;
                HasMore = page.Skip + page.Items.Count < page.TotalCount;
            }
            else
            {
                Error = new HttpRequestException(result?.ExceptionMessage ?? "The search failed.", null, result?.StatusCode);
            }
        }
        catch (HttpRequestException exception)
        {
            if (generation != _generation)
            {
                return;
            }

            Error = exception;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Cancelled, not failed: a search that is still the latest one stops loading, and one
            // that is not has nothing left to say.
            if (generation != _generation)
            {
                return;
            }
        }

        IsLoading = false;
        Notify();
    }

    /// <summary>
    /// Takes a term that is still waiting to be sent: the hits, cursor and error of the term before
    /// are dropped at once, so nothing of it can be seen or chosen meanwhile, and an answer still on
    /// its way is dropped. A term long enough to be sent shows as loading; a shorter one asks for more.
    /// </summary>
    public void Hold(string? term)
    {
        _generation++;
        Term = term?.Trim() ?? string.Empty;
        Reset();
        IsLoading = Term.Length >= MinimumLength;
        Notify();
    }

    /// <summary>
    /// Applies one key to the hit list, by its DOM <c>KeyboardEvent.key</c> name. Returns whether
    /// the list took it; a key it did not take keeps its default, so in the field the caret still
    /// answers Home, End and ArrowUp.
    /// </summary>
    public bool HandleKey(string key)
    {
        if (Hits.Count == 0)
        {
            return false;
        }

        switch (key)
        {
            case "ArrowDown":
                Focus(_focused is { } below ? Math.Min(below + 1, Hits.Count - 1) : 0);
                return true;

            case "ArrowUp" when _focused is { } above:
                Focus(above == 0 ? null : above - 1);
                return true;

            case "Home" when _focused is not null:
                Focus(0);
                return true;

            case "End" when _focused is not null:
                Focus(Hits.Count - 1);
                return true;

            case "Enter" when FocusedHit is { } hit:
                Chosen?.Invoke(hit);
                return true;

            default:
                return false;
        }
    }

    /// <summary>Ends the search, back to the tree. An answer still on its way is dropped.</summary>
    public void Clear()
    {
        _generation++;
        Term = string.Empty;
        Reset();
        Notify();
    }

    private void Focus(int? index)
    {
        _focused = index;
        Notify();
    }

    private void Reset()
    {
        _focused = null;
        Hits = [];
        HasMore = false;
        Error = null;
        IsLoading = false;
    }

    private void Notify() => Changed?.Invoke();
}
