namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB10's tab C shows at step <c>k</c> (spec Q-034 Domain item 5): the hedge errors
/// <c>e_k = Pi_k - C_k</c> of all M paths for the selected rebalancing frequency - their mean,
/// standard deviation, standard error and histogram - the standard deviation of every frequency,
/// the rebalances so far and the theory. Every object in it is fresh and owned by the caller; it
/// depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab10HedgeSnapshot
{
    internal Lab10HedgeSnapshot(
        int progress,
        int prefix,
        int paths,
        Lab10Rebalancing rebalancing,
        double time,
        int rebalancesSoFar,
        Estimate meanError,
        Estimate errorStandardDeviation,
        Estimate errorStandardError,
        ContinuousHistogram errors,
        IReadOnlyList<Estimate> standardDeviationByFrequency,
        IReadOnlyList<int> rebalancesByFrequency,
        Lab10HedgeTheory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Paths = paths;
        Rebalancing = rebalancing;
        Time = time;
        RebalancesSoFar = rebalancesSoFar;
        MeanError = meanError;
        ErrorStandardDeviation = errorStandardDeviation;
        ErrorStandardError = errorStandardError;
        Errors = errors;
        StandardDeviationByFrequency = standardDeviationByFrequency;
        RebalancesByFrequency = rebalancesByFrequency;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the steps.</summary>
    public int Progress { get; }

    /// <summary>
    /// The step every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at an earlier step than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The number of hedged paths, M.</summary>
    public int Paths { get; }

    /// <summary>The selected rebalancing frequency.</summary>
    public Lab10Rebalancing Rebalancing { get; }

    /// <summary>The time of the prefix, <c>k T / n</c> in years; 0 when disabled.</summary>
    public double Time { get; }

    /// <summary>The selected frequency's rebalancing dates up to the prefix, the start included; 0 when disabled.</summary>
    public int RebalancesSoFar { get; }

    /// <summary>
    /// The mean hedge error over all M paths at the prefix for the selected frequency; undefined
    /// with <see cref="NoTimeOrVolatility"/> when disabled.
    /// </summary>
    public Estimate MeanError { get; }

    /// <summary>
    /// The sample standard deviation (divisor <c>M - 1</c>) of the hedge errors; undefined,
    /// needing 2 paths, at M = 1, and with <see cref="NoTimeOrVolatility"/> when disabled.
    /// </summary>
    public Estimate ErrorStandardDeviation { get; }

    /// <summary><see cref="ErrorStandardDeviation"/> over <c>sqrt(M)</c>; undefined as it is.</summary>
    public Estimate ErrorStandardError { get; }

    /// <summary>
    /// The histogram of the selected frequency's hedge errors, one per path, in 40 bins over
    /// <see cref="Lab10HedgeTheory.ErrorRange"/>; errors outside it in Below and Above; empty when
    /// disabled. A copy the caller owns.
    /// </summary>
    public ContinuousHistogram Errors { get; }

    /// <summary>
    /// <see cref="ErrorStandardDeviation"/> for each frequency at the prefix, four in
    /// <see cref="Lab10Rebalancing"/> order.
    /// </summary>
    public IReadOnlyList<Estimate> StandardDeviationByFrequency { get; }

    /// <summary>
    /// The rebalancing dates up to the prefix for each frequency, <c>floor(k / StepsBetween(f)) + 1</c>
    /// at most <see cref="Lab10HedgeTheory.RebalancesOf"/>, four in <see cref="Lab10Rebalancing"/>
    /// order; 0 when disabled.
    /// </summary>
    public IReadOnlyList<int> RebalancesByFrequency { get; }

    /// <summary>Whether the tab has no diffusion, as <see cref="Lab10HedgeTheory.IsDisabled"/>.</summary>
    public bool IsDisabled => Theory.IsDisabled;

    /// <summary>The theoretical values for the current parameters and the selected frequency.</summary>
    public Lab10HedgeTheory Theory { get; }
}
