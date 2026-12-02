using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The stage module's calls into .NET (spec Q-006, JS module and its bridge): <c>[JSExport]</c>s
/// that <c>wwwroot/js/lab-stage/core.js</c> obtains with <c>getAssemblyExports</c>. Each looks the
/// stage id up in <see cref="LabStageRegistry.Shared"/> and delegates to its
/// <see cref="ILabStage"/>; an unknown id returns false. Browser only: the server prerender and
/// the unit tests load the same assembly but never call it. An exception thrown by a stage
/// surfaces in the module as a JS <c>Error</c>, which stops that stage.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class LabStageBridge
{
    /// <summary>
    /// One animation frame for stage <paramref name="stageId"/> at <paramref name="timestampMs"/>,
    /// with <paramref name="env"/> a <see cref="StageEnvironment"/>; false idles that stage until
    /// <c>invalidate</c>.
    /// </summary>
    [JSExport]
    public static bool Frame(int stageId, double timestampMs, int env) =>
        LabStageRegistry.Shared.Frame(stageId, timestampMs, (StageEnvironment)env);

    /// <summary>A shortcut key for stage <paramref name="stageId"/>; true when handled.</summary>
    [JSExport]
    public static bool Shortcut(int stageId, string key, string focusKind) =>
        LabStageRegistry.Shared.Shortcut(stageId, key, focusKind);

    /// <summary>A slider key on parameter <paramref name="parameterId"/> for stage <paramref name="stageId"/>; true when handled.</summary>
    [JSExport]
    public static bool SliderKey(int stageId, string parameterId, string key) =>
        LabStageRegistry.Shared.SliderKey(stageId, parameterId, key);

    /// <summary>A held slider key on parameter <paramref name="parameterId"/> ended for stage <paramref name="stageId"/>; true when it ended a move.</summary>
    [JSExport]
    public static bool SliderKeyEnd(int stageId, string parameterId) =>
        LabStageRegistry.Shared.SliderKeyEnd(stageId, parameterId);

    /// <summary>A drag of canvas handle <paramref name="handle"/> for stage <paramref name="stageId"/> (spec Q-066); true when handled.</summary>
    [JSExport]
    public static bool StageDrag(int stageId, int handle, double a, double b, bool final) =>
        LabStageRegistry.Shared.StageDrag(stageId, handle, a, b, final);

    /// <summary>Closes the parameter drawer <paramref name="panelId"/> (spec Q-055); true when it was open.</summary>
    [JSExport]
    public static bool DismissDrawer(string panelId) =>
        ParameterDrawerRegistry.Shared.Dismiss(panelId);
}
