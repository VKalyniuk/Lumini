namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's smile and term structure (spec Q-067 Domain items 3, 5, 6 and 8): the implied volatility
/// at the 57 moneyness strikes for T/4, T/2 and T, and at K = S0 for the 40 term maturities
/// <c>T j / 40</c>. Every value is computed at unit spot with strike = moneyness, so it is the same
/// double for every S0; none depends on the seed or a Paths or View key. Immutable: every
/// <see cref="Estimate"/> is built once and the accessors return the stored instances.
/// </summary>
/// <remarks>
/// Maturity j (1..40) is one work item of the run (R2): for even j a <see cref="Lab15Nodes.ForGrid"/>
/// set, used by the term point, by the smile row at j = 10, 20, 40 and by the surface; for odd j a
/// <see cref="Lab15Nodes.ForStrike"/> set at K = S0, used by the term point only. Grid strike i is
/// <c>(56 + i) / 80</c>, so node 24 is exactly 1.0 and the at-the-money value at T is exactly
/// <see cref="Lab15Theory.AtmVolatility"/>.
/// </remarks>
public sealed class Lab15Smile
{
    // The term maturities j whose grid sets also price a smile row: T/4, T/2 and T.
    private static readonly int[] SmileTermIndexes = [10, 20, 40];

    // The grid strikes at 0.9, 1.0 and 1.1.
    private const int SkewLowStrike = 16;
    private const int AtmStrike = 24;
    private const int SkewHighStrike = 32;

    private readonly double[] _moneyness;
    private readonly double[] _smileMaturities;
    private readonly double[] _termMaturities;
    private readonly Estimate[] _volatilities;
    private readonly Estimate[] _termVolatilities;

    private Lab15Smile(Builder builder)
    {
        Model = builder.Model;
        Maturity = builder.Maturity;
        _moneyness = builder.Moneyness;
        _termMaturities = builder.TermMaturities;
        _smileMaturities = [.. SmileTermIndexes.Select(j => _termMaturities[j - 1])];
        _volatilities = builder.Volatilities;
        _termVolatilities = builder.TermVolatilities;
        NodeSets = builder.NodeSets;

        AtmVolatility = _volatilities[2 * Lab15.SmileStrikeCount + AtmStrike];
        var low = _volatilities[2 * Lab15.SmileStrikeCount + SkewLowStrike];
        var high = _volatilities[2 * Lab15.SmileStrikeCount + SkewHighStrike];
        Skew = low.IsDefined && high.IsDefined
            ? Estimate.Of(low.Value - high.Value)
            : Estimate.Undefined(new NoImpliedVolatility());
        (UndefinedCount, VolatilityRange) = Summary(_volatilities);
    }

    /// <summary>The 57 grid moneyness values K / S0, <c>Moneyness[i] = (56 + i) / 80</c>: 0.7 to 1.4.</summary>
    public IReadOnlyList<double> Moneyness => _moneyness;

    /// <summary>The three smile maturities T/4, T/2 and T.</summary>
    public IReadOnlyList<double> SmileMaturities => _smileMaturities;

    /// <summary>The 40 term maturities, <c>TermMaturities[j - 1] = T (j / 40)</c>.</summary>
    public IReadOnlyList<double> TermMaturities => _termMaturities;

    /// <summary>
    /// The skew at T: the implied volatility at 0.9 S0 minus at 1.1 S0; undefined with
    /// <see cref="NoImpliedVolatility"/> when either is.
    /// </summary>
    public Estimate Skew { get; }

    /// <summary>The implied volatility at K = S0 and T: <see cref="Lab15Theory.AtmVolatility"/>.</summary>
    public Estimate AtmVolatility { get; }

    /// <summary>The number of undefined smile volatilities, of the 3 x 57.</summary>
    public int UndefinedCount { get; }

    /// <summary>The smallest and largest defined smile volatility; <c>null</c> when none is defined.</summary>
    public (double Min, double Max)? VolatilityRange { get; }

    // The unit-spot model and the longest maturity T the smile is of: the grid cache key (Domain 8).
    internal Lab15Model Model { get; }

    internal double Maturity { get; }

    // The node set of each term maturity j at index j - 1; the surface reuses the even ones.
    internal IReadOnlyList<Lab15Nodes> NodeSets { get; }

