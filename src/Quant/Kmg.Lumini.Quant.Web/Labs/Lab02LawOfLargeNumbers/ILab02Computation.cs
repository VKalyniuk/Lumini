using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// <see cref="Lab02Session"/>'s seam over one refresh step (spec Q-011, *C# types*; the ENG-04
/// failure seam), matching <see cref="ILab01Computation"/>: the run pattern's members the session
/// calls - retarget, fill, snapshot, from <see cref="ILabComputation{TParameters, TSnapshot}"/>
/// (spec Q-019) - plus <see cref="RunningMean"/> and <see cref="Sequences"/> for the chart model.
/// The default, <see cref="Lab02RunComputation"/>, is one <see cref="Lab02Run"/>; a test passes
/// its own to make a step fail or to watch what the session asks for. A fill counts observations
/// across all sequences.
/// </summary>
public interface ILab02Computation : ILabComputation<Lab02Parameters, Lab02Snapshot>
{
    /// <summary>The current number of sequences, M (<see cref="Lab02Run.Sequences"/>); 0 before the first <c>Retarget</c>.</summary>
    int Sequences { get; }

    /// <summary>The running mean of sequence <paramref name="sequence"/> over its first <paramref name="k"/> observations, <paramref name="k"/> at most <c>Ready</c> (<see cref="Lab02Run.RunningMean"/>).</summary>
    double RunningMean(int sequence, int k);
}
