using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Components;

/// <summary>A node of the fake tree: its key is its name.</summary>
internal sealed record Item(string Key, bool HasChildren = false);

/// <summary>
/// An in-memory tree that pages like the service does - a prefix from skip, extended to reach an
/// included item - and records what it was asked.
/// </summary>
internal sealed class FakeTreeSource : ITreeSource<Item>
{
    private const string Root = "";

    private readonly Dictionary<string, List<Item>> _children = new();

    public int PageSize { get; init; } = 50;

    /// <summary>Parents whose children fail to load, the roots included as <c>""</c>.</summary>
    public HashSet<string> Failing { get; } = [];

    public bool PathFails { get; set; }

    /// <summary>Every children request: the parent (<c>""</c> for the roots), the skip and the include.</summary>
    public List<(string Parent, int Skip, string? Include)> Asked { get; } = [];

    /// <summary>Declares a parent's children; <c>""</c> declares the roots.</summary>
    public FakeTreeSource With(string parent, params Item[] children)
    {
        _children[parent] = [.. children];
        return this;
    }

    /// <summary>Adds a child in front of the others, as if it had been created meanwhile.</summary>
    public void Prepend(string parent, Item child) => _children[parent].Insert(0, child);

    public string KeyOf(Item item) => item.Key;

    public bool HasChildren(Item item) => item.HasChildren;

    public Task<TreePage<Item>> ChildrenAsync(Item? parent, int skip, Item? include, CancellationToken cancellationToken)
    {
        var key = parent?.Key ?? Root;
        Asked.Add((key, skip, include?.Key));

        if (Failing.Contains(key))
        {
            throw new InvalidOperationException($"Children of '{key}' failed to load.");
        }

        var all = _children.GetValueOrDefault(key) ?? [];
        var take = PageSize;
        if (include is not null && all.FindIndex(child => child.Key == include.Key) is var position and >= 0)
        {
            take = Math.Max(take, position - skip + 1);
        }

        var page = all.Skip(skip).Take(take).ToList();
        return Task.FromResult(new TreePage<Item>(page, skip + page.Count < all.Count));
    }

    public Task<IReadOnlyList<Item>> PathAsync(string key, CancellationToken cancellationToken)
    {
        if (PathFails)
        {
            throw new InvalidOperationException("The path failed to load.");
        }

        var path = new List<Item>();
        for (var current = key; current != Root;)
        {
            var parent = _children.First(entry => entry.Value.Any(child => child.Key == current));
            path.Insert(0, parent.Value.Single(child => child.Key == current));
            current = parent.Key;
        }

        return Task.FromResult<IReadOnlyList<Item>>(path);
    }
}
