namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's implied volatility (spec Q-067 Domain 5): the out-of-the-money price from Lewis's
/// integral J directly - the put <c>K e^(-rT) - J</c> for <c>K &lt;= F</c>, else the call
/// <c>S0 - J</c>, no parity subtraction - inverted by
/// <see cref="BlackScholes.TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/>.
/// Undefined with <see cref="NoImpliedVolatility"/> when that price is below
/// <c>max(ImpliedPriceFloor S0, TruncationFloorMultiple E)</c> or cannot be inverted.
/// </summary>
internal static class Lab15ImpliedVolatility
{
    /// <summary>The implied volatility at <paramref name="strike"/> priced on <paramref name="nodes"/>.</summary>
    public static Estimate Of(in Lab15Model m, double strike, double maturity, Lab15Nodes nodes) =>
        FromIntegral(m, strike, maturity, Lab15Heston.Integral(m, maturity, nodes, strike), nodes.TruncationBound);

    /// <summary>
    /// The implied volatility from Lewis's integral <paramref name="integral"/>, priced on a set
    /// whose truncation bound is <paramref name="truncationBound"/>.
    /// </summary>
    public static Estimate FromIntegral(
        in Lab15Model m, double strike, double maturity, double integral, double truncationBound)
    {
        var forward = m.Spot * Math.Exp(m.Rate * maturity);
        var (type, price) = strike <= forward
            ? (OptionType.Put, strike * Math.Exp(-m.Rate * maturity) - integral)
            : (OptionType.Call, m.Spot - integral);
        var floor = Math.Max(Lab15.ImpliedPriceFloor * m.Spot, Lab15.TruncationFloorMultiple * truncationBound);
        if (!(price >= floor)
            || !BlackScholes.TryImpliedVolatility(type, price, m.Spot, strike, maturity, m.Rate, out var volatility))
        {
            return Estimate.Undefined(new NoImpliedVolatility());
        }

        return Estimate.Of(volatility);
    }
}
