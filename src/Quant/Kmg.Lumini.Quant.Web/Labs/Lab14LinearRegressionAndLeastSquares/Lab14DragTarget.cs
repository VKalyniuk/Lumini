namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB14's canvas drag targets (spec Q-066, *The per-lab contract*), in the stage module's handle
/// ids (lab-stage/kinds/regression.js): the trial line's left and right handles, the extra point
/// and the trial point on the SSE map.
/// </summary>
public enum Lab14DragTarget
{
    /// <summary>The trial line's handle at x = -2 (handle id 0); it sends its new y.</summary>
    LineLeft,

    /// <summary>The trial line's handle at x = 2 (handle id 1); it sends its new y.</summary>
    LineRight,

    /// <summary>The extra point (handle id 2); it sends (x_o, y_o).</summary>
    Extra,

    /// <summary>The trial point on the SSE map (handle id 3); it sends (c0, c1).</summary>
    MapPoint,
}
