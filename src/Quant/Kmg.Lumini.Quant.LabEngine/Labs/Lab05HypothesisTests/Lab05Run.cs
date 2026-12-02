namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB05 run: R replicates of n normal observations for one set of parameters and one seed, each
/// replicate's two-sided z test of H0: mu = mu0 with its rejection flag, and at any progress the
/// rejection count and rate, the families of m consecutive tests with at least one rejection, the
/// latest p-value and the histogram of the standardised statistic (engine v1 LAB05 generation, spec
/// Q-018). Mutable with a single owner: it owns its buffers and reuses them across
/// <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Observation <c>j</c> of replicate <c>r</c> (both 0-based) uses the <c>(j + 1)</c>-th
/// uniform of the generator seeded from item <c>r</c> of the stream <c>("lab05", "obs")</c>
/// (ENG-10, ENG-31); its standardised value is <c>e_j = Phi^-1(u_j)</c>. Each replicate keeps its
/// generator state, so growing n continues its stream.</para>
/// <para>Everything is computed in standard form (item 3): per replicate the run holds the Welford
/// prefix mean of <c>e_0 .. e_j</c> and from it <c>W_r = sqrt(n) m_r</c>; the statistic is
/// <c>Z_r = W_r + Delta</c>. A mu, mu0, sigma or alpha change draws nothing and changes no
/// histogram count (the histogram is over W); it recounts the rejection flags.</para>
/// <para>The progress unit is the replicate (spec Q-018, *Progress contract*): <see cref="Ready"/>
/// is the number of leading replicates whose W and flag are folded into the rejection prefix, the
/// family prefix and the histogram for the current inputs. The histogram is copied into a
/// checkpoint every 1 000 replicates, so every value at <c>k</c> equals a refold from 0. After any
/// sequence of updates the run gives the same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab05Run
{
    // The largest n and R LAB05 allows; the buffers never grow beyond them.
    private const int MaxObservations = 500;
    private const int MaxReplicates = 10_000;

    // The histogram is copied into a checkpoint every this many replicates (item 5).
    private const int CheckpointInterval = 1_000;

    private const int CheckpointSlots = MaxReplicates / CheckpointInterval + 1;

    // Per replicate r: its generator, advanced by ref, and the Welford prefix mean of its
    // standardised values e_0 .. e_j (item 4).
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxReplicates];
    private readonly double[][] _prefixMean = new double[MaxReplicates][];

    // Per replicate r: the uniforms drawn, equal to the prefix entries valid. An n change never
    // lowers it; only a seed change resets it.
    private readonly int[] _valid = new int[MaxReplicates];

    // Per replicate r below Ready: W_r and the rejection flag for the current Delta and critical value.
    private readonly double[] _w = new double[MaxReplicates];
    private readonly bool[] _rejected = new bool[MaxReplicates];

    // The rejections among replicates 0..k-1, valid at 0..Ready (item 6); index 0 is never written.
    private readonly int[] _rejectedPrefix = new int[MaxReplicates + 1];

    // The blocks among 0..b-1 holding at least one rejection, valid at 0..Ready / m (item 7),
    // derived from the rejection prefix only; index 0 is never written.
    private readonly int[] _familyPrefix = new int[MaxReplicates + 1];

    // Checkpoint j holds the histogram after j * CheckpointInterval replicates; it is valid while
    // j * CheckpointInterval <= Ready and rewritten whenever Fill passes that count again.
    private readonly ContinuousHistogram?[] _checkpoints = new ContinuousHistogram?[CheckpointSlots];

    // Replicates 0.._retained-1 hold a generator seeded for the current seed; those at or above R
    // are kept for a regrow of R.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    private Lab05Theory _theory = null!;
    private double _delta;
    private double _criticalValue;
    private double _rootN;

    // The histogram of W_0 .. W_(Ready-1), folded in replicate order.
    private ContinuousHistogram _histogram = null!;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab05Run(Lab05Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab05Run()
    {
        for (var r = 0; r < MaxReplicates; r++)
        {
            _prefixMean[r] = [];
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
    public static Lab05Run Unfilled(Lab05Parameters parameters, Seed seed)
    {
        var run = new Lab05Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab05Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of observations per replicate, <c>n</c>.</summary>
    public int Observations { get; private set; }

    /// <summary>The current number of replicates, R.</summary>
    public int Replicates { get; private set; }

    /// <summary>The largest progress, <see cref="Replicates"/>.</summary>
    public int Max => Replicates;

    /// <summary>
    /// The number of leading replicates whose test is computed and folded for the current inputs,
    /// at most <see cref="Replicates"/>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every replicate is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Replicates;

    // The items Fill's cap counts so far: every observation computed plus one fold per replicate.
    // The recount and the regroup are not counted.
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
    public void Update(Lab05Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any observation (engine v1 LAB05 item 11). A seed change resets every replicate
    /// and an <c>n</c> change keeps every computed entry; each sets <see cref="Ready"/> to 0 and
    /// recreates the histogram. Otherwise an R shrink below <see cref="Ready"/> steps the histogram
    /// back to R from its checkpoint; a bitwise change of Delta or the critical value (mu, mu0,
    /// sigma, alpha) then recounts the rejection flags of the ready replicates; and a recount or a
    /// family size change regroups the families. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab05Parameters parameters, Seed seed)
    {
        // Built before any state changes, so a throw leaves the run as it was.
        var theory = TheoryOf(parameters);
        var delta = theory.Delta;
        var criticalValue = theory.CriticalValue;
        var n = parameters.Observations;
        var replicates = parameters.Replicates;

        var newSeed = !_initialised || seed != Seed;
        var reset = newSeed || n != Observations;
        var newTest = !reset
            && (BitConverter.DoubleToInt64Bits(delta) != BitConverter.DoubleToInt64Bits(_delta)
                || BitConverter.DoubleToInt64Bits(criticalValue) != BitConverter.DoubleToInt64Bits(_criticalValue));
        var newFamily = !reset && parameters.FamilySize != Parameters.FamilySize;

        if (newSeed)
        {
            _baseKey = StreamKey.Base(seed, Lab05.Id, Lab05.StreamName);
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
        _delta = delta;
        _criticalValue = criticalValue;
        _rootN = Math.Sqrt(n);
        Parameters = parameters;
        Seed = seed;
        Observations = n;
        Replicates = replicates;
        _initialised = true;

        if (reset)
        {
            // Fill recomputes every W, flag and prefix from the prefix buffers; nothing to recount.
            _histogram = new ContinuousHistogram(-Lab05.ZRange, Lab05.ZRange, Lab05.BinCount);
            _ready = 0;
            _checkpoints[0] = _histogram.Copy();
            return;
        }

        // The R shrink first: the histogram steps back to R over W that stay valid.
        if (replicates < _ready)
        {
            _histogram = HistogramAt(replicates);
            _ready = replicates;
        }

        if (newTest)
        {
            Recount();
        }

        if (newTest || newFamily)
        {
            Regroup();
        }
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in replicate order. Replicate
    /// <c>r</c> costs its missing observations, <c>max(0, n - valid(r))</c>, plus 1 fold; it stops
    /// after the last replicate that fits within <paramref name="maxItems"/> and does no work for
    /// a replicate that does not fit. Writes a checkpoint every 1 000 replicates. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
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
        var m = Parameters.FamilySize;
        for (var r = _ready; r < stop; r++)
        {
            EnsureCapacity(r, n);
            FillPrefix(r, n);

            // Item 8: W_r, the flag, folded into the prefixes, the families and the histogram.
            var w = _rootN * _prefixMean[r][n - 1];
            var rejected = Rejects(w);
            _w[r] = w;
            _rejected[r] = rejected;
            _rejectedPrefix[r + 1] = _rejectedPrefix[r] + (rejected ? 1 : 0);
            if ((r + 1) % m == 0)
            {
                WriteBlock((r + 1) / m - 1, m);
            }

            _histogram.Add(w);
            ItemsComputed += 1;
            if ((r + 1) % CheckpointInterval == 0)
            {
                _checkpoints[(r + 1) / CheckpointInterval] = _histogram.Copy();
            }
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>The z test of replicate <paramref name="replicate"/> (engine v1 LAB05 items 3 and 6).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="replicate"/> is outside <c>0..Replicates-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="replicate"/> is at or above <see cref="Ready"/>.</exception>
    public Lab05Test Test(int replicate)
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

        return TestAt(replicate);
    }

    /// <summary>The share of rejections over replicates <c>0..k-1</c>; equals the snapshot's <see cref="Lab05Snapshot.RejectionRate"/> at prefix <paramref name="k"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is outside <c>1..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public double RunningRejectionRate(int k)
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

        return RejectionRateAt(k);
    }

    /// <summary>
    /// Whether block <paramref name="b"/> - replicates <c>b m .. b m + m - 1</c> - holds at least
    /// one rejection; for a complete block, equal to "some <see cref="Test"/> rejects" over its
    /// replicates.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="b"/> is outside <c>0..R / m - 1</c>, every <c>b</c> when R &lt; m.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="b"/> is at or above <c>Ready / m</c>.</exception>
    public bool FamilyHasRejection(int b)
    {
        var m = Parameters.FamilySize;
        if (b < 0 || b >= Replicates / m)
        {
            throw new ArgumentOutOfRangeException(nameof(b), b, "The block must be 0..Replicates / FamilySize - 1.");
        }

        if (b >= _ready / m)
        {
            throw new InvalidOperationException(
                $"The block {b} is not complete within the ready prefix {_ready}; fill the run first.");
        }

        return _familyPrefix[b + 1] - _familyPrefix[b] == 1;
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB05 item 9): fresh objects the
    /// caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab05Snapshot Snapshot(int progress)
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab05Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab05Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab05Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The theory of valid parameters; null or invalid parameters throw as Retarget does.
    private static Lab05Theory TheoryOf(Lab05Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab05.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB05 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return Lab05Theory.Of(parameters);
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress (item 9).
    private Lab05Snapshot Assemble(int progress, int k)
    {
        var m = Parameters.FamilySize;
        var completeBlocks = k / m;
        var familyRejections = _familyPrefix[completeBlocks];
        var familyRate = completeBlocks == 0
            ? Estimate.Undefined(new NeedsAtLeastObservations(m))
            : Estimate.Of((double)familyRejections / completeBlocks);
        var histogram = HistogramAt(k);

        if (k == 0)
        {
            var needsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
            return new Lab05Snapshot(progress, 0, 0, needsOne, 0, 0, familyRate, needsOne, histogram, _theory);
        }

        return new Lab05Snapshot(
            progress,
            k,
            _rejectedPrefix[k],
            Estimate.Of(RejectionRateAt(k)),
            familyRejections,
            completeBlocks,
            familyRate,
            Estimate.Of(TestAt(k - 1).PValue),
            histogram,
            _theory);
    }

    // The rejection rate at prefix k in 1..Ready; the accessor and the snapshot share it.
    private double RejectionRateAt(int k) => (double)_rejectedPrefix[k] / k;

    // Replicate r's test for the current Delta (items 3 and 6); r below Ready.
    private Lab05Test TestAt(int r)
    {
        var z = _w[r] + _delta;
        return new Lab05Test(r, z, 2 * Normal.Cdf(-Math.Abs(z)), _rejected[r]);
    }

    // The rejection flag, strict (item 6): Fill and the recount evaluate this one expression, so a
    // recount equals a new run bit for bit.
    private bool Rejects(double w) => Math.Abs(w + _delta) > _criticalValue;

    // Recomputes the flags of replicates 0..Ready-1 and the rejection prefix 1..Ready for the
    // current Delta and critical value from the stored W; computes no observation and counts no item.
    private void Recount()
    {
        for (var r = 0; r < _ready; r++)
        {
            var rejected = Rejects(_w[r]);
            _rejected[r] = rejected;
            _rejectedPrefix[r + 1] = _rejectedPrefix[r] + (rejected ? 1 : 0);
        }
    }

    // Recomputes the family prefix over blocks 0..Ready / m - 1 from the rejection prefix (item 7).
    private void Regroup()
    {
        var m = Parameters.FamilySize;
        var blocks = _ready / m;
        for (var b = 0; b < blocks; b++)
        {
            WriteBlock(b, m);
        }
    }

    // Block b's family entry from the rejection prefix; entries 0..b must be valid.
    private void WriteBlock(int b, int m) =>
        _familyPrefix[b + 1] = _familyPrefix[b]
            + (_rejectedPrefix[(b + 1) * m] - _rejectedPrefix[b * m] > 0 ? 1 : 0);

    // A fresh histogram of W_0 .. W_(k-1), for k in 0..Ready: a copy of the live one at Ready,
    // else checkpoint floor(k / C) with the remaining replicates folded in order.
    private ContinuousHistogram HistogramAt(int k)
    {
        if (k == _ready)
        {
            return _histogram.Copy();
        }

        var j = k / CheckpointInterval;
        var histogram = _checkpoints[j]!.Copy();
        for (var r = j * CheckpointInterval; r < k; r++)
        {
            histogram.Add(_w[r]);
        }

        return histogram;
    }

    private void EnsureCapacity(int r, int n)
    {
        if (_prefixMean[r].Length >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * _prefixMean[r].Length, MaxObservations));
        var grown = new double[capacity];
        Array.Copy(_prefixMean[r], grown, Math.Min(_valid[r], _prefixMean[r].Length));
        _prefixMean[r] = grown;
    }

    // Draws the uniforms valid(r)..n-1 and computes their prefix entries (item 4): the Welford
    // mean of e_0 .. e_j in the bitwise RunningStatistics form.
    private void FillPrefix(int r, int n)
    {
        var from = _valid[r];
        if (from >= n)
        {
            return;
        }

        var means = _prefixMean[r];
        var mean = from == 0 ? 0.0 : means[from - 1];
        ref var generator = ref _generators[r];
        for (var j = from; j < n; j++)
        {
            var e = Normal.InverseCdf(generator.NextUniform());
            mean += (e - mean) / (j + 1);
            means[j] = mean;
        }

        ObservationsComputed += n - from;
        ItemsComputed += n - from;
        _valid[r] = n;
    }
}
