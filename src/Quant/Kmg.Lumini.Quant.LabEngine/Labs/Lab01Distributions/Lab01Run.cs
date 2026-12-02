using System.Runtime.CompilerServices;
using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB01 run: the observations for one set of parameters and one seed, and the snapshot at
/// any progress (engine v1 LAB01 generation, spec Q-005). Mutable with a single owner: it owns
/// its buffers and reuses them across <see cref="Update"/> calls, so a parameter drag allocates
/// no per-item storage; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Observation <c>i</c> uses one base uniform, the first output of the stream
/// <c>("lab01", "obs", i)</c> (ENG-10, ENG-31); the same uniform serves every distribution and
/// every parameter value. The standardised variates <c>z_i = Phi^-1(U_i)</c> and
/// <c>e_i = -ln(1 - U_i)</c> are cached per seed and size, so a Normal or Exponential model
/// change is one multiply-add or one division per item; the caches change no value.</para>
/// <para>An update keeps every cached value its new inputs still determine: a seed change draws
/// new base uniforms, a size change appends or drops items at the end (ENG-13), a distribution
/// change rebuilds the standardised variates from the same uniforms (ENG-15), and a model or view
/// change draws no new uniforms (ENG-12). After any sequence of updates the run gives the same
/// snapshots as a new run with the final inputs.</para>
/// <para>A run fills in slices (spec Q-009): <see cref="Retarget"/> moves the inputs without
/// computing, <see cref="Fill"/> extends the ready prefix in index order and folds each item into
/// the run's two accumulators - the statistics (the running statistics and the range counts) and
/// the bins (the histogram) - writing a checkpoint of each every 1 000 items, and
/// <see cref="Snapshot"/> starts each accumulator from itself or from its nearest checkpoint below
/// and adds at most 999 items. A bin count change refolds only the bins. Items are added in index
/// order to exact copies, so every value is the one a full refold from 0 gives.</para>
/// </remarks>
public sealed class Lab01Run
{
    // The largest sample size LAB01 allows; the buffers never grow beyond it.
    private const int MaxSampleSize = 100_000;

    // Each accumulator is copied into a checkpoint every this many items (spec Q-009, rule 3).
    private const int CheckpointInterval = 1_000;

    private const int CheckpointSlots = MaxSampleSize / CheckpointInterval + 1;

    // Statistics checkpoint j holds the statistics accumulator after j * CheckpointInterval items;
    // it is valid while j * CheckpointInterval <= StatisticsReady. Bins checkpoint j likewise,
    // valid while j * CheckpointInterval <= Ready. Each is rewritten whenever Fill passes that
    // count again.
    private readonly RunningStatistics?[] _statisticsCheckpoints = new RunningStatistics?[CheckpointSlots];
    private readonly RangeTally[] _rangeCheckpoints = new RangeTally[CheckpointSlots];
    private readonly ContinuousHistogram?[] _continuousCheckpoints = new ContinuousHistogram?[CheckpointSlots];
    private readonly DiscreteHistogram?[] _discreteCheckpoints = new DiscreteHistogram?[CheckpointSlots];

    // The scratch buffer Provisional computes the sample strip into, reused across calls.
    private readonly double[] _recentScratch = new double[Lab01.RecentCount];

    private double[] _uniforms = [];
    private double[] _standard = [];
    private double[] _observations = [];

    // The number of leading entries of each buffer that are valid for the current inputs. They
    // may exceed the sample size after a shrink: the dropped items stay valid for a regrow.
    private int _uniformCount;
    private int _standardCount;
    private int _observationCount;

    private StandardForm _standardForm;
    private ulong _baseKey;
    private bool _initialised;

    private ContinuousDistribution? _continuous;
    private DiscreteDistribution? _discrete;
    private Lab01Theory _theory = null!;

    // The statistics accumulator: X_0 .. X_(StatisticsReady-1) folded in index order.
    private RunningStatistics _statistics = new();
    private RangeTally _range;
    private int _statisticsReady;

