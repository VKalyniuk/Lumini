using Kmg.Lumini.Quant.LabEngine;
using Kmg.Lumini.Quant.LabEngine.Labs;
using Kmg.Lumini.Quant.Web.Text;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>
/// LAB13's charts in data units (spec Q-064, *Stage module: layout v15 and the joint kind*, *The
/// joint chart*, *The slice chart*): from the shown <see cref="Lab13Snapshot"/> and the
/// computation's accessors (or the parameters alone, the DEC-54 model with NoData) to the
/// scatter's points with their in-slice flags, the slice band, the theory ellipses' factor L, the
/// marginal histograms with their current ranges and maxima, and the slice histogram with its
/// theory density; packed into the two arrays of <c>draw</c> (layout v15,
/// <see cref="StageLayout.KindJoint"/>) and read back by <see cref="Unpack"/>. The same model draws
/// the SVG prerender.
/// </summary>
/// <remarks>
/// <para><b>Transformed points</b> (the exception to DEC-217, as the CAPM kind): each point is the
/// shown pair's <c>(x, y)</c> - <see cref="ILab13Computation.IndependentX"/> and
/// <see cref="ILab13Computation.IndependentY"/> in the independent view, else
/// <see cref="ILab13Computation.X"/> and <see cref="ILab13Computation.Y"/> - and its
/// <see cref="ILab13Computation.InSlice"/> flag, for <c>t &lt; Prefix</c>, read in O(1) each into
/// a buffer of the model's own, so a held view never reads the run (R3).</para>
/// <para><b>Axes</b> (R4): <see cref="AxesFor"/> from the parameters only; a model drag holds the
/// drag-start axes while the marginals and the slice histogram keep their current bin ranges,
/// which the module maps onto the held axes. A point beyond the held axes is not drawn, never
/// clamped, and is counted (<see cref="PointsOutside"/>).</para>
/// <para><b>Densities</b> (Q-063 R5): every bar is <see cref="ContinuousHistogram.Density"/>,
/// count / (k x bin width) with Below and Above in k; NaN while undefined.</para>
/// <para><b>Compact</b> (a card preview, DEC-147): the scatter's points, both marginal strips and
/// the ellipses only - the slice plot's height is 0.</para>
/// </remarks>
public sealed class Lab13ChartModel : ILabChartModel
{
    /// <summary>The width of every plot's viewBox.</summary>
    public const double ViewBoxWidth = Lab01ChartModel.ViewBoxWidth;

    /// <summary>The height of the scatter frame's viewBox (2:1), strips included.</summary>
    public const double ViewBoxHeight = Lab01ChartModel.ViewBoxHeight;

    /// <summary>The height of the slice plot's viewBox.</summary>
    public const int SmallPlotViewBoxHeight = 400;

    /// <summary>The most points drawn: the largest n (ENG-64).</summary>
    public const int MaxPoints = 5_000;

    /// <summary>Each marginal strip's share of the scatter frame's side (lab-stage/kinds/joint.js JointStripFraction).</summary>
    public const double StripFraction = 0.15;

    /// <summary>The X strip's height along the frame's top, in viewBox units.</summary>
    public const double StripHeight = ViewBoxHeight * StripFraction;

    /// <summary>The Y strip's width down the frame's right side, in viewBox units.</summary>
    public const double StripWidth = ViewBoxWidth * StripFraction;

    /// <summary>The points' plot's width: the frame minus the Y strip.</summary>
    public const double PlotWidth = ViewBoxWidth - StripWidth;

    /// <summary>The points' plot's height: the frame minus the X strip.</summary>
    public const double PlotHeight = ViewBoxHeight - StripHeight;

    /// <summary>The y headroom of the slice plot over its largest bar or theory value (DEC-73).</summary>
    public const double Headroom = Lab01ChartModel.Headroom;

    /// <summary>The bins of each marginal histogram.</summary>
    public const int MarginalBinCount = Lab13.MarginalBinCount;

    /// <summary>The bins of the slice histogram.</summary>
    public const int SliceBinCount = Lab13.SliceBinCount;

    /// <summary>The theory density's points over the slice's bin range.</summary>
    public const int SliceTheoryPointCount = StageLayout.JointSliceTheoryPointCount;

