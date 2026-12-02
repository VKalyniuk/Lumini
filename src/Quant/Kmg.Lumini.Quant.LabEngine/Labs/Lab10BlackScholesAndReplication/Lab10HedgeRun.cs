namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB10's tab C run: M price paths of geometric Brownian motion under P over <c>n</c> steps, each
/// hedged by a self-financing replicating portfolio at all four rebalancing frequencies at once,
/// and the hedge error of every path, frequency and step (engine v1 LAB10 tab C generation, spec
/// Q-034). Mutable with a single owner: it owns its buffers and reuses them across
/// <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Step <c>i</c> (1-based) of path <c>j</c> (0-based) uses the <c>i</c>-th normal of the
/// generator seeded from item <c>j</c> of the stream <c>("lab10", "hedge")</c>, kept per path and
/// advanced, so the draws are prefix-stable in the step count and in M and no model parameter
/// enters them (Domain item 1). <c>S_i = S_(i-1) exp((mu - sigma^2 / 2) dt + sigma sqrt(dt) Z_i)</c>
/// with <c>dt = T / n</c> (item 2).</para>
/// <para>The hedger values the option at sigma_h (DEC-287, item 3): it starts with
/// <c>V0</c>, holds <c>delta_0</c> and the cash <c>B_0 = V0 - delta_0 S0 - kappa |delta_0| S0</c>;
/// at each step the cash accrues at r, the price moves, and on a date (steps
/// <c>0, k_f, 2 k_f, ...</c> below n) the hedge is rebalanced to the delta at
/// <c>(S_i, tau_i, sigma_h)</c> with <c>tau_i = (n - i) T / n</c>, paying kappa on the shares
/// traded. The error is <c>e_i = Pi_i - C_i</c> with <c>Pi_i = delta S_i + B</c> and <c>C_i</c> the
/// model price, the payoff at <c>n</c>.</para>
/// <para>Per path the run keeps its normals, its errors for the four frequencies, its generator,
/// the normals drawn and the steps folded for the current inputs, and the fold state (S, and per
/// frequency delta and cash), so a fold resumes in any chunk; path 1 (code 0) also keeps its price,
/// model value and per frequency delta, cash and portfolio at every step (item 4).</para>
/// <para>The progress unit is the step across all paths (spec Q-034, *Progress contract*):
/// <see cref="Ready"/> is the largest step every current path is folded to for the current inputs,
/// and every step costs M items. After any sequence of updates the run gives the same values as a
/// new run with the final inputs.</para>
/// </remarks>
public sealed class Lab10HedgeRun
{
    // The largest M LAB10 allows, and the largest step count, HedgeSteps(3).
    private const int MaxPaths = 2_000;
    private const int MaxSteps = 756;

    private const int Frequencies = 4;

    // The error histogram's bins over the theory's range (item 5).
    private const int ErrorBinCount = 40;

    // Path 1's series hold steps 0..MaxSteps per frequency.
    private const int SeriesLength = MaxSteps + 1;

    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NoTimeOrVolatility = Estimate.Undefined(new NoTimeOrVolatility());