    // The bins accumulator: X_0 .. X_(Ready-1) folded in index order. Exactly one histogram is
    // set, matching the distribution kind.
    private ContinuousHistogram? _continuousBins;
    private DiscreteHistogram? _discreteBins;
    private int _ready;

    /// <summary>Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public Lab01Run(Lab01Parameters parameters, Seed seed)
    {
        Parameters = null!;
        Update(parameters, seed);
    }

    private enum StandardForm
    {
        None,
        Normal,
        Exponential,
    }

    /// <summary>The current parameters.</summary>
    public Lab01Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current sample size <c>n</c>.</summary>
    public int SampleSize { get; private set; }

    /// <summary>
    /// The number of leading observations computed and folded into both accumulators, at most
    /// <see cref="SampleSize"/>; <see cref="Snapshot"/> accepts any progress up to it.
    /// </summary>
    public int Ready => _ready;

    /// <summary>
    /// The number of leading observations folded into the statistics accumulator: at least
    /// <see cref="Ready"/>, and above it only while a bin count change refolds the bins.
    /// </summary>
    public int StatisticsReady => _statisticsReady;

    /// <summary>The largest progress, <see cref="SampleSize"/>.</summary>
    public int Max => SampleSize;

    /// <summary><c>true</c> when every observation is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == SampleSize;

