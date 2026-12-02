namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// LAB12's run: the Carr-Madan strip of one set of parameters and the Monte Carlo reference at the
/// seven strikes after any prefix of paths, for one seed (engine v1 LAB12 computation, spec Q-039).
/// Mutable with a single owner: it owns its buffers and its grid cache and reuses them across
/// <see cref="Retarget"/>, <see cref="Fill"/> and <see cref="Update"/>; it shares no array out.
/// </summary>
/// <remarks>
/// <para>Path <c>i</c> (0-based) uses the first normal <c>Z_i</c> of the generator seeded from
/// item <c>i</c> of the stream <c>("lab12", "z")</c>, so the paths are prefix-stable and no model
/// parameter enters the draw. <c>S_T = S0 exp((r - sigma^2 / 2) T + sigma sqrt(T) Z_i)</c> serves
/// the seven strikes; each discounted payoff <c>e^(-rT) max(S_T - K_s, 0)</c> folds into its own
/// <see cref="RunningStatistics"/> in path order (Domain item 10).</para>
/// <para>The run keeps every drawn normal, so a model change re-folds the same draws. It keeps the
/// folds of the ready prefix only: a snapshot at <see cref="Ready"/> reads them, one below it
/// re-folds its prefix from the stored normals.</para>
/// <para>The strip is not progressive: the run caches one grid, keyed by S0, r, sigma, T, n, eta,
/// a and the quadrature, built by the first snapshot that needs it (Domain item 11).</para>
/// <para>The progress unit is the path (spec Q-039, *Work contract*): <see cref="Ready"/> is the
/// number of leading paths folded for the current seed and Monte Carlo inputs. After any sequence
/// of updates the run gives the same values as a new run with the final inputs.</para>
/// </remarks>
public sealed class Lab12Run
{
    // The largest number of paths LAB12 allows; the normal buffer never grows beyond it.
    private const int MaxPaths = 200_000;

    private static readonly Estimate NeedsTwo = Estimate.Undefined(new NeedsAtLeastObservations(2));

    // Z_i for i in 0.._drawn-1, valid for the current seed; kept beyond the paths for a regrow.
    private double[] _normals = [];

    private int _drawn;

    // The folds of paths 0.._folded-1 at the seven strikes, valid for the current seed and model;
    // _folded is at most Paths, so it is the ready prefix.
    private RunningStatistics[] _folds = NewFolds();

    private int _folded;

    private ulong _baseKey;
    private bool _initialised;

    // The current transform (item 10): (r - sigma^2 / 2) T, sigma sqrt(T), e^(-rT) and the strikes.
    private double _driftTerm;
    private double _diffusion;
    private double _discount;
    private double[] _strikes = [];

    // The grid of the last snapshot's key; null until a snapshot needs one.
    private Lab12Grid? _grid;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab12Run(Lab12Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs and empty buffers; a caller retargets it before any use.
    private Lab12Run()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0, no normal is drawn, no grid is built and no
    /// path buffer is allocated until the first <see cref="Fill"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab12Run Unfilled(Lab12Parameters parameters, Seed seed)
    {
        var run = new Lab12Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab12Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The largest progress, the number of paths.</summary>
    public int Max => Parameters.Paths;

    /// <summary>The number of leading paths folded for the current inputs, at most <see cref="Max"/>.</summary>
    public int Ready => _folded;

    /// <summary><c>true</c> when every path is ready: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => _folded == Max;

    // The items computed so far, one per path folded; the items Fill's cap counts. A test reads it
    // to see what a change recomputes.
    internal long ItemsComputed { get; private set; }

    // The normals drawn so far; a test reads it to see that a change re-folds without drawing.
    internal long NormalsDrawn { get; private set; }

    // The paths snapshots below Ready have re-folded; a test reads it to see that a snapshot at
    // Ready reads the folds.
    internal long PathsRefolded { get; private set; }

    // The grids built so far (Domain item 11); a test reads it to see when the strip is rebuilt.
    internal long StripsComputed { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills it
    /// completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>. Nothing
    /// changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab12Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without folding
    /// any path (Domain item 12), in O(1), and sets <see cref="Ready"/>. A change of s0, rate,
    /// sigma or maturity keeps the normals and re-folds from path 0; a seed change drops the
    /// normals and the folds; more paths keep the folds; fewer paths than are folded keep the
    /// normals and re-fold; any other parameter changes nothing. The grid cache is not touched.
    /// Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab12Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Check(parameters);

        var reseeded = !_initialised || seed != Seed;
        if (reseeded)
        {
            _baseKey = StreamKey.Base(seed, Lab12.Id, Lab12.StreamName);
            _drawn = 0;
        }

        if (reseeded || !SameModel(Parameters, parameters))
        {
            var maturity = parameters.Maturity;
            var volatility = parameters.Volatility;
            _driftTerm = (parameters.Rate - 0.5 * volatility * volatility) * maturity;
            _diffusion = volatility * Math.Sqrt(maturity);
            _discount = Math.Exp(-parameters.Rate * maturity);
            _strikes = Lab12Theory.Of(parameters).McStrikes.ToArray();
            ResetFolds();
        }
        else if (parameters.Paths < _folded)
        {
            ResetFolds();
        }

        Parameters = parameters;
        Seed = seed;
        _initialised = true;
    }

    /// <summary>
    /// Extends the ready prefix towards <c>min(target, Max)</c> in path order, one item per path
    /// (drawn when new, then folded at the seven strikes), at most <paramref name="maxItems"/>
    /// paths. Returns the new <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        var end = Math.Min(target, Max);
        if (end <= _folded)
        {
            return _folded;
        }

        var stop = _folded + Math.Min(end - _folded, maxItems);
        if (stop == _folded)
        {
            return _folded;
        }

        EnsureCapacity(stop);
        for (var i = _drawn; i < stop; i++)
        {
            _normals[i] = new Xoshiro256StarStar(StreamKey.Item(_baseKey, (ulong)i)).NextNormal();
        }

        if (stop > _drawn)
        {
            NormalsDrawn += stop - _drawn;
            _drawn = stop;
        }

        FoldInto(_folds, _folded, stop);
        ItemsComputed += stop - _folded;
        _folded = stop;
        return _folded;
    }

    /// <summary>
    /// The snapshot after <paramref name="progress"/> paths: fresh objects the caller owns. The
    /// grid is built only when its key changed since the last snapshot.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab12Snapshot Snapshot(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Paths.");
        }

