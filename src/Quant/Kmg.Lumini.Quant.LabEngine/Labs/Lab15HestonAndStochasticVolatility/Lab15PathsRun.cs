namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB15's Paths run: Monte Carlo paths of the Heston model for one set of parameters and one
/// seed, the check call's estimate over any prefix of paths, the histogram of <c>ln S_T</c> and the
/// share of paths whose variance reached 0 (engine v1 LAB15 Paths generation, spec Q-068 Domain
/// items 1-7). Mutable with a single owner: it owns its buffers and reuses them across
/// <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Path <c>i</c> (0-based) uses the generator seeded from item <c>i</c> of the stream
/// <c>("lab15", "paths")</c> and draws per step first <c>Z1</c>, then <c>Z2</c>; no model parameter
/// enters a draw (item 1). The scheme is full-truncation Euler in log price (item 2): with
/// <c>v+ = max(v, 0)</c> and <c>W = rho Z1 + sqrt(1 - rho^2) Z2</c>,
/// <c>Y_(n+1) = Y_n + (-v+ / 2) dt + sqrt(v+ dt) Z1</c> from <c>Y_0 = 0</c> and
/// <c>v_(n+1) = v_n + kappa (theta - v+) dt + xi sqrt(v+ dt) W</c> from <c>v_0 = v0</c>; the log
/// price is <c>x_n = ln S0 + r (n dt) + Y_n</c>, so <c>s0</c> and <c>rate</c> never enter
/// <c>Y</c>.</para>
/// <para>Per path the run keeps <c>Y_T</c> and whether its variance reached 0, and the full
/// <c>Y</c> and <c>v+</c> of the first <see cref="Lab15.DrawnPathCount"/> paths; no normal is
/// stored (item 3). The check's fold, the histogram and the zero count run over the ready prefix
/// in path order; a snapshot below <see cref="Ready"/> refolds its prefix from the stored
/// <c>Y_T</c>, and a fold made stale by a <c>kstar</c>, <c>s0</c>, <c>rate</c> or shrinking
/// <c>paths</c> change is refolded by the next <see cref="Fill"/> that extends or by a snapshot
/// at <see cref="Ready"/> (items 4 and 5).</para>
/// <para>The progress unit is the path and the work item the path-step: <see cref="Fill"/>
/// simulates whole paths only. After any sequence of updates the run gives the same values as a
/// new run with the final inputs.</para>
/// </remarks>
public sealed class Lab15PathsRun
{
    // The largest number of paths LAB15 allows; the per-path buffers never grow beyond it.
    private const int MaxPaths = 20_000;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    // Y_T and the zero flag of paths 0.._simulated-1, valid for the current seed, model and
    // structure; kept beyond the paths for a regrow.
    private double[] _terminal = [];
    private bool[] _reachedZero = [];

    // Y_n and v+_n of the drawn paths, path j's step n at j * (StepCount + 1) + n.
    private double[] _drawnY = [];
    private double[] _drawnVariance = [];

    private int _simulated;
    private int _ready;

    // The running fold over paths 0.._ready-1 at the current inputs, unless stale; null until a
    // fold is needed.
    private Fold? _fold;
    private bool _foldStale;

    private ulong _baseKey;
    private bool _initialised;

    // The current transform of Y (item 2): ln S0, r (N dt), e^(-rT) and K*.
    private double _logSpot;
    private double _terminalDrift;
    private double _discount;
    private double _strike;

