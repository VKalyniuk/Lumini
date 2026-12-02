namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// One stage the stage module drives (spec Q-006, stage registry): the LAB01 page, or a preview
/// of spec Q-007. <see cref="LabStageBridge"/> looks a stage up in
/// <see cref="LabStageRegistry"/> by its id and delegates to it. Plain C#: a stage never touches
/// JS interop itself except through the bridge's callers.
/// </summary>
public interface ILabStage
{
    /// <summary>
    /// One animation frame at <paramref name="timestampMs"/> (the <c>requestAnimationFrame</c>
    /// timestamp): advance, recompute if the inputs changed, draw. False makes this stage idle
    /// until it is invalidated.
    /// </summary>
    bool Frame(double timestampMs, StageEnvironment environment);

    /// <summary>
    /// A shortcut key (see <see cref="ShortcutPolicy"/> for <paramref name="key"/> and
    /// <paramref name="focusKind"/>); true when handled, so the module prevents the default.
    /// </summary>
    bool Shortcut(string key, string focusKind);

    /// <summary>
    /// A slider key (<c>KeyboardEvent.key</c>) on the range input carrying
    /// <c>data-lab-param="<paramref name="parameterId"/>"</c>; true when handled, so the module
    /// prevents the default.
    /// </summary>
    bool SliderKey(string parameterId, string key);

    /// <summary>
    /// A held slider key ended on the element carrying
    /// <c>data-lab-param="<paramref name="parameterId"/>"</c>: the key went up, focus left it, or
    /// the window lost focus (spec Q-009, rule 23). True when it ended a held-key move.
    /// </summary>
    bool SliderKeyEnd(string parameterId);

    /// <summary>
    /// A drag of canvas handle <paramref name="handle"/> (spec Q-066, the stage module's
    /// <c>drag</c> hook): <paramref name="a"/> and <paramref name="b"/> are the handle's values
    /// in data units, and <paramref name="final"/> marks the release. True when handled; false by
    /// default, for a stage without handles.
    /// </summary>
    bool StageDrag(int handle, double a, double b, bool final) => false;
}
