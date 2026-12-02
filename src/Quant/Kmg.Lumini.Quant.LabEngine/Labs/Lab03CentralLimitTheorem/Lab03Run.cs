using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB03 run: R replicates of n observations for one set of parameters and one seed, each
/// replicate's standardised mean <c>Z_r</c>, and the histogram and moments of Z at any progress
/// (engine v1 LAB03 generation, spec Q-013). Mutable with a single owner: it owns its buffers and
/// reuses them across <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it
/// shares no array out.
/// </summary>
/// <remarks>
/// <para>Observation <c>j</c> of replicate <c>r</c> (both 0-based) is the <c>(j + 1)</c>-th
/// uniform of the generator seeded from item <c>r</c> of the stream <c>("lab03", "obs")</c>
/// (ENG-10, ENG-31); the same uniform serves every distribution and every parameter value. Each
/// replicate keeps its generator state, so growing n continues its stream.</para>
/// <para>Per replicate the run holds two buffers: the uniforms <c>u</c> and the prefix values
/// <c>c</c> - for an affine family (Normal, Uniform, Exponential) Welford's running mean of the
/// standardised values, for Binomial and Poisson the integer prefix sum of the observations. Z is
/// computed from <c>c[n - 1]</c> alone (item 4), so a model change on an affine family changes no
/// Z and rebuilds nothing.</para>
/// <para>The progress unit is the replicate (spec Q-013, *Progress contract*): <see cref="Ready"/>
/// is the number of leading replicates whose Z is folded into the accumulators - a histogram over
/// <see cref="Bins"/> and the running moments - for the current inputs. Both are copied into a
/// checkpoint every 1 000 replicates, and a snapshot starts from the live accumulators or from the
/// checkpoint below and folds at most 999 replicates in order, so every value equals a refold
/// from 0. After any sequence of updates the run gives the same values as a new run with the final
/// inputs.</para>
/// </remarks>
public sealed class Lab03Run
{
    // The largest n and R LAB03 allows; the buffers never grow beyond them.
    private const int MaxObservations = 500;
    private const int MaxReplicates = 20_000;

    // The accumulators are copied into a checkpoint every this many replicates.
    private const int CheckpointInterval = 1_000;

    private const int CheckpointSlots = MaxReplicates / CheckpointInterval + 1;

