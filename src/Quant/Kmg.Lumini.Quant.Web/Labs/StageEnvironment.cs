namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// What the stage module reports about the page with every frame (spec Q-006, JS module and its
/// bridge): the <c>env</c> argument of <c>Frame</c>, a bitmask. The numeric values are shared
/// with <c>wwwroot/js/lab-stage/core.js</c>, so they never change.
/// </summary>
[Flags]
public enum StageEnvironment
{
    /// <summary>Nothing to report.</summary>
    None = 0,

    /// <summary><c>data-motion="reduce"</c> on <c>&lt;html&gt;</c>: no morph, throttled playback redraws (A11Y-03, DEC-30).</summary>
    ReducedMotion = 1,

    /// <summary><c>matchMedia("(hover: hover)")</c> matches: the device has a hovering pointer.</summary>
    CanHover = 2,

    /// <summary>A stage started with <see cref="StageStartFlags.WhenVisible"/> is at least half in view.</summary>
    HalfVisible = 4,
}
