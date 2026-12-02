using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB10's chart model (spec Q-035, *Page and island*; spec Q-036): the active tab's model behind
/// one type the stage frame packs and draws - <see cref="Lab10PriceChartModel"/> on Price (layout
/// v12, <see cref="StageLayout.KindOptionValue"/>), <see cref="Lab10MonteCarloChartModel"/> on Monte
/// Carlo (<see cref="StageLayout.KindMonteCarloPricing"/>) and <see cref="Lab10HedgeChartModel"/> on
/// Hedging (<see cref="StageLayout.KindHedge"/>). It dispatches on the tab; a reusable model holds
/// one reusable model per tab, so a tab switch reuses the target tab's buffers.
/// </summary>
public sealed class Lab10ChartModel : ILabChartModel
{
    private readonly bool _reusable;
    private readonly Lab10PriceChartModel? _reusablePrice;
    private readonly Lab10MonteCarloChartModel? _reusableMonteCarlo;
    private readonly Lab10HedgeChartModel? _reusableHedge;
    private Lab10PriceChartModel? _price;
    private Lab10MonteCarloChartModel? _monteCarlo;
    private Lab10HedgeChartModel? _hedge;

    private Lab10ChartModel(bool reusable)
    {
        _reusable = reusable;
        if (reusable)
        {
            _reusablePrice = Lab10PriceChartModel.Reusable();
            _reusableMonteCarlo = Lab10MonteCarloChartModel.Reusable();
            _reusableHedge = Lab10HedgeChartModel.Reusable();
        }
    }

    /// <summary>The tab drawn: <see cref="Lab10Tab.Price"/>, <see cref="Lab10Tab.MonteCarlo"/> or <see cref="Lab10Tab.Hedging"/>.</summary>
    public Lab10Tab Tab => _price is not null ? Lab10Tab.Price : _hedge is not null ? Lab10Tab.Hedging : Lab10Tab.MonteCarlo;

    /// <summary>The Price chart; null on another tab.</summary>
    public Lab10PriceChartModel? Price => _price;

    /// <summary>The Monte Carlo charts; null on another tab.</summary>
    public Lab10MonteCarloChartModel? MonteCarlo => _monteCarlo;

    /// <summary>The Hedging charts; null on another tab.</summary>
    public Lab10HedgeChartModel? Hedge => _hedge;

    /// <summary><c>true</c> for a model one stage frame rewrites with <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>The stage tag of the active tab's model.</summary>
    public StageTagKind TagKind => _price is { } price ? price.TagKind : _hedge is { } hedge ? hedge.TagKind : Active.TagKind;

