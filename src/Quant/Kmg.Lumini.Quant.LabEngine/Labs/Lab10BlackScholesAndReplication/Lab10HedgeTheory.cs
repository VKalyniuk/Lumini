namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's tab C theory for the current parameters (spec Q-034 Domain items 3 and 6): the step
/// count and time step, the hedger's start (V0 and delta at the hedge volatility sigma_h), the
/// rebalances per frequency, the Kamal-Derman reference spread of the final hedge error and the
/// error histogram's range (DEC-289). The reference and the range are valued at maturity, with the
/// factor <c>g = e^(rT)</c>, like the error <c>e = V_T - payoff</c>. The tab is disabled without a
/// diffusion: <c>sigma sqrt(T)</c> or <c>sigma_h sqrt(T / Steps)</c> not above 0 as computed.
/// </summary>
public sealed record Lab10HedgeTheory
{
    private static readonly Estimate NoTimeOrVolatility = Estimate.Undefined(new NoTimeOrVolatility());

    // g sqrt(pi/4) sigma vega(sigma): the reference spread times sqrt(rebalances); 0 when disabled.
    private readonly double _referenceScale;

    private Lab10HedgeTheory(Lab10Parameters parameters)
    {
        var type = parameters.Type;
        var spot = parameters.Spot;
        var strike = parameters.Strike;
        var maturity = parameters.Maturity;
        var rate = parameters.Rate;
        var volatility = parameters.Volatility;
        var hedgeVolatility = parameters.HedgeVolatility;
        var floor = 1e-6 * spot;

        InitialValue = BlackScholes.Price(type, spot, strike, maturity, rate, hedgeVolatility);

        IsDisabled = !BlackScholes.HasDiffusion(maturity, volatility)
            || !BlackScholes.HasDiffusion(maturity / Lab10.HedgeSteps(maturity), hedgeVolatility);
        if (IsDisabled)
        {
            InitialDelta = double.NaN;
            DisabledReason = new NoTimeOrVolatility();
            ErrorRange = (-floor, floor);
            return;
        }

        Steps = Lab10.HedgeSteps(maturity);
        TimeStep = maturity / Steps;
        InitialDelta = BlackScholes.Delta(type, spot, strike, maturity, rate, hedgeVolatility);

        var growth = Math.Exp(rate * maturity);
        _referenceScale = growth * Math.Sqrt(Math.PI / 4) * volatility
            * BlackScholes.Vega(type, spot, strike, maturity, rate, volatility);

        var rebalances = RebalancesOf(parameters.Rebalancing);
        var spread = Math.Max(4 * _referenceScale / Math.Sqrt(rebalances), floor);
        var drift = growth * (InitialValue - BlackScholes.Price(type, spot, strike, maturity, rate, volatility));
        var gamma = BlackScholes.Gamma(type, spot, strike, maturity, rate, hedgeVolatility);
        var cost = double.IsFinite(gamma)
            ? growth * parameters.Cost * spot * (Math.Abs(InitialDelta)
                + Math.Sqrt(2 / Math.PI) * gamma * spot * volatility * Math.Sqrt(maturity * rebalances))
            : 0.0;
        ErrorRange = (Math.Min(0.0, drift) - 1.5 * cost - spread, Math.Max(0.0, drift) + spread);
    }

    /// <summary>The number of hedge steps n, <see cref="Lab10.HedgeSteps"/> of T; 0 when disabled.</summary>
    public int Steps { get; }

    /// <summary>The time step <c>T / n</c> in years; 0 when disabled.</summary>
    public double TimeStep { get; }

    /// <summary>
    /// The hedger's model price V0, <see cref="BlackScholes.Price"/> at sigma_h; its no-diffusion
    /// limit when disabled.
    /// </summary>
    public double InitialValue { get; }

    /// <summary>The first hedge ratio, <see cref="BlackScholes.Delta"/> at sigma_h; NaN when disabled.</summary>
    public double InitialDelta { get; }

    /// <summary>
    /// The error histogram's range for the selected frequency f (DEC-289):
    /// <c>[min(0, c) - 1.5 C - L, max(0, c) + L]</c> with <c>L = max(4 reference(f), 1e-6 S0)</c>,
    /// <c>c = g (V(sigma_h) - V(sigma))</c> and the cost estimate
    /// <c>C = g kappa S0 (|delta_0| + sqrt(2/pi) gamma_0 S0 sigma sqrt(T rebalances(f)))</c>, 0 when
    /// <c>gamma_0</c> is not finite; <c>(-1e-6 S0, 1e-6 S0)</c> when disabled. Costs are a one-sided
    /// loss with their own spread, so only the lower edge takes the extra <c>C/2</c>.
    /// </summary>
    public (double Lower, double Upper) ErrorRange { get; }

    /// <summary>Whether the tab has no diffusion and so no progress.</summary>
    public bool IsDisabled { get; }

    /// <summary>Why the tab is disabled, <see cref="LabEngine.NoTimeOrVolatility"/>; null when it is not.</summary>
    public UndefinedReason? DisabledReason { get; }

    /// <summary>
    /// The number of rebalancing dates over the run, <c>ceil(n / StepsBetween(f))</c>; 0 when disabled.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value.</exception>
    public int RebalancesOf(Lab10Rebalancing rebalancing)
    {
        var between = Lab10.StepsBetween(rebalancing);
        return (Steps + between - 1) / between;
    }

    /// <summary>
    /// The Kamal-Derman reference standard deviation of the final hedge error at maturity,
    /// <c>e^(rT) sqrt(pi/4) sigma vega(sigma) / sqrt(rebalances(f))</c>, with the true sigma whatever
    /// sigma_h and kappa (approximate, near the money); undefined with
    /// <see cref="LabEngine.NoTimeOrVolatility"/> when disabled.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value.</exception>
    public Estimate ReferenceStandardDeviation(Lab10Rebalancing rebalancing)
    {
        var rebalances = RebalancesOf(rebalancing);
        return IsDisabled ? NoTimeOrVolatility : Estimate.Of(_referenceScale / Math.Sqrt(rebalances));
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal to the theory of any
    /// run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab10HedgeTheory For(Lab10Parameters parameters)
    {
        Lab10MonteCarloRun.Check(parameters);
        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab10HedgeTheory Of(Lab10Parameters parameters) => new(parameters);
}
