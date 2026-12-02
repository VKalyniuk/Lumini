using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What the Error chart shows instead of points (spec Q-011, *Charts*, *Cauchy*); the value is packed into the layout array.</summary>
public enum Lab02ErrorMessage
{
    /// <summary>No message: the points, or nothing at progress 0.</summary>
    None = 0,

    /// <summary>"Every error is 0: nothing to show on a log scale.": every drawn error with k &gt;= 1 is 0.</summary>
    AllZero = 1,

    /// <summary>"Undefined - LLN does not apply.": Cauchy has no finite mean.</summary>
    Undefined = 2,
}

/// <summary>The role of a LAB02 legend entry (DEC-51): what it is drawn as.</summary>
public enum Lab02LegendRole
{
    /// <summary>Sequence 1, in the <c>highlight</c> role, thicker.</summary>
    Highlight,

    /// <summary>The other sequences, in <c>empirical</c> at reduced alpha.</summary>
    Others,

    /// <summary>The E[X] line, dashed <c>theory</c>.</summary>
    Mean,

    /// <summary>The band, a <c>theory</c> fill with edges.</summary>
    Band,

    /// <summary>The Error chart's reference line σ/√k.</summary>
    Reference,
}

/// <summary>One LAB02 legend entry: its role and its label.</summary>
public readonly record struct Lab02LegendEntry(Lab02LegendRole Role, string Label);

/// <summary>The band at one grid point: <c>E[X] ∓ 1.96·σ/√k</c>.</summary>
public readonly record struct Lab02BandPoint(int K, double Lower, double Upper);

/// <summary>
/// LAB02's two charts in data units (spec Q-011, *Charts*, *Sampling*, *Axis ranges*, *Held view*):
/// from a <see cref="Lab02Snapshot"/>, the computation's <see cref="ILab02Computation.RunningMean"/>
/// and the view parameters to the shared k-grid and the Error chart's log grid, every path's
/// points, the E[X] line, the band, the Error chart's points, gaps and message, the axis ranges and
/// ticks and the legend; packed into the two arrays of <c>draw</c> (layout v9, the paths kind) and
/// read back by <see cref="Unpack"/>. The same model draws the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Grid</b> (Q4). One k-grid shared by every path, depending on the x axis and n only:
/// k = 1, then each next k the least integer at least half a viewBox column (800 / 1 599 of the
/// 800-unit plot) further right on the axis, or k + 1 where one integer step is wider - so at most
/// 2 points per column and at most <see cref="GridMaxPoints"/> points, every integer where the
/// columns are wider than one step, and n last. A path's points are its running means at the grid
/// points up to the prefix, then the prefix itself appended when it is no grid point: the point's
/// k is <c>grid[i]</c> for <c>i &lt; P - 1</c> and the prefix for <c>i = P - 1</c>. The Error chart
/// always uses the log grid for n (Q12): the same grid under x = Log, a grid of its own under
/// x = Linear.</para>
/// <para><b>Owned points</b> (Q-009 rule 24). The model copies every running mean it reads into
/// buffers of its own, so a held view never reads the run. <see cref="Reusable"/> makes the model
/// a stage frame rewrites with <see cref="Update"/>: while the run (parameters other than the x axis
/// and the band, the seed, the computation) and the grid stay, it reads only the newly covered grid
/// points and the appended prefix point (M values each), never the points it already holds.</para>
/// <para><b>Ranges</b> (from parameters only, never the data or the progress). x: [1, max(n, 2)] on
/// either axis; at n = 1 linear [0, 2] whatever the setting (Q-027 rule 8).Running means y (Q-027 rules 1-4, DEC-198): E[X] ± 1.1 · 1.96σ, the band at k = 1
/// with headroom, each end clamped to the support; an end not clamped is rounded outward to one
/// decimal finer than the tick step and clamped again; ± 1 around E[X] when σ = 0; Cauchy x₀ ± 10γ.
/// The same with the band on or off. Error y (rule 5, DEC-197): the reference σ/√k over k = 1..n
/// with 10 % of its log span either side, at least one decade, centred on it, not rounded;
/// [0.01, 1] with no positive σ. Every mapped coordinate is clamped to <see cref="MaxOverflow"/>
/// past the plot.</para>
/// </remarks>
public sealed class Lab02ChartModel : ILabChartModel
{
    // ------------------------------------------------------------------------------------------
    // The packing of draw(stageId, geometry: Float64 MemoryView, layout: Int32 MemoryView, ...)
    // for the paths kind (StageLayout.KindPaths). wwwroot/js/lab-stage/core.js mirrors this table; a
    // change here changes StageLayout.Version and the module in the same commit. The entries
    // marked shared are StageLayout's header, at the same indices for every kind.
    //
    // layout (Int32Array), StageLayout.LayoutLength = 24 entries:
    //   [0]  Version              = 8 (StageLayout.Version)                          shared
    //   [1]  Kind                 = 2 (StageLayout.KindPaths)                        shared
    //   [2]  PathCount            M, the sequences (every one drawn; 0..50)
    //   [3]  PointsPerPath        P, points of each running-means path (0 = no paths)
    //   [4]  HighlightIndex       the highlighted path, always 0 (sequence 1)
    //   [5]  XAxis                the Running means x axis: 0 log, 1 linear
    //   [6]  Progress             k, observations shown                              shared
    //   [7]  Observations         n, the run's max: with [5] the grid's identity (sameShape)
    //   [8]  HasLine              1 when E[X] is drawn (0 under Cauchy)
    //   [9]  HasBand              1 when the band is drawn (band on, not Cauchy, σ > 0)
    //   [10] TagKind              the stage tag (StageTagKind)                       shared
    //   [11] Prefix               N, the observations the paths cover; the k of each path's
    //                             last point (= k unless provisional)                shared
    //   [12] GridCount            G, the Running means grid's points
    //   [13] GridOffset           geometry index of the grid's k values   (= GeometryHeaderLength)
    //   [14] YOffset              geometry index of the running means     (= GridOffset + G)
    //   [15] BandOffset           geometry index of the band half-widths  (= YOffset + M*P)
    //   [16] ErrorPlotHeight      the Error chart's plot height in viewBox units (its width is
    //                             the shared 800)
    //   [17] ErrorMessage         Lab02ErrorMessage: 0 none, 1 all zero, 2 undefined
    //   [18] ErrorGridCount       G_log, the Error chart's (log) grid's points; under x = Log
    //                             = G (shared), under x = Linear its own (0 under Cauchy)
    //   [19] ErrorGridOffset      under x = Log = GridOffset; under x = Linear
    //                             = BandOffset + (HasBand ? G : 0)
    //   [20] ErrorYOffset         under x = Log = YOffset; under x = Linear
    //                             = ErrorGridOffset + G_log
    //   [21] ErrorPointsPerPath   P_e, points of each Error path (= P under x = Log; 0 under Cauchy)
    //   [22] HasCaption           1 for the DEC-54 above-level model: axes, line, band, no paths
    //   [23]                      unused, 0
    //   Producer note (spec Q-027 rule 8): [5] is 1 whenever n = 1; [21] is 0 at n = 1.
    //
    // geometry (Float64Array), all in data units:
    //   [0] XMin  [1] XMax  [2] YMin  [3] YMax                 Running means axes (x in k)
    //   [4] ErrorXMin  [5] ErrorXMax  [6] ErrorYMin  [7] ErrorYMax   Error axes (log-log)
    //   [8] Mean  E[X]   [9] Sigma  σ  (NaN under Cauchy)      (GeometryHeaderLength = 10)
    //   GridOffset      + i         : k of grid point i                      (i = 0..G-1)
    //   YOffset         + j*P + i   : running mean of path j at its point i  (path-major)
    //   BandOffset      + i         : band half-width 1.96·σ/√k at grid point i (HasBand only)
    //   under x = Linear and not Cauchy:
    //   ErrorGridOffset + i         : k of log grid point i                  (i = 0..G_log-1)
    //   ErrorYOffset    + j*P_e + i : running mean of path j at its Error point i (path-major)
    // A path's point i sits at k = grid[i] for i < P - 1 and at k = Prefix for i = P - 1 (the same
    // for the Error paths over their grid). The module maps an Error point to |y - Mean|, leaves a
    // gap at an error of exactly 0, and draws the reference line Sigma / sqrt(k) from the header.
    // ------------------------------------------------------------------------------------------

