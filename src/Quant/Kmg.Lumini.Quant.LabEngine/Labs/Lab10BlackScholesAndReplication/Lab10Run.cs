namespace Kmg.Lumini.Quant.LabEngine.Labs;

/// <summary>
/// A LAB10 run: the run of the active tab (spec Q-033, *Types* and *Progress contract*). Tab A has
/// one item, the pricing, so <see cref="Max"/> is 1; tab B is a <see cref="Lab10MonteCarloRun"/>
/// with the path as item; tab C is a <see cref="Lab10HedgeRun"/> with the step as item (spec
/// Q-034). Mutable with a single owner.
/// </summary>
/// <remarks>
/// <see cref="Retarget"/> forwards only to the active tab's sub-run; a sub-run retargeted when its
/// tab becomes active again with unchanged inputs keeps its <see cref="Ready"/>. Every snapshot
/// carries tab A's pricing, computed on demand for the current parameters.
/// </remarks>
public sealed class Lab10Run
{
    private Lab10MonteCarloRun? _monteCarlo;
    private Lab10HedgeRun? _hedge;

    // Tab A: the parameters its item was computed for, and whether it is ready.
    private Lab10Parameters? _priced;
    private bool _pricingReady;

    /// <summary>
    /// Starts a run with <paramref name="parameters"/> and <paramref name="seed"/>, complete, as
    /// <see cref="Update"/> leaves it.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public Lab10Run(Lab10Parameters parameters, Seed seed)
        : this()
    {
        Update(parameters, seed);
    }

    // A run with no inputs; a caller retargets it before any use.
    private Lab10Run()
    {
        Parameters = null!;
    }

    /// <summary>
    /// Creates a run retargeted to <paramref name="parameters"/> and <paramref name="seed"/> that
    /// has computed nothing: <see cref="Ready"/> is 0.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public static Lab10Run Unfilled(Lab10Parameters parameters, Seed seed)
    {
        var run = new Lab10Run();
        run.Retarget(parameters, seed);
        return run;
    }

    /// <summary>The current parameters.</summary>
    public Lab10Parameters Parameters { get; private set; }

    /// <summary>The current seed.</summary>
    public Seed Seed { get; private set; }

    /// <summary>The active tab.</summary>
    public Lab10Tab Tab => Parameters.Tab;

    /// <summary>
    /// The largest progress on the active tab: 1 on tab A, N on tab B, the step count n on tab C
    /// (0 when tab C is disabled).
    /// </summary>
    public int Max => Tab switch
    {
        Lab10Tab.Price => 1,
        Lab10Tab.MonteCarlo => _monteCarlo!.Max,
        _ => _hedge!.Max,
    };

    /// <summary>
    /// The ready prefix on the active tab: 0 or 1 on tab A, the paths folded on tab B, the steps
    /// every hedged path is folded to on tab C.
    /// </summary>
    public int Ready => Tab switch
    {
        Lab10Tab.Price => _pricingReady ? 1 : 0,
        Lab10Tab.MonteCarlo => _monteCarlo!.Ready,
        _ => _hedge!.Ready,
    };

    /// <summary><c>true</c> when the active tab is complete: <see cref="Ready"/> equals <see cref="Max"/>.</summary>
    public bool IsComplete => Ready == Max;

    /// <summary>
    /// Tab B's run once tab B has been active, <c>null</c> before: the page reads the running
    /// estimate's trace from it, as it reads <see cref="HedgeRun"/> (spec Q-035, *The per-lab
    /// contract*).
    /// </summary>
    public Lab10MonteCarloRun? MonteCarloRun => _monteCarlo;

    /// <summary>
    /// Tab C's run once tab C has been active, <c>null</c> before: the page reads path 1's series
    /// from it (spec Q-034, Open questions 13).
    /// </summary>
    public Lab10HedgeRun? HedgeRun => _hedge;

    // The items computed so far on every tab: tab A's pricing items, tab B's paths and tab C's
    // path-steps.
    internal long ItemsComputed => PricingItems + (_monteCarlo?.ItemsComputed ?? 0) + (_hedge?.ItemsComputed ?? 0);

    // The bytes of the sub-runs' retained buffers; a test reads it against ENG-65.
    internal long BufferBytes => (_monteCarlo?.BufferBytes ?? 0) + (_hedge?.BufferBytes ?? 0);

    // Tab A's items computed so far.
    internal long PricingItems { get; private set; }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> and fills the
    /// active tab completely: <see cref="Retarget"/>, then <see cref="Fill"/> to <see cref="Max"/>.
    /// Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Update(Lab10Parameters parameters, Seed seed)
    {
        Retarget(parameters, seed);
        Fill(Max, int.MaxValue);
    }

