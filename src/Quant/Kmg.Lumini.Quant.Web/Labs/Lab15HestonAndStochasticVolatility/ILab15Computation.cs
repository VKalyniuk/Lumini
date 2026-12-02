using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB15's session seam over one refresh step (spec Q-069, *The per-lab contract*; the ENG-04
/// failure seam), as <see cref="ILab10Computation"/>: the run pattern's members the session calls -
/// retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/> (spec
/// Q-019) - and the drawn paths' run accessors the Paths charts read (spec Q-070, *The per-lab
/// contract*; tech-lead), <see cref="Spot"/>, <see cref="Variance"/> and <see cref="ReachedZero"/>,
/// and nothing else: every other value comes from the snapshot, its
/// <see cref="Lab15Snapshot.Smile"/>, <see cref="Lab15Snapshot.Surface"/>,
/// <see cref="Lab15Snapshot.Theory"/> and <see cref="Lab15Snapshot.Paths"/> included. The accessors
/// are read only while Paths is active, for paths below <see cref="Lab15PathsSnapshot.DrawnPathCount"/>.
/// The default, <see cref="Lab15RunComputation"/>, is one <see cref="Lab15Run"/>; a test passes its
/// own to make a step fail or to watch what the session asks for. On Smile a maturity of the term
/// structure costs one work item and the surface one more (41 in all, Q-067 R2).
/// </summary>
public interface ILab15Computation : ILabComputation<Lab15Parameters, Lab15Snapshot>
{
    /// <summary>
    /// Whether a continuous move is active (spec Q-071 rule 7; DEC-591): the session keeps it equal
    /// to <c>IsContinuousMove</c> - set when a continuous move starts, cleared by its release and by
    /// opening. On Smile a frame's fill stops at the drag ceiling while it is true and at the
    /// release ceiling otherwise; Paths ignores it.
    /// </summary>
    bool IsMoving { get; set; }

    /// <summary>
    /// The spot of drawn path <paramref name="path"/> at <paramref name="step"/>, S0 at step 0
    /// (<see cref="Lab15PathsRun.Spot"/>). Only while Paths is active.
    /// </summary>
    double Spot(int path, int step);

    /// <summary>
    /// The variance <c>v+</c> of drawn path <paramref name="path"/> at <paramref name="step"/>, v0
    /// at step 0 (<see cref="Lab15PathsRun.Variance"/>). Only while Paths is active.
    /// </summary>
    double Variance(int path, int step);

    /// <summary>
    /// Whether the variance of drawn path <paramref name="path"/> reached 0
    /// (<see cref="Lab15PathsRun.ReachedZero"/>). Only while Paths is active.
    /// </summary>
    bool ReachedZero(int path);
}
