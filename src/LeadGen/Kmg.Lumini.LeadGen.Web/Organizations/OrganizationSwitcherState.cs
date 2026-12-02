using Kmg.Lumini.Access.Sdk;
using Kmg.Lumini.Access.Sdk.Organizations;
using Kmg.Lumini.LeadGen.Web.Auth;
using Kmg.Lumini.LeadGen.Web.Components;

namespace Kmg.Lumini.LeadGen.Web.Organizations;

/// <summary>
/// One switch asked for from the picker: the opening and the term it was chosen in, and where to.
/// </summary>
public sealed record OrganizationSwitchAttempt(int OpeningRevision, int TermRevision, Guid OrganizationId);

/// <summary>
/// The organization picker's lifetime, without a timer or the browser: what one opening owns, which
/// term is current, and whether a choice or the answer to a switch still belongs to what is shown.
/// </summary>
/// <remarks>
/// <para>
/// Every <see cref="OpenAsync"/> builds a new tree and a new search, owned by that opening alone.
/// <see cref="Close"/> - and <see cref="Dispose"/> - cancels what the opening still reads, detaches
/// from its tree and search and drops them, so a late answer of an old opening reaches nobody.
/// </para>
/// <para>
/// An opening and a term are numbered. A choice, a search and a switch's answer carry the numbers
/// they were made under, and count only while those are still the current ones: a hit of a term the
/// user has typed past cannot be chosen, and a refusal cannot speak in a newer opening. A switch the
/// service accepted is the exception - the session moved, so it reloads whatever is open now.
/// </para>
/// </remarks>
public sealed class OrganizationSwitcherState(IUserApi users) : IDisposable
{
    private CancellationTokenSource? _opening;
    private string _term = string.Empty;
    private bool _disposed;

    /// <summary>The tree of the current opening, or <c>null</c> while closed.</summary>
    public TreeModel<OrganizationNodeDto>? Tree { get; private set; }

    /// <summary>The search of the current opening, or <c>null</c> while closed.</summary>
    public OrganizationSearch? Search { get; private set; }

    public bool IsOpen { get; private set; }

    /// <summary>The number of the current opening; every open and every close changes it.</summary>
    public int OpeningRevision { get; private set; }

    /// <summary>The number of the current term; every term, open and close changes it.</summary>
    public int Revision { get; private set; }

    /// <summary>The active organization the current opening was made for.</summary>
    public Guid? ActiveOrganizationId { get; private set; }

    /// <summary>Raised whenever anything shown changed, so a view can render again.</summary>
    public event Action? Changed;

    /// <summary>
    /// Opens afresh, ending any opening before it, and loads the tree on the path to
    /// <paramref name="activeOrganizationId"/>.
    /// </summary>
    public Task OpenAsync(Guid? activeOrganizationId, CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return Task.CompletedTask;
        }

        End();

        OpeningRevision++;
        Revision++;
        _opening = new CancellationTokenSource();
        _term = string.Empty;
        ActiveOrganizationId = activeOrganizationId;
        IsOpen = true;

        Search = new OrganizationSearch(users);
        Search.Changed += OnPartChanged;
        Tree = new TreeModel<OrganizationNodeDto>(new ReachableOrganizationTreeSource(users));
        Tree.Changed += OnPartChanged;

        Notify();

        return LoadTreeAsync(Tree, activeOrganizationId, _opening.Token, cancellationToken);
    }

    /// <summary>
    /// Takes a new term and returns its number. Whatever was found for the term before is dropped
    /// at once; a blank term goes back to the tree. Nothing is sent until <see cref="SearchAsync"/>.
    /// </summary>
    public int UpdateTerm(string? term)
    {
        Revision++;
        _term = term ?? string.Empty;

        if (IsOpen && Search is { } search)
        {
            if (string.IsNullOrWhiteSpace(_term))
            {
                search.Clear();
            }
            else
            {
                search.Hold(_term);
            }
        }

        return Revision;
    }

    /// <summary>Whether <paramref name="revision"/> is still the term of an open picker.</summary>
    public bool IsCurrent(int revision) => IsOpen && !_disposed && revision == Revision;

    /// <summary>
    /// Sends the term numbered <paramref name="revision"/>, if it is still the current term of an
    /// open picker; an obsolete one sends nothing. Cancelled when the opening ends.
    /// </summary>
    public async Task SearchAsync(int revision, CancellationToken cancellationToken = default)
    {
        if (!IsCurrent(revision) || Search is not { } search || _opening is null)
        {
            return;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _opening.Token);
        await search.SearchAsync(_term, linked.Token);
    }

    /// <summary>
    /// Decides whether a choice still stands: made in the current opening, for the current term,
    /// while switching is allowed, of an organization the picker shows now - one of the current
    /// hits or of the loaded tree. Returns the switch to ask for, or <c>null</c> to ask for none.
    /// </summary>
    public OrganizationSwitchAttempt? TryChoose(int openingRevision, int termRevision, Guid organizationId, bool eligible)
    {
        if (!eligible || !IsOpen || _disposed || openingRevision != OpeningRevision || termRevision != Revision)
        {
            return null;
        }

        var shown = Search?.Hits.Any(hit => hit.Id == organizationId) == true
            || (Tree is { } tree && Loaded(tree.Roots).Any(node => node.Item.Id == organizationId));

        return shown ? new OrganizationSwitchAttempt(openingRevision, termRevision, organizationId) : null;
    }

    /// <summary>
    /// What follows the answer to <paramref name="attempt"/>. A switch that moved the session always
    /// reloads, open or not. A refusal is followed up only in the opening it was asked from; in a
    /// closed or newer one it is ignored (<c>null</c>), so nothing is shown or closed there.
    /// </summary>
    public SwitchFollowUp? CompleteSwitch(OrganizationSwitchAttempt attempt, SwitchResult result)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        ArgumentNullException.ThrowIfNull(result);

        if (result.Moved)
        {
            return SwitchFollowUp.Reload;
        }

        return IsOpen && !_disposed && attempt.OpeningRevision == OpeningRevision
            ? OrganizationNavigation.AfterSwitch(result)
            : null;
    }

    /// <summary>Ends the opening: its reads are cancelled, its tree and search dropped.</summary>
    public void Close()
    {
        if (!IsOpen && Tree is null && Search is null)
        {
            return;
        }

        End();
        OpeningRevision++;
        Revision++;
        Notify();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Close();
        _disposed = true;
    }

    private static async Task LoadTreeAsync(
        TreeModel<OrganizationNodeDto> tree,
        Guid? activeOrganizationId,
        CancellationToken opening,
        CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, opening);
        await tree.OpenAsync(activeOrganizationId?.ToString("D"), linked.Token);
    }

    // Detaches first, so that the tree and search say nothing more to anyone while they are dropped.
    private void End()
    {
        var opening = _opening;
        _opening = null;

        if (Tree is { } tree)
        {
            tree.Changed -= OnPartChanged;
            tree.Invalidate();
        }

        if (Search is { } search)
        {
            search.Changed -= OnPartChanged;
            search.Clear();
        }

        Tree = null;
        Search = null;
        IsOpen = false;
        _term = string.Empty;
        ActiveOrganizationId = null;

        if (opening is not null)
        {
            opening.Cancel();
            opening.Dispose();
        }
    }

    private static IEnumerable<TreeNode<OrganizationNodeDto>> Loaded(IEnumerable<TreeNode<OrganizationNodeDto>> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;

            foreach (var child in Loaded(node.Children))
            {
                yield return child;
            }
        }
    }

    private void OnPartChanged() => Notify();

    private void Notify() => Changed?.Invoke();
}
