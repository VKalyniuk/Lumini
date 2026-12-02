namespace Kmg.Lumini.Quant.LabEngine.Parameters;

/// <summary>
/// A constraint between two parameters: it holds when <c>upper - lower &gt;= MinGap - 1e-9</c>,
/// and is checked only when both ends apply. The tolerance keeps a width typed as exactly
/// <see cref="MinGap"/> (such as <c>a = 0.1</c>, <c>b = 0.11</c>) valid despite rounding.
/// </summary>
public sealed record Constraint(string LowerId, string UpperId, double MinGap)
{
    /// <summary>The rounding tolerance subtracted from <see cref="MinGap"/>.</summary>
    public const double Tolerance = 1e-9;

    /// <summary>Whether the constraint holds for the given lower and upper values.</summary>
    public bool Holds(double lower, double upper) => upper - lower >= MinGap - Tolerance;
}
