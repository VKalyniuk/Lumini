namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB07 run: R runs of N points on the unit square for one set of parameters and one seed, the
/// main run's hit count and <c>pi-hat</c> at any progress, and the spread of <c>pi-hat</c> over all
/// R runs (engine v1 LAB07 generation, spec Q-023). Mutable with a single owner: it owns its buffers
/// and reuses them across <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it
/// shares no array out.
/// </summary>
/// <remarks>
/// <para>Run 0 is the main run: its point <c>i</c> (0-based) takes the first and second uniform of
/// the generator seeded from item <c>i</c> of the stream <c>("lab07", "points")</c>, so any point is
/// computed directly from <c>i</c> (<see cref="Point"/>). Run <c>r</c> in <c>1..R-1</c> takes the
/// uniforms of the generator seeded from item <c>r</c> of the stream <c>("lab07", "reps")</c> in
/// pairs; item 0 of that stream is never used (items 1 and 2).</para>
/// <para>Every point gives its hit flag and its mean-value height in one pass (item 3), and each run
/// sums both, so an estimator change computes nothing. Run 0 keeps the prefix hit counts and height
/// sums at every point; runs <c>1..R-1</c> keep a live state and a checkpoint every 32 points, from
/// which a snapshot replays at most 31 pairs per run (item 5).</para>
/// <para>The progress unit is the point (spec Q-023, *Progress contract*): <see cref="Ready"/> is the
/// largest <c>k &lt;= N</c> such that every run <c>0..R-1</c> has its first <c>k</c> points computed
/// for the current seed. After any sequence of updates the run gives the same values as a new run
/// with the final inputs.</para>
/// </remarks>
public sealed class Lab07Run
{
    // The largest N and R LAB07 allows; the buffers never grow beyond them.
    private const int MaxPoints = 1_000_000;
    private const int MaxReplicates = 1_000;

    // A replicate run is checkpointed every this many points (item 5; not normative, it changes no
    // value).
    private const int CheckpointInterval = 32;

    private const int MaxCheckpoints = MaxPoints / CheckpointInterval + 1;

    // Per run r: the points computed for the current seed. An N or R change never lowers it; only
    // a seed change resets it. Run 0's is the length of its valid prefix minus 1.
    private readonly int[] _computed = new int[MaxReplicates];

