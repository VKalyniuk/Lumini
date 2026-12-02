namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's tab B run: N terminal prices of geometric Brownian motion for one set of parameters
/// and one seed, the Monte Carlo estimate of the discounted payoff after any prefix of paths and
/// the terminal price histogram (engine v1 LAB10 tab B generation, spec Q-033). Mutable with a
/// single owner: it owns its buffers and reuses them across <see cref="Retarget"/>,
/// <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Path <c>i</c> (0-based) uses the first normal <c>Z_i</c> of the generator seeded from
/// item <c>i</c> of the stream <c>("lab10", "mc")</c>, so N is prefix-stable and no model
/// parameter enters the draw (Domain item 1). <c>S_T = S0 exp((b - sigma^2 / 2) T + sigma sqrt(T) Z)</c>
/// with <c>b = r</c> under Q and <c>b = mu</c> under P, and the discounted payoff
/// <c>D = e^(-rT) payoff</c> (item 2).</para>
/// <para>The run keeps every drawn normal, so a model change re-folds the same draws, and per
/// folded path its terminal price and the Welford mean and <c>m2</c> of <c>D</c> over the prefix,
/// so the running estimate and standard error are O(1) at any prefix. The histogram and the
/// in-the-money count are checkpointed every 1 000 paths; a snapshot copies the checkpoint below
/// its prefix and folds at most 999 stored terminal prices.</para>
/// <para>The progress unit is the path (spec Q-033, *Progress contract*): <see cref="Ready"/> is
/// the number of leading paths folded for the current inputs. After any sequence of updates the
/// run gives the same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab10MonteCarloRun
{
    // The largest N LAB10 allows; the buffers never grow beyond it.
    private const int MaxPaths = 200_000;

    // The histogram and the in-the-money count are checkpointed every this many paths (Domain
    // item 2; not normative, it changes no value).
    private const int CheckpointInterval = 1_000;

    private const int CheckpointSlots = MaxPaths / CheckpointInterval + 1;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    // Checkpoint j holds the histogram and the in-the-money count after j * CheckpointInterval
    // paths; valid while j * CheckpointInterval <= _folded.
    private readonly ContinuousHistogram?[] _binCheckpoints = new ContinuousHistogram?[CheckpointSlots];
    private readonly int[] _inTheMoneyCheckpoints = new int[CheckpointSlots];

    // Z_i for i in 0.._drawn-1, valid for the current seed; kept beyond N for a regrow.
    private double[] _normals = [];

    // S_T of paths 0.._folded-1, and the Welford mean and m2 of D over paths 0..k-1 at index k,
    // for k in 0.._folded; valid for the current seed and model.
    private double[] _terminal = [];
    private double[] _mean = [];
    private double[] _m2 = [];

    private int _drawn;
    private int _folded;

    // The histogram and the in-the-money count over paths 0.._folded-1.
    private ContinuousHistogram _bins = null!;
    private int _inTheMoney;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    // The current transform (item 2): (b - sigma^2 / 2) T, sigma sqrt(T) and e^(-rT).
    private double _driftTerm;
    private double _diffusion;
    private double _discount;

    private Lab10MonteCarloTheory _theory = null!;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab10MonteCarloRun(Lab10Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab10MonteCarloRun()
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
    public static Lab10MonteCarloRun Unfilled(Lab10Parameters parameters, Seed seed)
    {
        var run = new Lab10MonteCarloRun();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab10Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of paths, N.</summary>
    public int Paths { get; private set; }

    /// <summary>The largest progress, <see cref="Paths"/>.</summary>
    public int Max => Paths;

    /// <summary>The number of leading paths folded for the current inputs, at most N.</summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every path is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Paths;

    // The items computed so far, one per path folded; the items Fill's cap counts. A test reads it
    // to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    // The bytes of the four path buffers at their capacity; a test reads it against ENG-65.
    internal long BufferBytes =>
        sizeof(double) * ((long)_normals.Length + _terminal.Length + _mean.Length + _m2.Length);

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab10Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without folding
    /// any path (Domain item 6), and sets <see cref="Ready"/>. A model change (type, s0, strike,
    /// maturity, rate, sigma, measure, and mu under P) keeps the normals and re-folds from path 0;
    /// mu under Q, a tab C parameter or the tab change nothing; a seed change drops the normals and
    /// the folds; an N change keeps both. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab10Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Check(parameters);

        var reseeded = !_initialised || seed != Seed;
        if (reseeded)
        {
            _baseKey = StreamKey.Base(seed, Lab10.Id, Lab10.MonteCarloStreamName);
            _drawn = 0;
        }

        if (reseeded || !SameModel(Parameters, parameters))
        {
            _theory = Lab10MonteCarloTheory.Of(parameters);
            var maturity = parameters.Maturity;
            var volatility = parameters.Volatility;
            _driftTerm = (_theory.Drift - 0.5 * volatility * volatility) * maturity;
            _diffusion = volatility * Math.Sqrt(maturity);
            _discount = Math.Exp(-parameters.Rate * maturity);

            // The range moves with the model only, so the histogram restarts with the folds.
            var (lower, upper) = _theory.TerminalRange;
            _bins = new ContinuousHistogram(lower, upper, Lab10.TerminalBinCount);
            _inTheMoney = 0;
            _folded = 0;
            _binCheckpoints[0] = _bins.Copy();
            _inTheMoneyCheckpoints[0] = 0;
        }

        Parameters = parameters;
        Seed = seed;
        Paths = parameters.Paths;
        _initialised = true;
        _ready = Math.Min(Paths, _folded);
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in path order, one item per path
    /// (drawn when new, then folded), at most <paramref name="maxItems"/> paths. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Paths);
        if (end <= _ready)
        {
            return _ready;
        }

        // Below N the ready prefix is the folded one: a fold past N makes Ready N.
        var stop = _ready + Math.Min(end - _ready, maxItems);
        if (stop == _ready)
        {
            return _ready;
        }

        EnsureCapacity(stop);
        for (var i = _drawn; i < stop; i++)
        {
            _normals[i] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)i)).NextNormal();
        }

        _drawn = Math.Max(_drawn, stop);

        var spot = Parameters.Spot;
        var mean = _mean[_folded];
        var m2 = _m2[_folded];
        for (var i = _folded; i < stop; i++)
        {
            var s = spot * Math.Exp(_driftTerm + _diffusion * _normals[i]);
            _terminal[i] = s;

            // Welford in RunningStatistics' update order (ENG-50).
            var x = _discount * Payoff(s);
            var d = x - mean;
            mean += d / (i + 1);
            m2 += d * (x - mean);
            _mean[i + 1] = mean;
            _m2[i + 1] = m2;

            _bins.Add(s);
            _inTheMoney += InTheMoney(s) ? 1 : 0;
            if ((i + 1) % CheckpointInterval == 0)
            {
                var j = (i + 1) / CheckpointInterval;
                _binCheckpoints[j] = _bins.Copy();
                _inTheMoneyCheckpoints[j] = _inTheMoney;
            }
        }

        ItemsComputed += stop - _folded;
        _folded = stop;
        _ready = stop;
        return _ready;
    }

    /// <summary>The normal <c>Z_i</c> of path <paramref name="i"/>. O(1), no allocation.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="i"/> is outside <c>0..Paths-1</c>.</exception>
    /// <exception cref="InvalidOperationException">Path <paramref name="i"/> is not ready.</exception>
    public double Normal(int i)
    {
        CheckPath(i);
        return _normals[i];
    }

    /// <summary>The terminal price <c>S_T</c> of path <paramref name="i"/>. O(1), no allocation.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="i"/> is outside <c>0..Paths-1</c>.</exception>
    /// <exception cref="InvalidOperationException">Path <paramref name="i"/> is not ready.</exception>
    public double TerminalPrice(int i)
    {
        CheckPath(i);
        return _terminal[i];
    }

    /// <summary>
    /// The mean discounted payoff over paths <c>0..k-1</c>, the Welford mean in path order;
    /// undefined, needing 1 path, at <c>k = 0</c>. O(1).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Paths</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public Estimate RunningEstimateAt(int k)
    {
        CheckCount(k);
        return EstimateAt(k);
    }

    /// <summary>
    /// The standard error over paths <c>0..k-1</c>, <c>sqrt(m2_k / (k - 1)) / sqrt(k)</c>; undefined,
    /// needing 2 paths, at <c>k &lt;= 1</c>. O(1).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>0..Paths</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public Estimate RunningStandardErrorAt(int k)
    {
        CheckCount(k);
        return k <= 1 ? NeedsTwo : Estimate.Of(StandardErrorOf(k));
    }

    /// <summary>
    /// The snapshot after <paramref name="progress"/> paths, in O(1 000 + bins): fresh objects
    /// the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Paths</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab10MonteCarloSnapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Paths)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Paths.");
        }

        if (progress > _ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_ready}; fill the run first.");
        }

        return Assemble(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling: every
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab10MonteCarloSnapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab10MonteCarloSnapshot.Prefix"/>
    /// <c>min(progress, Ready)</c>. Equals <see cref="Snapshot"/> when <paramref name="progress"/> is
    /// at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab10MonteCarloSnapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // Throws as Retarget does for null or invalid parameters.
    internal static void Check(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab10.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB10 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }
    }

    // The snapshot whose values are taken over k <= Ready paths, shown at progress (item 2).
    private Lab10MonteCarloSnapshot Assemble(int progress, int k)
    {
        var j = k / CheckpointInterval;
        var terminal = _binCheckpoints[j]!.Copy();
        var inTheMoney = _inTheMoneyCheckpoints[j];
        for (var i = j * CheckpointInterval; i < k; i++)
        {
            var s = _terminal[i];
            terminal.Add(s);
            inTheMoney += InTheMoney(s) ? 1 : 0;
        }

        var estimate = EstimateAt(k);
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
            var distance = Math.Abs(_mean[k] - _theory.Expected);
            error = Estimate.Of(distance);
            if (k == 1)
            {
                standardError = NeedsTwo;
                errorInStandardErrors = NeedsTwo;
            }
            else
            {
                var se = StandardErrorOf(k);
                standardError = Estimate.Of(se);
                errorInStandardErrors = se == 0 ? NoSpread : Estimate.Of(distance / se);
            }
        }

        return new Lab10MonteCarloSnapshot(
            progress, k, estimate, standardError, error, errorInStandardErrors, terminal, inTheMoney, _theory);
    }

    private Estimate EstimateAt(int k) => k == 0 ? NeedsOne : Estimate.Of(_mean[k]);

    // sqrt(m2_k / (k - 1)) / sqrt(k), for k >= 2.
    private double StandardErrorOf(int k) => Math.Sqrt(_m2[k] / (k - 1)) / Math.Sqrt(k);

    private double Payoff(double s) =>
        Parameters.Type == OptionType.Call ? Math.Max(s - Parameters.Strike, 0.0) : Math.Max(Parameters.Strike - s, 0.0);

    // The payoff is above 0: S_T > K for a call, S_T < K for a put.
    private bool InTheMoney(double s) =>
        Parameters.Type == OptionType.Call ? s > Parameters.Strike : s < Parameters.Strike;

    // The inputs the folds depend on (Domain item 6): mu only under P; the tab, N and tab C never.
    private static bool SameModel(Lab10Parameters current, Lab10Parameters next) =>
        current.Type == next.Type
        && current.Spot.Equals(next.Spot)
        && current.Strike.Equals(next.Strike)
        && current.Maturity.Equals(next.Maturity)
        && current.Rate.Equals(next.Rate)
        && current.Volatility.Equals(next.Volatility)
        && current.Measure == next.Measure
        && (next.Measure == Lab10Measure.Q || current.Drift.Equals(next.Drift));

    private void CheckPath(int i)
    {
        if (i < 0 || i >= Paths)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, "The path must be 0..Paths-1.");
        }

        if (i >= _ready)
        {
            throw new InvalidOperationException(
                $"The path {i} is not within the ready prefix {_ready}; fill the run first.");
        }
    }

    private void CheckCount(int k)
    {
        if (k < 0 || k > Paths)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, "The count must be 0..Paths.");
        }

        if (k > _ready)
        {
            throw new InvalidOperationException(
                $"The count {k} is above the ready prefix {_ready}; fill the run first.");
        }
    }

    // Grows the buffers to hold at least n paths, keeping the valid entries; up to N_max.
    private void EnsureCapacity(int n)
    {
        if (_normals.Length < n)
        {
            var capacity = Math.Max(n, Math.Min(2 * _normals.Length, MaxPaths));
            _normals = Grow(_normals, capacity, _drawn);
        }

        if (_terminal.Length < n)
        {
            var capacity = Math.Max(n, Math.Min(2 * _terminal.Length, MaxPaths));
            _terminal = Grow(_terminal, capacity, _folded);
            _mean = Grow(_mean, capacity + 1, _folded + 1);
            _m2 = Grow(_m2, capacity + 1, _folded + 1);
        }
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
