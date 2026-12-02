using Kmg.Lumini.LeadGen.Web.Components;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Components;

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

    // Requests overlap: only the current opening, and one request a parent, may change the tree.
    // The held source ignores cancellation, so every late answer below really arrives.
    [Fact]
    public async Task OpenAsync_OlderOpeningCompletesLast_KeepsOnlyCurrentTree()
    {
        var source = Source();
        source.Holding = true;
        var model = new TreeModel<Item>(source);
        var older = model.OpenAsync("A11", TestContext.Current.CancellationToken);
        (await source.NextAsync(HeldRequest.Path)).Release();
        var olderRoots = await source.NextAsync("");

        var current = model.OpenAsync(null, TestContext.Current.CancellationToken);
        source.Held.Last().Release();
        await current;
        olderRoots.Release();
        await older;

        Keys(model.Visible).ShouldBe(["A", "B"]);
        model.Selected.ShouldBeNull();
        model.Focused!.Key.ShouldBe("A");
        model.IsLoading.ShouldBeFalse();
        source.Asked.ShouldNotContain(asked => asked.Parent == "A");
        source.Held.ShouldBeEmpty();
    }

    [Fact]
    public async Task OpenAsync_OlderFailureCompletesLast_KeepsCurrentErrorAndLoading()
    {
        var source = Source();
        source.Holding = true;
        var model = new TreeModel<Item>(source);
        var first = model.OpenAsync(null, TestContext.Current.CancellationToken);
        var second = model.OpenAsync(null, TestContext.Current.CancellationToken);
        var current = model.OpenAsync(null, TestContext.Current.CancellationToken);
        var (firstRoots, secondRoots, currentRoots) = (source.Held[0], source.Held[1], source.Held[2]);

        secondRoots.Fail(new InvalidOperationException("second"));
        await second;
        model.IsLoading.ShouldBeTrue();
        model.Error.ShouldBeNull();

        var failure = new InvalidOperationException("current");
        currentRoots.Fail(failure);
        await current;
        var changes = 0;
        model.Changed += () => changes++;
        firstRoots.Fail(new InvalidOperationException("first"));
        await first;

        model.Error.ShouldBeSameAs(failure);
        model.IsLoading.ShouldBeFalse();
        changes.ShouldBe(0);
    }

    [Theory]
    [InlineData(HeldRequest.Path)]
    [InlineData("")]
    [InlineData("A")]
    public async Task OpenAsync_CancelledDuringPathOrRoots_ClearsIncompleteTreeAndLoading(string pending)
    {
        var source = Source();
        source.Holding = true;
        var model = new TreeModel<Item>(source);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var opening = model.OpenAsync("A11", cancellation.Token);
        foreach (var step in new[] { HeldRequest.Path, "", "A" }.TakeWhile(step => step != pending))
        {
            (await source.NextAsync(step)).Release();
        }

        await source.NextAsync(pending);
        await cancellation.CancelAsync();
        await opening;

        model.Roots.ShouldBeEmpty();
        model.Visible.ShouldBeEmpty();
        model.IsLoading.ShouldBeFalse();
        model.Error.ShouldBeNull();
        model.Selected.ShouldBeNull();
        model.Focused.ShouldBeNull();

        source.ReleaseAll();
        source.Holding = false;
        await model.OpenAsync("A11", TestContext.Current.CancellationToken);

        Keys(model.Visible).ShouldBe(["A", "A1", "A11", "A2", "B"]);
        model.Selected!.Key.ShouldBe("A11");
    }

    [Fact]
    public async Task LoadMoreAsync_RepeatedSameParentWhilePending_SendsOneRequest()
    {
        var source = Paged(1);
        var model = await Opened(source);
        var a = Node(model, "A");
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        source.Holding = true;

        var first = model.LoadMoreAsync(a, TestContext.Current.CancellationToken);
        var again = model.LoadMoreAsync(a, TestContext.Current.CancellationToken);
        var expand = model.ExpandAsync(a, TestContext.Current.CancellationToken);
        var roots = model.LoadMoreAsync(null, TestContext.Current.CancellationToken);
        var rootsAgain = model.LoadMoreAsync(null, TestContext.Current.CancellationToken);

        source.Asked.Count(asked => asked == ("A", 1, (string?)null)).ShouldBe(1);
        source.Asked.Count(asked => asked == ("", 1, (string?)null)).ShouldBe(1);
        source.ReleaseAll();
        await Task.WhenAll(first, again, expand, roots, rootsAgain);
        Keys(a.Children).ShouldBe(["A1", "A2"]);
        Keys(model.Roots).ShouldBe(["A", "B"]);
    }

    [Fact]
    public async Task LoadMoreAsync_DifferentParents_LoadIndependently()
    {
        var source = Paged(1).With("B", new Item("B1"), new Item("B2"));
        var model = await Opened(source);
        await model.LoadMoreAsync(null, TestContext.Current.CancellationToken);
        var a = Node(model, "A");
        var b = Node(model, "B");
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        await model.ExpandAsync(b, TestContext.Current.CancellationToken);
        source.Holding = true;

        var loadA = model.LoadMoreAsync(a, TestContext.Current.CancellationToken);
        var loadB = model.LoadMoreAsync(b, TestContext.Current.CancellationToken);
        source.Held.Select(request => request.Name).ShouldBe(["A", "B"]);

        (await source.NextAsync("B")).Release();
        await loadB;
        Keys(b.Children).ShouldBe(["B1", "B2"]);
        b.IsLoading.ShouldBeFalse();
        a.IsLoading.ShouldBeTrue();

        (await source.NextAsync("A")).Release();
        await loadA;
        Keys(a.Children).ShouldBe(["A1", "A2"]);
        a.IsLoading.ShouldBeFalse();
    }

    [Fact]
    public async Task ExpandAsync_ReopenedWithOldNode_IgnoresOldMutationAndActions()
    {
        var source = Source();
        var model = await Opened(source);
        var oldA = Node(model, "A");
        source.Holding = true;
        var expanding = model.ExpandAsync(oldA, TestContext.Current.CancellationToken);
        source.Holding = false;
        await model.OpenAsync(null, TestContext.Current.CancellationToken);
        var asked = source.Asked.Count;
        var changes = 0;
        model.Changed += () => changes++;

        source.ReleaseAll();
        await expanding;
        model.Select(oldA);
        model.Focus(oldA);
        model.Collapse(oldA);
        await model.ExpandAsync(oldA, TestContext.Current.CancellationToken);
        await model.LoadMoreAsync(oldA, TestContext.Current.CancellationToken);

        oldA.Children.ShouldBeEmpty();
        oldA.IsExpanded.ShouldBeFalse();
        Node(model, "A").ShouldNotBeSameAs(oldA);
        Keys(model.Visible).ShouldBe(["A", "B"]);
        model.Selected.ShouldBeNull();
        model.Focused.ShouldBeSameAs(Node(model, "A"));
        source.Asked.Count.ShouldBe(asked);
        changes.ShouldBe(0);
    }

    [Fact]
    public async Task Invalidate_PendingUncooperativeSource_ClearsAndIgnoresLateCompletion()
    {
        var source = Paged(1);
        var model = await Opened(source, reveal: "A1");
        source.Holding = true;
        var expanding = model.ExpandAsync(Node(model, "A1"), TestContext.Current.CancellationToken);
        var paging = model.LoadMoreAsync(null, TestContext.Current.CancellationToken);
        var changes = 0;
        model.Changed += () => changes++;

        model.Invalidate();

        changes.ShouldBe(1);
        model.Roots.ShouldBeEmpty();
        model.RootsHaveMore.ShouldBeFalse();
        model.Error.ShouldBeNull();
        model.IsLoading.ShouldBeFalse();
        model.Selected.ShouldBeNull();
        model.Focused.ShouldBeNull();

        source.ReleaseAll();
        await Task.WhenAll(expanding, paging);
        model.Invalidate();

        changes.ShouldBe(2);
        model.Roots.ShouldBeEmpty();
        model.RootsHaveMore.ShouldBeFalse();
        model.IsLoading.ShouldBeFalse();
        model.Selected.ShouldBeNull();
        model.Focused.ShouldBeNull();
    }

    [Fact]
    public async Task OpenAsync_AfterRepeatedInvalidation_OpensNormally()
    {
        var source = Source();
        source.Holding = true;
        var model = new TreeModel<Item>(source);
        var pending = model.OpenAsync("A11", TestContext.Current.CancellationToken);
        model.Invalidate();
        model.Invalidate();
        model.Invalidate();
        source.ReleaseAll();
        await pending;
        source.Holding = false;

        await model.OpenAsync("A11", TestContext.Current.CancellationToken);

        Keys(model.Visible).ShouldBe(["A", "A1", "A11", "A2", "B"]);
        model.Selected!.Key.ShouldBe("A11");
        model.Focused!.Key.ShouldBe("A11");
        model.IsLoading.ShouldBeFalse();
        model.Error.ShouldBeNull();
    }

    [Fact]
    public async Task LoadMoreAsync_CancelledOrFailedCurrentPage_PreservesNodesAndAllowsExplicitRetry()
    {
        var source = Paged(1);
        var model = await Opened(source);
        var a = Node(model, "A");
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        source.Holding = true;
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

        var cancelled = model.LoadMoreAsync(a, cancellation.Token);
        await cancellation.CancelAsync();
        await cancelled;
        source.ReleaseAll();
        source.Holding = false;

        Keys(a.Children).ShouldBe(["A1"]);
        a.IsLoading.ShouldBeFalse();
        a.Error.ShouldBeNull();
        a.IsExpanded.ShouldBeTrue();

        source.Failing.Add("A");
        await model.LoadMoreAsync(a, TestContext.Current.CancellationToken);

        Keys(a.Children).ShouldBe(["A1"]);
        a.IsLoading.ShouldBeFalse();
        a.Error.ShouldNotBeNull();
        source.Asked.Count(asked => asked == ("A", 1, (string?)null)).ShouldBe(2);

        source.Failing.Clear();
        await model.LoadMoreAsync(a, TestContext.Current.CancellationToken);

        Keys(a.Children).ShouldBe(["A1", "A2"]);
        a.Error.ShouldBeNull();
        a.HasMore.ShouldBeFalse();
        source.Asked.Count(asked => asked == ("A", 1, (string?)null)).ShouldBe(3);
    }

    [Fact]
    public async Task ExpandAsync_ReexpandAndReveal_PreservesDeduplicationAndIncludePath()
    {
        // With one item a page, A2 lies beyond A's first page; the include still brings it in. A0
        // is created in front of A between two pages of roots, which brings A back on the second.
        var source = Paged(1).With("A", new Item("A1"), new Item("A2", HasChildren: true)).With("A2", new Item("A21"));
        var model = await Opened(source, reveal: "A21");
        var a = Node(model, "A");

        model.Collapse(a);
        await model.ExpandAsync(a, TestContext.Current.CancellationToken);
        source.Prepend("", new Item("A0"));
        await model.LoadMoreAsync(null, TestContext.Current.CancellationToken);

        source.Asked.ShouldBe([("", 0, "A"), ("A", 0, "A2"), ("A2", 0, "A21"), ("", 1, null)]);
        Keys(model.Visible).ShouldBe(["A", "A1", "A2", "A21"]);
        model.Selected!.Key.ShouldBe("A21");
    }
}
