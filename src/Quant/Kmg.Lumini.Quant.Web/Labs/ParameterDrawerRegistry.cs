namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The parameter drawers the stage module can close (spec Q-055, Contracts): each lab's
/// <see cref="LabParameterSheet"/> registers a dismiss delegate under its panel id
/// (<c>lab01-params</c>), and <see cref="LabStageBridge.DismissDrawer"/> looks the id up and calls
/// it. A later registration for the same id replaces the earlier; an unregistration removes the
/// entry only when it names the registered delegate, so an island re-created under the same id
/// keeps the new one. Plain C#; the browser uses <see cref="Shared"/>.
/// </summary>
public sealed class ParameterDrawerRegistry
{
    private readonly Dictionary<string, Func<bool>> _drawers = [];

    /// <summary>The registry <see cref="LabStageBridge"/> reads.</summary>
    public static ParameterDrawerRegistry Shared { get; } = new();

    /// <summary>Registers <paramref name="dismiss"/> under <paramref name="panelId"/>, replacing an earlier one.</summary>
    public void Register(string panelId, Func<bool> dismiss)
    {
        ArgumentNullException.ThrowIfNull(panelId);
        ArgumentNullException.ThrowIfNull(dismiss);
        _drawers[panelId] = dismiss;
    }

    /// <summary>
    /// Removes the entry for <paramref name="panelId"/> when its delegate equals
    /// <paramref name="dismiss"/> (same target and method); otherwise does nothing.
    /// </summary>
    public void Unregister(string panelId, Func<bool> dismiss)
    {
        if (_drawers.TryGetValue(panelId, out var current) && current.Equals(dismiss))
        {
            _drawers.Remove(panelId);
        }
    }

    /// <summary>Calls the drawer registered under <paramref name="panelId"/>; false for an unknown id.</summary>
    public bool Dismiss(string panelId) => _drawers.TryGetValue(panelId, out var dismiss) && dismiss();
}
