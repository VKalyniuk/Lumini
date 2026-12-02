using Kmg.Lumini.Quant.LabEngine.Labs;

namespace Kmg.Lumini.Quant.Web.Labs;

/// <summary>What a LAB01 chart's y-axis shows; the value is packed into the layout array.</summary>
public enum ChartYAxis
{
    /// <summary>Density: bar areas compare with the area under the pdf.</summary>
    Density = 0,

    /// <summary>Frequency: each bar is the share of observations in it.</summary>
    Frequency = 1,

    /// <summary>Probability mass, for a discrete distribution.</summary>
    ProbabilityMass = 2,
}

/// <summary>One histogram bar in data units: from <see cref="X0"/> to <see cref="X1"/>, <see cref="Height"/> tall.</summary>
public readonly record struct ChartBar(double X0, double X1, double Height);

/// <summary>One overlay point in data units: a pdf sample, or a pmf marker at a value.</summary>
public readonly record struct ChartPoint(double X, double Y);

/// <summary>
/// LAB01's held chart top (spec Q-045, A3b, DEC-399): the y maximum a frame keeps during a run,
/// <see cref="None"/> (NaN) when there is none and the top is fitted afresh.
/// </summary>
public readonly record struct Lab01Tops(double YMax)
{
    /// <summary>No held top: the next build fits its top to the content.</summary>
    public static Lab01Tops None { get; } = new(double.NaN);
}

/// <summary>The stage tag a packed chart asks the stage module for (spec Q-009, rule 18); the value is packed into the layout array.</summary>
public enum StageTagKind
{
    /// <summary>No tag: a complete result.</summary>
    None = 0,

    /// <summary>"Preview: first N of k observations": the bars cover fewer observations than the progress.</summary>
    Provisional = 1,

    /// <summary>"Updating...": a held complete result past one second of hold.</summary>
    Updating = 2,
}

/// <summary>
/// The two arrays of <c>draw</c> as exact-length views of a model's pack buffers (spec Q-009,
/// rule 24): valid until the model is packed or updated again, so a reader copies them first.
/// </summary>
public readonly ref struct Lab01PackedChart
{
    /// <summary>A packed chart of <paramref name="geometry"/> and <paramref name="layout"/>.</summary>
    public Lab01PackedChart(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        Geometry = geometry;
        Layout = layout;
    }

    /// <summary>The geometry, exactly as long as the layout says.</summary>
    public ReadOnlySpan<double> Geometry { get; }

    /// <summary>The layout, <see cref="StageLayout.LayoutLength"/> entries.</summary>
    public ReadOnlySpan<int> Layout { get; }

    /// <summary>Splits the chart into its geometry and layout.</summary>
    public void Deconstruct(out ReadOnlySpan<double> geometry, out ReadOnlySpan<int> layout)
    {
        geometry = Geometry;
        layout = Layout;
    }
}

