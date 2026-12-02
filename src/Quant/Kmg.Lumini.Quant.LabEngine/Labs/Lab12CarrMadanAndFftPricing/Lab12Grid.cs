using System.Numerics;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12's node grid of one key - S0, r, sigma, T, n, eta, a and the quadrature (spec Q-039 Domain
/// items 2-5, 7 and 9): the log strikes <c>k_u = ln S0 + lambda (u - N/2)</c>, the Carr-Madan node
/// prices <c>C_u = e^(-a k_u) / pi Re[FFT(x)_u]</c> with <c>x_j = e^(-i v_j k_0) psi(v_j) w_j</c>,
/// which nodes have a finite price, the analytic prices of the strike-window nodes and the largest
/// node error over the accuracy window. Immutable, internal; a <see cref="Lab12Strip"/> wraps it
/// with an interpolation and never exposes its arrays.
/// </summary>
internal sealed class Lab12Grid
{
    private readonly Lab12Parameters _parameters;
    private readonly double[] _logStrikes;
    private readonly double[] _prices;
    private readonly bool[] _finite;
    private readonly double[] _windowAnalytic;

    private Lab12Grid(Lab12Parameters parameters, double[] logStrikes, double[] prices, bool[] finite, double[] windowAnalytic)
    {
        Spot = parameters.Spot;
        Rate = parameters.Rate;
        Volatility = parameters.Volatility;
        Maturity = parameters.Maturity;
        Exponent = parameters.GridExponent;
        Count = parameters.GridSize;
        Eta = parameters.FrequencyStep;
        Damping = parameters.Damping;
        Quadrature = parameters.Quadrature;
        Lambda = LambdaOf(Count, Eta);
        LogForward = Math.Log(Spot) + (Rate - 0.5 * Volatility * Volatility) * Maturity;
        (FirstWindowNode, LastWindowNode) = WindowNodes(Spot, Count, Lambda);
        _logStrikes = logStrikes;
        _prices = prices;
        _finite = finite;
        _windowAnalytic = windowAnalytic;
        _parameters = parameters;
        MaxNodeError = NodeError();
    }

    /// <summary>The spot S0.</summary>
    internal double Spot { get; }

    /// <summary>The rate r.</summary>
    internal double Rate { get; }

    /// <summary>The volatility sigma.</summary>
    internal double Volatility { get; }

    /// <summary>The maturity T.</summary>
    internal double Maturity { get; }

    /// <summary>The grid exponent n.</summary>
    internal int Exponent { get; }

    /// <summary>The number of nodes, <c>N = 2^n</c>.</summary>
    internal int Count { get; }

    /// <summary>The frequency step eta.</summary>
    internal double Eta { get; }

    /// <summary>The damping a.</summary>
    internal double Damping { get; }

    /// <summary>The quadrature of the frequency integral.</summary>
    internal Lab12Quadrature Quadrature { get; }

    /// <summary>The log-strike step <c>lambda = 2 pi / (N eta)</c>.</summary>
    internal double Lambda { get; }

    /// <summary>The log forward <c>m = ln S0 + (r - sigma^2 / 2) T</c> of the characteristic function.</summary>
    internal double LogForward { get; }

    /// <summary>The first node whose strike is at least <c>0.5 S0</c>.</summary>
    internal int FirstWindowNode { get; }

    /// <summary>The last node whose strike is at most <c>2 S0</c>.</summary>
    internal int LastWindowNode { get; }

    /// <summary>
    /// The largest <c>|C_u - CallPrice(K_u)|</c> over the nodes with strike in <c>[0.7 S0, 1.4 S0]</c>;
    /// undefined with <see cref="NonFiniteGridPrice"/> when one of them has no price.
    /// </summary>
    internal Estimate MaxNodeError { get; }

    /// <summary>The grid of <paramref name="parameters"/>, which must be valid.</summary>
    internal static Lab12Grid Build(Lab12Parameters parameters)
    {
        var n = parameters.GridSize;
        var eta = parameters.FrequencyStep;
        var a = parameters.Damping;
        var lambda = LambdaOf(n, eta);
        var logSpot = Math.Log(parameters.Spot);
        var logForward = logSpot + (parameters.Rate - 0.5 * parameters.Volatility * parameters.Volatility) * parameters.Maturity;

        var logStrikes = new double[n];
        for (var u = 0; u < n; u++)
        {
            logStrikes[u] = LogStrikeOf(logSpot, lambda, n, u);
        }

        // Item 5: x_j = e^(-i v_j k_0) psi(v_j) w_j, then the forward FFT.
        var k0 = logStrikes[0];
        var re = new double[n];
        var im = new double[n];
        for (var j = 0; j < n; j++)
        {
            var v = j * eta;
            var x = Complex.Exp(new Complex(0, -v * k0))
                * Psi(v, logForward, parameters.Rate, parameters.Volatility, parameters.Maturity, a)
                * Weight(parameters.Quadrature, j, eta);
            re[j] = x.Real;
            im[j] = x.Imaginary;
        }

        Lab12Fft.Forward(re, im);

        var prices = new double[n];
        var finite = new bool[n];
        for (var u = 0; u < n; u++)
        {
            var price = Math.Exp(-a * logStrikes[u]) / Math.PI * re[u];
            finite[u] = double.IsFinite(price);
            prices[u] = finite[u] ? price : 0;
        }

        var (first, last) = WindowNodes(parameters.Spot, n, lambda);
        var windowAnalytic = new double[last - first + 1];
        for (var u = first; u <= last; u++)
        {
            windowAnalytic[u - first] = BlackScholes.Price(
                OptionType.Call,
                parameters.Spot,
                StrikeOf(parameters.Spot, lambda, n, u),
                parameters.Maturity,
                parameters.Rate,
                parameters.Volatility);
        }

        return new Lab12Grid(parameters, logStrikes, prices, finite, windowAnalytic);
    }

