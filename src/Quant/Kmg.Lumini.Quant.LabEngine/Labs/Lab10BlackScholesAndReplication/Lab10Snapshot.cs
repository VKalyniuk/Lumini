namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// What LAB10 shows at a progress on the active tab (spec Q-033, *Types*): tab A's pricing on
/// every tab and at every progress, tab B's Monte Carlo snapshot on tab B and tab C's hedge
/// snapshot on tab C (spec Q-034). Every object in it is fresh and owned by the caller.
/// </summary>
public sealed class Lab10Snapshot
{
    internal Lab10Snapshot(
        Lab10Tab tab,
        Lab10Pricing pricing,
        Lab10MonteCarloSnapshot? monteCarlo,
        Lab10HedgeSnapshot? hedge,
        int progress,
        int prefix)
    {
        Tab = tab;
        Pricing = pricing;
        MonteCarlo = monteCarlo;
        Hedge = hedge;
        Progress = progress;
        Prefix = prefix;
    }

    /// <summary>The active tab.</summary>
    public Lab10Tab Tab { get; }

    /// <summary>Tab A's price, Greeks and parity for the current parameters, on every tab and progress.</summary>
    public Lab10Pricing Pricing { get; }

    /// <summary>Tab B's snapshot at the same progress and prefix on tab B; <c>null</c> on another tab.</summary>
    public Lab10MonteCarloSnapshot? MonteCarlo { get; }

    /// <summary>Tab C's snapshot at the same progress and prefix on tab C; <c>null</c> on another tab.</summary>
    public Lab10HedgeSnapshot? Hedge { get; }

    /// <summary>The progress shown, in the active tab's unit.</summary>
    public int Progress { get; }

    /// <summary>
    /// The computed prefix every value is taken at: <see cref="Progress"/> in a final snapshot,
    /// <c>min(progress, Ready)</c> in a provisional one.
    /// </summary>
    public int Prefix { get; }

    /// <summary><c>true</c> when the values are taken at a smaller prefix than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;
}
