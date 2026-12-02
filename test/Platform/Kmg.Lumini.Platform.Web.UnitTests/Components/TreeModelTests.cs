using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Components;

// The rules of the switcher's tree, without rendering it: children load lazily and once, opening
// reveals only the path to where the user stands, and a failure costs only the part that failed.
public class TreeModelTests
{
    // A and B are roots. A holds A1 and A2; A1 holds A11. B holds B1.
    private static FakeTreeSource Source() => new FakeTreeSource()
        .With("", new Item("A", HasChildren: true), new Item("B", HasChildren: true))
        .With("A", new Item("A1", HasChildren: true), new Item("A2"))
        .With("A1", new Item("A11"))
        .With("B", new Item("B1"));

    private static async Task<TreeModel<Item>> Opened(FakeTreeSource source, string? reveal = null)
    {
        var model = new TreeModel<Item>(source);
        await model.OpenAsync(reveal, TestContext.Current.CancellationToken);
        return model;
    }

    private static TreeNode<Item> Node(TreeModel<Item> model, string key) =>
        model.Visible.Single(node => node.Key == key);

    private static string[] Keys(IEnumerable<TreeNode<Item>> nodes) => nodes.Select(node => node.Key).ToArray();

    [Fact]
    public async Task TreeModel_OpenAsync_WithNothingToReveal_ShowsTheRootsCollapsed()
    {
        var model = await Opened(Source());

        Keys(model.Visible).ShouldBe(["A", "B"]);
        model.Roots.ShouldAllBe(root => !root.IsExpanded);
        model.Selected.ShouldBeNull();
    }

    [Fact]
    public async Task TreeModel_ExpandAsync_LoadsTheChildrenOnce()
    {
        var source = Source();
        var model = await Opened(source);
        var a = Node(model, "A");

        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        model.Collapse(a);
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);

