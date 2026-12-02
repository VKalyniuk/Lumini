using Kmg.Lumini.LeadGen.Web.Components;
using Microsoft.JSInterop;
using static Kmg.Lumini.LeadGen.Web.UnitTests.Components.FakeDialogInterop;

namespace Kmg.Lumini.LeadGen.Web.UnitTests.Components;

// Dialog's JS lifecycle under every ordering of import completion, open/close, render and disposal.
// Imports finish only when a test completes them, so each race is played out step by step.
public class DialogInteropStateTests
{
    private readonly FakeDialogInterop js = new();

    // A state whose module has loaded while the dialog was closed.
    private async Task<DialogInteropState> Loaded()
    {
        var state = new DialogInteropState(js.Runtime);
        var render = state.AfterRenderAsync(Panel("closed"));
        js.CompleteImport();
        await render;
        return state;
    }

    // A state that is open, with its session begun and its panel trapped.
    private async Task<DialogInteropState> Trapped()
    {
        var state = await Loaded();
        state.SetOpen(true);
        await state.AfterRenderAsync(Panel("p1"));
        js.Log.ShouldBe(["module.begin", "session1.trap(p1)"]);
        return state;
    }

    [Fact]
    public async Task AfterRenderAsync_DisposedDuringImport_DisposesModuleWithoutBeginOrTrap()
    {
        var state = new DialogInteropState(js.Runtime);
        state.SetOpen(true);
        var render = state.AfterRenderAsync(Panel("p1"));

        await state.DisposeAsync();
        var module = js.CompleteImport();
        await render;

        js.Log.ShouldBe(["module.dispose"]);
        module.Disposals.ShouldBe(1);
        js.Sessions.ShouldBeEmpty();
    }

    [Fact]
    public async Task AfterRenderAsync_ConcurrentInitialization_ImportsOnce()
    {
        var state = new DialogInteropState(js.Runtime);
        state.SetOpen(true);
        var first = state.AfterRenderAsync(Panel("p1"));
        var second = state.AfterRenderAsync(Panel("p1"));

        js.Imports.ShouldBe(1);
        js.CompleteImport();
        await first;
        await second;

        js.Imports.ShouldBe(1);
        js.Log.ShouldBe(["module.begin", "session1.trap(p1)"]);
    }

    [Fact]
    public async Task AfterRenderAsync_ClosedWhileImporting_DoesNotBegin()
    {
        var state = new DialogInteropState(js.Runtime);
        state.SetOpen(true);
        var opened = state.AfterRenderAsync(Panel("p1"));
        state.SetOpen(false);
        var closed = state.AfterRenderAsync(Panel("p1"));

        js.CompleteImport();
        await opened;
        await closed;

        js.Log.ShouldBeEmpty();
        js.Sessions.ShouldBeEmpty();
    }

    [Fact]
    public async Task AfterRenderAsync_ClosedAndReopened_AttachesOnlyLatestRenderedPanel()
    {
        var state = new DialogInteropState(js.Runtime);
        state.SetOpen(true);
        var opened = state.AfterRenderAsync(Panel("p1"));
        state.SetOpen(false);
        var closed = state.AfterRenderAsync(Panel("p1"));
        state.SetOpen(true);
        var reopened = state.AfterRenderAsync(Panel("p2"));

        js.CompleteImport();
        await Task.WhenAll(opened, closed, reopened);

        js.Log.ShouldBe(["module.begin", "session1.trap(p2)"]);
    }

    [Theory]
    [InlineData("before reopen")]
    [InlineData("after reopen, before its render")]
    [InlineData("after the new render")]
    public async Task AfterRenderAsync_OldImportCompletesBeforeOrAfterNewRender_NeverTrapsOldPanel(string completion)
    {
        var state = new DialogInteropState(js.Runtime);
        state.SetOpen(true);
        var old = state.AfterRenderAsync(Panel("p1"));
        state.SetOpen(false);

        if (completion == "before reopen")
        {
            js.CompleteImport();
            await old;
        }

        state.SetOpen(true);

        if (completion == "after reopen, before its render")
        {
            js.CompleteImport();
            await old;
        }

        var current = state.AfterRenderAsync(Panel("p2"));

        if (completion == "after the new render")
        {
            js.CompleteImport();
        }

        await Task.WhenAll(old, current);

        js.Imports.ShouldBe(1);
        js.Log.ShouldBe(["module.begin", "session1.trap(p2)"]);
    }

    [Fact]
    public async Task SetOpen_LoadedModule_BeginsBeforeTrapAndEndsOnceOnClose()
    {
        var state = await Loaded();

        state.SetOpen(true);
        js.Log.ShouldBe(["module.begin"]);

        await state.AfterRenderAsync(Panel("p1"));
        await state.AfterRenderAsync(Panel("p1"));
        state.SetOpen(false);
        state.SetOpen(false);
        await state.AfterRenderAsync(Panel("p1"));

        js.Log.ShouldBe(["module.begin", "session1.trap(p1)", "session1.end", "session1.dispose"]);
    }

    [Fact]
    public async Task DisposeAsync_EndThrows_ReleasesSessionAndModuleAndClearsState()
    {
        var state = await Trapped();
        js.Sessions[0].ThrowOnEnd = new InvalidOperationException("end failed");

        await Should.ThrowAsync<InvalidOperationException>(state.DisposeAsync().AsTask());

        js.Log.ShouldBe(["module.begin", "session1.trap(p1)", "session1.end", "session1.dispose", "module.dispose"]);

        // Nothing is left to act on: later lifecycle calls reach no JS.
        await state.DisposeAsync();
        state.SetOpen(false);
        state.SetOpen(true);
        await state.AfterRenderAsync(Panel("p2"));
        js.Log.Count.ShouldBe(5);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisposeAsync_RepeatedOrDisconnected_ReleasesOwnedHandlesOnce(bool disconnected)
    {
        var state = await Trapped();
        var module = js.Modules.Single();
        if (disconnected)
        {
            js.Sessions[0].ThrowOnEnd = new JSDisconnectedException("gone");
            module.ThrowOnDispose = new JSDisconnectedException("gone");
        }

        await state.DisposeAsync();
        await state.DisposeAsync();

        js.Sessions[0].Disposals.ShouldBe(1);
        module.Disposals.ShouldBe(1);
        js.Log.Count(entry => entry.EndsWith(".end", StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task SetOpen_ParentDeclinesClose_DoesNotEndSession()
    {
        var state = await Trapped();

        // Esc asked OnClose, the parent kept the dialog open and rendered it again.
        state.SetOpen(true);
        await state.AfterRenderAsync(Panel("p1"));

        js.Log.ShouldBe(["module.begin", "session1.trap(p1)"]);
        js.Sessions[0].Disposals.ShouldBe(0);
    }
}
