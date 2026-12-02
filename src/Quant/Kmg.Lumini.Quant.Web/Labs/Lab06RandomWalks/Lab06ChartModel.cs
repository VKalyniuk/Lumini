using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB06's held axis (spec Q-022, DEC-141, DEC-142): the paths chart's y range
/// <c>[PathsYMin, PathsYMax]</c>, which is also the position chart's x range. A <c>p</c> drag holds
/// the drag-start value (<see cref="Lab06ChartModel.AxesFor"/>); the paths chart's x range
/// <c>[0, K]</c> and the time chart's <c>[0, 1]</c> are never held.
/// </summary>
public readonly record struct Lab06Axes(double PathsYMin, double PathsYMax);

/// <summary>
/// LAB06's held chart tops (spec Q-045, A3b, DEC-399): the position chart's and the time chart's y
/// maxima a stage frame keeps between draws, each held by <see cref="ChartTicks.HeldMax"/> while
/// its content stays inside the band and fitted afresh when it leaves; NaN is no held top
/// (<see cref="None"/>).
/// </summary>
public readonly record struct Lab06Tops(double PositionsYMax, double TimeYMax)
{
    /// <summary>No held top: every top is fitted afresh (<see cref="ChartTicks.FittedMax"/>).</summary>
    public static Lab06Tops None { get; } = new(double.NaN, double.NaN);
}

