namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// One LAB05 replicate's z test (spec Q-018 Domain items 3 and 6): its statistic
/// <c>Z = sqrt(n) (xbar - mu0) / sigma</c>, its two-sided p-value <c>2 Phi(-|Z|)</c> and its
/// rejection flag <c>|Z| &gt; z_(1-alpha/2)</c>, strict. The flag is normative: the p-value may
/// disagree with it only within about 1e-13 relative of the rejection edge.
/// </summary>
/// <param name="Replicate">The 0-based replicate index.</param>
/// <param name="Z">The standardised test statistic.</param>
/// <param name="PValue">The two-sided p-value, <c>2 * Normal.Cdf(-Math.Abs(Z))</c>.</param>
/// <param name="Rejected">Whether the test rejects H0: <c>|Z| &gt; CriticalValue</c>.</param>
public sealed record Lab05Test(int Replicate, double Z, double PValue, bool Rejected);