    // The number of items added to any accumulator so far, by Fill, Snapshot and Provisional
    // alike; one pass over an item counts once, whether it goes into one accumulator or both. A
    // test reads it to see that a snapshot at Ready adds nothing.
    internal long ItemsFolded { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/>, reusing
    /// every buffered value the new inputs still determine (engine v1 LAB01 item 6), and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public void Update(Lab01Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any observation. A seed, model or distribution change empties the run
    /// (<see cref="Ready"/> and <see cref="StatisticsReady"/> 0); a bin count change keeps the
    /// observations and the statistics and folds only the bins again on the next
    /// <see cref="Fill"/> (<see cref="Ready"/> 0, <see cref="StatisticsReady"/> kept); a size
    /// change keeps everything below the new size; a view change keeps everything. Nothing
    /// changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value, or a bin edge, is not valid.</exception>
    public void Retarget(Lab01Parameters parameters, Seed seed)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab01.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB01 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        // Built before any state changes, so a throw leaves the run as it was.
        var (continuous, discrete) = CreateDistribution(parameters);

        var newSeed = !_initialised || seed != Seed;
        var newModel = !_initialised || !SameModel(Parameters, parameters);
        var resetAll = newSeed || newModel;
        var newBins = !resetAll && continuous is not null && Parameters.Bins != parameters.Bins;

        // The empty bins accumulator is built before any state changes too: its edges may throw.
        ContinuousHistogram? emptyContinuous = null;
        DiscreteHistogram? emptyDiscrete = null;
        if (resetAll || newBins)
        {
            (emptyContinuous, emptyDiscrete) = EmptyHistogram(continuous, discrete, parameters.Bins);
        }

        if (newSeed)
        {
            _baseKey = StreamKey.Base(seed, Lab01.Id, Lab01.StreamName);
            _uniformCount = 0;
            _standardCount = 0;
            _observationCount = 0;
        }

        var form = FormOf(parameters.Distribution);
        if (form != _standardForm)
        {
            _standardForm = form;
            _standardCount = 0;
        }

        if (newModel)
        {
            _observationCount = 0;
        }

        var n = parameters.SampleSize;
        EnsureCapacity(n);

        _continuous = continuous;
        _discrete = discrete;
        _theory = continuous is not null
            ? new Lab01Theory(
                continuous.Mean,
                continuous.Variance,
                continuous.BelowRangeProbability,
                continuous.AboveRangeProbability,
                continuous,
                null)
            : new Lab01Theory(
                discrete!.Mean,
                discrete.Variance,
                discrete.BelowRangeProbability,
                discrete.AboveRangeProbability,
                null,
                discrete);

        Parameters = parameters;
        Seed = seed;
        SampleSize = n;
        _initialised = true;

        if (resetAll)
        {
            // Every checkpoint above 0 is invalid at 0 items; checkpoint 0 is the empty state.
            _statistics = new RunningStatistics();
            _range = RangeTally.Over(continuous, discrete);
            _statisticsReady = 0;
            WriteStatisticsCheckpoint(0);
        }

        if (resetAll || newBins)
        {
            // A bin count change keeps the statistics and their checkpoints: the range does not
            // depend on the bins (ENG-52, DEC-29).
            _continuousBins = emptyContinuous;
            _discreteBins = emptyDiscrete;
            _ready = 0;
            WriteBinsCheckpoint(0);
        }

        if (_statisticsReady > n)
        {
            // A shrink keeps everything below the new size: each accumulator steps back to n from
            // its own checkpoint below it, over observations that stay valid.
            var state = StateAt(Math.Min(_ready, n), n);
            _statistics = state.Statistics;
            _range = state.Range;
            _continuousBins = state.Continuous;
            _discreteBins = state.Discrete;
            _statisticsReady = n;
            _ready = Math.Min(_ready, n);
        }
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> by at most
    /// <paramref name="maxItems"/> items, in index order, writing a checkpoint every 1 000 items.
    /// While the bins lag the statistics after a bin count change it first folds the kept
    /// observations into the bins, up to <see cref="StatisticsReady"/>, with no observation
    /// computed; then it computes new items and folds each into both accumulators. Both kinds of
    /// item count against <paramref name="maxItems"/>. Returns the new <see cref="Ready"/>; a
    /// target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, SampleSize);
        long budget = maxItems;

        // Refold: the bins catch up with the statistics over observations already computed.
        if (_ready < _statisticsReady)
        {
            var refoldEnd = (int)Math.Min(Math.Min(end, _statisticsReady), _ready + budget);
            for (var i = _ready; i < refoldEnd; i++)
            {
                FoldBins(_continuousBins, _discreteBins, _observations[i]);
                ItemsFolded += 1;
                if ((i + 1) % CheckpointInterval == 0)
                {
                    WriteBinsCheckpoint((i + 1) / CheckpointInterval);
                }
            }

            if (refoldEnd > _ready)
            {
                budget -= refoldEnd - _ready;
                _ready = refoldEnd;
            }
        }

        if (_ready < _statisticsReady)
        {
            return _ready;
        }

        // Extend: new items into both accumulators.
        var extendEnd = (int)Math.Min(end, _ready + budget);
        if (extendEnd <= _ready)
        {
            return _ready;
        }

        // The buffers resume from their own counts, which may already reach past extendEnd.
        FillUniforms(extendEnd);
        FillStandard(extendEnd);
        FillObservations(extendEnd);

        for (var i = _ready; i < extendEnd; i++)
        {
            var x = _observations[i];
            FoldBins(_continuousBins, _discreteBins, x);
            FoldStatistics(_statistics, ref _range, x);
            ItemsFolded += 1;
            if ((i + 1) % CheckpointInterval == 0)
            {
                var j = (i + 1) / CheckpointInterval;
                WriteBinsCheckpoint(j);
                WriteStatisticsCheckpoint(j);
            }
        }

        _ready = extendEnd;
        _statisticsReady = extendEnd;
        return _ready;
    }