    // Per path j: its generator, advanced by ref, its normals (entry i - 1 is Z_i) and its errors,
    // frequency-major with the stride of its normals' capacity (entry f * capacity + i - 1 is e_i at
    // frequency f).
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxPaths];
    private readonly double[][] _normals = new double[MaxPaths][];
    private readonly double[][] _errors = new double[MaxPaths][];

    // Per path j: the normals drawn for the current seed, and the steps folded for the current
    // inputs. Both are kept for paths at or above M for a regrow.
    private readonly int[] _drawn = new int[MaxPaths];
    private readonly int[] _folded = new int[MaxPaths];

    // Per path j, the fold state after step _folded[j]: S, and per frequency (j * 4 + f) delta and cash.
    private readonly double[] _spot = new double[MaxPaths];
    private readonly double[] _delta = new double[MaxPaths * Frequencies];
    private readonly double[] _cash = new double[MaxPaths * Frequencies];

    // Path 1's series at step i (index i, or f * SeriesLength + i): S, C, and per frequency delta,
    // cash and portfolio; allocated on the first fill.
    private double[] _pathPrice = [];
    private double[] _pathModelValue = [];
    private double[] _pathDelta = [];
    private double[] _pathCash = [];
    private double[] _pathPortfolio = [];

    // The trading days between two rebalances, in enum order.
    private readonly int[] _between = new int[Frequencies];

    // Paths 0.._retained-1 hold a generator seeded for the current seed.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    // The current transform (item 2): (mu - sigma^2 / 2) dt, sigma sqrt(dt), e^(r dt).
    private double _driftStep;
    private double _diffusionStep;
    private double _accrual;

    // The start (item 3): V0, delta_0, B_0, Pi_0 and e_0.
    private double _startValue;
    private double _startDelta;
    private double _startCash;
    private double _startPortfolio;
    private double _startError;

    private Lab10HedgeTheory _theory = null!;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab10HedgeRun(Lab10Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab10HedgeRun()
    {
        for (var j = 0; j < MaxPaths; j++)
        {
            _normals[j] = [];
            _errors[j] = [];
        }

        for (var f = 0; f < Frequencies; f++)
        {
            _between[f] = Lab10.StepsBetween((Lab10Rebalancing)f);
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no normal is drawn and no path buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab10HedgeRun Unfilled(Lab10Parameters parameters, Seed seed)
    {
        var run = new Lab10HedgeRun();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab10Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of hedged paths, M.</summary>
    public int Paths { get; private set; }

    /// <summary>The current number of steps n, <see cref="Lab10HedgeTheory.Steps"/>; 0 when disabled.</summary>
    public int Steps { get; private set; }

    /// <summary>The largest progress, <see cref="Steps"/>.</summary>
    public int Max => Steps;

    /// <summary>The largest step every current path is folded to for the current inputs, at most n.</summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every step is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Steps;

    // The items computed so far, M per step; the items Fill's cap counts. A test reads it to see
    // what a change recomputes.
    internal long ItemsComputed { get; private set; }

    // The normals drawn so far over every path; a test reads it to see what a change draws.
    internal long NormalsDrawn { get; private set; }

    // The bytes of the buffers the run retains: the per-path normals and errors at their capacity,
    // the fold state and path 1's series. A test reads it against ENG-65.
    internal long BufferBytes
    {
        get
        {
            long doubles = _spot.Length + _delta.Length + _cash.Length + _pathPrice.Length + _pathModelValue.Length
                + _pathDelta.Length + _pathCash.Length + _pathPortfolio.Length;
            for (var j = 0; j < MaxPaths; j++)
            {
                doubles += _normals[j].Length + _errors[j].Length;
            }

            return sizeof(double) * doubles + sizeof(int) * (_drawn.Length + _folded.Length);
        }
    }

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
    /// any step (Domain item 7), and sets <see cref="Ready"/>. A model change (type, s0, strike,
    /// maturity, rate, sigma, mu, hvol, the hedge volatility, cost) keeps the normals and re-folds
    /// every path from step 1; the rebalancing, the tab, tab B's parameters and sigmah under
    /// <c>hvol = same</c> change nothing; a seed change drops the normals and the folds; an M change
    /// seeds the new paths and keeps the retained ones. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab10Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Lab10MonteCarloRun.Check(parameters);

        var reseeded = !_initialised || seed != Seed;
        if (reseeded)
        {
            _baseKey = StreamKey.Base(seed, Lab10.Id, Lab10.HedgeStreamName);
            _retained = 0;
        }

        if (reseeded || !SameModel(Parameters, parameters))
        {
            // Every retained path re-folds, at or above M too, so a regrow never serves stale folds.
            Array.Clear(_folded, 0, _retained);
            SetModel(parameters);
        }

        _theory = Lab10HedgeTheory.Of(parameters);

        // Growing M seeds generators for the new paths; a retained one keeps its normals.
        var m = parameters.HedgePaths;
        for (var j = _retained; j < m; j++)
        {
            _generators[j] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)j));
            _drawn[j] = 0;
            _folded[j] = 0;
        }

        _retained = Math.Max(_retained, m);

        Parameters = parameters;
        Seed = seed;
        Paths = m;
        Steps = _theory.Steps;
        _initialised = true;

        var ready = Steps;
        for (var j = 0; j < m; j++)
        {
            ready = Math.Min(ready, _folded[j]);
        }

        _ready = ready;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in step order. Every step costs M
    /// items, each path drawn, re-folded or already held; it stops after the last step whose cost
    /// fits within <paramref name="maxItems"/> and computes nothing for one that does not. Returns
    /// the new <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Steps);
        if (end <= _ready)
        {
            return _ready;
        }

        var stop = _ready + Math.Min(end - _ready, maxItems / Paths);
        if (stop == _ready)
        {
            return _ready;
        }

        if (_pathPrice.Length == 0)
        {
            _pathPrice = new double[SeriesLength];
            _pathModelValue = new double[SeriesLength];
            _pathDelta = new double[Frequencies * SeriesLength];
            _pathCash = new double[Frequencies * SeriesLength];
            _pathPortfolio = new double[Frequencies * SeriesLength];
        }

        // Each path resumes from its own folded count, which may already reach past stop.
        for (var j = 0; j < Paths; j++)
        {
            FoldPath(j, stop);
        }

        ItemsComputed += (long)(stop - _ready) * Paths;
        _ready = stop;
        return _ready;
    }

    /// <summary>The price <c>S_step</c> of path 1 (code 0); S0 at step 0. O(1), no allocation.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Price(int step)
    {
        CheckStep(step);
        return step == 0 ? Parameters.Spot : _pathPrice[step];
    }

    /// <summary>
    /// The model value <c>C_step</c> of path 1: the Black-Scholes price at <c>(S_step, tau_step,
    /// sigma_h)</c> below n, the payoff at n; V0 at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double ModelValue(int step)
    {
        CheckStep(step);
        return step == 0 ? _startValue : _pathModelValue[step];
    }

    /// <summary>
    /// The shares path 1's hedge holds after step <paramref name="step"/> at frequency
    /// <paramref name="rebalancing"/>; delta_0 at step 0, NaN when disabled. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value, or <paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Delta(Lab10Rebalancing rebalancing, int step)
    {
        var f = FrequencyOf(rebalancing);
        CheckStep(step);
        return step == 0 ? _startDelta : _pathDelta[f * SeriesLength + step];
    }

    /// <summary>
    /// The cash of path 1's hedge after step <paramref name="step"/> at frequency
    /// <paramref name="rebalancing"/>; <c>B_0</c> at step 0, NaN when disabled. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value, or <paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Cash(Lab10Rebalancing rebalancing, int step)
    {
        var f = FrequencyOf(rebalancing);
        CheckStep(step);
        return step == 0 ? _startCash : _pathCash[f * SeriesLength + step];
    }

    /// <summary>
    /// The value <c>Pi_step = delta S_step + B</c> of path 1's hedge at frequency
    /// <paramref name="rebalancing"/>; NaN at step 0 when disabled. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value, or <paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Portfolio(Lab10Rebalancing rebalancing, int step)
    {
        var f = FrequencyOf(rebalancing);
        CheckStep(step);
        return step == 0 ? _startPortfolio : _pathPortfolio[f * SeriesLength + step];
    }

    /// <summary>
    /// The hedge error <c>e_step = Pi_step - C_step</c> of path <paramref name="path"/> (0-based;
    /// doc 05's path <c>path + 1</c>) at frequency <paramref name="rebalancing"/>; exactly
    /// <c>-kappa |delta_0| S0</c> at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rebalancing"/> is not a defined value, <paramref name="path"/> is outside <c>0..Paths-1</c>, or <paramref name="step"/> outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Error(Lab10Rebalancing rebalancing, int path, int step)
    {
        var f = FrequencyOf(rebalancing);
        CheckPath(path);
        CheckStep(step);
        return ErrorOf(f, path, step);
    }

    // The normal Z_step (1-based) of path j, ready for the current inputs; a test reads it against
    // the stream (Domain item 1).
    internal double Normal(int path, int step)
    {
        CheckPath(path);
        CheckStep(step);
        ArgumentOutOfRangeException.ThrowIfZero(step);
        return _normals[path][step - 1];
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> steps (Domain item 5), computed in O(M + bins)
    /// from the stored errors: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab10HedgeSnapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Steps.");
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab10HedgeSnapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab10HedgeSnapshot.Prefix"/>
    /// <c>min(progress, Ready)</c>. Equals <see cref="Snapshot"/> when <paramref name="progress"/> is
    /// at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab10HedgeSnapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The snapshot whose values are taken at step k <= Ready, shown at progress (item 5).
    private Lab10HedgeSnapshot Assemble(int progress, int k)
    {
        var selected = (int)Parameters.Rebalancing;
        var (lower, upper) = _theory.ErrorRange;
        var errors = new ContinuousHistogram(lower, upper, ErrorBinCount);
        var deviations = new Estimate[Frequencies];
        var rebalances = new int[Frequencies];

        if (_theory.IsDisabled)
        {
            Array.Fill(deviations, NoTimeOrVolatility);
            return new Lab10HedgeSnapshot(
                progress, k, Paths, Parameters.Rebalancing, 0, 0, NoTimeOrVolatility, NoTimeOrVolatility,
                NoTimeOrVolatility, errors, Array.AsReadOnly(deviations), Array.AsReadOnly(rebalances), _theory);
        }

        var m = Paths;
        var selectedMean = 0.0;
        for (var f = 0; f < Frequencies; f++)
        {
            // Welford in path order, in RunningStatistics' update order (ENG-50).
            var mean = 0.0;
            var m2 = 0.0;
            for (var j = 0; j < m; j++)
            {
                var x = ErrorOf(f, j, k);
                var d = x - mean;
                mean += d / (j + 1);
                m2 += d * (x - mean);
                if (f == selected)
                {
                    errors.Add(x);
                }
            }

            deviations[f] = m == 1 ? NeedsTwo : Estimate.Of(Math.Sqrt(m2 / (m - 1)));
            rebalances[f] = Math.Min(k / _between[f] + 1, _theory.RebalancesOf((Lab10Rebalancing)f));
            if (f == selected)
            {
                selectedMean = mean;
            }
        }

        var deviation = deviations[selected];
        var standardError = deviation.IsDefined ? Estimate.Of(deviation.Value / Math.Sqrt(m)) : NeedsTwo;
        return new Lab10HedgeSnapshot(
            progress,
            k,
            m,
            Parameters.Rebalancing,
            k * Parameters.Maturity / Steps,
            rebalances[selected],
            Estimate.Of(selectedMean),
            deviation,
            standardError,
            errors,
            Array.AsReadOnly(deviations),
            Array.AsReadOnly(rebalances),
            _theory);
    }

    // Sets the transform and the start for the model of valid parameters (items 2 and 3).
    private void SetModel(Lab10Parameters parameters)
    {
        var theory = Lab10HedgeTheory.Of(parameters);
        var spot = parameters.Spot;
        var cost = parameters.Cost;
        _startValue = theory.InitialValue;
        _startDelta = theory.InitialDelta;
        _startCash = _startValue - _startDelta * spot - cost * Math.Abs(_startDelta) * spot;
        _startPortfolio = _startDelta * spot + _startCash;
        _startError = -cost * Math.Abs(_startDelta) * spot;

        if (theory.IsDisabled)
        {
            _driftStep = 0;
            _diffusionStep = 0;
            _accrual = 1;
            return;
        }

        var dt = theory.TimeStep;
        var volatility = parameters.Volatility;
        _driftStep = (parameters.Drift - 0.5 * volatility * volatility) * dt;
        _diffusionStep = volatility * Math.Sqrt(dt);
        _accrual = Math.Exp(parameters.Rate * dt);
    }

    // Folds path j from its folded count up to stop (items 1 to 4), drawing the normals it lacks.
    private void FoldPath(int j, int stop)
    {
        var from = _folded[j];
        if (from >= stop)
        {
            return;
        }

        EnsureCapacity(j, stop);
        var normals = _normals[j];
        var errors = _errors[j];
        var capacity = normals.Length;

        ref var generator = ref _generators[j];
        for (var i = _drawn[j]; i < stop; i++)
        {
            normals[i] = generator.NextNormal();
            NormalsDrawn += 1;
        }

        _drawn[j] = Math.Max(_drawn[j], stop);

        var state = j * Frequencies;
        double s;
        if (from == 0)
        {
            s = Parameters.Spot;
            for (var f = 0; f < Frequencies; f++)
            {
                _delta[state + f] = _startDelta;
                _cash[state + f] = _startCash;
            }
        }
        else
        {
            s = _spot[j];
        }

        var type = Parameters.Type;
        var strike = Parameters.Strike;
        var maturity = Parameters.Maturity;
        var rate = Parameters.Rate;
        var hedgeVolatility = Parameters.HedgeVolatility;
        var cost = Parameters.Cost;
        var n = Steps;
        var series = j == 0;

        for (var i = from + 1; i <= stop; i++)
        {
            s *= Math.Exp(_driftStep + _diffusionStep * normals[i - 1]);

            // C_i and the delta at (S_i, tau_i, sigma_h) from one d1; the payoff at n.
            double model;
            var target = 0.0;
            if (i < n)
            {
                var remaining = (n - i) * maturity / n;
                model = BlackScholes.PriceAndDelta(type, s, strike, remaining, rate, hedgeVolatility, out target);
            }
            else
            {
                model = type == OptionType.Call ? Math.Max(s - strike, 0.0) : Math.Max(strike - s, 0.0);
            }

            for (var f = 0; f < Frequencies; f++)
            {
                var delta = _delta[state + f];
                var cash = _cash[state + f] * _accrual;
                if (i < n && i % _between[f] == 0)
                {
                    // Self-financing (LAB10-5): the shares bought are paid from the cash, with the cost.
                    var traded = target - delta;
                    cash = cash - traded * s - cost * Math.Abs(traded) * s;
                    delta = target;
                }

                var portfolio = delta * s + cash;
                _delta[state + f] = delta;
                _cash[state + f] = cash;
                errors[f * capacity + i - 1] = portfolio - model;

                if (series)
                {
                    _pathDelta[f * SeriesLength + i] = delta;
                    _pathCash[f * SeriesLength + i] = cash;
                    _pathPortfolio[f * SeriesLength + i] = portfolio;
                }
            }

            if (series)
            {
                _pathPrice[i] = s;
                _pathModelValue[i] = model;
            }
        }

        _spot[j] = s;
        _folded[j] = stop;
    }

    // Grows path j's normals and errors to hold at least n steps, by doubling up to MaxSteps, keeping
    // the drawn normals and the folded errors of each frequency.
    private void EnsureCapacity(int j, int n)
    {
        var old = _normals[j].Length;
        if (old >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * old, MaxSteps));
        var normals = new double[capacity];
        Array.Copy(_normals[j], normals, Math.Min(_drawn[j], old));

        var errors = new double[Frequencies * capacity];
        var folded = Math.Min(_folded[j], old);
        for (var f = 0; f < Frequencies; f++)
        {
            Array.Copy(_errors[j], f * old, errors, f * capacity, folded);
        }

        _normals[j] = normals;
        _errors[j] = errors;
    }

    // e at frequency f, path j, step k <= Ready; e_0 assigned exactly (item 5).
    private double ErrorOf(int f, int j, int k) => k == 0 ? _startError : _errors[j][f * _normals[j].Length + k - 1];

    // The inputs the folds depend on (Domain item 7): not the rebalancing, the tab or tab B's.
    private static bool SameModel(Lab10Parameters current, Lab10Parameters next) =>
        current.Type == next.Type
        && current.Spot.Equals(next.Spot)
        && current.Strike.Equals(next.Strike)
        && current.Maturity.Equals(next.Maturity)
        && current.Rate.Equals(next.Rate)
        && current.Volatility.Equals(next.Volatility)
        && current.Drift.Equals(next.Drift)
        && current.OwnHedgeVolatility == next.OwnHedgeVolatility
        && current.HedgeVolatility.Equals(next.HedgeVolatility)
        && current.Cost.Equals(next.Cost);

    private static int FrequencyOf(Lab10Rebalancing rebalancing)
    {
        if (rebalancing is < Lab10Rebalancing.Daily or > Lab10Rebalancing.Quarterly)
        {
            throw new ArgumentOutOfRangeException(nameof(rebalancing), rebalancing, "Not a rebalancing frequency.");
        }

        return (int)rebalancing;
    }

    private void CheckPath(int path)
    {
        if (path < 0 || path >= Paths)
        {
            throw new ArgumentOutOfRangeException(nameof(path), path, "The path must be 0..Paths-1.");
        }
    }

    private void CheckStep(int step)
    {
        if (step < 0 || step > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be 0..Steps.");
        }

        if (step > _ready)
        {
            throw new InvalidOperationException(
                $"The step {step} is above the ready prefix {_ready}; fill the run first.");
        }
    }
}