    /// <summary>
    /// The implied volatility at smile maturity <paramref name="maturity"/> (0..2: T/4, T/2, T) and
    /// grid strike <paramref name="strike"/> (0..56); undefined with <see cref="NoImpliedVolatility"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An index is outside its range.</exception>
    public Estimate Volatility(int maturity, int strike)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maturity);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(maturity, SmileTermIndexes.Length);
        ArgumentOutOfRangeException.ThrowIfNegative(strike);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(strike, Lab15.SmileStrikeCount);
        return _volatilities[maturity * Lab15.SmileStrikeCount + strike];
    }

    /// <summary>
    /// The implied volatility at K = S0 and term maturity <c>T j / 40</c>, <paramref name="j"/> in
    /// 1..40; undefined with <see cref="NoImpliedVolatility"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="j"/> is outside 1..40.</exception>
    public Estimate TermVolatility(int j)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(j, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(j, Lab15.TermPointCount);
        return _termVolatilities[j - 1];
    }

    /// <summary>The smile and term structure of <paramref name="parameters"/>: the values of run items 1..40.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab15Smile For(Lab15Parameters parameters)
    {
        Lab15Run.Check(parameters);
        var builder = new Builder(Lab15Model.From(parameters).AtUnitSpot, parameters.Maturity);
        while (!builder.IsComplete)
        {
            builder.ComputeNext();
        }

        return builder.Build();
    }

    // The undefined count and the defined range of values.
    internal static (int UndefinedCount, (double Min, double Max)? Range) Summary(Estimate[] values)
    {
        var undefined = 0;
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        foreach (var value in values)
        {
            if (!value.IsDefined)
            {
                undefined++;
                continue;
            }

            min = Math.Min(min, value.Value);
            max = Math.Max(max, value.Value);
        }

        return (undefined, undefined == values.Length ? null : (min, max));
    }

    /// <summary>
    /// The smile's work items 1..40 in j order, each built in steps (spec Q-071 rule 5):
    /// <see cref="Step"/> advances the current item by at least one unit, <see cref="ComputeNext"/>
    /// runs it to its end, <see cref="Build"/> builds the smile once all 40 are done. Item j runs its
    /// node-set steps (<see cref="Lab15Nodes.Builder"/>), then, for j = 10, 20, 40, its 57 strike
    /// sums one at a time, then its term point. Any budget sequence gives the same values: only the
    /// points where the caller may stop differ. Mutable, single owner.
    /// </summary>
    internal sealed class Builder
    {
        // The current item's node-set builder, its finished set and its next smile strike; null
        // and 0 between items.
        private Lab15Nodes.Builder? _nodesBuilder;
        private Lab15Nodes? _nodes;
        private int _strike;

        // The holder item 40 takes its grid set from, shared with the theory (spec Q-071 rule 13);
        // null when item 40 builds its own.
        private readonly Lab15GridSetHolder? _gridSet;

        public Builder(Lab15Model unitModel, double maturity)
            : this(unitModel, maturity, 1)
        {
        }

        // A builder whose item 40 steps and reads gridSet's set, the grid set of T for its key.
        internal Builder(Lab15GridSetHolder gridSet)
            : this(gridSet.Model, gridSet.Maturity, 1)
        {
            _gridSet = gridSet;
        }

        // A builder whose first item is firstItem: the items before it are not computed and the
        // smile cannot be built. A test steps a single item of the capped corner with it (spec
        // Q-071 rule 18).
        internal Builder(Lab15Model unitModel, double maturity, int firstItem)
        {
            Model = unitModel;
            Maturity = maturity;
            Moneyness = new double[Lab15.SmileStrikeCount];
            for (var i = 0; i < Moneyness.Length; i++)
            {
                Moneyness[i] = (56 + i) / 80.0;
            }

            TermMaturities = new double[Lab15.TermPointCount];
            for (var j = 1; j <= TermMaturities.Length; j++)
            {
                TermMaturities[j - 1] = maturity * (j / 40.0);
            }

            Volatilities = new Estimate[SmileTermIndexes.Length * Lab15.SmileStrikeCount];
            TermVolatilities = new Estimate[Lab15.TermPointCount];
            NodeSets = new Lab15Nodes[Lab15.TermPointCount];
            Computed = firstItem - 1;
        }

        public Lab15Model Model { get; }

        public double Maturity { get; }

        public double[] Moneyness { get; }

        public double[] TermMaturities { get; }

        public Estimate[] Volatilities { get; }

        public Estimate[] TermVolatilities { get; }

        public Lab15Nodes[] NodeSets { get; }

        // The maturities computed so far, 0..40.
        public int Computed { get; private set; }

        public bool IsComplete => Computed == Lab15.TermPointCount;

        // The characteristic-function values the node sets evaluated so far.
        public long CharacteristicFunctionsEvaluated { get; private set; }

        /// <summary>
        /// Computes term maturity <c>Computed + 1</c> to its end: its node set, its term point and,
        /// at j = 10, 20, 40, its smile row. Returns the characteristic-function values its set computed.
        /// </summary>
        /// <exception cref="InvalidOperationException">Every maturity is computed.</exception>
        public int ComputeNext()
        {
            var j = Computed + 1;
            Step(int.MaxValue);
            return NodeSets[j - 1].CharacteristicFunctionCount;
        }

        /// <summary>
        /// Advances term maturity <c>Computed + 1</c> until the step has spent at least
        /// <paramref name="budget"/> phi-equivalents or the item is finished; at least one unit (a
        /// tail check, a panel, a strike sum or the term point), so a budget below one unit still
        /// advances. A node-set unit costs the phi it evaluates, a strike sum
        /// <see cref="Lab15Run.StrikeSumCost"/> (spec Q-071 rule 6). It never starts the next item.
        /// </summary>
        /// <returns>The phi-equivalents this step spent.</returns>
        /// <exception cref="InvalidOperationException">Every maturity is computed.</exception>
        public int Step(int budget)
        {
            if (IsComplete)
            {
                throw new InvalidOperationException("Every smile maturity is computed.");
            }

            var j = Computed + 1;
            var maturity = TermMaturities[j - 1];
            var spent = 0;
            while (Computed < j && (spent == 0 || spent < budget))
            {
                if (_nodes is null && _gridSet is not null && j == Lab15.TermPointCount)
                {
                    // The shared set: stepped here unless another reader has built it, then read
                    // once complete, so it is built once.
                    if (!_gridSet.IsBuilt)
                    {
                        var shared = _gridSet.Builder;
                        var evaluated = shared.Step(budget - spent);
                        CharacteristicFunctionsEvaluated += evaluated;
                        spent += evaluated;
                        if (!shared.IsComplete)
                        {
                            continue;
                        }
                    }

                    _nodes = _gridSet.Set;
                    continue;
                }

                if (_nodes is null)
                {
                    _nodesBuilder ??= j % 2 == 0
                        ? Lab15Nodes.Builder.ForGrid(Model, maturity)
                        : Lab15Nodes.Builder.ForStrike(Model, 1.0, maturity);
                    var evaluated = _nodesBuilder.Step(budget - spent);
                    CharacteristicFunctionsEvaluated += evaluated;
                    spent += evaluated;
                    if (_nodesBuilder.IsComplete)
                    {
                        _nodes = _nodesBuilder.Build();
                        _nodesBuilder = null;
                    }

                    continue;
                }

                var cost = Lab15Run.StrikeSumCost(_nodes.Abscissas.Length);
                var row = Array.IndexOf(SmileTermIndexes, j);
                if (row >= 0)
                {
                    Volatilities[row * Lab15.SmileStrikeCount + _strike] =
                        Lab15ImpliedVolatility.Of(Model, Moneyness[_strike], maturity, _nodes);
                    _strike++;
                    spent += cost;
                    if (_strike < Moneyness.Length)
                    {
                        continue;
                    }

                    // Node 24 is exactly 1.0: the term point is the same value, so the last strike
                    // sum finishes the item.
                    TermVolatilities[j - 1] = Volatilities[row * Lab15.SmileStrikeCount + AtmStrike];
                }
                else
                {
                    TermVolatilities[j - 1] = Lab15ImpliedVolatility.Of(Model, 1.0, maturity, _nodes);
                    spent += cost;
                }

                NodeSets[j - 1] = _nodes;
                _nodes = null;
                _strike = 0;
                Computed = j;
            }

            return spent;
        }

        /// <summary>The smile once every maturity is computed.</summary>
        public Lab15Smile Build()
        {
            if (!IsComplete || NodeSets[0] is null)
            {
                throw new InvalidOperationException("The smile needs all 40 maturities.");
            }

            return new Lab15Smile(this);
        }
    }
}