/// <summary>
/// LAB06's three charts in data units (spec Q-022, *Stage module*, *The paths chart*, *The position
/// chart*, *The time-above-zero chart*): from the shown <see cref="Lab06Snapshot"/> and the
/// computation's <see cref="ILab06Computation.Position"/> (or the parameters alone, the DEC-54 model
/// with NoData) to the k grid, the first 200 paths' positions on it, the mean line and the band, the
/// position bars with their binomial masses and counters, and the time-above-zero densities with the
/// arcsine flag; packed into the two arrays of <c>draw</c> (layout v9,
/// <see cref="StageLayout.KindWalks"/>) and read back by <see cref="Unpack"/>. The same model draws
/// the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Grid</b> (DEC-141): one k grid shared by every drawn path, from K only:
/// <c>G = min(K + 1, GridMaxPoints)</c> points <c>k_i = (2 i K + G - 1) / (2 (G - 1))</c> in integer
/// division. A path's points are its positions at the grid points up to the prefix, then the prefix
/// appended when it is no grid point (LAB02's rule); no points at prefix 0.</para>
/// <para><b>Owned points.</b> The model copies every position it reads into buffers of its own, so a
/// held view never reads the run. A <see cref="Reusable"/> model reads only the newly covered grid
/// points while the parameters, the seed and the computation stay; a <c>p</c>, seed, K or M change
/// rebuilds.</para>
/// <para><b>Position bars</b> (R5, DEC-142): bar i is up-count <c>j = lower + i</c>, with
/// <c>lower</c> from <c>new Binomial(Prefix, p).DisplayRange</c> (the snapshot exposes none), at
/// <c>S = 2j - Prefix</c>, 2 wide, height <c>Counts[i] / M</c>; a bar wholly outside the x axis is not
/// drawn and its count joins the counters.</para>
/// <para><b>Compact</b> (a card preview, DEC-147): the paths, the band and the mean line only - no
/// small plots, bars, counters or captions.</para>
/// <para><b>SVG stand-in size</b> (DEC-150): the canvas draws every grid point; the SVG prerender
/// draws each path and the band at the indices <see cref="SvgPointIndices"/> picks, at most
/// <see cref="SvgMaxPoints"/> on the stage and <see cref="CompactSvgMaxPoints"/> in a card; in the
/// browser's render the stage's stand-in is thinned to <see cref="CompactSvgMaxPoints"/> as well
/// (<see cref="StandInMaxPoints"/>, DEC-152).</para>
/// </remarks>
public sealed class Lab06ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the paths chart's viewBox.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of each small plot's viewBox (positions and time above zero), relative to its own width 800.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most paths drawn (DS-14).</summary>
    public const int MaxDrawnPaths = 200;

    /// <summary>The most points of the k grid: one per viewBox column.</summary>
    public const int GridMaxPoints = 800;

    /// <summary>The most points per path, band edge and band polygon side in the stage's SVG stand-in (DEC-150).</summary>
    public const int SvgMaxPoints = 201;

    /// <summary>The most points per path, band edge and band polygon side in a card preview's SVG (DEC-150).</summary>
    public const int CompactSvgMaxPoints = 51;

    /// <summary>
    /// The most points per path, band edge and band polygon side an SVG stand-in draws (DEC-150,
    /// DEC-152): <see cref="SvgMaxPoints"/> for the stage in the server prerender, else (the
    /// browser's render, or a card) <see cref="CompactSvgMaxPoints"/>.
    /// </summary>
    public static int StandInMaxPoints(bool interactive, bool compact) =>
        interactive || compact ? CompactSvgMaxPoints : SvgMaxPoints;

    /// <summary>The paths y range reaches this many standard deviations beyond 0 and the mean at K, inward to the lattice (DEC-404).</summary>
    public const double RangeSigmas = 2.5;

    /// <summary>The padding of the paths y range beyond its outermost lattice values: one lattice half-step, a bar's half width.</summary>
    public const double RangePadding = 1;

    /// <summary>The headroom of each small plot's fitted y maximum over its tallest mark (DEC-73, DEC-399).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The time-above-zero chart's y floor before the headroom: keeps the arcsine curve's middle visible.</summary>
    public const double TimeDensityFloor = 2.0;

    /// <summary>The time-above-zero chart's bins.</summary>
    public const int TimeBinCount = StageLayout.WalksTimeBinCount;

    /// <summary>The width of one time-above-zero bin.</summary>
    public const double TimeBinWidth = 0.05;

    /// <summary>The arcsine curve's points.</summary>
    public const int ArcsinePointCount = 401;

    /// <summary>The arcsine curve's first x.</summary>
    public const double ArcsineXMin = 0.0025;

    /// <summary>The arcsine curve's last x.</summary>
    public const double ArcsineXMax = 0.9975;

    private static readonly double[] TimeTicks = [0, 0.25, 0.5, 0.75, 1];

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];

    private int[] _grid = [];
    private double[] _ys = [];
    private int _stride;
    private double[] _band = [];
    private double[] _barPositions = [];
    private double[] _barShares = [];
    private double[] _barMasses = [];
    private int _barCount;
    private readonly double[] _time = new double[TimeBinCount];
    private Scalars _s;

    // A reusable model's caches: the run its points were read from and how far, and the display
    // range's lower bound per prefix for one (p, K).
    private int _validGrid;
    private Lab06Parameters? _runKey;
    private Seed _runSeed;
    private ILab06Computation? _runComputation;
    private int[] _lowers = [];
    private double _lowersP = double.NaN;

    private Lab06ChartModel(bool reusable)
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

    /// <summary>True for the prerendered DEC-54 model: it carries the above-level caption.</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The caption of the prerendered DEC-54 model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>True for the DEC-54 model (<see cref="NotComputed"/>): no paths, bars or counters (flag bit 1).</summary>
    public bool NoData => _s.NoData;

    /// <summary>True for a card preview's model: the paths, the band and the mean line only.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>True when the position and time-above-zero plots are drawn: every model but a compact one.</summary>
    public bool HasSmallPlots => !IsCompact;

    /// <summary>True when p = 0.5 (<see cref="Lab06Theory.IsFair"/>; flag bit 0).</summary>
    public bool IsFair => _s.IsFair;

    /// <summary>True when the prefix is 0 (flag bit 2): the time-above-zero chart has no bars.</summary>
    public bool IsTimeEmpty => Prefix == 0;

    /// <summary>The paths chart's x minimum: 0.</summary>
    public double XMin => 0;

    /// <summary>The paths chart's x maximum: K.</summary>
    public double XMax => Steps;

    /// <summary>The paths chart's y minimum (<see cref="AxesFor"/> unless held).</summary>
    public double YMin => _s.YMin;

    /// <summary>The paths chart's y maximum (<see cref="AxesFor"/> unless held).</summary>
    public double YMax => _s.YMax;

    /// <summary>The axes this model is drawn on.</summary>
    public Lab06Axes Axes => new(YMin, YMax);

    /// <summary>The position chart's x minimum: the paths chart's y minimum.</summary>
    public double PositionsXMin => YMin;

    /// <summary>The position chart's x maximum: the paths chart's y maximum.</summary>
    public double PositionsXMax => YMax;

    /// <summary>The position chart's y minimum: 0.</summary>
    public double PositionsYMin => 0;

    /// <summary>
    /// The position chart's y maximum: <see cref="ChartTicks.HeldMax"/> of the held top and the
    /// larger of the tallest bar and the largest pmf value inside the axis (1 when none).
    /// </summary>
    public double PositionsYMax => _s.PositionsYMax;

    /// <summary>The time-above-zero chart's x minimum: 0.</summary>
    public double TimeXMin => 0;

    /// <summary>The time-above-zero chart's x maximum: 1.</summary>
    public double TimeXMax => 1;

    /// <summary>The time-above-zero chart's y minimum: 0.</summary>
    public double TimeYMin => 0;

    /// <summary>
    /// The time-above-zero chart's y maximum: <see cref="ChartTicks.HeldMax"/> of the held top and
    /// the larger of the tallest bar and <see cref="TimeDensityFloor"/>; the arcsine curve, whose
    /// poles lie at 0 and 1, never sets it (spec Q-045, A6, DEC-401).
    /// </summary>
    public double TimeYMax => _s.TimeYMax;

    /// <summary>The small plots' tops this model was drawn with, for the next build to hold (spec Q-045, A3b).</summary>
    public Lab06Tops Tops => new(PositionsYMax, TimeYMax);

    /// <summary>
    /// The lowest position the paths y axis labels, <see cref="YMin"/> plus
    /// <see cref="RangePadding"/>: the axis runs half a bar beyond it (spec Q-045, A4, DEC-400).
    /// </summary>
    public double SupportMin => YMin + RangePadding;

    /// <summary>The highest position the paths y axis labels, <see cref="YMax"/> minus <see cref="RangePadding"/>.</summary>
    public double SupportMax => YMax - RangePadding;

    /// <summary>The mean line's slope <c>2p - 1</c>: the line is <c>slope * k</c>.</summary>
    public double MeanSlope => _s.MeanSlope;

    /// <summary>The theoretical mean at the prefix, <c>Prefix (2p - 1)</c>.</summary>
    public double MeanAtPrefix => _s.MeanAtPrefix;

    /// <summary>The positions below the position chart's axis or the engine's range; 0 under NoData and compact.</summary>
    public int Below => _s.Below;

    /// <summary>The positions above the position chart's axis or the engine's range; 0 under NoData and compact.</summary>
    public int Above => _s.Above;

    /// <summary>True when the counters are drawn: NoData clear, not compact.</summary>
    public bool HasCounters => !NoData && !IsCompact;

    /// <summary>"◂ {Below} below" when the counters are drawn and there are any; null otherwise.</summary>
    public string? BelowLabel(Lab06Text lab06) => HasCounters && Below > 0 ? lab06.Below(Below) : null;

    /// <summary>"above {Above} ▸" when the counters are drawn and there are any; null otherwise.</summary>
    public string? AboveLabel(Lab06Text lab06) => HasCounters && Above > 0 ? lab06.Above(Above) : null;

    /// <summary>True when the position bars are drawn: NoData clear, not compact.</summary>
    public bool HasBars => !NoData && !IsCompact;

    /// <summary>True when the time-above-zero bars are drawn: prefix above 0, NoData clear, not compact.</summary>
    public bool HasTimeBars => !NoData && !IsCompact && !IsTimeEmpty;

    /// <summary>True when the arcsine curve is drawn: p = 0.5 and not compact.</summary>
    public bool HasArcsine => IsFair && !IsCompact;

    /// <summary>The paths chart's caption row: "Showing 200 of {M} paths" when M &gt; 200 and paths are drawn; null otherwise.</summary>
    public string? PathsCaption(Lab06Text lab06) => !NoData && !IsCompact && PathCount > MaxDrawnPaths ? lab06.ShowingPaths(PathCount) : null;

    /// <summary>The position chart's caption: "Step {Prefix} of {K}" (the step the bars are from); null in a compact model.</summary>
    public string? PositionsCaption(Lab06Text lab06) => IsCompact ? null : lab06.StepOf(Prefix, Steps);

    /// <summary>
    /// The time-above-zero chart's caption: "No steps yet." at prefix 0, else the arcsine note off
    /// p = 0.5; null at p = 0.5 with steps, and in a compact model.
    /// </summary>
    public string? TimeCaption(Lab06Text lab06) =>
        IsCompact ? null
        : IsTimeEmpty ? lab06.NoStepsYet
        : IsFair ? null
        : lab06.ArcsineOnlyAtHalf;

    /// <summary>The k grid's points, ascending: from K only.</summary>
    public IReadOnlyList<int> Grid => _grid;

    /// <summary>The position bars inside the x axis, left to right: <c>[S - 1, S + 1]</c>, height the share of paths at S; empty when <see cref="HasBars"/> is false.</summary>
    public IReadOnlyList<ChartBar> PositionBars
    {
        get
        {
            if (!HasBars)
            {
                return [];
            }

            var bars = new ChartBar[_barCount];
            for (var b = 0; b < bars.Length; b++)
            {
                bars[b] = new ChartBar(_barPositions[b] - 1, _barPositions[b] + 1, _barShares[b]);
            }

            return bars;
        }
    }

    /// <summary>The pmf markers at the bars' positions inside the x axis, (S, binomial mass); empty in a compact model.</summary>
    public IReadOnlyList<ChartPoint> PositionMasses
    {
        get
        {
            var points = new ChartPoint[_barCount];
            for (var b = 0; b < points.Length; b++)
            {
                points[b] = new ChartPoint(_barPositions[b], _barMasses[b]);
            }

            return points;
        }
    }

    /// <summary>The 20 time-above-zero densities, <c>count / (M x 0.05)</c>; all 0 at prefix 0 and under NoData.</summary>
    public IReadOnlyList<double> TimeDensities => _time;

    /// <summary>The 20 time-above-zero bars on [0, 1], 0.05 wide, density heights.</summary>
    public IReadOnlyList<ChartBar> TimeBars
    {
        get
        {
            var bars = new ChartBar[TimeBinCount];
            for (var t = 0; t < bars.Length; t++)
            {
                bars[t] = new ChartBar(t * TimeBinWidth, (t + 1) * TimeBinWidth, _time[t]);
            }

            return bars;
        }
    }

    /// <summary>
    /// The paths y range for <paramref name="parameters"/> (DEC-141, spec Q-045 L6a, DEC-404), with
    /// <c>c = K (2p - 1)</c> and <c>sd = sqrt(4Kp(1 - p))</c>, on the K-parity lattice: <c>first</c>
    /// and <c>last</c> are <c>min(0, c) - 2.5 sd</c> and <c>max(0, c) + 2.5 sd</c> moved inward to
    /// the lattice, widened outward to the lattice to take the band's ends <c>c -+ BandZ sd</c> and
    /// the start 0, then kept inside <c>[-K, K]</c>; the range is <c>[first - 1, last + 1]</c>, half
    /// a bar beyond each (A4). From p and K only.
    /// </summary>
    public static Lab06Axes AxesFor(Lab06Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var k = parameters.Steps;
        var p = parameters.UpProbability;
        var centre = k * ((2 * p) - 1);
        var sd = Math.Sqrt(4.0 * k * p * (1 - p));
        var first = LatticeAtOrAbove(Math.Min(0, centre) - (RangeSigmas * sd), k);
        var last = LatticeAtOrBelow(Math.Max(0, centre) + (RangeSigmas * sd), k);
        first = Math.Min(first, LatticeAtOrBelow(centre - (Lab06.BandZ * sd), k));
        last = Math.Max(last, LatticeAtOrAbove(centre + (Lab06.BandZ * sd), k));
        first = Math.Min(first, LatticeAtOrBelow(0, k));
        last = Math.Max(last, LatticeAtOrAbove(0, k));
        first = Math.Max(first, -k);
        last = Math.Min(last, k);
        return new Lab06Axes(first - RangePadding, last + RangePadding);
    }

    // The K-parity lattice's value at or above value, K + 2 ceil((value - K) / 2), and at or below it.
    private static double LatticeAtOrAbove(double value, int steps) => steps + (2 * Math.Ceiling((value - steps) / 2));

    private static double LatticeAtOrBelow(double value, int steps) => steps + (2 * Math.Floor((value - steps) / 2));

    /// <summary>
    /// The k grid for <paramref name="steps"/> = K: <c>G = min(K + 1, 800)</c> points
    /// <c>k_i = (2 i K + G - 1) / (2 (G - 1))</c> in integer division (i K / (G - 1) rounded half
    /// up), from 0 to K; every step when K &lt; 800.
    /// </summary>
    public static int[] GridFor(int steps)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(steps, 1);
        var g = Math.Min(steps + 1, GridMaxPoints);
        var grid = new int[g];
        var denominator = 2L * (g - 1);
        for (var i = 0; i < g; i++)
        {
            grid[i] = (int)(((2L * i * steps) + g - 1) / denominator);
        }

        return grid;
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the drawn paths' positions from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab06ChartModel From(
        Lab06Snapshot snapshot,
        Lab06Parameters parameters,
        ILab06Computation computation,
        Lab06Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab06ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, seed: null, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), caption: false, compact, Lab06Tops.None);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set: the axes, the mean line and the band, the pmf markers of
    /// <c>new Binomial(progress, p)</c> over its display range, the arcsine flag; no paths, bars or
    /// counters, and the caption when <paramref name="caption"/> (the prerender keeps it; the live
    /// stage passes false).
    /// </summary>
    public static Lab06ChartModel NotComputed(
        Lab06Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab06Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Steps);
        var model = new Lab06ChartModel(reusable: false);
        model.Write(snapshot: null, Lab06Theory.For(parameters), parameters, computation: null, seed: null, progress, progress,
            axes ?? AxesFor(parameters), caption, compact, Lab06Tops.None);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab06ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// <c>p</c> drag), reading from <paramref name="computation"/> only the positions it does not
    /// hold yet for the run of <paramref name="parameters"/> and <paramref name="seed"/> (see the
    /// remarks). The small plots' tops are <paramref name="tops"/> held by
    /// <see cref="ChartTicks.HeldMax"/> (none: fitted afresh; spec Q-045, A3b). Call it only in a
    /// frame that takes the shown result, while the run is at those inputs. Returns this model.
    /// </summary>
    public Lab06ChartModel Update(
        Lab06Snapshot snapshot,
        Lab06Parameters parameters,
        ILab06Computation computation,
        Lab06Axes axes,
        Seed seed,
        Lab06Tops? tops = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, seed, snapshot.Progress, snapshot.Prefix, axes, caption: false, compact,
            tops ?? Lab06Tops.None);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab06ChartModel Copy()
    {
        var copy = new Lab06ChartModel(reusable: false) { _s = _s };
        var d = DrawnPathCount;
        var p = PointsPerPath;
        copy._grid = (int[])_grid.Clone();
        copy._stride = p;
        copy._ys = new double[d * p];
        for (var j = 0; j < d; j++)
        {
            _ys.AsSpan(j * _stride, p).CopyTo(copy._ys.AsSpan(j * p));
        }

        copy._band = _band.AsSpan(0, _grid.Length).ToArray();
        copy._barCount = _barCount;
        copy._barPositions = _barPositions.AsSpan(0, _barCount).ToArray();
        copy._barShares = _barShares.AsSpan(0, _barCount).ToArray();
        copy._barMasses = _barMasses.AsSpan(0, _barCount).ToArray();
        _time.CopyTo(copy._time, 0);
        return copy;
    }

    /// <summary>The k of point <paramref name="i"/> of every drawn path: a grid point, or the prefix for the last.</summary>
    public int PathK(int i)
    {
        CheckIndex(i, PointsPerPath);
        return i == PointsPerPath - 1 ? Prefix : _grid[i];
    }

    /// <summary>The position of drawn path <paramref name="path"/> (path <c>path + 1</c>) at its point <paramref name="i"/>.</summary>
    public double PathY(int path, int i)
    {
        CheckIndex(path, DrawnPathCount);
        CheckIndex(i, PointsPerPath);
        return _ys[(path * _stride) + i];
    }

    /// <summary>The positions of drawn path <paramref name="path"/> at its points, left to right (<see cref="PathY"/> of each point).</summary>
    public ReadOnlySpan<double> PathYs(int path)
    {
        CheckIndex(path, DrawnPathCount);
        return _ys.AsSpan(path * _stride, PointsPerPath);
    }

    /// <summary>The points of drawn path <paramref name="path"/>, (k, position), left to right.</summary>
    public IReadOnlyList<ChartPoint> Path(int path)
    {
        CheckIndex(path, DrawnPathCount);
        var points = new ChartPoint[PointsPerPath];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new ChartPoint(PathK(i), _ys[(path * _stride) + i]);
        }

        return points;
    }

    /// <summary>
    /// The indices of <paramref name="count"/> points an SVG stand-in draws (DEC-150): every index
    /// when <c>count &lt;= maxPoints</c>; else 0, s, 2s, ... below the last, with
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

    /// <summary>The band half width <c>2 sqrt(4kp(1 - p))</c> at grid point <paramref name="i"/>.</summary>
    public double BandHalfWidth(int i)
    {
        CheckIndex(i, _grid.Length);
        return _band[i];
    }

    /// <summary>The mean line <c>k (2p - 1)</c> at <paramref name="k"/>.</summary>
    public double MeanAt(double k) => MeanSlope * k;

    /// <summary>The arcsine density <c>1 / (pi sqrt(x (1 - x)))</c> at 401 points over [0.0025, 0.9975]; empty when <see cref="HasArcsine"/> is false.</summary>
    public IReadOnlyList<ChartPoint> ArcsineCurve()
    {
        if (!HasArcsine)
        {
            return [];
        }

        var points = new ChartPoint[ArcsinePointCount];
        var steps = ArcsinePointCount - 1;
        for (var q = 0; q <= steps; q++)
        {
            var x = q == steps ? ArcsineXMax : ArcsineXMin + ((ArcsineXMax - ArcsineXMin) * q / steps);
            points[q] = new ChartPoint(x, 1 / (Math.PI * Math.Sqrt(x * (1 - x))));
        }

        return points;
    }

    /// <summary>The x of step <paramref name="k"/> on the paths chart's 800-wide viewBox.</summary>
    public double ViewX(double k) => (k - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The y of a position on the paths chart's 400-high viewBox (0 at the top).</summary>
    public double ViewY(double s) => ViewBoxHeight - ((s - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x of a position on the position chart's 800-wide viewBox.</summary>
    public double PositionsViewX(double s) => (s - PositionsXMin) / (PositionsXMax - PositionsXMin) * ViewBoxWidth;

    /// <summary>The y of a probability on the position chart's 400-high viewBox (0 at the top).</summary>
    public double PositionsViewY(double y) => SmallPlotViewBoxHeight - ((y - PositionsYMin) / (PositionsYMax - PositionsYMin) * SmallPlotViewBoxHeight);

    /// <summary>The x of a share on the time chart's 800-wide viewBox.</summary>
    public double TimeViewX(double x) => (x - TimeXMin) / (TimeXMax - TimeXMin) * ViewBoxWidth;

    /// <summary>The y of a density on the time chart's 400-high viewBox (0 at the top).</summary>
    public double TimeViewY(double y) => SmallPlotViewBoxHeight - ((y - TimeYMin) / (TimeYMax - TimeYMin) * SmallPlotViewBoxHeight);

    /// <summary>The paths chart's x ticks: about 8 whole steps over [0, K].</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8, minStep: 1);

    /// <summary>
    /// The paths chart's y ticks (about 5) over <c>[SupportMin, SupportMax]</c>, never in the half
    /// bar beyond (spec Q-045, A4); also the position chart's x ticks.
    /// </summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(SupportMin, SupportMax, target: 5);

    /// <summary>The position chart's y ticks (about 5, above zero); none in a compact model.</summary>
    public IReadOnlyList<double> PositionsYTicks() =>
        HasSmallPlots ? ChartTicks.For(PositionsYMin, PositionsYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>The time chart's x ticks: 0, 0.25, 0.5, 0.75, 1; none in a compact model.</summary>
    public IReadOnlyList<double> TimeXTicks() => HasSmallPlots ? TimeTicks : [];

    /// <summary>The time chart's y ticks (about 5, above zero); none in a compact model.</summary>
    public IReadOnlyList<double> TimeYTicks() =>
        HasSmallPlots ? ChartTicks.For(TimeYMin, TimeYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>The paths chart's x label ticks: <see cref="XTicks"/> with 0 and K labelled (DS-20; a count axis).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>
    /// The paths chart's y label ticks: <see cref="YTicks"/> with the outermost lattice positions
    /// <see cref="SupportMin"/> and <see cref="SupportMax"/> labelled, never a half-bar value
    /// (DS-20; spec Q-045, A4).
    /// </summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), SupportMin, SupportMax);

    /// <summary>The position chart's x label ticks: the paths chart's y label ticks, the same range (DEC-142); none in a compact model.</summary>
    public IReadOnlyList<double> PositionsXLabelTicks() => HasSmallPlots ? YLabelTicks() : [];

    /// <summary>The position chart's y label ticks: <see cref="PositionsYTicks"/> with 0 and the top labelled (DS-20, DEC-398).</summary>
    public IReadOnlyList<double> PositionsYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(PositionsYTicks(), PositionsYMin, PositionsYMax) : [];

    /// <summary>The time chart's x label ticks: <see cref="TimeXTicks"/> with both ends labelled (they are ticks).</summary>
    public IReadOnlyList<double> TimeXLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(TimeXTicks(), TimeXMin, TimeXMax) : [];

    /// <summary>The time chart's y label ticks: <see cref="TimeYTicks"/> with 0 and the top labelled (DS-20, DEC-398).</summary>
    public IReadOnlyList<double> TimeYLabelTicks() =>
        HasSmallPlots ? ChartTicks.WithEnds(TimeYTicks(), TimeYMin, TimeYMax) : [];

    /// <summary>
    /// The model packed per layout v9's walks kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var g = _grid.Length;
        var d = DrawnPathCount;
        var p = PointsPerPath;
        var b = _barCount;
        var gridOffset = StageLayout.WalksGeometryHeaderLength;
        var yOffset = gridOffset + g;
        var bandOffset = yOffset + (d * p);
        var barsOffset = bandOffset + g;
        var massOffset = barsOffset + (StageLayout.WalksBarStride * b);
        var timeOffset = massOffset + b;
        var length = timeOffset + TimeBinCount;

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindWalks;
        layout[StageLayout.WalksDrawnPathCountIndex] = d;
        layout[StageLayout.WalksPointsPerPathIndex] = p;
        layout[StageLayout.WalksHighlightIndexIndex] = HighlightIndex;
        layout[StageLayout.WalksPathCountIndex] = PathCount;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.WalksStepsIndex] = Steps;
        layout[StageLayout.WalksGridCountIndex] = g;
        layout[StageLayout.WalksGridOffsetIndex] = gridOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.WalksYOffsetIndex] = yOffset;
        layout[StageLayout.WalksBandOffsetIndex] = bandOffset;
        layout[StageLayout.WalksBarCountIndex] = b;
        layout[StageLayout.WalksBarsOffsetIndex] = barsOffset;
        layout[StageLayout.WalksMassOffsetIndex] = massOffset;
        layout[StageLayout.WalksTimeOffsetIndex] = timeOffset;
        layout[StageLayout.WalksSmallPlotHeightIndex] = HasSmallPlots ? SmallPlotViewBoxHeight : 0;
        layout[StageLayout.WalksHasCaptionIndex] = HasCaption ? 1 : 0;
        layout[StageLayout.WalksBelowIndex] = Below;
        layout[StageLayout.WalksAboveIndex] = Above;
        layout[StageLayout.WalksFlagsIndex] =
            (IsFair ? StageLayout.WalksFlagFair : 0)
            | (NoData ? StageLayout.WalksFlagNoData : 0)
            | (IsTimeEmpty ? StageLayout.WalksFlagTimeEmpty : 0);

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.WalksPathsXMinIndex] = XMin;
        geometry[StageLayout.WalksPathsXMaxIndex] = XMax;
        geometry[StageLayout.WalksPathsYMinIndex] = YMin;
        geometry[StageLayout.WalksPathsYMaxIndex] = YMax;
        geometry[StageLayout.WalksPositionsXMinIndex] = PositionsXMin;
        geometry[StageLayout.WalksPositionsXMaxIndex] = PositionsXMax;
        geometry[StageLayout.WalksPositionsYMinIndex] = PositionsYMin;
        geometry[StageLayout.WalksPositionsYMaxIndex] = PositionsYMax;
        geometry[StageLayout.WalksTimeYMinIndex] = TimeYMin;
        geometry[StageLayout.WalksTimeYMaxIndex] = TimeYMax;
        geometry[StageLayout.WalksMeanSlopeIndex] = MeanSlope;
        geometry[StageLayout.WalksMeanAtPrefixIndex] = MeanAtPrefix;
        for (var i = 0; i < g; i++)
        {
            geometry[gridOffset + i] = _grid[i];
        }

        for (var j = 0; j < d; j++)
        {
            _ys.AsSpan(j * _stride, p).CopyTo(geometry.AsSpan(yOffset + (j * p)));
        }

        _band.AsSpan(0, g).CopyTo(geometry.AsSpan(bandOffset));
        for (var i = 0; i < b; i++)
        {
            var at = barsOffset + (StageLayout.WalksBarStride * i);
            geometry[at] = _barPositions[i];
            geometry[at + 1] = _barShares[i];
        }

        _barMasses.AsSpan(0, b).CopyTo(geometry.AsSpan(massOffset));
        _time.CopyTo(geometry.AsSpan(timeOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v9's walks kind; anything else throws.</summary>
    public static Lab06ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.WalksFlagFair | StageLayout.WalksFlagNoData | StageLayout.WalksFlagTimeEmpty;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindWalks
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.WalksStepsIndex] < 1
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.WalksStepsIndex]
            || layout[StageLayout.WalksPathCountIndex] < 1
            || layout[StageLayout.WalksDrawnPathCountIndex] is < 0 or > MaxDrawnPaths
            || layout[StageLayout.WalksDrawnPathCountIndex] > layout[StageLayout.WalksPathCountIndex]
            || layout[StageLayout.WalksPointsPerPathIndex] < 0
            || layout[StageLayout.WalksHighlightIndexIndex] != 0
            || layout[StageLayout.WalksGridCountIndex] != Math.Min(layout[StageLayout.WalksStepsIndex] + 1, GridMaxPoints)
            || layout[StageLayout.WalksBarCountIndex] < 0
            || layout[StageLayout.WalksSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.WalksHasCaptionIndex] is not (0 or 1)
            || layout[StageLayout.WalksBelowIndex] < 0
            || layout[StageLayout.WalksAboveIndex] < 0
            || layout[StageLayout.WalksFlagsIndex] is < 0 or > AllFlags
            || layout[23] != 0)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var d = layout[StageLayout.WalksDrawnPathCountIndex];
        var p = layout[StageLayout.WalksPointsPerPathIndex];
        var g = layout[StageLayout.WalksGridCountIndex];
        var b = layout[StageLayout.WalksBarCountIndex];
        var gridOffset = layout[StageLayout.WalksGridOffsetIndex];
        var yOffset = layout[StageLayout.WalksYOffsetIndex];
        var bandOffset = layout[StageLayout.WalksBandOffsetIndex];
        var barsOffset = layout[StageLayout.WalksBarsOffsetIndex];
        var massOffset = layout[StageLayout.WalksMassOffsetIndex];
        var timeOffset = layout[StageLayout.WalksTimeOffsetIndex];
        var flags = layout[StageLayout.WalksFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var compact = layout[StageLayout.WalksSmallPlotHeightIndex] == 0;
        var noData = (flags & StageLayout.WalksFlagNoData) != 0;
        if (gridOffset != StageLayout.WalksGeometryHeaderLength
            || yOffset != gridOffset + g
            || bandOffset != yOffset + (d * p)
            || barsOffset != bandOffset + g
            || massOffset != barsOffset + (StageLayout.WalksBarStride * b)
            || timeOffset != massOffset + b
            || geometry.Length != timeOffset + TimeBinCount
            || ((flags & StageLayout.WalksFlagTimeEmpty) != 0) != (prefix == 0)
            || (prefix == 0 && p != 0)
            || (noData && (d != 0 || p != 0 || layout[StageLayout.WalksBelowIndex] != 0 || layout[StageLayout.WalksAboveIndex] != 0))
            || (compact && (b != 0 || layout[StageLayout.WalksBelowIndex] != 0 || layout[StageLayout.WalksAboveIndex] != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab06ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                PathCount = layout[StageLayout.WalksPathCountIndex],
                Steps = layout[StageLayout.WalksStepsIndex],
                DrawnPathCount = d,
                PointsPerPath = p,
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                HasCaption = layout[StageLayout.WalksHasCaptionIndex] == 1,
                NoData = noData,
                IsCompact = compact,
                IsFair = (flags & StageLayout.WalksFlagFair) != 0,
                Below = layout[StageLayout.WalksBelowIndex],
                Above = layout[StageLayout.WalksAboveIndex],
                YMin = geometry[StageLayout.WalksPathsYMinIndex],
                YMax = geometry[StageLayout.WalksPathsYMaxIndex],
                PositionsYMax = geometry[StageLayout.WalksPositionsYMaxIndex],
                TimeYMax = geometry[StageLayout.WalksTimeYMaxIndex],
                MeanSlope = geometry[StageLayout.WalksMeanSlopeIndex],
                MeanAtPrefix = geometry[StageLayout.WalksMeanAtPrefixIndex],
            },
        };

        var grid = new int[g];
        for (var i = 0; i < g; i++)
        {
            grid[i] = (int)geometry[gridOffset + i];
        }

        model._grid = grid;
        model._stride = p;
        model._ys = geometry.Slice(yOffset, d * p).ToArray();
        model._band = geometry.Slice(bandOffset, g).ToArray();
        model._barCount = b;
        model._barPositions = new double[b];
        model._barShares = new double[b];
        for (var i = 0; i < b; i++)
        {
            var at = barsOffset + (StageLayout.WalksBarStride * i);
            model._barPositions[i] = geometry[at];
            model._barShares[i] = geometry[at + 1];
        }

        model._barMasses = geometry.Slice(massOffset, b).ToArray();
        geometry.Slice(timeOffset, TimeBinCount).CopyTo(model._time);
        return model;
    }

    // Writes the charts into this model's buffers: snapshot the bars, counters and time bars (null:
    // the DEC-54 model, NoData), computation the drawn paths, theory and parameters the line, the
    // band and the flags, axes the paths y range, tops the small plots' held tops (spec Q-045,
    // A3b). seed is a reusable model's cache key (null: always read every point).
    private void Write(
        Lab06Snapshot? snapshot,
        Lab06Theory theory,
        Lab06Parameters parameters,
        ILab06Computation? computation,
        Seed? seed,
        int progress,
        int prefix,
        Lab06Axes axes,
        bool caption,
        bool compact,
        Lab06Tops tops)
    {
        if (!double.IsFinite(axes.PathsYMin) || !double.IsFinite(axes.PathsYMax) || !(axes.PathsYMax > axes.PathsYMin))
        {
            throw new ArgumentException("The axes must be finite with the maximum above the minimum.", nameof(axes));
        }

        var noData = snapshot is null;
        var steps = parameters.Steps;
        _s = new Scalars
        {
            PathCount = parameters.Paths,
            Steps = steps,
            DrawnPathCount = noData ? 0 : Math.Min(parameters.Paths, MaxDrawnPaths),
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            IsCompact = compact,
            IsFair = theory.IsFair,
            YMin = axes.PathsYMin,
            YMax = axes.PathsYMax,
            MeanSlope = (2 * parameters.UpProbability) - 1,
            MeanAtPrefix = theory.MeanAt(prefix),
        };

        EnsureGrid(steps);
        WriteBand(theory);
        WritePaths(parameters, computation, seed, prefix);
        WritePositions(snapshot, parameters, prefix, compact, tops.PositionsYMax);
        WriteTime(snapshot, parameters.Paths, tops.TimeYMax);
    }

    private void EnsureGrid(int steps)
    {
        var g = Math.Min(steps + 1, GridMaxPoints);
        if (_grid.Length == g && _grid[^1] == steps)
        {
            return;
        }

        _grid = GridFor(steps);
        _band = _band.Length < g ? new double[g] : _band;
        _validGrid = 0;
    }

    // The band half widths 2 sqrt(4 k p (1 - p)) at the grid points (Lab06Theory's own expression).
    private void WriteBand(Lab06Theory theory)
    {
        for (var i = 0; i < _grid.Length; i++)
        {
            _band[i] = theory.BandHalfWidthAt(_grid[i]);
        }
    }

    private void WritePaths(Lab06Parameters parameters, ILab06Computation? computation, Seed? seed, int prefix)
    {
        if (computation is null || prefix <= 0)
        {
            _s.PointsPerPath = 0;
            ForgetRun();
            return;
        }

        if (seed is not { } runSeed
            || !ReferenceEquals(_runComputation, computation)
            || _runSeed != runSeed
            || _runKey is null
            || _runKey != parameters)
        {
            _validGrid = 0;
        }

        var d = DrawnPathCount;
        var stride = _grid.Length + 1;
        if (_stride != stride || _ys.Length < d * stride)
        {
            _ys = _ys.Length < d * stride ? new double[d * stride] : _ys;
            _stride = stride;
            _validGrid = 0;
        }

        _s.PointsPerPath = ReadPoints(prefix, d, computation);
        if (seed is { } kept)
        {
            _runKey = parameters;
            _runSeed = kept;
            _runComputation = computation;
        }
        else
        {
            ForgetRun();
        }
    }

    // Reads the positions of d paths at the grid points <= end, then at end itself when it is no
    // grid point; only grid points from _validGrid on are read (LAB02's rule). Returns the points
    // per path.
    private int ReadPoints(int end, int d, ILab06Computation computation)
    {
        var grid = _grid;
        var ys = _ys;
        var stride = _stride;
        var index = Array.BinarySearch(grid, end);
        var covered = index >= 0 ? index + 1 : ~index;
        for (var i = _validGrid; i < covered; i++)
        {
            var k = grid[i];
            for (var j = 0; j < d; j++)
            {
                ys[(j * stride) + i] = computation.Position(j, k);
            }
        }

        _validGrid = Math.Max(_validGrid, covered);
        if (covered > 0 && grid[covered - 1] == end)
        {
            return covered;
        }

        for (var j = 0; j < d; j++)
        {
            ys[(j * stride) + covered] = computation.Position(j, end);
        }

        // The slot of grid point `covered` now holds the end point.
        _validGrid = Math.Min(_validGrid, covered);
        return covered + 1;
    }

    private void ForgetRun()
    {
        _runKey = null;
        _runComputation = null;
        _validGrid = 0;
    }

    // The position bars inside the x axis with their masses, the counters and the y maximum (held
    // at held while the content stays inside its band, A3b); under NoData the pmf markers of
    // Binomial(prefix, p) with no bars or counters.
    private void WritePositions(Lab06Snapshot? snapshot, Lab06Parameters parameters, int prefix, bool compact, double held)
    {
        _barCount = 0;
        _s.Below = 0;
        _s.Above = 0;
        if (compact)
        {
            _s.PositionsYMax = Headroom;
            return;
        }

        var p = parameters.UpProbability;
        var xMin = PositionsXMin;
        var xMax = PositionsXMax;
        var tallest = 0.0;
        if (snapshot is null)
        {
            var binomial = new Binomial(prefix, p);
            var (low, high) = binomial.DisplayRange;
            EnsureBars(high - low + 1);
            for (var j = low; j <= high; j++)
            {
                var s = (2 * j) - prefix;
                if (s + 1 <= xMin || s - 1 >= xMax)
                {
                    continue;
                }

                var mass = binomial.Mass(j);
                AddBar(s, 0, mass);
                tallest = Math.Max(tallest, mass);
            }

            _s.PositionsYMax = ChartTicks.HeldMax(held, PositiveOrOne(tallest));
            return;
        }

        var counts = snapshot.Positions.Counts;
        var masses = snapshot.PositionMasses;
        if (masses.Count != counts.Length)
        {
            throw new ArgumentException("A LAB06 snapshot has one mass per position count.", nameof(snapshot));
        }

        var lower = LowerAt(prefix, p, parameters.Steps);
        var paths = (double)parameters.Paths;
        var below = snapshot.Positions.Below;
        var above = snapshot.Positions.Above;
        EnsureBars(counts.Length);
        for (var i = 0; i < counts.Length; i++)
        {
            var s = (2 * (lower + i)) - prefix;
            if (s + 1 <= xMin)
            {
                below += counts[i];
                continue;
            }

            if (s - 1 >= xMax)
            {
                above += counts[i];
                continue;
            }

            var share = counts[i] / paths;
            var mass = masses[i];
            AddBar(s, share, mass);
            tallest = Math.Max(tallest, Math.Max(share, mass));
        }

        _s.Below = (int)below;
        _s.Above = (int)above;
        _s.PositionsYMax = ChartTicks.HeldMax(held, PositiveOrOne(tallest));
    }

    // A y maximum's base: the tallest mark, or 1 when nothing is inside the axis.
    private static double PositiveOrOne(double tallest) => tallest > 0 ? tallest : 1;

    // The display range's lower bound of Binomial(prefix, p): computed once per prefix while p and
    // K stay in a reusable model, so a frame allocates nothing after its first visit to a prefix.
    private int LowerAt(int prefix, double p, int steps)
    {
        if (!_reusable)
        {
            return new Binomial(prefix, p).DisplayRange.Lower;
        }

        if (_lowers.Length != steps + 1 || !_lowersP.Equals(p))
        {
            _lowers = new int[steps + 1];
            Array.Fill(_lowers, -1);
            _lowersP = p;
        }

        if (_lowers[prefix] < 0)
        {
            _lowers[prefix] = new Binomial(prefix, p).DisplayRange.Lower;
        }

        return _lowers[prefix];
    }

    private void EnsureBars(int count)
    {
        if (_barPositions.Length < count)
        {
            var size = Math.Max(count, _barPositions.Length * 2);
            _barPositions = new double[size];
            _barShares = new double[size];
            _barMasses = new double[size];
        }
    }

    private void AddBar(int s, double share, double mass)
    {
        _barPositions[_barCount] = s;
        _barShares[_barCount] = share;
        _barMasses[_barCount] = mass;
        _barCount++;
    }

    // The 20 densities count / (M x 0.05) and the y maximum (held at held while the content stays
    // inside its band, A3b); all 0 under NoData. The arcsine curve never sets it (A6).
    private void WriteTime(Lab06Snapshot? snapshot, int paths, double held)
    {
        var tallest = 0.0;
        if (snapshot is null)
        {
            Array.Clear(_time);
        }
        else
        {
            var counts = snapshot.TimeAboveCounts;
            if (counts.Count != TimeBinCount)
            {
                throw new ArgumentException($"A LAB06 snapshot has {TimeBinCount} time-above bins.", nameof(snapshot));
            }

            for (var t = 0; t < TimeBinCount; t++)
            {
                _time[t] = counts[t] / (paths * TimeBinWidth);
                tallest = Math.Max(tallest, _time[t]);
            }
        }

        _s.TimeYMax = ChartTicks.HeldMax(held, Math.Max(tallest, TimeDensityFloor));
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
        public bool IsFair;
        public int Below;
        public int Above;
        public double YMin;
        public double YMax;
        public double PositionsYMax;
        public double TimeYMax;
        public double MeanSlope;
        public double MeanAtPrefix;
    }
}
