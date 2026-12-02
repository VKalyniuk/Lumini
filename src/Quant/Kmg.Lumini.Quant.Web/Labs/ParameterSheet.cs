namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>Where the parameter panel stands below 1200 px (spec Q-006, Layout; 2.3, DEC-27).</summary>
public enum SheetPosition
{
    /// <summary>Closed: the tablet drawer is off screen; the phone sheet shows only its handle.</summary>
    Closed,

    /// <summary>Open; on a phone the sheet is half open and the stage stays visible above it.</summary>
    Half,

    /// <summary>Open; on a phone the sheet fills the screen above the playback bar.</summary>
    Full,
}

/// <summary>
/// The open state of the parameter panel's drawer (tablet, 768-1199 px) and bottom sheet (phone,
/// below 768 px) - one state for both, so a resize across 768 px keeps the panel open or closed
/// (spec Q-006, Layout). The phone sheet's handle cycles Closed, Half, Full, Closed; the tablet
/// drawer's toggle opens it at Half and closes it; Escape and the drawer's Close button close it.
/// On a desktop the panel is always shown and this state has no effect.
/// </summary>
public sealed class ParameterSheet
{
    /// <summary>The current position; Closed at first.</summary>
    public SheetPosition Position { get; private set; } = SheetPosition.Closed;

    /// <summary>True unless <see cref="Position"/> is Closed (the toggles' <c>aria-expanded</c>).</summary>
    public bool IsOpen => Position != SheetPosition.Closed;

    /// <summary>The position after <paramref name="position"/> in the handle's cycle: Closed, Half, Full, Closed.</summary>
    public static SheetPosition Next(SheetPosition position) => position switch
    {
        SheetPosition.Closed => SheetPosition.Half,
        SheetPosition.Half => SheetPosition.Full,
        _ => SheetPosition.Closed,
    };

    /// <summary>The handle: moves to the next position of the cycle and returns it.</summary>
    public SheetPosition Cycle() => Position = Next(Position);

    /// <summary>The drawer's toggle: opens a closed panel at Half, closes an open one. True when it opened.</summary>
    public bool Toggle()
    {
        if (IsOpen)
        {
            Position = SheetPosition.Closed;
            return false;
        }

        Position = SheetPosition.Half;
        return true;
    }

    /// <summary>Escape or the drawer's Close button. True when the panel was open (focus goes back to its toggle).</summary>
    public bool Close()
    {
        if (!IsOpen)
        {
            return false;
        }

        Position = SheetPosition.Closed;
        return true;
    }
}
