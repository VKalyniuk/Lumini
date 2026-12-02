namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB15 run: the run of the active tab (spec Q-067, *Types*, Domain items 3, 8 and 9, R2). On
/// Smile <see cref="Max"/> is 41: items 1..40 are the term maturities j = 1..40 in order, each
/// building maturity j's node set and its strike sums, and item 41 is the surface. On Paths the
/// run is a <see cref="Lab15PathsRun"/> with the path as progress unit and the path-step as item,
/// so <see cref="Max"/> is <c>paths</c> (spec Q-068). Mutable with a single owner.
/// </summary>
/// <remarks>
/// <para>Every Smile item is built in steps (spec Q-071 rules 5-7): node-set tail checks and
/// panels, then strike sums, so a fill with a ceiling may stop inside an item and the next fill
/// resumes it. <see cref="Ready"/> counts finished items only; a partial item is never shown.</para>
/// <para>The run caches the last <see cref="Lab15Smile"/> and <see cref="Lab15Surface"/>, and the
/// item in progress, keyed by the model at unit spot and T, by exact <c>double</c> equality
/// (Domain 8): every grid value is computed at S0 = 1, so an <c>s0</c> change is a cache hit and
/// updates only the theory. A change of any other model key drops the Smile ready prefix to 0;
/// <c>kstar</c>, <c>paths</c>, <c>steps</c>, <c>tab</c> and the seed change nothing on Smile.</para>
/// <para>The run keeps one <see cref="Lab15Theory"/> per theory key - the model at the actual spot,
/// T and K* - and gives it to every snapshot and to the Paths sub-run while the key is unchanged
/// (spec Q-071 rules 11 and 12). Smile item 40 and the theory's at-the-money volatility share the
/// grid set of T of the current grid key, so it is built once (rule 13).</para>
/// <para>The Paths sub-run is created when the Paths tab is first active and is retargeted only
/// while it is active; a tab switch keeps each tab's ready prefix, as <c>Lab10Run</c>.</para>
/// <para>After any sequence of updates and any chunking the run gives the same values as a new run
/// with the final inputs, bit for bit.</para>
/// </remarks>
public sealed class Lab15Run
{
    /// <summary>The Smile tab's maturity items, 1..40.</summary>
    public const int SmileMaturityItemCount = 40;

    /// <summary>The Smile tab's largest progress: the 40 maturity items, then the surface item.</summary>
    public const int SmileMax = 41;

    // The weight of a strike sum in phi-equivalents (spec Q-071 rule 6): a sum over n nodes, with
    // its inversion, costs (n + StrikeFixedCost) / StrikeNodesPerCharacteristicFunction. Set from
    // the review round's x6 measurement (rule 15): 12.0 us per phi, 0.20 us per strike-sum node and
    // 27-30 us per inversion give 60 nodes and 130 fixed; any value gives the same results (rule 9).
    internal const int StrikeNodesPerCharacteristicFunction = 60;

    internal const int StrikeFixedCost = 130;

    // The grid key of the current parameters (Domain 8): the model at unit spot and T.
    private Lab15Model _model;
    private double _maturity;
    private bool _initialised;

    // The smile item in progress or the items computed so far for the current key, null before the
    // first and after the fortieth; the smile from item 40; the surface in progress, then the
    // surface from item 41; null before.
    private Lab15Smile.Builder? _builder;
    private Lab15Smile? _smile;
    private Lab15Surface.Builder? _surfaceBuilder;
    private Lab15Surface? _surface;

    // The grid set of T for the current grid key, shared by item 40 and the theory (rule 13).
    private Lab15GridSetHolder? _gridSet;

    // The theory of the current theory key (rule 11): the model at the actual spot, T and K*.
    private Lab15Theory? _theory;
    private Lab15Model _theoryModel;
    private double _checkStrike;

