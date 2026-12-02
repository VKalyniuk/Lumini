namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// How the stage module runs a stage (spec Q-006, JS module and its bridge): the <c>flags</c>
/// argument of <c>start</c>, a bitmask. The numeric values are shared with
/// <c>wwwroot/js/lab-stage/core.js</c>, so they never change. The LAB01 page passes
/// <see cref="Keyboard"/> only.
/// </summary>
[Flags]
public enum StageStartFlags
{
    /// <summary>No option.</summary>
    None = 0,

    /// <summary>The stage receives the document <c>keydown</c> routing for shortcuts and slider keys.</summary>
    Keyboard = 1,

    /// <summary>No axis labels, no sample strip: a small preview.</summary>
    Compact = 2,

    /// <summary>The stage gets frames only while an <c>IntersectionObserver</c> sees it.</summary>
    WhenVisible = 4,
}
