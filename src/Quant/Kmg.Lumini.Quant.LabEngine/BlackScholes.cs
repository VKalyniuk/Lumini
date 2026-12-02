namespace Kmg.Lumini.Quant.LabEngine;

/// <summary>
/// The Black-Scholes model of a European option on a stock without dividends (spec Q-033,
/// doc 05's LAB10). Rates and volatilities are fractions per year, the maturity is in years.
/// Every closed form is evaluated only when the diffusion <c>v = sigma * sqrt(T)</c>, as
/// computed, is above 0 (<see cref="HasDiffusion"/>); otherwise the price is the limit
/// (LAB10-3) and a Greek throws.
/// </summary>
public static class BlackScholes
{
    /// <summary>
    /// The option's value: doc 05's closed forms when <c>v &gt; 0</c>; the payoff at
    /// <c>T = 0</c>; at <c>v = 0</c> and <c>T &gt; 0</c> the sigma = 0 limit,
    /// <c>max(S0 - K e^(-rT), 0)</c> for a call and <c>max(K e^(-rT) - S0, 0)</c> for a put.
    /// </summary>
    /// <param name="type">Call or put.</param>
    /// <param name="spot">The spot price S0, above 0.</param>
    /// <param name="strike">The strike K, above 0.</param>
    /// <param name="maturity">The time to maturity T in years, 0 or more.</param>
    /// <param name="rate">The continuously compounded risk-free rate r.</param>
    /// <param name="volatility">The volatility sigma, 0 or more.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range or not finite.</exception>
    public static double Price(OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        if (maturity == 0.0)
        {
            return type == OptionType.Call ? Math.Max(spot - strike, 0.0) : Math.Max(strike - spot, 0.0);
        }

        if (!HasDiffusion(maturity, volatility))
        {
            var discountedStrike = strike * Math.Exp(-rate * maturity);
            return type == OptionType.Call
                ? Math.Max(spot - discountedStrike, 0.0)
                : Math.Max(discountedStrike - spot, 0.0);
        }

        return PriceAndDelta(type, spot, strike, maturity, rate, volatility, out _);
    }

    /// <summary>
    /// <c>dV/dS0</c>: <c>Phi(d1)</c> for a call, <c>Phi(d1) - 1</c> for a put.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range, or <c>v = 0</c>.</exception>
    public static double Delta(OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckDiffusion(maturity, volatility);
        PriceAndDelta(type, spot, strike, maturity, rate, volatility, out var delta);
        return delta;
    }

    /// <summary><c>d2V/dS0^2 = phi(d1) / (S0 v)</c>, the same for a call and a put.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range, or <c>v = 0</c>.</exception>
    public static double Gamma(OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckDiffusion(maturity, volatility);
        var v = volatility * Math.Sqrt(maturity);
        return Density(D1(spot, strike, maturity, rate, volatility, v)) / (spot * v);
    }

    /// <summary><c>dV/dsigma = S0 phi(d1) sqrt(T)</c> per unit sigma, the same for a call and a put.</summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range, or <c>v = 0</c>.</exception>
    public static double Vega(OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckDiffusion(maturity, volatility);
        var v = volatility * Math.Sqrt(maturity);
        return spot * Density(D1(spot, strike, maturity, rate, volatility, v)) * Math.Sqrt(maturity);
    }

    /// <summary>
    /// <c>dV/dt</c> per year, t the calendar time (so <c>-dV/dT</c>):
    /// <c>-S0 phi(d1) sigma / (2 sqrt(T)) - r K e^(-rT) Phi(d2)</c> for a call and
    /// <c>-S0 phi(d1) sigma / (2 sqrt(T)) + r K e^(-rT) Phi(-d2)</c> for a put.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range, or <c>v = 0</c>.</exception>
    public static double Theta(OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckDiffusion(maturity, volatility);
        var sqrtT = Math.Sqrt(maturity);
        var v = volatility * sqrtT;
        var d1 = D1(spot, strike, maturity, rate, volatility, v);
        var d2 = d1 - v;
        var decay = -spot * Density(d1) * volatility / (2.0 * sqrtT);
        var discountedStrike = strike * Math.Exp(-rate * maturity);
        return type == OptionType.Call
            ? decay - rate * discountedStrike * Normal.Cdf(d2)
            : decay + rate * discountedStrike * Normal.Cdf(-d2);
    }

