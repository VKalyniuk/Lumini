using System.Numerics;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12's Carr-Madan strip (spec Q-039 Domain items 3-9): the FFT node prices of one grid read
/// through one interpolation in log strike, the integrand of the frequency integral, the grid facts
/// and the two error readouts against the analytic call. Immutable; independent of the paths and
/// the seed.
/// </summary>
public sealed class Lab12Strip
{
    private readonly Lab12Grid _grid;

    internal Lab12Strip(Lab12Grid grid, Lab12Interpolation interpolation)
    {
        _grid = grid;
        Interpolation = interpolation;
        MaxInterpolatedError = InterpolatedError();
    }

    /// <summary>The number of nodes, <c>N = 2^n</c>.</summary>
    public int Count => _grid.Count;

    /// <summary>The grid exponent n.</summary>
    public int Exponent => _grid.Exponent;

    /// <summary>The frequency step eta.</summary>
    public double Eta => _grid.Eta;

    /// <summary>The log-strike step <c>lambda = 2 pi / (N eta)</c>.</summary>
    public double Lambda => _grid.Lambda;

    /// <summary>The frequency at which the integral is truncated, <c>N eta</c>.</summary>
    public double TruncationPoint => _grid.Count * _grid.Eta;

    /// <summary>The interpolation <see cref="PriceAt"/> uses between the nodes.</summary>
    public Lab12Interpolation Interpolation { get; }

    /// <summary>The strike gap above the money, <c>S0 (e^lambda - 1)</c>.</summary>
    public double PriceSpacingAtMoney => _grid.Spot * (Math.Exp(_grid.Lambda) - 1);

    /// <summary>The first node whose strike is in the strike window <c>[0.5 S0, 2 S0]</c>.</summary>
    public int FirstWindowNode => _grid.FirstWindowNode;

    /// <summary>The last node whose strike is in the strike window <c>[0.5 S0, 2 S0]</c>.</summary>
    public int LastWindowNode => _grid.LastWindowNode;

    /// <summary>
    /// The largest <c>|C_u - CallPrice(K_u)|</c> over the nodes with strike in <c>[0.7 S0, 1.4 S0]</c>;
    /// undefined with <see cref="NonFiniteGridPrice"/> when one of them has no price.
    /// </summary>
    public Estimate MaxNodeError => _grid.MaxNodeError;

    /// <summary>
    /// The largest <c>|PriceAt(K) - CallPrice(K)|</c> over the 141 strikes <c>K = S0 (0.7 + 0.005 i)</c>,
    /// <c>i = 0..140</c>; undefined with <see cref="NonFiniteGridPrice"/> when any of them is.
    /// </summary>
    public Estimate MaxInterpolatedError { get; }

    /// <summary>The strip of <paramref name="parameters"/>, on a grid of its own (no cache).</summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab12Strip For(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab12.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB12 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return new Lab12Strip(Lab12Grid.Build(parameters), parameters.Interpolation);
    }

    /// <summary>The log strike <c>k_u = ln S0 + lambda (u - N/2)</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is outside <c>0..N-1</c>.</exception>
    public double LogStrike(int u)
    {
        CheckNode(u);
        return _grid.LogStrike(u);
    }

    /// <summary>The strike <c>S0 e^(lambda (u - N/2))</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is outside <c>0..N-1</c>.</exception>
    public double Strike(int u)
    {
        CheckNode(u);
        return _grid.Strike(u);
    }

    /// <summary>The FFT price of node <paramref name="u"/>; <c>false</c> when it is not finite.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="u"/> is outside <c>0..N-1</c>.</exception>
    public bool TryNodePrice(int u, out double price)
    {
        CheckNode(u);
        return _grid.TryNodePrice(u, out price);
    }

    /// <summary>
    /// The price at <paramref name="strike"/> interpolated in log strike over the node prices: with
    /// <c>f = N/2 + ln(K / S0) / lambda</c> and <c>i = floor(f)</c>, linear over nodes <c>i, i+1</c>
    /// or the cubic Lagrange polynomial over nodes <c>i-1..i+2</c>. Undefined with
    /// <see cref="NonFiniteGridPrice"/> when a node of the stencil has no price.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="strike"/> is not finite or outside <c>[0.5 S0, 2 S0]</c>.</exception>
    public Estimate PriceAt(double strike)
    {
        CheckStrike(strike);
        return Interpolate(strike, out var price) ? Estimate.Of(price) : Estimate.Undefined(new NonFiniteGridPrice());
    }

    /// <summary>
    /// The integrand <c>Re[e^(-i v ln K) psi(v)]</c> of the call price before the factor
    /// <c>e^(-a k) / pi</c>, at frequency <paramref name="v"/> and strike <paramref name="strike"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="v"/> is negative or not finite, or <paramref name="strike"/> is not finite or
    /// outside <c>[0.5 S0, 2 S0]</c>.
    /// </exception>
    public double IntegrandAt(double v, double strike)
    {
        if (!double.IsFinite(v) || v < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(v), v, "The frequency must be finite and not negative.");
        }

        CheckStrike(strike);
        var psi = Lab12Grid.Psi(v, _grid.LogForward, _grid.Rate, _grid.Volatility, _grid.Maturity, _grid.Damping);
        return (Complex.Exp(new Complex(0, -v * Math.Log(strike))) * psi).Real;
    }

    private bool Interpolate(double strike, out double price)
    {
        var f = _grid.Count / 2 + Math.Log(strike / _grid.Spot) / _grid.Lambda;
        var i = (int)Math.Floor(f);
        var t = f - i;
        price = 0;
        if (Interpolation == Lab12Interpolation.Linear)
        {
            if (!_grid.TryNodePrice(i, out var c0) || !_grid.TryNodePrice(i + 1, out var c1))
            {
                return false;
            }

            price = (1 - t) * c0 + t * c1;
            return true;
        }

        if (!_grid.TryNodePrice(i - 1, out var cm)
            || !_grid.TryNodePrice(i, out var cz)
            || !_grid.TryNodePrice(i + 1, out var cp)
            || !_grid.TryNodePrice(i + 2, out var cq))
        {
            return false;
        }

        // The Lagrange basis on the nodes -1, 0, 1, 2 at t.
        price = -t * (t - 1) * (t - 2) / 6 * cm
            + (t + 1) * (t - 1) * (t - 2) / 2 * cz
            - (t + 1) * t * (t - 2) / 2 * cp
            + (t + 1) * t * (t - 1) / 6 * cq;
        return true;
    }

    private Estimate InterpolatedError()
    {
        var max = 0.0;
        for (var i = 0; i < Lab12.AccuracyStrikeCount; i++)
        {
            var strike = _grid.Spot * (Lab12.AccuracyLow + 0.005 * i);
            if (!Interpolate(strike, out var price))
            {
                return Estimate.Undefined(new NonFiniteGridPrice());
            }

            var analytic = BlackScholes.Price(OptionType.Call, _grid.Spot, strike, _grid.Maturity, _grid.Rate, _grid.Volatility);
            max = Math.Max(max, Math.Abs(price - analytic));
        }

        return Estimate.Of(max);
    }

    private void CheckNode(int u)
    {
        if (u < 0 || u >= _grid.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(u), u, "The node must be in 0..N-1.");
        }
    }

    private void CheckStrike(double strike)
    {
        if (!double.IsFinite(strike) || strike < Lab12.WindowLow * _grid.Spot || strike > Lab12.WindowHigh * _grid.Spot)
        {
            throw new ArgumentOutOfRangeException(nameof(strike), strike, "The strike must be in the strike window [0.5 S0, 2 S0].");
        }
    }
}