        if (progress > _folded)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {_folded}; fill the run first.");
        }

        return Assemble(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the run is still filling: every
    /// value at <c>min(progress, Ready)</c>, with <see cref="Lab12Snapshot.Progress"/>
    /// <paramref name="progress"/> and <see cref="Lab12Snapshot.Prefix"/> <c>min(progress, Ready)</c>.
    /// Equals <see cref="Snapshot"/> when <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab12Snapshot Provisional(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }

        return Assemble(progress, Math.Min(progress, _folded));
    }

    // Throws as Retarget does for null or invalid parameters.
    private static void Check(Lab12Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab12.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB12 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }
    }

    // The snapshot whose Monte Carlo values are taken over k <= Ready paths, shown at progress.
    private Lab12Snapshot Assemble(int progress, int k)
    {
        if (_grid is null || !_grid.HasKeyOf(Parameters))
        {
            _grid = Lab12Grid.Build(Parameters);
            StripsComputed++;
        }

        var folds = _folds;
        if (k < _folded)
        {
            folds = NewFolds();
            FoldInto(folds, 0, k);
            PathsRefolded += k;
        }

        var prices = new Estimate[Lab12.McStrikeCount];
        var errors = new Estimate[Lab12.McStrikeCount];
        for (var s = 0; s < prices.Length; s++)
        {
            prices[s] = folds[s].Mean;
            errors[s] = k <= 1 ? NeedsTwo : Estimate.Of(folds[s].StandardDeviation.Value / Math.Sqrt(k));
        }

        return new Lab12Snapshot(
            progress,
            k,
            new Lab12Strip(_grid, Parameters.Interpolation),
            Lab12Theory.Of(Parameters),
            prices,
            errors);
    }

    // Folds paths from..to-1 into folds, in path order (item 10).
    private void FoldInto(RunningStatistics[] folds, int from, int to)
    {
        var spot = Parameters.Spot;
        for (var i = from; i < to; i++)
        {
            var terminal = spot * Math.Exp(_driftTerm + _diffusion * _normals[i]);
            for (var s = 0; s < folds.Length; s++)
            {
                folds[s].Add(_discount * Math.Max(terminal - _strikes[s], 0.0));
            }
        }
    }

    private void ResetFolds()
    {
        _folds = NewFolds();
        _folded = 0;
    }

    private static RunningStatistics[] NewFolds()
    {
        var folds = new RunningStatistics[Lab12.McStrikeCount];
        for (var s = 0; s < folds.Length; s++)
        {
            folds[s] = new RunningStatistics();
        }

        return folds;
    }

    // The inputs the folds depend on (item 12): s0, rate, sigma and maturity.
    private static bool SameModel(Lab12Parameters current, Lab12Parameters next) =>
        current.Spot.Equals(next.Spot)
        && current.Rate.Equals(next.Rate)
        && current.Volatility.Equals(next.Volatility)
        && current.Maturity.Equals(next.Maturity);

    // Grows the normal buffer to hold at least n paths by doubling, keeping the drawn entries; up
    // to the largest number of paths, never shrunk.
    private void EnsureCapacity(int n)
    {
        if (_normals.Length < n)
        {
            var capacity = Math.Max(n, Math.Min(2 * _normals.Length, MaxPaths));
            var grown = new double[capacity];
            Array.Copy(_normals, grown, Math.Min(_drawn, _normals.Length));
            _normals = grown;
        }
    }
}
