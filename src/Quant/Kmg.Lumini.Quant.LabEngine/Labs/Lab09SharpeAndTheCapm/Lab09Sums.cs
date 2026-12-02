namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB09's aggregates at one prefix of <see cref="K"/> periods (spec Q-030 Domain item 3): the
/// bivariate Welford sums over the base normals, folded in period order. <see cref="ZbarX"/> and
/// <see cref="Sxx"/> are the market's mean and sum of squared deviations; per asset <c>a</c>
/// (0 the studied asset, 1..5 the Security Market Line assets in <see cref="Lab09.SmlBetas"/>
/// order) <c>Zbar_a</c> is its mean and <c>Sx_a</c> its sum of cross deviations with the market;
/// <see cref="S00"/> is asset 0's sum of squared deviations. All 0 at <c>K = 0</c>.
/// </summary>
internal readonly record struct Lab09Sums(
    int K,
    double ZbarX,
    double Sxx,
    double Zbar0,
    double Zbar1,
    double Zbar2,
    double Zbar3,
    double Zbar4,
    double Zbar5,
    double Sx0,
    double Sx1,
    double Sx2,
    double Sx3,
    double Sx4,
    double Sx5,
    double S00)
{
    /// <summary>The mean of asset <paramref name="a"/>'s base normals, <c>a</c> in <c>0..5</c>.</summary>
    public double ZbarOf(int a) => a switch
    {
        0 => Zbar0,
        1 => Zbar1,
        2 => Zbar2,
        3 => Zbar3,
        4 => Zbar4,
        5 => Zbar5,
        _ => throw new ArgumentOutOfRangeException(nameof(a), a, "The asset must be 0..5."),
    };

    /// <summary>Asset <paramref name="a"/>'s sum of cross deviations with the market, <c>a</c> in <c>0..5</c>.</summary>
    public double SxOf(int a) => a switch
    {
        0 => Sx0,
        1 => Sx1,
        2 => Sx2,
        3 => Sx3,
        4 => Sx4,
        5 => Sx5,
        _ => throw new ArgumentOutOfRangeException(nameof(a), a, "The asset must be 0..5."),
    };
}
