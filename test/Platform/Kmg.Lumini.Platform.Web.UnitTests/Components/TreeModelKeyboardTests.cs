using Kmg.Lumini.Platform.Web.Components;

namespace Kmg.Lumini.Platform.Web.UnitTests.Components;

// The WAI-ARIA tree keys, decided by the model so the view only forwards them.
public class TreeModelKeyboardTests
{
    // A and B are roots. A holds A1 and A2; A1 holds A11. B holds B1.
    private static FakeTreeSource Source() => new FakeTreeSource()
        .With("", new Item("A", HasChildren: true), new Item("B", HasChildren: true))
        .With("A", new Item("A1", HasChildren: true), new Item("A2"))
        .With("A1", new Item("A11"))
        .With("B", new Item("B1"));

    // Opened on A1: A expanded, A1 selected and focused and itself collapsed.
    private static async Task<TreeModel<Item>> OnA1()
    {
        var model = new TreeModel<Item>(Source());
        await model.OpenAsync("A1", TestContext.Current.CancellationToken);
        return model;
    }

    private static async Task<TreeModel<Item>> FocusedOn(string key)
    {
        var model = await OnA1();
        model.Focus(model.Visible.Single(node => node.Key == key));
        return model;
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowDown_FocusesTheNextVisibleNode()
    {
        var model = await OnA1();

        (await model.HandleKeyAsync("ArrowDown", TestContext.Current.CancellationToken)).ShouldBeTrue();

        model.Focused!.Key.ShouldBe("A2");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowDownOnTheLastVisibleNode_StaysPut()
    {
        var model = await FocusedOn("B");

        (await model.HandleKeyAsync("ArrowDown", TestContext.Current.CancellationToken)).ShouldBeTrue();

        model.Focused!.Key.ShouldBe("B");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowUp_FocusesThePreviousVisibleNode()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("ArrowUp", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowUpOnTheFirstVisibleNode_StaysPut()
    {
        var model = await FocusedOn("A");

        (await model.HandleKeyAsync("ArrowUp", TestContext.Current.CancellationToken)).ShouldBeTrue();

        model.Focused!.Key.ShouldBe("A");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowRightOnACollapsedNodeWithChildren_ExpandsIt()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("ArrowRight", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A1");
        model.Focused.IsExpanded.ShouldBeTrue();
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowRightOnAnExpandedNode_FocusesItsFirstChild()
    {
        var model = await FocusedOn("A");

        await model.HandleKeyAsync("ArrowRight", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A1");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowRightOnALeaf_DoesNothing()
    {
        var model = await FocusedOn("A2");
        var before = model.Visible.Select(node => node.Key).ToList();

        (await model.HandleKeyAsync("ArrowRight", TestContext.Current.CancellationToken)).ShouldBeTrue();

        model.Focused!.Key.ShouldBe("A2");
        model.Visible.Select(node => node.Key).ShouldBe(before);
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowLeftOnAnExpandedNode_CollapsesIt()
    {
        var model = await FocusedOn("A");

        await model.HandleKeyAsync("ArrowLeft", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A");
        model.Focused.IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowLeftOnACollapsedNode_FocusesItsParent()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("ArrowLeft", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_ArrowLeftOnARoot_DoesNothing()
    {
        var model = await FocusedOn("B");

        (await model.HandleKeyAsync("ArrowLeft", TestContext.Current.CancellationToken)).ShouldBeTrue();

        model.Focused!.Key.ShouldBe("B");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_Home_FocusesTheFirstVisibleNode()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("Home", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("A");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_End_FocusesTheLastVisibleNode()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("End", TestContext.Current.CancellationToken);

        model.Focused!.Key.ShouldBe("B");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_Enter_ChoosesTheFocusedNode()
    {
        var model = await FocusedOn("A2");
        Item? chosen = null;
        model.Chosen += item => chosen = item;

        await model.HandleKeyAsync("Enter", TestContext.Current.CancellationToken);

        chosen!.Key.ShouldBe("A2");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_MovingFocus_LeavesTheSelection()
    {
        var model = await OnA1();

        await model.HandleKeyAsync("ArrowDown", TestContext.Current.CancellationToken);
        await model.HandleKeyAsync("End", TestContext.Current.CancellationToken);

        model.Selected!.Key.ShouldBe("A1");
    }

    [Fact]
    public async Task TreeModel_HandleKeyAsync_AnUnknownKey_IsNotHandled()
    {
        var model = await OnA1();

        (await model.HandleKeyAsync("Tab", TestContext.Current.CancellationToken)).ShouldBeFalse();

        model.Focused!.Key.ShouldBe("A1");
    }
}
