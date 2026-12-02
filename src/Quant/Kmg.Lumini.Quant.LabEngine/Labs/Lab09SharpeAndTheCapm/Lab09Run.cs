namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB09 run: n periods of the market's and seven assets' base normals for one set of parameters
/// and one seed, the market's and the studied asset's shocks and the per-prefix aggregates over all
/// of them (engine v1 LAB09 generation, spec Q-030). Mutable with a single owner: it owns its
/// buffers and reuses them across <see cref="Retarget"/>, <see cref="Fill"/> and
/// <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Period <c>t</c> (0-based; doc 05's <c>t + 1</c>) uses the <c>(t + 1)</c>-th normal of seven
/// generators (ENG-10, ENG-31): the market's, seeded from item 0 of the stream
/// <c>("lab09", "market")</c>, and asset <c>a</c>'s, seeded from item <c>a</c> of the stream
/// <c>("lab09", "asset")</c>, 0 the studied asset and 1..5 the Security Market Line assets in
/// <see cref="Lab09.SmlBetas"/> order. No model parameter and not n enter the draws; every excess
/// return and readout is a transform of the base normals computed when read, so a model change
/// computes nothing and an n change keeps every period.</para>
/// <para>The run holds the market's and the studied asset's shocks and, per period, the 15
/// aggregates of <see cref="Lab09Sums"/> at that prefix; the SML assets' normals fold straight
/// into the aggregates. Every buffer grows to the largest n used and never shrinks.</para>
/// <para>The progress unit is the period, costing 1 item (spec Q-030, *Progress contract*):
/// <see cref="Ready"/> is <c>min(n, valid)</c>. After any sequence of updates the run gives the
/// same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab09Run
{
    // The studied asset and the five SML assets.
    private const int Assets = 6;

    private static readonly Estimate NeedsOne = Estimate.Undefined(new NeedsAtLeastObservations(1));
    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));
    private static readonly Estimate NeedsThree = Estimate.Undefined(new NeedsAtLeastObservations(3));
    private static readonly Estimate NoSpread = Estimate.Undefined(new NoSpread());

    // The market's generator (entry 0) and asset a's (entry a + 1), advanced by ref.
    private readonly Xoshiro256StarStar[] _generators = new Xoshiro256StarStar[Assets + 1];

    // Per period t: the market's and the studied asset's base normals Z_x,t and Z_0,t.
    private double[] _market = [];
    private double[] _asset = [];

    // Per period t: the aggregates at prefix t + 1 (item 3); asset a's in _zbar[a] and _sx[a].
    private double[] _zbarX = [];
    private double[] _sxx = [];
    private double[] _s00 = [];
    private readonly double[][] _zbar = new double[Assets][];
    private readonly double[][] _sx = new double[Assets][];

    // The leading periods drawn and folded for the current seed, equal to the normals each
    // generator has produced. An n change never lowers it; it may exceed n after a shrink.
    private int _valid;

    private bool _initialised;
    private int _ready;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab09Run(Lab09Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab09Run()
    {
        for (var a = 0; a < Assets; a++)
        {
            _zbar[a] = [];
            _sx[a] = [];
        }

        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no normal is drawn and no buffer is
    /// allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab09Run Unfilled(Lab09Parameters parameters, Seed seed)
    {
        var run = new Lab09Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab09Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The current number of periods, n.</summary>
    public int Periods { get; private set; }

    /// <summary>The largest progress, <see cref="Periods"/>.</summary>
    public int Max => Periods;

    /// <summary>
    /// The number of leading periods drawn and folded for the current inputs:
    /// <c>min(n, valid)</c>.
    /// </summary>
    public int Ready => _ready;

    /// <summary><c>true</c> when every period is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _ready == Periods;

    // The items computed so far, one per period drawn; the items Fill's cap counts. A test reads
    // it to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws. Clamping the progress to a new size is the caller's (ENG-13).
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab09Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without
    /// computing any period (engine v1 LAB09 item 7), and sets <see cref="Ready"/>. A model or view
    /// change does nothing; a seed change reseeds the seven generators and drops every period; an
    /// n change keeps every computed period. O(1); nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab09Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab09.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB09 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }

        if (!_initialised || seed != Seed)
        {
            var market = StreamKey.Base(seed, Lab09.Id, Lab09.MarketStreamName);
            var asset = StreamKey.Base(seed, Lab09.Id, Lab09.AssetStreamName);
            _generators[0] = new Xoshiro256StarStar(StreamKey.Item(market, 0));
            for (var a = 0; a < Assets; a++)
            {
                _generators[a + 1] = new Xoshiro256StarStar(StreamKey.Item(asset, (ulong)a));
            }

            _valid = 0;
        }

        Parameters = parameters;
        Seed = seed;
        Periods = parameters.Periods;
        _initialised = true;
        _ready = Math.Min(Periods, _valid);
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in period order. Every period costs
    /// 1 item; it stops after <paramref name="maxItems"/> periods. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Periods);
        if (end <= _ready)
        {
            return _ready;
        }

        var stop = _ready + Math.Min(end - _ready, maxItems);
        if (stop == _ready)
        {
            return _ready;
        }

        // Below n the ready prefix is the valid one, so the periods above it are drawn now. The
        // buffers grow here, not in Retarget, so a run that has computed nothing holds no storage.
        if (_market.Length < Periods)
        {
            GrowBuffers(Periods);
        }

        for (var t = _ready; t < stop; t++)
        {
            Draw(t);
        }

        ItemsComputed += stop - _ready;
        _valid = stop;
        _ready = stop;
        return _ready;
    }

    /// <summary>
    /// The market's base normal <c>Z_x</c> at <paramref name="period"/> (0-based). O(1), no
    /// allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is outside <c>0..Periods-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="period"/> is not below <see cref="Ready"/>.</exception>
    public double MarketShock(int period)
    {
        CheckPeriod(period);
        return _market[period];
    }

    /// <summary>
    /// The studied asset's base normal <c>Z_0</c> at <paramref name="period"/> (0-based). O(1), no
    /// allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is outside <c>0..Periods-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="period"/> is not below <see cref="Ready"/>.</exception>
    public double AssetShock(int period)
    {
        CheckPeriod(period);
        return _asset[period];
    }

    /// <summary>
    /// The market's excess return <c>x = m_x + s_x Z_x</c> at <paramref name="period"/> (0-based),
    /// never clipped. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is outside <c>0..Periods-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="period"/> is not below <see cref="Ready"/>.</exception>
    public double MarketExcess(int period)
    {
        CheckPeriod(period);
        return MarketExcessOf(_market[period]);
    }

    /// <summary>
    /// The studied asset's excess return <c>y = alpha + beta x + s_eps Z_0</c> at
    /// <paramref name="period"/> (0-based), never clipped. O(1), no allocation.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="period"/> is outside <c>0..Periods-1</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="period"/> is not below <see cref="Ready"/>.</exception>
    public double AssetExcess(int period)
    {
        CheckPeriod(period);
        var p = Parameters;
        return p.Alpha + p.Beta * MarketExcessOf(_market[period]) + p.IdiosyncraticVolatility * _asset[period];
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> (engine v1 LAB09 items 4 and 5), computed in
    /// O(1) from the stored aggregates apart from one <see cref="StudentT.Cdf"/> call: fresh
    /// objects the caller owns.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Periods</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab09Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Periods)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Periods.");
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
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab09Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab09Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab09Snapshot Provisional(int progress)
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
    /// <paramref name="progress"/> (items 4 and 5): the one pure readout computation
    /// <see cref="Snapshot"/> and <see cref="Provisional"/> call.
    /// </summary>
    internal static Lab09Snapshot Assemble(int progress, Lab09Parameters parameters, in Lab09Sums sums)
    {
        var k = sums.K;
        var theory = Lab09Theory.Of(parameters);
        var smlBetas = Lab09.SmlBetas;
        var smlBeta = new Estimate[Assets - 1];
        var smlMean = new Estimate[Assets - 1];

        if (k == 0)
        {
            Array.Fill(smlBeta, NeedsOne);
            Array.Fill(smlMean, NeedsOne);
            return new Lab09Snapshot(
                progress, 0, parameters.Periods, NeedsOne, NeedsOne, NeedsOne, NeedsOne, NeedsOne, NeedsOne,
                NeedsOne, NeedsOne, NeedsOne, NeedsOne, null, NeedsOne, NeedsOne, NeedsOne, NeedsOne,
                Array.AsReadOnly(smlBeta), Array.AsReadOnly(smlMean), theory);
        }

        var mx = parameters.MarketMean;
        var sx = parameters.MarketVolatility;
        var se = parameters.IdiosyncraticVolatility;

        // The means are defined from one period on.
        var marketMean = mx + sx * sums.ZbarX;
        var assetMean = Estimate.Of(parameters.Alpha + parameters.Beta * marketMean + se * sums.Zbar0);
        for (var i = 0; i < Assets - 1; i++)
        {
            smlMean[i] = Estimate.Of(smlBetas[i] * marketMean + se * sums.ZbarOf(i + 1));
        }

        if (k == 1)
        {
            Array.Fill(smlBeta, NeedsTwo);
            return new Lab09Snapshot(
                progress, 1, parameters.Periods, Estimate.Of(marketMean), NeedsTwo, assetMean, NeedsTwo, NeedsTwo,
                NeedsThree, NeedsTwo, NeedsThree, NeedsThree, NeedsThree, null, NeedsThree, NeedsTwo, NeedsTwo,
                NeedsTwo, Array.AsReadOnly(smlBeta), Array.AsReadOnly(smlMean), theory);
        }

        var sxx = sums.Sxx;
        var marketVariance = sx * sx * sxx / (k - 1);
        var seBelowThree = k <= 2;

        if (sxx == 0)
        {
            // Every market shock equal: no slope to estimate, and Sx_0 is 0, so the asset's
            // variance is the idiosyncratic sum alone.
            Array.Fill(smlBeta, NoSpread);
            var standardError = seBelowThree ? NeedsThree : NoSpread;
            var flatVariance = se * se * sums.S00 / (k - 1);
            return new Lab09Snapshot(
                progress, k, parameters.Periods, Estimate.Of(marketMean), Estimate.Of(marketVariance), assetMean,
                flatVariance == 0 ? NoSpread : Estimate.Of(flatVariance), NoSpread, standardError, NoSpread,
                standardError, standardError, standardError, null, standardError, NoSpread, NoSpread, NoSpread,
                Array.AsReadOnly(smlBeta), Array.AsReadOnly(smlMean), theory);
        }

        var ratio = se / sx;
        var c0 = sums.Sx0 / sxx;
        var beta = parameters.Beta + ratio * c0;
        var alpha = parameters.Alpha + se * (sums.Zbar0 - c0 * (sums.ZbarX + mx / sx));
        for (var i = 0; i < Assets - 1; i++)
        {
            smlBeta[i] = Estimate.Of(smlBetas[i] + ratio * (sums.SxOf(i + 1) / sxx));
        }

        // The sum of squared residuals as a transform of the aggregates, floored at 0 against
        // rounding (T5).
        var ssr = Math.Max(0, se * se * (sums.S00 - c0 * sums.Sx0));
        var systematic = beta * beta * marketVariance;
        var idiosyncratic = ssr / (k - 1);
        var assetVariance = systematic + idiosyncratic;
        var assetVarianceEstimate = assetVariance == 0 ? NoSpread : Estimate.Of(assetVariance);
        var rSquared = assetVariance == 0 ? NoSpread : Estimate.Of(systematic / assetVariance);

        Estimate residualStandardError;
        Estimate betaStandardError;
        Estimate alphaStandardError;
        Estimate alphaT;
        Estimate alphaPValue;
        bool? alphaSignificant = null;
        if (seBelowThree)
        {
            residualStandardError = NeedsThree;
            betaStandardError = NeedsThree;
            alphaStandardError = NeedsThree;
            alphaT = NeedsThree;
            alphaPValue = NeedsThree;
        }
        else
        {
            var s = Math.Sqrt(ssr / (k - 2));
            var alphaSe = s * Math.Sqrt(1.0 / k + marketMean * marketMean / (sx * sx * sxx));
            residualStandardError = Estimate.Of(s);
            betaStandardError = Estimate.Of(s / (sx * Math.Sqrt(sxx)));
            alphaStandardError = Estimate.Of(alphaSe);
            if (alphaSe == 0)
            {
                alphaT = NoSpread;
                alphaPValue = NoSpread;
            }
            else
            {
                // The small side computed directly: no 1 - Cdf cancellation.
                var t = alpha / alphaSe;
                var p = 2 * StudentT.Cdf(-Math.Abs(t), k - 2);
                alphaT = Estimate.Of(t);
                alphaPValue = Estimate.Of(p);
                alphaSignificant = p < Lab09.SignificanceLevel;
            }
        }

        return new Lab09Snapshot(
            progress,
            k,
            parameters.Periods,
            Estimate.Of(marketMean),
            Estimate.Of(marketVariance),
            assetMean,
            assetVarianceEstimate,
            Estimate.Of(beta),
            betaStandardError,
            Estimate.Of(alpha),
            alphaStandardError,
            alphaT,
            alphaPValue,
            alphaSignificant,
            residualStandardError,
            rSquared,
            Estimate.Of(systematic),
            Estimate.Of(idiosyncratic),
            Array.AsReadOnly(smlBeta),
            Array.AsReadOnly(smlMean),
            theory);
    }

    // The aggregates at prefix k <= the valid periods; all 0 at k = 0.
    private Lab09Sums SumsAt(int k)
    {
        if (k == 0)
        {
            return default;
        }

        var t = k - 1;
        return new Lab09Sums(
            k,
            _zbarX[t],
            _sxx[t],
            _zbar[0][t],
            _zbar[1][t],
            _zbar[2][t],
            _zbar[3][t],
            _zbar[4][t],
            _zbar[5][t],
            _sx[0][t],
            _sx[1][t],
            _sx[2][t],
            _sx[3][t],
            _sx[4][t],
            _sx[5][t],
            _s00[t]);
    }

    // Draws period t's seven normals and folds them into the aggregates at prefix t + 1 (items 1
    // and 3): the market once, then each asset with the same market deviation d.
    private void Draw(int t)
    {
        var k = t + 1;
        var previous = t - 1;

        var zx = _generators[0].NextNormal();
        _market[t] = zx;
        var zbarX = t == 0 ? 0 : _zbarX[previous];
        var d = zx - zbarX;
        zbarX += d / k;
        _zbarX[t] = zbarX;
        _sxx[t] = (t == 0 ? 0 : _sxx[previous]) + d * (zx - zbarX);

        for (var a = 0; a < Assets; a++)
        {
            var z = _generators[a + 1].NextNormal();
            var zbar = t == 0 ? 0 : _zbar[a][previous];
            var e = z - zbar;
            zbar += e / k;
            _zbar[a][t] = zbar;
            _sx[a][t] = (t == 0 ? 0 : _sx[a][previous]) + d * (z - zbar);
            if (a == 0)
            {
                _asset[t] = z;
                _s00[t] = (t == 0 ? 0 : _s00[previous]) + e * (z - zbar);
            }
        }
    }

    // x = m_x + s_x Z_x (item 2); never clipped.
    private double MarketExcessOf(double z) => Parameters.MarketMean + Parameters.MarketVolatility * z;

    private void CheckPeriod(int period)
    {
        if (period < 0 || period >= Periods)
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "The period must be 0..Periods-1.");
        }

        if (period >= _ready)
        {
            throw new InvalidOperationException(
                $"The period {period} is not below the ready prefix {_ready}; fill the run first.");
        }
    }

    // Grows every buffer to capacity, keeping the valid periods.
    private void GrowBuffers(int capacity)
    {
        _market = Grow(_market, capacity, _valid);
        _asset = Grow(_asset, capacity, _valid);
        _zbarX = Grow(_zbarX, capacity, _valid);
        _sxx = Grow(_sxx, capacity, _valid);
        _s00 = Grow(_s00, capacity, _valid);
        for (var a = 0; a < Assets; a++)
        {
            _zbar[a] = Grow(_zbar[a], capacity, _valid);
            _sx[a] = Grow(_sx[a], capacity, _valid);
        }
    }

    private static double[] Grow(double[] buffer, int capacity, int valid)
    {
        var grown = new double[capacity];
        Array.Copy(buffer, grown, Math.Min(valid, buffer.Length));
        return grown;
    }
}
