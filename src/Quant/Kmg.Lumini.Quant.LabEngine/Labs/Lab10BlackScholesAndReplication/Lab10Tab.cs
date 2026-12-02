namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB10's tab; the value is the choice index of the <c>tab</c> parameter.</summary>
public enum Lab10Tab
{
    /// <summary><c>price</c>, index 0: tab A, the Black-Scholes price and Greeks.</summary>
    Price = 0,

    /// <summary><c>monte-carlo</c>, index 1: tab B, the Monte Carlo price.</summary>
    MonteCarlo = 1,

    /// <summary><c>hedging</c>, index 2: tab C, the delta hedge (spec Q-034).</summary>
    Hedging = 2,
}