    // Per replicate r: its generator, advanced by ref, its uniforms and its prefix values.
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxReplicates];
    private readonly double[][] _uniforms = new double[MaxReplicates][];
    private readonly double[][] _prefix = new double[MaxReplicates][];

    // Per replicate r: the uniforms drawn (the generator's outputs used so far) and the leading
    // prefix values valid for the current inputs. Either may exceed n after a shrink: the values
    // stay valid for a regrow. Invariant: prefix count <= drawn.
    private readonly int[] _drawn = new int[MaxReplicates];
    private readonly int[] _prefixCount = new int[MaxReplicates];

    // Checkpoint j holds the accumulators after j * CheckpointInterval replicates; it is valid
    // while j * CheckpointInterval <= Ready and rewritten whenever Fill passes that count again.
    private readonly ContinuousHistogram?[] _histogramCheckpoints = new ContinuousHistogram?[CheckpointSlots];
    private readonly RunningMoments?[] _momentsCheckpoints = new RunningMoments?[CheckpointSlots];

    // Replicates 0.._retained-1 hold a generator seeded for the current seed; those at or above R
    // are kept for a regrow of R.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    private ContinuousDistribution? _continuous;
    private DiscreteDistribution? _discrete;
    private Lab03Theory _theory = null!;

    // Z_r from c = c[n - 1]: affine (rootN * (c - m0)) / d0, discrete (c - nMu) / scale.
    private double _rootN;
    private double _standardMean;
    private double _standardDeviation;
    private double _nMu;
    private double _scale;

    // The accumulators: Z_0 .. Z_(Ready-1) folded in replicate order.
    private ContinuousHistogram _histogram = null!;
    private RunningMoments _moments = null!;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public Lab03Run(Lab03Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab03Run()
    {
        for (var r = 0; r < MaxReplicates; r++)
        {
            _uniforms[r] = [];
            _prefix[r] = [];
        }

        Parameters = null!;
        Bins = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no uniform is drawn and no replicate buffer
    /// is allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public static Lab03Run Unfilled(Lab03Parameters parameters, Seed seed)
    {
        var run = new Lab03Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab03Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of observations per replicate, <c>n</c>.</summary>
    public int Observations { get; private set; }

    /// <summary>The current number of replicates, R.</summary>
    public int Replicates { get; private set; }

    /// <summary>The bins of the Z histogram for the current parameters.</summary>
    public Lab03Bins Bins { get; private set; }

    /// <summary>The largest progress, <see cref="Replicates"/>.</summary>
    public int Max => Replicates;

    /// <summary>
    /// The number of leading replicates whose Z is folded into the accumulators for the current
    /// inputs, at most <see cref="Replicates"/>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every replicate is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Replicates;

    // The items Fill's cap counts so far: every prefix value computed plus one fold per replicate.
    internal long ItemsComputed { get; private set; }

    // The prefix values (observations) computed so far, across all replicates. A test reads it to
    // see what a change rebuilds.
    internal long ObservationsComputed { get; private set; }

    // The uniforms drawn from the generators so far, across all replicates. A test reads it to
    // see that a change reuses the uniforms.
    internal long UniformsDrawn { get; private set; }

    // The Z values folded into any accumulator so far, by Fill, Retarget and Snapshot alike.
    internal long ItemsFolded { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public void Update(Lab03Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any observation (engine v1 LAB03 item 9). A seed change resets every replicate; a
    /// distribution change, or a model change on Binomial or Poisson, invalidates every retained
    /// prefix value and keeps the uniforms; an <c>n</c> change keeps the prefix values below the
    /// smaller <c>n</c>. Each of these sets <see cref="Ready"/> to 0. A model change on an affine
    /// family, a view change and an R grow keep <see cref="Ready"/>; an R shrink below it steps
    /// the accumulators back to R from their checkpoint. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public void Retarget(Lab03Parameters parameters, Seed seed)
    {
        // Built before any state changes, so a throw leaves the run as it was.
        var (continuous, discrete) = CreateDistribution(parameters);
        var bins = Lab03Bins.For(parameters);
        var n = parameters.Observations;
        var theory = Lab03Theory.Of(continuous, discrete, n);

        var newSeed = !_initialised || seed != Seed;
        var newDistribution = !newSeed && parameters.Distribution != Parameters.Distribution;
        var newDiscreteModel = !newSeed && !newDistribution
            && IsDiscrete(parameters.Distribution) && !SameDiscreteModel(Parameters, parameters);
        var resetAll = newSeed || newDistribution || newDiscreteModel || n != Observations;

        // The empty histogram is built before any state changes too: its constructor may throw.
        var emptyHistogram = resetAll ? new ContinuousHistogram(bins.Lower, bins.Upper, bins.Count) : null;

        if (newSeed)
        {
            _baseKey = StreamKey.Base(seed, Lab03.Id, Lab03.StreamName);
            _retained = 0;
        }
        else if (newDistribution || newDiscreteModel)
        {
            for (var r = 0; r < _retained; r++)
            {
                _prefixCount[r] = 0;
            }
        }

        var replicates = parameters.Replicates;

        // Growing R seeds generators for the new replicates; a retained one keeps its values.
        for (var r = _retained; r < replicates; r++)
        {
            _generators[r] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)r));
            _drawn[r] = 0;
            _prefixCount[r] = 0;
        }

        _retained = Math.Max(_retained, replicates);

        _continuous = continuous;
        _discrete = discrete;
        _theory = theory;
        Bins = bins;
        Parameters = parameters;
        Seed = seed;
        Observations = n;
        Replicates = replicates;
        _initialised = true;

        _rootN = Math.Sqrt(n);
        (_standardMean, _standardDeviation) = StandardMoments(parameters.Distribution);
        if (discrete is not null)
        {
            _nMu = n * discrete.Mean;
            _scale = Math.Sqrt(discrete.Variance) * Math.Sqrt(n);
        }

        if (resetAll)
        {
            // Every checkpoint above 0 is invalid at 0 replicates; checkpoint 0 is the empty state.
            _histogram = emptyHistogram!;
            _moments = new RunningMoments();
            _ready = 0;
            WriteCheckpoint(0);
        }
        else if (replicates < _ready)
        {
            // An R shrink steps back to R from the checkpoint below it, over Z that stay valid.
            (_histogram, _moments) = StateAt(replicates);
            _ready = replicates;
        }
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in replicate order. Replicate
    /// <c>r</c> costs its missing prefix values, <c>max(0, n - valid(r))</c>, plus 1 fold; it stops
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
            long cost = Math.Max(0, n - _prefixCount[stop]) + 1;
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
            FillUniforms(r, n);
            FillPrefix(r, n);

            var z = ZAt(r);
            _histogram.Add(z);
            _moments.Add(z);
            ItemsComputed += 1;
            ItemsFolded += 1;
            if ((r + 1) % CheckpointInterval == 0)
            {
                WriteCheckpoint((r + 1) / CheckpointInterval);
            }
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// Observation <paramref name="j"/> of replicate <paramref name="replicate"/>: the current
    /// distribution's value for its stored uniform.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="replicate"/> is outside <c>0..Replicates-1</c>, or <paramref name="j"/> outside <c>0..Observations-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="replicate"/> is at or above <see cref="Ready"/>.</exception>
    public double Observation(int replicate, int j)
    {
        EnsureReplicate(replicate);
        if (j < 0 || j >= Observations)
        {
            throw new ArgumentOutOfRangeException(nameof(j), j, "The index must be 0..Observations-1.");
        }

        EnsureReady(replicate);
        var u = _uniforms[replicate][j];
        return _continuous is not null ? _continuous.FromUniform(u) : _discrete!.FromUniform(u);
    }

    /// <summary>The standardised mean <c>Z_r</c> of replicate <paramref name="replicate"/> (engine v1 LAB03 item 4).</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="replicate"/> is outside <c>0..Replicates-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="replicate"/> is at or above <see cref="Ready"/>.</exception>
    public double Z(int replicate)
    {
        EnsureReplicate(replicate);
        EnsureReady(replicate);
        return ZAt(replicate);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB03 item 8): fresh histogram and
    /// moments over the first <paramref name="progress"/> replicates, and the theory.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Replicates</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab03Snapshot Snapshot(int progress)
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab03Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab03Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab03Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The catalogue distribution of valid parameters, exactly one of the two set; null or invalid
    // parameters - a broken constraint or product limit included - throw as Retarget does.
    internal static (ContinuousDistribution? Continuous, DiscreteDistribution? Discrete) CreateDistribution(
        Lab03Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab03.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB03 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return parameters.Distribution switch
        {
            Lab03Distribution.Normal => (new NormalDistribution(parameters.Mu, parameters.Sigma), null),
            Lab03Distribution.Uniform => (new UniformDistribution(parameters.A, parameters.B), null),
            Lab03Distribution.Exponential => (new ExponentialDistribution(parameters.ExponentialRate), null),
            Lab03Distribution.Binomial => (null, new BinomialDistribution(parameters.Trials, parameters.Probability)),
            Lab03Distribution.Poisson => (null, new PoissonDistribution(parameters.PoissonRate)),
            _ => throw new ArgumentOutOfRangeException(
                nameof(parameters), parameters.Distribution, "Unknown LAB03 distribution."),
        };
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress.
    private Lab03Snapshot Assemble(int progress, int k)
    {
        var (histogram, moments) = StateAt(k);
        var z = Lab03Moments.Of(moments);
        var rawMeans = z.Affine(_theory.SourceMean, _theory.MeanStandardError);
        return new Lab03Snapshot(progress, k, Bins, histogram, z, rawMeans, _theory);
    }

    // Fresh copies of the accumulators after Z_0 .. Z_(k-1), for k in 0..Ready: from the live ones
    // at Ready, else from checkpoint floor(k / C) with the remaining replicates folded in order.
    private (ContinuousHistogram Histogram, RunningMoments Moments) StateAt(int k)
    {
        if (k == _ready)
        {
            return (_histogram.Copy(), _moments.Copy());
        }

        var j = k / CheckpointInterval;
        var histogram = _histogramCheckpoints[j]!.Copy();
        var moments = _momentsCheckpoints[j]!.Copy();
        for (var r = j * CheckpointInterval; r < k; r++)
        {
            var z = ZAt(r);
            histogram.Add(z);
            moments.Add(z);
            ItemsFolded += 1;
        }

        return (histogram, moments);
    }

    private void WriteCheckpoint(int j)
    {
        _histogramCheckpoints[j] = _histogram.Copy();
        _momentsCheckpoints[j] = _moments.Copy();
    }

    // Z_r from the replicate's prefix value at n (engine v1 LAB03 item 4); r below Ready.
    private double ZAt(int r)
    {
        var c = _prefix[r][Observations - 1];
        return _discrete is null
            ? _rootN * (c - _standardMean) / _standardDeviation
            : (c - _nMu) / _scale;
    }

    private void EnsureReplicate(int replicate)
    {
        if (replicate < 0 || replicate >= Replicates)
        {
            throw new ArgumentOutOfRangeException(nameof(replicate), replicate, "The replicate must be 0..Replicates-1.");
        }
    }

    private void EnsureReady(int replicate)
    {
        if (replicate >= _ready)
        {
            throw new InvalidOperationException(
                $"The replicate {replicate} is not below the ready prefix {_ready}; fill the run first.");
        }
    }

    // The mean m0 and deviation d0 of an affine family's standardised value s(u) (item 2); unused
    // for Binomial and Poisson.
    private static (double Mean, double Deviation) StandardMoments(Lab03Distribution distribution) =>
        distribution switch
        {
            Lab03Distribution.Normal => (0, 1),
            Lab03Distribution.Uniform => (0.5, Math.Sqrt(1.0 / 12)),
            Lab03Distribution.Exponential => (1, 1),
            _ => (0, 0),
        };

    private static bool IsDiscrete(Lab03Distribution distribution) =>
        distribution is Lab03Distribution.Binomial or Lab03Distribution.Poisson;

    // True when both parameter sets give the same Binomial or Poisson observations for the same
    // uniforms; the distribution is the same.
    private static bool SameDiscreteModel(Lab03Parameters current, Lab03Parameters next) =>
        next.Distribution switch
        {
            Lab03Distribution.Binomial => current.Trials == next.Trials && current.Probability.Equals(next.Probability),
            Lab03Distribution.Poisson => current.PoissonRate.Equals(next.PoissonRate),
            _ => true,
        };

    private void EnsureCapacity(int r, int n)
    {
        if (_uniforms[r].Length >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * _uniforms[r].Length, MaxObservations));
        _uniforms[r] = Grow(_uniforms[r], capacity, _drawn[r]);
        _prefix[r] = Grow(_prefix[r], capacity, _prefixCount[r]);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    private void FillUniforms(int r, int n)
    {
        var drawn = _drawn[r];
        if (drawn >= n)
        {
            return;
        }

        var u = _uniforms[r];
        ref var generator = ref _generators[r];
        for (var j = drawn; j < n; j++)
        {
            u[j] = generator.NextUniform();
        }

        UniformsDrawn += n - drawn;
        _drawn[r] = n;
    }

    // The prefix values c[from..n-1] (item 3): Welford's running mean of the standardised values,
    // mean += (s - mean) / (j + 1), bitwise RunningStatistics.Mean; or the integer prefix sum of
    // the Binomial or Poisson observations, exact in a double.
    private void FillPrefix(int r, int n)
    {
        var from = _prefixCount[r];
        if (from >= n)
        {
            return;
        }

        var u = _uniforms[r];
        var c = _prefix[r];
        var value = from == 0 ? 0.0 : c[from - 1];
        switch (Parameters.Distribution)
        {
            case Lab03Distribution.Normal:
                for (var j = from; j < n; j++)
                {
                    value += (Normal.InverseCdf(u[j]) - value) / (j + 1);
                    c[j] = value;
                }

                break;
            case Lab03Distribution.Uniform:
                for (var j = from; j < n; j++)
                {
                    value += (u[j] - value) / (j + 1);
                    c[j] = value;
                }

                break;
            case Lab03Distribution.Exponential:
                for (var j = from; j < n; j++)
                {
                    value += (-Math.Log(1.0 - u[j]) - value) / (j + 1);
                    c[j] = value;
                }

                break;
            default:
                var discrete = _discrete!;
                for (var j = from; j < n; j++)
                {
                    value += discrete.FromUniform(u[j]);
                    c[j] = value;
                }

                break;
        }

        ObservationsComputed += n - from;
        ItemsComputed += n - from;
        _prefixCount[r] = n;
    }
}
