namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// One LAB04 replicate's confidence interval for mu (engine v1 LAB04 item 3): the bounds
/// <c>xbar_r +- q s_r / sqrt(n)</c> and whether it covers the true mu. <see cref="Covered"/> is the
/// standard-form test <c>abs(m_r) &lt;= q s0_r / sqrt(n)</c>, normatively; comparing
/// <see cref="Lower"/> and <see cref="Upper"/> with mu agrees with it except within rounding of the
/// edge, so a caller reads the flag, never the comparison (spec Q-015, R4).
/// </summary>
/// <param name="Replicate">The 0-based replicate index; doc 04's replicate <c>Replicate + 1</c>.</param>
/// <param name="Lower">The lower bound, <c>mu + sigma (m_r - h0_r)</c>.</param>
/// <param name="Upper">The upper bound, <c>mu + sigma (m_r + h0_r)</c>.</param>
/// <param name="Covered"><c>true</c> when the closed interval covers mu (DEC-75).</param>
public sealed record Lab04Interval(int Replicate, double Lower, double Upper, bool Covered);