    /// <summary>
    /// <c>e^(-rT) E[payoff]</c> when <c>S_T</c> is lognormal with drift <c>b</c>:
    /// <c>e^((b - r)T) Price(type, S0, K, T, b, sigma)</c>, so it equals <see cref="Price"/> when
    /// <c>b = r</c>.
    /// </summary>
    /// <param name="type">Call or put.</param>
    /// <param name="spot">The spot price S0, above 0.</param>
    /// <param name="strike">The strike K, above 0.</param>
    /// <param name="maturity">The time to maturity T in years, 0 or more.</param>
    /// <param name="rate">The discount rate r.</param>
    /// <param name="drift">The drift b of the stock price.</param>
    /// <param name="volatility">The volatility sigma, 0 or more.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range or not finite.</exception>
    public static double DiscountedExpectedPayoff(
        OptionType type, double spot, double strike, double maturity, double rate, double drift, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckFinite(drift, nameof(drift));
        return Math.Exp((drift - rate) * maturity) * Price(type, spot, strike, maturity, drift, volatility);
    }

    /// <summary>
    /// <c>e^(-2rT) Var(payoff)</c> when <c>S_T</c> is lognormal with drift <c>b</c> (spec Q-033,
    /// Domain item 3): with <c>m = S0 e^(bT)</c>, <c>d1 = (ln(S0/K) + (b + sigma^2/2)T) / v</c>
    /// and <c>d2 = d1 - v</c>, a call has <c>E = m Phi(d1) - K Phi(d2)</c> and
    /// <c>E2 = m^2 e^(sigma^2 T) Phi(d1 + v) - 2 K m Phi(d1) + K^2 Phi(d2)</c>, a put
    /// <c>E = K Phi(-d2) - m Phi(-d1)</c> and
    /// <c>E2 = K^2 Phi(-d2) - 2 K m Phi(-d1) + m^2 e^(sigma^2 T) Phi(-d1 - v)</c>; the result is
    /// <c>e^(-2rT) max(E2 - E^2, 0)</c>, and 0 when <c>v = 0</c> (<c>S_T = m</c>).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An argument is outside its range or not finite.</exception>
    public static double DiscountedPayoffVariance(
        OptionType type, double spot, double strike, double maturity, double rate, double drift, double volatility)
    {
        CheckArguments(type, spot, strike, maturity, rate, volatility);
        CheckFinite(drift, nameof(drift));
        if (!HasDiffusion(maturity, volatility))
        {
            return 0.0;
        }

        var v = volatility * Math.Sqrt(maturity);
        var m = spot * Math.Exp(drift * maturity);
        var d1 = D1(spot, strike, maturity, drift, volatility, v);
        var d2 = d1 - v;
        var spread = m * m * Math.Exp(volatility * volatility * maturity);
        double first, second;
        if (type == OptionType.Call)
        {
            first = m * Normal.Cdf(d1) - strike * Normal.Cdf(d2);
            second = spread * Normal.Cdf(d1 + v) - 2.0 * strike * m * Normal.Cdf(d1) + strike * strike * Normal.Cdf(d2);
        }
        else
        {
            first = strike * Normal.Cdf(-d2) - m * Normal.Cdf(-d1);
            second = strike * strike * Normal.Cdf(-d2) - 2.0 * strike * m * Normal.Cdf(-d1) + spread * Normal.Cdf(-d1 - v);
        }

        return Math.Exp(-2.0 * rate * maturity) * Math.Max(second - first * first, 0.0);
    }

