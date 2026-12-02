using System.Runtime.CompilerServices;
using Kmg.Lumini.Quant.LabEngine.Distributions;

namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB02 run: M sequences of n observations for one set of parameters and one seed, and every
/// sequence's running means (engine v1 LAB02 generation, spec Q-010). Mutable with a single
/// owner: it owns its buffers and reuses them across <see cref="Retarget"/>, <see cref="Fill"/>
/// and <see cref="Update"/>, so a parameter drag allocates no per-item storage; it shares no
/// array out.
/// </summary>
/// <remarks>
/// <para>Observation <c>i</c> of sequence <c>j</c> (both 0-based) is the <c>(i + 1)</c>-th uniform
/// of the generator seeded from item <c>j</c> of the stream <c>("lab02", "obs")</c> (ENG-10,
/// ENG-31); the same uniform serves every distribution and every parameter value. Each sequence
/// keeps its generator state, so appending observations continues its stream.</para>
/// <para>Per sequence the run holds three buffers: the uniforms <c>u</c>, the standardised
/// variates <c>s</c> (Normal <c>Phi^-1(u)</c>, Exponential <c>-ln(1 - u)</c>, Cauchy
/// <c>tan(pi (u - 1/2))</c>; none for Uniform, Binomial and Poisson) and the running means
/// <c>r</c>: Welford's mean update over the standardised values of an affine family (<c>s</c>, or
/// <c>u</c> for Uniform) or over the observations of Binomial and Poisson. A running mean of an
/// affine family is <c>r</c> mapped by the model parameters, so a model change on one rebuilds
/// nothing.</para>
/// <para>The progress unit is the observation index across all sequences (spec Q-010, *Progress
/// contract*): <see cref="Ready"/> is the length of the prefix every current sequence holds for
/// the current inputs. After any sequence of updates the run gives the same values as a new run
/// with the final inputs.</para>
/// </remarks>
public sealed class Lab02Run
{
    // The largest n and M LAB02 allows; the buffers never grow beyond them.
    private const int MaxObservations = 100_000;
    private const int MaxSequences = 50;

    // The undefined readouts, cached as RunningStatistics caches its own (spec Q-010).
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NoMean = Estimate.Undefined(new NoFiniteMean());

    // Per sequence j: its generator, advanced by ref, and its three buffers.
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[MaxSequences];
    private readonly double[][] _uniforms = new double[MaxSequences][];
    private readonly double[][] _standard = new double[MaxSequences][];
    private readonly double[][] _means = new double[MaxSequences][];

    // Per sequence j: the leading entries of each buffer valid for the current inputs. The
    // uniforms drawn equal the generator's outputs used so far. They may exceed n after a shrink:
    // the values stay valid for a regrow. Invariant: means <= standard <= drawn when the
    // distribution has a standard form, means <= drawn otherwise.
    private readonly int[] _drawn = new int[MaxSequences];
    private readonly int[] _standardCount = new int[MaxSequences];
    private readonly int[] _meanCount = new int[MaxSequences];

    // Sequences 0.._retained-1 hold a generator seeded for the current seed; those at or above M
    // are kept for a regrow of M.
    private int _retained;

    private ulong _baseKey;
    private bool _initialised;
    private int _ready;