    // The Paths tab's run once the Paths tab has been active, null before.
    private Lab15PathsRun? _paths;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab15Run(Lab15Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs; a caller retargets it before any use.
    private Lab15Run()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab15Run Unfilled(Lab15Parameters parameters, Seed seed)
    {
        var run = new Lab15Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab15Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The active tab.</summary>
    public Lab15Tab Tab => Parameters.Tab;

    /// <summary>The largest progress on the active tab: <see cref="SmileMax"/> on Smile, <c>paths</c> on Paths.</summary>
    public int Max => Tab == Lab15Tab.Smile ? SmileMax : _paths!.Max;

    /// <summary>The ready prefix on the active tab: on Smile the work items finished, 0..41; on Paths the paths done.</summary>
    public int Ready => Tab == Lab15Tab.Smile ? SmileReady : _paths!.Ready;

    /// <summary><c>true</c> when the active tab is complete: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => Ready == Max;

    /// <summary>
    /// The Paths tab's run once the Paths tab has been active, <c>null</c> before: the page reads
    /// the drawn paths from it (<see cref="Lab15PathsRun.Spot"/>, <see cref="Lab15PathsRun.Variance"/>,
    /// <see cref="Lab15PathsRun.ReachedZero"/>; spec Q-068, *Contracts*).
    /// </summary>
    public Lab15PathsRun? PathsRun => _paths;

    // The work items computed so far on both tabs, the Smile items and the Paths path-steps; a
    // test reads it to see what a change recomputes.
    internal long ItemsComputed => SmileItemsComputed + (_paths?.ItemsComputed ?? 0);

    // The Smile work items finished so far.
    internal long SmileItemsComputed { get; private set; }

    // The characteristic-function values the Smile items evaluated so far.
    internal long CharacteristicFunctionsComputed { get; private set; }

    // The smiles and the surfaces built so far (Domain 8, T10).
    internal long SmilesComputed { get; private set; }

    internal long SurfacesComputed { get; private set; }

    // The grid sets of T built so far, by item 40 or by the theory (spec Q-071 rule 13).
    internal long GridSetsBuilt { get; private set; }

    // The holder of the current grid key's set of T; a test sees it replaced on a key change.
    internal Lab15GridSetHolder GridSet => _gridSet!;

    // The surface strike sums done for the current key, 0..580.
    internal int SurfaceStrikeSums =>
        _surface is not null ? Lab15.SurfaceMaturityCount * Lab15.SurfaceStrikeCount : _surfaceBuilder?.Computed ?? 0;

    private int SmileReady =>
        _surface is not null ? SmileMax
        : _smile is not null ? SmileMaturityItemCount
        : _builder?.Computed ?? 0;

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills the
    /// active tab completely: <see cref="Retarget"/>, then <see cref="Fill(int, int)"/> to
    /// <see cref="Max"/>. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab15Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without computing
    /// any item (Domain 9): a change of <c>rate</c>, <c>v0</c>, <c>theta</c>, <c>kappa</c>,
    /// <c>xi</c>, <c>rho</c> or <c>maturity</c> drops the Smile ready prefix to 0, the item in
    /// progress and the cached smile and surface; <c>s0</c>, <c>kstar</c>, <c>paths</c>,
    /// <c>steps</c>, <c>tab</c> and the seed change nothing on Smile, and keep an item in progress.
    /// On the Paths tab it forwards to <see cref="Lab15PathsRun.Retarget"/>, creating the sub-run
    /// the first time, with the run's theory. Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab15Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Check(parameters);

        var actual = Lab15Model.From(parameters);
        var model = actual.AtUnitSpot;
        if (!_initialised || model != _model || !parameters.Maturity.Equals(_maturity))
        {
            _model = model;
            _maturity = parameters.Maturity;
            _builder = null;
            _smile = null;
            _surfaceBuilder = null;
            _surface = null;
            _gridSet = new Lab15GridSetHolder(model, parameters.Maturity, () => GridSetsBuilt++);
            _theory = null;
        }

        if (_theory is null || actual != _theoryModel || !parameters.CheckStrike.Equals(_checkStrike))
        {
            _theoryModel = actual;
            _checkStrike = parameters.CheckStrike;
            _theory = Lab15Theory.Of(parameters, _gridSet!);
        }

        if (parameters.Tab == Lab15Tab.Paths)
        {
            if (_paths is null)
            {
                _paths = Lab15PathsRun.Unfilled(parameters, seed, _theory);
            }
            else
            {
                _paths.Retarget(parameters, seed, _theory);
            }
        }

        Parameters = parameters;
        Seed = seed;
        _initialised = true;
    }

    /// <summary>
    /// Extends the active tab's ready prefix towards <c>min(target, Max)</c> in item order, at most
    /// <paramref name="maxItems"/> finished items (on Paths path-steps, in whole paths), with no
    /// ceiling: an item in progress and every item started are finished. Returns the new
    /// <see cref="Ready"/>; a target at or below it changes nothing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);
        return FillItems(target, maxItems, long.MaxValue, ceiling: false);
    }

