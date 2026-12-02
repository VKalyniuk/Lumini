namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB02's distribution; the value is the choice index of the <c>dist</c> parameter.</summary>
public enum Lab02Distribution
{
    /// <summary><c>normal</c>, index 0.</summary>
    Normal = 0,

    /// <summary><c>uniform</c>, index 1.</summary>
    Uniform = 1,

    /// <summary><c>exp</c>, index 2.</summary>
    Exponential = 2,

    /// <summary><c>binom</c>, index 3.</summary>
    Binomial = 3,

    /// <summary><c>pois</c>, index 4.</summary>
    Poisson = 4,

    /// <summary><c>cauchy</c>, index 5.</summary>
    Cauchy = 5,
}
