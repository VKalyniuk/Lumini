namespace Kmg.Lumini.Platform.Web.Components;

/// <summary>
/// The state and rules of a lazily loaded tree: what is loaded, expanded, focused and selected.
/// Plain C#, so that every rule a <c>TreeView</c> shows can be tested without rendering it.
/// </summary>
/// <remarks>
/// <b>Selected</b> and <b>focused</b> are different things. Selected is "you are here", set by
/// <see cref="OpenAsync"/>, or by <see cref="Select"/> where the tree is a picker; focused is the
/// keyboard cursor. Moving the cursor never moves the selection.
/// </remarks>
public sealed class TreeModel<TItem>(ITreeSource<TItem> source)
    where TItem : class
{
    private readonly List<TreeNode<TItem>> _roots = [];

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
    /// no tree, and <see cref="Error"/> says so until the next call.
    /// </remarks>
    public async Task OpenAsync(string? revealKey, CancellationToken cancellationToken = default)
    {
        _roots.Clear();
        RootsHaveMore = false;
        Error = null;
        Focused = null;
        Selected = null;
        IsLoading = true;
        Notify();

        IReadOnlyList<TItem> path = [];
        if (revealKey is not null)
        {
            try
            {
                path = await source.PathAsync(revealKey, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                path = [];
            }
        }

        try
        {
            var page = await source.ChildrenAsync(null, 0, path.Count > 0 ? path[0] : null, cancellationToken);
            Append(_roots, null, page.Items);
            RootsHaveMore = page.HasMore;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Error = exception;
            IsLoading = false;
            Notify();
            return;
        }

        var target = await RevealAsync(path, cancellationToken);

        Selected = target;
        Focused = target ?? _roots.FirstOrDefault();
        IsLoading = false;
        Notify();
    }

    /// <summary>
    /// Shows a node's children, loading their first page the first time. A leaf, or a node whose
    /// children are loading, is left as it is. A failure leaves the node collapsed with its
    /// <see cref="TreeNode{TItem}.Error"/> set; asking again retries.
    /// </summary>
    public async Task ExpandAsync(TreeNode<TItem> node, CancellationToken cancellationToken = default)
    {
        await ExpandAsync(node, include: null, cancellationToken);
        Notify();
    }

    /// <summary>Hides a node's children and keeps them loaded. A cursor inside them moves up to the node.</summary>
    public void Collapse(TreeNode<TItem> node)
    {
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
    /// pages cannot appear twice.
    /// </summary>
    public async Task LoadMoreAsync(TreeNode<TItem>? node, CancellationToken cancellationToken = default)
    {
        var siblings = node is null ? _roots : node.MutableChildren;

        try
        {
            if (node is not null)
            {
                node.IsLoading = true;
                node.Error = null;
            }

            var page = await source.ChildrenAsync(node?.Item, siblings.Count, null, cancellationToken);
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
        catch (Exception exception) when (exception is not OperationCanceledException)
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
        finally
        {
            if (node is not null)
            {
                node.IsLoading = false;
            }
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
        if (Selected == node && Focused == node)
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
        if (Focused == node)
        {
            return;
        }

        Focused = node;
        Notify();
    }

    // Walks the path down from the roots, expanding each step with the next one as its include.
    // Returns the last node of the path, or null when the path is empty or leaves what was loaded.
    private async Task<TreeNode<TItem>?> RevealAsync(IReadOnlyList<TItem> path, CancellationToken cancellationToken)
    {
        if (path.Count == 0)
        {
            return null;
        }

        var node = Find(_roots, path[0]);
        for (var step = 1; node is not null && step < path.Count; step++)
        {
            await ExpandAsync(node, path[step], cancellationToken);
            node = node.IsExpanded ? Find(node.Children, path[step]) : null;
        }

        return node;
    }

    private async Task ExpandAsync(TreeNode<TItem> node, TItem? include, CancellationToken cancellationToken)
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
            var page = await source.ChildrenAsync(node.Item, 0, include, cancellationToken);
            Append(node.MutableChildren, node, page.Items);
            node.HasMore = page.HasMore;
            node.IsLoaded = true;
            node.IsExpanded = true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            node.Error = exception;
            node.IsExpanded = false;
        }
        finally
        {
            node.IsLoading = false;
        }
    }

    private void Append(List<TreeNode<TItem>> siblings, TreeNode<TItem>? parent, IEnumerable<TItem> items)
    {
        var loaded = siblings.Select(sibling => sibling.Key).ToHashSet(StringComparer.Ordinal);

        foreach (var item in items)
        {
            var key = source.KeyOf(item);
            if (loaded.Add(key))
            {
                siblings.Add(new TreeNode<TItem>(item, key, source.HasChildren(item), parent));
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
}
