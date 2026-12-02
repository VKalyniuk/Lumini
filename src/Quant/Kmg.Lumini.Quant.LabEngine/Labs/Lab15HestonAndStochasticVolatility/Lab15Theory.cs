namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's analytic side for the current model values (spec Q-067 Domain items 2, 5, 7 and 8): the
/// Feller condition, the check call at K* and its truncation bound, the at-the-money implied
/// volatility at T and the average variance v-bar; and the call price and implied volatility at
/// any strike and maturity. Prices are at the actual S0; implied volatilities are computed at unit
/// spot with strike = moneyness, so they are the same doubles for every S0 (Domain 8). None of it
/// depends on the seed or a Paths or View key.
/// </summary>
public sealed record Lab15Theory
{
    // The maturities CallPrice and ImpliedVolatility accept: the smallest grid maturity (T / 40 at
    // T 0.1) up to the largest T.
    private const double MinMaturity = 0.0025;
    private const double MaxMaturity = 3;

    private readonly Lab15Model _model;
    private readonly double _maturity;
    private readonly double _checkStrike;

    // The holder of the grid set of T that AtmVolatility reads, shared with the run's smile item 40
    // (spec Q-071 rule 13); null when the theory builds its own set. Not part of equality.
    private readonly Lab15GridSetHolder? _gridSet;

    // CheckPrice, CheckTruncationBound and AtmVolatility are computed on first read (spec Q-071
    // Domain 10): a single owner reads them, so plain fields memoize them, with no Lazy<T>.
    private bool _checkComputed;
    private double _checkPrice;
    private double _checkTruncationBound;
    private Estimate? _atmVolatility;

    private Lab15Theory(Lab15Parameters parameters, Lab15GridSetHolder? gridSet)
    {
        _model = Lab15Model.From(parameters);
        _maturity = parameters.Maturity;
        _checkStrike = parameters.CheckStrike;
        _gridSet = gridSet;

        FellerLeft = 2 * parameters.MeanReversion * parameters.LongRunVariance;
        FellerRight = parameters.VolOfVol * parameters.VolOfVol;
        AverageVariance = Lab15Heston.AverageVariance(_model, _maturity);
    }

    /// <summary>The left side of the Feller condition, <c>2 kappa theta</c>.</summary>
    public double FellerLeft { get; }

    /// <summary>The right side of the Feller condition, <c>xi^2</c>.</summary>
    public double FellerRight { get; }

    /// <summary>Whether the Feller condition <c>2 kappa theta &gt;= xi^2</c> holds; a violation is allowed (DEC-452).</summary>
    public bool FellerHolds => FellerLeft >= FellerRight;

    /// <summary>The call price at the check strike K* and maturity T, on its own node set.</summary>
    public double CheckPrice
    {
        get
        {
            ComputeCheck();
            return _checkPrice;
        }
    }

    /// <summary>The truncation bound E of <see cref="CheckPrice"/>'s node set, in price units; 0 when it converged.</summary>
    public double CheckTruncationBound
    {
        get
        {
            ComputeCheck();
            return _checkTruncationBound;
        }
    }

    /// <summary>The implied volatility at K = S0 and T; undefined with <see cref="NoImpliedVolatility"/>.</summary>
    public Estimate AtmVolatility => _atmVolatility ??= ComputeAtmVolatility();

    /// <summary>
    /// The average expected variance over <c>[0, T]</c>,
    /// <c>v-bar = theta + (v0 - theta)(1 - e^(-kappa T)) / (kappa T)</c>.
    /// </summary>
    public double AverageVariance { get; }

    /// <summary>The call price at <paramref name="strike"/> and <paramref name="maturity"/>, at the actual S0.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="strike"/> is not above 0 and finite, or <paramref name="maturity"/> is not in [0.0025, 3].
    /// </exception>
    public double CallPrice(double strike, double maturity)
    {
        Check(strike, maturity);
        return Lab15Heston.CallPrice(_model, strike, maturity).Price;
    }

    /// <summary>
    /// The implied volatility at <paramref name="strike"/> and <paramref name="maturity"/>, computed
    /// at unit spot and moneyness <c>strike / S0</c> on that strike's node set; undefined with
    /// <see cref="NoImpliedVolatility"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="strike"/> is not above 0 and finite, or <paramref name="maturity"/> is not in [0.0025, 3].
    /// </exception>
    public Estimate ImpliedVolatility(double strike, double maturity)
    {
        Check(strike, maturity);
        var unit = _model.AtUnitSpot;
        var moneyness = strike / _model.Spot;
        return Lab15ImpliedVolatility.Of(unit, moneyness, maturity, Lab15Nodes.ForStrike(unit, moneyness, maturity));
    }

