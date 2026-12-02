namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>Which LAB11 surface the page shows; the value is the choice index of the <c>surface</c> parameter.</summary>
public enum Lab11Surface
{
    /// <summary><c>local</c>, index 0: the true local volatility.</summary>
    Local = 0,

    /// <summary><c>price</c>, index 1: the call prices.</summary>
    Price = 1,

    /// <summary><c>implied</c>, index 2: the implied volatility of the quotes.</summary>
    Implied = 2,

    /// <summary><c>recovered</c>, index 3: the local volatility recovered by Dupire's formula.</summary>
    Recovered = 3,

    /// <summary><c>error</c>, index 4: the recovered minus the true local volatility, in absolute value.</summary>
    Error = 4,
}