/// <summary>
/// LAB01's chart in data units (spec Q-006): from a <see cref="Lab01Snapshot"/> and the y-axis
/// choice to the bars, the theory overlay, the axis ranges and the sample strip's last
/// observations; packed into the two arrays the JS module's <c>draw</c> reads, and read back by
/// <see cref="Unpack"/>. The same model draws the SVG prerender, mapped by <see cref="ViewX"/> and
/// <see cref="ViewY"/> onto the fixed 800 x 400 viewBox.
/// </summary>
/// <remarks>
/// <para><b>Bars.</b> Continuous: one per bin, <c>[e_i, e_(i+1)]</c>; Density height
/// <c>count / (total * width)</c>, Frequency height <c>count / total</c>. Discrete: one per value
/// <c>v</c> of the display range, <c>[v - 0.4, v + 0.4]</c>, height <c>count / total</c> (the
/// empirical mass). At progress 0 every bar is there with height 0.</para>
/// <para><b>Overlay.</b> Continuous: the pdf sampled every 2 viewBox units across the 800-wide
/// viewBox, 401 points from the x-axis minimum to its maximum; under Frequency each sample is
/// scaled by the bin width (<c>pdf(x) * width</c>, the expected share of a bin), so it stays
/// comparable with the bars. Discrete: one marker per value, <c>(v, P(X = v))</c>.</para>
/// <para><b>Axes.</b> x: the bin range for a continuous distribution, <c>[lower - 0.5,
/// upper + 0.5]</c> of the display range for a discrete one, its end labels the outermost values
/// <c>lower</c> and <c>upper</c> (spec Q-045, A4). y: from 0 to the top
/// <see cref="ChartTicks.FittedMax"/> fits to the largest bar or overlay value (1 when both are 0),
/// or the held top while <see cref="ChartTicks.HeldMax"/> keeps it (A3, A3b); a share under
/// Frequency, never a count axis. Every axis labels both its ends (A1, A2).</para>
/// <para><b>Two kinds of model</b> (spec Q-009, rule 24). <see cref="From"/>, <see cref="Copy"/>
/// and <see cref="Unpack"/> make an immutable model, the only kind handed to a Razor component.
/// <see cref="Reusable"/> makes the per-frame model a <see cref="Lab01StageFrame"/> owns (never
/// static: the previews share the runtime): <see cref="Update"/> rewrites it in place, writing
/// the bars and the recent observations into buffers reused across frames and keeping the theory
/// overlay while the parameters (all but the sample size), the y-axis and the bins stay. Every
/// model packs into buffers of its own, reused by each <see cref="Pack"/>.</para>
/// </remarks>
public sealed class Lab01ChartModel
{
    // ------------------------------------------------------------------------------------------
    // The packing of draw(stageId, geometry: Float64 MemoryView, layout: Int32 MemoryView, ...).
    // wwwroot/js/lab-stage/core.js mirrors this table; a change here changes StageLayout.Version and
    // the module in the same commit. The entries marked shared are StageLayout's header, at the
    // same indices for every kind (spec Q-011); the others are LAB01's own.
    //
    // layout (Int32Array), StageLayout.LayoutLength = 24 entries:
    //   [0] Version              = 8 (StageLayout.Version)                         shared
    //   [1] Kind                 0 continuous, 1 discrete (2..4 other labs')       shared
    //   [2] YAxis                0 density, 1 frequency, 2 probability mass
    //   [3] BarCount             B
    //   [4] OverlayCount         P  (pdf points, or pmf markers)
    //   [5] RecentCount          R  (0..60)
    //   [6] Progress             k, observations shown                             shared
    //   [7] BarsOffset           index of the first bar in geometry   (= GeometryHeaderLength)
    //   [8] OverlayOffset        index of the first overlay point     (= BarsOffset + 3B)
    //   [9] RecentOffset         index of the first recent value      (= OverlayOffset + 2P)
    //   [10] TagKind             the stage tag (spec Q-009, StageTagKind): 0 none, 1 preview,
    //                            2 updating                                        shared
    //   [11] Prefix              N, the observations the bars cover (= k unless provisional)
    //                                                                              shared
    //   [12]..[23]               unused by LAB01, always 0 (the other kinds' entries)
    //
    // geometry (Float64Array), RecentOffset + R entries, all in data units:
    //   [0] XMin   [1] XMax   [2] YMin (always 0)   [3] YMax         (GeometryHeaderLength = 4)
    //   BarsOffset    + 3i + 0..2 : bar i     x0, x1, height          (i = 0..B-1, left to right)
    //   OverlayOffset + 2j + 0..1 : point j   x, y                    (j = 0..P-1, left to right)
    //   RecentOffset  + r         : recent r  observation value       (r = 0..R-1, oldest first;
    //                                                                  the newest is last)
    //
    // The stage's geometry (full form; the compact form is the bare 800 x 400 plot), shared by
    // Lab01StageSvg and the module so the canvas takes the SVG's box. Chart text is never scaled
    // with the drawing (DEC-40, DEC-42: fixed rem sizes at every width, the same in the SVG and the
    // canvas, ticks thinned, never shrunk): the SVG prerender draws only the plot in its viewBox and sets the text as HTML around it, in a
    // grid inside an @container wrapper with 8 px above and 12 px right of it:
    //   y title | y tick labels | plot          the title a rotated line of text-label, the labels
    //           |               | x tick labels  text-xs mono, right-aligned, the column reserved
    //           |               | x title        as the longest label's characters in ch; columns
    //           |               | sample strip   ColumnGapRem apart, rows as below
    // In viewBox units, which scale with the plot's width:
    //   plot                    x 0..800, y 0..400
    //   StripHeight      = 24   the sample strip, on the plot's x scale
    //   TickLength       = 6    tick marks, outside the plot
    // In rem, which do not:
    //   TickLabelRem     = 0.75   tick labels (text-xs, mono), one line of XLabelRowRem
    //   TitleLineRem     = 1.225  an axis title's line (text-label, 0.875rem at leading 1.4)
    //   CharRem          = 0.45   one mono character of a tick label (0.6 em of 0.75rem, 1ch)
    //   ColumnGapRem     = 0.5    between the y title, the y labels and the plot
    //   XLabelGapRem     = 0.5    from the plot's bottom to the x labels' row
    //   XLabelRowRem     = 1      the x labels' row; the x title's row follows, then the strip
    //   ThinGapRem       = 0.5    the least gap between two visible x labels
    //   YThinGapRem      = 0.25   the least gap between two visible y labels (rows of XLabelRowRem)
    // The SVG cannot measure text without script, so it reserves CharRem per character and thins
    // at the floors of ChartTickBands (container queries); the canvas measures its labels and
    // thins at its own width with the same rule (ChartTicks.Thin, mirrored by thin()).
    // ------------------------------------------------------------------------------------------

