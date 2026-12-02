namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB04 run: R replicates of n normal observations for one set of parameters and one seed,
/// each replicate's confidence interval for mu and its cover flag, and the running coverage, mean
/// width and variance means at any progress (engine v1 LAB04 generation, spec Q-015). Mutable with
/// a single owner: it owns its buffers and reuses them across <see cref="Retarget"/>,
/// <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Observation <c>j</c> of replicate <c>r</c> (both 0-based) uses the <c>(j + 1)</c>-th
/// uniform of the generator seeded from item <c>r</c> of the stream <c>("lab04", "obs")</c>
/// (ENG-10, ENG-31); its standardised value is <c>e_j = Phi^-1(u_j)</c> and the observation is
/// <c>mu + sigma e_j</c>. Each replicate keeps its generator state, so growing n continues its
/// stream.</para>
/// <para>Everything is computed in standard form (item 3): per replicate the run holds the Welford
/// prefix mean and second central sum of <c>e_0 .. e_j</c>, and from them <c>m_r</c> and
/// <c>s0_r</c>. The cover flag <c>abs(m_r) &lt;= q s0_r / sqrt(n)</c> reads neither mu nor sigma,
/// so a mu or sigma change rebuilds nothing and keeps every flag bit for bit.</para>
/// <para>The progress unit is the replicate (spec Q-015, *Progress contract*): <see cref="Ready"/>
/// is the number of leading replicates whose statistics are folded into the replicate-level
/// prefix arrays - the running means of <c>s0</c> and of <c>M2</c> and the cumulative cover count
/// - for the current inputs. The arrays are a checkpoint at every replicate, so every value at
/// <c>k</c> equals a refold from 0. After any sequence of updates the run gives the same values
/// as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab04Run
{
    // The largest n and R LAB04 allows; the buffers never grow beyond them.
    private const int MaxObservations = 200;
    private const int MaxReplicates = 2_000;

    // Per replicate r: its generator, advanced by ref, and the Welford prefix mean and second
    // central sum of its standardised values e_0 .. e_j.
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxReplicates];
    private readonly double[][] _prefixMean = new double[MaxReplicates][];
    private readonly double[][] _prefixM2 = new double[MaxReplicates][];

    // Per replicate r: the uniforms drawn, equal to the prefix entries valid (an entry is computed
    // exactly when its uniform is drawn). An n change never lowers it: entries at or above n stay
    // valid for a regrow; only a seed change resets it.
    private readonly int[] _valid = new int[MaxReplicates];

    // Per replicate r below Ready: m_r, s0_r and the cover flag for the current q.
    private readonly double[] _mean = new double[MaxReplicates];
    private readonly double[] _s0 = new double[MaxReplicates];
    private readonly bool[] _covered = new bool[MaxReplicates];

    // The replicate-level prefix arrays (item 5), valid at 0..Ready: the running means of s0 and
    // of M2 over replicates 0..k-1 (Welford form, independent of q), and the cover flags of
    // replicates 0..k-1 summed. Index 0 is the empty state and is never written.
    private readonly double[] _s0Mean = new double[MaxReplicates + 1];
    private readonly double[] _m2Mean = new double[MaxReplicates + 1];
    private readonly int[] _coveredPrefix = new int[MaxReplicates + 1];

    // Replicates 0.._retained-1 hold a generator seeded for the current seed; those at or above R
    // are kept for a regrow of R.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    private Lab04Theory _theory = null!;
    private double _q;
    private double _rootN;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab04Run(Lab04Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab04Run()
    {
        for (var r = 0; r < MaxReplicates; r++)
        {
            _prefixMean[r] = [];
            _prefixM2[r] = [];
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no uniform is drawn and no replicate buffer
    /// is allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab04Run Unfilled(Lab04Parameters parameters, Seed seed)
    {
        var run = new Lab04Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab04Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of observations per replicate, <c>n</c>.</summary>
    public int Observations { get; private set; }

    /// <summary>The current number of replicates, R.</summary>
    public int Replicates { get; private set; }

    /// <summary>The largest progress, <see cref="Replicates"/>.</summary>
    public int Max => Replicates;

    /// <summary>
    /// The number of leading replicates whose statistics are computed and folded for the current
    /// inputs, at most <see cref="Replicates"/>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every replicate is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Replicates;

    // The items Fill's cap counts so far: every observation computed plus one fold per replicate.
    // The recount of a q change is not counted.
    internal long ItemsComputed { get; private set; }

    // The observations (uniforms drawn and prefix entries computed) so far, across all
    // replicates. A test reads it to see what a change rebuilds.
    internal long ObservationsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab04Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any observation (engine v1 LAB04 item 9). A seed change resets every replicate
    /// and an <c>n</c> change keeps every computed entry; each sets <see cref="Ready"/> to 0. A mu
    /// or sigma change and an R grow keep <see cref="Ready"/>; an R shrink lowers it to R. A
    /// bitwise change of the quantile q (confidence, method or both) then recounts the cover flags
    /// of the ready replicates from their stored statistics. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab04Parameters parameters, Seed seed)
    {
        // Built before any state changes, so a throw leaves the run as it was.
        var theory = TheoryOf(parameters);
        var q = theory.Quantile;
        var n = parameters.Observations;
        var replicates = parameters.Replicates;

        var newSeed = !_initialised || seed != Seed;
        var reset = newSeed || n != Observations;
        var newQuantile = !_initialised
            || BitConverter.DoubleToInt64Bits(q) != BitConverter.DoubleToInt64Bits(_q);

        if (newSeed)
        {
            _baseKey = StreamKey.Base(seed, Lab04.Id, Lab04.StreamName);
            _retained = 0;
        }

        // Growing R seeds generators for the new replicates; a retained one keeps its entries.
        for (var r = _retained; r < replicates; r++)
        {
            _generators[r] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)r));
            _valid[r] = 0;
        }

        _retained = Math.Max(_retained, replicates);

        _theory = theory;
        _q = q;
        _rootN = Math.Sqrt(n);
        Parameters = parameters;
        Seed = seed;
        Observations = n;
        Replicates = replicates;
        _initialised = true;

        if (reset)
        {
            // Fill recomputes every statistic and flag from the prefix buffers; nothing to recount.
            _ready = 0;
            return;
        }

        // An R shrink applies first, then the recount over the replicates still ready.
        _ready = Math.Min(_ready, replicates);
        if (newQuantile)
        {
            Recount();
        }
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in replicate order. Replicate
    /// <c>r</c> costs its missing observations, <c>max(0, n - valid(r))</c>, plus 1 fold; it stops
    /// after the last replicate that fits within <paramref name="maxItems"/> and does no work for
    /// a replicate that does not fit. Returns the new <see cref="Ready"/>; a target at or below it
    /// changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Replicates);
        if (end <= _ready)
        {
            return _ready;
        }

        // The last replicate that fits within the cap.
        var n = Observations;
        var stop = _ready;
        long budget = maxItems;
        while (stop < end)
        {
            long cost = Math.Max(0, n - _valid[stop]) + 1;
            if (cost > budget)
            {
                break;
            }

            budget -= cost;
            stop += 1;
        }

        // The buffers grow here, not in Retarget, so a run that has computed nothing holds no
        // per-replicate storage.
        for (var r = _ready; r < stop; r++)
        {
            EnsureCapacity(r, n);
            FillPrefix(r, n);

            // Item 6: m_r and M2_r at n, s0_r and the flag, folded into the prefix arrays.
            var m = _prefixMean[r][n - 1];
            var m2 = _prefixM2[r][n - 1];
            var s0 = Math.Sqrt(m2 / (n - 1));
            var covered = Covers(m, s0);
            _mean[r] = m;
            _s0[r] = s0;
            _covered[r] = covered;
            _coveredPrefix[r + 1] = _coveredPrefix[r] + (covered ? 1 : 0);
            _s0Mean[r + 1] = _s0Mean[r] + (s0 - _s0Mean[r]) / (r + 1);
            _m2Mean[r + 1] = _m2Mean[r] + (m2 - _m2Mean[r]) / (r + 1);
            ItemsComputed += 1;
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>The confidence interval of replicate <paramref name="replicate"/> and its cover flag (engine v1 LAB04 item 3).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="replicate"/> is outside <c>0..Replicates-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="replicate"/> is at or above <see cref="Ready"/>.</exception>
    public Lab04Interval Interval(int replicate)
    {
        if (replicate < 0 || replicate >= Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(replicate), replicate, "The replicate must be 0..Replicates-1.");
        }

        if (replicate >= _ready)
        {
            throw new InvalidOperationException(
                $"The replicate {replicate} is not below the ready prefix {_ready}; fill the run first.");
        }

        return IntervalAt(replicate);
    }

    /// <summary>The share of covering intervals over replicates <c>0..k-1</c>; equals the snapshot's <see cref="Lab04Snapshot.Coverage"/> at prefix <paramref name="k"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>1..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public double RunningCoverage(int k)
    {
        EnsureCount(k);
        return CoverageAt(k);
    }

    /// <summary>The mean of <c>s^2_(n-1)</c> over replicates <c>0..k-1</c>; equals the snapshot's <see cref="Lab04Snapshot.MeanUnbiasedVariance"/> at prefix <paramref name="k"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>1..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public double RunningUnbiasedVariance(int k)
    {
        EnsureCount(k);
        return UnbiasedVarianceAt(k);
    }

    /// <summary>The mean of <c>s^2_n</c> over replicates <c>0..k-1</c>; equals the snapshot's <see cref="Lab04Snapshot.MeanBiasedVariance"/> at prefix <paramref name="k"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>1..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public double RunningBiasedVariance(int k)
    {
        EnsureCount(k);
        return BiasedVarianceAt(k);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB04 item 7), read in O(1) from the
    /// prefix arrays plus the recent intervals: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab04Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Replicates.");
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab04Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab04Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab04Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The theory of valid parameters; null or invalid parameters throw as Retarget does.
    private static Lab04Theory TheoryOf(Lab04Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab04.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB04 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Lab04Theory.Of(parameters);
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress.
    private Lab04Snapshot Assemble(int progress, int k)
    {
        var first = Math.Max(0, k - Lab04.IntervalStackSize);
        var recent = new Lab04Interval[k - first];
        for (var r = first; r < k; r++)
        {
            recent[r - first] = IntervalAt(r);
        }

        if (k == 0)
        {
            var needsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
            return new Lab04Snapshot(progress, 0, 0, needsOne, needsOne, needsOne, needsOne, recent, _theory);
        }

        return new Lab04Snapshot(
            progress,
            k,
            _coveredPrefix[k],
            Estimate.Of(CoverageAt(k)),
            Estimate.Of(MeanWidthAt(k)),
            Estimate.Of(UnbiasedVarianceAt(k)),
            Estimate.Of(BiasedVarianceAt(k)),
            recent,
            _theory);
    }

    // The values at prefix k in 1..Ready (item 7); the accessors and the snapshot share them.
    private double CoverageAt(int k) => (double)_coveredPrefix[k] / k;

    private double MeanWidthAt(int k) => 2 * _q * Parameters.Sigma * _s0Mean[k] / _rootN;

    private double UnbiasedVarianceAt(int k) => Parameters.Sigma * Parameters.Sigma * _m2Mean[k] / (Observations - 1);

    private double BiasedVarianceAt(int k) => Parameters.Sigma * Parameters.Sigma * _m2Mean[k] / Observations;

    // Replicate r's interval in the current mu and sigma (item 3); r below Ready.
    private Lab04Interval IntervalAt(int r)
    {
        var p = Parameters;
        var m = _mean[r];
        var h0 = _q * _s0[r] / _rootN;
        return new Lab04Interval(r, p.Mu + p.Sigma * (m - h0), p.Mu + p.Sigma * (m + h0), _covered[r]);
    }

    // The cover flag, closed (DEC-75): Fill and the recount evaluate this one expression, so a
    // recount equals a new run bit for bit.
    private bool Covers(double m, double s0) => Math.Abs(m) <= _q * s0 / _rootN;

    // Recomputes the flags of replicates 0..Ready-1 and the cover counts 1..Ready for the current
    // q from the stored m_r and s0_r; computes no observation and counts no item.
    private void Recount()
    {
        for (var r = 0; r < _ready; r++)
        {
            var covered = Covers(_mean[r], _s0[r]);
            _covered[r] = covered;
            _coveredPrefix[r + 1] = _coveredPrefix[r] + (covered ? 1 : 0);
        }
    }

    private void EnsureCount(int k)
    {
        if (k < 1 || k > Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, "The count must be 1..Replicates.");
        }

        if (k > _ready)
        {
            throw new InvalidOperationException(
                $"The count {k} is above the ready prefix {_ready}; fill the run first.");
        }
    }

    private void EnsureCapacity(int r, int n)
    {
        if (_prefixMean[r].Length >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * _prefixMean[r].Length, MaxObservations));
        _prefixMean[r] = Grow(_prefixMean[r], capacity, _valid[r]);
        _prefixM2[r] = Grow(_prefixM2[r], capacity, _valid[r]);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    // Draws the uniforms valid(r)..n-1 and computes their prefix entries (item 4): the Welford
    // mean and second central sum of e_0 .. e_j in the bitwise RunningStatistics form.
    private void FillPrefix(int r, int n)
    {
        var from = _valid[r];
        if (from >= n)
        {
            return;
        }

        var means = _prefixMean[r];
        var m2s = _prefixM2[r];
        var mean = from == 0 ? 0.0 : means[from - 1];
        var m2 = from == 0 ? 0.0 : m2s[from - 1];
        ref var generator = ref _generators[r];
        for (var j = from; j < n; j++)
        {
            var e = Normal.InverseCdf(generator.NextUniform());
            var d = e - mean;
            mean += d / (j + 1);
            m2 += d * (e - mean);
            means[j] = mean;
            m2s[j] = m2;
        }

        ObservationsComputed += n - from;
        ItemsComputed += n - from;
        _valid[r] = n;
    }
}
