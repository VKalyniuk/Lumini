namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB15's tab; the value is the choice index of the <c>tab</c> parameter.</summary>
public enum Lab15Tab
{
    /// <summary><c>smile</c>, index 0: the implied-volatility smile, term structure and surface; no progress.</summary>
    Smile = 0,

    /// <summary><c>paths</c>, index 1: the Monte Carlo check of the semi-closed form (spec Q-068).</summary>
    Paths = 1,
}