    private static readonly double InverseSqrtTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    private readonly bool _reusable;
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private double[] _geometry = [];
    private double[] _points = [];
    private readonly double[] _marginalX = new double[MarginalBinCount];
    private readonly double[] _marginalY = new double[MarginalBinCount];
    private readonly double[] _slice = new double[SliceBinCount];
    private readonly double[] _sliceTheory = new double[SliceTheoryPointCount];
    private Scalars _s;

    private Lab13ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>P, the points drawn: the prefix, 0 under NoData.</summary>
    public int PointCount => _s.PointCount;

    /// <summary>n, the run's points.</summary>
    public int SampleSize => _s.SampleSize;

    /// <summary>The progress shown, k.</summary>
    public int Progress => _s.Progress;

    /// <summary>The computed prefix the drawing covers.</summary>
    public int Prefix => _s.Prefix;

    /// <summary>Whether the drawing covers fewer points than the progress.</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The stage tag: Provisional while provisional, else none.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>Whether this model is rewritten by <see cref="Update"/>.</summary>
    public bool IsReusable => _reusable;

    /// <summary>Whether the DEC-54 caption is drawn (flag bit 4).</summary>
    public bool HasCaption => _s.HasCaption;

    /// <summary>The DEC-54 caption, or null.</summary>
    public string? Caption(LabText text) => HasCaption ? text.AboveLevelCaption : null;

    /// <summary>No computed data (flag bit 0): no points and no bars.</summary>
    public bool NoData => _s.NoData;

    /// <summary>The independent pair is shown (flag bit 1).</summary>
    public bool Independent => _s.Independent;

    /// <summary>The 1 sigma and 2 sigma ellipses are drawn (flag bit 2): the normal family with the ellipses on.</summary>
    public bool HasEllipses => _s.Ellipses;

    /// <summary>The slice has a theory density (flag bit 3): the normal family.</summary>
    public bool HasSliceTheory => _s.SliceTheory;

    /// <summary>No point lies in the slice (flag bit 5; not under NoData).</summary>
    public bool SliceEmpty => _s.SliceEmpty;

    /// <summary>Whether this is a card preview's model: no slice plot.</summary>
    public bool IsCompact => _s.IsCompact;

    /// <summary>The points beyond the held axes.</summary>
    public int PointsOutside => _s.PointsOutside;

    /// <summary>The points in the slice.</summary>
    public int SliceCount => _s.SliceCount;

    /// <summary>The held axes.</summary>
    public Lab13Axes Axes => _s.Axes;

    /// <summary>The held x axis's lower end.</summary>
    public double XMin => _s.Axes.XMin;

    /// <summary>The held x axis's upper end.</summary>
    public double XMax => _s.Axes.XMax;

    /// <summary>The held y axis's lower end.</summary>
    public double YMin => _s.Axes.YMin;

    /// <summary>The held y axis's upper end.</summary>
    public double YMax => _s.Axes.YMax;

    /// <summary>The slice band's left edge in x, <c>sigma_x (x0 - 0.25)</c>.</summary>
    public double BandLeft => _s.BandLeft;

    /// <summary>The slice band's right edge in x, <c>sigma_x (x0 + 0.25)</c>.</summary>
    public double BandRight => _s.BandRight;

    /// <summary>The band's centre, <c>sigma_x x0</c>: the slice heading's value.</summary>
    public double BandCentre => (BandLeft + BandRight) / 2;

    /// <summary>The ellipses' factor L's entry (1, 1): sigma_x.</summary>
    public double L11 => _s.L11;

    /// <summary>The ellipses' factor L's entry (2, 1): rho sigma_y, or 0 in the independent view.</summary>
    public double L21 => _s.L21;

    /// <summary>The ellipses' factor L's entry (2, 2): sigma_y sqrt(1 - rho^2), or sigma_y in the independent view.</summary>
    public double L22 => _s.L22;

    /// <summary>The slice plot's y maximum: 1.1 x the largest bar or theory value (DEC-73); 0 when both are 0.</summary>
    public double SliceYMax => _s.SliceYMax;

    /// <summary>The slice histogram's current bin range's lower end, <c>-AxisRange sigma_y</c>.</summary>
    public double SliceBinMin => _s.SliceBinMin;

    /// <summary>The slice histogram's current bin range's upper end, <c>AxisRange sigma_y</c>.</summary>
    public double SliceBinMax => _s.SliceBinMax;