    /// <summary>The observation <c>X_i</c>, for <c>i</c> in <c>0..SampleSize-1</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="i"/> is outside <c>0..SampleSize-1</c>.</exception>
    public double Observation(int i)
    {
        if (i < 0 || i >= SampleSize)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, "The index must be 0..SampleSize-1.");
        }

        return _observations[i];
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB01 item 4): fresh histogram and
    /// statistics objects with <c>X_0 .. X_(k-1)</c> added in index order, the theory and the
    /// last <c>min(RecentCount, k)</c> observations, oldest first. Each accumulator starts from
    /// itself when <paramref name="progress"/> is its own ready count, else from its checkpoint
    /// below <paramref name="progress"/>, and adds at most 999 items.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..SampleSize</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab01Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > SampleSize)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..SampleSize.");
        }

        if (progress > _ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_ready}; fill the run first.");
        }

        var state = StateAt(progress, progress);

        var recentCount = Math.Min(Lab01.RecentCount, progress);
        var recent = new double[recentCount];
        Array.Copy(_observations, progress - recentCount, recent, 0, recentCount);

        return Assemble(progress, progress, progress, state, recent);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling (spec
    /// Q-009): the histogram of the first <c>min(progress, Ready)</c> observations - its bins,
    /// below, above and total all at that prefix -, the statistics and the range counts of the
    /// first <c>min(progress, StatisticsReady)</c>, and the exact last
    /// <c>min(RecentCount, progress)</c> observations before <paramref name="progress"/>. Equals
    /// <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>. It
    /// writes none of the run's buffers or accumulators.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab01Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > SampleSize)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        var prefix = Math.Min(progress, _ready);
        var statisticsPrefix = Math.Min(progress, _statisticsReady);
        var state = StateAt(prefix, statisticsPrefix);

        // The strip is exact at progress: the items the buffer holds for the current inputs come
        // from it, the rest are computed into the scratch buffer, never into the run's buffers.
        var recentCount = Math.Min(Lab01.RecentCount, progress);
        var first = progress - recentCount;
        for (var i = 0; i < recentCount; i++)
        {
            _recentScratch[i] = ObservationAt(first + i);
        }

        var recent = new double[recentCount];
        Array.Copy(_recentScratch, recent, recentCount);

        return Assemble(progress, prefix, statisticsPrefix, state, recent);
    }

    private Lab01Snapshot Assemble(int progress, int prefix, int statisticsPrefix, AccumulatorState state, double[] recent) =>
        new(
            progress,
            prefix,
            statisticsPrefix,
            state.Continuous,
            state.Discrete,
            state.Statistics,
            new Lab01RangeCounts(state.Range.Below, state.Range.Above, state.Range.Total),
            _theory,
            Array.AsReadOnly(recent));

    private static (ContinuousHistogram? Continuous, DiscreteHistogram? Discrete) EmptyHistogram(
        ContinuousDistribution? continuous, DiscreteDistribution? discrete, int bins)
    {
        if (continuous is not null)
        {
            var (lower, upper) = continuous.BinRange;
            return (new ContinuousHistogram(lower, upper, bins), null);
        }

        var (low, high) = discrete!.DisplayRange;
        return (null, new DiscreteHistogram(low, high));
    }

    // Fresh copies of the bins accumulator after X_0 .. X_(binsK-1), for binsK in 0..Ready, and
    // of the statistics accumulator after X_0 .. X_(statisticsK-1), for statisticsK in
    // 0..StatisticsReady. Each starts from itself at its own ready count, else from its
    // checkpoint floor(k / C); the remaining items are added in one pass in index order.
    private AccumulatorState StateAt(int binsK, int statisticsK)
    {
        int binsFrom;
        ContinuousHistogram? continuous;
        DiscreteHistogram? discrete;
        if (binsK == _ready)
        {
            binsFrom = binsK;
            continuous = _continuousBins?.Copy();
            discrete = _discreteBins?.Copy();
        }
        else
        {
            var j = binsK / CheckpointInterval;
            binsFrom = j * CheckpointInterval;
            continuous = _continuousCheckpoints[j]?.Copy();
            discrete = _discreteCheckpoints[j]?.Copy();
        }

        int statisticsFrom;
        RunningStatistics statistics;
        RangeTally range;
        if (statisticsK == _statisticsReady)
        {
            statisticsFrom = statisticsK;
            statistics = _statistics.Copy();
            range = _range;
        }
        else
        {
            var j = statisticsK / CheckpointInterval;
            statisticsFrom = j * CheckpointInterval;
            statistics = _statisticsCheckpoints[j]!.Copy();
            range = _rangeCheckpoints[j];
        }

        var from = Math.Min(binsFrom, statisticsFrom);
        var to = Math.Max(binsK, statisticsK);
        for (var i = from; i < to; i++)
        {
            var intoBins = i >= binsFrom && i < binsK;
            var intoStatistics = i >= statisticsFrom && i < statisticsK;
            if (!intoBins && !intoStatistics)
            {
                continue;
            }

            var x = _observations[i];
            if (intoBins)
            {
                FoldBins(continuous, discrete, x);
            }

            if (intoStatistics)
            {
                FoldStatistics(statistics, ref range, x);
            }

            ItemsFolded += 1;
        }

        return new AccumulatorState(statistics, range, continuous, discrete);
    }

    // Adds one observation to a bins accumulator (engine v1 adds to the histogram first).
    private static void FoldBins(ContinuousHistogram? continuous, DiscreteHistogram? discrete, double x)
    {
        if (continuous is not null)
        {
            continuous.Add(x);
        }
        else
        {
            discrete!.Add((int)x);
        }
    }

    // Adds one observation to a statistics accumulator.
    private static void FoldStatistics(RunningStatistics statistics, ref RangeTally range, double x)
    {
        range.Add(x);
        statistics.Add(x);
    }

    private void WriteStatisticsCheckpoint(int j)
    {
        _statisticsCheckpoints[j] = _statistics.Copy();
        _rangeCheckpoints[j] = _range;
    }

    private void WriteBinsCheckpoint(int j)
    {
        _continuousCheckpoints[j] = _continuousBins?.Copy();
        _discreteCheckpoints[j] = _discreteBins?.Copy();
    }

    // X_i for the current inputs without writing any buffer: the buffered value where the buffer
    // holds one, else computed from the cached or drawn uniform and the cached or computed
    // standard variate, through the same per-item steps as the fill loops, so it is bit-identical.
    private double ObservationAt(int i)
    {
        if (i < _observationCount)
        {
            return _observations[i];
        }

        var u = i < _uniformCount ? _uniforms[i] : DrawUniform(_baseKey, i);
        var p = Parameters;
        switch (p.Distribution)
        {
            case Lab01Distribution.Normal:
                return NormalObservation(p, i < _standardCount ? _standard[i] : NormalStandard(u));
            case Lab01Distribution.Exponential:
                return ExponentialObservation(p, i < _standardCount ? _standard[i] : ExponentialStandard(u));
            case Lab01Distribution.Uniform:
                return _continuous!.FromUniform(u);
            default:
                return _discrete!.FromUniform(u);
        }
    }

    // The per-item steps of an observation, shared by the fill loops and ObservationAt.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double DrawUniform(ulong baseKey, int i) =>
        new Xoshiro256StarStar(StreamKey.Item(baseKey, (ulong)i)).NextUniform();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double NormalStandard(double u) => Normal.InverseCdf(u);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double ExponentialStandard(double u) => -Math.Log(1.0 - u);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double NormalObservation(Lab01Parameters p, double z) => p.Mu + p.Sigma * z;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double ExponentialObservation(Lab01Parameters p, double e) => e / p.ExponentialRate;

    private static (ContinuousDistribution? Continuous, DiscreteDistribution? Discrete) CreateDistribution(
        Lab01Parameters p) =>
        p.Distribution switch
        {
            Lab01Distribution.Normal => (new NormalDistribution(p.Mu, p.Sigma), null),
            Lab01Distribution.Uniform => (new UniformDistribution(p.A, p.B), null),
            Lab01Distribution.Exponential => (new ExponentialDistribution(p.ExponentialRate), null),
            Lab01Distribution.Binomial => (null, new BinomialDistribution(p.Trials, p.Probability)),
            Lab01Distribution.Poisson => (null, new PoissonDistribution(p.PoissonRate)),
            _ => throw new ArgumentOutOfRangeException(nameof(p), p.Distribution, "Unknown distribution."),
        };

    private static StandardForm FormOf(Lab01Distribution distribution) =>
        distribution switch
        {
            Lab01Distribution.Normal => StandardForm.Normal,
            Lab01Distribution.Exponential => StandardForm.Exponential,
            _ => StandardForm.None,
        };

    // True when both parameter sets give the same observations for the same uniforms.
    private static bool SameModel(Lab01Parameters current, Lab01Parameters next)
    {
        if (current.Distribution != next.Distribution)
        {
            return false;
        }

        return next.Distribution switch
        {
            Lab01Distribution.Normal => current.Mu.Equals(next.Mu) && current.Sigma.Equals(next.Sigma),
            Lab01Distribution.Uniform => current.A.Equals(next.A) && current.B.Equals(next.B),
            Lab01Distribution.Exponential => current.ExponentialRate.Equals(next.ExponentialRate),
            Lab01Distribution.Binomial => current.Trials == next.Trials && current.Probability.Equals(next.Probability),
            Lab01Distribution.Poisson => current.PoissonRate.Equals(next.PoissonRate),
            _ => false,
        };
    }

    private void EnsureCapacity(int n)
    {
        if (_uniforms.Length >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * _uniforms.Length, MaxSampleSize));
        _uniforms = Grow(_uniforms, capacity, _uniformCount);
        _standard = Grow(_standard, capacity, _standardCount);
        _observations = Grow(_observations, capacity, _observationCount);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    private void FillUniforms(int n)
    {
        for (var i = _uniformCount; i < n; i++)
        {
            _uniforms[i] = DrawUniform(_baseKey, i);
        }

        _uniformCount = Math.Max(_uniformCount, n);
    }

    private void FillStandard(int n)
    {
        switch (_standardForm)
        {
            case StandardForm.Normal:
                for (var i = _standardCount; i < n; i++)
                {
                    _standard[i] = NormalStandard(_uniforms[i]);
                }

                break;
            case StandardForm.Exponential:
                for (var i = _standardCount; i < n; i++)
                {
                    _standard[i] = ExponentialStandard(_uniforms[i]);
                }

                break;
            default:
                return;
        }

        _standardCount = Math.Max(_standardCount, n);
    }

    private void FillObservations(int n)
    {
        var p = Parameters;
        switch (p.Distribution)
        {
            case Lab01Distribution.Normal:
                for (var i = _observationCount; i < n; i++)
                {
                    _observations[i] = NormalObservation(p, _standard[i]);
                }

                break;
            case Lab01Distribution.Exponential:
                for (var i = _observationCount; i < n; i++)
                {
                    _observations[i] = ExponentialObservation(p, _standard[i]);
                }

                break;
            case Lab01Distribution.Uniform:
                for (var i = _observationCount; i < n; i++)
                {
                    _observations[i] = _continuous!.FromUniform(_uniforms[i]);
                }

                break;
            default:
                for (var i = _observationCount; i < n; i++)
                {
                    _observations[i] = _discrete!.FromUniform(_uniforms[i]);
                }

                break;
        }

        _observationCount = Math.Max(_observationCount, n);
    }

    private readonly record struct AccumulatorState(
        RunningStatistics Statistics,
        RangeTally Range,
        ContinuousHistogram? Continuous,
        DiscreteHistogram? Discrete);

    // Below, above and total for the histogram's range, which does not depend on the bin count:
    // the bin range of a continuous distribution, the display range of a discrete one. It
    // classifies a value exactly as the histogram does (a discrete observation is an integer, so
    // comparing it as a double gives the histogram's integer comparison). A value type, so a copy
    // is an assignment.
    private struct RangeTally
    {
        private double _lower;
        private double _upper;

        public long Below { get; private set; }

        public long Above { get; private set; }

        public long Total { get; private set; }

        public static RangeTally Over(ContinuousDistribution? continuous, DiscreteDistribution? discrete)
        {
            if (continuous is not null)
            {
                var (lower, upper) = continuous.BinRange;
                return new RangeTally { _lower = lower, _upper = upper };
            }

            var (low, high) = discrete!.DisplayRange;
            return new RangeTally { _lower = low, _upper = high };
        }

        public void Add(double x)
        {
            if (x < _lower)
            {
                Below += 1;
            }
            else if (x > _upper)
            {
                Above += 1;
            }

            Total += 1;
        }
    }
}
