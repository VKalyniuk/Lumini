using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The stage module's exports (spec Q-006, JS module and its bridge): <c>[JSImport]</c>s of
/// <c>wwwroot/js/lab-stage.js</c>, loaded once by <see cref="ImportAsync"/> from
/// <c>../js/lab-stage.js</c> (relative to <c>_framework/dotnet.js</c>, so <c>/js/lab-stage.js</c>,
/// under <c>'self'</c>). Browser only: called when <c>RendererInfo.IsInteractive</c> and
/// <see cref="OperatingSystem.IsBrowser"/>; plain types never reference it.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class LabStageInterop
{
    /// <summary>The module's name for <see cref="JSHost.ImportAsync"/> and the imports.</summary>
    public const string ModuleName = "lab-stage";

    /// <summary>The module's URL, relative to <c>_framework/dotnet.js</c>.</summary>
    public const string ModuleUrl = "../js/lab-stage.js";

    private static Task? _import;

    /// <summary>Loads the module once; a failed load is retried by the next call.</summary>
    public static async Task ImportAsync()
    {
        _import ??= JSHost.ImportAsync(ModuleName, ModuleUrl);
        try
        {
            await _import;
        }
        catch
        {
            _import = null;
            throw;
        }
    }

    /// <summary>Binds canvas <paramref name="canvasId"/> to stage <paramref name="stageId"/> and adds it to the frame loop.</summary>
    [JSImport("start", ModuleName)]
    public static partial void Start(int stageId, string canvasId, int flags);

    /// <summary>Removes stage <paramref name="stageId"/> from the loop, the observers and the key routing.</summary>
    [JSImport("stop", ModuleName)]
    public static partial void Stop(int stageId);

    /// <summary>Asks for a frame for stage <paramref name="stageId"/> when it is idle.</summary>
    [JSImport("invalidate", ModuleName)]
    public static partial void Invalidate(int stageId);

    /// <summary>
    /// Draws one frame of stage <paramref name="stageId"/>: <paramref name="geometry"/> and
    /// <paramref name="layout"/> packed per <see cref="Lab01ChartModel"/>'s layout table, copied by
    /// the module before it returns; <paramref name="transition"/> a <see cref="Transition"/>.
    /// </summary>
    public static void Draw(int stageId, ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout, int transition) =>
        // A MemoryView marshals a Span, not a ReadOnlySpan; the module only reads the views (it
        // copies them with .slice()), so the spans are never written through.
        DrawViews(
            stageId,
            MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(geometry), geometry.Length),
            MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(layout), layout.Length),
            transition);

    [JSImport("draw", ModuleName)]
    private static partial void DrawViews(
        int stageId,
        [JSMarshalAs<JSType.MemoryView>] Span<double> geometry,
        [JSMarshalAs<JSType.MemoryView>] Span<int> layout,
        int transition);

    /// <summary>
    /// Writes the address bar's query with <c>history.replaceState</c>, keeping <c>history.state</c>,
    /// on a task after the frame (spec Q-012): the newest query, and only if the address is still
    /// the one the write was scheduled on.
    /// </summary>
    [JSImport("replaceUrl", ModuleName)]
    public static partial void ReplaceUrl(string query);

    /// <summary>Drops a pending <see cref="ReplaceUrl"/> write.</summary>
    [JSImport("cancelUrl", ModuleName)]
    public static partial void CancelUrl();

    /// <summary>Writes <paramref name="text"/> to the clipboard; false when the browser refuses.</summary>
    [JSImport("copyText", ModuleName)]
    [return: JSMarshalAs<JSType.Promise<JSType.Boolean>>]
    public static partial Task<bool> CopyText(string text);

    /// <summary>
    /// Brings stage <paramref name="stageId"/>'s box into view when it is not fully visible above the
    /// pinned dock: its top 12 px below the viewport top, a short tween or instant under reduced
    /// motion; focus is not touched (spec Q-025, F02).
    /// </summary>
    [JSImport("revealStage", ModuleName)]
    public static partial void RevealStage(int stageId);

    /// <summary>Focuses the lab page's heading (<c>h1.quant-lab-title</c>) (spec Q-025, F10).</summary>
    [JSImport("focusHeading", ModuleName)]
    public static partial void FocusHeading();
}
