using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Kmg.Lumini.LeadGen.Web.Components;

// The single owner of Dialog's JS handles: the imported dialog.js module and the focus session
// begun from it. The component forwards its lifecycle here and holds no handle itself.
//
// The module import is asynchronous, so everything may change while it is pending: the dialog can
// be closed, reopened and rendered again, or disposed. Each open/close transition bumps a
// revision, and each render is remembered with the revision it showed; only the latest render, and
// only while its revision is still current, gets its panel trapped. A module that arrives after
// disposal is disposed at once and nothing is begun from it.
public sealed class DialogInteropState(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./js/dialog.js";

    private readonly object attachLock = new();
    private Task? import;
    private IJSInProcessObjectReference? module;
    private IJSInProcessObjectReference? session;
    private bool trapped;
    private bool open;
    private int revision;
    private Render? rendered;
    private bool disposed;

    // Synchronous on purpose: the opener has to be remembered before the content renders and takes
    // focus, and an awaited call would let that render happen first.
    public void SetOpen(bool isOpen)
    {
        if (disposed || isOpen == open)
        {
            return;
        }

        open = isOpen;
        revision++;

        if (open)
        {
            if (module is not null && session is null)
            {
                session = module.Invoke<IJSInProcessObjectReference>("begin");
            }
        }
        else
        {
            End();
        }
    }

    // Called after every render with the panel that render produced (meaningful only while open).
    public async Task AfterRenderAsync(ElementReference panel)
    {
        if (disposed)
        {
            return;
        }

        rendered = new Render(panel, revision);

        if (module is null)
        {
            import ??= ImportAsync();
            await import;

            if (disposed || module is null)
            {
                return;
            }
        }

        Attach();
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        rendered = null;
        var owned = module;
        module = null;

        try
        {
            End();
        }
        catch (JSDisconnectedException)
        {
            // The page is going away; there is no focus left to give back.
        }
        finally
        {
            if (owned is not null)
            {
                await ReleaseAsync(owned);
            }
        }
    }

    private async Task ImportAsync()
    {
        var imported = await js.InvokeAsync<IJSInProcessObjectReference>("import", ModulePath);

        if (disposed)
        {
            // Disposal overtook the import: this module belongs to nobody.
            await ReleaseAsync(imported);
            return;
        }

        module = imported;
    }

    // Traps the latest rendered panel, beginning the session first when the module arrived only
    // after the dialog opened (opened on its very first render: nothing could be remembered sooner).
    // Two renders that waited on the same import resume together; the check and the begin/trap that
    // follows it are one step, so exactly one of them traps.
    private void Attach()
    {
        lock (attachLock)
        {
            if (!open || trapped || rendered is not { } render || render.Revision != revision)
            {
                return;
            }

            session ??= module!.Invoke<IJSInProcessObjectReference>("begin");
            session.InvokeVoid("trap", render.Panel);
            trapped = true;
        }
    }

    // Local state is cleared before JS is called, and the session is released even if end fails.
    private void End()
    {
        var ending = session;
        session = null;
        trapped = false;

        if (ending is null)
        {
            return;
        }

        try
        {
            ending.InvokeVoid("end");
        }
        finally
        {
            ending.Dispose();
        }
    }

    private static async ValueTask ReleaseAsync(IJSInProcessObjectReference reference)
    {
        try
        {
            await reference.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // Nothing left on the other side to release.
        }
    }

    private readonly record struct Render(ElementReference Panel, int Revision);
}
