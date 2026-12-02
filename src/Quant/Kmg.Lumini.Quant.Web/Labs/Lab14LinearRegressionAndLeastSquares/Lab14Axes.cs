namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB14's held axes (spec Q-066, *The per-lab contract*, *The scatter*): the scatter's x and y
/// ranges and the residual plot's y half-range, held together, so any drag holds them at its start
/// (rule 2, DS-19). The SSE map's axes are the trial sliders' fixed ranges, so they are not held.
/// </summary>
/// <param name="XMin">The scatter's lowest x: -3.3, or -6.6 with the extra point.</param>
/// <param name="XMax">The scatter's highest x: 3.3, or 6.6 with the extra point.</param>
/// <param name="YMin">The scatter's lowest y.</param>
/// <param name="YMax">The scatter's highest y.</param>
/// <param name="ResidualMax">The residual plot's y half-range: its y runs over +-ResidualMax.</param>
public readonly record struct Lab14Axes(
    double XMin,
    double XMax,
    double YMin,
    double YMax,
    double ResidualMax);
