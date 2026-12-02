using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB07's held axis (spec Q-024, *The per-lab contract*; DEC-166): the convergence chart's log x
/// axis runs from 1 to <see cref="ConvergenceMax"/>, <c>max(N, 10)</c>. An <c>n</c> drag holds the
/// drag-start value (<see cref="Lab07ChartModel.AxesFor"/>); the square and the convergence y axis
/// are fixed, and the spread axis follows k, so only N is held.
/// </summary>
public readonly record struct Lab07Axes(double ConvergenceMax);

/// <summary>
/// LAB07's held chart tops (spec Q-045, A3b, DEC-399): the spread chart's y maximum, held during a
/// run while its content stays inside the band <see cref="ChartTicks.HeldMax"/> keeps, re-fitted
/// when it leaves. <see cref="None"/> (NaN) is no held top: the model fits it afresh.
/// </summary>
public readonly record struct Lab07Tops(double SpreadY)
{
    /// <summary>No held top: <see cref="ChartTicks.FittedMax"/> of the content.</summary>
    public static Lab07Tops None { get; } = new(double.NaN);
}

/// <summary>
/// One main-run point drawn as a dot on the unit square: x is U1, y is U2 under hit or miss and
/// <c>sqrt(1 - U1^2)</c> under mean value, coloured by its hit flag (R3).
/// </summary>
public readonly record struct Lab07Dot(double X, double Y, bool Hit);

/// <summary>
/// LAB07's three charts in data units (spec Q-024, *Stage module*, *The square*, *The convergence
/// chart*, *The spread chart*): from the shown <see cref="Lab07Snapshot"/>, the computation's
/// <see cref="ILab07Computation.Point"/> and <see cref="ILab07Computation.RunningEstimate"/> and a
/// <see cref="Lab07Raster"/> (or the parameters alone, the DEC-54 model with NoData) to the square's
/// dots and density cells, the convergence trace and band, and the spread's bars, normal curve,
/// counters and main-run marker; packed into the two arrays of <c>draw</c> (layout v9,
/// <see cref="StageLayout.KindMonteCarlo"/>) and read back by <see cref="Unpack"/>. The same model
/// draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Dots and raster</b> (DEC-165, R6): the first <c>min(Prefix, DotLimit)</c> main-run
/// points are dots; past <see cref="DotLimit"/> the raster's 100 x 100 cells are packed under
/// either estimator, with <see cref="RasterAlpha"/> 1 under hit or miss and 0 under mean value. A
/// reusable model caches the dots per seed and reads each new point once; one per-frame budget of
/// point reads is shared by the dots and the raster's fold, dots first, and while either is behind
/// the shown k the square draws what it has (<see cref="IsBehind"/>). The server render reads
/// without a cap.</para>
/// <para><b>Convergence</b> (DEC-166): the trace is <c>RunningEstimate(k)</c> on LAB02's log grid
/// for N (<see cref="Lab02ChartModel.GridFor"/>) up to the prefix, the prefix appended when it is
/// no grid point; the band <c>1.96 sqrt(v / k)</c> on a log grid of <see cref="CurvePointCount"/>
/// points from 1 to the held or current axis end.</para>
/// <para><b>Spread</b> (R4, DEC-166, DEC-171): the engine's 40 T bins mapped by
/// <c>pi + edge * SpreadScale</c>, heights <c>Density(bin) / SpreadScale</c>; the x axis from
/// <see cref="SpreadAxisAt"/> at the prefix alone, inside the estimate's bound [0, 4]; the curve
/// N(pi, v / k) over it, ending at the bound; y the fitted top (<see cref="ChartTicks.HeldMax"/>,
/// held through <see cref="Lab07Tops"/>) of the larger of the tallest bar and the curve's peak
/// (spec Q-045, A3, A3b, L7b). At R = 1 no bars and no counters are drawn. The 40 bars
/// and the curve's points are always packed, at height 0 when not drawn, so their counts never
/// change the shape.</para>
/// <para><b>Owned values.</b> The model copies every point, estimate and cell it reads into
/// buffers of its own, so a held view never reads the run.</para>
/// <para><b>Compact</b> (a card preview, DEC-169): the square's frame, the quarter circle and the
/// first <see cref="SvgMaxDots"/> dots only - no raster, trace, spread marks, ticks, captions or
/// counters (both small plot heights 0).</para>
/// </remarks>
public sealed class Lab07ChartModel : ILabChartModel
{
    /// <summary>
    /// The most main-run points the square draws as dots, the first <c>min(k, DotLimit)</c>; the
    /// raster counts the points from this one on (<c>Lab07Raster</c>).
    /// </summary>
    public const int DotLimit = 20_000;

    /// <summary>The smallest right end of the convergence chart's log axis.</summary>
    public const int MinConvergenceMax = 10;

    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the other kinds' main viewBox; the square's side is at most this at the same width.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of each small plot's viewBox (convergence and spread), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most points of the convergence trace: LAB02's grid.</summary>
    public const int TraceMaxPoints = Lab02ChartModel.GridMaxPoints;

    /// <summary>The spread's bars: the engine's bins.</summary>
    public const int BarCount = StageLayout.MonteCarloBarCount;

    /// <summary>The points of the spread's normal curve and of the convergence band.</summary>
    public const int CurvePointCount = 401;

    /// <summary>The raster's side in cells, when it is packed.</summary>
    public const int RasterSide = Lab07Raster.GridSize;

    /// <summary>The band's z: <c>pi +- 1.96 sqrt(v / k)</c>.</summary>
    public const double BandZ = 1.96;

    /// <summary>
    /// The bound of every estimate, hit or miss and mean value alike: pi-hat lies in [0, 4]. The
    /// convergence chart's y axis is [0, 4] and the spread axis stays inside it (spec Q-045, L7a,
    /// L7b; DEC-405).
    /// </summary>
    public const double EstimateMax = 4;

    /// <summary>The spread axis is pi plus or minus this many hit-or-miss standard errors (the engine's T range).</summary>
    public const double SpreadHalfWidth = Lab07.SpreadRange;

    /// <summary>The spread's y-axis maximum is fitted to this factor times the tallest bar or the curve's peak (DEC-73; <see cref="ChartTicks.FittedMax"/>).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The target number of round ticks on the spread's x axis.</summary>
    public const int SpreadTickTarget = 5;

    /// <summary>The most dots an SVG stand-in draws, and the dots of a compact model (DEC-169, DEC-172).</summary>
    public const int SvgMaxDots = 2_000;

    /// <summary>The most points of the convergence trace and band in the SVG stand-in (DEC-173).</summary>
    public const int SvgMaxPoints = 201;

    /// <summary>The SVG stand-in's dot coordinates are whole thousandths of the square's side (DEC-172).</summary>
    public const int SvgDotScale = 1000;

