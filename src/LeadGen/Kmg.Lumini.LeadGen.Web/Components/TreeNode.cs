namespace Kmg.Lumini.LeadGen.Web.Components;

/// <summary>
/// One node of a <see cref="TreeModel{TItem}"/>: an item, where it sits, and what of it is loaded
/// and shown. Changed only by its model.
/// </summary>
public sealed class TreeNode<TItem>
    where TItem : class
{
    private readonly List<TreeNode<TItem>> _children = [];

    internal TreeNode(TItem item, string key, bool hasChildren, TreeNode<TItem>? parent, int generation)
    {
        Item = item;
        Key = key;
        HasChildren = hasChildren;
        Parent = parent;
        Depth = parent is null ? 0 : parent.Depth + 1;
        Generation = generation;
    }

    public TItem Item { get; }

    public string Key { get; }

    public TreeNode<TItem>? Parent { get; }

    /// <summary>0 for a root.</summary>
    public int Depth { get; }

    public bool HasChildren { get; }

    public IReadOnlyList<TreeNode<TItem>> Children => _children;

    /// <summary>Whether the first page of children has been loaded; collapsing keeps them.</summary>
    public bool IsLoaded { get; internal set; }

    public bool IsExpanded { get; internal set; }

    /// <summary>Whether more children follow the ones loaded.</summary>
    public bool HasMore { get; internal set; }

    public bool IsLoading { get; internal set; }

    /// <summary>Why the children last failed to load, or <c>null</c>.</summary>
    public Exception? Error { get; internal set; }

    internal List<TreeNode<TItem>> MutableChildren => _children;

    /// <summary>The opening of its model the node was loaded in; a node of an earlier one is inert.</summary>
    internal int Generation { get; }
}