    /// <summary>
    /// The quadrature weight <c>w_j</c> (item 4): Simpson <c>(eta / 3) (3 + (-1)^(j+1) - delta_j0)</c>;
    /// trapezoid <c>eta / 2</c> at <c>j = 0</c> and <c>eta</c> after it, with no end correction.
    /// </summary>
    internal static double Weight(Lab12Quadrature quadrature, int j, double eta) => quadrature switch
    {
        Lab12Quadrature.Simpson => eta / 3 * (3 + (j % 2 == 0 ? -1 : 1) - (j == 0 ? 1 : 0)),
        _ => j == 0 ? eta / 2 : eta,
    };

    /// <summary>
    /// The damped transform <c>psi(v) = e^(-rT) phi(v - (a + 1) i) / (a^2 + a - v^2 + i (2a + 1) v)</c>
    /// (item 2), with <c>phi(u) = exp(i u m - sigma^2 u^2 T / 2)</c> (item 1).
    /// </summary>
    internal static Complex Psi(double v, double logForward, double rate, double volatility, double maturity, double damping)
    {
        var u = new Complex(v, -(damping + 1));
        var phi = Complex.Exp(Complex.ImaginaryOne * u * logForward - 0.5 * volatility * volatility * maturity * u * u);
        var denominator = new Complex(damping * damping + damping - v * v, (2 * damping + 1) * v);
        return Math.Exp(-rate * maturity) * phi / denominator;
    }

    /// <summary>
    /// <c>true</c> when <paramref name="parameters"/> have this grid's key - S0, r, sigma, T, n, eta,
    /// a and the quadrature - compared by exact equality (spec Q-039 Domain item 11).
    /// </summary>
    internal bool HasKeyOf(Lab12Parameters parameters) =>
        parameters.Spot == Spot
        && parameters.Rate == Rate
        && parameters.Volatility == Volatility
        && parameters.Maturity == Maturity
        && parameters.GridExponent == Exponent
        && parameters.FrequencyStep == Eta
        && parameters.Damping == Damping
        && parameters.Quadrature == Quadrature;

    /// <summary>A copy of this grid in which node <paramref name="u"/> has no price (the seam of a test).</summary>
    internal Lab12Grid WithoutPrice(int u)
    {
        var finite = (bool[])_finite.Clone();
        finite[u] = false;
        var prices = (double[])_prices.Clone();
        prices[u] = 0;
        return new Lab12Grid(_parameters, _logStrikes, prices, finite, _windowAnalytic);
    }

    /// <summary>The log strike <c>k_u</c>; <paramref name="u"/> is in <c>0..N-1</c>.</summary>
    internal double LogStrike(int u) => _logStrikes[u];

    /// <summary>The strike <c>S0 e^(lambda (u - N/2))</c>; <paramref name="u"/> is in <c>0..N-1</c>.</summary>
    internal double Strike(int u) => StrikeOf(Spot, Lambda, Count, u);

    /// <summary>The node price, when finite; <paramref name="u"/> is in <c>0..N-1</c>.</summary>
    internal bool TryNodePrice(int u, out double price)
    {
        price = _prices[u];
        return _finite[u];
    }

    /// <summary>The analytic call price at the strike of window node <paramref name="u"/>.</summary>
    internal double WindowAnalytic(int u) => _windowAnalytic[u - FirstWindowNode];

    private static double LambdaOf(int n, double eta) => 2 * Math.PI / (n * eta);

    private static double LogStrikeOf(double logSpot, double lambda, int n, int u) => logSpot + lambda * (u - n / 2);

    private static double StrikeOf(double spot, double lambda, int n, int u) => spot * Math.Exp(lambda * (u - n / 2));

    // The nodes of the strike window [0.5 S0, 2 S0]: a first guess from the formula, then moved
    // until the computed strikes decide, clamped to the grid.
    private static (int First, int Last) WindowNodes(double spot, int n, double lambda)
    {
        var low = Lab12.WindowLow * spot;
        var high = Lab12.WindowHigh * spot;
        var first = Math.Clamp((int)Math.Ceiling(n / 2 + Math.Log(Lab12.WindowLow) / lambda), 0, n - 1);
        while (first > 0 && StrikeOf(spot, lambda, n, first - 1) >= low)
        {
            first--;
        }

        while (first < n - 1 && StrikeOf(spot, lambda, n, first) < low)
        {
            first++;
        }

        var last = Math.Clamp((int)Math.Floor(n / 2 + Math.Log(Lab12.WindowHigh) / lambda), 0, n - 1);
        while (last < n - 1 && StrikeOf(spot, lambda, n, last + 1) <= high)
        {
            last++;
        }

        while (last > 0 && StrikeOf(spot, lambda, n, last) > high)
        {
            last--;
        }

        return (first, last);
    }

    private Estimate NodeError()
    {
        var low = Lab12.AccuracyLow * Spot;
        var high = Lab12.AccuracyHigh * Spot;
        var max = 0.0;
        for (var u = FirstWindowNode; u <= LastWindowNode; u++)
        {
            var strike = Strike(u);
            if (strike < low || strike > high)
            {
                continue;
            }

            if (!_finite[u])
            {
                return Estimate.Undefined(new NonFiniteGridPrice());
            }

            max = Math.Max(max, Math.Abs(_prices[u] - WindowAnalytic(u)));
        }

        return Estimate.Of(max);
    }
}
