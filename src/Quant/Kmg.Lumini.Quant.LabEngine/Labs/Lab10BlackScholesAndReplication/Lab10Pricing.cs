namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's tab A for the current parameters (spec Q-033 Domain item 5): the Black-Scholes price
/// of the chosen option, its Greeks, the call and put prices with put-call parity, and the value
/// curve over <see cref="SpotRange"/>. The Greeks are defined only with a diffusion,
/// <c>v = sigma sqrt(T) &gt; 0</c> as computed; otherwise, or where a Greek is not finite, they are
/// undefined with <see cref="NoTimeOrVolatility"/> (DEC-276). Nothing reads mu (LAB10-2).
/// </summary>
public sealed record Lab10Pricing
{
    private static readonly Estimate NoTimeOrVolatility = Estimate.Undefined(new NoTimeOrVolatility());

    private readonly OptionType _type;
    private readonly double _strike;
    private readonly double _maturity;
    private readonly double _rate;
    private readonly double _volatility;

    private Lab10Pricing(Lab10Parameters parameters)
    {
        _type = parameters.Type;
        _strike = parameters.Strike;
        _maturity = parameters.Maturity;
        _rate = parameters.Rate;
        _volatility = parameters.Volatility;

        var spot = parameters.Spot;
        CallPrice = BlackScholes.Price(OptionType.Call, spot, _strike, _maturity, _rate, _volatility);
        PutPrice = BlackScholes.Price(OptionType.Put, spot, _strike, _maturity, _rate, _volatility);
        Price = _type == OptionType.Call ? CallPrice : PutPrice;
        ParityLeft = CallPrice - PutPrice;
        ParityRight = spot - _strike * Math.Exp(-_rate * _maturity);
        ParityDifference = ParityLeft - ParityRight;
        SpotRange = (0.25 * _strike, 2.0 * _strike);

        if (BlackScholes.HasDiffusion(_maturity, _volatility))
        {
            Delta = Greek(BlackScholes.Delta(_type, spot, _strike, _maturity, _rate, _volatility));
            Gamma = Greek(BlackScholes.Gamma(_type, spot, _strike, _maturity, _rate, _volatility));
            Vega = Greek(BlackScholes.Vega(_type, spot, _strike, _maturity, _rate, _volatility));
            Theta = Greek(BlackScholes.Theta(_type, spot, _strike, _maturity, _rate, _volatility));
        }
        else
        {
            Delta = NoTimeOrVolatility;
            Gamma = NoTimeOrVolatility;
            Vega = NoTimeOrVolatility;
            Theta = NoTimeOrVolatility;
        }
    }

    /// <summary>The price of the chosen option, <see cref="CallPrice"/> or <see cref="PutPrice"/>.</summary>
    public double Price { get; }

    /// <summary>The chosen option's delta <c>dV/dS0</c>; undefined with <see cref="LabEngine.NoTimeOrVolatility"/> without a diffusion.</summary>
    public Estimate Delta { get; }

    /// <summary>The gamma <c>d2V/dS0^2</c>; undefined without a diffusion or where it is not finite.</summary>
    public Estimate Gamma { get; }

    /// <summary>The vega <c>dV/dsigma</c> per unit sigma; undefined without a diffusion or where it is not finite.</summary>
    public Estimate Vega { get; }

    /// <summary>The chosen option's theta <c>dV/dt</c> per year; undefined without a diffusion or where it is not finite.</summary>
    public Estimate Theta { get; }

    /// <summary>The call's price.</summary>
    public double CallPrice { get; }

    /// <summary>The put's price.</summary>
    public double PutPrice { get; }

    /// <summary>The left side of put-call parity, <c>C - P</c>.</summary>
    public double ParityLeft { get; }

    /// <summary>The right side of put-call parity, <c>S0 - K e^(-rT)</c>.</summary>
    public double ParityRight { get; }

    /// <summary><see cref="ParityLeft"/> minus <see cref="ParityRight"/>; 0 up to rounding (LAB10-1).</summary>
    public double ParityDifference { get; }

    /// <summary>The spot range of the value curve, <c>[0.25 K, 2 K]</c>.</summary>
    public (double Lower, double Upper) SpotRange { get; }

    /// <summary>The tab A values for <paramref name="parameters"/>.</summary>
    public static Lab10Pricing For(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return new Lab10Pricing(parameters);
    }

    /// <summary>The chosen option's value today at spot <paramref name="spot"/>, every other input kept.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="spot"/> is not finite or not above 0.</exception>
    public double ValueAt(double spot) => BlackScholes.Price(_type, spot, _strike, _maturity, _rate, _volatility);

    /// <summary>The chosen option's payoff at maturity when <c>S_T</c> is <paramref name="spot"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="spot"/> is not finite or not above 0.</exception>
    public double PayoffAt(double spot) => BlackScholes.Price(_type, spot, _strike, 0.0, _rate, _volatility);

    private static Estimate Greek(double value) => double.IsFinite(value) ? Estimate.Of(value) : NoTimeOrVolatility;
}