        Keys(model.Visible).ShouldBe(["A", "A1", "A2", "B"]);
        source.Asked.Count(asked => asked.Parent == "A").ShouldBe(1);
    }

    [Fact]
    public async Task TreeModel_ExpandAsync_OnALeaf_AsksNothing()
    {
        var source = Source();
        var model = await Opened(source);
        await model.ExpandAsync(Node(model, "A"), TestContext.Current.CancellationToken);

        await model.ExpandAsync(Node(model, "A2"), TestContext.Current.CancellationToken);

        source.Asked.ShouldNotContain(asked => asked.Parent == "A2");
        Node(model, "A2").IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public async Task TreeModel_ExpandAsync_WhenLoadingFails_StaysCollapsedWithAnError()
    {
        var source = Source();
        source.Failing.Add("A");
        var model = await Opened(source);

        await model.ExpandAsync(Node(model, "A"), TestContext.Current.CancellationToken);

        Node(model, "A").IsExpanded.ShouldBeFalse();
        Node(model, "A").Error.ShouldNotBeNull();
    }

    [Fact]
    public async Task TreeModel_ExpandAsync_AfterAFailure_Retries()
    {
        var source = Source();
        source.Failing.Add("A");
        var model = await Opened(source);
        await model.ExpandAsync(Node(model, "A"), TestContext.Current.CancellationToken);
        source.Failing.Clear();

        await model.ExpandAsync(Node(model, "A"), TestContext.Current.CancellationToken);

        Node(model, "A").IsExpanded.ShouldBeTrue();
        Node(model, "A").Error.ShouldBeNull();
        Keys(model.Visible).ShouldBe(["A", "A1", "A2", "B"]);
    }

    [Fact]
    public async Task TreeModel_Collapse_HidesTheDescendantsAndKeepsThemLoaded()
    {
        var model = await Opened(Source(), reveal: "A11");
        var a = Node(model, "A");

        model.Collapse(a);

        Keys(model.Visible).ShouldBe(["A", "B"]);
        a.Children.Select(child => child.Key).ShouldBe(["A1", "A2"]);
        a.IsLoaded.ShouldBeTrue();
    }

    [Fact]
    public async Task TreeModel_HasMore_WhenChildrenExceedAPage_IsTrue()
    {
        var model = await Opened(Paged(1));
        await model.ExpandAsync(Node(model, "A"), TestContext.Current.CancellationToken);

        Node(model, "A").HasMore.ShouldBeTrue();
        model.RootsHaveMore.ShouldBeTrue();
    }

    [Fact]
    public async Task TreeModel_LoadMoreAsync_AppendsTheNextPage()
    {
        var source = Paged(1);
        var model = await Opened(source);
        var a = Node(model, "A");
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);

        await model.LoadMoreAsync(a, TestContext.Current.CancellationToken);

        a.Children.Select(child => child.Key).ShouldBe(["A1", "A2"]);
        a.HasMore.ShouldBeFalse();
        source.Asked.Last().ShouldBe(("A", 1, (string?)null));
    }

    [Fact]
    public async Task TreeModel_LoadMoreAsync_SkipsNodesAlreadyLoaded()
    {
        // A0 is created in front of A1 between the two pages, which pushes A1 onto the second one.
        var source = Paged(1);
        var model = await Opened(source);
        var a = Node(model, "A");
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        source.Prepend("A", new Item("A0"));

        await model.LoadMoreAsync(a, TestContext.Current.CancellationToken);

        a.Children.Select(child => child.Key).ShouldBe(["A1"]);
    }

    [Fact]
    public async Task TreeModel_OpenAsync_ExpandsEveryAncestorAndSelectsAndFocusesTheTarget()
    {
        var model = await Opened(Source(), reveal: "A11");

        Keys(model.Visible).ShouldBe(["A", "A1", "A11", "A2", "B"]);
        model.Selected!.Key.ShouldBe("A11");
        model.Focused!.Key.ShouldBe("A11");
    }

    [Fact]
    public async Task TreeModel_OpenAsync_LeavesOtherBranchesCollapsed()
    {
        var source = Source();
        var model = await Opened(source, reveal: "A11");

        Node(model, "B").IsExpanded.ShouldBeFalse();
        source.Asked.ShouldNotContain(asked => asked.Parent == "B");
    }

    [Fact]
    public async Task TreeModel_OpenAsync_AsksEachLevelToIncludeTheNextNodeOnThePath()
    {
        // With one item a page, A2 lies beyond A's first page; the include still brings it in.
        var source = Paged(1).With("A", new Item("A1"), new Item("A2", HasChildren: true)).With("A2", new Item("A21"));
        var model = await Opened(source, reveal: "A21");

        source.Asked.ShouldBe([("", 0, "A"), ("A", 0, "A2"), ("A2", 0, "A21")]);
        model.Selected!.Key.ShouldBe("A21");
    }

    [Fact]
    public async Task TreeModel_OpenAsync_WhenThePathFails_ShowsTheRootsWithNothingSelectedAndFocusesTheFirst()
    {
        var source = Source();
        source.PathFails = true;

        var model = await Opened(source, reveal: "A11");

        Keys(model.Visible).ShouldBe(["A", "B"]);
        model.Selected.ShouldBeNull();
        model.Focused!.Key.ShouldBe("A");
        model.Error.ShouldBeNull();
    }

    [Fact]
    public async Task TreeModel_OpenAsync_WhenTheRootsFail_ReportsTheErrorForTheTree()
    {
        var source = Source();
        source.Failing.Add("");

        var model = await Opened(source, reveal: "A11");

        model.Error.ShouldNotBeNull();
        model.Visible.ShouldBeEmpty();
        model.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task TreeModel_OpenAsync_AfterTheRootsFailed_Retries()
    {
        var source = Source();
        source.Failing.Add("");
        var model = await Opened(source, reveal: "A11");
        source.Failing.Clear();

        await model.OpenAsync("A11", TestContext.Current.CancellationToken);

        model.Error.ShouldBeNull();
        model.Selected!.Key.ShouldBe("A11");
    }

    private static FakeTreeSource Paged(int pageSize) => new FakeTreeSource { PageSize = pageSize }
        .With("", new Item("A", HasChildren: true), new Item("B", HasChildren: true))
        .With("A", new Item("A1", HasChildren: true), new Item("A2"))
        .With("A1", new Item("A11"))
        .With("B", new Item("B1"));

    // A picker shows what was picked: choosing moves the selection, not only the cursor.
    [Fact]
    public async Task TreeModel_Select_MovesTheSelectionAndTheCursor()
    {
        var model = await Opened(Source(), reveal: "A1");
        var changes = 0;
        model.Changed += () => changes++;

        model.Select(Node(model, "B"));

        model.Selected!.Key.ShouldBe("B");
        model.Focused!.Key.ShouldBe("B");
        changes.ShouldBe(1);
    }
}
