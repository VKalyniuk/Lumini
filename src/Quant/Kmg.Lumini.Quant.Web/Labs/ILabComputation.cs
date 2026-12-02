using Kmg.Lumini.Quant.LabEngine;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// A lab session's seam over one refresh step (spec Q-019, Contracts; the ENG-04 failure seam):
/// the run pattern's members <see cref="LabSession{TParameters, TSnapshot, TResult, TComputation}"/>
/// calls - retarget, fill, snapshot. Each lab's own interface derives from it and adds the running
/// accessors its chart model reads; a test passes its own to make a step fail or to watch what
/// the session asks for.
/// </summary>
/// <typeparam name="TParameters">The lab's typed parameters.</typeparam>
/// <typeparam name="TSnapshot">The lab's snapshot.</typeparam>
public interface ILabComputation<TParameters, TSnapshot>
{
    /// <summary>The leading progress units folded in for the current inputs.</summary>
    int Ready { get; }

    /// <summary>The largest progress; 0 before the first <see cref="Retarget"/>.</summary>
    int Max { get; }

    /// <summary>Moves to new inputs without computing any observation.</summary>
    void Retarget(TParameters parameters, Seed seed);

    /// <summary>
    /// Extends the ready prefix towards <paramref name="target"/>, at most
    /// <paramref name="maxItems"/> items; returns the new <see cref="Ready"/>.
    /// </summary>
    int Fill(int target, int maxItems);

    /// <summary>The complete snapshot at <paramref name="progress"/>, at most <see cref="Ready"/>.</summary>
    TSnapshot Snapshot(int progress);

    /// <summary>The snapshot to draw while filling.</summary>
    TSnapshot Provisional(int progress);
}
