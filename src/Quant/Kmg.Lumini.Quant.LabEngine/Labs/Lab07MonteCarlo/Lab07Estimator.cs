namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>LAB07's estimator of pi; the value is the choice index of the <c>est</c> parameter.</summary>
public enum Lab07Estimator
{
    /// <summary><c>hit</c>, index 0: hit-or-miss, <c>4 H_k / k</c>.</summary>
    HitOrMiss = 0,

    /// <summary><c>mean</c>, index 1: the mean value of the heights <c>4 sqrt(1 - U1^2)</c>, <c>S_k / k</c>.</summary>
    MeanValue = 1,
}