    /// <summary>
    /// As <see cref="Fill(int, int)"/>, and also stops between steps once the call has spent at
    /// least <paramref name="maxCharacteristicFunctions"/> phi-equivalents (spec Q-071 rules 6 and
    /// 7): a node-set tail check or panel costs the characteristic-function values it evaluates, a
    /// strike sum with its inversion a weight of its nodes. The first step of a call always runs and
    /// an item may stay unfinished between calls; <see cref="Ready"/> advances only when an item
    /// finishes and <paramref name="maxItems"/> counts finished items. A call that finished an item
    /// does not start the surface (DEC-566); a call that begins on a surface in progress continues
    /// it. Any chunking and any ceiling give the same values. The Paths tab evaluates none, so there
    /// the ceiling does not bind.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="target"/> or <paramref name="maxItems"/> is negative, or
    /// <paramref name="maxCharacteristicFunctions"/> is not positive.
    /// </exception>
    public int Fill(int target, int maxItems, int maxCharacteristicFunctions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCharacteristicFunctions);
        return FillItems(target, maxItems, maxCharacteristicFunctions, ceiling: true);
    }

    /// <summary>
    /// The snapshot at <paramref name="progress"/> on the active tab: a fresh snapshot carrying the
    /// run's theory of the current theory key, the same instance while the key is unchanged.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab15Snapshot Snapshot(int progress)
    {
        CheckProgress(progress);
        if (progress > Ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {Ready}; fill the run first.");
        }

        return Assemble(progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the active tab is still filling:
    /// every value at <c>min(progress, Ready)</c>. Equals <see cref="Snapshot"/> when
    /// <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab15Snapshot Provisional(int progress)
    {
        CheckProgress(progress);
        return Assemble(progress, Math.Min(progress, Ready));
    }

    // The phi-equivalents of one strike sum over nodeCount nodes with its inversion (spec Q-071 rule 6).
    internal static int StrikeSumCost(int nodeCount) =>
        (nodeCount + StrikeFixedCost) / StrikeNodesPerCharacteristicFunction;

    // Throws as Retarget does for null or invalid parameters.
    internal static void Check(Lab15Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var violations = Lab15.Definition.Violations(parameters.ToValues());
        if (violations.Count > 0)
        {
            throw new ArgumentException(
                $"LAB15 parameter values are not valid: {string.Join(", ", violations)}.", nameof(parameters));
        }
    }

    // Steps the Smile items until the target, maxItems finished items or, with a ceiling, the
    // budget; the first step always runs. With a ceiling, a call that finished an item does not
    // start the surface (DEC-566).
    private int FillItems(int target, int maxItems, long budget, bool ceiling)
    {
        if (Tab != Lab15Tab.Smile)
        {
            return _paths!.Fill(target, maxItems);
        }

        var end = Math.Min(target, Max);
        var finished = 0;
        var spent = 0L;
        var steps = 0;
        while (SmileReady < end && finished < maxItems && (steps == 0 || spent < budget))
        {
            if (ceiling && finished > 0 && _smile is not null && _surfaceBuilder is null)
            {
                break;
            }

            var stepBudget = ceiling ? (int)Math.Min(budget - spent, int.MaxValue) : int.MaxValue;
            var (cost, done) = StepItem(stepBudget);
            spent += cost;
            steps++;
            finished += done ? 1 : 0;
        }

        return Ready;
    }

    // Advances the next Smile item by one step of at most about budget phi-equivalents, never
    // into the item after it; returns the phi-equivalents spent and whether the item finished.
    private (long Spent, bool Finished) StepItem(int budget)
    {
        if (_smile is not null)
        {
            _surfaceBuilder ??= new Lab15Surface.Builder(_smile);
            var surfaceCost = _surfaceBuilder.Step(budget);
            if (!_surfaceBuilder.IsComplete)
            {
                return (surfaceCost, false);
            }

            _surface = _surfaceBuilder.Build();
            _surfaceBuilder = null;
            SurfacesComputed++;
            SmileItemsComputed++;
            return (surfaceCost, true);
        }

        _builder ??= new Lab15Smile.Builder(_gridSet!);
        var computed = _builder.Computed;
        var evaluated = _builder.CharacteristicFunctionsEvaluated;
        var cost = _builder.Step(budget);
        CharacteristicFunctionsComputed += _builder.CharacteristicFunctionsEvaluated - evaluated;
        if (_builder.Computed == computed)
        {
            return (cost, false);
        }

        SmileItemsComputed++;
        if (_builder.IsComplete)
        {
            _smile = _builder.Build();
            _builder = null;
            SmilesComputed++;
        }

        return (cost, true);
    }

    private Lab15Snapshot Assemble(int progress, int prefix)
    {
        var onSmile = Tab == Lab15Tab.Smile;
        return new Lab15Snapshot(
            Tab,
            progress,
            prefix,
            _theory!,
            onSmile && prefix >= SmileMaturityItemCount ? _smile : null,
            onSmile && prefix >= SmileMax ? _surface : null,
            onSmile ? null : _paths!.Provisional(progress));
    }

    private void CheckProgress(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }
    }
}
