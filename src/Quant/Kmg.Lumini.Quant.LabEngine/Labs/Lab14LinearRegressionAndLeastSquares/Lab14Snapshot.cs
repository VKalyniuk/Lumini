namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB14 shows at progress <c>k</c> (spec Q-065 Domain items 4 to 9): the least-squares fit
/// through the shown points - the first <c>k</c> drawn points, plus the extra point when it is on -
/// with, for the extra point, the fit without it and its leverage, the trial line's sum of squares
/// and the theory. Every object in it is fresh and owned by the caller; it depends only on the
/// parameters, the seed and the prefix.
/// </summary>
public sealed class Lab14Snapshot
{
    internal Lab14Snapshot(
        int progress,
        int prefix,
        int points,
        Lab14Fit fit,
        Lab14Fit? fitWithoutExtra,
        Estimate? extraLeverage,
        Estimate trialSse,
        Lab14Theory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Points = points;
        Fit = fit;
        FitWithoutExtra = fitWithoutExtra;
        ExtraLeverage = extraLeverage;
        TrialSse = trialSse;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the number of drawn points.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at fewer points than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The run's number of drawn points, n.</summary>
    public int Points { get; }

    /// <summary>The fit through the shown points: the drawn prefix, plus the extra point when it is on.</summary>
    public Lab14Fit Fit { get; }

    /// <summary>The fit through the drawn prefix alone; <c>null</c> when the extra point is off.</summary>
    public Lab14Fit? FitWithoutExtra { get; }

    /// <summary>
    /// The extra point's leverage <c>1/m + (x_o - XMean)^2 / Sxx</c> over the shown sample (LAB14-4);
    /// <c>null</c> when the extra point is off.
    /// </summary>
    public Estimate? ExtraLeverage { get; }

    /// <summary>
    /// The trial line's sum of squares, <c>Fit.SseAt(c0, c1)</c>; undefined, needing 1 point, when
    /// no point is shown.
    /// </summary>
    public Estimate TrialSse { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab14Theory Theory { get; }
}
