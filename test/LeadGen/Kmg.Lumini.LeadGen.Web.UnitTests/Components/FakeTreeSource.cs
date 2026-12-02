using Kmg.Lumini.LeadGen.Web.Components;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Components;

/// <summary>A node of the fake tree: its key is its name.</summary>
internal sealed record Item(string Key, bool HasChildren = false);

/// <summary>
/// An in-memory tree that pages like the service does - a prefix from skip, extended to reach an
/// included item - and records what it was asked. While <see cref="Holding"/>, it answers only
/// when a test releases the request, and never looks at the cancellation token, as a source that
/// ignores cancellation would.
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

    /// <summary>Whether the requests asked from now on wait in <see cref="Held"/> until released.</summary>
    public bool Holding { get; set; }

    /// <summary>The requests asked while holding and not yet released, oldest first.</summary>
    public List<HeldRequest> Held { get; } = [];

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
        return Answer(key, () => Page(key, skip, include));
    }

    public Task<IReadOnlyList<Item>> PathAsync(string key, CancellationToken cancellationToken) =>
        Answer<IReadOnlyList<Item>>(HeldRequest.Path, () => Path(key));

    /// <summary>
    /// The oldest held request for <paramref name="name"/> - a parent's key, <c>""</c> for the
    /// roots, <see cref="HeldRequest.Path"/> for the path - once it has been asked; a request asked
    /// after an await may not have been asked yet when the test gets here.
    /// </summary>
    public async Task<HeldRequest> NextAsync(string name)
    {
        for (var attempt = 0; attempt < 1000; attempt++)
        {
            if (Held.FirstOrDefault(request => request.Name == name) is { } request)
            {
                return request;
            }

            await Task.Yield();
        }

        throw new InvalidOperationException($"No request for '{name}' was asked.");
    }

    /// <summary>Releases every held request, oldest first, each with its normal answer.</summary>
    public void ReleaseAll()
    {
        while (Held.Count > 0)
        {
            Held[0].Release();
        }
    }

    private Task<T> Answer<T>(string name, Func<T> answer)
    {
        if (!Holding)
        {
            return Task.FromResult(answer());
        }

        var pending = new TaskCompletionSource<T>();
        HeldRequest? request = null;
        request = new HeldRequest(
            name,
            release: () =>
            {
                Held.Remove(request!);
                try
                {
                    pending.SetResult(answer());
                }
                catch (InvalidOperationException exception)
                {
                    pending.SetException(exception);
                }
            },
            fail: exception =>
            {
                Held.Remove(request!);
                pending.SetException(exception);
            });
        Held.Add(request);
        return pending.Task;
    }

    private TreePage<Item> Page(string key, int skip, Item? include)
    {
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
        return new TreePage<Item>(page, skip + page.Count < all.Count);
    }

    private List<Item> Path(string key)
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

        return path;
    }
}

/// <summary>A request a holding <see cref="FakeTreeSource"/> answers only when told to.</summary>
internal sealed class HeldRequest(string name, Action release, Action<Exception> fail)
{
    /// <summary>The name of a path request.</summary>
    public const string Path = "path";

    /// <summary>The parent's key, <c>""</c> for the roots, or <see cref="Path"/>.</summary>
    public string Name { get; } = name;

    /// <summary>Answers as the source would have, failing for a parent in <c>Failing</c>.</summary>
    public void Release() => release();

    public void Fail(Exception exception) => fail(exception);
}