    private ContinuousDistribution? _continuous;
    private DiscreteDistribution? _discrete;
    private CauchyDistribution? _cauchy;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public Lab02Run(Lab02Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab02Run()
    {
        for (var j = 0; j < MaxSequences; j++)
        {
            _uniforms[j] = [];
            _standard[j] = [];
            _means[j] = [];
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing (spec Q-010, *Progress contract*; Q-011, DEC-54): <see cref="Ready"/>
    /// is 0, no uniform is drawn and no buffer is allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public static Lab02Run Unfilled(Lab02Parameters parameters, Seed seed)
    {
        var run = new Lab02Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab02Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of observations per sequence, <c>n</c>.</summary>
    public int Observations { get; private set; }

    /// <summary>The current number of sequences, M.</summary>
    public int Sequences { get; private set; }

    /// <summary>The largest progress, <see cref="Observations"/>.</summary>
    public int Max => Observations;

    /// <summary>
    /// The number of leading observations every sequence holds for the current inputs, at most
    /// <see cref="Observations"/>: <c>min(n, min over j &lt; M of the valid count of j)</c>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every observation is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Observations;

    // The observations computed into the running-mean buffers so far, across all sequences; the
    // items Fill's cap counts. A test reads it to see what a change rebuilds.
    internal long ItemsComputed { get; private set; }

    // The uniforms drawn from the generators so far, across all sequences. A test reads it to see
    // that a change reuses the uniforms.
    internal long UniformsDrawn { get; private set; }

    // The current distribution, exactly one of the three set; the theory is built from it.
    internal ContinuousDistribution? Continuous => _continuous;

    internal DiscreteDistribution? Discrete => _discrete;

    internal CauchyDistribution? Cauchy => _cauchy;

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public void Update(Lab02Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any observation (engine v1 LAB02 item 7), and sets <see cref="Ready"/> from the
    /// per-sequence valid counts. A seed change resets every sequence; a distribution change, or a
    /// model change on Binomial or Poisson, invalidates the running means of every retained
    /// sequence and keeps the uniforms; a model change on an affine family, a view change and a
    /// size change keep everything. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">An applying parameter value is not valid.</exception>
    public void Retarget(Lab02Parameters parameters, Seed seed)
    {
        // Built before any state changes, so a throw leaves the run as it was.
        var (continuous, discrete, cauchy) = CreateDistribution(parameters);

        if (!_initialised || seed != Seed)
        {
            _baseKey = StreamKey.Base(seed, Lab02.Id, Lab02.StreamName);
            _retained = 0;
        }
        else if (parameters.Distribution != Parameters.Distribution)
        {
            for (var j = 0; j < _retained; j++)
            {
                _standardCount[j] = 0;
                _meanCount[j] = 0;
            }
        }
        else if (IsDiscrete(parameters.Distribution) && !SameDiscreteModel(Parameters, parameters))
        {
            for (var j = 0; j < _retained; j++)
            {
                _meanCount[j] = 0;
            }
        }

        var n = parameters.Observations;
        var m = parameters.Sequences;

        // Growing M seeds generators for the new sequences; a retained one keeps its values.
        for (var j = _retained; j < m; j++)
        {
            _generators[j] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)j));
            _drawn[j] = 0;
            _standardCount[j] = 0;
            _meanCount[j] = 0;
        }

        _retained = Math.Max(_retained, m);

        _continuous = continuous;
        _discrete = discrete;
        _cauchy = cauchy;
        Parameters = parameters;
        Seed = seed;
        Observations = n;
        Sequences = m;
        _initialised = true;

        var ready = n;
        for (var j = 0; j < m; j++)
        {
            ready = Math.Min(ready, _meanCount[j]);
        }

        _ready = ready;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in index order. It computes at most
    /// <paramref name="maxItems"/> observations across all sequences - a sequence already valid
    /// beyond a progress unit costs nothing for it - and stops after the last progress unit it can
    /// complete within that cap. Returns the new <see cref="Ready"/>; a target at or below it
    /// changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Observations);
        if (end <= _ready)
        {
            return _ready;
        }

        // The last unit completable within the cap: unit k costs one item per sequence whose
        // running means stop at or before k.
        var stop = _ready;
        long budget = maxItems;
        while (stop < end)
        {
            var cost = 0;
            for (var j = 0; j < Sequences; j++)
            {
                if (_meanCount[j] <= stop)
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

        // Each sequence resumes from its own counts, which may already reach past stop. The buffers
        // grow here, not in Retarget, so a run that has computed nothing holds no per-item storage.
        for (var j = 0; j < Sequences; j++)
        {
            EnsureCapacity(j, Observations);
            FillUniforms(j, stop);
            FillStandard(j, stop);
            FillMeans(j, stop);
        }

        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// The observation <c>X_(j,i)</c> of sequence <paramref name="sequence"/> at index
    /// <paramref name="i"/>, computed from the stored uniform and standardised variate in O(1), or
    /// one inverse-CDF lookup for Binomial and Poisson.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sequence"/> is outside <c>0..Sequences-1</c>, or <paramref name="i"/> outside <c>0..Observations-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="i"/> is at or above <see cref="Ready"/>.</exception>
    public double Observation(int sequence, int i)
    {
        EnsureSequence(sequence);
        if (i < 0 || i >= Observations)
        {
            throw new ArgumentOutOfRangeException(nameof(i), i, "The index must be 0..Observations-1.");
        }

        if (i >= _ready)
        {
            throw new InvalidOperationException(
                $"The observation {i} is not below the ready prefix {_ready}; fill the run first.");
        }

        var p = Parameters;
        return p.Distribution switch
        {
            Lab02Distribution.Normal => p.Mu + p.Sigma * _standard[sequence][i],
            Lab02Distribution.Uniform => _continuous!.FromUniform(_uniforms[sequence][i]),
            Lab02Distribution.Exponential => _standard[sequence][i] / p.ExponentialRate,
            Lab02Distribution.Cauchy => p.CauchyLocation + p.CauchyScale * _standard[sequence][i],
            _ => _discrete!.FromUniform(_uniforms[sequence][i]),
        };
    }

    /// <summary>
    /// The running mean of sequence <paramref name="sequence"/> over its first
    /// <paramref name="k"/> observations (engine v1 LAB02 item 4): for an affine family the
    /// running mean of the standardised values mapped by the model parameters, for Binomial and
    /// Poisson the running mean of the observations.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sequence"/> is outside <c>0..Sequences-1</c>, or <paramref name="k"/> outside <c>1..Observations</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="k"/> is above <see cref="Ready"/>.</exception>
    public double RunningMean(int sequence, int k)
    {
        EnsureSequence(sequence);
        if (k < 1 || k > Observations)
        {
            throw new ArgumentOutOfRangeException(nameof(k), k, "The count must be 1..Observations.");
        }

        if (k > _ready)
        {
            throw new InvalidOperationException(
                $"The count {k} is above the ready prefix {_ready}; fill the run first.");
        }

        return MeanAt(sequence, k);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB02 item 6), computed in O(M) from
    /// the stored running means: fresh lists and estimates the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Observations</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab02Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Observations)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Observations.");
        }

        if (progress > _ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_ready}; fill the run first.");
        }

        return Assemble(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling (spec
    /// Q-009, DEC-44): every value at <c>min(progress, Ready)</c>, with <see cref="Lab02Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab02Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab02Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _ready));
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress.
    private Lab02Snapshot Assemble(int progress, int k)
    {
        var m = Sequences;
        var means = new Estimate[m];
        var errors = new Estimate[m];
        var theory = Lab02Theory.Of(_continuous, _discrete);

        if (k == 0)
        {
            Array.Fill(means, NeedsOne);
            var undefined = _cauchy is not null ? NoMean : NeedsOne;
            Array.Fill(errors, undefined);
            return new Lab02Snapshot(
                progress, k, Array.AsReadOnly(means), Array.AsReadOnly(errors), undefined, undefined, undefined, theory);
        }

        for (var j = 0; j < m; j++)
        {
            means[j] = Estimate.Of(MeanAt(j, k));
        }

        if (_cauchy is not null)
        {
            Array.Fill(errors, NoMean);
            return new Lab02Snapshot(
                progress, k, Array.AsReadOnly(means), Array.AsReadOnly(errors), NoMean, NoMean, NoMean, theory);
        }

        var expected = theory.Mean.Value;
        var standardError = theory.StandardDeviation.Value / Math.Sqrt(k);
        var halfWidth = Lab02.BandZ * standardError;
        var inside = 0;
        for (var j = 0; j < m; j++)
        {
            var error = Math.Abs(means[j].Value - expected);
            errors[j] = Estimate.Of(error);
            if (error <= halfWidth)
            {
                inside += 1;
            }
        }

        return new Lab02Snapshot(
            progress,
            k,
            Array.AsReadOnly(means),
            Array.AsReadOnly(errors),
            Estimate.Of(standardError),
            Estimate.Of(halfWidth),
            Estimate.Of((double)inside / m),
            theory);
    }

    // RunningMean without its argument checks: sequence in 0..M-1, k in 1..Ready.
    private double MeanAt(int sequence, int k)
    {
        var r = _means[sequence][k - 1];
        var p = Parameters;
        return p.Distribution switch
        {
            Lab02Distribution.Normal => p.Mu + p.Sigma * r,
            Lab02Distribution.Uniform => p.A + (p.B - p.A) * r,
            Lab02Distribution.Exponential => r / p.ExponentialRate,
            Lab02Distribution.Cauchy => p.CauchyLocation + p.CauchyScale * r,
            _ => r,
        };
    }

    private void EnsureSequence(int sequence)
    {
        if (sequence < 0 || sequence >= Sequences)
        {
            throw new ArgumentOutOfRangeException(nameof(sequence), sequence, "The sequence must be 0..Sequences-1.");
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double NormalStandard(double u) => Normal.InverseCdf(u);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double ExponentialStandard(double u) => -Math.Log(1.0 - u);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double CauchyStandard(double u) => Math.Tan(Math.PI * (u - 0.5));

    private static bool IsDiscrete(Lab02Distribution distribution) =>
        distribution is Lab02Distribution.Binomial or Lab02Distribution.Poisson;

    // True when both parameter sets give the same Binomial or Poisson observations for the same
    // uniforms; the distribution is the same.
    private static bool SameDiscreteModel(Lab02Parameters current, Lab02Parameters next) =>
        next.Distribution switch
        {
            Lab02Distribution.Binomial => current.Trials == next.Trials && current.Probability.Equals(next.Probability),
            Lab02Distribution.Poisson => current.PoissonRate.Equals(next.PoissonRate),
            _ => true,
        };

    // The catalogue distribution of valid parameters, exactly one of the three set; null or
    // invalid parameters throw as Retarget does.
    internal static (ContinuousDistribution? Continuous, DiscreteDistribution? Discrete, CauchyDistribution? Cauchy)
        CreateDistribution(Lab02Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab02.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB02 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        return CreateValidDistribution(parameters);
    }

    private static (ContinuousDistribution? Continuous, DiscreteDistribution? Discrete, CauchyDistribution? Cauchy)
        CreateValidDistribution(Lab02Parameters p) =>
        p.Distribution switch
        {
            Lab02Distribution.Normal => (new NormalDistribution(p.Mu, p.Sigma), null, null),
            Lab02Distribution.Uniform => (new UniformDistribution(p.A, p.B), null, null),
            Lab02Distribution.Exponential => (new ExponentialDistribution(p.ExponentialRate), null, null),
            Lab02Distribution.Binomial => (null, new BinomialDistribution(p.Trials, p.Probability), null),
            Lab02Distribution.Poisson => (null, new PoissonDistribution(p.PoissonRate), null),
            Lab02Distribution.Cauchy => (null, null, new CauchyDistribution(p.CauchyLocation, p.CauchyScale)),
            _ => throw new ArgumentOutOfRangeException(nameof(p), p.Distribution, "Unknown distribution."),
        };

    private void EnsureCapacity(int j, int n)
    {
        if (_uniforms[j].Length >= n)
        {
            return;
        }

        var capacity = Math.Max(n, Math.Min(2 * _uniforms[j].Length, MaxObservations));
        _uniforms[j] = Grow(_uniforms[j], capacity, _drawn[j]);
        _standard[j] = Grow(_standard[j], capacity, _standardCount[j]);
        _means[j] = Grow(_means[j], capacity, _meanCount[j]);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    private void FillUniforms(int j, int n)
    {
        var drawn = _drawn[j];
        if (drawn >= n)
        {
            return;
        }

        var u = _uniforms[j];
        ref var generator = ref _generators[j];
        for (var i = drawn; i < n; i++)
        {
            u[i] = generator.NextUniform();
        }

        UniformsDrawn += n - drawn;
        _drawn[j] = n;
    }

    private void FillStandard(int j, int n)
    {
        var from = _standardCount[j];
        if (from >= n)
        {
            return;
        }

        var u = _uniforms[j];
        var s = _standard[j];
        switch (Parameters.Distribution)
        {
            case Lab02Distribution.Normal:
                for (var i = from; i < n; i++)
                {
                    s[i] = NormalStandard(u[i]);
                }

                break;
            case Lab02Distribution.Exponential:
                for (var i = from; i < n; i++)
                {
                    s[i] = ExponentialStandard(u[i]);
                }

                break;
            case Lab02Distribution.Cauchy:
                for (var i = from; i < n; i++)
                {
                    s[i] = CauchyStandard(u[i]);
                }

                break;
            default:
                return;
        }

        _standardCount[j] = n;
    }

    // Welford's mean update, mean += (x - mean) / k, in index order: bitwise
    // RunningStatistics.Mean over the same values.
    private void FillMeans(int j, int n)
    {
        var from = _meanCount[j];
        if (from >= n)
        {
            return;
        }

        var r = _means[j];
        var mean = from == 0 ? 0.0 : r[from - 1];
        switch (Parameters.Distribution)
        {
            case Lab02Distribution.Normal or Lab02Distribution.Exponential or Lab02Distribution.Cauchy:
                var s = _standard[j];
                for (var i = from; i < n; i++)
                {
                    mean += (s[i] - mean) / (i + 1);
                    r[i] = mean;
                }

                break;
            case Lab02Distribution.Uniform:
                var u = _uniforms[j];
                for (var i = from; i < n; i++)
                {
                    mean += (u[i] - mean) / (i + 1);
                    r[i] = mean;
                }

                break;
            default:
                var uniforms = _uniforms[j];
                var discrete = _discrete!;
                for (var i = from; i < n; i++)
                {
                    double x = discrete.FromUniform(uniforms[i]);
                    mean += (x - mean) / (i + 1);
                    r[i] = mean;
                }

                break;
        }

        ItemsComputed += n - from;
        _meanCount[j] = n;
    }
}
