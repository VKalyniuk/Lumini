namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The stages of a LAB11 run, in work order (spec Q-037 Domain item 8). A stage is complete when
/// its last work item is; a snapshot exposes only complete stages.
/// </summary>
[Flags]
public enum Lab11Stages
{
    /// <summary>No stage complete.</summary>
    None = 0,

    /// <summary>The forward Dupire solve, 100 steps: <see cref="Lab11Snapshot.Price"/>.</summary>
    Forward = 1,

    /// <summary>The 50 quote rows (noise and smoothing): <see cref="Lab11Snapshot.Quote"/> and the checks.</summary>
    Quotes = 2,

    /// <summary>The 50 recovered rows: Dupire's ratio and the mask.</summary>
    Recovered = 4,

    /// <summary>The 100 repricing steps on the recovered surface.</summary>
    Repriced = 8,

    /// <summary>The 2 550 implied-volatility inversions.</summary>
    Implied = 16,
}
