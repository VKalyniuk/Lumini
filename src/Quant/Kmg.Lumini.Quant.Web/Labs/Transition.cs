namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// How the stage moves to a new state (spec Q-006, UX-12, UX-13). The numeric values are the
/// <c>transition</c> argument of the JS module's <c>draw</c>, so they never change.
/// </summary>
public enum Transition
{
    /// <summary>0: draw the target at once - a drag, playback, and every change under reduced motion.</summary>
    None = 0,

    /// <summary>1: tween the geometry over 200 ms ease-out cubic - a model or a view change.</summary>
    Morph = 1,

    /// <summary>2: cross-fade over 250 ms - a structure change (the distribution) or a new seed.</summary>
    CrossFade = 2,

    /// <summary>3: tween the bar heights over 200 ms while the strip appends or removes - a size change.</summary>
    Grow = 3,
}

/// <summary>
/// The outcome of one change a lab session was asked to apply: whether it was applied, the
/// <see cref="Transition"/> it asks the stage for, and, for a refused typed value or seed, the
/// inline message (UX-14, UX-15). A refused change keeps the last valid state.
/// </summary>
public sealed record LabChange(bool Applied, Transition Transition, string? Message)
{
    /// <summary>A change that applied, with its transition.</summary>
    public static LabChange To(Transition transition) => new(true, transition, null);

    /// <summary>A change that was refused with <paramref name="message"/>; nothing changed.</summary>
    public static LabChange Refused(string message) => new(false, Transition.None, message);
}
