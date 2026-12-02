namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's implied-volatility surface (spec Q-067 Domain items 3, 6 and 8): the implied volatility
/// at the 29 surface moneyness strikes for the 20 maturities <c>T j / 20</c>, the even term
/// maturities, each priced on the smile's grid set of that maturity. It computes no
/// characteristic-function value. Immutable: every <see cref="Estimate"/> is built once and the
/// accessors return the stored instances.
/// </summary>
public sealed class Lab15Surface
{
    private readonly double[] _moneyness;
    private readonly double[] _maturities;
    private readonly Estimate[] _volatilities;

    private Lab15Surface(Builder builder)
    {
        _moneyness = builder.Moneyness;
        _maturities = builder.Maturities;
        _volatilities = builder.Volatilities;
        NodeSets = builder.NodeSets;
        (UndefinedCount, VolatilityRange) = Lab15Smile.Summary(_volatilities);
    }

    /// <summary>The 29 surface moneyness values K / S0, <c>SurfaceMoneyness[i] = (28 + i) / 40</c>: 0.7 to 1.4.</summary>
    public IReadOnlyList<double> SurfaceMoneyness => _moneyness;

    /// <summary>The 20 surface maturities, <c>SurfaceMaturities[j - 1] = T (j / 20)</c>: the even term maturities.</summary>
    public IReadOnlyList<double> SurfaceMaturities => _maturities;

    /// <summary>The number of undefined surface volatilities, of the 20 x 29.</summary>
    public int UndefinedCount { get; }

    /// <summary>The smallest and largest defined surface volatility; <c>null</c> when none is defined.</summary>
    public (double Min, double Max)? VolatilityRange { get; }

    // The node set of each surface maturity, the smile's set of the same maturity.
    internal IReadOnlyList<Lab15Nodes> NodeSets { get; }

    /// <summary>
    /// The implied volatility at surface maturity <paramref name="maturity"/> (0..19) and surface
    /// strike <paramref name="strike"/> (0..28); undefined with <see cref="NoImpliedVolatility"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An index is outside its range.</exception>
    public Estimate Volatility(int maturity, int strike)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maturity);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(maturity, Lab15.SurfaceMaturityCount);
        ArgumentOutOfRangeException.ThrowIfNegative(strike);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(strike, Lab15.SurfaceStrikeCount);
        return _volatilities[maturity * Lab15.SurfaceStrikeCount + strike];
    }

    /// <summary>The surface of <paramref name="smile"/>'s model and T, on its even-j grid sets: run item 41.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="smile"/> is null.</exception>
    public static Lab15Surface For(Lab15Smile smile)
    {
        ArgumentNullException.ThrowIfNull(smile);
        var builder = new Builder(smile);
        builder.Step(int.MaxValue);
        return builder.Build();
    }

    /// <summary>
    /// The surface built in steps (spec Q-071 rule 6), so a frame budget can stop between them: rows
    /// j = 1..20 in order, each of 29 strike sums with their inversions, one whole sum at a time. A
    /// sum over n nodes costs <c>(n + StrikeFixedCost) / StrikeNodesPerCharacteristicFunction</c>
    /// phi-equivalents (<see cref="Lab15Run"/>'s constants). The built surface equals the one built
    /// in a single call bit for bit, whatever the budgets: every value is the same operation
    /// sequence. <see cref="For"/> is this builder run to completion.
    /// </summary>
    internal sealed class Builder
    {
        private readonly Lab15Model _model;
        private int _computed;
        private Lab15Surface? _built;

        /// <summary>The builder of <paramref name="smile"/>'s surface, on its even-j grid sets.</summary>
        public Builder(Lab15Smile smile)
            : this(
                smile.Model,
                smile.Maturity,
                [.. Enumerable.Range(1, Lab15.SurfaceMaturityCount).Select(j => smile.NodeSets[2 * j - 1])])
        {
        }

        /// <summary>
        /// The builder of the surface of <paramref name="unitModel"/> and <paramref name="maturity"/>
        /// T, row j priced on <paramref name="rowSets"/>[j - 1], the grid set of <c>T j / 20</c>.
        /// </summary>
        public Builder(in Lab15Model unitModel, double maturity, IReadOnlyList<Lab15Nodes> rowSets)
        {
            _model = unitModel;
            NodeSets = rowSets;
            Moneyness = new double[Lab15.SurfaceStrikeCount];
            for (var i = 0; i < Moneyness.Length; i++)
            {
                Moneyness[i] = (28 + i) / 40.0;
            }

            Maturities = new double[Lab15.SurfaceMaturityCount];
            for (var j = 1; j <= Maturities.Length; j++)
            {
                Maturities[j - 1] = maturity * (j / 20.0);
            }

            Volatilities = new Estimate[Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount];
        }

        public double[] Moneyness { get; }

        public double[] Maturities { get; }

        // Row-major, row j - 1 then strike i; entries below Computed are final.
        public Estimate[] Volatilities { get; }

        public IReadOnlyList<Lab15Nodes> NodeSets { get; }

        /// <summary>The strike sums computed so far, 0..580, in row order.</summary>
        public int Computed => _computed;

        /// <summary>True once every strike sum has been computed.</summary>
        public bool IsComplete => _computed == Volatilities.Length;

        /// <summary>
        /// Computes whole strike sums, with their inversions, until at least <paramref name="budget"/>
        /// phi-equivalents have been spent or the surface is complete; at least one sum when the
        /// surface is not complete, so a budget below one sum still advances.
        /// </summary>
        /// <returns>The phi-equivalents this call spent.</returns>
        public int Step(int budget)
        {
            var spent = 0L;
            var sums = 0;
            while (!IsComplete && (sums == 0 || spent < budget))
            {
                var row = _computed / Lab15.SurfaceStrikeCount;
                var strike = _computed % Lab15.SurfaceStrikeCount;
                var nodes = NodeSets[row];
                Volatilities[_computed] = Lab15ImpliedVolatility.Of(_model, Moneyness[strike], Maturities[row], nodes);
                spent += Lab15Run.StrikeSumCost(nodes.Abscissas.Length);
                sums++;
                _computed++;
            }

            return (int)Math.Min(spent, int.MaxValue);
        }

        /// <summary>The finished surface; the same instance on every call.</summary>
        /// <exception cref="InvalidOperationException">The surface is not complete.</exception>
        public Lab15Surface Build()
        {
            if (!IsComplete)
            {
                throw new InvalidOperationException("The surface is not complete.");
            }

            return _built ??= new Lab15Surface(this);
        }
    }
}