    /// <summary>Layout index of the <see cref="ChartYAxis"/>.</summary>
    public const int YAxisIndex = 2;

    /// <summary>Layout index of the bar count.</summary>
    public const int BarCountIndex = 3;

    /// <summary>Layout index of the overlay point count.</summary>
    public const int OverlayCountIndex = 4;

    /// <summary>Layout index of the recent observation count.</summary>
    public const int RecentCountIndex = 5;

    /// <summary>Layout index of the geometry offset of the first bar.</summary>
    public const int BarsOffsetIndex = 7;

    /// <summary>Layout index of the geometry offset of the first overlay point.</summary>
    public const int OverlayOffsetIndex = 8;

    /// <summary>Layout index of the geometry offset of the first recent observation.</summary>
    public const int RecentOffsetIndex = 9;

    /// <summary>The number of geometry entries before the first bar: XMin, XMax, YMin, YMax.</summary>
    public const int GeometryHeaderLength = 4;

    /// <summary>Geometry entries per bar: x0, x1, height.</summary>
    public const int BarStride = 3;

    /// <summary>Geometry entries per overlay point: x, y.</summary>
    public const int PointStride = 2;

    /// <summary>The width of the SVG prerender's viewBox.</summary>
    public const double ViewBoxWidth = 800;

    /// <summary>The height of the SVG prerender's viewBox.</summary>
    public const double ViewBoxHeight = 400;

    /// <summary>The height of the sample strip in viewBox units.</summary>
    public const double StripHeight = 24;

    /// <summary>The length of a tick mark outside the plot, in viewBox units.</summary>
    public const double TickLength = 6;

    /// <summary>The tick labels' font size (text-xs), in rem.</summary>
    public const double TickLabelRem = 0.75;

    /// <summary>One line of an axis title (text-label at leading 1.4), in rem.</summary>
    public const double TitleLineRem = 1.225;

    /// <summary>One mono character of a tick label (0.6 em of <see cref="TickLabelRem"/>, 1ch), in rem.</summary>
    public const double CharRem = 0.45;

    /// <summary>The gap between the y title, the y tick labels and the plot, in rem.</summary>
    public const double ColumnGapRem = 0.5;

    /// <summary>The gap from the plot's bottom to the x tick labels' row, in rem.</summary>
    public const double XLabelGapRem = 0.5;

    /// <summary>The x tick labels' row (and a y tick label's extent), in rem.</summary>
    public const double XLabelRowRem = 1;

    /// <summary>The least gap between two visible x tick labels, in rem.</summary>
    public const double ThinGapRem = 0.5;

    /// <summary>The least gap between two visible y tick labels, in rem.</summary>
    public const double YThinGapRem = 0.25;

    /// <summary>
    /// The plot's width in rem in a full-form chart whose container (the SVG's wrapper) is
    /// <paramref name="containerRem"/> wide: less the y title's line, the y labels' column of
    /// <paramref name="yLabelChars"/> characters and the two gaps; never below zero.
    /// </summary>
    public static double PlotWidthRem(double containerRem, int yLabelChars) =>
        Math.Max(0, containerRem - PlotInsetRem(yLabelChars));

