using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB08's held axes (spec Q-029, *The per-lab contract*, DEC-218, DEC-229): the paths chart's x
/// range <c>[0, Horizon]</c> and y range <c>[PriceMin, PriceMax]</c>, and the distribution chart's
/// x range <c>[DistributionMin, DistributionMax]</c>. A continuous S0, sigma, nu or T drag holds
/// all five at the drag-start values (<see cref="Lab08ChartModel.AxesFor"/>).
/// </summary>
public readonly record struct Lab08Axes(double Horizon, double PriceMin, double PriceMax, double DistributionMin, double DistributionMax);

/// <summary>
/// LAB08's charts in data units (spec Q-029, *Stage module: layout v9 and the Brownian kind*, *The
/// paths chart*, *The distribution chart*, *The increments row*): from the shown
/// <see cref="Lab08Snapshot"/> and the computation's <see cref="ILab08Computation.Brownian"/> and
/// moments (or the parameters alone, the DEC-54 model with NoData) to the time grid, the first 200
/// paths' sums B, the band, the price bars and density, the increment densities and the moments of
/// W; packed into the two arrays of <c>draw</c> (layout v9, <see cref="StageLayout.KindBrownian"/>)
/// and read back by <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Sums, not prices</b> (DEC-217): the model stores <c>B = W / sqrt(T / K)</c> for each
/// drawn point and the module computes <c>t = k T / K</c>, <c>W = sqrt(T / K) B</c>, the price
/// <c>S0 + nu t + sigma_abs W</c> and the GBM twin from the header's model values. The SVG
/// prerender computes the same values through <see cref="PriceAt"/>. So a model change (S0, sigma,
/// nu, T) re-reads no point: only the header, the band, the bars and the curve change.</para>
/// <para><b>Grid</b>: <see cref="Lab06ChartModel.GridFor"/>(K), every step up to K 799, packed as
/// integer steps. A path's points are its sums at the grid points up to the prefix, then the prefix
/// appended when it is no grid point (LAB02's rule); no points at prefix 0.</para>
/// <para><b>Owned points.</b> The model copies every sum and moment it reads into buffers of its
/// own, so a held view never reads the run. A <see cref="Reusable"/> model reads only the newly
/// covered grid points while the seed, K, M and the computation stay (D1: the moments with the sums,
/// whatever <c>incr</c>); the appended end point is kept while the prefix stays (D4).</para>
/// <para><b>Price bars</b> (DEC-219, D3): always 40 in bin order, each with its own edges and
/// density <c>count / (M x binWidth)</c>; a bar wholly outside the x axis is packed with density 0,
/// its count joins the counters and the y maximum ignores it.</para>
/// <para><b>Compact</b> (a card preview, DEC-147): the paths, the band and the mean line only - no
/// bars, curve, counters, captions, twins or increments.</para>
/// <para><b>SVG stand-in size</b> (DEC-227): the SVG prerender draws each path, twin and the band
/// at the indices <see cref="Lab06ChartModel.SvgPointIndices"/> picks, at most
/// <see cref="StandInMaxPoints"/>.</para>
/// </remarks>
public sealed class Lab08ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the paths chart's viewBox.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the distribution chart's viewBox, at the full width 800 (lab-stage/kinds/brownian.js BrownianDistributionPlotHeight).</summary>
    public const double DistributionViewBoxHeight = 200;

    /// <summary>The height of each small plot's viewBox (increments and moments), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most paths drawn (DS-14).</summary>
    public const int MaxDrawnPaths = 200;

    /// <summary>The most points of the time grid (<see cref="Lab06ChartModel.GridMaxPoints"/>).</summary>
    public const int GridMaxPoints = Lab06ChartModel.GridMaxPoints;

    /// <summary>The most points per path, twin, band edge and band polygon side in the stage's SVG stand-in (DEC-227).</summary>
    public const int SvgMaxPoints = Lab06ChartModel.SvgMaxPoints;

    /// <summary>The most points per path in the stage's SVG stand-in with the GBM twins (DEC-227).</summary>
    public const int GbmSvgMaxPoints = 101;

    /// <summary>The most points per path and band side in a card preview's SVG and the browser's render (DEC-227).</summary>
    public const int CompactSvgMaxPoints = Lab06ChartModel.CompactSvgMaxPoints;

    /// <summary>The y-axis maximum of each density chart is this factor times its tallest mark (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The price bars and the increment bars.</summary>
    public const int BarCount = StageLayout.BrownianBarCount;

    /// <summary>The price density's points, evenly spaced over the distribution's x axis.</summary>
    public const int CurvePointCount = StageLayout.BrownianCurvePointCount;

    /// <summary>The increments chart's x minimum.</summary>
    public const double IncrementMin = -Lab08.IncrementRange;

    /// <summary>The increments chart's x maximum.</summary>
    public const double IncrementMax = Lab08.IncrementRange;

    /// <summary>The width of one increment bin.</summary>
    public const double IncrementBinWidth = (IncrementMax - IncrementMin) / BarCount;

    /// <summary>The moments chart's y range is this many held horizons below 0 ...</summary>
    public const double MomentsBelow = 0.1;

    /// <summary>... up to this many held horizons (DEC-220).</summary>
    public const double MomentsAbove = 1.1;

    // The paths chart's y range is the envelope of S0 + nu t -+ RangeSigmas sigma_abs sqrt(t) (DEC-229).
    private const double RangeSigmas = 2.5;

    private static readonly double[] IncrementTickValues = [-4, -3, -2, -1, 0, 1, 2, 3, 4];

    // The standard normal's peak, the increments chart's least y maximum before the headroom.
    private static readonly double StandardNormalPeak = Lab08Theory.IncrementDensity(0);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];

    private int[] _grid = [];
    private double[] _sums = [];
    private double[] _moments = [];
    private int _stride;
    private double[] _band = [];
    private readonly double[] _priceBars = new double[StageLayout.BrownianBarStride * BarCount];
    private readonly double[] _priceCurve = new double[CurvePointCount];
    private readonly double[] _increments = new double[BarCount];
    private Scalars _s;

    // A reusable model's cache: the run its sums and moments were read from (seed, M, K and the
    // computation), how many grid points are valid, and the prefix the end slot holds (-1: none)
    // with that slot.
    private int _validGrid;
    private int _endSlot = -1;
    private bool _hasRun;
    private Seed _runSeed;
    private int _runPaths;
    private int _runSteps;
    private ILab08Computation? _runComputation;
    private int _endPrefix = -1;

    private Lab08ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>M, the paths.</summary>
    public int PathCount => _s.PathCount;

    /// <summary>K, the steps.</summary>
    public int Steps => _s.Steps;

    /// <summary>D = min(M, 200), the drawn paths; 0 under NoData.</summary>
    public int DrawnPathCount => _s.DrawnPathCount;

    /// <summary>The highlighted path: path 1, index 0.</summary>
    public int HighlightIndex => 0;

    /// <summary>P, the points of each drawn path; 0 at prefix 0 and under NoData.</summary>
    public int PointsPerPath => _s.PointsPerPath;

    /// <summary>The steps shown, <c>k</c>.</summary>
    public int Progress => _s.Progress;

    /// <summary>The steps the drawing covers: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix => _s.Prefix;

    /// <summary>True when the drawing covers fewer steps than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>True for the prerendered DEC-54 model: it carries the above-level caption (flag bit 6).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The caption of the prerendered DEC-54 model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>True for the DEC-54 model (<see cref="NotComputed"/>): no paths, bars or counters (flag bit 0).</summary>
    public bool NoData => _s.NoData;

    /// <summary>True when the prefix is 0 (flag bit 1): no price curve, no increment bars.</summary>
    public bool IsStepZero => Prefix == 0;

    /// <summary>True when the GBM twins are drawn: the overlay on and its volatility defined, not compact (flag bit 2).</summary>
    public bool HasGbmTwins => _s.HasGbmTwins;

    /// <summary>True when the overlay is on and its volatility undefined (flag bit 3, DEC-209): the caption says why there is none.</summary>
    public bool IsGbmUndefined => _s.IsGbmUndefined;

    /// <summary>True when the increments row is shown: <c>incr</c> on, not compact (flag bit 4).</summary>
    public bool HasIncrements => _s.HasIncrements;

    /// <summary>True when 0 is in the paths chart's y range (flag bit 5): the zero line is drawn.</summary>
    public bool IsZeroInRange => YMin <= 0 && YMax >= 0;

    /// <summary>True for a card preview's model: the paths, the band and the mean line only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The paths chart's x minimum: 0.</summary>
    public double XMin => 0;

    /// <summary>The paths chart's x maximum: the axis horizon (<see cref="AxesFor"/> unless held).</summary>
    public double XMax => _s.XMax;

    /// <summary>The paths chart's y minimum (<see cref="AxesFor"/> unless held).</summary>
    public double YMin => _s.YMin;

    /// <summary>The paths chart's y maximum (<see cref="AxesFor"/> unless held).</summary>
    public double YMax => _s.YMax;

    /// <summary>The axes this model is drawn on.</summary>
    public Lab08Axes Axes => new(XMax, YMin, YMax, DistributionXMin, DistributionXMax);

    /// <summary>S0, the model's initial price.</summary>
    public double InitialPrice => _s.InitialPrice;

    /// <summary>nu, the model's drift.</summary>
    public double Drift => _s.Drift;

    /// <summary>sigma_abs, the model's volatility.</summary>
    public double Volatility => _s.Volatility;

    /// <summary>sigma_g, the GBM volatility: defined whatever the toggle, 0 when undefined (never NaN).</summary>
    public double GbmVolatility => _s.GbmVolatility;

    /// <summary>mu, the GBM drift: defined whatever the toggle, 0 when undefined (never NaN).</summary>
    public double GbmDrift => _s.GbmDrift;

    /// <summary>T, the model horizon (the times are <c>k T / K</c>; <see cref="XMax"/> may be held).</summary>
    public double Horizon => _s.Horizon;

    /// <summary>The time step <c>dt = T / K</c>, as the module computes it.</summary>
    public double TimeStep => Horizon / Steps;

    /// <summary>The sums' scale <c>sqrt(T / K)</c>: <c>W = scale B</c>.</summary>
    public double Scale => Math.Sqrt(TimeStep);

    /// <summary>The distribution chart's x minimum (<see cref="AxesFor"/> unless held): the engine's price range (DEC-229).</summary>
    public double DistributionXMin => _s.DistributionXMin;

    /// <summary>The distribution chart's x maximum (<see cref="AxesFor"/> unless held).</summary>
    public double DistributionXMax => _s.DistributionXMax;

    /// <summary>The distribution chart's y maximum: <see cref="Headroom"/> times the larger of the tallest bar inside the axis and the curve's peak.</summary>
    public double PriceYMax => _s.PriceYMax;

    /// <summary>The increments chart's y maximum: <see cref="Headroom"/> times the larger of the tallest bar and the standard normal's peak.</summary>
    public double IncrementYMax => _s.IncrementYMax;

    /// <summary>The moments chart's y minimum, <c>-0.1</c> times the held horizon (DEC-220).</summary>
    public double MomentsYMin => -MomentsBelow * XMax;

    /// <summary>The moments chart's y maximum, <c>1.1</c> times the held horizon (DEC-220).</summary>
    public double MomentsYMax => MomentsAbove * XMax;

    /// <summary>The prices below the distribution's axis or the engine's range; 0 under NoData and compact.</summary>
    public int PriceBelow => _s.PriceBelow;

    /// <summary>The prices above the distribution's axis or the engine's range; 0 under NoData and compact.</summary>
    public int PriceAbove => _s.PriceAbove;

    /// <summary>The increments below -4; 0 under NoData and with the increments off.</summary>
    public int IncrementBelow => _s.IncrementBelow;

    /// <summary>The increments above 4; 0 under NoData and with the increments off.</summary>
    public int IncrementAbove => _s.IncrementAbove;

    /// <summary>True when the counters and bars are drawn: NoData clear, not compact.</summary>
    public bool HasCounters => !NoData && !IsCompact;

    /// <summary>True when the price curve is drawn: prefix above 0, not compact.</summary>
    public bool HasPriceCurve => !IsStepZero && !IsCompact;

    /// <summary>True when the increment bars are drawn: the row on, prefix above 0, NoData clear.</summary>
    public bool HasIncrementBars => HasIncrements && !IsStepZero && !NoData;

    /// <summary>"◂ {PriceBelow} below" when the counters are drawn and there are any; null otherwise.</summary>
    public string? PriceBelowLabel(Lab08Text lab08) => HasCounters && PriceBelow > 0 ? lab08.Below(PriceBelow) : null;

    /// <summary>"above {PriceAbove} ▸" when the counters are drawn and there are any; null otherwise.</summary>
    public string? PriceAboveLabel(Lab08Text lab08) => HasCounters && PriceAbove > 0 ? lab08.Above(PriceAbove) : null;

    /// <summary>"◂ {IncrementBelow} below" on the increments chart; null when none or not drawn.</summary>
    public string? IncrementBelowLabel(Lab08Text lab08) => HasIncrements && !NoData && IncrementBelow > 0 ? lab08.Below(IncrementBelow) : null;

    /// <summary>"above {IncrementAbove} ▸" on the increments chart; null when none or not drawn.</summary>
    public string? IncrementAboveLabel(Lab08Text lab08) => HasIncrements && !NoData && IncrementAbove > 0 ? lab08.Above(IncrementAbove) : null;

    /// <summary>
    /// The paths chart's caption row, joined with " · ": "Showing 200 of {M} paths" when M &gt; 200
    /// and paths are drawn, the GBM caption (flag bit 3, DEC-209) and the DEC-54 caption (flag bit
    /// 6); null when there is none, and in a compact model.
    /// </summary>
    public string? PathsCaption(LabText text, Lab08Text lab08)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsCompact)
        {
            return null;
        }

        var captions = new List<string>(3);
        if (!NoData && PathCount > DrawnPathCount)
        {
            captions.Add(lab08.ShowingPaths(PathCount));
        }

        if (IsGbmUndefined)
        {
            captions.Add(lab08.GbmUndefinedCaption);
        }

        if (HasCaption)
        {
            captions.Add(text.AboveLevelCaption);
        }

        return captions.Count == 0 ? null : string.Join(Lab08Text.CaptionSeparator, captions);
    }

    /// <summary>
    /// The distribution chart's caption, "At t = {t} years, step {k} of {K}" with k the prefix and
    /// t its time; null in a compact model.
    /// </summary>
    public string? DistributionCaption(Lab08Text lab08) => IsCompact ? null : lab08.DistributionCaption(Prefix * Horizon / Steps, Prefix, Steps);

    /// <summary>The increments chart's caption: "No steps yet." at prefix 0 with the row on; null otherwise.</summary>
    public string? IncrementsCaption(Lab08Text lab08) => HasIncrements && IsStepZero ? lab08.NoStepsYet : null;

    /// <summary>The time grid's points as integer steps, ascending: from K only.</summary>
    public IReadOnlyList<int> Grid => _grid;

    /// <summary>
    /// The 40 price bars in bin order, each with its own edges and its density (0 for a bar wholly
    /// outside the axis, under NoData and in a compact model).
    /// </summary>
    public IReadOnlyList<ChartBar> PriceBars
    {
        get
        {
            var bars = new ChartBar[BarCount];
            for (var b = 0; b < BarCount; b++)
            {
                var at = StageLayout.BrownianBarStride * b;
                bars[b] = new ChartBar(_priceBars[at], _priceBars[at + 1], _priceBars[at + 2]);
            }

            return bars;
        }
    }

    /// <summary>The price density's 241 values, evenly spaced over the distribution's x axis; all 0 at prefix 0 and in a compact model.</summary>
    public IReadOnlyList<double> PriceDensities => _priceCurve;

    /// <summary>The price density as points (x, density) over the distribution's x axis; empty when <see cref="HasPriceCurve"/> is false.</summary>
    public IReadOnlyList<ChartPoint> PriceCurve
    {
        get
        {
            if (!HasPriceCurve)
            {
                return [];
            }

            var points = new ChartPoint[CurvePointCount];
            for (var c = 0; c < CurvePointCount; c++)
            {
                points[c] = new ChartPoint(CurveX(c), _priceCurve[c]);
            }

            return points;
        }
    }

    /// <summary>The 40 increment densities <c>count / (k M x 0.2)</c>; all 0 at prefix 0, under NoData and with the row off.</summary>
    public IReadOnlyList<double> IncrementDensities => _increments;

    /// <summary>The 40 increment bars on [-4, 4], 0.2 wide, density heights; empty when <see cref="HasIncrementBars"/> is false.</summary>
    public IReadOnlyList<ChartBar> IncrementBars
    {
        get
        {
            if (!HasIncrementBars)
            {
                return [];
            }

            var bars = new ChartBar[BarCount];
            for (var b = 0; b < BarCount; b++)
            {
                var x0 = IncrementMin + (IncrementBinWidth * b);
                bars[b] = new ChartBar(x0, x0 + IncrementBinWidth, _increments[b]);
            }

            return bars;
        }
    }

    /// <summary>
    /// The SVG stand-in's most points per path, twin, band edge and band polygon side (DEC-227):
    /// <see cref="CompactSvgMaxPoints"/> (51) for the browser's render and a card,
    /// <see cref="GbmSvgMaxPoints"/> (101) for the stage's prerender with the GBM twins, else
    /// <see cref="SvgMaxPoints"/> (201).
    /// </summary>
    public static int StandInMaxPoints(bool interactive, bool compact, bool gbm) =>
        interactive || compact ? CompactSvgMaxPoints : gbm ? GbmSvgMaxPoints : SvgMaxPoints;

    /// <summary>
    /// The axes for <paramref name="parameters"/> (DEC-218, DEC-229): the paths chart's x
    /// <c>[0, T]</c> and y the envelope over <c>t</c> in <c>[0, T]</c> of
    /// <c>S0 + nu t -+ 2.5 sigma_abs sqrt(t)</c>; the distribution's x
    /// <see cref="Lab08Theory.PriceRange"/> (DEC-210); from the model values only.
    /// </summary>
    public static Lab08Axes AxesFor(Lab08Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var (lower, upper) = Lab08Theory.For(parameters).PriceRange;
        var (priceMin, priceMax) = Envelope(
            parameters.InitialPrice, parameters.Drift, parameters.Horizon, RangeSigmas * parameters.Volatility);
        return new Lab08Axes(parameters.Horizon, priceMin, priceMax, lower, upper);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the drawn paths' sums and the
    /// moments from <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab08ChartModel From(
        Lab08Snapshot snapshot,
        Lab08Parameters parameters,
        ILab08Computation computation,
        Lab08Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab08ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, seed: null, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set (rule 3): the axes, the mean line and the band, the price density at the
    /// step, the increments' axes and theory; no paths, bars or counters, and the caption when
    /// <paramref name="caption"/> (the prerender keeps it; the live stage passes false).
    /// </summary>
    public static Lab08ChartModel NotComputed(
        Lab08Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab08Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Steps);
        var model = new Lab08ChartModel(reusable: false);
        model.Write(snapshot: null, Lab08Theory.For(parameters), parameters, computation: null, seed: null, progress, progress,
            axes ?? AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab08ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), reading from <paramref name="computation"/> only the sums and moments it does
    /// not hold yet for the run of <paramref name="seed"/>, M and K (see the remarks): a model
    /// change reads none. Call it only in a frame that takes the shown result, while the run is at
    /// those inputs. Returns this model.
    /// </summary>
    public Lab08ChartModel Update(
        Lab08Snapshot snapshot,
        Lab08Parameters parameters,
        ILab08Computation computation,
        Lab08Axes axes,
        Seed seed,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, seed, snapshot.Progress, snapshot.Prefix, axes, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab08ChartModel Copy()
    {
        var copy = new Lab08ChartModel(reusable: false) { _s = _s };
        var d = DrawnPathCount;
        var p = PointsPerPath;
        copy._grid = (int[])_grid.Clone();
        copy._stride = p;
        copy._sums = new double[d * p];
        for (var j = 0; j < d; j++)
        {
            _sums.AsSpan(j * _stride, p).CopyTo(copy._sums.AsSpan(j * p));
        }

        copy._moments = _moments.AsSpan(0, StageLayout.BrownianMomentStride * p).ToArray();
        copy._band = _band.AsSpan(0, _grid.Length).ToArray();
        _priceBars.CopyTo(copy._priceBars, 0);
        _priceCurve.CopyTo(copy._priceCurve, 0);
        _increments.CopyTo(copy._increments, 0);
        return copy;
    }

    /// <summary>The step k of point <paramref name="i"/> of every drawn path: a grid point, or the prefix for the last.</summary>
    public int PathK(int i)
    {
        CheckIndex(i, PointsPerPath);
        return i == PointsPerPath - 1 ? Prefix : _grid[i];
    }

    /// <summary>The time of point <paramref name="i"/> of every drawn path, <c>k dt</c> as the module computes it.</summary>
    public double PathTime(int i) => PathK(i) * TimeStep;

    /// <summary>The sum B of drawn path <paramref name="path"/> (path <c>path + 1</c>) at its point <paramref name="i"/>.</summary>
    public double PathSum(int path, int i)
    {
        CheckIndex(path, DrawnPathCount);
        CheckIndex(i, PointsPerPath);
        return _sums[(path * _stride) + i];
    }

    /// <summary>
    /// The price of drawn path <paramref name="path"/> at its point <paramref name="i"/>, Bachelier's
    /// or with <paramref name="twin"/> the GBM twin's, from its sum B as the module computes it
    /// (<see cref="PriceAt"/>); not finite when the twin overflows.
    /// </summary>
    public double PathPrice(int path, int i, bool twin = false) =>
        PriceAt(PathTime(i), Scale * PathSum(path, i), twin);

    /// <summary>
    /// The price at time <paramref name="t"/> on the Brownian value <paramref name="w"/>, as the
    /// module's brownianPrice: <c>S0 + nu t + sigma_abs w</c>, or with <paramref name="twin"/>
    /// <c>S0 exp((mu - sigma_g^2 / 2) t + sigma_g w)</c> from the header's values (DEC-217). The
    /// one C# helper the SVG prerender transforms the sums with.
    /// </summary>
    public double PriceAt(double t, double w, bool twin) =>
        twin
            ? InitialPrice * Math.Exp(((GbmDrift - (0.5 * GbmVolatility * GbmVolatility)) * t) + (GbmVolatility * w))
            : InitialPrice + (Drift * t) + (Volatility * w);

    /// <summary>The packed mean of B over all paths at point <paramref name="i"/>: the mean of W divided by the scale; NaN when undefined.</summary>
    public double MomentMeanSum(int i)
    {
        CheckIndex(i, PointsPerPath);
        return _moments[StageLayout.BrownianMomentStride * i];
    }

    /// <summary>The packed variance of B over all paths at point <paramref name="i"/>: the variance of W divided by the scale squared; NaN when undefined.</summary>
    public double MomentVarianceSum(int i)
    {
        CheckIndex(i, PointsPerPath);
        return _moments[(StageLayout.BrownianMomentStride * i) + 1];
    }

    /// <summary>The mean of W at point <paramref name="i"/>, scaled back as the module does; NaN (a gap) when undefined.</summary>
    public double MeanOfW(int i) => MomentMeanSum(i) * Scale;

    /// <summary>The variance of W at point <paramref name="i"/>, scaled back as the module does; NaN (a gap) when undefined.</summary>
    public double VarianceOfW(int i) => MomentVarianceSum(i) * TimeStep;

    /// <summary>The time of grid point <paramref name="i"/>, <c>k_i dt</c>.</summary>
    public double GridTime(int i)
    {
        CheckIndex(i, _grid.Length);
        return _grid[i] * TimeStep;
    }

    /// <summary>The band half width <c>2 sigma_abs sqrt(t_i)</c> at grid point <paramref name="i"/>.</summary>
    public double BandHalfWidth(int i)
    {
        CheckIndex(i, _grid.Length);
        return _band[i];
    }

    /// <summary>The mean line <c>S0 + nu t</c> at time <paramref name="t"/>.</summary>
    public double MeanAt(double t) => InitialPrice + (Drift * t);

    /// <summary>The x of the price curve's point <paramref name="c"/>: the module's <c>xMin + (xMax - xMin) c / 240</c>.</summary>
    public double CurveX(int c) => DistributionXMin + ((DistributionXMax - DistributionXMin) * c / (CurvePointCount - 1));

    /// <summary>The x of time <paramref name="t"/> on the paths chart's 800-wide viewBox.</summary>
    public double ViewX(double t) => (t - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The y of a price on the paths chart's 400-high viewBox (0 at the top).</summary>
    public double ViewY(double s) => ViewBoxHeight - ((s - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x of a price on the distribution chart's 800-wide viewBox.</summary>
    public double DistributionViewX(double s) => (s - DistributionXMin) / (DistributionXMax - DistributionXMin) * ViewBoxWidth;

    /// <summary>The y of a density on the distribution chart's 200-high viewBox (0 at the top).</summary>
    public double DistributionViewY(double y) => DistributionViewBoxHeight - (y / PriceYMax * DistributionViewBoxHeight);

    /// <summary>The x of a shock on the increments chart's 800-wide viewBox.</summary>
    public double IncrementsViewX(double z) => (z - IncrementMin) / (IncrementMax - IncrementMin) * ViewBoxWidth;

    /// <summary>The y of a density on the increments chart's 400-high viewBox (0 at the top).</summary>
    public double IncrementsViewY(double y) => SmallPlotViewBoxHeight - (y / IncrementYMax * SmallPlotViewBoxHeight);

    /// <summary>The x of time <paramref name="t"/> on the moments chart's 800-wide viewBox.</summary>
    public double MomentsViewX(double t) => (t - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The y of a moment on the moments chart's 400-high viewBox (0 at the top).</summary>
    public double MomentsViewY(double v) => SmallPlotViewBoxHeight - ((v - MomentsYMin) / (MomentsYMax - MomentsYMin) * SmallPlotViewBoxHeight);

    /// <summary>The paths chart's x ticks: about 8 round times over [0, XMax].</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8);

    /// <summary>The paths chart's y ticks (about 5).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5);

    /// <summary>The distribution chart's x ticks: about 8 round prices over its axis.</summary>
    public IReadOnlyList<double> DistributionXTicks() => ChartTicks.For(DistributionXMin, DistributionXMax, target: 8);

    /// <summary>The distribution chart's y ticks (about 5, above zero).</summary>
    public IReadOnlyList<double> DistributionYTicks() =>
        ChartTicks.For(0, PriceYMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>The increments chart's x ticks: -4 .. 4; none with the row off.</summary>
    public IReadOnlyList<double> IncrementsXTicks() => HasIncrements ? IncrementTickValues : [];

    /// <summary>The increments chart's y ticks (about 5, above zero); none with the row off.</summary>
    public IReadOnlyList<double> IncrementsYTicks() =>
        HasIncrements ? ChartTicks.For(0, IncrementYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>The moments chart's x ticks (about 5 over [0, XMax]); none with the row off.</summary>
    public IReadOnlyList<double> MomentsXTicks() => HasIncrements ? ChartTicks.For(XMin, XMax, target: 5) : [];

    /// <summary>The moments chart's y ticks (about 5 over its range); none with the row off.</summary>
    public IReadOnlyList<double> MomentsYTicks() => HasIncrements ? ChartTicks.For(MomentsYMin, MomentsYMax, target: 5) : [];

    /// <summary>
    /// The paths chart's y label ticks (spec Q-027 rule 9, DS-20, as LAB02's): <see cref="YTicks"/>
    /// with each unlabelled axis end added (<see cref="ChartTicks.WithEnds"/>); an added end gets a
    /// tick mark and its <see cref="ChartTicks.EndLabel"/>, never a grid line.
    /// </summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>The paths chart's x label ticks: <see cref="XTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>The moments chart's x label ticks: <see cref="MomentsXTicks"/> with both ends labelled; none with the row off.</summary>
    public IReadOnlyList<double> MomentsXLabelTicks() =>
        HasIncrements ? ChartTicks.WithEnds(MomentsXTicks(), XMin, XMax) : [];

    /// <summary>The distribution chart's x label ticks: <see cref="DistributionXTicks"/> with both ends labelled (DS-20).</summary>
    public IReadOnlyList<double> DistributionXLabelTicks() =>
        ChartTicks.WithEnds(DistributionXTicks(), DistributionXMin, DistributionXMax);

    /// <summary>The distribution chart's y label ticks: <see cref="DistributionYTicks"/> with 0 and the maximum labelled (DS-20).</summary>
    public IReadOnlyList<double> DistributionYLabelTicks() => ChartTicks.WithEnds(DistributionYTicks(), 0, PriceYMax);

    /// <summary>The increments chart's y label ticks: <see cref="IncrementsYTicks"/> with 0 and the maximum labelled (DS-20); none with the row off.</summary>
    public IReadOnlyList<double> IncrementsYLabelTicks() =>
        HasIncrements ? ChartTicks.WithEnds(IncrementsYTicks(), 0, IncrementYMax) : [];

    /// <summary>The moments chart's y label ticks: <see cref="MomentsYTicks"/> with both ends labelled (DS-20); none with the row off.</summary>
    public IReadOnlyList<double> MomentsYLabelTicks() =>
        HasIncrements ? ChartTicks.WithEnds(MomentsYTicks(), MomentsYMin, MomentsYMax) : [];

    /// <summary>
    /// The model packed per layout v9's Brownian kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing once sized. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var g = _grid.Length;
        var d = DrawnPathCount;
        var p = PointsPerPath;
        var increments = HasIncrements;
        var gridOffset = StageLayout.BrownianGeometryHeaderLength;
        var sumsOffset = gridOffset + g;
        var bandOffset = sumsOffset + (d * p);
        var priceBarsOffset = bandOffset + g;
        var priceCurveOffset = priceBarsOffset + _priceBars.Length;
        var curveEnd = priceCurveOffset + CurvePointCount;
        var incrementBarsOffset = increments ? curveEnd : 0;
        var momentsOffset = increments ? curveEnd + BarCount : 0;
        var length = increments ? momentsOffset + (StageLayout.BrownianMomentStride * p) : curveEnd;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindBrownian;
        layout[StageLayout.BrownianDrawnPathCountIndex] = d;
        layout[StageLayout.BrownianPointsPerPathIndex] = p;
        layout[StageLayout.BrownianHighlightIndexIndex] = HighlightIndex;
        layout[StageLayout.BrownianPathCountIndex] = PathCount;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.BrownianStepsIndex] = Steps;
        layout[StageLayout.BrownianGridCountIndex] = g;
        layout[StageLayout.BrownianGridOffsetIndex] = gridOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.BrownianSumsOffsetIndex] = sumsOffset;
        layout[StageLayout.BrownianBandOffsetIndex] = bandOffset;
        layout[StageLayout.BrownianPriceBarsOffsetIndex] = priceBarsOffset;
        layout[StageLayout.BrownianPriceCurveOffsetIndex] = priceCurveOffset;
        layout[StageLayout.BrownianIncrementBarsOffsetIndex] = incrementBarsOffset;
        layout[StageLayout.BrownianMomentsOffsetIndex] = momentsOffset;
        layout[StageLayout.BrownianSmallPlotHeightIndex] = increments ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.BrownianPriceBelowIndex] = PriceBelow;
        layout[StageLayout.BrownianPriceAboveIndex] = PriceAbove;
        layout[StageLayout.BrownianIncrementBelowIndex] = IncrementBelow;
        layout[StageLayout.BrownianIncrementAboveIndex] = IncrementAbove;
        layout[StageLayout.BrownianFlagsIndex] = Flags;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.BrownianXMinIndex] = XMin;
        geometry[StageLayout.BrownianXMaxIndex] = XMax;
        geometry[StageLayout.BrownianYMinIndex] = YMin;
        geometry[StageLayout.BrownianYMaxIndex] = YMax;
        geometry[StageLayout.BrownianInitialPriceIndex] = InitialPrice;
        geometry[StageLayout.BrownianDriftIndex] = Drift;
        geometry[StageLayout.BrownianVolatilityIndex] = Volatility;
        geometry[StageLayout.BrownianGbmVolatilityIndex] = GbmVolatility;
        geometry[StageLayout.BrownianGbmDriftIndex] = GbmDrift;
        geometry[StageLayout.BrownianHorizonIndex] = Horizon;
        geometry[StageLayout.BrownianPriceYMaxIndex] = PriceYMax;
        geometry[StageLayout.BrownianIncrementYMaxIndex] = IncrementYMax;
        geometry[StageLayout.BrownianDistributionXMinIndex] = DistributionXMin;
        geometry[StageLayout.BrownianDistributionXMaxIndex] = DistributionXMax;
        for (var i = 0; i < g; i++)
        {
            geometry[gridOffset + i] = _grid[i];
        }

        for (var j = 0; j < d; j++)
        {
            _sums.AsSpan(j * _stride, p).CopyTo(geometry.AsSpan(sumsOffset + (j * p)));
        }

        _band.AsSpan(0, g).CopyTo(geometry.AsSpan(bandOffset));
        _priceBars.CopyTo(geometry.AsSpan(priceBarsOffset));
        _priceCurve.CopyTo(geometry.AsSpan(priceCurveOffset));
        if (increments)
        {
            _increments.CopyTo(geometry.AsSpan(incrementBarsOffset));
            _moments.AsSpan(0, StageLayout.BrownianMomentStride * p).CopyTo(geometry.AsSpan(momentsOffset));
        }

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's Brownian kind; anything else throws. A compact model reads back as a full one.</summary>
    public static Lab08ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.BrownianFlagNoData | StageLayout.BrownianFlagStepZero | StageLayout.BrownianFlagGbm
            | StageLayout.BrownianFlagGbmUndefined | StageLayout.BrownianFlagIncrements | StageLayout.BrownianFlagZeroInRange
            | StageLayout.BrownianFlagHasCaption;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindBrownian
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.BrownianStepsIndex] < 1
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.BrownianStepsIndex]
            || layout[StageLayout.BrownianPathCountIndex] < 1
            || layout[StageLayout.BrownianDrawnPathCountIndex] is < 0 or > MaxDrawnPaths
            || layout[StageLayout.BrownianDrawnPathCountIndex] > layout[StageLayout.BrownianPathCountIndex]
            || layout[StageLayout.BrownianPointsPerPathIndex] < 0
            || layout[StageLayout.BrownianHighlightIndexIndex] != 0
            || layout[StageLayout.BrownianGridCountIndex] != Math.Min(layout[StageLayout.BrownianStepsIndex] + 1, GridMaxPoints)
            || layout[StageLayout.BrownianSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.BrownianPriceBelowIndex] < 0
            || layout[StageLayout.BrownianPriceAboveIndex] < 0
            || layout[StageLayout.BrownianIncrementBelowIndex] < 0
            || layout[StageLayout.BrownianIncrementAboveIndex] < 0
            || layout[StageLayout.BrownianFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var d = layout[StageLayout.BrownianDrawnPathCountIndex];
        var p = layout[StageLayout.BrownianPointsPerPathIndex];
        var g = layout[StageLayout.BrownianGridCountIndex];
        var gridOffset = layout[StageLayout.BrownianGridOffsetIndex];
        var sumsOffset = layout[StageLayout.BrownianSumsOffsetIndex];
        var bandOffset = layout[StageLayout.BrownianBandOffsetIndex];
        var priceBarsOffset = layout[StageLayout.BrownianPriceBarsOffsetIndex];
        var priceCurveOffset = layout[StageLayout.BrownianPriceCurveOffsetIndex];
        var incrementBarsOffset = layout[StageLayout.BrownianIncrementBarsOffsetIndex];
        var momentsOffset = layout[StageLayout.BrownianMomentsOffsetIndex];
        var flags = layout[StageLayout.BrownianFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var increments = (flags & StageLayout.BrownianFlagIncrements) != 0;
        var noData = (flags & StageLayout.BrownianFlagNoData) != 0;
        var curveEnd = priceCurveOffset + CurvePointCount;
        if (gridOffset != StageLayout.BrownianGeometryHeaderLength
            || sumsOffset != gridOffset + g
            || bandOffset != sumsOffset + (d * p)
            || priceBarsOffset != bandOffset + g
            || priceCurveOffset != priceBarsOffset + (StageLayout.BrownianBarStride * BarCount)
            || increments != (layout[StageLayout.BrownianSmallPlotHeightIndex] == SmallPlotViewBoxHeight)
            || incrementBarsOffset != (increments ? curveEnd : 0)
            || momentsOffset != (increments ? curveEnd + BarCount : 0)
            || geometry.Length != (increments ? momentsOffset + (StageLayout.BrownianMomentStride * p) : curveEnd)
            || ((flags & StageLayout.BrownianFlagStepZero) != 0) != (prefix == 0)
            || (prefix == 0 && p != 0)
            || (!increments && (layout[StageLayout.BrownianIncrementBelowIndex] != 0 || layout[StageLayout.BrownianIncrementAboveIndex] != 0))
            || (noData && (d != 0 || p != 0 || layout[StageLayout.BrownianPriceBelowIndex] != 0 || layout[StageLayout.BrownianPriceAboveIndex] != 0
                || layout[StageLayout.BrownianIncrementBelowIndex] != 0 || layout[StageLayout.BrownianIncrementAboveIndex] != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab08ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                PathCount = layout[StageLayout.BrownianPathCountIndex],
                Steps = layout[StageLayout.BrownianStepsIndex],
                DrawnPathCount = d,
                PointsPerPath = p,
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                HasCaption = (flags & StageLayout.BrownianFlagHasCaption) != 0,
                NoData = noData,
                HasGbmTwins = (flags & StageLayout.BrownianFlagGbm) != 0,
                IsGbmUndefined = (flags & StageLayout.BrownianFlagGbmUndefined) != 0,
                HasIncrements = increments,
                PriceBelow = layout[StageLayout.BrownianPriceBelowIndex],
                PriceAbove = layout[StageLayout.BrownianPriceAboveIndex],
                IncrementBelow = layout[StageLayout.BrownianIncrementBelowIndex],
                IncrementAbove = layout[StageLayout.BrownianIncrementAboveIndex],
                XMax = geometry[StageLayout.BrownianXMaxIndex],
                YMin = geometry[StageLayout.BrownianYMinIndex],
                YMax = geometry[StageLayout.BrownianYMaxIndex],
                InitialPrice = geometry[StageLayout.BrownianInitialPriceIndex],
                Drift = geometry[StageLayout.BrownianDriftIndex],
                Volatility = geometry[StageLayout.BrownianVolatilityIndex],
                GbmVolatility = geometry[StageLayout.BrownianGbmVolatilityIndex],
                GbmDrift = geometry[StageLayout.BrownianGbmDriftIndex],
                Horizon = geometry[StageLayout.BrownianHorizonIndex],
                PriceYMax = geometry[StageLayout.BrownianPriceYMaxIndex],
                IncrementYMax = geometry[StageLayout.BrownianIncrementYMaxIndex],
                DistributionXMin = geometry[StageLayout.BrownianDistributionXMinIndex],
                DistributionXMax = geometry[StageLayout.BrownianDistributionXMaxIndex],
            },
        };

        var grid = new int[g];
        for (var i = 0; i < g; i++)
        {
            grid[i] = (int)geometry[gridOffset + i];
        }

        model._grid = grid;
        model._stride = p;
        model._sums = geometry.Slice(sumsOffset, d * p).ToArray();
        model._band = geometry.Slice(bandOffset, g).ToArray();
        geometry.Slice(priceBarsOffset, model._priceBars.Length).CopyTo(model._priceBars);
        geometry.Slice(priceCurveOffset, CurvePointCount).CopyTo(model._priceCurve);
        if (increments)
        {
            geometry.Slice(incrementBarsOffset, BarCount).CopyTo(model._increments);
            model._moments = geometry.Slice(momentsOffset, StageLayout.BrownianMomentStride * p).ToArray();
        }
        else
        {
            model._moments = new double[StageLayout.BrownianMomentStride * p];
            model._moments.AsSpan().Fill(double.NaN);
        }

        return model;
    }

    // Layout [23]: bits 0-6 (StageLayout.BrownianFlag*).
    private int Flags =>
        (NoData ? StageLayout.BrownianFlagNoData : 0)
        | (IsStepZero ? StageLayout.BrownianFlagStepZero : 0)
        | (HasGbmTwins ? StageLayout.BrownianFlagGbm : 0)
        | (IsGbmUndefined ? StageLayout.BrownianFlagGbmUndefined : 0)
        | (HasIncrements ? StageLayout.BrownianFlagIncrements : 0)
        | (IsZeroInRange ? StageLayout.BrownianFlagZeroInRange : 0)
        | (HasCaption ? StageLayout.BrownianFlagHasCaption : 0);

    // Writes the charts into this model's buffers: snapshot the bars, counters and increments
    // (null: the DEC-54 model, NoData), computation the drawn paths' sums and the moments, theory
    // and parameters the header, the band, the curve and the flags, axes the held ranges. seed is
    // a reusable model's cache key (null: always read every point).
    private void Write(
        Lab08Snapshot? snapshot,
        Lab08Theory theory,
        Lab08Parameters parameters,
        ILab08Computation? computation,
        Seed? seed,
        int progress,
        int prefix,
        Lab08Axes axes,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.Horizon) || !(axes.Horizon > 0)
            || !double.IsFinite(axes.PriceMin) || !double.IsFinite(axes.PriceMax) || !(axes.PriceMax > axes.PriceMin)
            || !double.IsFinite(axes.DistributionMin) || !double.IsFinite(axes.DistributionMax)
            || !(axes.DistributionMax > axes.DistributionMin))
        {
            throw new ArgumentException(
                "The axes must be finite with a positive horizon and each maximum above its minimum.", nameof(axes));
        }

        var noData = snapshot is null;
        var gbmDefined = theory.GbmVolatility.IsDefined;
        _s = new Scalars
        {
            PathCount = parameters.Paths,
            Steps = parameters.Steps,
            DrawnPathCount = noData ? 0 : Math.Min(parameters.Paths, MaxDrawnPaths),
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            IsCompact = compact,
            HasGbmTwins = !compact && parameters.ShowGbm && gbmDefined,
            IsGbmUndefined = !compact && parameters.ShowGbm && !gbmDefined,
            HasIncrements = !compact && parameters.ShowIncrements,
            XMax = axes.Horizon,
            YMin = axes.PriceMin,
            YMax = axes.PriceMax,
            DistributionXMin = axes.DistributionMin,
            DistributionXMax = axes.DistributionMax,
            InitialPrice = parameters.InitialPrice,
            Drift = parameters.Drift,
            Volatility = parameters.Volatility,
            GbmVolatility = gbmDefined ? theory.GbmVolatility.Value : 0,
            GbmDrift = gbmDefined ? theory.GbmDrift.Value : 0,
            Horizon = parameters.Horizon,
        };

        EnsureGrid(parameters.Steps);
        WriteBand(theory);
        WritePaths(parameters, computation, seed, prefix);
        WritePrices(snapshot, theory, parameters, prefix, compact);
        WriteIncrements(snapshot, parameters.Paths, prefix);
    }

    private void EnsureGrid(int steps)
    {
        var g = Math.Min(steps + 1, GridMaxPoints);
        if (_grid.Length == g && _grid[^1] == steps)
        {
            return;
        }

        _grid = Lab06ChartModel.GridFor(steps);
        _band = _band.Length < g ? new double[g] : _band;
        _validGrid = 0;
        _endPrefix = -1;
    }

    // The band half widths 2 sigma_abs sqrt(t) at the grid points (Lab08Theory's own expression).
    private void WriteBand(Lab08Theory theory)
    {
        for (var i = 0; i < _grid.Length; i++)
        {
            _band[i] = theory.BandHalfWidthAt(_grid[i]);
        }
    }

    private void WritePaths(Lab08Parameters parameters, ILab08Computation? computation, Seed? seed, int prefix)
    {
        if (computation is null || prefix <= 0)
        {
            _s.PointsPerPath = 0;
            ForgetRun();
            return;
        }

        // The sums and moments depend on the seed, M and K only (DEC-217): a model change keeps them.
        if (seed is not { } runSeed
            || !_hasRun
            || !ReferenceEquals(_runComputation, computation)
            || _runSeed != runSeed
            || _runPaths != parameters.Paths
            || _runSteps != parameters.Steps)
        {
            _validGrid = 0;
            _endPrefix = -1;
        }

        var d = DrawnPathCount;
        var stride = _grid.Length + 1;
        if (_stride != stride || _sums.Length < d * stride || _moments.Length < StageLayout.BrownianMomentStride * stride)
        {
            _sums = _sums.Length < d * stride ? new double[d * stride] : _sums;
            _moments = _moments.Length < StageLayout.BrownianMomentStride * stride
                ? new double[StageLayout.BrownianMomentStride * stride]
                : _moments;
            _stride = stride;
            _validGrid = 0;
            _endPrefix = -1;
        }

        _s.PointsPerPath = ReadPoints(prefix, d, computation, Math.Sqrt(parameters.Horizon / parameters.Steps));
        if (seed is { } kept)
        {
            _hasRun = true;
            _runSeed = kept;
            _runPaths = parameters.Paths;
            _runSteps = parameters.Steps;
            _runComputation = computation;
        }
        else
        {
            ForgetRun();
        }
    }

    // Reads the sums B = W / scale of d paths and the moments of B at the grid points <= end, then
    // at end itself when it is no grid point; only grid points from _validGrid on are read, and
    // the end slot only when it holds another prefix (D4). Returns the points per path.
    private int ReadPoints(int end, int d, ILab08Computation computation, double scale)
    {
        var grid = _grid;
        var index = Array.BinarySearch(grid, end);
        var covered = index >= 0 ? index + 1 : ~index;
        for (var i = _validGrid; i < covered; i++)
        {
            if (i == _endSlot)
            {
                // The grid point overwrites the cached end point.
                _endPrefix = -1;
            }

            ReadPoint(i, grid[i], d, computation, scale);
        }

        _validGrid = Math.Max(_validGrid, covered);
        if (covered > 0 && grid[covered - 1] == end)
        {
            return covered;
        }

        // The end slot is the slot of grid point `covered`; it holds the prefix point from here on.
        if (_endPrefix != end || _endSlot != covered)
        {
            ReadPoint(covered, end, d, computation, scale);
            _endPrefix = end;
            _endSlot = covered;
        }

        _validGrid = Math.Min(_validGrid, covered);
        return covered + 1;
    }

    private void ReadPoint(int slot, int k, int d, ILab08Computation computation, double scale)
    {
        var sums = _sums;
        var stride = _stride;
        for (var j = 0; j < d; j++)
        {
            sums[(j * stride) + slot] = computation.Brownian(j, k) / scale;
        }

        var mean = computation.BrownianMeanAt(k);
        var variance = computation.BrownianVarianceAt(k);
        _moments[StageLayout.BrownianMomentStride * slot] = mean.IsDefined ? mean.Value / scale : double.NaN;
        _moments[(StageLayout.BrownianMomentStride * slot) + 1] = variance.IsDefined ? variance.Value / (scale * scale) : double.NaN;
    }

    private void ForgetRun()
    {
        _hasRun = false;
        _runComputation = null;
        _validGrid = 0;
        _endPrefix = -1;
    }

    // The 40 price bars with their own edges (the snapshot's histogram's, or under NoData the
    // theory's range in 40 equal bins with density 0), the counters, the price curve at the prefix
    // over the axis and the y maximum; a compact model has none of them.
    private void WritePrices(Lab08Snapshot? snapshot, Lab08Theory theory, Lab08Parameters parameters, int prefix, bool compact)
    {
        _s.PriceBelow = 0;
        _s.PriceAbove = 0;
        var (lower, upper) = theory.PriceRange;
        var binWidth = (upper - lower) / BarCount;
        var xMin = DistributionXMin;
        var xMax = DistributionXMax;
        var tallest = 0.0;
        if (snapshot is null || compact)
        {
            for (var b = 0; b < BarCount; b++)
            {
                SetBar(b, lower + ((upper - lower) * b / BarCount), b == BarCount - 1 ? upper : lower + ((upper - lower) * (b + 1) / BarCount), 0);
            }
        }
        else
        {
            var prices = snapshot.Prices;
            var counts = prices.Counts;
            if (counts.Length != BarCount)
            {
                throw new ArgumentException($"A LAB08 snapshot has {BarCount} price bins.", nameof(snapshot));
            }

            var paths = (double)parameters.Paths;
            var below = prices.Below;
            var above = prices.Above;
            for (var b = 0; b < BarCount; b++)
            {
                var x0 = prices.Edge(b);
                var x1 = prices.Edge(b + 1);
                if (x1 <= xMin)
                {
                    below += counts[b];
                    SetBar(b, x0, x1, 0);
                    continue;
                }

                if (x0 >= xMax)
                {
                    above += counts[b];
                    SetBar(b, x0, x1, 0);
                    continue;
                }

                var density = counts[b] / (paths * binWidth);
                SetBar(b, x0, x1, density);
                tallest = Math.Max(tallest, density);
            }

            _s.PriceBelow = (int)below;
            _s.PriceAbove = (int)above;
        }

        if (compact || prefix == 0)
        {
            Array.Clear(_priceCurve);
        }
        else
        {
            for (var c = 0; c < CurvePointCount; c++)
            {
                var density = theory.PriceDensityAt(prefix, CurveX(c));
                _priceCurve[c] = density;
                tallest = Math.Max(tallest, density);
            }
        }

        _s.PriceYMax = Headroom * (tallest > 0 ? tallest : 1);
    }

    private void SetBar(int b, double x0, double x1, double density)
    {
        var at = StageLayout.BrownianBarStride * b;
        _priceBars[at] = x0;
        _priceBars[at + 1] = x1;
        _priceBars[at + 2] = density;
    }

    // The 40 increment densities count / (k M x 0.2), the counters and the y maximum; all 0 with
    // the row off, at prefix 0 and under NoData.
    private void WriteIncrements(Lab08Snapshot? snapshot, int paths, int prefix)
    {
        _s.IncrementBelow = 0;
        _s.IncrementAbove = 0;
        var tallest = 0.0;
        if (!HasIncrements || snapshot is null)
        {
            Array.Clear(_increments);
        }
        else
        {
            var counts = snapshot.IncrementCounts;
            if (counts.Count != BarCount)
            {
                throw new ArgumentException($"A LAB08 snapshot has {BarCount} increment bins.", nameof(snapshot));
            }

            var total = (double)prefix * paths * IncrementBinWidth;
            for (var b = 0; b < BarCount; b++)
            {
                _increments[b] = prefix == 0 ? 0 : counts[b] / total;
                tallest = Math.Max(tallest, _increments[b]);
            }

            _s.IncrementBelow = (int)snapshot.IncrementsBelow;
            _s.IncrementAbove = (int)snapshot.IncrementsAbove;
        }

        _s.IncrementYMax = Headroom * Math.Max(tallest, StandardNormalPeak);
    }

    // The envelope over t in [0, T] of S0 + nu t -+ a sqrt(t), in closed form (Lab08Theory's own
    // expression for its price range): the upper curve is increasing for nu >= 0; for nu < 0 it
    // peaks at t* = a^2 / (4 nu^2) with S0 + a^2 / (4 |nu|), unless t* >= T. The lower mirrors it.
    private static (double Lower, double Upper) Envelope(double initialPrice, double drift, double horizon, double a)
    {
        var peak = a * a / (4 * drift * drift);
        var spread = a * Math.Sqrt(horizon);
        var upper = drift >= 0 || peak >= horizon
            ? initialPrice + (drift * horizon) + spread
            : initialPrice + (a * a / (4 * -drift));
        var lower = drift <= 0 || peak >= horizon
            ? initialPrice + (drift * horizon) - spread
            : initialPrice - (a * a / (4 * drift));
        return (lower, upper);
    }

    private static void CheckIndex(int index, int count)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be 0..{count - 1}.");
        }
    }

    // Every scalar of the model, so a copy and an unpack take them in one assignment.
    private struct Scalars
    {
        public int PathCount;
        public int Steps;
        public int DrawnPathCount;
        public int PointsPerPath;
        public int Progress;
        public int Prefix;
        public bool HasCaption;
        public bool NoData;
        public bool IsCompact;
        public bool HasGbmTwins;
        public bool IsGbmUndefined;
        public bool HasIncrements;
        public int PriceBelow;
        public int PriceAbove;
        public int IncrementBelow;
        public int IncrementAbove;
        public double XMax;
        public double YMin;
        public double YMax;
        public double InitialPrice;
        public double Drift;
        public double Volatility;
        public double GbmVolatility;
        public double GbmDrift;
        public double Horizon;
        public double PriceYMax;
        public double IncrementYMax;
        public double DistributionXMin;
        public double DistributionXMax;
    }
}
