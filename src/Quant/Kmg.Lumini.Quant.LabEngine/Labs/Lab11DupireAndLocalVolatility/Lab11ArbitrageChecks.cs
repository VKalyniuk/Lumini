namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The no-arbitrage checks on the smoothed quotes (spec Q-037 Domain item 9), each with an
/// absolute slack of <c>1e-10</c>: the number of quotes outside the price bounds, of strike-neighbour
/// pairs that are not monotone, of strike triples that are not convex and of maturity-neighbour
/// pairs whose price falls.
/// </summary>
public sealed record Lab11ArbitrageChecks(
    int BoundViolations,
    int MonotonicityViolations,
    int ConvexityViolations,
    int CalendarViolations)
{
    /// <summary><c>true</c> when no check fails.</summary>
    public bool AllPass =>
        BoundViolations == 0 && MonotonicityViolations == 0 && ConvexityViolations == 0 && CalendarViolations == 0;
}
