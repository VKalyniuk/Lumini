namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB11 run: the forward Dupire solve of the true local volatility, the noisy and smoothed
/// quotes, the recovered local volatility and its mask, the repricing on the recovered surface and
/// the implied volatility of every quote, for one set of parameters and one seed (engine v1 LAB11
/// generation, spec Q-037 Domain items 3 and 5-9). Mutable with a single owner: it owns its
/// buffers and reuses them across <see cref="Retarget"/>, <see cref="Fill"/> and
/// <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>LAB11 has no progress (spec Q-032): <see cref="Max"/> counts work items, each roughly one
/// PDE step of work, in a fixed order - 100 forward steps, 50 quote rows, 50 recovered rows, 100
/// repricing steps and 2 550 implied-volatility inversions (<see cref="Lab11Grid.WorkItems"/>).
/// <see cref="Ready"/> counts the completed items; a stage is complete when its last item is.</para>
/// <para>A model change restarts at the forward solve, a noise or smoothing change - or a seed
/// change while there is noise - at the quotes; a view change computes nothing. After any sequence
/// of updates the run gives the same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab11Run
{
    // Item boundaries of the stages (item 8).
    private const int ForwardEnd = Lab11Grid.MaturityStepCount;
    private const int QuotesEnd = ForwardEnd + Lab11Grid.QuoteMaturityCount;
    private const int RecoveredEnd = QuotesEnd + Lab11Grid.QuoteMaturityCount;
    private const int RepricedEnd = RecoveredEnd + Lab11Grid.MaturityStepCount;

    private const int Strikes = Lab11Grid.StrikeCount;
    private const int Rows = Lab11Grid.MaturityStepCount + 1;
    private const int QuoteStrikes = Lab11Grid.QuoteStrikeCount;
    private const int QuoteMaturities = Lab11Grid.QuoteMaturityCount;
    private const int Cells = QuoteMaturities * QuoteStrikes;

    // The recovery's differences (item 6): the maturity difference T_(m+1) - T_(m-1) and the quote
    // strike spacing squared.
    private const double MaturityDifference = 0.08;
    private const double QuoteStrikeSpacingSquared = 4.5 * 4.5;

    // The convexity floor, doc 05's 1e-8 S0 per unit K^2 with S0 = 100 (item 6).
    private const double ConvexityFloor = 1e-6;

    private const double HalfStep = Lab11Grid.MaturityStep / 2;

    // The fine strikes K_i and the quote strikes K_q.
    private static readonly double[] FineStrikes = BuildStrikes(Strikes, Lab11Grid.Strike);
    private static readonly double[] QuoteStrikeValues = BuildStrikes(QuoteStrikes, Lab11Grid.QuoteStrike);

    // The forward and repriced fine grids, row j at j * 201; row 0 is the payoff, stored once.
    private readonly double[] _forward = new double[Rows * Strikes];
    private readonly double[] _repriced = new double[Rows * Strikes];

    // Per fine strike: the bracket sigma0 (1 + skew u + curv u^2) of the current model (item 3's
    // permitted cache), built in the first forward item.
    private readonly double[] _bracket = new double[Strikes];

    // A step's coefficients at the old and new time, the Rannacher middle row and the solver's work.
    private readonly double[] _previousCoefficients = new double[Strikes];
    private readonly double[] _coefficients = new double[Strikes];
    private readonly double[] _middle = new double[Strikes];
    private readonly double[] _work = new double[Lab11DupireSolver.WorkLength];

    // The quote normals Z_(m, q), and per quote row whether they are drawn and for which seed.
    private readonly double[] _normals = new double[Cells];
    private readonly bool[] _rowDrawn = new bool[QuoteMaturities];
    private readonly Seed[] _rowSeed = new Seed[QuoteMaturities];

    // A quote row before smoothing, and the 51 x 51 smoothing weights with their row sums for the
    // bandwidth _weightsBandwidth (NaN: none built).
    private readonly double[] _rawRow = new double[QuoteStrikes];
    private readonly double[] _weights = new double[QuoteStrikes * QuoteStrikes];
    private readonly double[] _weightSums = new double[QuoteStrikes];
    private double _weightsBandwidth = double.NaN;

    // Per quote cell (m * 51 + q): the smoothed quote; the recovery's CT, CKK, status and sigma_hat;
    // the repricing table; the implied volatility and whether it is defined.
    private readonly double[] _quotes = new double[Cells];
    private readonly double[] _timeDerivative = new double[Cells];
    private readonly double[] _convexity = new double[Cells];
    private readonly Lab11CellStatus[] _status = new Lab11CellStatus[Cells];
    private readonly double[] _recovered = new double[Cells];
    private readonly double[] _table = new double[Cells];
    private readonly double[] _implied = new double[Cells];
    private readonly bool[] _impliedDefined = new bool[Cells];

    // A repricing step's volatility row, the table interpolated to its time over the quote strikes.
    private readonly double[] _volatilityRow = new double[QuoteStrikes];

    private bool _hasTable;
    private int _substituted;
    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab11Run(Lab11Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs; a caller retargets it before any use. Row 0 of both solves is the
    // payoff max(100 - K_i, 0), stored exactly.
    private Lab11Run()
    {
        for (var i = 0; i < Strikes; i++)
        {
            var payoff = Math.Max(Lab11.InitialPrice - FineStrikes[i], 0);
            _forward[i] = payoff;
            _repriced[i] = payoff;
        }

        Parameters = null!;
    }

    /// <summary>
    /// The builder of the repricing table (item 7): from the statuses and recovered volatilities of
    /// the 2 550 quote cells, it fills the table and the substituted count and returns <c>false</c>
    /// when there is no valid cell.
    /// </summary>
    internal delegate bool TableBuilder(
        ReadOnlySpan<Lab11CellStatus> statuses, ReadOnlySpan<double> recovered, Span<double> table, out int substituted);

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab11Run Unfilled(Lab11Parameters parameters, Seed seed)
    {
        var run = new Lab11Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab11Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The number of work items of a whole run, <see cref="Lab11Grid.WorkItems"/>.</summary>
    public int Max => Lab11Grid.WorkItems;

    /// <summary>The number of leading work items completed for the current inputs.</summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every work item is complete: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Max;

    // The work items computed so far; a test reads it to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    // The quote normals drawn so far; a test reads it to see when a row redraws.
    internal long NormalsDrawn { get; private set; }

    // The repricing table builder, the nearest valid cell by default; a test injects its own
    // before filling.
    internal TableBuilder BuildTable { get; set; } = NearestValidTable;

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab11Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any item (item 8), and sets <see cref="Ready"/>: a model change to 0; a noise or
    /// smoothing change, or a seed change with noise, to at most 100 (the forward solve kept); a
    /// seed change without noise or a view change keeps it. A combined change applies the smallest.
    /// O(1) apart from the parameter check; nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab11Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab11.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB11 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        var ready = _ready;
        if (!_initialised
            || parameters.BaseVolatility != Parameters.BaseVolatility
            || parameters.Skew != Parameters.Skew
            || parameters.Curvature != Parameters.Curvature
            || parameters.TermSlope != Parameters.TermSlope)
        {
            ready = 0;
        }
        else
        {
            if (parameters.Noise != Parameters.Noise || parameters.Smoothing != Parameters.Smoothing)
            {
                ready = Math.Min(ready, ForwardEnd);
            }

            if (seed != Seed && parameters.Noise > 0)
            {
                ready = Math.Min(ready, ForwardEnd);
            }
        }

        if (!_initialised || seed != Seed)
        {
            _baseKey = StreamKey.Base(seed, Lab11.Id, Lab11.StreamName);
        }

        Parameters = parameters;
        Seed = seed;
        _initialised = true;
        _ready = ready;
    }

    /// <summary>
    /// Completes work items in order up to <c>min(target, Max)</c>, at most
    /// <paramref name="maxItems"/> of them, and returns the new <see cref="Ready"/>; any chunking
    /// gives the same values. A target at or below <see cref="Ready"/> changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Max);
        var done = 0;
        while (_ready < end && done < maxItems)
        {
            RunItem(_ready);
            _ready += 1;
            done += 1;
        }

        ItemsComputed += done;
        return _ready;
    }

    /// <summary>
    /// The complete snapshot: fresh objects the caller owns. <paramref name="progress"/> must be
    /// <see cref="Max"/> (LAB11 has no progress; the session always passes it).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is not <see cref="Max"/>.</exception>
    /// <exception cref="InvalidOperationException">The run is not complete.</exception>
    public Lab11Snapshot Snapshot(int progress)
    {
        CheckProgress(progress);
        if (!IsComplete)
        {
            throw new InvalidOperationException(
                $"The run has completed {_ready} of {Max} items; fill it first.");
        }

        return Assemble();
    }

    /// <summary>
    /// The snapshot to draw while the run is filling: every completed stage, never a partial one
    /// (question 13). Equals <see cref="Snapshot"/> when the run is complete.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is not <see cref="Max"/>.</exception>
    public Lab11Snapshot Provisional(int progress)
    {
        CheckProgress(progress);
        return Assemble();
    }

    /// <summary>
    /// The status of a recovered cell (item 6): the first failing rule of <c>Edge</c>,
    /// <c>LowConvexity</c> (<c>!(ckk &gt;= 1e-6)</c>, so a NaN fails here), <c>NegativeCalendar</c>
    /// (<c>ct &lt; 0</c>), <c>NotFinite</c> (<c>v</c> not finite) and <c>Negative</c> (<c>v &lt; 0</c>);
    /// else <c>Valid</c>.
    /// </summary>
    internal static Lab11CellStatus Classify(bool edge, double ct, double ckk, double v)
    {
        if (edge)
        {
            return Lab11CellStatus.Edge;
        }

        if (!(ckk >= ConvexityFloor))
        {
            return Lab11CellStatus.LowConvexity;
        }

        if (ct < 0)
        {
            return Lab11CellStatus.NegativeCalendar;
        }

        if (!double.IsFinite(v))
        {
            return Lab11CellStatus.NotFinite;
        }

        return v < 0 ? Lab11CellStatus.Negative : Lab11CellStatus.Valid;
    }

    // The forward solve's price at fine node (j, i); a test reads the fine grid.
    internal double ForwardPrice(int j, int i) => _forward[j * Strikes + i];

    // The repricing solve's price at fine node (j, i).
    internal double RepricedFinePrice(int j, int i) => _repriced[j * Strikes + i];

    // The recovery's CT and CKK at quote cell (m, q); NaN at an edge cell.
    internal double TimeDerivative(int m, int q) => _timeDerivative[m * QuoteStrikes + q];

    internal double Convexity(int m, int q) => _convexity[m * QuoteStrikes + q];

    // The stages complete at ready.
    internal static Lab11Stages StagesAt(int ready)
    {
        var stages = Lab11Stages.None;
        if (ready >= ForwardEnd)
        {
            stages |= Lab11Stages.Forward;
        }

        if (ready >= QuotesEnd)
        {
            stages |= Lab11Stages.Quotes;
        }

        if (ready >= RecoveredEnd)
        {
            stages |= Lab11Stages.Recovered;
        }

        if (ready >= RepricedEnd)
        {
            stages |= Lab11Stages.Repriced;
        }

        if (ready >= Lab11Grid.WorkItems)
        {
            stages |= Lab11Stages.Implied;
        }

        return stages;
    }

    // The default table (item 7): a valid cell keeps its sigma_hat; any other takes the value of
    // the nearest valid cell - the smallest dm^2 + dq^2, then the lower m, then the lower q.
    internal static bool NearestValidTable(
        ReadOnlySpan<Lab11CellStatus> statuses, ReadOnlySpan<double> recovered, Span<double> table, out int substituted)
    {
        substituted = 0;
        if (!statuses.Contains(Lab11CellStatus.Valid))
        {
            return false;
        }

        // Per cell, the nearest valid column in its own row at or left of it and at or right of
        // it (-1: none); within a row the nearest valid cell to column q is one of the two, the
        // left one on a tie.
        var left = new int[Cells];
        var right = new int[Cells];
        for (var m = 0; m < QuoteMaturities; m++)
        {
            var row = m * QuoteStrikes;
            var last = -1;
            for (var q = 0; q < QuoteStrikes; q++)
            {
                last = statuses[row + q] == Lab11CellStatus.Valid ? q : last;
                left[row + q] = last;
            }

            last = -1;
            for (var q = QuoteStrikes - 1; q >= 0; q--)
            {
                last = statuses[row + q] == Lab11CellStatus.Valid ? q : last;
                right[row + q] = last;
            }
        }

        for (var c = 0; c < Cells; c++)
        {
            if (statuses[c] == Lab11CellStatus.Valid)
            {
                table[c] = recovered[c];
                continue;
            }

            table[c] = recovered[NearestValid(left, right, c / QuoteStrikes, c % QuoteStrikes)];
            substituted += 1;
        }

        return true;
    }

    // The nearest valid cell to (m, q) by (dm^2 + dq^2, m, q): each row's best candidate is its
    // nearest valid column, and rows are visited in increasing m, so only a strictly nearer
    // candidate replaces the choice. Some cell is valid, so one is found.
    private static int NearestValid(int[] left, int[] right, int m, int q)
    {
        var best = -1;
        var bestDistance = int.MaxValue;
        for (var row = 0; row < QuoteMaturities; row++)
        {
            var dm = row - m;
            if (dm * dm > bestDistance)
            {
                // Every later row is further still.
                if (dm > 0)
                {
                    break;
                }

                continue;
            }

            var cell = row * QuoteStrikes + q;
            var l = left[cell];
            var r = right[cell];
            var column = l < 0 ? r : r < 0 || q - l <= r - q ? l : r;
            if (column < 0)
            {
                continue;
            }

            var dq = column - q;
            var distance = dm * dm + dq * dq;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = row * QuoteStrikes + column;
            }
        }

        return best;
    }

    private static double[] BuildStrikes(int count, Func<int, double> strike)
    {
        var strikes = new double[count];
        for (var i = 0; i < count; i++)
        {
            strikes[i] = strike(i);
        }

        return strikes;
    }

    private void CheckProgress(int progress)
    {
        if (progress != Max)
        {
            throw new ArgumentOutOfRangeException(
                nameof(progress), progress, $"LAB11 has no progress; it must be {Max}.");
        }
    }

    // Item 8's fixed order.
    private void RunItem(int item)
    {
        if (item < ForwardEnd)
        {
            ForwardStep(item + 1);
        }
        else if (item < QuotesEnd)
        {
            QuoteRow(item - ForwardEnd);
        }
        else if (item < RecoveredEnd)
        {
            RecoveredRow(item - QuotesEnd);
        }
        else if (item < RepricedEnd)
        {
            RepricingStep(item - RecoveredEnd + 1);
        }
        else
        {
            ImpliedCell(item - RepricedEnd);
        }
    }

    // Forward step j (item 3); the first builds the bracket of the current model.
    private void ForwardStep(int j)
    {
        if (j == 1)
        {
            var p = Parameters;
            for (var i = 0; i < Strikes; i++)
            {
                var u = Math.Tanh(Math.Log(FineStrikes[i] / Lab11.InitialPrice));
                _bracket[i] = p.BaseVolatility * (1 + p.Skew * u + p.Curvature * u * u);
            }
        }

        Solve(_forward, j, repriced: false);
    }

    // Repricing step j (item 7); the first builds the table. With no valid cell every step is a
    // no-op.
    private void RepricingStep(int j)
    {
        if (j == 1)
        {
            _hasTable = BuildTable(_status, _recovered, _table, out _substituted);
            if (!_hasTable)
            {
                _substituted = 0;
            }
        }

        if (_hasTable)
        {
            Solve(_repriced, j, repriced: true);
        }
    }

    // Step j of a solve into grid row j: two implicit half steps for j = 1, 2 (Rannacher), else
    // Crank-Nicolson.
    private void Solve(double[] grid, int j, bool repriced)
    {
        var previous = grid.AsSpan((j - 1) * Strikes, Strikes);
        var next = grid.AsSpan(j * Strikes, Strikes);
        var time = Lab11Grid.Maturity(j);
        if (j <= 2)
        {
            Coefficients((2 * j - 1) * HalfStep, repriced, _coefficients);
            Lab11DupireSolver.HalfStepImplicit(_coefficients, previous, _middle, _work);
            Coefficients(time, repriced, _coefficients);
            Lab11DupireSolver.HalfStepImplicit(_coefficients, _middle, next, _work);
        }
        else
        {
            Coefficients(Lab11Grid.Maturity(j - 1), repriced, _previousCoefficients);
            Coefficients(time, repriced, _coefficients);
            Lab11DupireSolver.Step(_previousCoefficients, _coefficients, previous, next, _work);
        }
    }

    // a_i(t) for the interior nodes: from the true local volatility, the cached bracket times
    // (1 + slope t), bit-identical to Lab11Theory.LocalVolatility; or from the repricing table,
    // bilinear in (T, K) and flat beyond its first and last rows.
    private void Coefficients(double t, bool repriced, double[] coefficients)
    {
        if (!repriced)
        {
            var factor = 1 + Parameters.TermSlope * t;
            for (var i = 1; i < Strikes - 1; i++)
            {
                coefficients[i] = Lab11DupireSolver.Coefficient(_bracket[i] * factor, FineStrikes[i]);
            }

            return;
        }

        InterpolateRow(t);
        for (var i = 1; i < Strikes - 1; i++)
        {
            var q = i / Lab11Grid.QuoteStrikeStride;
            var r = i % Lab11Grid.QuoteStrikeStride;
            var left = _volatilityRow[q];
            var volatility = r == 0
                ? left
                : left + r / (double)Lab11Grid.QuoteStrikeStride * (_volatilityRow[q + 1] - left);
            coefficients[i] = Lab11DupireSolver.Coefficient(volatility, FineStrikes[i]);
        }
    }

    // The table at time t over the quote strikes: linear between the two quote maturities around
    // t, the first row below T_0 and the last above T_49.
    private void InterpolateRow(double t)
    {
        var first = Lab11Grid.QuoteMaturity(0);
        var last = Lab11Grid.QuoteMaturity(QuoteMaturities - 1);
        if (t <= first || t >= last)
        {
            var row = (t <= first ? 0 : QuoteMaturities - 1) * QuoteStrikes;
            Array.Copy(_table, row, _volatilityRow, 0, QuoteStrikes);
            return;
        }

        const double spacing = 2 * Lab11Grid.MaturityStep;
        var m = Math.Clamp((int)((t - first) / spacing), 0, QuoteMaturities - 2);
        var w = (t - Lab11Grid.QuoteMaturity(m)) / spacing;
        var lower = m * QuoteStrikes;
        var upper = lower + QuoteStrikes;
        for (var q = 0; q < QuoteStrikes; q++)
        {
            var a = _table[lower + q];
            _volatilityRow[q] = a + w * (_table[upper + q] - a);
        }
    }

    // Quote row m (item 5): draws the row's normals when they are stale and there is noise,
    // applies eps and smooths.
    private void QuoteRow(int m)
    {
        var p = Parameters;
        var eps = p.Noise;
        var row = m * QuoteStrikes;
        if (eps > 0 && (!_rowDrawn[m] || _rowSeed[m] != Seed))
        {
            for (var q = 0; q < QuoteStrikes; q++)
            {
                var generator = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)(row + q)));
                _normals[row + q] = generator.NextNormal();
            }

            NormalsDrawn += QuoteStrikes;
            _rowDrawn[m] = true;
            _rowSeed[m] = Seed;
        }

        var forwardRow = (2 * m + 1) * Strikes;
        for (var q = 0; q < QuoteStrikes; q++)
        {
            var price = _forward[forwardRow + q * Lab11Grid.QuoteStrikeStride];
            _rawRow[q] = eps > 0 ? price + eps * _normals[row + q] : price;
        }

        var h = p.Smoothing;
        if (!(h > 0))
        {
            Array.Copy(_rawRow, 0, _quotes, row, QuoteStrikes);
            return;
        }

        if (_weightsBandwidth != h)
        {
            BuildWeights(h);
        }

        for (var q = 0; q < QuoteStrikes; q++)
        {
            var sum = 0.0;
            var weights = q * QuoteStrikes;
            for (var b = 0; b < QuoteStrikes; b++)
            {
                sum += _weights[weights + b] * _rawRow[b];
            }

            _quotes[row + q] = sum / _weightSums[q];
        }
    }

    // w_qb = exp(-0.5 ((K_q - K_b) / h)^2) over all 51 strikes b in order, and their sums.
    private void BuildWeights(double h)
    {
        for (var q = 0; q < QuoteStrikes; q++)
        {
            var sum = 0.0;
            for (var b = 0; b < QuoteStrikes; b++)
            {
                var d = (QuoteStrikeValues[q] - QuoteStrikeValues[b]) / h;
                var w = Math.Exp(-0.5 * (d * d));
                _weights[q * QuoteStrikes + b] = w;
                sum += w;
            }

            _weightSums[q] = sum;
        }

        _weightsBandwidth = h;
    }

    // Recovered row m (item 6): CT, CKK, Dupire's ratio, the status and sigma_hat per cell.
    private void RecoveredRow(int m)
    {
        var row = m * QuoteStrikes;
        for (var q = 0; q < QuoteStrikes; q++)
        {
            var c = row + q;
            var edge = m == 0 || m == QuoteMaturities - 1 || q == 0 || q == QuoteStrikes - 1;
            if (edge)
            {
                _timeDerivative[c] = double.NaN;
                _convexity[c] = double.NaN;
                _status[c] = Lab11CellStatus.Edge;
                _recovered[c] = 0;
                continue;
            }

            var ct = (_quotes[c + QuoteStrikes] - _quotes[c - QuoteStrikes]) / MaturityDifference;
            var ckk = (_quotes[c + 1] - 2 * _quotes[c] + _quotes[c - 1]) / QuoteStrikeSpacingSquared;
            var k = QuoteStrikeValues[q];
            var v = 2 * ct / (k * k * ckk);
            var status = Classify(false, ct, ckk, v);
            _timeDerivative[c] = ct;
            _convexity[c] = ckk;
            _status[c] = status;
            _recovered[c] = status == Lab11CellStatus.Valid ? Math.Sqrt(v) : 0;
        }
    }

    // Implied-volatility item k (item 4): the call inversion of the smoothed quote, r = 0.
    private void ImpliedCell(int k)
    {
        var m = k / QuoteStrikes;
        var q = k % QuoteStrikes;
        _impliedDefined[k] = BlackScholes.TryImpliedVolatility(
            OptionType.Call,
            _quotes[k],
            Lab11.InitialPrice,
            QuoteStrikeValues[q],
            Lab11Grid.QuoteMaturity(m),
            0,
            out _implied[k]);
    }

    // The snapshot of the completed stages; the stages not complete stay null.
    private Lab11Snapshot Assemble()
    {
        var stages = StagesAt(_ready);
        var theory = Lab11Theory.Of(Parameters);
        double[]? prices = null;
        double[]? quotes = null;
        Lab11CellStatus[]? statuses = null;
        double[]? recovered = null;
        double[]? repriced = null;
        double[]? implied = null;
        bool[]? impliedDefined = null;

        if ((stages & Lab11Stages.Forward) != 0)
        {
            prices = QuoteNodes(_forward);
        }

        if ((stages & Lab11Stages.Quotes) != 0)
        {
            quotes = (double[])_quotes.Clone();
        }

        if ((stages & Lab11Stages.Recovered) != 0)
        {
            statuses = (Lab11CellStatus[])_status.Clone();
            recovered = (double[])_recovered.Clone();
        }

        if ((stages & Lab11Stages.Repriced) != 0 && _hasTable)
        {
            repriced = QuoteNodes(_repriced);
        }

        if ((stages & Lab11Stages.Implied) != 0)
        {
            implied = (double[])_implied.Clone();
            impliedDefined = (bool[])_impliedDefined.Clone();
        }

        return new Lab11Snapshot(
            stages, theory, prices, quotes, statuses, recovered, repriced, _substituted, implied, impliedDefined);
    }

    // The fine grid's values at the quote nodes, (2m + 1, 4q).
    private static double[] QuoteNodes(double[] grid)
    {
        var values = new double[Cells];
        for (var m = 0; m < QuoteMaturities; m++)
        {
            var row = (2 * m + 1) * Strikes;
            for (var q = 0; q < QuoteStrikes; q++)
            {
                values[m * QuoteStrikes + q] = grid[row + q * Lab11Grid.QuoteStrikeStride];
            }
        }

        return values;
    }
}
