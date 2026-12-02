namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB14 run: n drawn points' base uniforms and normals for one set of parameters and one seed,
/// and the per-prefix aggregates over them (engine v1 LAB14 generation, spec Q-065). Mutable with
/// a single owner: it owns its buffers and reuses them across <see cref="Retarget"/>,
/// <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Point <c>i</c> (0-based) takes the <c>(i + 1)</c>-th uniform <c>U_i</c> of the generator
/// seeded from item 0 of the stream <c>("lab14", "x")</c> and the <c>(i + 1)</c>-th normal
/// <c>eps_i</c> of the one seeded from item 0 of <c>("lab14", "eps")</c> (ENG-32, ENG-33). No
/// parameter, not n and not the extra point enter the draws; <c>x</c>, <c>y</c> and every readout
/// are transforms of the draws computed when read, so a model change computes nothing and an n
/// change keeps every point.</para>
/// <para>The run holds both draws and, per point, the 9 aggregates of <see cref="Lab14Sums"/> at
/// that prefix. Every buffer grows to the largest n used and never shrinks.</para>
/// <para>The progress unit is the point, costing 1 item (spec Q-065, *Progress contract*):
/// <see cref="Ready"/> is <c>min(n, valid)</c>. After any sequence of updates the run gives the
/// same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab14Run
{
    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    // The x stream's generator and the noise stream's, advanced in place.
    private Xoshiro256StarStar _xGenerator;
    private Xoshiro256StarStar _noiseGenerator;

    // Per point i: the base uniform U_i and the base normal eps_i.
    private double[] _uniform = [];
    private double[] _shock = [];

    // Per point i: the aggregates at prefix i + 1 (item 3).
    private double[] _xBar = [];
    private double[] _eBar = [];
    private double[] _aBar = [];
    private double[] _sxx = [];
    private double[] _sxe = [];
    private double[] _sxa = [];
    private double[] _see = [];
    private double[] _sea = [];
    private double[] _saa = [];

    // The leading points drawn and folded for the current seed, equal to the draws each generator
    // has produced. An n change never lowers it; it may exceed n after a shrink.
    private int _valid;

    private bool _initialised;
    private int _ready;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab14Run(Lab14Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab14Run()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, nothing is drawn and no buffer is allocated
    /// until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab14Run Unfilled(Lab14Parameters parameters, Seed seed)
    {
        var run = new Lab14Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab14Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of drawn points, n.</summary>
    public int Points { get; private set; }

    /// <summary>The largest progress, <see cref="Points"/>.</summary>
    public int Max => Points;

    /// <summary>
    /// The number of leading points drawn and folded for the current inputs:
    /// <c>min(n, valid)</c>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every point is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Points;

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
    public void Update(Lab14Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any point (engine v1 LAB14 item 11), and sets <see cref="Ready"/>. A model or view
    /// change does nothing; a seed change reseeds both generators and drops every point; an n
    /// change keeps every computed point. O(1); nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab14Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = parameters.Violations();
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB14 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        if (!_initialised || seed != Seed)
        {
            _xGenerator = new Xoshiro256StarStar(
                StreamKey.Item(StreamKey.Base(seed, Lab14.Id, Lab14.XStreamName), 0));
            _noiseGenerator = new Xoshiro256StarStar(
                StreamKey.Item(StreamKey.Base(seed, Lab14.Id, Lab14.NoiseStreamName), 0));
            _valid = 0;
        }

        Parameters = parameters;
        Seed = seed;
        Points = parameters.Points;
        _initialised = true;
        _ready = Math.Min(Points, _valid);
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in point order. Every point costs 1
    /// item; it stops after <paramref name="maxItems"/> points. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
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

        var stop = _ready + Math.Min(end - _ready, maxItems);
        if (stop == _ready)
        {
            return _ready;
        }

        // Below n the ready prefix is the valid one, so the points above it are drawn now. The
        // buffers grow here, not in Retarget, so a run that has computed nothing holds no storage.
        if (_uniform.Length < Points)
        {
            GrowBuffers(Points);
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
    /// The base uniform <c>U</c> of <paramref name="point"/> (0-based). O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..Points-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double DesignUniform(int point)
    {
        CheckPoint(point);
        return _uniform[point];
    }

    /// <summary>
    /// The base normal <c>eps</c> of <paramref name="point"/> (0-based). O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..Points-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double Shock(int point)
    {
        CheckPoint(point);
        return _shock[point];
    }

    /// <summary>
    /// The x of <paramref name="point"/> (0-based), <c>-3 + 6 U</c>. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..Points-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double X(int point)
    {
        CheckPoint(point);
        return XOf(_uniform[point]);
    }

    /// <summary>
    /// The y of <paramref name="point"/> (0-based), <c>b0 + b1 x + s (eps + h |x| eps)</c>, never
    /// clipped. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="point"/> is outside <c>0..Points-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="point"/> is not below <see cref="Ready"/>.</exception>
    public double Y(int point)
    {
        CheckPoint(point);
        var p = Parameters;
        var x = XOf(_uniform[point]);
        var eps = _shock[point];
        var a = Math.Abs(x) * eps;
        return p.Intercept + p.Slope * x + p.Noise * (eps + p.Heteroskedasticity * a);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB14 items 4 to 9), computed in O(1)
    /// from the stored aggregates apart from one <see cref="StudentT.Cdf"/> and one
    /// <see cref="StudentT.InverseCdf"/> call per fit: fresh objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Points</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab14Snapshot Snapshot(int progress)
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

        var sums = SumsAt(progress);
        return Assemble(progress, Parameters, in sums);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling: every
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab14Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab14Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab14Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        var sums = SumsAt(Math.Min(progress, _ready));
        return Assemble(progress, Parameters, in sums);
    }

    /// <summary>
    /// The snapshot of <paramref name="parameters"/> at the prefix <c>sums.K</c>, shown at
    /// <paramref name="progress"/> (items 4 to 9): the one pure readout computation
    /// <see cref="Snapshot"/> and <see cref="Provisional"/> call.
    /// </summary>
    internal static Lab14Snapshot Assemble(int progress, Lab14Parameters parameters, in Lab14Sums sums)
    {
        var k = sums.K;
        var theory = Lab14Theory.Of(parameters);
        var s = parameters.Noise;
        var h = parameters.Heteroskedasticity;
        var sxx = sums.Sxx;

        // Item 4: the drawn prefix's moments as closed transforms of the aggregates.
        double xMean = 0, yMean = 0, sxy = 0, syy = 0, sse = 0;
        if (k > 0)
        {
            var snx = sums.Sxe + h * sums.Sxa;
            var snn = sums.See + 2 * h * sums.Sea + h * h * sums.Saa;
            xMean = sums.XBar;
            yMean = parameters.Intercept + parameters.Slope * sums.XBar + s * (sums.EBar + h * sums.ABar);
            sxy = parameters.Slope * sxx + s * snx;
            if (sxx > 0)
            {
                // The noise part only, floored at 0 against rounding: no cancellation at small s.
                sse = Math.Max(0, s * s * (snn - snx * snx / sxx));
                syy = sse + sxy * sxy / sxx;
            }
            else
            {
                syy = s * s * snn;
            }
        }

        var prefixFit = Lab14Fit.Of(k, xMean, yMean, sxx, sxy, syy, sse);
        if (!parameters.HasExtra)
        {
            return new Lab14Snapshot(
                progress, k, parameters.Points, prefixFit, null, null, TrialSse(prefixFit, parameters), theory);
        }

        // Item 5: the extra point merged into the prefix's sums by Chan's update.
        var xo = parameters.ExtraX;
        var yo = parameters.ExtraY;
        var m = k + 1;
        double mXMean, mYMean, mSxx, mSxy, mSyy, mSse = 0;
        if (k == 0)
        {
            mXMean = xo;
            mYMean = yo;
            mSxx = mSxy = mSyy = 0;
        }
        else
        {
            var dx = xo - xMean;
            var dy = yo - yMean;
            mXMean = xMean + dx / m;
            mYMean = yMean + dy / m;
            mSxx = sxx + dx * dx * k / m;
            mSxy = sxy + dx * dy * k / m;
            if (k >= 2 && sxx > 0)
            {
                // The deleted-residual identity: no cancellation.
                var e = yo - (prefixFit.Intercept.Value + prefixFit.Slope.Value * xo);
                mSse = prefixFit.Sse.Value + e * e / (1 + 1.0 / k + dx * dx / sxx);
                mSyy = mSse + mSxy * mSxy / mSxx;
            }
            else
            {
                var chan = syy + dy * dy * k / m;
                if (mSxx > 0)
                {
                    mSse = m <= 2 ? 0 : Math.Max(0, chan - mSxy * mSxy / mSxx);
                    mSyy = mSse + mSxy * mSxy / mSxx;
                }
                else
                {
                    mSyy = chan;
                }
            }
        }

        var fit = Lab14Fit.Of(m, mXMean, mYMean, mSxx, mSxy, mSyy, mSse);

        // Item 8: the leverage over the shown sample.
        Estimate leverage;
        if (m < 2)
        {
            leverage = NeedsTwo;
        }
        else if (mSxx == 0)
        {
            leverage = NoSpread;
        }
        else
        {
            var distance = xo - mXMean;
            leverage = Estimate.Of(1.0 / m + distance * distance / mSxx);
        }

        return new Lab14Snapshot(
            progress, k, parameters.Points, fit, prefixFit, leverage, TrialSse(fit, parameters), theory);
    }

    // Item 7: the trial line's SSE over the shown points, undefined with none.
    private static Estimate TrialSse(Lab14Fit fit, Lab14Parameters parameters) =>
        fit.Count == 0 ? NeedsOne : Estimate.Of(fit.SseAt(parameters.TrialIntercept, parameters.TrialSlope));

    // The aggregates at prefix k <= the valid points; all 0 at k = 0.
    private Lab14Sums SumsAt(int k)
    {
        if (k == 0)
        {
            return default;
        }

        var i = k - 1;
        return new Lab14Sums(
            k, _xBar[i], _eBar[i], _aBar[i], _sxx[i], _sxe[i], _sxa[i], _see[i], _sea[i], _saa[i]);
    }

    // Draws point i's uniform and normal and folds (x, eps, a) into the aggregates at prefix i + 1
    // (items 1 to 3): a trivariate Welford update.
    private void Draw(int i)
    {
        var k = i + 1;
        var previous = i - 1;

        var u = _xGenerator.NextUniform();
        var eps = _noiseGenerator.NextNormal();
        _uniform[i] = u;
        _shock[i] = eps;

        var x = XOf(u);
        var a = Math.Abs(x) * eps;
        var first = i == 0;

        var xBar = first ? 0 : _xBar[previous];
        var eBar = first ? 0 : _eBar[previous];
        var aBar = first ? 0 : _aBar[previous];
        var dx = x - xBar;
        var de = eps - eBar;
        var da = a - aBar;
        xBar += dx / k;
        eBar += de / k;
        aBar += da / k;
        _xBar[i] = xBar;
        _eBar[i] = eBar;
        _aBar[i] = aBar;

        var rx = x - xBar;
        var re = eps - eBar;
        var ra = a - aBar;
        _sxx[i] = (first ? 0 : _sxx[previous]) + dx * rx;
        _sxe[i] = (first ? 0 : _sxe[previous]) + dx * re;
        _sxa[i] = (first ? 0 : _sxa[previous]) + dx * ra;
        _see[i] = (first ? 0 : _see[previous]) + de * re;
        _sea[i] = (first ? 0 : _sea[previous]) + de * ra;
        _saa[i] = (first ? 0 : _saa[previous]) + da * ra;
    }

    // x = -3 + 6 U (item 2).
    private static double XOf(double u) => -Lab14.DesignHalfWidth + 2 * Lab14.DesignHalfWidth * u;

    private void CheckPoint(int point)
    {
        if (point < 0 || point >= Points)
        {
            throw new ArgumentOutOfRangeException(nameof(point), point, "The point must be 0..Points-1.");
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
        _uniform = Grow(_uniform, capacity, _valid);
        _shock = Grow(_shock, capacity, _valid);
        _xBar = Grow(_xBar, capacity, _valid);
        _eBar = Grow(_eBar, capacity, _valid);
        _aBar = Grow(_aBar, capacity, _valid);
        _sxx = Grow(_sxx, capacity, _valid);
        _sxe = Grow(_sxe, capacity, _valid);
        _sxa = Grow(_sxa, capacity, _valid);
        _see = Grow(_see, capacity, _valid);
        _sea = Grow(_sea, capacity, _valid);
        _saa = Grow(_saa, capacity, _valid);
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