    /// <summary>
    /// Moves the run to <paramref name="parameters"/> and <paramref name="seed"/> without computing
    /// any item, forwarding only to the active tab's sub-run: on tab A a change of the option or the
    /// market makes <see cref="Ready"/> 0; on tab B <see cref="Lab10MonteCarloRun.Retarget"/>; on
    /// tab C <see cref="Lab10HedgeRun.Retarget"/>.
    /// Nothing changes when it throws.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="parameters"/> is null.</exception>
    /// <exception cref="ArgumentException">A parameter value is not valid.</exception>
    public void Retarget(Lab10Parameters parameters, Seed seed)
    {
        // Checked before any state changes, so a throw leaves the run as it was.
        Lab10MonteCarloRun.Check(parameters);

        switch (parameters.Tab)
        {
            case Lab10Tab.Price:
                if (_priced is null || !SamePricing(_priced, parameters))
                {
                    _pricingReady = false;
                }

                _priced = parameters;
                break;
            case Lab10Tab.MonteCarlo:
                if (_monteCarlo is null)
                {
                    _monteCarlo = Lab10MonteCarloRun.Unfilled(parameters, seed);
                }
                else
                {
                    _monteCarlo.Retarget(parameters, seed);
                }

                break;
            case Lab10Tab.Hedging:
                if (_hedge is null)
                {
                    _hedge = Lab10HedgeRun.Unfilled(parameters, seed);
                }
                else
                {
                    _hedge.Retarget(parameters, seed);
                }

                break;
        }

        Parameters = parameters;
        Seed = seed;
    }

    /// <summary>
    /// Extends the active tab's ready prefix towards <c>min(target, Max)</c>, at most
    /// <paramref name="maxItems"/> items: tab A's one item, tab B's paths, tab C's M per step. Returns the new
    /// <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="target"/> or <paramref name="maxItems"/> is negative.</exception>
    public int Fill(int target, int maxItems)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(target);
        ArgumentOutOfRangeException.ThrowIfNegative(maxItems);

        switch (Tab)
        {
            case Lab10Tab.Price:
                if (!_pricingReady && target >= 1 && maxItems >= 1)
                {
                    // The pricing is computed on demand by every snapshot; the item marks it ready.
                    _pricingReady = true;
                    PricingItems += 1;
                }

                break;
            case Lab10Tab.MonteCarlo:
                _monteCarlo!.Fill(target, maxItems);
                break;
            case Lab10Tab.Hedging:
                _hedge!.Fill(target, maxItems);
                break;
        }

        return Ready;
    }

    /// <summary>The snapshot at <paramref name="progress"/> on the active tab: fresh objects the caller owns.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="progress"/> is above <see cref="Ready"/>.</exception>
    public Lab10Snapshot Snapshot(int progress)
    {
        CheckProgress(progress);
        if (progress > Ready)
        {
            throw new InvalidOperationException(
                $"The progress {progress} is above the ready prefix {Ready}; fill the run first.");
        }

        var monteCarlo = Tab == Lab10Tab.MonteCarlo ? _monteCarlo!.Snapshot(progress) : null;
        var hedge = Tab == Lab10Tab.Hedging ? _hedge!.Snapshot(progress) : null;
        return new Lab10Snapshot(Tab, Lab10Pricing.For(Parameters), monteCarlo, hedge, progress, progress);
    }

    /// <summary>
    /// The snapshot to draw at <paramref name="progress"/> while the active tab is still filling:
    /// every value at <c>min(progress, Ready)</c>. Equals <see cref="Snapshot"/> when
    /// <paramref name="progress"/> is at most <see cref="Ready"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="progress"/> is outside <c>0..Max</c>.</exception>
    public Lab10Snapshot Provisional(int progress)
    {
        CheckProgress(progress);
        var monteCarlo = Tab == Lab10Tab.MonteCarlo ? _monteCarlo!.Provisional(progress) : null;
        var hedge = Tab == Lab10Tab.Hedging ? _hedge!.Provisional(progress) : null;
        return new Lab10Snapshot(
            Tab, Lab10Pricing.For(Parameters), monteCarlo, hedge, progress, Math.Min(progress, Ready));
    }

    // Tab A depends on the option and the market only (Domain item 5).
    private static bool SamePricing(Lab10Parameters current, Lab10Parameters next) =>
        current.Type == next.Type
        && current.Spot.Equals(next.Spot)
        && current.Strike.Equals(next.Strike)
        && current.Maturity.Equals(next.Maturity)
        && current.Rate.Equals(next.Rate)
        && current.Volatility.Equals(next.Volatility);

    private void CheckProgress(int progress)
    {
        if (progress < 0 || progress > Max)
        {
            throw new ArgumentOutOfRangeException(nameof(progress), progress, "The progress must be 0..Max.");
        }
    }
}
