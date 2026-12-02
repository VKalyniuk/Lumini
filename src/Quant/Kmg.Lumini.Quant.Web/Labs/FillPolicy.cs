namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What changed the lab's inputs, as <see cref="FillPolicy"/> sees it (spec Q-009, rules 8 and 10).</summary>
public enum FillChange
{
    /// <summary>
    /// A continuous move (DEC-44): a pointer drag or a held (<c>Repeat+</c>) key on a Model-class
    /// slider or on bins, until it ends. The only kind that may draw a provisional view.
    /// </summary>
    Continuous,

    /// <summary>
    /// A change that keeps moving but holds (DEC-46): an n drag, playback, Step, Restart, Run to
    /// end and the scrubber.
    /// </summary>
    Held,

    /// <summary>A discrete change: a single key press, a typed value, a preset, a toggle, a seed.</summary>
    Discrete,

    /// <summary>
    /// The fill left after a continuous move ended on a result that was complete when the move
    /// began: the same inputs' model refill or bins refold, from cached uniforms and standard
    /// variates (rule 7, task 15b). It holds like <see cref="Discrete"/>, with the refill cap.
    /// </summary>
    AfterMove,
}

/// <summary>What a frame shows, as decided by <see cref="FillPolicy.View"/>.</summary>
public enum FillView
{
    /// <summary>The result is complete at the current progress: draw it (the hold, if any, ends here).</summary>
    Final,

    /// <summary>A continuous move whose result is incomplete: draw the provisional prefix with the preview tag.</summary>
    Provisional,

    /// <summary>Keep the last complete view, with no tag.</summary>
    Hold,

    /// <summary>Keep the last complete view, with the Updating tag: the hold has lasted <see cref="FillPolicy.UpdatingAfterMs"/>.</summary>
    Updating,
}

/// <summary>A frame's fill: <c>Fill(Target, ItemCap)</c> on the run.</summary>
/// <param name="Target">The progress unit count to fill towards: the progress while the result is behind it, else the maximum.</param>
/// <param name="ItemCap">The most items the frame may fill: the frame's cap, never more than the items in the units from the ready count to <see cref="Target"/>.</param>
public readonly record struct FillPlan(int Target, int ItemCap);

/// <summary>
/// The per-frame scheduling of a progressive lab (spec Q-009, rules 7, 9 and 10), over plain
/// numbers so every lab's page can reuse it with no engine type. Two calls a frame, timestamps
/// in milliseconds as arguments and no clock:
/// <list type="number">
/// <item><see cref="Plan"/> before the fill (no state change): up to the progress first, with the
/// preview cap during a continuous move, the refill cap after one (<see cref="FillChange.AfterMove"/>)
/// and the hold cap otherwise, then on towards the maximum with the refill cap after a move and
/// the hold cap otherwise; during a continuous move nothing more once the ready prefix reaches one
/// preview cap, until the next input or the release;</item>
/// <item><see cref="View"/> after it, from the ready count the run reports:
/// <see cref="FillView.Final"/> once the result covers the progress,
/// <see cref="FillView.Provisional"/> only during a continuous move, a hold for anything else.
/// The hold clock starts at the first stale frame and is not restarted by a newer change; after
/// <see cref="UpdatingAfterMs"/> the hold shows <see cref="FillView.Updating"/>. It clears when
/// the result is final (the transition starts) or when a continuous move takes over, and the next
/// hold starts afresh.</item>
/// </list>
/// </summary>
public sealed class FillPolicy
{
    /// <summary>How long a hold lasts, by frame timestamps, before it shows Updating (DEC-46).</summary>
    public const double UpdatingAfterMs = 1000;

    private readonly int _previewItemsPerFrame;
    private readonly int _holdItemsPerFrame;
    private readonly int _refillItemsPerFrame;

    /// <summary>
    /// A policy with the three per-frame item caps (rule 7): <paramref name="previewItemsPerFrame"/>
    /// for provisional frames, <paramref name="holdItemsPerFrame"/> for held frames and for
    /// filling on towards the maximum, and <paramref name="refillItemsPerFrame"/> for the fill
    /// after a continuous move (<see cref="FillChange.AfterMove"/>). All must be positive.
    /// </summary>
    public FillPolicy(int previewItemsPerFrame, int holdItemsPerFrame, int refillItemsPerFrame)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(previewItemsPerFrame);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(holdItemsPerFrame);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(refillItemsPerFrame);
        _previewItemsPerFrame = previewItemsPerFrame;
        _holdItemsPerFrame = holdItemsPerFrame;
        _refillItemsPerFrame = refillItemsPerFrame;
    }

    /// <summary>The timestamp of the hold's first stale frame, while a hold is running.</summary>
    public double? HoldStartMs { get; private set; }

    /// <summary>
    /// The fill for a frame whose run has <paramref name="ready"/> of <paramref name="max"/> units
    /// ready, at <paramref name="progress"/>, after a change of kind <paramref name="change"/>.
    /// One progress unit holds <paramref name="itemsPerUnit"/> items (spec Q-011: LAB02's current
    /// M; LAB01's 1), so the preview stop and the item cap are counted in items while the target
    /// stays in progress units. Changes no state.
    /// </summary>
    public FillPlan Plan(int ready, int max, int progress, FillChange change, int itemsPerUnit = 1)
    {
        Validate(ready, max, progress, change);
        ArgumentOutOfRangeException.ThrowIfLessThan(itemsPerUnit, 1);

        var behind = ready < progress;
        var target = behind ? progress : max;
        var provisional = behind && change == FillChange.Continuous;
        if (provisional && (long)ready * itemsPerUnit >= _previewItemsPerFrame)
        {
            // The provisional prefix for the current inputs is drawn: fill nothing until the next
            // input retargets the run or the release ends the move (task 15a) - the next input
            // would discard anything filled here.
            return new FillPlan(target, 0);
        }

        var cap = provisional ? _previewItemsPerFrame
            : change == FillChange.AfterMove ? _refillItemsPerFrame
            : _holdItemsPerFrame;
        return new FillPlan(target, (int)Math.Min(cap, (long)(target - ready) * itemsPerUnit));
    }

    /// <summary>
    /// What the frame at <paramref name="timestampMs"/> shows, from the ready count the run
    /// reports after its fill (<paramref name="readyAfterFill"/>); runs the hold clock.
    /// </summary>
    public FillView View(int readyAfterFill, int max, int progress, FillChange change, double timestampMs)
    {
        Validate(readyAfterFill, max, progress, change);

        if (readyAfterFill >= progress)
        {
            HoldStartMs = null;
            return FillView.Final;
        }

        if (change == FillChange.Continuous)
        {
            HoldStartMs = null;
            return FillView.Provisional;
        }

        HoldStartMs ??= timestampMs;
        return Playback.IsDue(HoldStartMs, timestampMs, UpdatingAfterMs) ? FillView.Updating : FillView.Hold;
    }

    private static void Validate(int ready, int max, int progress, FillChange change)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(max);
        ArgumentOutOfRangeException.ThrowIfNegative(ready);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ready, max);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, max);
        if (!Enum.IsDefined(change))
        {
            throw new ArgumentOutOfRangeException(nameof(change), change, null);
        }
    }
}
