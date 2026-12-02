using System.Diagnostics.CodeAnalysis;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The stages the stage module can call (spec Q-006, stage registry; decided by tech-lead): a
/// stage registers and gets an id, which it passes to the module's <c>start</c>; the bridge's
/// <c>[JSExport]</c>s look the id up and delegate. Ids are handed out by the registry, start at
/// 1 and are never reused, so a late frame for a stopped stage finds nothing. Plain C#; the
/// browser uses <see cref="Shared"/>.
/// </summary>
public sealed class LabStageRegistry
{
    private readonly Dictionary<int, ILabStage> _stages = [];
    private int _lastId;

    /// <summary>The registry <see cref="LabStageBridge"/> reads.</summary>
    public static LabStageRegistry Shared { get; } = new();

    /// <summary>The number of registered stages.</summary>
    public int Count => _stages.Count;

    /// <summary>Registers <paramref name="stage"/> and returns its id, never 0.</summary>
    public int Register(ILabStage stage)
    {
        ArgumentNullException.ThrowIfNull(stage);
        var id = ++_lastId;
        _stages.Add(id, stage);
        return id;
    }

    /// <summary>Removes the stage with <paramref name="id"/>; an unknown id is ignored.</summary>
    public void Unregister(int id) => _stages.Remove(id);

    /// <summary>The stage with <paramref name="id"/>, if it is registered.</summary>
    public bool TryGet(int id, [NotNullWhen(true)] out ILabStage? stage) => _stages.TryGetValue(id, out stage);

    /// <summary><see cref="ILabStage.Frame"/> of stage <paramref name="id"/>; false for an unknown id.</summary>
    public bool Frame(int id, double timestampMs, StageEnvironment environment) =>
        TryGet(id, out var stage) && stage.Frame(timestampMs, environment);

    /// <summary><see cref="ILabStage.Shortcut"/> of stage <paramref name="id"/>; false for an unknown id.</summary>
    public bool Shortcut(int id, string key, string focusKind) =>
        TryGet(id, out var stage) && stage.Shortcut(key, focusKind);

    /// <summary><see cref="ILabStage.SliderKey"/> of stage <paramref name="id"/>; false for an unknown id.</summary>
    public bool SliderKey(int id, string parameterId, string key) =>
        TryGet(id, out var stage) && stage.SliderKey(parameterId, key);

    /// <summary><see cref="ILabStage.SliderKeyEnd"/> of stage <paramref name="id"/>; false for an unknown id.</summary>
    public bool SliderKeyEnd(int id, string parameterId) =>
        TryGet(id, out var stage) && stage.SliderKeyEnd(parameterId);

    /// <summary><see cref="ILabStage.StageDrag"/> of stage <paramref name="id"/>; false for an unknown id.</summary>
    public bool StageDrag(int id, int handle, double a, double b, bool final) =>
        TryGet(id, out var stage) && stage.StageDrag(handle, a, b, final);
}