    // Per replicate run r >= 1: its live generator, hit count and height sum after _computed[r]
    // points.
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxReplicates];
    private readonly int[] _hits = new int[MaxReplicates];
    private readonly double[] _heightSums = new double[MaxReplicates];

    // Per replicate run r >= 1: checkpoint j holds the generator, hit count and height sum after
    // j * CheckpointInterval points; valid while j * CheckpointInterval <= _computed[r].
    private readonly Xoshiro256StarStar[][] _checkpointGenerators = new Xoshiro256StarStar[MaxReplicates][];
    private readonly int[][] _checkpointHits = new int[MaxReplicates][];
    private readonly double[][] _checkpointHeightSums = new double[MaxReplicates][];

    // Run 0's prefixes (item 5): H_j and S_j for j in 0.._computed[0]; index 0 is the empty run.
    private int[] _hitsPrefix = [];
    private double[] _heightPrefix = [];

    // Runs 0.._retained-1 hold a state for the current seed; those at or above R are kept for a
    // regrow of R.
    private int _retained;

    private ulong _pointsBaseKey;
    private ulong _replicatesBaseKey;
    private bool _initialised;
    private int _ready;

    private Lab07Theory _theory = null!;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab07Run(Lab07Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab07Run()
    {
        for (var r = 0; r < MaxReplicates; r++)
        {
            _checkpointGenerators[r] = [];
            _checkpointHits[r] = [];
            _checkpointHeightSums[r] = [];
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no point is computed and no per-run buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab07Run Unfilled(Lab07Parameters parameters, Seed seed)
    {
        var run = new Lab07Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab07Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of points per run, N.</summary>
    public int Points { get; private set; }

    /// <summary>The current number of runs, R, the main run included.</summary>
    public int Replicates { get; private set; }

    /// <summary>The largest progress, <see cref="Points"/>.</summary>
    public int Max => Points;

    /// <summary>
    /// The largest <c>k &lt;= N</c> such that every run <c>0..R-1</c> has its first <c>k</c> points
    /// computed for the current seed.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every point is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Points;

    // The items Fill's cap counts so far: one per point pair computed by Fill.
    internal long ItemsComputed { get; private set; }

    // The point pairs computed by Fill so far, across all runs; the snapshot's replays and Point
    // are not counted. A test reads it to see what a change rebuilds.
    internal long PairsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab07Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without computing
    /// any point (engine v1 LAB07 item 10). A seed change resets every run, so <see cref="Ready"/>
    /// is 0; an estimator change keeps everything; an N or R change keeps every run's computed
    /// points, new runs start at 0, and <see cref="Ready"/> becomes the smallest computed count over
    /// runs <c>0..R-1</c>, at most N. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab07Parameters parameters, Seed seed)
    {
        // Built before any state changes, so a throw leaves the run as it was.
        var theory = TheoryOf(parameters);
        var replicates = parameters.Replicates;

        if (!_initialised || seed != Seed)
        {
            _pointsBaseKey = StreamKey.Base(seed, Lab07.Id, Lab07.PointStreamName);
            _replicatesBaseKey = StreamKey.Base(seed, Lab07.Id, Lab07.ReplicateStreamName);
            _retained = 0;
        }

        // Growing R starts the new runs at 0; a retained run keeps its points. Run 0 needs no
        // generator: each of its points has its own.
        for (var r = _retained; r < replicates; r++)
        {
            if (r > 0)
            {
                _generators[r] = new Xoshiro256StarStar(StreamKey.Item(_replicatesBaseKey, (ulong)r));
            }

            _computed[r] = 0;
            _hits[r] = 0;
            _heightSums[r] = 0.0;
        }

        _retained = Math.Max(_retained, replicates);

        _theory = theory;
        Parameters = parameters;
        Seed = seed;
        Points = parameters.Points;
        Replicates = replicates;
        _initialised = true;

        var ready = Points;
        for (var r = 0; r < replicates; r++)
        {
            ready = Math.Min(ready, _computed[r]);
        }

        _ready = ready;
    }

    /// <summary>
    /// Raises <see cref="Ready"/> towards <c>min(target, Max)</c> one point at a time. The point
    /// <see cref="Ready"/> costs one item for each run whose computed count equals it; it stops
    /// after the last point that fits within <paramref name="maxItems"/> and computes nothing for
    /// a point that does not fit. Returns the new <see cref="Ready"/>; a target at or below it
    /// changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Points);
        if (end <= _ready)
        {
            return _ready;
        }

        // The last point that fits within the cap: point p costs the runs whose computed count is
        // at most p, counted over the computed counts in ascending order.
        var replicates = Replicates;
        var counts = new int[replicates];
        Array.Copy(_computed, counts, replicates);
        Array.Sort(counts);
        var behind = 0;
        var stop = _ready;
        long budget = maxItems;
        while (stop < end)
        {
            while (behind < replicates && counts[behind] <= stop)
            {
                behind += 1;
            }

            if (behind > budget)
            {
                break;
            }

            budget -= behind;
            stop += 1;
        }

        if (stop == _ready)
        {
            return _ready;
        }

        // Each run is independent, so each is advanced to stop on its own (item 9).
        for (var r = 0; r < replicates; r++)
        {
            if (_computed[r] >= stop)
            {
                continue;
            }

            var pairs = stop - _computed[r];
            if (r == 0)
            {
                AdvanceMainRun(stop);
            }
            else
            {
                AdvanceReplicate(r, stop);
            }

            PairsComputed += pairs;
            ItemsComputed += pairs;
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// Main-run point <paramref name="i"/> (engine v1 LAB07 items 1 and 3): a pure function of the
    /// seed and <paramref name="i"/>, for any <c>i</c> in <c>0..N-1</c> regardless of
    /// <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="i"/> is outside <c>0..Points-1</c>.</exception>
    public Lab07Point Point(int i)
    {
        if (i < 0 || i >= Points)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, "The point must be 0..Points-1.");
        }

        return MainPoint(i);
    }

    /// <summary>
    /// The main run's <c>pi-hat</c> over points <c>0..k-1</c> for the selected estimator, in O(1);
    /// equals the snapshot's <see cref="Lab07Snapshot.Estimate"/> at prefix <paramref name="k"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>1..Points</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public Estimate RunningEstimate(int k)
    {
        if (k < 1 || k > Points)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, "The count must be 1..Points.");
        }

        if (k > _ready)
        {
            throw new InvalidOperationException(
                $"The count {k} is above the ready prefix {_ready}; fill the run first.");
        }

        return Estimate.Of(PiHat(_hitsPrefix[k], _heightPrefix[k], k));
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB07 items 6 and 7): fresh objects
    /// the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Points</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab07Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Points)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Points.");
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab07Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab07Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab07Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The theory of valid parameters; null or invalid parameters throw as Retarget does.
    private static Lab07Theory TheoryOf(Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab07.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB07 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Lab07Theory.Of(parameters);
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress (items 6 and 7).
    private Lab07Snapshot Assemble(int progress, int k)
    {
        var spread = new ContinuousHistogram(-Lab07.SpreadRange, Lab07.SpreadRange, Lab07.SpreadBinCount);
        if (k == 0)
        {
            var needsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
            return new Lab07Snapshot(
                progress, 0, 0, needsOne, needsOne, _theory.StandardErrorAt(0), needsOne, needsOne, 0, spread, _theory);
        }

        var spreadScale = Math.Sqrt(Lab07Theory.HitVariance / k);
        var statistics = new RunningStatistics();
        var estimate = PiHat(_hitsPrefix[k], _heightPrefix[k], k);
        Fold(estimate, statistics, spread, spreadScale);
        for (var r = 1; r < Replicates; r++)
        {
            Fold(ReplicatePiHat(r, k), statistics, spread, spreadScale);
        }

        return new Lab07Snapshot(
            progress,
            k,
            _hitsPrefix[k],
            Estimate.Of(estimate),
            Estimate.Of(Math.Abs(estimate - Math.PI)),
            _theory.StandardErrorAt(k),
            statistics.Mean,
            statistics.StandardDeviation,
            spreadScale,
            spread,
            _theory);
    }

    private static void Fold(double piHat, RunningStatistics statistics, ContinuousHistogram spread, double spreadScale)
    {
        statistics.Add(piHat);
        spread.Add((piHat - Math.PI) / spreadScale);
    }

    // pi-hat over k >= 1 points with H_k hits and height sum S_k, for the selected estimator (item 4).
    private double PiHat(int hits, double heightSum, int k) =>
        Parameters.Estimator == Lab07Estimator.MeanValue ? heightSum / k : 4.0 * hits / k;

    // Replicate run r's pi-hat after k <= _computed[r] points: from the live state at
    // k = _computed[r], else from checkpoint floor(k / C) replayed k mod C points on a copy.
    private double ReplicatePiHat(int r, int k)
    {
        if (k == _computed[r])
        {
            return PiHat(_hits[r], _heightSums[r], k);
        }

        var j = k / CheckpointInterval;
        var generator = _checkpointGenerators[r][j];
        var hits = _checkpointHits[r][j];
        var heightSum = _checkpointHeightSums[r][j];
        for (var i = j * CheckpointInterval; i < k; i++)
        {
            var u1 = generator.NextUniform();
            var u2 = generator.NextUniform();
            var point = Lab07Point.Of(u1, u2);
            hits += point.Hit ? 1 : 0;
            heightSum += point.Height;
        }

        return PiHat(hits, heightSum, k);
    }

    // Main-run point i from its own generator (item 1).
    private Lab07Point MainPoint(int i)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(_pointsBaseKey, (ulong)i));
        var u1 = generator.NextUniform();
        var u2 = generator.NextUniform();
        return Lab07Point.Of(u1, u2);
    }

    // Computes run 0's points _computed[0]..stop-1 and appends their prefixes.
    private void AdvanceMainRun(int stop)
    {
        var from = _computed[0];
        EnsurePrefixCapacity(stop + 1, from + 1);
        var hits = _hitsPrefix[from];
        var heightSum = _heightPrefix[from];
        for (var i = from; i < stop; i++)
        {
            var point = MainPoint(i);
            hits += point.Hit ? 1 : 0;
            heightSum += point.Height;
            _hitsPrefix[i + 1] = hits;
            _heightPrefix[i + 1] = heightSum;
        }

        _computed[0] = stop;
    }

    // Computes replicate run r's points _computed[r]..stop-1 into its live state, with a
    // checkpoint at every multiple of C.
    private void AdvanceReplicate(int r, int stop)
    {
        var from = _computed[r];
        EnsureCheckpointCapacity(r, stop / CheckpointInterval + 1, from / CheckpointInterval + 1);
        ref var generator = ref _generators[r];
        var hits = _hits[r];
        var heightSum = _heightSums[r];
        if (from == 0)
        {
            WriteCheckpoint(r, 0, generator, 0, 0.0);
        }

        for (var i = from; i < stop; i++)
        {
            var u1 = generator.NextUniform();
            var u2 = generator.NextUniform();
            var point = Lab07Point.Of(u1, u2);
            hits += point.Hit ? 1 : 0;
            heightSum += point.Height;
            if ((i + 1) % CheckpointInterval == 0)
            {
                WriteCheckpoint(r, (i + 1) / CheckpointInterval, generator, hits, heightSum);
            }
        }

        _hits[r] = hits;
        _heightSums[r] = heightSum;
        _computed[r] = stop;
    }

    private void WriteCheckpoint(int r, int j, Xoshiro256StarStar generator, int hits, double heightSum)
    {
        _checkpointGenerators[r][j] = generator;
        _checkpointHits[r][j] = hits;
        _checkpointHeightSums[r][j] = heightSum;
    }

    // Grows run 0's prefixes to hold at least needed entries, keeping the valid ones; up to N + 1.
    private void EnsurePrefixCapacity(int needed, int valid)
    {
        if (_hitsPrefix.Length >= needed)
        {
            return;
        }

        var capacity = Math.Max(needed, Math.Min(2 * _hitsPrefix.Length, MaxPoints + 1));
        _hitsPrefix = Grow(_hitsPrefix, capacity, valid);
        _heightPrefix = Grow(_heightPrefix, capacity, valid);
    }

    // Grows run r's checkpoints to hold at least needed entries, keeping the valid ones.
    private void EnsureCheckpointCapacity(int r, int needed, int valid)
    {
        if (_checkpointHits[r].Length >= needed)
        {
            return;
        }

        var capacity = Math.Max(needed, Math.Min(2 * _checkpointHits[r].Length, MaxCheckpoints));
        _checkpointGenerators[r] = Grow(_checkpointGenerators[r], capacity, valid);
        _checkpointHits[r] = Grow(_checkpointHits[r], capacity, valid);
        _checkpointHeightSums[r] = Grow(_checkpointHeightSums[r], capacity, valid);
    }

    private static T[] Grow<T>(T[] buffer, int capacity, int valid)
    {
        var grown = new T[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
