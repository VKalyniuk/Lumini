namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// The status of a recovered quote cell (spec Q-037 Domain item 6): the first failing rule in
/// this order, or <see cref="Valid"/> when none fails.
/// </summary>
public enum Lab11CellStatus : byte
{
    /// <summary>Every rule passes; the recovered volatility is defined.</summary>
    Valid = 0,

    /// <summary>The cell is on the quote grid's edge (<c>m</c> 0 or 49, <c>q</c> 0 or 50): no central difference.</summary>
    Edge = 1,

    /// <summary>The strike convexity is below <c>1e-6</c> per unit <c>K^2</c>, or not a number.</summary>
    LowConvexity = 2,

    /// <summary>The maturity derivative is negative.</summary>
    NegativeCalendar = 3,

    /// <summary>Dupire's ratio is not finite.</summary>
    NotFinite = 4,

    /// <summary>Dupire's ratio is negative.</summary>
    Negative = 5,
}
