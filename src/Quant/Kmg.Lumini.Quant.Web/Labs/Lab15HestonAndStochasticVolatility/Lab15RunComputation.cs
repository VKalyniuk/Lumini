using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// The default <see cref="ILab15Computation"/>: one <see cref="Lab15Run"/>, created by the first
/// <see cref="Retarget"/> with <see cref="Lab15Run.Unfilled"/> - never the filling constructor -
/// so creating it computes no item (<see cref="Ready"/> is 0; DEC-54). A full fill before the stage
/// is live is the session's explicit <see cref="Fill"/>. The session's caps count path-steps (spec
/// Q-070, *Caps*): a frame's fill on Smile gets them divided by the Smile item weight and also stops
/// between steps, inside an item if need be, at a ceiling in phi-equivalents (spec Q-069, rule 1;
/// Q-071 rule 7): the drag ceiling while <see cref="IsMoving"/>, the release ceiling otherwise
/// (DEC-591); the complete fill has none, and on Paths the run gets the path-steps as they are.
/// </summary>
/// <param name="dragCharacteristicFunctionsPerFrame">
/// The phi-equivalents one frame's fill may spend during a continuous move before it stops between
/// steps (default <see cref="DefaultDragCharacteristicFunctionsPerFrame"/>); a test passes its
/// own, as it injects <see cref="FillPolicy"/>'s caps.
/// </param>
/// <param name="releaseCharacteristicFunctionsPerFrame">
/// The phi-equivalents one frame's fill may spend otherwise - after the release, a discrete change
/// or opening (default <see cref="DefaultReleaseCharacteristicFunctionsPerFrame"/>).
/// </param>
public sealed class Lab15RunComputation(
    int dragCharacteristicFunctionsPerFrame = Lab15RunComputation.DefaultDragCharacteristicFunctionsPerFrame,
    int releaseCharacteristicFunctionsPerFrame = Lab15RunComputation.DefaultReleaseCharacteristicFunctionsPerFrame)
    : ILab15Computation
{
    /// <summary>
    /// The default ceiling of one frame's fill during a continuous move, in phi-equivalents:
    /// <see cref="Lab15Session.DragCharacteristicFunctionsPerFrame"/> (spec Q-071 rule 15, DEC-591).
    /// </summary>
    public const int DefaultDragCharacteristicFunctionsPerFrame = Lab15Session.DragCharacteristicFunctionsPerFrame;

    /// <summary>
    /// The default ceiling of one frame's fill otherwise, in phi-equivalents:
    /// <see cref="Lab15Session.ReleaseCharacteristicFunctionsPerFrame"/> (spec Q-071 rule 15, DEC-591).
    /// </summary>
    public const int DefaultReleaseCharacteristicFunctionsPerFrame = Lab15Session.ReleaseCharacteristicFunctionsPerFrame;

    private readonly int _dragCeiling = dragCharacteristicFunctionsPerFrame > 0
        ? dragCharacteristicFunctionsPerFrame
        : throw new ArgumentOutOfRangeException(
            nameof(dragCharacteristicFunctionsPerFrame), dragCharacteristicFunctionsPerFrame, "The ceiling must be positive.");

    private readonly int _releaseCeiling = releaseCharacteristicFunctionsPerFrame > 0
        ? releaseCharacteristicFunctionsPerFrame
        : throw new ArgumentOutOfRangeException(
            nameof(releaseCharacteristicFunctionsPerFrame), releaseCharacteristicFunctionsPerFrame, "The ceiling must be positive.");

    private Lab15Run? _run;

    /// <inheritdoc />
    public bool IsMoving { get; set; }

    /// <inheritdoc />
    public int Ready => _run?.Ready ?? 0;

    /// <inheritdoc />
    public int Max => _run?.Max ?? 0;

    /// <inheritdoc />
    public void Retarget(Lab15Parameters parameters, Seed seed)
    {
        if (_run is null)
        {
            _run = Lab15Run.Unfilled(parameters, seed);
        }
        else
        {
            _run.Retarget(parameters, seed);
        }
    }

    /// <summary>
    /// Extends the active tab's ready prefix towards <paramref name="target"/> within
    /// <paramref name="maxItems"/> session items, path-steps (spec Q-070, *Caps*). On Smile a work
    /// item costs <see cref="Lab15Session.SmileItemWeight"/> path-steps, so a frame's fill gets
    /// <c>maxItems</c> divided by the weight finished items and stops between steps at the drag
    /// ceiling while <see cref="IsMoving"/>, at the release ceiling otherwise, so it may end inside
    /// an item; the complete fill (<paramref name="maxItems"/> is <see cref="int.MaxValue"/>,
    /// <c>LabSession</c>'s) is passed unchanged, with no ceiling. On Paths the run gets
    /// <paramref name="maxItems"/> path-steps.
    /// </summary>
    public int Fill(int target, int maxItems) =>
        Run.Tab == Lab15Tab.Paths || maxItems == int.MaxValue
            ? Run.Fill(target, maxItems)
            : Run.Fill(target, maxItems / Lab15Session.SmileItemWeight, IsMoving ? _dragCeiling : _releaseCeiling);

    /// <inheritdoc />
    public Lab15Snapshot Snapshot(int progress) => Run.Snapshot(progress);

    /// <inheritdoc />
    public Lab15Snapshot Provisional(int progress) => Run.Provisional(progress);

    /// <inheritdoc />
    public double Spot(int path, int step) => PathsRun.Spot(path, step);

    /// <inheritdoc />
    public double Variance(int path, int step) => PathsRun.Variance(path, step);

    /// <inheritdoc />
    public bool ReachedZero(int path) => PathsRun.ReachedZero(path);

    private Lab15PathsRun PathsRun =>
        Run.PathsRun ?? throw new InvalidOperationException("The Paths tab has not been active in the LAB15 computation.");

    private Lab15Run Run =>
        _run ?? throw new InvalidOperationException("Retarget the LAB15 computation before filling it.");
}
