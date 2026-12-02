namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB13 run: n points' stored variates for one set of parameters and one seed (engine v1 LAB13
/// computation, spec Q-063). Mutable with a single owner: it owns its buffers and reuses them
/// across <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array
/// out.
/// </summary>
/// <remarks>
/// <para>Point <c>i</c> (0-based) uses item <c>i</c> of the stream <c>("lab13", "point")</c> and
/// draws, in this order, <c>Z1</c>, <c>Z2</c>, <c>G1</c>, <c>G2</c>, <c>G3</c> by
/// <c>NextNormal</c> and <c>M</c> by <c>NextUniform</c>, whatever the family (item 1). The run
/// stores <c>Z1</c>, <c>Z2</c>, <c>W = G1^2 + G2^2 + G3^2</c> and <c>M</c> (item 2); every family's
/// pair is a transform of them computed when read, so a model or view change computes nothing and
/// an n change keeps every point. Every buffer grows to the largest n used and never shrinks.</para>
/// <para>A snapshot walks the first <c>k</c> points once (item 4), O(k), with no prefix
/// aggregates. The progress unit is the point, costing 1 item: <see cref="Ready"/> is
/// <c>min(n, valid)</c>. After any sequence of updates the run gives the same values as a new run
/// with the final inputs.</para>
/// </remarks>
public sealed class Lab13Run
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());
    private static readonly Estimate Singular = Estimate.Undefined(new SingularCovariance());

    // Per point i: the stored variates Z1, Z2, W and M (item 2).
    private double[] _z1 = [];
    private double[] _z2 = [];
    private double[] _w = [];
    private double[] _m = [];

    // The point stream's base key for the current seed.
    private ulong _baseKey;

    // The current parameters' transform of the stored variates.
    private Transform _transform;

    // The leading points drawn for the current seed. An n change never lowers it; it may exceed n
    // after a shrink.
    private int _valid;

    private bool _initialised;
    private int _ready;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab13Run(Lab13Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab13Run()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no variate is drawn and no buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab13Run Unfilled(Lab13Parameters parameters, Seed seed)
    {
        var run = new Lab13Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab13Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The largest progress, the number of points n.</summary>
    public int Max { get; private set; }

    /// <summary>The number of leading points drawn for the current inputs: <c>min(n, valid)</c>.</summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every point is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Max;

    // The items computed so far, one per point drawn; the items Fill's cap counts. A test reads it
    // to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab13Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without drawing
    /// any point (item 9), and sets <see cref="Ready"/>. A model or view change computes nothing; a
    /// seed change drops every point; an n change keeps every drawn point. O(1); nothing changes
    /// when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab13Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab13.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB13 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        if (!_initialised || seed != Seed)
        {
            _baseKey = StreamKey.Base(seed, Lab13.Id, Lab13.PointStreamName);
            _valid = 0;
        }

        Parameters = parameters;
        Seed = seed;
        Max = parameters.Points;
        _transform = new Transform(parameters);
        _initialised = true;
        _ready = Math.Min(Max, _valid);
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in point order. Every point costs
    /// 1 item; it stops after <paramref name="maxItems"/> points. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Max);
        if (end <= _ready)
        {
            return _ready;
        }

        var stop = _ready + Math.Min(end - _ready, maxItems);
        if (stop == _ready)
        {
            return _ready;
        }

        // Below n the ready prefix is the valid one, so the points above it are drawn now. The
        // buffers grow here, not in Retarget, so a run that has computed nothing holds no storage.
        if (_z1.Length < Max)
        {
            GrowBuffers(Max);
        }

        for (var i = _ready; i < stop; i++)
        {
            Draw(i);
        }

        ItemsComputed += stop - _ready;
        _valid = stop;
        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// The point's x, <c>sigma_x U</c> of the current family, at <paramref name="point"/>
    /// (0-based). O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..n-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double X(int point)
    {
        CheckPoint(point);
        _transform.Pair(_z1[point], _z2[point], _w[point], _m[point], out var u, out _);
        return Parameters.ScaleX * u;
    }

    /// <summary>
    /// The point's y, <c>sigma_y V</c> of the current family, at <paramref name="point"/>
    /// (0-based). O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..n-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double Y(int point)
    {
        CheckPoint(point);
        _transform.Pair(_z1[point], _z2[point], _w[point], _m[point], out _, out var v);
        return Parameters.ScaleY * v;
    }

    /// <summary>
    /// The independent pair's x, <c>sigma_x Z1</c>, at <paramref name="point"/> (0-based), for every
    /// family. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..n-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double IndependentX(int point)
    {
        CheckPoint(point);
        return Parameters.ScaleX * _z1[point];
    }

    /// <summary>
    /// The independent pair's y, <c>sigma_y Z2</c>, at <paramref name="point"/> (0-based), for every
    /// family. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..n-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double IndependentY(int point)
    {
        CheckPoint(point);
        return Parameters.ScaleY * _z2[point];
    }

    /// <summary>
    /// Whether the point at <paramref name="point"/> (0-based) is in the slice: its shown x, in
    /// standardised units, lies within <see cref="Lab13.SliceHalfWidth"/> of x0 (item 7). O(1), no
    /// allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..n-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public bool InSlice(int point)
    {
        CheckPoint(point);
        _transform.Shown(_z1[point], _z2[point], _w[point], _m[point], out var shownX, out _);
        return _transform.InSlice(shownX);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (items 4 to 8), one O(k) walk over the stored
    /// variates: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab13Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        if (progress > _ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_ready}; fill the run first.");
        }

        return AssembleAt(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling: every
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab13Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab13Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab13Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return AssembleAt(progress, Math.Min(progress, _ready));
    }

    /// <summary>
    /// A complete run of <paramref name="parameters"/> whose stored variates are the given ones, one
    /// entry per point, instead of the seed's draws: the seam a test reaches states with that valid
    /// draws never give (zero spread, extreme variates). A seed change drops them as any other.
    /// </summary>
    internal static Lab13Run FromVariates(Lab13Parameters parameters, double[] z1, double[] z2, double[] w, double[] m)
    {
        var run = Unfilled(parameters, Seed.Default);
        var n = run.Max;
        if (z1.Length != n || z2.Length != n || w.Length != n || m.Length != n)
        {
            throw new ArgumentException("Every variate array must hold one entry per point.", nameof(z1));
        }

        run._z1 = (double[])z1.Clone();
        run._z2 = (double[])z2.Clone();
        run._w = (double[])w.Clone();
        run._m = (double[])m.Clone();
        run._valid = n;
        run._ready = n;
        return run;
    }

    // The snapshot of parameters over the stored variates of the first k points, k the length of
    // every span, shown at progress (items 4 to 8): the one readout computation Snapshot and
    // Provisional call.
    private static Lab13Snapshot Assemble(
        int progress,
        Lab13Parameters parameters,
        ReadOnlySpan<double> z1,
        ReadOnlySpan<double> z2,
        ReadOnlySpan<double> w,
        ReadOnlySpan<double> m)
    {
        var k = z1.Length;
        var transform = new Transform(parameters);
        var scaleX = parameters.ScaleX;
        var scaleY = parameters.ScaleY;
        var marginalX = new ContinuousHistogram(-Lab13.AxisRange * scaleX, Lab13.AxisRange * scaleX, Lab13.MarginalBinCount);
        var marginalY = new ContinuousHistogram(-Lab13.AxisRange * scaleY, Lab13.AxisRange * scaleY, Lab13.MarginalBinCount);
        var sliceHistogram = new ContinuousHistogram(-Lab13.AxisRange * scaleY, Lab13.AxisRange * scaleY, Lab13.SliceBinCount);
        var slice = new RunningStatistics();

        // Welford sums of the standardised pair (U, V) (item 4).
        var meanU = 0.0;
        var meanV = 0.0;
        var suu = 0.0;
        var svv = 0.0;
        var suv = 0.0;
        for (var i = 0; i < k; i++)
        {
            transform.Pair(z1[i], z2[i], w[i], m[i], out var u, out var v);
            var count = i + 1;
            var du = u - meanU;
            meanU += du / count;
            var dv = v - meanV;
            meanV += dv / count;
            suu += du * (u - meanU);
            svv += dv * (v - meanV);
            suv += du * (v - meanV);

            // The shown pair (item 7): (Z1, Z2) in the independent view, else (U, V).
            var shownX = transform.IndependentView ? z1[i] : u;
            var shownY = transform.IndependentView ? z2[i] : v;
            marginalX.Add(scaleX * shownX);
            var y = scaleY * shownY;
            marginalY.Add(y);
            if (transform.InSlice(shownX))
            {
                slice.Add(y);
                sliceHistogram.Add(y);
            }
        }

        var theory = Lab13Theory.Of(parameters);
        var sliceCount = (int)slice.Count;
        var sliceMean = sliceCount == 0 ? NeedsOne : slice.Mean;
        var sliceStandardDeviation = slice.StandardDeviation;

        if (k < 2)
        {
            return new Lab13Snapshot(
                progress, k, NeedsTwo, NeedsTwo, NeedsTwo, NeedsTwo, NeedsTwo, NeedsTwo, NeedsTwo, sliceCount, sliceMean,
                sliceStandardDeviation, marginalX, marginalY, sliceHistogram, theory);
        }

        // Sample moments in standardised units, then scaled (item 5).
        var n1 = k - 1;
        var sUU = suu / n1;
        var sVV = svv / n1;
        var sUV = suv / n1;
        var varianceX = scaleX * scaleX * sUU;
        var varianceY = scaleY * scaleY * sVV;
        var covariance = scaleX * scaleY * sUV;
        var correlation = sUU == 0 || sVV == 0
            ? NoSpread
            : Estimate.Of(Math.Clamp(sUV / Math.Sqrt(sUU * sVV), -1, 1));

        // The sample Cholesky factor of S = [[S11, S12], [S12, S22]] (item 6).
        Estimate l11;
        Estimate l21;
        Estimate l22;
        var determinant = (varianceX * varianceY) - (covariance * covariance);
        if (determinant <= Lab13.SingularThreshold * varianceX * varianceY)
        {
            l11 = Singular;
            l21 = Singular;
            l22 = Singular;
        }
        else
        {
            var root = Math.Sqrt(varianceX);
            l11 = Estimate.Of(root);
            l21 = Estimate.Of(covariance / root);
            l22 = Estimate.Of(Math.Sqrt(determinant / varianceX));
        }

        return new Lab13Snapshot(
            progress,
            k,
            Estimate.Of(covariance),
            correlation,
            Estimate.Of(varianceX),
            Estimate.Of(varianceY),
            l11,
            l21,
            l22,
            sliceCount,
            sliceMean,
            sliceStandardDeviation,
            marginalX,
            marginalY,
            sliceHistogram,
            theory);
    }

    // The snapshot whose values are taken at prefix k <= Ready, shown at progress.
    private Lab13Snapshot AssembleAt(int progress, int k) =>
        Assemble(progress, Parameters, _z1.AsSpan(0, k), _z2.AsSpan(0, k), _w.AsSpan(0, k), _m.AsSpan(0, k));

    // Draws point i's six variates in the stated order and stores four of them (items 1 and 2).
    private void Draw(int i)
    {
        var generator = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)i));
        var z1 = generator.NextNormal();
        var z2 = generator.NextNormal();
        var g1 = generator.NextNormal();
        var g2 = generator.NextNormal();
        var g3 = generator.NextNormal();
        var m = generator.NextUniform();
        _z1[i] = z1;
        _z2[i] = z2;
        _w[i] = (g1 * g1) + (g2 * g2) + (g3 * g3);
        _m[i] = m;
    }

    private void CheckPoint(int point)
    {
        if (point < 0 || point >= Max)
        {
            throw new ArgumentOutOfRangeException(nameof(point), point, "The point must be 0..n-1.");
        }

        if (point >= _ready)
        {
            throw new InvalidOperationException(
                $"The point {point} is not below the ready prefix {_ready}; fill the run first.");
        }
    }

    // Grows every buffer to capacity, keeping the valid points.
    private void GrowBuffers(int capacity)
    {
        _z1 = Grow(_z1, capacity, _valid);
        _z2 = Grow(_z2, capacity, _valid);
        _w = Grow(_w, capacity, _valid);
        _m = Grow(_m, capacity, _valid);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }

    // One parameter set's transform of a point's stored variates into the family's standardised
    // pair (U, V) (item 3) and the shown pair (item 7). Only the constants the family uses are set.
    private readonly struct Transform
    {
        private readonly Lab13Family _family;
        private readonly double _rho;
        private readonly double _complement;
        private readonly double _distance;
        private readonly double _signedDistance;
        private readonly double _shiftX;
        private readonly double _shiftY;
        private readonly double _norm;
        private readonly double _parabolaNorm;
        private readonly double _sliceCentre;

        public Transform(Lab13Parameters parameters)
        {
            _family = parameters.Family;
            IndependentView = parameters.IndependentView;
            _sliceCentre = parameters.SliceCentre;
            switch (_family)
            {
                case Lab13Family.Normal:
                case Lab13Family.StudentT:
                    _rho = parameters.Correlation;
                    _complement = Math.Sqrt(1 - (_rho * _rho));
                    break;
                case Lab13Family.Mixture:
                    // The unit-spread cluster at (d, s d), s = sign(rho) and +1 at 0, recentred and
                    // rescaled to mean 0 and variance 1.
                    const double p = Lab13.MixtureWeight;
                    const double b = p * (1 - p);
                    var sign = parameters.Correlation < 0 ? -1.0 : 1.0;
                    _distance = Lab13Theory.Of(parameters).MixtureDistance;
                    _signedDistance = sign * _distance;
                    _shiftX = p * _distance;
                    _shiftY = p * _signedDistance;
                    _norm = Math.Sqrt(1 + (b * _distance * _distance));
                    break;
                default:
                    _parabolaNorm = Math.Sqrt(2 + (Lab13.ParabolaNoise * Lab13.ParabolaNoise));
                    break;
            }
        }

        // Whether the pair shown is (Z1, Z2): z on under the normal family.
        public bool IndependentView { get; }

        public void Pair(double z1, double z2, double w, double m, out double u, out double v)
        {
            switch (_family)
            {
                case Lab13Family.Normal:
                    u = z1;
                    v = (_rho * z1) + (_complement * z2);
                    return;
                case Lab13Family.StudentT:
                    // sqrt((nu - 2) / W) with W chi-squared on nu = 3 degrees: E[1 / W] = 1.
                    var factor = Math.Sqrt((Lab13.StudentDegrees - 2) / w);
                    u = z1 * factor;
                    v = ((_rho * z1) + (_complement * z2)) * factor;
                    return;
                case Lab13Family.Mixture:
                    var rawX = z1;
                    var rawY = z2;
                    if (m < Lab13.MixtureWeight)
                    {
                        rawX = _distance + z1;
                        rawY = _signedDistance + z2;
                    }

                    u = (rawX - _shiftX) / _norm;
                    v = (rawY - _shiftY) / _norm;
                    return;
                default:
                    u = z1;
                    v = ((z1 * z1) - 1 + (Lab13.ParabolaNoise * z2)) / _parabolaNorm;
                    return;
            }
        }

        public void Shown(double z1, double z2, double w, double m, out double x, out double y)
        {
            if (IndependentView)
            {
                x = z1;
                y = z2;
                return;
            }

            Pair(z1, z2, w, m, out x, out y);
        }

        public bool InSlice(double shownX) => Math.Abs(shownX - _sliceCentre) <= Lab13.SliceHalfWidth;
    }
}