    // The theory of the current parameters: the owning Lab15Run's when it gave one, else built when
    // a fold or a snapshot needs it; null before.
    private Lab15Theory? _theory;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab15PathsRun(Lab15Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab15PathsRun()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no normal is drawn and no path buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab15PathsRun Unfilled(Lab15Parameters parameters, Seed seed)
    {
        var run = new Lab15PathsRun();
        run.Retarget(parameters, seed);
        return run;
    }

    // As Unfilled, with the theory of parameters given by the owning Lab15Run, so the sub-run builds
    // no theory of its own (spec Q-071 rule 12).
    internal static Lab15PathsRun Unfilled(Lab15Parameters parameters, Seed seed, Lab15Theory theory)
    {
        var run = new Lab15PathsRun();
        run.Retarget(parameters, seed, theory);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab15Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The largest progress, the number of paths.</summary>
    public int Max => Parameters.Paths;

    /// <summary>The number of leading paths ready for the current inputs, at most <see cref="Max"/>.</summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every path is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Max;

    /// <summary>The number of steps of every path, <see cref="Lab15.StepCount"/> of T and the steps per year.</summary>
    public int StepCount { get; private set; }

    /// <summary>The time step <c>dt = T / StepCount</c>.</summary>
    public double TimeStep { get; private set; }

    // The path-steps simulated so far; the items Fill's cap counts. A test reads it to see what a
    // change recomputes.
    internal long ItemsComputed { get; private set; }

    // The paths folded again from the stored Y_T, by Fill or a snapshot; never items.
    internal long PathsRefolded { get; private set; }

    // The theories this run built itself; a run given its owner's theory builds none (spec Q-071
    // rule 12).
    internal long TheoriesBuilt { get; private set; }

    // The paths whose stored Y_T is valid for the current seed, model and structure; at least Ready.
    internal int Simulated => _simulated;

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab15Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// simulating any path (Domain item 5), and sets <see cref="Ready"/>. A change of the seed,
    /// <c>v0</c>, <c>theta</c>, <c>kappa</c>, <c>xi</c>, <c>rho</c>, <c>maturity</c> or
    /// <c>steps</c> drops <see cref="Ready"/> and <see cref="Simulated"/> to 0; <c>kstar</c>,
    /// <c>s0</c> and <c>rate</c> keep <see cref="Ready"/> and make the fold stale; growing
    /// <c>paths</c> keeps <see cref="Ready"/>, shrinking it lowers <see cref="Ready"/> to the new
    /// count and makes the fold stale; the tab changes nothing. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab15Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Lab15Run.Check(parameters);

        if (!_initialised || seed != Seed || !SameSimulation(Parameters, parameters))
        {
            if (!_initialised || seed != Seed)
            {
                _baseKey = StreamKey.Base(seed, Lab15.Id, Lab15.PathsStreamName);
            }

            StepCount = Lab15.StepCount(parameters.Maturity, parameters.StepsPerYear);
            TimeStep = parameters.Maturity / StepCount;
            _simulated = 0;
            _ready = 0;
            _fold = null;
            _foldStale = false;
            _theory = null;
        }
        else if (!SameTransform(Parameters, parameters))
        {
            _foldStale = true;
            _theory = null;
        }

        if (parameters.Paths < _ready)
        {
            _ready = parameters.Paths;
            _foldStale = true;
        }

        _logSpot = Math.Log(parameters.Spot);
        _terminalDrift = parameters.Rate * (StepCount * TimeStep);
        _discount = Math.Exp(-parameters.Rate * parameters.Maturity);
        _strike = parameters.CheckStrike;

        Parameters = parameters;
        Seed = seed;
        _initialised = true;
    }

    // As Retarget, then takes theory, the owning Lab15Run's theory of parameters, in place of the
    // one Retarget may have cleared (spec Q-071 rule 12).
    internal void Retarget(Lab15Parameters parameters, Seed seed, Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(theory);
        Retarget(parameters, seed);
        _theory = theory;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in path order. Paths already
    /// simulated are folded again at no item; from there every path costs <see cref="StepCount"/>
    /// items, and a path that does not fit within <paramref name="maxItems"/> is not started. A
    /// stale fold is refolded over the ready prefix first. Returns the new <see cref="Ready"/>; a
    /// target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Max);
        if (end <= _ready)
        {
            return _ready;
        }

        var fold = RunningFold();

        // Paths below Simulated hold a valid Y_T: they are folded again, at no item.
        if (_ready < _simulated)
        {
            var refolded = Math.Min(end, _simulated);
            FoldInto(fold, _ready, refolded);
            PathsRefolded += refolded - _ready;
            _ready = refolded;
        }

        var start = _ready;
        var stop = start + Math.Min(end - start, maxItems / StepCount);
        if (stop > start)
        {
            EnsureCapacity(stop);
            for (var i = start; i < stop; i++)
            {
                Simulate(i);
            }

            FoldInto(fold, start, stop);
            ItemsComputed += (long)(stop - start) * StepCount;
            _simulated = stop;
            _ready = stop;
        }

        return _ready;
    }

    /// <summary>
    /// The spot <c>S = exp(ln S0 + r (step dt) + Y_step)</c> of drawn path <paramref name="path"/>
    /// at <paramref name="step"/>; <c>S0</c> exactly at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="path"/> is outside <c>0..min(50, Ready)-1</c>, or <paramref name="step"/> outside <c>0..StepCount</c>.
    /// </exception>
    public double Spot(int path, int step)
    {
        var at = IndexOf(path, step);
        return step == 0 ? Parameters.Spot : Math.Exp(_logSpot + Parameters.Rate * (step * TimeStep) + _drawnY[at]);
    }

    /// <summary>
    /// The variance <c>v+ = max(v, 0)</c> of drawn path <paramref name="path"/> at
    /// <paramref name="step"/>; <c>v0</c> at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="path"/> is outside <c>0..min(50, Ready)-1</c>, or <paramref name="step"/> outside <c>0..StepCount</c>.
    /// </exception>
    public double Variance(int path, int step) => _drawnVariance[IndexOf(path, step)];

    /// <summary>
    /// Whether the variance of drawn path <paramref name="path"/> reached 0: some <c>v_n &lt;= 0</c>,
    /// <c>n &gt;= 1</c>. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="path"/> is outside <c>0..min(50, Ready)-1</c>.</exception>
    public bool ReachedZero(int path)
    {
        CheckDrawnPath(path);
        return _reachedZero[path];
    }

    /// <summary>
    /// The snapshot after <paramref name="progress"/> paths, in O(k + bins) below
    /// <see cref="Ready"/>: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab15PathsSnapshot Snapshot(int progress)
    {
        CheckProgress(progress);
        if (progress > _ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_ready}; fill the run first.");
        }

        return Assemble(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling: every
    /// value at <c>min(progress, Ready)</c>. Equals <see cref="Snapshot"/> when
    /// <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab15PathsSnapshot Provisional(int progress)
    {
        CheckProgress(progress);
        return Assemble(progress, Math.Min(progress, _ready));
    }

    /// <summary>
    /// The reference volatility of the histogram of <c>ln S_T</c> (Domain item 6): the at-the-money
    /// implied volatility at T, or <c>sqrt(v-bar)</c> when that is undefined.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="theory"/> is null.</exception>
    public static Estimate ReferenceVolatilityFor(Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(theory);
        return theory.AtmVolatility.IsDefined ? theory.AtmVolatility : Estimate.Of(Math.Sqrt(theory.AverageVariance));
    }

    /// <summary>
    /// The range of the histogram of <c>ln S_T</c> (Domain item 6), <c>m -/+ 4 sigma_ref sqrt(T)</c>
    /// with <c>m = ln S0 + (r - sigma_ref^2 / 2) T</c>; it moves with the model only, so the page
    /// builds its axis before any run.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> or <paramref name="theory"/> is null.</exception>
    public static (double Lower, double Upper) LogTerminalRangeFor(Lab15Parameters parameters, Lab15Theory theory)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var (mean, deviation) = LogTerminalNormal(parameters, ReferenceVolatilityFor(theory).Value);
        var half = 4 * deviation;
        return (mean - half, mean + half);
    }

    // The mean m and the standard deviation sigma_ref sqrt(T) of the reference normal of ln S_T.
    private static (double Mean, double Deviation) LogTerminalNormal(Lab15Parameters parameters, double volatility)
    {
        var maturity = parameters.Maturity;
        var mean = Math.Log(parameters.Spot) + (parameters.Rate - 0.5 * volatility * volatility) * maturity;
        return (mean, volatility * Math.Sqrt(maturity));
    }

    // The snapshot whose values are taken over k <= Ready paths, shown at progress (items 4, 6, 7).
    private Lab15PathsSnapshot Assemble(int progress, int k)
    {
        Fold fold;
        if (k == _ready)
        {
            fold = RunningFold();
        }
        else
        {
            fold = NewFold();
            FoldInto(fold, 0, k);
            PathsRefolded += k;
        }

        var theory = Theory();
        var checkPrice = theory.CheckPrice;
        var estimate = fold.Payoffs.Mean;
        Estimate standardError;
        Estimate error;
        Estimate errorInStandardErrors;
        if (k == 0)
        {
            standardError = NeedsTwo;
            error = NeedsOne;
            errorInStandardErrors = NeedsTwo;
        }
        else
        {
            var distance = Math.Abs(estimate.Value - checkPrice);
            error = Estimate.Of(distance);
            if (k == 1)
            {
                standardError = NeedsTwo;
                errorInStandardErrors = NeedsTwo;
            }
            else
            {
                var se = fold.Payoffs.StandardDeviation.Value / Math.Sqrt(k);
                standardError = Estimate.Of(se);
                errorInStandardErrors = se == 0 ? NoSpread : Estimate.Of(distance / se);
            }
        }

        var volatility = ReferenceVolatilityFor(theory);
        var (mean, deviation) = LogTerminalNormal(Parameters, volatility.Value);
        return new Lab15PathsSnapshot(
            progress,
            k,
            k == 0 ? NeedsOne : Estimate.Of((double)fold.ZeroCount / k),
            estimate,
            standardError,
            error,
            errorInStandardErrors,
            checkPrice,
            fold.LogTerminal.Copy(),
            (mean - 4 * deviation, mean + 4 * deviation),
            mean,
            deviation,
            volatility);
    }

    // The running fold over paths 0.._ready-1 at the current inputs: refolded first when stale,
    // and kept (items 4 and 5).
    private Fold RunningFold()
    {
        if (_fold is null || _foldStale)
        {
            _fold = NewFold();
            FoldInto(_fold, 0, _ready);
            PathsRefolded += _ready;
            _foldStale = false;
        }

        return _fold;
    }

    private Fold NewFold()
    {
        var (lower, upper) = LogTerminalRangeFor(Parameters, Theory());
        return new Fold(new ContinuousHistogram(lower, upper, Lab15.TerminalBinCount));
    }

    // Folds paths from..to-1 into fold, in path order: the discounted payoff at K*, ln S_T and the
    // zero flag (items 4, 6 and 7).
    private void FoldInto(Fold fold, int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            var x = _logSpot + _terminalDrift + _terminal[i];
            fold.Payoffs.Add(_discount * Math.Max(Math.Exp(x) - _strike, 0.0));
            fold.LogTerminal.Add(x);
            fold.ZeroCount += _reachedZero[i] ? 1 : 0;
        }
    }

