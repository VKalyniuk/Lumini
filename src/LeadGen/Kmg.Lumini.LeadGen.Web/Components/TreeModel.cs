namespace Kmg.Lumini.LeadGen.Web.Components;

/// <summary>
/// The state and rules of a lazily loaded tree: what is loaded, expanded, focused and selected.
/// Plain C#, so that every rule a <c>TreeView</c> shows can be tested without rendering it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Selected</b> and <b>focused</b> are different things. Selected is "you are here", set by
/// <see cref="OpenAsync"/>, or by <see cref="Select"/> where the tree is a picker; focused is the
/// keyboard cursor. Moving the cursor never moves the selection.
/// </para>
/// <para>
/// Every <see cref="OpenAsync"/> and <see cref="Invalidate"/> starts a new generation and cancels
/// every request of the one before. Only the current generation changes anything after an await,
/// whether or not its source honours cancellation: a late answer of an earlier one is dropped,
/// and a node of an earlier one can no longer be expanded, paged, focused or selected.
/// </para>
/// </remarks>
public sealed class TreeModel<TItem>(ITreeSource<TItem> source)
    where TItem : class
{
    private readonly List<TreeNode<TItem>> _roots = [];

    private int _generation;
    private CancellationTokenSource _lifetime = new();
    private bool _rootsPageLoading;

    public IReadOnlyList<TreeNode<TItem>> Roots => _roots;

    /// <summary>Whether more roots follow the ones loaded.</summary>
    public bool RootsHaveMore { get; private set; }

    /// <summary>Why the roots failed to load, or <c>null</c>. Nothing else is shown while it is set.</summary>
    public Exception? Error { get; private set; }

    public bool IsLoading { get; private set; }

    public TreeNode<TItem>? Focused { get; private set; }

    public TreeNode<TItem>? Selected { get; private set; }

    /// <summary>Raised whenever anything shown changed, so a view can render again.</summary>
    public event Action? Changed;

    /// <summary>Raised when the focused item is chosen with Enter.</summary>
    public event Action<TItem>? Chosen;

    /// <summary>Every node a reader can see, top-down: the roots, and the children of every expanded node.</summary>
    public IReadOnlyList<TreeNode<TItem>> Visible => VisibleList();

    /// <summary>
    /// Loads the roots and, when <paramref name="revealKey"/> is given, expands the path to it
    /// and selects and focuses it. Each level of the path is asked to include the next step, so
    /// a step that sorts beyond the first page is still found.
    /// </summary>
    /// <remarks>
    /// When the path cannot be had, the roots are still shown, with nothing selected and the first
    /// one focused: the tree is useful without the reveal. When the roots cannot be had, there is
    /// no tree, and <see cref="Error"/> says so until the next call. A cancelled opening ends
    /// quietly with no tree and no error, so that the next call starts from nothing.
    /// </remarks>
    public async Task OpenAsync(string? revealKey, CancellationToken cancellationToken = default)
    {
        Restart(loading: true);

        using var operation = Begin(cancellationToken);

        try
        {
            IReadOnlyList<TItem> path = [];
            if (revealKey is not null)
            {
                try
                {
                    path = await operation.AwaitAsync(source.PathAsync(revealKey, operation.Token));
                }
                catch (Exception) when (!operation.IsCancelled)
                {
                    path = [];
                }
            }

            try
            {
                var page = await operation.AwaitAsync(
                    source.ChildrenAsync(null, 0, path.Count > 0 ? path[0] : null, operation.Token));
                Append(_roots, null, page.Items);
                RootsHaveMore = page.HasMore;
            }
            catch (Exception exception) when (!operation.IsCancelled)
            {
                Error = exception;
                IsLoading = false;
                Notify();
                return;
            }

            var target = await RevealAsync(path, operation);

            Selected = target;
            Focused = target ?? _roots.FirstOrDefault();
            IsLoading = false;
            Notify();
        }
        catch (Exception) when (operation.IsCancelled)
        {
            if (!operation.IsCurrent)
            {
                return;
            }

            Clear();
            Notify();
        }
    }

    /// <summary>
    /// Drops the tree and every request still running for it, as if it had never been opened.
    /// <see cref="OpenAsync"/> opens it again.
    /// </summary>
    public void Invalidate() => Restart(loading: false);

    /// <summary>
    /// Shows a node's children, loading their first page the first time. A leaf, or a node whose
    /// children are loading, is left as it is. A failure leaves the node collapsed with its
    /// <see cref="TreeNode{TItem}.Error"/> set; asking again retries.
    /// </summary>
    public async Task ExpandAsync(TreeNode<TItem> node, CancellationToken cancellationToken = default)
    {
        if (!Owns(node))
        {
            return;
        }

        using var operation = Begin(cancellationToken);

        try
        {
            await ExpandAsync(node, include: null, operation);
        }
        catch (Exception) when (operation.IsCancelled)
        {
            if (!operation.IsCurrent)
            {
                return;
            }
        }

        Notify();
    }

    /// <summary>Hides a node's children and keeps them loaded. A cursor inside them moves up to the node.</summary>
    public void Collapse(TreeNode<TItem> node)
    {
        if (!Owns(node))
        {
            return;
        }

        node.IsExpanded = false;

        if (Focused is not null && IsBelow(Focused, node))
        {
            Focused = node;
        }

        Notify();
    }

    /// <summary>
    /// Loads the next page of a node's children, or of the roots for no node, from the number
    /// already loaded. A node already loaded is not added again, so a sibling created between two
    /// pages cannot appear twice. While a parent's children are loading, asking again asks nothing.
    /// </summary>
    public async Task LoadMoreAsync(TreeNode<TItem>? node, CancellationToken cancellationToken = default)
    {
        if (node is null ? IsLoading || _rootsPageLoading : !Owns(node) || node.IsLoading)
        {
            return;
        }

        var siblings = node is null ? _roots : node.MutableChildren;
        using var operation = Begin(cancellationToken);

        if (node is null)
        {
            _rootsPageLoading = true;
        }
        else
        {
            node.IsLoading = true;
            node.Error = null;
        }

        try
        {
            var page = await operation.AwaitAsync(source.ChildrenAsync(node?.Item, siblings.Count, null, operation.Token));
            Append(siblings, node, page.Items);

            if (node is null)
            {
                RootsHaveMore = page.HasMore;
            }
            else
            {
                node.HasMore = page.HasMore;
            }
        }
        catch (Exception) when (operation.IsCancelled)
        {
            if (!operation.IsCurrent)
            {
                return;
            }
        }
        catch (Exception exception) when (!operation.IsCancelled)
        {
            if (node is null)
            {
                Error = exception;
            }
            else
            {
                node.Error = exception;
            }
        }

        if (node is null)
        {
            _rootsPageLoading = false;
        }
        else
        {
            node.IsLoading = false;
        }

        Notify();
    }

    /// <summary>
    /// Applies one key of the WAI-ARIA tree pattern, by its DOM <c>KeyboardEvent.key</c> name:
    /// the arrows, Home, End and Enter. Esc belongs to whatever holds the tree. Returns whether
    /// the key is one of the tree's, so the caller knows whether the browser's own action for it
    /// should be suppressed - which is decided by the key, not by whether the cursor moved.
    /// </summary>
    public async Task<bool> HandleKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        if (Focused is not { } focused)
        {
            return false;
        }

        var visible = VisibleList();
        var index = visible.IndexOf(focused);

        switch (key)
        {
            case "ArrowDown":
                Focus(visible[Math.Min(index + 1, visible.Count - 1)]);
                return true;

            case "ArrowUp":
                Focus(visible[Math.Max(index - 1, 0)]);
                return true;

            case "ArrowRight":
                if (focused.HasChildren && !focused.IsExpanded)
                {
                    await ExpandAsync(focused, cancellationToken);
                }
                else if (focused.IsExpanded && focused.Children.Count > 0)
                {
                    Focus(focused.Children[0]);
                }

                return true;

            case "ArrowLeft":
                if (focused.IsExpanded)
                {
                    Collapse(focused);
                }
                else if (focused.Parent is { } parent)
                {
                    Focus(parent);
                }

                return true;

            case "Home":
                Focus(visible[0]);
                return true;

            case "End":
                Focus(visible[^1]);
                return true;

            case "Enter":
                Chosen?.Invoke(focused.Item);
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// Makes a node the selection and puts the cursor on it, for a tree used to pick an item:
    /// what was chosen is what is shown as chosen.
    /// </summary>
    public void Select(TreeNode<TItem> node)
    {
        if (!Owns(node) || (Selected == node && Focused == node))
        {
            return;
        }

        Selected = node;
        Focused = node;
        Notify();
    }

    /// <summary>Moves the keyboard cursor, as a click on a node does. The selection stays where it is.</summary>
    public void Focus(TreeNode<TItem> node)
    {
        if (!Owns(node) || Focused == node)
        {
            return;
        }

        Focused = node;
        Notify();
    }

    // Walks the path down from the roots, expanding each step with the next one as its include.
    // Returns the last node of the path, or null when the path is empty or leaves what was loaded.
    private async Task<TreeNode<TItem>?> RevealAsync(IReadOnlyList<TItem> path, Operation operation)
    {
        if (path.Count == 0)
        {
            return null;
        }

        var node = Find(_roots, path[0]);
        for (var step = 1; node is not null && step < path.Count; step++)
        {
            await ExpandAsync(node, path[step], operation);
            node = node.IsExpanded ? Find(node.Children, path[step]) : null;
        }

        return node;
    }

    // A cancellation propagates to the caller, which decides what it ends; the node's loading
    // flag is released first when the cancellation is the caller's own.
    private async Task ExpandAsync(TreeNode<TItem> node, TItem? include, Operation operation)
    {
        if (!node.HasChildren || node.IsLoading)
        {
            return;
        }

        if (node.IsLoaded)
        {
            node.IsExpanded = true;
            return;
        }

        node.IsLoading = true;
        node.Error = null;

        try
        {
            var page = await operation.AwaitAsync(source.ChildrenAsync(node.Item, 0, include, operation.Token));
            Append(node.MutableChildren, node, page.Items);
            node.HasMore = page.HasMore;
            node.IsLoaded = true;
            node.IsExpanded = true;
        }
        catch (Exception exception) when (!operation.IsCancelled)
        {
            node.Error = exception;
            node.IsExpanded = false;
        }
        finally
        {
            if (operation.IsCurrent)
            {
                node.IsLoading = false;
            }
        }
    }

    // Ends the current generation with no tree: everything still running for it is cancelled,
    // and is inert when it comes back. The cancellation comes after the new state is in place,
    // so whatever resumes on it already sees that state.
    private void Restart(bool loading)
    {
        _generation++;
        var ended = _lifetime;
        _lifetime = new CancellationTokenSource();

        Clear();
        IsLoading = loading;

        ended.Cancel();
        ended.Dispose();
        Notify();
    }

    private void Clear()
    {
        _roots.Clear();
        RootsHaveMore = false;
        Error = null;
        Focused = null;
        Selected = null;
        IsLoading = false;
        _rootsPageLoading = false;
    }

    private Operation Begin(CancellationToken cancellationToken) =>
        new(this, _generation, CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token));

    private bool Owns(TreeNode<TItem> node) => node.Generation == _generation;

    private void Append(List<TreeNode<TItem>> siblings, TreeNode<TItem>? parent, IEnumerable<TItem> items)
    {
        var loaded = siblings.Select(sibling => sibling.Key).ToHashSet(StringComparer.Ordinal);

        foreach (var item in items)
        {
            var key = source.KeyOf(item);
            if (loaded.Add(key))
            {
                siblings.Add(new TreeNode<TItem>(item, key, source.HasChildren(item), parent, _generation));
            }
        }
    }

    private TreeNode<TItem>? Find(IEnumerable<TreeNode<TItem>> nodes, TItem item)
    {
        var key = source.KeyOf(item);
        return nodes.FirstOrDefault(node => node.Key == key);
    }

    private static bool IsBelow(TreeNode<TItem> node, TreeNode<TItem> ancestor)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (current == ancestor)
            {
                return true;
            }
        }

        return false;
    }

    private List<TreeNode<TItem>> VisibleList()
    {
        var visible = new List<TreeNode<TItem>>();
        AddVisible(_roots, visible);
        return visible;
    }

    private static void AddVisible(IEnumerable<TreeNode<TItem>> nodes, List<TreeNode<TItem>> visible)
    {
        foreach (var node in nodes)
        {
            visible.Add(node);
            if (node.IsExpanded)
            {
                AddVisible(node.Children, visible);
            }
        }
    }

    private void Notify() => Changed?.Invoke();

    // One request of one generation, cancelled by its caller or by the end of the generation.
    // A source that ignores the token is not waited for: the await ends when the token does.
    private sealed class Operation(TreeModel<TItem> model, int generation, CancellationTokenSource cancellation)
        : IDisposable
    {
        public CancellationToken Token => cancellation.Token;

        public bool IsCurrent => generation == model._generation;

        // Anything thrown while the operation is not cancelled is a failure of the source, a source's
        // own timeout included; anything thrown after it is the end of the operation.
        public bool IsCancelled => cancellation.IsCancellationRequested;

        public async Task<T> AwaitAsync<T>(Task<T> request)
        {
            var result = await request.WaitAsync(Token);
            Token.ThrowIfCancellationRequested();
            return result;
        }

        public void Dispose() => cancellation.Dispose();
    }
}
