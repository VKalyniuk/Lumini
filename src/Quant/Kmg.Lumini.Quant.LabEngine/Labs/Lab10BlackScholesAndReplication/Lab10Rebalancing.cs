namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's hedge rebalancing frequency on tab C; the value is the choice index of the
/// <c>rebal</c> parameter. <see cref="Lab10.StepsBetween"/> gives the trading days between two
/// rebalances.
/// </summary>
public enum Lab10Rebalancing
{
    /// <summary><c>daily</c>, index 0: every trading day.</summary>
    Daily = 0,

    /// <summary><c>weekly</c>, index 1: every 5 trading days.</summary>
    Weekly = 1,

    /// <summary><c>monthly</c>, index 2: every 21 trading days.</summary>
    Monthly = 2,

    /// <summary><c>quarterly</c>, index 3: every 63 trading days.</summary>
    Quarterly = 3,
}
