namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB08 run: M Brownian paths of K steps for one set of parameters and one seed, every path's
/// Brownian sums and increment bin codes, and the per-step aggregates over all paths (engine v1
/// LAB08 generation, spec Q-028). Mutable with a single owner: it owns its buffers and reuses them
/// across <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Step <c>i</c> (1-based) of path <c>j</c> (0-based) uses the <c>i</c>-th normal of the
/// generator seeded from item <c>j</c> of the stream <c>("lab08", "z")</c> (ENG-10, ENG-31):
/// <c>B_i = B_(i-1) + Z_i</c> from <c>B_0 = 0</c>, in <c>double</c>. No model parameter and not K
/// enter the draws; <c>W = sqrt(T / K) B_k</c> and <c>S = S0 + nu t_k + sigma_abs W</c> are
/// computed when read, so a model change computes nothing and a K change re-transforms the same
/// sums (ENG-15).</para>
/// <para>Per path the run holds the sums <c>B_i</c> (<c>double</c>) and the bin codes of
/// <c>Z_i</c> (<c>byte</c>: 0 below -4, 1..40 a bin, 41 above 4), no Z, W or S buffer. Per step
/// it holds the Welford mean and <c>m2</c> of <c>B_i</c> over the current paths, in path order,
/// and the increment counts cumulative over steps <c>1..i</c>; an M change re-folds them.</para>
/// <para>The progress unit is the step across all paths (spec Q-028, *Progress contract*):
/// <see cref="Ready"/> is the length of the prefix every current path holds and the aggregates
/// cover. After any sequence of updates the run gives the same values as a new run with the final
/// inputs.</para>
/// </remarks>
public sealed class Lab08Run
{
    // The largest M and K LAB08 allows; the per-path and per-step arrays are sized for them.
    private const int MaxPaths = 5_000;
    private const int MaxSteps = 1_000;