    /// <summary>
    /// The axes of <paramref name="parameters"/> for tabs A and B (<see cref="Lab10Axes"/>): the Price
    /// chart's (<see cref="Lab10PriceChartModel.AxesFor"/>) and the Monte Carlo charts'
    /// (<see cref="Lab10MonteCarloChartModel.AxesFor"/>), from the model values only; tab C's group
    /// is NaN here, so a Hedging chart computes it (<see cref="Lab10HedgeChartModel.AxesFor"/>).
    /// </summary>
    public static Lab10Axes AxesFor(Lab10Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var (spotMin, spotMax, valueMax) = Lab10PriceChartModel.AxesFor(parameters);
        var (pathsXMax, estimateMin, estimateMax, terminalMin, terminalMax) = Lab10MonteCarloChartModel.AxesFor(parameters);
        return new Lab10Axes(spotMin, spotMax, valueMax, pathsXMax, estimateMin, estimateMax, terminalMin, terminalMax);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/> for the tab of <paramref name="parameters"/>;
    /// the axes are <paramref name="axes"/>, or <see cref="AxesFor"/> of <paramref name="parameters"/>
    /// (on Hedging a NaN tab C field is computed).
    /// </summary>
    /// <exception cref="ArgumentException">The snapshot is another tab's.</exception>
    public static Lab10ChartModel From(
        Lab10Snapshot snapshot,
        Lab10Parameters parameters,
        ILab10Computation computation,
        Lab10Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab10ChartModel(reusable: false);
        switch (TabOf(parameters))
        {
            case Lab10Tab.Price:
                model._price = Lab10PriceChartModel.From(snapshot, parameters, axes);
                break;
            case Lab10Tab.MonteCarlo:
                model._monteCarlo = Lab10MonteCarloChartModel.From(snapshot, parameters, computation, axes, compact);
                break;
            default:
                model._hedge = Lab10HedgeChartModel.From(snapshot, parameters, computation, axes, compact);
                break;
        }

        return model;
    }

    /// <summary>
    /// The model of <paramref name="parameters"/> at <paramref name="progress"/> with no computed
    /// data: on Price <see cref="Lab10PriceChartModel.NotComputed"/> (no DEC-54 caption: the Price
    /// tab has no work level), on Monte Carlo <see cref="Lab10MonteCarloChartModel.NotComputed"/> and
    /// on Hedging <see cref="Lab10HedgeChartModel.NotComputed"/>, with the caption when
    /// <paramref name="caption"/>.
    /// </summary>
    public static Lab10ChartModel NotComputed(
        Lab10Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab10Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var model = new Lab10ChartModel(reusable: false);
        switch (TabOf(parameters))
        {
            case Lab10Tab.Price:
                model._price = Lab10PriceChartModel.NotComputed(parameters, progress, axes);
                break;
            case Lab10Tab.MonteCarlo:
                model._monteCarlo = Lab10MonteCarloChartModel.NotComputed(parameters, progress, caption, compact, axes);
                break;
            default:
                model._hedge = Lab10HedgeChartModel.NotComputed(parameters, progress, caption, compact, axes);
                break;
        }

        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab10ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the chart of <paramref name="snapshot"/> for the tab of
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), in that tab's reused model. Returns this model.
    /// </summary>
    /// <exception cref="ArgumentException">The snapshot is another tab's.</exception>
    public Lab10ChartModel Update(
        Lab10Snapshot snapshot,
        Lab10Parameters parameters,
        ILab10Computation computation,
        Lab10Axes axes,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        var tab = TabOf(parameters);
        _price = tab == Lab10Tab.Price ? _reusablePrice!.Update(snapshot, parameters, axes) : null;
        _monteCarlo = tab == Lab10Tab.MonteCarlo ? _reusableMonteCarlo!.Update(snapshot, parameters, computation, axes, compact) : null;
        _hedge = tab == Lab10Tab.Hedging ? _reusableHedge!.Update(snapshot, parameters, computation, axes, compact) : null;

        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab10ChartModel Copy() =>
        new(reusable: false) { _price = _price?.Copy(), _monteCarlo = _monteCarlo?.Copy(), _hedge = _hedge?.Copy() };

    /// <summary>The active tab's model packed per layout v12 (kind 10, 11 or 12), as its own <c>Pack</c>.</summary>
    public Lab01PackedChart Pack(bool updating = false) =>
        _price is { } price ? price.Pack(updating) : _hedge is { } hedge ? hedge.Pack(updating) : Active.Pack(updating);

    /// <summary>Reads an immutable model back from arrays packed per layout v12's kind 10, 11 or 12; anything else throws.</summary>
    public static Lab10ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        return layout[StageLayout.KindIndex] switch
        {
            StageLayout.KindOptionValue => new Lab10ChartModel(reusable: false) { _price = Lab10PriceChartModel.Unpack(geometry, layout) },
            StageLayout.KindMonteCarloPricing => new Lab10ChartModel(reusable: false) { _monteCarlo = Lab10MonteCarloChartModel.Unpack(geometry, layout) },
            StageLayout.KindHedge => new Lab10ChartModel(reusable: false) { _hedge = Lab10HedgeChartModel.Unpack(geometry, layout) },
            _ => throw new ArgumentException("The layout is none of the option value, Monte Carlo pricing and hedge kinds.", nameof(layout)),
        };
    }

    private Lab10MonteCarloChartModel Active =>
        _monteCarlo ?? throw new InvalidOperationException("The model holds no chart yet; update it first.");

    // Price, Monte Carlo or Hedging.
    private static Lab10Tab TabOf(Lab10Parameters parameters) => parameters.Tab switch
    {
        Lab10Tab.Price => Lab10Tab.Price,
        Lab10Tab.MonteCarlo => Lab10Tab.MonteCarlo,
        Lab10Tab.Hedging => Lab10Tab.Hedging,
        _ => throw new ArgumentException("LAB10 draws the Price, Monte Carlo and Hedging tabs only.", nameof(parameters)),
    };
}
