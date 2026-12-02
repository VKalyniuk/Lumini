namespace Kmg.Lumini.LeadGen.Web.Leads;

/// <summary>
/// Where the Leads list was opened from: the organization the caller stands in, who is signed in,
/// and whether they may read leads. Any change of it starts the list over (spec LG-033, R4).
/// </summary>
public sealed record LeadListContext(Guid? OrganizationId, string? Session, bool LeadRead);

/// <summary>
/// Keeps the Leads list and its address in step: the address names the applied intent, and the
/// list shows the intent the address names.
/// </summary>
/// <remarks>
/// <para>
/// Applying the filters, clearing them, paging and a refresh push a new list address; reading an
/// address that is not canonical replaces it with the canonical one. Every intent - one the page
/// chose, or one Back, Forward or a reload brought - is loaded with exactly one request, and a
/// reply to an intent the address has since left is dropped (spec LG-033, R2, R3).
/// </para>
/// <para>
/// The first context the page sees - the session settling from unknown to ready - only
/// establishes it, and the address the caller opened is then adopted as it is. A later change of
/// organization, session or Read drops the list's intent and replaces the address with the bare
/// list before it asks again, so no intent outlives the context it was chosen in. An address
/// never names an organization: whatever it says is asked of the current one (spec LG-033, R4).
/// </para>
/// <para>
/// A page past the first that comes back empty - leads deleted or changed meanwhile - is replaced
/// once by the first page under the same filters and order; a failed load is not, and the first
/// page never is, so it cannot loop (spec LG-033, R5).
/// </para>
/// </remarks>
/// <param name="history">The list the address drives.</param>
/// <param name="navigate">Moves the browser to a list address relative to the base; <c>true</c> replaces the current entry.</param>
public sealed class LeadListNavigationState(LeadHistory history, Action<string, bool> navigate) : IDisposable
{
    private LeadListContext? context;
    private string? address;
    private int generation;

    public LeadHistory History => history;

    /// <summary>The intent the list was last asked for, as its address names it.</summary>
    public LeadListLocation Current { get; private set; } = LeadListLocation.Default;

    /// <summary>
    /// Takes the context the caller is now in. The first one adopts <paramref name="relativeUri"/>;
    /// a different one after it starts the list over at the bare list address; the same one does nothing.
    /// </summary>
    public Task ContextAsync(LeadListContext current, string relativeUri)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (context is null)
        {
            context = current;
            return AdoptAsync(relativeUri);
        }

        if (context == current)
        {
            return Task.CompletedTask;
        }

        context = current;
        history.Filters.Reset();
        return GoAsync(LeadListLocation.Default, replace: true);
    }

    /// <summary>
    /// Follows the browser to <paramref name="relativeUri"/>: Back, Forward or a link to another
    /// list address. The address the list already shows, a Lead page, or any address before the
    /// context is known asks nothing.
    /// </summary>
    public Task LocationChangedAsync(string relativeUri)
    {
        ArgumentNullException.ThrowIfNull(relativeUri);

        if (context is null || !LeadListLocation.IsList(relativeUri) || relativeUri == address)
        {
            return Task.CompletedTask;
        }

        return AdoptAsync(relativeUri);
    }

    /// <summary>Applies the edited filters and order from the first page; a refused reference asks nothing and keeps the address.</summary>
    public Task ApplyAsync() =>
        history.Filters.Apply()
            ? GoAsync(LeadListLocation.Applied(history.Filters), replace: false)
            : Task.CompletedTask;

    /// <summary>Drops every filter and the order, and opens the bare list address.</summary>
    public Task ClearAsync()
    {
        history.Filters.Clear();
        return GoAsync(LeadListLocation.Default, replace: false);
    }

    public Task NextAsync() =>
        history.HasNext
            ? GoAsync(Current with { Skip = Current.Skip + LeadHistory.PageSize }, replace: false)
            : Task.CompletedTask;

    public Task PreviousAsync() =>
        history.HasPrevious
            ? GoAsync(Current with { Skip = Math.Max(0, Current.Skip - LeadHistory.PageSize) }, replace: false)
            : Task.CompletedTask;

    /// <summary>Loads the list again from the first page, keeping the filters and the order.</summary>
    public Task RefreshAsync() => GoAsync(Current with { Skip = 0 }, replace: false);

    /// <summary>Asks for the same page again after a failure; the address stays.</summary>
    public Task RetryAsync() => LoadAsync(Current);

    public void Dispose() => generation++;

    // The address names an intent: the filters take it as applied, a non-canonical spelling is
    // replaced, and the list asks for it.
    private Task AdoptAsync(string relativeUri)
    {
        var location = LeadListLocation.Parse(relativeUri, out var canonical);

        var filters = history.Filters;
        filters.Status = location.Status;
        filters.Reference = location.Reference ?? string.Empty;
        filters.Sort.Order = location.Sort;
        filters.Apply();

        Current = location;
        address = location.ToRelativeUri();
        if (!canonical)
        {
            navigate(address, true);
        }

        return LoadAsync(location);
    }

    private Task GoAsync(LeadListLocation location, bool replace)
    {
        Current = location;
        var target = location.ToRelativeUri();

        // The address is set before the browser moves, so the location change it raises is
        // recognized as this one and asks nothing again.
        if (target != address)
        {
            address = target;
            navigate(target, replace);
        }

        return LoadAsync(location);
    }

    private async Task LoadAsync(LeadListLocation location)
    {
        var mine = ++generation;
        await history.LoadAppliedAsync(location.Skip);

        if (mine != generation
            || location.Skip == 0
            || history.Rows.Count > 0
            || history.State is LeadHistoryState.Loading or LeadHistoryState.Error)
        {
            return;
        }

        await GoAsync(location with { Skip = 0 }, replace: true);
    }
}
