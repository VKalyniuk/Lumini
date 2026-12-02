namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB10's tab B shows after the first <c>k</c> paths (spec Q-033 Domain item 2): the Monte
/// Carlo estimate of the discounted payoff's mean, its standard error, its error from the target
/// and that error in standard errors, the histogram of the terminal prices, the number of paths
/// that end in the money and the theory. Every object in it is fresh and owned by the caller; it
/// depends only on the parameters, the seed and the prefix.
/// </summary>
public sealed class Lab10MonteCarloSnapshot
{
    internal Lab10MonteCarloSnapshot(
        int progress,
        int prefix,
        Estimate estimate,
        Estimate standardError,
        Estimate error,
        Estimate errorInStandardErrors,
        ContinuousHistogram terminal,
        int inTheMoney,
        Lab10MonteCarloTheory theory)
    {
        Progress = progress;
        Prefix = prefix;
        Estimate = estimate;
        StandardError = standardError;
        Error = error;
        ErrorInStandardErrors = errorInStandardErrors;
        Terminal = terminal;
        InTheMoney = inTheMoney;
        Theory = theory;
    }

    /// <summary>The progress shown, <c>k</c>: the paths.</summary>
    public int Progress { get; }

    /// <summary>
    /// The paths folded into every value: <see cref="Progress"/> in a final snapshot,
    /// <c>min(k, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken over fewer paths than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The mean discounted payoff over the paths; undefined, needing 1 path, at 0 paths.</summary>
    public Estimate Estimate { get; }

    /// <summary>
    /// The sample standard deviation of the discounted payoffs over the square root of the paths;
    /// undefined, needing 2 paths, below 2.
    /// </summary>
    public Estimate StandardError { get; }

    /// <summary>
    /// <c>|Estimate - Theory.Expected|</c>: the error from the price under Q, from the expected
    /// discounted payoff under P; undefined, needing 1 path, at 0 paths.
    /// </summary>
    public Estimate Error { get; }

    /// <summary>
    /// <see cref="Error"/> over <see cref="StandardError"/>; undefined, needing 2 paths, below 2,
    /// and with <see cref="NoSpread"/> when the standard error is 0.
    /// </summary>
    public Estimate ErrorInStandardErrors { get; }

    /// <summary>
    /// The histogram of the terminal prices <c>S_T</c>, one per path, in
    /// <see cref="Lab10.TerminalBinCount"/> bins over <see cref="Lab10MonteCarloTheory.TerminalRange"/>
    /// (DEC-275); prices outside it in Below and Above. A copy the caller owns.
    /// </summary>
    public ContinuousHistogram Terminal { get; }

    /// <summary>The number of paths whose payoff is above 0: <c>S_T &gt; K</c> for a call, <c>S_T &lt; K</c> for a put.</summary>
    public int InTheMoney { get; }

    /// <summary>The theoretical values for the current parameters.</summary>
    public Lab10MonteCarloTheory Theory { get; }
}
