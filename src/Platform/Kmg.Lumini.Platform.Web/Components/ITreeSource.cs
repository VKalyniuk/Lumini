namespace Kmg.Lumini.Platform.Web.Components;

/// <summary>
/// Where a <see cref="TreeModel{TItem}"/> gets its nodes. Knows the items; knows nothing about
/// what is expanded, focused or selected.
/// </summary>
/// <remarks>A source signals a failure by throwing; the model decides what the failure shows.</remarks>
public interface ITreeSource<TItem>
    where TItem : class
{
    /// <summary>The identity of an item: what selection, focus and the no-duplicates rule compare.</summary>
    string KeyOf(TItem item);

    /// <summary>Whether the item has children, known before any of them is loaded.</summary>
    bool HasChildren(TItem item);

    /// <summary>
    /// One page of <paramref name="parent"/>'s children - of the roots, for no parent - starting
    /// at <paramref name="skip"/>. When <paramref name="include"/> is among them, the page reaches
    /// down to it however far that is.
    /// </summary>
    Task<TreePage<TItem>> ChildrenAsync(TItem? parent, int skip, TItem? include, CancellationToken cancellationToken);

    /// <summary>The items from a root down to the one with <paramref name="key"/>, top-down.</summary>
    Task<IReadOnlyList<TItem>> PathAsync(string key, CancellationToken cancellationToken);
}

/// <summary>One page of children, and whether more follow it.</summary>
public sealed record TreePage<TItem>(IReadOnlyList<TItem> Items, bool HasMore);