    /// <summary>
    /// The lower end of <see cref="TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/>'s
    /// bracket (spec Q-037); the search starts inside it and never leaves it.
    /// </summary>
    public const double ImpliedVolatilityMin = 1e-4;

    /// <summary>
    /// The upper end of <see cref="TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/>'s
    /// bracket (spec Q-037).
    /// </summary>
    public const double ImpliedVolatilityMax = 5;

    /// <summary>
    /// <see cref="TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/> stops
    /// when its last step is at most this or its bracket is narrower than this (spec Q-046, rule 5);
    /// a restarted bisection halves until its bracket is narrower than this.
    /// </summary>
    public const double ImpliedVolatilityTolerance = 1e-12;

    /// <summary>
    /// A work bound on <see cref="TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/>:
    /// at most this many Newton or midpoint steps, and as many halvings in a restarted bisection. It
    /// is not a proven convergence bound; reaching it returns the last iterate, which lies inside
    /// the bracket (spec Q-046, rule 6).
    /// </summary>
    public const int ImpliedVolatilityMaxIterations = 100;

    // A vega below this at the start or after an accepted Newton step means a price too flat in
    // the volatility for Newton; the search restarts as plain bisection (spec Q-046, rule 4a).
    private const double ImpliedVolatilityFlatVega = 1e-3;

    /// <summary>
    /// The volatility whose <see cref="Price"/> is <paramref name="price"/> (spec Q-037, Domain
    /// item 4; spec Q-046): a safeguarded Newton search (rtsafe, Numerical Recipes 9.4) on the
    /// bracket <c>[ImpliedVolatilityMin, ImpliedVolatilityMax]</c>. It starts at Manaster and
    /// Koehler's <c>sqrt(2 |ln(S0 / (K e^(-rT)))| / T)</c>, clamped to the bracket; each step first
    /// narrows the bracket by the sign of the price error, then takes the Newton step in the
    /// volatility, or the bracket's midpoint when the vega is not above 0, the step would leave the
    /// bracket or it is more than half the step before last. It stops when the last step is at most
    /// <see cref="ImpliedVolatilityTolerance"/> or the bracket is narrower than it, after at most
    /// <see cref="ImpliedVolatilityMaxIterations"/> steps, and returns the last iterate. When the
    /// start, or a point reached by a Newton step, has a vega below 1e-3, the search restarts as
    /// plain bisection of the whole bracket until it is narrower than the tolerance and returns
    /// that bracket's midpoint, as Q-037's search did. It returns <c>false</c>, with volatility 0,
    /// for a price it cannot invert: maturity 0; a price that is not finite; a price not strictly
    /// inside the no-arbitrage interval (call <c>(max(S0 - K e^(-rT), 0), S0)</c>, put
    /// <c>(max(K e^(-rT) - S0, 0), K e^(-rT))</c>); or a price outside
    /// <c>[Price(ImpliedVolatilityMin), Price(ImpliedVolatilityMax)]</c>.
    /// </summary>
    /// <param name="type">Call or put.</param>
    /// <param name="price">The option's price.</param>
    /// <param name="spot">The spot price S0, above 0.</param>
    /// <param name="strike">The strike K, above 0.</param>
    /// <param name="maturity">The time to maturity T in years, 0 or more.</param>
    /// <param name="rate">The continuously compounded risk-free rate r.</param>
    /// <param name="volatility">The implied volatility, or 0 when the price cannot be inverted.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The type, spot, strike, maturity or rate is outside its range or not finite (as for <see cref="Price"/>).
    /// </exception>
    public static bool TryImpliedVolatility(
        OptionType type, double price, double spot, double strike, double maturity, double rate, out double volatility)
        => TryImpliedVolatility(type, price, spot, strike, maturity, rate, out volatility, out _);