    private const double EndTolerance = 1e-9;

    private static readonly double InverseRootTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    // The engine's T bins, for the edges of a model with no snapshot (as ContinuousHistogram computes them).
    private static readonly ContinuousHistogram EmptyBins = new(-Lab07.SpreadRange, Lab07.SpreadRange, Lab07.SpreadBinCount);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];

    // The dots: U1, U2, sqrt(1 - U1^2) and the hit flag of the first points; a reusable model's
    // cache per (computation, seed), _dotsRead of them valid.
    private double[] _dotU1 = [];
    private double[] _dotU2 = [];
    private double[] _dotHeight = [];
    private bool[] _dotHit = [];
    private int _dotsRead;
    private Seed _dotsSeed;
    private ILab07Computation? _dotsComputation;

    private int[] _cellHits = [];
    private int[] _cellMisses = [];

    // The trace: LAB02's grid for N with a reusable model's cache of its estimates (_validGrid of
    // them valid), and the drawn (k, estimate) points.
    private int[] _grid = [];
    private int _gridPoints;
    private double[] _gridYs = [];
    private int _validGrid;
    private int[] _traceKs = [];
    private double[] _traceYs = [];
    private Lab07Parameters? _traceKey;
    private Seed _traceSeed;
    private ILab07Computation? _traceComputation;

    private readonly ChartBar[] _bars = new ChartBar[BarCount];
    private readonly ChartPoint[] _curve = new ChartPoint[CurvePointCount];
    private readonly ChartPoint[] _band = new ChartPoint[CurvePointCount];
    private double[] _ticks = new double[16];
    private int _tickCount;
    private Scalars _s;

    private Lab07ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>The square's ticks on each axis: 0 and 1 only (DEC-165).</summary>
    public static IReadOnlyList<double> SquareTicks { get; } = [0, 1];

    /// <summary>
    /// The convergence chart's fixed y ticks over [0, 4] (DEC-166, DEC-405), above zero so no grid
    /// line lands on the x axis (spec Q-045, A2); the stage module mirrors them as <c>MonteCarloConvergenceTicks</c>.
    /// </summary>
    public static IReadOnlyList<double> ConvergenceYTicks { get; } =
        ChartTicks.For(0, EstimateMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>N, the points of each replicate.</summary>
    public int Points => _s.Points;

    /// <summary>R, the replicates.</summary>
    public int Replicates => _s.Replicates;

    /// <summary>The estimator the dots, the band and the curve follow.</summary>
    public Lab07Estimator Estimator => _s.Estimator;

    /// <summary>True under the mean-value estimator (flag bit 3).</summary>
    public bool IsMeanValue => Estimator == Lab07Estimator.MeanValue;

    /// <summary>The points shown, <c>k</c>.</summary>
    public int Progress => _s.Progress;

    /// <summary>The points the drawing covers: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix => _s.Prefix;

    /// <summary>True when the drawing covers fewer points than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>
    /// True when the dots or the raster have not reached the prefix within the frame's point reads:
    /// the square draws what it has and the stage frame shows the Updating tag (DEC-46). Never true
    /// for a copy or an unpacked model.
    /// </summary>
    public bool IsBehind => _s.IsBehind;

    /// <summary>True for the prerendered DEC-54 model: it carries the above-level caption.</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The caption of the prerendered DEC-54 model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>True for the DEC-54 model (<see cref="NotComputed"/>): no dots, raster, trace, bars or marker (flag bit 2).</summary>
    public bool NoData => _s.NoData;

    /// <summary>True for a card preview's model: the square's frame, the quarter circle and the dots only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>True when the convergence and spread plots are drawn: every model but a compact one.</summary>
    public bool HasSmallPlots => !IsCompact;

    /// <summary>D, the main-run points drawn as dots: <c>min(Prefix, DotLimit)</c>, fewer while behind; 0 under NoData.</summary>
    public int DotCount => _s.DotCount;

    /// <summary>G, the raster's side in cells: 100 past the dot limit (under either estimator), else 0.</summary>
    public int RasterSize => _s.RasterSize;

    /// <summary>P, the convergence trace's points; 0 at prefix 0, under NoData and in a compact model.</summary>
    public int TraceCount => _s.TraceCount;

    /// <summary>pi, the value estimated.</summary>
    public double Pi => Math.PI;

    /// <summary>The main run's <c>pi-hat</c> at the prefix; 0 at prefix 0 and under NoData.</summary>
    public double MainEstimate => _s.MainEstimate;

    /// <summary>True when the main run's marker is drawn: prefix at least 1, NoData clear, not compact (flag bit 0).</summary>
    public bool HasMainMarker => _s.HasMainMarker;

    /// <summary>The marker's x: <see cref="MainEstimate"/> clamped to the spread axis.</summary>
    public double MarkerX => Math.Clamp(MainEstimate, SpreadXMin, SpreadXMax);

    /// <summary>-1 when the main estimate is left of the spread axis, 1 when right of it (a chevron at that edge), else 0.</summary>
    public int MarkerBeyond => MainEstimate < SpreadXMin ? -1 : MainEstimate > SpreadXMax ? 1 : 0;

    /// <summary>The convergence chart's log x minimum: 1.</summary>
    public double ConvergenceXMin => 1;

    /// <summary>The convergence chart's log x maximum: the held or current <c>max(N, 10)</c>.</summary>
    public double ConvergenceXMax => _s.ConvergenceXMax;

    /// <summary>The convergence chart's y minimum: 0, the estimate's lower bound (DEC-405).</summary>
    public double ConvergenceYMin => 0;

    /// <summary>The convergence chart's y maximum: <see cref="EstimateMax"/> (DEC-405).</summary>
    public double ConvergenceYMax => EstimateMax;

    /// <summary>The axes this model is drawn on.</summary>
    public Lab07Axes Axes => new(ConvergenceXMax);

    /// <summary>The spread's x minimum (<see cref="SpreadAxisAt"/> of the prefix).</summary>
    public double SpreadXMin => _s.SpreadXMin;

    /// <summary>The spread's x maximum (<see cref="SpreadAxisAt"/> of the prefix).</summary>
    public double SpreadXMax => _s.SpreadXMax;

    /// <summary>The spread's y minimum: 0.</summary>
    public double SpreadYMin => 0;

    /// <summary>The spread's y maximum: <see cref="Headroom"/> times the larger of the tallest bar and the curve's peak.</summary>
    public double SpreadYMax => _s.SpreadYMax;

    /// <summary>The chart tops this model was built with, to hold in the next update (spec Q-045, A3b).</summary>
    public Lab07Tops Tops => new(SpreadYMax);

    /// <summary>The selected estimator's variance per point v.</summary>
    public double VariancePerPoint => _s.VariancePerPoint;

    /// <summary>The factor that maps a T bin edge to <c>pi-hat</c>, <c>sqrt(HitVariance / k)</c>; 0 at k = 0.</summary>
    public double SpreadScale => _s.SpreadScale;

    /// <summary>The largest raster cell total; 0 when there is no raster.</summary>
    public double RasterMaxCount => _s.RasterMaxCount;

    /// <summary>The raster's alpha: 1 under hit or miss, 0 under mean value (the cells are packed under both).</summary>
    public double RasterAlpha => IsMeanValue ? 0 : 1;

    /// <summary>True when the spread's bars and counters are drawn: R at least 2, prefix at least 1, NoData clear, not compact (flag bit 1).</summary>
    public bool HasSpread => _s.HasSpread;

    /// <summary>True when the spread's normal curve is drawn: k (the prefix) at least 1, not compact; NoData keeps it.</summary>
    public bool HasCurve => Prefix >= 1 && !IsCompact;

    /// <summary>The replicates left of the spread axis; 0 unless <see cref="HasSpread"/>.</summary>
    public int Below => _s.Below;

    /// <summary>The replicates right of the spread axis; 0 unless <see cref="HasSpread"/>.</summary>
    public int Above => _s.Above;

    /// <summary>The below counter (<see cref="Lab07Text.Below"/>) when the spread is drawn and there are any; null otherwise.</summary>
    public string? BelowLabel(Lab07Text lab07) => HasSpread && Below > 0 ? lab07.Below(Below) : null;

    /// <summary>The above counter (<see cref="Lab07Text.Above"/>) when the spread is drawn and there are any; null otherwise.</summary>
    public string? AboveLabel(Lab07Text lab07) => HasSpread && Above > 0 ? lab07.Above(Above) : null;

    /// <summary>
    /// The square's caption past the dot limit (DS-14), naming the prefix; null at or below it,
    /// under NoData and in a compact model (the caption row stays reserved, DEC-92).
    /// </summary>
    public string? SquareCaption(Lab07Text lab07) =>
        !NoData && !IsCompact && Prefix > DotLimit ? lab07.SquareCaption(Prefix, Estimator) : null;

    /// <summary>
    /// The spread's caption: "No points yet." at k = 0, the one-replicate note at R = 1, else "{R}
    /// replicates at {k} points each", k the prefix; null under NoData and in a compact model.
    /// </summary>
    public string? SpreadCaption(Lab07Text lab07) =>
        NoData || IsCompact ? null
        : Prefix == 0 ? lab07.NoPointsYet
        : Replicates == 1 ? lab07.OneReplicate
        : lab07.SpreadCaption(Replicates, Prefix);

    /// <summary>The dots, oldest first.</summary>
    public IReadOnlyList<Lab07Dot> Dots
    {
        get
        {
            var dots = new Lab07Dot[DotCount];
            for (var d = 0; d < dots.Length; d++)
            {
                dots[d] = Dot(d);
            }

            return dots;
        }
    }

    /// <summary>The raster's hits per cell, row-major from the top-left; empty when <see cref="RasterSize"/> is 0.</summary>
    public ReadOnlySpan<int> CellHits => _cellHits.AsSpan(0, RasterSize * RasterSize);

    /// <summary>The raster's misses per cell, row-major from the top-left; empty when <see cref="RasterSize"/> is 0.</summary>
    public ReadOnlySpan<int> CellMisses => _cellMisses.AsSpan(0, RasterSize * RasterSize);

    /// <summary>The convergence trace, (k, <c>RunningEstimate(k)</c>), left to right.</summary>
    public IReadOnlyList<ChartPoint> Trace
    {
        get
        {
            var points = new ChartPoint[TraceCount];
            for (var p = 0; p < points.Length; p++)
            {
                points[p] = new ChartPoint(_traceKs[p], _traceYs[p]);
            }

            return points;
        }
    }

    /// <summary>The band, (k, <c>1.96 sqrt(v / k)</c>), on a log grid from 1 to <see cref="ConvergenceXMax"/>.</summary>
    public IReadOnlyList<ChartPoint> Band => _band;

    /// <summary>The 40 spread bars, left to right, in <c>pi-hat</c> units with density heights; empty unless <see cref="HasSpread"/>.</summary>
    public IReadOnlyList<ChartBar> Bars => HasSpread ? _bars : [];

    /// <summary>The normal curve N(pi, v / k) at 401 points over the spread axis; empty unless <see cref="HasCurve"/>.</summary>
    public IReadOnlyList<ChartPoint> SpreadCurve => HasCurve ? _curve : [];

    /// <summary>
    /// The axes for <paramref name="parameters"/> (DEC-166): the convergence chart's log x axis
    /// from 1 to <c>max(N, 10)</c>, from N only.
    /// </summary>
    public static Lab07Axes AxesFor(Lab07Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return new Lab07Axes(Math.Max(parameters.Points, MinConvergenceMax));
    }

    /// <summary>
    /// The spread's x axis at <paramref name="k"/> points (DEC-166, DEC-405): <c>pi +- 4 sqrt(HitVariance / k)</c>
    /// for both estimators (<c>pi +- 4</c> at k = 0), clamped to the estimate's bound
    /// <c>[0, <see cref="EstimateMax"/>]</c> (spec Q-045, L7b). A snapshot's axis takes its prefix;
    /// the DEC-54 model takes the progress.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="k"/> is negative.</exception>
    public static (double Min, double Max) SpreadAxisAt(int k)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(k);
        var scale = k == 0 ? 1 : HitScaleAt(k);
        return (Math.Max(0, Math.PI - (SpreadHalfWidth * scale)), Math.Min(EstimateMax, Math.PI + (SpreadHalfWidth * scale)));
    }

    /// <summary>
    /// The indices of <paramref name="count"/> points an SVG stand-in draws (DEC-150, DEC-173): every
    /// index when <c>count &lt;= maxPoints</c>; else 0, s, 2s, ... below the last, with
    /// <c>s = ceil((count - 1) / (maxPoints - 1))</c>, and always the last index - at most
    /// <paramref name="maxPoints"/> in all.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is negative or <paramref name="maxPoints"/> is below 2.</exception>
    public static IReadOnlyList<int> SvgPointIndices(int count, int maxPoints)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 2);
        if (count <= maxPoints)
        {
            return Enumerable.Range(0, count).ToArray();
        }

        var last = count - 1;
        var step = (last + maxPoints - 2) / (maxPoints - 1);
        var indices = new List<int>(maxPoints);
        for (var i = 0; i < last; i += step)
        {
            indices.Add(i);
        }

        indices.Add(last);
        return indices;
    }

    /// <summary>A dot's x in the SVG stand-in (DEC-172): <c>round(1000 u1)</c>, whole thousandths of the square's side.</summary>
    public static int SvgDotX(double x) => SvgUnits(x);

    /// <summary>A dot's y in the SVG stand-in (DEC-172): <c>round(1000 (1 - h))</c>, from the top, h the dot's height in the square.</summary>
    public static int SvgDotY(double y) => SvgUnits(1 - y);

    /// <summary>
    /// The unit square in a compact (card) box of <paramref name="width"/> x <paramref name="width"/>/2
    /// (DEC-169): a side h equal to the box height, centred horizontally at x = (width - h) / 2, y 0;
    /// the module's compact <c>measure</c> places it the same way.
    /// </summary>
    public static (double X, double Y, double Side) CompactSquare(double width)
    {
        var side = width / 2;
        return ((width - side) / 2, 0, side);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the dots, the raster's points and
    /// the trace from <paramref name="computation"/> without a cap on point reads (the server
    /// render); the axes are <paramref name="axes"/>, or <see cref="AxesFor"/> of
    /// <paramref name="parameters"/>.
    /// </summary>
    public static Lab07ChartModel From(
        Lab07Snapshot snapshot,
        Lab07Parameters parameters,
        ILab07Computation computation,
        Lab07Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab07ChartModel(reusable: false);

        // A fresh raster: its seed key matters only across calls, and this one has none.
        var raster = snapshot.Prefix > DotLimit && !compact ? new Lab07Raster() : null;
        model.Write(snapshot, snapshot.Theory, parameters, computation, raster, seed: null, int.MaxValue,
            snapshot.Progress, snapshot.Prefix, axes ?? AxesFor(parameters), Lab07Tops.None, caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set: the square's frame and curve, the convergence axes with the pi line and the
    /// band, the spread axis at <paramref name="progress"/> with its curve; no dots, raster, trace,
    /// bars, counters or marker, and the caption when <paramref name="caption"/> (the prerender
    /// keeps it; the live stage passes false).
    /// </summary>
    public static Lab07ChartModel NotComputed(
        Lab07Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab07Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Points);
        var model = new Lab07ChartModel(reusable: false);
        model.Write(snapshot: null, Lab07Theory.For(parameters), parameters, computation: null, raster: null, seed: null, 0,
            progress, progress, axes ?? AxesFor(parameters), Lab07Tops.None, caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab07ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axis during an
    /// <c>n</c> drag). It reads from <paramref name="computation"/> at most
    /// <paramref name="pointReads"/> points - the frame's shared budget (the session's
    /// <c>PointReadsPerFrame</c>; <see cref="int.MaxValue"/> for none) - the dots it does not hold
    /// yet for <paramref name="seed"/> first, then <paramref name="raster"/>'s fold with what is left
    /// (<see cref="IsBehind"/> while either falls short), and the trace points it does not hold yet.
    /// The spread's y top is the one <paramref name="tops"/> holds while the content stays in its
    /// band, else fitted afresh (<see cref="ChartTicks.HeldMax"/>; null holds none); read the result
    /// back from <see cref="Tops"/>. Call it only in a frame that takes the shown result, while the
    /// run is at those inputs. Returns this model.
    /// </summary>
    public Lab07ChartModel Update(
        Lab07Snapshot snapshot,
        Lab07Parameters parameters,
        ILab07Computation computation,
        Lab07Axes axes,
        Lab07Raster raster,
        Seed seed,
        int pointReads,
        bool compact = false,
        Lab07Tops? tops = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        ArgumentNullException.ThrowIfNull(raster);
        ArgumentOutOfRangeException.ThrowIfNegative(pointReads);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, raster, seed, pointReads,
            snapshot.Progress, snapshot.Prefix, axes, tops ?? Lab07Tops.None, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab07ChartModel Copy()
    {
        var copy = new Lab07ChartModel(reusable: false) { _s = _s };
        copy._s.IsBehind = false;
        var d = DotCount;
        copy._dotU1 = _dotU1.AsSpan(0, d).ToArray();
        copy._dotU2 = _dotU2.AsSpan(0, d).ToArray();
        copy._dotHeight = _dotHeight.AsSpan(0, d).ToArray();
        copy._dotHit = _dotHit.AsSpan(0, d).ToArray();
        var cells = RasterSize * RasterSize;
        copy._cellHits = _cellHits.AsSpan(0, cells).ToArray();
        copy._cellMisses = _cellMisses.AsSpan(0, cells).ToArray();
        copy._traceKs = _traceKs.AsSpan(0, TraceCount).ToArray();
        copy._traceYs = _traceYs.AsSpan(0, TraceCount).ToArray();
        _bars.CopyTo(copy._bars, 0);
        _curve.CopyTo(copy._curve, 0);
        _band.CopyTo(copy._band, 0);
        copy._ticks = _ticks.AsSpan(0, _tickCount).ToArray();
        copy._tickCount = _tickCount;
        return copy;
    }

    /// <summary>Dot <paramref name="d"/>, oldest first: (U1, U2 or <c>sqrt(1 - U1^2)</c> per the estimator, hit).</summary>
    public Lab07Dot Dot(int d)
    {
        CheckIndex(d, DotCount);
        return new Lab07Dot(_dotU1[d], IsMeanValue ? _dotHeight[d] : _dotU2[d], _dotHit[d]);
    }

    /// <summary>The convergence chart's x ticks: the decades inside [1, <see cref="ConvergenceXMax"/>] (LAB02's log axis); none in a compact model.</summary>
    public IReadOnlyList<double> ConvergenceXTicks()
    {
        if (IsCompact)
        {
            return [];
        }

        var last = (int)Math.Floor(Math.Log10(ConvergenceXMax) + EndTolerance);
        var ticks = new double[last + 1];
        for (var e = 0; e <= last; e++)
        {
            ticks[e] = Math.Pow(10, e);
        }

        return ticks;
    }

    /// <summary>The spread's x ticks, the ones packed at <see cref="StageLayout.MonteCarloTickOffsetIndex"/>: round ticks over the axis; none in a compact model.</summary>
    public IReadOnlyList<double> SpreadXTicks() => _ticks.AsSpan(0, _tickCount).ToArray();

    /// <summary>The spread's y ticks (about 5, above zero), as the stage module draws them; none in a compact model.</summary>
    public IReadOnlyList<double> SpreadYTicks() =>
        HasSmallPlots ? ChartTicks.For(SpreadYMin, SpreadYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>
    /// The convergence chart's x label ticks (spec Q-045, A1, L7c; DS-20): <see cref="ConvergenceXTicks"/>
    /// with each unlabelled end of the log axis added (<see cref="ChartTicks.WithEnds"/>, log); an
    /// added end gets a tick mark and its <see cref="ChartTicks.EndLabel"/> (k counts), never a grid
    /// line. None in a compact model.
    /// </summary>
    public IReadOnlyList<double> ConvergenceXLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(ConvergenceXTicks(), ConvergenceXMin, ConvergenceXMax, log: true) : [];

    /// <summary>The convergence chart's y label ticks (spec Q-045, A1, L7a): <see cref="ConvergenceYTicks"/> with both ends, so 0 is labelled; none in a compact model.</summary>
    public IReadOnlyList<double> ConvergenceYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(ConvergenceYTicks, ConvergenceYMin, ConvergenceYMax) : [];

    /// <summary>The spread's x label ticks (spec Q-045, A1): <see cref="SpreadXTicks"/> with both ends; none in a compact model.</summary>
    public IReadOnlyList<double> SpreadXLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(SpreadXTicks(), SpreadXMin, SpreadXMax) : [];

    /// <summary>
    /// The spread's y label ticks (spec Q-045, A1, A2): <see cref="SpreadYTicks"/> with its 0 and its
    /// top labelled as ends, no grid line on the x axis; none in a compact model.
    /// </summary>
    public IReadOnlyList<double> SpreadYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(SpreadYTicks(), SpreadYMin, SpreadYMax) : [];

    /// <summary>
    /// The model packed per layout v9's Monte Carlo kind into this model's own pack buffers, reused
    /// by every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the
    /// next <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        const int DotStride = StageLayout.MonteCarloDotStride;
        const int CellStride = StageLayout.MonteCarloCellStride;
        const int BarStride = StageLayout.MonteCarloBarStride;
        const int PointStride = StageLayout.MonteCarloPointStride;
        var d = DotCount;
        var cells = RasterSize * RasterSize;
        var p = TraceCount;
        var dotsOffset = StageLayout.MonteCarloGeometryHeaderLength;
        var rasterOffset = dotsOffset + (DotStride * d);
        var traceOffset = rasterOffset + (CellStride * cells);
        var barsOffset = traceOffset + (PointStride * p);
        var curveOffset = barsOffset + (BarStride * BarCount);
        var bandOffset = curveOffset + (PointStride * CurvePointCount);
        var tickOffset = bandOffset + (PointStride * CurvePointCount);
        var length = tickOffset + _tickCount;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindMonteCarlo;
        layout[StageLayout.MonteCarloDotCountIndex] = d;
        layout[StageLayout.MonteCarloRasterSizeIndex] = RasterSize;
        layout[StageLayout.MonteCarloTraceCountIndex] = p;
        layout[StageLayout.MonteCarloReplicatesIndex] = Replicates;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.MonteCarloDotsOffsetIndex] = dotsOffset;
        layout[StageLayout.MonteCarloRasterOffsetIndex] = rasterOffset;
        layout[StageLayout.MonteCarloTraceOffsetIndex] = traceOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.MonteCarloBarsOffsetIndex] = barsOffset;
        layout[StageLayout.MonteCarloConvergencePlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.MonteCarloSpreadPlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.MonteCarloHasCaptionIndex] = HasCaption ? 1 : 0;
        layout[StageLayout.MonteCarloBelowIndex] = Below;
        layout[StageLayout.MonteCarloAboveIndex] = Above;
        layout[StageLayout.MonteCarloTickCountIndex] = _tickCount;
        layout[StageLayout.MonteCarloTickOffsetIndex] = tickOffset;
        layout[StageLayout.MonteCarloCurvePointCountIndex] = CurvePointCount;
        layout[StageLayout.MonteCarloCurveOffsetIndex] = curveOffset;
        layout[StageLayout.MonteCarloBandOffsetIndex] = bandOffset;
        layout[StageLayout.MonteCarloFlagsIndex] =
            (HasMainMarker ? StageLayout.MonteCarloFlagMainMarker : 0)
            | (HasSpread ? StageLayout.MonteCarloFlagSpread : 0)
            | (NoData ? StageLayout.MonteCarloFlagNoData : 0)
            | (IsMeanValue ? StageLayout.MonteCarloFlagMeanValue : 0);

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.MonteCarloPiIndex] = Pi;
        geometry[StageLayout.MonteCarloMainEstimateIndex] = MainEstimate;
        geometry[StageLayout.MonteCarloConvergenceYMinIndex] = ConvergenceYMin;
        geometry[StageLayout.MonteCarloConvergenceYMaxIndex] = ConvergenceYMax;
        geometry[StageLayout.MonteCarloConvergenceXMaxIndex] = ConvergenceXMax;
        geometry[StageLayout.MonteCarloSpreadXMinIndex] = SpreadXMin;
        geometry[StageLayout.MonteCarloSpreadXMaxIndex] = SpreadXMax;
        geometry[StageLayout.MonteCarloSpreadYMaxIndex] = SpreadYMax;
        geometry[StageLayout.MonteCarloVariancePerPointIndex] = VariancePerPoint;
        geometry[StageLayout.MonteCarloSpreadScaleIndex] = SpreadScale;
        geometry[StageLayout.MonteCarloRasterMaxCountIndex] = RasterMaxCount;
        geometry[StageLayout.MonteCarloBandZIndex] = BandZ;
        geometry[StageLayout.MonteCarloRasterAlphaIndex] = RasterAlpha;
        geometry[StageLayout.MonteCarloPointsIndex] = Points;

        var dotY = IsMeanValue ? _dotHeight : _dotU2;
        for (var i = 0; i < d; i++)
        {
            var at = dotsOffset + (DotStride * i);
            geometry[at] = _dotU1[i];
            geometry[at + 1] = dotY[i];
            geometry[at + 2] = _dotHit[i] ? 1 : 0;
        }

        for (var c = 0; c < cells; c++)
        {
            var at = rasterOffset + (CellStride * c);
            geometry[at] = _cellHits[c];
            geometry[at + 1] = _cellMisses[c];
        }

        for (var i = 0; i < p; i++)
        {
            var at = traceOffset + (PointStride * i);
            geometry[at] = _traceKs[i];
            geometry[at + 1] = _traceYs[i];
        }

        for (var b = 0; b < BarCount; b++)
        {
            var at = barsOffset + (BarStride * b);
            geometry[at] = _bars[b].X0;
            geometry[at + 1] = _bars[b].X1;
            geometry[at + 2] = _bars[b].Height;
        }

        WritePoints(_curve, geometry, curveOffset);
        WritePoints(_band, geometry, bandOffset);
        _ticks.AsSpan(0, _tickCount).CopyTo(geometry.AsSpan(tickOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's Monte Carlo kind; anything else throws.</summary>
    public static Lab07ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.MonteCarloFlagMainMarker | StageLayout.MonteCarloFlagSpread
            | StageLayout.MonteCarloFlagNoData | StageLayout.MonteCarloFlagMeanValue;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindMonteCarlo
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.MonteCarloDotCountIndex] is < 0 or > DotLimit
            || layout[StageLayout.MonteCarloDotCountIndex] > layout[StageLayout.PrefixIndex]
            || layout[StageLayout.MonteCarloRasterSizeIndex] is not (0 or RasterSide)
            || layout[StageLayout.MonteCarloTraceCountIndex] is < 0 or > TraceMaxPoints + 1
            || layout[StageLayout.MonteCarloReplicatesIndex] < 1
            || layout[StageLayout.MonteCarloConvergencePlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.MonteCarloSpreadPlotHeightIndex] != layout[StageLayout.MonteCarloConvergencePlotHeightIndex]
            || layout[StageLayout.MonteCarloHasCaptionIndex] is not (0 or 1)
            || layout[StageLayout.MonteCarloBelowIndex] < 0
            || layout[StageLayout.MonteCarloAboveIndex] < 0
            || layout[StageLayout.MonteCarloTickCountIndex] < 0
            || layout[StageLayout.MonteCarloCurvePointCountIndex] != CurvePointCount
            || layout[StageLayout.MonteCarloFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        const int DotStride = StageLayout.MonteCarloDotStride;
        const int CellStride = StageLayout.MonteCarloCellStride;
        const int BarStride = StageLayout.MonteCarloBarStride;
        const int PointStride = StageLayout.MonteCarloPointStride;
        var d = layout[StageLayout.MonteCarloDotCountIndex];
        var g = layout[StageLayout.MonteCarloRasterSizeIndex];
        var p = layout[StageLayout.MonteCarloTraceCountIndex];
        var tickCount = layout[StageLayout.MonteCarloTickCountIndex];
        var dotsOffset = layout[StageLayout.MonteCarloDotsOffsetIndex];
        var rasterOffset = layout[StageLayout.MonteCarloRasterOffsetIndex];
        var traceOffset = layout[StageLayout.MonteCarloTraceOffsetIndex];
        var barsOffset = layout[StageLayout.MonteCarloBarsOffsetIndex];
        var curveOffset = layout[StageLayout.MonteCarloCurveOffsetIndex];
        var bandOffset = layout[StageLayout.MonteCarloBandOffsetIndex];
        var tickOffset = layout[StageLayout.MonteCarloTickOffsetIndex];
        var flags = layout[StageLayout.MonteCarloFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var below = layout[StageLayout.MonteCarloBelowIndex];
        var above = layout[StageLayout.MonteCarloAboveIndex];
        var compact = layout[StageLayout.MonteCarloConvergencePlotHeightIndex] == 0;
        var noData = (flags & StageLayout.MonteCarloFlagNoData) != 0;
        var hasSpread = (flags & StageLayout.MonteCarloFlagSpread) != 0;
        var hasMarker = (flags & StageLayout.MonteCarloFlagMainMarker) != 0;
        var cells = g * g;
        if (dotsOffset != StageLayout.MonteCarloGeometryHeaderLength
            || rasterOffset != dotsOffset + (DotStride * d)
            || traceOffset != rasterOffset + (CellStride * cells)
            || barsOffset != traceOffset + (PointStride * p)
            || curveOffset != barsOffset + (BarStride * BarCount)
            || bandOffset != curveOffset + (PointStride * CurvePointCount)
            || tickOffset != bandOffset + (PointStride * CurvePointCount)
            || geometry.Length != tickOffset + tickCount
            || (prefix == 0 && (p != 0 || hasMarker || hasSpread))
            || (!hasSpread && (below != 0 || above != 0))
            || (noData && (d != 0 || g != 0 || p != 0 || hasMarker || hasSpread))
            || (compact && (g != 0 || p != 0 || tickCount != 0 || hasMarker || hasSpread)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var points = geometry[StageLayout.MonteCarloPointsIndex];
        if (!(points >= 1) || points > int.MaxValue || Math.Floor(points) != points || layout[StageLayout.ProgressIndex] > points)
        {
            throw new ArgumentException("The geometry's N does not match the layout.", nameof(geometry));
        }

        var model = new Lab07ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                Points = (int)points,
                Replicates = layout[StageLayout.MonteCarloReplicatesIndex],
                Estimator = (flags & StageLayout.MonteCarloFlagMeanValue) != 0 ? Lab07Estimator.MeanValue : Lab07Estimator.HitOrMiss,
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                HasCaption = layout[StageLayout.MonteCarloHasCaptionIndex] == 1,
                NoData = noData,
                IsCompact = compact,
                DotCount = d,
                RasterSize = g,
                TraceCount = p,
                HasMainMarker = hasMarker,
                HasSpread = hasSpread,
                Below = below,
                Above = above,
                MainEstimate = geometry[StageLayout.MonteCarloMainEstimateIndex],
                ConvergenceXMax = geometry[StageLayout.MonteCarloConvergenceXMaxIndex],
                SpreadXMin = geometry[StageLayout.MonteCarloSpreadXMinIndex],
                SpreadXMax = geometry[StageLayout.MonteCarloSpreadXMaxIndex],
                SpreadYMax = geometry[StageLayout.MonteCarloSpreadYMaxIndex],
                VariancePerPoint = geometry[StageLayout.MonteCarloVariancePerPointIndex],
                SpreadScale = geometry[StageLayout.MonteCarloSpreadScaleIndex],
                RasterMaxCount = geometry[StageLayout.MonteCarloRasterMaxCountIndex],
            },
        };

        // The packed y is the estimator's own; an unpacked model's estimator never changes, so it
        // fills both y buffers.
        model._dotU1 = new double[d];
        model._dotU2 = new double[d];
        model._dotHit = new bool[d];
        for (var i = 0; i < d; i++)
        {
            var at = dotsOffset + (DotStride * i);
            model._dotU1[i] = geometry[at];
            model._dotU2[i] = geometry[at + 1];
            model._dotHit[i] = geometry[at + 2] == 1;
        }

        model._dotHeight = model._dotU2;
        model._cellHits = new int[cells];
        model._cellMisses = new int[cells];
        for (var c = 0; c < cells; c++)
        {
            var at = rasterOffset + (CellStride * c);
            model._cellHits[c] = (int)geometry[at];
            model._cellMisses[c] = (int)geometry[at + 1];
        }

        model._traceKs = new int[p];
        model._traceYs = new double[p];
        for (var i = 0; i < p; i++)
        {
            var at = traceOffset + (PointStride * i);
            model._traceKs[i] = (int)geometry[at];
            model._traceYs[i] = geometry[at + 1];
        }

        for (var b = 0; b < BarCount; b++)
        {
            var at = barsOffset + (BarStride * b);
            model._bars[b] = new ChartBar(geometry[at], geometry[at + 1], geometry[at + 2]);
        }

        ReadPoints(geometry, curveOffset, model._curve);
        ReadPoints(geometry, bandOffset, model._band);
        model._ticks = geometry.Slice(tickOffset, tickCount).ToArray();
        model._tickCount = tickCount;
        return model;
    }

    // Writes the charts into this model's buffers: snapshot the main estimate, the trace's extent
    // and the spread (null: the DEC-54 model, NoData), computation and raster the dots, the cells
    // and the trace within pointReads, theory and parameters the variance, the band and the
    // curve, axes the convergence axis end, tops the held spread top. seed is a reusable model's
    // cache key (null: always read every point).
    private void Write(
        Lab07Snapshot? snapshot,
        Lab07Theory theory,
        Lab07Parameters parameters,
        ILab07Computation? computation,
        Lab07Raster? raster,
        Seed? seed,
        int pointReads,
        int progress,
        int prefix,
        Lab07Axes axes,
        Lab07Tops tops,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.ConvergenceMax) || !(axes.ConvergenceMax > 1))
        {
            throw new ArgumentException("The convergence axis must end at a finite value above 1.", nameof(axes));
        }

        var noData = snapshot is null;
        var (spreadMin, spreadMax) = SpreadAxisAt(prefix);
        _s = new Scalars
        {
            Points = parameters.Points,
            Replicates = parameters.Replicates,
            Estimator = parameters.Estimator,
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            IsCompact = compact,
            HasMainMarker = !noData && !compact && prefix >= 1,
            HasSpread = !noData && !compact && prefix >= 1 && parameters.Replicates >= 2,
            MainEstimate = snapshot is { Estimate.IsDefined: true } ? snapshot.Estimate.Value : 0,
            ConvergenceXMax = axes.ConvergenceMax,
            SpreadXMin = spreadMin,
            SpreadXMax = spreadMax,
            VariancePerPoint = theory.VariancePerPoint,
            SpreadScale = snapshot?.SpreadScale ?? (prefix == 0 ? 0 : HitScaleAt(prefix)),
        };

        var budget = pointReads;
        var dotsBehind = WriteDots(noData ? null : computation, seed, prefix, compact, ref budget);
        var rasterBehind = WriteRaster(noData || compact ? null : computation, raster, seed, prefix, ref budget);
        _s.IsBehind = dotsBehind || rasterBehind;
        WriteTrace(noData || compact ? null : computation, snapshot, seed, parameters, prefix);
        WriteSpread(snapshot?.Spread, prefix, tops);
        WriteBand();
        WriteTicks(compact);
    }

    // The first min(prefix, DotLimit) points (SvgMaxDots in a compact model), from the cache where
    // the computation and the seed stay, reading the rest within budget. Returns whether the dots
    // fall short.
    private bool WriteDots(ILab07Computation? computation, Seed? seed, int prefix, bool compact, ref int budget)
    {
        if (computation is null)
        {
            _s.DotCount = 0;
            return false;
        }

        var target = Math.Min(prefix, compact ? SvgMaxDots : DotLimit);
        if (seed is not { } key || !ReferenceEquals(_dotsComputation, computation) || _dotsSeed != key)
        {
            _dotsRead = 0;
        }

        if (_dotU1.Length < target)
        {
            var size = Math.Min(Math.Max(target, _dotU1.Length * 2), DotLimit);
            Array.Resize(ref _dotU1, size);
            Array.Resize(ref _dotU2, size);
            Array.Resize(ref _dotHeight, size);
            Array.Resize(ref _dotHit, size);
        }

        while (_dotsRead < target && budget > 0)
        {
            var point = computation.Point(_dotsRead);
            _dotU1[_dotsRead] = point.U1;
            _dotU2[_dotsRead] = point.U2;

            // Lab07Point.Height is 4 sqrt(1 - U1^2); a quarter of it is exact.
            _dotHeight[_dotsRead] = point.Height / 4;
            _dotHit[_dotsRead] = point.Hit;
            _dotsRead++;
            budget--;
        }

        _s.DotCount = Math.Min(_dotsRead, target);
        if (seed is { } kept)
        {
            _dotsSeed = kept;
            _dotsComputation = computation;
        }
        else
        {
            _dotsComputation = null;
            _dotsRead = 0;
        }

        return _s.DotCount < target;
    }

    // The raster's cells past the dot limit, folded within what the dots left of budget; copied so
    // a held view never reads the raster. Returns whether the raster falls short.
    private bool WriteRaster(ILab07Computation? computation, Lab07Raster? raster, Seed? seed, int prefix, ref int budget)
    {
        if (computation is null || raster is null || prefix <= DotLimit)
        {
            _s.RasterSize = 0;
            _s.RasterMaxCount = 0;
            return false;
        }

        var reached = raster.Advance(computation, seed ?? Seed.Default, prefix, ref budget);
        if (_cellHits.Length < Lab07Raster.CellCount)
        {
            _cellHits = new int[Lab07Raster.CellCount];
            _cellMisses = new int[Lab07Raster.CellCount];
        }

        raster.Hits.CopyTo(_cellHits);
        raster.Misses.CopyTo(_cellMisses);
        _s.RasterSize = RasterSide;
        _s.RasterMaxCount = raster.MaxCount;
        return !reached;
    }

    // RunningEstimate at LAB02's log grid points up to the prefix, then the prefix itself when it
    // is no grid point, its value the snapshot's estimate (Q-023: equal to RunningEstimate(prefix)).
    // A reusable model caches the grid points' values and reads only those from _validGrid on
    // while the run stays, so a frame reads no estimate it has read before.
    private void WriteTrace(ILab07Computation? computation, Lab07Snapshot? snapshot, Seed? seed, Lab07Parameters parameters, int prefix)
    {
        if (computation is null || snapshot is null || prefix <= 0)
        {
            _s.TraceCount = 0;
            ForgetTrace();
            return;
        }

        if (_gridPoints != parameters.Points || _grid.Length == 0)
        {
            _grid = Lab02ChartModel.GridFor(Lab02XAxis.Log, parameters.Points);
            _gridPoints = parameters.Points;
            _validGrid = 0;
        }

        if (seed is not { } key
            || !ReferenceEquals(_traceComputation, computation)
            || _traceSeed != key
            || _traceKey is null
            || _traceKey != parameters)
        {
            _validGrid = 0;
        }

        var grid = _grid;
        if (_gridYs.Length < grid.Length)
        {
            _gridYs = new double[grid.Length];
            _validGrid = 0;
        }

        if (_traceYs.Length < grid.Length + 1)
        {
            _traceKs = new int[grid.Length + 1];
            _traceYs = new double[grid.Length + 1];
        }

        var index = Array.BinarySearch(grid, prefix);
        var covered = index >= 0 ? index + 1 : ~index;
        for (var i = _validGrid; i < covered; i++)
        {
            _gridYs[i] = computation.RunningEstimate(grid[i]).Value;
        }

        _validGrid = Math.Max(_validGrid, covered);
        grid.AsSpan(0, covered).CopyTo(_traceKs);
        _gridYs.AsSpan(0, covered).CopyTo(_traceYs);
        if (covered > 0 && grid[covered - 1] == prefix)
        {
            _s.TraceCount = covered;
        }
        else
        {
            _traceKs[covered] = prefix;
            _traceYs[covered] = snapshot.Estimate.Value;
            _s.TraceCount = covered + 1;
        }

        if (seed is { } kept)
        {
            _traceKey = parameters;
            _traceSeed = kept;
            _traceComputation = computation;
        }
        else
        {
            ForgetTrace();
        }
    }

    private void ForgetTrace()
    {
        _traceKey = null;
        _traceComputation = null;
        _validGrid = 0;
    }

    // The 40 bars on the T edges mapped by pi + edge * scale (R4), their counters, the curve
    // N(pi, v / k) over the axis (inside [0, 4], so it ends at the bound) and the y maximum, the
    // held top while the content stays in its band. The bars are always there, at height 0 unless
    // the spread is drawn; at k = 0 the scale is 1.
    private void WriteSpread(ContinuousHistogram? histogram, int k, Lab07Tops tops)
    {
        var edges = histogram ?? EmptyBins;
        var scale = k == 0 ? 1 : _s.SpreadScale;
        var counts = histogram is null ? default : histogram.Counts;
        var draw = HasSpread && histogram is { Total: > 0 };
        if (draw && counts.Length != BarCount)
        {
            throw new ArgumentException($"A LAB07 spread has {BarCount} bins.", nameof(histogram));
        }

        var total = draw ? (double)histogram!.Total : 0;
        var tallest = 0.0;
        for (var i = 0; i < BarCount; i++)
        {
            var t0 = edges.Edge(i);
            var t1 = edges.Edge(i + 1);
            var height = draw ? counts[i] / (total * (t1 - t0)) / scale : 0;
            _bars[i] = new ChartBar(Math.PI + (t0 * scale), Math.PI + (t1 * scale), height);
            tallest = Math.Max(tallest, height);
        }

        _s.Below = draw ? (int)histogram!.Below : 0;
        _s.Above = draw ? (int)histogram!.Above : 0;

        var deviation = k == 0 ? 0 : Math.Sqrt(VariancePerPoint / k);
        var peak = k == 0 ? InverseRootTwoPi : InverseRootTwoPi / deviation;
        var steps = CurvePointCount - 1;
        for (var j = 0; j <= steps; j++)
        {
            var x = j == steps ? SpreadXMax : SpreadXMin + ((SpreadXMax - SpreadXMin) * j / steps);
            var z = k == 0 ? 0 : (x - Math.PI) / deviation;
            _curve[j] = new ChartPoint(x, k == 0 ? 0 : peak * Math.Exp(-0.5 * z * z));
        }

        _s.SpreadYMax = ChartTicks.HeldMax(tops.SpreadY, Math.Max(tallest, peak));
    }

    // The band 1.96 sqrt(v / k) at CurvePointCount points on a log grid from 1 to the axis end.
    private void WriteBand()
    {
        var steps = CurvePointCount - 1;
        var logMax = Math.Log10(ConvergenceXMax);
        for (var j = 0; j <= steps; j++)
        {
            var k = j == steps ? ConvergenceXMax : Math.Pow(10, logMax * j / steps);
            _band[j] = new ChartPoint(k, BandZ * Math.Sqrt(VariancePerPoint / k));
        }
    }

    // ChartTicks.For's round ticks over the spread axis, written into a reused buffer (the axis
    // follows k, so a list per frame would allocate); the same arithmetic as ChartTicks.
    private void WriteTicks(bool compact)
    {
        _tickCount = 0;
        if (compact)
        {
            return;
        }

        var min = SpreadXMin;
        var max = SpreadXMax;
        var step = NiceStep((max - min) / SpreadTickTarget);
        var decimals = Math.Max(0, (int)-Math.Floor(Math.Log10(step) + EndTolerance));
        var first = (long)Math.Ceiling((min / step) - EndTolerance);
        var last = (long)Math.Floor((max / step) + EndTolerance);
        var count = (int)Math.Max(0, last - first + 1);
        if (_ticks.Length < count)
        {
            _ticks = new double[Math.Max(count, _ticks.Length * 2)];
        }

        for (var i = first; i <= last; i++)
        {
            var value = Math.Round(i * step, decimals);
            _ticks[_tickCount++] = value == 0 ? 0 : value;
        }
    }

    private static double NiceStep(double raw)
    {
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var normalised = raw / magnitude;
        var nice = normalised <= 1 + EndTolerance ? 1
            : normalised <= 2 + EndTolerance ? 2
            : normalised <= 5 + EndTolerance ? 5
            : 10;
        return nice * magnitude;
    }

    // The hit-or-miss standard error at k >= 1, the engine's SpreadScale expression.
    private static double HitScaleAt(int k) => Math.Sqrt(Lab07Theory.HitVariance / k);

    private static int SvgUnits(double value) =>
        (int)Math.Round(SvgDotScale * value, MidpointRounding.AwayFromZero);

    private static void WritePoints(ChartPoint[] points, double[] geometry, int offset)
    {
        for (var j = 0; j < points.Length; j++)
        {
            var at = offset + (StageLayout.MonteCarloPointStride * j);
            geometry[at] = points[j].X;
            geometry[at + 1] = points[j].Y;
        }
    }

    private static void ReadPoints(ReadOnlySpan<double> geometry, int offset, ChartPoint[] into)
    {
        for (var j = 0; j < into.Length; j++)
        {
            var at = offset + (StageLayout.MonteCarloPointStride * j);
            into[j] = new ChartPoint(geometry[at], geometry[at + 1]);
        }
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
        public int Points;
        public int Replicates;
        public Lab07Estimator Estimator;
        public int Progress;
        public int Prefix;
        public bool HasCaption;
        public bool NoData;
        public bool IsCompact;
        public bool IsBehind;
        public int DotCount;
        public int RasterSize;
        public int TraceCount;
        public bool HasMainMarker;
        public bool HasSpread;
        public int Below;
        public int Above;
        public double MainEstimate;
        public double ConvergenceXMax;
        public double SpreadXMin;
        public double SpreadXMax;
        public double SpreadYMax;
        public double VariancePerPoint;
        public double SpreadScale;
        public double RasterMaxCount;
    }
}