    /// <summary>
    /// How far the plot's left edge sits from the container's, in rem, in a full-form chart whose
    /// longest y tick label has <paramref name="yLabelChars"/> characters (the legend starts there).
    /// </summary>
    public static double PlotInsetRem(int yLabelChars) =>
        TitleLineRem + ColumnGapRem + (yLabelChars * CharRem) + ColumnGapRem;

    /// <summary>The pdf is sampled every this many viewBox units across <see cref="ViewBoxWidth"/>.</summary>
    public const double OverlayStepViewUnits = 2;

    /// <summary>The number of pdf samples: 800 / 2 + 1.</summary>
    public const int ContinuousOverlayPointCount = (int)(ViewBoxWidth / OverlayStepViewUnits) + 1;

    /// <summary>Half the width of a discrete bar, in data units, so neighbouring values keep a gap.</summary>
    public const double DiscreteBarHalfWidth = 0.4;

    /// <summary>The y-axis maximum is this factor times the largest bar or overlay value.</summary>
    public const double Headroom = 1.1;

    private readonly bool _reusable;
    private readonly ViewList<ChartBar> _bars = new();
    private readonly ViewList<double> _recent = new();
    private readonly int[] _layout = new int[StageLayout.LayoutLength];
    private ViewList<ChartPoint> _overlay = new();
    private double[] _geometry = [];

    // The overlay cache of a reusable model: what the overlay in _overlay was computed for.
    private Lab01Parameters? _overlayParameters;
    private ChartYAxis _overlayAxis;
    private double _overlayXMin;
    private double _overlayXMax;
    private int _overlayBins;
    private double _overlayMax;

    private Lab01ChartModel(bool reusable)
    {
        _reusable = reusable;
    }

    /// <summary>True for a discrete distribution: the overlay is one marker per value.</summary>
    public bool IsDiscrete { get; private set; }

    /// <summary>What the y-axis shows.</summary>
    public ChartYAxis YAxis { get; private set; }

    /// <summary>The x-axis minimum.</summary>
    public double XMin { get; private set; }

    /// <summary>The x-axis maximum.</summary>
    public double XMax { get; private set; }

    /// <summary>The y-axis minimum: always 0.</summary>
    public double YMin => 0;

    /// <summary>The y-axis maximum.</summary>
    public double YMax { get; private set; }

    /// <summary>The chart's top, for a frame to hold into its next build (spec Q-045, A3b).</summary>
    public Lab01Tops Tops => new(YMax);

    /// <summary>The bars, left to right.</summary>
    public IReadOnlyList<ChartBar> Bars => _bars;

    /// <summary>
    /// The theory overlay, left to right: pdf samples, or pmf markers. In a reusable model it is
    /// the same instance for as long as the overlay is cached, and a new one when it is recomputed.
    /// </summary>
    public IReadOnlyList<ChartPoint> Overlay => _overlay;

    /// <summary>The sample strip's last observations, oldest first.</summary>
    public IReadOnlyList<double> Recent => _recent;

    /// <summary>The number of observations shown, <c>k</c>.</summary>
    public int Progress { get; private set; }

    /// <summary>The number of observations the bars cover, <c>N</c>: <see cref="Progress"/> unless provisional.</summary>
    public int Prefix { get; private set; }

    /// <summary>True when the bars cover fewer observations than <see cref="Progress"/> (spec Q-009).</summary>
    public bool IsProvisional => Prefix < Progress;

    /// <summary>The tag <see cref="Pack"/> writes unless asked for <see cref="StageTagKind.Updating"/>.</summary>
    public StageTagKind TagKind => IsProvisional ? StageTagKind.Provisional : StageTagKind.None;

    /// <summary>True for a model a <see cref="Lab01StageFrame"/> rewrites each frame (<see cref="Reusable"/>).</summary>
    public bool IsReusable => _reusable;