    /// <summary>
    /// <see cref="TryImpliedVolatility(OptionType, double, double, double, double, double, out double)"/>,
    /// also reporting <paramref name="iterations"/>: the price evaluations of the search, those of a
    /// restarted bisection included, not the two bracket checks before it (spec Q-046, Contracts).
    /// </summary>
    internal static bool TryImpliedVolatility(
        OptionType type, double price, double spot, double strike, double maturity, double rate,
        out double volatility, out int iterations)
    {
        CheckArguments(type, spot, strike, maturity, rate, 0.0);
        volatility = 0.0;
        iterations = 0;
        if (maturity == 0.0 || !double.IsFinite(price))
        {
            return false;
        }

        var discountedStrike = strike * Math.Exp(-rate * maturity);
        var lower = type == OptionType.Call ? Math.Max(spot - discountedStrike, 0.0) : Math.Max(discountedStrike - spot, 0.0);
        var upper = type == OptionType.Call ? spot : discountedStrike;
        if (!(price > lower && price < upper))
        {
            return false;
        }

        var low = ImpliedVolatilityMin;
        var high = ImpliedVolatilityMax;
        if (price < Price(type, spot, strike, maturity, rate, low) || price > Price(type, spot, strike, maturity, rate, high))
        {
            return false;
        }

        // Every iterate is in the bracket, so x >= ImpliedVolatilityMin and T > 0 keep v above 0.
        var x = Math.Clamp(
            Math.Sqrt(2.0 * Math.Abs(Math.Log(spot / discountedStrike)) / maturity), ImpliedVolatilityMin, ImpliedVolatilityMax);
        var stepBeforeLast = high - low;
        var lastStep = stepBeforeLast;
        var reachedByNewton = true;
        for (var iteration = 0; iteration < ImpliedVolatilityMaxIterations; iteration++)
        {
            var value = PriceAndVega(type, spot, strike, maturity, rate, x, out var vega);
            iterations++;
            if (reachedByNewton && !(vega >= ImpliedVolatilityFlatVega))
            {
                volatility = Bisect(type, price, spot, strike, maturity, rate, ref iterations);
                return true;
            }

            if (value < price)
            {
                low = x;
            }
            else if (value > price)
            {
                high = x;
            }
            else
            {
                volatility = x;
                return true;
            }

            var dx = -(value - price) / vega;
            var next = x + dx;
            if (!(double.IsFinite(vega) && vega > 0.0) || !(next >= low && next <= high)
                || Math.Abs(dx) > Math.Abs(stepBeforeLast) / 2.0)
            {
                stepBeforeLast = lastStep;
                lastStep = (high - low) / 2.0;
                next = low + lastStep;
                dx = next - x;
                reachedByNewton = false;
            }
            else
            {
                stepBeforeLast = lastStep;
                lastStep = dx;
                reachedByNewton = true;
            }

            x = next;
            if (Math.Abs(dx) <= ImpliedVolatilityTolerance || high - low < ImpliedVolatilityTolerance)
            {
                break;
            }
        }

        volatility = x;
        return true;
    }

    /// <summary>
    /// The closed-form price and its vega from one <c>d1</c>, computed as
    /// <see cref="PriceAndDelta"/> computes it, so the price has <see cref="Price"/>'s bits and
    /// the vega <see cref="Vega"/>'s. The arguments are checked by the caller; <c>v</c> must be
    /// above 0.
    /// </summary>
    internal static double PriceAndVega(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility, out double vega)
    {
        var v = volatility * Math.Sqrt(maturity);
        var d1 = D1(spot, strike, maturity, rate, volatility, v);
        var d2 = d1 - v;
        var discountedStrike = strike * Math.Exp(-rate * maturity);
        vega = spot * Density(d1) * Math.Sqrt(maturity);
        if (type == OptionType.Call)
        {
            return spot * Normal.Cdf(d1) - discountedStrike * Normal.Cdf(d2);
        }

        return discountedStrike * Normal.Cdf(-d2) - spot * Normal.Cdf(-d1);
    }