    // An increment's code: 0 below the range, 1..40 a bin, 41 above.
    private const int IncrementCodes = Lab08.IncrementBinCount + 2;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));

    // The fixed increment bins on [-4, 4] (DEC-210); only IndexOf is called, which counts nothing.
    private static readonly ContinuousHistogram IncrementBins =
        new(-Lab08.IncrementRange, Lab08.IncrementRange, Lab08.IncrementBinCount);

    // Per path j: its generator, advanced by ref, its sums (entry i - 1 is B_i) and the bin codes
    // of its increments (entry i - 1 is Z_i's code).
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxPaths];
    private readonly double[][] _brownian = new double[MaxPaths][];
    private readonly byte[][] _increments = new byte[MaxPaths][];

    // Per path j: the leading steps valid for the current seed, equal to the normals its generator
    // has produced. A K change never lowers it; it may exceed K after a shrink.
    private readonly int[] _valid = new int[MaxPaths];

    // Per step i in 1..1 000, over paths 0..M-1 in path order: the Welford mean and m2 of B_i, and
    // row i of the increment counts cumulative over steps 1..i (row 0 is all 0).
    private readonly double[] _meanB = new double[MaxSteps + 1];
    private readonly double[] _m2B = new double[MaxSteps + 1];
    private readonly long[] _incrementCounts = new long[(MaxSteps + 1) * IncrementCodes];

    // The steps 1.._aggregated folded over the current paths; a seed or M change resets it.
    private int _aggregated;

    // Paths 0.._retained-1 hold a generator seeded for the current seed; those at or above M are
    // kept for a regrow of M.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    // The current transform: sqrt(T / K), and the GBM overlay's sigma_g, sigma_g^2 and mu when it
    // is defined (item 3).
    private double _scale;
    private bool _gbmDefined;
    private double _gbmVolatility;
    private double _gbmVariance;
    private double _gbmDrift;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab08Run(Lab08Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab08Run()
    {
        for (var j = 0; j < MaxPaths; j++)
        {
            _brownian[j] = [];
            _increments[j] = [];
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
    public static Lab08Run Unfilled(Lab08Parameters parameters, Seed seed)
    {
        var run = new Lab08Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab08Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of steps per path, K.</summary>
    public int Steps { get; private set; }

    /// <summary>The current number of paths, M.</summary>
    public int Paths { get; private set; }

    /// <summary>The largest progress, <see cref="Steps"/>.</summary>
    public int Max => Steps;

    /// <summary>
    /// The number of leading steps every path holds and the aggregates cover for the current
    /// inputs: <c>min(K, min over j &lt; M of the valid count of j, the folded steps)</c>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every step is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Steps;

    // The items computed so far, M per step drawn or re-folded; the items Fill's cap counts. A test
    // reads it to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab08Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any step (engine v1 LAB08 item 8), and sets <see cref="Ready"/>. A model or view
    /// change does nothing; a seed change reseeds every path and drops the aggregates; a K change
    /// keeps every computed step and aggregate; an M change seeds the new paths, keeps the
    /// retained ones and drops the aggregates. O(M); nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab08Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab08.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB08 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        var k = parameters.Steps;
        var m = parameters.Paths;

        if (!_initialised || seed != Seed)
        {
            _baseKey = StreamKey.Base(seed, Lab08.Id, Lab08.StreamName);
            _retained = 0;
            _aggregated = 0;
        }
        else if (m != Paths)
        {
            // The aggregates fold over exactly the current paths: another set re-folds them.
            _aggregated = 0;
        }

        // Growing M seeds generators for the new paths; a retained one keeps its steps.
        for (var j = _retained; j < m; j++)
        {
            _generators[j] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)j));
            _valid[j] = 0;
        }

        _retained = Math.Max(_retained, m);

        var theory = Lab08Theory.Of(parameters);
        _scale = Math.Sqrt(parameters.Horizon / k);
        _gbmDefined = theory.GbmVolatility.IsDefined;
        _gbmVolatility = _gbmDefined ? theory.GbmVolatility.Value : 0;
        _gbmVariance = _gbmVolatility * _gbmVolatility;
        _gbmDrift = _gbmDefined ? theory.GbmDrift.Value : 0;

        Parameters = parameters;
        Seed = seed;
        Steps = k;
        Paths = m;
        _initialised = true;

        var ready = Math.Min(k, _aggregated);
        for (var j = 0; j < m; j++)
        {
            ready = Math.Min(ready, _valid[j]);
        }

        _ready = ready;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in step order. Every step costs M
    /// items, each path drawn or re-folded; it stops after the last step whose cost fits within
    /// <paramref name="maxItems"/> and computes nothing for one that does not. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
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

        // Each path resumes from its own valid count, which may already reach past stop. The
        // buffers grow here, not in Retarget, so a run that has computed nothing holds no path
        // storage.
        for (var j = 0; j < Paths; j++)
        {
            FillPath(j, stop);
        }

        // The folded steps never exceed a current path's valid count, so below K the ready prefix
        // is the folded one: the steps above it are folded now, in step order, once every current
        // path holds them.
        for (var i = _ready + 1; i <= stop; i++)
        {
            Fold(i);
        }

        ItemsComputed += (long)(stop - _ready) * Paths;
        _aggregated = stop;
        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// The Brownian value <c>W = sqrt(T / K) B_step</c> of path <paramref name="path"/> (0-based;
    /// doc 05's path <c>path + 1</c>); 0 at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="path"/> is outside <c>0..Paths-1</c>, or <paramref name="step"/> outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Brownian(int path, int step)
    {
        CheckPath(path);
        CheckStep(step);
        return _scale * Sum(path, step);
    }

    /// <summary>
    /// The Bachelier price <c>S = S0 + nu t + sigma_abs W</c> of path <paramref name="path"/> at
    /// <paramref name="step"/>, never clipped (LAB08-1); S0 at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="path"/> is outside <c>0..Paths-1</c>, or <paramref name="step"/> outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public double Price(int path, int step)
    {
        CheckPath(path);
        CheckStep(step);
        return PriceOf(TimeOf(step), _scale * Sum(path, step));
    }

    /// <summary>
    /// The GBM overlay's price <c>S0 exp((mu - sigma_g^2 / 2) t + sigma_g W)</c> of path
    /// <paramref name="path"/> at <paramref name="step"/>, on the same <c>W</c> (DEC-208); S0
    /// exactly at step 0. <c>false</c>, with <paramref name="price"/> 0, when the overlay is
    /// undefined (<see cref="Lab08Theory.GbmVolatility"/>) or the point is not finite. O(1), no
    /// allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="path"/> is outside <c>0..Paths-1</c>, or <paramref name="step"/> outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public bool TryGbmPrice(int path, int step, out double price)
    {
        CheckPath(path);
        CheckStep(step);

        if (!_gbmDefined)
        {
            price = 0;
            return false;
        }

        if (step == 0)
        {
            price = Parameters.InitialPrice;
            return true;
        }

        var w = _scale * Sum(path, step);
        var point = Parameters.InitialPrice
            * Math.Exp((_gbmDrift - 0.5 * _gbmVariance) * TimeOf(step) + _gbmVolatility * w);
        if (!double.IsFinite(point))
        {
            price = 0;
            return false;
        }

        price = point;
        return true;
    }

    /// <summary>
    /// The mean of <c>W_step</c> over all paths, <c>sqrt(T / K)</c> times the Welford mean of
    /// <c>B_step</c>; undefined, needing 1 step, at step 0. O(1).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public Estimate BrownianMeanAt(int step)
    {
        CheckStep(step);
        return step == 0 ? NeedsOne : Estimate.Of(_scale * _meanB[step]);
    }

    /// <summary>
    /// The sample variance of <c>W_step</c> over all paths (divisor <c>M - 1</c>),
    /// <c>T / K</c> times the Welford variance of <c>B_step</c>; undefined, needing 1 step, at step 0
    /// and needing 2 (paths) when <c>M = 1</c>. O(1).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public Estimate BrownianVarianceAt(int step)
    {
        CheckStep(step);
        return step == 0 ? NeedsOne : Paths == 1 ? NeedsTwo : Estimate.Of(BrownianVarianceOf(step));
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB08 item 6), computed in
    /// O(M + bins) from the stored sums and aggregates: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab08Snapshot Snapshot(int progress)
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab08Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab08Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab08Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress (item 6).
    private Lab08Snapshot Assemble(int progress, int k)
    {
        var m = Paths;
        var theory = Lab08Theory.Of(Parameters);
        var (lower, upper) = theory.PriceRange;
        var prices = new ContinuousHistogram(lower, upper, Lab08.PriceBinCount);

        // Row k of the cumulative increment counts: code 0 below, 1..40 the bins, 41 above.
        var row = k * IncrementCodes;
        var incrementCounts = new long[Lab08.IncrementBinCount];
        Array.Copy(_incrementCounts, row + 1, incrementCounts, 0, Lab08.IncrementBinCount);
        var below = _incrementCounts[row];
        var above = _incrementCounts[row + IncrementCodes - 1];

        if (k == 0)
        {
            // Every path is at S_0 = S0; no increment is drawn yet (DEC-207).
            for (var j = 0; j < m; j++)
            {
                prices.Add(Parameters.InitialPrice);
            }

            return new Lab08Snapshot(
                progress, k, m, 0, NeedsOne, NeedsOne, NeedsOne, NeedsOne, 0, NeedsOne, prices,
                Array.AsReadOnly(incrementCounts), below, above, theory);
        }

        var t = TimeOf(k);
        var negative = 0;
        for (var j = 0; j < m; j++)
        {
            var s = PriceOf(t, _scale * _brownian[j][k - 1]);
            if (s < 0)
            {
                negative += 1;
            }

            prices.Add(s);
        }

        var brownianMean = _scale * _meanB[k];
        var priceMean = Estimate.Of(PriceOf(t, brownianMean));
        Estimate brownianVariance;
        Estimate priceVariance;
        if (m == 1)
        {
            brownianVariance = NeedsTwo;
            priceVariance = NeedsTwo;
        }
        else
        {
            var variance = BrownianVarianceOf(k);
            var volatility = Parameters.Volatility;
            brownianVariance = Estimate.Of(variance);
            priceVariance = Estimate.Of(volatility * volatility * variance);
        }

        return new Lab08Snapshot(
            progress,
            k,
            m,
            t,
            Estimate.Of(brownianMean),
            brownianVariance,
            priceMean,
            priceVariance,
            negative,
            Estimate.Of((double)negative / m),
            prices,
            Array.AsReadOnly(incrementCounts),
            below,
            above,
            theory);
    }

    // Draws path j's steps from its valid count up to stop (items 1, 2 and 4), growing its buffers
    // to exactly K when they are shorter.
    private void FillPath(int j, int stop)
    {
        var from = _valid[j];
        if (from >= stop)
        {
            return;
        }

        if (_brownian[j].Length < Steps)
        {
            _brownian[j] = Grow(_brownian[j], Steps, from);
            _increments[j] = Grow(_increments[j], Steps, from);
        }

        var brownian = _brownian[j];
        var increments = _increments[j];
        var b = from == 0 ? 0 : brownian[from - 1];
        ref var generator = ref _generators[j];
        for (var i = from; i < stop; i++)
        {
            var z = generator.NextNormal();
            b += z;
            brownian[i] = b;
            increments[i] = (byte)(IncrementBins.IndexOf(z) + 1);
        }

        _valid[j] = stop;
    }

    // Folds step i over paths 0..M-1 in path order: the Welford mean and m2 of B_i in
    // RunningStatistics' update order (ENG-50), and row i of the increment counts as row i - 1
    // plus step i's codes.
    private void Fold(int i)
    {
        var mean = 0.0;
        var m2 = 0.0;
        var row = i * IncrementCodes;
        Array.Copy(_incrementCounts, row - IncrementCodes, _incrementCounts, row, IncrementCodes);
        for (var j = 0; j < Paths; j++)
        {
            var x = _brownian[j][i - 1];
            var d = x - mean;
            mean += d / (j + 1);
            m2 += d * (x - mean);
            _incrementCounts[row + _increments[j][i - 1]] += 1;
        }

        _meanB[i] = mean;
        _m2B[i] = m2;
    }

    // T / K times the Welford sample variance of B_k, for k >= 1 and M >= 2.
    private double BrownianVarianceOf(int k) => _scale * _scale * (_m2B[k] / (Paths - 1));

    // t_k = k T / K, left to right (item 2).
    private double TimeOf(int k) => k * Parameters.Horizon / Steps;

    // S = S0 + nu t + sigma_abs W (item 2); never clipped.
    private double PriceOf(double t, double w) =>
        Parameters.InitialPrice + Parameters.Drift * t + Parameters.Volatility * w;

    private double Sum(int path, int step) => step == 0 ? 0 : _brownian[path][step - 1];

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

    private static T[] Grow<T>(T[] buffer, int capacity, int valid)
    {
        var grown = new T[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
