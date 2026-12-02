namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB06 run: M random walks of K steps for one set of parameters and one seed, every path's
/// positions and its count of steps ending above zero (engine v1 LAB06 generation, spec Q-021).
/// Mutable with a single owner: it owns its buffers and reuses them across <see cref="Retarget"/>,
/// <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Step <c>i</c> (1-based) of path <c>j</c> (0-based) uses the <c>i</c>-th uniform of the
/// generator seeded from item <c>j</c> of the stream <c>("lab06", "steps")</c> (ENG-10, ENG-31):
/// <c>eps_i = U_i &lt; p ? +1 : -1</c>, strict, and <c>S_i = S_(i-1) + eps_i</c> from
/// <c>S_0 = 0</c>, in <c>int</c>. Each path keeps its generator state, so appending steps
/// continues its stream.</para>
/// <para>Per path the run holds two <c>int</c> buffers - the positions <c>S_i</c> and the number of
/// steps <c>1..i</c> ending strictly above zero - and no uniform buffer (item 3): a <c>p</c> change
/// reseeds every path and re-reads its stream from the start. A buffer grows to exactly the K
/// needed and never shrinks.</para>
/// <para>The progress unit is the step across all paths (spec Q-021, *Progress contract*):
/// <see cref="Ready"/> is the length of the prefix every current path holds for the current inputs.
/// After any sequence of updates the run gives the same values as a new run with the final
/// inputs.</para>
/// </remarks>
public sealed class Lab06Run
{
    // The largest M LAB06 allows; the per-path arrays are sized for it.
    private const int MaxPaths = 5_000;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));

    // Per path j: its generator, advanced by ref, its positions (entry i - 1 is S_i) and its
    // above-zero prefix (entry i - 1 counts the steps 1..i with S > 0).
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxPaths];
    private readonly int[][] _positions = new int[MaxPaths][];
    private readonly int[][] _above = new int[MaxPaths][];

    // Per path j: the leading steps valid for the current inputs, equal to the uniforms its
    // generator has produced. A K change never lowers it; it may exceed K after a shrink.
    private readonly int[] _valid = new int[MaxPaths];

    // Paths 0.._retained-1 hold a generator seeded for the current seed; those at or above M are
    // kept for a regrow of M.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid, the product limit included.</exception>
    public Lab06Run(Lab06Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab06Run()
    {
        for (var j = 0; j < MaxPaths; j++)
        {
            _positions[j] = [];
            _above[j] = [];
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no uniform is drawn and no path buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid, the product limit included.</exception>
    public static Lab06Run Unfilled(Lab06Parameters parameters, Seed seed)
    {
        var run = new Lab06Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab06Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of steps per path, K.</summary>
    public int Steps { get; private set; }

    /// <summary>The current number of paths, M.</summary>
    public int Paths { get; private set; }

    /// <summary>The largest progress, <see cref="Steps"/>.</summary>
    public int Max => Steps;

    /// <summary>
    /// The number of leading steps every path holds for the current inputs:
    /// <c>min(K, min over j &lt; M of the valid count of j)</c>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every step is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Steps;

    // The steps computed so far across all paths, one item each; the items Fill's cap counts. A
    // test reads it to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid, the product limit included.</exception>
    public void Update(Lab06Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any step (engine v1 LAB06 item 7), and sets <see cref="Ready"/> from the per-path
    /// valid counts. A seed change resets every path; a <c>p</c> change (not <c>double.Equals</c>
    /// the current one) reseeds every retained path so its stream is re-read from the start; a K or
    /// M change keeps every computed step. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid, the product limit included.</exception>
    public void Retarget(Lab06Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab06.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB06 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        if (!_initialised || seed != Seed)
        {
            _baseKey = StreamKey.Base(seed, Lab06.Id, Lab06.StreamName);
            _retained = 0;
        }
        else if (!parameters.UpProbability.Equals(Parameters.UpProbability))
        {
            // The same uniforms, re-read from each stream's start: no uniform is stored.
            for (var j = 0; j < _retained; j++)
            {
                _generators[j] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)j));
                _valid[j] = 0;
            }
        }

        var k = parameters.Steps;
        var m = parameters.Paths;

        // Growing M seeds generators for the new paths; a retained one keeps its steps.
        for (var j = _retained; j < m; j++)
        {
            _generators[j] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)j));
            _valid[j] = 0;
        }

        _retained = Math.Max(_retained, m);

        Parameters = parameters;
        Seed = seed;
        Steps = k;
        Paths = m;
        _initialised = true;

        var ready = k;
        for (var j = 0; j < m; j++)
        {
            ready = Math.Min(ready, _valid[j]);
        }

        _ready = ready;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in step order. Step <c>i</c> costs
    /// one item per current path whose valid count is below <c>i</c>; it stops after the last step
    /// whose cost fits within <paramref name="maxItems"/> and computes nothing for one that does
    /// not. All paths are filled to the same step. Returns the new <see cref="Ready"/>; a target at
    /// or below it changes nothing.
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

        // The longest valid count among the current paths: beyond it every step costs M.
        var longest = 0;
        for (var j = 0; j < Paths; j++)
        {
            longest = Math.Max(longest, _valid[j]);
        }

        // The last step completable within the cap: step stop + 1 costs one item per path whose
        // valid count is at or below stop.
        var stop = _ready;
        long budget = maxItems;
        while (stop < end)
        {
            if (stop >= longest)
            {
                stop += (int)Math.Min(end - stop, budget / Paths);
                break;
            }

            var cost = 0;
            for (var j = 0; j < Paths; j++)
            {
                if (_valid[j] <= stop)
                {
                    cost += 1;
                }
            }

            if (cost > budget)
            {
                break;
            }

            budget -= cost;
            stop += 1;
        }

        if (stop == _ready)
        {
            return _ready;
        }

        // Each path resumes from its own valid count, which may already reach past stop. The
        // buffers grow here, not in Retarget, so a run that has computed nothing holds no path
        // storage.
        var p = Parameters.UpProbability;
        for (var j = 0; j < Paths; j++)
        {
            FillPath(j, stop, p);
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// The position <c>S_step</c> of path <paramref name="path"/> (0-based; doc 04's path
    /// <c>path + 1</c>); 0 at step 0. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="path"/> is outside <c>0..Paths-1</c>, or <paramref name="step"/> outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="step"/> is above <see cref="Ready"/>.</exception>
    public int Position(int path, int step)
    {
        if (path < 0 || path >= Paths)
        {
            throw new ArgumentOutOfRangeException(nameof(path), path, "The path must be 0..Paths-1.");
        }

        if (step < 0 || step > Steps)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, "The step must be 0..Steps.");
        }

        if (step > _ready)
        {
            throw new InvalidOperationException(
                $"The step {step} is above the ready prefix {_ready}; fill the run first.");
        }

        return step == 0 ? 0 : _positions[path][step - 1];
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB06 item 5), computed in
    /// O(M + k) from the stored positions with one <see cref="Binomial"/>: fresh objects the
    /// caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Steps</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab06Snapshot Snapshot(int progress)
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab06Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab06Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab06Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress (item 5).
    private Lab06Snapshot Assemble(int progress, int k)
    {
        var m = Paths;
        var binomial = new Binomial(k, Parameters.UpProbability);
        var (lower, upper) = binomial.DisplayRange;
        var positions = new DiscreteHistogram(lower, upper);
        var masses = new double[upper - lower + 1];
        for (var x = lower; x <= upper; x++)
        {
            masses[x - lower] = binomial.Mass(x);
        }

        var timeAbove = new int[Lab06.TimeAboveBinCount];
        var theory = Lab06Theory.Of(Parameters);

        if (k == 0)
        {
            // Every path is at S_0 = 0, an up-count of 0; no step has ended above zero.
            for (var j = 0; j < m; j++)
            {
                positions.Add(0);
            }

            return new Lab06Snapshot(
                progress, k, m, NeedsOne, NeedsOne, 0, NeedsOne, positions,
                Array.AsReadOnly(masses), Array.AsReadOnly(timeAbove), theory);
        }

        // Exact: |S_k| <= 10 000 and M <= 5 000, so M * sumSquares stays below 2^53.
        long sum = 0;
        long sumSquares = 0;
        var positive = 0;
        for (var j = 0; j < m; j++)
        {
            var s = _positions[j][k - 1];
            sum += s;
            sumSquares += (long)s * s;
            if (s > 0)
            {
                positive += 1;
            }

            positions.Add((s + k) / 2);

            // The fraction a / k in bin min(19, 20 a / k), integer division: an inner edge goes to
            // the upper bin and 1 to the last, closed bin (DEC-22, DEC-135).
            var a = _above[j][k - 1];
            timeAbove[Math.Min(Lab06.TimeAboveBinCount - 1, Lab06.TimeAboveBinCount * a / k)] += 1;
        }

        var variance = m == 1
            ? NeedsTwo
            : Estimate.Of((double)(m * sumSquares - sum * sum) / ((double)m * (m - 1)));

        return new Lab06Snapshot(
            progress,
            k,
            m,
            Estimate.Of((double)sum / m),
            variance,
            positive,
            Estimate.Of((double)positive / m),
            positions,
            Array.AsReadOnly(masses),
            Array.AsReadOnly(timeAbove),
            theory);
    }

    // Draws path j's steps from its valid count up to stop (items 2 and 4), growing its buffers to
    // exactly K when they are shorter.
    private void FillPath(int j, int stop, double p)
    {
        var from = _valid[j];
        if (from >= stop)
        {
            return;
        }

        if (_positions[j].Length < Steps)
        {
            _positions[j] = Grow(_positions[j], Steps, from);
            _above[j] = Grow(_above[j], Steps, from);
        }

        var positions = _positions[j];
        var above = _above[j];
        var s = from == 0 ? 0 : positions[from - 1];
        var a = from == 0 ? 0 : above[from - 1];
        ref var generator = ref _generators[j];
        for (var i = from; i < stop; i++)
        {
            s += generator.NextUniform() < p ? 1 : -1;
            if (s > 0)
            {
                a += 1;
            }

            positions[i] = s;
            above[i] = a;
        }

        ItemsComputed += stop - from;
        _valid[j] = stop;
    }

    private static int[] Grow(int[] buffer, int capacity, int valid)
    {
        var grown = new int[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
