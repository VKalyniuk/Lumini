namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The lab engine's version (ENG-44). Any change that can alter a generated value - a stream
/// key, a draw, a statistic - bumps it; adding a function does not.
/// </summary>
public static class EngineVersion
{
    /// <summary>Engine version 1, as specified in spec Q-003 (Engine v1).</summary>
    public const int Current = 1;
}