    // Simulates path i over StepCount steps from its own stream (items 1-3), keeping Y_T and the
    // zero flag, and the full Y and v+ of a drawn path.
    private void Simulate(int i)
    {
        var p = Parameters;
        var dt = TimeStep;
        var kappa = p.MeanReversion;
        var theta = p.LongRunVariance;
        var xi = p.VolOfVol;
        var rho = p.Correlation;
        var complement = Math.Sqrt(1 - rho * rho);

        var drawn = i < Lab15.DrawnPathCount;
        var row = i * (StepCount + 1);
        if (drawn)
        {
            _drawnY[row] = 0;
            _drawnVariance[row] = p.InitialVariance;
        }

        var generator = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)i));
        var y = 0.0;
        var v = p.InitialVariance;
        var reached = false;
        for (var n = 1; n <= StepCount; n++)
        {
            var z1 = generator.NextNormal();
            var z2 = generator.NextNormal();
            var w = rho * z1 + complement * z2;
            var positive = Math.Max(v, 0);
            var root = Math.Sqrt(positive * dt);
            y = y + (-positive / 2) * dt + root * z1;
            v = v + kappa * (theta - positive) * dt + xi * root * w;
            reached |= v <= 0;
            if (drawn)
            {
                _drawnY[row + n] = y;
                _drawnVariance[row + n] = Math.Max(v, 0);
            }
        }

        _terminal[i] = y;
        _reachedZero[i] = reached;
    }

    private Lab15Theory Theory()
    {
        if (_theory is null)
        {
            _theory = Lab15Theory.Of(Parameters);
            TheoriesBuilt++;
        }

        return _theory;
    }

    // The inputs Y_T and the zero flags depend on besides the seed (item 5): v0, theta, kappa, xi,
    // rho, T and the steps per year.
    private static bool SameSimulation(Lab15Parameters current, Lab15Parameters next) =>
        current.InitialVariance.Equals(next.InitialVariance)
        && current.LongRunVariance.Equals(next.LongRunVariance)
        && current.MeanReversion.Equals(next.MeanReversion)
        && current.VolOfVol.Equals(next.VolOfVol)
        && current.Correlation.Equals(next.Correlation)
        && current.Maturity.Equals(next.Maturity)
        && current.StepsPerYear == next.StepsPerYear;

    // The inputs the fold adds on top of Y_T (item 5): s0, rate and K*/S0.
    private static bool SameTransform(Lab15Parameters current, Lab15Parameters next) =>
        current.Spot.Equals(next.Spot)
        && current.Rate.Equals(next.Rate)
        && current.CheckMoneyness.Equals(next.CheckMoneyness);

    // The index of a drawn path's step in the full-path buffers.
    private int IndexOf(int path, int step)
    {
        CheckDrawnPath(path);
        if (step < 0 || step > StepCount)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be 0..StepCount.");
        }

        return path * (StepCount + 1) + step;
    }

    private void CheckDrawnPath(int path)
    {
        if (path < 0 || path >= Math.Min(Lab15.DrawnPathCount, _ready))
        {
            throw new ArgumentOutOfRangeException(
                nameof(path), path, $"The path must be 0..min({Lab15.DrawnPathCount}, Ready)-1.");
        }
    }

    private void CheckProgress(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }
    }

    // Grows the per-path buffers to hold at least n paths by doubling, keeping the simulated
    // entries; up to the largest number of paths. The full-path buffers fit the current steps.
    private void EnsureCapacity(int n)
    {
        if (_terminal.Length < n)
        {
            var capacity = Math.Max(n, Math.Min(2 * _terminal.Length, MaxPaths));
            _terminal = Grow(_terminal, capacity, _simulated);
            _reachedZero = Grow(_reachedZero, capacity, _simulated);
        }

        var drawnLength = Lab15.DrawnPathCount * (StepCount + 1);
        if (_drawnY.Length < drawnLength)
        {
            // Only grown when the steps change, which re-simulates every path from 0.
            _drawnY = new double[drawnLength];
            _drawnVariance = new double[drawnLength];
        }
    }

    private static T[] Grow<T>(T[] buffer, int capacity, int valid)
    {
        var grown = new T[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    // A fold over a prefix of paths: the discounted payoffs at K*, ln S_T and the zero count.
    private sealed class Fold(ContinuousHistogram logTerminal)
    {
        public RunningStatistics Payoffs { get; } = new();

        public ContinuousHistogram LogTerminal { get; } = logTerminal;

        public int ZeroCount { get; set; }
    }
}