    /// <summary>
    /// The closed-form price and its delta from one <c>d1</c>, so <see cref="Price"/>,
    /// <see cref="Delta"/> and the LAB10 hedge give bit-identical doubles. The arguments are
    /// checked by the caller; <c>v</c> must be above 0.
    /// </summary>
    internal static double PriceAndDelta(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility, out double delta)
    {
        var v = volatility * Math.Sqrt(maturity);
        var d1 = D1(spot, strike, maturity, rate, volatility, v);
        var d2 = d1 - v;
        var discountedStrike = strike * Math.Exp(-rate * maturity);
        if (type == OptionType.Call)
        {
            var nd1 = Normal.Cdf(d1);
            delta = nd1;
            return spot * nd1 - discountedStrike * Normal.Cdf(d2);
        }

        delta = Normal.Cdf(d1) - 1.0;
        return discountedStrike * Normal.Cdf(-d2) - spot * Normal.Cdf(-d1);
    }

    // Q-037's bisection, verbatim, from the whole bracket, for a price too flat in the volatility
    // for Newton (spec Q-046, rule 4a). The price rises with the volatility, so the root stays
    // inside [low, high]. Each halving's Price call adds to iterations.
    private static double Bisect(
        OptionType type, double price, double spot, double strike, double maturity, double rate, ref int iterations)
    {
        var low = ImpliedVolatilityMin;
        var high = ImpliedVolatilityMax;
        for (var iteration = 0; iteration < ImpliedVolatilityMaxIterations && !(high - low < ImpliedVolatilityTolerance); iteration++)
        {
            var middle = 0.5 * (low + high);
            iterations++;
            if (Price(type, spot, strike, maturity, rate, middle) < price)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return 0.5 * (low + high);
    }

    /// <summary>
    /// The diffusion predicate every LAB10 closed-form branch tests: <c>v = sigma * sqrt(T)</c>
    /// as computed is above 0, never <c>T &gt; 0 and sigma &gt; 0</c> (sigma = 5e-324 makes
    /// <c>v</c> 0 with sigma above 0).
    /// </summary>
    internal static bool HasDiffusion(double maturity, double volatility) => volatility * Math.Sqrt(maturity) > 0.0;

    private static double D1(double spot, double strike, double maturity, double rate, double volatility, double v)
        => (Math.Log(spot / strike) + (rate + 0.5 * volatility * volatility) * maturity) / v;

    // phi(x), the standard normal density.
    private static double Density(double x) => Math.Exp(-x * x / 2.0) / Math.Sqrt(2.0 * Math.PI);

    private static void CheckDiffusion(double maturity, double volatility)
    {
        if (!HasDiffusion(maturity, volatility))
        {
            throw new ArgumentOutOfRangeException(
                nameof(volatility), volatility, "Needs volatility * sqrt(maturity) above 0.");
        }
    }

    private static void CheckArguments(
        OptionType type, double spot, double strike, double maturity, double rate, double volatility)
    {
        if (type is not (OptionType.Call or OptionType.Put))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Must be Call or Put.");
        }

        if (!(spot > 0.0 && double.IsFinite(spot)))
        {
            throw new ArgumentOutOfRangeException(nameof(spot), spot, "Must be finite and above 0.");
        }

        if (!(strike > 0.0 && double.IsFinite(strike)))
        {
            throw new ArgumentOutOfRangeException(nameof(strike), strike, "Must be finite and above 0.");
        }

        if (!(maturity >= 0.0 && double.IsFinite(maturity)))
        {
            throw new ArgumentOutOfRangeException(nameof(maturity), maturity, "Must be finite and 0 or more.");
        }

        CheckFinite(rate, nameof(rate));

        if (!(volatility >= 0.0 && double.IsFinite(volatility)))
        {
            throw new ArgumentOutOfRangeException(nameof(volatility), volatility, "Must be finite and 0 or more.");
        }
    }

    private static void CheckFinite(double value, string name)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be finite.");
        }
    }
}