    /// <summary>
    /// The theory of <paramref name="parameters"/> alone, with no run: equal, member by member, to
    /// the theory of any run's snapshot with the same parameters.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab15Theory For(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab15.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB15 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Of(parameters);
    }

    // The theory of valid parameters; the run builds its own here too, so both are equal by
    // construction.
    internal static Lab15Theory Of(Lab15Parameters parameters) => new(parameters, null);

    // The theory of valid parameters whose AtmVolatility reads gridSet's set, the grid set of T at
    // unit spot for these parameters (spec Q-071 rule 13): the same operation sequence as Of's.
    internal static Lab15Theory Of(Lab15Parameters parameters, Lab15GridSetHolder gridSet)
    {
        ArgumentNullException.ThrowIfNull(gridSet);
        if (gridSet.Model != Lab15Model.From(parameters).AtUnitSpot || !gridSet.Maturity.Equals(parameters.Maturity))
        {
            throw new ArgumentException("The grid set is not of these parameters' unit model and maturity.", nameof(gridSet));
        }

        return new(parameters, gridSet);
    }

    /// <summary>
    /// Equal when the model, the maturity, the check strike and every public member are equal, the
    /// lazy members computed if not read yet; doubles compare as <see cref="EqualityComparer{T}.Default"/>
    /// does (NaN equals NaN), <see cref="AtmVolatility"/> by value.
    /// </summary>
    public bool Equals(Lab15Theory? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null)
        {
            return false;
        }

        var doubles = EqualityComparer<double>.Default;
        return EqualityComparer<Lab15Model>.Default.Equals(_model, other._model)
            && doubles.Equals(_maturity, other._maturity)
            && doubles.Equals(_checkStrike, other._checkStrike)
            && doubles.Equals(FellerLeft, other.FellerLeft)
            && doubles.Equals(FellerRight, other.FellerRight)
            && FellerHolds == other.FellerHolds
            && doubles.Equals(CheckPrice, other.CheckPrice)
            && doubles.Equals(CheckTruncationBound, other.CheckTruncationBound)
            && SameEstimate(AtmVolatility, other.AtmVolatility)
            && doubles.Equals(AverageVariance, other.AverageVariance);
    }

    /// <summary>
    /// A hash of the model, the maturity and the check strike, which determine every member
    /// (<see cref="HashCode"/> is banned in the engine; equal theories still hash equally).
    /// </summary>
    public override int GetHashCode() =>
        unchecked((((_model.GetHashCode() * 31) + _maturity.GetHashCode()) * 31) + _checkStrike.GetHashCode());

    private void ComputeCheck()
    {
        if (_checkComputed)
        {
            return;
        }

        (_checkPrice, _checkTruncationBound) = Lab15Heston.CallPrice(_model, _checkStrike, _maturity);
        _checkComputed = true;
    }

    // The grid set of T at unit spot, so the value is exactly the smile's at moneyness 1 (Domain 8):
    // the shared holder's when there is one, else its own.
    private Estimate ComputeAtmVolatility()
    {
        var unit = _model.AtUnitSpot;
        var nodes = _gridSet?.Set ?? Lab15Nodes.ForGrid(unit, _maturity);
        return Lab15ImpliedVolatility.Of(unit, 1.0, _maturity, nodes);
    }

    // Estimate has no value equality: the same definedness, then the value or the reason.
    private static bool SameEstimate(Estimate left, Estimate right) =>
        left.IsDefined == right.IsDefined
        && (left.IsDefined
            ? EqualityComparer<double>.Default.Equals(left.Value, right.Value)
            : EqualityComparer<UndefinedReason?>.Default.Equals(left.Reason, right.Reason));

    private static void Check(double strike, double maturity)
    {
        if (!double.IsFinite(strike) || strike <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(strike), strike, "The strike must be above 0 and finite.");
        }

        if (!(maturity >= MinMaturity && maturity <= MaxMaturity))
        {
            throw new ArgumentOutOfRangeException(
                nameof(maturity), maturity, $"The maturity must be in [{MinMaturity}, {MaxMaturity}].");
        }
    }
}