    /// <summary>The X marginal's largest density (0 when none is positive).</summary>
    public double MarginalXDensityMax => _s.MarginalXDensityMax;

    /// <summary>The Y marginal's largest density (0 when none is positive).</summary>
    public double MarginalYDensityMax => _s.MarginalYDensityMax;

    /// <summary>The X marginal's current half-range, <c>AxisRange sigma_x</c>.</summary>
    public double MarginalXHalfRange => _s.MarginalXHalfRange;

    /// <summary>The Y marginal's current half-range, <c>AxisRange sigma_y</c>.</summary>
    public double MarginalYHalfRange => _s.MarginalYHalfRange;

    /// <summary>
    /// The scatter's caption row (DEC-54): "Showing the independent pair (Z1, Z2)" in the
    /// independent view, "{c} of {P} points beyond the chart's edges" when c &gt; 0 (not under
    /// NoData) and the DEC-54 caption, joined with a middle dot in that order; null for none or
    /// compact.
    /// </summary>
    public string? ScatterCaption(LabText text, Lab13Text lab13)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(lab13);
        if (IsCompact)
        {
            return null;
        }

        string?[] parts =
        [
            Independent ? lab13.IndependentCaption : null,
            !NoData && PointsOutside > 0 ? lab13.ScatterOutside(PointsOutside, PointCount) : null,
            Caption(text),
        ];
        var shown = parts.Where(part => part is not null).ToArray();
        return shown.Length == 0 ? null : string.Join(Lab13Text.CaptionSeparator, shown);
    }

    /// <summary>
    /// The axes for <paramref name="parameters"/> (R4): x over <c>+-AxisRange sigma_x</c> and y over
    /// <c>+-AxisRange sigma_y</c>, from the parameters only, never the progress (DS-19).
    /// </summary>
    public static Lab13Axes AxesFor(Lab13Parameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var x = Lab13.AxisRange * parameters.ScaleX;
        var y = Lab13.AxisRange * parameters.ScaleY;
        return new Lab13Axes(-x, x, -y, y);
    }

    /// <summary>
    /// An immutable model of <paramref name="snapshot"/>, reading the points from
    /// <paramref name="computation"/>; the axes are <paramref name="axes"/>, or
    /// <see cref="AxesFor"/> of <paramref name="parameters"/>.
    /// </summary>
    public static Lab13ChartModel From(
        Lab13Snapshot snapshot,
        Lab13Parameters parameters,
        ILab13Computation computation,
        Lab13Axes? axes = null,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        var model = new Lab13ChartModel(reusable: false);
        model.Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix,
            axes ?? AxesFor(parameters), caption: false, compact);
        return model;
    }

    /// <summary>
    /// The DEC-54 model of <paramref name="parameters"/> at <paramref name="progress"/>, with no run
    /// and NoData set (rule 3): the axes, the band, the ellipses and the slice theory; no points and
    /// no bars, and the caption when <paramref name="caption"/> (the prerender keeps it; the live
    /// stage passes false).
    /// </summary>
    public static Lab13ChartModel NotComputed(
        Lab13Parameters parameters,
        int progress,
        bool caption = true,
        bool compact = false,
        Lab13Axes? axes = null)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentOutOfRangeException.ThrowIfNegative(progress);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(progress, parameters.Points);
        var model = new Lab13ChartModel(reusable: false);
        model.Write(snapshot: null, Lab13Theory.For(parameters), parameters, computation: null, progress, progress,
            axes ?? AxesFor(parameters), caption, compact);
        return model;
    }

    /// <summary>
    /// An empty model for one stage frame to rewrite with <see cref="Update"/>; never hand it to a
    /// Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab13ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the charts of <paramref name="snapshot"/> shown per
    /// <paramref name="parameters"/> on <paramref name="axes"/> (the held drag-start axes during a
    /// model drag), reading the first <c>Prefix</c> points from <paramref name="computation"/> into
    /// its reused buffer. Call it only in a frame that takes the shown result, while the run is at
    /// those inputs. Returns this model; it allocates nothing once sized.
    /// </summary>
    public Lab13ChartModel Update(
        Lab13Snapshot snapshot,
        Lab13Parameters parameters,
        ILab13Computation computation,
        Lab13Axes axes,
        bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(computation);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, snapshot.Theory, parameters, computation, snapshot.Progress, snapshot.Prefix, axes, caption: false, compact);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab13ChartModel Copy()
    {
        var copy = new Lab13ChartModel(reusable: false) { _s = _s };
        copy._points = _points.AsSpan(0, StageLayout.JointPointStride * PointCount).ToArray();
        _marginalX.CopyTo(copy._marginalX, 0);
        _marginalY.CopyTo(copy._marginalY, 0);
        _slice.CopyTo(copy._slice, 0);
        _sliceTheory.CopyTo(copy._sliceTheory, 0);
        return copy;
    }

    /// <summary>Point <paramref name="t"/>'s shown x.</summary>
    public double PointX(int t)
    {
        CheckIndex(t, PointCount);
        return _points[StageLayout.JointPointStride * t];
    }

    /// <summary>Point <paramref name="t"/>'s shown y.</summary>
    public double PointY(int t)
    {
        CheckIndex(t, PointCount);
        return _points[(StageLayout.JointPointStride * t) + 1];
    }

    /// <summary>Whether point <paramref name="t"/> lies in the slice.</summary>
    public bool IsPointInSlice(int t)
    {
        CheckIndex(t, PointCount);
        return _points[(StageLayout.JointPointStride * t) + 2] == 1;
    }

    /// <summary>Whether point <paramref name="t"/> lies within the held axes.</summary>
    public bool IsPointInside(int t) => Within(PointX(t), XMin, XMax) && Within(PointY(t), YMin, YMax);

    /// <summary>The density of X marginal bin <paramref name="bin"/> on its current range; NaN undefined.</summary>
    public double MarginalXDensity(int bin)
    {
        CheckIndex(bin, MarginalBinCount);
        return _marginalX[bin];
    }

    /// <summary>The density of Y marginal bin <paramref name="bin"/> on its current range; NaN undefined.</summary>
    public double MarginalYDensity(int bin)
    {
        CheckIndex(bin, MarginalBinCount);
        return _marginalY[bin];
    }

    /// <summary>The density of slice bin <paramref name="bin"/> on [<see cref="SliceBinMin"/>, <see cref="SliceBinMax"/>]; NaN undefined.</summary>
    public double SliceDensity(int bin)
    {
        CheckIndex(bin, SliceBinCount);
        return _slice[bin];
    }

    /// <summary>
    /// The slice's theory density at <see cref="SliceTheoryAt"/> of <paramref name="i"/>; NaN without
    /// <see cref="HasSliceTheory"/>.
    /// </summary>
    public double SliceTheoryDensity(int i)
    {
        CheckIndex(i, SliceTheoryPointCount);
        return _sliceTheory[i];
    }

    /// <summary>The y of theory point <paramref name="i"/>: <c>SliceBinMin + i (SliceBinMax - SliceBinMin) / 40</c>.</summary>
    public double SliceTheoryAt(int i)
    {
        CheckIndex(i, SliceTheoryPointCount);
        return SliceBinMin + ((SliceBinMax - SliceBinMin) * i / (SliceTheoryPointCount - 1));
    }

    /// <summary>x on the points' plot, in viewBox units: [XMin, XMax] onto [0, PlotWidth].</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * PlotWidth;

    /// <summary>y on the points' plot, in viewBox units: [YMin, YMax] onto [ViewBoxHeight, StripHeight].</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * PlotHeight);

    /// <summary>A slice plot's x (a y value) in viewBox units: the held [YMin, YMax] onto [0, ViewBoxWidth].</summary>
    public double SliceViewX(double y) => (y - YMin) / (YMax - YMin) * ViewBoxWidth;

    /// <summary>A slice plot's density in viewBox units: [0, SliceYMax] onto [SmallPlotViewBoxHeight, 0] (1 when SliceYMax is 0).</summary>
    public double SliceViewY(double density) =>
        SmallPlotViewBoxHeight - (density / (SliceYMax > 0 ? SliceYMax : 1) * SmallPlotViewBoxHeight);

    /// <summary>The scatter's x grid ticks.</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8);

    /// <summary>The scatter's y grid ticks.</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5);

    /// <summary>The scatter's x label ticks, ends added (DS-20).</summary>
    public IReadOnlyList<double> XLabelTicks() => ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>The scatter's y label ticks, ends added (DS-20).</summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>The slice plot's x grid ticks, over the held [YMin, YMax].</summary>
    public IReadOnlyList<double> SliceXTicks() => ChartTicks.For(YMin, YMax, target: 8);

    /// <summary>The slice plot's x label ticks, ends added.</summary>
    public IReadOnlyList<double> SliceXLabelTicks() => ChartTicks.WithEnds(SliceXTicks(), YMin, YMax);

    /// <summary>The slice plot's y grid ticks above 0; none while <see cref="SliceYMax"/> is 0.</summary>
    public IReadOnlyList<double> SliceYTicks() =>
        SliceYMax > 0 ? ChartTicks.For(0, SliceYMax, target: 5).Where(tick => tick > 0).ToArray() : [];

    /// <summary>
    /// The slice plot's y label ticks, both ends added (DS-20): 0 below, as the canvas's
    /// endLabels() over [0, SliceYMax] (lab-stage/kinds/joint.js), and the upper end; none while
    /// <see cref="SliceYMax"/> is 0.
    /// </summary>
    public IReadOnlyList<double> SliceYLabelTicks() =>
        SliceYMax > 0 ? ChartTicks.WithEnds(SliceYTicks(), 0, SliceYMax) : [];

    /// <summary>
    /// The model packed per layout v15's joint kind into this model's own pack buffers, reused by
    /// every pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>; it allocates nothing once sized. The tag is
    /// <see cref="TagKind"/>, or <see cref="StageTagKind.Updating"/> when <paramref name="updating"/>.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var p = PointCount;
        var pointsOffset = StageLayout.JointGeometryHeaderLength;
        var marginalXOffset = pointsOffset + (StageLayout.JointPointStride * p);
        var marginalYOffset = marginalXOffset + MarginalBinCount;
        var sliceOffset = marginalYOffset + MarginalBinCount;
        var length = sliceOffset + SliceBinCount + (HasSliceTheory ? SliceTheoryPointCount : 0);

        var layout = _layout;
        Array.Clear(layout);
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = StageLayout.KindJoint;
        layout[StageLayout.JointPointCountIndex] = p;
        layout[StageLayout.JointSampleSizeIndex] = SampleSize;
        layout[StageLayout.JointPointsOutsideIndex] = PointsOutside;
        layout[StageLayout.JointFlagsIndex] = Flags;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[StageLayout.JointPointsOffsetIndex] = pointsOffset;
        layout[StageLayout.JointMarginalXOffsetIndex] = marginalXOffset;
        layout[StageLayout.JointMarginalYOffsetIndex] = marginalYOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;
        layout[StageLayout.JointSliceOffsetIndex] = sliceOffset;
        layout[StageLayout.JointSmallPlotHeightIndex] = IsCompact ? 0 : SmallPlotViewBoxHeight;
        layout[StageLayout.JointMarginalBinCountIndex] = MarginalBinCount;
        layout[StageLayout.JointSliceBinCountIndex] = SliceBinCount;
        layout[StageLayout.JointSliceCountIndex] = SliceCount;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[StageLayout.JointXMinIndex] = XMin;
        geometry[StageLayout.JointXMaxIndex] = XMax;
        geometry[StageLayout.JointYMinIndex] = YMin;
        geometry[StageLayout.JointYMaxIndex] = YMax;
        geometry[StageLayout.JointBandLeftIndex] = BandLeft;
        geometry[StageLayout.JointBandRightIndex] = BandRight;
        geometry[StageLayout.JointL11Index] = L11;
        geometry[StageLayout.JointL21Index] = L21;
        geometry[StageLayout.JointL22Index] = L22;
        geometry[StageLayout.JointSliceYMaxIndex] = SliceYMax;
        geometry[StageLayout.JointSliceBinMinIndex] = SliceBinMin;
        geometry[StageLayout.JointSliceBinMaxIndex] = SliceBinMax;
        geometry[StageLayout.JointMarginalXDensityMaxIndex] = MarginalXDensityMax;
        geometry[StageLayout.JointMarginalXHalfRangeIndex] = MarginalXHalfRange;
        geometry[StageLayout.JointMarginalYHalfRangeIndex] = MarginalYHalfRange;
        geometry[StageLayout.JointMarginalYDensityMaxIndex] = MarginalYDensityMax;
        _points.AsSpan(0, StageLayout.JointPointStride * p).CopyTo(geometry.AsSpan(pointsOffset));
        _marginalX.CopyTo(geometry.AsSpan(marginalXOffset));
        _marginalY.CopyTo(geometry.AsSpan(marginalYOffset));
        _slice.CopyTo(geometry.AsSpan(sliceOffset));
        if (HasSliceTheory)
        {
            _sliceTheory.CopyTo(geometry.AsSpan(sliceOffset + SliceBinCount));
        }

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per layout v15's joint kind; anything else throws.</summary>
    public static Lab13ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        const int AllFlags = StageLayout.JointFlagNoData | StageLayout.JointFlagIndependent | StageLayout.JointFlagEllipses
            | StageLayout.JointFlagSliceTheory | StageLayout.JointFlagHasCaption | StageLayout.JointFlagSliceEmpty;
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] != StageLayout.KindJoint
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex]
            || layout[StageLayout.JointSampleSizeIndex] < 1
            || layout[StageLayout.ProgressIndex] > layout[StageLayout.JointSampleSizeIndex]
            || layout[StageLayout.JointPointCountIndex] is < 0 or > MaxPoints
            || layout[StageLayout.JointPointsOutsideIndex] < 0
            || layout[StageLayout.JointPointsOutsideIndex] > layout[StageLayout.JointPointCountIndex]
            || layout[StageLayout.JointSliceCountIndex] < 0
            || layout[StageLayout.JointSliceCountIndex] > layout[StageLayout.JointPointCountIndex]
            || layout[StageLayout.JointSmallPlotHeightIndex] is not (0 or SmallPlotViewBoxHeight)
            || layout[StageLayout.JointMarginalBinCountIndex] != MarginalBinCount
            || layout[StageLayout.JointSliceBinCountIndex] != SliceBinCount
            || layout[StageLayout.JointFlagsIndex] is < 0 or > AllFlags)
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var p = layout[StageLayout.JointPointCountIndex];
        var flags = layout[StageLayout.JointFlagsIndex];
        var prefix = layout[StageLayout.PrefixIndex];
        var noData = (flags & StageLayout.JointFlagNoData) != 0;
        var theory = (flags & StageLayout.JointFlagSliceTheory) != 0;
        var pointsOffset = layout[StageLayout.JointPointsOffsetIndex];
        var marginalXOffset = layout[StageLayout.JointMarginalXOffsetIndex];
        var marginalYOffset = layout[StageLayout.JointMarginalYOffsetIndex];
        var sliceOffset = layout[StageLayout.JointSliceOffsetIndex];
        if (pointsOffset != StageLayout.JointGeometryHeaderLength
            || marginalXOffset != pointsOffset + (StageLayout.JointPointStride * p)
            || marginalYOffset != marginalXOffset + MarginalBinCount
            || sliceOffset != marginalYOffset + MarginalBinCount
            || geometry.Length != sliceOffset + SliceBinCount + (theory ? SliceTheoryPointCount : 0)
            || p != (noData ? 0 : prefix)
            || (noData && (layout[StageLayout.JointPointsOutsideIndex] != 0 || layout[StageLayout.JointSliceCountIndex] != 0
                || (flags & StageLayout.JointFlagSliceEmpty) != 0)))
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab13ChartModel(reusable: false)
        {
            _s = new Scalars
            {
                PointCount = p,
                SampleSize = layout[StageLayout.JointSampleSizeIndex],
                Progress = layout[StageLayout.ProgressIndex],
                Prefix = prefix,
                HasCaption = (flags & StageLayout.JointFlagHasCaption) != 0,
                NoData = noData,
                Independent = (flags & StageLayout.JointFlagIndependent) != 0,
                Ellipses = (flags & StageLayout.JointFlagEllipses) != 0,
                SliceTheory = theory,
                SliceEmpty = (flags & StageLayout.JointFlagSliceEmpty) != 0,
                IsCompact = layout[StageLayout.JointSmallPlotHeightIndex] == 0,
                PointsOutside = layout[StageLayout.JointPointsOutsideIndex],
                SliceCount = layout[StageLayout.JointSliceCountIndex],
                Axes = new Lab13Axes(
                    geometry[StageLayout.JointXMinIndex],
                    geometry[StageLayout.JointXMaxIndex],
                    geometry[StageLayout.JointYMinIndex],
                    geometry[StageLayout.JointYMaxIndex]),
                BandLeft = geometry[StageLayout.JointBandLeftIndex],
                BandRight = geometry[StageLayout.JointBandRightIndex],
                L11 = geometry[StageLayout.JointL11Index],
                L21 = geometry[StageLayout.JointL21Index],
                L22 = geometry[StageLayout.JointL22Index],
                SliceYMax = geometry[StageLayout.JointSliceYMaxIndex],
                SliceBinMin = geometry[StageLayout.JointSliceBinMinIndex],
                SliceBinMax = geometry[StageLayout.JointSliceBinMaxIndex],
                MarginalXDensityMax = geometry[StageLayout.JointMarginalXDensityMaxIndex],
                MarginalXHalfRange = geometry[StageLayout.JointMarginalXHalfRangeIndex],
                MarginalYHalfRange = geometry[StageLayout.JointMarginalYHalfRangeIndex],
                MarginalYDensityMax = geometry[StageLayout.JointMarginalYDensityMaxIndex],
            },
        };

        model._points = geometry.Slice(pointsOffset, StageLayout.JointPointStride * p).ToArray();
        geometry.Slice(marginalXOffset, MarginalBinCount).CopyTo(model._marginalX);
        geometry.Slice(marginalYOffset, MarginalBinCount).CopyTo(model._marginalY);
        geometry.Slice(sliceOffset, SliceBinCount).CopyTo(model._slice);
        if (theory)
        {
            geometry.Slice(sliceOffset + SliceBinCount, SliceTheoryPointCount).CopyTo(model._sliceTheory);
        }
        else
        {
            Array.Fill(model._sliceTheory, double.NaN);
        }

        return model;
    }

    // Layout [5]: bits 0-5 (StageLayout.JointFlag*).
    private int Flags =>
        (NoData ? StageLayout.JointFlagNoData : 0)
        | (Independent ? StageLayout.JointFlagIndependent : 0)
        | (HasEllipses ? StageLayout.JointFlagEllipses : 0)
        | (HasSliceTheory ? StageLayout.JointFlagSliceTheory : 0)
        | (HasCaption ? StageLayout.JointFlagHasCaption : 0)
        | (SliceEmpty ? StageLayout.JointFlagSliceEmpty : 0);

    // Writes the charts into this model's buffers: snapshot the histograms and the slice count
    // (null: the DEC-54 model, NoData), computation the points, theory and parameters the header
    // and the slice theory, axes the held ranges.
    private void Write(
        Lab13Snapshot? snapshot,
        Lab13Theory theory,
        Lab13Parameters parameters,
        ILab13Computation? computation,
        int progress,
        int prefix,
        Lab13Axes axes,
        bool caption,
        bool compact)
    {
        if (!double.IsFinite(axes.XMin) || !double.IsFinite(axes.XMax) || !(axes.XMax > axes.XMin)
            || !double.IsFinite(axes.YMin) || !double.IsFinite(axes.YMax) || !(axes.YMax > axes.YMin))
        {
            throw new ArgumentException("The axes must be finite with each maximum above its minimum.", nameof(axes));
        }

        var noData = snapshot is null;
        var independent = parameters.IndependentView;
        var sx = parameters.ScaleX;
        var sy = parameters.ScaleY;
        var sliceHalfRange = Lab13.AxisRange * sy;
        _s = new Scalars
        {
            PointCount = noData ? 0 : prefix,
            SampleSize = parameters.Points,
            Progress = progress,
            Prefix = prefix,
            HasCaption = caption,
            NoData = noData,
            Independent = independent,
            Ellipses = parameters.Family == Lab13Family.Normal && parameters.ShowsEllipses,
            SliceTheory = theory.HasSliceTheory,
            SliceEmpty = snapshot is not null && snapshot.SliceCount == 0,
            IsCompact = compact,
            SliceCount = snapshot?.SliceCount ?? 0,
            Axes = axes,
            BandLeft = sx * (parameters.SliceCentre - Lab13.SliceHalfWidth),
            BandRight = sx * (parameters.SliceCentre + Lab13.SliceHalfWidth),
            L11 = independent ? sx : theory.L11,
            L21 = independent ? 0 : theory.L21,
            L22 = independent ? sy : theory.L22,
            SliceBinMin = -sliceHalfRange,
            SliceBinMax = sliceHalfRange,
            MarginalXHalfRange = Lab13.AxisRange * sx,
            MarginalYHalfRange = Lab13.AxisRange * sy,
        };

        WritePoints(computation, independent);
        _s.MarginalXDensityMax = WriteDensities(snapshot?.MarginalX, _marginalX);
        _s.MarginalYDensityMax = WriteDensities(snapshot?.MarginalY, _marginalY);
        var largestBar = WriteDensities(snapshot?.SliceHistogram, _slice);
        var largestTheory = WriteSliceTheory(theory);
        _s.SliceYMax = Headroom * Math.Max(largestBar, largestTheory);
    }

    // The first P points of the shown pair with their in-slice flags, and the count beyond the
    // held axes.
    private void WritePoints(ILab13Computation? computation, bool independent)
    {
        var p = _s.PointCount;
        if (p > MaxPoints)
        {
            throw new ArgumentOutOfRangeException(nameof(computation), p, $"At most {MaxPoints} points are drawn.");
        }

        var stride = StageLayout.JointPointStride;
        var need = stride * p;
        if (_points.Length < need)
        {
            _points = new double[Math.Min(Math.Max(need, _points.Length * 2), stride * MaxPoints)];
        }

        var outside = 0;
        for (var t = 0; t < p; t++)
        {
            var x = independent ? computation!.IndependentX(t) : computation!.X(t);
            var y = independent ? computation.IndependentY(t) : computation.Y(t);
            _points[stride * t] = x;
            _points[(stride * t) + 1] = y;
            _points[(stride * t) + 2] = computation.InSlice(t) ? 1 : 0;
            if (!(Within(x, _s.Axes.XMin, _s.Axes.XMax) && Within(y, _s.Axes.YMin, _s.Axes.YMax)))
            {
                outside++;
            }
        }

        _s.PointsOutside = outside;
    }

    // Each bin's density (NaN undefined: all NaN without a histogram or while it is empty); returns
    // the largest, 0 for none. ContinuousHistogram.Density's formula, from the counts and edges so
    // no Estimate is allocated per frame.
    private static double WriteDensities(ContinuousHistogram? histogram, double[] target)
    {
        var largest = 0.0;
        var total = histogram?.Total ?? 0;
        for (var b = 0; b < target.Length; b++)
        {
            var density = total == 0
                ? double.NaN
                : histogram!.Counts[b] / (total * (histogram.Edge(b + 1) - histogram.Edge(b)));
            target[b] = density;
            if (density > largest)
            {
                largest = density;
            }
        }

        return largest;
    }

    // The slice's theory density, N(SliceMean, SliceStandardDeviation^2), at the 41 points evenly
    // spaced over the slice's bin range; NaN without slice theory. Returns the largest value, 0 for none.
    private double WriteSliceTheory(Lab13Theory theory)
    {
        if (theory is not { HasSliceTheory: true, SliceMean: { } mean, SliceStandardDeviation: { } sd } || !(sd > 0))
        {
            Array.Fill(_sliceTheory, double.NaN);
            return 0;
        }

        var largest = 0.0;
        for (var i = 0; i < SliceTheoryPointCount; i++)
        {
            var z = (SliceTheoryAt(i) - mean) / sd;
            var density = Math.Exp(-0.5 * z * z) * InverseSqrtTwoPi / sd;
            _sliceTheory[i] = density;
            largest = Math.Max(largest, density);
        }

        return largest;
    }

    // Inside [min, max], as the module's within(): a NaN is outside.
    private static bool Within(double v, double min, double max) => v >= min && v <= max;

    private static void CheckIndex(int index, int count)
    {
        if (index < 0 || index >= count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"Must be in 0..{count - 1}.");
        }
    }

    // The model's scalars, set by Write or Unpack and copied whole by Copy.
    private struct Scalars
    {
        public int PointCount;
        public int SampleSize;
        public int Progress;
        public int Prefix;
        public bool HasCaption;
        public bool NoData;
        public bool Independent;
        public bool Ellipses;
        public bool SliceTheory;
        public bool SliceEmpty;
        public bool IsCompact;
        public int PointsOutside;
        public int SliceCount;
        public Lab13Axes Axes;
        public double BandLeft;
        public double BandRight;
        public double L11;
        public double L21;
        public double L22;
        public double SliceYMax;
        public double SliceBinMin;
        public double SliceBinMax;
        public double MarginalXDensityMax;
        public double MarginalXHalfRange;
        public double MarginalYHalfRange;
        public double MarginalYDensityMax;
    }
}