    /// <summary>Layout index of the path count, M.</summary>
    public const int PathCountIndex = 2;

    /// <summary>Layout index of the points per running-means path, P.</summary>
    public const int PointsPerPathIndex = 3;

    /// <summary>Layout index of the highlighted path.</summary>
    public const int HighlightIndexIndex = 4;

    /// <summary>Layout index of the Running means x axis (<see cref="Lab02XAxis"/>).</summary>
    public const int XAxisIndex = 5;

    /// <summary>Layout index of n, the run's max.</summary>
    public const int ObservationsIndex = 7;

    /// <summary>Layout index of the has-line flag.</summary>
    public const int HasLineIndex = 8;

    /// <summary>Layout index of the has-band flag.</summary>
    public const int HasBandIndex = 9;

    /// <summary>Layout index of the Running means grid's count, G.</summary>
    public const int GridCountIndex = 12;

    /// <summary>Layout index of the geometry offset of the grid.</summary>
    public const int GridOffsetIndex = 13;

    /// <summary>Layout index of the geometry offset of the running means.</summary>
    public const int YOffsetIndex = 14;

    /// <summary>Layout index of the geometry offset of the band half-widths.</summary>
    public const int BandOffsetIndex = 15;

    /// <summary>Layout index of the Error chart's plot height, in viewBox units.</summary>
    public const int ErrorPlotHeightIndex = 16;

    /// <summary>Layout index of the <see cref="Lab02ErrorMessage"/>.</summary>
    public const int ErrorMessageIndex = 17;

    /// <summary>Layout index of the Error grid's count, G_log.</summary>
    public const int ErrorGridCountIndex = 18;

    /// <summary>Layout index of the geometry offset of the Error grid.</summary>
    public const int ErrorGridOffsetIndex = 19;

    /// <summary>Layout index of the geometry offset of the Error paths' running means.</summary>
    public const int ErrorYOffsetIndex = 20;

    /// <summary>Layout index of the points per Error path, P_e.</summary>
    public const int ErrorPointsPerPathIndex = 21;

    /// <summary>Layout index of the DEC-54 caption flag.</summary>
    public const int HasCaptionIndex = 22;

    /// <summary>Geometry index of E[X].</summary>
    public const int MeanGeometryIndex = 8;

    /// <summary>Geometry index of σ.</summary>
    public const int SigmaGeometryIndex = 9;

    /// <summary>The number of geometry entries before the grid.</summary>
    public const int GeometryHeaderLength = 10;

    /// <summary>The width of both charts' viewBox.</summary>
    public const double ViewBoxWidth = 800;

    /// <summary>The height of the Running means chart's viewBox.</summary>
    public const double ViewBoxHeight = 400;

    /// <summary>The height of the Error chart's viewBox: the smaller, secondary chart.</summary>
    public const int ErrorViewBoxHeight = 200;

    /// <summary>The most grid points: 2 per viewBox column of the 800-unit plot.</summary>
    public const int GridMaxPoints = 1_600;

    /// <summary>How far past the plot a mapped coordinate may reach, in viewBox units; further is clamped.</summary>
    public const double MaxOverflow = 1e5;

    /// <summary>
    /// The Running means y range is E[X] ± this many times the band half-width at k = 1
    /// (<see cref="Lab02.BandZ"/>·σ) before clamping and rounding (spec Q-027 rule 1, DEC-198).
    /// </summary>
    public const double RangeHeadroom = 1.1;

    /// <summary>The Cauchy y range is x₀ ± this many γ.</summary>
    public const double CauchyRangeScales = 10;

    /// <summary>The half span around E[X] of the Running means y range when σ = 0.</summary>
    public const double ZeroSigmaHalfSpan = 1;

    /// <summary>The share of the reference's log span the Error y axis adds on either side (spec Q-027 rule 5).</summary>
    public const double ErrorMarginShare = 0.1;

    /// <summary>The fewest decades the Error y axis spans (spec Q-027 rule 5, DEC-197).</summary>
    public const double ErrorMinDecades = 1;

