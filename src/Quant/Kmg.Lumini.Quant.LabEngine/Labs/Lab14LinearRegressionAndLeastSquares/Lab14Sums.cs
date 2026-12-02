namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB14's aggregates at one prefix of <see cref="K"/> drawn points (spec Q-065 Domain item 3): the
/// trivariate Welford sums over <c>(x, eps, a)</c> with <c>a = |x| eps</c>, folded in point order.
/// <see cref="XBar"/>, <see cref="EBar"/> and <see cref="ABar"/> are the three means; <see cref="Sxx"/>,
/// <see cref="Sxe"/>, <see cref="Sxa"/>, <see cref="See"/>, <see cref="Sea"/> and <see cref="Saa"/>
/// the six sums of cross deviations. All 0 at <c>K = 0</c>.
/// </summary>
internal readonly record struct Lab14Sums(
    int K,
    double XBar,
    double EBar,
    double ABar,
    double Sxx,
    double Sxe,
    double Sxa,
    double See,
    double Sea,
    double Saa);