    /// <summary>
    /// The chart of <paramref name="snapshot"/>, immutable; <paramref name="yAxis"/> applies to a
    /// continuous distribution, a discrete one always shows <see cref="ChartYAxis.ProbabilityMass"/>.
    /// </summary>
    public static Lab01ChartModel From(Lab01Snapshot snapshot, Lab01YAxis yAxis)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var model = new Lab01ChartModel(reusable: false);
        model.Write(snapshot, yAxis, cacheKey: null, Lab01Tops.None);
        return model;
    }

    /// <summary>
    /// An empty model for one <see cref="Lab01StageFrame"/> to rewrite each frame with
    /// <see cref="Update"/>; never hand it to a Razor component, hand a <see cref="Copy"/>.
    /// </summary>
    public static Lab01ChartModel Reusable() => new(reusable: true);

    /// <summary>
    /// Rewrites this reusable model with the chart of <paramref name="snapshot"/>, computed for
    /// <paramref name="parameters"/> (whose <see cref="Lab01Parameters.YAxis"/> it shows), in its
    /// reused buffers; the theory overlay is recomputed only when the parameters other than the
    /// sample size, the y-axis or the bins changed. Returns this model. The top is fitted afresh.
    /// </summary>
    public Lab01ChartModel Update(Lab01Snapshot snapshot, Lab01Parameters parameters) =>
        Update(snapshot, parameters, Lab01Tops.None);

    /// <summary>
    /// As <see cref="Update(Lab01Snapshot, Lab01Parameters)"/>, keeping the top of
    /// <paramref name="held"/> while the content stays inside its band (spec Q-045, A3b,
    /// <see cref="ChartTicks.HeldMax"/>); <see cref="Tops"/> reads the resulting top back.
    /// </summary>
    public Lab01ChartModel Update(Lab01Snapshot snapshot, Lab01Parameters parameters, Lab01Tops held)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(parameters);
        if (!_reusable)
        {
            throw new InvalidOperationException("Only a reusable model is updated; this one is immutable.");
        }

        Write(snapshot, parameters.YAxis, parameters, held);
        return this;
    }

    /// <summary>An immutable copy of this model, with arrays of its own: what a Razor component gets.</summary>
    public Lab01ChartModel Copy()
    {
        var copy = new Lab01ChartModel(reusable: false)
        {
            IsDiscrete = IsDiscrete,
            YAxis = YAxis,
            XMin = XMin,
            XMax = XMax,
            YMax = YMax,
            Progress = Progress,
            Prefix = Prefix,
        };
        copy._bars.CopyFrom(_bars);
        copy._overlay.CopyFrom(_overlay);
        copy._recent.CopyFrom(_recent);
        return copy;
    }

    /// <summary>The x of a data value on the 800-wide viewBox.</summary>
    public double ViewX(double x) => (x - XMin) / (XMax - XMin) * ViewBoxWidth;

    /// <summary>The y of a data value on the 400-high viewBox (0 at the top).</summary>
    public double ViewY(double y) => ViewBoxHeight - ((y - YMin) / (YMax - YMin) * ViewBoxHeight);

    /// <summary>The x-axis ticks the SVG and the stage module draw (about 8; whole for a discrete axis).</summary>
    public IReadOnlyList<double> XTicks() => ChartTicks.For(XMin, XMax, target: 8, minStep: IsDiscrete ? 1 : 0);

    /// <summary>The y-axis ticks the SVG and the stage module draw (about 5, above zero).</summary>
    public IReadOnlyList<double> YTicks() => ChartTicks.For(YMin, YMax, target: 5).Where(tick => tick > 0).ToArray();

    /// <summary>
    /// The x label ticks (spec Q-045, A1, A4): <see cref="XTicks"/> with both ends labelled
    /// (<see cref="ChartTicks.WithEnds"/>); on a discrete axis the ends are the outermost support
    /// values, half a bar inside the axis ends, never a half-slot value.
    /// </summary>
    public IReadOnlyList<double> XLabelTicks() => IsDiscrete
        ? ChartTicks.WithEnds(XTicks(), XMin + 0.5, XMax - 0.5)
        : ChartTicks.WithEnds(XTicks(), XMin, XMax);

    /// <summary>
    /// The y label ticks (spec Q-045, A1, A2): <see cref="YTicks"/> with 0 and <see cref="YMax"/>
    /// labelled; an added end gets a tick mark and its <see cref="ChartTicks.EndLabel"/>, never a grid line.
    /// </summary>
    public IReadOnlyList<double> YLabelTicks() => ChartTicks.WithEnds(YTicks(), YMin, YMax);

    /// <summary>
    /// The characters of the longest y tick label, added ends included (spec Q-045, A1): as
    /// Lab02StageSvg.AxisLabels writes them; 0 with no ticks.
    /// </summary>
    public int YLabelChars() =>
        Lab02StageSvg.AxisLabels.Of(YTicks(), YLabelTicks(), count: false).Texts
            .Select(label => label.Length).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The model packed per the layout table into this model's own pack buffers, reused by every
    /// pack: the exact-length geometry and layout views of <c>draw</c>, valid until the next
    /// <see cref="Pack"/> or <see cref="Update"/>. The tag is <see cref="TagKind"/>, or
    /// <see cref="StageTagKind.Updating"/> when <paramref name="updating"/> - a held model
    /// re-packed without recomputing it.
    /// </summary>
    public Lab01PackedChart Pack(bool updating = false)
    {
        var barsOffset = GeometryHeaderLength;
        var overlayOffset = barsOffset + (BarStride * _bars.Count);
        var recentOffset = overlayOffset + (PointStride * _overlay.Count);
        var length = recentOffset + _recent.Count;

        var layout = _layout;
        layout[StageLayout.VersionIndex] = StageLayout.Version;
        layout[StageLayout.KindIndex] = IsDiscrete ? StageLayout.KindDiscrete : StageLayout.KindContinuous;
        layout[YAxisIndex] = (int)YAxis;
        layout[BarCountIndex] = _bars.Count;
        layout[OverlayCountIndex] = _overlay.Count;
        layout[RecentCountIndex] = _recent.Count;
        layout[StageLayout.ProgressIndex] = Progress;
        layout[BarsOffsetIndex] = barsOffset;
        layout[OverlayOffsetIndex] = overlayOffset;
        layout[RecentOffsetIndex] = recentOffset;
        layout[StageLayout.TagKindIndex] = (int)(updating ? StageTagKind.Updating : TagKind);
        layout[StageLayout.PrefixIndex] = Prefix;

        if (_geometry.Length < length)
        {
            _geometry = new double[Math.Max(length, _geometry.Length * 2)];
        }

        var geometry = _geometry;
        geometry[0] = XMin;
        geometry[1] = XMax;
        geometry[2] = YMin;
        geometry[3] = YMax;
        var bars = _bars.Items;
        for (var i = 0; i < _bars.Count; i++)
        {
            var at = barsOffset + (BarStride * i);
            geometry[at] = bars[i].X0;
            geometry[at + 1] = bars[i].X1;
            geometry[at + 2] = bars[i].Height;
        }

        var overlay = _overlay.Items;
        for (var j = 0; j < _overlay.Count; j++)
        {
            var at = overlayOffset + (PointStride * j);
            geometry[at] = overlay[j].X;
            geometry[at + 1] = overlay[j].Y;
        }

        _recent.Items.AsSpan(0, _recent.Count).CopyTo(geometry.AsSpan(recentOffset));

        return new Lab01PackedChart(geometry.AsSpan(0, length), layout);
    }

    /// <summary>Reads an immutable model back from arrays packed per the layout table; anything else throws.</summary>
    public static Lab01ChartModel Unpack(ReadOnlySpan<double> geometry, ReadOnlySpan<int> layout)
    {
        if (layout.Length != StageLayout.LayoutLength
            || layout[StageLayout.VersionIndex] != StageLayout.Version
            || layout[StageLayout.KindIndex] is not (StageLayout.KindContinuous or StageLayout.KindDiscrete)
            || layout[StageLayout.TagKindIndex] is < (int)StageTagKind.None or > (int)StageTagKind.Updating
            || layout[StageLayout.PrefixIndex] < 0
            || layout[StageLayout.PrefixIndex] > layout[StageLayout.ProgressIndex])
        {
            throw new ArgumentException("The layout does not follow the layout table.", nameof(layout));
        }

        var barCount = layout[BarCountIndex];
        var overlayCount = layout[OverlayCountIndex];
        var recentCount = layout[RecentCountIndex];
        var barsOffset = layout[BarsOffsetIndex];
        var overlayOffset = layout[OverlayOffsetIndex];
        var recentOffset = layout[RecentOffsetIndex];
        if (barsOffset != GeometryHeaderLength
            || overlayOffset != barsOffset + (BarStride * barCount)
            || recentOffset != overlayOffset + (PointStride * overlayCount)
            || geometry.Length != recentOffset + recentCount)
        {
            throw new ArgumentException("The geometry does not match the layout.", nameof(geometry));
        }

        var model = new Lab01ChartModel(reusable: false)
        {
            IsDiscrete = layout[StageLayout.KindIndex] == StageLayout.KindDiscrete,
            YAxis = (ChartYAxis)layout[YAxisIndex],
            XMin = geometry[0],
            XMax = geometry[1],
            YMax = geometry[3],
            Progress = layout[StageLayout.ProgressIndex],
            Prefix = layout[StageLayout.PrefixIndex],
        };

        var bars = model._bars.Resize(barCount);
        for (var i = 0; i < barCount; i++)
        {
            var at = barsOffset + (BarStride * i);
            bars[i] = new ChartBar(geometry[at], geometry[at + 1], geometry[at + 2]);
        }

        var overlay = model._overlay.Resize(overlayCount);
        for (var j = 0; j < overlayCount; j++)
        {
            var at = overlayOffset + (PointStride * j);
            overlay[j] = new ChartPoint(geometry[at], geometry[at + 1]);
        }

        geometry.Slice(recentOffset, recentCount).CopyTo(model._recent.Resize(recentCount));
        return model;
    }

    // Writes the chart of snapshot into this model's buffers. cacheKey is the parameters the
    // snapshot was computed for (a reusable model's Update): the overlay is kept while it, the
    // y-axis, the x range and the bins stay; null (From) always computes it. held is the top
    // kept while the content stays inside its band (ChartTicks.HeldMax); None fits it afresh.
    private void Write(Lab01Snapshot snapshot, Lab01YAxis yAxis, Lab01Parameters? cacheKey, Lab01Tops held)
    {
        Progress = snapshot.Progress;
        Prefix = snapshot.Prefix;
        IsDiscrete = snapshot.IsDiscrete;

        var recentSource = snapshot.Recent;
        var recent = _recent.Resize(recentSource.Count);
        for (var r = 0; r < recentSource.Count; r++)
        {
            recent[r] = recentSource[r];
        }

        var barMax = snapshot.IsDiscrete ? WriteDiscrete(snapshot, cacheKey) : WriteContinuous(snapshot, yAxis, cacheKey);
        var max = Math.Max(barMax, _overlayMax);
        YMax = ChartTicks.HeldMax(held.YMax, max);
    }

    private double WriteContinuous(Lab01Snapshot snapshot, Lab01YAxis yAxis, Lab01Parameters? cacheKey)
    {
        var histogram = snapshot.Continuous!;
        var axis = yAxis == Lab01YAxis.Frequency ? ChartYAxis.Frequency : ChartYAxis.Density;
        var binCount = histogram.Counts.Length;
        var total = histogram.Total;
        YAxis = axis;

        var bars = _bars.Resize(binCount);
        var barMax = 0.0;
        for (var i = 0; i < binCount; i++)
        {
            var height = total == 0
                ? 0
                : axis == ChartYAxis.Density
                    ? histogram.Density(i).Value
                    : histogram.Frequency(i).Value;
            bars[i] = new ChartBar(histogram.Edge(i), histogram.Edge(i + 1), height);
            barMax = Math.Max(barMax, height);
        }

        var xMin = histogram.Edge(0);
        var xMax = histogram.Edge(binCount);
        XMin = xMin;
        XMax = xMax;
        if (OverlayCached(cacheKey, axis, xMin, xMax, binCount))
        {
            return barMax;
        }

        var distribution = snapshot.Theory.Continuous!;
        var scale = axis == ChartYAxis.Frequency ? (xMax - xMin) / binCount : 1.0;
        var overlay = NewOverlay(ContinuousOverlayPointCount);
        var steps = ContinuousOverlayPointCount - 1;
        for (var j = 0; j <= steps; j++)
        {
            var x = j == steps ? xMax : xMin + ((xMax - xMin) * j / steps);
            overlay[j] = new ChartPoint(x, distribution.Density(x) * scale);
        }

        CacheOverlay(cacheKey, axis, xMin, xMax, binCount);
        return barMax;
    }

    private double WriteDiscrete(Lab01Snapshot snapshot, Lab01Parameters? cacheKey)
    {
        var histogram = snapshot.Discrete!;
        var distribution = snapshot.Theory.Discrete!;
        var (lower, upper) = distribution.DisplayRange;
        var total = histogram.Total;
        var count = upper - lower + 1;
        YAxis = ChartYAxis.ProbabilityMass;

        var bars = _bars.Resize(count);
        var barMax = 0.0;
        for (var i = 0; i < count; i++)
        {
            var value = lower + i;
            var height = total == 0 ? 0 : histogram.Mass(value).Value;
            bars[i] = new ChartBar(value - DiscreteBarHalfWidth, value + DiscreteBarHalfWidth, height);
            barMax = Math.Max(barMax, height);
        }

        var xMin = lower - 0.5;
        var xMax = upper + 0.5;
        XMin = xMin;
        XMax = xMax;
        if (OverlayCached(cacheKey, ChartYAxis.ProbabilityMass, xMin, xMax, count))
        {
            return barMax;
        }

        var overlay = NewOverlay(count);
        for (var i = 0; i < count; i++)
        {
            var value = lower + i;
            overlay[i] = new ChartPoint(value, distribution.Mass(value));
        }

        CacheOverlay(cacheKey, ChartYAxis.ProbabilityMass, xMin, xMax, count);
        return barMax;
    }

    private bool OverlayCached(Lab01Parameters? key, ChartYAxis axis, double xMin, double xMax, int bins) =>
        key is not null
        && _overlayParameters is { } cached
        && SameOverlayParameters(cached, key)
        && _overlayAxis == axis
        && _overlayXMin.Equals(xMin)
        && _overlayXMax.Equals(xMax)
        && _overlayBins == bins;

    // A recomputed overlay: the same buffer, under a new view, so a reader can tell it changed.
    private ChartPoint[] NewOverlay(int count)
    {
        var previous = _overlay;
        _overlay = new ViewList<ChartPoint>(previous.Items);
        return _overlay.Resize(count);
    }

    private void CacheOverlay(Lab01Parameters? key, ChartYAxis axis, double xMin, double xMax, int bins)
    {
        _overlayParameters = key;
        _overlayAxis = axis;
        _overlayXMin = xMin;
        _overlayXMax = xMax;
        _overlayBins = bins;
        var max = 0.0;
        var overlay = _overlay.Items;
        for (var j = 0; j < _overlay.Count; j++)
        {
            if (double.IsFinite(overlay[j].Y))
            {
                max = Math.Max(max, overlay[j].Y);
            }
        }

        _overlayMax = max;
    }

    // Every parameter but the sample size, which the overlay does not depend on.
    private static bool SameOverlayParameters(Lab01Parameters a, Lab01Parameters b) =>
        a.Distribution == b.Distribution
        && a.Mu.Equals(b.Mu)
        && a.Sigma.Equals(b.Sigma)
        && a.A.Equals(b.A)
        && a.B.Equals(b.B)
        && a.ExponentialRate.Equals(b.ExponentialRate)
        && a.PoissonRate.Equals(b.PoissonRate)
        && a.Trials == b.Trials
        && a.Probability.Equals(b.Probability)
        && a.Bins == b.Bins
        && a.YAxis == b.YAxis;

    // The first Count items of a buffer that grows and is reused, read-only to the outside.
    private sealed class ViewList<T> : IReadOnlyList<T>
    {
        public ViewList()
            : this([])
        {
        }

        public ViewList(T[] items)
        {
            Items = items;
        }

        public T[] Items { get; private set; }

        public int Count { get; private set; }

        public T this[int index] =>
            (uint)index < (uint)Count ? Items[index] : throw new ArgumentOutOfRangeException(nameof(index));

        // Count items, growing the buffer when it is too small; returns the buffer.
        public T[] Resize(int count)
        {
            if (Items.Length < count)
            {
                Items = new T[Math.Max(count, Items.Length * 2)];
            }

            Count = count;
            return Items;
        }

        // An exact-length copy of other's items.
        public void CopyFrom(ViewList<T> other)
        {
            Items = other.Items.AsSpan(0, other.Count).ToArray();
            Count = other.Count;
        }

        public IEnumerator<T> GetEnumerator()
        {
            for (var i = 0; i < Count; i++)
            {
                yield return Items[i];
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