    // The tick step the outward rounding of a Running means y end refers to (rule 2).
    private const int RangeTickTarget = 5;

    private const double FallbackErrorYMin = 0.01;
    private const double FallbackErrorYMax = 1;

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];

    private int[] _grid = [];
    private int[] _errorGrid = [];
    private double[] _ys = [];
    private double[] _errorYs = [];
    private double[] _band = [];
    private int _stride;
    private int _errorStride;
    private int _bandCount;

    // A reusable model's cache: the grid it holds, and the run its points were read from.
    private int _gridObservations = -1;
    private Lab02XAxis _gridAxis;
    private int _validGrid;
    private int _validErrorGrid;
    private Lab02Parameters? _runKey;
    private Seed _runSeed;
    private ILab02Computation? _runComputation;

    private Lab02ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    // The Error paths' running means: the shared ones under x = Log, their own under x = Linear.
    private double[] ErrorYs => XAxis == Lab02XAxis.Log ? _ys : _errorYs;

    private int ErrorStride => XAxis == Lab02XAxis.Log ? _stride : _errorStride;

    /// <summary>n, the run's max; with <see cref="XAxis"/> the grid's identity.</summary>
    public int Observations { get; private set; }

    /// <summary>The Running means x axis: the setting, but linear at n = 1 (spec Q-027 rule 8).</summary>
    public Lab02XAxis XAxis { get; private set; }

    /// <summary>The number of paths, M: every sequence.</summary>
    public int PathCount { get; private set; }

    /// <summary>The highlighted path: sequence 1, index 0.</summary>
    public int HighlightIndex => 0;

    /// <summary>The points of each running-means path, P; 0 when no path is drawn.</summary>
    public int PointsPerPath { get; private set; }

    /// <summary>The points of each Error path, P_e; 0 when the Error chart has none.</summary>
    public int ErrorPointsPerPath { get; private set; }

    /// <summary>The number of observations shown, <c>k</c>.</summary>
    public int Progress { get; private set; }

    /// <summary>The observations the paths cover, <c>N</c>: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix { get; private set; }

    /// <summary>True when the paths cover fewer observations than <see cref="Progress"/>.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a stage frame rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>True for the DEC-54 above-level model: axes, the line and the band, no paths, and the caption in each chart.</summary>
    public bool HasCaption { get; private set; }

    /// <summary>The caption of the DEC-54 above-level model; null otherwise.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>E[X]; NaN under Cauchy.</summary>
    public double Mean { get; private set; }

    /// <summary>σ; NaN under Cauchy.</summary>
    public double Sigma { get; private set; }

    /// <summary>True when the E[X] line is drawn: not under Cauchy.</summary>
    public bool HasLine { get; private set; }

    /// <summary>
    /// True when the band is drawn: the band is on, the distribution is not Cauchy and σ &gt; 0 (a
    /// zero-width band is neither drawn nor listed in the legend, at any n; DEC-397).
    /// </summary>
    public bool HasBand { get; private set; }

    /// <summary>
    /// True at n = 1 with the E[X] line (spec Q-027 rule 8): the Error chart draws no points and no
    /// reference and shows <see cref="Lab02Text.TooFewObservations"/>.
    /// </summary>
    public bool HasTooFewObservations => Observations == 1 && HasLine;

    /// <summary>True when the Error chart draws the reference line σ/√k: a finite positive σ, band on or off, n &gt; 1.</summary>
    public bool HasReference => HasLine && double.IsFinite(Sigma) && Sigma > 0 && !HasTooFewObservations;

    /// <summary>The Running means x-axis minimum, in k: 1; 0 at n = 1.</summary>
    public double XMin { get; private set; }

    /// <summary>The Running means x-axis maximum, in k: max(n, 2).</summary>
    public double XMax { get; private set; }

    /// <summary>The Running means y-axis minimum.</summary>
    public double YMin { get; private set; }

    /// <summary>The Running means y-axis maximum.</summary>
    public double YMax { get; private set; }

    /// <summary>The Error x-axis minimum (log), in k: 1.</summary>
    public double ErrorXMin { get; private set; }

    /// <summary>The Error x-axis maximum (log), in k: max(n, 2).</summary>
    public double ErrorXMax { get; private set; }

    /// <summary>The Error y-axis minimum (log).</summary>
    public double ErrorYMin { get; private set; }

    /// <summary>The Error y-axis maximum (log).</summary>
    public double ErrorYMax { get; private set; }

    /// <summary>What the Error chart shows instead of points.</summary>
    public Lab02ErrorMessage ErrorMessage { get; private set; }

    /// <summary>
    /// The Error chart's message text, worded by <paramref name="text"/>: <see cref="Lab02Text.TooFewObservations"/> with
    /// <see cref="Lab02ErrorMessage.None"/> at n = 1 (<see cref="HasTooFewObservations"/>); null with
    /// <see cref="Lab02ErrorMessage.None"/> otherwise.
    /// </summary>
    public string? ErrorMessageText(LabText text, Lab02Text lab02)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab02);
        return ErrorMessage switch
        {
            Lab02ErrorMessage.AllZero => lab02.ErrorAllZero,
            Lab02ErrorMessage.Undefined => text.ForUndefined(new NoFiniteMean()),
            _ => HasTooFewObservations ? lab02.TooFewObservations : null,
        };
    }

    /// <summary>The Running means grid's k values, ascending: depends on <see cref="XAxis"/> and <see cref="Observations"/> only.</summary>
    public IReadOnlyList<int> Grid => _grid;

    /// <summary>The Error chart's grid: the log grid for <see cref="Observations"/>, whatever the x axis.</summary>
    public IReadOnlyList<int> ErrorGrid => _errorGrid;

    /// <summary>
    /// The legend (DEC-51), worded by <paramref name="lab02"/>: "Sequence 1"; "Other sequences" when
    /// M &gt; 1; the E[X] line and the band where they are drawn; the Error chart's reference line
    /// where it is drawn.
    /// </summary>
    public IReadOnlyList<Lab02LegendEntry> Legend(Lab02Text lab02)
    {
        ArgumentNullException.ThrowIfNull(lab02);
        var entries = new List<Lab02LegendEntry>(5) { new(Lab02LegendRole.Highlight, lab02.LegendHighlight) };
        if (PathCount > 1)
        {
            entries.Add(new(Lab02LegendRole.Others, lab02.LegendOthers));
        }

        if (HasLine)
        {
            entries.Add(new(Lab02LegendRole.Mean, lab02.LegendMean));
        }

        if (HasBand)
        {
            entries.Add(new(Lab02LegendRole.Band, lab02.LegendBand));
        }

        if (HasReference)
        {
            entries.Add(new(Lab02LegendRole.Reference, lab02.LegendReference));
        }

        return entries;
    }

    /// <summary>
    /// The charts of <paramref name="snapshot"/>, computed for <paramref name="parameters"/>,
    /// reading the running means from <paramref name="computation"/> at the snapshot's prefix;
    /// immutable, owning its points.
    /// </summary>
    public static Lab02ChartModel From(Lab02Snapshot snapshot, Lab02Parameters parameters, ILab02Computation computation)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab02ChartModel(reusable: false);
        model.Write(parameters, snapshot.Progress, snapshot.Prefix, snapshot.Theory, computation, seed: null, caption: false);
        return model;
    }

    /// <summary>
    /// The DEC-54 above-level model of <paramref name="parameters"/> at <paramref name="progress"/>,
    /// with no run: both charts' axes, the E[X] line and the band where they apply
    /// (<see cref="Lab02Theory.For"/>), no paths, and the caption when <paramref name="caption"/>:
    /// the prerender keeps it; the live stage, which removes it (DEC-54), passes false.
    /// </summary>
    public static Lab02ChartModel NotComputed(Lab02Parameters parameters, int progress, bool caption = true)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        var model = new Lab02ChartModel(reusable: false);
        model.Write(parameters, progress, progress, Lab02Theory.For(parameters), computation: null, seed: null, caption: caption);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab02ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/>, computed for
    /// <paramref name="parameters"/> and <paramref name="seed"/>, reading from
    /// <paramref name="computation"/> only the running means it does not hold yet (see the
    /// remarks). Call it only in a frame that takes the shown result, while the run is at those
    /// inputs. Returns this model.
    /// </summary>
    public Lab02ChartModel Update(Lab02Snapshot snapshot, Lab02Parameters parameters, Seed seed, ILab02Computation computation)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(parameters, snapshot.Progress, snapshot.Prefix, snapshot.Theory, computation, seed, caption: false);
        return this;
    }

    /// <summary>
    /// This model with the band shown or not (a <c>band</c> change, which applies at once, during a
    /// hold too): no run is read. Under Cauchy or at σ = 0 there is no band either way. Returns this model.
    /// </summary>
    public Lab02ChartModel WithBand(bool showBand)
    {
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        HasBand = showBand && HasLine && double.IsFinite(Sigma) && Sigma > 0;
        WriteBand();
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab02ChartModel Copy()
    {
        var copy = new Lab02ChartModel(reusable: false);
        copy.CopyScalarsFrom(this);
        copy._grid = (int[])_grid.Clone();
        copy._errorGrid = ReferenceEquals(_errorGrid, _grid) ? copy._grid : (int[])_errorGrid.Clone();
        copy._stride = PointsPerPath;
        copy._ys = Compact(_ys, _stride, PathCount, PointsPerPath);
        if (XAxis == Lab02XAxis.Linear)
        {
            copy._errorStride = ErrorPointsPerPath;
            copy._errorYs = Compact(_errorYs, _errorStride, PathCount, ErrorPointsPerPath);
        }

        copy._band = _band.AsSpan(0, _bandCount).ToArray();
        copy._bandCount = _bandCount;
        return copy;
    }

    /// <summary>The k of point <paramref name="i"/> of every running-means path: a grid point, or the prefix for the last.</summary>
    public int PathK(int i)
    {
        CheckIndex(i, PointsPerPath);
        return i == PointsPerPath - 1 ? Prefix : _grid[i];
    }

    /// <summary>The running mean of path <paramref name="path"/> (sequence <c>path + 1</c>) at its point <paramref name="i"/>.</summary>
    public double PathY(int path, int i)
    {
        CheckIndex(path, PathCount);
        CheckIndex(i, PointsPerPath);
        return _ys[(path * _stride) + i];
    }

    /// <summary>The points of path <paramref name="path"/>, (k, running mean), left to right.</summary>
    public IReadOnlyList<ChartPoint> Path(int path)
    {
        CheckIndex(path, PathCount);
        var points = new ChartPoint[PointsPerPath];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new ChartPoint(PathK(i), _ys[(path * _stride) + i]);
        }

        return points;
    }

    /// <summary>The band at every grid point, left to right; empty when <see cref="HasBand"/> is false.</summary>
    public IReadOnlyList<Lab02BandPoint> Band()
    {
        if (!HasBand)
        {
            return [];
        }

        var points = new Lab02BandPoint[_bandCount];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new Lab02BandPoint(_grid[i], Mean - _band[i], Mean + _band[i]);
        }

        return points;
    }

    /// <summary>The band half-width 1.96·σ/√k at grid point <paramref name="i"/>.</summary>
    public double BandHalfWidth(int i)
    {
        CheckIndex(i, HasBand ? _bandCount : 0);
        return _band[i];
    }

    /// <summary>The k of point <paramref name="i"/> of every Error path: a log grid point, or the prefix for the last.</summary>
    public int ErrorK(int i)
    {
        CheckIndex(i, ErrorPointsPerPath);
        return i == ErrorPointsPerPath - 1 ? Prefix : _errorGrid[i];
    }

    /// <summary>The error |x̄ₖ − E[X]| of path <paramref name="path"/> at its Error point <paramref name="i"/>; 0 is a gap.</summary>
    public double ErrorValue(int path, int i)
    {
        CheckIndex(path, PathCount);
        CheckIndex(i, ErrorPointsPerPath);
        return Math.Abs(ErrorYs[(path * ErrorStride) + i] - Mean);
    }

    /// <summary>True when the Error point <paramref name="i"/> of path <paramref name="path"/> is not drawn: its error is exactly 0.</summary>
    public bool IsErrorGap(int path, int i) => ErrorValue(path, i) == 0;

    /// <summary>The Error points of path <paramref name="path"/>, (k, error), left to right, gaps included.</summary>
    public IReadOnlyList<ChartPoint> ErrorPath(int path)
    {
        CheckIndex(path, PathCount);
        var points = new ChartPoint[ErrorPointsPerPath];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new ChartPoint(ErrorK(i), ErrorValue(path, i));
        }

        return points;
    }

    /// <summary>The drawn runs of path <paramref name="path"/>'s Error points: split at every gap (an error of exactly 0).</summary>
    public IReadOnlyList<IReadOnlyList<ChartPoint>> ErrorSegments(int path)
    {
        var segments = new List<IReadOnlyList<ChartPoint>>();
        List<ChartPoint>? current = null;
        foreach (var point in ErrorPath(path))
        {
            if (point.Y == 0)
            {
                current = null;
                continue;
            }

            if (current is null)
            {
                current = [];
                segments.Add(current);
            }

            current.Add(point);
        }

        return segments;
    }

    /// <summary>The reference line σ/√k at <paramref name="k"/>.</summary>
    public double Reference(double k) => Sigma / Math.Sqrt(k);

    /// <summary>The x of <paramref name="k"/> on the Running means viewBox, clamped.</summary>
    public double ViewX(double k) => Clamp(
        XAxis == Lab02XAxis.Log
            ? Math.Log10(k) / Math.Log10(XMax) * ViewBoxWidth
            : (k - XMin) / (XMax - XMin) * ViewBoxWidth,
        ViewBoxWidth);

    /// <summary>The y of a running mean on the Running means viewBox (0 at the top), clamped.</summary>
    public double ViewY(double y) => Clamp(ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight), ViewBoxHeight);

    /// <summary>The x of <paramref name="k"/> on the Error viewBox (log), clamped.</summary>
    public double ErrorViewX(double k) => Clamp(Math.Log10(k) / Math.Log10(ErrorXMax) * ViewBoxWidth, ViewBoxWidth);

    /// <summary>The y of an error on the Error viewBox (log, 0 at the top), clamped.</summary>
    public double ErrorViewY(double error)
    {
        var low = Math.Log10(ErrorYMin);
        var high = Math.Log10(ErrorYMax);
        return Clamp(ErrorViewBoxHeight - ((Math.Log10(error) - low) / (high - low) * ErrorViewBoxHeight), ErrorViewBoxHeight);
    }

    /// <summary>
    /// The Running means x grid ticks: decades on a log axis, about 8 whole values on a linear one.
    /// Grid lines stand here; the labels are <see cref="XLabelTicks"/>.
    /// </summary>
    public IReadOnlyList<double> XTicks() =>
        XAxis == Lab02XAxis.Log ? Decades(XMin, XMax) : ChartTicks.For(XMin, XMax, target: 8, minStep: 1);

    /// <summary>The Running means y grid ticks (about 5); the labels are <see cref="YLabelTicks"/>.</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: RangeTickTarget);

    /// <summary>The Error x grid ticks: decades; the labels are <see cref="ErrorXLabelTicks"/>.</summary>
    public IReadOnlyList<double> ErrorXTicks() => Decades(ErrorXMin, ErrorXMax);

    /// <summary>
    /// The Error y grid ticks (spec Q-027 rule 6): <see cref="ChartTicks.LogTicks"/> - the decades,
    /// or 1, 2 and 5 times a power of ten on an axis with fewer than two. The labels are
    /// <see cref="ErrorYLabelTicks"/>.
    /// </summary>
    public IReadOnlyList<double> ErrorYTicks() => ChartTicks.LogTicks(ErrorYMin, ErrorYMax);

    /// <summary>
    /// The Running means x label ticks (spec Q-027 rule 9, DS-20): <see cref="XTicks"/> with each
    /// end added where no grid tick lies within 5 % of it (in decades on a log axis). An end is
    /// added when it is the list's first or last value and not in <see cref="XTicks"/>.
    /// </summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax, log: XAxis == Lab02XAxis.Log);

    /// <summary>The Running means y label ticks: <see cref="YTicks"/> with the unlabelled ends added (rule 9).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>The Error x label ticks: <see cref="ErrorXTicks"/> with the unlabelled ends added, in decades (rule 9).</summary>
    public IReadOnlyList<double> ErrorXLabelTicks() => ChartTicks.WithEnds(ErrorXTicks(), ErrorXMin, ErrorXMax, log: true);

    /// <summary>The Error y label ticks: <see cref="ErrorYTicks"/> with the unlabelled ends added, in decades (rule 9).</summary>
    public IReadOnlyList<double> ErrorYLabelTicks() => ChartTicks.WithEnds(ErrorYTicks(), ErrorYMin, ErrorYMax, log: true);

    /// <summary>
    /// The k-grid of <paramref name="axis"/> for <paramref name="observations"/> = n (Q4): k = 1, then
    /// each next k the least integer at least 1 / (<see cref="GridMaxPoints"/> - 1) of the axis
    /// further, or k + 1 where that is further still; n last (replacing a point too close to it).
    /// At most <see cref="GridMaxPoints"/> points, at most 2 per viewBox column.
    /// </summary>
    public static int[] GridFor(Lab02XAxis axis, int observations)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(observations, 1);
        var max = (double)Math.Max(observations, 2);
        var logMax = Math.Log10(max);
        const double Step = 1.0 / (GridMaxPoints - 1);
        double Position(double k) => axis == Lab02XAxis.Log ? Math.Log10(k) / logMax : (k - 1) / (max - 1);
        double At(double position) => axis == Lab02XAxis.Log ? Math.Pow(10, position * logMax) : 1 + (position * (max - 1));

        var grid = new List<int>(Math.Min(observations, GridMaxPoints)) { 1 };
        var k = 1;
        while (true)
        {
            var target = Position(k) + Step;
            if (target > 1)
            {
                break;
            }

            var next = Math.Max(k + 1L, (long)Math.Ceiling(At(target) - 1e-9));
            if (next > observations)
            {
                break;
            }

            k = (int)next;
            grid.Add(k);
        }

        if (grid[^1] != observations)
        {
            if (grid.Count > 1 && Position(observations) - Position(grid[^1]) < Step)
            {
                grid[^1] = observations;
            }
            else
            {
                grid.Add(observations);
            }
        }

        return [.. grid];
    }

    /// <summary>
    /// The model packed per the layout table into this model's own pack buffers, reused by every
    /// pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/> - a held model
    /// re-packed without reading the run.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var g = _grid.Length;
        var m = PathCount;
        var p = PointsPerPath;
        var gridOffset = GeometryHeaderLength;
        var yOffset = gridOffset + g;
        var bandOffset = yOffset + (m * p);
        var bandLength = HasBand ? _bandCount : 0;
        var sharedError = XAxis == Lab02XAxis.Log;
        var errorGridCount = _errorGrid.Length;
        int errorGridOffset, errorYOffset, length;
        if (sharedError)
        {
            errorGridOffset = gridOffset;
            errorYOffset = yOffset;
            length = bandOffset + bandLength;
        }
        else
        {
            errorGridOffset = bandOffset + bandLength;
            errorYOffset = errorGridOffset + errorGridCount;
            length = errorYOffset + (m * ErrorPointsPerPath);
        }

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindPaths;
        layout[PathCountIndex] = m;
        layout[PointsPerPathIndex] = p;
        layout[HighlightIndexIndex] = HighlightIndex;
        layout[XAxisIndex] = (int)XAxis;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[ObservationsIndex] = Observations;
        layout[HasLineIndex] = HasLine ? 1 : 0;
        layout[HasBandIndex] = HasBand ? 1 : 0;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[GridCountIndex] = g;
        layout[GridOffsetIndex] = gridOffset;
        layout[YOffsetIndex] = yOffset;
        layout[BandOffsetIndex] = bandOffset;
        layout[ErrorPlotHeightIndex] = ErrorViewBoxHeight;
        layout[ErrorMessageIndex] = (int)ErrorMessage;
        layout[ErrorGridCountIndex] = errorGridCount;
        layout[ErrorGridOffsetIndex] = errorGridOffset;
        layout[ErrorYOffsetIndex] = errorYOffset;
        layout[ErrorPointsPerPathIndex] = ErrorPointsPerPath;
        layout[HasCaptionIndex] = HasCaption ? 1 : 0;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[0] = XMin;
        geometry[1] = XMax;
        geometry[2] = YMin;
        geometry[3] = YMax;
        geometry[4] = ErrorXMin;
        geometry[5] = ErrorXMax;
        geometry[6] = ErrorYMin;
        geometry[7] = ErrorYMax;
        geometry[MeanGeometryIndex] = Mean;
        geometry[SigmaGeometryIndex] = Sigma;
        for (var i = 0; i < g; i++)
        {
            geometry[gridOffset + i] = _grid[i];
        }

        for (var j = 0; j < m; j++)
        {
            _ys.AsSpan(j * _stride, p).CopyTo(geometry.AsSpan(yOffset + (j * p)));
        }

        _band.AsSpan(0, bandLength).CopyTo(geometry.AsSpan(bandOffset));
        if (!sharedError)
        {
            for (var i = 0; i < errorGridCount; i++)
            {
                geometry[errorGridOffset + i] = _errorGrid[i];
            }

            var pe = ErrorPointsPerPath;
            for (var j = 0; j < m; j++)
            {
                _errorYs.AsSpan(j * _errorStride, pe).CopyTo(geometry.AsSpan(errorYOffset + (j * pe)));
            }
        }

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per the layout table; anything else throws.</summary>
    public static Lab02ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindPaths
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[XAxisIndex] is not ((int)Lab02XAxis.Log or (int)Lab02XAxis.Linear)
            || layout[ErrorMessageIndex] is < (int)Lab02ErrorMessage.None or > (int)Lab02ErrorMessage.Undefined
            || layout[PathCountIndex] < 0
            || layout[PointsPerPathIndex] < 0
            || layout[ErrorPointsPerPathIndex] < 0)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var axis = (Lab02XAxis)layout[XAxisIndex];
        var m = layout[PathCountIndex];
        var p = layout[PointsPerPathIndex];
        var pe = layout[ErrorPointsPerPathIndex];
        var g = layout[GridCountIndex];
        var gridOffset = layout[GridOffsetIndex];
        var yOffset = layout[YOffsetIndex];
        var bandOffset = layout[BandOffsetIndex];
        var hasBand = layout[HasBandIndex] == 1;
        var bandLength = hasBand ? g : 0;
        var errorGridCount = layout[ErrorGridCountIndex];
        var errorGridOffset = layout[ErrorGridOffsetIndex];
        var errorYOffset = layout[ErrorYOffsetIndex];
        var shared = axis == Lab02XAxis.Log;
        var expectedLength = shared ? bandOffset + bandLength : errorYOffset + (m * pe);
        if (gridOffset != GeometryHeaderLength
            || yOffset != gridOffset + g
            || bandOffset != yOffset + (m * p)
            || (shared && (errorGridOffset != gridOffset || errorYOffset != yOffset || errorGridCount != g || (pe != 0 && pe != p)))
            || (!shared && (errorGridOffset != bandOffset + bandLength || errorYOffset != errorGridOffset + errorGridCount))
            || geometry.Length != expectedLength)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab02ChartModel(reusable: false)
        {
            Observations = layout[ObservationsIndex],
            XAxis = axis,
            PathCount = m,
            PointsPerPath = p,
            ErrorPointsPerPath = pe,
            Progress = layout[StageLayout.ProgressIndex],
            Prefix = layout[StageLayout.PrefixIndex],
            HasCaption = layout[HasCaptionIndex] == 1,
            HasLine = layout[HasLineIndex] == 1,
            HasBand = hasBand,
            ErrorMessage = (Lab02ErrorMessage)layout[ErrorMessageIndex],
            XMin = geometry[0],
            XMax = geometry[1],
            YMin = geometry[2],
            YMax = geometry[3],
            ErrorXMin = geometry[4],
            ErrorXMax = geometry[5],
            ErrorYMin = geometry[6],
            ErrorYMax = geometry[7],
            Mean = geometry[MeanGeometryIndex],
            Sigma = geometry[SigmaGeometryIndex],
        };

        model._grid = ReadGrid(geometry.Slice(gridOffset, g));
        model._stride = p;
        model._ys = geometry.Slice(yOffset, m * p).ToArray();
        model._band = geometry.Slice(bandOffset, bandLength).ToArray();
        model._bandCount = bandLength;
        if (shared)
        {
            model._errorGrid = model._grid;
        }
        else
        {
            model._errorGrid = ReadGrid(geometry.Slice(errorGridOffset, errorGridCount));
            model._errorStride = pe;
            model._errorYs = geometry.Slice(errorYOffset, m * pe).ToArray();
        }

        return model;
    }

    // Writes the charts of parameters at (progress, prefix) into this model's buffers, reading the
    // running means from computation (none with caption: the DEC-54 model). seed is a reusable
    // model's cache key (null: always read every point).
    private void Write(
        Lab02Parameters parameters,
        int progress,
        int prefix,
        Lab02Theory theory,
        ILab02Computation? computation,
        Seed? seed,
        bool caption)
    {
        var n = parameters.Observations;
        var cauchy = parameters.Distribution == Lab02Distribution.Cauchy;
        Observations = n;

        // Rule 8: at n = 1 the x axis is linear [0, 2] whatever the setting; the setting stays.
        XAxis = n == 1 ? Lab02XAxis.Linear : parameters.XAxis;
        PathCount = parameters.Sequences;
        Progress = progress;
        Prefix = prefix;
        HasCaption = caption;
        Mean = theory.Mean.IsDefined ? theory.Mean.Value : double.NaN;
        Sigma = theory.StandardDeviation.IsDefined ? theory.StandardDeviation.Value : double.NaN;
        HasLine = !cauchy && double.IsFinite(Mean);
        HasBand = HasLine && parameters.ShowBand && double.IsFinite(Sigma) && Sigma > 0;

        WriteRanges(parameters);
        EnsureGrids(XAxis, n);
        WriteBand();

        if (caption || computation is null || prefix <= 0)
        {
            PointsPerPath = 0;
            ErrorPointsPerPath = 0;
            ForgetRun();
            ErrorMessage = cauchy ? Lab02ErrorMessage.Undefined : Lab02ErrorMessage.None;
            return;
        }

        if (seed is not { } runSeed
            || !ReferenceEquals(_runComputation, computation)
            || _runSeed != runSeed
            || _runKey is null
            || !SameRun(_runKey, parameters))
        {
            _validGrid = 0;
            _validErrorGrid = 0;
        }

        var shared = XAxis == Lab02XAxis.Log;
        EnsurePathBuffers();
        PointsPerPath = ReadPoints(_grid, _ys, _stride, ref _validGrid, prefix, PathCount, computation);
        if (cauchy || n == 1)
        {
            // Under Cauchy no errors exist; at n = 1 no trend can show (rule 8).
            ErrorPointsPerPath = 0;
        }
        else if (shared)
        {
            ErrorPointsPerPath = PointsPerPath;
        }
        else
        {
            ErrorPointsPerPath = ReadPoints(_errorGrid, _errorYs, _errorStride, ref _validErrorGrid, prefix, PathCount, computation);
        }

        ErrorMessage = cauchy ? Lab02ErrorMessage.Undefined
            : ErrorPointsPerPath > 0 && EveryErrorIsZero() ? Lab02ErrorMessage.AllZero
            : Lab02ErrorMessage.None;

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

    private void ForgetRun()
    {
        _runKey = null;
        _runComputation = null;
        _validGrid = 0;
        _validErrorGrid = 0;
    }

    private void WriteRanges(Lab02Parameters parameters)
    {
        var max = Math.Max(parameters.Observations, 2);

        // Rule 8: at n = 1 the Running means x axis is linear [0, 2], the one point mid-plot.
        XMin = parameters.Observations == 1 ? 0 : 1;
        XMax = max;
        ErrorXMin = 1;
        ErrorXMax = max;

        if (parameters.Distribution == Lab02Distribution.Cauchy)
        {
            YMin = parameters.CauchyLocation - (CauchyRangeScales * parameters.CauchyScale);
            YMax = parameters.CauchyLocation + (CauchyRangeScales * parameters.CauchyScale);
        }
        else
        {
            // Rules 1-3: the band at k = 1 with headroom, clamped to the support; an end not clamped
            // is rounded outward one decimal finer than the tick step, then clamped again.
            var (lower, upper) = Support(parameters);
            var halfSpan = RangeHeadroom * Lab02.BandZ * Sigma;
            var low = Mean - halfSpan;
            var high = Mean + halfSpan;
            if (!(high > low))
            {
                YMin = Math.Max(Mean - ZeroSigmaHalfSpan, lower);
                YMax = Math.Min(Mean + ZeroSigmaHalfSpan, upper);
            }
            else
            {
                var lowClamped = low <= lower;
                var highClamped = high >= upper;
                low = Math.Max(low, lower);
                high = Math.Min(high, upper);
                var step = ChartTicks.NiceStepFor(low, high, target: RangeTickTarget);
                if (double.IsFinite(step))
                {
                    var scale = Math.Pow(10, Math.Max(0, (int)-Math.Floor(Math.Log10(step) + 1e-9)) + 1);
                    if (!lowClamped)
                    {
                        low = Math.Max(Math.Floor((low * scale) + 1e-9) / scale, lower);
                    }

                    if (!highClamped)
                    {
                        high = Math.Min(Math.Ceiling((high * scale) - 1e-9) / scale, upper);
                    }
                }

                YMin = low;
                YMax = high;
            }
        }

        if (double.IsFinite(Sigma) && Sigma > 0)
        {
            // Rule 5: the reference σ/√k spans L = log10(√n) decades below log10(σ); the axis is
            // that span plus ErrorMarginShare of it on either side, at least ErrorMinDecades, centred.
            var span = 0.5 * Math.Log10(max);
            var centre = Math.Log10(Sigma) - (span / 2);
            var decades = Math.Max((1 + (2 * ErrorMarginShare)) * span, ErrorMinDecades);
            ErrorYMin = Math.Pow(10, centre - (decades / 2));
            ErrorYMax = Math.Pow(10, centre + (decades / 2));
        }
        else
        {
            ErrorYMin = FallbackErrorYMin;
            ErrorYMax = FallbackErrorYMax;
        }
    }

    // The support of the catalogue distribution: what a running mean can take.
    private static (double Lower, double Upper) Support(Lab02Parameters parameters) => parameters.Distribution switch
    {
        Lab02Distribution.Uniform => (parameters.A, parameters.B),
        Lab02Distribution.Exponential => (0, double.PositiveInfinity),
        Lab02Distribution.Binomial => (0, parameters.Trials),
        Lab02Distribution.Poisson => (0, double.PositiveInfinity),
        _ => (double.NegativeInfinity, double.PositiveInfinity),
    };

    private void EnsureGrids(Lab02XAxis axis, int observations)
    {
        if (_gridObservations == observations && _gridAxis == axis && _grid.Length > 0)
        {
            return;
        }

        _grid = GridFor(axis, observations);
        _errorGrid = axis == Lab02XAxis.Log ? _grid : GridFor(Lab02XAxis.Log, observations);
        _gridObservations = observations;
        _gridAxis = axis;
        _validGrid = 0;
        _validErrorGrid = 0;
    }

    private void EnsurePathBuffers()
    {
        var stride = _grid.Length + 1;
        if (_stride != stride || _ys.Length < PathCount * stride)
        {
            _ys = _ys.Length < PathCount * stride ? new double[PathCount * stride] : _ys;
            _stride = stride;
            _validGrid = 0;
        }

        if (XAxis == Lab02XAxis.Log)
        {
            // The Error paths read the shared running means.
            return;
        }

        var errorStride = _errorGrid.Length + 1;
        if (_errorStride != errorStride || _errorYs.Length < PathCount * errorStride)
        {
            _errorYs = _errorYs.Length < PathCount * errorStride ? new double[PathCount * errorStride] : _errorYs;
            _errorStride = errorStride;
            _validErrorGrid = 0;
        }
    }

    // Reads the running means of m paths at the grid points <= end into ys (stride per path),
    // then at end itself when it is no grid point; only grid points from valid on are read.
    // Returns the points per path.
    private static int ReadPoints(int[] grid, double[] ys, int stride, ref int valid, int end, int m, ILab02Computation computation)
    {
        var covered = UpperBound(grid, end);
        for (var i = valid; i < covered; i++)
        {
            var k = grid[i];
            for (var j = 0; j < m; j++)
            {
                ys[(j * stride) + i] = computation.RunningMean(j, k);
            }
        }

        valid = Math.Max(valid, covered);
        if (covered > 0 && grid[covered - 1] == end)
        {
            return covered;
        }

        for (var j = 0; j < m; j++)
        {
            ys[(j * stride) + covered] = computation.RunningMean(j, end);
        }

        // The slot of grid point `covered` now holds the end point.
        valid = Math.Min(valid, covered);
        return covered + 1;
    }

    // The number of grid points <= value.
    private static int UpperBound(int[] grid, int value)
    {
        var index = Array.BinarySearch(grid, value);
        return index >= 0 ? index + 1 : ~index;
    }

    private void WriteBand()
    {
        if (!HasBand)
        {
            _bandCount = 0;
            return;
        }

        var g = _grid.Length;
        if (_band.Length < g)
        {
            _band = new double[g];
        }

        for (var i = 0; i < g; i++)
        {
            _band[i] = Lab02.BandZ * (Sigma / Math.Sqrt(_grid[i]));
        }

        _bandCount = g;
    }

    private bool EveryErrorIsZero()
    {
        for (var j = 0; j < PathCount; j++)
        {
            for (var i = 0; i < ErrorPointsPerPath; i++)
            {
                if (Math.Abs(ErrorYs[(j * ErrorStride) + i] - Mean) != 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    // The same run: every parameter but the x axis and the band, which the running means do not depend on.
    private static bool SameRun(Lab02Parameters a, Lab02Parameters b) =>
        a with { XAxis = Lab02XAxis.Log, ShowBand = true } == b with { XAxis = Lab02XAxis.Log, ShowBand = true };

    private void CopyScalarsFrom(Lab02ChartModel other)
    {
        Observations = other.Observations;
        XAxis = other.XAxis;
        PathCount = other.PathCount;
        PointsPerPath = other.PointsPerPath;
        ErrorPointsPerPath = other.ErrorPointsPerPath;
        Progress = other.Progress;
        Prefix = other.Prefix;
        HasCaption = other.HasCaption;
        Mean = other.Mean;
        Sigma = other.Sigma;
        HasLine = other.HasLine;
        HasBand = other.HasBand;
        XMin = other.XMin;
        XMax = other.XMax;
        YMin = other.YMin;
        YMax = other.YMax;
        ErrorXMin = other.ErrorXMin;
        ErrorXMax = other.ErrorXMax;
        ErrorYMin = other.ErrorYMin;
        ErrorYMax = other.ErrorYMax;
        ErrorMessage = other.ErrorMessage;
    }

    // The first `count` values of each of m rows of `stride`, as one exact-length array of rows of `count`.
    private static double[] Compact(double[] source, int stride, int m, int count)
    {
        var compact = new double[m * count];
        for (var j = 0; j < m; j++)
        {
            source.AsSpan(j * stride, count).CopyTo(compact.AsSpan(j * count));
        }

        return compact;
    }

    private static int[] ReadGrid(ReadOnlySpan<double> values)
    {
        var grid = new int[values.Length];
        for (var i = 0; i < grid.Length; i++)
        {
            grid[i] = (int)values[i];
        }

        return grid;
    }

    private static IReadOnlyList<double> Decades(double min, double max)
    {
        if (!(min > 0) || !(max > min))
        {
            return [];
        }

        var first = (int)Math.Ceiling(Math.Log10(min) - 1e-9);
        var last = (int)Math.Floor(Math.Log10(max) + 1e-9);
        var ticks = new List<double>(Math.Max(0, last - first + 1));
        for (var e = first; e <= last; e++)
        {
            ticks.Add(Math.Pow(10, e));
        }

        return ticks;
    }

    private static double Clamp(double value, double size) => Math.Clamp(value, -MaxOverflow, size + MaxOverflow);

    private static void CheckIndex(int index, int count)
    {
        if ((uint)index >= (uint)count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The index must be 0..{count - 1}.");
        }
    }
}
